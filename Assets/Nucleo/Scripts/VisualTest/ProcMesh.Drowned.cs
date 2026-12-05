using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    public static partial class ProcMesh
    {
        /// <summary>
        /// The rib of a stone arch (Aguas muertas' drowned halls of the giant, arte-zonas 2026-12-05): a half ring of worn
        /// stone from one springing point (x = -<paramref name="span"/>/2, y = 0) over to the other, its section a rounded
        /// eight-sided block (wider in z than tall, never a square bar), a little noise on the section so the toon ramp
        /// breaks it into a few worn bands, and a slight sag. With <paramref name="reach"/> &lt; 1 the rib stops part
        /// of the way over (a broken arch) and ends in a jagged stump. Origin at the left springing; smooth normals;
        /// deterministic for a seed.
        /// </summary>
        public static Mesh ArchRib(int seed, float span, float thickness, float reach = 1f)
        {
            const int sides = 8;
            float r = span * 0.5f;
            int segs = Mathf.Max(6, Mathf.CeilToInt(18 * Mathf.Clamp01(reach)));
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= segs; j++)
            {
                float u = j / (float)segs * Mathf.Clamp01(reach);
                float a = Mathf.PI * (1f - u);
                // the arch rises a little above a half circle (a slightly pointed crown reads as built, not carved)
                var c = new Vector3(r + Mathf.Cos(a) * r, Mathf.Sin(a) * r * 1.08f - 0.04f * span * Mathf.Sin(a * 2f) * Hash(seed, 1, 120, 1), 0f);
                var nrm = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                // thicker at the springing, the stump of a broken end ragged
                float th = thickness * (1f + 0.25f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 3f));
                bool end = reach < 1f && j == segs;
                for (int i = 0; i < sides; i++)
                {
                    float b = (i + 0.5f) / sides * Mathf.PI * 2f;
                    float n = 1f + 0.14f * Noise3(new Vector3(j * 0.6f, i * 0.9f, seed * 0.11f), seed);
                    if (end) n *= 0.55f + 0.4f * Mathf.Abs(Hash(seed, i, 121, 2));
                    v.Add(c + (nrm * Mathf.Cos(b) * 0.75f + Vector3.forward * Mathf.Sin(b) * 0.65f) * th * n);
                }
            }
            for (int j = 0; j < segs; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a0 = j * sides + i, b0 = j * sides + (i + 1) % sides, c0 = a0 + sides, d0 = b0 + sides;
                    t.AddRange(new[] { a0, b0, c0, b0, d0, c0 });
                }
            // caps: the springing buried in the column's top, the broken end a low cone of rough stone
            for (int cap = 0; cap < 2; cap++)
            {
                int ring = cap == 0 ? 0 : segs * sides, centre = v.Count;
                var mid = Vector3.zero;
                for (int i = 0; i < sides; i++) mid += v[ring + i];
                mid /= sides;
                if (cap == 1) mid += (v[ring] - v[ring - sides]).normalized * thickness * 0.25f;
                v.Add(mid);
                for (int i = 0; i < sides; i++)
                    if (cap == 0) t.AddRange(new[] { ring + i, centre, ring + (i + 1) % sides });
                    else t.AddRange(new[] { ring + (i + 1) % sides, centre, ring + i });
            }
            var m = new Mesh { name = "ArchRib" + seed };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
