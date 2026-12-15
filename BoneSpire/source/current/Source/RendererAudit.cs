using HarmonyLib;
using UnityEngine;
using System.Collections.Generic;

namespace GreyPoint.BoneSpire;

// WearNTear snapshots child renderers in Awake, before lights are attached.
// LOD updates replace shared meshes, retaining the same renderer instances.
internal static class RendererAudit
{
    private static readonly System.Reflection.FieldInfo Cache=AccessTools.Field(typeof(WearNTear),"m_renderers");
    private static bool pending;
    private static float next;
    internal static void Inspect(SpireBehaviour spire)
    {
        var wear=spire.GetComponent<WearNTear>();
        if (wear==null || !(Cache?.GetValue(wear) is List<Renderer> list)) return;
        int count=list.RemoveAll(r=>r==null);
        if(count>0) BoneSpirePlugin.Log.LogWarning($"Removed {count} missing renderer references from {spire.name}.");
    }
    // Observe only this failure signature. Do not patch the wear loop,
    // swallow errors, or change another prefab's renderer list.
    internal static void Observe(string message,string trace,LogType type)
    {
        if ((type==LogType.Exception || type==LogType.Error) && trace!=null &&
            trace.Contains("WearNTear.UpdateBiome") && trace.Contains("Renderer.get_bounds")) pending=true;
    }
    internal static void Report()
    {
        if(!pending) return;
        pending=false;
        if(Time.unscaledTime<next || Cache==null) return;
        next=Time.unscaledTime+30f;
        try
        {
            var names=new HashSet<string>();
            foreach(var wear in WearNTear.GetAllInstances())
            {
                if(wear==null || !(Cache.GetValue(wear) is List<Renderer> list)) continue;
                foreach(var r in list)
                    if(r==null && (wear.m_nonSolidRenderers==null || !wear.m_nonSolidRenderers.Contains(r)))
                    { names.Add(wear.gameObject.name); break; }
                if(names.Count>=12) break;
            }
            BoneSpirePlugin.Log.LogWarning("WearNTear renderer audit. Pieces with missing renderers: "+
                (names.Count==0 ? "none found after the exception." : string.Join(", ",names)));
        }
        catch(System.Exception e) { BoneSpirePlugin.Log.LogDebug(e.Message); }
    }
}
