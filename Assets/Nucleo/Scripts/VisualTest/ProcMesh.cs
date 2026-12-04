using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// Procedural low-poly meshes for the visual test: noisy flat-shaded rocks, the terrain strip, water and grass.
    /// Everything is built in code (no imported models) so the look can be iterated from one place.
    /// </summary>
    public static partial class ProcMesh
    {
        /// <summary>Deterministic 3D value noise in [-1, 1].</summary>
        public static float Noise3(Vector3 p, int seed)
        {
            Vector3Int i = Vector3Int.FloorToInt(p);
            Vector3 f = p - (Vector3)i;
            Vector3 u = new Vector3(f.x * f.x * (3 - 2 * f.x), f.y * f.y * (3 - 2 * f.y), f.z * f.z * (3 - 2 * f.z));
            float Lerp(float a, float b, float t) => a + (b - a) * t;
            float H(int x, int y, int z) => Hash(x, y, z, seed);
            float x00 = Lerp(H(i.x, i.y, i.z), H(i.x + 1, i.y, i.z), u.x);
            float x10 = Lerp(H(i.x, i.y + 1, i.z), H(i.x + 1, i.y + 1, i.z), u.x);
            float x01 = Lerp(H(i.x, i.y, i.z + 1), H(i.x + 1, i.y, i.z + 1), u.x);
            float x11 = Lerp(H(i.x, i.y + 1, i.z + 1), H(i.x + 1, i.y + 1, i.z + 1), u.x);
            return Lerp(Lerp(x00, x10, u.y), Lerp(x01, x11, u.y), u.z);
        }

        /// <summary>Integer hash to [-1, 1].</summary>
        public static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + seed * 144665);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
            }
        }

        /// <summary>
        /// A boulder: subdivided icosahedron, radius displaced by noise, scaled to <paramref name="size"/> (full extents),
        /// optionally flattened at the bottom, then split into flat-shaded triangles.
        /// </summary>
        public static Mesh Rock(int seed, Vector3 size, int subdivisions = 1, float roughness = 0.22f, float flattenBottom = 0f)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Icosphere(subdivisions, verts, tris);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i];
                float r = 1f + roughness * Noise3(d * 1.7f + Vector3.one * seed * 0.37f, seed)
                             + roughness * 0.5f * Noise3(d * 3.9f, seed + 11);
                Vector3 p = d * r;
                p = Vector3.Scale(p, size * 0.5f);
                if (flattenBottom > 0f && p.y < -size.y * 0.5f * (1f - flattenBottom)) p.y = -size.y * 0.5f * (1f - flattenBottom);
                verts[i] = p;
            }
            return Flat(verts, tris, "Rock" + seed);
        }

        /// <summary>A crystal spike: an elongated, slightly twisted bipyramid with a hexagonal waist.</summary>
        public static Mesh Spike(int seed, float length, float radius)
        {
            var v = new List<Vector3> { new Vector3(0, -length * 0.15f, 0), new Vector3(0, length, 0) };
            var t = new List<int>();
            const int sides = 5;
            for (int i = 0; i < sides; i++)
            {
                float a = (i + Hash(i, seed, 0, 3) * 0.2f) / sides * Mathf.PI * 2f;
                float r = radius * (0.8f + 0.3f * Hash(i, seed, 1, 5));
                v.Add(new Vector3(Mathf.Cos(a) * r, length * 0.12f, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = 2 + i, b = 2 + (i + 1) % sides;
                t.AddRange(new[] { 1, b, a, 0, a, b });
            }
            return Flat(v, t, "Spike" + seed);
        }

        /// <summary>Sideways drift (m) of a decorative hanging strand: about 3 game pixels (1 px = 1/24 m) each way.</summary>
        public const float StrandSway = 0.12f;

        /// <summary>Sideways drift (m) of a climbable vine. With <see cref="StrandPairGap"/> the drawn vine stays within
        /// 0.14 m of the centre of its grid cell, so the picture matches the straight column the golem grabs.</summary>
        public const float StrandSwayClimbable = 0.07f;

        /// <summary>Half the gap (m) between the two strands of a climbable pair, each side of the cell centre.</summary>
        public const float StrandPairGap = 0.07f;

        /// <summary>Thickness of a strand where it hangs from and at its tip, as a factor of its radius. The tip stays
        /// above a low-res pixel so a long strand never breaks into gaps.</summary>
        public const float StrandTopScale = 1.2f, StrandTipScale = 0.7f;

        /// <summary>Sideways offset (x, z) of a strand's centre line <paramref name="y"/> metres from where it hangs:
        /// a slow S of two sines per axis, fixed at the anchor, never further than <paramref name="sway"/> from the
        /// straight line. Deterministic for a seed; use it to place things (leaves) along a <see cref="Strand(int, float, float, float)"/>.</summary>
        public static Vector2 StrandOffset(int seed, float y, float sway)
        {
            if (sway <= 0f) return Vector2.zero;
            float wave = 3f + 2.5f * Mathf.Abs(Hash(seed, 11, 2, 7)); // metres per swing
            float p1 = Hash(seed, 12, 2, 7) * Mathf.PI, p2 = Hash(seed, 13, 3, 7) * Mathf.PI;
            float hold = Mathf.Clamp01(y / 0.75f);
            float a = sway * 0.7f * hold * hold * (3f - 2f * hold);
            float t = y / wave * Mathf.PI * 2f;
            return new Vector2(a * (0.75f * Mathf.Sin(t + p1) + 0.25f * Mathf.Sin(2.3f * t + p2)),
                               a * (0.75f * Mathf.Sin(0.8f * t + p2) + 0.25f * Mathf.Sin(1.9f * t + p1)));
        }

        /// <summary>A hanging strand with the default drift (<see cref="StrandSway"/>).</summary>
        public static Mesh Strand(int seed, float length, float radius) => Strand(seed, length, radius, StrandSway);

        /// <summary>A hanging strand (vine, liana): a thin four-sided tube along +y that curves gently sideways
        /// (<see cref="StrandOffset"/>, at most <paramref name="sway"/> m) and thins from <see cref="StrandTopScale"/>
        /// at its anchor (y = 0) to <see cref="StrandTipScale"/> at its tip. Unlike <see cref="Spike"/> it does not
        /// taper to a point, so a long strand never thins below a low-res pixel and breaks into gaps that pop in and
        /// out as the camera moves.</summary>
        public static Mesh Strand(int seed, float length, float radius, float sway) => Strand(seed, length, radius, sway, 0f);

        /// <summary>Thickness, as a factor of the radius, at the very end of a strand with a natural tip.</summary>
        public const float StrandPointScale = 0.2f;

        /// <summary>As <see cref="Strand(int, float, float, float)"/>; with <paramref name="tipLength"/> &gt; 0 the last
        /// metres thin on down to <see cref="StrandPointScale"/>: the natural end of a vine hanging free (short, so the
        /// thinning never breaks a long strand into gaps).</summary>
        public static Mesh Strand(int seed, float length, float radius, float sway, float tipLength)
        {
            const int sides = 4;
            int segs = Mathf.Max(2, Mathf.CeilToInt(length / 0.25f));
            if (tipLength > 0f) segs += 2; // finer rings where it thins
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float y = length * i / segs, k = i / (float)segs;
                float r = radius * Mathf.Lerp(StrandTopScale, StrandTipScale, k);
                if (tipLength > 0f && y > length - tipLength)
                    r = radius * Mathf.Lerp(StrandTipScale, StrandPointScale, (y - (length - tipLength)) / tipLength);
                var o = StrandOffset(seed, y, sway);
                var c = new Vector3(o.x, y, o.y);
                for (int j = 0; j < sides; j++)
                {
                    float a = (j + 0.5f) / sides * Mathf.PI * 2f;
                    v.Add(c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
                if (i == 0) continue;
                for (int j = 0; j < sides; j++)
                {
                    int a0 = (i - 1) * sides + j, a1 = (i - 1) * sides + (j + 1) % sides, b0 = a0 + sides, b1 = a1 + sides;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            }
            return Flat(v, t, "Strand" + seed);
        }

        /// <summary>Splits shared vertices so every triangle has its own face normal.</summary>
        public static Mesh Flat(List<Vector3> verts, List<int> tris, string name) => Flat(verts, tris, name, null);

        /// <summary>As <see cref="Flat(List{Vector3}, List{int}, string)"/>, carrying a per-vertex uv (e.g. surface data).</summary>
        public static Mesh Flat(List<Vector3> verts, List<int> tris, string name, List<Vector2> uvs)
        {
            var v = new Vector3[tris.Count];
            var n = new Vector3[tris.Count];
            var idx = new int[tris.Count];
            var uv = uvs != null ? new Vector2[tris.Count] : null;
            for (int i = 0; i < tris.Count; i += 3)
            {
                if (uv != null) { uv[i] = uvs[tris[i]]; uv[i + 1] = uvs[tris[i + 1]]; uv[i + 2] = uvs[tris[i + 2]]; }
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
                v[i] = a; v[i + 1] = b; v[i + 2] = c;
                n[i] = n[i + 1] = n[i + 2] = fn;
                idx[i] = i; idx[i + 1] = i + 1; idx[i + 2] = i + 2;
            }
            var m = new Mesh { name = name, indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = v; m.normals = n; m.triangles = idx;
            if (uv != null) m.uv = uv;
            m.RecalculateBounds();
            return m;
        }

        static void Icosphere(int subdivisions, List<Vector3> verts, List<int> tris)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] b =
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
                new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1)
            };
            foreach (var p in b) verts.Add(p.normalized);
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            tris.AddRange(f);
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var nt = new List<int>();
                int Mid(int a, int c)
                {
                    long key = a < c ? ((long)a << 32) | (uint)c : ((long)c << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int m)) return m;
                    verts.Add(((verts[a] + verts[c]) * 0.5f).normalized);
                    cache[key] = verts.Count - 1;
                    return verts.Count - 1;
                }
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], bb = tris[i + 1], c = tris[i + 2];
                    int ab = Mid(a, bb), bc = Mid(bb, c), ca = Mid(c, a);
                    nt.AddRange(new[] { a, ab, ca, bb, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris.Clear(); tris.AddRange(nt);
            }
        }

        /// <summary>Top surface of the terrain strip: a height field over x in [x0,x1], z in [z0,z1], smooth normals.</summary>
        public static Mesh TerrainTop(Func<float, float, float> height, float x0, float x1, float z0, float z1, float step)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1, nz = Mathf.CeilToInt((z1 - z0) / step) + 1;
            var v = new Vector3[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + i * step, z = z0 + j * step;
                    v[j * nx + i] = new Vector3(x, height(x, z), z);
                }
            var t = new List<int>();
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = "TerrainTop", indexFormat = IndexFormat.UInt32, vertices = v, triangles = t.ToArray() };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Front cliff face of the terrain at z = <paramref name="z"/>, from the surface down to <paramref name="bottom"/>, rough and flat shaded.</summary>
        public static Mesh TerrainFront(Func<float, float> top, float x0, float x1, float z, float bottom, float step, int seed)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1;
            const int rows = 7;
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + i * step;
                    float yTop = top(x);
                    float k = r / (rows - 1f);
                    float y = Mathf.Lerp(yTop, bottom, k * k * 0.9f + k * 0.1f);
                    float jag = r == 0 ? 0f : Noise3(new Vector3(x * 0.9f, y * 0.9f, 0), seed) * 0.35f;
                    float xj = r == 0 ? 0f : Noise3(new Vector3(x * 1.3f, y, 5), seed) * step * 0.35f;
                    verts.Add(new Vector3(x + xj, y + (r == 0 ? 0 : jag * 0.4f), z - Mathf.Abs(jag)));
                }
            for (int r = 0; r < rows - 1; r++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = r * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    tris.AddRange(new[] { a, b, c, b, d, c });
                }
            return Flat(verts, tris, "TerrainFront");
        }

        /// <summary>
        /// Grass: one thin triangle per blade. uv0 = (height along blade, random), uv1 = root, colour.a = 1 on flowers.
        /// </summary>
        public static Mesh Grass(IReadOnlyList<Vector3> roots, IReadOnlyList<float> heights, IReadOnlyList<Color> flowers, int seed)
        {
            int n = roots.Count;
            var v = new Vector3[n * 3];
            var nrm = new Vector3[n * 3];
            var uv0 = new Vector2[n * 3];
            var uv1 = new Vector3[n * 3];
            var col = new Color[n * 3];
            var idx = new int[n * 3];
            for (int b = 0; b < n; b++)
            {
                Vector3 r = roots[b];
                float h = heights[b];
                float lean = Hash(b, 1, 0, seed) * 0.35f * h;
                float w = 0.035f + 0.02f * Hash(b, 2, 0, seed);
                float rnd = Hash(b, 3, 0, seed) * 0.5f + 0.5f;
                // Blade faces the camera (spans x); a tiny z offset keeps triangles from being edge-on.
                v[b * 3] = r + new Vector3(-w, 0, 0);
                v[b * 3 + 1] = r + new Vector3(w, 0, 0.01f);
                v[b * 3 + 2] = r + new Vector3(lean, h, 0);
                for (int k = 0; k < 3; k++)
                {
                    nrm[b * 3 + k] = Vector3.up;
                    uv1[b * 3 + k] = r;
                    col[b * 3 + k] = flowers[b];
                    idx[b * 3 + k] = b * 3 + k;
                }
                uv0[b * 3] = new Vector2(0, rnd); uv0[b * 3 + 1] = new Vector2(0, rnd); uv0[b * 3 + 2] = new Vector2(1, rnd);
            }
            var m = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32 };
            m.vertices = v; m.normals = nrm; m.SetUVs(0, uv0); m.SetUVs(1, uv1); m.colors = col; m.triangles = idx;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Water body: a top quad plus a front face that follows the basin floor.</summary>
        public static Mesh Water(float x0, float x1, float z0, float z1, float level, Func<float, float> floorAtFront, float step)
        {
            var verts = new List<Vector3> { new(x0, level, z0), new(x1, level, z0), new(x0, level, z1), new(x1, level, z1) };
            var tris = new List<int> { 0, 2, 1, 1, 2, 3 };
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1;
            int start = verts.Count;
            for (int i = 0; i < nx; i++)
            {
                float x = Mathf.Min(x1, x0 + i * step);
                verts.Add(new Vector3(x, level, z0));
                verts.Add(new Vector3(x, Mathf.Min(level, floorAtFront(x)), z0));
            }
            for (int i = 0; i < nx - 1; i++)
            {
                int a = start + i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.AddRange(new[] { a, c, b, c, d, b });
            }
            return Flat(verts, tris, "Water");
        }
    }
}
