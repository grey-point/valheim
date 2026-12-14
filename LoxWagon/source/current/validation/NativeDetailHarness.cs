using System;using System.Collections.Generic;using System.Linq;using UnityEngine;using UnityEngine.Rendering;
namespace HaldorWagonMod {
internal static class ExpeditionDonors {internal static Renderer[] SelectRenderers(GameObject source,bool a=false,bool b=false){throw new NotSupportedException();}internal static bool IsSurface(Material m){return true;}}
internal static class ExpeditionGeometry {internal static GameObject New(Transform p,string n){throw new NotSupportedException();}}
internal static class NomadWoodTexture {internal static float[] Attribute(Mesh m,VertexAttribute a,int d,Dictionary<int,byte[]> b){throw new NotSupportedException();}}
internal static class HaldorWagonPlugin {internal static LogStub Log=new LogStub();}internal class LogStub {internal void LogDebug(string x){} internal void LogWarning(string x){} }
class NativeDetailHarness {
 static int checks;
 static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static NomadVertex V(float x,float y,float z=0){return new NomadVertex{Position=new Vector3(x,y,z),Normal=Vector3.forward,UV=new Vector2(x,y),UV2=new Vector2(x*2,y*2),Color=Color.white,Tangent=new Vector4(1,0,0,1)};}
 static NomadTriangle T(NomadVertex a,NomadVertex b,NomadVertex c){return new NomadTriangle{A=a,B=b,C=c};}
 static void Main(string[] args){
  var square=new List<NomadTriangle>{T(V(0,0),V(1,0),V(0,1)),T(V(1,0),V(1,1),V(0,1))};
  var cut=NomadNativeMesh.ClipBelow(square,.7f);
  Check(cut.SelectMany(t=>t.Vertices).All(v=>v.Position.y<=.700001f),"loops above edge retained");
  float area=cut.Sum(t=>Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position).magnitude*.5f);
  Check(Math.Abs(area-.7f)<1e-6,"banner clipping loses body area");
  Check(cut.SelectMany(t=>t.Vertices).All(v=>(v.UV-new Vector2(v.Position.x,v.Position.y)).sqrMagnitude<1e-10),"UV interpolation");
  Check(cut.SelectMany(t=>t.Vertices).All(v=>(v.UV2-v.UV*2).sqrMagnitude<1e-10),"wind UV interpolation");
  Check(NomadNativeMesh.Islands(square).Count==1,"UV seam welded");
  square.Add(T(V(2,0),V(3,0),V(2,1)));
  Check(NomadNativeMesh.Islands(square).Count==2,"independent hanging islands merged");
  var bbox=NomadNativeMesh.Bounds(cut);Check(Math.Abs(bbox.size.y-.7f)<1e-6,"clipped body bounds");
  var body=new List<NomadTriangle>{T(V(0,0),V(1,0),V(0,1)),T(V(1,0),V(1,1),V(0,1))};
  float edge=NomadBanner.FindBodyTop(body,NomadNativeMesh.Bounds(body),(t,uv)=>uv.y<.84f);
  Check(edge<.84f&&edge>.81f,"banner alpha eyelet band was not removed");
  float fallback=NomadBanner.FindBodyTop(body,NomadNativeMesh.Bounds(body),(t,uv)=>false);
  Check(Math.Abs(fallback-.88f)<1e-6,"decorative alpha removes entire native banner");
  var side=body.Select(t=>new NomadTriangle{A=V(0,t.A.Position.y,t.A.Position.x),B=V(0,t.B.Position.y,t.B.Position.x),C=V(0,t.C.Position.y,t.C.Position.x)}).ToList();
  var facing=NomadBanner.Orient(side);var plane=NomadNativeMesh.Bounds(facing);
  Check(Math.Abs(plane.size.x-1)<1e-6&&plane.size.z<1e-6,"native YZ banner rejected as zero width");
  Check(NomadBanner.Orient(body)==body,"XY banner unnecessarily transformed");
  // Three cords joined by a broad overhead bridle, with overlapping detached
  // herb meshes. These must become three strings, not one bounding-box group.
  foreach(int axis in new[]{0,2}){
   var rack=new List<NomadTriangle>();
   Action<float,float,float,float> quad=(x0,y0,x1,y1)=>{
    Func<float,float,NomadVertex> point=(x,y)=>axis==0?V(x,y):V(0,y,x);
    rack.Add(T(point(x0,y0),point(x1,y0),point(x0,y1)));rack.Add(T(point(x1,y0),point(x1,y1),point(x0,y1)));
   };
   quad(-.1f,1,2.1f,1.25f);
   for(int i=0;i<3;i++){quad(i-.015f,0,i+.015f,1.1f);quad(i-.65f,-.4f,i+.65f,-.1f);}
   var strands=NomadSpiceStrands.Split(rack,.95f,axis);
   Check(strands.Count==3,"overlapping herbs share one pivot on axis "+axis);
   for(int i=0;i<3;i++){
    Check(Math.Abs(strands[i].Hook-i)<.001f,"wrong cord attachment");
    var b=NomadNativeMesh.Bounds(strands[i].Triangles);
    Check(Math.Abs(b.max.y-.95f)<1e-5&&b.min.y<-.39f,"upper rack ropes retained or native herbs lost");
    Check(Math.Abs(b.center[axis]-i)<.001f&&b.size[axis]>1.29f,"overlapping native bundle split from its own cord");
   }
  }
  foreach(var down in new[]{Vector3.down,new Vector3(.4f,-.8f,.2f).normalized,new Vector3(-.3f,-.7f,.6f).normalized}){
   foreach(float x in new[]{-.4f,0,.4f}){
    var pin=new Vector3(x,0,0);Check((NomadBannerGravity.DeformVertex(pin,down)-pin).sqrMagnitude<1e-10,"banner top leaves pole");
    var bottom=NomadBannerGravity.DeformVertex(new Vector3(x,-1,0),down);Check((bottom-pin-down).sqrMagnitude<1e-10,"cloth fails world-gravity direction");
   }
  }
  // A cylindrical cup with a closed base and open top, rotated through every
  // native authoring axis. This catches the sideways-cup regression.
  for(int axis=0;axis<3;axis++)foreach(int sign in new[]{-1,1}){
   var cup=new List<NomadTriangle>();Func<float,float,float,NomadVertex> point=(x,y,z)=>{var p=V(0,0,0);p.Position[axis]=z*sign;p.Position[(axis+1)%3]=x;p.Position[(axis+2)%3]=y;return p;};
   for(int i=0;i<24;i++){
    float a=i*2*(float)Math.PI/24,b=(i+1)*2*(float)Math.PI/24;
    var lowA=point(.08f*(float)Math.Cos(a),.08f*(float)Math.Sin(a),0);var lowB=point(.08f*(float)Math.Cos(b),.08f*(float)Math.Sin(b),0);
    var hiA=point(.08f*(float)Math.Cos(a),.08f*(float)Math.Sin(a),.19f);var hiB=point(.08f*(float)Math.Cos(b),.08f*(float)Math.Sin(b),.19f);
    var cap=T(point(0,0,0),lowB,lowA);var side0=T(lowA,lowB,hiA);var side1=T(lowB,hiB,hiA);
    if(sign<0)foreach(var t in new[]{cap,side0,side1}){var swap=t.B;t.B=t.C;t.C=swap;}cup.AddRange(new[]{cap,side0,side1});
   }
   var expected=Vector3.zero;expected[axis]=-sign;Check((NomadPropOrientation.FindBottom(cup)-expected).sqrMagnitude<1e-8,"cup base axis "+axis+"/"+sign);
  }
  if(args.Length>0){
   using(var file=new System.IO.BinaryWriter(System.IO.File.Create(args[0]))){
    file.Write(System.Text.Encoding.ASCII.GetBytes("P6\n256 256\n255\n"));
    for(int y=0;y<256;y++)for(int x=0;x<256;x++){
     var c=NomadRollEndsTexture.Pixel((x+.5f)/256,(y+.5f)/256);
     file.Write((byte)(c.r*255));file.Write((byte)(c.g*255));file.Write((byte)(c.b*255));
    }
   }
  }
  Console.WriteLine("PASS: "+checks+" production native-detail checks: banner planes/alpha/UVs, independent spice cords with overlapping foliage, fixed pole contact, gravity drape and six tankard base orientations. Native GPU assets are not exercised.");
 }
}}
