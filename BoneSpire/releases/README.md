# Bone Spire 0.2.0

From a local checkout, run the following PowerShell commands in this directory to restore the test package and verify its SHA-256 checksum.

~~~powershell
$zip = "BoneSpire_0.2.0.zip"
$out = [IO.File]::Create((Join-Path $PWD $zip))
try { Get-ChildItem "$zip.part??" | Sort-Object Name | ForEach-Object { $bytes = [IO.File]::ReadAllBytes($_.FullName); $out.Write($bytes,0,$bytes.Length) } } finally { $out.Dispose() }
if ((Get-FileHash $zip).Hash -ne "e4d6f9e1a5dfc561fc06485493c22bb48eaf8987d79dc2bc3e6037d453f8c88e") { throw "Checksum mismatch" }
~~~

## Previous release

[BoneSpire 0.1.11](https://gcdn.thunderstore.io/live/repository/packages/greypoint-BoneSpire-0.1.11.zip)

SHA-256    43f6652949f2ab6c8da26dcb31f1e650d8ae55485ba974ab5f76e5628422ebe1
