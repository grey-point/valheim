# Changelog

## 0.1.1-alpha

- First compiled test package, targeting the supplied Valheim 1.0.16 and BepInEx 5.4.23.5 assemblies.
- Corrected the private `EnvMan.SetEnv` patch target and the terrain-height method's `out` parameter.
- Replaced shared environment mutation with a per-call lighting copy. Restores the method argument on both normal and exceptional exits.
- Fixed celestial-light scaling so the configured fraction is applied once.
- Added smooth transitions between the forced night and cellar profiles.
- Made the master switch take precedence over forced modes.
- Excluded vanilla dungeons and headless servers; clears stale effects on player/session transitions.
- Added five-column structural sampling, per-piece collider deduplication, broader level grouping, and moving-object/character filtering.
- Made optional shelter gating work as configured and added fail-soft error handling.
- Added a visible mode banner and clearer diagnostic readings.
- Passed 29 compiled-code regression checks. In-game acceptance remains pending.

## 0.1.0-alpha

- Initial source prototype with geometry-based detection, night-derived cellar lighting, and F8/F9 test controls.
- Source-only release; no compiled game test.
