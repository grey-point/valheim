using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class ExpeditionStructure
    {
        internal const float Floor=2.38f, Front=-1.94f, Rear=3.42f;
        internal static NomadLayout Layout;
        internal static float Roof(float x)
        {
            x=Mathf.Abs(x);
            float[] xx={0,.54f,1.17f,1.48f,1.61f},yy={5.10f,5.03f,4.66f,4.12f,3.10f};
            for(int i=1;i<xx.Length;i++)if(x<=xx[i])return Mathf.Lerp(yy[i-1],yy[i],(x-xx[i-1])/(xx[i]-xx[i-1]));
            return 3.0f;
        }
        internal static Vector3 V(float[] a){return new Vector3(a[0],a[1],a[2]);}
        internal static void Build(GameObject wagon,GameObject cart,Container inventory)
        {
            var g=new ExpeditionGeometry(wagon,cart);wagon.AddComponent<ExpeditionCamp>();
            // Only the real rear chest opens the hold. Cargo Wagon retains its hotspots.
            foreach(var name in new[]{"CargoAccess-1","CargoAccess1"}){var hit=wagon.transform.Find(name);if(hit!=null)UnityEngine.Object.DestroyImmediate(hit.gameObject);}
            var stages=new Transform[NomadCargoProgression.Slots.Length];
            var cargo=wagon.AddComponent<NomadCargoVisuals>();cargo.Stages=new GameObject[stages.Length];
            var materials=wagon.AddComponent<NomadMaterials>();materials.Initialize(g,cart);
            var surfaces=new List<NomadSurface>();var settings=wagon.AddComponent<NomadCustomization>();
            GameObject chest=null;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("LoxWagon.NomadGeometry"))
            {
                if(stream==null)throw new InvalidOperationException("Embedded Nomad geometry is missing");
                using(var reader=new BinaryReader(stream))
                {
                    Layout=NomadResource.ReadLayout(reader,NomadCargoProgression.Slots);
                    for(int i=0;i<stages.Length;i++)
                    {
                        Transform parent=g.Root;
                        if(i==10)parent=stages[5];else if(i==11)parent=stages[4];
                        else if(i>=3)
                        {
                            Vector3 anchor=Vector3.zero;
                            foreach(var d in Layout.donors)if(d.stage==i){anchor=V(d.center);break;}
                            if(i==3)anchor=new Vector3(1.60f,3.0f,-.59f);
                            anchor.y=Mathf.Max(anchor.y+.28f,2.98f);
                            bool barrel=i==4||i==6;
                            parent=NomadMotion.Assembly(g.Root,"CargoMotion"+i,anchor,
                                i==3?14f:barrel?7f:6.2f,i==3?16.5f:barrel?27f:30f,
                                i==3?3.4f:barrel?5.9f:6.7f,i==3?.024f:.016f,-1f,1.82f);
                        }
                        var stage=ExpeditionGeometry.New(parent,"NomadCargo_"+i);stage.SetActive(false);
                        stages[i]=stage.transform;cargo.Stages[i]=stage;
                    }
                    var cover=ExpeditionGeometry.New(g.Root,"SwitchableRoofAndFrontHide");settings.Cover=cover;
                    var roll=NomadMotion.Assembly(g.Root,"DanglingRearHideRoll",V(Layout.rollPivot),18f,13f,2.6f,.012f,5f);
                    var banner=ExpeditionGeometry.New(g.Root,"StarboardBannerExtension");
                    var assemblies=new Dictionary<string,Transform>{{"cover",cover.transform},{"roll",roll},{"banner",banner.transform}};
                    assemblies["pot"]=NomadMotion.Assembly(g.Root,"PotMotion",new Vector3(-1.28f,4.482f,-.68f),14f,17f,3.4f,0f,5f,1.4f);
                    foreach(var fixture in Layout.donors)if(fixture.kind=="sparewheel"){
                        var anchor=V(fixture.center)+Vector3.up*.28f;
                        assemblies["sparewheel"]=NomadMotion.Assembly(g.Root,"SpareWheelMotion",anchor,5.6f,32f,7.2f,.015f,-1f,1.67f);
                    }
                    NomadSpiceRack.Build(g.Root,Layout.herbs,cargo);
                    var natives=new bool[Layout.donors.Length];
                    for(int i=0;i<Layout.donors.Length;i++)
                    {
                        var d=Layout.donors[i];GameObject source;
                        if(d.kind=="cartography"){
                            string mapReason;var table=NomadCartography.Build(g.Root,d,out mapReason);natives[i]=table!=null;
                            if(table==null)HaldorWagonPlugin.Log.LogWarning("Nomad cartography unavailable: "+mapReason);
                            continue;
                        }
                        if(d.kind=="crate")source=g.Crate;else if(d.kind=="barrel")source=g.Barrel;
                        else if(d.kind=="chest")source=ExpeditionGeometry.Find("piece_chest_wood");
                        else if(d.kind=="sparewheel"){
                            var wheels=wagon.GetComponent<VisualWheelRotation>();source=wheels!=null&&wheels.Wheels!=null&&wheels.Wheels.Length>0?wheels.Wheels[0].gameObject:null;
                        }
                        else source=ExpeditionGeometry.ItemVisual(ExpeditionGeometry.Find(d.kind=="shield"?"ShieldWood":d.kind.Substring(5)));
                        var parent=d.stage<0?g.Root:stages[d.stage];if(d.assembly.Length>0)parent=assemblies[d.assembly];string reason;
                        bool solid=d.kind=="chest"||(d.kind=="crate"||d.kind=="barrel")&&d.stage<3;
                        Quaternion? orientation=null;
                        if(d.kind=="sparewheel"&&source!=null)orientation=Quaternion.Inverse(wagon.transform.rotation)*source.transform.rotation;
                        if(d.kind=="item:Tankard")try{orientation=NomadPropOrientation.Tankard(source);}catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Nomad tankard orientation: "+e.Message);}
                        var prop=ExpeditionDonors.TryCopy(parent,d.id,source,V(d.center),V(d.size),V(d.angles),solid,out reason,d.kind=="sparewheel"||d.kind=="shield"||d.kind.StartsWith("item:"),d.kind=="item:Tankard"?-1:d.kind.StartsWith("item:")?2:-1,d.kind=="sparewheel"?0:d.kind=="shield"?2:-1,d.kind=="chest",false,orientation,d.kind=="shield");
                        natives[i]=prop!=null;
                        if(prop!=null)
                        {
                            if(d.kind=="shield"){
                                // Tip the already side-facing shield in wagon space.
                                // Euler Z before Y instead twists its face in place.
                                prop.transform.localRotation=Quaternion.AngleAxis(d.angles[2],Vector3.forward)*Quaternion.Euler(d.angles[0],d.angles[1],0)*Quaternion.Euler(0,180,0);
                                ExpeditionGeometry.Unpainted(prop);
                            }
                            if(d.kind=="item:Tankard"||d.id.StartsWith("Workbench ")){
                                var bounds=ExpeditionLantern.VisualBounds(prop);
                                var position=prop.transform.localPosition;position.y=(d.id.StartsWith("Workbench ")?3.31f:d.center[1]-d.size[1]*.5f)-bounds.min.y;prop.transform.localPosition=position;
                            }
                            NomadMaterials.RigidProp(prop);if(d.kind=="chest")chest=prop;
                        }
                        else HaldorWagonPlugin.Log.LogWarning("Nomad retained fitted fallback for "+d.id+": "+reason);
                    }
                    // Decorative food uses visual meshes only. Stage 2 is fixed inside the cabin.
                    try {
                        string reason;
                        var food=ExpeditionGeometry.ItemVisual(ExpeditionGeometry.Find("Bread"));
                        var loaf=ExpeditionDonors.TryCopy(stages[2],"Travel bread",food,
                            new Vector3(-.87f,3.17f,-1.1f),new Vector3(.34f,.15f,.24f),new Vector3(0,18,0),false,out reason,true,0);
                        if(loaf!=null){
                            var pos=loaf.transform.localPosition;
                            pos.y=3.10f-ExpeditionLantern.VisualBounds(loaf).min.y;
                            loaf.transform.localPosition=pos;
                            NomadMaterials.RigidProp(loaf);
                        }
                    } catch(Exception e){ HaldorWagonPlugin.Log.LogDebug("Bread visual: "+e.Message); }
                    int count=reader.ReadInt32();
                    for(int p=0;p<count;p++)
                    {
                        string name=reader.ReadString(),material=reader.ReadString(),assembly=reader.ReadString();int stage=reader.ReadInt32(),donor=reader.ReadInt32();
                        int nv=reader.ReadInt32(),nt=reader.ReadInt32();
                        if(nv<0||nv>1000000||nt<0||nt>3000000||stage< -1||stage>=stages.Length||donor< -1||donor>=natives.Length)throw new InvalidDataException("Invalid Nomad mesh header");
                        var vv=new List<Vector3>(nv);var nn=new List<Vector3>(nv);var uv=new List<Vector2>(nv);var tt=new List<int>(nt);
                        for(int i=0;i<nv;i++){vv.Add(ReadVector(reader));nn.Add(ReadVector(reader));uv.Add(new Vector2(reader.ReadSingle(),reader.ReadSingle()));}
                        for(int i=0;i<nt;i++){int index=reader.ReadInt32();if(index<0||index>=nv)throw new InvalidDataException("Invalid Nomad mesh index");tt.Add(index);}
                        if(donor>=0&&natives[donor])continue;
                        var parent=stage<0?g.Root:stages[stage];
                        if(assembly=="wheelReturn")parent=assemblies["sparewheel"];
                        else if(assembly=="wheelHitch")parent=g.Root;
                        else if(assembly.StartsWith("sling"))parent=g.Root;
                        else if(assembly.Length>0&&assembly!="cargoReturn"&&assembly!="cargoHitch"&&!assemblies.TryGetValue(assembly,out parent))throw new InvalidDataException("Unknown Nomad assembly: "+assembly);
                        var mesh=ExpeditionGeometry.Mesh(name,vv,uv,tt,nn);materials.MapMesh(material,mesh);
                        var go=ExpeditionGeometry.Render(parent,name,mesh,materials.Get(material));
                        if(assembly=="cargoReturn"||assembly=="cargoHitch"||assembly=="wheelReturn"){
                            var tie=go.AddComponent<NomadCargoTie>();tie.FixedFrame=g.Root;tie.FixedHitch=assembly=="cargoHitch";
                        }
                        surfaces.Add(new NomadSurface{Renderer=go.GetComponent<MeshRenderer>(),Kind=material});
                        if(assembly.StartsWith("sling")){
                            int index=int.Parse(assembly.Substring(5));
                            var suspension=go.AddComponent<NomadSuspension>();suspension.Moving=roll;
                            suspension.Anchor=V(index<2?Layout.rollSupports[index]:Layout.rollBeamAttachment);
                            suspension.RollCenter=V(Layout.rollCenter);suspension.WrapRadius=Layout.rollSize[1]*.5f*.885f;
                        }
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("Unexpected Nomad geometry tail");
                    for(int i=0;i<Layout.donors.Length;i++)if(!natives[i])
                    {
                        var d=Layout.donors[i];if(d.stage>=3||d.kind.StartsWith("item:")||d.kind=="sparewheel"||d.kind=="cartography")continue;
                        var parent=d.stage<0?g.Root:stages[d.stage];var hit=ExpeditionGeometry.New(parent,d.id+"FallbackContact");
                        hit.transform.localPosition=V(d.center);hit.transform.localRotation=Quaternion.Euler(V(d.angles));hit.AddComponent<BoxCollider>().size=V(d.size);
                    }
                    settings.BuildBanners(wagon,g,banner.transform,V(Layout.bannerAnchor),V(Layout.bannerTop),V(Layout.bannerSize));
                    var rollUse=ExpeditionUse.Make(wagon,"RearRollCoverToggle",V(Layout.rollCenter),V(Layout.rollSize)+new Vector3(.04f,.08f,.08f),ExpeditionUse.Action.Cover);
                    rollUse.transform.SetParent(roll,false);settings.CoverControl=rollUse.transform;
                    rollUse.gameObject.AddComponent<NomadBump>().Motion=roll.GetComponentInParent<NomadMotion>();
                }
            }
            materials.Surfaces=surfaces.ToArray();materials.TryApply();
            foreach(var data in Layout.colliders)
            {
                var hit=ExpeditionGeometry.New(g.Root,data.name);hit.transform.localPosition=V(data.center);hit.transform.localRotation=Quaternion.Euler(V(data.angles));hit.AddComponent<BoxCollider>().size=V(data.size);
            }
            foreach(var data in Layout.hulls){
                var parent=data.name.StartsWith("CoverContact",StringComparison.Ordinal)?settings.Cover.transform:g.Root;
                var hit=ExpeditionGeometry.New(parent,data.name);var mesh=new Mesh{name=data.name};
                mesh.vertices=Array.ConvertAll(data.vertices,V);mesh.triangles=data.triangles;mesh.RecalculateBounds();
                var contact=hit.AddComponent<MeshCollider>();contact.sharedMesh=mesh;contact.convex=true;
            }
            NomadChest.Connect(wagon,inventory,chest,Layout.chest);
            var bed=ExpeditionUse.Make(wagon,"TravelBedAccess",V(Layout.bed.center),V(Layout.bed.size),ExpeditionUse.Action.Bed);
            bed.Anchor=ExpeditionGeometry.New(g.Root,"SleepAnchor").transform;bed.Anchor.localPosition=V(Layout.bed.anchor);bed.Anchor.localRotation=Quaternion.Euler(V(Layout.bed.angles));
            var entry=ExpeditionUse.Make(wagon,"RearBoarding",new Vector3(0,1.79f,4.31f),new Vector3(1.84f,1.10f,.63f),ExpeditionUse.Action.Board);
            entry.Anchor=ExpeditionGeometry.New(g.Root,"BoardingAnchor").transform;entry.Anchor.localPosition=V(Layout.boarding);entry.Anchor.localRotation=Quaternion.Euler(0,180,0);
            NomadWorkbench.Build(wagon,g,Layout.workbench);
            foreach(var light in Layout.lights)ExpeditionLantern.Build(wagon,g,light);
            wagon.AddComponent<NomadWeather>();
            HaldorWagonPlugin.Log.LogDebug("Nomad cabin and interactions initialized.");
        }
        private static Vector3 ReadVector(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    }
}

