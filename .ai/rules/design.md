# Design decisions

- There is no official Family Safety API. Home Assistant uses
  [HAFamilySafety](https://github.com/noiwid/HAFamilySafety) (unofficial).
- Microsoft credentials stay in Home Assistant, never on the gaming PC.
- Assume the player will try to cheat. A mod is untrusted: it only connects to a named pipe.
  The service checks the program path, measures the duration, caps it and applies a cooldown.
  Home Assistant applies a daily cap.
- Signal protocol: the client writes `S` when startup has finished, or `L` when a savegame load
  starts and `E` when it ends.
- Each game has its own folder, `games/<name>/`, with its mod, `build.ps1` and `README.md`.
- Each load is one MQTT message with all its values.
