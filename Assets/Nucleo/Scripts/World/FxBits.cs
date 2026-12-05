using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// A burst of small pixel bits of a material (audit rows 6 and 7, fx-materiales.json): grit, embers, leaves, crystal
    /// shards, drops, silt, bubbles. Each bit is a w x h game-pixel rectangle of one palette colour (opaque: palette
    /// exact), thrown with its own speed and direction, pulled by its gravity (negative rises), slowed by drag, swaying
    /// if it flutters, bouncing on the floor or vanishing into the water, and blinking out (whole steps, never a fade or
    /// a shrink). One mesh, one draw call; at most <see cref="MaxBits"/> bits per burst.
    /// </summary>
    public sealed class FxBits : MonoBehaviour
    {
        /// <summary>Upper bound on bits per burst (modest particle counts).</summary>
        public const int MaxBits = 72;

        struct Bit { public Vector3 p, v; public float life, phase, flutter, g, drag, bounce; public Color c; public int w, h; public bool dead, rest; }

        Bit[] bits; Mesh mesh; Material mat; float t, texel, end, floorY = float.NaN, killBelow = float.NaN;
        Vector3[] verts; Color[] cols;

        /// <summary>Throws the bits of <paramref name="defs"/> from <paramref name="at"/> (world; spread over
        /// <paramref name="extents"/>). <paramref name="amount"/> scales the counts, <paramref name="power"/> the speeds;
        /// <paramref name="away"/> (±1, 0 both) leans them to one side. They rest on <paramref name="floor"/> and vanish
        /// when they fall below <paramref name="water"/> (NaN: none). <paramref name="pixel"/> is one game pixel.</summary>
        public static FxBits Spawn(FxBitsDef[] defs, Vector3 at, Vector2 extents, float amount, float power, float away,
            float floor, float water, float pixel, Shader shader, int seed)
        {
            if (defs == null || defs.Length == 0 || shader == null) return null;
            int n = 0;
            foreach (var d in defs) if (d != null && d.colors != null && d.colors.Length > 0) n += Count(d, amount);
            n = Mathf.Min(n, MaxBits);
            if (n <= 0) return null;
            var go = new GameObject("Fx_bits");
            var b = go.AddComponent<FxBits>();
            b.Begin(defs, n, at, extents, amount, power, away, floor, water, pixel, shader, seed);
            return b;
        }

        static int Count(FxBitsDef d, float amount) => d.count <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(d.count * amount));

        static float H(int i, int k, int s) => Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(i, k, 0, s));

        void Begin(FxBitsDef[] defs, int n, Vector3 at, Vector2 ext, float amount, float power, float away, float floor, float water, float pixel, Shader shader, int seed)
        {
            texel = pixel; floorY = floor; killBelow = water;
            bits = new Bit[n];
            int i = 0;
            foreach (var d in defs)
            {
                if (d == null || d.colors == null || d.colors.Length == 0) continue;
                int c = Count(d, amount);
                for (int j = 0; j < c && i < n; j++, i++)
                {
                    float h1 = H(i, 1, seed), h2 = H(i, 2, seed), h3 = H(i, 3, seed), h4 = H(i, 4, seed);
                    // direction: a fan, up-biased by d.up, leaning to `away` when given; never an even ring
                    float side = away != 0f ? (h1 < 0.8f ? away : -away) : (h1 < 0.5f ? -1f : 1f);
                    float ang = Mathf.Lerp(0.08f, 1.4f, Mathf.Clamp01(d.up * 0.7f + h2 * 0.6f - 0.15f));
                    var dir = new Vector3(side * Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                    float speed = d.speed * power * (0.45f + 0.75f * h3);
                    int jw = d.sizeJitter > 0 ? Mathf.FloorToInt(h4 * (d.sizeJitter + 1)) : 0;
                    bits[i] = new Bit
                    {
                        p = at + new Vector3((h2 * 2f - 1f) * ext.x, (h3 * 2f - 1f) * ext.y, -0.02f * h1),
                        v = dir * speed,
                        life = d.life * (0.7f + 0.3f * h4),
                        phase = h1 * 6.283f,
                        flutter = d.flutter * (0.6f + 0.6f * h2),
                        g = d.gravity, drag = d.drag, bounce = d.bounce,
                        c = NucleoPalette.Hex(d.colors[(i + seed) % d.colors.Length]).linear, // vertex colours: linear
                        w = Mathf.Max(1, d.w + (d.w >= d.h ? jw : 0)),
                        h = Mathf.Max(1, d.h + (d.h > d.w ? jw : 0)),
                    };
                    end = Mathf.Max(end, bits[i].life);
                }
            }
            verts = new Vector3[n * 4]; cols = new Color[n * 4];
            var uv = new Vector2[n * 4]; var tris = new int[n * 6];
            for (int k = 0; k < n; k++)
            {
                int b = k * 4, q = k * 6;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(0, 1); uv[b + 3] = new Vector2(1, 1);
                tris[q] = b; tris[q + 1] = b + 2; tris[q + 2] = b + 1; tris[q + 3] = b + 1; tris[q + 4] = b + 2; tris[q + 5] = b + 3;
            }
            mesh = new Mesh { name = "FxBits" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            mesh.bounds = new Bounds(at, new Vector3(16f, 16f, 2f)); // they move every frame: generous fixed bounds
            mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Refresh(0f);
        }

        void Refresh(float dt)
        {
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i];
                if (!b.dead && !b.rest)
                {
                    b.v.y -= b.g * dt;
                    b.v *= 1f - Mathf.Min(1f, b.drag * dt);
                    var step = b.v * dt;
                    if (b.flutter > 0f) step.x += Mathf.Sin(t * 7f + b.phase) * b.flutter * dt;
                    b.p += step;
                    if (!float.IsNaN(killBelow) && b.v.y < 0f && b.p.y < killBelow) b.dead = true; // into the water
                    else if (!float.IsNaN(floorY) && b.p.y < floorY && b.v.y < 0f)
                    {
                        b.p.y = floorY;
                        if (b.bounce > 0f && -b.v.y > 1.2f) { b.v.y = -b.v.y * b.bounce; b.v.x *= 0.55f; }
                        else b.rest = b.g > 0f; // grit settles on the floor; rising things keep going
                        if (b.rest) b.v = Vector3.zero;
                    }
                }
                float k = t / b.life;
                // the last third blinks: whole on/off steps that thin out, never a fade or a shrink
                bool on = !b.dead && k < 1f && (k < 0.66f || ((int)(t * 20f + i) % 2) == 0);
                var p = b.p;
                p.x = Mathf.Round(p.x / texel) * texel; p.y = Mathf.Round(p.y / texel) * texel;
                float w = on ? b.w * texel : 0f, h = on ? b.h * texel : 0f;
                int q = i * 4;
                verts[q] = p; verts[q + 1] = p + new Vector3(w, 0, 0); verts[q + 2] = p + new Vector3(0, h, 0); verts[q + 3] = p + new Vector3(w, h, 0);
                cols[q] = cols[q + 1] = cols[q + 2] = cols[q + 3] = b.c;
            }
            mesh.vertices = verts; mesh.colors = cols;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (t >= end) { Destroy(gameObject); return; }
            Refresh(dt);
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (mat != null) Destroy(mat);
        }
    }
}
