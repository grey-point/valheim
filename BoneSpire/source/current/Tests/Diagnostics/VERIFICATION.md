# Bone Spire 0.1.9 validation

The Release project targets .NET Framework 4.8, the Valheim 1.0.21 managed API, BepInEx 5, and Jotunn 2.30.2. The tests use production code with managed reference assemblies, synthetic inventories and clients, selected native method bodies, and the packaged meshes. In-game rendering, transport between live peers, and a live dedicated server were outside this run.

## Automated coverage

- Mesh and geometry checks cover the original growth thresholds, inherited shaft variants, and the fixed trophy mount. At the five wreath stages each of the eight bundles has two through six parallel long bones and three double lashings. The existing two Hammer thumbnails and all Greater meshes match the 0.1.7 assets byte for byte. A vertex comparison checks the 50% thickness increase along 13,056 existing Lesser rope wedges.
- Protection tests cover independent Lesser fill, shared links, alternate server settings, ordinary boars, deer, necks, and hares, and raid exceptions. The configuration suite checks all eight Jotunn synchronization tags and BepInEx validation. The binding suite resolves the shipped DLL’s targeted game and mod framework members.
- Mount and atmosphere tests exercise queued ownership, competing or repeated actions, ward/reach restrictions, original-item metadata, recovery, separate lantern slots, empty skull restoration, and per-viewer night presentation. The final in-range environment is the native preset object. Withdrawal of the override passes the current natural environment back to the renderer.
- The recovery harness executes the native Hammer removal, damage, destruction, container load/save and drop methods with ownership, serialization and item-drop doubles. Thirty scenarios cover the three spires, both destruction paths, and empty, partial, full, old overflow and mixed legacy inventories. It checks authoritative contents, exact item identities and quantities, nonowners, repeated callbacks and reloading after destruction.
- Inventory range compatibility uses the original container comparison and an optional third-party transpiler in both patch orders. The production plugin has no dependency on that test fixture.

To run the recovery project, decompile the matching game assembly’s Container and WearNTear types locally. Generate the test partial classes, then pass their full path to the project.

```sh
python Tests/Diagnostics/extract_recovery.py Container.cs WearNTear.cs /tmp/NativeRecovery.cs
dotnet run --project Tests/RecoveryTests.csproj -p:NativeRecoverySource=/tmp/NativeRecovery.cs
python Tests/Diagnostics/verify_geometry.py /path/to/BoneSpire_0.1.7/Assets Assets
```

## Vegetation and detail changes

Valheim’s clutter placement raycast selects the terrain layer. Spire colliders inherit the original container’s collider layer. Changing bone detail replaces visual meshes while leaving colliders in place. The piece’s ground-clipping setting affects placement. The marker copies its tint material; the thumbnail loader only reads packaged PNGs.

The fixed-camera offscreen comparison uses the shipped Greater and Lesser meshes, 26,000 fixed grass blades, a depth buffer, a projected shadow, and a representative coverage ring. Run it on Mesa EGL with NumPy using `python Tests/Diagnostics/vegetation_scene.py Assets`.

| Scene change | Visible grass pixels | Pixels changing visibility | Shared grass pixels changing shade |
| --- | ---: | ---: | ---: |
| Mid-distance detail | 44,583 | 0 | 0 |
| Forced full detail | 44,667 | 126 | 6 |
| Markers disabled | 44,623 | 40 | 0 |
| Shadows disabled | 44,583 | 0 | 1,162 |
| Spires and markers disabled | 48,314 | 3,731 | 1,162 |

The comparison measured ordinary occlusion and shading. It did not reproduce the reported vegetation abnormality or establish its cause in Valheim. The original detail thresholds remain at 25m, 70m and 200m. The revised loader uses buffered decoding and prepares distance meshes incrementally. The two-millisecond target is checked between mesh parts and is not a hard limit on Unity frame time.
