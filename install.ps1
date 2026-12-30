# Run in an elevated PowerShell. Needs the .NET SDK 8 or newer. Afterwards set up each game with
# games\<game>\install.ps1, which adds it to config.json. Run it again to update the service.
$ErrorActionPreference = 'Stop'
$app  = "$env:ProgramFiles\GameLoadService"
$data = "$env:ProgramData\GameLoadService"

# Building the service needs the .NET SDK, version 8 or newer. The runtime alone is not enough.
$sdks = if (Get-Command dotnet -ErrorAction SilentlyContinue) { @(dotnet --list-sdks) } else { @() }
if (-not ($sdks | Where-Object { [int]($_ -split '\.')[0] -ge 8 })) {
    $found = if ($sdks) { ($sdks | ForEach-Object { ($_ -split ' ')[0] }) -join ', ' } else { 'none' }
    Write-Host @"
The .NET SDK 8 or newer is needed to build the service. Found: $found

Install it, open a new administrator PowerShell and run this script again:
  winget install Microsoft.DotNet.SDK.8
or download it from https://dotnet.microsoft.com/download/dotnet/8.0
"@ -ForegroundColor Yellow
    exit 1
}

# A running service locks its program files.
$service = Get-Service GameLoadService -ErrorAction SilentlyContinue
if ($service) { Stop-Service GameLoadService }
dotnet publish "$PSScriptRoot\Service" -c Release -r win-x64 --self-contained -o $app
if ($LASTEXITCODE) {
    if ($service) { Start-Service GameLoadService }
    throw 'Building the service failed. See the messages above.'
}
New-Item -ItemType Directory -Force $data | Out-Null
# SIDs instead of names, so this works on German Windows: Administrators and SYSTEM only
icacls $data /inheritance:r /grant:r "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F"
if (-not (Test-Path "$data\config.json")) {
    Copy-Item "$PSScriptRoot\Service\config.example.json" "$data\config.json"
    Read-Host "Edit $data\config.json, then press Enter"
}

if (-not $service) {
    New-Service -Name GameLoadService -BinaryPathName "`"$app\GameLoadService.exe`"" -StartupType Automatic
}
sc.exe failure GameLoadService reset= 86400 actions= restart/5000/restart/5000/restart/60000
Start-Service GameLoadService
