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
            }
        }

        /// <summary>Plays an effect anchored at <paramref name="at"/> (world). <paramref name="scale"/> multiplies the
        /// pixel size (1 = pixel exact; keep 0.5/1/2 to stay on the grid); <paramref name="flip"/> mirrors it.
        /// <paramref name="speed"/> multiplies the sheet's frame rate; <paramref name="frames"/> &gt; 0 plays only the first
        /// frames of the sheet, fading the last few out (keeps just the punchy start of a long sheet).</summary>
        public void Play(string name, Vector3 at, float scale = 1f, bool flip = false, float z = -1.0f, float speed = 1f, int frames = -1)
        {
            if (!sheets.TryGetValue(name, out var s)) return;
            var go = new GameObject("Fx_" + name);
            var p = go.AddComponent<FxPlayback>();
            p.Begin(s.tex, s.meta, shader, quad, new Vector3(at.x, at.y, z), texel * scale, flip, speed, frames);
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
