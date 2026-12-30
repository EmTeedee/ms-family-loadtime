# Status

## State (2026-12-30)
- Service builds with 0 warnings.
- Tested on Windows with the service run from a console: pipe, path check, cooldown, load
  message, retained status, savegame signals with a stand-in program.
- Real KSP and Timberborn 1.1.2 startups reached an MQTT broker. A real savegame load is not tested.
- Not tested: running as a Windows service, Microsoft account lookup, `install.ps1`,
  the game installers' `-Protect`, the sensors in Home Assistant, the real HAFamilySafety integration.
- The blueprint (now in `EmTeedee/hass-blueprints`, `game-loading-bonus/`; one automation per child) is tested in a throwaway Home Assistant with a
  stand-in: accounts, caps, limits, extensions, taking the bonus back.
- Not known on a real account: whether app-granted extensions show in "Windows Allowed Now", and
  how `add_time_bonus` with a later end behaves.

## Next steps
1. Check on a real account that a limit change reaches the logged-in PC mid-session, and that
   moving an extension works.
2. Fill in the accounts and entities in the automations; run the tests in `README.md`.
