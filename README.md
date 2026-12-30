# Game loading bonus

A small mod in each game signals the service, the service measures and publishes over MQTT,
Home Assistant (with [HAFamilySafety](https://github.com/noiwid/HAFamilySafety), unofficial)
gives the time back. The Home Assistant part is the
[Game loading bonus blueprint](https://github.com/EmTeedee/hass-blueprints/tree/main/game-loading-bonus) in
[EmTeedee/hass-blueprints](https://github.com/EmTeedee/hass-blueprints).

Slow-loading games such as Kerbal Space Program or Timberborn use up screen time set with Microsoft Family
Safety. This adds the loading time back.

## AI disclosure
This project was written with AI. The first version of the code, configuration and documentation
was generated in a Claude chat (Anthropic). Claude Code (model Claude Sonnet 5.6) then built,
tested and changed it, and wrote parts of the documentation. Review it yourself before relying
on it, above all the tamper protection.

## Games
Each game has its own folder with its mod, install script and instructions. Games stay where
Steam installed them.

| Game | Startup | Savegame or scenario | Folder |
|---|---|---|---|
| Kerbal Space Program | yes | no | [games/KerbalSpaceProgram](games/KerbalSpaceProgram/README.md) |
| Timberborn | yes | yes | [games/Timberborn](games/Timberborn/README.md) |

## Status
Experimental.
- Tested with the service run from a console: a real KSP start and a real Timberborn start
  reached an MQTT broker; savegame signals with a stand-in program.
- Tested: the blueprint in a throwaway Home Assistant, with a stand-in for HAFamilySafety.
- Not tested: a real Timberborn savegame load, running as a Windows service, `install.ps1`,
  the game installers' `-Protect`, the Microsoft account lookup, the sensors in Home Assistant, and the real
  HAFamilySafety integration.

## In Home Assistant
Each credited load is one MQTT message on `gameload/<pc>/load`:

```json
{"event_id": "...", "account": "...", "windows_user": "...", "game": "Timberborn", "kind": "savegame", "seconds": 42}
```

- Automations: trigger on that topic (as the [Game loading bonus blueprint](https://github.com/EmTeedee/hass-blueprints/tree/main/game-loading-bonus) does).
- **Last load** sensor: the seconds, with account, game and kind as attributes.
- **&lt;game&gt; &lt;kind&gt; load time** sensors: created on the first such load, for history graphs.

`kind` is `startup` or `savegame`. Loads within the cooldown (`CooldownMinutes`,
`SavegameCooldownMinutes`, per game) are not reported. Startup times are capped at the game's
`MaxStartupSeconds`; a savegame load longer than `MaxSavegameSeconds` is not reported.

## Setup
1. Make the child a standard (non-admin) Windows user. Everything depends on this.
2. Set a BIOS password, block boot from USB, keep Secure Boot and BitLocker on.
3. Create the MQTT user, then install the service (needs the .NET 8 SDK).
4. Set up each game with `games/<name>/install.ps1`, as described in its folder.
5. In Home Assistant, follow the setup of the
   [Game loading bonus blueprint](https://github.com/EmTeedee/hass-blueprints/tree/main/game-loading-bonus): import it, create a text
   helper per child (see [configuration.yaml](homeassistant/configuration.yaml)), then one
   **Game loading bonus** automation per child (see
   [automations.yaml](homeassistant/automations.yaml)).

Loading time is added up over the day and rounded to the nearest 15 minutes: 15 minutes are
granted after 7.5 minutes of loading, then 15 more after 22.5, and so on up to the daily cap.

The bonus moves the end of a running extension, or else raises today's limit and takes that back
after midnight. Limits are only set in Family Safety. HAFamilySafety reads from Microsoft every
few minutes, so a change you made just before a load can be overwritten.

### More children or computers
- A child: one helper and one automation from the blueprint.
- A computer: install the service and games there, with its own MQTT user and its own block in
  `mosquitto.acl`. Each child's automation already covers it; add the child's account name on that
  computer if it differs.

### Running the install scripts (steps 3 and 4)
Windows blocks unsigned PowerShell scripts by default. Run the install scripts from an
administrator prompt with the execution policy bypassed for that one run:

```powershell
# the service, from the repository folder
powershell -ExecutionPolicy Bypass -File .\install.ps1

# then each game
powershell -ExecutionPolicy Bypass -File .\games\KerbalSpaceProgram\install.ps1
powershell -ExecutionPolicy Bypass -File .\games\Timberborn\install.ps1 -User KIDPC\child
```

This changes no setting on the computer. Read a script before you run it this way.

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
- Grant an extension, let a game load, and check that the end of the extension moves.
- As the child, try to edit config.json, stop the service and add a mod to a game.

## Contributing
See [CONTRIBUTING.md](CONTRIBUTING.md), including the rules on AI use.

## License
[MIT](LICENSE)
