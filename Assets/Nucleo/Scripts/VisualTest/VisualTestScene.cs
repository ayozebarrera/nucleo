using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// Visual style test (2026-12-01, pass 2): side-on meadow, a pond, the stone giant (CC-BY golem) and a cave mouth
    /// (Kenney CC0 cave kit) blocked by grey corruption. The giant strikes the ground and colour spreads from the blow.
    /// Built in code at startup from procedural terrain/grass plus third-party models (Assets/Art/CREDITS.md).
    /// Command line: <c>-nucleoShots "0.8:01-corrupcion,3.0:02-onda"</c> captures PNGs at those timeline seconds into
    /// <c>-nucleoOut &lt;dir&gt;</c> and quits; <c>-nucleoZoom lejos|medio|cerca</c> picks the scale;
    /// <c>-nucleoNoPalette</c>, <c>-nucleoNoOutline</c> switch passes off; <c>-nucleoMute</c> silences audio;
    /// <c>-nucleoSeq "start:count:interval:prefix"</c> captures a frame sequence. Without shots the strike loops.
    /// </summary>
    public sealed class VisualTestScene : MonoBehaviour
    {
        [SerializeField] Shader toonShader;
        [SerializeField] Shader grassShader;
        [SerializeField] Shader waterShader;
        [SerializeField] Shader compositeShader;
        [SerializeField] TextAsset golemModel;
        [SerializeField] TextAsset[] models;

        /// <summary>Timeline second at which the fist lands.</summary>
        public const float ImpactTime = 2.0f;
        const float LoopLength = 13f;
        const float WaterLevel = -0.35f;
        const float PoolA = -2.6f, PoolB = 4.2f, PoolZ0 = -0.9f, PoolZ1 = 5.2f;
        const float ZFront = -2.5f, ZBack = 10f;
        const float WorldX0 = -32f, WorldX1 = 44f;

        PixelCameraRig rig;
        StoneGiant giant;
        CorruptionField field;
        Vector3 cameraHome;
        float t0 = -1f;
        bool struck;
        readonly List<(float t, string name)> shots = new();
        string outDir;
        int frames;
        float seqStart = -1f, seqInterval; int seqCount; string seqPrefix;
        readonly Dictionary<string, TextAsset> modelByName = new();
        Material stoneLit, moss, soil, trunk, leaves, caveStone, caveDark, hillStone;

        static Color Hex(string h) => NucleoPalette.Hex(h);
        static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;

        // ---------- terrain ----------
        static float Height(float x)
        {
            float h = 0.12f * Mathf.Sin(x * 0.35f) + 0.08f * Mathf.Sin(x * 0.9f + 1f);
            h += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 30f, x)) * 4f;   // rise beyond the cave
            h += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-20f, -28f, x)) * 2f; // and on the far left
            return h;
        }

        // The pond is a basin set back from the front edge, so the cliff face below the meadow is never cut.
        static float Basin(float x, float z)
        {
            if (x <= PoolA || x >= PoolB || z <= PoolZ0 || z >= PoolZ1) return 0f;
            float kx = Mathf.Sin((x - PoolA) / (PoolB - PoolA) * Mathf.PI);
            float kz = Mathf.Sin((z - PoolZ0) / (PoolZ1 - PoolZ0) * Mathf.PI);
            return -1.3f * Mathf.Pow(kx * kz, 0.5f);
        }

        static float HeightXZ(float x, float z) =>
            Height(x) + Basin(x, z) + ProcMesh.Noise3(new Vector3(x * 0.4f, 0, z * 0.4f), 7) * 0.12f + Mathf.Max(0, z - 6f) * 0.15f;

        static float G(float x, float z = 0f) => HeightXZ(x, z) - 0.05f;

        Material Toon(string shadow, string mid, string light, string high, float mossAmt = 0f, float fog = 0f)
        {
            var m = new Material(toonShader);
            m.SetColor("_ColShadow", Hex(shadow)); m.SetColor("_ColMid", Hex(mid));
            m.SetColor("_ColLight", Hex(light)); m.SetColor("_ColHigh", Hex(high));
            m.SetFloat("_MossAmount", mossAmt); m.SetFloat("_FogAmount", fog);
            m.SetColor("_MossShadow", Hex("1d4a2c")); m.SetColor("_MossMid", Hex("2b6b35")); m.SetColor("_MossLight", Hex("5ea83f"));
            m.SetColor("_FogColor", Hex("a2d4ef"));
            return m;
        }

        GameObject Put(string name, Mesh mesh, Material m, Vector3 pos, Transform parent = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // Kenney material names -> Nucleo materials.
        Material MapMaterial(string kenney, string model)
        {
            switch (kenney)
            {
                case "grass": return moss;
                case "leafsGreen": return leaves;
                case "woodBark": return trunk;
                case "colormap": return caveStone;
                default: return model.StartsWith("log") || model.StartsWith("stump") ? trunk : stoneLit; // dirt, _defaultMat
            }
        }

        /// <summary>Places a third-party model scaled to <paramref name="height"/> (world), standing on <paramref name="pos"/>.</summary>
        GameObject PutModel(string name, Vector3 pos, float height, float yaw = 0f, Material forceAll = null)
        {
            if (!modelByName.TryGetValue(name, out TextAsset asset)) { Debug.LogError("[VisualTest] missing model " + name); return new GameObject(name); }
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            var parts = ObjLoader.Load(asset.text, name);
            Bounds b = parts[0].Mesh.bounds;
            foreach (var p in parts) b.Encapsulate(p.Mesh.bounds);
            float s = height / Mathf.Max(0.001f, b.size.y);
            foreach (var p in parts)
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var mats = new Material[p.Materials.Count];
                for (int i = 0; i < mats.Length; i++) mats[i] = forceAll != null ? forceAll : MapMaterial(p.Materials[i], name);
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            root.transform.localScale = Vector3.one * s;
            return root;
        }

        void Awake()
        {
            ParseArgs();
            foreach (var m in models) if (m != null) modelByName[m.name.Replace(".obj", "")] = m;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Shader.SetGlobalFloat("_NucleoWaterLevel", WaterLevel);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex("fff1d6");
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.Euler(42f, 38f, 0f);

            BuildWorld();

            // Zoom presets: world metres per low-res pixel and low-res height.
            string zoom = "lejos";
            string[] a = Environment.GetCommandLineArgs();
            int zi = Array.IndexOf(a, "-nucleoZoom");
            if (zi >= 0 && zi + 1 < a.Length) zoom = a[zi + 1];
            (float texel, int lowH) = zoom switch { "cerca" => (0.056f, 270), "medio" => (0.05f, 360), _ => (0.065f, 360) };

            rig = new GameObject("PixelCameraRig").AddComponent<PixelCameraRig>();
            rig.Init(compositeShader, Hex("7dc0e8"), texel, lowH);
            if (Arg("-nucleoNoPalette")) rig.Composite.SetFloat("_PaletteOn", 0);
            if (Arg("-nucleoNoOutline")) { rig.Composite.SetFloat("_OutlineDark", 1); rig.Composite.SetFloat("_CreaseLight", 1); }
            rig.Rotation = Quaternion.Euler(18f, 0f, 0f);
            // Put the meadow's front edge about 27% up the screen.
            float viewH = rig.ViewHeight;
            Vector3 look = new(5.5f, -0.5f + 0.27f * viewH, 1f);
            cameraHome = look - rig.Rotation * Vector3.forward * 40f;
            rig.Position = cameraHome;
            Debug.Log($"[VisualTest] zoom {zoom}: {viewH * 16f / 9f:F1} x {viewH:F1} m on screen, giant {giant.Height:F1} m");
        }

        void BuildWorld()
        {
            stoneLit = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", mossAmt: 0.3f);
            moss = Toon("1d4a2c", "2b6b35", "3e8c3a", "5ea83f");
            soil = Toon("3a2921", "5a3d2b", "7f5738", "a6784b");
            trunk = Toon("3a2921", "5a3d2b", "7f5738", "7f5738");
            leaves = Toon("1d4a2c", "2b6b35", "3e8c3a", "8ac74b");
            leaves.SetFloat("_Sway", 1f);
            caveStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", mossAmt: 0.45f);
            caveDark = Toon("110e17", "110e17", "1c1924", "1c1924");
            hillStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", mossAmt: 0.75f);
            var ground = Toon("1d4a2c", "2b6b35", "3e8c3a", "5ea83f");
            var crystal = Toon("3b3545", "554c63", "777a81", "b8b9bd");
            crystal.SetFloat("_CorruptImmune", 1f);
            var hills = Toon("2a5a58", "3c7a6c", "5b9b85", "84b9a0", fog: 0.1f);
            var hillsFar = Toon("3c7a6c", "5b9b85", "84b9a0", "aacfc0", fog: 0.25f);
            hills.SetFloat("_NoOutline", 1); hillsFar.SetFloat("_NoOutline", 1);

            Put("TerrainTop", ProcMesh.TerrainTop(HeightXZ, WorldX0, WorldX1, ZFront, ZBack, 0.25f), ground, Vector3.zero);
            Put("TerrainFront", ProcMesh.TerrainFront(x => HeightXZ(x, ZFront), WorldX0, WorldX1, ZFront, -9f, 0.5f, 3), soil, Vector3.zero);

            // Pond: a flat surface; the meadow around the basin hides its edges.
            var water = new Material(waterShader);
            water.SetColor("_ColShallow", Hex("4fd0c4")); water.SetColor("_ColMidWater", Hex("22a6a6"));
            water.SetColor("_ColDeepWater", Hex("168089")); water.SetColor("_ColFoam", Hex("e8fff8")); water.SetColor("_ColGlint", Hex("a6eedf"));
            var wm = new Mesh { name = "Pond" };
            wm.vertices = new[] { new Vector3(PoolA, WaterLevel, PoolZ0), new Vector3(PoolB, WaterLevel, PoolZ0), new Vector3(PoolA, WaterLevel, PoolZ1), new Vector3(PoolB, WaterLevel, PoolZ1) };
            wm.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            wm.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            wm.RecalculateBounds();
            Put("Water", wm, water, Vector3.zero, null, false);

            // Meadow dressing (Kenney Nature Kit).
            PutModel("tree_detailed", new Vector3(-17f, G(-17f, 6f), 6f), 5.5f, 20f);
            PutModel("tree_detailed", new Vector3(-12.5f, G(-12.5f, 7.5f), 7.5f), 6.5f, 70f);
            PutModel("tree_default", new Vector3(-9.5f, G(-9.5f, 4.5f), 4.5f), 5f, 140f);
            PutModel("tree_fat", new Vector3(-21f, G(-21f, 3.5f), 3.5f), 4.5f, 10f);
            PutModel("tree_default", new Vector3(7.5f, G(7.5f, 7.5f), 7.5f), 5.5f, 200f);
            PutModel("tree_detailed", new Vector3(11f, G(11f, 8.5f), 8.5f), 6f, 30f);
            PutModel("tree_default", new Vector3(28f, G(28f, 6f), 6f), 5.5f, 90f);
            PutModel("tree_detailed", new Vector3(33f, G(33f, 3f), 3f), 6f, 10f);
            PutModel("plant_bushLarge", new Vector3(-14.5f, G(-14.5f, 1.5f), 1.5f), 1.1f, 30f);
            PutModel("plant_bushDetailed", new Vector3(-3.6f, G(-3.6f, 6f), 6f), 0.9f, 0f);
            PutModel("plant_bushLarge", new Vector3(9.5f, G(9.5f, 3f), 3f), 1.0f, 120f);
            PutModel("plant_bush", new Vector3(24f, G(24f, 1f), 1f), 0.8f, 0f);
            PutModel("rock_largeA", new Vector3(-3.2f, G(-3.2f, 0.2f), 0.2f), 0.9f, 40f);
            PutModel("rock_largeC", new Vector3(4.6f, G(4.6f, 1.2f), 1.2f), 1.0f, 200f);
            PutModel("rock_tallA", new Vector3(-24f, G(-24f, 1f), 1f), 3.2f, 10f);
            PutModel("rock_largeD", new Vector3(21f, G(21f, -1.5f), -1.5f), 1.0f, 0f);
            PutModel("stone_largeA", new Vector3(-8.8f, G(-8.8f, -1.7f), -1.7f), 0.6f, 0f);
            PutModel("log", new Vector3(2f, G(2f, 6.6f), 6.6f), 0.6f, 15f);
            PutModel("stump_old", new Vector3(-19f, G(-19f, -1.2f), -1.2f), 0.7f, 0f);
            PutModel("mushroom_redGroup", new Vector3(-16.4f, G(-16.4f, 4.8f), 4.8f), 0.45f, 0f);

            BuildCave(crystal);

            // Distant hills, hazed.
            int seed = 500;
            for (int k = 0; k < 11; k++)
            {
                float x = -30f + k * 7f + ProcMesh.Hash(k, 9, 0, 2) * 2.5f;
                Put("Hill", ProcMesh.Rock(seed++, new Vector3(10f, 4.5f + 1.5f * ProcMesh.Hash(k, 9, 1, 2), 4f), 1, 0.15f, 0.5f), hills, new Vector3(x, -2.4f, 16f), null, false);
                Put("HillFar", ProcMesh.Rock(seed++, new Vector3(13f, 8f + 2f * ProcMesh.Hash(k, 9, 2, 2), 5f), 1, 0.12f, 0.5f), hillsFar, new Vector3(x + 3f, -5.0f, 25f), null, false);
            }

            BuildGrass();

            giant = new GameObject("StoneGiant").AddComponent<StoneGiant>();
            giant.transform.SetParent(transform, false);
            giant.transform.position = new Vector3(-7f, G(-7f), 0f);
            giant.transform.localScale = Vector3.one * 2.8f;
            var gStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", mossAmt: 0.3f);
            var gStoneDark = Toon("26232c", "3f3b45", "5f5a5c", "837b75", mossAmt: 0.25f);
            gStone.SetFloat("_CorruptImmune", 1); gStoneDark.SetFloat("_CorruptImmune", 1);
            giant.Build(golemModel, gStone, gStoneDark);

            field = gameObject.AddComponent<CorruptionField>();
            field.Center = new Vector3(8.5f, 0f, 2f);
            field.Radius = 12.5f;
            foreach (Transform c in transform)
                if (c.name == "Crystal") field.AddCrystal(c);
            field.Apply(0f);
        }

        void BuildCave(Material crystal)
        {
            const float cx = 17f;
            // Rock arch, opening facing the camera; its own depth is the tunnel.
            var gate = PutModel("gate-rock", new Vector3(cx, G(cx), 1.2f), 5.2f, 0f, caveStone);
            var gb = Bounds(gate);
            if (gb.size.z > gb.size.x) { gate.transform.rotation = Quaternion.Euler(0, 90, 0); gb = Bounds(gate); }
            Debug.Log($"[VisualTest] cave arch {gb.size.x:F1} x {gb.size.y:F1} x {gb.size.z:F1}");
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(hole.GetComponent<Collider>());
            hole.name = "CaveDark";
            hole.transform.SetParent(transform, false);
            hole.transform.position = new Vector3(cx, G(cx) + 2.3f, gb.min.z + 0.6f);
            hole.transform.localScale = new Vector3(gb.size.x * 0.5f, 4.7f, 1f);
            hole.GetComponent<MeshRenderer>().sharedMaterial = caveDark;

            // A mossy rock hill swallowing the arch: big rough boulders, high moss so their tops read as grass.
            float gx0 = gb.min.x, gx1 = gb.max.x;
            int seed = 900;
            void Hill(float x, float y, float z, float sx, float sy, float sz) =>
                Put("CaveHill", ProcMesh.Rock(seed++, new Vector3(sx, sy, sz), 2, 0.16f, 0.35f), hillStone, new Vector3(x, y, z));
            Hill(cx + 0.5f, 2.2f, 5.2f, 13f, 9f, 8f);
            Hill(cx - 5.2f, 0.4f, 3.0f, 5.5f, 4.2f, 5f);
            Hill(cx + 6.8f, 1.2f, 3.2f, 8f, 6.5f, 6f);
            Hill(cx + 12f, 2.5f, 5f, 12f, 10f, 9f);
            Hill(cx + 0.3f, 5.4f, 3.4f, 7.5f, 3.2f, 4.5f);
            PutModel("template-detail", new Vector3(gx0 - 0.5f, G(gx0), -0.4f), 2.2f, 20f, caveStone);
            PutModel("rock_largeB", new Vector3(gx0 - 2.4f, G(gx0 - 2.4f), -0.9f), 1.1f, 0f);
            PutModel("rock_tallB", new Vector3(gx1 + 1.2f, G(gx1 + 1.2f), -0.5f), 2.0f, 60f);
            PutModel("plant_bushLarge", new Vector3(gx1 + 2.6f, G(gx1 + 2.6f, -1f), -1f), 1.0f, 60f);

            // Corruption crystals blocking the mouth.
            for (int k = 0; k < 9; k++)
            {
                float x = gx0 + 0.6f + k * (gb.size.x - 1.2f) / 8f + ProcMesh.Hash(k, 1, 0, 4) * 0.2f;
                float len = 1.4f + 1.6f * (ProcMesh.Hash(k, 2, 0, 4) * 0.5f + 0.5f);
                var go = Put("Crystal", ProcMesh.Spike(k + 40, len, 0.45f), crystal, new Vector3(x, G(x) - 0.1f, gb.min.z + 0.3f + ProcMesh.Hash(k, 3, 0, 4) * 0.4f));
                go.transform.rotation = Quaternion.Euler(ProcMesh.Hash(k, 4, 0, 4) * 18f, k * 40f, ProcMesh.Hash(k, 5, 0, 4) * 28f);
            }
            float[] xs = { 6.2f, 9.0f, 12.0f, 1.0f, -1.5f };
            for (int k = 0; k < xs.Length; k++)
            {
                float x = xs[k], z = -1.4f + k * 0.5f;
                var go = Put("Crystal", ProcMesh.Spike(k + 60, 1.0f + 0.5f * (k % 2), 0.35f), crystal, new Vector3(x, HeightXZ(x, z) - 0.05f, z));
                go.transform.rotation = Quaternion.Euler(10f, k * 70f, -15f + k * 9f);
            }
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        void BuildGrass()
        {
            var roots = new List<Vector3>();
            var heights = new List<float>();
            var flowers = new List<Color>();
            Color[] flowerCols = { Hex("f2d27a"), Hex("f4faf4"), Hex("e89ab0") };
            const float spacing = 0.095f;
            int i = 0;
            for (float z = ZFront + 0.05f; z < ZBack; z += spacing)
                for (float x = WorldX0; x < WorldX1; x += spacing)
                {
                    i++;
                    float jx = x + ProcMesh.Hash(i, 0, 0, 21) * spacing * 0.5f, jz = z + ProcMesh.Hash(i, 1, 0, 21) * spacing * 0.5f;
                    float y = HeightXZ(jx, jz);
                    if (y < WaterLevel + 0.08f) continue;              // no grass under water
                    if (jx > 14f && jx < 20.5f && jz > 0.5f) continue;  // inside the cave
                    float patch = ProcMesh.Noise3(new Vector3(jx * 0.5f, 0, jz * 0.5f), 31) * 0.5f + 0.5f;
                    float h = (0.16f + 0.3f * patch) * (0.7f + 0.3f * (ProcMesh.Hash(i, 2, 0, 21) * 0.5f + 0.5f));
                    if (jz < ZFront + 0.6f) h *= 1.25f;
                    roots.Add(new Vector3(jx, y - 0.02f, jz));
                    heights.Add(h);
                    bool flower = ProcMesh.Hash(i, 3, 0, 21) > 0.985f && patch > 0.4f;
                    Color fc = flowerCols[(i / 7) % flowerCols.Length];
                    flowers.Add(flower ? new Color(fc.linear.r, fc.linear.g, fc.linear.b, 1f) : new Color(0, 0, 0, 0));
                }
            var grass = new Material(grassShader);
            grass.SetColor("_ColDeep", Hex("1d4a2c")); grass.SetColor("_ColDark", Hex("2b6b35"));
            grass.SetColor("_ColMid", Hex("3e8c3a")); grass.SetColor("_ColLight", Hex("5ea83f")); grass.SetColor("_ColTip", Hex("8ac74b"));
            Put("Grass", ProcMesh.Grass(roots, heights, flowers, 21), grass, Vector3.zero, null, false);
            Debug.Log($"[VisualTest] grass blades: {roots.Count}");
        }

        // ---------- timeline & capture ----------
        void ParseArgs()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-nucleoShots")
                    foreach (string s in a[i + 1].Split(','))
                    {
                        string[] p = s.Split(':');
                        if (p.Length == 2) shots.Add((float.Parse(p[0], CultureInfo.InvariantCulture), p[1]));
                    }
                if (a[i] == "-nucleoOut") outDir = a[i + 1];
                if (a[i] == "-nucleoSeq")
                {
                    string[] p = a[i + 1].Split(':');
                    seqStart = float.Parse(p[0], CultureInfo.InvariantCulture); seqCount = int.Parse(p[1]);
                    seqInterval = float.Parse(p[2], CultureInfo.InvariantCulture); seqPrefix = p[3];
                }
            }
            if (Array.IndexOf(a, "-nucleoMute") >= 0) AudioListener.volume = 0f;
            shots.Sort((x, y) => x.t.CompareTo(y.t));
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.persistentDataPath, "shots");
        }

        bool Capturing => shots.Count > 0 || seqStart >= 0f;

        void Update()
        {
            frames++;
            if (frames == 30) t0 = Time.time; // let shaders compile and the first frames settle
            if (t0 < 0) { Drive(0f); return; }
            float t = Time.time - t0;
            if (!Capturing) t %= LoopLength;
            Drive(t);

            if (shots.Count > 0 && t >= shots[0].t)
            {
                var s = shots[0]; shots.RemoveAt(0);
                StartCoroutine(Capture(Path.Combine(outDir, s.name + ".png"), shots.Count == 0 && seqStart < 0f));
            }
            if (seqStart >= 0f && seqCount > 0 && t >= seqStart)
            {
                string name = $"{seqPrefix}-{seqCount:000}.png";
                seqStart += seqInterval; seqCount--;
                StartCoroutine(Capture(Path.Combine(outDir, name), seqCount == 0 && shots.Count == 0));
            }
        }

        void Drive(float t)
        {
            if (t < ImpactTime) { if (struck) { field.ResetField(); struck = false; } }
            else if (!struck) { field.Strike(giant.ImpactPoint, ImpactTime); struck = true; }
            giant.Pose(t, ImpactTime);
            field.Apply(t);
            float since = t - ImpactTime;
            Vector3 shake = Vector3.zero;
            if (since >= 0f && since < 0.45f)
            {
                float amp = (1f - since / 0.45f) * 0.15f;
                shake = new Vector3(Mathf.Sin(since * 71f), Mathf.Sin(since * 53f + 1f), 0) * amp;
            }
            rig.Position = cameraHome + rig.Rotation * shake;
        }

        IEnumerator Capture(string path, bool quitAfter)
        {
            yield return new WaitForEndOfFrame();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[VisualTest] shot {path} ({tex.width}x{tex.height}) at t={Time.time - t0:F2}");
            Destroy(tex);
            if (quitAfter) Application.Quit();
        }
    }
}
