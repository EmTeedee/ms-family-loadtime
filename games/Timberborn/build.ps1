# Builds the mod against the game's own DLLs and installs it into the user's Mods folder.
# Run as the user who plays. No .NET SDK needed.
param(
    [string]$GameDir = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Timberborn",
    [string]$ModsDir = "$([Environment]::GetFolderPath('MyDocuments'))\Timberborn\Mods"
)
$ErrorActionPreference = 'Stop'
$managed = "$GameDir\Timberborn_Data\Managed"
$out = "$PSScriptRoot\bin"
New-Item -ItemType Directory -Force $out, "$ModsDir\LoadSignal" | Out-Null
$refs = 'mscorlib', 'netstandard', 'System', 'System.Core', 'UnityEngine.CoreModule', 'Bindito.Core',
        'Timberborn.SingletonSystem', 'Timberborn.SceneLoading', 'Timberborn.GameSceneLoading' |
    ForEach-Object { "/r:$managed\$_.dll" }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib /target:library `
    "/out:$out\LoadSignal.dll" $refs "$PSScriptRoot\LoadSignal.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item "$out\LoadSignal.dll", "$PSScriptRoot\manifest.json" "$ModsDir\LoadSignal\"
