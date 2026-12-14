const fs=require('fs'),crypto=require('crypto'),assert=require('assert'),G=require('../authoring/nomad-geometry.js');
const root=require('path').resolve(__dirname,'..'),baseline=JSON.parse(fs.readFileSync(root+'/authoring/baseline.json'));
const prior=JSON.parse(fs.readFileSync(__dirname+'/data/retained-0.10.2.json'));
const approvedProfiles=JSON.parse(fs.readFileSync(__dirname+'/data/approved-v9-roll.json')).profiles;
const make=(p={})=>G.build({...G.defaults,...p},baseline);
const m=make(),open=make({showTarp:0}),empty=make({cargoSlots:0}),full23=make({cargoSlots:23});
const hash=q=>crypto.createHash('sha256').update(JSON.stringify([q.positions,q.indices])).digest('hex');
for(const [name,digest] of Object.entries(prior.parts))assert.strictEqual(hash(m.parts.find(q=>q.name===name)),digest,'retained geometry changed: '+name);
for(const key of ['stepWidth','stepDrop','stepOffset','stepThickness','floorHeight','wheelThickness','wheelTrackIncrease','upperWagonLower'])assert.strictEqual(m.params[key],prior.parameters[key],key);
for(let h=0;h<4;h++){
 const old=prior.profiles[h],q=m.authoring.profiles[h];assert.deepStrictEqual(q[0],old[0]);assert.deepStrictEqual(q.at(-1),old.at(-1));assert(Math.abs(q[5][1]-(m.params.frameTop-m.params.hoopDiameter/2+[0,-.009,.005,-.004][h]))<1e-8);
 assert.deepStrictEqual(q,approvedProfiles[h],'accepted arch silhouette changed');
}
assert(m.parts.some(p=>p.assembly==='cover'));assert(!open.parts.some(p=>p.assembly==='cover'));
for(const name of ['Loose rear weather hide roll','Rear roll rolled hide ends','Rear access chest','Travel bed linen mattress','Front hoop animal hide'])assert(m.parts.some(p=>p.name===name),name);
for(const name of ['Loose rear weather hide roll','Rear access chest','Travel bed linen mattress','Rear interior box fur'])assert(open.parts.some(p=>p.name===name),'cover toggle removed '+name);
assert(empty.parts.some(p=>p.name==='Rear access chest')&&empty.parts.some(p=>p.name==='Divider bookshelf 0'));
assert(empty.parts.every(p=>p.stage<0));assert(!full23.parts.some(p=>p.assembly==='herbs2'));assert.strictEqual(m.parts.filter(p=>p.name.startsWith('Native spice-rack hanging preview ')).length,3);assert(!m.parts.some(p=>/MAX hanging|Beam tool pouch|Workbench tankard/.test(p.name)));assert(m.runtime.donors.some(d=>d.id==='Bedside tankard'));
const none=make({bannerStyle:0});assert(!none.parts.some(p=>p.assembly==='banner'));
for(let style=1;style<=11;style++){
 const b=make({bannerStyle:style});assert(b.parts.some(p=>p.name==='Retractable starboard banner pole'));
 assert(b.parts.some(p=>p.name==='PLACEHOLDER native banner'));
 const a=b.runtime.bannerAnchor,extension=b.parts.find(p=>p.name==='Retractable starboard banner pole');
 assert(a[0]>.5&&a[0]<1.5,'banner uses center beam or wrong side');
 assert(Math.max(...extension.positions.filter((_,i)=>i%3===2))>a[2]+b.params.bannerPoleLength-.001,'missing rear pole extension');
 const flag=b.parts.find(p=>p.name==='PLACEHOLDER native banner'),span=j=>Math.max(...flag.positions.filter((_,i)=>i%3===j))-Math.min(...flag.positions.filter((_,i)=>i%3===j));
 assert(span(0)<.04&&Math.abs(span(2)-.59*b.params.bannerScale)<1e-8&&Math.abs(span(1)-.88*b.params.bannerScale)<1e-8,'banner must face the sides and remain vertical');
 const ends=flag.positions.filter((_,i)=>i%3===2);assert(Math.min(...ends)>a[2]&&Math.max(...ends)<=a[2]+b.params.bannerPoleLength+1e-8,'banner cloth must hang beneath its extended pole');
}
const skin=m.parts.find(p=>p.name==='Front hoop animal hide'),ties=m.parts.filter(p=>p.name.startsWith('Front hide hoop tie'));
assert.strictEqual(ties.length,11);assert(ties.every(p=>p.assembly==='cover'&&p.attachment.hoop===1));
const xs=skin.positions.filter((_,i)=>i%3===0),ys=skin.positions.filter((_,i)=>i%3===1),zs=skin.positions.filter((_,i)=>i%3===2);
assert(Math.max(...xs)-Math.min(...xs)>m.params.hoopWidth-2*(m.params.hoopDiameter+.055)&&Math.max(...ys)>m.params.frameTop-.31&&Math.min(...ys)<2.90,'front hide must fill the complete front hoop opening');
const acceptedFront=JSON.parse(fs.readFileSync(__dirname+'/data/accepted-front-shape.json'));
for(const [name,digest] of Object.entries(acceptedFront)){
 const q=m.parts.find(p=>p.name===name),actual=crypto.createHash('sha256').update(JSON.stringify([q.positions,q.normals,q.indices])).digest('hex');
 assert.strictEqual(actual,digest,'accepted front cover changed: '+name);
}
const movedDivider=make({dividerWidth:2.0,dividerLift:.2,dividerZ:.5});
assert.strictEqual(hash(skin),hash(movedDivider.parts.find(p=>p.name===skin.name)),'front covering must retain its independent hoop attachment');
for(const tie of ties){const eye=tie.attachment.eye,anchor=tie.attachment.anchor;assert(Math.hypot(...eye.map((x,j)=>x-anchor[j]))<.36,'floating hoop tie');}
const bannerModel=make({bannerStyle:1}),bodyRoll=bannerModel.parts.filter(p=>p.assembly==='roll'&&p.group==='fabric');
const rollMinX=Math.min(...bodyRoll.flatMap(p=>p.positions.filter((_,i)=>i%3===0))),rollMaxX=Math.max(...bodyRoll.flatMap(p=>p.positions.filter((_,i)=>i%3===0)));
const rollZ=bodyRoll.flatMap(p=>p.positions.filter((_,i)=>i%3===2)),near=Math.min(...rollZ),far=Math.max(...rollZ);
function xWithinDepth(part){
 const xs=[];
 for(let i=0;i<part.indices.length;i+=3){
  let polygon=part.indices.slice(i,i+3).map(j=>part.positions.slice(j*3,j*3+3));
  for(const [z,sign] of [[near,1],[far,-1]]){
   const clipped=[];
   for(let j=0;j<polygon.length;j++){
    const a=polygon[j],b=polygon[(j+1)%polygon.length],da=(a[2]-z)*sign,db=(b[2]-z)*sign;
    if(da>=0)clipped.push(a);
    if((da>=0)!==(db>=0))clipped.push(a.map((v,k)=>v+(b[k]-v)*da/(da-db)));
   }
   polygon=clipped;
  }
  xs.push(...polygon.map(p=>p[0]));
 }
 assert(xs.length,'missing overlap-depth samples: '+part.name);return xs;
}
const gaps={};
for(const name of ['Small longitudinal pole 2','Small longitudinal pole 4','Retractable starboard banner pole','PLACEHOLDER native banner']){
 const xs=xWithinDepth(bannerModel.parts.find(p=>p.name===name)),gap=name==='Small longitudinal pole 2'?rollMinX-Math.max(...xs):Math.min(...xs)-rollMaxX;
 assert(gap>.015,'resting roll intersects '+name);gaps[name]=+gap.toFixed(4);
}
assert(rollMaxX-rollMinX>2.4,'approved roll width changed');
console.log('Conservative lateral resting gaps at the approved roll depth:',gaps);
const chest=m.runtime.chest;assert(chest.center[0]>0&&m.runtime.workbench.center[0]>0&&m.runtime.bed.center[0]<0);
assert(chest.center[0]-chest.size[0]/2>.30,'chest obstructs middle aisle');assert(chest.center[2]+chest.size[2]/2<3.10,'chest obstructs rear threshold');
const runtime=JSON.parse(fs.readFileSync(root+'/assets/runtime-layout.json'));
for(const key of ['center','anchor'])assert(Math.abs(runtime.bed[key][0]+m.runtime.bed[key][0])<1e-9,'bed not converted to Unity handedness');
for(const key of (process.argv.includes('--preview-only')?[]:['bannerAnchor','bannerTop','rollAnchor','rollCenter','rollPivot','rollBeamAttachment']))assert.deepStrictEqual(runtime[key],[-m.runtime[key][0]||0,m.runtime[key][1],m.runtime[key][2]]);
assert(runtime.chest.center[0]<0&&runtime.bed.center[0]>0&&runtime.bannerAnchor[0]<0,'runtime side mismatch');
// A rear WebGL camera uses +X for screen right; the corresponding Unity camera uses -X.
assert(Math.sign(m.runtime.chest.center[0])===Math.sign(-runtime.chest.center[0]));
const camp=fs.readFileSync(root+'/src/ExpeditionCamp.cs','utf8'),mat=fs.readFileSync(root+'/src/NomadMaterials.cs','utf8'),structure=fs.readFileSync(root+'/src/ExpeditionStructure.cs','utf8');
assert(camp.includes('__result=Mathf.Max(5,__result)')&&camp.includes('c.Contains(__1)'));
assert(camp.includes('c.HasCover && c.Contains')&&camp.includes('Cover.GetCoverForPoint'));
assert(mat.includes('"_RippleDistance","_ValueNoise"')&&mat.includes('new Material(source)'));
assert(!structure.includes('AddStorageAccess(')&&!structure.includes('AddComponent<Container>'));
console.log('PASS: exact prior steps, floor and chassis; restored 0.10.5 hoop-tied front hide; side-facing banners; approved rear roll with relocated-beam clearance; retained cargo/controls/orientation/comfort.');

// The accepted roof envelope is fixed; only the arrangement of its skins changes.
const coverFixture=JSON.parse(fs.readFileSync(__dirname+'/data/approved-v9-cover.json'));
assert.strictEqual(hash(m.parts.find(p=>p.name===coverFixture.name)),coverFixture.hash);
function area(q){let total=0;for(let i=0;i<q.indices.length;i+=3){const [a,b,c]=q.indices.slice(i,i+3).map(j=>q.positions.slice(j*3,j*3+3));total+=Math.hypot(...G.math.cross(G.math.sub(b,a),G.math.sub(c,a)))/2;}return total;}
const fraction=area(m.parts.find(p=>p.name==='Overlapping whole lox hide 6'))/area(m.parts.find(p=>p.name===coverFixture.name));
assert(fraction>.65&&fraction<.82,'dominant skin no longer covers roughly 70% of the canopy');
for(const id of ['Travel bed linen mattress','Travel bed linen pillow'])assert.strictEqual(m.parts.find(p=>p.name===id).material,'cloth');
assert.strictEqual(m.runtime.herbs.length,3);assert.deepStrictEqual(m.runtime.herbs.map(h=>m.runtime.stages[h.stage].slots),[5,13,24]);
assert(m.runtime.herbs.every(h=>h.anchor[0]<-1));
const rollMesh=m.parts.find(p=>p.name==='Loose rear weather hide roll');
for(let i=0;i<rollMesh.indices.length;i+=3){
 const v=rollMesh.indices.slice(i,i+3).map(j=>rollMesh.positions.slice(j*3,j*3+3)),n=G.math.cross(G.math.sub(v[1],v[0]),G.math.sub(v[2],v[0]));
 if(Math.abs(n[0])<Math.hypot(n[1],n[2])){const c=v.reduce((a,q)=>G.math.add(a,q),[0,0,0]).map(x=>x/3);assert(G.math.dot(n,[0,c[1]-m.runtime.rollCenter[1],c[2]-m.runtime.rollCenter[2]])>0,'roll side faces inward');}
}
console.log('PASS: retained roof coverage; dominant skin area '+(fraction*100).toFixed(1)+'%; matching upholstery; 5/13/24-slot port herbs; outward roll surfaces.');
