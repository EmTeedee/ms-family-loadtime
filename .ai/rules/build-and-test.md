# Build and test

- Service: `dotnet publish Service -c Release -r win-x64 --self-contained` (.NET 8 SDK). Without
  the SDK, run it in the `mcr.microsoft.com/dotnet/sdk:8.0` container.
- Mods: `games/<name>/install.ps1` compiles against the game's own DLLs with the .NET Framework
  `csc.exe` (C# 5 only) and installs the mod. Keep it working in Windows PowerShell 5.1. Pass
  `-ConfigPath` to test without touching the installed service.
- There are no automated tests. Test with a local Mosquitto broker and the service run from a
  console, with PowerShell as a stand-in game in `Games`.
- Only one service can own the named pipe: stop any other instance first, and stop test
  instances afterwards.
