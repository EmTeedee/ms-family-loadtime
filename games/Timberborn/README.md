# Timberborn

Reports two load times: startup (process start to main menu) and savegame (loading a save or
starting a new scenario, measured while the loading screen is shown).

After installing the service, run in an administrator PowerShell, naming the account that plays
(it must have signed in once):

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1 -User KIDPC\child
```

It finds the game through Steam (or pass `-GameDir`), puts the mod into that account's
`Documents\Timberborn\Mods\LoadSignal` (or pass `-DocumentsDir`) and adds the game to the service.

Then add `-skipModManager` to the game's Steam launch options, so the mod dialog does not count
as loading.

## Optional protection
`-Protect` makes the game folder and the mod read-only for standard users. Steam cannot update the
game then: run with `-Unprotect` first and `-Protect` again after.

## Limits of the protection
- The mod dialog at startup counts as loading time if it is shown. Keep `MaxStartupSeconds` low.
- Even protected, the child can write to the Steam library and their own Documents around these
  folders, and may be able to replace them. A changed mod or program can fake loads, bounded by
  the caps, the cooldowns and the daily cap in Home Assistant.
