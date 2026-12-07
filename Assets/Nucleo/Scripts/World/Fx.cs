using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Metadata of one packed effect sheet (tools/art/fx_sheets.py).</summary>
    [Serializable]
    public sealed class FxMeta
    {
        /// <summary>Effect name.</summary>
        public string name;
        /// <summary>Frame size in sheet pixels, grid columns, frame count, playback rate.</summary>
        public int frameW, frameH, columns, count;
        /// <summary>Frames per second.</summary>
        public float fps;
        /// <summary>Pivot in frame pixels from the top-left (where the effect is anchored: e.g. the impact point on the ground).</summary>
        public float pivotX, pivotY;
    }

    /// <summary>Plays pixel effect sheets (pixelfx, MIT) as world quads at the game's pixel scale (one sheet pixel =
    /// one low-res pixel at the play plane), anchored at their pivot. The shared dust and spark sheets take the zone's
    /// material (audit row 7, Data/Resources/fx-materiales.json): recoloured with its palette ramp and thrown with its
    /// bits (ash and embers in the forge, leaves in the forest, crystal shards in the lakes, grit in the ruins...).</summary>
    public sealed class Fx : MonoBehaviour
    {
        readonly Dictionary<string, (Texture2D tex, FxMeta meta)> sheets = new();
        Shader shader;
        float texel;
        static Mesh quad;

        /// <summary>Loads the sheets; <paramref name="worldPerPixel"/> is the size of a low-res pixel at the play plane.</summary>
        public void Init(Shader spriteShader, Texture2D[] textures, TextAsset[] metas, float worldPerPixel)
        {
            shader = spriteShader; texel = worldPerPixel;
            foreach (var m in metas)
            {
                if (m == null) continue;
                var meta = JsonUtility.FromJson<FxMeta>(m.text);
                var tex = Array.Find(textures, t => t != null && t.name == meta.name);
                if (tex != null) sheets[meta.name] = (tex, meta);
            }
            if (quad == null)
            {
                quad = new Mesh { name = "FxQuad" };
                quad.vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            }
        }

        /// <summary>Bubbles and silt in flooded rooms (bajo-agua): when set, dust played under the water is replaced.</summary>
        public UnderwaterFx Under;

        /// <summary>Per-material effect settings (fx-materiales.json).</summary>
        public FxMaterialsConfig Materials { get; private set; } = FxMaterialsConfig.FromJson(null);
        /// <summary>The material of the zone being played (null: the sheets keep their own colours).</summary>
        public FxMaterialDef Zone { get; private set; }
        /// <summary>Id of <see cref="Zone"/>.</summary>
        public string ZoneMaterial => Zone?.id ?? "";
        int salt;

        /// <summary>Loads the per-material settings (fx-materiales.json text).</summary>
        public void LoadMaterials(string json)
        {
            Materials = FxMaterialsConfig.FromJson(json);
            foreach (var e in Materials.Validate()) Debug.LogWarning("[Fx] fx-materiales.json: " + e);
        }

        /// <summary>The zone's biome changed: its material colours the shared sheets from now on.</summary>
        public void SetBiome(string biome)
        {
            Zone = Materials.ForBiome(biome);
            Debug.Log($"[Fx] biome {biome} -> material {ZoneMaterial}");
        }

        /// <summary>The pixel sprite shader the effects use (other pixel-quad effects share it: RoomLife's debris).</summary>
        public Shader SpriteShader => shader;
        /// <summary>One low-res pixel at the play plane (world units).</summary>
        public float Texel => texel;

        /// <summary>Planet-light motes rising out of <paramref name="area"/> (world): cleansing, sized to the area.
        /// <paramref name="rise"/> scales their speed and <paramref name="life"/> their lifetime (ash: slow and long).</summary>
        public void Motes(Bounds area, int count, Color[] palette, float z = -1.2f, int seed = 0, float rise = 1f, float life = 1f) =>
            FxMotes.Spawn(area, count, palette, z, texel, shader, seed, rise, life);

        /// <summary>Plays an effect anchored at <paramref name="at"/> (world). <paramref name="scale"/> multiplies the
        /// pixel size (1 = pixel exact; keep 0.5/1/2 to stay on the grid); <paramref name="flip"/> mirrors it.
        /// <paramref name="speed"/> multiplies the sheet's frame rate; <paramref name="frames"/> &gt; 0 plays only the first
        /// frames of the sheet, fading the last few out (keeps just the punchy start of a long sheet).
        /// <paramref name="ownColours"/> keeps the sheet's own colours and skips the zone material (the boss's lilac
        /// explosion).</summary>
        public void Play(string name, Vector3 at, float scale = 1f, bool flip = false, float z = -1.0f, float speed = 1f, int frames = -1, bool ownColours = false)
        {
            // under the water the dust becomes bubbles and silt (bajo-agua), for every caller
            if (Under != null && Under.Replace(name, at, scale)) return;
            if (!sheets.TryGetValue(name, out var s)) return;
            var go = new GameObject("Fx_" + name);
            var p = go.AddComponent<FxPlayback>();
            p.Begin(s.tex, s.meta, shader, quad, new Vector3(at.x, at.y, z), texel * scale, flip, speed, frames);
            if (ownColours) return;
            var sheet = Materials.Sheet(name);
            var ramp = FxMaterialsConfig.RampFor(Zone, sheet);
            if (ramp != null) p.Ramp(ramp, sheet.lo, sheet.hi);
            // the material's bits with it: dust settles on the ground it came from; sparks fly off the hit
            if (Zone != null && sheet != null && !string.IsNullOrEmpty(sheet.bits))
            {
                bool dust = sheet.bits == "dust";
                var defs = dust ? Zone.dustBits : Zone.sparkBits;
                float k = Mathf.Clamp(scale, 0.4f, 2.2f);
                Bits(defs, new Vector3(at.x, at.y + (dust ? texel * 2f : 0f), z - 0.02f), new Vector2(0.15f, 0.05f) * k, k, Mathf.Sqrt(k), flip ? -1f : 0f,
                    dust ? at.y : float.NaN);
            }
        }

        /// <summary>Plays <paramref name="name"/> in material <paramref name="material"/>'s colours and bits instead of the
        /// zone's (a boss deflect's cold spark: "rebote"; the serpent's crystal chips: "cristal").</summary>
        public void PlayIn(string material, string name, Vector3 at, float scale = 1f, bool flip = false, float z = -1.0f)
        {
            var keep = Zone;
            Zone = Materials.Material(material) ?? keep;
            try { Play(name, at, scale, flip, z); }
            finally { Zone = keep; }
        }

        /// <summary>Throws bits of <paramref name="defs"/> at <paramref name="at"/> (world, its z kept): see
        /// <see cref="FxBits.Spawn"/>. Under the water nothing (the bubbles and silt stand in).</summary>
        public FxBits Bits(FxBitsDef[] defs, Vector3 at, Vector2 extents, float amount = 1f, float power = 1f, float away = 0f,
            float floor = float.NaN, float water = float.NaN, float pixel = -1f) =>
            FxBits.Spawn(defs, at, extents, amount, power, away, floor, water, pixel > 0f ? pixel : texel, shader, 977 + 31 * (salt++));

        /// <summary>The material burst that stands in for the old ring sheet (node-break, kept only for the boss death): the
        /// death bits of material <paramref name="material"/> (a boss's, from its stage) or the zone's dust and spark bits
        /// when it has no death, out of <paramref name="at"/> over <paramref name="size"/> metres, settling on
        /// <paramref name="floor"/>. <paramref name="amount"/> scales how many (the boss death keeps them a subtle layer).</summary>
        public void Burst(string material, Vector3 at, float size, float floor = float.NaN, float water = float.NaN, float amount = 1f)
        {
            var m = Materials.Material(material) ?? Zone;
            if (m == null) return;
            var ext = new Vector2(0.35f, 0.3f) * size;
            if (m.death?.bits != null && m.death.bits.Length > 0)
                Bits(m.death.bits, new Vector3(at.x, at.y, at.z), ext, Mathf.Clamp(size * 0.6f, 0.3f, 1f) * amount, Mathf.Clamp(size * 0.8f, 0.6f, 1.3f), 0f, floor, water);
            else
            {
                Bits(m.dustBits, at, ext, size * amount, 1f, 0f, floor, water);
                Bits(m.sparkBits, at, ext, size * amount, 1.2f, 0f, floor, water);
            }
        }

        /// <summary>A splash of something falling into the water at <paramref name="at"/> (its y the surface): a ragged
        /// crown of drops and foam flecks running along the surface (fx-materiales.json splash), never concentric
        /// ellipses (audit row 6, L8). <paramref name="size"/> ~ the old sheet's scale.</summary>
        public void Splash(Vector3 at, float size, float z = -1.1f)
        {
            var sp = Materials.splash;
            float k = Mathf.Clamp(size, 0.4f, 2.4f);
            var p = new Vector3(at.x, at.y, z);
            Bits(new[] { sp.drops }, p + Vector3.up * texel, new Vector2(0.25f * k, 0.02f), Mathf.Clamp(k * 0.8f, 0.4f, 1.6f), Mathf.Sqrt(k), 0f, float.NaN, at.y - texel);
            Bits(new[] { sp.foam }, p, new Vector2(0.35f * k, 0f), Mathf.Clamp(k * 0.8f, 0.4f, 1.6f), Mathf.Sqrt(k));
        }
    }

    /// <summary>Small motes of the planet's light rising out of a cleansed area: one mesh of pixel-sized quads, each
    /// one born somewhere inside the area with a short random delay, drifting up and blinking out. Sized to the area
    /// (count grows with it), never a cloud. Budget: at most <see cref="MaxMotes"/> quads, one draw call, ~1.3 s.</summary>
    public sealed class FxMotes : MonoBehaviour
    {
        /// <summary>Upper bound on motes per burst.</summary>
        public const int MaxMotes = 90;
        struct Mote { public Vector3 p, v; public float delay, life; public Color c; public int size; }
        Mote[] motes; Mesh mesh; Material mat; float t, texel, end;
        Vector3[] verts; Color[] cols;

        /// <summary>Starts a burst of <paramref name="count"/> motes inside <paramref name="area"/> (world, xy) at depth
        /// <paramref name="z"/>; <paramref name="pixel"/> is one low-res pixel in world units.</summary>
        public static void Spawn(Bounds area, int count, Color[] palette, float z, float pixel, Shader shader, int seed, float rise = 1f, float life = 1f)
        {
            var go = new GameObject("Fx_motes");
            go.AddComponent<FxMotes>().Begin(area, Mathf.Clamp(count, 1, MaxMotes), palette, z, pixel, shader, seed, rise, life);
        }

        static float H(int i, int k, int s) => Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(i, k, 0, s));

        void Begin(Bounds area, int count, Color[] palette, float z, float pixel, Shader shader, int seed, float rise, float lifeScale)
        {
            texel = pixel;
            motes = new Mote[count];
            for (int i = 0; i < count; i++)
            {
                motes[i] = new Mote
                {
                    p = new Vector3(area.min.x + H(i, 1, seed) * area.size.x, area.min.y + H(i, 2, seed) * area.size.y, z - 0.05f * H(i, 3, seed)),
                    v = new Vector3((H(i, 4, seed) - 0.5f) * 0.6f, 0.7f + 1.1f * H(i, 5, seed), 0f) * rise,
                    delay = 0.45f * H(i, 6, seed) * lifeScale,
                    life = (0.5f + 0.6f * H(i, 7, seed)) * lifeScale,
                    c = palette[i % palette.Length].linear, // vertex colours are not converted: give them linear
                    size = H(i, 8, seed) < 0.3f ? 2 : 1,
                };
                end = Mathf.Max(end, motes[i].delay + motes[i].life);
            }
            verts = new Vector3[count * 4]; cols = new Color[count * 4];
            var uv = new Vector2[count * 4]; var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4, k = i * 6;
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
            }
            mesh = new Mesh { name = "Motes" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            // The quads move every frame; fixed generous bounds around the area so the burst is never culled.
            mesh.bounds = new Bounds(new Vector3(area.center.x, area.center.y + 1.5f, z), area.size + new Vector3(4f, 6f, 1f));
            mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < motes.Length; i++)
            {
                ref var m = ref motes[i];
                float a = t - m.delay, k = a / m.life;
                bool on = a >= 0f && k < 1f;
                // Rises and slows; blinks (alpha steps) in the last third so it twinkles out instead of fading flat.
                var p = m.p + m.v * Mathf.Max(0f, a) * (1f - 0.35f * Mathf.Clamp01(k));
                p.x = Mathf.Round(p.x / texel) * texel; p.y = Mathf.Round(p.y / texel) * texel;
                float s = m.size * texel, alpha = !on ? 0f : k < 0.66f ? 1f : ((int)(a * 20f + i) % 2 == 0 ? 1f : 0.35f);
                int b = i * 4;
                verts[b] = p; verts[b + 1] = p + new Vector3(s, 0, 0); verts[b + 2] = p + new Vector3(0, s, 0); verts[b + 3] = p + new Vector3(s, s, 0);
                var c = m.c; c.a = alpha;
                cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = c;
            }
            mesh.vertices = verts; mesh.colors = cols;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= end) { Destroy(mesh); Destroy(mat); Destroy(gameObject); return; }
            Refresh();
        }
    }

    /// <summary>One running effect: advances frames, then removes itself.</summary>
    public sealed class FxPlayback : MonoBehaviour
    {
        FxMeta meta; Material mat; float t, speed = 1f; int count; bool cut;

        /// <summary>Starts playback (<paramref name="playSpeed"/> scales the frame rate; <paramref name="frames"/> &gt; 0
        /// stops after that many frames, fading out).</summary>
        public void Begin(Texture2D tex, FxMeta m, Shader shader, Mesh quad, Vector3 anchor, float pixel, bool flip, float playSpeed = 1f, int frames = -1)
        {
            meta = m; speed = Mathf.Max(0.05f, playSpeed);
            cut = frames > 0 && frames < m.count;
            count = cut ? frames : m.count;
            mat = new Material(shader) { mainTexture = tex };
            float w = m.frameW * pixel, h = m.frameH * pixel;
            // Quad spans [0,1]^2; place it so the pivot (from the frame's top-left) lands on the anchor.
            transform.position = anchor + new Vector3(flip ? m.pivotX * pixel : -m.pivotX * pixel, -(m.frameH - m.pivotY) * pixel, 0f);
            transform.localScale = new Vector3(flip ? -w : w, h, 1f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetFrame(0);
        }

        /// <summary>Recolours the sheet with a palette ramp (dark to light, 2-5 colours) over its brightness window.</summary>
        public void Ramp(string[] ramp, float lo, float hi)
        {
            int n = Mathf.Min(5, ramp.Length);
            for (int i = 0; i < 5; i++) mat.SetColor("_Ramp" + i, NucleoPalette.Hex(ramp[Mathf.Min(i, n - 1)]));
            mat.SetVector("_RampInfo", new Vector4(n, lo, hi, 0f));
        }

        void SetFrame(int i)
        {
            int rows = Mathf.CeilToInt(meta.count / (float)meta.columns);
            float cw = 1f / meta.columns, ch = 1f / rows;
            int cx = i % meta.columns, cy = i / meta.columns;
            mat.SetVector("_Rect", new Vector4(cx * cw, 1f - (cy + 1) * ch, cw, ch));
        }

        void Update()
        {
            t += Time.deltaTime;
            int f = (int)(t * meta.fps * speed);
            if (f >= count) { Destroy(mat); Destroy(gameObject); return; }
            if (cut) mat.SetColor("_Tint", new Color(1f, 1f, 1f, Mathf.Clamp01((count - f) / 4f)));
            SetFrame(f);
        }
    }
}
