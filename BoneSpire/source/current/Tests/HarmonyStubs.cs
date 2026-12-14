// Portable reflection/IL data doubles. The shipped Harmony API is checked
// separately by Bindings; these do not install runtime detours.
using System.Reflection;
using System.Reflection.Emit;
namespace HarmonyLib
{
 [AttributeUsage(AttributeTargets.Class,AllowMultiple=true)]
 public sealed class HarmonyPatch:Attribute { public HarmonyPatch(){} public HarmonyPatch(Type t,string name){} public HarmonyPatch(Type t,string name,Type[] args){} public HarmonyPatch(Type t,string name,Type[] args,ArgumentType[] modifiers){} }
 public class HarmonyPriority:Attribute {public HarmonyPriority(int p){}}
 public static class Priority{public const int Last=0;}
 public enum ArgumentType { Normal, Ref }
 public static class AccessTools
 {
  public const BindingFlags all=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
  public static T MethodDelegate<T>(MethodInfo method) where T:Delegate => (T)method.CreateDelegate(typeof(T));
  public static FieldInfo Field(Type t,string name)=>t.GetField(name,all);
  public static MethodInfo Method(Type t,string name,Type[] args=null)=>args==null?t.GetMethod(name,all):t.GetMethod(name,all,null,args,null);
 }
 public class CodeInstruction
 {
  public OpCode opcode;public object operand;public List<Label> labels=new();public List<object> blocks=new();
  public CodeInstruction(OpCode op,object value=null){opcode=op;operand=value;}
  public bool LoadsField(FieldInfo field)=>opcode==OpCodes.Ldfld && field!=null && Equals(operand,field);
  public bool Calls(MethodInfo method)=>(opcode==OpCodes.Call||opcode==OpCodes.Callvirt)&&Equals(operand,method);
 }
}
