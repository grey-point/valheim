param(
    [Parameter(Mandatory=$true)][string]$GameManaged,
    [Parameter(Mandatory=$true)][string]$BepInExCore
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$managedPath = (Resolve-Path $GameManaged).Path
$corePath = (Resolve-Path $BepInExCore).Path
$dotnetCommand = (Get-Command dotnet -ErrorAction Stop).Source
$sdkLines = & $dotnetCommand --list-sdks
$sdkLine = $sdkLines | Select-Object -Last 1
if ($sdkLine -notmatch '^([^ ]+) \[(.+)\]$') { throw 'No .NET SDK was found.' }
$csc = Join-Path (Join-Path $Matches[2] $Matches[1]) 'Roslyn/bincore/csc.dll'
$references = @(Get-ChildItem $managedPath -Filter '*.dll' | Sort-Object Name | ForEach-Object { $_.FullName })
foreach ($name in @('assembly_valheim.dll','UnityEngine.CoreModule.dll','UnityEngine.PhysicsModule.dll','mscorlib.dll')) {
    if (-not (Test-Path (Join-Path $managedPath $name))) { throw "Missing game reference: $name" }
}
foreach ($name in @('BepInEx.dll','0Harmony.dll')) {
    $path = Join-Path $corePath $name
    if (-not (Test-Path $path)) { throw "Missing BepInEx reference: $name" }
    $references += $path
}
$output = Join-Path $projectRoot 'DarkCellars.dll'
$compilerArgs = @('-nologo','-target:library','-nostdlib+','-optimize+','-deterministic+','-warnaserror+',"-out:$output")
$compilerArgs += @($references | ForEach-Object { "-r:$_" })
$compilerArgs += @(Get-ChildItem (Join-Path $projectRoot 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
& $dotnetCommand $csc @compilerArgs
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)." }
Write-Host "Built $output"
