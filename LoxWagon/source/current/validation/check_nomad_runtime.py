"""Execute production cargo progression and wheel deformation in a numeric harness.
Unity rendering/physics are not emulated. Mesh/transform adapters use wagon coordinates.
"""
from pathlib import Path
import argparse,json,subprocess,tempfile
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
root=Path(__file__).resolve().parents[1];dotnet=Path(a.dotnet).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'));runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
source=(root/'src/VisualWheels.cs').read_text();methods=source[source.index('        private static int Find'):source.index('        internal static void Build')]
cargo=(root/'src/NomadCargo.cs').read_text();planner=cargo[cargo.index('    internal static class NomadCargoProgression'):cargo.index('    internal static class NomadStorage')]
cs=r'''using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text.Json;
struct Vector3 {public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 zero=>new Vector3();public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
struct Vector2 {public float x,y;public Vector2(float a,float b){x=a;y=b;}public static Vector2 zero=>new Vector2();}
struct Color {public float r,g,b,a;public static Color white=>new Color{r=1,g=1,b=1,a=1};}
struct Bounds {public Vector3 center,size;}
class Transform {public Vector3 TransformPoint(Vector3 p)=>p;public Vector3 InverseTransformPoint(Vector3 p)=>p;}
class Mesh {
 public Vector3[] vertices;public Vector2[] uv;public Color[] colors;public List<int[]> tris=new List<int[]>();
 public int subMeshCount {get=>tris.Count;set{while(tris.Count<value)tris.Add(Array.Empty<int>());}}
 public int[] GetTriangles(int i)=>tris[i];public void SetTriangles(int[] t,int i,bool b)=>tris[i]=t;
 public void Clear(){tris.Clear();}public void SetVertices(List<Vector3> v)=>vertices=v.ToArray();public void SetUVs(int i,List<Vector2> v)=>uv=v.ToArray();public void SetColors(List<Color> c)=>colors=c.ToArray();
 public void RecalculateNormals(){}public void RecalculateTangents(){}public void RecalculateBounds(){}
}
static class Mathf {public const float PI=(float)Math.PI;public static float Round(float x)=>(float)Math.Round(x);public static float Sqrt(float x)=>(float)Math.Sqrt(x);public static float Atan2(float x,float y)=>(float)Math.Atan2(x,y);public static float Abs(float x)=>Math.Abs(x);public static float Sin(float x)=>(float)Math.Sin(x);public static float Cos(float x)=>(float)Math.Cos(x);}
PLANNER
class Numeric {
METHODS
static Vector3 V(JsonElement a){return new Vector3(a[0].GetSingle(),a[1].GetSingle(),a[2].GetSingle());}
static void Main(string[] args){
 var input=JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;var results=new List<object>();
 foreach(var data in input.EnumerateArray()){
  var points=data.GetProperty("points").EnumerateArray().Select(V).ToArray();var parents=data.GetProperty("parents").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
  var b=data.GetProperty("bounds").EnumerateArray().ToDictionary(x=>x.GetProperty("id").GetInt32(),x=>new Bounds{center=V(x.GetProperty("center")),size=V(x.GetProperty("size"))});
  var mesh=new Mesh{vertices=points,uv=Enumerable.Range(0,points.Length).Select(i=>new Vector2(i,.25f)).ToArray(),colors=Enumerable.Repeat(Color.white,points.Length).ToArray()};
  mesh.tris.Add(data.GetProperty("indices").EnumerateArray().Select(x=>x.GetInt32()).ToArray());
  WidenWheel(mesh,Vector3.zero,points,parents,b,new Transform(),new Transform());
  results.Add(new{name=data.GetProperty("name").GetString(),positions=mesh.vertices.Select(v=>new[]{v.x,v.y,v.z}).ToArray(),indices=mesh.tris[0],source=mesh.uv.Select(v=>(int)v.x).ToArray()});
 }
 var visible=Enumerable.Range(0,25).Select(n=>Enumerable.Range(0,12).Where(i=>NomadCargoProgression.Visible(i,n)).ToArray()).ToArray();
 File.WriteAllText(args[1],JsonSerializer.Serialize(new{wheels=results,visible}));
}}
'''.replace('PLANNER',planner).replace('METHODS',methods)
fixtures=[]
for part in json.loads((root/'validation/data/stock-wheels.json').read_text()):
    v=np.array(part['positions']).reshape(-1,3);f=np.array(part['indices']).reshape(-1,3)
    _,wi=np.unique(np.round(v,5),axis=0,return_inverse=True)
    edges=np.vstack([wi[f[:,[0,1]]],wi[f[:,[1,2]]],wi[f[:,[2,0]]]])
    count,label=connected_components(coo_matrix((np.ones(len(edges)),(edges[:,0],edges[:,1])),shape=(wi.max()+1,wi.max()+1)),directed=False)
    groups=label[wi];assert count==2;parents=np.zeros(len(v),dtype=int);bounds=[]
    for group in range(count):
        ids=np.flatnonzero(groups==group);parents[ids]=ids[0];lo=v[ids].min(0);hi=v[ids].max(0)
        bounds.append(dict(id=int(ids[0]),center=((lo+hi)/2).tolist(),size=(hi-lo).tolist()))
    fixtures.append(dict(name=part['name'],points=v.tolist(),indices=f.ravel().tolist(),parents=parents.tolist(),bounds=bounds))
with tempfile.TemporaryDirectory() as temp:
    d=Path(temp);src=d/'Numeric.cs';src.write_text(cs);out=d/'Numeric.dll';input=d/'input.json';output=d/'output.json';input.write_text(json.dumps(fixtures))
    subprocess.run([str(dotnet),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(src)],check=True)
    out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
    subprocess.run([str(dotnet),str(out),str(input),str(output)],check=True)
    actual=json.loads(output.read_text())
model=json.loads((root/'assets/nomad-scene.json').read_text())
for row,fixture in zip(actual['wheels'],fixtures):
    vv=np.array(row['positions']);f=np.array(row['indices']).reshape(-1,3)
    expected=[]
    for p in model['parts']:
        if p['group']=='base' and p['name'].startswith(row['name']):expected.extend(np.array(p['positions']).reshape(-1,3)[np.array(p['indices']).reshape(-1,3)].reshape(-1,3))
    def canon(v):return sorted(map(tuple,np.round(v,4)))
    assert canon(vv[f].reshape(-1,3))==canon(expected),row['name']+' differs from approved preview'
    hub=next(b for b in fixture['bounds'] if b['size'][1]<.5)
    original=np.array(fixture['points']);source=np.array(row['source']);parents=np.array(fixture['parents']);mask=parents[source]==hub['id']
    assert np.allclose(vv[mask],original[source[mask]],atol=2e-7),'hub moved'
for occupied,visible in enumerate(actual['visible']):
    expected=[i for i,s in enumerate(model['runtime']['stages']) if occupied>=s['slots']]
    assert visible==expected,(occupied,visible,expected)
print('PASS: actual C# wheel deformation matches all four approved preview wheels; hubs retained; actual C# loading order matches authoring at 0-24 occupied slots.')
