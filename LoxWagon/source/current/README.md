# LoxWagon

Hitch a tamed lox or another rideable mount to a **Cargo Wagon** for heavy loads or a **Nomad Wagon** for a furnished cabin on the road.

**Supports singleplayer and multiplayer.**  For multiplayer, install the same version on the server and every player’s client.

| | Cargo Wagon | Nomad Wagon |
| --- | --- | --- |
| Storage | 32 slots, 8 × 4 | 24 slots, 6 × 4 |
| Maximum health | 1,200 | 3,600 |
| Default empty mass | 65 | 100 |
| Passenger seats | Two front, one rear | Two front |
| Equipment | Visible crates, barrels and a full-load hide cover | Covered cabin, bed, workbench, cartography table, lanterns and spare wheel |

Both wagons have an articulated four-wheel chassis, configurable cargo weight and optional flotation. Their visible cargo changes with the number of occupied inventory slots.

The Cargo Wagon automatically covers its load with a hide at 31 or 32 occupied slots. On the Nomad Wagon, you control the cover with the rolled hide above the rear steps, even when the wagon is empty.

## Inventory access

Only one player can open a wagon at a time. If another player controls the hitched mount and the inventory closes or won't open, stop and unhitch the mount before trying again.

## Installation

Install with Thunderstore Mod Manager or r2modman, including these dependencies:

- BepInExPack Valheim 5.4.2351
- Jötunn 2.30.2

For a manual installation, install the dependencies and place `LoxWagon.dll` in `Valheim/BepInEx/plugins/`. Keep only one copy of the DLL installed. Launch the game once to create `BepInEx/config/greypoint.loxwagon.cfg`.

## Building a wagon

Both **Cargo Wagon** and **Nomad Wagon** appear in the Hammer menu. Neither requires a crafting station. Construction materials are recoverable through normal dismantling.

| Material | Cargo Wagon | Nomad Wagon |
| --- | ---: | ---: |
| Fine Wood | 80 | 120 |
| Core Wood | 30 | 80 |
| Iron Nails | 80 | 160 |
| Barrel Hoops | 4 | 8 |
| Lox Pelts | 16 | 24 |
| Linen Thread | 8 | 24 |

## Hitching and riding

1. Bring a tamed, rideable animal between the shafts.  You can hitch it before equipping its saddle.
2. Aim at either wooden shaft or the central hitch and press **Use** to hitch the nearest eligible mount.
3. Equip the animal’s usual saddle and ride as normal.
4. Use a shaft or the central hitch again to detach.

If several mounts are nearby, the wagon chooses the one closest to the hitch.  The harness adjusts to the mount’s size.  Pulling strength varies by mount.

Passengers can use the bench seats. To enter the upright Nomad cabin, jump onto the rear steps or use **Climb aboard**. Unhitching is not required.

If a wagon overturns, detach the puller and have passengers dismount. Aim at the wagon and follow **Right wagon**, using alternate place + Use, normally **Left Shift + E**. Recovery needs enough space and reasonably level, solid ground. It preserves cargo and damage and leaves the wagon detached.

## Using the Nomad Wagon

- **Inventory:** use the wooden chest just inside the rear opening on the workbench side. It opens the wagon's single 24-slot hold.
- **Workbench:** craft, repair and build within its normal station range. Nearby workbench upgrades can improve it.
- **Bed:** stop and unhitch, then use the bed to sleep. Alternate place + Use lets you lie down while hitched without skipping the night. Normal night, fire, enemy and wetness checks apply to sleeping. Your respawn point stays unchanged.
- **Cartography:** use the red ink bowl to record discoveries, or the map to read shared discoveries. Map data is saved separately for each wagon, independently of its inventory.
- **Lanterns:** turn the interior and rear lanterns on or off independently. They need no fuel and do not provide campfire heat.
- **Cover:** use the rolled hide over the rear opening to lower or raise the roof and front hide together.
- **Banner:** use the end of the upper pole on the right to cycle through native banners and **None**. The pole extension appears with a banner.

Lantern, cover and banner choices are saved per wagon. The upright covered cabin supplies shelter and a minimum of **comfort 5**, preserving higher comfort from nearby objects. Normal resting requirements still apply. Lowering the cover removes this shelter and lets you pass through the roof and front opening.

The cabin stays furnished when the hold is empty. Books and supplies appear as you load the wagon.  Hanging herbs appear at 5, 13 and 24 occupied slots. A single item counts the same as a full stack for these decorations.

## Configuration

Close the game before editing `BepInEx/config/greypoint.loxwagon.cfg`, then restart. These settings apply to both wagons. Existing configuration values are retained when updating.

| Setting under `[Wagon]` | Default | Effect |
| --- | --- | --- |
| `AllowHumanPulling` | `false` | Enables player pulling at the hitch. |
| `BaseChassisMass` | `65` | Cargo empty mass, clamped to 30–200. The furnished Nomad adds 35. |
| `CargoMassScale` | `0.30` | Mass added per unit of inventory weight, clamped to 0–1. |
| `FloatOnWater` | `true` | Enables buoyancy, with the wheels and axles underwater. |

Total mass is the empty mass plus `inventory weight × CargoMassScale`. With the defaults, 1,000 inventory weight produces a total mass of 365 for the Cargo Wagon and 400 for the Nomad. Heavier loads are harder to pull.

Flotation provides buoyancy only; the wagon has no sailing controls or boat propulsion. Set `FloatOnWater` to `false` to disable it.

## Updating and reporting problems

Close Valheim and back up your world before updating. If you have an older Nomad Wagon with **32 slots**, empty it before upgrading. The current cabin has room for 24 slots.

If something goes wrong, include your LoxWagon version, what you were doing and `BepInEx/LogOutput.log` in your report. For visual issues, include a screenshot.

Collision shapes follow the main structure. Small details such as fur edges may extend beyond them.

BeastsOfBurden and HUDCompass are optional.

## Credits

LoxWagon uses Valheim's models and materials at runtime. No game assemblies or textures are distributed.

Developed with assistance from OpenAI ChatGPT in programming, debugging and documentation.
