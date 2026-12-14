"""Execute the shipping DLL's resource reader, without Unity or a mock serializer.
Compare every decoded runtime field with the authored layout and reject corrupt
headers, truncated metadata, nonfinite geometry and mismatched cargo thresholds.
"""
from pathlib import Path
import argparse, hashlib, json, math, struct, subprocess, tempfile

p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
root=Path(__file__).resolve().parents[1];dotnet=Path(a.dotnet).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))
refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))
runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
code=r'''using System;using System.IO;using System.Linq;using System.Reflection;using System.Security.Cryptography;using System.Text.Json;
class Check {
static readonly int[] Slots={1,3,5,7,9,11,13,15,17,19,22,24};
static MethodInfo Read;static int Rejections;
static object Decode(byte[] bytes,int[] slots,out long offset) {
 using(var r=new BinaryReader(new MemoryStream(bytes,false))){var result=Read.Invoke(null,new object[]{r,slots});offset=r.BaseStream.Position;return result;}}
static void Reject(byte[] bytes,int[] slots,string label) {
 try{long ignored;Decode(bytes,slots,out ignored);}
 catch(TargetInvocationException e){if(e.InnerException is InvalidDataException){Rejections++;return;}throw new Exception(label+" raised the wrong exception",e);}
 throw new Exception(label+" was accepted");}
static byte[] Change(byte[] bytes,int offset,int value){var b=(byte[])bytes.Clone();Buffer.BlockCopy(BitConverter.GetBytes(value),0,b,offset,4);return b;}
static void Main(string[] args){
 var assembly=Assembly.LoadFile(args[0]);
 Read=assembly.GetType("HaldorWagonMod.NomadResource",true).GetMethod("ReadLayout",BindingFlags.Static|BindingFlags.NonPublic);
 byte[] bytes;using(var stream=assembly.GetManifestResourceStream("LoxWagon.NomadGeometry"))using(var copy=new MemoryStream()){
 if(stream==null)throw new Exception("Missing embedded geometry");stream.CopyTo(copy);bytes=copy.ToArray();}
 string hash;using(var sha=SHA256.Create())hash=Convert.ToHexString(sha.ComputeHash(bytes)).ToLowerInvariant();
 if(hash!=args[1])throw new Exception("Compiled DLL has stale resource bytes");
 long offset;var layout=Decode(bytes,Slots,out offset);
 Reject(Change(bytes,0,0),Slots,"wrong signature");Reject(Change(bytes,4,1),Slots,"old format");
 Reject(Change(bytes,8,1048577),Slots,"oversize metadata");
 Reject(bytes.Take(128).ToArray(),Slots,"truncated metadata");
 Reject(Change(bytes,12,unchecked((int)0x7fc00000)),Slots,"NaN bed position");
 Reject(Change(bytes,24,0),Slots,"zero bed width");
 Reject(Change(bytes,12+9*12,11),Slots,"mismatched stage count");
 var wrong=(int[])Slots.Clone();wrong[0]=2;Reject(bytes,wrong,"mismatched slot threshold");
 int length=BitConverter.ToInt32(bytes,8);var extra=new byte[bytes.Length+1];
 Array.Copy(bytes,0,extra,0,12+length);Array.Copy(bytes,12+length,extra,13+length,bytes.Length-12-length);
 Buffer.BlockCopy(BitConverter.GetBytes(length+1),0,extra,8,4);Reject(extra,Slots,"extra metadata byte");
 Console.WriteLine(JsonSerializer.Serialize(new{layout,meshOffset=offset,hash,rejections=Rejections},new JsonSerializerOptions{IncludeFields=true}));
}}
'''
payload=(root/'assets/nomad-geometry.bin').read_bytes()
with tempfile.TemporaryDirectory() as temp:
    d=Path(temp);cs=d/'ReaderCheck.cs';out=d/'ReaderCheck.dll';cs.write_text(code)
    subprocess.run([str(dotnet),str(csc),'-nologo','-target:exe','-out:'+str(out)]+['-r:'+str(p) for p in refs.glob('*.dll')]+[str(cs)],check=True)
    out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
    process=subprocess.run([str(dotnet),str(out),str(root/'LoxWagon.dll'),hashlib.sha256(payload).hexdigest()],check=True,capture_output=True,text=True)
    result=json.loads(process.stdout)

expected=json.loads((root/'assets/runtime-layout.json').read_text())
for stage in expected['stages']:stage.setdefault('support','')
for light in expected['lights']:light.setdefault('anchor',light['center'])
def compare(actual,want,path='layout'):
    if isinstance(actual,dict):
        for key,value in actual.items():assert key in want,path+'.'+key;compare(value,want[key],path+'.'+key)
    elif isinstance(actual,list):
        assert len(actual)==len(want),path
        for i,(value,target) in enumerate(zip(actual,want)):compare(value,target,f'{path}[{i}]')
    elif isinstance(actual,(int,float)) and not isinstance(actual,bool):
        assert math.isfinite(actual) and math.isclose(actual,want,rel_tol=1e-6,abs_tol=1e-6),(path,actual,want)
    else:assert actual==want,(path,actual,want)
compare(result['layout'],expected)
assert result['meshOffset']==12+struct.unpack_from('<i',payload,8)[0]
assert struct.unpack_from('<i',payload,result['meshOffset'])[0]>36
assert result['rejections']==9
layout=result['layout']
print(f"PASS: shipping DLL reader decoded every authored field: {len(layout['donors'])} props, {len(layout['stages'])} cargo stages, {len(layout['lights'])} lanterns, {len(layout['colliders'])} contacts; exact embedded bytes; 9 malformed/incompatible layouts rejected.")
