using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    public static partial class ProcMesh
    {
        /// <summary>
        /// A fluted ruin column of the stone people that the hero stands on (R9's pillars, jefes-mecanicas.md): the same
        /// worn round plinth, entasis and smooth toon bands as <see cref="RuinColumn"/> (the Ruinas background), its shaft
        /// cut in <paramref name="flutes"/> shallow flutes, and its top flat at exactly <paramref name="height"/> so the
        /// standing line matches the collider. With <paramref name="capital"/>: a necking ring, a flared echinus and a
        /// square abacus slab (the top), one corner of which has broken off. Without: a broken drum, its rim chipped and
        /// one side bitten down by <paramref name="bite"/>. <paramref name="plinth"/> false: a loose drum (no base).
        /// Base at the origin; <paramref name="radius"/> is the shaft's radius. Deterministic for a seed.
        /// </summary>
        public static Mesh FlutedColumn(int seed, float height, float radius, bool plinth, bool capital, float bite, int flutes = 8)
        {
            int sides = Mathf.Max(6, flutes) * 2;
            var v = new List<Vector3>(); var t = new List<int>();
            float H01(int a, int b) => Mathf.Abs(Hash(a, b, seed, 131));
            // (y, radius factor, square, fluted, chip)
            var rings = new List<(float y, float r, bool sq, bool fl, bool chip)>();
            float y0 = 0f;
            if (plinth)
            {
                float pl = Mathf.Min(radius * 0.55f, height * 0.12f);
                rings.Add((-0.3f, 1.42f, false, false, false));
                rings.Add((pl * 0.5f, 1.4f, false, false, true));
                rings.Add((pl * 0.8f, 1.26f, false, false, false));
                rings.Add((pl, 1.18f, false, false, true));
                rings.Add((pl + radius * 0.18f, 1.14f, false, false, false)); // the torus moulding
                rings.Add((pl + radius * 0.3f, 1.0f, false, false, false));
                y0 = pl + radius * 0.3f;
            }
            else rings.Add((-0.05f, 1.0f, false, true, false));
            float shaftTop = capital ? height - radius * 0.95f : height;
            float Taper(float yy) => 1f - 0.12f * (yy / Mathf.Max(1f, height));
            int segs = Mathf.Clamp(Mathf.RoundToInt((shaftTop - y0) / (radius * 1.6f)), 1, 8);
            for (int s = 1; s <= segs; s++)
            {
                float yy = Mathf.Lerp(y0, shaftTop, s / (float)segs);
                rings.Add((yy, Taper(yy), false, true, s < segs && s % 2 == 1));
            }
            if (capital)
            {
                // necking, echinus (the flare) and the abacus: a square slab, its top the standing line
                float slab = radius * 0.42f;
                rings.Add((shaftTop + radius * 0.08f, Taper(shaftTop) * 0.96f, false, false, false));
                rings.Add((shaftTop + radius * 0.2f, Taper(shaftTop) * 1.02f, false, false, false));
                rings.Add((height - slab - radius * 0.08f, 1.22f, false, false, false));
                rings.Add((height - slab, 1.3f, false, false, false));
                rings.Add((height - slab, 1.36f, true, false, false));
                rings.Add((height, 1.36f, true, false, false));
            }
            int levels = rings.Count;
            float biteDir = H01(3, 0) * Mathf.PI * 2f;
            // the bite faces the camera's side a little more often than not (it has to read)
            biteDir = Mathf.Lerp(biteDir, -Mathf.PI * 0.5f, 0.5f);
            for (int j = 0; j < levels; j++)
            {
                var (y, rf, sq, fl, chip) = rings[j];
                bool top = j == levels - 1;
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                    float r = radius * rf;
                    if (fl && i % 2 == 1) r *= 0.86f; // a flute
                    if (sq) r /= Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))); // a square slab, one face to the camera
                    if (chip && H01(i * 17 + j, 4) < 0.18f) r *= 0.8f + 0.1f * H01(i, j + 5);
                    float yy = y;
                    float near = Mathf.Cos(a - biteDir);
                    if (top)
                    {
                        // the rim: chipped all round, and one side broken away (a corner of the slab, or a bite of the drum)
                        yy -= H01(i, 6) * radius * 0.08f;
                        if (near > 0.55f) { float k = (near - 0.55f) / 0.45f; yy -= bite * k; r *= 1f - 0.22f * k; }
                    }
                    else if (capital && sq && near > 0.6f)
                    {
                        float k = (near - 0.6f) / 0.4f; r *= 1f - 0.18f * k; // the broken corner runs down the slab's side
                    }
                    v.Add(new Vector3(Mathf.Cos(a) * r, yy, Mathf.Sin(a) * r));
                }
            }
            for (int j = 0; j < levels - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            // the top: flat at the standing line in the middle, falling to the chipped rim
            int ring = (levels - 1) * sides, tip = v.Count;
            v.Add(new Vector3(0f, height, 0f));
            for (int i = 0; i < sides; i++) t.AddRange(new[] { ring + i, tip, ring + (i + 1) % sides });
            var m = new Mesh { name = "FlutedColumn" + seed };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
