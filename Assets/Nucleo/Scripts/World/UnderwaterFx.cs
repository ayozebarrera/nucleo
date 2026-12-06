using System;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Bubbles and silt under the water (bajo-agua, 2026-12-05): what replaces the grey dust when the golem steps, lands,
    /// hits or is hit in a flooded room, and the few bubbles that leave his body now and then. Pixel quads in one mesh
    /// (one draw call), every position snapped to the game's pixels, colours from the biome's palette
    /// (<see cref="UnderwaterLook"/>). A bubble rises with a slight wobble, a little faster the bigger it is, and pops at
    /// the surface into two specks; a clump of silt spreads out slowly from where something hit the floor, rises a
    /// little and lingers, thinning in flat steps. Never round halos: bubbles are 1-3 pixel shapes, silt is ragged.
    /// </summary>
    public sealed class UnderwaterFx : MonoBehaviour
    {
        struct Bubble { public Vector3 p; public float vy, phase, age, life, popY, popT; public int size, col; public bool live; }
        struct Clump { public Vector3 p, v; public float age, life; public int w, h, shape, col; public bool live; }

        const int ClumpMax = 64;
        /// <summary>Quads per bubble (the 3-pixel ring is four, plus its glint) and per silt clump.</summary>
        const int BubbleQuads = 5, ClumpQuads = 3;

        UnderwaterLook look;
        Func<Vector3, float?> ceiling;
        Color[] bubbleCols = { Color.white }, siltCols = { Color.gray };
        Bubble[] bubbles = new Bubble[0];
        readonly Clump[] clumps = new Clump[ClumpMax];
        int nextB, nextC, salt;
        Mesh mesh; Material mat; float texel;
        Vector3[] verts; Color[] cols;
        /// <summary>Depth of the quads: in front of the rock's front face (RoomView.ZFront, -1.6), or the floor's lip hides
        /// what starts at its level.</summary>
        float z = -1.75f;

        /// <summary>Logs every kick (QA: -nucleoUnderLog).</summary>
        public static bool LogKicks = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoUnderLog") >= 0;

        /// <summary>The look in use (null or off: nothing is drawn and <see cref="Replace"/> lets every effect through).</summary>
        public UnderwaterLook Look => look;

        /// <summary>Sets up the mesh: <paramref name="pixel"/> is one low-res pixel at the play plane.</summary>
        public void Init(Shader shader, float pixel)
        {
            texel = pixel;
            mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            mesh = new Mesh { name = "UnderwaterFx" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A room's look (its biome's "underwater" block) and where the water ends above a point
        /// (<paramref name="waterCeiling"/>: world y of the surface or the rock over the water at a point in the water,
        /// null out of it). Clears what was alive.</summary>
        public void Configure(UnderwaterLook u, Func<Vector3, float?> waterCeiling)
        {
            look = u != null && u.on ? u : null;
            ceiling = waterCeiling;
            // the silt clumps die with the room in both cases: a clump left alive in a dry room read look.siltDrag (null)
            // and threw a NullReferenceException every frame until it aged out (tools/qa/rendimiento.sh, L8 -> F2)
            for (int i = 0; i < clumps.Length; i++) clumps[i].live = false;
            if (look == null) { bubbles = new Bubble[0]; Rebuild(); return; }
            bubbleCols = Colours(look.bubbleColors, Color.white);
            siltCols = Colours(look.siltColors, Color.gray);
            bubbles = new Bubble[Mathf.Clamp(look.bubbleMax, 8, 200)];
            nextB = nextC = 0;
            Rebuild();
        }

        static Color[] Colours(string[] hex, Color fallback)
        {
            if (hex == null || hex.Length == 0) return new[] { fallback.linear };
            var c = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++) c[i] = NucleoPalette.Hex(hex[i]).linear; // vertex colours are not converted
            return c;
        }

        /// <summary>True when <paramref name="world"/> is in water of a room that has the look.</summary>
        public bool Underwater(Vector3 world) => look != null && ceiling != null && ceiling(world).HasValue;

        /// <summary>Instead of an effect sheet (Fx.Play): under the water the grey dust ("dust-poof", "heavy-landing")
        /// becomes bubbles and silt and is not drawn (true); a "hit-spark" keeps its spark and adds bubbles (false).</summary>
        public bool Replace(string name, Vector3 at, float scale)
        {
            if (look == null || !Underwater(at)) return false;
            switch (name)
            {
                case "dust-poof": Kick(WaterKick.Dust, at, scale); return true;
                case "heavy-landing": Kick(WaterKick.Dust, at, scale * 1.6f); return true;
                case "hit-spark": Kick(WaterKick.Hit, at, scale); return false;
            }
            return false;
        }

        /// <summary>The water disturbed at <paramref name="at"/> (world; the floor point for steps, landings and dust):
        /// bubbles and silt by <see cref="UnderwaterRules"/>. Strength: landing speed (m/s) or a puff's scale.</summary>
        public void Kick(WaterKick kick, Vector3 at, float strength)
        {
            if (look == null) return;
            bool wet = Underwater(at + Vector3.up * 0.1f);
            float roll = H(salt++, 1);
            int nb = UnderwaterRules.Bubbles(look, kick, strength, roll, wet);
            int ns = UnderwaterRules.Silt(look, kick, strength, roll, wet);
            // how wide the bubbles leave: a hard landing wider than a step
            float spread = kick == WaterKick.Land ? 0.35f + 0.04f * Mathf.Min(strength, 12f)
                : kick == WaterKick.Dust ? 0.2f + 0.35f * Mathf.Clamp(strength, 0.2f, 2f) : 0.3f;
            for (int i = 0; i < nb; i++)
            {
                var p = at + new Vector3((H(salt, 10 + i) - 0.5f) * 2f * spread, 0.05f + 0.35f * H(salt, 30 + i), 0f);
                Spawn(p, i == 0 && kick != WaterKick.Step ? 3 : 0, 0.12f * H(salt, 50 + i) * (kick == WaterKick.Step ? 1f : 2.5f));
            }
            for (int i = 0; i < ns; i++) Silt(at, i, ns, kick == WaterKick.Step ? 0.4f : 1f);
            if (LogKicks) Debug.Log($"[Agua] {kick} at ({at.x:F1},{at.y:F1}) wet={wet} bubbles={nb} silt={ns}");
            salt++;
        }

        /// <summary>A few bubbles leaving the golem's body (the idle ones): from <paramref name="at"/>, one by one.</summary>
        public void Breathe(Vector3 at, int count)
        {
            for (int i = 0; i < count; i++)
                Spawn(at + new Vector3((H(salt, 70 + i) - 0.5f) * 0.3f, (H(salt, 80 + i) - 0.5f) * 0.25f, 0f), i == 0 && count > 2 ? 2 : 0, 0.18f * i + 0.1f * H(salt, 90 + i));
            salt++;
        }

        // A bubble: size 0 = by chance (mostly 1-2 pixels), else that size; it waits `delay` seconds before showing.
        void Spawn(Vector3 p, int size, float delay)
        {
            if (bubbles.Length == 0 || !(ceiling?.Invoke(p) is float top)) return;
            float h = H(salt, nextB + 200);
            int s = size > 0 ? size : h < 0.25f ? 1 : h < 0.7f ? 2 : 3;
            float rise = look.bubbleRise * (0.7f + 0.15f * s) * (1f + look.bubbleRiseSpread * (2f * H(salt, nextB + 300) - 1f));
            bubbles[nextB] = new Bubble
            {
                p = p, vy = Mathf.Max(0.1f, rise), phase = H(salt, nextB + 400) * 6.283f, age = -delay,
                life = look.bubbleLife, popY = top, popT = -1f, size = s, col = (int)(H(salt, nextB + 500) * 1000f), live = true,
            };
            nextB = (nextB + 1) % bubbles.Length;
        }

        // A clump of silt stirred off the floor at `at`: thrown out to one side, slowing, rising a little.
        void Silt(Vector3 at, int i, int n, float reach)
        {
            float side = (i % 2 == 0 ? 1f : -1f) * (0.35f + 0.65f * H(salt, 600 + i));
            clumps[nextC] = new Clump
            {
                p = at + new Vector3(side * 0.25f, 0.08f + 0.2f * H(salt, 610 + i), -0.01f * i),
                v = new Vector3(side * look.siltSpread * reach, (0.4f + 0.6f * H(salt, 620 + i)) * look.siltRise * 3f, 0f),
                age = -0.06f * H(salt, 630 + i), life = look.siltLife * (0.7f + 0.5f * H(salt, 640 + i)),
                w = 3 + (int)(H(salt, 650 + i) * 3.99f), h = 2 + (int)(H(salt, 660 + i) * 1.99f), shape = (int)(H(salt, 670 + i) * 2.99f),
                col = (int)(H(salt, 680 + i) * 1000f), live = true,
            };
            nextC = (nextC + 1) % clumps.Length;
        }

        float H(int i, int k) => Mathf.Abs(ProcMesh.Hash(i, k, 23, 911));

        void Rebuild()
        {
            if (mesh == null) return;
            int quads = bubbles.Length * BubbleQuads + ClumpMax * ClumpQuads;
            verts = new Vector3[quads * 4]; cols = new Color[quads * 4];
            var uv = new Vector2[quads * 4]; var tris = new int[quads * 6];
            for (int i = 0; i < quads; i++)
            {
                int b = i * 4, k = i * 6;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(0, 1); uv[b + 3] = new Vector2(1, 1);
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
            }
            mesh.Clear();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
        }

        int q;
        void Quad(Vector3 at, float w, float h, Color c)
        {
            int b = q * 4; q++;
            verts[b] = at; verts[b + 1] = at + new Vector3(w, 0, 0); verts[b + 2] = at + new Vector3(0, h, 0); verts[b + 3] = at + new Vector3(w, h, 0);
            cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = c;
        }

        Vector3 Snap(Vector3 p) => new(Mathf.Round(p.x / texel) * texel, Mathf.Round(p.y / texel) * texel, p.z);

        void Update()
        {
            if (mesh == null || verts == null || look == null) return;
            float dt = Time.deltaTime, px = texel;
            q = 0;
            for (int i = 0; i < bubbles.Length; i++)
            {
                ref var b = ref bubbles[i];
                if (!b.live) continue;
                b.age += dt;
                if (b.age < 0f) continue;
                if (b.popT >= 0f)
                {
                    // the pop: two specks thrown apart on the surface for a moment, then gone
                    b.popT += dt;
                    if (b.popT > 0.12f) { b.live = false; continue; }
                    var c0 = bubbleCols[bubbleCols.Length - 1]; c0.a = 1f;
                    var s0 = Snap(new Vector3(b.p.x, b.popY, z));
                    int spread = b.popT < 0.06f ? 1 : 2;
                    Quad(s0 + new Vector3(-spread * px - px, 0f, 0f), px, px, c0);
                    Quad(s0 + new Vector3(spread * px, 0f, 0f), px, px, c0);
                    continue;
                }
                if (b.age > b.life) { b.live = false; continue; }
                // rising, a little faster as it goes, wobbling side to side
                b.p.y += b.vy * (1f + 0.25f * Mathf.Min(1f, b.age)) * dt;
                float wob = look.bubbleWobble * (0.6f + 0.2f * b.size) * Mathf.Sin(b.age * look.bubbleWobbleHz * 6.283f + b.phase);
                var at = Snap(new Vector3(b.p.x + wob, b.p.y, z));
                if (at.y + b.size * px >= b.popY) { b.popT = 0f; continue; }
                var dark = bubbleCols[b.col % Mathf.Max(1, bubbleCols.Length - 1)];
                var glint = bubbleCols[bubbleCols.Length - 1];
                switch (b.size)
                {
                    case 1: Quad(at, px, px, b.col % 3 == 0 ? glint : dark); break;
                    case 2: Quad(at, px * 2f, px * 2f, dark); Quad(at + new Vector3(0f, px, 0f), px, px, glint); break;
                    default:
                        // a 3-pixel ring: four edge pixels round an empty middle, the glint on its upper left
                        Quad(at + new Vector3(px, 0f, 0f), px, px, dark);
                        Quad(at + new Vector3(px, px * 2f, 0f), px, px, dark);
                        Quad(at + new Vector3(0f, px, 0f), px, px, dark);
                        Quad(at + new Vector3(px * 2f, px, 0f), px, px, dark);
                        Quad(at + new Vector3(0f, px * 2f, 0f), px, px, glint);
                        break;
                }
            }
            for (int i = 0; i < clumps.Length; i++)
            {
                ref var c = ref clumps[i];
                if (!c.live) continue;
                c.age += dt;
                if (c.age < 0f) continue;
                if (c.age > c.life) { c.live = false; continue; }
                c.v *= 1f / (1f + look.siltDrag * dt);
                c.p += (c.v + new Vector3(0f, look.siltRise, 0f)) * dt;
                float k = c.age / c.life;
                // it swells by whole pixels as it spreads and thins in flat steps (never a smooth fade)
                int grow = k < 0.25f ? 0 : k < 0.6f ? 1 : 2;
                float alpha = k < 0.45f ? 1f : k < 0.75f ? 0.65f : 0.35f;
                var col = siltCols[c.col % siltCols.Length]; col.a = alpha;
                var at = Snap(new Vector3(c.p.x, c.p.y, z + 0.02f));
                float w = (c.w + grow) * px, h = (c.h + (grow > 1 ? 1 : 0)) * px;
                Quad(at, w, h, col);
                // a ragged clump: a smaller lump on top, off to one side, and a trailing pixel
                switch (c.shape)
                {
                    case 0: Quad(at + new Vector3(px, h, 0f), Mathf.Max(px, w - 2f * px), px, col); Quad(at + new Vector3(w, 0f, 0f), px, px, col); break;
                    case 1: Quad(at + new Vector3(0f, h, 0f), Mathf.Max(px, w - px), px, col); Quad(at + new Vector3(-px, px, 0f), px, px, col); break;
                    default: Quad(at + new Vector3(px * 2f, h, 0f), Mathf.Max(px, w - px), px, col); Quad(at + new Vector3(-px, 0f, 0f), px, Mathf.Max(px, h - px), col); break;
                }
            }
            // what is left of the pool stays empty
            for (int r = q * 4; r < verts.Length; r++) { verts[r] = Vector3.zero; cols[r] = Color.clear; }
            mesh.vertices = verts; mesh.colors = cols;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }
    }

    /// <summary>Specks hanging in the water of a room (bajo-agua): a few one-pixel motes drifting slowly up with a lazy
    /// sideways sway, each in its own column of water from the floor to the surface, coming back in at the bottom when
    /// they reach it. One mesh; count from the room's water cells (UnderwaterLook.motesPerCell, capped).</summary>
    public sealed class WaterMotes : MonoBehaviour
    {
        struct Mote { public float x, y0, y1, k, speed, phase; public int col, size; }
        Mote[] motes; Mesh mesh; Material mat; Vector3[] verts; Color[] cols; Color[] palette; float texel, rise, sway;
        const float Z = -0.9f;

        /// <summary>Builds the motes in the given columns of water (room space: x, bottom y, top y), one per entry.</summary>
        public void Init(Shader shader, float pixel, UnderwaterLook u, System.Collections.Generic.List<Vector3> columns, int seed)
        {
            texel = pixel; rise = u.moteRise; sway = u.moteSway;
            palette = new Color[Mathf.Max(1, u.moteColors.Length)];
            for (int i = 0; i < palette.Length; i++) palette[i] = (u.moteColors.Length > 0 ? NucleoPalette.Hex(u.moteColors[i]) : Color.white).linear;
            motes = new Mote[columns.Count];
            for (int i = 0; i < motes.Length; i++)
            {
                float h(int k) => Mathf.Abs(ProcMesh.Hash(i, k, 29, seed));
                var c = columns[i];
                motes[i] = new Mote { x = c.x, y0 = c.y, y1 = c.z, k = h(1), speed = rise * (0.5f + h(2)), phase = h(3) * 6.283f, col = i, size = h(4) < 0.15f ? 2 : 1 };
            }
            int n = motes.Length;
            verts = new Vector3[n * 4]; cols = new Color[n * 4];
            var uv = new Vector2[n * 4]; var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int b = i * 4, k = i * 6;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(0, 1); uv[b + 3] = new Vector2(1, 1);
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
                var c = palette[i % palette.Length];
                cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = c;
            }
            mesh = new Mesh { name = "WaterMotes" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            if (mesh == null) return;
            float t = Time.time;
            for (int i = 0; i < motes.Length; i++)
            {
                ref var m = ref motes[i];
                float span = Mathf.Max(0.5f, m.y1 - m.y0);
                float y = m.y0 + Mathf.Repeat(m.k * span + t * m.speed, span);
                float x = m.x + sway * (0.7f * Mathf.Sin(t * 0.35f + m.phase) + 0.3f * Mathf.Sin(t * 0.83f + m.phase * 2.1f));
                var p = transform.TransformPoint(new Vector3(x, y, Z));
                p.x = Mathf.Round(p.x / texel) * texel; p.y = Mathf.Round(p.y / texel) * texel;
                float s = m.size * texel;
                int b = i * 4;
                verts[b] = p; verts[b + 1] = p + new Vector3(s, 0, 0); verts[b + 2] = p + new Vector3(0, s, 0); verts[b + 3] = p + new Vector3(s, s, 0);
                // they blink out near the surface and the floor, so none sits on either line
                float edge = Mathf.Min(y - m.y0, m.y1 - y);
                var c = palette[m.col % palette.Length]; c.a = edge < 0.25f ? 0f : edge < 0.6f ? 0.5f : 1f;
                cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = c;
            }
            mesh.vertices = verts; mesh.colors = cols;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }
    }
}
