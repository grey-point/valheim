using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    // Three intermediate loads share the same rope material as the full cover.
    internal static class WagonCarving
    {
        private static Mesh[] models;
        

        private static void Load()
        {
            if (models != null && models[0] != null) return;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LoxWagon.Carving"))
            using (var r = new BinaryReader(stream))
            {
                if (r.ReadUInt32() != 0x33584f4c) throw new InvalidDataException("Carving signature");

                var pieces = new Mesh[4];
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
                    var mesh = new Mesh { name = "LoxWagon_LoadRope" + i };
                    mesh.vertices = verts;
                    mesh.uv = uv;
                    mesh.triangles = indices;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();
                    pieces[i] = mesh;
                }
                if (stream.Position != stream.Length) throw new InvalidDataException("Carving resource length");
                models = pieces;
            }
        }

        internal static void AddLashings(Transform[] stages)
        {
            var finish = WagonLashings.NativeRope;
            if (finish == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Load();
            var lines = new MeshRenderer[models.Length];
            for (int i = 0; i < lines.Length; ++i)
            {
                var go = ExpeditionGeometry.Render(stages[i + 3], "LoadRopes", models[i], finish);
                lines[i] = go.GetComponent<MeshRenderer>();
            }
            for (int i = 3; i <= 6; ++i)
            {
                var level = stages[i].gameObject.AddComponent<WagonLoadRopes>();
                level.Lines = lines;
            }
        }
    }

    // The game enables load levels cumulatively. Only show the uppermost
    // rope set, including the fitted lines over the full hide.
    public sealed class WagonLoadRopes : MonoBehaviour
    {
        public MeshRenderer[] Lines;
        private void OnEnable() { Refresh(); }
        private void OnDisable() { Refresh(); }

        private void Refresh()
        {
            if (Lines == null) return;
            bool hide = false;
            for (int i = Lines.Length - 1; i >= 0; --i)
            {
                var line = Lines[i];
                if (line == null) continue;
                bool loaded = line.transform.parent.gameObject.activeSelf;
                line.enabled = loaded && !hide;
                hide |= loaded;
            }
        }
    }
}
