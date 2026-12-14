# DarkCellars development

## Build

No Jotunn or NuGet package is required. Supply your own game's entire `valheim_Data/Managed` directory and your BepInEx profile's `BepInEx/core` directory. Game/Unity/BepInEx binaries are not distributed with the source.

On Windows with the .NET SDK installed:

```powershell
.\scripts\build.ps1 -GameManaged 'C:\Games\Valheim\valheim_Data\Managed' -BepInExCore 'C:\Games\Valheim\BepInEx\core'
```

Alternatively, with Python and a .NET SDK:

```text
python scripts/build.py --game-managed /path/to/Managed --bepinex-core /path/to/core --csc /path/to/sdk/8.0.408/Roslyn/bincore/csc.dll --dotnet /path/to/dotnet
```

The result is `DarkCellars.dll`. Roslyn runs on .NET, but the plugin references the game's Mono/.NET Framework libraries, not .NET 8. Players do not need the SDK.

## Code layout

- `DarkCellars.cs`: BepInEx configuration, lifecycle, modes, diagnostics, error handling.
- `CellarDetector.cs`: geometry and terrain probes. No mutating terrain calls.
- `CellarMath.cs`: detector scoring and bounded two-profile fades.
- `CellarLighting.cs`: profile transformation and one exact-signature Harmony patch.

## Lighting patch

The inspected 1.0.16 method is private:

```text
EnvMan.SetEnv(EnvSetup, float, float, float, float, float)
```

It writes both Unity render lighting and the game's global lighting shader properties. Changing its lighting input therefore uses the existing rendering path. The original time factors, fog, particles, audio, sky direction, and gameplay environment fields are retained.

The last-priority prefix calls `EnvSetup.Clone()` and substitutes the copy as argument zero. In the supplied game assembly, Clone is MemberwiseClone. Only ambient RGB, directional RGB, and directional intensity value fields are assigned. The first-priority postfix and finalizer restore the original argument for subsequent patch consumers. The finalizer does not suppress exceptions.

No original EnvSetup field is modified by DarkCellars. Cloning allocates one small managed object per affected SetEnv call; no clone is made at zero effect. The detector reuses hit buffers and collections, with a complete-result fallback when a dense structure fills the raycast buffer.

The directional color moves toward night color; celestial attenuation applies to intensity only. Ambient uses `nightRGB * AmbientNightMultiplier`. Separate Night and Cellar weights allow profile changes to fade without snapping.

## Verification performed

- Supplied game `Version` initializer identifies 1.0.16.
- Supplied BepInEx assembly identifies 5.4.23.5.
- Actual compiler build with warnings treated as errors.
- 29 checks against the compiled DLL and supplied assemblies, covering plugin metadata, private target signature, terrain signature, zero/night/cellar profiles, single celestial attenuation, non-light field preservation, shared-state stability, scoring, config bounds, and transitions.
- Unity-dependent physics and actual rendered output remain untested here.

Run those checks with:

```text
python validation/run.py --game-managed /path/to/Managed --bepinex-core /path/to/core --csc /path/to/csc.dll --dotnet /path/to/dotnet --runtime-version 8.0.15
```

The runner loads the real plugin. It avoids Unity-native constructors when preparing the EnvSetup fixture. It does not claim to run a Unity scene.

## Known classification limit

Stacked overhead geometry is evidence of a lower level, not proof that a room is below ground. Terrain is supporting evidence rather than a hard gate so constructed/raised-foundation cellars can qualify. If Riven's ground floor false-positives, collect diagnostic samples before changing the architecture model. Do not simply darken every sheltered room or globally replace the environment preset.
