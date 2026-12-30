# Kerbal Space Program

Reports the startup load time (process start to main menu). The game stays in your Steam library.

After installing the service, run in an administrator PowerShell, from any Windows account:

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

It finds the game through Steam (or pass `-GameDir`), builds the mod into `GameData\LoadSignal`
and adds the game to the service.

## Optional protection
`-Protect` makes the game folder read-only for standard users, apart from what KSP writes. Steam
cannot update or repair the game then: run with `-Unprotect` first and `-Protect` again after.

It does not make cheating impossible: the child can still write to the Steam library around the
game folder, and may be able to replace the folder as a whole.

Some mods write into GameData; grant write access to those folders only (their PluginData or
cache files), never to all of GameData. ModuleManager's cache is one: if it cannot be written,
loading gets slower.
