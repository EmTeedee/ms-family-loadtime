# Kerbal Space Program

Reports the startup load time (process start to main menu).

1. Copy KSP to `C:\Program Files\KSP` (outside Steam) and start it once.
2. `.\build.ps1` (elevated) builds the mod and puts it into `GameData\LoadSignal`.
3. `.\protect.ps1` (elevated) makes the game read-only for the child.
4. Add `KSP_x64.exe` to `Games` in the service's `config.json`.

Some mods write into GameData; grant write access to those folders only (their PluginData or
cache files), never to all of GameData. ModuleManager's cache is one: if it cannot be written,
loading gets slower.
