# Game loading bonus

The KSP mod signals the service, the service measures and publishes over MQTT,
Home Assistant (with [HAFamilySafety](https://github.com/noiwid/HAFamilySafety), unofficial)
raises today's limit.

Slow-loading games such as Kerbal Space Program use up screen time set with Microsoft Family
Safety. This adds the loading time back.

## AI disclosure
This project was written with AI. The first version of the code, configuration and documentation
was generated in a Claude chat (Anthropic). Claude Code (model Claude Sonnet 5.6) then built,
tested and changed it, and wrote parts of the documentation. Review it yourself before relying
on it, above all the tamper protection.

## Status
Experimental.
- Tested: the service build, and a real KSP start that reached an MQTT broker through the mod
  and the service (run from a console).
- Not tested: running as a Windows service, `install.ps1`, the Microsoft account lookup, and the
  Home Assistant entities and automations.

## In Home Assistant
Each credited load is one MQTT message on `gameload/<pc>/load`:

```json
{"event_id": "...", "account": "...", "windows_user": "...", "game": "KSP_x64", "seconds": 72}
```

- Automations: trigger on that topic (as in `homeassistant/automations.yaml`).
- **Last load** sensor: the seconds, with account and game as attributes.
- **&lt;program&gt; load time** sensors: one per program, created on its first load, for history graphs.

Loads within the cooldown are not reported. Times above `MaxSeconds` are reported as `MaxSeconds`.

## Setup
1. Make the child a standard (non-admin) Windows user. Everything depends on this.
2. Set a BIOS password, block boot from USB, keep Secure Boot and BitLocker on.
3. Copy KSP to C:\Program Files\KSP (outside Steam) and start it once.
4. Build KspMod/LoadSignal.cs as a .NET Framework class library referencing
   Assembly-CSharp.dll, UnityEngine.dll and UnityEngine.CoreModule.dll from
   KSP_x64_Data\Managed. Put the DLL in GameData\LoadSignal.
5. Create the MQTT user, then run install.ps1 as administrator (needs the .NET 8 SDK).
6. Add the files in homeassistant/ to your configuration.

## What is protected
- MQTT password: readable by administrators and SYSTEM only.
- Service: a standard user cannot stop or replace it.
- Account name: the Microsoft account read from HKLM, not from anything the child can edit.
  Without one, the Windows account name is sent.
- Signal: accepted only from the KSP executable at the configured path.
- Duration: measured by the service and capped; cooldown between credits;
  daily cap in Home Assistant.

## What is not protected
A determined child can still run code inside their own KSP process, or delay
the signal while the game idles. The caps bound what that gains: 45 minutes a day.
MQTT on port 1883 is unencrypted; use TLS if your network is not trusted.

## Test
- Raise the limit by hand first and check the PC picks it up mid-session.
- Some mods write into GameData; grant write access to those folders only
  (their PluginData or cache files), never to all of GameData.
  ModuleManager's cache is one: if it cannot be written, loading gets slower.
- As the child, try to edit config.json, stop the service and add a file to GameData.

## Contributing
See [CONTRIBUTING.md](CONTRIBUTING.md), including the rules on AI use.

## License
[MIT](LICENSE)
