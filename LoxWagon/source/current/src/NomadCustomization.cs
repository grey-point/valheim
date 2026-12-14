using System;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class NomadCustomization : MonoBehaviour
    {
        public GameObject Cover,Extension;
        public GameObject[] Banners;
        public string[] BannerIds,BannerNames;
        public Transform BannerControl,CoverControl;
        private ZNetView net;
        private float nextChange;
        private const string Rpc="lw_nomad_customize";
        private static readonly int CoverKey="lw_nomad_cover".GetStableHashCode(),BannerKey="lw_nomad_banner".GetStableHashCode();
        private bool? lastCover;private string lastBanner;
        public bool CoverOn {get{return net==null||!net.IsValid()||net.GetZDO().GetBool(CoverKey,true);}}
        public string BannerId {get{return net!=null&&net.IsValid()?net.GetZDO().GetString(BannerKey,""):"";}}
        public string BannerName {get{int i=BannerIds==null?-1:Array.IndexOf(BannerIds,BannerId);return i>=0?BannerNames[i]:"None";}}
        private void Awake(){net=GetComponent<ZNetView>();if(net!=null&&net.IsValid())net.Register<ZDOID,int>(Rpc,OnChange);Apply();}
        public void Change(Player player,bool banner)
        {if(player!=null&&net!=null&&net.IsValid())net.InvokeRPC(Rpc,player.GetZDOID(),banner?1:0);}
        private void OnChange(long sender,ZDOID id,int kind)
        {
            if(net==null||!net.IsValid()||!net.IsOwner()||Time.time<nextChange||(kind!=0&&kind!=1))return;
            var go=ZNetScene.instance.FindInstance(id);var player=go!=null?go.GetComponent<Player>():null;var peer=go!=null?go.GetComponent<ZNetView>():null;
            var control=kind==1?BannerControl:CoverControl;
            if(player==null||player.IsDead()||peer==null||!peer.IsValid()||peer.GetZDO().GetOwner()!=sender||control==null||Vector3.Distance(player.GetCenterPoint(),control.position)>3.8f)return;
            nextChange=Time.time+.25f;
            if(kind==0)net.GetZDO().Set(CoverKey,!CoverOn);
            else if(BannerIds!=null){int i=Array.IndexOf(BannerIds,BannerId)+1;net.GetZDO().Set(BannerKey,i<BannerIds.Length?BannerIds[i]:"");}
            Apply();
        }
        private void Update(){Apply();}
        private void Apply()
        {
            if(Cover!=null&&lastCover!=CoverOn){lastCover=CoverOn;Cover.SetActive(CoverOn);}
            string id=BannerId;if(lastBanner==id)return;lastBanner=id;
            int selected=BannerIds==null?-1:Array.IndexOf(BannerIds,id);
            if(Extension!=null)Extension.SetActive(selected>=0);
            if(Banners!=null)for(int i=0;i<Banners.Length;i++)if(Banners[i]!=null)Banners[i].SetActive(i==selected);
        }
        internal void BuildBanners(GameObject wagon,ExpeditionGeometry g,Transform extension,Vector3 anchor,Vector3 top,Vector3 size)
        {
            Extension=extension.gameObject;
            var ids=new System.Collections.Generic.List<string>();var names=new System.Collections.Generic.List<string>();var variants=new System.Collections.Generic.List<GameObject>();
            var registry=ZNetScene.instance!=null?ZNetScene.instance.m_prefabs:new System.Collections.Generic.List<GameObject>();
            foreach(var source in registry.Where(x=>x!=null&&x.name.StartsWith("piece_banner",StringComparison.Ordinal)&&x.name.Substring(12).All(char.IsDigit)&&x.name.Length>12).OrderBy(x=>x.name))
            {
                string reason;
                var model=NomadBanner.Build(extension,source,top,size,out reason);
                if(model==null){HaldorWagonPlugin.Log.LogWarning("Nomad banner unavailable: "+source.name+": "+reason);continue;}
                model.SetActive(false);variants.Add(model);ids.Add(source.name);
                var piece=source.GetComponent<Piece>();names.Add(piece!=null?piece.m_name:source.name);
            }
            Banners=variants.ToArray();BannerIds=ids.ToArray();BannerNames=names.ToArray();Extension.SetActive(false);
            if(Banners.Length==0)HaldorWagonPlugin.Log.LogWarning("Nomad: no native banner cloth donors were found; selector remains None.");
            var use=ExpeditionUse.Make(wagon,"BannerSelector",anchor,new Vector3(.34f,.36f,.40f),ExpeditionUse.Action.Banner);BannerControl=use.transform;
        }
    }
}
