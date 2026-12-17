using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    // These meshes and one small original atlas are shared by every wagon.
    // They do not replace any part of the native wagon or its collision.
    internal static class WagonCarving
    {
        private static Mesh[] models;
        private static Material finish;

        private static void Load()
        {
            if (finish != null && models != null && models[0] != null) return;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LoxWagon.Carving"))
            using (var r = new BinaryReader(stream))
            {
                if (r.ReadUInt32() != 0x31584f4c) throw new InvalidDataException("Carving signature");
                var pixels = r.ReadBytes(128 * 128 * 3);
                var pieces = new Mesh[7];
                for (int i = 0; i < pieces.Length; ++i)
                {
                    int count = r.ReadInt32(), length = r.ReadInt32();
                    if (count < 3 || count > 65535 || length < 3 || length > 300000 || length % 3 != 0)
                        throw new InvalidDataException("Carving mesh size");
                    var verts = new Vector3[count];
                    var uv = new Vector2[count];
                    var indices = new int[length];
                    for (int j = 0; j < count; ++j)
                    {
                        verts[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    }
                    for (int j = 0; j < length; ++j)
                    {
                        indices[j] = r.ReadInt32();
                        if ((uint)indices[j] >= count) throw new InvalidDataException("Carving mesh index");
                    }
                    var mesh = new Mesh { name = "LoxWagon_Coachwork" + i };
                    mesh.vertices = verts;
                    mesh.uv = uv;
                    mesh.triangles = indices;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    pieces[i] = mesh;
                }
                if (stream.Position != stream.Length) throw new InvalidDataException("Carving resource length");
                var wood = new Texture2D(128, 128, TextureFormat.RGBA32, true, false)
                {
                    name = "WagonCarvedTimber", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                // The archive contains only level zero. Apply generates the mip chain.
                var colors = new Color32[128 * 128];
                for (int i = 0, j = 0; i < colors.Length; ++i, j += 3)
                    colors[i] = new Color32(pixels[j], pixels[j + 1], pixels[j + 2], 255);
                wood.SetPixels32(colors, 0);
                wood.Apply(true, true);
                var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
                var mat = new Material(shader) { name = "WagonCarving", mainTexture = wood };
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .055f);
                models = pieces;
                finish = mat;
            }
        }

        internal static void Build(GameObject wagon, bool nomad)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Load();
            ExpeditionGeometry.Render(wagon.transform, "WagonJoinery", models[nomad ? 1 : 0], finish);
            HaldorWagonPlugin.Log.LogInfo((nomad ? "Nomad" : "Cargo") + " Wagon: carved fittings loaded.");
        }

        // Attach after the spare has sampled the untouched native wheel.
        // Author in wagon metres before parenting to the donor's local axes.
        internal static void FitRunningGear(GameObject wagon)
        {
            var rig = wagon.GetComponent<VisualWheelRotation>();
            if (rig == null || finish == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            foreach (var wheel in rig.Wheels)
            {
                var detail = ExpeditionGeometry.Render(wagon.transform, "WheelIron", models[5], finish);
                detail.transform.position = wheel.position;
                if (detail.transform.localPosition.x > 0)
                    detail.transform.localRotation = Quaternion.Euler(0,180,0);
                detail.transform.SetParent(wheel,true);
            }
            var cuffs = ExpeditionGeometry.Render(wagon.transform, "DraftBands", models[6], finish);
            cuffs.transform.SetParent(rig.Shafts,true);
        }

        internal static void FitSpare(Transform assembly, Vector3 center, Quaternion rotation)
        {
            if (finish == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var detail = ExpeditionGeometry.Render(assembly, "SpareIron", models[5], finish);
            detail.transform.localPosition = center + rotation * (Vector3.right * .15716f);
            detail.transform.localRotation = rotation;
        }

        internal static void AddLashings(Transform[] stages)
        {
            if (finish == null || models == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var lines = new MeshRenderer[3];
            for (int i = 0; i < lines.Length; ++i)
            {
                var go = ExpeditionGeometry.Render(stages[i + 3], "LoadRopes", models[i + 2], finish);
                lines[i] = go.GetComponent<MeshRenderer>();
            }
            for (int i = 3; i <= 6; ++i)
            {
                var level = stages[i].gameObject.AddComponent<WagonLoadRopes>();
                level.Lines = lines;
                level.Covered = stages[6].gameObject;
            }
        }
    }

    // The game enables load levels cumulatively. Only show the uppermost
    // rope set; the last level already has the four native fur lashings.
    public sealed class WagonLoadRopes : MonoBehaviour
    {
        public MeshRenderer[] Lines;
        public GameObject Covered;
        private void OnEnable() { Refresh(); }
        private void OnDisable() { Refresh(); }

        private void Refresh()
        {
            if (Lines == null || Covered == null) return;
            bool hide = Covered.activeSelf;
            for (int i = Lines.Length - 1; i >= 0; --i)
            {
                var line = Lines[i];
                if (line == null) continue;
                line.enabled = !hide;
                hide |= line.transform.parent.gameObject.activeSelf;
            }
        }
    }
}
