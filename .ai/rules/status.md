# Status

## State (2026-12-30)
- Working on a child's PC: the Windows service, updating it with `install.ps1`, the Microsoft
  account lookup, KSP startup, Timberborn 1.1.2 startup and savegame load.
- Working with the real HAFamilySafety integration: app-granted extra time shows in "Windows
  Allowed Now", and a load message makes the blueprint move the end of it.
- A limit change reaches the logged-in PC.
- The blueprint is in `EmTeedee/hass-blueprints`, `game-loading-bonus/`.
- A load that arrives while Home Assistant is still starting can be missed by the blueprint
  (seen once, 0.2 s after the start; cause not proven).

## Open
- Not tested with the real integration: raising a daily limit and taking it back after midnight.
- Not tested: the game installers' `-Protect` and `-Unprotect`.
