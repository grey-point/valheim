# LoxWagon

LoxWagon turns Haldor's merchant wagon into a buildable, functional expedition wagon drawn by a tamed lox.

This is an **alpha/test release**. The core wagon, articulated chassis, cargo storage, visible load stages, lox-hide cover, and passenger seats are implemented, but multiplayer ownership handoff and hitch restoration after reload are still being tested.

## Features

- Uses the vanilla Haldor merchant wagon design at runtime. No Iron Gate game assets are distributed with the mod.
- Hitch to a **tamed Lox** and drive by riding the lox with its normal saddle.
- **32-slot cargo hold** arranged as an 8 x 4 inventory.
- Four physical wheels with an articulated front assembly:
  - approximately +/-32 degrees of steering yaw
  - approximately +/-18 degrees of front pitch articulation
  - rear chassis remains stable with roll locked
- Visible cargo stages that fill the wagon as inventory occupancy increases.
- At 31-32 occupied slots, the load receives a taut **lox-hide cargo cover** with lashings.
- Two forward-facing passenger seats on the front bench.
- Cargo mass affects wagon handling while remaining tuned for lox hauling.
- Uses normal Valheim piece durability, repair, destruction, storage, and networking systems where possible.

## Requirements

- Valheim 1.0.16
- BepInExPack Valheim 5.4.2351
- Jotunn 2.30.2

When installed through r2modman or Thunderstore Mod Manager, required dependencies are declared in the package manifest and should install automatically.

## Installation

### r2modman / Thunderstore Mod Manager

Install **LoxWagon** from the Valheim community once the package is published.

For local testing before the listing propagates, import this ZIP as a local mod in the mod manager.

### Manual

Install BepInExPack Valheim and Jotunn, then place `LoxWagon.dll` under your Valheim `BepInEx/plugins` folder.

Keep only one copy of `LoxWagon.dll` installed.

## 0.6.1 configuration

LoxWagon currently exposes the following BepInEx settings:

| Section | Setting | Recommended 0.6.1 value | Purpose |
| --- | --- | ---: | --- |
| Diagnostics | `HumanPullTest` | `false` | Diagnostic only. Normal wagon use is lox-only. |
| Diagnostics | `ArticulatedChassisTest` | `true` | Enables the current four-wheel articulated chassis. Restart after changing. |
| Wagon | `BaseChassisMass` | `65` | Empty chassis mass. |
| Wagon | `CargoMassScale` | `0.10` | Multiplier applied to cargo weight contribution. |

**Important:** in the 0.6.1 DLL, `ArticulatedChassisTest` still defaults to `false`. For the intended current wagon behavior, set it to `true` after the config is generated and use matching values on all participating peers.

## Build recipe

Build with the Hammer. No crafting station is required.

- 40 Fine Wood
- 20 Iron Nails
- 10 Black Metal
- 10 Lox Pelt
- 10 Linen Thread
- 10 Tar

All materials are recoverable when the wagon is dismantled normally.

## Using the wagon

1. Build the wagon with the Hammer.
2. Bring a tamed lox to the front shafts.
3. Aim at the hitch interaction and press Use to attach the lox.
4. Mount the lox using its normal saddle and ride normally. The wagon follows behind it.
5. Access storage from the wagon's cargo interaction areas.
6. Use either front bench position as a passenger seat.
7. Interact with the hitch again to detach the lox.

The wagon cannot be hand-pulled during normal use.

## Cargo visuals

The visible cargo is cosmetic and follows inventory occupancy rather than individual item type. As the inventory fills, additional crates and barrels appear in the bed. The fully loaded stage appears at 31-32 occupied slots and adds the lox-hide cover.

Cargo props do not add independent colliders. Physical weight is derived from the actual inventory through the wagon mass system.

## Multiplayer status

For multiplayer testing, install the **same LoxWagon version and matching configuration on the server and every client**.

The wagon uses a networked root object and synchronizes the articulated child chassis through the wagon's ZDO rather than creating a separate network object for every wheel.

The following multiplayer cases still need broader validation in 0.6.1:

- ownership handoff while the wagon is hitched
- client disconnect/reconnect while attached
- hitch restoration after a server restart or world reload
- simultaneous claims on the same passenger seat under latency

Back up valuable worlds before using an alpha build on a persistent server.

## Compatibility

LoxWagon contains compatibility guards intended to keep BeastsOfBurden from taking over this custom wagon while leaving ordinary carts alone. BeastsOfBurden is not required.

HUDCompass is not required. The wagon identifies itself as `Wagon` through the normal `Vagon` component.

## 0.6.1 notes

- Raised the front sitting board to better meet the passenger pose while retaining the lower foot platform.
- Unified both passenger interaction labels to `Seat`.
- Removed the pale canvas edge strips from the fully loaded cover.
- Added a runtime lox-rug surface pass over the accepted taut cover, while retaining the opaque backing if fur construction fails.
- Preserved the accepted articulated chassis, cargo arrangement, mass tuning, and seat attachment coordinates.

See `CHANGELOG.md` for the development history included with this package.

## Development disclosure

Significant portions of LoxWagon's code, debugging workflow, validation tooling, and documentation were developed with assistance from OpenAI ChatGPT. When publishing on Thunderstore, the package should be categorized accordingly under **AI Generated**.
