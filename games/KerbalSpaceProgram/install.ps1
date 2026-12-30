<#
Installs the load signal into Kerbal Space Program where Steam has it, and adds the game to the
service. Run as an administrator; it does not matter which Windows account plays.
  -Protect     also make the game read-only for standard users (Steam cannot update it then)
  -Unprotect   undo that, for example before an update
#>
param(
    [string]$GameDir,
    [string]$ConfigPath = "$env:ProgramData\GameLoadService\config.json",
    [int]$MaxStartupSeconds = 900,
    [switch]$Protect,
    [switch]$Unprotect
)
. "$PSScriptRoot\..\common.ps1"
if (-not $GameDir) { $GameDir = Get-SteamGameDir 220200 }
if ($Unprotect) { Unprotect-GameDir $GameDir; Write-Host "Unprotected: $GameDir"; return }

New-ModDll "$PSScriptRoot\LoadSignal.cs" "$GameDir\KSP_x64_Data\Managed" `
    'mscorlib', 'System', 'System.Core', 'Assembly-CSharp', 'UnityEngine', 'UnityEngine.CoreModule' `
    "$GameDir\GameData\LoadSignal"
Write-Host "Mod installed in $GameDir"
Register-Game $ConfigPath "$GameDir\KSP_x64.exe" $MaxStartupSeconds
if ($Protect) {
    Protect-GameDir $GameDir -WritableDirs 'saves', 'Ships', 'Screenshots', 'Logs', 'PluginData' `
        -WritableFiles 'KSP.log', 'settings.cfg', 'PartDatabase.cfg', 'Physics.cfg'
    Write-Host "Protected: $GameDir"
}
