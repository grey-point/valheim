using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    [Serializable] public sealed class NomadSurface {public MeshRenderer Renderer;public string Kind;}
    public sealed class NomadMaterials : MonoBehaviour
    {
        public NomadSurface[] Surfaces;
        [SerializeField] private Material woodLog,woodPlank,fineWood,workbenchWood,rope,iron,backing,loxFur,loxTips,bedFur,bedBacking,paper,leather,cloth,rolledEnds;
        [SerializeField] private Material[] floorWood;
        [SerializeField] private Material canopySnow;
        [SerializeField] private Material[] books;
        [SerializeField] private bool applied;
        private int attempts;
        private bool logLengthIsU,plankLengthIsU,fineLengthIsU;
        private bool[] floorLengthIsU;
        private float logLength=2f;
        internal void Initialize(ExpeditionGeometry g,GameObject cart)
        {
            woodLog=g.Wood;iron=g.Iron;backing=g.Leather;bedBacking=g.Leather;
            woodLog=NomadWoodTexture.Create(woodLog,out logLengthIsU,out logLength);
            var floor=ExpeditionGeometry.Find("wood_floor_1x1","wood_floor","wood_beam");
            woodPlank=floor!=null?ExpeditionGeometry.Materials(floor).FirstOrDefault():null;
            if(woodPlank==null)woodPlank=woodLog;
            woodLog=RigidMaterial(woodLog);woodPlank=RigidMaterial(woodPlank);
            workbenchWood=NomadWorkbenchTexture.Create(woodPlank,out plankLengthIsU);
            floorWood=NomadTimberTexture.Create(woodPlank,out floorLengthIsU);
            canopySnow=SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null?g.Leather:NomadWeather.CanopyMaterial();
            fineWood=NomadWorkbenchTexture.Create(woodPlank,out fineLengthIsU,"piece_table");
            fineWood=new Material(fineWood){name="Nomad_NativeFineWoodBeams"};
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){
                leather=new Material(g.Leather);paper=leather;cloth=leather;rolledEnds=leather;books=new[]{leather,leather,leather,leather};
            }else{
            // Item textures can have transparent borders and cutout shaders. Crop
            // their opaque middle for closed books and satchels, preserving the grain.
            leather=OpaquePatch(g.Leather,"Nomad_SolidLeather",Vector2.one);leather.color=new Color(.63f,.48f,.34f);
            paper=PlainSurface("Nomad_BookPages",new Color(.70f,.65f,.52f));paper.mainTexture=WearTexture("Nomad_AgedPages",2);
            cloth=PlainSurface("Nomad_LinenUpholstery",new Color(.72f,.70f,.65f));cloth.mainTexture=WearTexture("Nomad_UsedLinen",0);
            rolledEnds=PlainSurface("Nomad_RolledHideEnds",Color.white);rolledEnds.mainTexture=NomadRollEndsTexture.Create();
            var palette=new[]{new Color(.34f,.23f,.21f),new Color(.29f,.33f,.25f),new Color(.25f,.29f,.34f),new Color(.39f,.31f,.22f)};
            books=new Material[palette.Length];
            var grain=WearTexture("Nomad_WornBinding",1);
            for(int i=0;i<books.Length;i++){books[i]=PlainSurface("Nomad_BookCover"+i,palette[i]);books[i].mainTexture=grain;}
            }
            var line=cart.GetComponentsInChildren<LineRenderer>(true).FirstOrDefault(r=>r.sharedMaterial!=null);
            var ropeDonor=line!=null?line.sharedMaterial:Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m=>m!=null&&m.shader!=null&&m.name.IndexOf("rope",StringComparison.OrdinalIgnoreCase)>=0);
            rope=ropeDonor!=null?new Material(ropeDonor){name="Nomad_NativeRope"}:g.Leather;
        }
        internal static Material RigidMaterial(Material source)
        {
            if(source==null)return null;
            var material=new Material(source){name=source.name+"_NomadRigid"};
            // Vanilla structure shaders sample world-space warp. Moving through
            // it makes a rigid wagon appear to flutter; our irregularity is baked.
            foreach(var key in new[]{"_RippleDistance","_ValueNoise"})if(material.HasProperty(key))material.SetFloat(key,0);
            if(material.HasProperty("_TriplanarLocalPos"))material.SetFloat("_TriplanarLocalPos",1);
            return material;
        }
        internal static void RigidProp(GameObject prop)
        {
            if(prop==null)return;
            var copies=new System.Collections.Generic.Dictionary<Material,Material>();
            foreach(var renderer in prop.GetComponentsInChildren<Renderer>(true))
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]!=null&&(mats[i].HasProperty("_RippleDistance")||mats[i].HasProperty("_ValueNoise")))
                {Material copy;if(!copies.TryGetValue(mats[i],out copy)){copy=RigidMaterial(mats[i]);copies.Add(mats[i],copy);}mats[i]=copy;}
                renderer.sharedMaterials=mats;
            }
        }
        private static Material[] swatches;
        internal static Material Swatch(int index,Material fallback)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return fallback;
            if(swatches!=null&&swatches[index]!=null)return swatches[index];
            var set=new Material[8];
            using(var stream=typeof(NomadMaterials).Assembly.GetManifestResourceStream("LoxWagon.Palette"))
            {
                if(stream==null||stream.Length!=8*128*128*3)return fallback;
                using(var reader=new System.IO.BinaryReader(stream))
                {
                    var pixels=new Color32[128*128];
                    for(int i=0;i<set.Length;i++)
                    {
                        for(int j=0;j<pixels.Length;j++)
                            pixels[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                        var texture=new Texture2D(128,128,TextureFormat.RGBA32,true){
                            name="WagonSwatch"+i,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Point};
                        texture.SetPixels32(pixels);
                        texture.Apply(true,true);
                        set[i]=PlainSurface(texture.name,Color.white);
                        set[i].mainTexture=texture;
                    }
                }
            }
            swatches=set;
            return set[index];
        }
        internal Material Get(string kind)
        {
            if(kind.StartsWith("pool",StringComparison.Ordinal))return Swatch(kind[4]-'0',woodPlank);
            if(kind.StartsWith("floorWood",StringComparison.Ordinal))return floorWood[TimberIndex(kind)];
            switch(kind)
            {
                case "cloth":return cloth;case "workbenchWood":return workbenchWood;case "leather":return leather;case "paper":return paper;case "woodLog":return woodLog;case "woodPlank":return woodPlank;case "rope":return rope;case "iron":return iron;
                case "book0":return books[0];case "book1":return books[1];case "book2":return books[2];case "book3":return books[3];
                case "rolledEnds":return rolledEnds;case "canopySnow":return canopySnow;
                case "fineWood":return fineWood;
                case "loxFur":case "frontLoxFur":case "rollLoxFur":return loxFur??backing;case "loxTips":case "frontLoxTips":case "rollLoxTips":return loxTips??loxFur??backing;
                case "bedFur":return bedFur??bedBacking;case "bedBacking":return bedBacking;
                default:return backing;
            }
        }
        internal void MapMesh(string kind,Mesh mesh)
        {
            if(kind=="woodLog")NomadWoodTexture.Map(mesh,logLengthIsU,logLength);
            if(kind=="fineWood")NomadWoodTexture.Map(mesh,fineLengthIsU,2f);
            if(kind=="workbenchWood"&&plankLengthIsU){var uv=mesh.uv;for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(uv[i].y,uv[i].x);mesh.uv=uv;mesh.RecalculateTangents();}
            if(kind.StartsWith("floorWood",StringComparison.Ordinal)&&!floorLengthIsU[TimberIndex(kind)]){var uv=mesh.uv;for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(uv[i].y,uv[i].x);mesh.uv=uv;mesh.RecalculateTangents();}
        }
        private static int TimberIndex(string kind){int index;return kind.Length>9&&int.TryParse(kind.Substring(9),out index)?Mathf.Clamp(index,0,5):0;}
        private void Start(){if(!applied)InvokeRepeating(nameof(TryApply),.5f,4f);}
        private void OnDestroy(){CancelInvoke();}
        internal void TryApply()
        {
            if(applied||Surfaces==null)return;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){CancelInvoke();return;}
            try
            {
                var all=Resources.FindObjectsOfTypeAll<Material>();
                var donor=all.FirstOrDefault(m=>m!=null&&m.shader!=null&&m.shader.name=="Custom/Rug"&&(m.name=="rug_fur"||m.name.StartsWith("rug_fur (")));
                if(donor==null||!donor.HasProperty("_MainTex")||donor.GetTexture("_MainTex")==null)
                {if(++attempts==1)HaldorWagonPlugin.Log.LogWarning("Nomad: waiting for native lox-rug materials; opaque hide backing retained.");if(attempts>=15)CancelInvoke();return;}
                loxFur=new Material(donor){name="Nomad_CargoStyleLoxFur"};
                var tip=all.FirstOrDefault(m=>m!=null&&m.shader!=null&&(m.name=="rug_fur_l2"||m.name.StartsWith("rug_fur_l2 (")));
                loxTips=tip!=null?new Material(tip){name="Nomad_CargoStyleLoxTips"}:null;
                backing=OpaquePatch(donor,"Nomad_LoxHideBacking",new Vector2(1.5f,1.05f));
                // Wolf-rug fur gives the compact carved bed the heavy fur-covered
                // appearance of the dragon bed. Lox fur is a native fallback.
                var wolf=ExpeditionGeometry.Find("rug_wolf");
                var bedDonor=wolf!=null?ExpeditionGeometry.Materials(wolf).FirstOrDefault(m=>m.shader.name=="Custom/Rug"):null;
                if(bedDonor==null)bedDonor=all.FirstOrDefault(m=>m!=null&&m.shader!=null&&m.shader.name=="Custom/Rug"&&m.name.IndexOf("wolf",StringComparison.OrdinalIgnoreCase)>=0);
                if(bedDonor==null)bedDonor=donor;
                bedFur=new Material(bedDonor){name="Nomad_NativeBedFur"};bedBacking=OpaquePatch(bedDonor,"Nomad_BedFurBacking",Vector2.one);
                var border=new NomadTexturePixels(donor.GetTexture("_MainTex"));
                float cutoff=donor.HasProperty("_Cutoff")?Mathf.Max(.2f,donor.GetFloat("_Cutoff")):.5f;
                foreach(var surface in Surfaces)
                {
                    if(surface==null||surface.Renderer==null)continue;
                    if(surface.Kind.EndsWith("Tips",StringComparison.Ordinal)&&loxTips==null){surface.Renderer.enabled=false;continue;}
                    if(surface.Kind.StartsWith("frontLox",StringComparison.Ordinal)||surface.Kind.StartsWith("rollLox",StringComparison.Ordinal)){var filter=surface.Renderer.GetComponent<MeshFilter>();var mapped=Instantiate(filter.sharedMesh);border.MapHide(mapped,surface.Kind.StartsWith("rollLox",StringComparison.Ordinal),cutoff);filter.sharedMesh=mapped;}
                    surface.Renderer.sharedMaterial=Get(surface.Kind);surface.Renderer.enabled=surface.Kind!="canopySnow";
                }
                applied=true;CancelInvoke();
                var weather=GetComponent<NomadWeather>();if(weather!=null)weather.Refresh();
                HaldorWagonPlugin.Log.LogDebug("Nomad native materials ready: Core Wood, floor wood, rope, overlapping lox rug layers, bed fur="+bedDonor.name);
            }
            catch(Exception e)
            {
                if(++attempts==1||attempts==15)HaldorWagonPlugin.Log.LogWarning("Nomad fur kept its opaque fallback: "+e.Message);
                if(attempts>=15)CancelInvoke();
            }
        }
        private static Material PlainSurface(string name,Color color)
        {
            var shader=Shader.Find("Legacy Shaders/Diffuse")??Shader.Find("Standard");
            if(shader==null)throw new InvalidOperationException("Opaque surface shader not available");
            var result=new Material(shader){name=name,color=color};
            if(result.HasProperty("_Glossiness"))result.SetFloat("_Glossiness",0);return result;
        }
        private static Texture2D WearTexture(string name,int kind)
        {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGB24,true,false){name=name,wrapMode=TextureWrapMode.Mirror,filterMode=FilterMode.Bilinear,anisoLevel=2};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(x+.5f)/size,v=(y+.5f)/size;
                float grain=Mathf.PerlinNoise(x*.27f+7,y*.27f+17),mottle=Mathf.PerlinNoise(x*.047f+2,y*.055f+5);
                float edge=Mathf.Min(u,1-u,v,1-v),shade;
                if(kind==0){float fold=Mathf.Pow(Mathf.Abs(Mathf.Sin(u*19+Mathf.Sin(v*8)*.5f)),14);shade=.74f+.17f*mottle+.055f*grain-.11f*fold-.12f*Mathf.Pow(Mathf.Abs(v-.5f)*2,5);}
                else if(kind==1)shade=.78f+.16f*mottle+.11f*grain+.22f*Mathf.Clamp01(1-edge/.09f);
                else shade=.72f+.15f*mottle+.08f*Mathf.Sin(y*2.1f)-.07f*Mathf.Clamp01(1-edge/.08f);
                pixels[y*size+x]=new Color(shade,shade*(.975f+.02f*mottle),shade*(.94f+.035f*mottle));
            }
            texture.SetPixels(pixels);texture.Apply(true,true);return texture;
        }
        private static Material OpaquePatch(Material source,string name,Vector2 tiling)
        {
            var shader=Shader.Find("Legacy Shaders/Diffuse")??Shader.Find("Standard");
            if(shader==null)throw new InvalidOperationException("Opaque hide shader not available");
            var textureSource=source.HasProperty("_MainTex")?source.GetTexture("_MainTex"):null;
            if(textureSource==null)return PlainSurface(name,new Color(.55f,.49f,.39f));
            var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D texture=null;
            try
            {
                Graphics.Blit(textureSource,rt,new Vector2(.5f,.5f),new Vector2(.25f,.25f));RenderTexture.active=rt;
                texture=new Texture2D(512,512,TextureFormat.RGB24,true,false){name=name+"_NativeTexture",wrapMode=TextureWrapMode.Mirror,filterMode=FilterMode.Trilinear,anisoLevel=4};
                texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply(true,true);
                var material=new Material(shader){name=name,mainTexture=texture,color=Color.white,mainTextureScale=tiling};
                if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",0);return material;
            }
            catch{if(texture!=null)Destroy(texture);throw;}
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
    }
}

