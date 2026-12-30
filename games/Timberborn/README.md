# Timberborn

Reports two load times: startup (process start to main menu) and savegame (loading a save or
starting a new scenario, measured while the loading screen is shown).

1. As the child, run `.\build.ps1`. It puts the mod into `Documents\Timberborn\Mods\LoadSignal`.
2. Add `Timberborn.exe` to `Games` in the service's `config.json`.
3. Add `-skipModManager` to the Steam launch options, so the mod dialog does not count as loading.

## Limits of the protection
- The mod dialog at startup counts as loading time if it is shown. Keep `MaxStartupSeconds` low.
- The Mods folder is writable by the child, and Steam's game folder may be too. A changed mod or
  program can fake loads, bounded by the caps, the cooldowns and the daily cap in Home Assistant.
