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
    /// Visual style test (2026-12-01): a side-on meadow with a turquoise pool, the stone giant and a cave mouth blocked by
    /// grey corruption. The giant strikes the ground and the colour spreads back from the blow.
    /// Built entirely in code at startup. Command line:
    /// <c>-nucleoShots "0.8:01-corrupcion,3.0:02-onda"</c> captures PNGs at those timeline seconds into
    /// <c>-nucleoOut &lt;dir&gt;</c> and quits; <c>-nucleoNoPalette</c>, <c>-nucleoNoOutline</c> switch the passes off;
    /// <c>-nucleoMute</c> silences audio; <c>-nucleoSeq "start:count:interval:prefix"</c> captures a frame sequence.
    /// Without shots the strike loops forever.
    /// </summary>
    public sealed class VisualTestScene : MonoBehaviour
    {
        [SerializeField] Shader toonShader;
        [SerializeField] Shader grassShader;
        [SerializeField] Shader waterShader;
        [SerializeField] Shader compositeShader;

        /// <summary>Timeline second at which the fist lands.</summary>
        public const float ImpactTime = 2.0f;
        const float LoopLength = 13f;
        const float WaterLevel = -0.35f;
        const float PoolA = -1.2f, PoolB = 4.6f;
        const float ZFront = -2.5f, ZBack = 9f;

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

        static Color Hex(string h) => NucleoPalette.Hex(h);

        // ---------- terrain ----------
        static float Height(float x)
        {
            float h = 0.12f * Mathf.Sin(x * 0.35f) + 0.08f * Mathf.Sin(x * 0.9f + 1f);
            // Pool basin.
            if (x > PoolA && x < PoolB)
            {
                float k = Mathf.Sin((x - PoolA) / (PoolB - PoolA) * Mathf.PI);
                h -= 1.5f * Mathf.Pow(k, 0.6f);
            }
            // Gentle rise toward the cliff.
            h += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17f, 22f, x)) * 3f;
            return h;
        }

        static float HeightXZ(float x, float z)
        {
            float h = Height(x);
            // The basin narrows toward the back so the pool reads as a pond, not a trench.
            if (x > PoolA && x < PoolB && z > 4f) h = Mathf.Lerp(h, 0.1f, Mathf.InverseLerp(4f, 6.5f, z));
            return h + ProcMesh.Noise3(new Vector3(x * 0.4f, 0, z * 0.4f), 7) * 0.12f + Mathf.Max(0, z - 6f) * 0.15f;
        }

        Material Toon(string shadow, string mid, string light, string high, float moss = 0f, float fog = 0f)
        {
            var m = new Material(toonShader);
            m.SetColor("_ColShadow", Hex(shadow)); m.SetColor("_ColMid", Hex(mid));
            m.SetColor("_ColLight", Hex(light)); m.SetColor("_ColHigh", Hex(high));
            m.SetFloat("_MossAmount", moss); m.SetFloat("_FogAmount", fog);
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

        void Awake()
        {
            ParseArgs();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Shader.SetGlobalFloat("_NucleoWaterLevel", WaterLevel);

            // Light: warm sun from the upper left, slightly in front, so the visible flanks are lit.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex("fff1d6");
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.Euler(42f, 38f, 0f);

            BuildWorld();

            rig = new GameObject("PixelCameraRig").AddComponent<PixelCameraRig>();
            rig.Init(compositeShader, Hex("7dc0e8"));
            if (Environment.GetCommandLineArgs().Contains("-nucleoNoPalette")) rig.Composite.SetFloat("_PaletteOn", 0);
            if (Environment.GetCommandLineArgs().Contains("-nucleoNoOutline")) { rig.Composite.SetFloat("_OutlineDark", 1); rig.Composite.SetFloat("_CreaseLight", 1); }
            rig.Rotation = Quaternion.Euler(12f, 0f, 0f);
            Vector3 look = new(5.8f, 4.4f, 1f);
            cameraHome = look - rig.Rotation * Vector3.forward * 40f;
            rig.Position = cameraHome;
        }

        void BuildWorld()
        {
            var stoneLit = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", moss: 0.35f);
            var stoneDark = Toon("26232c", "3f3b45", "5f5a5c", "837b75", moss: 0.3f);
            var cliff = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", moss: 0.45f);
            var glow = Toon("d97a3e", "f5b45c", "f2d27a", "fffbe3");
            glow.SetColor("_Emission", Hex("d97a3e") * 0.4f);
            var soil = Toon("3a2921", "5a3d2b", "7f5738", "a6784b");
            var ground = Toon("1d4a2c", "2b6b35", "3e8c3a", "5ea83f");
            var caveDark = Toon("110e17", "110e17", "1c1924", "1c1924");
            var crystal = Toon("3b3545", "554c63", "777a81", "b8b9bd");
            crystal.SetFloat("_CorruptImmune", 1f);
            var trunk = Toon("3a2921", "5a3d2b", "7f5738", "7f5738");
            var leaves = Toon("1d4a2c", "2b6b35", "3e8c3a", "8ac74b");
            leaves.SetFloat("_Sway", 1f);
            var hills = Toon("2a5a58", "3c7a6c", "5b9b85", "84b9a0", fog: 0.1f);
            var hillsFar = Toon("3c7a6c", "5b9b85", "84b9a0", "aacfc0", fog: 0.25f);
            hills.SetFloat("_NoOutline", 1); hillsFar.SetFloat("_NoOutline", 1);

            // Terrain: top (grass coloured, the blades sit on it) and the rough front cliff face.
            Put("TerrainTop", ProcMesh.TerrainTop(HeightXZ, -16f, 26f, ZFront, ZBack, 0.25f), ground, Vector3.zero);
            Put("TerrainFront", ProcMesh.TerrainFront(x => HeightXZ(x, ZFront), -16f, 26f, ZFront, -7f, 0.5f, 3), soil, Vector3.zero);

            // Water.
            var water = new Material(waterShader);
            water.SetColor("_ColShallow", Hex("4fd0c4")); water.SetColor("_ColMidWater", Hex("22a6a6"));
            water.SetColor("_ColDeepWater", Hex("168089")); water.SetColor("_ColFoam", Hex("e8fff8")); water.SetColor("_ColGlint", Hex("a6eedf"));
            Put("Water", ProcMesh.Water(PoolA, PoolB, ZFront - 0.02f, 7f, WaterLevel, x => HeightXZ(x, ZFront), 0.25f), water, Vector3.zero, null, false);

            // Rocks around the pool and the meadow.
            int seed = 500;
            void Boulder(Vector3 p, Vector3 s, Material m, float rough = 0.25f) =>
                Put("Rock", ProcMesh.Rock(seed++, s, 1, rough, 0.3f), m, p);
            Boulder(new Vector3(-1.4f, -0.1f, -1.2f), new Vector3(1.2f, 0.8f, 1.0f), stoneLit);
            Boulder(new Vector3(4.9f, 0.0f, -1.6f), new Vector3(1.6f, 1.0f, 1.2f), stoneLit);
            Boulder(new Vector3(2.1f, -0.6f, 0.4f), new Vector3(0.9f, 0.7f, 0.8f), stoneLit);
            Boulder(new Vector3(-10.5f, 0.1f, -1.8f), new Vector3(1.3f, 0.9f, 1.1f), stoneLit);
            Boulder(new Vector3(9.0f, 0.2f, -2.0f), new Vector3(0.9f, 0.6f, 0.8f), stoneLit);

            BuildCave(cliff, stoneDark, caveDark, crystal);

            // Trees: trunks and blobby canopies that sway.
            void Tree(Vector3 p, float s)
            {
                Put("Trunk", ProcMesh.Rock(seed++, new Vector3(0.55f, 2.6f, 0.55f) * s, 0, 0.1f), trunk, p + new Vector3(0, 1.2f * s, 0));
                for (int k = 0; k < 4; k++)
                {
                    Vector3 o = new Vector3(ProcMesh.Hash(k, seed, 0, 1) * 0.9f, 2.6f + k * 0.35f + ProcMesh.Hash(k, seed, 1, 1) * 0.3f, ProcMesh.Hash(k, seed, 2, 1) * 0.6f) * s;
                    var g = Put("Canopy", ProcMesh.Rock(seed++, new Vector3(2.0f, 1.5f, 1.8f) * s * (1f - k * 0.15f), 1, 0.25f), leaves, p);
                    g.transform.position = p + o;
                }
            }
            Tree(new Vector3(-13f, HeightXZ(-13f, 6f), 6f), 1.2f);
            Tree(new Vector3(-9.5f, HeightXZ(-9.5f, 7.5f), 7.5f), 1.0f);
            Tree(new Vector3(-6.8f, HeightXZ(-6.8f, 5.5f), 5.5f), 0.9f);
            Tree(new Vector3(7.5f, HeightXZ(7.5f, 7f), 7f), 1.1f);
            Tree(new Vector3(10.5f, HeightXZ(10.5f, 8f), 8f), 0.85f);

            // Distant hills, hazed.
            for (int k = 0; k < 8; k++)
            {
                float x = -20f + k * 6.5f + ProcMesh.Hash(k, 9, 0, 2) * 2.5f;
                Put("Hill", ProcMesh.Rock(seed++, new Vector3(9f, 4.5f + 1.5f * ProcMesh.Hash(k, 9, 1, 2), 4f), 1, 0.15f, 0.5f), hills, new Vector3(x, -0.6f, 15f), null, false);
                Put("HillFar", ProcMesh.Rock(seed++, new Vector3(12f, 8f + 2f * ProcMesh.Hash(k, 9, 2, 2), 5f), 1, 0.12f, 0.5f), hillsFar, new Vector3(x + 3f, -2.2f, 24f), null, false);
            }

            BuildGrass();

            giant = new GameObject("StoneGiant").AddComponent<StoneGiant>();
            giant.transform.SetParent(transform, false);
            giant.transform.position = new Vector3(-5.2f, HeightXZ(-5.2f, 0f) - 0.05f, 0f);
            giant.transform.localScale = Vector3.one * 1.3f;
            var gStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", moss: 0.3f);
            var gStoneDark = Toon("26232c", "3f3b45", "5f5a5c", "837b75", moss: 0.25f);
            gStone.SetFloat("_CorruptImmune", 1); gStoneDark.SetFloat("_CorruptImmune", 1); glow.SetFloat("_CorruptImmune", 1);
            giant.Build(gStone, gStoneDark, glow);

            field = gameObject.AddComponent<CorruptionField>();
            foreach (Transform c in transform)
                if (c.name == "Crystal") field.AddCrystal(c);
            field.Apply(0f);
        }

        void BuildCave(Material cliff, Material dark, Material caveDark, Material crystal)
        {
            int seed = 800;
            void R(float x, float y, float z, float sx, float sy, float sz, Material m) =>
                Put("CliffRock", ProcMesh.Rock(seed++, new Vector3(sx, sy, sz), 1, 0.22f, 0.2f), m, new Vector3(x, y, z));
            // Layered slabs (strata) around the mouth (x 13.8..16.2, height ~3.4), mass behind.
            R(19.5f, 3.0f, 5.5f, 13f, 8f, 5f, dark);
            R(12.4f, 0.9f, 0.8f, 2.6f, 1.9f, 2.6f, cliff);
            R(12.1f, 2.6f, 1.0f, 2.4f, 1.6f, 2.6f, cliff);
            R(17.6f, 1.0f, 0.8f, 2.8f, 2.1f, 2.8f, cliff);
            R(17.9f, 2.8f, 1.0f, 2.8f, 1.6f, 2.8f, cliff);
            R(15.0f, 4.1f, 1.0f, 6.6f, 1.5f, 3.0f, cliff);
            R(16.4f, 5.4f, 1.8f, 8.0f, 1.5f, 3.4f, cliff);
            R(21.0f, 3.6f, 1.4f, 5.0f, 3.2f, 3.6f, cliff);
            R(21.5f, 6.6f, 2.4f, 7.0f, 1.8f, 3.6f, cliff);
            R(18.2f, 6.8f, 2.8f, 6.0f, 1.3f, 3.0f, cliff);
            R(24.5f, 1.6f, 1.2f, 5.0f, 3.4f, 4.0f, cliff);
            // The dark inside.
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(hole.GetComponent<Collider>());
            hole.name = "CaveDark";
            hole.transform.SetParent(transform, false);
            hole.transform.position = new Vector3(15.0f, 1.6f, 2.4f);
            hole.transform.localScale = new Vector3(4.4f, 4.0f, 1f);
            hole.GetComponent<MeshRenderer>().sharedMaterial = caveDark;
            // Corruption crystals blocking the mouth.
            for (int k = 0; k < 9; k++)
            {
                float x = 13.4f + k * 0.42f + ProcMesh.Hash(k, 1, 0, 4) * 0.2f;
                float len = 1.6f + 1.8f * (ProcMesh.Hash(k, 2, 0, 4) * 0.5f + 0.5f);
                var go = Put("Crystal", ProcMesh.Spike(k + 40, len, 0.55f), crystal, new Vector3(x, HeightXZ(x, -0.6f) - 0.1f, -0.9f + ProcMesh.Hash(k, 3, 0, 4) * 0.6f));
                go.transform.rotation = Quaternion.Euler(ProcMesh.Hash(k, 4, 0, 4) * 18f, k * 40f, ProcMesh.Hash(k, 5, 0, 4) * 28f);
            }
            // A few stray crystals in the meadow and the pool shore.
            float[] xs = { 6.2f, 8.4f, 10.8f, 0.6f };
            for (int k = 0; k < xs.Length; k++)
            {
                float x = xs[k];
                var go = Put("Crystal", ProcMesh.Spike(k + 60, 1.1f + 0.5f * (k % 2), 0.4f), crystal, new Vector3(x, HeightXZ(x, -1f) - 0.05f, -1.0f + k * 0.4f));
                go.transform.rotation = Quaternion.Euler(10f, k * 70f, -15f + k * 9f);
            }
        }

        void BuildGrass()
        {
            var roots = new List<Vector3>();
            var heights = new List<float>();
            var flowers = new List<Color>();
            Color[] flowerCols = { Hex("f2d27a"), Hex("f4faf4"), Hex("e89ab0") };
            const float spacing = 0.085f;
            int i = 0;
            for (float z = ZFront + 0.05f; z < ZBack; z += spacing)
                for (float x = -16f; x < 22f; x += spacing)
                {
                    i++;
                    float jx = x + ProcMesh.Hash(i, 0, 0, 21) * spacing * 0.5f, jz = z + ProcMesh.Hash(i, 1, 0, 21) * spacing * 0.5f;
                    float y = HeightXZ(jx, jz);
                    if (y < WaterLevel + 0.08f) continue;                 // no grass under water
                    if (jx > 12.2f && jz > 0.0f) continue;                // under the cliff
                    float patch = ProcMesh.Noise3(new Vector3(jx * 0.5f, 0, jz * 0.5f), 31) * 0.5f + 0.5f;
                    float h = (0.16f + 0.28f * patch) * (0.7f + 0.3f * (ProcMesh.Hash(i, 2, 0, 21) * 0.5f + 0.5f));
                    if (jz < ZFront + 0.6f) h *= 1.25f;                   // tall fringe on the front edge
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
            // Impact shake: a few texels, decaying fast. The rig snaps it to the grid.
            float since = t - ImpactTime;
            Vector3 shake = Vector3.zero;
            if (since >= 0f && since < 0.45f)
            {
                float a = (1f - since / 0.45f) * 0.12f;
                shake = new Vector3(Mathf.Sin(since * 71f), Mathf.Sin(since * 53f + 1f), 0) * a;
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

    static class ArgExt
    {
        public static bool Contains(this string[] a, string s) => Array.IndexOf(a, s) >= 0;
    }
}
