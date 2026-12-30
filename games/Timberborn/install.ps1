<#
Installs the load signal for Timberborn and adds the game to the service. Run as an administrator
and name the Windows account that plays with -User: mods live in that account's Documents.
  -Protect     also make the game and the mod read-only for standard users (Steam cannot update
               the game then)
  -Unprotect   undo that for the game, for example before an update
#>
param(
    [string]$User = "$env:USERDOMAIN\$env:USERNAME",
    [string]$GameDir,
    [string]$DocumentsDir,
    [string]$ConfigPath = "$env:ProgramData\GameLoadService\config.json",
    [int]$MaxStartupSeconds = 180,
    [switch]$Protect,
    [switch]$Unprotect
)
. "$PSScriptRoot\..\common.ps1"
if (-not $GameDir) { $GameDir = Get-SteamGameDir 1062090 }
if ($Unprotect) { Unprotect-GameDir $GameDir; Write-Host "Unprotected: $GameDir"; return }

if (-not $DocumentsDir) {
    try { $sid = ([Security.Principal.NTAccount]$User).Translate([Security.Principal.SecurityIdentifier]).Value }
    catch { throw "There is no Windows account '$User'." }
    $userProfile = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\$sid" `
        -ErrorAction SilentlyContinue).ProfileImagePath
    if (-not $userProfile) { throw "'$User' has not signed in on this computer yet." }
    # Documents can be redirected, to OneDrive for example. Visible while the account is signed in.
    $folders = "Registry::HKEY_USERS\$sid\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders"
    $redirected = (Get-Item $folders -ErrorAction SilentlyContinue)
    $DocumentsDir = if ($redirected -and $redirected.GetValue('Personal')) {
        $redirected.GetValue('Personal', $null, 'DoNotExpandEnvironmentNames').Replace('%USERPROFILE%', $userProfile)
    } else { "$userProfile\Documents" }
}

$mod = "$DocumentsDir\Timberborn\Mods\LoadSignal"
New-ModDll "$PSScriptRoot\LoadSignal.cs" "$GameDir\Timberborn_Data\Managed" `
    'mscorlib', 'netstandard', 'System', 'System.Core', 'UnityEngine.CoreModule', 'Bindito.Core',
    'Timberborn.SingletonSystem', 'Timberborn.SceneLoading', 'Timberborn.GameSceneLoading' `
    $mod
Copy-Item "$PSScriptRoot\manifest.json" $mod
Write-Host "Mod installed in $mod"
Register-Game $ConfigPath "$GameDir\Timberborn.exe" $MaxStartupSeconds
if ($Protect) {
    Protect-GameDir $GameDir
    Protect-GameDir $mod
    Write-Host "Protected: $GameDir and $mod"
}
Write-Host "Add -skipModManager to the game's Steam launch options for $User."
