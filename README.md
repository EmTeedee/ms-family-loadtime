# Game loading bonus

The KSP mod signals the service, the service measures and publishes over MQTT,
Home Assistant (with HAFamilySafety) raises today's limit.

## Setup
1. Make the child a standard (non-admin) Windows user. Everything depends on this.
2. Set a BIOS password, block boot from USB, keep Secure Boot and BitLocker on.
3. Copy KSP to C:\Program Files\KSP (outside Steam) and start it once.
4. Build KspMod/LoadSignal.cs as a .NET Framework class library referencing
   Assembly-CSharp.dll, UnityEngine.dll and UnityEngine.CoreModule.dll from
   KSP_x64_Data\Managed. Put the DLL in GameData\LoadSignal.
5. Create the MQTT user, then run install.ps1 as administrator (needs the .NET 8 SDK).
6. Add the files in homeassistant/ to your configuration.

## What is protected
- MQTT password: readable by administrators and SYSTEM only.
- Service: a standard user cannot stop or replace it.
- Account name: read from HKLM, not from anything the child can edit.
- Signal: accepted only from the KSP executable at the configured path.
- Duration: measured by the service and capped; cooldown between credits;
  daily cap in Home Assistant.

## What is not protected
A determined child can still run code inside their own KSP process, or delay
the signal while the game idles. The caps bound what that gains: 45 minutes a day.
MQTT on port 1883 is unencrypted; use TLS if your network is not trusted.

## Test
- Raise the limit by hand first and check the PC picks it up mid-session.
- Some mods write into GameData; grant write access to those folders only
  (their PluginData or cache files), never to all of GameData.
  ModuleManager's cache is one: if it cannot be written, loading gets slower.
- As the child, try to edit config.json, stop the service and add a file to GameData.
