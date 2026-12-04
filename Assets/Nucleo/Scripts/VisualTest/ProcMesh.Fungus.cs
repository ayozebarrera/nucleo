using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    public static partial class ProcMesh
    {
        /// <summary>
        /// A giant glowing mushroom of the Sima (salas-flojas-6; it replaces the cone-and-cylinder models that read as
        /// primitives): a curved stem that thickens into a flared foot, a domed cap with a wavy, drooping rim, gills
        /// under the cap (radial ridges, flat shaded so the toon ramp draws them as stripes) and a few raised spots on
        /// the cap. Four submeshes: 0 the cap's top, 1 the stem (both smooth), 2 the gills, 3 the spots, so the cap can
        /// be a calm toon ramp while the stem, gills and spots glow. Base at the origin, about <paramref name="height"/> tall. Kept
        /// a little shallow in z like the other background shapes. Deterministic for a seed.
        /// </summary>
        public static Mesh Mushroom(int seed, float height)
        {
            float H(int a, int b) => Mathf.Abs(Hash(a, b, seed, 131));
            float capR = height * (0.3f + 0.12f * H(1, 0));
            float capH = capR * (0.42f + 0.3f * H(2, 0));
            float stemH = height - capH * 0.75f;            // where the cap sits
            float stemTop = stemH + capH * StemIntoCap;            // the stem runs on well inside the cap (no gap under it)
            float collarY = stemH - capH * 0.5f;                    // the ring just under the gills
            float rs = capR * (0.15f + 0.06f * H(3, 0));
            float bend = height * 0.14f * Hash(4, 0, seed, 131);
            float tilt = Mathf.Atan2(2f * bend, stemH) * Mathf.Rad2Deg * 0.8f + 6f * Hash(5, 0, seed, 131);
            int lobes = 5 + (int)(H(6, 0) * 3f);
            float phase = H(7, 0) * Mathf.PI * 2f;
            const int sides = 16;

            // ---- body: stem then cap top, smooth (one vertex list, two submeshes)
            var bv = new List<Vector3>(); var bt = new List<int>(); var stemT = new List<int>();
            const int stemRings = 15;
            for (int j = 0; j < stemRings; j++)
            {
                float u = j / (stemRings - 1f);
                float y = stemTop * u - (j == 0 ? height * 0.05f : 0f);
                float r = rs * (1f + 1.1f * Mathf.Pow(1f - u, 3f)) * (1f + 0.12f * Mathf.Sin(u * 9f + phase) * (1f - u));
                // a collar where the stem meets the gills, and a neck that flares into the cap
                float dc = (y - collarY) / (capH * 0.3f);
                r *= 1f + CollarFlare * Mathf.Exp(-dc * dc) + 0.7f * Mathf.Pow(Mathf.Clamp01((y - collarY) / (stemTop - collarY)), 2f);
                float cx = bend * Mathf.Min(1f, y / stemH) * Mathf.Min(1f, y / stemH);
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    float rr = r * (1f + 0.1f * Noise3(new Vector3(i * 0.7f, j * 0.8f, seed * 0.11f), seed));
                    bv.Add(new Vector3(cx + Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr * FungusDepth));
                }
            }
            var stemAxis = new List<Vector3>();
            for (int j = 0; j < stemRings; j++) { float u = j / (stemRings - 1f); float yy = stemTop * u, w = Mathf.Min(1f, yy / stemH); stemAxis.Add(new Vector3(bend * w * w, yy, 0f)); }
            for (int j = 0; j < stemRings - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    TriOut(bv, stemT, a, c, b, stemAxis[j]); TriOut(bv, stemT, b, c, d, stemAxis[j]);
                }

            // the cap in its own frame (centre of the rim plane at the origin), then tilted and set on the stem's top
            var capRot = Quaternion.Euler(0f, 0f, -tilt);
            var capAt = new Vector3(bend, stemH - capH * 0.12f, 0f);
            Vector3 Cap(Vector3 p) { p = capRot * p; p.z *= FungusDepth; return capAt + p; }
            float RimR(float a) => capR * (1f + 0.11f * Mathf.Sin(lobes * a + phase) + 0.05f * Mathf.Sin(lobes * 2.3f * a + phase * 1.7f));
            float RimY(float a) => -capH * (0.16f + 0.08f * Mathf.Sin(lobes * a + phase + 1.3f));
            // (t: 0 rim .. 1 crown; r factor, y factor of capH); the second ring bulges past the rim: an overhang
            var prof = new (float r, float y)[] { (1f, 0f), (1.04f, 0.18f), (0.96f, 0.45f), (0.8f, 0.7f), (0.56f, 0.9f), (0.28f, 1f) };
            int capBase = bv.Count;
            var capCentre = Cap(new Vector3(0f, capH * 0.2f, 0f));
            for (int k = 0; k < prof.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    float fade = 1f - k / (float)prof.Length;
                    float r = Mathf.Lerp(capR, RimR(a), fade) * prof[k].r;
                    float y = k == 0 ? RimY(a) : capH * prof[k].y + RimY(a) * 0.4f * fade;
                    bv.Add(Cap(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)));
                }
            int apex = bv.Count;
            bv.Add(Cap(new Vector3(capR * 0.04f * Hash(8, 0, seed, 131), capH * 1.04f, 0f)));
            for (int k = 0; k < prof.Length - 1; k++)
                for (int i = 0; i < sides; i++)
                {
                    int a = capBase + k * sides + i, b = capBase + k * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    TriOut(bv, bt, a, c, b, capCentre); TriOut(bv, bt, b, c, d, capCentre);
                }
            int last = capBase + (prof.Length - 1) * sides;
            for (int i = 0; i < sides; i++) TriOut(bv, bt, last + i, apex, last + (i + 1) % sides, capCentre);
            var body = new Mesh { name = "MushroomBody" + seed };
            body.SetVertices(bv); body.subMeshCount = 2; body.SetTriangles(bt, 0); body.SetTriangles(stemT, 1);
            body.RecalculateNormals();

            // ---- gills: radial ridges from the rim in to the stem, every other one raised, facing down
            var gv = new List<Vector3>(); var gt = new List<int>();
            const int gills = 40;
            var below = Cap(new Vector3(0f, -capH * 2f, 0f));
            for (int i = 0; i < gills; i++)
            {
                float a0 = i / (float)gills * Mathf.PI * 2f, a1 = (i + 1) / (float)gills * Mathf.PI * 2f, am = (a0 + a1) * 0.5f;
                float lift = (i % 2 == 0 ? 0.1f : 0.02f) * capH;
                Vector3 Rim(float a, float up) { float r = RimR(a) * 0.97f; return Cap(new Vector3(Mathf.Cos(a) * r, RimY(a) + up, Mathf.Sin(a) * r)); }
                Vector3 Inner(float a) { float r = rs * 1.25f; return Cap(new Vector3(Mathf.Cos(a) * r, capH * 0.12f, Mathf.Sin(a) * r)); }
                int b = gv.Count;
                gv.Add(Rim(a0, 0f)); gv.Add(Rim(am, lift)); gv.Add(Rim(a1, 0f)); gv.Add(Inner(a0)); gv.Add(Inner(a1));
                // two slopes of the ridge, from the rim to the stem
                TriDir(gv, gt, b, b + 1, b + 3, below - gv[b + 1]);
                TriDir(gv, gt, b + 1, b + 4, b + 3, below - gv[b + 1]);
                TriDir(gv, gt, b + 1, b + 2, b + 4, below - gv[b + 1]);
            }
            var gillMesh = Flat(gv, gt, "MushroomGills" + seed);

            // ---- spots: small raised discs on the cap, mostly on the side that faces the camera (-z)
            var sv = new List<Vector3>(); var st = new List<int>();
            int spots = 6 + (int)(H(9, 0) * 5f);
            for (int s = 0; s < spots; s++)
            {
                float a = Mathf.PI * (1.05f + 0.9f * H(s, 10)) + (H(s, 11) < 0.25f ? Mathf.PI : 0f);
                int k = 1 + (int)(H(s, 12) * 3.5f);
                float r = Mathf.Lerp(capR, RimR(a), 1f - k / (float)prof.Length) * prof[k].r;
                var local = new Vector3(Mathf.Cos(a) * r, capH * prof[k].y, Mathf.Sin(a) * r);
                var n = (capRot * new Vector3(local.x / capR, local.y / capH * 0.8f, local.z / capR)).normalized;
                var c = Cap(local) + n * capR * 0.03f;
                var tu = Vector3.Cross(n, Vector3.up); if (tu.sqrMagnitude < 1e-4f) tu = Vector3.right; tu.Normalize();
                var tv = Vector3.Cross(n, tu);
                float sr = capR * (0.06f + 0.07f * H(s, 13));
                int b = sv.Count;
                sv.Add(c + n * capR * 0.015f);
                for (int q = 0; q < 6; q++)
                {
                    float qa = q / 6f * Mathf.PI * 2f;
                    sv.Add(c + (tu * Mathf.Cos(qa) + tv * Mathf.Sin(qa) * 0.8f) * sr);
                }
                for (int q = 0; q < 6; q++) TriDir(sv, st, b, b + 1 + q, b + 1 + (q + 1) % 6, n);
            }
            var spotMesh = Flat(sv, st, "MushroomSpots" + seed);

            var m = new Mesh { name = "Mushroom" + seed };
            m.CombineMeshes(new[]
            {
                new CombineInstance { mesh = body, subMeshIndex = 0, transform = Matrix4x4.identity },
                new CombineInstance { mesh = body, subMeshIndex = 1, transform = Matrix4x4.identity },
                new CombineInstance { mesh = gillMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = spotMesh, transform = Matrix4x4.identity },
            }, false, false);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>How much of its modelled depth (z) a giant mushroom keeps (see <see cref="CrownDepthKept"/>).</summary>
        const float FungusDepth = 0.7f;

        /// <summary>How far the stem runs on inside the cap (share of the cap's height) and how much the collar under the
        /// gills swells the stem (salas-flojas-6: the caps read as floating over a dark gap).</summary>
        const float StemIntoCap = 0.45f, CollarFlare = 0.45f;

        // A triangle wound so its face looks away from <paramref name="inside"/>.
        static void TriOut(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 inside)
        {
            var ctr = (v[a] + v[b] + v[c]) / 3f;
            TriDir(v, t, a, b, c, ctr - inside);
        }

        // A triangle wound so its face looks along <paramref name="dir"/>.
        static void TriDir(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 dir)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), dir) < 0f) t.AddRange(new[] { a, c, b });
            else t.AddRange(new[] { a, b, c });
        }
    }
}
