using Mono.Cecil;

if(args.Length < 5) throw new Exception("Usage: Bindings MOD_DLL GAME_REFS UNITY_REFS BEPINEX_CORE JOTUNN_DIR [FRAMEWORK_REFS]");
var resolver=new IndexedResolver(args.Skip(1));
var mod=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters{AssemblyResolver=resolver});
int members=0,hooks=0;
var errors=new List<string>();
foreach(var reference in mod.MainModule.GetMemberReferences())
{
 string scope=reference.DeclaringType.Scope.Name.Replace(".dll","");
 if(!(scope.StartsWith("assembly_")||scope.StartsWith("Unity")||scope=="Jotunn"||scope=="BepInEx"||scope=="0Harmony"))continue;
 try {
  IMemberDefinition resolved=reference is MethodReference m?m.Resolve():reference is FieldReference f?f.Resolve():null;
  if(resolved==null)errors.Add("Unresolved " + reference.FullName);else members++;
 }catch(Exception e){errors.Add(reference.FullName+" : "+e.Message);}
}
foreach(var type in mod.MainModule.Types)
foreach(var a in type.CustomAttributes.Where(a=>a.AttributeType.FullName=="HarmonyLib.HarmonyPatch" && a.ConstructorArguments.Count>=2))
{
 if(a.ConstructorArguments[0].Value is not TypeReference tr || a.ConstructorArguments[1].Value is not string method)continue;
 var target=tr.Resolve();var candidates=target.Methods.Where(m=>m.Name==method).ToList();
 string[] signature=null;
 if(a.ConstructorArguments.Count>=3 && a.ConstructorArguments[2].Value is CustomAttributeArgument[] parameters)
 {
  signature=parameters.Select(p=>((TypeReference)p.Value).FullName).ToArray();
  if(a.ConstructorArguments.Count>=4 && a.ConstructorArguments[3].Value is CustomAttributeArgument[] modifiers)
   for(int i=0;i<modifiers.Length;i++)if(Convert.ToInt32(modifiers[i].Value)==1||Convert.ToInt32(modifiers[i].Value)==2)signature[i]+="&";
  candidates=candidates.Where(m=>m.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(signature)).ToList();
 }
 if(candidates.Count!=1){errors.Add($"Hook {type.Name}: expected one {tr.FullName}.{method}, found {candidates.Count}");continue;}
 var original=candidates.Single();
 foreach(var patch in type.Methods.Where(m=>m.Name=="Prefix"||m.Name=="Postfix"||m.Name=="Finalizer"))
 foreach(var p in patch.Parameters)
 {
  string actual=p.ParameterType.GetElementType().FullName;
  if(p.Name=="__result" && actual!=original.ReturnType.FullName)errors.Add(type.Name+": result type mismatch");
  if(p.Name.StartsWith("__")&&int.TryParse(p.Name.Substring(2),out int index))
   if(index>=original.Parameters.Count||actual!=original.Parameters[index].ParameterType.GetElementType().FullName)errors.Add(type.Name+": argument type mismatch "+p.Name);
 }
 Console.WriteLine("PASS hook: " + original.FullName);hooks++;
}
var game=resolver.Resolve(new AssemblyNameReference("assembly_valheim",new Version(0,0,0,0)));
var inventory=game.MainModule.Types.Single(t=>t.Name=="Inventory");
var add=inventory.Methods.Where(m=>(m.Name=="AddItem"||m.Name=="CanAddItem")&&m.ReturnType.FullName=="System.Boolean"&&m.Parameters.Count>0&&
 (m.Parameters[0].ParameterType.FullName=="ItemDrop/ItemData"||m.Parameters[0].ParameterType.FullName=="UnityEngine.GameObject")).ToList();
if(add.Count<6)errors.Add("Inventory insertion overloads missing");
var loads=inventory.Methods.Where(m=>m.Name=="Load").ToList();
if(loads.Count!=2)errors.Add("Review changed Inventory.Load overloads");
var zdos=game.MainModule.Types.Single(t=>t.Name=="ZDOMan").Fields.SingleOrDefault(f=>f.Name=="m_objectsByID");
if(zdos?.FieldType.FullName!="System.Collections.Generic.Dictionary`2<ZDOID,ZDO>")errors.Add("ZDO index reflection contract changed");
if(mod.MainModule.AssemblyReferences.Any(r=>r.Name=="Assembly-CSharp"))errors.Add("Obsolete assembly reference");
if(mod.Name.Version!=new Version(0,1,11,0))errors.Add("Unexpected assembly version");
foreach(string field in new[]{"m_width","m_height"})
 if(inventory.Fields.SingleOrDefault(f=>f.Name==field)?.FieldType.FullName!="System.Int32")errors.Add("Inventory resize reflection contract changed: "+field);
var gui = game.MainModule.Types.Single(t => t.Name == "InventoryGui");
if (gui.Fields.SingleOrDefault(f => f.Name == "m_currentContainer")?.FieldType.Name != "Container" ||
    gui.Fields.SingleOrDefault(f => f.Name == "m_autoCloseDistance")?.FieldType.FullName != "System.Single")
    errors.Add("Inventory distance field contract changed");
var registration=mod.MainModule.Types.Single(t=>t.Name=="BoneSpirePlugin").Methods.Single(m=>m.Name=="Register");
if(registration.Body.Instructions.Count(i=>i.Operand is MethodReference r && r.Name=="CreatePiece")!=2)
    errors.Add("Expected exactly two build pieces");
if(game.MainModule.Types.Single(t=>t.Name=="WearNTear").Fields.SingleOrDefault(f=>f.Name=="m_renderers")?.FieldType.FullName!="System.Collections.Generic.List`1<UnityEngine.Renderer>")errors.Add("Renderer list changed");
var piece=mod.MainModule.Types.Single(t=>t.Name=="BoneSpirePlugin").Methods.Single(m=>m.Name=="CreatePiece");
if (piece.Body.Instructions.Count(i=>i.Operand is MethodReference r && r.Name=="AddRequirement") != 1 ||
    !piece.Body.Instructions.Any(i=>i.Operand is string s && s=="RoundLog"))
    errors.Add("Unexpected construction recipe");
if (mod.MainModule.GetMemberReferences().OfType<MethodReference>().Any(m=>m.DeclaringType.FullName=="System.IO.File" &&
    m.Name.StartsWith("Write"))) errors.Add("Unexpected automatic file export in plugin");
// Publicized game references may contain only signatures. When full game IL is
// supplied, check the actual comparison that both inventory mods cooperate on.
foreach (var folder in args.Skip(1))
{
    foreach (var file in Directory.EnumerateFiles(folder,"assembly_valheim*.dll"))
    {
        using var image=AssemblyDefinition.ReadAssembly(file);
        var type=image.MainModule.Types.Single(t=>t.Name=="InventoryGui");
        var update=type.Methods.Single(m=>m.Name=="UpdateContainer");
        if (!update.HasBody || update.Body.Instructions.Count<20) continue;
        var code=update.Body.Instructions;
        int limits=Enumerable.Range(1,code.Count-1).Count(i=>code[i-1].OpCode.Code==Mono.Cecil.Cil.Code.Ldarg_0 &&
            code[i].OpCode.Code==Mono.Cecil.Cil.Code.Ldfld && code[i].Operand is FieldReference f && f.Name=="m_autoCloseDistance");
        int distances=code.Count(i=>i.Operand is MethodReference m && m.Name=="Distance" && m.DeclaringType.FullName=="UnityEngine.Vector3");
        if(limits!=1 || distances!=1) errors.Add("Inventory comparison layout changed in "+Path.GetFileName(file));
        else Console.WriteLine("PASS native UpdateContainer method body: one limit load and one vanilla distance call in "+Path.GetFileName(file));
        var eye=image.MainModule.Types.Single(t=>t.Name=="Character").Methods.Single(m=>m.Name=="GetEyePoint" && m.Parameters.Count==0);
        if (!eye.IsPublic) errors.Add("Native eye-point accessor is inaccessible");
    }
}
if(errors.Count>0)throw new Exception(string.Join("\n",errors));
Console.WriteLine($"PASS: {members} external member bindings, {hooks} explicit Harmony hook contracts, {add.Count} insertion overloads, {loads.Count} load overloads, ZDO index contract, assembly version.");
Console.WriteLine("Reference validation only. No Unity native runtime or in-game behavior was executed.");

sealed class IndexedResolver : DefaultAssemblyResolver
{
 readonly Dictionary<string,string> files=new();readonly Dictionary<string,AssemblyDefinition> cache=new();
 public IndexedResolver(IEnumerable<string> dirs)
 {
  foreach(string d in dirs){AddSearchDirectory(d);foreach(string f in Directory.EnumerateFiles(d,"*.dll"))
   try{using var a=AssemblyDefinition.ReadAssembly(f);files.TryAdd(a.Name.Name,f);}catch(BadImageFormatException){}catch(ArgumentException){} }
 }
 public override AssemblyDefinition Resolve(AssemblyNameReference name)=>Resolve(name,new ReaderParameters());
 public override AssemblyDefinition Resolve(AssemblyNameReference name,ReaderParameters p)
 {
  if(cache.TryGetValue(name.Name,out var a))return a;
  if(!files.TryGetValue(name.Name,out string path))return base.Resolve(name,p);
  a=AssemblyDefinition.ReadAssembly(path,new ReaderParameters{AssemblyResolver=this});cache[name.Name]=a;return a;
 }
}
