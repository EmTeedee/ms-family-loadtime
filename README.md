# Game loading bonus

A small mod in each game signals the service, the service measures and publishes over MQTT,
Home Assistant (with [HAFamilySafety](https://github.com/noiwid/HAFamilySafety), unofficial)
raises today's limit.

Slow-loading games such as Kerbal Space Program or Timberborn use up screen time set with Microsoft Family
Safety. This adds the loading time back.

## AI disclosure
This project was written with AI. The first version of the code, configuration and documentation
was generated in a Claude chat (Anthropic). Claude Code (model Claude Sonnet 5.6) then built,
tested and changed it, and wrote parts of the documentation. Review it yourself before relying
on it, above all the tamper protection.

## Games
Each game has its own folder with its mod, build script and instructions.

| Game | Startup | Savegame or scenario | Folder |
|---|---|---|---|
| Kerbal Space Program | yes | no | [games/KerbalSpaceProgram](games/KerbalSpaceProgram/README.md) |
| Timberborn | yes | yes | [games/Timberborn](games/Timberborn/README.md) |

## Status
Experimental.
- Tested with the service run from a console: a real KSP start and a real Timberborn start
  reached an MQTT broker; savegame signals with a stand-in program.
- Not tested: a real Timberborn savegame load, running as a Windows service, `install.ps1`,
  `protect.ps1`, the Microsoft account lookup, and the Home Assistant entities and automations.

## In Home Assistant
Each credited load is one MQTT message on `gameload/<pc>/load`:

```json
{"event_id": "...", "account": "...", "windows_user": "...", "game": "Timberborn", "kind": "savegame", "seconds": 42}
```

- Automations: trigger on that topic (as in `homeassistant/automations.yaml`).
- **Last load** sensor: the seconds, with account, game and kind as attributes.
- **&lt;game&gt; &lt;kind&gt; load time** sensors: created on the first such load, for history graphs.

`kind` is `startup` or `savegame`. Loads within the cooldown (`CooldownMinutes`,
`SavegameCooldownMinutes`, per game) are not reported. Startup times are capped at the game's
`MaxStartupSeconds`; a savegame load longer than `MaxSavegameSeconds` is not reported.

## Setup
1. Make the child a standard (non-admin) Windows user. Everything depends on this.
2. Set a BIOS password, block boot from USB, keep Secure Boot and BitLocker on.
3. Create the MQTT user, then run install.ps1 as administrator (needs the .NET 8 SDK).
4. Set up each game as described in its folder.
5. Add the files in homeassistant/ to your configuration.

## What is protected
- MQTT password: readable by administrators and SYSTEM only.
- Service: a standard user cannot stop or replace it.
- Account name: the Microsoft account read from HKLM, not from anything the child can edit.
  Without one, the Windows account name is sent.
- Signal: accepted only from the game executables at the configured paths.
- Duration: measured by the service and capped; cooldown between credits;
  daily cap in Home Assistant.

## What is not protected
A determined child can still run code inside their own game process, or delay
the signal while the game idles. The caps bound what that gains: 45 minutes a day.
MQTT on port 1883 is unencrypted; use TLS if your network is not trusted.

## Test
- Raise the limit by hand first and check the PC picks it up mid-session.
- As the child, try to edit config.json, stop the service and add a mod to a game.

## Contributing
See [CONTRIBUTING.md](CONTRIBUTING.md), including the rules on AI use.

## License
[MIT](LICENSE)
