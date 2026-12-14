// Native material-selection regression fixture. Does not simulate Unity rendering.
using GreyPoint.BoneSpire;
using UnityEngine;
using Jotunn.Managers;

int checks = 0;
void Check(bool condition, string label) { if (!condition) throw new Exception("FAIL: " + label); checks++; }
Material Surface(string name, string shader, string texture) {
 var m = new Material(new Shader { name = shader }) { name = name };
 m.SetTexture("_MainTex", new Texture { name = texture, width = 256, height = 256 });
 m.SetTexture("_BumpMap", new Texture { name = texture + "_normal", width = 256, height = 256 });
 return m;
}
var wood = Surface("logwall", "Custom/Piece", "wood_albedo");
wood.SetFloat("_ValueNoiseVertex",1); wood.EnableKeyword("_VALUENOISEVERTEX_ON");
var snow = Surface("logwall", "Valheim/Snow Mesh", "snow_albedo");
var bone = Surface("bonefragments", "Standard", "bone_albedo");
var rope = Surface("thread", "Standard", "thread_albedo");
PrefabManager.Instance.Prefabs["wood_pole_log"] = new GameObject(new MeshRenderer(snow,wood));
PrefabManager.Instance.Prefabs["bone_stack"] = new GameObject(new MeshRenderer(bone));
PrefabManager.Instance.Prefabs["LinenThread"] = new GameObject(new MeshRenderer(rope));
// This reproduces the failure: global lookup is unavailable while a native
// renderer still has the correct shader reference. Its fallback is permitted.
Check(Shader.Find("Custom/Piece") == null && !wood.shader.isSupported, "Fixture has no global shader and reports unsupported");
Shader.FindCalls = 0;
var palette = NativeMaterials.Build();
Check(palette.Length == 9, "All materials created despite unavailable global lookup");
Check(Shader.FindCalls == 0, "No global shader lookup during palette creation");
for (int i=0;i<palette.Length;i++) {
 var m=palette[i]; var donor=i==3?rope:i<=2||i==8?wood:bone;
 Check(ReferenceEquals(m.shader,wood.shader), "Loaded native building shader retained " + i);
 Check(ReferenceEquals(m.GetTexture("_MainTex"),donor.GetTexture("_MainTex")), "Correct albedo, excluding snow " + i);
 Check(ReferenceEquals(m.GetTexture("_BumpMap"),donor.GetTexture("_BumpMap")), "Correct normal map " + i);
 Check(m.GetFloat("_ValueNoiseVertex")==0 && !m.IsKeywordEnabled("_VALUENOISEVERTEX_ON") && m.GetFloat("_WindStrength")==0, "No inherited displacement " + i);
 Check(m.renderQueue==2000 && !m.IsKeywordEnabled("_ALPHATEST_ON"), "Opaque surface retained " + i);
}
Check(wood.GetFloat("_ValueNoiseVertex")==1 && wood.IsKeywordEnabled("_VALUENOISEVERTEX_ON"), "Native donor was not modified");
Check(ReferenceEquals(palette[0].GetTexture("_MainTex"),wood.GetTexture("_MainTex")), "Snow material skipped even when listed first");
Console.WriteLine($"PASS: {checks} material regressions. Loaded native shader works with unavailable global lookup; correct surface textures; opaque rigid materials; native donors unchanged.");
Console.WriteLine("API fixtures only. Unity rendering and in-game registration were not executed.");

namespace UnityEngine {
 public class Object { public string name; public static void Destroy(Object o) {} }
 public class Texture : Object { public int width,height; }
 public class Shader : Object {
  public static int FindCalls; public bool isSupported => false;
  public static Shader Find(string name) { FindCalls++; return null; }
 }
 public struct Color { public Color(float r,float g,float b){} public static Color black=>new(); }
 public struct Vector2 { public static Vector2 one=>new(); public static Vector2 zero=>new(); }
 public struct Vector4 { public Vector4(float x,float y,float z,float w){} }
 public class Material : Object {
  public Shader shader; public int renderQueue;
  readonly Dictionary<string,Texture> textures=new(); readonly Dictionary<string,float> numbers=new(); readonly HashSet<string> keywords=new();
  public Material(Shader shader){this.shader=shader;}
  public bool HasProperty(string property)=>true;
  public Texture GetTexture(string property)=>textures.GetValueOrDefault(property);
  public void SetTexture(string property,Texture value)=>textures[property]=value;
  public void SetFloat(string property,float value)=>numbers[property]=value;
  public float GetFloat(string property)=>numbers.GetValueOrDefault(property);
  public void EnableKeyword(string keyword)=>keywords.Add(keyword);
  public void DisableKeyword(string keyword)=>keywords.Remove(keyword);
  public bool IsKeywordEnabled(string keyword)=>keywords.Contains(keyword);
  public void SetTextureScale(string property,Vector2 value){} public void SetTextureOffset(string property,Vector2 value){}
  public void SetVector(string property,Vector4 value){} public void SetColor(string property,Color value){}
  public void SetOverrideTag(string tag,string value){}
 }
 public class Renderer : Object { public Material[] sharedMaterials; }
 public class MeshRenderer : Renderer { public MeshRenderer(params Material[] materials){sharedMaterials=materials;} }
 public class SkinnedMeshRenderer : Renderer {}
 public class GameObject : Object {
  readonly Renderer[] renderers; public GameObject(params Renderer[] renderers){this.renderers=renderers;}
  public T[] GetComponentsInChildren<T>(bool inactive)=>renderers.OfType<T>().ToArray();
 }
}
namespace Jotunn.Managers { public class PrefabManager {
 public static PrefabManager Instance = new(); public Dictionary<string,GameObject> Prefabs=new();
 public GameObject GetPrefab(string name)=>Prefabs.GetValueOrDefault(name);
} }
public class ObjectDB { public static ObjectDB instance; public GameObject GetItemPrefab(string name)=>null; }
namespace GreyPoint.BoneSpire {
 public static class BoneSpirePlugin { public static TestLog Log=new(); }
 public class TestLog { public void LogInfo(string text){} }
}
