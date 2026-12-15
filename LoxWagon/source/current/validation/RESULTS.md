# 0.11.4 visual preview

- Built with .NET SDK 8.0.408 against the supplied Valheim and BepInEx references.  No game or server session.
- check_carving.py inspected the compiled resources: seven indexed detail meshes, twelve load spans at three fill levels, static rim clearance, moving rope weights and unit normals.  Nomad resource: 132,066 vertices and 176,302 triangles across all batches, including fallbacks and hidden variants.  The 0.11.3 baseline stored 631,665 vertices and 210,555 triangles.  These are not frame-rate measurements.
- check_nomad_resource.py verified the embedded payload using the shipping reader and rejected nine malformed layouts.  Generated layout JSON is byte-identical to 0.11.3.
- check_nomad_runtime.py verified production wheel deformation and all 25 Nomad occupancy states.  check_geometry.py checked the 96 Cargo objects and original cover envelope.  check_release.py passed.
- Reviewed offline render proxies for both wagons.  Actual Unity shaders, native assets, load-level activation on save/reload, snow, moving assemblies and multiplayer remain unverified.  See TESTING.md.

---

# 0.11.3 recovery validation

Rebuilt on October 19, 2026 from the delivered 0.11.0 source. No Valheim session, dedicated server test or Thunderstore publication was performed. Public pre-1.0 testing; multiplayer remains unverified and unsupported.

## Baseline and scope

- Original source ZIP SHA256: `d0064b8748745c5d303da45528f5dd6ffc3f9770e2f5df3c8f67e6bf048c97d2`.
- Original installer ZIP SHA256: `cbb3848e23b23c93491b2fcc3eda85456b473b714a6f8c93d3ddcefdd3bfb36c`.
- Original installer DLL SHA256: `fa50d67ae31b52835e6b44dc7cc988271a4431687109f473e88863e4e9964bf6`, matching the recorded 0.11.0 release.
- This is the delivered 0.11.0 baseline, not the older experimental archive with the same version label. The only runtime source modification is the BepInPlugin version, from 0.11.0 to 0.11.3. Runtime source file membership is identical.

## Completed checks

- Clean compilation against the supplied Valheim and BepInEx assemblies with the verified Microsoft .NET SDK 8.0.408 compiler. No compiler warnings or errors.
- Byte comparison of 65 source, asset, authoring, build-script and icon files against the saved source. Every file is unchanged except the single plugin version attribute.
- Independent Mono.Cecil comparison of the rebuilt DLL with the original installer's DLL: all 222 types and 739 methods, their metadata, instructions, local variables, exception handlers, references and embedded resource match. The comparison permits only the plugin release-version attribute to differ.
- The built DLL contains neither WagonInventoryAccess nor ShowForEditor. The custom passenger inventory protocol and the specific owner-check-layout exception are absent. Native container access and saving return to the 0.11.0 implementation.
- Inspection of the supplied game's actual InventoryGui.UpdateContainer body finds 137 instructions, one Vector3.Distance call and one Container.IsOwner call. The existing range patch's call-count requirement matches this game assembly. The native ownership check is retained by this release.
- Release checks pass for mass arithmetic, both recipes, health, inventory dimensions, seats, prefab names, hitch lifecycle guards and manifest/plugin version agreement.
- The shipping DLL's actual resource decoder matches all authored metadata: 19 props, 12 cargo stages, two lanterns and 51 contacts. Embedded geometry bytes match exactly; nine malformed/incompatible inputs are rejected.

## Limits and required game checks

The attempted full Harmony instruction-reader check cannot run through this CoreCLR environment: the supplied Harmony/MonoMod build reports `NotSupportedException: Body-less method`. This is a validation-tool/runtime limitation, not a successful patch-installation test. Cecil verifies the actual native instruction body independently. Full startup, patch coexistence, Unity behavior and multiplayer/save durability require Valheim.

The original reporter's complete log, game assemblies and mod profile were not available. No exact reproduction or attribution to another mod is claimed. The failing later inventory patch has been removed by restoring the baseline, not by suppressing its exception.

0.11.0's existing distance-patch guard, inventory restrictions and visual/handling limitations remain. No new blanket unhitch rule is introduced. The 0.11.1/0.11.2 changes are deferred. Backed-up 0.11.0 and 0.11.2 save/reload, counted item transfers, native exclusive access, towing and driver changes remain acceptance checks in TESTING.md.

The older validation record is retained in BASELINE-0.11.0.md as historical evidence; its tests and previews were not all rerun for this version-only recovery.

## Output fingerprints

- LoxWagon.dll SHA256: `3a0c643a635a5fb981d240b9d1249064ac36dde21ce41ffbab1b60bd5c3f27b9`.
- assets/nomad-geometry.bin SHA256: `656602a9254e1d830219c63b6ac5e32c6e6cf364628ac888cee045466b27ab9f`.
