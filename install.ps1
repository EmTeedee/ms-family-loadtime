# Run in an elevated PowerShell from this folder, after copying KSP to C:\Program Files\KSP
# and building the mod into its GameData folder.
$ErrorActionPreference = 'Stop'
$app  = "$env:ProgramFiles\GameLoadService"
$data = "$env:ProgramData\GameLoadService"
$ksp  = "$env:ProgramFiles\KSP"

dotnet publish Service -c Release -r win-x64 --self-contained -o $app
New-Item -ItemType Directory -Force $data | Out-Null
# SIDs instead of names, so this works on German Windows: Administrators and SYSTEM only
icacls $data /inheritance:r /grant:r "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F"
if (-not (Test-Path "$data\config.json")) { Copy-Item Service\config.example.json "$data\config.json" }
Read-Host "Edit $data\config.json, then press Enter"

# Game is read-only for the child; only what KSP writes stays writable
icacls $ksp /setowner "*S-1-5-32-544" /T /Q
icacls $ksp /reset /T /Q
foreach ($d in 'saves','Ships','Screenshots','Logs') {
    New-Item -ItemType Directory -Force "$ksp\$d" | Out-Null
    icacls "$ksp\$d" /grant "*S-1-5-32-545:(OI)(CI)M" /Q
}
# Run KSP once before installing, so these files exist
foreach ($f in 'KSP.log','settings.cfg','PartDatabase.cfg','Physics.cfg') {
    if (Test-Path "$ksp\$f") { icacls "$ksp\$f" /grant "*S-1-5-32-545:M" /Q }
}

New-Service -Name GameLoadService -BinaryPathName "`"$app\GameLoadService.exe`"" -StartupType Automatic
sc.exe failure GameLoadService reset= 86400 actions= restart/5000/restart/5000/restart/60000
Start-Service GameLoadService
