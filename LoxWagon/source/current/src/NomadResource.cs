using System;
using System.IO;

namespace HaldorWagonMod
{
    // Runtime-only data. Read explicitly rather than relying on Unity to
    // deserialize mod-defined managed classes during prefab registration.
    internal static class NomadResource
    {
        internal static NomadLayout ReadLayout(BinaryReader input,int[] cargoSlots)
        {
            if(input.ReadInt32()!=0x4E4F4D41)throw new InvalidDataException("Nomad resource signature is invalid");
            int version=input.ReadInt32();
            if(version!=4)throw new InvalidDataException("Unsupported Nomad resource version: "+version);
            int length=Count(input,"layout bytes",1,1048576);
            var bytes=input.ReadBytes(length);
            if(bytes.Length!=length)throw new InvalidDataException("Nomad layout is truncated");
            using(var stream=new MemoryStream(bytes,false))using(var r=new BinaryReader(stream))
            {
                try
                {
                    var result=new NomadLayout();
                    result.bed=new NomadBed{center=Vector(r,"bed.center"),size=Size(r,"bed.size"),anchor=Vector(r,"bed.anchor"),angles=Vector(r,"bed.angles")};
                    result.workbench=new NomadWorkbenchData{center=Vector(r,"workbench.center"),size=Size(r,"workbench.size"),roof=Vector(r,"workbench.roof"),connection=Vector(r,"workbench.connection"),usePoint=Vector(r,"workbench.usePoint")};
                    result.stages=new NomadStage[Count(r,"cargo stages",1,64)];
                    if(cargoSlots==null||result.stages.Length!=cargoSlots.Length)
                        throw new InvalidDataException("Nomad cargo stage count does not match the runtime progression: "+result.stages.Length);
                    for(int i=0;i<result.stages.Length;i++)
                    {
                        var stage=new NomadStage{id=Name(r,"cargo stage ID"),label=Name(r,"cargo stage label"),support=r.ReadString(),slots=r.ReadInt32()};
                        if(stage.slots!=cargoSlots[i])throw new InvalidDataException("Nomad cargo threshold mismatch at stage "+stage.id);
                        result.stages[i]=stage;
                    }
                    result.donors=new NomadDonor[Count(r,"native props",1,256)];
                    for(int i=0;i<result.donors.Length;i++)
                    {
                        var donor=new NomadDonor{id=Name(r,"native prop ID"),kind=Name(r,"native prop kind"),assembly=r.ReadString(),stage=r.ReadInt32(),center=Vector(r,"prop.center"),size=Size(r,"prop.size"),angles=Vector(r,"prop.angles")};
                        if(donor.stage< -1||donor.stage>=result.stages.Length)throw new InvalidDataException("Invalid cargo stage for Nomad prop "+donor.id);
                        if(donor.kind!="crate"&&donor.kind!="barrel"&&donor.kind!="shield"&&donor.kind!="chest"&&donor.kind!="sparewheel"&&donor.kind!="cartography"&&!donor.kind.StartsWith("item:",StringComparison.Ordinal))throw new InvalidDataException("Unknown Nomad prop kind: "+donor.kind);
                        result.donors[i]=donor;
                    }
                    result.lights=new NomadLight[Count(r,"lanterns",2,2)];
                    for(int i=0;i<result.lights.Length;i++)
                        result.lights[i]=new NomadLight{id=Name(r,"lantern ID"),swing=r.ReadBoolean(),center=Vector(r,"light.center"),anchor=Vector(r,"light.anchor"),size=Size(r,"light.size"),angles=Vector(r,"light.angles")};
                    if(result.lights[0].id!="rear"||!result.lights[0].swing||result.lights[1].id!="interior"||result.lights[1].swing)
                        throw new InvalidDataException("Nomad rear/interior lantern channels do not match the runtime controls");
                    result.coverRopeZ=new float[Count(r,"cover ropes",1,64)];
                    for(int i=0;i<result.coverRopeZ.Length;i++)result.coverRopeZ[i]=Finite(r,"cover rope");
                    result.boarding=Vector(r,"boarding");
                    result.bannerAnchor=Vector(r,"bannerAnchor");result.bannerTop=Vector(r,"bannerTop");result.bannerSize=Size(r,"bannerSize");
                    result.rollAnchor=Vector(r,"rollAnchor");result.rollCenter=Vector(r,"rollCenter");result.rollSize=Size(r,"rollSize");
                    result.rollPivot=Vector(r,"rollPivot");result.rollBeamAttachment=Vector(r,"rollBeamAttachment");
                    result.rollSupports=new[]{Vector(r,"roll support 0"),Vector(r,"roll support 1")};
                    result.herbs=new NomadHerbs[Count(r,"herb bundles",3,3)];
                    for(int i=0;i<result.herbs.Length;i++){
                        var herb=new NomadHerbs{anchor=Vector(r,"herb anchor"),stage=r.ReadInt32()};
                        if(herb.stage<0||herb.stage>=result.stages.Length)throw new InvalidDataException("Invalid herb stage");result.herbs[i]=herb;
                    }
                    result.chest=new NomadChestData{center=Vector(r,"chest.center"),size=Size(r,"chest.size"),angles=Vector(r,"chest.angles")};
                    result.colliders=new NomadCollider[Count(r,"contacts",1,2048)];
                    for(int i=0;i<result.colliders.Length;i++)
                        result.colliders[i]=new NomadCollider{name=Name(r,"contact name"),center=Vector(r,"contact.center"),size=Size(r,"contact.size"),angles=Vector(r,"contact.angles")};
                    result.hulls=new NomadHull[Count(r,"fitted hulls",1,64)];
                    for(int i=0;i<result.hulls.Length;i++){
                        var hull=new NomadHull{name=Name(r,"hull name"),vertices=new float[Count(r,"hull vertices",4,256)][]};
                        for(int j=0;j<hull.vertices.Length;j++)hull.vertices[j]=Vector(r,"hull vertex");
                        hull.triangles=new int[Count(r,"hull indices",12,765)];
                        if(hull.triangles.Length%3!=0)throw new InvalidDataException("Incomplete hull triangle");
                        for(int j=0;j<hull.triangles.Length;j++){
                            int n=r.ReadInt32();if(n<0||n>=hull.vertices.Length)throw new InvalidDataException("Invalid hull index");hull.triangles[j]=n;
                        }result.hulls[i]=hull;
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("Unexpected bytes at the end of the Nomad layout");
                    return result;
                }
                catch(EndOfStreamException e){throw new InvalidDataException("Nomad layout ended before all fields were read",e);}
            }
        }
        private static int Count(BinaryReader r,string field,int minimum,int maximum)
        {
            int value=r.ReadInt32();
            if(value<minimum||value>maximum)throw new InvalidDataException("Invalid Nomad "+field+": "+value);
            return value;
        }
        private static string Name(BinaryReader r,string field)
        {
            string value=r.ReadString();
            if(string.IsNullOrEmpty(value))throw new InvalidDataException("Empty Nomad "+field);
            return value;
        }
        private static float Finite(BinaryReader r,string field)
        {
            float value=r.ReadSingle();
            if(float.IsNaN(value)||float.IsInfinity(value))throw new InvalidDataException("Nonfinite Nomad "+field);
            return value;
        }
        private static float[] Vector(BinaryReader r,string field)
        {return new[]{Finite(r,field),Finite(r,field),Finite(r,field)};}
        private static float[] Size(BinaryReader r,string field)
        {
            var value=Vector(r,field);
            if(value[0]<=0||value[1]<=0||value[2]<=0)throw new InvalidDataException("Nonpositive Nomad "+field);
            return value;
        }
    }
    internal sealed class NomadLayout
    {
        public NomadBed bed;public NomadWorkbenchData workbench;public NomadDonor[] donors;
        public NomadLight[] lights;public NomadStage[] stages;public float[] coverRopeZ,boarding;
        public NomadCollider[] colliders;public NomadChestData chest;public float[] bannerAnchor,bannerTop,bannerSize,rollAnchor,rollCenter,rollSize,rollPivot,rollBeamAttachment;public float[][] rollSupports;public NomadHerbs[] herbs;public NomadHull[] hulls;
    }
    internal sealed class NomadChestData {public float[] center,size,angles;}
    internal sealed class NomadBed {public float[] center,size,anchor,angles;}
    internal sealed class NomadWorkbenchData {public float[] center,size,roof,connection,usePoint;}
    internal sealed class NomadDonor {public string id,kind,assembly;public int stage;public float[] center,size,angles;}
    internal sealed class NomadLight {public string id;public float[] center,anchor,size,angles;public bool swing;}
    internal sealed class NomadStage {public string id,label,support;public int slots;}
    internal sealed class NomadHerbs {public float[] anchor;public int stage;}
    internal sealed class NomadHull {public string name;public float[][] vertices;public int[] triangles;}
    internal sealed class NomadCollider {public string name;public float[] center,size,angles;}
}
