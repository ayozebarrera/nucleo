using System;
using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>One material of the title's letters, by its name in the model ("usemtl").</summary>
    [Serializable]
    public sealed class TitleMaterialDef
    {
        /// <summary>Material name in the .obj.txt.</summary>
        public string name;
        /// <summary>Toon ramp (hex: shadow, mid, light, highlight), from the palette.</summary>
        public string[] ramp = { "26232c", "3f3b45", "5f5a5c", "837b75" };
        /// <summary>Golden veins: the golem's light through the cracks (Nucleo/Toon _CrackGlow, 0 none), their colour and
        /// pulse (x speed rad/s, y depth 0-1, z sharpness), the same effect as the golem gathering energy.</summary>
        public float crackGlow; public string crackColor = "f5b45c";
        /// <summary>How much the stone darkens around the veins (the golem's 0.45 turns the title's grey olive once
        /// snapped to the palette, so the letters keep their stone).</summary>
        public float crackDarken = 0.1f;
        /// <summary>Vein pattern frequency per model unit (the golem's 5 reads as a tiled mosaic on letters this big).</summary>
        public float crackScale = 2.5f; public float[] crackPulse = { 1.745f, 0.6f, 2f };
    }

    /// <summary>The title's look (Resources/titulo.json; plan in design/arte/titulo.md): the carved letters held on the
    /// 640x360 grid in front of a blurred room of the game, their materials and own key light, and where the menu goes.</summary>
    [Serializable]
    public sealed class TitleLookDef
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Resources name of the scene's .obj.txt (without ".txt"), written by tools/art/titulo_piedra.py.</summary>
        public string model = "titulo-letras.obj";
        /// <summary>Distance from the camera (m) to the model's origin (the letters' block centre).</summary>
        public float distance = 14f;
        /// <summary>Grid size (px) of <see cref="unitsWide"/> model units.</summary>
        public float sizePx = 520f;
        /// <summary>Model units that span <see cref="sizePx"/> (the block's width) and the block's height in the same units.</summary>
        public float unitsWide = 4.47f, unitsTall = 2.82f;
        /// <summary>Grid point (px, y down) where the model's origin (the block's centre) sits.</summary>
        public float[] pivotPx = { 320f, 100f };
        /// <summary>Rotation (degrees) of the model: x tips the top away from the camera.</summary>
        public float[] rotation = { 0f, 0f, 0f };
        /// <summary>Own key light: world direction to the light.</summary>
        public float[] key = { -0.4f, 0.8f, -0.5f };
        /// <summary>Lit amount for the toon ramp's mid, light and highlight bands.</summary>
        public float[] bands = { 0.08f, 0.45f, 0.85f };
        /// <summary>The letters' materials; a name not listed is drawn with the first.</summary>
        public TitleMaterialDef[] materials = Array.Empty<TitleMaterialDef>();
        /// <summary>The room of the game drawn behind (its zone's biome and light), and the framing's centre in room metres
        /// (none: the room's centre). <c>-nucleoTitleRoom ID[:x,y]</c> overrides both (QA, trying rooms).</summary>
        public string room = "B1";
        /// <summary>Framing centre (room metres); empty = the room's centre.</summary>
        public float[] frame = Array.Empty<float>();
        /// <summary>The camera's slow sideways drift (m) and its period (s).</summary>
        public float driftAmplitude = 1.3f, driftPeriod = 28f;
        /// <summary>Pixels nearer than this (view m) are the letters: lit by their own key, not by the zone's light.</summary>
        public float heroDepth = 22f;
        /// <summary>The room behind: blurred from this view depth (m), over a disc of this radius (low px; 0 = sharp).</summary>
        public float blurFrom = 16f, blurRadius = 2f;
        /// <summary>Brightness of the blurred room (1 unchanged): a little darker so the letters and the menu stand out.</summary>
        public float backBrightness = 0.8f;
        /// <summary>Grid gap (px) between the letters' bottom and the menu.</summary>
        public float menuGap = 16f;
        /// <summary>The menu's top (grid px, at least menuGap under the letters) and the slots' spacing (px between slabs).</summary>
        public float menuTop = 200f, slotGap = 5f;

        /// <summary>The trailer logo style's parameters for this look ("a,b,c,d", see TitleProps.LogoParams; empty = the
        /// style's own); <c>-nucleoTitleLogoP</c> still wins.</summary>
        public string logoP;

        /// <summary>Parses the json, or the defaults when it is missing or broken.</summary>
        public static TitleLookDef FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new TitleLookDef();
            try { return JsonUtility.FromJson<TitleLookDef>(json) ?? new TitleLookDef(); }
            catch (ArgumentException e) { Debug.LogWarning("[Title] titulo.json: " + e.Message); return new TitleLookDef(); }
        }
    }

    /// <summary>
    /// The title's letters (design/arte/titulo.md): HEART / OF / TELLUR carved in mossy stone (tools/art/titulo_piedra.py),
    /// rendered by the pixel rig with the toon shader under their own key light and held fixed on the grid while the room
    /// behind drifts (and is blurred by the composite). Built once, shown while the title is open.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after PixelCameraRig.LateUpdate has snapped the camera this frame
    public sealed class TitleProps : MonoBehaviour
    {
        /// <summary>Resources name of the look's data.</summary>
        public const string Resource = "titulo";

        /// <summary>The look in use.</summary>
        public TitleLookDef Def { get; private set; }
        /// <summary>Grid y (px, from the top) of the letters' bottom: the menu goes under it.</summary>
        public float LogoBottomPx => Def == null ? 170f : Get(Def.pivotPx, 1) + Def.sizePx * Def.unitsTall / Mathf.Max(0.001f, Def.unitsWide) / 2f;
        /// <summary>The pixel rig whose camera the scene rides (set by the game).</summary>
        public PixelCameraRig Rig;

        /// <summary>The trailer's closing logo treatment (<c>-nucleoTitleLogoStyle A|B|C</c>, tools/press/trailer.sh; 0 = none,
        /// the title as players see it): 1 A the set behind sinks into a dark band, 2 B a dark outline and drop shadow with
        /// the core's amber light under the letters, 3 C the letters flare amber on the closing hit (over a darker set).
        /// Drawn by the composite (NucleoComposite.shader, _NucleoTitleLogo); every pixel stays on the palette.</summary>
        public int LogoStyle { get; private set; }
        /// <summary>The alternative logo build in use (<c>-nucleoTitleLogo 1..5</c>, tools/art/titulo_logos.py; 0 = the title's
        /// own letters).</summary>
        public int LogoVariant { get; private set; }

        /// <summary>How many alternative logo builds there are.</summary>
        public const int LogoVariants = 5;

        /// <summary>"1".."5" to the variant; anything else 0 (the title's own letters).</summary>
        public static int ParseLogoVariant(string s) => int.TryParse((s ?? "").Trim(), out int v) && v >= 1 && v <= LogoVariants ? v : 0;

        /// <summary>Resources name of variant <paramref name="v"/>'s overrides (its model, ramps, size and turn).</summary>
        public static string VariantResource(int v) => "titulo-logo-" + v;

        /// <summary>Lays a variant's json over <paramref name="def"/>: only the fields it names change (the room, blur and
        /// menu stay the title's).</summary>
        public static void ApplyVariant(TitleLookDef def, string json)
        {
            if (def == null || string.IsNullOrEmpty(json)) return;
            try { JsonUtility.FromJsonOverwrite(json, def); }
            catch (ArgumentException e) { Debug.LogWarning("[Title] logo variant: " + e.Message); }
        }

        /// <summary>Seconds since the closing hit (the recording's first frame), set by the game each frame.</summary>
        public float LogoClock;

        static readonly int LogoId = Shader.PropertyToID("_NucleoTitleLogo"), LogoRectId = Shader.PropertyToID("_NucleoTitleLogoRect"),
            LogoParamsId = Shader.PropertyToID("_NucleoTitleLogoP");
        Vector4 logoParams;
        Transform root;
        readonly List<Material> mats = new();

        /// <summary>"A", "B" or "C" (any case) to 1, 2 or 3; anything else 0 (no treatment).</summary>
        public static int ParseLogoStyle(string s) => (s ?? "").Trim().ToUpperInvariant() switch { "A" => 1, "B" => 2, "C" => 3, _ => 0 };

        /// <summary>The style's shader parameters (see NucleoComposite.shader), or <paramref name="over"/> ("a,b,c,d", QA tuning)
        /// where it gives them.</summary>
        public static Vector4 LogoParams(int style, string over)
        {
            var v = style switch
            {
                1 => new Vector4(0.05f, 0.35f, 0.8f, 1.15f),  // A: band brightness, outside brightness (linear), toward the deep teal, band half-height (x logo's)
                2 => new Vector4(3f, 6f, 0.3f, 2f),           // B: outline px, shadow drop px, shadow brightness, rim rows
                3 => new Vector4(0.75f, 0.35f, 1.6f, 0.95f),  // C: flare at the hit, settled glow, decay /s, set brightness
                _ => Vector4.zero,
            };
            if (string.IsNullOrEmpty(over)) return v;
            var parts = over.Split(',');
            for (int i = 0; i < 4 && i < parts.Length; i++)
                if (float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) v[i] = f;
            return v;
        }

        /// <summary>Builds the letters with <paramref name="toon"/> (Nucleo/Toon); a missing model leaves the title bare.</summary>
        public void Build(Shader toon)
        {
            var ta = Resources.Load<TextAsset>(Resource);
            Def = TitleLookDef.FromJson(ta != null ? ta.text : null);
            // -nucleoTitleCentered (the trailer's closing logo, tools/press/trailer.sh): the letters in the middle of the
            // grid, both ways, since there is no menu under them.
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-nucleoTitleCentered") >= 0) Def.pivotPx = new[] { 320f, 180f };
            // -nucleoTitleLogo N (1-5): one of the alternative logo builds (tools/art/titulo_logos.py) with its own ramps, size
            // and turn from Resources/titulo-logo-N.json laid over the look; anything else keeps the title's letters.
            int vi = Array.IndexOf(args, "-nucleoTitleLogo");
            LogoVariant = vi >= 0 && vi + 1 < args.Length ? ParseLogoVariant(args[vi + 1]) : 0;
            if (LogoVariant > 0)
            {
                var over = Resources.Load<TextAsset>(VariantResource(LogoVariant));
                if (over != null) ApplyVariant(Def, over.text);
                else Debug.LogWarning($"[Title] no {VariantResource(LogoVariant)}");
            }
            int si = Array.IndexOf(args, "-nucleoTitleLogoStyle");
            LogoStyle = si >= 0 && si + 1 < args.Length ? ParseLogoStyle(args[si + 1]) : 0;
            int pi = Array.IndexOf(args, "-nucleoTitleLogoP");
            logoParams = LogoParams(LogoStyle, pi >= 0 && pi + 1 < args.Length ? args[pi + 1] : Def.logoP);
            // -nucleoTitleNoLetters: the title view (room, camera, blur, logo treatment) with no letters, a clean plate to
            // lay 2D logo studies over (tools/art/logo2d.py).
            bool noLetters = Array.IndexOf(args, "-nucleoTitleNoLetters") >= 0;
            var model = !noLetters && !string.IsNullOrEmpty(Def.model) ? Resources.Load<TextAsset>(Def.model) : null;
            gameObject.SetActive(false);
            if (model == null) { if (!noLetters) Debug.LogWarning($"[Title] no model {Def.model}"); return; }
            root = new GameObject("TitleScene").transform;
            root.SetParent(transform, false);
            var pivot = new GameObject("Model").transform;
            pivot.SetParent(root, false);
            pivot.localRotation = Quaternion.Euler(Get(Def.rotation, 0), Get(Def.rotation, 1), Get(Def.rotation, 2));
            var byName = new Dictionary<string, Material>();
            foreach (var md in Def.materials) if (md != null && !string.IsNullOrEmpty(md.name)) byName[md.name] = Mat(toon, md);
            Material fallback = Def.materials.Length > 0 && byName.TryGetValue(Def.materials[0].name, out var f0) ? f0 : Mat(toon, new TitleMaterialDef());
            foreach (var p in ObjLoader.Load(model.text, "Title"))
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(pivot, false);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var ms = new Material[p.Materials.Count];
                for (int i = 0; i < ms.Length; i++) ms[i] = byName.TryGetValue(p.Materials[i], out var m) ? m : fallback;
                r.sharedMaterials = ms;
            }
        }

        /// <summary>Shows or hides the letters (and the composite's title treatment).</summary>
        public void Show(bool on)
        {
            gameObject.SetActive(on);
            Shader.SetGlobalVector("_NucleoTitle", on && Def != null ? new Vector4(Def.heroDepth, Def.blurFrom, Def.blurRadius, Def.backBrightness) : Vector4.zero);
            PushLogo(on);
        }

        // The trailer's logo treatment to the composite: style, clock, the letters' block on the grid (uv: centre, half size).
        void PushLogo(bool on)
        {
            if (!on || Def == null || LogoStyle == 0) { Shader.SetGlobalVector(LogoId, Vector4.zero); return; }
            float hw = Def.sizePx / 2f, hh = Def.sizePx * Def.unitsTall / Mathf.Max(0.001f, Def.unitsWide) / 2f;
            float gw = PixelUi.Width, gh = PixelUi.Height;
            Shader.SetGlobalVector(LogoId, new Vector4(LogoStyle, LogoClock, 0f, 0f));
            Shader.SetGlobalVector(LogoRectId, new Vector4(Get(Def.pivotPx, 0) / gw, 1f - Get(Def.pivotPx, 1) / gh, hw / gw, hh / gh));
            Shader.SetGlobalVector(LogoParamsId, logoParams);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_NucleoTitle", Vector4.zero);
            Shader.SetGlobalVector(LogoId, Vector4.zero);
            foreach (var m in mats) if (m != null) Destroy(m);
        }

        Material Mat(Shader toon, TitleMaterialDef md)
        {
            var m = new Material(toon) { name = "Title/" + md.name };
            string[] names = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
            for (int i = 0; i < 4; i++) m.SetColor(names[i], Hex(Get(md.ramp, i)));
            if (Def.bands != null && Def.bands.Length == 3) { m.SetFloat("_BandMid", Def.bands[0]); m.SetFloat("_BandLight", Def.bands[1]); m.SetFloat("_BandHigh", Def.bands[2]); }
            var k = new Vector3(Get(Def.key, 0), Get(Def.key, 1), Get(Def.key, 2)).normalized;
            m.SetVector("_OwnKey", new Vector4(k.x, k.y, k.z, 1f));
            m.SetFloat("_CorruptImmune", 1f);
            m.SetFloat("_MossAmount", 0f); // the moss is the model's own "moss" material
            if (md.crackGlow > 0f)
            {
                m.SetFloat("_CrackGlow", md.crackGlow);
                m.SetColor("_CrackColor", Hex(md.crackColor));
                m.SetFloat("_CrackDarken", md.crackDarken);
                m.SetFloat("_CrackScale", md.crackScale);
                m.SetVector("_CrackPulse", new Vector4(Get(md.crackPulse, 0), Get(md.crackPulse, 1), Get(md.crackPulse, 2), 0f));
            }
            mats.Add(m);
            return m;
        }

        void LateUpdate() { Place(); if (LogoStyle > 0) PushLogo(true); }

        /// <summary>Holds the letters on the grid for the frame the rig has just snapped (runs after the rig's LateUpdate): it
        /// rides the camera, so the room behind slides past it.</summary>
        public void Place()
        {
            var rig = Rig;
            var cam = rig != null ? rig.ColorCamera : null;
            if (cam == null || Def == null || root == null) return;
            Quaternion rot = cam.transform.rotation;
            float texel = rig.TexelWorld, plane = Mathf.Max(0.01f, rig.PlaneDistance);
            // the camera sits on whole texels; the composite then slides the picture by the sub-texel rest. The scene rides
            // the snapped camera plus that rest scaled to its depth, so it holds still on screen instead of shimmering.
            Vector4 so = Shader.GetGlobalVector("_NucleoSubOffset");
            Vector3 snapped = Quaternion.Inverse(rot) * cam.transform.position;
            Vector3 sub = new(so.x * texel, so.y * texel, 0f);
            float gw = PixelUi.Width, gh = PixelUi.Height;
            float d = Def.distance;
            float mpp = texel * d / plane; // metres per grid pixel at the scene's depth
            var at = new Vector3((Get(Def.pivotPx, 0) - gw / 2f) * mpp, (gh / 2f - Get(Def.pivotPx, 1)) * mpp, d);
            root.SetPositionAndRotation(rot * (snapped + sub * (d / plane) + at), rot);
            root.localScale = Vector3.one * (Def.sizePx * mpp / Mathf.Max(0.001f, Def.unitsWide));
        }

        static float Get(float[] a, int i) => a != null && a.Length > i ? a[i] : 0f;
        static string Get(string[] a, int i) => a != null && a.Length > 0 ? a[Mathf.Min(i, a.Length - 1)] : "808080";
        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    }
}
