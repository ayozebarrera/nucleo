using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>The light of one biome (Resources/luz-zonas.json, "lights"). The game is a descent: each zone has its own
    /// light source (pueblo: moonlight, grieta: cracks in the ceiling, bosque: the last sunlight). Every number lives in the
    /// data file; the composite shader (NucleoComposite, ZoneLight) reads them as globals. Plan: design/arte/luz-zonas.md.</summary>
    [Serializable]
    public sealed class ZoneLightDef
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
        /// <summary>Shafts: strength (0 = none), count, width (0-1), factor in rooms without an opening, factor on the play plane.</summary>
        public float shaftStrength, shaftCount = 8, shaftWidth = 0.3f, shaftNoOpening = 0.5f, shaftOnPlane = 0.4f;
        /// <summary>Shaft factor on the sky and the far background (deeper than shaftFarDepth m), so they do not wash it out.</summary>
        public float shaftFar = 1f, shaftFarDepth = 45f;
        /// <summary>Shadow tint (hex) and how far the darks are pulled to it.</summary>
        public string shadow = "ffffff"; public float shadowK;
        /// <summary>Luminance contrast around the pivot, darks keep at least shadowFloor of their luminance, corruption darkening.</summary>
        public float contrast = 1f, pivot = 0.25f, shadowFloor = 0.5f, corruptDark;
        /// <summary>Rim colour (hex) and strength on top edges of the play plane; depth gap (m) that makes an edge, depth range (m).</summary>
        public string rim = "ffffff"; public float rimK, rimGap = 1f, rimMaxDepth = 33f, rimMinDepth = 28f;
        /// <summary>The rim on the side of near things that faces the key (a wall's inner edge): strength against the top
        /// rim (0.6 = the old fixed share, 0 = none) and width in low-res pixels (1 = a one-pixel line; wider is a lit band
        /// in three steps, the light catching a rounded edge instead of a drawn outline; salas-flojas-2).</summary>
        public float rimSide = 0.6f, rimSideWidth = 1f;
        /// <summary>The zone once cured (design/narrativa/mundo-vivo.md A.3): only the values that change; none = no change.</summary>
        public ZoneLightCured cured = new();
        /// <summary>The shafts' motion in this biome: only the values it sets replace the file's global block
        /// (<see cref="ShaftLifeDef"/>; design/arte/luz-zonas.md "Haces vivos").</summary>
        public ShaftLifeDef shaftLife = new();
    }

    /// <summary>The "cured" block of a biome's light: each value replaces the zone's own once its zone is cured; a
    /// negative number or an empty colour leaves it as it is (La Grieta keeps its exposure: it stays dark).</summary>
    [Serializable]
    public sealed class ZoneLightCured
    {
        /// <summary>Exposure, shaft strength, warm-light share, rim strength (negative: unchanged).</summary>
        public float exposure = -1f, shaftStrength = -1f, colorK = -1f, rimK = -1f;
        /// <summary>Light colour (hex; empty: unchanged).</summary>
        public string color = "";
        /// <summary>True if the block changes anything.</summary>
        public bool Any => exposure >= 0f || shaftStrength >= 0f || colorK >= 0f || rimK >= 0f || !string.IsNullOrEmpty(color);
    }

    /// <summary>The zone light file: one light per biome.</summary>
    [Serializable]
    public sealed class ZoneLightFile
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>One light per biome. A biome without an entry gets no light.</summary>
        public ZoneLightDef[] lights = Array.Empty<ZoneLightDef>();
        /// <summary>The shafts' motion everywhere (parallax with the camera, sway, breath, motes lit in a shaft); a biome's
        /// own block overrides it value by value.</summary>
        public ShaftLifeDef shaftLife = new();

        /// <summary>The shafts' motion for <paramref name="biome"/>: its block over the global one over the defaults.</summary>
        public ShaftLifeDef ShaftLifeFor(string biome) => ShaftLifeDef.Resolve(shaftLife, LightFor(biome)?.shaftLife);

        /// <summary>The light of that biome, or null (no light block: the zone is drawn without the light pass).</summary>
        public ZoneLightDef LightFor(string biome)
        {
            if (string.IsNullOrEmpty(biome) || lights == null) return null;
            foreach (var l in lights) if (l != null && l.biome == biome) return l;
            return null;
        }
    }

    /// <summary>Per-zone light: the light of the current biome pushed to the composite shader every frame. Always on; a biome
    /// with no light block is drawn without it (<c>_NucleoLight.x</c> = 0).</summary>
    public static class ZoneLight
    {
        /// <summary>Resources name of the data file.</summary>
        public const string Resource = "luz-zonas";

        /// <summary>Parses the zone light file, or null (empty or bad JSON).</summary>
        public static ZoneLightFile Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<ZoneLightFile>(json); } catch (ArgumentException) { return null; }
        }

        /// <summary>Loads and parses Resources/luz-zonas.json, or null.</summary>
        public static ZoneLightFile Load()
        {
            var ta = Resources.Load<TextAsset>(Resource);
            return Parse(ta != null ? ta.text : null);
        }

        /// <summary>Adds the driver that pushes the current biome's light every frame. <paramref name="biome"/> gives the
        /// current biome id. Returns the driver, or null if the data file is missing (no light anywhere).</summary>
        public static ZoneLightDriver Install(GameObject host, Func<string> biome)
        {
            var file = Load();
            if (file == null) { Debug.LogWarning($"[ZoneLight] no {Resource}.json: zones drawn without light"); Push(null); return null; }
            var drv = host.AddComponent<ZoneLightDriver>();
            drv.File = file; drv.Biome = biome;
            return drv;
        }

        static ZoneLightDef overrideDef;
        static float overrideK;

        /// <summary>Blends the zone's light toward <paramref name="light"/> by <paramref name="k"/> (0..1) until changed
        /// (null clears it): a boss's room after the fight, e.g. El Capataz's forge cooling from ember to a warm glow.</summary>
        public static void SetOverride(ZoneLightDef light, float k) { overrideDef = light; overrideK = light == null ? 0f : Mathf.Clamp01(k); }

        /// <summary>The light to draw: <paramref name="b"/>, blended toward the override when one is set.</summary>
        public static ZoneLightDef Apply(ZoneLightDef b) => b == null || overrideDef == null || overrideK <= 0f ? b : Blend(b, overrideDef, overrideK);

        /// <summary><paramref name="a"/> blended toward <paramref name="b"/> by <paramref name="k"/>: colours, their
        /// strengths, exposure and contrast (the rest stays <paramref name="a"/>'s).</summary>
        public static ZoneLightDef Blend(ZoneLightDef a, ZoneLightDef b, float k)
        {
            var o = JsonUtility.FromJson<ZoneLightDef>(JsonUtility.ToJson(a));
            k = Mathf.Clamp01(k);
            o.color = LerpHex(a.color, b.color, k); o.shadow = LerpHex(a.shadow, b.shadow, k); o.rim = LerpHex(a.rim, b.rim, k);
            o.colorK = Mathf.Lerp(a.colorK, b.colorK, k); o.shadowK = Mathf.Lerp(a.shadowK, b.shadowK, k); o.rimK = Mathf.Lerp(a.rimK, b.rimK, k);
            o.exposure = Mathf.Lerp(a.exposure, b.exposure, k); o.contrast = Mathf.Lerp(a.contrast, b.contrast, k);
            return o;
        }

        /// <summary><paramref name="a"/> moved toward its own cured block by <paramref name="k"/> (0 = as it is, 1 = cured).</summary>
        public static ZoneLightDef Cure(ZoneLightDef a, float k)
        {
            if (a == null || a.cured == null || !a.cured.Any || k <= 0f) return a;
            var o = JsonUtility.FromJson<ZoneLightDef>(JsonUtility.ToJson(a));
            var c = a.cured; k = Mathf.Clamp01(k);
            if (c.exposure >= 0f) o.exposure = Mathf.Lerp(a.exposure, c.exposure, k);
            if (c.shaftStrength >= 0f) o.shaftStrength = Mathf.Lerp(a.shaftStrength, c.shaftStrength, k);
            if (c.colorK >= 0f) o.colorK = Mathf.Lerp(a.colorK, c.colorK, k);
            if (c.rimK >= 0f) o.rimK = Mathf.Lerp(a.rimK, c.rimK, k);
            if (!string.IsNullOrEmpty(c.color)) o.color = LerpHex(a.color, c.color, k);
            return o;
        }

        /// <summary>A copy of <paramref name="a"/> with its warm-light share, shafts and rim scaled by
        /// <paramref name="k"/> (x, y, z); exposure untouched. colorK and rimK stay within 0-1.</summary>
        public static ZoneLightDef Scale(ZoneLightDef a, Vector3 k)
        {
            if (a == null) return null;
            var o = JsonUtility.FromJson<ZoneLightDef>(JsonUtility.ToJson(a));
            o.colorK = Mathf.Clamp01(a.colorK * k.x); o.shaftStrength = Mathf.Max(0f, a.shaftStrength * k.y); o.rimK = Mathf.Clamp01(a.rimK * k.z);
            return o;
        }

        static string LerpHex(string a, string b, float k)
        {
            ColorUtility.TryParseHtmlString("#" + a, out var ca); ColorUtility.TryParseHtmlString("#" + b, out var cb);
            return ColorUtility.ToHtmlStringRGB(Color.Lerp(ca, cb, k)).ToLowerInvariant();
        }

        /// <summary>Hex colour to linear.</summary>
        public static Vector4 Lin(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c.linear;
        }

        /// <summary>Pushes the light to the shader globals (null = no light for this zone).</summary>
        public static void Push(ZoneLightDef l)
        {
            Shader.SetGlobalVector("_NucleoLight", new Vector4(l != null ? 1 : 0, l?.rimSide ?? 0f, l != null ? Mathf.Clamp(l.rimSideWidth, 1f, 6f) : 1f, 0));
            if (l == null) return;
            Shader.SetGlobalVector("_NucleoLightKey", new Vector4(l.keyX, l.keyY, l.keyFalloff, Mathf.Max(1f, l.keySteps)));
            Shader.SetGlobalVector("_NucleoLightShaft", new Vector4(l.shaftStrength, l.shaftCount, l.shaftWidth, l.shaftNoOpening));
            Shader.SetGlobalVector("_NucleoLightShaftFar", new Vector4(l.shaftFar, l.shaftFarDepth, l.exposure, 0));
            var w = Lin(l.color); w.w = l.colorK; Shader.SetGlobalVector("_NucleoLightWarm", w);
            var c = Lin(l.shadow); c.w = l.shadowK; Shader.SetGlobalVector("_NucleoLightCool", c);
            Shader.SetGlobalVector("_NucleoLightGrade", new Vector4(l.contrast, l.pivot, l.corruptDark, l.shaftOnPlane));
            var r = Lin(l.rim); r.w = l.rimK; Shader.SetGlobalVector("_NucleoLightRim", r);
            Shader.SetGlobalVector("_NucleoLightRimP", new Vector4(l.rimGap, l.rimMaxDepth, l.rimMinDepth, l.shadowFloor));
        }
    }
}
