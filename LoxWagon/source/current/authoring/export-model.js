const fs = require('fs'), path = require('path');
const root = path.resolve(__dirname, '..'), G = require('./nomad-geometry.js');
const baseline = JSON.parse(fs.readFileSync(path.join(__dirname, 'baseline.json')));
const release = JSON.parse(fs.readFileSync(path.join(root, 'manifest.json'))).version_number;
const previewOnly = process.argv.includes('--preview-only');
if (!previewOnly) {
  const model = G.build({...G.defaults, cargoSlots: 24, showTarp: 1}, baseline, {includeHidden: true});
  fs.writeFileSync(path.join(root, 'assets/nomad-scene.json'), JSON.stringify(model));
}
for (const [name, changes] of [['scene.json', {showTarp: 0}], ['scene-tarp.json', {showTarp: 1}], ['scene-banner.json', {bannerStyle: 2}]]) {
  const model = G.build({...G.defaults, ...changes}, baseline);
  model.parts.forEach(part => part.reviewColor = G.colorForPart(part));
  fs.writeFileSync(path.join(root, 'preview', name), JSON.stringify(model));
}
const preview = G.build(G.defaults, baseline);
fs.writeFileSync(path.join(root, 'preview/nomad_wagon.glb'), Buffer.from(G.toGLB(preview)));
fs.writeFileSync(path.join(root, 'preview/dimensions.json'), JSON.stringify({version: 4, dimensionerRevision: 3, release, parameters: preview.params, measurements: preview.measurements}, null, 2));
const html = fs.readFileSync(path.join(__dirname, 'viewer-template.html'), 'utf8')
  .replace('/* @GEOMETRY_SOURCE@ */', () => fs.readFileSync(path.join(__dirname, 'nomad-geometry.js'), 'utf8'))
  .replace('@BASELINE_DATA@', () => JSON.stringify(baseline))
  .replaceAll('@RELEASE@', release);
fs.writeFileSync(path.join(root, 'preview/nomad_wagon_dimensioner.html'), html);
console.log('Updated offline dimensioner, GLB and dimensions' + (previewOnly ? '; runtime bake unchanged.' : ' and runtime authoring scene.'));
