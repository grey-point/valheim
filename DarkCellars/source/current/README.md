# DarkCellars

**0.1.1-alpha | by greypoint | client-side test build**

DarkCellars reduces outdoor ambient light and sun/moon illumination while you are in an enclosed lower-level room. Torches, candles, fireplaces, lanterns, and other local light sources keep their existing settings.

At full strength, the default target is **45% of the active environment's night ambient light and zero sun/moon directional intensity**. This is darker than vanilla night.

## Installation

Requires BepInExPack Valheim. Built against Valheim **1.0.16**, Unity **6000.0.75f1** references, and **BepInEx 5.4.23.5**.

- **Mod manager:** import the local ZIP into your Valheim profile.
- **Manual:** copy the archive's `BepInEx` folder into your Valheim installation. The resulting plugin path must be `BepInEx/plugins/DarkCellars/DarkCellars.dll`.
- Install on each player's client that should use the effect. The dedicated server does not need it.
- Keep only one copy of `DarkCellars.dll` in the active profile.

Start the game once to create `BepInEx/config/greypoint.darkcellars.cfg`.

## First test

Stand in a basement at midday with the same lamps burning, then press **F8** to cycle:

| Mode | Behavior |
| --- | --- |
| Auto | The geometry detector controls the effect. |
| Vanilla | DarkCellars contributes no lighting adjustment. |
| Night Equivalent | Forces night ambient and directional-light values for comparison. |
| Full DarkCellar | Forces the darker cellar profile, bypassing detection. |

From the default Auto mode, one press selects Vanilla, two select Night Equivalent, three select Full DarkCellar, and four return to Auto. Allow about one second after each press for the fade to finish.

**F9** toggles the diagnostic overlay and writes the current readings to the BepInEx log. Controls can be reassigned in the config. Hotkeys are ignored while typing in chat, the console, or text-entry dialogs.

The master `Enabled` setting also disables forced modes. Logout, death, teleporting, vanilla dungeon entry, cutscenes, and free-camera mode clear the effect and return the override to Auto.

## Automatic detection

Auto combines overhead sky occlusion, vanilla shelter/cover, structural layers above the player, and surrounding terrain elevation. It uses 13 upward sky rays, five nearby vertical structural probes, and 16 read-only terrain-height samples every 0.25 seconds by default.

Multiple colliders belonging to one piece and nearby hits belonging to the same structural level are grouped. Moving objects and characters are excluded; trees and natural rocks do not count as structural storeys. Long horizontal corridors are not treated as daylight openings.

**Detection remains experimental.** A fully enclosed room beneath several above-ground stories can look like a basement to these probes. A nearby hillside can also provide misleading depth evidence. Modded structures on unusual layers, non-supporting pieces, ceilings beyond the scan distance, or unusual roof geometry may be missed. Use the overlay to report these cases.

## Configuration

| Setting | Default | Purpose |
| --- | --- | --- |
| Enabled | true | Master switch. |
| AmbientNightMultiplier | 0.45 | Night ambient RGB retained at full strength. Lower is darker. |
| CelestialLightMultiplier | 0.00 | Night directional intensity retained at full strength. |
| FadeInSeconds / FadeOutSeconds | 0.75 / 0.60 | Full-range transition times. |
| DetectionInterval | 0.25 | Seconds between scans. |
| ScanDistance | 18 | Upward probe range in metres. |
| TerrainSampleRadius | 8 | Surrounding terrain sample radius in metres. |
| ActivationThreshold / FullStrengthThreshold | 0.62 / 0.82 | Detector score range mapped to 0–100% cellar effect. |
| RequireShelter | true | Require the game's shelter state in Auto. |

After editing the config manually, restart the game. A compatible in-game configuration manager can also change the values.

## Scope and limits

- No terrain edits, world generation changes, custom prefabs, networking, ZDO writes, or world-save data.
- Shared environment definitions stay intact: the lighting patch uses a temporary copy of the eight relevant color/intensity fields.
- Fog, weather, audio, time, shelter mechanics, exposure/post-processing settings, and local light settings are unchanged.
- This adjusts environment lighting for the **whole local view while active**. Exterior objects seen through a doorway can also look darker. It is not a spatial light-occlusion renderer.
- Night Equivalent uses night lighting values; it does not move the moon, change fog, or reproduce every nighttime visual effect.
- Other mods that change environment lighting or exposure may alter the result. Compatibility with a full mod stack needs in-game testing.

Compilation completed with warnings treated as errors. The compiled plugin passed 29 non-Unity regression checks. No in-game visual, physics, performance, or multiplayer test has been performed for this alpha. See `TESTING.md` for the short acceptance pass.

To remove the mod, close the game and remove `DarkCellars.dll` from the active profile. No world conversion is involved.
