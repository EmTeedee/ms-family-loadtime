# Run elevated. Makes the game read-only for the child; only what KSP writes stays writable.
# Run KSP once before, so that its files exist.
param([string]$GameDir = "$env:ProgramFiles\KSP")
$ErrorActionPreference = 'Stop'
# SIDs instead of names, so this works on German Windows
icacls $GameDir /setowner "*S-1-5-32-544" /T /Q
icacls $GameDir /reset /T /Q
foreach ($d in 'saves', 'Ships', 'Screenshots', 'Logs') {
    New-Item -ItemType Directory -Force "$GameDir\$d" | Out-Null
    icacls "$GameDir\$d" /grant "*S-1-5-32-545:(OI)(CI)M" /Q
}
foreach ($f in 'KSP.log', 'settings.cfg', 'PartDatabase.cfg', 'Physics.cfg') {
    if (Test-Path "$GameDir\$f") { icacls "$GameDir\$f" /grant "*S-1-5-32-545:M" /Q }
}
