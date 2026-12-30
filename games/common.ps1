# Shared by games\<name>\install.ps1. Works in Windows PowerShell 5.1.
$ErrorActionPreference = 'Stop'

# The folder of a game in any Steam library of this computer
function Get-SteamGameDir([int]$AppId) {
    $steam = (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -ErrorAction SilentlyContinue).InstallPath
    if (-not $steam) { throw 'Steam was not found. Pass -GameDir.' }
    $libraries = @($steam)
    $vdf = "$steam\steamapps\libraryfolders.vdf"
    if (Test-Path $vdf) {
        $libraries += Select-String -Path $vdf -Pattern '"path"\s+"(.+)"' |
            ForEach-Object { $_.Matches[0].Groups[1].Value.Replace('\\', '\') }
    }
    foreach ($library in $libraries) {
        $manifest = "$library\steamapps\appmanifest_$AppId.acf"
        if (Test-Path $manifest) {
            $name = (Select-String -Path $manifest -Pattern '"installdir"\s+"(.+)"').Matches[0].Groups[1].Value
            return "$library\steamapps\common\$name"
        }
    }
    throw "Steam game $AppId is not installed. Pass -GameDir."
}

# Compiles a mod against the game's own DLLs with the compiler that ships with Windows
function New-ModDll([string]$Source, [string]$Managed, [string[]]$References, [string]$Destination) {
    $refs = $References | ForEach-Object { "/r:$Managed\$_.dll" }
    New-Item -ItemType Directory -Force $Destination | Out-Null
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib /nowarn:1701 `
        /target:library "/out:$Destination\LoadSignal.dll" $refs $Source
    if ($LASTEXITCODE) { throw 'Building the mod failed. Is the game running?' }
}

# Adds the game to the service's list, or updates it
function Register-Game([string]$ConfigPath, [string]$Exe, [int]$MaxStartupSeconds) {
    try {
        if (-not (Test-Path $ConfigPath)) { throw 'the service is not installed yet' }
        $config = Get-Content $ConfigPath -Raw | ConvertFrom-Json
        $others = @($config.Games | Where-Object { $_ -and (Split-Path $_.Exe -Leaf) -ne (Split-Path $Exe -Leaf) })
        $config.Games = $others + [pscustomobject]@{ Exe = $Exe; MaxStartupSeconds = $MaxStartupSeconds }
        $config | ConvertTo-Json -Depth 4 | Set-Content $ConfigPath -Encoding UTF8
    }
    catch {
        Write-Warning "The game was not added to the service ($_). Run elevated after install.ps1 of the service."
        return
    }
    if (Get-Service GameLoadService -ErrorAction SilentlyContinue) { Restart-Service GameLoadService }
    Write-Host "Added to the service: $Exe"
}

function Invoke-Icacls {
    & icacls.exe @args /Q | Out-Null
    if ($LASTEXITCODE) { throw "icacls failed for $($args[0])" }
}

# Read-only for standard users, except for what the game writes. Needs elevation.
function Protect-GameDir([string]$Dir, [string[]]$WritableDirs = @(), [string[]]$WritableFiles = @()) {
    # SIDs instead of names, so this works on German Windows: Administrators, SYSTEM, Users
    Invoke-Icacls $Dir /setowner '*S-1-5-32-544' /T
    Invoke-Icacls $Dir /reset /T
    Invoke-Icacls $Dir /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-545:(OI)(CI)RX'
    foreach ($d in $WritableDirs) {
        New-Item -ItemType Directory -Force "$Dir\$d" | Out-Null
        Invoke-Icacls "$Dir\$d" /grant '*S-1-5-32-545:(OI)(CI)M'
    }
    foreach ($f in $WritableFiles) {
        if (Test-Path "$Dir\$f") { Invoke-Icacls "$Dir\$f" /grant '*S-1-5-32-545:M' }
    }
}

# Back to the permissions of the Steam library, for example to let Steam update the game
function Unprotect-GameDir([string]$Dir) {
    Invoke-Icacls $Dir /reset /T
}
