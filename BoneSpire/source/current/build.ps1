param(
  [Parameter(Mandatory=$true)][string]$ValheimPath,
  [Parameter(Mandatory=$true)][string]$BepInExCore,
  [Parameter(Mandatory=$true)][string]$JotunnDll,
  [string]$OutputDirectory = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
& "$root/Restore.ps1"
$managed = Join-Path $ValheimPath "Valheim_Data\Managed"
if (!(Test-Path $managed)) { $managed = Join-Path $ValheimPath "valheim_Data\Managed" }
$required = @((Join-Path $managed "assembly_valheim.dll"), (Join-Path $BepInExCore "BepInEx.dll"), (Join-Path $BepInExCore "0Harmony.dll"), $JotunnDll)
foreach ($f in $required) { if (!(Test-Path $f)) { throw "Missing dependency: $f" } }
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw "Install a .NET SDK (8 or newer) to rebuild the source. The compiled plugin does not need an SDK." }
dotnet build (Join-Path $root "BoneSpire.csproj") -c Release `
  -p:GameManaged="$managed" -p:UnityManaged="$managed" -p:BepInExCore="$BepInExCore" -p:JotunnDll="$JotunnDll"
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
if (!$OutputDirectory) { $OutputDirectory = Join-Path $root "BuiltPlugin\BepInEx\plugins\BoneSpire" }
New-Item -Force -ItemType Directory (Join-Path $OutputDirectory "Assets") | Out-Null
Copy-Item (Join-Path $root "bin\Release\net48\BoneSpire.dll") $OutputDirectory -Force
Copy-Item (Join-Path $root "Assets\*.png") (Join-Path $OutputDirectory "Assets") -Force
Copy-Item (Join-Path $root "Assets\*.bsm") (Join-Path $OutputDirectory "Assets") -Force
Write-Host "Built plugin: $OutputDirectory" -ForegroundColor Green
Write-Host "Keep the DLL and its Assets folder together. This script does not install or publish anything."
