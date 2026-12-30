# Builds the mod against the game's own DLLs and installs it into GameData.
# Needs write access to the KSP folder. No .NET SDK needed.
param([string]$GameDir = "$env:ProgramFiles\KSP")
$ErrorActionPreference = 'Stop'
$managed = "$GameDir\KSP_x64_Data\Managed"
$out = "$PSScriptRoot\bin"
New-Item -ItemType Directory -Force $out, "$GameDir\GameData\LoadSignal" | Out-Null
$refs = 'mscorlib', 'System', 'System.Core', 'Assembly-CSharp', 'UnityEngine', 'UnityEngine.CoreModule' |
    ForEach-Object { "/r:$managed\$_.dll" }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib /target:library `
    "/out:$out\LoadSignal.dll" $refs "$PSScriptRoot\LoadSignal.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item "$out\LoadSignal.dll" "$GameDir\GameData\LoadSignal\"
