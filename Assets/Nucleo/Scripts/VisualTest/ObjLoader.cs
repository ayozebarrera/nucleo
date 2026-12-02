using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// Minimal runtime OBJ reader for the third-party models kept as <c>.obj.txt</c> TextAssets.
    /// Supports <c>o</c>, <c>v</c>, <c>f</c> (any of v, v/vt, v//vn, v/vt/vn; polygons fanned) and <c>usemtl</c>.
    /// OBJ is right-handed; z is negated for Unity and winding reversed. Normals are rebuilt flat, per face,
    /// which is what the banded pixel-art lighting wants.
    /// </summary>
    public static class ObjLoader
    {
        /// <summary>One <c>o</c> block: its mesh, with a submesh per material, and the material names in order.</summary>
        public sealed class Part
        {
            /// <summary>Object name from the file.</summary>
            public string Name;
            /// <summary>Flat-shaded mesh, one submesh per material.</summary>
            public Mesh Mesh;
            /// <summary>Material name of each submesh.</summary>
            public List<string> Materials = new();
        }

        /// <summary>Parses every object in <paramref name="text"/>. Files without <c>o</c> lines yield one part named "default".</summary>
        public static List<Part> Load(string text, string name)
        {
            var verts = new List<Vector3>();
            var uvsIn = new List<Vector2>();
            var parts = new List<Part>();
            string curObj = "default", curMat = "default";
            // per object: material -> triangle corner positions
            var faces = new Dictionary<string, List<Vector3>>();
            var faceUv = new Dictionary<string, List<Vector2>>();
            var order = new List<string>();

            void Flush()
            {
                if (faces.Count == 0) return;
                var p = new Part { Name = curObj };
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
                var subs = new List<int[]>();
                foreach (string m in order)
                {
                    var tri = faces[m];
                    var tuv = faceUv[m];
                    var idx = new int[tri.Count];
                    for (int i = 0; i < tri.Count; i += 3)
                    {
                        Vector3 a = tri[i], b = tri[i + 1], c = tri[i + 2];
                        Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
                        for (int k = 0; k < 3; k++) { idx[i + k] = v.Count; v.Add(tri[i + k]); n.Add(fn); uv.Add(tuv[i + k]); }
                    }
                    subs.Add(idx);
                    p.Materials.Add(m);
                }
                var mesh = new Mesh { name = name + "/" + curObj, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
                mesh.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
                mesh.RecalculateBounds();
                p.Mesh = mesh;
                parts.Add(p);
                faces.Clear(); faceUv.Clear(); order.Clear();
            }

            var ci = CultureInfo.InvariantCulture;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length < 2 || line[0] == '#') continue;
                string[] t = line.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                switch (t[0])
                {
                    case "o":
                    case "g":
                        if (t[0] == "g" && faces.Count == 0) break;
                        Flush(); curObj = t.Length > 1 ? t[1] : "default"; break;
                    case "usemtl": curMat = t.Length > 1 ? t[1] : "default"; break;
                    case "v":
                        verts.Add(new Vector3(float.Parse(t[1], ci), float.Parse(t[2], ci), -float.Parse(t[3], ci)));
                        break;
                    case "vt":
                        uvsIn.Add(new Vector2(float.Parse(t[1], ci), float.Parse(t[2], ci)));
                        break;
                    case "f":
                        if (!faces.TryGetValue(curMat, out var list)) { list = new List<Vector3>(); faces[curMat] = list; faceUv[curMat] = new List<Vector2>(); order.Add(curMat); }
                        var luv = faceUv[curMat];
                        int Idx(string s) { int i = int.Parse(s.Split('/')[0], ci); return i < 0 ? verts.Count + i : i - 1; }
                        Vector2 Uv(string s)
                        {
                            var sp = s.Split('/');
                            if (sp.Length < 2 || sp[1].Length == 0) return Vector2.zero;
                            int i = int.Parse(sp[1], ci); i = i < 0 ? uvsIn.Count + i : i - 1;
                            return i >= 0 && i < uvsIn.Count ? uvsIn[i] : Vector2.zero;
                        }
                        for (int k = 2; k + 1 < t.Length; k++)
                        {
                            // z was negated: reverse winding to keep faces outward.
                            list.Add(verts[Idx(t[1])]); list.Add(verts[Idx(t[k + 1])]); list.Add(verts[Idx(t[k])]);
                            luv.Add(Uv(t[1])); luv.Add(Uv(t[k + 1])); luv.Add(Uv(t[k]));
                        }
                        break;
                }
            }
            Flush();
            return parts;
        }
    }
}
