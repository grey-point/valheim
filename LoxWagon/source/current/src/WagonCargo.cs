using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class WagonCargo
    {
        private sealed class MeshPart
        {
            internal Mesh Mesh;
            internal Material[] Materials;
            internal Matrix4x4 Matrix;
        }
        private sealed class Model
        {
            internal string Name;
            internal List<MeshPart> Parts=new List<MeshPart>();
            internal List<Vector3> Corners=new List<Vector3>();
        }
        
        // Upper interior profile measured from the merchant mesh, not the outer rim.
        // Conservative envelope includes wood thickness and a small clearance.
        internal static float InteriorFloor(float x)
        {
            x=Mathf.Abs(x);
            float[] xs={0,0.5044f,1.0087f,1.3835f,1.6927f};
            float[] ys={1.91f,1.995f,2.245f,2.605f,3.065f};
            for(int i=1;i<xs.Length;i++)if(x<=xs[i])
                return Mathf.Lerp(ys[i-1],ys[i],(x-xs[i-1])/(xs[i]-xs[i-1]));
            return ys[ys.Length-1]+(x-xs[xs.Length-1])*2;
        }

        internal static void Build(GameObject wagon,GameObject vanillaCart)
        {
            var cart=wagon.GetComponent<Vagon>();var source=vanillaCart.GetComponent<Vagon>();
            Func<string,Model> model=name=>Read(source.m_loadVis.First(x=>x.m_gameobject!=null&&x.m_gameobject.name==name).m_gameobject);
            var crate=model("default");var barrel=model("barrel");
            WagonLashings.Initialize(vanillaCart);
            var root=new GameObject("WagonVisibleCargo");root.transform.SetParent(wagon.transform,false);root.SetActive(false);
            var entries=new List<Vagon.LoadData>(cart.m_loadVis);var stages=new Transform[7];
            float[] thresholds={1,10,20,40,60,80,95};int count=0;
            try
            {
                for(int i=0;i<7;i++)
                {
                    var stage=new GameObject("CargoAt"+thresholds[i]+"Percent");stage.transform.SetParent(root.transform,false);stage.SetActive(false);
                    stages[i]=stage.transform;entries.Add(new Vagon.LoadData{m_gameobject=stage,m_minPercentage=thresholds[i]});
                }
                foreach(var item in CargoLayout.Items)
                {
                    var selected=item.Kind[0]=='C'?crate:barrel;
                    if(selected==null)continue;
                    PlaceFixed(selected,stages[item.Stage],item);count++;
                }
                WagonCollision.BuildCargo(stages);
                try { AddPacking(stages,crate.Parts[0].Materials.FirstOrDefault()); }
                catch(Exception e) { HaldorWagonPlugin.Log.LogWarning("Cargo supports unavailable: "+e.Message); }
                try { WagonCarving.AddLashings(stages); }
                catch(Exception e) { HaldorWagonPlugin.Log.LogWarning("Load lashings unavailable: "+e.Message); }
                try { BuildTarp(stages[6]); }
                catch(Exception e) { HaldorWagonPlugin.Log.LogWarning("Canvas unavailable; cargo retained: "+e.Message); }
                cart.m_loadVis=entries;root.SetActive(true);
                HaldorWagonPlugin.Log.LogDebug("Cargo ready: "+count+" fixed-size props; full-load cover stage is 95% (31-32 occupied slots). See canvas log for construction status.");
            }
            catch { UnityEngine.Object.DestroyImmediate(root);throw; }
        }

        private static void AddPacking(Transform[] stages,Material fallback)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            using(var stream=typeof(WagonCargo).Assembly.GetManifestResourceStream("LoxWagon.Packing"))
            using(var reader=new System.IO.BinaryReader(stream))
            {
                int batches=reader.ReadInt32();
                for(int b=0;b<batches;b++)
                {
                    int level=reader.ReadInt32(),kind=reader.ReadInt32(),count=reader.ReadInt32();
                    if(level<0||level>=stages.Length||(kind!=0&&kind!=4)||count<=0||count>=65536||count%3!=0)throw new System.IO.InvalidDataException("Cargo batch size");
                    var vertices=new Vector3[count];
                    var uv=new Vector2[count];
                    for(int i=0;i<count;i++)
                    {
                        vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                    }
                    var mesh=new Mesh{name="LoadPacking",vertices=vertices,uv=uv,triangles=Enumerable.Range(0,count).ToArray()};
                    mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
                    var mat=NomadMaterials.Swatch(kind,fallback);
                    ExpeditionGeometry.Render(stages[level],"LoadPacking",mesh,mat!=null?mat:fallback);
                }
            }
        }

        private static void PlaceFixed(Model model,Transform stage,CargoLayout.Item item)
        {
            var bounds=new Bounds(model.Corners[0],Vector3.zero);
            foreach(var p in model.Corners)bounds.Encapsulate(p);
            var size=CargoLayout.Size(item.Kind);
            var scale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
            // All size conversion is inside the rotation transform. R*S, never S*R.
            // One catalogue size is reused for every occurrence of a cargo type.
            var prop=new GameObject(item.Kind+"_Cargo");prop.transform.SetParent(stage,false);
            prop.transform.localPosition=item.Position;prop.transform.localRotation=Quaternion.Euler(item.Angles);
            var shape=new GameObject("FixedDimensions").transform;shape.SetParent(prop.transform,false);
            shape.localScale=scale;
            foreach(var p in model.Parts)
            {
                var part=new GameObject("Mesh");part.transform.SetParent(shape,false);
                part.transform.localPosition=(Vector3)p.Matrix.GetColumn(3)-bounds.center;
                part.transform.localRotation=Quaternion.LookRotation(p.Matrix.GetColumn(2),p.Matrix.GetColumn(1));
                part.transform.localScale=new Vector3(p.Matrix.GetColumn(0).magnitude,p.Matrix.GetColumn(1).magnitude,p.Matrix.GetColumn(2).magnitude);
                part.AddComponent<MeshFilter>().sharedMesh=p.Mesh;part.AddComponent<MeshRenderer>().sharedMaterials=p.Materials;
            }
        }

        private static void Rope(Transform parent,string name,IEnumerable<Vector3> points,Material material,float width)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.sharedMaterial=material;
            line.startWidth=line.endWidth=width;line.numCornerVertices=3;line.numCapVertices=3;
            var array=points.ToArray();line.positionCount=array.Length;line.SetPositions(array);
        }
        private static Model Read(GameObject source)
        {
            var model=new Model{Name=source.name};
            foreach(var f in source.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=f.GetComponent<MeshRenderer>();if(f.sharedMesh==null||renderer==null)continue;
                var matrix=source.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
                model.Parts.Add(new MeshPart{Mesh=f.sharedMesh,Materials=renderer.sharedMaterials,Matrix=matrix});
                var b=f.sharedMesh.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    model.Corners.Add(matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))));
            }
            if(model.Corners.Count==0)throw new Exception("No mesh for cargo "+source.name);return model;
        }
        private static void BuildTarp(Transform parent)
        {
            const int nx=24,nz=48;
            var vertices=new Vector3[(nx+1)*(nz+1)];
            var uv=new Vector2[vertices.Length];
            var triangles=new List<int>();
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                float u=x/(float)nx,v=z/(float)nz;
                float px=Mathf.Lerp(-1.62f,1.62f,u),pz=Mathf.Lerp(-1.73f,2.86f,v);
                // Leave the four tied stations and full clearance envelope in
                // place. Loose folds lift off the packed goods between ropes.
                float distance = Mathf.Min(Mathf.Min(Mathf.Abs(z-3), Mathf.Abs(z-17)),
                                           Mathf.Min(Mathf.Abs(z-32), Mathf.Abs(z-45)));
                float slack = Mathf.Sin(Mathf.Min(distance/7f,1f)*Mathf.PI*.5f);
                float fold = .033f+.018f*Mathf.Cos(14f*u+6f*v)+.012f*Mathf.Sin(24f*v-9f*u);
                float height=CargoLayout.CoverHeights[z*(nx+1)+x]+slack*slack*fold;
                int i=z*(nx+1)+x;
                vertices[i]=new Vector3(px,height,pz);uv[i]=new Vector2(u*2,v*4);
                if(x<nx&&z<nz)
                {
                    int j=i+nx+1;
                    triangles.AddRange(new[]{i,j,i+1,i+1,j,j+1,
                                             i+1,j,i,j+1,j,i+1});
                }
            }
            var mesh=new Mesh{name="LoxWagon_TensionedCanvas"};
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles.ToArray();
            // Explicit upper-facing normals avoid cancellation on the two-sided mesh.
            var normals=new Vector3[vertices.Length];
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                int i=z*(nx+1)+x;
                var across=vertices[z*(nx+1)+Mathf.Min(nx,x+1)]-vertices[z*(nx+1)+Mathf.Max(0,x-1)];
                var along=vertices[Mathf.Min(nz,z+1)*(nx+1)+x]-vertices[Mathf.Max(0,z-1)*(nx+1)+x];
                normals[i]=Vector3.Cross(along,across).normalized;
            }
            mesh.normals=normals;mesh.RecalculateBounds();
            var shader=Shader.Find("Standard")??Shader.Find("Legacy Shaders/Diffuse");
            if(shader==null)throw new Exception("No supported canvas shader");
            var material=new Material(shader){name="LoxWagon_WhiteCanvas"};
            material.color=new Color(0.97f,0.97f,0.95f,1);
            if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",0);
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);
            texture.name="LoxWagon_CanvasWeave";texture.wrapMode=TextureWrapMode.Repeat;
            var colors=new Color[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float shade=0.94f+0.025f*((x+y)%2)+0.015f*Mathf.Sin(x*1.7f+y*2.3f);
                colors[y*32+x]=new Color(shade,shade,shade,1);
            }
            texture.SetPixels(colors);texture.Apply();material.mainTexture=texture;
            material.mainTextureScale=new Vector2(8,8);
            var tarp=new GameObject("FullLoadCanvas");tarp.transform.SetParent(parent,false);
            tarp.AddComponent<MeshFilter>().sharedMesh=mesh;
            var tarpRenderer=tarp.AddComponent<MeshRenderer>();tarpRenderer.sharedMaterial=material;
            WagonTarpTexture.Add(parent.root.gameObject,tarpRenderer);
            WagonLashings.Build(parent,vertices,normals);
            HaldorWagonPlugin.Log.LogDebug("White canvas mesh ready: "+vertices.Length+" vertices; shader="+shader.name+"; stage="+parent.name);
        }
    }
}
