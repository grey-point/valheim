# Ninefold Gate 0.1.6

Model 21 local test build.  Compiled and checked offline.  In-game verification is pending.

## Install

With BepInExPack Valheim installed, import this ZIP as a local mod in r2modman, or copy `plugins/NinefoldGate/NinefoldGate.dll` into `Valheim/BepInEx/plugins/NinefoldGate/`. Remove an older NinefoldGate DLL if present. The mesh and rune masks are embedded in the DLL; no separate asset files are needed.

For an upgrade, fully exit Valheim, replace the old version and restart. The prefab name is unchanged, so any previously placed gate that was saved uses the new model on world reload. It is not necessary to dismantle it to apply the update.

Only the DLL is needed to play.  Test in a spare world.  Check visibility after reloading, then tag two gates alike and travel both ways.

Find **Ninefold Gate** in the Hammer menu, in the same category as the Stone Portal. It uses the Stone Portal icon for this test.

- Test recipe: **1 Stone**, recovered on dismantling.
- The vanilla Stone Portal crafting-station requirement is retained.
- Prefab: `greypoint_NinefoldGate`.
- Install the same version on every multiplayer client and the server.

## Behavior

The mod clones `portal_stone` and keeps its tagging, linking, item restrictions, world-modifier checks, ownership, network behavior, health and build requirements. Ninefold is added to the game's native portal index, so its tags can link to another Ninefold Gate or a vanilla portal.

The current game's two visual rules remain separate: frame runes fade according to the portal's connection state; proximity and teleport eligibility activate the portal effect. Ninefold uses the native frame-rune fade directly. It adds no separate proximity timer, dialing sequence or connection system.

The existing portal effect is repositioned and scaled for the larger opening. Its particle-emitter shape is measured without relying on uninitialized particle-renderer bounds. If the emitter cannot be measured, the log reports the fallback fit.

The trigger is adapted to the larger doorway. Arrival at a Ninefold Gate is moved onto the raised approach, preventing the vanilla one-meter-high arrival point from placing a player inside the foundation. Arrivals at ordinary portals are unchanged.

## Visual changes

- All structural stone, including the ring and keystones, uses real vanilla masonry material rather than the Stone Portal's metal material.
- Individual stones retain independently baked texture coordinates before being combined for performance.
- Model 21 uses 30,048 triangles and retains the 6.76 m opening.
- The dial stays stationary and slightly darker than the main stonework.
- Nine keystone faces and the dial face carry the rune marks directly in their material textures. There are no raised rune strips, floating scorch plates or stacked decal shells.
- Rune textures are composed at runtime from the game's own stone texture. Black marks, softly feathered soot and an irregular narrow emission mask follow the exact stone triangles, including their warp.
- All game textures, shaders and the portal animation are obtained from the installed game. No Iron Gate texture files are bundled.

## Visibility check

After replacing the old DLL, reload the world and check the previously placed gate, then select Ninefold Gate in the Hammer. Both the placed model and the placement preview should show the stonework. The log identifies version 0.1.6 and prints `Ninefold visibility` lines with renderer counts, camera-layer coverage, mesh bounds, vertex colors and network state. These lines describe rendering prerequisites; they do not prove that a pixel reached the screen.

If the model remains invisible, send the new `LogOutput.log` and one screenshot of the placement preview. Version 0.1.4 did not collect the needed per-instance rendering information.

## Portal checks

1. Place two Ninefold Gates on level ground and give them the same unique tag.
2. Check front, side and rear stone rendering, the stairs and the top sill.
3. Inspect a keystone rune and the dial both disconnected and connected.
4. Approach and leave the connected gate. Check that the native effect fills the opening and fades normally.
5. Walk through in both directions carrying ore, then test a link with a vanilla Stone Portal.
6. Save, quit and reload. Check the piece, tag and connection survive.
7. If using multiplayer, confirm appearance, placement and travel from a second client.

For feedback, provide the BepInEx `LogOutput.log` plus a front view with the portal active and close-ups of an unlit and lit rune. The log reports material selection, geometry loading and portal-effect fit.

## Optional visual settings

`BepInEx/config/greypoint.ninefoldgate.cfg` is created on first launch.

- `RuneIntensity`: default 1.65. Changes brightness while retaining the native fade and deep orange-red color.
- `PortalEffectScale`: default 0, automatic fitting. A positive value overrides the uniform effect scale. Restart the game after changing it.

