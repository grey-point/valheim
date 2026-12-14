# 0.11.0 local validation results

Public singleplayer testing, pre-1.0. No Valheim session was run; multiplayer remains unverified and unsupported.

## Completed checks

- Compiled against the supplied Valheim/BepInEx assemblies without compiler warnings or errors.
- Independent 0.10.9 reference checks preserve every cover part and shield part exactly. All selected starboard cargo and rope vertices and donor centers move 0.16 m aft. Only the native shield facing changes at runtime.
- The permanent wheel retains native dimensions and gains rounded rim cradles, fixed rail hitches and the same cosmetic motion parameters as ordinary exterior cargo. Return rope UVs preserve fixed/moving endpoint weights.
- Projection against authored canopy triangles finds minimum wheel clearance of 0.081 m at rest and 0.053 m across the tested combinations of full +/-5.915-degree motion and +/-0.026 m bob. This tests geometry samples, not native fur shader expansion or PhysX.
- Shipping resource checks pass for 138 batches, 631,665 finite vertices, 19 props, 12 stages, two lanterns and 51 contacts. Every decoded metadata field matches the current layout; nine malformed layouts are rejected. Embedded resource bytes match exactly.
- Retained front geometry, approved arches, rear roll/beam clearance, steps, floor, chassis, roof coverage and 71.1% dominant-hide coverage pass. Thirteen shared runtime modules retain historical hashes apart from diagnostic log levels.
- The 97 shipping-DLL checks for snow, native map binding and pelt-edge mapping still pass. Fixture checks retain the table floor/bed/aisle fit, wheel permanence and crate clearance.
- Release metadata, recipes, health, mass, storage, seats and prefab identity checks pass.
- Side and close wheel-lashing previews were inspected. They use flat preview colors and do not reproduce native materials.

## In-game acceptance

Use TESTING.md to verify outward shield facing, wheel/tarp clearance on slopes and through motion, realistic rope contact, the rearward load spacing, and unchanged port cargo. Continue the 0.10.9 snow, hitched access and cartography/save checks. No new play-session log was supplied for this revision.

LoxWagon.dll SHA256: fa50d67ae31b52835e6b44dc7cc988271a4431687109f473e88863e4e9964bf6
assets/nomad-geometry.bin SHA256: 656602a9254e1d830219c63b6ac5e32c6e6cf364628ac888cee045466b27ab9f
