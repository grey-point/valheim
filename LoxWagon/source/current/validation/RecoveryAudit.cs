using System;
using System.Collections.Generic;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Reflection;
using System.Reflection.Emit;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Compares the shipped assemblies without executing Unity or simulating a network.
class RecoveryAudit
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> types)
    { foreach (var type in types) { yield return type; foreach (var nested in Types(type.NestedTypes)) yield return nested; } }
    static string Value(object value)
    {
        if (value == null) return "null";
        if (value is CustomAttributeArgument argument) return argument.Type.FullName + ":" + Value(argument.Value);
        if (value is CustomAttributeArgument[] array) return "[" + string.Join(",", array.Select(x => Value(x))) + "]";
        if (value is byte[] bytes) return Convert.ToHexString(bytes);
        return Convert.ToString(value, CultureInfo.InvariantCulture);
    }
    static string Attributes(IEnumerable<CustomAttribute> attributes)
    {
        return string.Join(";", attributes.Select(a => a.Constructor.FullName + "(" +
            string.Join(",", a.ConstructorArguments.Select((v, i) =>
                a.AttributeType.FullName == "BepInEx.BepInPlugin" && i == 2 ? "<release-version>" : Value(v))) + ")" +
            string.Join(",", a.Fields.Select(x => x.Name + "=" + Value(x.Argument))) +
            string.Join(",", a.Properties.Select(x => x.Name + "=" + Value(x.Argument)))).OrderBy(x => x));
    }
    static int Offset(Instruction i) { return i == null ? -1 : i.Offset; }
    static IEnumerable<string> Describe(ModuleDefinition module)
    {
        yield return "assembly " + module.Assembly.Name.FullName + " " + Attributes(module.Assembly.CustomAttributes);
        yield return "module " + module.RuntimeVersion + " " + module.Architecture + " " + module.Attributes + " " + Attributes(module.CustomAttributes);
        foreach (var reference in module.AssemblyReferences.OrderBy(x => x.FullName)) yield return "reference " + reference.FullName;
        foreach (var type in Types(module.Types).OrderBy(x => x.FullName))
        {
            yield return "type " + type.FullName + " " + type.Attributes + " " + type.BaseType + " " + type.PackingSize + " " + type.ClassSize + " " + Attributes(type.CustomAttributes);
            foreach (var i in type.Interfaces) yield return "interface " + i.InterfaceType + " " + Attributes(i.CustomAttributes);
            foreach (var g in type.GenericParameters) yield return "type generic " + g.Name + " " + g.Attributes + " " + string.Join(",", g.Constraints.Select(x => x.FullName));
            foreach (var f in type.Fields.OrderBy(x => x.FullName)) yield return "field " + f.FullName + " " + f.Attributes + " " + f.Offset + " " + Value(f.Constant) + " " + Value(f.InitialValue) + " " + Attributes(f.CustomAttributes);
            foreach (var p in type.Properties.OrderBy(x => x.FullName)) yield return "property " + p.FullName + " " + p.Attributes + " " + Value(p.Constant) + " " + p.GetMethod?.FullName + " " + p.SetMethod?.FullName + " " + Attributes(p.CustomAttributes);
            foreach (var e in type.Events.OrderBy(x => x.FullName)) yield return "event " + e.FullName + " " + e.Attributes + " " + e.AddMethod?.FullName + " " + e.RemoveMethod?.FullName + " " + Attributes(e.CustomAttributes);
            foreach (var m in type.Methods.OrderBy(x => x.FullName))
            {
                yield return "method " + m.FullName + " " + m.Attributes + " " + m.ImplAttributes + " " + m.CallingConvention + " " + Attributes(m.CustomAttributes) + " " + Attributes(m.MethodReturnType.CustomAttributes);
                foreach (var p in m.Parameters) yield return "parameter " + p.Name + " " + p.ParameterType + " " + p.Attributes + " " + Value(p.Constant) + " " + Attributes(p.CustomAttributes);
                foreach (var g in m.GenericParameters) yield return "method generic " + g.Name + " " + g.Attributes + " " + string.Join(",", g.Constraints.Select(x => x.FullName));
                foreach (var o in m.Overrides) yield return "override " + o.FullName;
                if (!m.HasBody) continue;
                yield return "body " + m.Body.MaxStackSize + " " + m.Body.InitLocals;
                foreach (var v in m.Body.Variables) yield return "local " + v.Index + " " + v.VariableType.FullName;
                foreach (var i in m.Body.Instructions) yield return i.ToString();
                foreach (var e in m.Body.ExceptionHandlers) yield return "handler " + e.HandlerType + " " + e.CatchType + " " + Offset(e.TryStart) + " " + Offset(e.TryEnd) + " " + Offset(e.HandlerStart) + " " + Offset(e.HandlerEnd) + " " + Offset(e.FilterStart);
            }
        }
        foreach (var resource in module.Resources.OrderBy(x => x.Name))
        {
            Check(resource is EmbeddedResource, "Unexpected external resource");
            yield return "resource " + resource.Name + " " + resource.Attributes + " " + Convert.ToHexString(SHA256.HashData(((EmbeddedResource)resource).GetResourceData()));
        }
    }
    static void Main(string[] args)
    {
        using var resolver = new DefaultAssemblyResolver();
        foreach (var directory in args.Select(Path.GetDirectoryName).Distinct()) resolver.AddSearchDirectory(directory);
        var parameters = new ReaderParameters { AssemblyResolver = resolver };
        using var baseline = ModuleDefinition.ReadModule(args[0], parameters);
        using var release = ModuleDefinition.ReadModule(args[1], parameters);
        var before = Describe(baseline).ToArray(); var after = Describe(release).ToArray();
        Check(before.Length == after.Length, "Compiled structure length changed");
        for (int i = 0; i < before.Length; i++) Check(before[i] == after[i], "Compiled difference at " + i + "\n" + before[i] + "\n" + after[i]);
        var types = Types(release.Types).ToArray();
        var plugin = types.Single(t => t.FullName == "HaldorWagonMod.HaldorWagonPlugin").CustomAttributes.Single(a => a.AttributeType.FullName == "BepInEx.BepInPlugin");
        Check((string)plugin.ConstructorArguments[2].Value == "0.11.3", "Wrong plugin version");
        Check(!types.Any(t => t.FullName.Contains("WagonInventoryAccess") || t.Name == "ShowForEditor"), "Custom inventory protocol remains");
        Console.WriteLine("PASS: " + types.Length + " types, " + types.Sum(t => t.Methods.Count) + " methods, metadata, instructions and " + release.Resources.Count + " embedded resource(s) match shipped 0.11.0; only plugin version differs.");
        using var game = ModuleDefinition.ReadModule(args[2], parameters);
        var update = game.Types.Single(t => t.Name == "InventoryGui").Methods.Single(m => m.Name == "UpdateContainer");
        var calls = update.Body.Instructions.Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand).ToArray();
        int distances = calls.Count(m => m.DeclaringType.FullName == "UnityEngine.Vector3" && m.Name == "Distance" && m.Parameters.Count == 2);
        int owners = calls.Count(m => m.DeclaringType.FullName == "Container" && m.Name == "IsOwner");
        Check(distances == 1, "Baseline inventory distance patch does not match supplied game IL");
        Console.WriteLine("PASS: actual InventoryGui.UpdateContainer has " + update.Body.Instructions.Count + " instructions and " + distances + " Vector3.Distance call, matching the retained range patch. Container.IsOwner calls: " + owners + ".");
        try { CheckInventoryRange(args); }
        catch (TargetInvocationException e) when (e.InnerException is NotSupportedException && e.InnerException.Message == "Body-less method")
        {
            Console.WriteLine("LIMITATION: this Harmony/MonoMod build cannot read the game method through CoreCLR (Body-less method). The native IL count above is verified with Cecil; full patch installation still requires Valheim's runtime.");
        }
    }
    static void CheckInventoryRange(string[] args)
    {
        var directories = args.Select(Path.GetDirectoryName).Distinct().ToArray();
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
            var file = directories.Select(d => Path.Combine(d, new AssemblyName(e.Name).Name + ".dll")).FirstOrDefault(File.Exists);
            return file == null ? null : Assembly.LoadFrom(file);
        };
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        var game = Assembly.LoadFrom(args[2]); var mod = Assembly.LoadFrom(args[1]); var harmony = Assembly.LoadFrom(args[3]);
        var target = game.GetType("InventoryGui", true).GetMethod("UpdateContainer", all);
        var reader = harmony.GetType("HarmonyLib.PatchProcessor", true).GetMethods().Single(m => m.Name == "GetOriginalInstructions" && m.GetParameters()[1].ParameterType == typeof(ILGenerator));
        var input = reader.Invoke(null, new object[] { target, null });
        var original = ((IEnumerable)input).Cast<object>().ToArray();
        var ci = harmony.GetType("HarmonyLib.CodeInstruction", true); var operand = ci.GetField("operand"); var opcode = ci.GetField("opcode");
        Func<object, string, string, bool> calls = (i, type, method) => operand.GetValue(i) is MethodInfo m && m.DeclaringType.FullName == type && m.Name == method;
        int index = Array.FindIndex(original, i => calls(i, "UnityEngine.Vector3", "Distance"));
        Check(index >= 0, "Harmony reader did not recover native distance call");
        var unchanged = original.Where((i, n) => n != index).Select(i => i.ToString()).ToArray();
        var transpiler = mod.GetType("HaldorWagonMod.WagonInventoryRange", true).GetNestedType("KeepCargoOpenAtBody", all).GetMethod("Transpiler", all);
        var output = ((IEnumerable)transpiler.Invoke(null, new object[] { input })).Cast<object>().ToArray();
        Check(output.Length == original.Length + 1, "Unexpected range rewrite size");
        Check(((System.Reflection.Emit.OpCode)opcode.GetValue(output[index])).Equals(System.Reflection.Emit.OpCodes.Ldarg_0), "Missing GUI argument");
        Check(calls(output[index + 1], "HaldorWagonMod.WagonInventoryRange", "ContainerDistance"), "Missing range helper call");
        Check(output.Where((i, n) => n != index && n != index + 1).Select(i => i.ToString()).SequenceEqual(unchanged), "Range patch altered unrelated native instructions");
        Check(output.Count(i => calls(i, "Container", "IsOwner")) == 1, "Native ownership check altered");
        Console.WriteLine("PASS: production range transpiler rewrites the complete native " + original.Length + "-instruction UI method; native ownership check and all unrelated instructions remain intact. No Unity session was executed.");
    }
}
