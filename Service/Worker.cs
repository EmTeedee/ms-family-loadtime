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

public record Config(string Host, int Port, string User, string Password,
                     string GameExe, int MaxSeconds, int CooldownMinutes);

public class Worker(ILogger<Worker> log) : BackgroundService
{
    static readonly string Pc = Environment.MachineName.ToLowerInvariant();
    static readonly string Base = $"gameload/{Pc}";

    readonly Config cfg = JsonSerializer.Deserialize<Config>(File.ReadAllText(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "GameLoadService", "config.json")))!;
    readonly IMqttClient mqtt = new MqttClientFactory().CreateMqttClient();
    readonly HashSet<(int, DateTime)> credited = new();
    long lastCredit = long.MinValue;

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

        // The connection itself is the signal. Nothing the client says is trusted.
        if (!Native.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var pid))
            throw new System.ComponentModel.Win32Exception();
        using var game = Process.GetProcessById((int)pid);
        var path = game.MainModule!.FileName;
        if (!string.Equals(path, cfg.GameExe, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unexpected program: {path}");

        var seconds = (int)Math.Clamp((DateTime.Now - game.StartTime).TotalSeconds, 0, cfg.MaxSeconds);
        var cooling = lastCredit != long.MinValue &&
                      Environment.TickCount64 - lastCredit < cfg.CooldownMinutes * 60_000L;
        if (!cooling && mqtt.IsConnected && credited.Add((game.Id, game.StartTime)))
        {
            var (user, account) = Native.Identify(game);
            var name = Path.GetFileNameWithoutExtension(path);
            // One message with everything, so HA never sees values from different loads
            var load = JsonSerializer.Serialize(new
            {
                event_id = Guid.NewGuid(),
                account = account ?? user, // Windows account name if there is no Microsoft account
                windows_user = user,
                game = name,
                seconds
            });
            await Publish($"{Base}/load", load, false, stop);

            // A sensor per program, so HA keeps a load time history for each
            var key = "game_" + Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9_-]", "_");
            await AnnounceLoadSensor(key, $"{name} load time", $"{Base}/{key}", stop);
            await Publish($"{Base}/{key}", load, true, stop);
            lastCredit = Environment.TickCount64;
        }
        if (pipe.IsConnected) await pipe.WriteAsync(new byte[] { 1 }, stop);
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

    async Task Announce(CancellationToken stop)
    {
        await AnnounceLoadSensor("last_load", "Last load", $"{Base}/load", stop);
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
