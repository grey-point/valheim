const fs=require('fs'),assert=require('assert'),G=require('../authoring/nomad-geometry');
const baseline=JSON.parse(fs.readFileSync(require('path').join(__dirname,'../authoring/baseline.json')));
const make=(params={})=>G.build({...G.defaults,...params},baseline),m=make();
const keys=G.controlGroups.flatMap(g=>[...(g.keys||[]),...(g.children||[]).flatMap(c=>c.keys)]).concat(G.previewControls.keys);
assert.strictEqual(keys.length,G.controls.length);
assert.strictEqual(new Set(keys).size,keys.length);
for(const [key] of G.controls)assert(keys.includes(key),'missing slider '+key);
const arch=G.controlGroups.find(g=>g.id==='frame').children[0].keys;
assert.deepStrictEqual(arch.slice(arch.indexOf('shoulderCurve'),arch.indexOf('hoopBow')+1),['shoulderCurve','midSideCurve','hoopBow']);

// The marked mid-side bend moves monotonically without moving feet, bow,
// shoulder or crown control points. All four hoops and both sides follow it.
const straight=make({midSideCurve:0}),middle=make({midSideCurve:.5}),round=make({midSideCurve:1});
for(let h=0;h<4;h++){
 const a=straight.authoring.profiles[h],b=middle.authoring.profiles[h],c=round.authoring.profiles[h];
 for(let i=0;i<a.length;i++){
  if(i!==2&&i!==8){assert.deepStrictEqual(a[i],b[i]);assert.deepStrictEqual(b[i],c[i]);continue;}
  assert(Math.abs(a[i][0])>Math.abs(b[i][0])&&Math.abs(b[i][0])>Math.abs(c[i][0]));
  assert.deepStrictEqual(a[i].slice(1),c[i].slice(1));
 }
 assert(Math.abs(c[2][0]-a[2][0])>.25,'insufficient adjustment at the marked bend');
}

// Compare fitted geometry to an independent section through the stock tub,
// taken from the baseline inner surface. This includes deformation and lowering.
const section=[[0,1.888802],[.504315,1.970892],[1.008629,2.214770],[1.383460,2.569429],[1.692595,3.018836]];
function tubY(x){
 x=Math.abs(x);let i=1;while(i<section.length-1&&x>section[i][0])i++;
 const [ax,ay]=section[i-1],[bx,by]=section[i];return ay+(by-ay)*(x-ax)/(bx-ax);
}
function closedSolid(q){
 const edges=new Map();let volume=0;
 for(let i=0;i<q.indices.length;i+=3){
  const t=q.indices.slice(i,i+3),v=t.map(j=>q.positions.slice(3*j,3*j+3));
  volume+=G.math.dot(v[0],G.math.cross(v[1],v[2]))/6;
  for(let j=0;j<3;j++){const edge=[t[j],t[(j+1)%3]].sort((a,b)=>a-b).join(',');edges.set(edge,(edges.get(edge)||0)+1);}
 }
 assert(volume>0,q.name+' has reversed or empty volume');
 assert([...edges.values()].every(n=>n===2),q.name+' has an open cut or non-manifold edge');
}
const variants=[{}, {woodWarp:.18}, {upperWagonLower:.8}];
for(const [key,,lo,hi] of G.controls.filter(c=>c[0].startsWith('filler')))for(const value of [lo,hi])variants.push({[key]:value,woodWarp:.18});
let solids=0;
for(const params of variants){
 const model=make(params),fitted=model.parts.filter(q=>q.hullFitted);
 assert(fitted.some(q=>q.name==='Curved rear floor infill fascia'));
 for(const q of fitted){
  closedSolid(q);solids++;
  for(let i=0;i<q.positions.length;i+=3){
   const [x,y,z]=q.positions.slice(i,i+3);
   assert(y+model.params.upperWagonLower>=tubY(x)+.0059,q.name+' penetrates the stock tub');
   assert(z<=3.288681&&z>=-1.890396,q.name+' protrudes past the stock tub ends');
  }
 }
}
assert.strictEqual(m.parts.filter(q=>q.name.startsWith('Fitted rear sidewall cap ')).length,2);
assert(!m.parts.some(q=>/^(Port|Starboard) box travel fur$/.test(q.name)));
assert(m.parts.some(q=>q.name==='Rear interior box fur'));

// Slide the new attachment along the exposed beam. The body and the two outer
// slings remain unchanged, and the centre sling meets the beam hitch each time.
let previousZ=-Infinity;
for(const position of [0,.28,1]){
 const model=make({rearRollTiePosition:position}),anchor=model.runtime.rollBeamAttachment;
 assert(anchor[2]>previousZ&&anchor[2]>model.params.rearHoopZ+.20);previousZ=anchor[2];
 assert(anchor[2]<model.measurements.beamTip[2]-.05);
 const tie=model.parts.find(q=>q.name==='Rear roll centre suspension');
 assert.deepStrictEqual(tie.attachment.anchor,anchor);
 let gap=Infinity;
 for(let i=0;i<tie.positions.length;i+=3)gap=Math.min(gap,Math.hypot(...tie.positions.slice(i,i+3).map((x,j)=>x-anchor[j])));
 assert(gap<.018,'centre sling misses the beam attachment');
 for(const name of ['Loose rear weather hide roll','Rear roll suspension loop -1','Rear roll suspension loop 1'])assert.deepStrictEqual(model.parts.find(q=>q.name===name).positions,m.parts.find(q=>q.name===name).positions);
 const hitch=model.parts.find(q=>q.name==='Rear roll centre beam hitch');
 assert.notStrictEqual(hitch.assembly,'roll','beam hitch would swing away from the beam');
 assert(Math.min(...hitch.positions.filter((_,i)=>i%3===2))>model.params.rearHoopZ+.19,'beam hitch sits inside canopy');
}
const longFlap=make({rearRollFlapLength:.55});
assert.deepStrictEqual(longFlap.parts.find(q=>q.name==='Loose rear weather hide roll').positions,m.parts.find(q=>q.name==='Loose rear weather hide roll').positions);
const lowered=make({upperWagonLower:.8});
assert.deepStrictEqual(lowered.parts.find(q=>q.name==='Rear roll centre suspension').attachment.anchor,lowered.runtime.rollBeamAttachment);
assert(Math.abs(lowered.runtime.rollBeamAttachment[1]-m.runtime.rollBeamAttachment[1]+.8)<1e-8);

// Retain every supplied value and the exact accepted roll surfaces. New beam
// positions must never redefine the old roll-height datum.
const approved=JSON.parse(fs.readFileSync(require('path').join(__dirname,'../authoring/approved-v9.json'))).parameters;
const fixed=JSON.parse(fs.readFileSync(require('path').join(__dirname,'data/approved-v9-roll.json')));
for(const [key,value] of Object.entries(approved))assert.strictEqual(G.defaults[key],value,'returned setting changed: '+key);
assert.deepStrictEqual(m.authoring.profiles,fixed.profiles);
assert.deepStrictEqual(m.runtime.rollAnchor,fixed.rollAnchor);
assert.deepStrictEqual(m.runtime.rollCenter,[0,4.607198490682424,3.42]);
function tubeCenters(q){
 const points=[];
 for(let i=0;i<q.tubeSamples;i++){
  const c=[0,0,0];for(let j=0;j<q.tubeSides-1;j++)for(let k=0;k<3;k++)c[k]+=q.positions[(i*q.tubeSides+j)*3+k]/(q.tubeSides-1);
  points.push(c);
 }
 return points;
}
for(const key of ['upperPolePosition','lowerPolePosition']){
 const control=G.controls.find(c=>c[0]===key),pair=key.startsWith('upper')?'upper':'lower',other=pair==='upper'?'lower':'upper';
 const low=make({[key]:control[2]}),high=make({[key]:control[3]});
 for(const model of [low,high]){
  assert.deepStrictEqual(model.authoring.profiles,m.authoring.profiles);
  for(const name of Object.keys(fixed.rollPositions))assert.deepStrictEqual(model.parts.find(q=>q.name===name).positions,m.parts.find(q=>q.name===name).positions,'beam slider moved '+name);
  assert.deepStrictEqual(model.authoring.poleContacts.filter(q=>q.pair===other),m.authoring.poleContacts.filter(q=>q.pair===other));
  for(const contact of model.authoring.poleContacts){
   const number=(contact.side<0?0:2)+(contact.pair==='lower'?1:2),pole=model.parts.find(q=>q.name==='Small longitudinal pole '+number);
   const center=tubeCenters(pole)[contact.hoop*5];
   assert(Math.hypot(...center.map((x,i)=>x-contact.anchor[i]))<.004,'beam misses its hoop joint');
  }
 }
 const a=low.authoring.poleContacts.filter(q=>q.pair===pair),b=high.authoring.poleContacts.filter(q=>q.pair===pair);
 for(let i=0;i<a.length;i++)assert(b[i].center[1]>a[i].center[1]+.4,'beam slider does not travel along the arch');
 for(const q of low.parts.filter(q=>q.binding&&q.name.includes(pair+' joint')))assert.notDeepStrictEqual(q.positions,high.parts.find(p=>p.name===q.name).positions,'lashing did not follow its beam');
}
// Check the physical wrap against the existing, tapered roll mesh rather than
// assuming that its maximum radius applies at the outer sling positions.
const roll=m.parts.find(q=>q.name==='Loose rear weather hide roll'),cy=m.runtime.rollAnchor[1]-m.params.rearRollDiameter/2+m.params.rearRollHeight,cz=m.runtime.rollAnchor[2];
const rings=Array.from({length:81},(_,i)=>{const [x,y,z]=roll.positions.slice(i*33*3,i*33*3+3);return {x,r:Math.hypot(y-cy,z-cz)};});
for(const side of [-1,1]){
 const x=side*m.params.rearRollWidth*.295,i=rings.findIndex((q,j)=>j<80&&q.x<=x&&rings[j+1].x>=x),t=(x-rings[i].x)/(rings[i+1].x-rings[i].x),r=rings[i].r*(1-t)+rings[i+1].r*t;
 const sling=m.parts.find(q=>q.name==='Rear roll suspension loop '+side),arc=tubeCenters(sling).filter(q=>Math.abs(q[0]-x)<1e-6);
 assert(arc.length>20,'missing wrap around roll');
 for(const q of arc){const gap=Math.hypot(q[1]-cy,q[2]-cz)-r-.014;assert(gap>-.001&&gap<.009,'roll wrap is loose or embedded: '+gap);}
 const hitch=m.parts.find(q=>q.name==='Rear roll outer hoop hitch '+side);assert.notStrictEqual(hitch.assembly,'roll');
 assert(tubeCenters(hitch).some(q=>Math.hypot(...q.map((x,i)=>x-sling.attachment.anchor[i]))<1e-6),'sling misses its hoop hitch');
}
for(const name of ['PLACEHOLDER lantern beam rope wrap','PLACEHOLDER lantern suspension rope']){
 const q=m.parts.find(q=>q.name===name);assert.strictEqual(q.material,'rope');assert.deepStrictEqual(G.colorForPart(q),G.colorForPart({group:'rope'}));
}
console.log(`PASS: ${keys.length} categorized controls; independent arch/beam adjustments; saved v9 roll location retained; ${solids} closed hull-contained solids; fixed hitches, snug compressed-roll wraps, and rope lantern preview.`);
