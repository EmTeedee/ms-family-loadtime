# Design decisions

- There is no official Family Safety API. Home Assistant uses
  [HAFamilySafety](https://github.com/noiwid/HAFamilySafety) (unofficial).
- Microsoft credentials stay in Home Assistant, never on the gaming PC.
- Assume the player will try to cheat. A mod is untrusted: it only connects to a named pipe.
  The service checks the program path, measures the duration, caps it and applies a cooldown.
  Home Assistant applies a daily cap.
- Signal protocol: the client writes `S` when startup has finished, or `L` when a savegame load
  starts and `E` when it ends.
- Each game has its own folder, `games/<name>/`, with its mod, `install.ps1` and `README.md`.
- Games stay under Steam's control. Protecting their folders is optional.
- Each load is one MQTT message with all its values.
- The blueprint lives in `EmTeedee/hass-blueprints`; a change to the MQTT message needs a change there.
- Family Safety is the only place limits are set. The blueprint adds to the current limit or to a
  running extension, and takes a limit bonus back after midnight.
- The day's loading time is rounded to the nearest 15 minutes (first step at 7.5 minutes).
