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
        /// <summary>The room's one direction of light (luces-emisor): every ray in the zone (the composite's stripes, the
        /// opening's shafts, the crystals' rays) is parallel at this tilt, degrees (a shaft's Euler z: negative, the foot
        /// leans left and the light comes from the upper right). Never two families crossing.</summary>
        public float shaftTilt = -14.5f;
        /// <summary>The composite's stripes stop at this view depth (m): anything nearer (the play plane, the earth under
        /// the floor; camera 30 m away) keeps only <see cref="shaftNear"/> of them, the background and the air in front of
        /// it keep them all. 0 = off.</summary>
        public float shaftDepth = 31.5f, shaftNear;
        /// <summary>How close the composite's parallel stripes sit (1 = one per π across, the old fan's spacing at the key;
        /// 1.6 matches the fan's spacing where it crossed the screen).</summary>
        public float shaftDensity = 1.6f;
        /// <summary>Longest a crystal's ray falls, against its cluster's size (short: light near the crystal); 0 = all the way
        /// down to the floor (Lagos: the ceiling crystals' daylight, the developer's request).</summary>
        public float crystalRayK = 1.6f;
        /// <summary>Crystal rays shown only while their crystal is in view (no light falling out of nowhere); false keeps
        /// them always (Lagos: the shafts pour from crystals above the frame).</summary>
        public bool crystalRayInView = true;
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

    /// <summary>One thing's own rhythm (luz-zonas.json "pulses", and the rhythm part of every emitter; Rendering.Pulses):
    /// its family, its period and how far each instance's own period strays from it, how deep it goes and in how many flat
    /// steps, and the family's own shape numbers (pulsos-propios).</summary>
    [Serializable]
    public class PulseDef
    {
        /// <summary>Kind: lamp, fire, crystal, relic, barrier, kiln, crucible, pour, brazier, forge, window, algae, pod, jelly,
        /// door, underglow; pulses: orb, relicBob, rest, node, core, campGlow, sprout.</summary>
        public string kind;
        /// <summary>Family (Rendering.Pulses.Families): steady, flame, crystal, breath, molten, current, hover, rest, crawl,
        /// beat, heart, throb, gust.</summary>
        public string rhythm = "steady";
        /// <summary>Period (s), the share each instance's own period may stray from it, the dip's depth (share of the light,
        /// or metres for a hover's bob) and its flat steps.</summary>
        public float period = 1f, periodSpread = 0.3f, depth = 0.2f, dipSteps = 3f;
        /// <summary>The family's own numbers (Rendering.Pulses documents each): flame (gutter how often, how deep, burst how
        /// often, how bright); crystal (glint every n periods, edge reach m, band width m, glint gain); current (surge share);
        /// hover (rise share, settle depth, settle wiggles); rest (in share, out share, depth spread); crawl (spacings per
        /// period, spacing m, band share, band gain); beat (swell, steps); heart (second beat share, its strength, decay);
        /// throb (spike how often); gust (shiver share).</summary>
        public float[] shape = Array.Empty<float>();
    }

    /// <summary>One kind of emitter's light (luz-zonas.json "emitters"; World.EmitterLight): its silhouette grown in flat
    /// steps, what each step adds, the light it throws on the ground, and its material's rhythm. Each emitter draws its own
    /// period within <c>period ± periodSpread</c> and its own phase.</summary>
    [Serializable]
    public sealed class EmitterLightDef : PulseDef
    {
        /// <summary>How far (m) the silhouette grows at each step, inner first (two or three steps).</summary>
        public float[] steps = { 0.08f, 0.2f };
        /// <summary>Light each step adds (stacked: the inner step is the sum of all).</summary>
        public float[] gains = { 0.5f, 0.3f };
        /// <summary>Overall strength (the material's intensity).</summary>
        public float intensity = 1f;
        /// <summary>The light on the ground: half-width and height (m) of the band at the emitter's foot, its steps (share
        /// of the width, inner first) and what each adds. No steps: none.</summary>
        public float poolHalfWidth = 1.2f, poolHeight = 0.18f;
        public float[] poolSteps = Array.Empty<float>(), poolGains = Array.Empty<float>();
        /// <summary>Heat over it: how far (m) the shimmer's strands sway (0 = none).</summary>
        public float sway;
        /// <summary>Its own opaque surface colours, hottest first (a kiln's mouth, molten metal and its crust): exact
        /// palette colours (the background palette's ramp in the forge).</summary>
        public string[] colors = Array.Empty<string>();
        /// <summary>A glowing stalk (algae, a jelly's strands; halos-agua): the light's share in each flat band down the
        /// stalk, root first (algae: brightest at the tips, the last is highest). Empty: one band.</summary>
        public float[] along = Array.Empty<float>();
        /// <summary>A glowing stalk: half-width (m) of the bright core drawn along it, and what the core adds.</summary>
        public float coreWidth, coreGain;
        /// <summary>A glowing stalk: how far (share of its period) each band's phase runs behind the one above it, so the
        /// light's dip runs down the stalk as a ripple.</summary>
        public float ripple;
        /// <summary>A glowing stalk: how close (m) its tip must come to the surface below for a glint there (0 = never).</summary>
        public float glintReach;
        /// <summary>Light inside a body (a jelly's bell): the silhouette shrunk to each share, outer first, and what each
        /// adds (stacked: the innermost is the brightest).</summary>
        public float[] inner = Array.Empty<float>(), innerGains = Array.Empty<float>();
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
        /// <summary>The emitters' light (luces-emisor): how a lamp, a fire, a crystal, a relic, a barrier, the forge's
        /// molten metal grow their glow from their own shape and the rhythm of their material.</summary>
        public EmitterLightDef[] emitters = Array.Empty<EmitterLightDef>();
        /// <summary>The rhythms of things that are not emitters' light (pulsos-propios): a relic's hover, the rest altar's
        /// breath, the golem's core, a node's throb.</summary>
        public PulseDef[] pulses = Array.Empty<PulseDef>();

        /// <summary>The pulse block of that kind, or null.</summary>
        public PulseDef PulseFor(string kind)
        {
            if (pulses == null) return null;
            foreach (var p in pulses) if (p != null && p.kind == kind) return p;
            return null;
        }

        /// <summary>The emitter block of that kind, or null.</summary>
        public EmitterLightDef EmitterFor(string kind)
        {
            if (emitters == null) return null;
            foreach (var e in emitters) if (e != null && e.kind == kind) return e;
            return null;
        }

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
            Shader.SetGlobalVector("_NucleoShaftDir", new Vector4(l.shaftTilt * Mathf.Deg2Rad, Mathf.Max(0f, l.shaftDepth), Mathf.Clamp01(l.shaftNear), Mathf.Max(0.1f, l.shaftDensity)));
        }
    }
}
