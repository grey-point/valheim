# First in-game test

## 1. Establish the visual target

In the basement storeroom at midday, keep the current lamps burning and the camera still.

1. Press F9 to show diagnostics.
2. Press F8 once for **Vanilla**. Wait one second and capture a screenshot.
3. Press F8 again for **Night Equivalent**. Wait one second and capture the same view.
4. Press F8 again for **Full DarkCellar**. Wait one second and capture the same view.

The third image should have much less environmental fill and no directional sun/moon light. Lamp settings are unchanged, although surfaces under lamps will lose their additional daylight contribution. If the full profile is too bright or dark, adjust `AmbientNightMultiplier` before changing detector thresholds.

Repeat in the hallway if the storeroom comparison looks right.

## 2. Check Auto

Press F8 again to return to **Auto**. With F9 visible, check:

- Storeroom and basement hallway: strong or full cellar factor.
- Stairs/open roof: gradual reduction in the effect as visible sky increases.
- Ground floor, upper floor, porch, and outside: normally zero.
- An ordinary ground-floor room beneath another storey: specifically check for the known structural false positive.

Report the screenshot with the mode, Auto target, applied factors, raw score, layers, sky, and terrain readings visible. Forced modes intentionally ignore the Auto target.

## 3. Check recovery

- Walk from the cellar into open daylight, including while it is nighttime.
- Portal out, die/respawn, and log out/rejoin: no stale forced darkness should carry over.
- Enter a vanilla dungeon: DarkCellars should report `Vanilla dungeon` and stop contributing.
- Toggle the master Enabled setting off: return to normal lighting even if Full DarkCellar was selected.
- If anything fails, send the BepInEx `LogOutput.log` and the affected screenshot.

The scene cannot be rendered or physics-tested outside Valheim. Compilation and the included regression checks are not substitutes for this pass.
