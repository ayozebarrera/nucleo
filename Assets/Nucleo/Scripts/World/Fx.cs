using System;
using System.Collections.Generic;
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
    /// one low-res pixel at the play plane), anchored at their pivot.</summary>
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
        /// frames of the sheet, fading the last few out (keeps just the punchy start of a long sheet).</summary>
        public void Play(string name, Vector3 at, float scale = 1f, bool flip = false, float z = -1.0f, float speed = 1f, int frames = -1)
        {
            // under the water the dust becomes bubbles and silt (bajo-agua), for every caller
            if (Under != null && Under.Replace(name, at, scale)) return;
            if (!sheets.TryGetValue(name, out var s)) return;
            var go = new GameObject("Fx_" + name);
            var p = go.AddComponent<FxPlayback>();
            p.Begin(s.tex, s.meta, shader, quad, new Vector3(at.x, at.y, z), texel * scale, flip, speed, frames);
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
