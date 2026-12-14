using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace GreyPoint.BoneSpire
{
    public sealed class BakedMeshData
    {
        public byte Tier, Material, Kind, Fill;
        public float[] Vertices;
        public int VertexCount => Vertices.Length / 6;

        public static List<BakedMeshData> Read(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var zip = new GZipStream(stream, CompressionMode.Decompress))
            using (var r = new BinaryReader(zip))
            {
                if (new string(r.ReadChars(4)) != "BSMD" || r.ReadByte() != 1)
                    throw new InvalidDataException("Invalid Bone Spire mesh header: " + path);
                if (r.ReadBytes(3).Length != 3) throw new EndOfStreamException();
                int count = r.ReadInt32(), total = 0;
                if (count < 1 || count > 1024) throw new InvalidDataException("Invalid mesh count");
                var result = new List<BakedMeshData>(count);
                var buffer = new byte[65536];
                for (int i = 0; i < count; ++i)
                {
                    var m = new BakedMeshData { Tier = r.ReadByte(), Material = r.ReadByte(), Kind = r.ReadByte(), Fill = r.ReadByte() };
                    int vertices = r.ReadInt32();
                    if (vertices < 3 || vertices > 4000000 || vertices % 3 != 0 ||
                        m.Tier > 20 || m.Material > 8 || m.Kind > 3 || m.Fill > 100)
                        throw new InvalidDataException("Invalid mesh record " + i);
                    total = checked(total + vertices);
                    if (total > 5000000) throw new InvalidDataException("Mesh vertex budget exceeded");
                    m.Vertices = new float[checked(vertices * 6)];
                    int bytes = checked(m.Vertices.Length * sizeof(float));
                    for (int offset = 0; offset < bytes;)
                    {
                        int block = Math.Min(buffer.Length, bytes - offset);
                        for (int read = 0; read < block;)
                        {
                            int n = r.Read(buffer, read, block - read);
                            if (n == 0) throw new EndOfStreamException();
                            read += n;
                        }
                        if (!BitConverter.IsLittleEndian)
                            for (int k = 0; k < block; k += 4) Array.Reverse(buffer, k, 4);
                        Buffer.BlockCopy(buffer, 0, m.Vertices, offset, block);
                        offset += block;
                    }
                    foreach (float value in m.Vertices)
                        if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("Non-finite mesh coordinate");
                    result.Add(m);
                }
                if (zip.ReadByte() != -1) throw new InvalidDataException("Unexpected trailing mesh data");
                return result;
            }
        }
    }
}
