$ErrorActionPreference = "Stop"
function Join-BoneSpireParts($path, $hash) {
    if ((Test-Path $path) -and ((Get-FileHash $path).Hash -eq $hash)) { return }
    $parts = Get-ChildItem "$path.part??" | Sort-Object Name
    $output = [IO.File]::Create("$path.tmp")
    try {
        foreach ($part in $parts) {
            $inputStream = $part.OpenRead()
            try { $inputStream.CopyTo($output) } finally { $inputStream.Dispose() }
        }
    } finally { $output.Dispose() }
    if ((Get-FileHash "$path.tmp").Hash -ne $hash) { throw "Missing or damaged parts for $path" }
    Move-Item "$path.tmp" $path -Force
}
Join-BoneSpireParts "$PSScriptRoot/Assets/greater.bsm" "43c2719397efd6b06479d879c236b01a5a2e723ecfec099c82872bd1b17c2641"
Join-BoneSpireParts "$PSScriptRoot/Assets/greater_lod1.bsm" "de9e74054e7853dc344b6ef3a4448124a0038cd35a390478357976f77f7a2680"
