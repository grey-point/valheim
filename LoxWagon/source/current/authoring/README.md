# Nomad authoring, 0.10.8

This release does not ship a standalone dimensioner. The retained authoring source can generate the offline viewer when needed with `node authoring/export-model.js --preview-only`. Runtime geometry and materials are the focus of 0.10.8; native assets require Valheim review.

Choose one of six categories: Frame, Rear Roll, Banner, Cabin, Exterior Cargo or Advanced. Frame opens first, with Skinny beam placement expanded and the rear camera selected. Preview controls stay separate. Cabin and cargo parts have collapsible sections, and **Reset category** restores only the selected group. **Reset all** restores every parameter and preview setting.

For the frame, select Rear and hide the cover. **Mid-side curvature** controls the circled bend in the upright, above the outward bow and below the upper shoulder. It sits between **Upper side curvature** and **Outward bow per side**. **Upper side curvature** shapes the shoulder; **Crown curvature** shapes the bend toward the centre beam. The returned settings are retained: 30% upper-side, 100% mid-side and 80% crown curvature. Poles, lashings and coverings follow the adjusted arches.

Under **Frame → Skinny beam placement**, **Upper beams along arch** and **Lower beams along arch** move each pair together along the curved frame, carrying all four hoop lashings with them. Lower percentages are nearer the mounting rails; higher percentages are nearer the crown. The banner follows the upper starboard beam. The accepted rear-roll position is independent of these sliders.

The Banner section controls style, uniform scale, height, fore/aft position and the skinny pole extension. The preview retains the returned blue banner. Select style 1–11 to see another banner; 0 means None. The in-game default remains None. Height zero touches the underside of the pole. Fore/aft positive moves rearward. The selector remains at the original pole endpoint in game.

The Rear Roll section controls width, diameter, loose-fabric length, height, fore/aft position and the centre lashing attachment. Height is relative to a fixed upper-arch reference, not the movable beams. The returned roll centre and sizing parameters are retained: 2.41 m wide, 0.50 m thick, 0.09 m loose fabric, +0.20 m height and +0.32 m rearward offset. The outer slings fit the compressed roll and connect to fixed rear-hoop hitches; a third centre sling meets a fixed hitch on the exposed centre beam. The attachment slider runs from the canopy end (0%) to near the beam tip (100%). The preview requires resting clearance; it does not simulate swinging. Extreme parameter combinations can intersect and need review.

Exterior crate furs are removed. Sidewall boards have broad rear returns and are cut and capped against the stock cargo-bed interior after wood deformation. Fitted rear caps and a curved fascia close the rear transition. These pieces follow the sidewall/floor controls; they do not change the original tub, chassis, stairs or floor.

The preview and runtime now share the approved dimensions. To regenerate the standalone viewer without changing the runtime resource, use `node authoring/export-model.js --preview-only`. To update the embedded geometry and layout together:

```sh
python3 scripts/bake_nomad.py
```

`nomad-geometry.js` is the geometry source; `viewer-template.html` contains only the viewer shell. Export injects geometry and `baseline.json` into the standalone HTML. `approved-v9.json` is the current returned baseline; v7/v8 and the original chassis fixture remain historical references.

The baker needs Node.js, NumPy and SciPy. It produces generated additions only, with no chassis/mannequin meshes or game textures in the DLL. Resource format 4 uses typed metadata followed by material/stage/donor/assembly batches. Keep the field order paired with `NomadResource.ReadLayout`. Cargo thresholds must match `NomadCargoProgression.Slots`.

The designer and GLB use a right-handed coordinate system, +Z rear and +X screen-right from behind. The baker reflects X for Unity, including positions, normals, triangle winding and prop rotations. It never mirrors the stock chassis. Runtime-layout JSON is already converted and must not be reflected again.

Native crates, barrels, chest, shield, tools, banners, spice-rack hangings and lanterns use preview stand-ins. The runtime banner removes the native loop band and hangs in world gravity; native spice-rack assemblies are extracted in game. Their actual geometry and textures are not present in the authoring preview. Native shaders, cloth wind, live lighting, cosmetic swing and player interactions require an in-game check. Read `DEVELOPMENT.md` and `validation/RESULTS.md` for the public release checks and remaining in-game review.
