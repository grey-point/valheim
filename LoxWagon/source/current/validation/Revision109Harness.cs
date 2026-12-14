using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
class Revision109Harness {
 static BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
 static int checks;
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 static void Main(string[] args){
  var directories=args.Skip(1).Prepend(Path.GetDirectoryName(args[0])).ToArray();
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var name=new AssemblyName(e.Name).Name+".dll";var file=directories.Select(d=>Path.Combine(d,name)).FirstOrDefault(File.Exists);return file==null?null:Assembly.LoadFrom(file);};
  var mod=Assembly.LoadFrom(args[0]);var game=Assembly.LoadFrom(Path.Combine(args[1],"assembly_valheim.dll"));var unity=Assembly.LoadFrom(Path.Combine(args[1],"UnityEngine.CoreModule.dll"));var harmony=Assembly.LoadFrom(Path.Combine(args[2],"0Harmony.dll"));
  var weather=mod.GetType("HaldorWagonMod.NomadWeather",true);var biome=game.GetType("Heightmap+Biome",true);
  foreach(var name in new[]{"None","Meadows","BlackForest","Swamp","Mountain","Plains","Ocean","Mistlands","AshLands","DeepNorth"}){
   var b=Enum.Parse(biome,name);bool actual=(bool)weather.GetMethod("SnowBiome",All).Invoke(null,new[]{b});Check(actual==(name=="Mountain"||name=="DeepNorth"),"snow biome "+name);
  }
  foreach(bool cold in new[]{false,true})foreach(bool covered in new[]{false,true})foreach(bool sheltered in new[]{false,true}){
   bool actual=(bool)weather.GetMethod("SnowAllowed",All).Invoke(null,new object[]{cold,covered,sheltered});Check(actual==(cold&&!(covered&&sheltered)),"snow cover policy");
  }
  var table=mod.GetType("HaldorWagonMod.NomadCartography",true);var patch=table.GetNestedType("UseWagonSave",All);var transpile=patch.GetMethod("Transpiler",All);
  var component=unity.GetType("UnityEngine.Component",true);var znet=game.GetType("ZNetView",true);
  var get=component.GetMethods().Single(m=>m.Name=="GetComponent"&&m.IsGenericMethodDefinition&&m.GetParameters().Length==0).MakeGenericMethod(znet);
  var ci=harmony.GetType("HarmonyLib.CodeInstruction",true);var listType=typeof(List<>).MakeGenericType(ci);
  Func<OpCode,object,object> instruction=(op,operand)=>Activator.CreateInstance(ci,new object[]{op,operand});
  var before=instruction(OpCodes.Nop,null);var getNet=instruction(OpCodes.Call,get);var after=instruction(OpCodes.Ret,null);
  var code=(IList)Activator.CreateInstance(listType);code.Add(before);code.Add(getNet);code.Add(after);
  var rewritten=((IEnumerable)transpile.Invoke(null,new object[]{code})).Cast<object>().ToArray();
  Check(rewritten.Length==3&&ReferenceEquals(before,rewritten[0])&&ReferenceEquals(after,rewritten[2]),"map patch altered unrelated native code");
  var replacement=ci.GetField("operand").GetValue(rewritten[1]) as MethodInfo;
  Check(replacement!=null&&replacement.DeclaringType==table&&replacement.Name=="NetworkView","native map network binding");
  foreach(int count in new[]{0,2}){
   var invalid=(IList)Activator.CreateInstance(listType);for(int i=0;i<count;i++)invalid.Add(instruction(OpCodes.Call,get));
   bool rejected=false;try{transpile.Invoke(null,new object[]{invalid});}catch(TargetInvocationException e){rejected=e.InnerException is InvalidOperationException;}Check(rejected,"changed native MapTable.Start accepted");
  }
  var pixelsType=mod.GetType("HaldorWagonMod.NomadTexturePixels",true);var sampler=RuntimeHelpers.GetUninitializedObject(pixelsType);
  var color=unity.GetType("UnityEngine.Color",true);var vector=unity.GetType("UnityEngine.Vector2",true);var pixels=Array.CreateInstance(color,256*256);
  for(int y=0;y<256;y++)for(int x=0;x<256;x++){
   double dx=x/255.0-.5,dy=y/255.0-.5,r=Math.Sqrt(dx*dx+dy*dy),edge=.37+.025*Math.Sin(Math.Atan2(dy,dx)*7);
   float shade=r>edge-.055?1:.3f;pixels.SetValue(Activator.CreateInstance(color,new object[]{shade,shade,shade,r<=edge?1f:0f}),y*256+x);
  }
  pixelsType.GetField("pixels",All).SetValue(sampler,pixels);var map=pixelsType.GetMethod("MapUV",All);var at=pixelsType.GetMethod("At",All);
  Action<float,float,bool> border=(x,y,roll)=>{
   var input=Activator.CreateInstance(vector,new object[]{x,y});var uv=map.Invoke(sampler,new object[]{input,roll,.5f});var c=at.Invoke(sampler,new[]{uv});
   Check((float)color.GetField("a").GetValue(c)>.5f&&(float)color.GetField("r").GetValue(c)>.9f,"pelt edge cropped to dark centre");
  };
  for(int i=0;i<40;i++){double angle=i*Math.PI/20;border(.5f+.5f*(float)Math.Cos(angle),.5f+.5f*(float)Math.Sin(angle),false);}
  for(int i=0;i<=16;i++){border(0,i/16f,true);border(1,i/16f,true);}
  var center=map.Invoke(sampler,new object[]{Activator.CreateInstance(vector,new object[]{.5f,.5f}),false,.5f});
  Check(Math.Abs((float)vector.GetField("x").GetValue(center)-.5f)<1e-6&&Math.Abs((float)vector.GetField("y").GetValue(center)-.5f)<1e-6,"front pelt center moved");
  Console.WriteLine("PASS: "+checks+" shipping-DLL checks for biome/cover snow policy, native MapTable binding and malformed-start rejection, and irregular pale pelt borders. No Unity scene or native texture sampling simulated.");
 }
}
