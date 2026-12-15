param([Parameter(Mandatory=$true)][string]$GamePath, [string]$BepInExCorePath)
$ErrorActionPreference = 'Stop'
$buildArgs = @('build', "$PSScriptRoot/NinefoldGate.csproj", '-c', 'Release', "-p:GamePath=$GamePath")
if ($BepInExCorePath) { $buildArgs += "-p:BepInExCorePath=$BepInExCorePath" }
& dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw 'Ninefold Gate compilation failed.' }
Write-Host "Compiled: $PSScriptRoot/bin/Release/netstandard2.1/NinefoldGate.dll"
