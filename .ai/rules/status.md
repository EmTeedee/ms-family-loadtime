# Status

## State (2026-12-30)
- Service builds with 0 warnings.
- Tested on Windows with the service run from a console: pipe, path check, cooldown, load
  message, retained status, savegame signals with a stand-in program.
- Real KSP and Timberborn 1.1.2 startups reached an MQTT broker. A real savegame load is not tested.
- Not tested: running as a Windows service, Microsoft account lookup, `install.ps1`,
  `protect.ps1`, entities and automations in Home Assistant.
- HAFamilySafety now has `add_time_bonus` (Windows too). It is "extra time from now", apparently
  not added to the daily allowance, so the automation is unchanged. To be decided.

## Next steps
1. Check that a manual limit change reaches the logged-in PC mid-session. The automation raises
   today's allowance with `set_screentime_limit` and restores it at 00:01.
2. Fill in PC name, account, account ID and base allowances; run the tests in `README.md`.
