using System.Collections.Generic;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class ExpeditionLantern : MonoBehaviour
    {
        public Light Lamp;
        public Light CabinFill;
        public Renderer[] ModelRenderers;
        private const string Rpc="lw_expedition_lantern";
        private static readonly int State="lw_expedition_lantern_on".GetStableHashCode();
        private ZNetView net;
        private float nextToggle;
        private bool? rendered;
        private readonly List<Emission> emissions=new List<Emission>();
        private sealed class Emission {internal Renderer Renderer;internal int Slot;internal string Property;internal Color Color;}
        public bool IsOn {get{return net!=null&&net.IsValid()?net.GetZDO().GetBool(StateKey,true):true;}}
        public string Channel="rear";
        private string RpcName {get{return Channel=="rear"?Rpc:Rpc+"_interior";}}
        private int StateKey {get{return Channel=="rear"?State:"lw_expedition_lantern_interior_on".GetStableHashCode();}}
        internal static void Build(GameObject wagon,ExpeditionGeometry g,NomadLight data)
        {
            var center=ExpeditionStructure.V(data.center);
            var pivot=ExpeditionGeometry.New(g.Root,data.swing?"RearLanternSwingPivot":"InteriorLanternStand");
            pivot.transform.localPosition=data.swing?ExpeditionStructure.V(data.anchor):center;
            var source=ExpeditionGeometry.ItemVisual(ExpeditionGeometry.Find("Lantern","dvergrprops_lantern"));
            var model=g.Fit("NativeDvergrLantern_"+data.id,source,center,ExpeditionStructure.V(data.size),ExpeditionStructure.V(data.angles),false,1);
            MatteBlack(model);NomadMaterials.RigidProp(model);
            // The point source sits inside this housing. Its tiny bars should
            // not project giant black bands across the wagon and ground.
            // Other wagon/world renderers continue to cast normal light shadows.
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var bounds=VisualBounds(model);
            float desired=data.swing?pivot.transform.localPosition.y-.32f:center.y-data.size[1]*.5f;
            center.y+=desired-(center.y+(data.swing?bounds.max.y:bounds.min.y));model.transform.localPosition=center;
            model.transform.SetParent(pivot.transform,false);model.transform.localPosition=center-pivot.transform.localPosition;
            if(data.swing)
            {
                var ropeMaterial=wagon.GetComponent<NomadMaterials>().Get("rope");
                g.Tube("RearLanternSuspensionRope",new[]{new Vector3(0,.015f,0),new Vector3(.004f,-.16f,0),new Vector3(0,-.325f,0)},.016f,false,ropeMaterial,pivot.transform);
                // A close wrap and short tail show the rope secured around the rectangular beam.
                g.Tube("LanternBeamRopeWrap",new[]{new Vector3(-.145f,.12f,0),new Vector3(-.145f,-.015f,0),new Vector3(0,-.025f,0),new Vector3(.145f,-.015f,0),new Vector3(.145f,.23f,0),new Vector3(-.145f,.23f,0),new Vector3(-.145f,.12f,0)},.015f,false,ropeMaterial,g.Root).transform.localPosition=pivot.transform.localPosition;
                pivot.AddComponent<ExpeditionLanternSwing>();
            }
            var lightGo=ExpeditionGeometry.New(pivot.transform,"LanternLight");lightGo.transform.localPosition=center-pivot.transform.localPosition;
            var light=lightGo.AddComponent<Light>();
            Light donorLight=null;
            foreach(var name in new[]{"Lantern","dvergrprops_lantern","piece_dvergr_lantern"})
            {
                var prefab=ExpeditionGeometry.Find(name);if(prefab==null)continue;
                var lights=prefab.GetComponentsInChildren<Light>(true);
                foreach(var candidate in lights)if(candidate.type==LightType.Point){donorLight=candidate;break;}
                if(donorLight!=null)break;
            }
            if(donorLight!=null)
            {
                light.type=donorLight.type;light.color=donorLight.color;light.range=donorLight.range;light.intensity=donorLight.intensity;
                light.useColorTemperature=donorLight.useColorTemperature;light.colorTemperature=donorLight.colorTemperature;
                light.shadows=donorLight.shadows;light.shadowStrength=donorLight.shadowStrength;light.bounceIntensity=donorLight.bounceIntensity;
                light.renderMode=donorLight.renderMode;light.cullingMask=donorLight.cullingMask;
                HaldorWagonPlugin.Log.LogDebug("Nomad "+data.id+" lantern uses vanilla light: range="+light.range+" intensity="+light.intensity);
            }
            else
            {
                light.type=LightType.Point;light.range=10;light.intensity=1;light.color=new Color(1f,.94f,.84f);light.shadows=LightShadows.None;
                HaldorWagonPlugin.Log.LogWarning("Nomad native lantern light template unavailable; default fallback point light used.");
            }
            // Modest warmth only; preserve the native intensity. Extend the rear reach 50%.
            if(light.useColorTemperature)light.colorTemperature=Mathf.Max(1000f,light.colorTemperature-400f);
            else light.color=new Color(light.color.r,light.color.g*.965f,light.color.b*.90f,light.color.a);
            if(data.swing)light.range*=1.5f;
            Light fill=null;
            if(!data.swing){
                float nativeIntensity=light.intensity;
                light.useColorTemperature=false;light.color=new Color(1f,.75f,.47f);light.range=Mathf.Max(6.2f,light.range);light.intensity=nativeIntensity*1.35f;light.renderMode=LightRenderMode.ForcePixel;
                // Restrained local bounce keeps the timber readable without
                // turning the bright lantern itself into an overexposed lamp.
                var bounce=ExpeditionGeometry.New(pivot.transform,"CabinLanternBounce");bounce.transform.localPosition=new Vector3(-center.x,.65f,1.60f);
                fill=bounce.AddComponent<Light>();fill.type=LightType.Point;fill.color=new Color(1f,.69f,.39f);fill.range=4.7f;fill.intensity=nativeIntensity*.32f;fill.shadows=LightShadows.None;fill.cullingMask=light.cullingMask;fill.renderMode=LightRenderMode.ForcePixel;
            }
            var lantern=pivot.AddComponent<ExpeditionLantern>();lantern.Channel=data.id;lantern.Lamp=light;lantern.ModelRenderers=model.GetComponentsInChildren<Renderer>(true);
            lantern.CabinFill=fill;
            var use=ExpeditionUse.Make(wagon,"LanternToggle_"+data.id,center,ExpeditionStructure.V(data.size)+Vector3.one*.08f,ExpeditionUse.Action.Lantern);
            use.transform.SetParent(pivot.transform,false);use.transform.localPosition=center-pivot.transform.localPosition;
            if(data.swing)use.gameObject.AddComponent<NomadBump>().Lantern=pivot.GetComponent<ExpeditionLanternSwing>();
        }
        internal static Bounds VisualBounds(GameObject model)
        {
            var bounds=new Bounds();bool first=true;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if(filter.sharedMesh==null)continue;var b=filter.sharedMesh.bounds;
                foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                {
                    var p=model.transform.InverseTransformPoint(filter.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))));
                    if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }
        private static void MatteBlack(GameObject model)
        {
            // Retain the native lantern textures and emission. Only its metal
            // color and finish change; emission still follows the on/off state.
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    if(materials[i]==null)continue;
                    var m=new Material(materials[i]){name="Nomad_BlackIron_"+materials[i].name};
                    if(m.HasProperty("_Color"))m.SetColor("_Color",new Color(.055f,.055f,.055f,1));
                    if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",new Color(.055f,.055f,.055f,1));
                    foreach(var property in new[]{"_Glossiness","_Smoothness"})if(m.HasProperty(property))m.SetFloat(property,.12f);
                    if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",.15f);
                    materials[i]=m;
                }
                renderer.sharedMaterials=materials;
            }
        }
        private void Awake()
        {
            net=GetComponentInParent<ZNetView>();if(net!=null&&net.IsValid())net.Register<ZDOID>(RpcName,OnToggle);
            if(ModelRenderers!=null)foreach(var renderer in ModelRenderers)
            {
                if(renderer==null)continue;var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var material=materials[i];if(material==null)continue;
                    foreach(var property in new[]{"_EmissionColor","_EmissiveColor"})
                        if(material.HasProperty(property))emissions.Add(new Emission{Renderer=renderer,Slot=i,Property=property,Color=material.GetColor(property)});
                }
            }
            Apply();
        }
        public void Toggle(Player player)
        {if(player!=null&&net!=null&&net.IsValid())net.InvokeRPC(RpcName,player.GetZDOID());}
        private void OnToggle(long sender,ZDOID playerId)
        {
            if(net==null||!net.IsValid()||!net.IsOwner()||Time.time<nextToggle||Lamp==null)return;
            var go=ZNetScene.instance.FindInstance(playerId);var p=go!=null?go.GetComponent<Player>():null;var peer=go!=null?go.GetComponent<ZNetView>():null;
            if(p==null||p.IsDead()||peer==null||!peer.IsValid()||peer.GetZDO().GetOwner()!=sender||Vector3.Distance(p.GetCenterPoint(),Lamp.transform.position)>3.8f)return;
            nextToggle=Time.time+.25f;net.GetZDO().Set(StateKey,!IsOn);Apply();
        }
        private void Update(){Apply();}
        private void Apply()
        {
            bool on=IsOn;if(rendered==on)return;rendered=on;if(Lamp!=null)Lamp.enabled=on;if(CabinFill!=null)CabinFill.enabled=on;
            foreach(var emission in emissions)
            {
                if(emission.Renderer==null)continue;
                var block=new MaterialPropertyBlock();emission.Renderer.GetPropertyBlock(block,emission.Slot);
                block.SetColor(emission.Property,on?emission.Color:Color.black);emission.Renderer.SetPropertyBlock(block,emission.Slot);
            }
        }
    }

    // A gravity/acceleration-driven visual pendulum. Its light and use collider
    // move with it; it introduces no rigidbody or force into the towing chassis.
    public sealed class ExpeditionLanternSwing : MonoBehaviour
    {
        private Rigidbody body;
        private Vector3 lastVelocity,lastPosition,acceleration;
        private Vector2 angle,speed;
        private bool initialized;
        internal void Bump(Vector2 impulse){speed+=Vector2.ClampMagnitude(impulse,55f);}
        private void Awake(){body=GetComponentInParent<Rigidbody>();}
        private void OnEnable(){initialized=false;}
        private void LateUpdate()
        {
            float dt=Time.deltaTime;if(dt<=0||transform.parent==null)return;
            var position=transform.position;
            var velocity=body!=null&&!body.isKinematic?body.GetPointVelocity(position):(initialized?(position-lastPosition)/dt:Vector3.zero);
            if(!initialized||dt>.2f||(position-lastPosition).sqrMagnitude>25f)
            {initialized=true;lastVelocity=velocity;lastPosition=position;acceleration=Vector3.zero;angle=speed=Vector2.zero;transform.localRotation=Quaternion.identity;return;}
            var measured=Vector3.ClampMagnitude((velocity-lastVelocity)/dt,18f);
            acceleration=Vector3.Lerp(acceleration,measured,1-Mathf.Exp(-7f*dt));
            var force=transform.parent.InverseTransformDirection(Physics.gravity-acceleration);
            var target=new Vector2(Mathf.Atan2(-force.z,-force.y),Mathf.Atan2(force.x,-force.y))*Mathf.Rad2Deg;
            target.x=Mathf.Clamp(target.x,-22f,22f);target.y=Mathf.Clamp(target.y,-22f,22f);
            int steps=Mathf.CeilToInt(dt/.016f);float h=dt/steps;
            for(int i=0;i<steps;i++)
            {
                speed+=((target-angle)*16.9f-speed*1.55f)*h;angle+=speed*h;
                if(Mathf.Abs(angle.x)>27f){angle.x=Mathf.Clamp(angle.x,-27f,27f);speed.x=0;}
                if(Mathf.Abs(angle.y)>27f){angle.y=Mathf.Clamp(angle.y,-27f,27f);speed.y=0;}
            }
            transform.localRotation=Quaternion.Euler(angle.x,0,angle.y);lastVelocity=velocity;lastPosition=position;
        }
    }
}
