using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Ranksurge.Core
{
    /// <summary>
    /// The baked Lantern Plaza geometry (plans/2026-12-17-lantern-plaza-3d.md), as written by
    /// tools/plaza/export_unity.py: parts of at most 65,000 corners, each with its atlas, positions in game
    /// space (x east, y up, z north, metres), atlas UVs, normals on the wet cobbles only, and 16-bit
    /// triangle indices in Unity's winding. Pure C#, so the plain dotnet tests can check the file.
    /// </summary>
    public sealed class PlazaMesh
    {
        public const int Version = 2;

        public sealed class Part
        {
            public string name;
            /// <summary>Which baked atlas the part samples: 0 the square's cobbles, 1 the square, 2 the outer town.</summary>
            public int atlas;
            /// <summary>Wet cobbles: the part carries normals for the lamp highlights.</summary>
            public bool ground;
            public float[] positions;   // x, y, z per corner
            public float[] uvs;         // u, v per corner
            public float[] normals;     // x, y, z per corner, ground parts only (else null)
            public ushort[] indices;    // three per triangle
            public int VertexCount => positions.Length / 3;
            public int TriangleCount => indices.Length / 3;
        }

        public readonly List<Part> Parts = new List<Part>();
        public int TriangleCount { get { int n = 0; foreach (var p in Parts) n += p.TriangleCount; return n; } }

        public static PlazaMesh Read(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 12) throw new InvalidDataException("plaza mesh: file too short");
            using var r = new BinaryReader(new MemoryStream(bytes), Encoding.ASCII);
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "RSPZ") throw new InvalidDataException("plaza mesh: bad magic");
            uint version = r.ReadUInt32();
            if (version != Version) throw new InvalidDataException($"plaza mesh: version {version}, expected {Version}");
            uint count = r.ReadUInt32();
            var mesh = new PlazaMesh();
            for (int i = 0; i < count; i++)
            {
                var p = new Part();
                p.name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                p.atlas = r.ReadByte();
                p.ground = r.ReadByte() != 0;
                int nv = checked((int)r.ReadUInt32()), ni = checked((int)r.ReadUInt32());
                if (nv > 65535) throw new InvalidDataException($"plaza mesh: part {p.name} has {nv} corners (max 65535)");
                if (ni % 3 != 0) throw new InvalidDataException($"plaza mesh: part {p.name} index count {ni} is not whole triangles");
                long left = bytes.Length - r.BaseStream.Position;
                long need = (long)nv * ((p.ground ? 8 : 5) * 4) + (long)ni * 2;
                if (need > left) throw new EndOfStreamException($"plaza mesh: part {p.name} needs {need} bytes, {left} left");
                p.positions = Floats(r, nv * 3);
                p.uvs = Floats(r, nv * 2);
                p.normals = p.ground ? Floats(r, nv * 3) : null;
                p.indices = new ushort[ni];
                var raw = r.ReadBytes(ni * 2);
                if (raw.Length != ni * 2) throw new EndOfStreamException("plaza mesh: indices cut short");
                Buffer.BlockCopy(raw, 0, p.indices, 0, raw.Length);
                if (!BitConverter.IsLittleEndian) Swap(p.indices);
                foreach (var ix in p.indices)
                    if (ix >= nv) throw new InvalidDataException($"plaza mesh: part {p.name} index {ix} past its {nv} corners");
                mesh.Parts.Add(p);
            }
            if (r.BaseStream.Position != bytes.Length) throw new InvalidDataException("plaza mesh: trailing bytes");
            return mesh;
        }

        static float[] Floats(BinaryReader r, int n)
        {
            var raw = r.ReadBytes(n * 4);
            if (raw.Length != n * 4) throw new EndOfStreamException("plaza mesh: data cut short");
            var f = new float[n];
            if (BitConverter.IsLittleEndian) Buffer.BlockCopy(raw, 0, f, 0, raw.Length);
            else for (int i = 0; i < n; i++) { Array.Reverse(raw, i * 4, 4); f[i] = BitConverter.ToSingle(raw, i * 4); }
            return f;
        }

        static void Swap(ushort[] a) { for (int i = 0; i < a.Length; i++) a[i] = (ushort)((a[i] >> 8) | (a[i] << 8)); }
    }
}
