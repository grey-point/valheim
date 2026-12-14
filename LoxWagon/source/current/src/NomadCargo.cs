using System;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class NomadCargoProgression
    {
        internal static readonly int[] Slots={1,3,5,7,9,11,13,15,17,19,22,24};
        internal static bool Visible(int stage,int occupied){return stage>=0&&stage<Slots.Length&&Math.Max(0,occupied)>=Slots[stage];}
    }
    internal static class NomadStorage
    {
        internal static void Prepare(Vagon cart,Container inventory)
        {
            if(cart==null||inventory==null)throw new InvalidOperationException("Nomad requires the original Cart inventory");
            // Load visuals can contain functional Cart children. Retain that
            // hierarchy and hide only the old meshes; never destroy a load root.
            foreach(var load in cart.m_loadVis)
                if(load.m_gameobject!=null)
                    foreach(var renderer in load.m_gameobject.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            cart.m_loadVis=new System.Collections.Generic.List<Vagon.LoadData>();
            cart.m_container=inventory;
        }
        internal static Container Resolve(Component origin)
        {
            if(origin==null)return null;
            var cart=origin.GetComponent<Vagon>()??origin.GetComponentInParent<Vagon>(true);
            if(cart==null)return origin.GetComponentInParent<Container>(true);
            return cart.m_container!=null?cart.m_container:cart.GetComponentInChildren<Container>(true);
        }
    }
    public sealed class NomadCargoVisuals : MonoBehaviour
    {
        public GameObject[] Stages;
        public GameObject[] Herbs;public int[] HerbStages;
        private Container container;
        private ZNetView net;
        private int last=-1;
        private float nextCheck;
        private void Awake(){ResolveStorage();net=GetComponent<ZNetView>();}
        private void ResolveStorage()
        {
            // Use the same hold as mass and the inventory UI, including when
            // a prefab keeps its Container on a separate child object.
            container=NomadStorage.Resolve(this);
        }
        private void OnEnable(){last=-1;nextCheck=0;}
        private void Update()
        {
            if(Time.time<nextCheck)return;nextCheck=Time.time+.25f;
            Refresh();
        }
        internal void Refresh()
        {
            if(net==null)net=GetComponent<ZNetView>();
            if(net==null||!net.IsValid()||Stages==null)return;
            if(container==null)ResolveStorage();
            if(container==null)return;
            var inventory=container.GetInventory();if(inventory==null)return;
            // Visibility follows occupied slots rather than item weight or stack size.
            int occupied=inventory.GetAllItems().Count;if(occupied==last)return;last=occupied;
            for(int i=0;i<Stages.Length;i++)if(Stages[i]!=null)Stages[i].SetActive(NomadCargoProgression.Visible(i,occupied));
            if(Herbs!=null&&HerbStages!=null)for(int i=0;i<Herbs.Length;i++)if(Herbs[i]!=null)Herbs[i].SetActive(NomadCargoProgression.Visible(HerbStages[i],occupied));
            HaldorWagonPlugin.Log.LogDebug("Nomad cargo visibility: "+occupied+" occupied slots, storage="+container.name);
        }
    }
}
