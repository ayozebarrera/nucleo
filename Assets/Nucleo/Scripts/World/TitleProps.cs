using System;
using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>One material of the title's scene, by its name in the model ("usemtl").</summary>
    [Serializable]
    public sealed class TitleMaterialDef
    {
        /// <summary>Material name in the .obj.txt.</summary>
        public string name;
        /// <summary>Toon ramp (hex: shadow, mid, light, highlight), from the palette.</summary>
        public string[] ramp = { "26232c", "3f3b45", "5f5a5c", "837b75" };
        /// <summary>Moss on up-facing faces by the shader (0 none) and its ramp (shadow, mid, light).</summary>
        public float moss; public string[] mossRamp = { "1d4a2c", "2b6b35", "3e8c3a" };
        /// <summary>Wind sway (Nucleo/Toon _Sway): parts named "sway_*" bend from their own base.</summary>
        public float sway;
        /// <summary>Drawn from both sides (grass blades).</summary>
        public bool twoSided;
        /// <summary>A little light of its own (hex, strength 0 = none): flowers catching the sun.</summary>
        public string emission; public float emissionK;
    }

    /// <summary>The title's look (Resources/titulo.json; plan in design/arte/titulo.md): one 3D scene held on the 640x360
    /// grid in front of the blurred set, its materials, its own key light, and where the menu goes.</summary>
    [Serializable]
    public sealed class TitleLookDef
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Resources name of the scene's .obj.txt (without ".txt"), written by tools/art/titulo_piedra.py.</summary>
        public string model = "titulo-ladera.obj";
        /// <summary>Distance from the camera (m) to the model's origin (the letters' plane).</summary>
        public float distance = 14f;
        /// <summary>Grid size (px) of <see cref="unitsWide"/> model units.</summary>
        public float sizePx = 520f;
        /// <summary>Model units that span <see cref="sizePx"/> (the letters' width).</summary>
        public float unitsWide = 10f;
        /// <summary>Grid point (px, y down) where the model's origin (the letters' bottom centre) sits.</summary>
        public float[] pivotPx = { 320f, 74f };
        /// <summary>Rotation (degrees) of the model: x tips the top away from the camera.</summary>
        public float[] rotation = { 0f, 0f, 0f };
        /// <summary>Own key light: world direction to the light (the late sun).</summary>
        public float[] key = { -0.4f, 0.8f, -0.5f };
        /// <summary>Lit amount for the toon ramp's mid, light and highlight bands.</summary>
        public float[] bands = { 0.08f, 0.45f, 0.85f };
        /// <summary>The scene's materials; a name not listed is drawn with the first.</summary>
        public TitleMaterialDef[] materials = Array.Empty<TitleMaterialDef>();
        /// <summary>Biome of the set behind (its sky, far layers, light block in luz-zonas.json).</summary>
        public string biome = "titulo";
        /// <summary>Pixels nearer than this (view m) are the scene: lit by its own key, not by the zone's light.</summary>
        public float heroDepth = 22f;
        /// <summary>The set behind: blurred from this view depth (m), over a disc of this radius (low px; 0 = sharp).</summary>
        public float blurFrom = 24f, blurRadius = 2f;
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
    /// The title's scene (design/arte/titulo.md): the carved stone letters sunk in a grassy slope with tufts, flowers and the
    /// game's golem, rendered by the pixel rig with the toon shader under its own key light and held fixed on the grid while
    /// the set behind drifts (and is blurred by the composite). Built once, shown while the title is open.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after PixelCameraRig.LateUpdate has snapped the camera this frame
    public sealed class TitleProps : MonoBehaviour
    {
        /// <summary>Resources name of the look's data.</summary>
        public const string Resource = "titulo";

        /// <summary>The look in use.</summary>
        public TitleLookDef Def { get; private set; }
        /// <summary>Grid y (px, from the top) of the letters' bottom: the subtitle goes under it.</summary>
        public float LogoBottomPx => Def != null && Def.pivotPx != null && Def.pivotPx.Length > 1 ? Def.pivotPx[1] : 74f;
        /// <summary>The pixel rig whose camera the scene rides (set by the game).</summary>
        public PixelCameraRig Rig;

        Transform root;
        readonly List<Material> mats = new();

        /// <summary>Builds the scene with <paramref name="toon"/> (Nucleo/Toon); a missing model leaves the title bare.</summary>
        public void Build(Shader toon)
        {
            var ta = Resources.Load<TextAsset>(Resource);
            Def = TitleLookDef.FromJson(ta != null ? ta.text : null);
            var model = !string.IsNullOrEmpty(Def.model) ? Resources.Load<TextAsset>(Def.model) : null;
            gameObject.SetActive(false);
            if (model == null) { Debug.LogWarning($"[Title] no model {Def.model}"); return; }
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
                var mesh = p.Mesh;
                if (p.Name.StartsWith("sway_", StringComparison.Ordinal)) mesh = FromBase(mesh, go.transform);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var ms = new Material[p.Materials.Count];
                for (int i = 0; i < ms.Length; i++) ms[i] = byName.TryGetValue(p.Materials[i], out var m) ? m : fallback;
                r.sharedMaterials = ms;
            }
        }

        // A swaying part's mesh moved so its origin is its base (bottom centre): the toon shader's sway bends it from there.
        static Mesh FromBase(Mesh mesh, Transform t)
        {
            var b = mesh.bounds;
            var origin = new Vector3(b.center.x, b.min.y, b.center.z);
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i] -= origin;
            mesh.vertices = v;
            mesh.RecalculateBounds();
            t.localPosition = origin;
            return mesh;
        }

        /// <summary>Shows or hides the scene (and the composite's title treatment).</summary>
        public void Show(bool on)
        {
            gameObject.SetActive(on);
            Shader.SetGlobalVector("_NucleoTitle", on && Def != null ? new Vector4(Def.heroDepth, Def.blurFrom, Def.blurRadius, 0f) : Vector4.zero);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_NucleoTitle", Vector4.zero);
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
            m.SetFloat("_MossAmount", md.moss);
            m.SetColor("_MossShadow", Hex(Get(md.mossRamp, 0))); m.SetColor("_MossMid", Hex(Get(md.mossRamp, 1))); m.SetColor("_MossLight", Hex(Get(md.mossRamp, 2)));
            if (md.sway > 0f) m.SetFloat("_Sway", md.sway);
            if (md.twoSided) m.SetFloat("_Cull", 0f);
            if (!string.IsNullOrEmpty(md.emission)) m.SetColor("_Emission", Hex(md.emission) * md.emissionK);
            mats.Add(m);
            return m;
        }

        void LateUpdate() => Place();

        /// <summary>Holds the scene on the grid for the frame the rig has just snapped (runs after the rig's LateUpdate): it
        /// rides the camera, so the set behind slides past it.</summary>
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
