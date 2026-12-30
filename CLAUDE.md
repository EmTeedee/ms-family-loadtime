# Project notes

## Goal
Slow-loading games use up screen time set with Microsoft Family Safety. Add that loading time back.

## Requirements
- Windows service; instrumenting games with a mod is acceptable.
- MQTT with Home Assistant auto discovery.
- Report the account name / Microsoft login.
- Tamper-proofing: assume the player will try to cheat.

## Decisions
- No official Family Safety API. Use https://github.com/noiwid/HAFamilySafety in
  Home Assistant (unofficial). It has no "add bonus time" action, so the automation raises
  today's allowance with set_screentime_limit and restores it at 00:01.
- Microsoft credentials stay in Home Assistant, never on the gaming PC.
- The mod is untrusted: it only connects to a named pipe. The service checks the process
  path, measures the duration, caps it and applies a cooldown. HA applies a daily cap.

## State (2026-12-30)
- Service builds with 0 warnings in the mcr.microsoft.com/dotnet/sdk:8.0 container.
- Tested on Windows against a local Mosquitto, with pwsh as the game and not as a service:
  pipe, path check, cooldown, load message, retained status. Fixed: a clean stop left
  "offline" (missing MQTT DISCONNECT).
- KSP mod built with the .NET Framework csc.exe against KSP's Managed DLLs; real KSP load
  reached the real broker (72 s). Without a Microsoft account the Windows account name is sent.
- Not tested: running as SYSTEM service, Microsoft account lookup, install.ps1, entities and automations in Home Assistant.
- Upstream HAFamilySafety now has add_time_bonus (Windows too). It is "extra time from now",
  apparently not added to the daily allowance, so the automation is unchanged. To be decided.

- Games now live in games/<name>/ (mod, build.ps1, README). Timberborn added: startup and
  savegame loads. Signal protocol: 'S' = startup done, 'L' ... 'E' = savegame load.
- Real Timberborn 1.1.2 startup reached the broker (10 s). A real savegame load is not tested.

## Next steps
1. (done) Build the service.
2. (done) Build the KSP mod against KSP's DLLs.
3. Check that a manual limit change reaches the logged-in PC mid-session.
4. Fill in PC name, account e-mail, account ID, base allowances; run the tests in README.md.
