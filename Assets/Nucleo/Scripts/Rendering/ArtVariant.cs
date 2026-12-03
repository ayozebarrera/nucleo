using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>The light of one biome (Resources/variantes-arte.json, "lights"). The game is a descent: each zone has its
    /// own light source (pueblo: moonlight, grieta: cracks in the ceiling, bosque: the last sunlight). Every number lives in
    /// the data file; the composite shader (NucleoComposite, ArtLight) reads them as globals.</summary>
    [Serializable]
    public sealed class ArtLightDef
    {
        /// <summary>Biome id this light belongs to ("pueblo", "grieta", "bosque").</summary>
        public string biome;
        /// <summary>Light colour (hex): highlight tint, shaft colour.</summary>
        public string color = "ffffff";
        /// <summary>How far highlights are pulled to the light colour (0-1).</summary>
        public float colorK;
        /// <summary>Direction: key light position in screen uv (may sit above the top of the screen).</summary>
        public float keyX = 0.5f, keyY = 1.1f;
        /// <summary>Darkening away from the key (bottom of the screen) and number of value steps.</summary>
        public float keyFalloff, keySteps = 4;
        /// <summary>Overall exposure after the light (1 = unchanged; below 1 = a darker zone).</summary>
        public float exposure = 1f;
        /// <summary>Shafts: strength, count, width (0-1), factor in rooms without an opening, factor on the play plane.</summary>
        public float shaftStrength, shaftCount = 8, shaftWidth = 0.3f, shaftNoOpening = 0.5f, shaftOnPlane = 0.4f;
        /// <summary>Shaft factor on the sky and the far background (deeper than shaftFarDepth m), so they do not wash it out.</summary>
        public float shaftFar = 1f, shaftFarDepth = 45f;
        /// <summary>Shadow tint (hex) and how far the darks are pulled to it.</summary>
        public string shadow = "ffffff"; public float shadowK;
        /// <summary>Luminance contrast around the pivot, darks keep at least shadowFloor of their luminance, corruption darkening.</summary>
        public float contrast = 1f, pivot = 0.25f, shadowFloor = 0.5f, corruptDark;
        /// <summary>Rim colour (hex) and strength on top edges of the play plane; depth gap (m) that makes an edge, depth range (m).</summary>
        public string rim = "ffffff"; public float rimK, rimGap = 1f, rimMaxDepth = 33f, rimMinDepth = 28f;
    }

    /// <summary>One variant: which art blocks are on. B = per-zone light; C = B plus the per-distance background haze.</summary>
    [Serializable]
    public sealed class ArtVariantDef
    {
        /// <summary>Variant id ("B", "C").</summary>
        public string id;
        /// <summary>Per-zone light on (the biome's ArtLightDef).</summary>
        public bool light;
        /// <summary>Per-distance background haze on.</summary>
        public bool haze;
        /// <summary>Haze: four background band edges (m), how much each band goes to the biome fog colour, and its lightening.</summary>
        public float[] bandEdges = Array.Empty<float>(), bandMix = Array.Empty<float>(); public float hazeLift = 1f;
    }

    /// <summary>The variants file.</summary>
    [Serializable]
    public sealed class ArtVariantFile
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Every variant.</summary>
        public ArtVariantDef[] variants = Array.Empty<ArtVariantDef>();
        /// <summary>One light per biome.</summary>
        public ArtLightDef[] lights = Array.Empty<ArtLightDef>();

        /// <summary>The variant with that id, or null.</summary>
        public ArtVariantDef Variant(string id)
        {
            if (string.IsNullOrEmpty(id) || variants == null) return null;
            foreach (var v in variants) if (v != null && string.Equals(v.id, id, StringComparison.OrdinalIgnoreCase)) return v;
            return null;
        }

        /// <summary>The light of that biome, or null (no light: the zone looks as in A).</summary>
        public ArtLightDef LightFor(string biome)
        {
            if (string.IsNullOrEmpty(biome) || lights == null) return null;
            foreach (var l in lights) if (l != null && l.biome == biome) return l;
            return null;
        }
    }

    /// <summary>Dev-only art direction switch: <c>-nucleoArtVariant B|C</c>. Without the flag nothing is set and the game
    /// looks exactly as A (the composite's art block is skipped when <c>_NucleoArt.x</c> is 0).</summary>
    public static class ArtVariant
    {
        /// <summary>Parses the variants file, or null (empty or bad JSON).</summary>
        public static ArtVariantFile Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<ArtVariantFile>(json); } catch (ArgumentException) { return null; }
        }

        /// <summary>The id given after <c>-nucleoArtVariant</c>, or "" (A).</summary>
        public static string FlagValue(string[] args)
        {
            int i = Array.IndexOf(args, "-nucleoArtVariant");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }

        /// <summary>Reads the flag and, for B or C, adds the driver that pushes the variant and the current biome's light
        /// every frame. <paramref name="biome"/> gives the current biome id. A: does nothing.</summary>
        public static ArtVariantDef Install(GameObject host, Func<string> biome)
        {
            var id = FlagValue(Environment.GetCommandLineArgs());
            if (id == "" || id.Equals("A", StringComparison.OrdinalIgnoreCase)) return null;
            var ta = Resources.Load<TextAsset>("variantes-arte");
            var file = Parse(ta != null ? ta.text : null);
            var def = file?.Variant(id);
            if (def == null) { Debug.LogWarning($"[ArtVariant] unknown variant '{id}'"); return null; }
            var drv = host.AddComponent<ArtVariantDriver>();
            drv.File = file; drv.Def = def; drv.Biome = biome;
            Debug.Log($"[ArtVariant] variant {def.id} (light {def.light}, haze {def.haze})");
            return def;
        }

        /// <summary>Hex colour to linear.</summary>
        public static Vector4 Lin(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c.linear;
        }

        /// <summary>Pushes the variant and the light (null = no light) to the shader globals.</summary>
        public static void Push(ArtVariantDef d, ArtLightDef l)
        {
            bool lit = d.light && l != null;
            Shader.SetGlobalVector("_NucleoArt", new Vector4(lit || d.haze ? 1 : 0, lit ? 1 : 0, d.haze ? 1 : 0, 0));
            Shader.SetGlobalVector("_NucleoArtBandEdge", V4(d.bandEdges, 9999f));
            Shader.SetGlobalVector("_NucleoArtBandMix", V4(d.bandMix, 0f));
            Shader.SetGlobalVector("_NucleoArtHaze", new Vector4(d.hazeLift, 0, 0, 0));
            if (!lit) return;
            Shader.SetGlobalVector("_NucleoArtKey", new Vector4(l.keyX, l.keyY, l.keyFalloff, Mathf.Max(1f, l.keySteps)));
            Shader.SetGlobalVector("_NucleoArtShaft", new Vector4(l.shaftStrength, l.shaftCount, l.shaftWidth, l.shaftNoOpening));
            Shader.SetGlobalVector("_NucleoArtShaftFar", new Vector4(l.shaftFar, l.shaftFarDepth, l.exposure, 0));
            var w = Lin(l.color); w.w = l.colorK; Shader.SetGlobalVector("_NucleoArtWarm", w);
            var c = Lin(l.shadow); c.w = l.shadowK; Shader.SetGlobalVector("_NucleoArtCool", c);
            Shader.SetGlobalVector("_NucleoArtGrade", new Vector4(l.contrast, l.pivot, l.corruptDark, l.shaftOnPlane));
            var r = Lin(l.rim); r.w = l.rimK; Shader.SetGlobalVector("_NucleoArtRim", r);
            Shader.SetGlobalVector("_NucleoArtRimP", new Vector4(l.rimGap, l.rimMaxDepth, l.rimMinDepth, l.shadowFloor));
        }

        static Vector4 V4(float[] a, float fill) =>
            a == null ? new Vector4(fill, fill, fill, fill) :
            new Vector4(a.Length > 0 ? a[0] : fill, a.Length > 1 ? a[1] : fill, a.Length > 2 ? a[2] : fill, a.Length > 3 ? a[3] : fill);
    }
}
