using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>One art-direction variant (Resources/variantes-arte.json). B = "light that tells the story" (key light,
    /// shafts, cool shadows, warm rim); C = "depth of frame" (dark foreground frame, saturated play plane, stepped haze).
    /// Every number lives in the data file; the composite shader (NucleoComposite) reads them as globals.</summary>
    [Serializable]
    public sealed class ArtVariantDef
    {
        /// <summary>Variant id ("B", "C") and shader mode (1 light, 2 depth).</summary>
        public string id; public int mode;
        /// <summary>B: key light position (screen uv, may sit above the top), darkening toward the bottom, light steps.</summary>
        public float keyX = 0.5f, keyY = 1.1f, keyFalloff, keySteps = 4;
        /// <summary>B: shaft strength, count, width (0-1), factor in rooms without an opening, factor on the play plane.</summary>
        public float shaftStrength, shaftCount = 8, shaftWidth = 0.3f, shaftNoOpening = 0.5f, shaftOnPlane = 0.4f;
        /// <summary>B: highlight and shadow tints (hex) and how far pixels are pulled to them.</summary>
        public string warm = "ffffff", cool = "ffffff"; public float warmK, coolK;
        /// <summary>B: luminance contrast around the pivot, and extra darkening of corruption (red-dominant dark pixels).</summary>
        public float contrast = 1f, pivot = 0.25f, corruptDark;
        /// <summary>B: rim colour and strength on top edges, depth gap (m) that makes an edge, deepest depth (m) that gets it.</summary>
        public string rim = "ffffff"; public float rimK, rimGap = 1f, rimMaxDepth = 33f, rimMinDepth = 28f;
        /// <summary>B: darks keep at least this share of their luminance after the contrast (detail in the shadows).</summary>
        public float shadowFloor = 0.5f;
        /// <summary>Foreground silhouette colour and depths (overrides _NucleoNear*); "" keeps the game's.</summary>
        public string near = ""; public float nearStart, nearFull, nearMax;
        /// <summary>C: play plane depth and half-range (m), its saturation and contrast.</summary>
        public float planeDepth = 30f, planeRange = 2f, planeSat = 1f, planeContrast = 1f;
        /// <summary>C: four background band edges (m) and how much each band goes to the haze; haze lightening.</summary>
        public float[] bandEdges = Array.Empty<float>(), bandMix = Array.Empty<float>(); public float hazeLift = 1f;
        /// <summary>C: right-side root width (share of fgSide) and the top rock lip height across the whole width (share of the screen).</summary>
        public float fgRight = 0.5f, fgLip = 0.02f;
        /// <summary>C: frame silhouette colour, its inner rim, and its size (fraction of the screen) and parallax.</summary>
        public string fg = "000000", fgRim = "000000"; public float fgSide, fgTop, fgBottom, fgParallax;
    }

    /// <summary>The variants file.</summary>
    [Serializable]
    public sealed class ArtVariantFile
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Every variant.</summary>
        public ArtVariantDef[] variants = Array.Empty<ArtVariantDef>();
    }

    /// <summary>Dev-only art direction switch: <c>-nucleoArtVariant B|C</c>. Without the flag nothing is set and the game
    /// looks exactly as A (the composite's art block is skipped when <c>_NucleoArt.x</c> is 0).</summary>
    public static class ArtVariant
    {
        /// <summary>The variant with that id in the JSON, or null (empty id, bad JSON, unknown id).</summary>
        public static ArtVariantDef Find(string json, string id)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id)) return null;
            var file = JsonUtility.FromJson<ArtVariantFile>(json);
            if (file?.variants == null) return null;
            foreach (var v in file.variants) if (v != null && string.Equals(v.id, id, StringComparison.OrdinalIgnoreCase)) return v;
            return null;
        }

        /// <summary>The id given after <c>-nucleoArtVariant</c>, or "" (A).</summary>
        public static string FlagValue(string[] args)
        {
            int i = Array.IndexOf(args, "-nucleoArtVariant");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }

        /// <summary>Reads the flag and, for B or C, adds the driver that pushes the variant every frame. A: does nothing.</summary>
        public static ArtVariantDef Install(GameObject host)
        {
            var id = FlagValue(Environment.GetCommandLineArgs());
            if (id == "" || id.Equals("A", StringComparison.OrdinalIgnoreCase)) return null;
            var ta = Resources.Load<TextAsset>("variantes-arte");
            var def = Find(ta != null ? ta.text : null, id);
            if (def == null) { Debug.LogWarning($"[ArtVariant] unknown variant '{id}'"); return null; }
            host.AddComponent<ArtVariantDriver>().Def = def;
            Debug.Log($"[ArtVariant] variant {def.id} (mode {def.mode})");
            return def;
        }

        /// <summary>Hex colour to linear.</summary>
        public static Vector4 Lin(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c.linear;
        }

        /// <summary>Pushes the variant to the shader globals (every frame: the game resets the near globals per room).</summary>
        public static void Push(ArtVariantDef d)
        {
            Shader.SetGlobalVector("_NucleoArt", new Vector4(d.mode, 0, 0, 0));
            Shader.SetGlobalVector("_NucleoArtKey", new Vector4(d.keyX, d.keyY, d.keyFalloff, Mathf.Max(1f, d.keySteps)));
            Shader.SetGlobalVector("_NucleoArtShaft", new Vector4(d.shaftStrength, d.shaftCount, d.shaftWidth, d.shaftNoOpening));
            var w = Lin(d.warm); w.w = d.warmK; Shader.SetGlobalVector("_NucleoArtWarm", w);
            var c = Lin(d.cool); c.w = d.coolK; Shader.SetGlobalVector("_NucleoArtCool", c);
            Shader.SetGlobalVector("_NucleoArtGrade", new Vector4(d.contrast, d.pivot, d.corruptDark, d.shaftOnPlane));
            var r = Lin(d.rim); r.w = d.rimK; Shader.SetGlobalVector("_NucleoArtRim", r);
            Shader.SetGlobalVector("_NucleoArtRimP", new Vector4(d.rimGap, d.rimMaxDepth, d.rimMinDepth, d.shadowFloor));
            Shader.SetGlobalVector("_NucleoArtPlane", new Vector4(d.planeDepth, d.planeRange, d.planeSat, d.planeContrast));
            Shader.SetGlobalVector("_NucleoArtBandEdge", V4(d.bandEdges, 9999f));
            Shader.SetGlobalVector("_NucleoArtBandMix", V4(d.bandMix, 0f));
            Shader.SetGlobalVector("_NucleoArtHaze", new Vector4(d.hazeLift, d.fgRight, d.fgLip, 0));
            Shader.SetGlobalVector("_NucleoArtFg", new Vector4(d.fgSide, d.fgTop, d.fgBottom, d.fgParallax));
            Shader.SetGlobalVector("_NucleoArtFgCol", Lin(d.fg));
            Shader.SetGlobalVector("_NucleoArtFgRim", Lin(d.fgRim));
            if (!string.IsNullOrEmpty(d.near))
            {
                Shader.SetGlobalVector("_NucleoNearColor", Lin(d.near));
                Shader.SetGlobalVector("_NucleoNearParams", new Vector4(d.nearStart, d.nearFull, d.nearMax, 0f));
            }
        }

        static Vector4 V4(float[] a, float fill) =>
            new Vector4(a.Length > 0 ? a[0] : fill, a.Length > 1 ? a[1] : fill, a.Length > 2 ? a[2] : fill, a.Length > 3 ? a[3] : fill);
    }
}
