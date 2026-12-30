# Run in an elevated PowerShell from this folder. Afterwards set up each game with
# games\<game>\install.ps1, which adds it to config.json.
$ErrorActionPreference = 'Stop'
$app  = "$env:ProgramFiles\GameLoadService"
$data = "$env:ProgramData\GameLoadService"

dotnet publish Service -c Release -r win-x64 --self-contained -o $app
New-Item -ItemType Directory -Force $data | Out-Null
# SIDs instead of names, so this works on German Windows: Administrators and SYSTEM only
icacls $data /inheritance:r /grant:r "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F"
if (-not (Test-Path "$data\config.json")) { Copy-Item Service\config.example.json "$data\config.json" }
Read-Host "Edit $data\config.json, then press Enter"

New-Service -Name GameLoadService -BinaryPathName "`"$app\GameLoadService.exe`"" -StartupType Automatic
sc.exe failure GameLoadService reset= 86400 actions= restart/5000/restart/5000/restart/60000
Start-Service GameLoadService
