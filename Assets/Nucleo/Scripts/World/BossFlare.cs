using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The burst of light on a boss's death (audit row 6 with the developer's 2026-12-05 feedback: the old explosion's
    /// punch, kept with the new material debris). Beams of light break out through the body, then a jagged star in three
    /// hard palette tones (outer, mid, core: the material's <c>flare</c>) bursts out of it in a few frames, holds, and
    /// breaks apart piece by piece while rays are flung out. Uneven spikes and angles, whole on/off steps: never a ring,
    /// a smooth disc or a fade. One mesh of vertex-coloured triangles, snapped to the game pixel; numbers in
    /// fx-materiales.json <c>bossFlare</c>, geometry in <see cref="BossFlareShape"/>.
    /// </summary>
    public sealed class BossFlare : MonoBehaviour
    {
        FxBossFlareDef d;
        Color[] col; // outer, mid, core (linear)
        float t, R, texel, total;
        int seed;
        float[] radii, angles;
        Mesh mesh; Material mat;
        readonly List<Vector3> v = new(); readonly List<Color> c = new(); readonly List<int> tri = new(); readonly List<Vector2> uv = new();
        static readonly float[] Layer = { 1f, 0.64f, 0.34f };

        /// <summary>Bursts at <paramref name="at"/> (world, its z the flare's plane) in the three palette
        /// <paramref name="flare"/> colours; <paramref name="scale"/> sizes it to the boss (1 = burstSpread 2.2).</summary>
        public static BossFlare Spawn(FxBossFlareDef def, string[] flare, Vector3 at, float scale, float pixel, Shader shader, int seed)
        {
            if (def == null || shader == null) return null;
            var go = new GameObject("BossFlare");
            go.transform.position = new Vector3(Mathf.Round(at.x / pixel) * pixel, Mathf.Round(at.y / pixel) * pixel, at.z);
            var f = go.AddComponent<BossFlare>();
            f.d = def; f.seed = seed; f.texel = pixel; f.R = def.radius * Mathf.Clamp(scale, 0.6f, 1.6f);
            var hex = flare != null && flare.Length >= 3 ? flare : new FxDeathDef().flare;
            f.col = new[] { NucleoPalette.Hex(hex[0]).linear, NucleoPalette.Hex(hex[1]).linear, NucleoPalette.Hex(hex[2]).linear };
            int n = Mathf.Max(3, def.spikes) * 2;
            f.radii = new float[n]; f.angles = new float[n];
            BossFlareShape.Star(def, seed, f.radii, f.angles);
            f.total = BossFlareShape.Total(def);
            f.mesh = new Mesh { name = "BossFlare" };
            f.mesh.MarkDynamic();
            f.mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            f.mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            go.AddComponent<MeshFilter>().sharedMesh = f.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = f.mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.Build();
            return f;
        }

        Vector3 Snap(Vector2 p) => new(Mathf.Round(p.x / texel) * texel, Mathf.Round(p.y / texel) * texel, 0f);

        void Tri(Vector2 a, Vector2 b, Vector2 e, Color k)
        {
            int i = v.Count;
            v.Add(Snap(a)); v.Add(Snap(b)); v.Add(Snap(e));
            c.Add(k); c.Add(k); c.Add(k);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
        }

        void Quad(Vector2 a, Vector2 b, float w, Color k)
        {
            var n = Vector2.Perpendicular((b - a).normalized) * w * 0.5f;
            Tri(a - n, a + n, b + n, k); Tri(a - n, b + n, b - n, k);
        }

        static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a) * 0.9f);

        void Build()
        {
            v.Clear(); c.Clear(); tri.Clear();
            // beams of light breaking out through the body: narrow wedges, each its own angle, length and end
            for (int b = 0; b < d.beams; b++)
            {
                float h1 = BossFlareShape.H(b, 20, seed), h2 = BossFlareShape.H(b, 21, seed), h3 = BossFlareShape.H(b, 22, seed);
                if (t > d.beamLife * (0.65f + 0.35f * h3)) continue;
                float a = Mathf.PI * 2f * h1, w = d.beamWidth * (0.5f + h2);
                float len = R * d.beamLength * (0.6f + 0.6f * h2) * Mathf.Clamp01(t / Mathf.Max(0.001f, d.grow * 1.4f) + 0.15f);
                Tri(Vector2.zero, Dir(a - w) * len, Dir(a + w) * len, col[b % 2 == 0 ? 0 : 1]);
            }
            // the jagged star, outer to core, each fan triangle going out at its own moment
            float s = R * BossFlareShape.Size(d, t);
            int n = radii.Length;
            for (int l = 0; l < 3; l++)
                for (int j = 0; j < n; j++)
                {
                    if (t >= BossFlareShape.PieceOff(d, l, j, seed)) continue;
                    int k = (j + 1) % n;
                    float rl = s * Layer[l];
                    Tri(Vector2.zero, Dir(angles[j]) * radii[j] * rl, Dir(angles[k] + (k == 0 ? Mathf.PI * 2f : 0f)) * radii[k] * rl, col[l]);
                }
            // rays flung out: thin streaks, uneven angles and speeds, blinking out over their last third
            for (int r = 0; r < d.rays; r++)
            {
                float h1 = BossFlareShape.H(r, 30, seed), h2 = BossFlareShape.H(r, 31, seed), h3 = BossFlareShape.H(r, 32, seed);
                float life = d.rayLife * (0.6f + 0.4f * h3);
                if (t >= life || (t > life * 0.66f && ((int)(t * 30f) + r) % 2 == 0)) continue;
                var dir = Dir(Mathf.PI * 2f * h1);
                float r0 = R * 0.3f + d.raySpeed * (0.6f + 0.6f * h2) * t;
                float len = d.rayLength * (0.5f + h3);
                Quad(dir * r0, dir * (r0 + len), texel * d.rayWidth, col[r % 3 == 0 ? 2 : 1]);
            }
            mesh.Clear();
            while (uv.Count < v.Count) uv.Add(Vector2.zero);
            if (uv.Count > v.Count) uv.RemoveRange(v.Count, uv.Count - v.Count);
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(30f, 30f, 1f));
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= total) { Destroy(gameObject); return; }
            Build();
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (mat != null) Destroy(mat);
        }
    }
}
