# LoxWagon 0.11.4 development notes

Singleplayer visual preview.  No publication or in-game validation.

## Visual pass

The measured scene in assets/nomad-scene.json is the input.  The other assets, authoring tools and old preview images are retained as 0.11.3 references.  In particular, do not embed assets/nomad-geometry.bin.  The build runs scripts/bake_nomad.py and embeds the new files from build/ every time.  The contact layout is collected before scripts/nomad_finish.py applies the visual changes.  The finished mesh uses the same resource format and indexed position, normal and UV tuples.

scripts/carving.py builds the original small atlas, wagon fittings and intermediate cargo ropes.  It reads validation/data/layout.json, checked against CargoLayout.cs by validation/check_geometry.py.  The binary contains LOX1, 128 × 128 RGB bytes and seven indexed meshes: Cargo, Nomad, three rope sets, wheel and shafts.  They share one material.  The meshes use Unity coordinates with reflected X.  Fit running gear only after Nomad has copied the native wheel.  The load levels own the ropes; enable/disable callbacks select the highest visible set without touching inventory or adding a per-frame updater.

## Recovery baseline (historical, 0.11.3)

0.11.3 was rebuilt from the delivered 0.11.0 source archive, not the older experimental archive with the same version label and not the 0.11.2 codebase. The source archive SHA256 is d0064b8748745c5d303da45528f5dd6ffc3f9770e2f5df3c8f67e6bf048c97d2. The original installer DLL SHA256 is fa50d67ae31b52835e6b44dc7cc988271a4431687109f473e88863e4e9964bf6.

The only 0.11.3 runtime source change relative to that archive is BepInPlugin version 0.11.0 to 0.11.3. All geometry/resources, authoring inputs and inventory/chassis implementations remain at 0.11.0. No new restriction or migration is added. Native Container handles permissions, ownership, exclusive use and item persistence. WagonInventoryAccess, ShowForEditor and the lw_inventory_* session protocol are absent. The older inventory distance patch remains unchanged; the release does not claim universal compatibility with inventory-altering mods.

The October 19 report shows the later ShowForEditor transpiler rejecting its instruction layout during startup. The reporter's complete log, exact game assemblies and mod profile are unavailable, so the trigger is not attributed to a named mod or game update. Reported 0.11.0 server stability is useful baseline evidence, not general multiplayer approval.

The 0.11.1/0.11.2 changes are intentionally deferred. Their native item serialization used the same inventory format, but real upgrade persistence must still be checked in Valheim. Existing session metadata is not migrated or erased; the restored implementation does not consume it.

## Reference: retained 0.11.0 exterior adjustment

The source is based on delivered 0.10.9. The older experimental build-0.11.0 directory is not the release source.

Starboard cargo stages 4/7/8/11 and their donor positions shift 0.16 m aft. Stage 9 shield placement and lashings remain exact; only the native shield model's local Y facing rotates 180 degrees. Port cargo and the entire cover assembly remain unchanged.

The permanent wheel center is [2.22, 3.02, 0.46] in authoring coordinates with -7 degrees Z lean. Unity reflects X and Z rotation. In 0.11.4 the wraps sit on the horizontal spokes.  Wheel motion drives their ends, with normalized longitudinal weights interpolating to the fixed rail turns.

validation/check_0110.py compares an archived 0.10.9 exterior fixture and projects wheel samples against the actual fur triangles at rest and the tested full motion limits. Native shader loft and in-game behavior remain acceptance checks.

## Weather

scripts/weather_mesh.py samples the authored canopy to classify baked triangle centers as sheltered or exposed. The baker preserves that distinction in renderer names, including surfaces crossing the cover boundary. Native prop renderers use their wagon-local bounds centers, an approximation for native meshes spanning that boundary.

NomadWeather uses the wagon's biome. Only Mountain and Deep North permit snow. A deployed cover suppresses snow on sheltered surfaces; removing it exposes the cabin. Other biomes use dry variants. Per-wagon material clones avoid modifying native shared assets. Property blocks retain unrelated values. Cover removal restores exposed snow levels rather than leaving a stale zero.

A separate upward-facing canopy surface borrows the native roof/floor snow material because the rug shader lacks equivalent snow treatment. It follows the cover assembly. Native shader output and biome transitions require game testing.

## Travel access and fixtures

Boarding and Lie Down use upright-wagon checks rather than the parked/unhitched rule. Boarding inherits wagon point velocity. Bed RPC requests specify whether sleep was requested; the owner validates that mode. Sleep retains parked/unhitched and vanilla guards. No custom respawn point is written.

Two starboard crates and their attachments move forward. A permanent render-only native wagon wheel retains a two-meter diameter and two retaining straps, without separate wheel physics or a network object. The permanent table occupies the port gap at the bed's foot, leaving the aisle clear. Both fixtures use stage -1.

## Native cartography

NomadCartography finds Hildir's table through the camp's Vegvisir reference and copies only rendering. No trader, quest reveal, Piece, inventory or donor ZNetView behaviors are cloned. The ink target is located from upward-facing red native texture regions.

Native MapTable and Switch components supply callbacks, messages, merging/compression, access checks and owner-side MapData saving. A scoped MapTable.Start transpiler substitutes the parent wagon ZNetView only for marked Nomad tables. Other tables keep their own network view. Ghosts skip initialization; missing or ambiguous binding matches fail explicitly.

Map bytes use ZDOVars.s_data; inventory uses ZDOVars.s_items. Each wagon retains its own map without another network identity or inventory serialization changes. Hover routing preserves the two switches. If the Hildir asset is delayed, an ordinary fitted cartography model remains functional while bounded retries resolve it. Native extraction, bowl targeting, ward access and real save/reload need in-game verification.

## Materials and retained geometry

Front and roll fur UVs trace the native rug alpha boundary to preserve pale edges. Body and wispy tips share the mapping. Positions, normals, eleven front ties and main roof coverage are retained. accepted-front-shape.json protects shape independently of the intentional UV changes; historical full-UV hashes remain archived.

Roll ends use coarser 64-pixel, lower-contrast detail. Plank variation, workbench, lighting, bed, cargo sway, recipes, masses, storage and saved controls remain intact. Legacy Nomad inventory conversion/overflow remains removed.

## Build and delivery

From this directory, use Python 3.10+ with NumPy and SciPy.  Node is needed only for changing the original authoring scene.

```sh
python3 scripts/build.py --game-managed PATH --bepinex-core PATH --csc PATH --dotnet PATH
python3 validation/check_nomad_resource.py --dotnet PATH
python3 validation/check_nomad_runtime.py --dotnet PATH
python3 validation/check_geometry.py
python3 validation/check_release.py
python3 validation/check_carving.py
python3 scripts/package_release.py
```

Use matching local Valheim and BepInEx assemblies and a .NET SDK compiler.  The install ZIP contains only the DLL, manifest, README, changelog and icon.  The separate source package includes the build inputs.  No native textures or game assemblies are redistributed.
