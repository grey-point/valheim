const fs=require('fs'),path=require('path'),assert=require('assert'),vm=require('vm');
const root=path.resolve(__dirname,'..'),G=require('../authoring/nomad-geometry.js');
const baseline=JSON.parse(fs.readFileSync(path.join(root,'authoring/baseline.json')));
const approved=JSON.parse(fs.readFileSync(path.join(root,'authoring/approved-v9.json'))).parameters;
for(const [k,v] of Object.entries(approved))if(!['showTarp','rightBoxZ','rightBox2Z'].includes(k))assert.strictEqual(G.defaults[k],v,'approved parameter changed: '+k);
assert.strictEqual(G.defaults.showTarp,1);
const full=G.build(G.defaults,baseline),stages=full.runtime.stages;
assert.strictEqual(stages.length,12);
assert.deepStrictEqual(stages.slice(0,3).map(x=>x.id),['rear_lower_box','rear_barrel','rear_upper_box']);
for(let slots=0;slots<=24;slots++){
 const m=G.build({...G.defaults,cargoSlots:slots,showTarp:0},baseline);
 const visible=new Set(m.parts.filter(q=>q.stage>=0).map(q=>q.stage));
 for(let stage=0;stage<stages.length;stage++)assert.strictEqual(visible.has(stage),slots>=stages[stage].slots,`stage ${stage}, slots ${slots}`);
 for(const i of visible)if(stages[i].support)assert(visible.has(stages.findIndex(s=>s.id===stages[i].support)),'cargo has no support');
 assert(m.parts.some(q=>q.name==='Box 1')&&m.parts.some(q=>q.name.startsWith('Barrel 1 ')),'permanent front provisions disappeared');
}
assert(full.parts.filter(q=>q.name.startsWith('Main transverse hoop ')).length===4);
assert(full.parts.filter(q=>q.name.startsWith('Rear tread ')).length===2);
assert(full.parts.filter(q=>q.name.startsWith('Over-cover tension rope ')).length===4);
assert(full.parts.filter(q=>q.name.startsWith('Overlapping whole lox hide ')).length===6);
assert(full.measurements.headroomAtRidge>2.5);
assert.deepStrictEqual(full.runtime.bed.angles,[0,0,0]);
const bindings=full.parts.filter(p=>p.binding);assert.strictEqual(bindings.length,80);
for(const p of bindings){
 const b=p.binding;assert.deepStrictEqual(b.local[0],b.local.at(-1));
 for(const [t,z,n] of b.local){
  const hoopClearance=Math.hypot(z,n)-b.r-b.ropeRadius;
  const poleClearance=b.rectHalfHeight
   ?Math.hypot(Math.max(0,Math.abs(t-b.poleT)-b.poleR),Math.max(0,Math.abs(n-b.poleN)-b.rectHalfHeight))-b.ropeRadius
   :Math.hypot(t-b.poleT,n-b.poleN)-b.poleR-b.ropeRadius;
  assert(Math.min(hoopClearance,poleClearance)>.001,p.name+' cuts into nominal timber');
 }
}
const originalByName=new Map(baseline.parts.map(p=>[p.name,p]));
for(const p of full.parts.filter(q=>q.group==='base'&&q.component!=='rim'))assert.deepStrictEqual(p.positions,originalByName.get(p.name).positions,'unrequested base change: '+p.name);
function bounds(p){const lo=[Infinity,Infinity,Infinity],hi=[-Infinity,-Infinity,-Infinity];for(let i=0;i<p.positions.length;i++){lo[i%3]=Math.min(lo[i%3],p.positions[i]);hi[i%3]=Math.max(hi[i%3],p.positions[i]);}return {lo,hi};}
for(const p of full.parts.filter(q=>q.component==='rim'&&q.group==='base')){const a=bounds(originalByName.get(p.name)),b=bounds(p);assert(Math.abs((b.hi[0]-b.lo[0])/(a.hi[0]-a.lo[0])-1.1)<1e-8);assert(Math.abs(b.hi[1]-a.hi[1])<1e-8);}
const lowered=G.build({...G.defaults,upperWagonLower:.8},baseline);
assert(Math.abs(lowered.measurements.headroomAtRidge-full.measurements.headroomAtRidge)<1e-8);
for(const name of ['Travel bed linen mattress','Continuous lox-hide weather backing','Workbench fitted leg 0.88 -0.71']){
 const a=bounds(full.parts.find(q=>q.name===name)),b=bounds(lowered.parts.find(q=>q.name===name));assert(Math.abs((a.lo[1]-b.lo[1])-.8)<1e-8,name+' ignores lowering');
}
function valid(m){for(const p of m.parts){assert(p.positions.every(Number.isFinite),p.name+' has nonfinite vertex');assert(p.indices.length%3===0);assert(p.indices.every(i=>Number.isInteger(i)&&i>=0&&i<p.positions.length/3),p.name+' has invalid index');if(p.uv)assert(p.uv.length===p.positions.length/3*2);}}
valid(full);
// Every preserved slider still produces finite geometry at both ends of its range.
for(const [key,,min,max] of G.controls)for(const value of [min,max])valid(G.build({...G.defaults,[key]:value},baseline));
const glb=Buffer.from(G.toGLB(full));assert.strictEqual(glb.readUInt32LE(0),0x46546c67);assert.strictEqual(glb.readUInt32LE(8),glb.length);
const gltf=JSON.parse(glb.toString('utf8',20,20+glb.readUInt32LE(12)).trim());assert(!gltf.nodes.some(n=>n.extras.group==='avatar'));
for(const mesh of gltf.meshes){const p=full.parts.find(q=>q.name===mesh.name);assert.deepStrictEqual(gltf.materials[mesh.primitives[0].material].pbrMetallicRoughness.baseColorFactor.slice(0,3),G.colorForPart(p));}
const html=fs.readFileSync(path.join(root,'preview/nomad_wagon_dimensioner.html'),'utf8');
assert(!/<script[^>]+src=|https?:\/\//.test(html),'external dependency');
for(const match of html.matchAll(/<script([^>]*)>([\s\S]*?)<\/script>/g))if(!/application\/json/.test(match[1]))new vm.Script(match[2]);
assert.deepStrictEqual([...html.matchAll(/data-view="([^"]+)"/g)].map(x=>x[1]),['perspective','rear','side','front','top','steps','joint']);
console.log(`PASS: approved v9 defaults; 25 loading states and all supports; ${G.controls.length} slider ranges; unchanged chassis, hubs and axles; cover/bed lowering; matching GLB colors; no mannequin export; self-contained HTML syntax.`);
