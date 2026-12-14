using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    // Hildir supplies only the model. The ordinary MapTable supplies all map
    // merging, compression, access checks, messages and owner-side saving.
    public sealed class NomadCartography : MonoBehaviour
    {
        private static ZoneSystem.ZoneLocation retainedCamp;
        [SerializeField] private bool awaitingHildir;
        [SerializeField] private Vector3 fittedSize;
        private int attempts;
        internal static void ReleaseAssets()
        {if(retainedCamp!=null){retainedCamp.m_prefab.Release();retainedCamp=null;}}

        private static GameObject HildirTable()
        {
            var camp=ExpeditionGeometry.Find("Hildir_camp");
            if(camp==null&&ZoneSystem.instance!=null){
                var location=ZoneSystem.instance.m_locations.FirstOrDefault(l=>l.m_prefabName=="Hildir_camp"||l.m_name=="Hildir_camp");
                if(location!=null){location.m_prefab.Load();retainedCamp=location;camp=location.m_prefab.Asset;}
            }
            if(camp==null)return null;
            var map=camp.GetComponentsInChildren<Vegvisir>(true).FirstOrDefault(v=>v.m_name!=null&&v.m_name.IndexOf("maptable",StringComparison.OrdinalIgnoreCase)>=0);
            if(map!=null)for(var t=map.transform;t!=null&&t!=camp.transform;t=t.parent){
                var renderers=ExpeditionDonors.SelectRenderers(t.gameObject);
                if(renderers.Length==0||renderers.Length>12)continue;
                var bounds=NomadNativeMesh.Bounds(NomadNativeMesh.Read(t.gameObject));
                if(bounds.size.y>.3f&&bounds.size.y<2.5f&&bounds.size.x>.3f&&bounds.size.x<3&&bounds.size.z>.3f&&bounds.size.z<3)return t.gameObject;
            }
            return camp.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.Replace("_","").Replace(" ","").IndexOf("hildirmaptable",StringComparison.OrdinalIgnoreCase)>=0)?.gameObject;
        }

        internal static GameObject Build(Transform parent,NomadDonor data,out string reason)
        {
            GameObject result=null;reason=null;
            try{
                var native=ExpeditionGeometry.Find("piece_cartographytable");
                var donor=native!=null?native.GetComponent<MapTable>():null;
                if(donor==null)throw new InvalidOperationException("native MapTable is unavailable");
                var source=HildirTable();bool hildir=source!=null;
                if(!hildir){source=native;HaldorWagonPlugin.Log.LogWarning("Nomad Hildir table model unavailable; fitted native cartography table retained.");}
                var triangles=NomadNativeMesh.Read(source);var bounds=NomadNativeMesh.Bounds(triangles);
                if(triangles.Count==0||bounds.size.y<.1f||bounds.size.x<.1f||bounds.size.z<.1f)throw new InvalidOperationException("empty map table model");
                var size=ExpeditionStructure.V(data.size);var scale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
                Func<Vector3,Vector3> fit=v=>Vector3.Scale(v-bounds.center,scale);
                result=ExpeditionGeometry.New(parent,data.id);result.transform.localPosition=ExpeditionStructure.V(data.center);result.transform.localRotation=Quaternion.Euler(ExpeditionStructure.V(data.angles));
                var visual=NomadNativeMesh.Render(result.transform,"HildirMapTableNative",triangles,fit);
                NomadMaterials.RigidProp(visual);var marker=result.AddComponent<NomadCartography>();marker.awaitingHildir=!hildir;marker.fittedSize=size;
                var table=result.AddComponent<MapTable>();table.m_name=donor.m_name;table.m_writeEffects=donor.m_writeEffects;
                float top=TableTop(triangles,bounds);
                Vector3 ink;
                if(!hildir&&donor.m_writeSwitch!=null)ink=source.transform.InverseTransformPoint(donor.m_writeSwitch.transform.position);
                else if(!FindInk(triangles,top,out ink)){
                    ink=new Vector3(bounds.center.x-bounds.size.x*.28f,top+.035f,bounds.center.z+bounds.size.z*.29f);
                    HaldorWagonPlugin.Log.LogWarning("Nomad Hildir ink bowl could not be sampled; rear bowl interaction position retained.");
                }
                float surface=fit(new Vector3(0,top,0)).y;
                var read=Hotspot(result.transform,"ReadSharedMap",new Vector3(0,surface+.015f,0),new Vector3(size.x,.065f,size.z),donor.m_readSwitch);
                var write=Hotspot(result.transform,"RecordDiscoveries",fit(ink)+Vector3.up*.015f,new Vector3(.15f,.13f,.15f),donor.m_writeSwitch);
                table.m_readSwitch=read;table.m_writeSwitch=write;
                // A solid top supports objects without filling the space under the table.
                var contact=ExpeditionGeometry.New(result.transform,"TableTopContact").AddComponent<BoxCollider>();contact.center=new Vector3(0,surface-.04f,0);contact.size=new Vector3(size.x,.07f,size.z);
                HaldorWagonPlugin.Log.LogDebug("Nomad cartography: "+source.name+", native switches, bowl="+fit(ink)+", permanent wagon save data.");
                return result;
            }catch(Exception e){if(result!=null)UnityEngine.Object.DestroyImmediate(result);reason=e.GetType().Name+": "+e.Message;return null;}
        }

        private void Start(){if(awaitingHildir)InvokeRepeating(nameof(TryHildir),.5f,3f);}
        private void OnDestroy(){CancelInvoke();}
        private void TryHildir()
        {
            // Location soft references can become available after ZNetScene's
            // prefab registration. Keep a functional table while that happens.
            GameObject visual=null;
            try{
                var source=HildirTable();if(source==null){if(++attempts>=10)CancelInvoke();return;}
                var triangles=NomadNativeMesh.Read(source);var bounds=NomadNativeMesh.Bounds(triangles);
                if(triangles.Count==0||bounds.size.x<.1f||bounds.size.y<.1f||bounds.size.z<.1f)throw new InvalidOperationException("empty Hildir table model");
                var scale=new Vector3(fittedSize.x/bounds.size.x,fittedSize.y/bounds.size.y,fittedSize.z/bounds.size.z);
                Func<Vector3,Vector3> fit=v=>Vector3.Scale(v-bounds.center,scale);
                float top=TableTop(triangles,bounds);Vector3 ink;
                if(!FindInk(triangles,top,out ink))throw new InvalidOperationException("Hildir ink bowl was not located");
                float surface=fit(new Vector3(0,top,0)).y;
                visual=NomadNativeMesh.Render(transform,"HildirMapTableReady",triangles,fit);NomadMaterials.RigidProp(visual);
                var table=GetComponent<MapTable>();table.m_readSwitch.transform.localPosition=new Vector3(0,surface+.015f,0);table.m_writeSwitch.transform.localPosition=fit(ink)+Vector3.up*.015f;
                transform.Find("TableTopContact").GetComponent<BoxCollider>().center=new Vector3(0,surface-.04f,0);
                DestroyImmediate(transform.Find("HildirMapTableNative").gameObject);visual.name="HildirMapTableNative";visual=null;
                awaitingHildir=false;CancelInvoke();var weather=GetComponentInParent<NomadWeather>();if(weather!=null)weather.Refresh();
                HaldorWagonPlugin.Log.LogDebug("Nomad Hildir table native model ready after location load.");
            }catch(Exception e){if(visual!=null)DestroyImmediate(visual);if(++attempts==1||attempts==10)HaldorWagonPlugin.Log.LogWarning("Nomad Hildir table retry: "+e.Message);if(attempts>=10)CancelInvoke();}
        }

        private static Switch Hotspot(Transform parent,string name,Vector3 point,Vector3 size,Switch donor)
        {
            var go=ExpeditionGeometry.New(parent,name);go.transform.localPosition=point;
            var hit=go.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=size;
            var action=go.AddComponent<Switch>();action.m_name=donor!=null?donor.m_name:"$piece_maptable";
            if(donor!=null){action.m_hoverOffset=donor.m_hoverOffset;action.m_hoverText=donor.m_hoverText;action.m_holdRepeatInterval=donor.m_holdRepeatInterval;}
            return action;
        }
        internal static float TableTop(List<NomadTriangle> triangles,Bounds bounds)
        {
            var area=new float[64];var heights=new float[64];
            foreach(var t in triangles){var cross=Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position);var p=(t.A.Position+t.B.Position+t.C.Position)/3;
                if(cross.normalized.y<.85f||p.y<bounds.min.y+bounds.size.y*.6f)continue;
                int i=Mathf.Clamp(Mathf.FloorToInt((p.y-bounds.min.y)/bounds.size.y*63),0,63);float w=cross.magnitude;area[i]+=w;heights[i]+=p.y*w;
            }
            int peak=Array.IndexOf(area,area.Max());return area[peak]>0?heights[peak]/area[peak]:bounds.max.y-bounds.size.y*.08f;
        }
        internal static bool FindInk(List<NomadTriangle> triangles,float top,out Vector3 point)
        {
            var textures=new Dictionary<Texture,NomadTexturePixels>();var red=new List<NomadTriangle>();
            foreach(var t in triangles){
                var p=(t.A.Position+t.B.Position+t.C.Position)/3;var cross=Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position);
                if(p.y<top-.025f||cross.normalized.y<.3f)continue;
                var material=t.Material;var color=material.HasProperty("_Color")?material.GetColor("_Color"):Color.white;
                var texture=material.HasProperty("_MainTex")?material.GetTexture("_MainTex"):null;
                if(texture!=null){NomadTexturePixels pixels;if(!textures.TryGetValue(texture,out pixels)){pixels=new NomadTexturePixels(texture);textures.Add(texture,pixels);}
                    var uv=Vector2.Scale((t.A.UV+t.B.UV+t.C.UV)/3,material.mainTextureScale)+material.mainTextureOffset;color*=pixels.At(uv);}
                if(color.r>.12f&&color.r>color.g*2f&&color.r>color.b*1.7f)red.Add(t);
            }
            var bowl=NomadNativeMesh.Islands(red).OrderByDescending(g=>g.Triangles.Sum(t=>Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position).magnitude)).FirstOrDefault();
            point=bowl!=null?bowl.Bounds.center:Vector3.zero;return bowl!=null;
        }
        internal static bool IsSwitch(GameObject go)
        {return go!=null&&go.GetComponent<Switch>()!=null&&go.GetComponentInParent<NomadCartography>()!=null;}
        internal static ZNetView NetworkView(Component table)
        {return table.GetComponent<NomadCartography>()!=null?table.GetComponentInParent<ZNetView>():table.GetComponent<ZNetView>();}

        [HarmonyPatch(typeof(MapTable),"Start")]
        private static class UseWagonSave
        {
            private static bool Prefix(MapTable __instance)
            {if(__instance.GetComponent<NomadCartography>()==null)return true;var net=NetworkView(__instance);return net!=null&&net.IsValid();}
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                int count=0;var code=instructions.ToList();
                foreach(var instruction in code){var method=instruction.operand as MethodInfo;
                    if(method!=null&&method.Name=="GetComponent"&&method.IsGenericMethod&&method.GetGenericArguments().SequenceEqual(new[]{typeof(ZNetView)})){
                        instruction.opcode=OpCodes.Call;instruction.operand=typeof(NomadCartography).GetMethod(nameof(NetworkView),BindingFlags.Static|BindingFlags.NonPublic);count++;
                    }
                }
                if(count!=1)throw new InvalidOperationException("MapTable.Start network binding changed: "+count+" matches");return code;
            }
        }
    }
}
