using System;
using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>One hero prop of the title: a model held at a fixed place on the 640x360 grid, at a depth in front of the set.</summary>
    [Serializable]
    public sealed class TitlePropDef
    {
        /// <summary>Resources name of the .obj.txt (without ".txt"), written by tools/art/titulo_piedra.py.</summary>
        public string model;
        /// <summary>Distance from the camera (m): nearer than <see cref="TitleLookDef.heroDepth"/>, so it stays sharp.</summary>
        public float distance = 10f;
        /// <summary>Size on the grid (px): the model's width, or its height when <see cref="byHeight"/>.</summary>
        public float sizePx = 300f;
        /// <summary>True: <see cref="sizePx"/> is the model's height (its unit height); false: its width.</summary>
        public bool byHeight;
        /// <summary>Grid point (px, y down) where the model's pivot (bottom centre) sits.</summary>
        public float[] pivotPx = { 320f, 360f };
        /// <summary>Rotation (degrees): x tilts the top away from the camera, y turns it.</summary>
        public float[] rotation = { 0f, 0f, 0f };
        /// <summary>Own key light: world direction to the light (the title's lantern, the core below the frame).</summary>
        public float[] key = { 0f, 1f, -1f };
        /// <summary>Stone ramp (hex: shadow, mid, light, highlight), from the palette.</summary>
        public string[] stone = { "26232c", "3f3b45", "5f5a5c", "837b75" };
        /// <summary>Moss ramp (hex: shadow, mid, light, light).</summary>
        public string[] moss = { "1d4a2c", "2b6b35", "3e8c3a", "5ea83f" };
        /// <summary>Lit amount for the mid, light and highlight bands (the toon ramp's steps).</summary>
        public float[] bands = { 0.08f, 0.45f, 0.85f };
        /// <summary>Core light leaking through cracks in the stone (0 none), and its pulse (rad/s, depth 0-1).</summary>
        public float crackGlow, crackSpeed = 1.75f, crackDepth = 0.5f;
        /// <summary>Crack light colour (hex).</summary>
        public string crackColor = "f5b45c";
        /// <summary>A second light on the prop: world direction, the share of facing that takes it (0 off), colour (hex).</summary>
        public float[] rim = { 0f, 1f, 0f }; public float rimShare; public string rimColor = "9fb4e8";
        /// <summary>Slow breath: the prop rises and sinks this many grid px over <see cref="breathSeconds"/>.</summary>
        public float breathPx, breathSeconds = 3.6f;
    }

    /// <summary>The eyes of the golem's head: amber, glowing with the core's breath, blinking now and then.</summary>
    [Serializable]
    public sealed class TitleEyesDef
    {
        /// <summary>Eye ramp (hex) and glow (emission strength of the light colour).</summary>
        public string[] ramp = { "d97a3e", "f5b45c", "f2d27a", "fffbe3" };
        /// <summary>Emission colour (hex) and its strength at the top and bottom of the breath.</summary>
        public string glow = "f5b45c"; public float glowHigh = 1.1f, glowLow = 0.7f;
        /// <summary>A blink every <see cref="blinkEvery"/> s, eyes shut for <see cref="blinkSeconds"/> s.</summary>
        public float blinkEvery = 6.5f, blinkSeconds = 0.16f;
    }

    /// <summary>The title's look: props, eyes, the blurred set behind (Resources/titulo.json; plan in design/arte/titulo.md).</summary>
    [Serializable]
    public sealed class TitleLookDef
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>The carved letters HEART OF TELLUR.</summary>
        public TitlePropDef letters = new();
        /// <summary>The golem's head, close up, looking at the camera.</summary>
        public TitlePropDef head = new();
        /// <summary>The head's eyes.</summary>
        public TitleEyesDef eyes = new();
        /// <summary>The title's light over the set (blended over the zone's own: colours, exposure, contrast); none = the zone's.</summary>
        public ZoneLightDef light;
        /// <summary>Pixels nearer than this (view m) are hero props: lit by their own key, not by the zone's light.</summary>
        public float heroDepth = 16f;
        /// <summary>The set behind: blurred from this view depth (m), over a disc of this radius (low px; 0 = sharp).</summary>
        public float blurFrom = 18f, blurRadius = 2f;
        /// <summary>Grid gap (px) between the letters' bottom and the subtitle.</summary>
        public float subtitleGap = 4f;
        /// <summary>The menu's first slot top (grid px) and the slots' spacing (px between slabs).</summary>
        public float slotsTop = 104f, slotGap = 5f;

        /// <summary>Parses the json, or the defaults when it is missing or broken.</summary>
        public static TitleLookDef FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new TitleLookDef();
            try { return JsonUtility.FromJson<TitleLookDef>(json) ?? new TitleLookDef(); }
            catch (ArgumentException e) { Debug.LogWarning("[Title] titulo.json: " + e.Message); return new TitleLookDef(); }
        }
    }

    /// <summary>
    /// The title's hero props (design/arte/titulo.md): the carved stone letters at the top and the golem's head close up at
    /// the bottom, both rendered by the pixel rig with the toon shader under their own key light, held fixed on the grid
    /// while the set behind drifts (and is blurred by the composite). Built once, shown while the title is open.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after PixelCameraRig.LateUpdate has snapped the camera this frame
    public sealed class TitleProps : MonoBehaviour
    {
        /// <summary>Resources name of the look's data.</summary>
        public const string Resource = "titulo";

        /// <summary>The look in use.</summary>
        public TitleLookDef Def { get; private set; }
        /// <summary>Grid y (px, from the top) of the letters' lowest point: the subtitle goes under it.</summary>
        public float LogoBottomPx { get; private set; }

        Transform letters, head;
        Vector3 lettersSize, headSize;
        readonly List<Material> mats = new();
        Material eyeMat;
        Color eyeGlow;
        float shownAt;
        bool eyesShut;

        /// <summary>Builds the props from <paramref name="toon"/> (Nucleo/Toon); null models leave that prop out.</summary>
        public void Build(Shader toon)
        {
            var ta = Resources.Load<TextAsset>(Resource);
            Def = TitleLookDef.FromJson(ta != null ? ta.text : null);
            letters = Prop("TitleLetters", Def.letters, toon, out lettersSize);
            head = Prop("TitleHead", Def.head, toon, out headSize);
            ColorUtility.TryParseHtmlString("#" + Def.eyes.glow, out eyeGlow);
            gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the props (and the composite's title treatment).</summary>
        public void Show(bool on)
        {
            if (on && !gameObject.activeSelf) shownAt = Time.time;
            gameObject.SetActive(on);
            if (Def?.light != null && !string.IsNullOrEmpty(Def.light.biome)) ZoneLight.SetOverride(on ? Def.light : null, on ? 1f : 0f);
            Shader.SetGlobalVector("_NucleoTitle", on && Def != null ? new Vector4(Def.heroDepth, Def.blurFrom, Def.blurRadius, 0f) : Vector4.zero);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_NucleoTitle", Vector4.zero);
            foreach (var m in mats) if (m != null) Destroy(m);
        }

        Transform Prop(string name, TitlePropDef d, Shader toon, out Vector3 size)
        {
            size = Vector3.one;
            var ta = d != null && !string.IsNullOrEmpty(d.model) ? Resources.Load<TextAsset>(d.model) : null;
            if (ta == null) { Debug.LogWarning($"[Title] no model {d?.model}"); return null; }
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var pivot = new GameObject("Model").transform; // the model's own rotation, about its bottom centre
            pivot.SetParent(root, false);
            pivot.localRotation = Quaternion.Euler(Get(d.rotation, 0), Get(d.rotation, 1), Get(d.rotation, 2));
            Material stone = Mat(toon, d.stone, d), moss = Mat(toon, d.moss, d);
            moss.SetFloat("_CrackGlow", 0f);
            var b = new Bounds(); bool any = false;
            foreach (var p in ObjLoader.Load(ta.text, name))
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(pivot, false);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var ms = new Material[p.Materials.Count];
                for (int i = 0; i < ms.Length; i++)
                    ms[i] = p.Materials[i] == "moss" ? moss : p.Materials[i] == "eye" ? (eyeMat ??= EyeMat(toon)) : stone;
                r.sharedMaterials = ms;
                if (!any) { b = p.Mesh.bounds; any = true; } else b.Encapsulate(p.Mesh.bounds);
            }
            size = b.size;
            return root;
        }

        Material Mat(Shader toon, string[] ramp, TitlePropDef d)
        {
            var m = new Material(toon);
            string[] names = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
            for (int i = 0; i < 4; i++) m.SetColor(names[i], Hex(ramp != null && ramp.Length > 0 ? ramp[Mathf.Min(i, ramp.Length - 1)] : "808080"));
            if (d.bands != null && d.bands.Length == 3) { m.SetFloat("_BandMid", d.bands[0]); m.SetFloat("_BandLight", d.bands[1]); m.SetFloat("_BandHigh", d.bands[2]); }
            var k = new Vector3(Get(d.key, 0), Get(d.key, 1), Get(d.key, 2)).normalized;
            m.SetVector("_OwnKey", new Vector4(k.x, k.y, k.z, 1f));
            m.SetFloat("_CorruptImmune", 1f);
            var rk = new Vector3(Get(d.rim, 0), Get(d.rim, 1), Get(d.rim, 2)).normalized;
            m.SetVector("_OwnRim", new Vector4(rk.x, rk.y, rk.z, d.rimShare));
            m.SetColor("_OwnRimColor", Hex(d.rimColor));
            m.SetFloat("_CrackGlow", d.crackGlow);
            m.SetColor("_CrackColor", Hex(d.crackColor));
            m.SetVector("_CrackPulse", new Vector4(d.crackSpeed, d.crackDepth, 1.5f, 0f));
            mats.Add(m);
            return m;
        }

        Material EyeMat(Shader toon)
        {
            var e = Def.eyes;
            var m = new Material(toon);
            string[] names = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
            for (int i = 0; i < 4; i++) m.SetColor(names[i], Hex(e.ramp[Mathf.Min(i, e.ramp.Length - 1)]));
            var k = new Vector3(Get(Def.head.key, 0), Get(Def.head.key, 1), Get(Def.head.key, 2)).normalized;
            m.SetVector("_OwnKey", new Vector4(k.x, k.y, k.z, 1f));
            m.SetFloat("_CorruptImmune", 1f);
            mats.Add(m);
            return m;
        }

        /// <summary>The eyes' glow at <paramref name="t"/> s since the title was shown: the core's breath, and shut (0)
        /// during a blink.</summary>
        public static float EyeGlow(TitleEyesDef e, float t, float period)
        {
            if (e.blinkEvery > 0f && t > e.blinkEvery * 0.5f)
            {
                float k = (t - e.blinkEvery * 0.5f) % e.blinkEvery;
                if (k < e.blinkSeconds) return 0f;
            }
            float breath = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, period));
            return Mathf.Lerp(e.glowLow, e.glowHigh, breath);
        }

        /// <summary>The pixel rig whose camera the props ride (set by the game).</summary>
        public PixelCameraRig Rig;

        void LateUpdate() => Place();

        /// <summary>Holds the props on the grid for the frame the rig has just snapped (runs after the rig's LateUpdate):
        /// they ride the camera, so the set behind slides past them.</summary>
        public void Place()
        {
            var rig = Rig;
            var cam = rig != null ? rig.ColorCamera : null;
            if (cam == null || Def == null) return;
            float t = Time.time - shownAt;
            Quaternion rot = cam.transform.rotation;
            float texel = rig.TexelWorld, plane = Mathf.Max(0.01f, rig.PlaneDistance);
            // the camera sits on whole texels; the composite then slides the picture by the sub-texel rest. A prop rides
            // the snapped camera plus that rest scaled to its depth, so it holds still on screen instead of shimmering.
            Vector4 so = Shader.GetGlobalVector("_NucleoSubOffset");
            Vector3 snapped = Quaternion.Inverse(rot) * cam.transform.position;
            Vector3 sub = new(so.x * texel, so.y * texel, 0f);
            float gw = PixelUi.Width, gh = PixelUi.Height;
            void Hold(Transform root, TitlePropDef d, Vector3 size)
            {
                if (root == null) return;
                float mpp = texel * d.distance / plane; // metres per grid pixel at the prop's depth
                float breath = d.breathPx > 0f ? Mathf.Round(Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, d.breathSeconds)) * d.breathPx) : 0f;
                var at = new Vector3((Get(d.pivotPx, 0) - gw / 2f) * mpp, (gh / 2f - Get(d.pivotPx, 1) + breath) * mpp, d.distance);
                Vector3 camLocal = snapped + sub * (d.distance / plane) + at;
                root.SetPositionAndRotation(rot * camLocal, rot);
                float unit = d.byHeight ? size.y : size.x;
                root.localScale = Vector3.one * (d.sizePx * mpp / Mathf.Max(0.001f, unit));
            }
            Hold(letters, Def.letters, lettersSize);
            Hold(head, Def.head, headSize);
            LogoBottomPx = Get(Def.letters.pivotPx, 1);
            if (eyeMat != null)
            {
                float g = EyeGlow(Def.eyes, t, TitleScreen.CorePulsePeriod);
                bool shut = g <= 0f;
                if (shut != eyesShut)
                {
                    // shut: the lids are the head's own stone; open: the amber ramp again
                    eyesShut = shut;
                    string[] names = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
                    var ramp = shut ? Def.head.stone : Def.eyes.ramp;
                    for (int i = 0; i < 4; i++) eyeMat.SetColor(names[i], Hex(ramp[Mathf.Min(i, ramp.Length - 1)]));
                }
                eyeMat.SetColor("_Emission", eyeGlow * g);
            }
        }

        static float Get(float[] a, int i) => a != null && a.Length > i ? a[i] : 0f;

        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    }
}
