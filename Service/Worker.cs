using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MQTTnet;
using MQTTnet.Protocol;

public record Game(string Exe, int MaxStartupSeconds);
public record Config(string Host, int Port, string User, string Password, Game[] Games,
                     int MaxSavegameSeconds, int CooldownMinutes, int SavegameCooldownMinutes);

public class Worker(ILogger<Worker> log) : BackgroundService
{
    static readonly string Pc = Environment.MachineName.ToLowerInvariant();
    static readonly string Base = $"gameload/{Pc}";

    readonly Config cfg = JsonSerializer.Deserialize<Config>(File.ReadAllText(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "GameLoadService", "config.json")))!;
    readonly IMqttClient mqtt = new MqttClientFactory().CreateMqttClient();
    readonly HashSet<(int, DateTime)> startupCredited = new();
    readonly Dictionary<(string Game, string Kind), long> lastCredit = new();

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var connection = KeepConnected(stop);
        try
        {
            while (!stop.IsCancellationRequested)
            {
                try { await HandleOneSignal(stop); }
                catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
                catch (Exception e)
                {
                    log.LogWarning(e, "Signal rejected");
                    await Task.Delay(1000, stop);
                }
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (mqtt.IsConnected)
            {
                await Publish($"{Base}/status", "stopped", true, CancellationToken.None);
                // Without a DISCONNECT the broker sends the "offline" will over "stopped"
                await mqtt.DisconnectAsync();
            }
        }
        await connection.ContinueWith(_ => { });
    }

    async Task HandleOneSignal(CancellationToken stop)
    {
        var acl = new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl, AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
            PipeAccessRights.ReadWrite, AccessControlType.Allow));
        using var pipe = NamedPipeServerStreamAcl.Create("gameload", PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, acl);
        await pipe.WaitForConnectionAsync(stop);

        // The client is trusted with one thing only: saying which kind of load this is.
        // Who it is and how long it took is found out here.
        if (!Native.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var pid))
            throw new System.ComponentModel.Win32Exception();
        using var process = Process.GetProcessById((int)pid);
        var path = process.MainModule!.FileName;
        var game = cfg.Games.FirstOrDefault(g => string.Equals(path, g.Exe, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Unexpected program: {path}");
        var name = Path.GetFileNameWithoutExtension(path);

        switch (await ReadByte(pipe, TimeSpan.FromSeconds(10), stop))
        {
            case 'S': // the game has started: measured from process start, once per process
                var startup = (DateTime.Now - process.StartTime).TotalSeconds;
                if (mqtt.IsConnected && !startupCredited.Contains((process.Id, process.StartTime)) &&
                    await Credit(process, name, "startup", Math.Min(startup, game.MaxStartupSeconds),
                                 cfg.CooldownMinutes, stop))
                    startupCredited.Add((process.Id, process.StartTime));
                if (pipe.IsConnected) await pipe.WriteAsync(new byte[] { 1 }, stop);
                break;

            case 'L': // a savegame starts loading: measured until the client says it is done
                var watch = Stopwatch.StartNew();
                if (await ReadByte(pipe, TimeSpan.FromSeconds(cfg.MaxSavegameSeconds), stop) != 'E')
                    throw new InvalidOperationException($"{name}: savegame load never finished");
                if (mqtt.IsConnected)
                    await Credit(process, name, "savegame", watch.Elapsed.TotalSeconds,
                                 cfg.SavegameCooldownMinutes, stop);
                break;

            default:
                throw new InvalidOperationException($"{name}: unknown signal");
        }
    }

    static async Task<int> ReadByte(Stream pipe, TimeSpan timeout, CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(timeout);
        var buffer = new byte[1];
        return await pipe.ReadAsync(buffer, limit.Token) == 1 ? buffer[0] : -1;
    }

    async Task<bool> Credit(Process process, string name, string kind, double duration,
                            int cooldownMinutes, CancellationToken stop)
    {
        if (lastCredit.TryGetValue((name, kind), out var last) &&
            Environment.TickCount64 - last < cooldownMinutes * 60_000L)
            return false;

        var (user, account) = Native.Identify(process);
        // One message with everything, so HA never sees values from different loads
        var load = JsonSerializer.Serialize(new
        {
            event_id = Guid.NewGuid(),
            account = account ?? user, // Windows account name if there is no Microsoft account
            windows_user = user,
            game = name,
            kind,
            seconds = (int)Math.Round(Math.Max(duration, 0))
        });
        await Publish($"{Base}/load", load, false, stop);

        // A sensor per game and kind, so HA keeps a load time history for each
        await Publish(await AnnounceGameSensor(name, kind, stop), load, true, stop);
        lastCredit[(name, kind)] = Environment.TickCount64;
        return true;
    }

    async Task KeepConnected(CancellationToken stop)
    {
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(cfg.Host, cfg.Port)
            .WithCredentials(cfg.User, cfg.Password)
            .WithClientId($"gameload-{Pc}")
            .WithWillTopic($"{Base}/status")
            .WithWillPayload("offline")
            .WithWillRetain(true)
            .Build();

        while (!stop.IsCancellationRequested)
        {
            try
            {
                if (!mqtt.IsConnected)
                {
                    await mqtt.ConnectAsync(options, stop);
                    await Announce(stop);
                }
            }
            catch (Exception e) when (!stop.IsCancellationRequested)
            {
                log.LogWarning("MQTT: {Message}", e.Message);
            }
            await Task.Delay(TimeSpan.FromSeconds(10), stop);
        }
    }

    object Device => new { identifiers = new[] { $"gameload_{Pc}" }, name = $"Game loading {Pc}" };

    // State is the duration in seconds; account and game are attributes of the same message
    Task AnnounceLoadSensor(string key, string name, string topic, CancellationToken stop) =>
        Publish($"homeassistant/sensor/gameload_{Pc}/{key}/config", JsonSerializer.Serialize(new
        {
            name,
            unique_id = $"gameload_{Pc}_{key}",
            state_topic = topic,
            value_template = "{{ value_json.seconds }}",
            unit_of_measurement = "s",
            device_class = "duration",
            state_class = "measurement",
            json_attributes_topic = topic,
            device = Device
        }), true, stop);

    // Announces the sensor and returns the topic it reads
    async Task<string> AnnounceGameSensor(string name, string kind, CancellationToken stop)
    {
        var key = "game_" + Regex.Replace($"{name}_{kind}".ToLowerInvariant(), "[^a-z0-9_-]", "_");
        await AnnounceLoadSensor(key, $"{name} {kind} load time", $"{Base}/{key}", stop);
        return $"{Base}/{key}";
    }

    async Task Announce(CancellationToken stop)
    {
        await AnnounceLoadSensor("last_load", "Last load", $"{Base}/load", stop);
        // Every game is known to HA from the start. Savegame sensors appear with the first such load.
        foreach (var game in cfg.Games)
            await AnnounceGameSensor(Path.GetFileNameWithoutExtension(game.Exe), "startup", stop);
        await Publish($"homeassistant/binary_sensor/gameload_{Pc}/service/config", JsonSerializer.Serialize(new
        {
            name = "Service",
            unique_id = $"gameload_{Pc}_service",
            device_class = "connectivity",
            state_topic = $"{Base}/status",
            payload_on = "online",
            payload_off = "offline",
            value_template = "{{ 'online' if value == 'online' else 'offline' }}",
            device = Device
        }), true, stop);
        await Publish($"{Base}/status", "online", true, stop);
    }

    Task Publish(string topic, string payload, bool retain, CancellationToken stop) =>
        mqtt.PublishStringAsync(topic, payload, MqttQualityOfServiceLevel.AtLeastOnce, retain, stop);
}
