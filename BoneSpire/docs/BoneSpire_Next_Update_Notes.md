# Bone Spire 0.1.6

Version 0.1.6 updates both spires' appearance, storage, protection, and artwork.  It builds on the supplied 0.1.5 source.  Lighting fixtures and lighting gameplay remain unchanged.

## Appearance

- The Greater is approximately 20m tall.  Its covering accumulates from the base upward, leaving the unfilled upper framework exposed.
- The Greater retains exactly the original skull-to-other-bone count ratio: 695 skulls to 2,079 other bones.  The taller model contains 1,390 skulls and 4,158 other bones, with individual bone and skull dimensions preserved.
- Both spires reuse native Core Wood geometry, materials, UV coordinates, and detail levels with slender cross-sections.  Cross-section fitting measures the full radial vertex envelope, with conservative bounds for unreadable meshes, so diagonal knots cannot exceed the intended pole radius.  Greater outer posts, internal supports, braces, and projecting arms have individually sized cross-sections.
- The Lesser begins with an exposed 4m pole and extends to 8m and 12m.  Pole extensions follow the rising bone covering, with growth reversing on withdrawal.
- Lesser covering uses staggered vertical bones, smaller inner bones, fitted lashings, and varied endpoints.  Three arrangements and a position-derived rotation give placed spires consistent variation after reload.
- Conservative capsule checks find more than 8mm between neighboring Lesser bones and more than 5mm between the innermost bone envelopes and the normalized timber envelope.  All mesh detail levels retain closed surfaces and complete bones.
- The film stills and Kieran Belshaw exterior, aerial, overhead, spire, and wide-view references establish the slender forest proportions, dense bone covering, uneven crowns, and tapered central monument.  The Greater's existing mixed-bone composition takes precedence over the references' skull-dominant surfaces.

## Storage and protection

| Rule | Greater | Lesser |
|---|---|---|
| Storage | 8 columns × 4 rows | 3 columns × 2 rows |
| Standard capacity | 1,600 Bone Fragments | 300 Bone Fragments |
| Height | Approximately 20m | 4m, 8m, or 12m |
| Independent radius | 10m empty to 100m full | None |
| Contribution | Receives nearby Lesser bonuses | 0m empty to +5m full |

A Greater's base radius is 10m plus 90m multiplied by its fill fraction.  Each Lesser adds 5m multiplied by its own fill fraction.  The linking distance is fixed at 100m horizontally, independent of current protection.  A Lesser may contribute to multiple Greaters within range.  There is no combined contribution cap.  Excess legacy bones cannot increase a Lesser's contribution beyond 5m.

Capacities and fill fractions follow the active Bone Fragment stack size.  Old inventory layouts and subsequent recovery layouts remain readable during loading.  Extra stacks remain accessible through temporary recovery rows; further deposits are blocked until resizing is complete.

Workbench-style markers show the actual protection radius.  An amber ring shows the 100m linking boundary during placement.  Inventory prompts, opening, and automatic closing retain the shared reach calculation at the structure's collision surface.

Protection continues to cover hostile natural spawning and raid attackers inside the radius.  Existing enemies, summoned bosses, physical creature spawners, console spawning, and independent spawning systems from other mods remain outside that filter.

## Artwork and packages

The renderer follows the recovered LoxWagon 0.11.3 thumbnail implementation: assembled model meshes, original texture and UV data, a transparent 256×256 render target, neutral icon-only materials, and alpha-aware edge softening.  Greater and Lesser use separate thumbnails.

The Thunderstore icon depicts a Greater surrounded by a grove of Lesser Spires, composed from the geometry-rendered artwork.  This is promotional artwork rather than an in-game capture.  The mod renders the separate build-menu thumbnails in memory and does not export PNGs or a Thunderstore ZIP on launch.  Dedicated servers skip graphics capture.

No package has been published to Thunderstore by this workflow.

## Validation

The release compiles for .NET Framework 4.8 with zero warnings and errors.  Automated validation covers 1,075 rule, geometry, storage, reach, saved-world protection, and material checks, plus 318 external API binding checks and nine explicit Harmony hook contracts.

The artwork/export revision was recompiled and its API bindings rechecked.  The remaining 1,075 results apply to unchanged, hash-verified implementations and model assets.

These checks do not run Valheim.  Native rendering, live placement and inventory behavior, multiplayer, and frame rate remain unverified.  Geometry studies show the released bone meshes with dimensional timber guides, not native wood textures or knot shapes.  Runtime icon capture is implemented but cannot be exercised in the offline build environment.

README, changelog, descriptions, and in-game text are written for players.  Test checklists are excluded from the Thunderstore documentation.
