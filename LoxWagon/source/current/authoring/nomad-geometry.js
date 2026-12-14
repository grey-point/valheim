/* Shared geometry for the offline viewer and exported GLB. Meters, Y up, +Z rear.
   Warp is a deterministic visual approximation, not Valheim's native shader.
   Lanterns are native-mesh placement proxies with rope suspension. No base/chassis warp. */
(function(root){'use strict';
const add=(a,b)=>a.map((x,i)=>x+b[i]),sub=(a,b)=>a.map((x,i)=>x-b[i]),mul=(a,s)=>a.map(x=>x*s),dot=(a,b)=>a.reduce((v,x,i)=>v+x*b[i],0),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],norm=a=>mul(a,1/(Math.hypot(...a)||1)),lerp=(a,b,t)=>add(mul(a,1-t),mul(b,t));
const defaults={"floorHeight":2.38,"woodWarp":0.12,"floorWidth":2.32,"bedXShift":0.39,"bedZShift":0.22,"crate1X":0.25,"crate1Z":-1.5,"crate1Rot":-10,"box1LanternRot":-25,"box1LanternY":0.02,"crate2X":-0.86,"crate2Y":0.53,"crate2Z":2.23,"crate2Rot":0,"crate3X":-0.85,"crate3Z":2.2,"crate3Rot":-10,"barrel1X":0.87,"barrel1Z":-1.1,"barrel2X":-0.91,"barrel2Z":2.85,"workbenchXShift":-0.01,"workbenchZShift":0.2,"fillerX":1.36,"fillerY":2.68,"fillerZ":0.7,"fillerSizeX":0.73,"fillerSizeY":0.17,"fillerSizeZ":5.24,"fillerRoll":70,"sideBarrelX":1.89,"sideBarrelY":2.45,"sideBarrelZ":1.85,"shieldX":1.78,"shieldY":2.83,"shieldZ":3.06,"shieldAngle":-17,"rightBoxX":1.85,"rightBoxY":2.5,"rightBoxZ":-1.1,"rightBoxAngle":-17,"leftBoxX":-1.85,"leftBoxY":2.55,"leftBoxZ":0.97,"leftBoxAngle":18,"leftBarrelX":-1.88,"leftBarrelY":2.47,"leftBarrelZ":1.87,"fabricX":-1.83,"fabricY":2.64,"fabricZ":-0.59,"hoopWidth":3.4,"frameTop":5.28,"frontHoopZ":-1.84,"rearHoopZ":3.1,"beamOverhang":1.44,"hoopDiameter":0.24,"hoopBow":0,"lanternZShift":-0.11,"stepWidth":1.84,"stepDrop":0.56,"stepOffset":0,"stepThickness":0.14,"dividerLift":0,"dividerBoardGap":0.02,"dividerZ":0.16,"dividerWidth":2.44,"wheelThickness":1.1,"leftSmallBarrelX":-2.03,"leftSmallBarrelY":3.03,"leftSmallBarrelZ":0.88,"rightBox2X":1.85,"rightBox2Y":2.5,"rightBox2Z":-1.8,"rightBox2Angle":-12,"rightSmallBoxX":2.04,"rightSmallBoxY":3.01,"rightSmallBoxZ":1.85,"rightSmallBoxAngle":-4,"avatarInside":1,"showTarp":1,"cargoSlots":24,"bannerStyle":2,"wheelTrackIncrease":0,"upperWagonLower":0,"shoulderCurve":0.3,"crownCurve":0.8,"bannerScale":1.1,"bannerHeight":0.01,"bannerOffset":0.02,"bannerPoleLength":0.81,"rearRollWidth":2.41,"rearRollDiameter":0.5,"rearRollFlapLength":0.09,"rearRollHeight":0.2,"rearRollOffset":0.32,"midSideCurve":1,"rearRollTiePosition":0.48,"upperPolePosition":0.52,"lowerPolePosition":0.26};
const controls=[["bannerStyle","Banner preview (0 = none)",0,11,1,""],["cargoSlots","Occupied cargo slots",0,24,1,"/ 24"],["woodWarp","Timber irregularity",0,0.18,0.01,""],["floorWidth","Floorboard width",1.8,2.75,0.02,"m"],["bedXShift","Bed left / right",-0.35,1.1,0.01,"m"],["bedZShift","Bed forward / backward",-0.5,1.35,0.01,"m"],["crate1X","Front box sideways",-1.2,1.2,0.01,"m"],["crate1Z","Front box forward / backward",-1.85,3.35,0.01,"m"],["crate1Rot","Front box rotation",-180,180,5,"\u00b0"],["box1LanternRot","Interior lantern rotation",-180,180,5,"\u00b0"],["box1LanternY","Interior lantern height above box",0.02,1.25,0.01,"m"],["crate2X","Upper box sideways",-1.2,1.2,0.01,"m"],["crate2Y","Upper box height",0,1.5,0.01,"m"],["crate2Z","Upper box forward / backward",-1.85,3.35,0.01,"m"],["crate2Rot","Upper box rotation",-180,180,5,"\u00b0"],["crate3X","Lower box sideways",-1.2,1.2,0.01,"m"],["crate3Z","Lower box forward / backward",-1.85,3.35,0.01,"m"],["crate3Rot","Lower box rotation",-180,180,5,"\u00b0"],["barrel1X","Front barrel sideways",-1.2,1.2,0.01,"m"],["barrel1Z","Front barrel forward / backward",-1.85,3.35,0.01,"m"],["barrel2X","Rear barrel sideways",-1.2,1.2,0.01,"m"],["barrel2Z","Rear barrel forward / backward",-1.85,3.35,0.01,"m"],["workbenchXShift","Workbench left / right",-0.85,0.45,0.01,"m"],["workbenchZShift","Workbench forward / backward",-1.4,1.85,0.01,"m"],["fillerX","Wall distance from centre",1.05,1.65,0.01,"m"],["fillerY","Wall height",2.35,3.05,0.01,"m"],["fillerZ","Wall forward / backward",-0.2,1.25,0.01,"m"],["fillerSizeX","Board width",0.2,0.85,0.01,"m"],["fillerSizeY","Board thickness",0.08,0.55,0.01,"m"],["fillerSizeZ","Board length",4.2,5.6,0.02,"m"],["fillerRoll","Wall tilt",0,75,1,"\u00b0"],["sideBarrelX","Sideways position",0.8,2.4,0.01,"m"],["sideBarrelY","Height",2.35,5.1,0.01,"m"],["sideBarrelZ","Forward / backward",-1.85,3.35,0.01,"m"],["shieldX","Sideways position",0.8,2.5,0.01,"m"],["shieldY","Height",2.35,5.25,0.01,"m"],["shieldZ","Forward / backward",-1.85,3.35,0.01,"m"],["shieldAngle","Hanging angle",-90,90,1,"\u00b0"],["rightBoxX","Sideways position",0.8,2.5,0.01,"m"],["rightBoxY","Height",2.25,5.1,0.01,"m"],["rightBoxZ","Forward / backward",-1.85,3.35,0.01,"m"],["rightBoxAngle","Hanging angle",-75,75,1,"\u00b0"],["rightBox2X","Sideways position",0.8,2.5,0.01,"m"],["rightBox2Y","Height",2.25,5.1,0.01,"m"],["rightBox2Z","Forward / backward",-1.85,3.35,0.01,"m"],["rightBox2Angle","Hanging angle",-75,75,1,"\u00b0"],["rightSmallBoxX","Sideways position",0.8,2.5,0.01,"m"],["rightSmallBoxY","Height",2.25,5.1,0.01,"m"],["rightSmallBoxZ","Forward / backward",-1.85,3.35,0.01,"m"],["rightSmallBoxAngle","Hanging angle",-75,75,1,"\u00b0"],["leftBoxX","Sideways position",-2.5,-0.7,0.01,"m"],["leftBoxY","Height",2.25,5.1,0.01,"m"],["leftBoxZ","Forward / backward",-1.85,3.35,0.01,"m"],["leftBoxAngle","Hanging angle",-75,75,1,"\u00b0"],["leftBarrelX","Sideways position",-2.5,-0.7,0.01,"m"],["leftBarrelY","Height",2.25,5.1,0.01,"m"],["leftBarrelZ","Forward / backward",-1.85,3.35,0.01,"m"],["leftSmallBarrelX","Sideways position",-2.5,-0.7,0.01,"m"],["leftSmallBarrelY","Height",2.25,5.1,0.01,"m"],["leftSmallBarrelZ","Forward / backward",-1.85,3.35,0.01,"m"],["fabricX","Sideways position",-2.5,-0.7,0.01,"m"],["fabricY","Height",2.25,5.1,0.01,"m"],["fabricZ","Forward / backward",-1.85,3.35,0.01,"m"],["hoopWidth","Hoop width at mounting rail",3.24,3.84,0.02,"m"],["frameTop","Frame top above ground",5.1,6.1,0.02,"m"],["frontHoopZ","Front hoop position",-2.45,0.25,0.01,"m"],["rearHoopZ","Rear hoop position",0.75,3.65,0.01,"m"],["beamOverhang","Rear beam extension",0.5,1.8,0.02,"m"],["hoopDiameter","Corewood hoop diameter",0.22,0.36,0.01,"m"],["hoopBow","Outward bow per side",0,0.14,0.005,"m"],["wheelThickness","Wheel rim width scale",1,1.8,0.01,"\u00d7"],["wheelTrackIncrease","Wheel track increase",0,1.2,0.02,"m"],["upperWagonLower","Lower upper wagon",0,0.8,0.01,"m"],["lanternZShift","Rear lantern forward / backward",-2.8,0.25,0.01,"m"],["stepWidth","Step width",1.6,2.4,0.02,"m"],["stepDrop","Rise between treads",0.3,0.56,0.01,"m"],["stepOffset","Steps farther rearward",0,0.3,0.01,"m"],["stepThickness","Step thickness",0.08,0.22,0.01,"m"],["dividerLift","Divider vertical position",0,0.4,0.01,"m"],["dividerBoardGap","Divider board spacing",0.02,0.28,0.01,"m"],["dividerZ","Divider forward / backward",-0.4,0.4,0.01,"m"],["dividerWidth","Divider overall width",2.1,3.1,0.02,"m"],["shoulderCurve","Upper side curvature",0,1,0.05,""],["midSideCurve","Mid-side curvature",0,1,0.05,""],["crownCurve","Crown curvature",0,1,0.05,""],["bannerScale","Banner scale",0.5,1.6,0.05,"\u00d7"],["bannerHeight","Banner height offset",-0.35,0.2,0.01,"m"],["bannerOffset","Banner forward / backward",-0.4,0.5,0.01,"m"],["bannerPoleLength","Pole extension length",0.35,1.4,0.01,"m"],["rearRollWidth","Roll width",1.6,2.8,0.01,"m"],["rearRollDiameter","Roll thickness",0.25,0.65,0.01,"m"],["rearRollFlapLength","Loose fabric length",0.05,0.55,0.01,"m"],["rearRollHeight","Roll height offset",-0.3,0.2,0.01,"m"],["rearRollOffset","Roll forward / backward",-0.15,0.9,0.005,"m"],["rearRollTiePosition","Centre lashing beam attachment",0,1,0.01,""],["upperPolePosition","Upper beams along arch",0.42,0.76,0.005,""],["lowerPolePosition","Lower beams along arch",0.12,0.4,0.005,""]];
const controlGroups=[{"id":"frame","title":"Frame","description":"Shape the arches, then adjust the timber and beam positions. Hide the cover to see the frame clearly.","children":[{"title":"Arch shape","keys":["crownCurve","shoulderCurve","midSideCurve","hoopBow","hoopWidth","frameTop"]},{"title":"Skinny beam placement","keys":["upperPolePosition","lowerPolePosition"]},{"title":"Timber and beams","keys":["hoopDiameter","woodWarp","frontHoopZ","rearHoopZ","beamOverhang"]}]},{"id":"rear-roll","title":"Rear Roll","description":"Size the rolled lox hide, set its resting position, then slide the centre lashing along the exposed ridge beam.","keys":["rearRollWidth","rearRollDiameter","rearRollFlapLength","rearRollHeight","rearRollOffset","rearRollTiePosition"]},{"id":"banner","title":"Banner","description":"Choose a banner preview, then adjust its size, position and skinny pole.","keys":["bannerStyle","bannerScale","bannerHeight","bannerOffset","bannerPoleLength"]},{"id":"cabin","title":"Cabin","description":"Open the furnishing or cabin part you want to adjust.","children":[{"title":"Bed","keys":["bedXShift","bedZShift"]},{"title":"Workbench","keys":["workbenchXShift","workbenchZShift"]},{"title":"Front provisions","keys":["crate1X","crate1Z","crate1Rot","barrel1X","barrel1Z"]},{"title":"Rear provisions","keys":["crate2X","crate2Y","crate2Z","crate2Rot","crate3X","crate3Z","crate3Rot","barrel2X","barrel2Z"]},{"title":"Lanterns","keys":["box1LanternRot","box1LanternY","lanternZShift"]},{"title":"Floor and side walls","keys":["floorWidth","fillerX","fillerY","fillerZ","fillerSizeX","fillerSizeY","fillerSizeZ","fillerRoll"]},{"title":"Front divider","keys":["dividerLift","dividerBoardGap","dividerZ","dividerWidth"]},{"title":"Rear steps","keys":["stepWidth","stepDrop","stepOffset","stepThickness"]}]},{"id":"cargo","title":"Exterior Cargo","description":"Port is the left side when viewed from behind; starboard is the right.","children":[{"title":"Port box","keys":["leftBoxX","leftBoxY","leftBoxZ","leftBoxAngle"]},{"title":"Port barrel","keys":["leftBarrelX","leftBarrelY","leftBarrelZ"]},{"title":"Port upper barrel","keys":["leftSmallBarrelX","leftSmallBarrelY","leftSmallBarrelZ"]},{"title":"Port bedroll","keys":["fabricX","fabricY","fabricZ"]},{"title":"Starboard rear box","keys":["rightBoxX","rightBoxY","rightBoxZ","rightBoxAngle"]},{"title":"Starboard front box","keys":["rightBox2X","rightBox2Y","rightBox2Z","rightBox2Angle"]},{"title":"Starboard upper box","keys":["rightSmallBoxX","rightSmallBoxY","rightSmallBoxZ","rightSmallBoxAngle"]},{"title":"Starboard barrel","keys":["sideBarrelX","sideBarrelY","sideBarrelZ"]},{"title":"Shield","keys":["shieldX","shieldY","shieldZ","shieldAngle"]}]},{"id":"advanced","title":"Advanced","description":"Experimental chassis proportions. Leave these at their defaults to retain the current wheels and ride height.","keys":["wheelThickness","wheelTrackIncrease","upperWagonLower"]}];
const toggles={"avatarInside":{"label":"Avatar position","text":"Stand avatar inside cabin","on":"Inside","off":"Beside wagon"},"showTarp":{"label":"Lox-fur tarp","text":"Show roof and front hide","on":"Shown","off":"Hidden"}};
const previewControls={keys:["cargoSlots"],toggles:["showTarp","avatarInside"]};
const controlHints={"shoulderCurve":"Lower: straighter upper sides. Higher: the arch turns inward earlier.","crownCurve":"Lower: a more pointed crown. Higher: a broader, flatter curve near the centre beam.","bannerStyle":"Choose 1\u201311 to show a banner while adjusting it. Game textures replace these preview colours.","bannerHeight":"Zero places the top against the underside of the skinny pole.","bannerOffset":"Positive moves the banner toward the rear of the wagon.","bannerPoleLength":"Length beyond the original pole end; the selector stays at that original end.","rearRollHeight":"Height relative to the upper arch reference. Moving the skinny beams leaves this position unchanged.","rearRollOffset":"Measured rearward from the rear hoop. Your saved 0.32 m position is retained.","midSideCurve":"Shapes the middle bend circled in your rear view, between the lower bow and upper shoulder. Lower is straighter; higher rounds inward.","rearRollTiePosition":"0% is just outside the canopy; 100% is near the beam tip. The centre lashing follows this attachment.","fillerSizeZ":"The boards and their rear caps are trimmed to fit inside the stock cargo bed.","upperPolePosition":"Move the upper pair together along the arches. Lower values move them down and outward. Their lashings and the banner follow; the rear roll stays put.","lowerPolePosition":"Move the lower pair together along the arches. Higher values move them upward. Their lashings follow."};
function sanitize(input={}){const p={...defaults};for(const [k,,lo,hi] of controls)if(input[k]!==undefined&&Number.isFinite(+input[k]))p[k]=Math.max(lo,Math.min(hi,+input[k]));for(const k of Object.keys(toggles))if(input[k]!==undefined)p[k]=input[k]?1:0;return p;}
function box(name,c,size,group='frame'){const positions=[],indices=[];for(let i=0;i<8;i++)positions.push(...add(c,[(i&1?1:-1)*size[0]/2,(i&2?1:-1)*size[1]/2,(i&4?1:-1)*size[2]/2]));for(const [a,b,d,e] of [[0,4,6,2],[1,3,7,5],[0,1,5,4],[2,6,7,3],[0,2,3,1],[4,5,7,6]])indices.push(a,b,d,a,d,e);return {name,group,positions,indices};}
function tubeRaw(name,path,radius,sides=10,group='frame',variation=0){const positions=[],indices=[],count=path.length;let previous=null;for(let i=0;i<count;i++){const tangent=norm(sub(path[Math.min(count-1,i+1)],path[Math.max(0,i-1)]));let x=norm(cross(tangent,[0,0,1]));if(Math.hypot(...x)<.1)x=norm(cross(tangent,[0,1,0]));if(previous&&dot(previous,x)<0)x=mul(x,-1);previous=x;const y=norm(cross(tangent,x));for(let j=0;j<sides;j++){const a=2*Math.PI*j/sides,r=radius*(1+variation*(.7*Math.sin(i*.39+j*1.4)+.3*Math.sin(i*.87-j*.72)));positions.push(...add(path[i],add(mul(x,r*Math.cos(a)),mul(y,r*Math.sin(a)))));if(i<count-1){const n=i*sides+j,m=i*sides+(j+1)%sides;indices.push(n,m,n+sides,m,m+sides,n+sides);}}}for(let j=1;j<sides-1;j++){indices.push(0,j+1,j);const o=(count-1)*sides;indices.push(o,o+j,o+j+1);}return {name,group,positions,indices};}
function spline(points,subdiv=6){const result=[];for(let k=0;k<points.length-1;k++){const p0=points[Math.max(0,k-1)],p1=points[k],p2=points[k+1],p3=points[Math.min(points.length-1,k+2)];for(let i=0;i<subdiv;i++){const t=i/subdiv,t2=t*t,t3=t2*t;result.push(p1.map((v,a)=>.5*(2*v+(-p0[a]+p2[a])*t+(2*p0[a]-5*v+4*p2[a]-p3[a])*t2+(-p0[a]+3*v-3*p2[a]+p3[a])*t3)));}}result.push(points.at(-1));return result;}
function hewnRaw(name,a,b,width,height,group,seed=1,bevel=.018,slices=10){
 const axis=norm(sub(b,a)),ref=Math.abs(dot(axis,[0,1,0]))>.95?[0,0,1]:[0,1,0],u=norm(cross(axis,ref)),v=norm(cross(u,axis)),w=width/2,h=height/2,c=Math.min(bevel,w*.3,h*.3),positions=[],indices=[];
 const section=[[-w+c,-h],[w-c,-h],[w,-h+c],[w,h-c],[w-c,h],[-w+c,h],[-w,h-c],[-w,-h+c]];
 for(let i=0;i<=slices;i++){const t=i/slices,center=lerp(a,b,t),swell=1+.014*Math.sin(t*7.1+seed)+.009*Math.sin(t*17+seed*3);for(let j=0;j<8;j++){const [x,y]=section[j],edge=.004*Math.sin(t*12+seed+j*1.8);positions.push(...add(center,add(mul(u,x*swell+edge),mul(v,y*(1+.012*Math.sin(t*9+seed)) ))));if(i<slices){const n=i*8+j,m=i*8+(j+1)%8;indices.push(n,n+8,m,m,n+8,m+8);}}}
 for(let j=1;j<7;j++){indices.push(0,j,j+1);const o=slices*8;indices.push(o,o+j+1,o+j);}return {name,group,positions,indices,wood:true};
}
function triangulate(poly){const result=[],ids=poly.map((_,i)=>i);let area=0;for(let i=0;i<poly.length;i++){const a=poly[i],b=poly[(i+1)%poly.length];area+=a[0]*b[1]-a[1]*b[0];}const sign=area>0?1:-1,turn=(a,b,c)=>(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);let guard=0;while(ids.length>3&&guard++<200){let found=false;for(let i=0;i<ids.length;i++){const a=ids[(i+ids.length-1)%ids.length],b=ids[i],c=ids[(i+1)%ids.length];if(turn(poly[a],poly[b],poly[c])*sign<1e-12)continue;let inside=false;for(const j of ids){if(j===a||j===b||j===c)continue;const p=poly[j];if(turn(poly[a],poly[b],p)*sign>=-1e-12&&turn(poly[b],poly[c],p)*sign>=-1e-12&&turn(poly[c],poly[a],p)*sign>=-1e-12){inside=true;break;}}if(inside)continue;result.push(a,b,c);ids.splice(i,1);found=true;break;}if(!found)throw new Error('Invalid stringer profile');}result.push(...ids);return {triangles:result,sign};}
function stringer(name,x,poly,width){const {triangles,sign}=triangulate(poly),positions=[],indices=[],n=poly.length;for(const side of [-1,1])for(const [z,y] of poly)positions.push(x+side*width/2,y,z);for(let i=0;i<triangles.length;i+=3){const [a,b,c]=triangles.slice(i,i+3);if(sign>0){indices.push(a,b,c,n+a,n+c,n+b);}else indices.push(a,c,b,n+a,n+b,n+c);}for(let i=0;i<n;i++){const j=(i+1)%n;if(sign>0)indices.push(i,n+i,j,j,n+i,n+j);else indices.push(i,j,n+i,j,n+j,n+i);}return {name,group:'steps',positions,indices,wood:true};}
function ring(name,center,rx,ry,rotate){const path=[];for(let i=0;i<=24;i++){const a=2*Math.PI*i/24;path.push(add(center,rotate?[0,ry*Math.cos(a),rx*Math.sin(a)]:[rx*Math.sin(a),ry*Math.cos(a),0]));}return tube(name,path,.010,6,'placeholder');}
function rotatePartY(part,degrees,pivot){if(!degrees)return part;const a=degrees*Math.PI/180,c=Math.cos(a),s=Math.sin(a),v=part.positions.slice(),px=pivot[0],pz=pivot[2];for(let i=0;i<v.length;i+=3){const x=v[i]-px,z=v[i+2]-pz;v[i]=px+x*c+z*s;v[i+2]=pz-x*s+z*c;}return {...part,positions:v};}
function rotatePartZ(part,degrees,pivot){if(!degrees)return part;const a=degrees*Math.PI/180,c=Math.cos(a),s=Math.sin(a),v=part.positions.slice(),px=pivot[0],py=pivot[1];for(let i=0;i<v.length;i+=3){const x=v[i]-px,y=v[i+1]-py;v[i]=px+x*c-y*s;v[i+1]=py+x*s+y*c;}return {...part,positions:v};}
function thickenWheelRim(part,factor=1.30){if(part.component!=='rim'||!/wheel/i.test(part.name||''))return {...part};const v=part.positions.slice();let lo=Infinity,hi=-Infinity;for(let i=0;i<v.length;i+=3){lo=Math.min(lo,v[i]);hi=Math.max(hi,v[i]);}const cx=(lo+hi)/2;for(let i=0;i<v.length;i+=3)v[i]=cx+(v[i]-cx)*factor;return {...part,positions:v,wheelThicknessScale:factor};}
function shiftPart(part,dx=0,dy=0,dz=0){
 const v=part.positions.slice();for(let i=0;i<v.length;i+=3){v[i]+=dx;v[i+1]+=dy;v[i+2]+=dz;}return {...part,positions:v};
}
function connectedComponents(part){
 const n=part.positions.length/3,adj=Array.from({length:n},()=>[]);for(let i=0;i<part.indices.length;i+=3){const a=part.indices[i],b=part.indices[i+1],c=part.indices[i+2];adj[a].push(b,c);adj[b].push(a,c);adj[c].push(a,b);}const seen=new Uint8Array(n),out=[];for(let root=0;root<n;root++){if(seen[root])continue;const stack=[root],vs=[];seen[root]=1;while(stack.length){const q=stack.pop();vs.push(q);for(const w of adj[q])if(!seen[w]){seen[w]=1;stack.push(w);}}out.push(vs);}return out;
}
function transformTubChassis(part,p){
 const v=part.positions.slice(),trackScale=(1.331367+p.wheelTrackIncrease/2)/1.331367;
 for(const comp of connectedComponents(part)){let minY=Infinity,maxY=-Infinity,minZ=Infinity,maxZ=-Infinity;for(const i of comp){const y=v[i*3+1],z=v[i*3+2];minY=Math.min(minY,y);maxY=Math.max(maxY,y);minZ=Math.min(minZ,z);maxZ=Math.max(maxZ,z);}const isUpper=minY>1.35&&maxY>1.65;const isRearAxle=maxY<1.20&&minZ>1.70&&maxZ<2.30;for(const i of comp){if(isUpper)v[i*3+1]-=p.upperWagonLower;if(isRearAxle)v[i*3]*=trackScale;}}
 return {...part,positions:v};
}
function transformBaselinePart(part,p){
 let q=thickenWheelRim(part,p.wheelThickness),name=(q.name||'').toLowerCase();
 if(name==='original wagon tub and fixed chassis')q=transformTubChassis(q,p);
 if(name==='existing front bench, two seat positions')q=shiftPart(q,0,-p.upperWagonLower,0);
 if(name==='original front axle'&&p.wheelTrackIncrease){const v=q.positions.slice(),scale=(1.331367+p.wheelTrackIncrease/2)/1.331367;for(let i=0;i<v.length;i+=3)v[i]*=scale;q={...q,positions:v};}
 if(/wheel/.test(name)&&q.component){const side=/left/.test(name)?-1:(/right/.test(name)?1:0);if(side)q=shiftPart(q,side*p.wheelTrackIncrease/2,0,0);}
 return q;
}
function barrelSurface(name,center,axis,length,endR,midR,sides=14,group='cargoWood'){
 const a=norm(axis),ref=Math.abs(dot(a,[0,1,0]))>.92?[0,0,1]:[0,1,0],u=norm(cross(a,ref)),v=norm(cross(a,u)),rings=8,positions=[],indices=[];
 for(let i=0;i<=rings;i++){const t=i/rings,r=endR+(midR-endR)*Math.pow(Math.sin(Math.PI*t),.78),c=add(center,mul(a,(t-.5)*length));for(let j=0;j<sides;j++){const q=2*Math.PI*j/sides;positions.push(...add(c,add(mul(u,r*Math.cos(q)),mul(v,r*Math.sin(q)))));if(i<rings){const n=i*sides+j,m=i*sides+(j+1)%sides;indices.push(n,m,n+sides,m,m+sides,n+sides);}}}
 const c0=positions.length/3;positions.push(...add(center,mul(a,-length/2)));const c1=positions.length/3;positions.push(...add(center,mul(a,length/2)));for(let j=0;j<sides;j++){const n=(j+1)%sides;indices.push(c0,n,j);const o=rings*sides;indices.push(c1,o+j,o+n);}return {name,group,positions,indices};
}
function barrelRadiusAt(t,endR,midR){return endR+(midR-endR)*Math.pow(Math.sin(Math.PI*t),.78);}
// Cloth keeps its bulk at the open ends and compresses only beneath its ties.
function fabricRadiusAt(t,radius,ties){
 return radius*(1+.032*Math.exp(-Math.pow(t/.055,2))+.032*Math.exp(-Math.pow((1-t)/.055,2))-.115*ties.reduce((sum,x)=>sum+Math.exp(-Math.pow((t-x)/.022,2)),0));
}
function fabricRoll(name,center,axis,length,radius,ties,material='hideBacking'){
 const a=norm(axis),u=norm(cross(a,Math.abs(a[1])>.9?[0,0,1]:[0,1,0])),v=cross(a,u),positions=[],indices=[],uv=[],normals=[],rings=80,sides=32;
 for(let i=0;i<=rings;i++){
  const t=i/rings,r=fabricRadiusAt(t,radius,ties),dr=(fabricRadiusAt(Math.min(1,t+.0001),radius,ties)-fabricRadiusAt(Math.max(0,t-.0001),radius,ties))/(length*.0002),c=add(center,mul(a,(t-.5)*length));
  for(let j=0;j<=sides;j++){
   const q=j/sides*Math.PI*2,radial=add(mul(u,Math.cos(q)),mul(v,Math.sin(q))),irregular=1+.008*Math.sin(q*3+t*8)*Math.sin(Math.PI*t);
   positions.push(...add(c,mul(radial,r*irregular)));normals.push(...norm(sub(radial,mul(a,dr))));uv.push(t,j/sides);
   if(i<rings&&j<sides){const n=i*(sides+1)+j,m=n+sides+1;indices.push(n,n+1,m,n+1,m+1,m);}
  }
 }
 for(const end of [0,1]){
  const c=add(center,mul(a,(end-.5)*length)),ci=positions.length/3;positions.push(...c);normals.push(...mul(a,end?1:-1));uv.push(.5,.5);
  const start=positions.length/3;
  for(let j=0;j<=sides;j++){const q=j/sides*Math.PI*2,radial=add(mul(u,Math.cos(q)),mul(v,Math.sin(q)));positions.push(...add(c,mul(radial,fabricRadiusAt(end,radius,ties))));normals.push(...mul(a,end?1:-1));uv.push(.5+.48*Math.cos(q),.5+.48*Math.sin(q));if(j<sides)indices.push(ci,start+j+(end?0:1),start+j+(end?1:0));}
 }
 return {name,group:'fabric',material,positions,normals,uv,indices,warpApplied:true,fabricTies:ties};
}
function addLanternPlaceholder(parts,name,x,baseY,z,rotDeg=0,scale=1){
 const w=.275*scale,h=.43*scale,pivot=[x,baseY,z],local=[];
 local.push(box(name+' upper cap',[x,baseY+h-.03*scale,z],[w+.035*scale,.045*scale,w+.035*scale],'placeholder'));
 local.push(box(name+' lower cap',[x,baseY+.02*scale,z],[w+.025*scale,.045*scale,w+.025*scale],'placeholder'));
 for(const sx of [-1,1])for(const sz of [-1,1])local.push(box(name+' corner '+sx+' '+sz,[x+sx*w/2,baseY+h*.52,z+sz*w/2],[.020*scale,h*.78,.020*scale],'placeholder'));
 local.push(box(name+' interior',[x,baseY+h*.52,z],[.15*scale,.30*scale,.15*scale],'placeholder'));
 local.push(box(name+' front latch',[x,baseY+h*.55,z+w/2+.025*scale],[.08*scale,.12*scale,.035*scale],'placeholder'));
 local.push(ring(name+' handle',[x,baseY+h+.055*scale,z],.053*scale,.065*scale,false));
 for(const q of local)parts.push(rotatePartY(q,rotDeg,pivot));
}
function tarpSurface(name,profiles,hoopR,foot){
 const rows=[],sub=6,clearance=hoopR+.050,cols=profiles[0].length;
 function skin(q,rowT,colT,zJitter=0){
  const vx=q[0],vy=q[1]-foot,l=Math.hypot(vx,vy)||1;
  const edge=Math.pow(Math.abs(colT-.5)*2,5),ridge=Math.max(0,1-Math.abs(colT-.5)*2);
  const outward=clearance+.004+.007*(.5+.5*Math.sin(rowT*17.3+colT*11.9));
  const sag=.010*Math.sin(Math.PI*rowT)*Math.sin(Math.PI*colT);
  const edgeDrop=edge*(.045+.022*Math.sin(rowT*9.6+colT*15.2));
  return [q[0]+vx/l*outward,q[1]+vy/l*outward-sag-edgeDrop,q[2]+zJitter];
 }
 const frontRow=[];for(let j=0;j<cols;j++){const ct=j/(cols-1),jag=-.18-.055*Math.sin(j*1.47)-.028*Math.sin(j*3.19+.4);frontRow.push(skin(profiles[0][j],0,ct,jag));}rows.push(frontRow);
 for(let h=0;h<profiles.length-1;h++)for(let s=1;s<=sub;s++){const t=s/(sub+1),rt=(h+t)/(profiles.length-1),row=[];for(let j=0;j<cols;j++){const ct=j/(cols-1),q=lerp(profiles[h][j],profiles[h+1][j],t);row.push(skin(q,rt,ct,0));}rows.push(row);}
 const last=profiles.at(-1),rearRow=[];for(let j=0;j<cols;j++){const ct=j/(cols-1),jag=.20+.050*Math.sin(j*1.31+.6)+.030*Math.sin(j*3.03);rearRow.push(skin(last[j],1,ct,jag));}rows.push(rearRow);
 const positions=[],indices=[];for(const row of rows)for(const p of row)positions.push(...p);for(let i=0;i<rows.length-1;i++)for(let j=0;j<cols-1;j++){const a=i*cols+j,b=a+1,c=a+cols,d=c+1;indices.push(a,c,b,b,c,d);}return {name,group:'tarp',positions,indices};
}
function ropeLoop(name,c,u,v,ru,rv,ropeRadius=.022,turns=1,advance=[0,0,0]){const path=[],steps=16*turns;for(let i=0;i<=steps;i++){const a=2*Math.PI*turns*i/steps;path.push(add(add(c,mul(advance,i/steps-.5)),add(mul(u,ru*Math.cos(a)),mul(v,rv*Math.sin(a)))));}return tube(name,path,ropeRadius,6,'rope');}
function softenClosedLoop(points,iterations=2){
 let pts=points.map(p=>p.slice());
 for(let k=0;k<iterations;k++){
  const next=[];
  for(let i=0;i<pts.length;i++){
   const a=pts[i],b=pts[(i+1)%pts.length];
   next.push(lerp(a,b,.24),lerp(a,b,.76));
  }
  pts=next;
 }
 pts.push(pts[0].slice());
 return pts;
}
function convexOffsetLoop(points,clearance){
 const cross2=(a,b,c)=>(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);
 const sorted=points.slice().sort((a,b)=>a[0]-b[0]||a[1]-b[1]),lo=[],hi=[];
 for(const q of sorted){while(lo.length>1&&cross2(lo.at(-2),lo.at(-1),q)<=1e-10)lo.pop();lo.push(q);}
 for(const q of sorted.slice().reverse()){while(hi.length>1&&cross2(hi.at(-2),hi.at(-1),q)<=1e-10)hi.pop();hi.push(q);}
 const hull=lo.slice(0,-1).concat(hi.slice(0,-1));
 return hull.map((q,i)=>{const a=hull[(i+hull.length-1)%hull.length],b=hull[(i+1)%hull.length],edge0=norm([q[1]-a[1],a[0]-q[0]]),edge1=norm([b[1]-q[1],q[0]-b[0]]),scale=clearance/Math.max(.1,1+dot(edge0,edge1));return add(q,mul(add(edge0,edge1),scale));});
}
function fittedCrossBinding(parts,name,c,tangent,outward,r,poleT,poleN,poleR,rectHalfHeight=0){
 const t=norm(tangent),n=norm(outward),ropeRadius=.012,wrapPitch=.013;
 // A taut rope follows the convex boundary of the two intersecting timbers.
 // The two diagonal pairs form a compact X, with the second pair crossing over.
 for(const hand of [-1,1])for(const wrap of [-1,1]){
  const cs=Math.SQRT1_2,sn=hand*Math.SQRT1_2,offset=wrap*wrapPitch,cloud=[];
  const hoopS=-cs*offset/sn,poleS=(poleT+sn*offset)/cs;
  for(let j=0;j<32;j++){const a=j*Math.PI/16;cloud.push([hoopS+r/Math.abs(sn)*Math.cos(a),r*Math.sin(a)]);if(!rectHalfHeight)cloud.push([poleS+poleR/cs*Math.cos(a),poleN+poleR*Math.sin(a)]);}
  if(rectHalfHeight)for(const x of [-1,1])for(const y of [-1,1])cloud.push([poleS+x*poleR/cs,poleN+y*rectHalfHeight]);
  const clearance=ropeRadius+.009,loop=convexOffsetLoop(cloud,clearance),local=[];
  for(let i=0;i<loop.length;i++){
   const a=loop[i],b=loop[(i+1)%loop.length],edgeNormal=norm([b[1]-a[1],a[0]-b[0]]),steps=Math.max(1,Math.ceil(Math.hypot(...sub(b,a))/.018));
   for(let j=0;j<steps;j++){
    let q=lerp(a,b,j/steps);
    // Lift the crossing strand only where it passes over the first pair.
    // The rest of each wrap remains snug against the timber.
    if(hand>0){const d=Math.min(Math.abs(q[0]-wrapPitch),Math.abs(q[0]+wrapPitch)),lift=Math.sqrt(Math.max(0,(ropeRadius*2+.003)**2-d*d));q=add(q,mul(edgeNormal,lift));}
    local.push([cs*q[0]-sn*offset,sn*q[0]+cs*offset,q[1]]);
   }
  }
  local.push(local[0].slice());
  const path=local.map(q=>add(c,add(mul(t,q[0]),add([0,0,q[1]],mul(n,q[2])))));
  const part=tube(name+' '+(hand<0?'diag A':'diag B')+' wrap '+(wrap<0?'1':'2'),path,ropeRadius,6,'rope');
  part.binding={r,poleT,poleN,poleR,rectHalfHeight,ropeRadius,local};parts.push(part);
 }
}
function lashing(parts,name,c,tangent,outward,r,smallR=.055,mergeDepth=.11,anchor=null){
 const delta=anchor?sub(anchor,c):mul(outward,-r-smallR+mergeDepth);
 fittedCrossBinding(parts,name,c,tangent,outward,r,dot(delta,norm(tangent)),dot(delta,norm(outward)),smallR);
}
function ridgeXLashing(parts,name,z,peakH,beamY,r){
 fittedCrossBinding(parts,name,[0,peakH,z],[1,0,0],[0,1,0],r,0,beamY-peakH,.125,.11);
}
function rotatePointZ(point,degrees,pivot){
 if(!degrees)return point.slice();const a=degrees*Math.PI/180,c=Math.cos(a),ss=Math.sin(a),x=point[0]-pivot[0],y=point[1]-pivot[1];
 return [pivot[0]+x*c-y*ss,pivot[1]+x*ss+y*c,point[2]];
}
function railReturn(parts,name,start,side,railX,railY,z){
 const center=[railX,railY,z],end=[railX+side*.195,railY+.012,z];
 // A taut run ends in a complete rail hitch, not inside an arbitrary face.
 const approach=[railX+side*.235,railY+.142,z];
 const returning=tube(name,[start,lerp(start,approach,.55),approach,end],.017,6,'rope');returning.assembly='cargoReturn';
 const total=returning.uv[(returning.tubeSamples-1)*returning.tubeSides*2];for(let i=0;i<returning.uv.length;i+=2)returning.uv[i]/=total;
 parts.push(returning);
 const hitch=tube(name+' complete rail hitch',roundedRectPath(center,.196,.128,.029),.017,6,'rope');hitch.assembly='cargoHitch';parts.push(hitch);
}
function boxCargoLashing(parts,name,center,w,h,d,rotZ,side,railX,railY){
 for(const [i,zoff] of [[1,-d*.27],[2,d*.27]]){
  const path=roundedRectPath(center,w/2+.021,h/2+.021,.025,zoff).map(q=>rotatePointZ(q,rotZ,center));
  parts.push(tube(name+' box wrap '+i,path,.017,6,'rope'));
  const start=rotatePointZ([center[0]-side*(w/2+.021),center[1]+h/2-.006,center[2]+zoff],rotZ,center);
  railReturn(parts,name+' rail return '+i,start,side,railX,railY,center[2]+zoff);
 }
}
function barrelCargoLashing(parts,name,center,length,radius,side,railX,railY,endRadius=radius*(.235/.305),fabric=false){
 for(const [i,zoff] of [[1,-length*.27],[2,length*.27]]){
  const z=center[2]+zoff,rr=(fabric?fabricRadiusAt(.23,radius,[.23,.77]):barrelRadiusAt(.23,endRadius,radius))+.019;
  parts.push(ropeLoop(name+' barrel wrap '+i,[center[0],center[1],z],[1,0,0],[0,1,0],rr,rr,.017,1,[0,0,0]));
  const start=[center[0]-side*rr*.58,center[1]+rr*.8146,z];
  railReturn(parts,name+' rail return '+i,start,side,railX,railY,z);
 }
}
function woodDisplacement([x,y,z],amount,phase=0){return [amount*.32*Math.sin(y*1.41+z*.91+phase*.73)*Math.cos(x*.77+.5+phase*.19),amount*.25*Math.sin(x*1.37+z*1.18+.8+phase*.51)*Math.cos(y*.83+phase*.31),amount*.23*Math.sin(x*1.19-y*.74+.2+phase*.67)*Math.cos(z*1.13+phase*.23)];}
function applyWarp(part,p,tip){
 if(part.hullFitted)return part; // Fitting is done after warp, so the cut stays inside the tub.
 const frameJoint=part.group==='rope'&&part.name.startsWith('Hoop ');
 const railRope=part.group==='rope'&&part.name.includes('rail return');
 if(railRope){const v=part.positions.slice(),closed=part.name.includes('complete rail hitch');for(let i=0;i<v.length;i+=3){const a=v.slice(i,i+3),q=sharedFrameWarp(a,p,tip),blend=closed?1:Math.pow(Math.floor(i/3/part.tubeSides)/Math.max(1,part.tubeSamples-1),2);for(let k=0;k<3;k++)v[i+k]=a[k]+(q[k]-a[k])*blend;}return {...part,positions:v,warpApplied:true};}
 if(['base','placeholder','interior','straw','avatar','metal','tarp','fabric','cargoWood'].includes(part.group)||part.group==='rope'&&!frameJoint)return part;
 const structure=part.group==='frame'||part.group==='mounts'||frameJoint;
 const factor=part.warpFactor??(part.group==='floor'?.26:part.group==='steps'?.26:part.group==='workbench'?.18:part.group==='filler'?.26:1);
 const v=part.positions.slice();
 for(let i=0;i<v.length;i+=3){const a=v.slice(i,i+3),q=structure?sharedFrameWarp(a,p,tip):add(a,woodDisplacement(a,p.woodWarp*factor,1.3));for(let k=0;k<3;k++)v[i+k]=q[k];}
 return {...part,positions:v,warpApplied:true};
}
function stockTubInterior(baseline){
 const tub=baseline.parts.find(q=>q.name==='Original wagon tub and fixed chassis'),planes=[],ends=[];
 // The stock tub has eight straight inner facets along its length. Its source
 // winding faces into the timber; reverse only the inward-sloping inner faces.
 for(let i=0;i<tub.indices.length;i+=3){
  const v=tub.indices.slice(i,i+3).map(j=>tub.positions.slice(j*3,j*3+3));
  const n=norm(cross(sub(v[1],v[0]),sub(v[2],v[0]))),z=v.map(q=>q[2]),y=v.map(q=>q[1]),cx=v.reduce((s,q)=>s+q[0],0)/3;
  if(Math.max(...z)-Math.min(...z)<4.5||Math.min(...y)<1.8||Math.max(...y)>3.1||n[1]>-.3||cx*n[0]<=0)continue;
  const normal=mul(n,-1),distance=dot(normal,v[0])+.006;
  if(!planes.some(a=>Math.hypot(...sub(a.normal,normal))<1e-6&&Math.abs(a.distance-distance)<1e-6))planes.push({normal,distance});
  ends.push([Math.min(...z),Math.max(...z)]);
 }
 if(planes.length!==8)throw new Error('Expected eight stock cargo-bed inner facets');
 return {planes,front:Math.max(...ends.map(e=>e[0]))+.015,rear:Math.min(...ends.map(e=>e[1]))};
}
function clipSolid(part,planes,complexCap=false){
 // Clip a convex solid and close every cut. Keeping the new cut faces avoids
 // open ends and underside holes when the dimension sliders cross a tub facet.
 let faces=[];
 for(let i=0;i<part.indices.length;i+=3)faces.push(part.indices.slice(i,i+3).map(j=>part.positions.slice(j*3,j*3+3)));
 const epsilon=1e-8,key=q=>q.map(x=>Math.round(x/epsilon)).join(','),distinct=points=>[...new Map(points.map(q=>[key(q),q])).values()];
 for(const {normal,distance} of planes){
  const clipped=[],cut=[];
  for(const face of faces){
   const out=[];
   for(let i=0;i<face.length;i++){
    const a=face[i],b=face[(i+1)%face.length],da=dot(normal,a)-distance,db=dot(normal,b)-distance,inside=da>=-epsilon,nextInside=db>=-epsilon;
    if(inside)out.push(a);
    if(inside!==nextInside){const q=lerp(a,b,da/(da-db));out.push(q);cut.push(q);}
   }
   const unique=distinct(out);if(unique.length>=3)clipped.push(unique);
  }
  const cap=distinct(cut);
  if(cap.length>=3&&complexCap){
   // Curved furniture can intersect a plane in a concave contour. Follow
   // the cut boundary edges instead of sorting all points around a centre.
   const edges=new Map(),nodes=new Map(),adj=new Map();
   for(const face of clipped)for(let j=0;j<face.length;j++){
    const a=face[j],b=face[(j+1)%face.length];if(Math.abs(dot(normal,a)-distance)>epsilon*4||Math.abs(dot(normal,b)-distance)>epsilon*4)continue;
    const ka=key(a),kb=key(b);if(ka===kb)continue;nodes.set(ka,a);nodes.set(kb,b);const k=[ka,kb].sort().join('/');edges.set(k,{a:ka,b:kb,count:(edges.get(k)?.count||0)+1});
   }
   const remaining=new Set();for(const [k,e] of edges)if(e.count===1){remaining.add(k);for(const [a,b] of [[e.a,e.b],[e.b,e.a]]){if(!adj.has(a))adj.set(a,[]);adj.get(a).push(b);}}
   const outward=mul(normal,-1),u=norm(cross(Math.abs(outward[1])>.9?[1,0,0]:[0,1,0],outward)),v=cross(outward,u);
   while(remaining.size){
    const e=edges.get(remaining.values().next().value),loop=[e.a];let previous=e.a,current=e.b;remaining.delete([previous,current].sort().join('/'));
    while(current!==loop[0]){loop.push(current);const next=(adj.get(current)||[]).find(n=>remaining.has([current,n].sort().join('/')));if(!next)throw new Error('Open furniture cut: '+part.name);remaining.delete([current,next].sort().join('/'));previous=current;current=next;}
    let points=loop.map(k=>nodes.get(k)),poly=points.map(q=>[dot(q,u),dot(q,v)]);let result;
    try{result=triangulate(poly);}catch(e){throw new Error('Invalid furniture cut: '+part.name+' ('+points.length+' boundary points): '+e.message);}
    for(let j=0;j<result.triangles.length;j+=3){let ids=result.triangles.slice(j,j+3);if(result.sign<0)ids.reverse();clipped.push(ids.map(i=>points[i]));}
   }
  }else if(cap.length>=3){
   const center=mul(cap.reduce((a,b)=>add(a,b),[0,0,0]),1/cap.length),outward=mul(normal,-1);
   const u=norm(cross(Math.abs(outward[1])>.9?[1,0,0]:[0,1,0],outward)),v=cross(outward,u);
   cap.sort((a,b)=>Math.atan2(dot(sub(a,center),v),dot(sub(a,center),u))-Math.atan2(dot(sub(b,center),v),dot(sub(b,center),u)));
   clipped.push(cap);
  }
  faces=clipped;if(!faces.length)return null;
 }
 const positions=[],indices=[],ids=new Map();
 const id=q=>{const k=key(q);if(!ids.has(k)){ids.set(k,positions.length/3);positions.push(...q);}return ids.get(k);};
 for(const face of faces){
  const a=mul(face.reduce((sum,q)=>add(sum,q),[0,0,0]),1/face.length);
  for(let j=0;j<face.length;j++){
   const b=face[j],c=face[(j+1)%face.length];
   if(Math.hypot(...cross(sub(b,a),sub(c,a)))>1e-10)indices.push(id(a),id(b),id(c));
  }
 }
 return indices.length?{...part,positions,indices,hullFitted:true,wood:true}:null;
}
function buildFittedSidewalls(parts,p,baseline,tip){
 const hull=stockTubInterior(baseline),frontPlane={normal:[0,0,1],distance:hull.front};
 const end=Math.min(hull.rear-.030,p.fillerZ+p.fillerSizeZ/2),capFront=end-.14;
 const fit=(q,extra)=>{
  const fitted=clipSolid(applyWarp(q,p,tip),[...hull.planes,frontPlane,...extra]);
  if(fitted)parts.push(fitted);
 };
 for(const side of [-1,1]){
  const c=[side*p.fillerX,p.fillerY,p.fillerZ],q=box('Full-length angled cabin side filler '+side,c,[p.fillerSizeX,p.fillerSizeY,p.fillerSizeZ],'filler');
  q.warpFactor=.28;
  fit(rotatePartZ(q,side*p.fillerRoll,c),[{normal:[0,0,-1],distance:-(capFront+.012)}]);
  // One broad, fitted end cheek closes the wall and returns into the curved tub.
  // The inner edge follows the short wall's slope; the outer face is cut to the
  // stock tub. This replaces the stacked block at the old board termination.
  const angle=p.fillerRoll*Math.PI/180,lower=Math.max(.72,p.fillerX-Math.cos(angle)*p.fillerSizeX/2-Math.sin(angle)*p.fillerSizeY/2-.035);
  const top=Math.max(p.fillerY+Math.sin(angle)*p.fillerSizeX/2,2.91),base=p.floorHeight-.035;
  const cheek=box('Fitted rear sidewall cap '+side,[side*(lower+1.79)/2,(base+top)/2,(capFront+end)/2],[1.79-lower,top-base,end-capFront],'filler');
  cheek.warpFactor=0;cheek.color=[.43,.31,.19];
  const inwardSlope=Math.min(.48,Math.max(.08,(1.55-lower)/Math.max(.25,top-base)));
  fit(cheek,[{normal:[side,-inwardSlope,0],distance:lower-inwardSlope*base},{normal:[0,0,1],distance:capFront},{normal:[0,0,-1],distance:-end}]);
 }
 // Close the shallow void beneath the flat floor with an apron cut to the same
 // cargo-bed curve. The stock tub and the approved floor/stairs are untouched.
 const apron=box('Curved rear floor infill fascia',[0,p.floorHeight-.35,hull.rear-.080],[p.floorWidth,.64,.08],'filler');
 apron.color=[.42,.30,.18];apron.warpFactor=0;
 fit(apron,[]);
}
function poleContact(profile,side,position,r){
 const curve=spline(profile,24),at=(curve.length-1)*(side<0?position/2:1-position/2),i=Math.floor(at);
 const c=lerp(curve[i],curve[i+1],at-i),t=norm(sub(curve[i+1],curve[Math.max(0,i-1)]));
 let outward=norm(cross(t,[0,0,1]));if(dot(outward,[c[0],c[1]-2.985,0])<0)outward=mul(outward,-1);
 return {c,t,outward,anchor:add(c,mul(outward,-(r+.055-.11)))};
}
function rearRollFrameReference(profile,p,tip){
 // A fixed upper-arch datum preserves the meaning of saved roll-height offsets.
 // It is independent of the adjustable longitudinal poles and banner mount.
 const c=lerp(profile[7],profile[6],.08),t=norm(sub(profile[8],profile[6]));
 let outward=norm(cross(t,[0,0,1]));if(dot(outward,[c[0],c[1]-2.985,0])<0)outward=mul(outward,-1);
 const point=add(add(c,mul(outward,-(p.hoopDiameter/2+.055-.085))),[0,.045,.18]);
 return sharedFrameWarp(point,p,tip)[1]-.09;
}
function buildOriginal(input,baseline){
 const p=sanitize(input),parts=baseline.parts.map(x=>transformBaselinePart(x,p)),baselineCount=baseline.parts.length,r=p.hoopDiameter/2,half=p.hoopWidth/2-r,foot=2.985,peak=p.frameTop-r;
 const front=Math.min(p.frontHoopZ,p.rearHoopZ-.60),rear=Math.max(p.rearHoopZ,front+.60),hoopSpan=rear-front,frameCenter=(front+rear)/2,frameZShift=frameCenter-.50,tip=rear+p.beamOverhang,beamY=p.frameTop-.23,hoopZ=[],profiles=[];let bannerAnchor=null;
 for(let h=0;h<4;h++){
  const z=front+h*hoopSpan/3,peakH=peak+[0,-.009,.005,-.004][h],rise=peakH-foot,bulge=p.hoopBow;
  const shoulder=(p.shoulderCurve-.5)*2,crown=(p.crownCurve-.5)*2,mid=(p.midSideCurve-.5)*2;
  const midBend=mid*(mid<0?.05:.115);
  const left=[[-half,foot,z],[-half-bulge,foot+rise*.27,z],[-half*(.99-.08*shoulder-midBend),foot+rise*(.58-.08*shoulder),z],[-half*(.74-.08*shoulder),foot+rise*(.78-.08*shoulder),z],[-half*(.34+.09*crown),foot+rise*(.94+.035*crown),z],[0,peakH,z]];
  const profile=left.concat(left.slice(0,-1).reverse().map(([x,y,z])=>[-x,y,z]));profiles.push(profile);hoopZ.push(z);
  parts.push({...tube('Main transverse hoop '+(h+1),spline(profile),r,10,'frame',.036),wood:true,warpSeed:1.3+h*2.1});
 }
 const center=hewn('Single rectangular center beam, rear extension '+p.beamOverhang.toFixed(2)+' m',[0,beamY,front-.1],[0,beamY,tip],.25,.22,'frame',4,.018,24);center.centerBeam=true;center.warpSeed=3.7;parts.push(center);
 for(let h=0;h<4;h++)ridgeXLashing(parts,'Hoop '+(h+1)+' center spine binding',hoopZ[h],profiles[h][5][1],beamY,r);
 if(p.showTarp)parts.push(tarpSurface('Lox-fur tarp shape study',profiles,r,foot));
 // Fitted side mounting rails; no decorative wooden pegs.
 for(const side of [-1,1]){
  const x=side*half;
  const rail=hewn('Fitted side mounting rail '+side,[x,foot-.015,front-.25],[x,foot-.015,rear+.25],.36,.22,'mounts',side+7,.035,22);rail.warpSeed=side<0?2.2:5.8;parts.push(rail);

 }
 // Each pair follows the arch. Its four joint lashings use the same contacts.
 const longitudinalMerge=.11,rollFrameReference=rearRollFrameReference(profiles[3],p,tip),poleContacts=[];
 const longitudinalConfigs=[
  {label:'lower',position:p.lowerPolePosition},
  {label:'upper',position:p.upperPolePosition}
 ];
 let longitudinalCount=0;
 for(const side of [-1,1])for(const cfg of longitudinalConfigs){
  const contacts=[];
  for(let h=0;h<4;h++){
   const {c,t,outward,anchor}=poleContact(profiles[h],side,cfg.position,r);
   contacts.push(anchor);
   poleContacts.push({hoop:h+1,side,pair:cfg.label,center:sharedFrameWarp(c,p,tip),anchor:sharedFrameWarp(anchor,p,tip)});
   lashing(parts,'Hoop '+(h+1)+' '+(side<0?'left':'right')+' '+cfg.label+' joint',c,t,outward,r,.055,longitudinalMerge,anchor);
  }
  const path=[add(contacts[0],[0,0,-.18]),...contacts,add(contacts.at(-1),[0,0,.18])];
  if(side>0&&cfg.label==='upper')bannerAnchor=sharedFrameWarp(path.at(-1),p,tip);
  const lp={...tube('Small longitudinal pole '+(++longitudinalCount),spline(path,5),.055,9,'frame',.043),wood:true,warpSeed:7+longitudinalCount*1.4};parts.push(lp);
 }
 // Three-board partial divider behind the passenger compartment.
 const dividerPostDepth=.10,dividerPostWidth=.10,dividerPostZ=-2.193519+p.dividerZ,dividerHalfWidth=p.dividerWidth/2,dividerPostX=dividerHalfWidth-.0323215;
 const dividerBaseY=2.60+p.dividerLift,dividerBoardHeight=.45,dividerBoardDepth=.12,dividerUpperBoardY=4.23+p.dividerLift,dividerMiddleBoardY=dividerUpperBoardY-dividerBoardHeight-p.dividerBoardGap,dividerLowerBoardY=dividerMiddleBoardY-dividerBoardHeight-p.dividerBoardGap,dividerTopY=dividerUpperBoardY+dividerBoardHeight/2+.12;
 for(const side of [-1,1]){const post=hewn('Front passenger divider post extension '+side,[side*dividerPostX,dividerBaseY,dividerPostZ],[side*dividerPostX,dividerTopY,dividerPostZ],dividerPostDepth,dividerPostWidth,'partition',60+(side>0?1:0),.010,14);post.warpFactor=.40;post.warpSeed=side<0?2.1:6.4;parts.push(post);}
 const dividerBoardZ=dividerPostZ+dividerPostDepth/2+dividerBoardDepth/2;
 for(const [name,y,seed] of [['lower',dividerLowerBoardY,1.4],['middle',dividerMiddleBoardY,4.9],['upper',dividerUpperBoardY,8.3]]){const q=hewn('Front passenger divider '+name+' board',[-dividerHalfWidth,y,dividerBoardZ],[dividerHalfWidth,y,dividerBoardZ],dividerBoardDepth,dividerBoardHeight,'partition',51+Math.round(seed),.012,9);q.warpFactor=.26;q.warpSeed=seed;parts.push(q);}
 // Adjustable transverse floor insert.
 const floorRear=3.42,floorFront=-1.94,floorWidth=p.floorWidth,boardCount=12,boardDepth=(floorRear-floorFront)/boardCount;
 for(let i=0;i<boardCount;i++){const z=floorFront+(i+.5)*boardDepth,q=hewn('Transverse floor board '+(i+1),[-floorWidth/2,p.floorHeight-.07,z],[floorWidth/2,p.floorHeight-.07,z],boardDepth-.012,.14,'floor',i+11,.012,9);q.warpSeed=.8+i*.71;parts.push(q);}
 // Fit the cabin insert to the stock curved tub, without editing the chassis.
 buildFittedSidewalls(parts,p,baseline,tip);
 // Basic vanilla wood/straw bed sizing proxy. Port side = -X; headboard at front.
 const bedWidth=1.08,bedLength=2.24,bedOuterX=-1.70+p.bedXShift,bedInnerX=bedOuterX+bedWidth,bedHeadZ=-2.10+p.bedZShift,bedFootZ=bedHeadZ+bedLength,bedCenterX=(bedOuterX+bedInnerX)/2,bedCenterZ=(bedHeadZ+bedFootZ)/2,bedRailH=.14,bedRailW=.10,bedRailY=p.floorHeight+bedRailH/2;
 const bo=hewn('Vanilla bed proxy outer rail',[bedOuterX,bedRailY,bedHeadZ],[bedOuterX,bedRailY,bedFootZ],bedRailW,bedRailH,'floor',71,.014,16);bo.warpSeed=2.7;parts.push(bo);
 const bi=hewn('Vanilla bed proxy inner rail',[bedInnerX,bedRailY,bedHeadZ],[bedInnerX,bedRailY,bedFootZ],bedRailW,bedRailH,'floor',72,.014,16);bi.warpSeed=5.2;parts.push(bi);
 const bf=hewn('Vanilla bed proxy foot rail',[bedOuterX,bedRailY,bedFootZ],[bedInnerX,bedRailY,bedFootZ],bedRailW,bedRailH,'floor',73,.014,10);bf.warpSeed=7.3;parts.push(bf);
 for(const side of [-1,1]){const x=side<0?bedOuterX:bedInnerX,q=box('Vanilla bed proxy head post '+side,[x,p.floorHeight+.31,bedHeadZ],[.11,.62,.11],'floor');q.warpSeed=side<0?3.3:6.6;parts.push(q);}
 const bh=hewn('Vanilla bed proxy headboard',[bedOuterX,p.floorHeight+.53,bedHeadZ],[bedInnerX,p.floorHeight+.53,bedHeadZ],.12,.28,'floor',76,.014,10);bh.warpSeed=9.1;parts.push(bh);
 for(let i=0;i<6;i++){const z=bedHeadZ+.22+i*(bedLength-.44)/5,q=hewn('Vanilla bed proxy slat '+(i+1),[bedOuterX+.06,p.floorHeight+.17,z],[bedInnerX-.06,p.floorHeight+.17,z],.065,.055,'floor',80+i,.010,8);q.warpSeed=1.1+i*.73;parts.push(q);}
 parts.push(box('Vanilla bed proxy straw base',[bedCenterX,p.floorHeight+.245,bedCenterZ],[bedWidth-.13,.13,bedLength-.20],'straw'));parts.push(box('Vanilla bed proxy straw top',[bedCenterX-.025,p.floorHeight+.335,bedCenterZ-.06],[bedWidth-.22,.08,bedLength-.32],'straw'));parts.push(box('Vanilla bed proxy straw bolster',[bedCenterX,p.floorHeight+.41,bedHeadZ+.28],[bedWidth-.30,.12,.36],'straw'));
 // Workbench massing study on starboard side, 40% deeper/longer than the initial proxy.
 const workbenchCenterX=1.10+p.workbenchXShift,workbenchCenterZ=-.20+p.workbenchZShift,workbenchWidth=.62,workbenchLength=1.876,workbenchTopY=p.floorHeight+.86,workbenchTopH=.14;
 const wt=hewn('Workbench top',[workbenchCenterX,workbenchTopY,workbenchCenterZ-workbenchLength/2],[workbenchCenterX,workbenchTopY,workbenchCenterZ+workbenchLength/2],workbenchWidth,workbenchTopH,'workbench',101,.018,14);wt.warpSeed=3.8;parts.push(wt);
 for(const z of [workbenchCenterZ-workbenchLength*.38,workbenchCenterZ+workbenchLength*.38])for(const x of [workbenchCenterX-workbenchWidth*.34,workbenchCenterX+workbenchWidth*.34]){const leg=box('Workbench leg '+x.toFixed(2)+' '+z.toFixed(2),[x,p.floorHeight+.39,z],[.10,.78,.10],'workbench');leg.warpSeed=(x+2)*2.1+(z+2)*.9;parts.push(leg);}
 const ws=hewn('Workbench rear stretcher',[workbenchCenterX+workbenchWidth*.36,p.floorHeight+.36,workbenchCenterZ-workbenchLength*.38],[workbenchCenterX+workbenchWidth*.36,p.floorHeight+.36,workbenchCenterZ+workbenchLength*.38],.08,.10,'workbench',107,.012,10);ws.warpSeed=7.7;parts.push(ws);
 // Plain interior boxes and bulged barrels for placement.
 function addBarrel(name,center,axis,seed,scale=1){const h=.72*scale,endR=.235*scale,midR=.305*scale,wood=barrelSurface(name+' wooden staves',center,axis,h,endR,midR,14,'cargoWood');wood.warpFactor=.18;wood.warpSeed=seed;parts.push(wood);for(const [i,t] of [[1,.16],[2,.50],[3,.84]]){const c=add(center,mul(norm(axis),(t-.5)*h)),rr=barrelRadiusAt(t,endR,midR)+.018*scale;parts.push(barrelSurface(name+' iron hoop '+i,c,axis,.050*scale,rr,rr,14,'metal'));}return {height:h,endR,midR};}
 function addSimpleBox(name,x,y,z,seed,scale,rotationY=0,rotationZ=0){const w=.52*scale,h=.46*scale,d=.50*scale,pivot=[x,y,z],q=box(name,pivot,[w,h,d],'cargoWood');q.warpFactor=.08;q.warpSeed=seed;parts.push(rotatePartZ(rotatePartY(q,rotationY,pivot),rotationZ,pivot));return {topY:y+h/2,width:w,height:h,depth:d};}
 const barrelH=.72;addBarrel('Barrel 1',[p.barrel1X,p.floorHeight+barrelH/2,p.barrel1Z],[0,1,0],12.1);addBarrel('Barrel 2',[p.barrel2X,p.floorHeight+barrelH/2,p.barrel2Z],[0,1,0],16.7);
 const box1=addSimpleBox('Box 1',p.crate1X,p.floorHeight+.46*1.30/2,p.crate1Z,21.4,1.30,p.crate1Rot,0);
 const box2=addSimpleBox('Box 2',p.crate2X,p.floorHeight+p.crate2Y+.46*1.15/2,p.crate2Z,27.8,1.15,p.crate2Rot,0);
 const box3=addSimpleBox('Box 3',p.crate3X,p.floorHeight+.46*1.15/2,p.crate3Z,33.6,1.15,p.crate3Rot,0);
 addLanternPlaceholder(parts,'Box 1 Dvergr lantern',p.crate1X,box1.topY+p.box1LanternY,p.crate1Z,p.box1LanternRot,.82);
 // Exterior right: each cargo item gets its own restrained straps/tether. Shield intentionally has no rope.
 const rightRailX=half,rightRailY=foot-.015,leftRailX=-half,leftRailY=foot-.015;
 const rightBarrelCenter=[p.sideBarrelX,p.sideBarrelY,p.sideBarrelZ],rightBarrelScale=1.20;
 addBarrel('Right side hanging barrel',rightBarrelCenter,[0,0,1],42.3,rightBarrelScale);
 barrelCargoLashing(parts,'Right barrel lashing',rightBarrelCenter,.72*rightBarrelScale,.305*rightBarrelScale,1,rightRailX,rightRailY);
 let shield=barrelSurface('Right exterior round shield',[p.shieldX,p.shieldY,p.shieldZ],[1,0,0],.075,.50,.50,20,'cargoWood');shield.warpFactor=.05;shield.warpSeed=48.2;shield=rotatePartZ(shield,p.shieldAngle,[p.shieldX,p.shieldY,p.shieldZ]);parts.push(shield);
 let boss=barrelSurface('Right exterior shield boss',[p.shieldX+.055,p.shieldY,p.shieldZ],[1,0,0],.13,.13,.13,16,'metal');boss=rotatePartZ(boss,p.shieldAngle,[p.shieldX,p.shieldY,p.shieldZ]);parts.push(boss);
 const rb1=addSimpleBox('Right exterior box',p.rightBoxX,p.rightBoxY,p.rightBoxZ,57.1,1.15,0,p.rightBoxAngle);boxCargoLashing(parts,'Right box 1 lashing',[p.rightBoxX,p.rightBoxY,p.rightBoxZ],rb1.width,rb1.height,rb1.depth,p.rightBoxAngle,1,rightRailX,rightRailY);
 const rb2=addSimpleBox('Right exterior box 2',p.rightBox2X,p.rightBox2Y,p.rightBox2Z,58.4,1.15,0,p.rightBox2Angle);boxCargoLashing(parts,'Right box 2 lashing',[p.rightBox2X,p.rightBox2Y,p.rightBox2Z],rb2.width,rb2.height,rb2.depth,p.rightBox2Angle,1,rightRailX,rightRailY);
 const rbs=addSimpleBox('Right exterior small upper box',p.rightSmallBoxX,p.rightSmallBoxY,p.rightSmallBoxZ,58.9,0.8625,0,p.rightSmallBoxAngle);boxCargoLashing(parts,'Right small box lashing',[p.rightSmallBoxX,p.rightSmallBoxY,p.rightSmallBoxZ],rbs.width,rbs.height,rbs.depth,p.rightSmallBoxAngle,1,rightRailX,rightRailY);
 // Exterior left: box, two barrels and rolled fabric. The former rear saddlebag has been removed.
 const lb=addSimpleBox('Left exterior box',p.leftBoxX,p.leftBoxY,p.leftBoxZ,51.7,1.15,0,p.leftBoxAngle);boxCargoLashing(parts,'Left box lashing',[p.leftBoxX,p.leftBoxY,p.leftBoxZ],lb.width,lb.height,lb.depth,p.leftBoxAngle,-1,leftRailX,leftRailY);
 const leftBarrelCenter=[p.leftBarrelX,p.leftBarrelY,p.leftBarrelZ],leftBarrelScale=1.20;addBarrel('Left side hanging barrel',leftBarrelCenter,[0,0,1],61.3,leftBarrelScale);barrelCargoLashing(parts,'Left barrel lashing',leftBarrelCenter,.72*leftBarrelScale,.305*leftBarrelScale,-1,leftRailX,leftRailY);
 const leftSmallBarrelCenter=[p.leftSmallBarrelX,p.leftSmallBarrelY,p.leftSmallBarrelZ],leftSmallBarrelScale=.78;addBarrel('Left side upper small barrel',leftSmallBarrelCenter,[0,0,1],64.8,leftSmallBarrelScale);barrelCargoLashing(parts,'Left small barrel lashing',leftSmallBarrelCenter,.72*leftSmallBarrelScale,.305*leftSmallBarrelScale,-1,leftRailX,leftRailY);
 const fabricLength=workbenchLength*1.15,fabricRadius=.225*1.15,fabricCenter=[p.fabricX,p.fabricY,p.fabricZ];parts.push(fabricRoll('Left exterior rolled fabric',fabricCenter,[0,0,1],fabricLength,fabricRadius,[.23,.77]));barrelCargoLashing(parts,'Rolled fabric lashing',fabricCenter,fabricLength,fabricRadius,-1,leftRailX,leftRailY,.205*1.15,true);
 // 1.80m T-pose scale mannequin.
 const avatarBaseY=p.avatarInside?p.floorHeight:0,avatarX=p.avatarInside?0:3.05,avatarZ=p.avatarInside?.74:.55;
 parts.push(box('Avatar torso',[avatarX,avatarBaseY+1.19,avatarZ],[.38,.52,.20],'avatar'));parts.push(box('Avatar pelvis',[avatarX,avatarBaseY+.88,avatarZ],[.30,.18,.18],'avatar'));parts.push(box('Avatar head',[avatarX,avatarBaseY+1.64,avatarZ],[.23,.27,.23],'avatar'));parts.push(tube('Avatar left leg',[[avatarX-.10,avatarBaseY+.10,avatarZ],[avatarX-.10,avatarBaseY+.82,avatarZ]],.07,8,'avatar'));parts.push(tube('Avatar right leg',[[avatarX+.10,avatarBaseY+.10,avatarZ],[avatarX+.10,avatarBaseY+.82,avatarZ]],.07,8,'avatar'));parts.push(tube('Avatar left arm',[[avatarX-.18,avatarBaseY+1.38,avatarZ],[avatarX-.84,avatarBaseY+1.38,avatarZ]],.06,8,'avatar'));parts.push(tube('Avatar right arm',[[avatarX+.18,avatarBaseY+1.38,avatarZ],[avatarX+.84,avatarBaseY+1.38,avatarZ]],.06,8,'avatar'));parts.push(box('Avatar left foot',[avatarX-.10,avatarBaseY+.055,avatarZ+.07],[.13,.11,.28],'avatar'));parts.push(box('Avatar right foot',[avatarX+.10,avatarBaseY+.055,avatarZ+.07],[.13,.11,.28],'avatar'));
 // Rear stairs, with no decorative wooden pegs.
 const treadDepth=.56,treadThickness=p.stepThickness,stepZ=[floorRear+.30+p.stepOffset,floorRear+.90+p.stepOffset],stepTop=[p.floorHeight-p.stepDrop,p.floorHeight-2*p.stepDrop],supportX=p.stepWidth/2-.20;
 for(let i=0;i<2;i++)parts.push(hewn('Rear tread '+(i+1),[-p.stepWidth/2,stepTop[i]-treadThickness/2,stepZ[i]],[p.stepWidth/2,stepTop[i]-treadThickness/2,stepZ[i]],treadDepth,treadThickness,'steps',i+31,.025,11));
 const z0=stepZ[0],z1=stepZ[1],y0=stepTop[0]-treadThickness,y1=stepTop[1]-treadThickness,profile=[[3.22,p.floorHeight-.15],[3.41+p.stepOffset,p.floorHeight-.15],[z0-.22,y0],[z0+.20,y0],[z1-.26,y1],[z1+.20,y1],[z1+.25,y1-.15],[z1+.15,y1-.33],[3.22,p.floorHeight-.72]];
 for(const side of [-1,1])parts.push(stringer('Notched rectangular stair stringer '+side,side*supportX,profile,.19));
 parts.push(hewn('Rear floor underside stair attachment',[-p.stepWidth/2+.07,p.floorHeight-.20,3.29],[p.stepWidth/2-.07,p.floorHeight-.20,3.29],.28,.26,'steps',41,.024,8));
 // The preview uses the same rope suspension as the runtime lantern. Keep the
 // rope's own colour instead of inheriting the black metal placeholder colour.
 const rearLanternZ=tip+p.lanternZShift,beamUnderside=beamY-.11;
 const handleY=beamUnderside-.355;
 const lanternRope=(name,path,radius)=>{const q=tube(name,path,radius,8,'rope');q.group='placeholder';q.material='rope';q.color=[.55,.44,.28];parts.push(q);};
 const lanternAnchor=sharedFrameWarp([0,beamY-.130,rearLanternZ],p,tip),handleTop=[0,handleY+.065,rearLanternZ];
 lanternRope('PLACEHOLDER lantern beam rope wrap',roundedRectPath([0,beamY,rearLanternZ],.147,.130,.020).map(q=>sharedFrameWarp(q,p,tip)),.014);
 lanternRope('PLACEHOLDER lantern suspension rope',[lanternAnchor,add(lerp(lanternAnchor,handleTop,.5),[.003,0,0]),handleTop],.014);
 parts.push(ring('PLACEHOLDER lantern handle',[0,handleY,rearLanternZ],.053,.065,false));const top=handleY-.06,cy=top-.225,w=.275;
 parts.push(box('PLACEHOLDER Dvergr lantern upper cap',[0,top-.02,rearLanternZ],[w+.035,.045,w+.035],'placeholder'));parts.push(box('PLACEHOLDER Dvergr lantern lower cap',[0,top-.43,rearLanternZ],[w+.025,.045,w+.025],'placeholder'));for(const x of [-1,1])for(const z of [-1,1])parts.push(box('PLACEHOLDER lantern corner',[x*w/2,cy,rearLanternZ+z*w/2],[.020,.39,.020],'placeholder'));parts.push(box('PLACEHOLDER lantern interior',[0,cy,rearLanternZ],[.15,.30,.15],'placeholder'));
 const warped=parts.map(part=>applyWarp(part,p,tip));
 if(p.upperWagonLower>0){for(let i=baselineCount;i<warped.length;i++)warped[i]=shiftPart(warped[i],0,-p.upperWagonLower,0);}
 return {parts:warped,params:p,measurements:{hoopCount:4,longitudinalPoleCount:4,treadCount:2,hoopDiameter:p.hoopDiameter,outwardBowPerSide:p.hoopBow,hoopZ,beamTip:[0,beamY-p.upperWagonLower,tip],beamTop:beamY+.11-p.upperWagonLower,lowestHoopTop:p.frameTop-.009-p.upperWagonLower,stepTop:stepTop.map(y=>y-p.upperWagonLower),floorRear,floorBoardCount:boardCount,floorBoardDirection:'Across wagon',floorBoardDepth:boardDepth-.012,lanternBottom:top-.4525-p.upperWagonLower,headroomAtRidge:peak-r-p.floorHeight,wheelTrackIncrease:p.wheelTrackIncrease,upperWagonLower:p.upperWagonLower,actualFloorHeight:p.floorHeight-p.upperWagonLower,wheelRimWidthFactor:2.6*p.wheelThickness/1.30,spokeDiameterFactor:1.5,woodWarpPreview:p.woodWarp,wheelThickness:p.wheelThickness,stepThickness:p.stepThickness,dividerBoardGap:p.dividerBoardGap,dividerZ:p.dividerZ,dividerWidth:p.dividerWidth,bedProxyWidth:bedWidth,bedProxyLength:bedLength,bedProxyHeadZ:bedHeadZ,bedProxyOuterX:bedOuterX,bedXShift:p.bedXShift,bedZShift:p.bedZShift,workbenchXShift:p.workbenchXShift,workbenchZShift:p.workbenchZShift,workbenchLength,frontHoopZ:front,rearHoopZ:rear,hoopSpan,frameZShift,floorWidth:p.floorWidth,barrel1X:p.barrel1X,barrel1Z:p.barrel1Z,barrel2X:p.barrel2X,barrel2Z:p.barrel2Z,sideBarrelX:p.sideBarrelX,sideBarrelY:p.sideBarrelY,sideBarrelZ:p.sideBarrelZ,leftBarrelX:p.leftBarrelX,leftBarrelY:p.leftBarrelY,leftBarrelZ:p.leftBarrelZ,leftSmallBarrelX:p.leftSmallBarrelX,leftSmallBarrelY:p.leftSmallBarrelY,leftSmallBarrelZ:p.leftSmallBarrelZ,crate1X:p.crate1X,crate1Z:p.crate1Z,crate1Rot:p.crate1Rot,crate2X:p.crate2X,crate2Y:p.crate2Y,crate2Z:p.crate2Z,crate2Rot:p.crate2Rot,crate3X:p.crate3X,crate3Z:p.crate3Z,crate3Rot:p.crate3Rot,box1LanternRot:p.box1LanternRot,box1LanternY:p.box1LanternY,shieldX:p.shieldX,shieldY:p.shieldY,shieldZ:p.shieldZ,shieldAngle:p.shieldAngle,leftBoxX:p.leftBoxX,leftBoxY:p.leftBoxY,leftBoxZ:p.leftBoxZ,leftBoxAngle:p.leftBoxAngle,rightBoxX:p.rightBoxX,rightBoxY:p.rightBoxY,rightBoxZ:p.rightBoxZ,rightBoxAngle:p.rightBoxAngle,rightBox2X:p.rightBox2X,rightBox2Y:p.rightBox2Y,rightBox2Z:p.rightBox2Z,rightBox2Angle:p.rightBox2Angle,rightSmallBoxX:p.rightSmallBoxX,rightSmallBoxY:p.rightSmallBoxY,rightSmallBoxZ:p.rightSmallBoxZ,rightSmallBoxAngle:p.rightSmallBoxAngle,fabricX:p.fabricX,fabricY:p.fabricY,fabricZ:p.fabricZ,fillerX:p.fillerX,fillerY:p.fillerY,fillerZ:p.fillerZ,fillerSizeX:p.fillerSizeX,fillerSizeY:p.fillerSizeY,fillerSizeZ:p.fillerSizeZ,fillerRoll:p.fillerRoll,rearLanternZ,lanternZShift:p.lanternZShift,showTarp:!!p.showTarp,avatarInside:!!p.avatarInside},provenance:baseline.provenance,wheelChanges:baseline.wheel_changes,authoring:{profiles,bannerAnchor,rollFrameReference,poleContacts}};
}
function flatten(part){const positions=[],normals=[];for(let i=0;i<part.indices.length;i+=3){const ps=part.indices.slice(i,i+3).map(n=>part.positions.slice(n*3,n*3+3)),n=norm(cross(sub(ps[1],ps[0]),sub(ps[2],ps[0])));for(const v of ps){positions.push(...v);normals.push(...n);}}return {positions:new Float32Array(positions),normals:new Float32Array(normals)};}
const palette={base:[.35,.25,.17],frame:[.56,.41,.24],floor:[.46,.33,.20],steps:[.45,.31,.18],mounts:[.37,.27,.17],rope:[.56,.45,.29],placeholder:[.22,.21,.16],partition:[.44,.31,.19],interior:[.44,.37,.29],straw:[.67,.55,.26],workbench:[.42,.30,.18],cargoWood:[.44,.31,.19],metal:[.21,.22,.23],avatar:[.40,.44,.46],tarp:[.39,.28,.19],fabric:[.33,.26,.20],filler:[.42,.30,.18]};
function toGLB(model){const chunks=[],views=[],accessors=[],meshes=[],nodes=[],materials=[];let bytes=0;
 function accessor(a){const min=[Infinity,Infinity,Infinity],max=[-Infinity,-Infinity,-Infinity];for(let i=0;i<a.length;i++){min[i%3]=Math.min(min[i%3],a[i]);max[i%3]=Math.max(max[i%3],a[i]);}const bv=views.length;views.push({buffer:0,byteOffset:bytes,byteLength:a.byteLength,target:34962});chunks.push(new Uint8Array(a.buffer,a.byteOffset,a.byteLength));bytes+=a.byteLength;const id=accessors.length;accessors.push({bufferView:bv,componentType:5126,count:a.length/3,type:'VEC3',min,max});return id;}
 for(const part of model.parts){if(part.group==='avatar'||part.previewHidden)continue;const d=flatten(part),a=accessor(d.positions),n=accessor(d.normals);materials.push({name:part.name,pbrMetallicRoughness:{baseColorFactor:[...colorForPart(part),1],metallicFactor:0,roughnessFactor:1},doubleSided:true});meshes.push({name:part.name,primitives:[{attributes:{POSITION:a,NORMAL:n},material:materials.length-1,mode:4}]});nodes.push({name:part.name,mesh:meshes.length-1,extras:{group:part.group,placeholder:part.group==='placeholder',warpApplied:!!part.warpApplied,minSlots:part.minSlots}});}
 const gltf={asset:{version:'2.0',generator:'Nomad dimensioner 0.10.5 revision 3'},scene:0,scenes:[{name:'Nomad dimensioner 0.10.5 revision 3',nodes:nodes.map((_,i)=>i)}],nodes,meshes,materials,accessors,bufferViews:views,buffers:[{byteLength:bytes}],extras:{units:'meters',axes:'Y up; +Z rear',parameters:model.params,measurements:model.measurements,scope:'Adjustable stance study: wheel assemblies may move outward with axles extended to match, and the upper wagon assembly may move downward independently of wheels, axles, lower chassis and tongues. Four bowed corewood hoops, fitted joint lashings, custom fur-covered bed, functioning in-game workbench, and staged cargo. Native game materials and donor props are resolved by the DLL; this GLB is a color and geometry preview.',provenance:model.provenance,wheelChanges:model.wheelChanges}};
 const enc=new TextEncoder().encode(JSON.stringify(gltf)),jsonLength=(enc.length+3)&~3,binLength=(bytes+3)&~3,total=12+8+jsonLength+8+binLength,out=new ArrayBuffer(total),dv=new DataView(out),u8=new Uint8Array(out);dv.setUint32(0,0x46546c67,true);dv.setUint32(4,2,true);dv.setUint32(8,total,true);dv.setUint32(12,jsonLength,true);dv.setUint32(16,0x4e4f534a,true);u8.fill(32,20,20+jsonLength);u8.set(enc,20);let at=20+jsonLength;dv.setUint32(at,binLength,true);dv.setUint32(at+4,0x004e4942,true);at+=8;for(const chunk of chunks){u8.set(chunk,at);at+=chunk.length;}return out;
}
function tube(name,path,radius,sides=10,group='frame',variation=0){
 const raw=tubeRaw(name,path,radius,sides,group,variation),positions=[],indices=[],uv=[],normals=[];let distance=0;
 // Duplicate the circumference seam so the last face never crosses the whole atlas.
 for(let i=0;i<path.length;i++){
  if(i)distance+=Math.hypot(...sub(path[i],path[i-1]));
  for(let j=0;j<=sides;j++){
   const q=raw.positions.slice((i*sides+j%sides)*3,(i*sides+j%sides)*3+3);positions.push(...q);normals.push(...norm(sub(q,path[i])));
   if(group==='rope')uv.push(distance*6,j/sides);else uv.push(j/sides,distance/2);
   if(i<path.length-1&&j<sides){const a=i*(sides+1)+j,b=a+sides+1;indices.push(a,a+1,b,a+1,b+1,b);}
  }
 }
 for(let j=1;j<sides-1;j++){indices.push(0,j+1,j);const end=(path.length-1)*(sides+1);indices.push(end,end+j,end+j+1);}
 const part={name,group,positions,indices,uv,tubeSides:sides+1,tubeSamples:path.length};
 if(group==='rope')part.normals=normals;return part;
}
function hewn(name,a,b,width,height,group,seed=1,bevel=.018,slices=10){
 const q=hewnRaw(name,a,b,width,height,group,seed,bevel,slices),length=Math.hypot(...sub(b,a)),uv=[];
 for(let i=0;i<=slices;i++)for(let j=0;j<8;j++)uv.push(i/slices*length/2,j/8);return {...q,uv};
}
// Shared by the offline dimensioner and the meshes embedded in the game build.
// Native game materials are assigned at runtime; preview colors remain a shape study.
const cargoStages=[
 {id:'rear_lower_box',label:'Rear lower box',slots:1},
 {id:'rear_barrel',label:'Rear barrel',slots:3},
 {id:'rear_upper_box',label:'Rear stacked box',slots:5},
 {id:'left_roll',label:'Exterior bedroll',slots:7},
 {id:'right_barrel',label:'Right exterior barrel',slots:9},
 {id:'left_box',label:'Left exterior box',slots:11},
 {id:'left_barrel',label:'Left exterior barrel',slots:13},
 {id:'right_box',label:'Right exterior box',slots:15},
 {id:'right_box_2',label:'Right exterior box 2',slots:17},
 {id:'shield',label:'Wood shield',slots:19},
 {id:'left_small_barrel',label:'Small barrel on left box',slots:22,support:'left_box'},
 {id:'right_small_box',label:'Small box on right barrel',slots:24,support:'right_barrel'}
];
function stageForName(name){
 if(name==='Box 3')return 0;if(name.startsWith('Barrel 2 '))return 1;if(name==='Box 2')return 2;
 if(/Left exterior rolled fabric|Rolled fabric lashing/.test(name))return 3;
 if(/Right side hanging barrel|Right barrel lashing/.test(name))return 4;
 if(/Left exterior box|Left box lashing/.test(name))return 5;
 if(/Left side hanging barrel|Left barrel lashing/.test(name))return 6;
 if(/Right exterior box 2|Right box 2 lashing/.test(name))return 8;
 if(/Right exterior small upper box|Right small box lashing/.test(name))return 11;
 if(/Right exterior box|Right box 1 lashing/.test(name))return 7;
 if(/Right exterior round shield|Right exterior shield boss|Shield hanger/.test(name))return 9;
 if(/Left side upper small barrel|Left small barrel lashing/.test(name))return 10;
 return -1;
}
function sharedFrameWarp(point,p,tip){
 const pin=Math.min(1,Math.max(0,(tip-point[2])/.35));
 return add(point,mul(woodDisplacement(point,p.woodWarp,1.3),pin));
}
function roundedRectPath(center,halfWidth,halfHeight,radius,zOffset=0){
 const path=[];
 for(let k=0;k<4;k++){
  const angle=k*Math.PI/2,cx=(k===0||k===3?1:-1)*(halfWidth-radius),cy=(k<2?1:-1)*(halfHeight-radius);
  for(let j=0;j<=3;j++){const a=angle+j*Math.PI/6;path.push([center[0]+cx+radius*Math.cos(a),center[1]+cy+radius*Math.sin(a),center[2]+zOffset]);}
 }
 path.push(path[0].slice());return path;
}
function surfaceMesh(name,map,nx,ny,group,material){
 const positions=[],indices=[],uv=[],normals=[];
 for(let y=0;y<=ny;y++)for(let x=0;x<=nx;x++){
  const u=x/nx,v=y/ny,q=map(u,v),du=sub(map(Math.min(1,u+.001),v),map(Math.max(0,u-.001),v)),dv=sub(map(u,Math.min(1,v+.001)),map(u,Math.max(0,v-.001)));
  const n=norm(cross(dv,du));positions.push(...q);normals.push(...n);uv.push(u,v);
  if(x<nx&&y<ny){const a=y*(nx+1)+x,b=a+nx+1;indices.push(a,b,a+1,a+1,b,b+1);}
 }
 return {name,group,material,positions,indices,uv,normals,warpApplied:true};
}
function ellipsoid(name,c,size,group,material){
 const q=surfaceMesh(name,(u,v)=>{const a=u*2*Math.PI,b=v*Math.PI;return add(c,[Math.cos(a)*Math.sin(b)*size[0]/2,Math.cos(b)*size[1]/2,Math.sin(a)*Math.sin(b)*size[2]/2]);},16,8,group,material);
 // Analytic normals remain well-defined at the collapsed UV poles.
 for(let i=0;i<q.positions.length;i+=3){const n=norm([0,1,2].map(j=>(q.positions[i+j]-c[j])/(size[j]*size[j])));q.normals.splice(i,3,...n);}
 for(let i=0;i<q.indices.length;i+=3)[q.indices[i+1],q.indices[i+2]]=[q.indices[i+2],q.indices[i+1]];
 return q;
}
function cushion(name,c,size){
 const signed=(x,p)=>Math.sign(x)*Math.pow(Math.abs(x),p);
 const q=surfaceMesh(name,(u,v)=>{const a=u*2*Math.PI,b=(v-.5)*Math.PI,r=Math.pow(Math.cos(b),.30);return [c[0]+size[0]/2*r*signed(Math.cos(a),.30),c[1]+size[1]/2*signed(Math.sin(b),.65),c[2]+size[2]/2*r*signed(Math.sin(a),.30)];},36,16,'interior','cloth');
 q.color=[.73,.73,.69];return q;
}
function buildTravelBed(parts,p){
 const outer=-1.72+p.bedXShift,inner=outer+1.12,head=-2.10+p.bedZShift,foot=head+2.44,cx=(outer+inner)/2,cz=(head+foot)/2;
 const timber=(q)=>{q.material='woodPlank';q.warpFactor=.20;parts.push(applyWarp(q,p,p.rearHoopZ+p.beamOverhang));};
 // A boarded platform meets the installed floor and is cut to the stock tub.
 for(const x of [outer+.08,inner-.08])timber(hewn('Travel bed side rail '+x,[x,p.floorHeight+.42,head+.06],[x,p.floorHeight+.42,foot-.06],.09,.14,'bedWood',71,.014,12));
 for(const z of [head+.06,foot-.06])timber(hewn('Travel bed end rail '+z,[outer+.08,p.floorHeight+.42,z],[inner-.08,p.floorHeight+.42,z],.10,.16,'bedWood',72,.014,8));
 for(const x of [outer+.08,inner-.08])timber(hewn('Travel bed platform side '+x,[x,p.floorHeight+.215,head+.06],[x,p.floorHeight+.215,foot-.06],.095,.43,'bedWood',74,.008,12));
 for(const z of [head+.06,foot-.06])timber(hewn('Travel bed platform end '+z,[outer+.08,p.floorHeight+.215,z],[inner-.08,p.floorHeight+.215,z],.095,.43,'bedWood',75,.008,8));
 const platform=box('Bed platform solid contact',[cx,p.floorHeight+.31,cz],[1.04,.62,2.34],'placeholder');platform.previewHidden=true;platform.platformContact=true;parts.push(platform);
 for(let i=0;i<7;i++){const z=head+.18+i*2.08/6;timber(hewn('Travel bed cross slat '+i,[outer+.12,p.floorHeight+.48,z],[inner-.12,p.floorHeight+.48,z],.14,.06,'bedWood',76+i,.01,6));}
 // Swept, carved end posts evoke the dragon bed without its enormous footprint.
 for(const side of [-1,1]){
  const x=cx+side*.46;
  const path=[[x,p.floorHeight+.39,head],[x,p.floorHeight+.75,head],[x+side*.025,p.floorHeight+.96,head+.018],[x-side*.055,p.floorHeight+1.035,head+.025]];
  const post=tube('Travel bed carved headpost '+side,spline(path,3),.064,8,'bedWood',.018);timber(post);
  timber(hewn('Travel bed low footpost '+side,[x,p.floorHeight+.38,foot],[x,p.floorHeight+.66,foot],.10,.11,'bedWood',79,.016,7));
 }
 for(let i=0;i<2;i++)timber(hewn('Travel bed carved headboard '+i,[outer+.12,p.floorHeight+.66+i*.19,head],[inner-.12,p.floorHeight+.66+i*.19,head],.085,.20,'bedWood',83+i,.02,10));
 timber(hewn('Travel bed footboard',[outer+.13,p.floorHeight+.52,foot],[inner-.13,p.floorHeight+.52,foot],.08,.17,'bedWood',88,.016,9));
 const mattress=cushion('Travel bed linen mattress',[cx,p.floorHeight+.58,cz],[.99,.23,2.30]);parts.push(mattress);
 // Rotated whole wolf skins conform to the mattress then fall over the rails.
 const arrangements=[[-.035,-.48,-17,1.20,1.32],[.025,.42,27,1.22,1.35],[.07,-.08,157,1.17,1.42],[-.12,.48,-38,1.14,1.17],[.045,-.40,196,1.08,1.24]];
 for(let layer=0;layer<arrangements.length;layer++){
  const [dx,dz,angle,width,length]=arrangements[layer],a=angle*Math.PI/180;
  parts.push(surfaceMesh('Travel bed layered fur cover '+(layer+1),(u,v)=>{
   const edge=.90+.08*Math.sin(v*Math.PI)+.018*Math.sin(v*23+layer*2),xx=(u-.5)*width*edge,zz=(v-.5)*length;
   const x=cx+dx+xx*Math.cos(a)-zz*Math.sin(a),z=cz+dz+xx*Math.sin(a)+zz*Math.cos(a);
   const spill=Math.max(0,Math.abs(x-cx)-.42,Math.abs(z-cz)-1.07),drop=.29*(1-Math.exp(-spill*7));
   return [x,p.floorHeight+.710+layer*.012-drop+.012*Math.sin(v*15+u*5+layer),z];
  },24,24,'bedFur','bedFur'));
 }
 const pillow=cushion('Travel bed linen pillow',[cx-.035,p.floorHeight+.80,head+.28],[.68,.18,.36]);parts.push(rotatePartY(pillow,-6,[cx-.035,p.floorHeight+.80,head+.28]));
 return {center:[cx,p.floorHeight+.68,cz],size:[1.04,.22,2.34],anchor:[cx,p.floorHeight+.76,cz-.10],angles:[0,0,0]};
}
function fittedWorkbench(parts,p){
 const cx=1.10+p.workbenchXShift,cz=-.20+p.workbenchZShift,top=p.floorHeight+.86;
 // Three broad lengthwise planks, retaining the approved outer footprint.
 for(let i=0;i<3;i++){
  const x=cx+(i-1)*(.62/3),q=hewn('Workbench top plank '+i,[x,top,cz-.938],[x,top,cz+.938],.62/3-.005,.14,'workbench',103+i,.010,12);
  q.material='workbenchWood';q.warpFactor=.08;q.color=[.43+i*.012,.32+i*.007,.20];parts.push(applyWarp(q,p,p.rearHoopZ+p.beamOverhang));
 }

 const rad=p.fillerRoll*Math.PI/180;
 // Outboard legs land on the sloping lining; the inboard pair land on the deck.
 for(const x of [cx-.62*.34,cx+.62*.34])for(const z of [cz-1.876*.38,cz+1.876*.38]){
  const lining=p.fillerY+Math.tan(rad)*(x-p.fillerX)+p.fillerSizeY/(2*Math.cos(rad));
  const bottom=x>p.floorWidth/2?Math.max(p.floorHeight,Math.min(top-.19,lining+.012)):p.floorHeight;
  const q=hewn('Workbench fitted leg '+x.toFixed(2)+' '+z.toFixed(2),[x,bottom,z],[x,top-.07,z],.10,.10,'workbench',101,.01,7);q.warpFactor=.18;parts.push(applyWarp(q,p,p.rearHoopZ+p.beamOverhang));
 }
 return {center:[cx,top,cz],size:[.64,.22,1.90],roof:[cx,top+.22,cz],connection:[cx,top,cz],usePoint:[cx-.43,p.floorHeight+.15,cz]};
}
function canopyBuilder(p,profiles){
 const tip=p.rearHoopZ+p.beamOverhang,r=p.hoopDiameter/2,front=profiles[0][0][2],rear=profiles.at(-1)[0][2];
 const curves=profiles.map(profile=>spline(profile,6).map(q=>sharedFrameWarp(q,p,tip)));
 const distances=curves.map(curve=>{const d=[0];for(let i=1;i<curve.length;i++)d.push(d.at(-1)+Math.hypot(...sub(curve[i],curve[i-1])));return d;});
 const halfArc=Math.min(...distances.map(d=>d.at(-1)/2));
 function rowAt(h,s){const path=curves[h],dd=distances[h],target=s+dd.at(-1)/2;let i=1;while(i<dd.length-1&&dd[i]<target)i++;return lerp(path[i-1],path[i],(target-dd[i-1])/(dd[i]-dd[i-1]));}
 function frameAt(s,z){const h=Math.max(0,Math.min(2,Math.floor((z-front)/(rear-front)*3))),a=profiles[h][0][2],b=profiles[h+1][0][2];return lerp(rowAt(h,s),rowAt(h+1,s),Math.max(0,Math.min(1,(z-a)/(b-a))));}
 function at(s,z,extra=0){
  const q=frameAt(s,z),t=norm(sub(frameAt(s+.005,z),frameAt(s-.005,z))),n=norm(cross([0,0,1],t));
  const nn=n; // +Z cross the left-to-right tangent points outside the canopy.
  const between=Math.sin(Math.PI*Math.max(0,Math.min(3,(z-front)/(rear-front)*3)));
  const edgeDrop=.024*Math.pow(Math.abs(s)/halfArc,6);
  const result=add(q,mul(nn,r+.065+extra));result[2]=z;result[1]-=.012*between*between+edgeDrop;
  return {point:result,normal:nn};
 }
 const ropeZ=profiles.map((q,i)=>q[0][2]+[.10,.018,-.026,-.10][i]);
 const compression=z=>Math.max(.055,Math.min(1,(Math.min(...ropeZ.map(rz=>Math.abs(z-rz)))-.028)/.12));
 return {at,halfArc,front,rear,ropeZ,compression};
}
function buildCanopy(parts,p,profiles){
 const c=canopyBuilder(p,profiles),zmin=c.front-.13,zmax=c.rear+.14;
 parts.push(surfaceMesh('Continuous lox-hide weather backing',(u,v)=>c.at((u-.5)*2*c.halfArc,zmin+v*(zmax-zmin)).point,40,34,'tarp','hideBacking'));
 const snow=surfaceMesh('Canopy snow surface',(u,v)=>c.at((u-.5)*2*c.halfArc,zmin+v*(zmax-zmin),.10).point,40,34,'tarp','canopySnow');
 snow.indices=snow.indices.filter((_,i)=>{const t=Math.floor(i/3)*3;return (snow.normals[snow.indices[t]*3+1]+snow.normals[snow.indices[t+1]*3+1]+snow.normals[snow.indices[t+2]*3+1])/3>.28;});snow.previewHidden=true;parts.push(snow);
 // Cargo Wagon's whole-hide proportions, deliberately staggered and rotated.
 const hides=[[-2.00,-1.05,-9,3.00],[2.00,-.98,12,3.08],[-2.00,1.90,188,3.15],[2.00,1.88,-14,3.18],[0,2.50,4,2.90],[0,.63,-3,1]];
 const dominantWidth=2*c.halfArc*.79,dominantLength=(zmax-zmin)*.93;
 const centerShift=(c.front+c.rear)/2-.63;
 for(let k=0;k<hides.length;k++){
  const [sx,zz,degrees,size]=hides[k],a=degrees*Math.PI/180,cs=Math.cos(a),sn=Math.sin(a),zc=zz+centerShift;
  const positions=[],normals=[],indices=[],uv=[];
  function intrinsic(u,v){
   // The preview gives hides irregular contours; native fur alpha supplies the fine outline in game.
   const edge=.87+.08*Math.sin(v*Math.PI)+.045*Math.sin(v*17+k*2);
   const x=(u-.5)*(k===5?dominantWidth:size)*edge,y=(v-.5)*(k===5?dominantLength:size);
   return [sx+x*cs-y*sn,zc+x*sn+y*cs,u,v];
  }
  function clip(poly,axis,bound,sign){const out=[];for(let i=0;i<poly.length;i++){const a=poly[i],b=poly[(i+1)%poly.length],aa=sign*(a[axis]-bound)>=0,bb=sign*(b[axis]-bound)>=0;if(aa)out.push(a);if(aa!==bb){const t=(bound-a[axis])/(b[axis]-a[axis]);out.push(a.map((v,j)=>v+(b[j]-v)*t));}}return out;}
  function emit(tri){let poly=tri;for(const [axis,b,sign] of [[0,-c.halfArc,1],[0,c.halfArc,-1],[1,zmin,1],[1,zmax,-1]]){if(!poly.length)return;poly=clip(poly,axis,b,sign);}for(let j=1;j<poly.length-1;j++)for(const q of [poly[0],poly[j],poly[j+1]]){const lift=(.023+k*.009)*c.compression(q[1]),o=c.at(q[0],q[1],lift);indices.push(positions.length/3);positions.push(...o.point);normals.push(...o.normal);uv.push(q[2],q[3]);}}
  const n=22;for(let y=0;y<n;y++)for(let x=0;x<n;x++){const a=intrinsic(x/n,y/n),b=intrinsic((x+1)/n,y/n),cc=intrinsic(x/n,(y+1)/n),d=intrinsic((x+1)/n,(y+1)/n);emit([a,cc,b]);emit([b,cc,d]);}
  const q={name:'Overlapping whole lox hide '+(k+1),group:'tarp',material:'loxFur',positions,normals,indices,uv,warpApplied:true,color:[.38+.018*(k%3),.28+.012*(k%2),.19+.013*(k%3)]};parts.push(q);
  const tv=positions.slice();for(let i=0;i<tv.length;i+=3){const height=.045*c.compression(tv[i+2]);for(let j=0;j<3;j++)tv[i+j]+=normals[i+j]*height;}
  parts.push({...q,name:q.name+' fur tips',material:'loxTips',positions:tv,previewHidden:true});
 }
 for(let i=0;i<c.ropeZ.length;i++){
  const z=c.ropeZ[i],path=[];for(let j=0;j<=40;j++)path.push(c.at(-c.halfArc+j/40*2*c.halfArc,z,.030).point);
  const left=[-(p.hoopWidth/2-p.hoopDiameter/2),2.97,z],right=[-left[0],2.97,z];
  path.unshift(sharedFrameWarp(left,p,c.rear+p.beamOverhang));path.push(sharedFrameWarp(right,p,c.rear+p.beamOverhang));
  const q=tube('Over-cover tension rope '+(i+1),path,.020,6,'rope');q.material='rope';q.warpApplied=true;parts.push(q);
  for(const side of [-1,1]){
   const center=[side*(p.hoopWidth/2-p.hoopDiameter/2),2.97,z],loop=roundedRectPath(center,.194,.125,.027);
   for(let j=0;j<loop.length;j++)loop[j]=sharedFrameWarp(loop[j],p,c.rear+p.beamOverhang);
   const wrap=tube('Cover rail hitch '+(i+1)+' '+side,loop,.018,6,'rope');wrap.material='rope';parts.push(wrap);
  }
 }
 // Thin convex panels follow the existing canopy. Their render-free contacts
 // are parented to the switchable cover together with the visible hides.
 for(let a=0;a<12;a++)for(let z=0;z<3;z++){
  const positions=[];
  for(const extra of [-.025,.025])for(const [i,j] of [[a,z],[a+1,z],[a+1,z+1],[a,z+1]]){
   positions.push(...c.at(-c.halfArc+i/12*2*c.halfArc,zmin+j/3*(zmax-zmin),extra).point);
  }
  parts.push({name:'CoverContactRoof_'+a+'_'+z,group:'placeholder',material:'hideBacking',positions,indices:[],coverContact:true,previewHidden:true,warpApplied:true});
 }
 return c;
}
function nativeDonors(p){
 const f=p.floorHeight,donors=[];
 function crate(id,stage,center,scale,angles){donors.push({id,kind:'crate',stage,center,size:[.52*scale,.46*scale,.50*scale],angles,match:[id]});}
 function barrel(id,stage,center,scale,sideways){donors.push({id,kind:'barrel',stage,center,size:[.61*scale,.72*scale,.61*scale],angles:sideways?[90,0,0]:[0,0,0],match:[id+' wooden staves',id+' iron hoop']});}
 crate('Box 1',-1,[p.crate1X,f+.46*1.30/2,p.crate1Z],1.30,[0,p.crate1Rot,0]);
 crate('Box 2',2,[p.crate2X,f+p.crate2Y+.46*1.15/2,p.crate2Z],1.15,[0,p.crate2Rot,0]);
 crate('Box 3',0,[p.crate3X,f+.46*1.15/2,p.crate3Z],1.15,[0,p.crate3Rot,0]);
 barrel('Barrel 1',-1,[p.barrel1X,f+.36,p.barrel1Z],1,false);barrel('Barrel 2',1,[p.barrel2X,f+.36,p.barrel2Z],1,false);
 barrel('Right side hanging barrel',4,[p.sideBarrelX,p.sideBarrelY,p.sideBarrelZ],1.2,true);
 barrel('Left side hanging barrel',6,[p.leftBarrelX,p.leftBarrelY,p.leftBarrelZ],1.2,true);
 barrel('Left side upper small barrel',10,[p.leftSmallBarrelX,p.leftSmallBarrelY,p.leftSmallBarrelZ],.78,true);
 crate('Right exterior box',7,[p.rightBoxX,p.rightBoxY,p.rightBoxZ],1.15,[0,0,p.rightBoxAngle]);
 crate('Right exterior box 2',8,[p.rightBox2X,p.rightBox2Y,p.rightBox2Z],1.15,[0,0,p.rightBox2Angle]);
 crate('Left exterior box',5,[p.leftBoxX,p.leftBoxY,p.leftBoxZ],1.15,[0,0,p.leftBoxAngle]);
 crate('Right exterior small upper box',11,[p.rightSmallBoxX,p.rightSmallBoxY,p.rightSmallBoxZ],.8625,[0,0,p.rightSmallBoxAngle]);
 donors.push({id:'Wood Shield',kind:'shield',stage:9,center:[p.shieldX,p.shieldY,p.shieldZ],size:[1,1,.18],angles:[0,90,p.shieldAngle],match:['Right exterior round shield','Right exterior shield boss']});
 return donors;
}
function donorForPart(part,donors){return donors.findIndex(d=>d.match.some(n=>part.name===n||n.endsWith(' iron hoop')&&part.name.startsWith(n)));}
function buildRoadLife(parts,p,authoring,donors){
 const f=p.floorHeight,tip=p.rearHoopZ+p.beamOverhang;
 const bannerAnchor=authoring.bannerAnchor.slice(),rollAnchor=[0,authoring.rollFrameReference,p.rearHoopZ+p.rearRollOffset];
 const chest={center:[.82,f+.31,2.67],size:[.64,.62,.65],angles:[0,0,0]};
 const add=(q,stage=-1,assembly='')=>{q.stage=stage;q.assembly=assembly;parts.push(q);return q;};
 const rope=(name,path,r=.016,stage=-1,assembly='')=>add(tube(name,path,r,7,'rope'),stage,assembly);
 // The chest is a native wood-chest visual in game, backed by the wagon's one inventory.
 add(box('Rear access chest',chest.center,chest.size,'cargoWood'));
 donors.push({id:'Rear access chest',kind:'chest',stage:-1,center:chest.center.slice(),size:chest.size.slice(),angles:chest.angles.slice(),match:['Rear access chest']});
 // Leather-bound books are bespoke small props, using native leather and pale page materials.
 // Shallow shelves keep the main walkway clear and stay below the front hoop.
 const sz=-2.193519+p.dividerZ+.36;
 for(let shelf=0;shelf<2;shelf++){
  const y=f+1.10+shelf*.57;
  const shelfMesh=add(applyWarp(hewn('Divider bookshelf '+shelf,[-.96,y,sz],[.92,y,sz],.30,.07,'partition',120+shelf,.009,12),p,tip));
  const shelfTop=x=>{let top=y+.035;for(let i=0;i<shelfMesh.positions.length;i+=3)if(Math.abs(shelfMesh.positions[i]-x)<.095)top=Math.max(top,shelfMesh.positions[i+1]);return top;};
  for(const x of [-.85,.79]){
   add(hewn('Shelf bracket '+shelf+' '+x,[x,y-.19,sz-.12],[x,y-.035,sz+.10],.045,.055,'partition',128+shelf,.005,4));
   add(box('Shelf bookend '+shelf+' '+x,[x,y+.13,sz],[.045,.22,.25],'partition'));
  }
  for(let b=0;b<(shelf===0?5:4);b++){
   const x=-.64+b*.155+(shelf===0?0:.68),height=.24+(b%3)*.033,c=[x,shelfTop(x)+.001+height/2,sz+.005],w=.067+(b%2)*.018,d=.195;
   const book=box('Book pages '+shelf+' '+b,c,[w,height-.025,d-.020],'interior');book.material='paper';book.color=[.67,.59,.43];add(book);
   const palette=[[.34,.23,.21],[.29,.33,.25],[.25,.29,.34],[.39,.31,.22]],tint=(b+shelf*2)%4;
   for(const side of [-1,1]){const cover=box('Book leather board '+shelf+' '+b+' '+side,[x+side*(w/2+.008),c[1],c[2]],[.013,height,d],'fabric');cover.material='book'+tint;cover.color=palette[tint];add(cover);}
   const spine=box('Book bound spine '+shelf+' '+b,[x,c[1],c[2]+d/2],[w+.026,height,.018],'fabric');spine.material='book'+tint;spine.color=palette[tint];add(spine);
  }
  // A retaining cord keeps the books aboard when travelling.
  rope('Bookshelf retaining cord '+shelf,[[-.86,y+.095,sz+.14],[0,y+.085,sz+.16],[.80,y+.095,sz+.14]],.009);
 }
 // Native hand tools and cup, stripped of item/network/physics behaviours in game.
 const tools=[['Workbench hammer','Hammer',[1.12+p.workbenchXShift,f+1.02,-.02+p.workbenchZShift],[.15,.12,.40],[0,22,0]],['Workbench knife','KnifeFlint',[1.00+p.workbenchXShift,f+.96,.36+p.workbenchZShift],[.08,.045,.32],[0,-18,0]],['Bedside tankard','Tankard',[p.crate1X+.21,f+.598+.115,p.crate1Z+.12],[.17,.23,.17],[0,0,0]]];
 for(const [id,prefab,center,size,angles] of tools){const q=box(id,center,size,'interior');add(q);donors.push({id,kind:'item:'+prefab,stage:-1,center,size,angles,match:[id]});}
 // A tensioned end hide fills the first hoop, independent of the divider.
 // Leave only a small lacing gap inside the timber; the bottom overlaps the tub.
 const frontCurve=spline(authoring.profiles[0],6).map(q=>sharedFrameWarp(q,p,tip)),hr=p.hoopDiameter/2,vecAdd=(a,b)=>a.map((x,i)=>x+b[i]);
 const edgeAt=i=>{
  const q=frontCurve[i],t=norm(sub(frontCurve[Math.min(i+1,frontCurve.length-1)],frontCurve[Math.max(0,i-1)])),out=norm(cross([0,0,1],t));
  return {q,t,out,edge:vecAdd(q,vecAdd(mul(out,-hr-.045),[0,0,-hr-.13]))};
 };
 const perimeter=frontCurve.map((_,i)=>edgeAt(i).edge);
 const right=perimeter.at(-1),left=perimeter[0];
 for(let i=1;i<20;i++){const t=i/20,q=lerp(right,left,t);q[1]-=.12*Math.sin(Math.PI*t)+.016*Math.sin(t*23)*Math.sin(Math.PI*t);perimeter.push(q);}
 const center=[(left[0]+right[0])/2,(frontCurve[30][1]+left[1])/2,frontCurve[30][2]-hr-.16];
 function frontPanel(name,material,depth){
  const positions=[],normals=[],uv=[],indices=[],n=perimeter.length,rings=14;
  const vertex=(q,t=0)=>{positions.push(q[0],q[1],q[2]+depth);normals.push(0,0,-1);const a=Math.atan2(q[1]-center[1],q[0]-center[0]);uv.push(.5+.5*t*Math.cos(a),.5+.5*t*Math.sin(a));};
  vertex(center);
  for(let ring=1;ring<=rings;ring++)for(let j=0;j<n;j++){
   const t=ring/rings,q=lerp(center,perimeter[j],t);q[2]-=.018*Math.sin(Math.PI*t)*Math.sin(j*.43);vertex(q,t);
   const a=1+(ring-1)*n+j,b=1+(ring-1)*n+(j+1)%n;
   if(ring===1)indices.push(0,a,b);else {const c=a-n,d=b-n;indices.push(c,a,d,d,a,b);}
  }
  return {name,group:'tarp',material,positions,normals,uv,indices,warpApplied:true};
 }
 add(frontPanel('Front hoop hide backing','hideBacking',.012),-1,'cover');
 add(frontPanel('Front hoop animal hide','frontLoxFur',0),-1,'cover');
 add({...frontPanel('Front hoop animal hide fur tips','frontLoxTips',-.045),previewHidden:true},-1,'cover');
 const frontContact=[];
 for(const offset of [-.025,.025]){frontContact.push(center[0],center[1],center[2]+offset);for(let i=0;i<perimeter.length;i+=6)frontContact.push(perimeter[i][0],perimeter[i][1],perimeter[i][2]+offset);}
 add({name:'CoverContactFrontHide',group:'placeholder',material:'hideBacking',positions:frontContact,indices:[],coverContact:true,previewHidden:true,warpApplied:true},-1,'cover');
 for(let i=0;i<frontCurve.length;i+=6){
  const {q,out,edge}=edgeAt(i),eye=vecAdd(edge,mul(out,-.025)),path=[eye];
  for(let j=0;j<=24;j++){const a=j/24*2*Math.PI;path.push(vecAdd(q,vecAdd(mul(out,(hr+.022)*Math.sin(a)),[0,0,-(hr+.022)*Math.cos(a)])));}
  path.push(eye);const tie=rope('Front hide hoop tie '+(i/6+1),path,.013,-1,'cover');tie.attachment={hoop:1,anchor:q,eye};
 }
 // Loose lox hide roll. Its arch datum does not move with the skinny poles.
 const radius=p.rearRollDiameter/2,rc=[0,rollAnchor[1]-radius+p.rearRollHeight,rollAnchor[2]],length=p.rearRollWidth;
 const roll=fabricRoll('Loose rear weather hide roll',rc,[1,0,0],length,radius,[.205,.5,.795],'loxFur');
 const endIndices=roll.indices.filter((_,i)=>{const tri=roll.indices.slice(Math.floor(i/3)*3,Math.floor(i/3)*3+3);return tri.every(j=>Math.abs(Math.abs(roll.positions[j*3])-length/2)<1e-7);});
 const sideIndices=roll.indices.filter((_,i)=>{const tri=roll.indices.slice(Math.floor(i/3)*3,Math.floor(i/3)*3+3);return !tri.every(j=>Math.abs(Math.abs(roll.positions[j*3])-length/2)<1e-7);});
 add({...roll,name:'Rear roll rolled hide ends',material:'rolledEnds',indices:endIndices},-1,'roll');
 roll.indices=sideIndices;roll.material='rollLoxFur';
 // Keep the full native rug materials, with a separate wispy shell like the canopy.
 // Compress the loft at each lashing and leave the rolled end faces exposed.
 const furUV=roll.uv.slice();
 const furPositions=roll.positions.slice();
 for(let i=0;i<furPositions.length;i+=3){const t=roll.uv[i/3*2],near=Math.min(...roll.fabricTies.map(x=>Math.abs(t-x))),loft=.035*Math.min(1,near/.035)*Math.min(1,Math.min(t,1-t)/.025),dy=furPositions[i+1]-rc[1],dz=furPositions[i+2]-rc[2],r=Math.hypot(dy,dz)||1;furPositions[i+1]+=dy/r*loft;furPositions[i+2]+=dz/r*loft;}
 add({...roll,name:'Rear roll lox fur tips',material:'rollLoxTips',positions:furPositions,uv:furUV,previewHidden:true},-1,'roll');
 roll.uv=furUV;
 add(roll,-1,'roll');
 const under={...roll,name:'Rear roll opaque lox underlay',material:'hideBacking',positions:roll.positions.map((v,i)=>i%3===0?v:rc[i%3]+(v-rc[i%3])*.992)};add(under,-1,'roll');
 function rollSling(name,center,sectionRadius,anchor){
  const ropeRadius=.014,cloud=[];
  for(let i=0;i<64;i++){const a=i/64*Math.PI*2;cloud.push([center[1]+(sectionRadius+ropeRadius+.003)*Math.cos(a),center[2]+(sectionRadius+ropeRadius+.003)*Math.sin(a)]);}
  cloud.push([anchor[1],anchor[2]]);
  const loop=convexOffsetLoop(cloud,0).map(q=>[Math.abs(q[0]-anchor[1])<1e-8&&Math.abs(q[1]-anchor[2])<1e-8?anchor[0]:center[0],q[0],q[1]]);
  loop.push(loop[0].slice());
  const q=rope(name,loop,ropeRadius,-1,'roll');q.attachment={anchor};q.suspension=true;q.wrapRadius=sectionRadius+ropeRadius+.003;
  return q;
 }
 const rearCurve=spline(authoring.profiles[3],48),warpedRear=rearCurve.map(q=>sharedFrameWarp(q,p,tip)),rollSupports=[];
 for(const side of [-1,1]){
  const x=side*length*.295,index=warpedRear.reduce((best,q,i)=>Math.abs(q[0]-x)<Math.abs(warpedRear[best][0]-x)?i:best,0);
  const c=rearCurve[index],t=norm(sub(rearCurve[Math.min(rearCurve.length-1,index+1)],rearCurve[Math.max(0,index-1)]));
  let outward=norm(cross(t,[0,0,1]));if(dot(outward,[c[0],c[1]-2.985,0])<0)outward=mul(outward,-1);
  const hitchRadius=p.hoopDiameter/2+.020,hitch=[];
  for(let i=0;i<32;i++){
   const a=i/32*Math.PI*2;hitch.push(sharedFrameWarp(vecAdd(c,vecAdd(mul(outward,hitchRadius*Math.cos(a)),[0,0,hitchRadius*Math.sin(a)])),p,tip));
  }
  hitch.push(hitch[0].slice());rope('Rear roll outer hoop hitch '+side,hitch,.014);
  const anchor=hitch[12].slice();rollSupports.push(anchor);
  const sectionRadius=fabricRadiusAt(.5+side*.295,radius,[.205,.5,.795]);
  rollSling('Rear roll suspension loop '+side,[x,rc[1],rc[2]],sectionRadius,anchor);
 }
 // A third sling cradles the centre of the roll and reaches the exposed beam.
 // The hitch stays on the timber; only the suspended part belongs to the roll.
 const tieStart=p.rearHoopZ+.23,tieEnd=tip-.09,tieZ=tieStart+(tieEnd-tieStart)*p.rearRollTiePosition,beamY=p.frameTop-.23;
 const rollBeamAttachment=sharedFrameWarp([0,beamY-.130,tieZ],p,tip);
 const hitch=roundedRectPath([0,beamY,tieZ],.147,.130,.020).map(q=>sharedFrameWarp(q,p,tip));
 rope('Rear roll centre beam hitch',hitch,.014);
 const centreTie=rollSling('Rear roll centre suspension',rc,fabricRadiusAt(.5,radius,[.205,.5,.795]),rollBeamAttachment);
 centreTie.attachment={anchor:rollBeamAttachment,beamPosition:p.rearRollTiePosition};
 // A stock banner proxy contacts the underside of the upper starboard pole.
 const end=[bannerAnchor[0],bannerAnchor[1],bannerAnchor[2]+p.bannerPoleLength];
 add(tube('Retractable starboard banner pole',[bannerAnchor,end],.055,9,'frame',.035),-1,'banner');
 const bannerWidth=.59*p.bannerScale,bannerHeight=.88*p.bannerScale,bannerTop=bannerAnchor[1]-.055+p.bannerHeight;
 const bannerCenterZ=end[2]-bannerWidth/2+(p.bannerOffset-.02);
 const bannerColors=[[.12,.12,.12],[.18,.29,.48],[.71,.60,.48],[.50,.13,.10],[.20,.33,.15],[.25,.24,.43],[.52,.61,.65],[.63,.49,.15],[.41,.22,.46],[.62,.30,.11],[.72,.69,.57]];
 const banner=surfaceMesh('PLACEHOLDER native banner',(u,v)=>[end[0]+.017*Math.sin(u*6)*v,bannerTop-v*bannerHeight,bannerCenterZ-(u-.5)*bannerWidth],8,10,'placeholder','leather');banner.color=bannerColors[Math.max(0,Math.round(p.bannerStyle)-1)];add(banner,-1,'banner');
 // Only the interior provision box retains its hide; exterior cargo stays bare.
 for(const [id,stage,c,side] of [['Rear interior box fur',2,[p.crate2X,f+p.crate2Y+.54,p.crate2Z],-1]]){
  const skin=surfaceMesh(id,(u,v)=>[c[0]+side*((u-.30)*.73),c[1]-.50*Math.pow(Math.max(0,(u-.62)/.38),.7)+.012*Math.sin(v*14),c[2]+side*(v-.5)*(.62+.06*Math.sin(u*9))],18,16,'fabric','loxFur');add(skin,stage);
  const fur=shiftPart(skin,0,.028,0);fur.name=id+' fur tips';fur.material='loxTips';fur.previewHidden=true;add(fur,stage);
 }
 // Runtime extracts intact hanging assemblies from cauldron_ext1_spice.
 // Preview markers show attachment positions only, never substitute pickup models.
 const herbs=[];
 const bayStart=p.frontHoopZ+(p.rearHoopZ-p.frontHoopZ)/3+.15,bayEnd=p.frontHoopZ+(p.rearHoopZ-p.frontHoopZ)*2/3-.15;
 for(const [i,z,stage] of [[0,bayStart,2],[1,(bayStart+bayEnd)/2,6],[2,bayEnd,11]]){
  const contacts=authoring.poleContacts.filter(q=>q.side<0&&q.pair==='upper');
  let h=1;while(h<contacts.length-1&&contacts[h].anchor[2]<z)h++;
  const t=Math.max(0,Math.min(1,(z-contacts[h-1].anchor[2])/(contacts[h].anchor[2]-contacts[h-1].anchor[2]))),anchor=lerp(contacts[h-1].anchor,contacts[h].anchor,t);
  herbs.push({anchor,stage});
  const marker=tube('Native spice-rack hanging preview '+i,[anchor,[anchor[0]+.10,anchor[1]-.36-i*.035,z]],.007,6,'placeholder');
  marker.color=[.50,.42,.27];add(marker,stage,'herbs'+i);
 }
 return {bannerAnchor,rollAnchor,rollBeamAttachment,rollSupports,herbs,chest,rollCenter:rc,rollSize:[length,p.rearRollDiameter,p.rearRollDiameter],rollPivot:[0,Math.max(...rollSupports.map(q=>q[1])),rollAnchor[2]],bannerTop:[bannerAnchor[0],bannerTop,bannerCenterZ],bannerSize:[bannerWidth,bannerHeight,.15*p.bannerScale]};
}
function buildPermanentFixtures(parts,p,donors){
 const wheel=[2.22,3.02,.46],lean=-7,source=parts.filter(q=>q.name.startsWith('Front wheel right'));
 const points=source.flatMap(q=>q.positions),lo=[0,1,2].map(k=>Math.min(...points.filter((_,i)=>i%3===k))),hi=[0,1,2].map(k=>Math.max(...points.filter((_,i)=>i%3===k))),origin=lo.map((v,i)=>(v+hi[i])/2),matches=[];
 for(const q of source){const name='Permanent starboard spare wheel '+q.component;matches.push(name);parts.push(rotatePartZ({...q,name,group:'fixture',stage:-1,assembly:'sparewheel',positions:q.positions.map((v,i)=>v-origin[i%3]+wheel[i%3]),material:'woodPlank'},lean,wheel));}
 donors.push({id:'Starboard spare wheel',kind:'sparewheel',stage:-1,assembly:'sparewheel',center:wheel,size:[hi[0]-lo[0],2,2],angles:[0,0,lean],match:matches});
 // Rounded loops cradle the lower rim. Taut returns end in complete rail
 // hitches; the wheel ends move while the timber ends remain fixed.
 const rim=source.find(q=>q.component==='rim'),rx=rim.positions.filter((_,i)=>i%3===0),halfWidth=(Math.max(...rx)-Math.min(...rx))/2+.025;
 for(const angle of [-2.20,2.20]){
  const fit=q=>rotatePointZ(add(wheel,[q[0],q[1]*Math.cos(angle),q[1]*Math.sin(angle)]),lean,wheel);
  const path=roundedRectPath([0,.80,0],halfWidth,.225,.070).map(fit);
  const wrap=tube('Spare wheel rim cradle '+angle,path,.017,8,'rope');wrap.material='rope';wrap.stage=-1;wrap.assembly='sparewheel';parts.push(wrap);
  const start=fit([-halfWidth,.80,0]),first=parts.length;
  railReturn(parts,'Spare wheel lashing '+angle,start,1,1.57,3.15,start[2]);
  for(let i=first;i<parts.length;i++){parts[i].stage=-1;parts[i].material='rope';parts[i].assembly=parts[i].assembly==='cargoHitch'?'wheelHitch':'wheelReturn';}
 }
 const center=[-.83,p.floorHeight+.46,1.25],size=[.80,.92,.80],names=[];
 function addPreview(q){q.stage=-1;names.push(q.name);parts.push(q);}
 addPreview(box('Hildir table preview top',[center[0],p.floorHeight+.85,center[2]],[.80,.10,.80],'interior'));
 for(const x of [-.31,.31])for(const z of [-.31,.31])addPreview(box('Hildir table preview leg '+x+' '+z,[center[0]+x,p.floorHeight+.40,center[2]+z],[.055,.80,.055],'interior'));
 donors.push({id:'Cabin cartography table',kind:'cartography',stage:-1,center,size,angles:[0,0,0],match:names});
}
function qualityBuild(input,baseline,options={}){
 const model=buildOriginal(input,baseline),p=model.params;
 let parts=model.parts.filter(q=>q.name!=='Workbench top'&&!q.name.startsWith('Vanilla bed proxy')&&!q.name.startsWith('Workbench leg ')&&q.name!=='Lox-fur tarp shape study');
 for(let i=0;i<parts.length;i++)if(parts[i].name==='Left exterior rolled fabric'){
  const q=parts[i],side=q.indices.slice(0,80*32*6),ends=q.indices.slice(80*32*6);
  parts[i]={...q,indices:side};parts.push({...q,name:q.name+' rolled ends',material:'rolledEnds',indices:ends});
 }
 const newPartStart=parts.length;
 const bed=buildTravelBed(parts,p),workbench=fittedWorkbench(parts,p),donors=nativeDonors(p);
 const coverStart=parts.length,cover=buildCanopy(parts,p,model.authoring.profiles);
 for(let i=coverStart;i<parts.length;i++)parts[i].assembly='cover';
 const living=buildRoadLife(parts,p,model.authoring,donors);
 buildPermanentFixtures(parts,p,donors);
 for(const q of parts){
  q.stage=q.stage===undefined?stageForName(q.name):q.stage;q.minSlots=q.stage<0?0:cargoStages[q.stage].slots;q.donor=donorForPart(q,donors);
  if([4,7,8,11].includes(q.stage))for(let i=2;i<q.positions.length;i+=3)q.positions[i]+=.16;
  if(q.name==='Workbench top')q.material='workbenchWood';
  if(q.group==='floor'||q.group==='steps'||q.name.startsWith('Front passenger divider '))q.material='floorWood';
  if(q.name.startsWith('Small longitudinal pole ')||q.name==='Retractable starboard banner pole'){q.material='fineWood';q.color=[.66,.51,.33];}
  if(!q.material)q.material=q.group==='frame'&&!q.centerBeam?'woodLog':q.group==='rope'?'rope':q.group==='metal'?'iron':q.group==='fabric'?'hideBacking':'woodPlank';
 }
 for(const d of donors)if([4,7,8,11].includes(d.stage))d.center[2]+=.16;
 const top=model.measurements.beamTip[1]-.11,rearZ=model.measurements.rearLanternZ;
 const anchor=sharedFrameWarp([0,top,rearZ],p,p.rearHoopZ+p.beamOverhang);
 const lights=[{id:'rear',center:[0,top-.57,rearZ],anchor,size:[.31,.49,.31],angles:[0,0,0],swing:true},
 {id:'interior',center:[p.crate1X,p.floorHeight+.598+p.box1LanternY+.20,p.crate1Z],size:[.255,.40,.255],angles:[0,p.box1LanternRot,0],swing:false}];
 const tub=stockTubInterior(baseline);tub.planes.push({normal:[0,0,1],distance:tub.front},{normal:[0,0,-1],distance:-tub.rear});
 for(let i=0;i<parts.length;i++)if((parts[i].group==='bedWood'||parts[i].platformContact||parts[i].name.startsWith('Workbench fitted leg '))&&!parts[i].hullFitted){
  const old=parts[i];if(!old.platformContact&&!tub.planes.some(plane=>old.positions.some((_,j)=>j%3===0&&dot(plane.normal,old.positions.slice(j,j+3))<plane.distance)))continue;
  const fitted=clipSolid(old,tub.planes,!old.platformContact&&!old.name.startsWith('Travel bed platform '));if(fitted&&fitted.positions.length){delete fitted.uv;delete fitted.normals;parts[i]={...fitted,hullFitted:true,furnitureFitted:true};}else{parts.splice(i,1);i--;}
 }
 if(p.upperWagonLower){for(let i=newPartStart;i<parts.length;i++)parts[i]=shiftPart(parts[i],0,-p.upperWagonLower,0);for(const key of ['center','anchor'])bed[key][1]-=p.upperWagonLower;for(const key of ['center','roof','connection','usePoint'])workbench[key][1]-=p.upperWagonLower;for(const d of donors)d.center[1]-=p.upperWagonLower;for(const point of [living.bannerAnchor,living.rollAnchor,living.rollBeamAttachment,...living.rollSupports,living.rollCenter,living.rollPivot,living.bannerTop,...living.herbs.map(h=>h.anchor),living.chest.center])point[1]-=p.upperWagonLower;for(const l of lights){l.center[1]-=p.upperWagonLower;if(l.anchor)l.anchor[1]-=p.upperWagonLower;}}
 const minSlots=Math.max(0,Math.min(24,Math.round(p.cargoSlots)));
 model.parts=parts.filter(q=>(options.includeHidden||!q.previewHidden)&&(options.includeHidden||q.stage<0||minSlots>=q.minSlots)&&(options.includeHidden||q.assembly!=='cover'||p.showTarp)&&(options.includeHidden||q.assembly!=='banner'||p.bannerStyle>0));
 model.measurements.headroomAtRidge=model.measurements.beamTop-.22-(p.floorHeight-p.upperWagonLower);
 model.measurements.cargoStages=cargoStages;model.measurements.occupiedSlots=minSlots;model.measurements.coverLayerCount=6;
 model.measurements.rearRollBeamAttachment=living.rollBeamAttachment;
 model.runtime={bed,workbench,donors,lights,stages:cargoStages,coverRopeZ:cover?cover.ropeZ:[],floor:{center:[0,p.floorHeight-.075,.74],size:[p.floorWidth,.15,5.36]},boarding:[0,p.floorHeight+.12,3.05],bannerAnchor:living.bannerAnchor,rollAnchor:living.rollAnchor,rollBeamAttachment:living.rollBeamAttachment,rollSupports:living.rollSupports,rollCenter:living.rollCenter,rollSize:living.rollSize,rollPivot:living.rollPivot,bannerTop:living.bannerTop,bannerSize:living.bannerSize,herbs:living.herbs,chest:living.chest};
 return model;
}
function colorForPart(part){
 if(part.color)return part.color;
 const n=(part.name||'').toLowerCase(),g=part.group||'';
 if(n.includes('lantern interior'))return [.82,.46,.10];if(g==='base'&&n.includes('wheel'))return [.28,.19,.11];if(g==='base'&&n.includes('shaft'))return [.37,.27,.16];if(g==='base'&&n.includes('bench'))return [.40,.29,.17];
 if(g==='frame')return [.56,.40,.23];if(g==='rope')return [.55,.44,.28];if(g==='metal')return [.17,.19,.18];if(g==='tarp')return [.35,.24,.16];if(g==='bedFur')return [.54,.47,.35];if(g==='bedWood')return [.40,.28,.17];if(g==='fabric')return [.31,.24,.18];if(g==='placeholder')return [.22,.21,.16];return palette[g]||[.45,.45,.42];
}

const build=qualityBuild;
const api={defaults,controls,controlGroups,previewControls,controlHints,toggles,sanitize,build,flatten,toGLB,palette,colorForPart,cargoStages,math:{add,sub,mul,dot,cross,norm}};if(typeof module!=='undefined')module.exports=api;root.NomadGeometry=api;
})(typeof globalThis!=='undefined'?globalThis:this);
