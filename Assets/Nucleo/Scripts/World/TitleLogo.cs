using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Nucleo.World
{
    /// <summary>Where the logo's ink sits in its layers (Resources/logo.json, written by tools/art/logo2d.py --game).</summary>
    [Serializable]
    public sealed class TitleLogoLayout
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>The ink box (HEART OF's top to the core's mark, TELLUR's width) as fractions of the texture: x0, y0,
        /// x1, y1 from the top left.</summary>
        public float[] ink = { 0.096f, 0.11f, 0.904f, 0.914f };
        /// <summary>The layers' width / height.</summary>
        public float aspect = 3.07f;
        /// <summary>The core's centre (y fraction of the texture).</summary>
        public float mark = 0.883f;

        /// <summary>Parses the json, or the defaults when it is missing or broken.</summary>
        public static TitleLogoLayout FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new TitleLogoLayout();
            try { return JsonUtility.FromJson<TitleLogoLayout>(json) ?? new TitleLogoLayout(); }
            catch (ArgumentException e) { Debug.LogWarning("[TitleLogo] logo.json: " + e.Message); return new TitleLogoLayout(); }
        }

        /// <summary>The ink's width / height.</summary>
        public float InkAspect => (Get(2) - Get(0)) * aspect / Mathf.Max(0.001f, Get(3) - Get(1));

        /// <summary>The ink's height for an ink <paramref name="inkW"/> wide (any unit).</summary>
        public float InkHeight(float inkW) => inkW / Mathf.Max(0.001f, InkAspect);

        /// <summary>The layers' rect that puts the ink box, <paramref name="inkW"/> wide, centred on
        /// (<paramref name="cx"/>, <paramref name="cy"/>) (y down, any unit).</summary>
        public Rect TextureRect(float inkW, float cx, float cy)
        {
            float tw = inkW / Mathf.Max(0.001f, Get(2) - Get(0)), th = tw / Mathf.Max(0.001f, aspect);
            float ix = (Get(0) + Get(2)) / 2f, iy = (Get(1) + Get(3)) / 2f;
            return new Rect(cx - ix * tw, cy - iy * th, tw, th);
        }

        float Get(int i) => ink != null && ink.Length > i ? ink[i] : 0f;
    }

    /// <summary>
    /// The game's logo, "Ámbar vivo" (design/arte/titulo.md): HEART OF / TELLUR in Cinzel with Cinzel Decorative's swash
    /// T and R, letters holding the heart's warm light over a soft bed of dark, a long glow along the line and the core's amber lozenge under the
    /// name, drawn by tools/art/logo2d.py as smooth layers (not pixel art, not on the 640x360 grid): the GUI draws them at
    /// the screen's own resolution over the pixel composite, filtered, so they are neither blurred nor blocky.
    /// The light lives: the glow breathes with the core (3.6 s), a few sparks drift up past the words, and when the logo
    /// first shows its letters light up (fade in, a white-hot flash that settles to amber). The trailer's closing hit
    /// (<c>-nucleoTitleLogoHit</c>) lights it at once, on the hit.
    /// </summary>
    public static class TitleLogo
    {
        /// <summary>Resources names of the layers (PNG data in .bytes) and of the layout.</summary>
        public const string LettersRes = "logo-letras", LightRes = "logo-luz", FlashRes = "logo-destello", ShadeRes = "logo-sombra", SparkRes = "logo-chispa", LayoutRes = "logo";

        /// <summary>The logo's light at one moment: the letters' and the glow's opacity and the flash over the letters (0-1).</summary>
        public struct Light
        {
            /// <summary>Opacity of the letters, of the glow along the line and of the white-hot flash over the letters.</summary>
            public float Letters, Glow, Flash;
        }

        /// <summary>Seconds the letters take to fade in when the title shows (the hit: almost at once).</summary>
        public const float FadeIn = 1.1f, HitFadeIn = 0.07f;
        /// <summary>The flash: its peak (0-1), when it peaks after the light-up starts, and how fast it settles (1/s).</summary>
        public const float FlashPeak = 0.55f, FlashAt = 0.45f, FlashDecay = 1.5f, HitFlashPeak = 0.8f;
        /// <summary>The glow: resting opacity and how much the breath adds on top.</summary>
        public const float GlowRest = 0.8f, GlowBreath = 0.2f;

        /// <summary>The breath of the core (0 out, 1 in) at <paramref name="t"/> s, period <see cref="TitleScreen.CorePulsePeriod"/>.</summary>
        public static float Breath(float t) => 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f / TitleScreen.CorePulsePeriod);

        /// <summary>The light <paramref name="t"/> s after the light-up starts (before it: dark). <paramref name="hit"/>: the
        /// trailer's closing hit, the letters there at once and the flash at its peak on the hit.</summary>
        public static Light LightAt(float t, bool hit)
        {
            if (t < 0f) return default;
            float letters, flash;
            if (hit)
            {
                letters = Mathf.SmoothStep(0f, 1f, t / HitFadeIn);
                flash = HitFlashPeak * Mathf.Exp(-t * FlashDecay);
            }
            else
            {
                letters = Mathf.SmoothStep(0f, 1f, t / FadeIn);
                flash = FlashPeak * (t < FlashAt ? Mathf.SmoothStep(0f, 1f, t / FlashAt) : Mathf.Exp(-(t - FlashAt) * FlashDecay));
            }
            float glow = Mathf.Clamp01(letters * (GlowRest + GlowBreath * Breath(t)) + 0.5f * flash);
            return new Light { Letters = letters, Glow = glow, Flash = flash * letters };
        }

        /// <summary>The spark <paramref name="i"/> of <paramref name="n"/> at <paramref name="t"/> s around an ink box
        /// <paramref name="inkW"/> x <paramref name="inkH"/> centred on the origin (y down): its position, size (core
        /// radius, same unit) and opacity. Sparks rise beside the words and drift above HEART OF, never across the letters.</summary>
        public static Vector4 Spark(int i, int n, float t, float inkW, float inkH)
        {
            float h1 = Hash(i, 1), h2 = Hash(i, 2), h3 = Hash(i, 3), h4 = Hash(i, 4);
            float period = Mathf.Lerp(4.5f, 8f, h1);
            float u = Mathf.Repeat(t / period + h2, 1f);
            float x, y;
            if (i % 3 != 2)
            {
                // beside the words: rising from below the mark to above HEART OF
                float side = i % 2 == 0 ? -1f : 1f;
                x = side * inkW * Mathf.Lerp(0.54f, 0.7f, h3);
                y = Mathf.Lerp(inkH * 0.55f, -inkH * 0.62f, u);
            }
            else
            {
                // over HEART OF: a slow drift upward and away
                x = inkW * Mathf.Lerp(-0.45f, 0.45f, h3);
                y = Mathf.Lerp(-inkH * 0.56f, -inkH * 0.9f, u);
            }
            x += Mathf.Sin((t + h4 * 10f) * Mathf.Lerp(0.6f, 1.2f, h4)) * inkW * 0.012f;
            float alpha = Mathf.Sin(u * Mathf.PI) * Mathf.Lerp(0.45f, 0.95f, h4);
            float r = inkW * Mathf.Lerp(0.0011f, 0.0024f, h3 * h1 + 0.25f * h2);
            return new Vector4(x, y, r, alpha);
        }

        static float Hash(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / (float)uint.MaxValue; }

        /// <summary>How many sparks drift around the logo.</summary>
        public const int Sparks = 12;

        static Texture2D letters, light, flash, shade, spark;
        static Material mat;
        static TitleLogoLayout layout;

        /// <summary>The layout (loaded once).</summary>
        public static TitleLogoLayout Layout
        {
            get
            {
                if (layout == null) { var ta = Resources.Load<TextAsset>(LayoutRes); layout = TitleLogoLayout.FromJson(ta != null ? ta.text : null); }
                return layout;
            }
        }

        /// <summary>The ink's height for an ink <paramref name="inkW"/> wide.</summary>
        public static float InkHeight(float inkW) => Layout.InkHeight(inkW);

        static Texture2D Load(string res)
        {
            var ta = Resources.Load<TextAsset>(res);
            if (ta == null) { Debug.LogWarning($"[TitleLogo] no {res}"); return null; }
            var png = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!png.LoadImage(ta.bytes, false)) { Debug.LogWarning($"[TitleLogo] {res} is not an image"); Object.Destroy(png); return null; }
            // sRGB, read through NucleoUiLayer (IMGUI's own texture draw skips the sRGB decode: one encode too light)
            var t = new Texture2D(png.width, png.height, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB,
                UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain) { name = "Logo/" + res, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(png.GetPixels32());
            Object.Destroy(png);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 1;
            t.mipMapBias = -0.4f; // a touch sharper when the GUI draws it smaller than its size (720p, the credits)
            t.Apply(true, true);
            return t;
        }

        static bool Ready()
        {
            if (letters == null) letters = Load(LettersRes);
            if (light == null) light = Load(LightRes);
            if (flash == null) flash = Load(FlashRes);
            if (shade == null) shade = Load(ShadeRes);
            if (spark == null) spark = Load(SparkRes);
            if (mat == null)
            {
                var sh = Resources.Load<Shader>("NucleoUiLayer");
                if (sh == null || !sh.isSupported) { Debug.LogWarning("[TitleLogo] NucleoUiLayer shader missing"); return false; }
                mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                mat.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            return letters != null;
        }

        /// <summary>Draws the logo (inside PixelUi.Begin/End: game pixels, drawn at the screen's resolution) with its ink box
        /// <paramref name="inkW"/> wide centred on (<paramref name="cx"/>, <paramref name="cy"/>), <paramref name="t"/> s
        /// after its light-up starts; <paramref name="alpha"/> fades all of it. <paramref name="bed"/>: the soft dark bed
        /// under the letters (for a lit set; off on black, where the ink would only lift the black).</summary>
        public static void Draw(float cx, float cy, float inkW, float t, bool hit, float alpha = 1f, bool bed = true)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || alpha <= 0f || !Ready() || mat == null) return;
            var l = LightAt(t, hit);
            if (l.Letters <= 0f) return;
            var r = Layout.TextureRect(inkW, cx, cy);
            PixelUi.ApplyEncode(mat); // a screen that does not encode on write (PixelUi.Gamma.cs)
            // drawn in screen pixels through the GUI's matrix (PixelUi.Begin's integer scale)
            var m0 = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            // a soft bed of the cave's ink under the letters, so they read on a bright set (the forest's beam)
            if (bed) Blit(m0, r, shade, l.Letters * alpha);
            Blit(m0, r, light, l.Glow * alpha);
            Blit(m0, r, letters, l.Letters * alpha);
            if (l.Flash > 0.002f) Blit(m0, r, flash, l.Flash * alpha);
            if (spark != null)
            {
                float inkH = InkHeight(inkW);
                for (int i = 0; i < Sparks; i++)
                {
                    var s = Spark(i, Sparks, t, inkW, inkH);
                    float a = s.w * l.Letters * alpha;
                    if (a <= 0.01f) continue;
                    float side = s.z * 2f * 32f / 6.5f; // the spark texture's core is 6.5 of its 32 px radius
                    Blit(m0, new Rect(cx + s.x - side / 2f, cy + s.y - side / 2f, side, side), spark, a);
                }
            }
            GUI.matrix = m0;
        }

        static void Blit(Matrix4x4 m, Rect r, Texture2D tex, float a)
        {
            if (tex == null || a <= 0.002f) return;
            Vector3 p0 = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMin, 0f)), p1 = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax, 0f));
            mat.SetFloat("_Alpha", Mathf.Clamp01(a));
            Graphics.DrawTexture(Rect.MinMaxRect(p0.x, p0.y, p1.x, p1.y), tex, mat);
        }
    }
}
