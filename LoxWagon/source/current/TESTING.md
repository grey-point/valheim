# LoxWagon 0.12.1 checks

Use matching versions on the server and clients.  Confirm the startup log lists one copy of LoxWagon 0.12.1.

## Cargo Wagon

- Fill 32 slots and face the back corner.  Watch the crates in shadow with the camera still and while walking around the wagon.
- Sit on the rear seat and check shoulder and head clearance.  Look for the two large barrels and a clear space above the nearer barrel head.
- Unload to 30, 25, 19 and 12 occupied slots, then refill.  Check that one rope set follows the exposed cargo at each tied stage and the hide returns at 31.

## Mounts

- On each wagon, try a tamed rideable animal with and without its saddle, then equip the saddle and ride.  Wild animals, ordinary pets and players should be ignored in default mode.
- Put two eligible mounts near the shafts.  Check that the nearest hitch point wins.  Switch mounts, then hitch a lox again.
- Check the rope ends, turns, slopes, stopping and unhitching, empty and loaded.  Walk the animal back against the wagon after detaching to check collision restoration.
- Change riders between clients, travel out of range and back, then reload a hitched wagon.  Check for one active hitch, correct rope height on both clients and no changes in the inventory.
- With AllowHumanPulling enabled, check the separate player pulling controls.

## Recovery acceptance

1. Start a clean profile with the required dependencies and 0.12.1. Confirm successful startup and both wagon recipes. Repeat with the affected server's normal mod profile when available. The later ownership-display error must be absent; report any other patch exception separately.
2. On a backed-up 0.11.0 world, open both wagon types, move full and partial stacks, rearrange slots, use Take All and Stack All, then close and reopen. Count items in the character and wagon before and after. Repeat after save, quit and reload.
3. Repeat the saved-item checks on a backed-up 0.11.2 world. Check independent map data, damage, cover, banner and lantern choices. No conversion is expected, but upgrade persistence has not been exercised locally.
4. With an unhitched wagon, have two players take turns opening storage. Only one should edit at a time. Repeat with a player who did not construct the wagon; respect native ward/privacy checks.
5. Compare inventory access while hitched with 0.11.0 under the same conditions. Existing restrictions are expected. Stop and unhitch if access is refused. No new blanket unhitch rule is added, and non-owner editing while another player drives is not supplied by a custom protocol.
6. Check hitching, towing, stopping, driver changes, remote passenger motion, disconnect/reconnect, flotation, recovery and saved wagons. Verify no extra DLL remains from 0.11.2.

## Deferred changes

Snow eligibility, righting, remote motion, interaction reach, Cargo floor collision and HUD naming use their 0.11.0 implementations. Do not treat the 0.11.1/0.11.2 acceptance expectations as claims for this release.

## Visual checks

- Empty and refill Cargo across 40%, 60%, 80% and 95%.  Check for exactly one rope set above the load, then the full cover.  Reopen a saved wagon at partial fill.
- Check the fitted bench, turning wheels and steering shafts on both wagons.  The bands should track each wheel with no lateral wobble.
- Check step shoes, shelf props, bedding and the lantern beam with the cover up and down.  Check the fur tips and pressed leather at the four rope stations.


- Check that the shield front faces outward while its position and lean remain unchanged.
- Inspect the wheel's clearance from the fitted tarp at rest, on slopes, and through turns/braking/bumps. It should hang slightly outward and lower and retain native wheel size.
- Inspect both spoke wraps, the returning ropes and fixed rail hitches. Wheel-end ropes must follow its sway without detaching or stretching conspicuously.
- Compare wheel motion with the other exterior cargo. It should have matching restrained jiggle and settle cleanly, without adding physical forces to the wagon.
- Check the 16 cm aft shift of starboard loads and lashings at every fill level, including the upper crate. Inspect wheel/barrel/crate/shield clearance. Shield position and port cargo remain unchanged.

## Continuing 0.10.9 acceptance checks

1. **Covered snow:** in the Mountains and Deep North, deploy the cover. Snow should appear on the upper canopy and exposed surfaces, not the protected cabin. Check empty and full inventory.
2. **Snow transitions:** remove the cover in both cold biomes. Exposed cabin surfaces should regain snow. Restore the cover, travel to another biome, and reload each state. Check that snow does not remain stuck on protected surfaces or follow the wagon into other biomes.
3. **Hitched boarding:** with a lox attached, use the steps and Climb Aboard. Test standing, slow travel and turning. Boarding should inherit wagon velocity without an immediate kick. An overturned wagon, an already attached player and encumbrance should still block boarding.
4. **Hitched bed:** alternate place + Use should lie down while hitched and remain attached during travel. Dismount into the aisle. Ordinary Use should still require stopping and unhitching before sleep, followed by normal sleep conditions. Lying down must not skip the night or change the respawn point.
5. **Spare wheel:** inspect the permanent starboard wheel at 0, 17, 19 and 24 occupied slots. It should match the wagon wheel diameter and have two retaining lashings. Both neighboring crates and their attachments should be forward of it. Check barrel, wheel, crate and chassis clearance at rest and while towing.
6. **Cartography appearance:** inspect Hildir's compact table at the foot of the port bed. Legs should reach the floor without penetrating the stock tub. The aisle, bed exit and rear provisions must remain accessible. It must not depend on inventory fill. If an ordinary cartography table remains instead, report the asset warning.
7. **Cartography function:** aim at the red ink bowl to record, and elsewhere on the map to read. Verify normal prompts, no-data and already-synced messages. Save, quit and reload; confirm both map and inventory persist. Test two wagons for independent map storage. A second character can verify reading discoveries absent from that character's map. Check ward restrictions. Hildir quest-location reveal behavior must not appear.
8. **Pelt edges:** inspect the rear roll's cylindrical ends and the full front-skin perimeter. Both should show the native pale border and wispy tips, not a painted stripe or dark center crop. Keep exposed roll-end discs, compressed rope seats and no trailing flap. Compare the front outline and eleven ties with the accepted version.
9. **Rolled ends:** inspect both rear and port cargo rolls. Spirals should stay readable but use coarser, quieter detail than 0.10.8.

## Retained behavior

- Check workbench texture, varied floor/step/divider grain, fitted rear corners, plain books, upright cup, platform bed, overlapping wolf skins and warm independent lanterns.
- Cycle all banner styles and None; check contact, gravity, wind and saved state. Check independent spice strands at 5, 13 and 24 occupied slots.
- Check idle footing, camera/cover collision, front seat collision, shelter, comfort, workbench crafting/repair/upgrades and the open rear entrance.
- Confirm 24 Nomad slots, 32 Cargo slots, unchanged recipes and default empty masses of 100 and 65. Check inventory save/reload, hitching, towing, flotation, repair and destruction.
- Test righting both variants on mildly uneven ground. Riders, a hitched puller, unsafe ground and body/shaft obstructions must still prevent recovery. Inventory and health must be preserved.

Report the version, reproduction steps, screenshots and BepInEx/LogOutput.log. No dimensioner is delivered.
