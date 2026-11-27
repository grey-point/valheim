# LoxWagon next-update notes

## 0.11.3 recovery release (October 19, 2026)

Authorized a conservative return to the complete delivered 0.11.0 baseline after a Reddit tester's screenshot showed WagonInventoryAccess.ShowForEditor rejecting InventoryGui.UpdateContainer during startup in 0.11.2. The user reports that the tester's server was stable on 0.11.0 and that 0.11.1 was not separately published. Original inventory access was restrictive rather than broken; stability takes priority over passenger editing.

- Recovered the actual delivered 0.11.0 source and installer. Original installer DLL matches recorded SHA256 fa50d67ae31b52835e6b44dc7cc988271a4431687109f473e88863e4e9964bf6. Avoid the older experimental archive that also carries the 0.11.0 label.
- Rebuilt as 0.11.3. The only runtime source change is the BepInPlugin version. All 0.11.0 mechanics, geometry, materials, resources, recipes, mass, inventory dimensions, prefab identities, controls and native item format remain.
- Native Container opening, ownership, exclusive use and saving are restored. The later custom editor sessions, snapshot RPCs and ShowForEditor patch are absent. No new blanket parked/unhitched requirement, inventory conversion or deletion of saved data is introduced. Normal towing/ownership access restrictions can still apply; stopping and unhitching is a documented workaround.
- All 0.11.1/0.11.2 changes are deferred, including weather, wheel lashings, righting adjustments, remote smoothing, interaction reach, Cargo floor collision and shared HUD naming. This is not a selective hybrid.
- Clean compile against recovered supplied Valheim/BepInEx assemblies with verified Microsoft SDK 8.0.408. Byte checks match 65 runtime/source/asset/authoring/build/icon files except the version. Independent compiled comparison matches all 222 types, 739 methods, metadata, instructions and the embedded resource to the original installer.
- Actual supplied InventoryGui.UpdateContainer IL has 137 instructions, one Vector3.Distance call and one Container.IsOwner call. The retained baseline range-patch requirement matches. The attempted full Harmony reader test is unavailable on this CoreCLR runtime (Body-less method); full patch installation is not claimed verified.
- Release metadata and retained recipe/mass/identity guards pass. Shipping resource decoder verifies 19 props, 12 stages, two lights, 51 contacts and exact bytes, and rejects nine malformed inputs. Install and source ZIP integrity and manifest/DLL consistency are checked.
- Public README/changelog explain the recovery and access limitations. Historical 0.11.1/0.11.2 changelog entries are retained. Source includes reproducible comparison tooling, exact validation limits and backed-up 0.11.0/0.11.2 save acceptance checks.
- One player install ZIP, no dimensioner. Source retained separately. No Valheim session or Thunderstore publication performed. Pre-1.0 public testing; multiplayer remains unverified and unsupported.
- No change to wagon weight was authorized or made. The discussed Cargo 100/Nomad 135 trial values and rolling-resistance ideas remain proposals only.

0.11.3 DLL SHA256: `3a0c643a635a5fb981d240b9d1249064ac36dde21ce41ffbab1b60bd5c3f27b9`.
Geometry SHA256: `656602a9254e1d830219c63b6ac5e32c6e6cf364628ac888cee045466b27ab9f`.

Next checks: fresh startup in a clean profile and the affected mod profile if available; both wagon inventories with counted transfers, exclusive access, save/reload and backed-up 0.11.2 saves; hitching/towing and driver changes. The tester's full log, game assembly and mod profile remain unavailable. Do not claim the exact conflict is reproduced or fixed, or that every multiplayer setup is approved.

Earlier notes below are historical context.

## 0.11.2 public testing build

Based on the saved delivered 0.11.1 source. The interrupted 0.11.2 working directory was unavailable after session recovery; the changes were reapplied and validated in `build-0.11.2`. One install ZIP, no dimensioner. No live Valheim test or Thunderstore publication. Pre-1.0; multiplayer remains unverified and unsupported.

- Revisited all six October 2 screenshots. Retained the earlier review of LogOutput(7).log and Mikey's log, with the recovery limitation recorded in the source's multiplayer-log review. Neither previously reviewed log showed the prior NullReferenceException or in-use refusals; Mikey's four RPC stacks belonged to DynamicMapMarkers. Biome, LoxChest shader and Hildir fallback warnings are not claimed fixed.
- Replaced non-fur whole-material snow whitening with translucent textured dusting, 4 mm above upward-facing triangles. Exact polygon cuts against the canopy shelter volume remove the rear triangular boundary pattern. Cabin surfaces expose with the cover removed; vertical table legs remain dry and map details show through. Roof-edge backing gets snow without changing the accepted tarp shape. Existing native-UV roof fur snow remains, with the same method extended to other rug surfaces. Shield remains exempt. Mountain/Deep North only.
- Remote healthy wagon roots and articulated parts now use one smoothed kinematic assembly path, capped 0.15-second position prediction and whole-assembly teleport reset. Dynamic physics and synchronized velocities return on authority handoff. Existing driver authority, root publishing, inventory protocol and exclusive passenger inventory sessions are retained. Real remote jitter improvement still needs game testing.
- Seat and cabin hover/action reach now share native eye-to-collider distance. Server validation allows a modest 0.25 m latency tolerance while retaining player identity, occupancy and safety guards. Nomad storage hover also respects its inventory access range.
- Preserved the accepted horizontal-spoke wraps. Rail hitches now fit the actual cross-section with rounded 26 mm centreline offset for 15 mm rope radius and 35 mm double-wrap spread. Returns are short with gentle sag. Wheel placement, sway and tarp remain unchanged.
- Lowered the structural keel's top from 2.26 to 1.84 m. Cargo standing contacts now follow the measured curved wood profile with a 3 mm normal offset. All visual bed/chassis geometry and cargo-stage collision hulls are retained.
- Both Vagon names use Wagon, while Hammer Piece names remain Cargo Wagon and Nomad Wagon. HUDCompass and cached-pin refresh remain an in-game integration check.
- Compilation and new tests pass: 281 shipping-DLL snow/membership assertions, 15 production remote-motion tests with engine doubles, nine actual reach-helper tests, 84 floor-contact samples and fitted rail clearance checks. Retained resource, 429-part geometry, inventory, lifecycle, controls, footing, native details, collision, buoyancy and config checks also pass. Resource contains 146 batches and 648,048 finite vertices. Public docs and in-game checklist updated.

Priority follow-up: Mikey's view during driving, stopping, turning and driver handoff; snow with cover up/down on both clients, especially front roof edge, rear sill, floor and map; prompt/action reach; boots meeting the Cargo floor; rail ties through sway; Wagon labels. Continue counted inventory, independent map saves, reconnect and save/reload tests on backed-up worlds with matching versions.

0.11.2 DLL SHA256: `07c515f17a9222be61fae2dea4fd700edd201c3b95c4199ac72b99a2e1d8c373`.

Earlier notes below are historical context.

## 0.11.1 public testing build

Based on the delivered 0.11.0 source in `build-0.11.0-release`, not the older experimental `build-0.11.0`. This revision is in `build-0.11.1`. One install ZIP, no dimensioner. Pre-1.0 public testing; multiplayer remains unverified and unsupported despite targeted multiplayer corrections. No Thunderstore publication or live Valheim test was performed.

- Reviewed the extended two-player `LogOutput(6).log` from 0.11.0. Found five repeated missing-renderer stacks in WearNTear.UpdateBiome and nine in-use inventory refusals. Wagon weather now refreshes renderer caches after visual construction/replacement, drops destroyed entries before biome updates and refreshes moving biome/heightmap references. Not every logged stack can conclusively be attributed to this mod. Existing LoxChest shader-property errors and the Hildir-model fallback warning are not claimed fixed.
- Both wagon inventories are public, with normal one-person-at-a-time editing. The user explicitly does not want simultaneous editors. A passenger can use storage while another player rides the attached lox. Inventory sessions no longer take physics ownership from the driver. Native inventory serialization and existing storage remain, with owner-side snapshot saves, sequence checks, acknowledgements/retries and expiring exclusive sessions. Matching mod versions are required.
- Inventory range now resolves the actual parent wagon contacts rather than only the original child container. Other ordinary chests retain vanilla behavior.
- Covered-interior snow is overridden every LateUpdate after MaterialMan. Removing the cover restores exposed snow in Mountain and Deep North; warmer biomes stay dry. Both native and fallback exterior shields are always exempt.
- Removed the separate canopy snow sheet. Snow now tints the actual six lox pelts and their tip shells using mesh slope in native UVs, keeping original alpha, normals, overlaps and rope compression. Approved tarp geometry and coverage are untouched.
- Replaced wheel-rim straps with rounded double wraps around the horizontal spokes beside the hub, curved returns and rounded hitches on the existing running rail. Wheel position, lean, permanent visibility and restrained cargo sway are unchanged. Return ends follow the wheel and fixed rail independently.
- Righting starts beyond approximately 40 degrees of lean, permits more residual movement/ground variation and tries small upward clearance adjustments. Only actual attached wagon occupants need to dismount, not unrelated nearby riders. Tighter shaft volumes leave their empty centre free. Detach, reach, significant-motion, solid-ground and actual obstruction checks remain.
- Compiled cleanly. Nineteen actual inventory-protocol assertions and 185 shipping-DLL assertions pass, alongside retained lifecycle, storage, controls, geometry/resource, native-member and collision checks. Independent hashes retain 429 prior parts. Wheel/fur clearance remains 8.1 cm at rest and 5.3 cm across tested full motion. Spoke-lashing and snow-coverage previews were inspected; native rendering and real multiplayer durability remain in-game checks.
- Public README/changelog, testing checklist, development notes, validation results and a privacy-conscious multiplayer-log review are included. Source is preserved separately from the single player install ZIP.

Next testing priorities: passenger edits while towing on both wagon types; one-editor lock and driver handoff; counted items after disconnect/rejoin and save/reload; host/client covered snow, uncovered snow and dry shield; spoke/rail rope contact through sway; righting on mild slopes without allowing actual obstructions. Back up worlds and characters. A dedicated-server session is separate from hosted-game acceptance. Continue native Hildir model/targeting and independent cartography persistence checks.

0.11.1 DLL SHA256: `e7d50425a02fd1411a28507d6e3d6cbeed1eb35862a6b889390217a419a5b4bb`.

Earlier notes below are historical context.

## 0.11.0 public testing build

Based on delivered 0.10.9, using `build-0.11.0-release` as the source directory. The older experimental `build-0.11.0` directory is not this release. Version 0.11.0 was explicitly requested. One install ZIP, no dimensioner; public singleplayer testing, pre-1.0, multiplayer unsupported. No Thunderstore publication or live Valheim session was performed.

- Reviewed both new exterior screenshots. Correct the native shield facing with a 180-degree local turn, retaining its position, size, lean and lashings.
- Move the spare wheel 32 cm outward and 8 cm lower, add a 7-degree hanging lean, and retain native size and permanent visibility. Do not change the tarp.
- Replace the squared wheel lashings with rounded lower-rim cradles, taut returns and complete fixed rail hitches.
- Give the wheel the same cosmetic motion as ordinary exterior cargo: limit 4.55 degrees, spring 32, damping 7.2, bob 0.013 and acceleration response 1.3. Returning ropes follow the wheel at one end and the stationary frame at the other. No new rigid body or forces.
- Shift all starboard exterior loads and attachments 16 cm aft, including the wheel and upper crate, excluding the shield. Port cargo stays unchanged.
- Reference checks verify exact tarp and shield authored placement, consistent load/tie shifts and positive wheel/fur clearance: 8.1 cm at rest, 5.3 cm at tested full sway/bob limits. Native fur shader loft still needs in-game inspection.
- Compilation, resource decoding, malformed-layout rejection, retained front/roof geometry, release metadata and the 97 retained snow/map/pelt checks pass. Side and close lashing previews were inspected. Public README/changelog and acceptance notes are updated.

Next checks: native outward shield face, wheel clearance and lean, rope contact throughout sway, and aft cargo spacing at full inventory. Continue the 0.10.9 snow, hitched access and map-persistence checks. DLL SHA256: `fa50d67ae31b52835e6b44dc7cc988271a4431687109f473e88863e4e9964bf6`.

Earlier notes below are historical context.

## 0.10.9 public testing build

Implemented and compiled for continued singleplayer testing. No Valheim session was run. Pre-1.0; multiplayer remains unverified and unsupported. Deliver one install ZIP, no dimensioner. No Thunderstore publication has been performed.

- Reviewed the extended 0.10.8 singleplayer log and six screenshots. No LoxWagon exception was found. Existing LoxChest shader-property errors and biome-transition warnings are not claimed fixed.
- Nomad snow is limited to Mountain and Deep North. A deployed tarp protects sheltered cabin surfaces while the roof and exposed surfaces receive snow. Tarp removal restores exposed snow behavior. Baked surfaces are split against the canopy footprint; native renderer bounds are an approximation requiring game review.
- Rear steps/Climb Aboard and alternate-use Lie Down work while hitched, subject to upright/occupancy/player guards. Boarding inherits wagon velocity. Sleeping retains stopping, unhitching and normal sleep conditions.
- A permanent native-sized spare wheel hangs on the starboard exterior with two retaining lashings. Both neighboring crates and their attachments move forward. Geometry checks preserve crate/wheel/barrel space.
- Rear roll and front skin UVs now include the native rug's pale irregular border, keeping wispy tips. The accepted front geometry, normals, eleven ties, roll placement and roof coverage remain. Roll-end detail is coarser and lower contrast.
- A permanent compact Hildir cartography table is fitted at the foot of the port bed, leaving the aisle and bed clear. Native MapTable/Switch behavior records via the red bowl and reads via the map. Map data uses the wagon save independently of inventory. Delayed Hildir assets retry, with an ordinary functional cartography model as fallback. No quest-reveal behavior is copied.
- Public README/changelog, source development notes and in-game acceptance checklist are updated. Recipes, health, storage, mass, lighting, workbench, cargo thresholds and saved controls remain unchanged.
- Validation passes: compilation, 97 shipping-DLL snow/map/pelt checks, exact resource decoding with nine corrupt-layout rejections, fixture clearances, retained front/roof geometry, all 25 loading states, 640 storage/menu/UV assertions, 22 controls, 18 footing assertions, 55 native-detail math checks, 60 real game member checks and collision/recovery regressions. Flat fixture previews and rolled-end pixel output were inspected.

Next testing priorities: snow transitions with both cover states and outside cold biomes; boarding/lying down while hitched; permanent wheel clearance at full load; native pale pelt borders; Hildir model extraction and precise bowl/map targeting; independent per-wagon map and inventory persistence through save/reload. Local tests do not establish native shaders, Unity lifecycle, PhysX or real save correctness.

0.10.9 DLL SHA256: `5d6df03dc9b65f4095f7f27b18a930f75e213ff14b2d0cf662559da49af9623c`.

The 0.10.8 notes below are retained as historical context, not the current build's task list.

## 0.10.8 public testing build

Focused corrections to the delivered 0.10.7 build. Implemented, compiled and checked locally; native rendering, physics/camera behavior and real save/reload still require Valheim. Pre-1.0, singleplayer testing only; multiplayer remains unverified and unsupported. Deliver one install ZIP and no dimensioner. Source is preserved separately for continued development. No Thunderstore publication has been performed.

| User feedback | 0.10.8 response |
| --- | --- |
| Front covering still poor; restore the last liked version | Restore the 0.10.5 body, backing, authored normals and eleven frame ties exactly. Retain cover-toggle collision fitted to that outline. Archived hashes verify the restoration. |
| Lox hide means the native rug, including wispy fur | Use native lox-rug body and tip materials on the front covering and rear roll, matching the main canopy. Add the missing tip layer to the small interior box hide. Keep the main roof's geometry and approximately 70% dominant skin. |
| Coiled rope clips the port fabric roll | Remove the decorative coil entirely; retain the roll's supporting ties and staging. |
| Rear roll should not have fabric hanging off it | Remove the loose flap. Wrap the cylindrical exterior with a native fur body and radial tip shell, compressed beneath all three lashings. Leave the end discs exposed. Preserve fitted roll position, sizing and swing. |
| Rolled fabric ends should look rolled | Both rear entrance and port cargo roll ends use an original layered hide/cloth spiral texture, separate from the fur wrap. |
| Floorboards and rear steps repeat the same uniform texture | Use distinct native basic-floor plank regions, six restrained tone variants and stable per-board crop/direction variation. Each board uses one continuous sample instead of repeating a short tile. Geometry stays unchanged. |
| Divider boards need the same texture improvement | Apply the same native plank treatment to all divider boards and posts. Preserve the accepted workbench. |
| Righting needs slightly more forgiving conditions | Modestly relax qualifying lean, residual speed, surface relief and static contact tolerances. Keep validated ownership/reach, detached hitch, nearby-rider dismount, solid footing and body/shaft obstruction checks. Rigid reset behavior is unchanged. |

## Preserved accepted work and earlier requirements

- Approved v9 frame and skinny-beam positions, tight lashings, rear-roll centre, three roll slings and exposed central-beam hitch.
- Core Wood main arches; Fine Wood skinny beams and banner extension. Rear lantern hangs from rope.
- Native banner at the pole tip, trimmed upper attachment band, gravity and wind. Retain 0.10.7 extraction/cycling fixes and saved None option.
- Native spice-rack strands, each with its own cord-root sway and no upper bridle. Approximate equal spacing across one middle port beam bay; inventory stages at 5/13/24 occupied slots.
- Accepted workbench texture and broad planks, plain muted book covers, native-sized shield and corrected hanging rotation. Defer workbench clutter.
- No exterior crate furs or oval placeholder bags. Exterior cargo retains approximately 30% increased sway and fixed frame rope anchors.
- Bed is a floor-reaching boarded platform, 0.20 m longer at the foot and 0.04 m wider. Grey/off-white mattress/pillow, five rotated overlapping wolf skins and unchanged sleep-head anchor.
- Upright bedside tankard, narrower rear inventory chest and fitted rear returns/furniture cuts that preserve the stock curved cargo tub and chassis.
- Warm orange lanterns, broader cabin illumination, independent saved switches and lantern-housing shadow suppression.
- Front passenger bench contact and switchable roof/front-cover contacts. Rear entrance remains open.
- Wagon Inventory label, native 24-slot Nomad storage and unchanged 32-slot Cargo storage. Legacy conversion/overflow handling remains removed.
- Nomad recipe: 120 Fine Wood, 80 Core Wood, 160 Iron Nails, 8 Barrel Hoops, 24 Lox Pelts, 24 Linen Thread. Cargo recipe unchanged.
- Nomad adds 35 to configured empty chassis mass: default 100 versus Cargo 65. Health, cargo weight scaling, hitch, wheel/chassis behavior and current saved customization keys are retained.
- Idle-footing correction, camp/workbench/bed interactions, shelter/comfort, rear boarding and normal save paths remain unchanged.

## Evidence and release verification

Current feedback screenshots: `image(20260930-235751).png` (rear roll) and `image(20260930-235917).png` (repeated floor grain). `LogOutput(2).log` confirms 0.10.7 and has no banner/spice extraction warnings. No unrelated LoxChest shader-property errors are claimed fixed.

0.10.8 compiles without warnings/errors. The shipping resource decoder matches every field and rejects nine malformed layouts. Checks pass for the exact archived front geometry, unchanged roof, 22 individually varied plank samples, six wood variants, paired fur shells, both roll ends, 25 load states, retained controls, collision volumes, recovery guards, 55 native-detail math cases and release metadata. Flat geometry previews and the production rolled-end texture were inspected. Local checks do not validate native shader output, GPU asset extraction or PhysX.

The source archive contains `validation/RESULTS.md` and `TESTING.md` with precise limits and in-game acceptance checks. Public README/changelog describe 0.10.8. Next feedback should prioritize native fur appearance, front-cover silhouette, plank repetition, exposed roll ends and righting on mildly uneven ground, while continuing camera/footing and real save checks.
