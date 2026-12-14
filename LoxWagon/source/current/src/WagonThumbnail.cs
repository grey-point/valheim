using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    internal static class WagonThumbnail
    {
        private static Sprite cached;
        private static Sprite expeditionCached;
        // A light alpha-aware filter softens fine spokes without dark edge halos.
        // Work only on the icon texture, never the wagon's materials.
        private static void Soften(Texture2D texture)
        {
            int w=texture.width,h=texture.height;
            var input=texture.GetPixels();var output=new Color[input.Length];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                Color sum=Color.clear;float alpha=0f,total=0f;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    int xx=Mathf.Clamp(x+dx,0,w-1),yy=Mathf.Clamp(y+dy,0,h-1);
                    float weight=(dx==0?2f:1f)*(dy==0?2f:1f);
                    var c=input[yy*w+xx];sum.r+=c.r*c.a*weight;sum.g+=c.g*c.a*weight;sum.b+=c.b*c.a*weight;
                    alpha+=c.a*weight;total+=weight;
                }
                var original=input[y*w+x];float a=Mathf.Lerp(original.a,alpha/total,0.3f);
                float mixAlpha=original.a*0.7f+alpha/total*0.3f;
                Color result=Color.clear;
                if(mixAlpha>0.00001f)
                {
                    result.r=(original.r*original.a*0.7f+sum.r/total*0.3f)/mixAlpha*0.90f;
                    result.g=(original.g*original.a*0.7f+sum.g/total*0.3f)/mixAlpha*0.90f;
                    result.b=(original.b*original.a*0.7f+sum.b/total*0.3f)/mixAlpha*0.90f;
                    result.a=a;
                }
                output[y*w+x]=result;
            }
            texture.SetPixels(output);
        }
        internal static void Apply(GameObject wagon, bool expedition = false)
        {
            var chosen = expedition ? expeditionCached : cached;
            if(chosen!=null){wagon.GetComponent<Piece>().m_icon=chosen;return;}
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            GameObject stage=null; RenderTexture rt=null;Texture2D texture=null;
            var previous=RenderTexture.active;
            var oldAmbientMode=RenderSettings.ambientMode;
            var oldAmbientLight=RenderSettings.ambientLight;
            bool oldFog=RenderSettings.fog;
            var iconMaterials=new List<Material>();
            var sceneLights=new List<Light>();
            try
            {
                var shader=Shader.Find("Standard");
                if(shader==null)shader=Shader.Find("Legacy Shaders/Diffuse");
                if(shader==null)throw new Exception("Neutral thumbnail shader unavailable.");
                // Use icon-only materials: world-space fog and environment tint
                // in the game shaders must not be baked into the UI sprite.
                RenderSettings.ambientMode=AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(0.55f,0.55f,0.55f,1f);
                RenderSettings.fog=false;
                stage=new GameObject("LoxWagonIconStage");stage.transform.position=new Vector3(10000f,10000f,10000f);
                const int layer=31;
                var root=wagon.transform.Find("HaldorWagonVisual");
                bool any=false;var bounds=new Bounds();
                foreach(var filter in (expedition ? wagon.transform : root).GetComponentsInChildren<MeshFilter>(true))
                {
                    var sourceRenderer=filter.GetComponent<MeshRenderer>();if(sourceRenderer==null || !sourceRenderer.enabled)continue;
                    var go=new GameObject("IconPart");go.layer=layer;go.transform.SetParent(stage.transform,false);
                    var matrix=wagon.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                    go.transform.localPosition=matrix.GetColumn(3);
                    go.transform.localRotation=Quaternion.LookRotation(matrix.GetColumn(2),matrix.GetColumn(1));
                    go.transform.localScale=new Vector3(matrix.GetColumn(0).magnitude,matrix.GetColumn(1).magnitude,matrix.GetColumn(2).magnitude);
                    go.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                    var renderer=go.AddComponent<MeshRenderer>();var originals=sourceRenderer.sharedMaterials;
                    var materials=new Material[originals.Length];
                    for(int i=0;i<materials.Length;i++)
                    {
                        var original=originals[i];var material=new Material(shader);iconMaterials.Add(material);
                        if(original!=null)
                        {
                            if(original.HasProperty("_MainTex"))
                            {
                                material.mainTexture=original.GetTexture("_MainTex");
                                material.mainTextureScale=original.GetTextureScale("_MainTex");
                                material.mainTextureOffset=original.GetTextureOffset("_MainTex");
                            }
                            if(original.HasProperty("_Color"))material.color=original.GetColor("_Color");
                        }
                        if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",0f);
                        if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",0f);
                        if(material.HasProperty("_SpecularHighlights"))material.SetFloat("_SpecularHighlights",0f);
                        if(material.HasProperty("_GlossyReflections"))material.SetFloat("_GlossyReflections",0f);
                        materials[i]=material;
                    }
                    renderer.sharedMaterials=materials;
                    if(!any){bounds=renderer.bounds;any=true;}else bounds.Encapsulate(renderer.bounds);
                }
                if(!any)throw new Exception("No wagon visual found for thumbnail.");
                var cameraObject=new GameObject("IconCamera");cameraObject.transform.SetParent(stage.transform,false);
                var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<layer;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;
                camera.orthographic=true;camera.aspect=1f;camera.nearClipPlane=0.1f;camera.farClipPlane=100f;
                camera.allowHDR=false;camera.allowMSAA=true;
                camera.transform.position=bounds.center+new Vector3(10,7,-12).normalized*25f;
                camera.transform.LookAt(bounds.center);
                float fit=0f;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                {
                    var corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z));
                    var p=camera.transform.InverseTransformPoint(corner);fit=Mathf.Max(fit,Mathf.Abs(p.x),Mathf.Abs(p.y));
                }
                camera.orthographicSize=fit*1.08f;
                var lightObject=new GameObject("IconLight");lightObject.transform.SetParent(stage.transform,false);
                var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.0f;light.cullingMask=1<<layer;
                light.transform.rotation=Quaternion.Euler(40,-35,0);light.shadows=LightShadows.None;
                rt=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32);rt.antiAliasing=4;rt.Create();camera.targetTexture=rt;
                foreach(var other in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(other!=light && other.enabled && other.type==LightType.Directional)
                    { sceneLights.Add(other);other.enabled=false; }
                camera.Render();RenderTexture.active=rt;
                texture=new Texture2D(256,256,TextureFormat.RGBA32,false);
                texture.ReadPixels(new Rect(0,0,256,256),0,0);
                Soften(texture);
                texture.filterMode=FilterMode.Bilinear;
                texture.Apply();texture.name="LoxWagonBuildIcon";
                var sprite=Sprite.Create(texture,new Rect(0,0,256,256),new Vector2(0.5f,0.5f),100f);
                if(expedition) expeditionCached=sprite; else cached=sprite;
                wagon.GetComponent<Piece>().m_icon=sprite;
                HaldorWagonPlugin.Log.LogDebug("Rendered custom wagon build-menu thumbnail.");
            }
            catch(Exception e)
            {
                if(texture!=null&&cached==null)UnityEngine.Object.Destroy(texture);
                HaldorWagonPlugin.Log.LogWarning("Wagon thumbnail failed; retaining original icon: "+e.Message);
            }
            finally
            {
                RenderTexture.active=previous;
                RenderSettings.ambientMode=oldAmbientMode;
                RenderSettings.ambientLight=oldAmbientLight;
                RenderSettings.fog=oldFog;
                foreach(var other in sceneLights)if(other!=null)other.enabled=true;
                foreach(var material in iconMaterials)UnityEngine.Object.Destroy(material);
                if(stage!=null){stage.SetActive(false);UnityEngine.Object.Destroy(stage);}
                if(rt!=null){rt.Release();UnityEngine.Object.Destroy(rt);}
            }
        }
    }
}
