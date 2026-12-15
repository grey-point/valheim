# Building Bone Spire

The PowerShell build automatically joins and verifies split meshes.  On other platforms run the following from the source directory before packaging or testing.

~~~sh
for f in Assets/greater.bsm Assets/greater_lod1.bsm; do if test -f "$f.part00"; then cat "$f".part* > "$f"; fi; done
~~~

The project targets .NET Framework 4.8. To build on Windows, use the .NET 8 SDK or newer, Valheim, and a mod profile with BepInEx and Jotunn installed.

```powershell
.\build.ps1 -ValheimPath "C:\Games\Steam\steamapps\common\Valheim" -BepInExCore "C:\ValheimProfile\BepInEx\core" -JotunnDll "C:\ValheimProfile\BepInEx\plugins\ValheimModding-Jotunn\Jotunn.dll"
```

The compiled assembly is written to `bin/Release/net48`. The script also places a ready-to-install copy of the plugin and its assets in `BuiltPlugin`.

To create both distribution archives from a Release build, run `python Scripts/package_release.py` with Python 3. The archives are written to `dist`.

Runtime source is in `Source`. The spire meshes and Hammer thumbnails are bundled in `Assets`.

The projects in `Tests` cover storage, recovery, visual growth, access, protection, coverage markers, configuration, mounted items, client atmosphere, and native bindings. The diagnostics directory describes the scope of the automated checks.
