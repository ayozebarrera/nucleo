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
    /// Visual style test 03 (2026-12-01): one metroidvania room — a mossy cave chamber seen side-on through a perspective
    /// camera, composed in depth layers (dark foreground silhouettes, the play plane, a hazy lit background), with light
    /// shafts and floating spores. The ~2.4 m stone giant strikes the floor and colour returns to the grey, corrupted
    /// right side of the room, where crystals block the exit.
    /// Command line: <c>-nucleoLook pixel|suave</c> (pixel = 640x360 ×3 with palette; suave = full resolution, no palette);
    /// <c>-nucleoShots "0.8:01-corrupcion,3.0:02-onda"</c> captures PNGs at those timeline seconds into
    /// <c>-nucleoOut &lt;dir&gt;</c> and quits; <c>-nucleoNoOutline</c>; <c>-nucleoMute</c>;
    /// <c>-nucleoSeq "start:count:interval:prefix"</c> captures a frame sequence. Without shots the strike loops.
    /// </summary>
    public sealed class VisualTestScene : MonoBehaviour
    {
        [SerializeField] Shader toonShader;
        [SerializeField] Shader grassShader;
        [SerializeField] Shader waterShader;
        [SerializeField] Shader compositeShader;
        [SerializeField] Shader lightShader;
        [SerializeField] TextAsset golemModel;
        [SerializeField] TextAsset[] models;

        /// <summary>Timeline second at which the fist lands.</summary>
        public const float ImpactTime = 2.0f;
        const float LoopLength = 13f;
        const float PlaneDistance = 30f;   // camera to play plane (z = 0)
        const float ViewHeight = 15f;      // metres visible at the play plane
        const float GiantHeight = 2.4f;    // three heads taller than a 1.7 m person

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
        Material rock, rockDark, moss, plants, capMat, stemMat, caveDark, crystal;
        int seed = 1000;

        static Color Hex(string h) => NucleoPalette.Hex(h);
        static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
        static string ArgValue(string a, string fallback)
        {
            string[] v = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(v, a);
            return i >= 0 && i + 1 < v.Length ? v[i + 1] : fallback;
        }

        // ---------- floor ----------
        static float Floor(float x, float z)
        {
            float h = 0.18f * Mathf.Sin(x * 0.45f) + 0.1f * Mathf.Sin(x * 1.3f + 2f);
            h += ProcMesh.Noise3(new Vector3(x * 0.6f, 0, z * 0.6f), 11) * 0.15f;
            h += Mathf.Max(0f, z - 4.5f) * 0.7f;                   // floor curls up into the back wall
            h += Mathf.Max(0f, Mathf.Abs(x) - 13f) * 0.9f;         // and into the side walls
            return h;
        }

        static float G(float x, float z = 0f) => Floor(x, z) - 0.05f;

        Material Toon(string shadow, string mid, string light, string high, float mossAmt = 0f)
        {
            var m = new Material(toonShader);
            m.SetColor("_ColShadow", Hex(shadow)); m.SetColor("_ColMid", Hex(mid));
            m.SetColor("_ColLight", Hex(light)); m.SetColor("_ColHigh", Hex(high));
            m.SetFloat("_MossAmount", mossAmt);
            m.SetColor("_MossShadow", Hex("1d4a2c")); m.SetColor("_MossMid", Hex("2b6b35")); m.SetColor("_MossLight", Hex("3e8c3a"));
            return m;
        }

        GameObject Put(string name, Mesh mesh, Material m, Vector3 pos, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        GameObject Boulder(Vector3 pos, Vector3 size, Material m, float rough = 0.2f, int sub = 1) =>
            Put("Rock", ProcMesh.Rock(seed++, size, sub, rough, 0.25f), m, pos);

        // Kenney material names -> Nucleo materials.
        Material MapMaterial(string kenney, string model)
        {
            switch (kenney)
            {
                case "grass": case "leafsGreen": return plants;
                case "colorTan": case "colorRed": return capMat;
                case "colormap": return rock;
                case "_defaultMat": return model.StartsWith("mushroom") ? stemMat : rock;
                default: return rock;
            }
        }

        /// <summary>Places a third-party model scaled to <paramref name="height"/> (world), standing on <paramref name="pos"/> (or hanging from it).</summary>
        GameObject PutModel(string name, Vector3 pos, float height, float yaw = 0f, Material forceAll = null, bool hang = false)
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
                go.transform.localPosition = new Vector3(-b.center.x, hang ? -b.max.y : -b.min.y, -b.center.z);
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

            // Light from a crack in the ceiling, up and to the left, slightly in front.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex("fff1d6");
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.Euler(58f, 28f, 0f);

            // Atmosphere: haze beyond the play plane, dark silhouettes in front of it.
            Shader.SetGlobalVector("_NucleoFogColor", Hex("a9c47a").linear);
            Shader.SetGlobalVector("_NucleoFogParams", new Vector4(PlaneDistance + 2f, PlaneDistance + 26f, 0.9f, 0.5f));
            Shader.SetGlobalVector("_NucleoNearColor", Hex("0b1a12").linear);
            Shader.SetGlobalVector("_NucleoNearParams", new Vector4(PlaneDistance - 1.8f, PlaneDistance - 5f, 0.93f, 0f));

            BuildRoom();

            string look = ArgValue("-nucleoLook", "pixel");
            rig = new GameObject("PixelCameraRig").AddComponent<PixelCameraRig>();
            rig.Init(compositeShader, Hex("a9c47a"), ViewHeight, look == "suave" ? 0 : 360, PlaneDistance);
            if (look == "suave") rig.Composite.SetFloat("_PaletteOn", 0);
            if (Arg("-nucleoNoOutline")) { rig.Composite.SetFloat("_OutlineDark", 1); rig.Composite.SetFloat("_CreaseLight", 1); }
            rig.Rotation = Quaternion.Euler(4f, 0f, 0f);
            Vector3 target = new(0f, 5.6f, 0f);
            cameraHome = target - rig.Rotation * Vector3.forward * PlaneDistance;
            rig.Position = cameraHome;
            Debug.Log($"[VisualTest] look {look}: {ViewHeight * 16f / 9f:F1} x {ViewHeight:F1} m at the play plane, giant {GiantHeight} m");
        }

        void BuildRoom()
        {
            rock = Toon("0b1a12", "1b2a24", "2f4438", "4f6b52", mossAmt: 0.45f);
            rockDark = Toon("0b1a12", "0b1a12", "1b2a24", "2f4438", mossAmt: 0.35f);
            moss = Toon("1b2a24", "2b6b35", "3e8c3a", "5ea83f");
            plants = Toon("1d4a2c", "2b6b35", "3e8c3a", "8ac74b");
            plants.SetFloat("_Sway", 0.6f);
            capMat = Toon("2f4438", "4f6b52", "7d9a6e", "a9c47a");
            stemMat = Toon("4f6b52", "7d9a6e", "a9c47a", "d4e3a0");
            caveDark = Toon("0b1a12", "0b1a12", "0b1a12", "0b1a12");
            crystal = Toon("2e1636", "6b2d78", "d055c9", "f29be6");
            crystal.SetColor("_Emission", Hex("6b2d78") * 0.5f);
            crystal.SetFloat("_CorruptImmune", 1f);
            var glow = Toon("d4e3a0", "d4e3a0", "d4e3a0", "d4e3a0");
            glow.SetFloat("_NoOutline", 1);

            // Floor: mossy top, the front lip sinks into the foreground darkness.
            Put("Floor", ProcMesh.TerrainTop(Floor, -30f, 30f, -7f, 9f, 0.25f), moss, Vector3.zero);
            Put("FloorFront", ProcMesh.TerrainFront(x => Floor(x, -7f), -30f, 30f, -7f, -6f, 0.5f, 5), rockDark, Vector3.zero);

            // Back wall: many irregular boulders stacked into a rough wall, with a wide gap in the middle opening onto
            // a deeper, hazy, lit cavern. Lots of smaller pieces break the surface up (no big flat planes).
            int bk = 0;
            for (float x = -26f; x <= 26f; x += 3.1f)
            {
                if (Mathf.Abs(x) < 4.2f) continue;
                for (float y = -0.5f; y < 15f; y += 2.9f)
                {
                    bk++;
                    float sz = 3.4f + Mathf.Abs(ProcMesh.Hash(bk, 4, 0, 13)) * 1.6f - y * 0.06f;
                    float jx = ProcMesh.Hash(bk, 1, 0, 13) * 0.8f, jy = ProcMesh.Hash(bk, 2, 0, 13) * 0.6f;
                    // the gap narrows towards the top, like an arch
                    float edge = 4.2f + Mathf.Max(0f, y - 8f) * 0.5f;
                    if (Mathf.Abs(x) < edge) continue;
                    Boulder(new Vector3(x + jx, y + jy, 7.2f + Mathf.Abs(ProcMesh.Hash(bk, 5, 0, 13)) * 2.2f), new Vector3(sz * 1.15f, sz, sz), rock, 0.26f, 1);
                }
            }
            for (int k = 0; k < 6; k++) // deep cavern pillars, swallowed by the haze
            {
                float x = -11f + k * 4.4f + ProcMesh.Hash(k, 3, 0, 3) * 1.2f;
                PutModel("template-detail", new Vector3(x, -1f, 18f + 6f * (k % 2)), 12f + 4f * ProcMesh.Hash(k, 4, 0, 3), k * 50f, rock);
            }
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(back.GetComponent<Collider>());
            back.name = "DeepGlow";
            back.transform.SetParent(transform, false);
            back.transform.position = new Vector3(0, 8f, 45f);
            back.transform.localScale = new Vector3(120f, 60f, 1f);
            back.GetComponent<MeshRenderer>().sharedMaterial = glow;

            // Ceiling: heavy rock masses with a crack in the middle where the light comes in.
            for (int k = 0; k < 9; k++)
            {
                float x = -24f + k * 6f;
                if (Mathf.Abs(x) < 2f) continue; // the crack
                Boulder(new Vector3(x, 15.2f + ProcMesh.Hash(k, 5, 0, 3), 2.5f + ProcMesh.Hash(k, 6, 0, 3) * 2f), new Vector3(8f, 4.5f, 9f), rockDark, 0.22f, 2);
            }
            // Side walls.
            Boulder(new Vector3(-15.5f, 5f, 2f), new Vector3(6f, 13f, 7f), rockDark, 0.18f, 2);
            Boulder(new Vector3(-13.6f, 1.2f, -0.5f), new Vector3(3.5f, 3f, 3f), rock, 0.2f);
            Boulder(new Vector3(15.5f, 9.5f, 2f), new Vector3(6.5f, 10f, 7f), rockDark, 0.18f, 2);
            Boulder(new Vector3(17.5f, 2f, 3f), new Vector3(4f, 5f, 6f), rockDark, 0.18f, 1);

            // Exit passage on the right, blocked by corruption crystals.
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(hole.GetComponent<Collider>());
            hole.name = "ExitDark";
            hole.transform.SetParent(transform, false);
            hole.transform.position = new Vector3(13.3f, 2.4f, 2.2f);
            hole.transform.localScale = new Vector3(4.0f, 5.0f, 1f);
            hole.GetComponent<MeshRenderer>().sharedMaterial = caveDark;
            Boulder(new Vector3(13.4f, 6.4f, 1.2f), new Vector3(6.5f, 3.6f, 3.4f), rockDark, 0.22f, 2);
            Boulder(new Vector3(10.6f, 4.6f, 1.6f), new Vector3(2.4f, 3f, 2.6f), rock, 0.25f, 1);
            Boulder(new Vector3(16.2f, 2.6f, 1.0f), new Vector3(3f, 6f, 3.2f), rockDark, 0.22f, 1);
            for (int k = 0; k < 8; k++)
            {
                float x = 11.3f + k * 0.5f + ProcMesh.Hash(k, 1, 0, 4) * 0.2f;
                float len = 1.2f + 1.6f * (ProcMesh.Hash(k, 2, 0, 4) * 0.5f + 0.5f);
                var go = Put("Crystal", ProcMesh.Spike(k + 40, len, 0.32f), crystal, new Vector3(x, G(x, 0.5f) - 0.1f, 0.4f + ProcMesh.Hash(k, 3, 0, 4) * 0.5f));
                go.transform.rotation = Quaternion.Euler(ProcMesh.Hash(k, 4, 0, 4) * 18f, k * 40f, ProcMesh.Hash(k, 5, 0, 4) * 28f);
            }
            foreach (var (x, z) in new[] { (6.5f, -0.6f), (8.8f, 1.5f), (4.2f, 2.5f) })
            {
                var go = Put("Crystal", ProcMesh.Spike(seed++, 0.9f, 0.25f), crystal, new Vector3(x, G(x, z) - 0.05f, z));
                go.transform.rotation = Quaternion.Euler(8f, x * 40f, -12f);
            }

            // Ledges (platforms).
            var ledge = Toon("0b1a12", "1b2a24", "2f4438", "4f6b52", mossAmt: 0.8f);
            foreach (var (x, y, w) in new[] { (-8.4f, 3.0f, 4.2f), (-2.6f, 6.0f, 3.6f), (5.6f, 8.4f, 4.4f) })
            {
                Boulder(new Vector3(x, y, 0.6f), new Vector3(w, 1.0f, 2.8f), ledge, 0.18f, 2);
                Boulder(new Vector3(x + 0.4f, y - 0.6f, 0.9f), new Vector3(w * 0.6f, 1.0f, 2.2f), rockDark, 0.25f, 1);
            }

            // Play-plane props.
            PutModel("mushroom_tanGroup", new Vector3(-10.4f, G(-10.4f, 1f), 1f), 1.2f, 20f);
            PutModel("mushroom_redTall", new Vector3(2.6f, G(2.6f, 3f), 3f), 1.6f, 0f);
            PutModel("mushroom_tanTall", new Vector3(7.4f, G(7.4f, 2.5f), 2.5f), 2.2f, 90f);
            PutModel("plant_flatTall", new Vector3(-6.5f, G(-6.5f, 3.5f), 3.5f), 1.4f, 0f);
            PutModel("grass_leafsLarge", new Vector3(0.8f, G(0.8f, -0.8f), -0.8f), 0.6f, 30f);
            PutModel("grass_leafsLarge", new Vector3(10f, G(10f, -0.5f), -0.5f), 0.6f, 0f);
            PutModel("rock_largeA", new Vector3(-11.8f, G(-11.8f, -1f), -1f), 0.8f, 40f);
            PutModel("rock_tallB", new Vector3(4.8f, G(4.8f, 4f), 4f), 2.6f, 60f);
            for (int k = 0; k < 26; k += 2) // vines hanging from the ceiling, swaying a little
            {
                float x = -13f + k * 1.05f + ProcMesh.Hash(k, 1, 0, 6) * 0.4f;
                if (Mathf.Abs(x) < 1.6f) continue;
                float len = 1.5f + Mathf.Abs(ProcMesh.Hash(k, 2, 0, 6)) * 4.5f;
                var go = Put("Vine", ProcMesh.Spike(seed++, len, 0.07f), plants, new Vector3(x, 13.6f, 1.2f + Mathf.Abs(ProcMesh.Hash(k, 3, 0, 6)) * 3f), false);
                go.transform.rotation = Quaternion.Euler(180f, k * 17f, 0f);
            }
            for (int k = 0; k < 10; k++) // stalactites
            {
                float x = -12f + k * 2.7f + ProcMesh.Hash(k, 7, 0, 6);
                var go = Put("Stalactite", ProcMesh.Spike(seed++, 1.4f + ProcMesh.Hash(k, 8, 0, 6), 0.35f), rockDark, new Vector3(x, 13.4f, 2.5f + ProcMesh.Hash(k, 9, 0, 6)));
                go.transform.rotation = Quaternion.Euler(180f, k * 33f, 0f);
            }

            // Foreground silhouettes (in front of the play plane).
            PutModel("mushroom_tanTall", new Vector3(-11.5f, -0.6f, -5.5f), 5.5f, 30f);
            PutModel("mushroom_redTall", new Vector3(-8.3f, -0.6f, -6.5f), 3.2f, 0f);
            PutModel("plant_flatTall", new Vector3(10.5f, -0.6f, -5.5f), 3.2f, 0f);
            PutModel("plant_flatTall", new Vector3(12.5f, -0.6f, -6.2f), 4.2f, 70f);
            foreach (var (x, len) in new[] { (-11.2f, 6.5f), (-10.4f, 4.5f), (-9.7f, 5.5f), (8.6f, 4f), (9.4f, 5.5f) })
            {
                var go = Put("VineNear", ProcMesh.Spike(seed++, len, 0.16f), plants, new Vector3(x, 14.2f, -4.8f), false);
                go.transform.rotation = Quaternion.Euler(180f, x * 20f, 0f);
            }
            PutModel("mushroom_tanGroup", new Vector3(3f, -0.4f, -5.2f), 1.6f, 0f);

            BuildLight();
            BuildGrass();

            giant = new GameObject("StoneGiant").AddComponent<StoneGiant>();
            giant.transform.SetParent(transform, false);
            giant.transform.position = new Vector3(-3.6f, G(-3.6f), 0f);
            giant.transform.localScale = Vector3.one * (GiantHeight / 2.7f);
            var gStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", mossAmt: 0.3f);
            var gStoneDark = Toon("26232c", "3f3b45", "5f5a5c", "837b75", mossAmt: 0.25f);
            var core = Toon("d97a3e", "f5b45c", "f2d27a", "fffbe3");
            core.SetColor("_Emission", Hex("f5b45c") * 0.7f);
            foreach (var m in new[] { gStone, gStoneDark, core }) m.SetFloat("_CorruptImmune", 1);
            giant.Build(golemModel, gStone, gStoneDark, core);

            BuildFriend(new Vector3(-6.4f, G(-6.4f, 0.8f), 0.8f));

            field = gameObject.AddComponent<CorruptionField>();
            field.Center = new Vector3(8f, 3f, 2f);
            field.Radius = 9.5f;
            field.AxisScale = new Vector3(1f, 0.75f, 0.45f);
            field.EdgeSoftness = 1.6f;
            field.Wind = new Vector4(0.35f, 1.2f, 0.35f, 0.3f); // a cave draught, not a meadow wind
            foreach (Transform c in transform)
                if (c.name == "Crystal") field.AddCrystal(c);
            field.Apply(0f);
        }

        // The friend, a 1.7 m placeholder for scale: hooded coat and a warm scarf.
        void BuildFriend(Vector3 at)
        {
            var coat = Toon("1b2a24", "3a2921", "5a3d2b", "7f5738");
            var skin = Toon("5a3d2b", "a6784b", "c99e68", "c99e68");
            var scarf = Toon("5a3d2b", "d97a3e", "f5b45c", "f5b45c");
            var root = new GameObject("Friend").transform;
            root.SetParent(transform, false);
            root.position = at;
            void Part(Mesh m, Material mat, Vector3 p)
            {
                var go = new GameObject("FriendPart");
                go.transform.SetParent(root, false);
                go.transform.localPosition = p;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Part(ProcMesh.Rock(seed++, new Vector3(0.55f, 1.15f, 0.45f), 1, 0.05f), coat, new Vector3(0, 0.75f, 0));
            Part(ProcMesh.Rock(seed++, new Vector3(0.3f, 0.32f, 0.3f), 1, 0.04f), skin, new Vector3(0.04f, 1.5f, 0));
            Part(ProcMesh.Rock(seed++, new Vector3(0.38f, 0.3f, 0.4f), 1, 0.05f), coat, new Vector3(-0.03f, 1.58f, 0));
            Part(ProcMesh.Rock(seed++, new Vector3(0.42f, 0.12f, 0.42f), 1, 0.05f), scarf, new Vector3(0, 1.3f, 0));
            Part(ProcMesh.Rock(seed++, new Vector3(0.16f, 0.4f, 0.16f), 0, 0.05f), coat, new Vector3(0.08f, 0.18f, -0.1f));
            Part(ProcMesh.Rock(seed++, new Vector3(0.16f, 0.4f, 0.16f), 0, 0.05f), coat, new Vector3(-0.08f, 0.18f, 0.1f));
        }

        void BuildLight()
        {
            // God rays through the ceiling crack.
            var shaft = new Material(lightShader);
            shaft.SetColor("_Color", Hex("d4e3a0").linear);
            shaft.SetFloat("_Intensity", 0.22f);
            void Ray(float x, float tilt, float width, float z)
            {
                var m = new Mesh { name = "Ray" };
                const float len = 18f;
                m.vertices = new[] { new Vector3(-width / 2, 0, 0), new Vector3(width / 2, 0, 0), new Vector3(-width * 0.9f, -len, 0), new Vector3(width * 0.9f, -len, 0) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                m.bounds = new Bounds(new Vector3(0, -len / 2, 0), new Vector3(width * 2, len, 1));
                var go = Put("LightShaft", m, shaft, new Vector3(x, 15f, z), false);
                go.transform.rotation = Quaternion.Euler(0, 0, tilt);
            }
            Ray(-0.5f, -16f, 2.2f, 3f);
            Ray(1.2f, -19f, 1.2f, 2.2f);
            Ray(0.2f, -13f, 3.4f, 4.5f);

            // Floating spores.
            var mote = new Material(lightShader);
            mote.SetColor("_Color", Hex("d4e3a0").linear);
            mote.SetFloat("_Intensity", 0.9f);
            mote.SetFloat("_Mote", 1f);
            mote.SetFloat("_MoteSize", 0.07f);
            mote.SetFloat("_Drift", 0.5f);
            const int n = 260;
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var c = new List<Vector4>(n * 4); var tri = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var p = new Vector4(ProcMesh.Hash(i, 1, 0, 9) * 14f, 6.5f + ProcMesh.Hash(i, 2, 0, 9) * 6f, 1.5f + ProcMesh.Hash(i, 3, 0, 9) * 4.5f, ProcMesh.Hash(i, 4, 0, 9) * 0.5f + 0.5f);
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; c.Add(p); }
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4;
                tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b + 1; tri[i * 6 + 4] = b + 3; tri[i * 6 + 5] = b + 2;
            }
            var mm = new Mesh { name = "Spores" };
            mm.vertices = v; mm.uv = uv; mm.SetUVs(1, c); mm.triangles = tri;
            mm.bounds = new Bounds(new Vector3(0, 6, 3), new Vector3(40, 20, 20));
            Put("Spores", mm, mote, Vector3.zero, false);
        }

        void BuildGrass()
        {
            var roots = new List<Vector3>();
            var heights = new List<float>();
            var flowers = new List<Color>();
            const float spacing = 0.075f;
            int i = 0;
            for (float z = -2.5f; z < 4.5f; z += spacing)
                for (float x = -13f; x < 13f; x += spacing)
                {
                    i++;
                    float jx = x + ProcMesh.Hash(i, 0, 0, 21) * spacing * 0.5f, jz = z + ProcMesh.Hash(i, 1, 0, 21) * spacing * 0.5f;
                    if (jx > 11f && jz > 0f) continue; // exit passage
                    float patch = ProcMesh.Noise3(new Vector3(jx * 0.7f, 0, jz * 0.7f), 31) * 0.5f + 0.5f;
                    if (patch < 0.3f) continue;        // bare patches of moss
                    float h = (0.08f + 0.22f * patch) * (0.7f + 0.3f * (ProcMesh.Hash(i, 2, 0, 21) * 0.5f + 0.5f));
                    roots.Add(new Vector3(jx, Floor(jx, jz) - 0.02f, jz));
                    heights.Add(h);
                    flowers.Add(new Color(0, 0, 0, 0));
                }
            var grass = new Material(grassShader);
            grass.SetColor("_ColDeep", Hex("1b2a24")); grass.SetColor("_ColDark", Hex("1d4a2c"));
            grass.SetColor("_ColMid", Hex("2b6b35")); grass.SetColor("_ColLight", Hex("3e8c3a")); grass.SetColor("_ColTip", Hex("5ea83f"));
            Put("Grass", ProcMesh.Grass(roots, heights, flowers, 21), grass, Vector3.zero, false);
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
            if (since >= 0f && since < 0.4f)
            {
                float amp = (1f - since / 0.4f) * 0.08f;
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
