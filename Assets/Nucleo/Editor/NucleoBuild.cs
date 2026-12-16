using System;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nucleo.EditorTools
{
    /// <summary>
    /// Batch entry points: regenerates the VisualTest scene (one object, everything else is built at runtime) and
    /// builds the macOS (and Windows) player. Adapted from The Pilgrim's Penance BuildMacOS.
    /// </summary>
    /// <example><code>Unity -batchmode -nographics -projectPath . -executeMethod Nucleo.EditorTools.NucleoBuild.BuildMacOS -quit -logFile build.log</code></example>
    public static class NucleoBuild
    {
        /// <summary>Output bundle, relative to the project root.</summary>
        public const string OutputPath = "Builds/macOS/Heart of Tellur.app";
        /// <summary>The visual-test scene.</summary>
        public const string ScenePath = "Assets/Scenes/VisualTest.unity";
        /// <summary>The movement prototype scene (first in the build: what a double click opens).</summary>

        /// <summary>The first zone (what a double click opens).</summary>
        public const string GrietaScenePath = "Assets/Scenes/Grieta.unity";

        /// <summary>Creates (or overwrites) the La Grieta zone scene.</summary>
        [MenuItem("Nucleo/Rebuild Grieta scene")]
        public static void MakeGrietaScene() => MakeGrietaScene(null);

        /// <summary>The demo's data (Resources/demo.json; design/lanzamiento/demo.md).</summary>
        public const string DemoConfigPath = "Assets/Nucleo/Data/Resources/demo.json";
        /// <summary>Where the demo's cut-down zone files are written for its build (deleted after it; never committed).</summary>
        public const string DemoGenFolder = "Assets/Nucleo/DemoGen";

        /// <summary>The scene. With <paramref name="demo"/> (the demo build) only the demo's zones and rooms
        /// (<see cref="DemoZoneFiles"/>) and music clips go in; null is the full game, unchanged.</summary>
        public static void MakeGrietaScene(DemoConfig demo)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("ZoneGame");
            var comp = go.AddComponent<Nucleo.World.ZoneGame>();
            var so = new SerializedObject(comp);
            so.FindProperty("toonShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoToon.shader");
            so.FindProperty("grassShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoGrass.shader");
            so.FindProperty("compositeShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoComposite.shader");
            so.FindProperty("lightShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoLight.shader");
            so.FindProperty("zoneFile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/Zones/grieta.json");
            so.FindProperty("golemModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Models/Golem/Golem.obj.txt");
            so.FindProperty("motorConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/giant-motor.json");
            so.FindProperty("friendDialogue").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/Dialogue/amigo.json");
            var wavs = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
                .Where(p => demo == null || !p.StartsWith("Assets/Audio/Music/") || Demo.KeepsMusic(demo, Path.GetFileNameWithoutExtension(p))).ToArray();
            var ap = so.FindProperty("audioClips"); ap.arraySize = wavs.Length;
            for (int i = 0; i < wavs.Length; i++) ap.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(wavs[i]);
            Debug.Log($"[NucleoBuild] audio clips {wavs.Length}");
            var bios = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Nucleo/Data/Biomes" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            if (demo != null) bios = bios.Where(p => DemoBiomes(demo).Contains(Path.GetFileNameWithoutExtension(p))).ToArray(); // only the shipped zones' looks
            var bp = so.FindProperty("biomeFiles"); bp.arraySize = bios.Length;
            for (int i = 0; i < bios.Length; i++) bp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(bios[i]);
            Debug.Log($"[NucleoBuild] biomes {bios.Length}");
            // Every zone file but La Grieta (the main zone): the Bosque Hundido, the prologue (El Pueblo)...
            var zoneFiles = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Nucleo/Data/Zones" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".json") && !p.EndsWith("/grieta.json")).OrderBy(p => p).ToArray();
            if (demo != null) zoneFiles = DemoZoneFiles(demo, zoneFiles);
            var ez = so.FindProperty("extraZones"); ez.arraySize = zoneFiles.Length;
            for (int i = 0; i < zoneFiles.Length; i++) ez.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(zoneFiles[i]);
            Debug.Log($"[NucleoBuild] extra zones {zoneFiles.Length}");
            so.FindProperty("storyData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/prologo-escena.json");
            so.FindProperty("endingData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/final-escena.json");
            so.FindProperty("endingBData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/final-b-escena.json");
            so.FindProperty("creditsData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/creditos.json");
            so.FindProperty("vetasData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/vetas.json");
            so.FindProperty("abilitiesData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/abilities.json");
            so.FindProperty("recogerseData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/recogerse.json");
            so.FindProperty("mapColorsData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/mapa-color.json");
            so.FindProperty("pisotonData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/pisoton.json");
            so.FindProperty("heartStonesData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/piedras-corazon.json");
            so.FindProperty("ambarData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/ambar.json");
            so.FindProperty("shopData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/tienda.json");
            so.FindProperty("campData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/campamento.json");
            so.FindProperty("enemiesData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/enemigos.json");
            so.FindProperty("aguaData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/agua.json");
            so.FindProperty("audioMixData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/audio-mix.json");
            foreach (var c in new[] { "larva", "polilla", "brote", "escarabajo", "cangrejo", "medusa", "anguila", "draco", "murcielago", "escoria", "centinela", "capataz", "ahogado", "tentaculo" })
                so.FindProperty(c + "Model").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Art/Models/Creatures/{c}.bytes");
            var fauna = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Art/Models/Fauna" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".bytes")).OrderBy(p => p).ToArray();
            var fp = so.FindProperty("faunaModels"); fp.arraySize = fauna.Length;
            for (int i = 0; i < fauna.Length; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(fauna[i]);
            Debug.Log($"[NucleoBuild] fauna models {fauna.Length}");
            so.FindProperty("guardianConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/guardian-grieta.json");
            so.FindProperty("forestGuardianConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/guardian-bosque.json");
            so.FindProperty("serpentConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/serpiente.json");
            so.FindProperty("foremanConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/capataz.json");
            so.FindProperty("wardenConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/centinela-jefe.json");
            so.FindProperty("centinelaJefeModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Models/Creatures/centinela_jefe.bytes");
            so.FindProperty("shadowConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/sombra.json");
            so.FindProperty("drownedConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Nucleo/Data/ahogado.json");
            so.FindProperty("spriteShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoSprite.shader");
            const string Q = "Assets/Art/Models/QuaterniusNature/Textures/";
            so.FindProperty("leafMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(Q + "Leaves.png");
            so.FindProperty("bushMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(Q + "Leaves_TwistedTree.png");
            so.FindProperty("grassMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(Q + "Grass.png");
            so.FindProperty("flowerMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(Q + "Flowers.png");
            var fxPngs = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/FX" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            var fxJson = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Art/FX" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".fx.json")).OrderBy(p => p).ToArray();
            var sp = so.FindProperty("fxSheets"); sp.arraySize = fxPngs.Length;
            for (int i = 0; i < fxPngs.Length; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(fxPngs[i]);
            var mp = so.FindProperty("fxMeta"); mp.arraySize = fxJson.Length;
            for (int i = 0; i < fxJson.Length; i++) mp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(fxJson[i]);
            Debug.Log($"[NucleoBuild] fx sheets {fxPngs.Length}, metas {fxJson.Length}");
            var paths = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Art/Models" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".obj.txt") && !p.Contains("/Golem/")).OrderBy(p => p).ToArray();
            var arr = so.FindProperty("models");
            arr.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(paths[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var n in new[] { "toonShader", "grassShader", "compositeShader", "lightShader", "zoneFile", "golemModel", "motorConfig" })
                if (so.FindProperty(n).objectReferenceValue == null) throw new Exception("[NucleoBuild] grieta scene missing " + n);
            EditorSceneManager.SaveScene(scene, GrietaScenePath);
            Debug.Log("[NucleoBuild] scene written " + GrietaScenePath + (demo != null ? " (demo)" : ""));
        }

        /// <summary>
        /// The demo's zone files: a zone in <c>keepZones</c> as it is; any other cut down to its <c>keepRooms</c>
        /// (<see cref="Demo.StripZone"/>, written under <see cref="DemoGenFolder"/>), or left out when none is kept.
        /// </summary>
        static string[] DemoZoneFiles(DemoConfig demo, string[] files)
        {
            var keep = new System.Collections.Generic.List<string>();
            Directory.CreateDirectory(DemoGenFolder);
            foreach (var p in files)
            {
                string text = File.ReadAllText(p);
                var z = JsonUtility.FromJson<ZoneDef>(text);
                if (Demo.KeepsZone(demo, z.zone)) { keep.Add(p); Debug.Log($"[NucleoBuild] demo zone {z.zone} whole"); continue; }
                string cut = Demo.StripZone(text, demo.keepRooms);
                if (cut == null) { Debug.Log($"[NucleoBuild] demo zone {z.zone} left out"); continue; }
                string gen = DemoGenFolder + "/" + Path.GetFileName(p);
                File.WriteAllText(gen, cut);
                AssetDatabase.ImportAsset(gen, ImportAssetOptions.ForceSynchronousImport);
                keep.Add(gen);
                Debug.Log($"[NucleoBuild] demo zone {z.zone} cut to {string.Join(",", JsonUtility.FromJson<ZoneDef>(cut).rooms.Select(r => r.id))}");
            }
            return keep.ToArray();
        }

        /// <summary>The biomes of the zones the demo ships (whole or cut down).</summary>
        static System.Collections.Generic.HashSet<string> DemoBiomes(DemoConfig demo)
        {
            var set = new System.Collections.Generic.HashSet<string>();
            foreach (var p in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json"))
            {
                var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(p));
                if (Demo.Ships(demo, z)) set.Add(z.biome);
            }
            return set;
        }

        static bool DemoArg => Array.IndexOf(Environment.GetCommandLineArgs(), "-nucleoDemo") >= 0;

        /// <summary>The demo's data, or null for the full game (no <c>-nucleoDemo</c>).</summary>
        static DemoConfig DemoFromArgs() => DemoArg ? DemoConfig.FromJson(File.ReadAllText(DemoConfigPath)) : null;

        /// <summary>The demo's identity (its own data folder beside the full game's) on top of <see cref="ApplyPlayerSettings"/>.</summary>
        static void ApplyDemoSettings()
        {
            PlayerSettings.productName = Demo.ProductName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, Demo.Identifier);
        }

        static byte[] sceneBeforeDemo;

        /// <summary>Before a demo build: keeps the full game's scene file, which the demo's scene overwrites.</summary>
        static void BeginDemo() => sceneBeforeDemo = File.Exists(GrietaScenePath) ? File.ReadAllBytes(GrietaScenePath) : null;

        /// <summary>After a demo build: the project's settings and scene back to the full game, the cut zone files gone.</summary>
        static void EndDemo()
        {
            ApplyPlayerSettings();
            // The same bytes, not a regenerated scene: its new random file IDs would leave the file modified in git.
            if (sceneBeforeDemo != null)
            {
                File.WriteAllBytes(GrietaScenePath, sceneBeforeDemo);
                AssetDatabase.ImportAsset(GrietaScenePath, ImportAssetOptions.ForceSynchronousImport);
                sceneBeforeDemo = null;
            }
            if (AssetDatabase.IsValidFolder(DemoGenFolder)) AssetDatabase.DeleteAsset(DemoGenFolder);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Creates (or overwrites) the visual-test scene with its single bootstrap object.</summary>
        [MenuItem("Nucleo/Rebuild VisualTest scene")]
        public static void MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("VisualTest");
            var comp = go.AddComponent<VisualTestScene>();
            var so = new SerializedObject(comp);
            so.FindProperty("toonShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoToon.shader");
            so.FindProperty("grassShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoGrass.shader");
            so.FindProperty("waterShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoWater.shader");
            so.FindProperty("compositeShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoComposite.shader");
            so.FindProperty("lightShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Nucleo/Shaders/NucleoLight.shader");
            so.FindProperty("golemModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Models/Golem/Golem.obj.txt");
            var paths = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Art/Models" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".obj.txt") && !p.Contains("/Golem/")).OrderBy(p => p).ToArray();
            var arr = so.FindProperty("models");
            arr.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(paths[i]);
            Debug.Log($"[NucleoBuild] models: {paths.Length}");
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var n in new[] { "toonShader", "grassShader", "waterShader", "compositeShader", "lightShader" })
                if (so.FindProperty(n).objectReferenceValue == null) throw new Exception("[NucleoBuild] missing shader " + n);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log("[NucleoBuild] scene written " + ScenePath);
        }

        /// <summary>Player identity and window settings. Idempotent.</summary>
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "Heart of Tellur"; // the data folder follows it; Loc.MigrateSaveFolder copies the old "Nucleo" saves
            PlayerSettings.companyName = "Capua Studios";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.capuastudios.nucleo");
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;
            AssetDatabase.SaveAssets();
        }

        /// <summary>Entry point for <c>-executeMethod</c>: scene, settings, build. Exits 0 on success, 1 on failure.</summary>
        public static void BuildMacOS()
        {
            var demo = DemoFromArgs();
            try
            {
                if (demo != null) BeginDemo();
                MakeGrietaScene(demo);
                // The shipped game is the one scene: the developer test scenes stay out of the player (roadmap 0b).
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GrietaScenePath, true) };
                ApplyPlayerSettings();
                // Frame timing stats (CPU/GPU ms for tools/qa/rendimiento.sh) only in the QA builds, never in the shipped app.
                PlayerSettings.enableFrameTimingStats = Out() != OutputPath && demo == null;
                if (demo != null) ApplyDemoSettings();
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { GrietaScenePath },
                    locationPathName = demo != null ? Out(DemoOutputPath) : Out(),
                    extraScriptingDefines = demo != null ? new[] { Demo.Define } : null,
                    target = BuildTarget.StandaloneOSX,
                    targetGroup = BuildTargetGroup.Standalone,
                    // -nucleoBuildDev: a development player (profiler markers, GC counter) for tools/qa/rendimiento.sh --perfil
                    options = BuildOptions.StrictMode | (Array.IndexOf(Environment.GetCommandLineArgs(), "-nucleoBuildDev") >= 0 ? BuildOptions.Development | BuildOptions.EnableDeepProfilingSupport : BuildOptions.None),
                };
                BuildReport report = BuildPipeline.BuildPlayer(opts);
                var sum = report.summary;
                Debug.Log($"[NucleoBuild] result {sum.result}, errors {sum.totalErrors}, warnings {sum.totalWarnings}, time {sum.totalTime.TotalSeconds:F0} s -> {opts.locationPathName}{(demo != null ? " (demo)" : "")}");
                PlayerSettings.enableFrameTimingStats = false; // the project setting stays off
                if (demo != null) EndDemo();
                AssetDatabase.SaveAssets();
                if (sum.result != BuildResult.Succeeded) { Fail("build " + sum.result); return; }
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e) { if (demo != null) EndDemo(); Fail(e.ToString()); }
        }

        /// <summary>The demo's macOS bundle, relative to the project root.</summary>
        public const string DemoOutputPath = "Builds/macOS-demo/Heart of Tellur Demo.app";
        /// <summary>The demo's Windows player, relative to the project root.</summary>
        public const string DemoWindowsOutputPath = "Builds/Windows-demo/HeartOfTellurDemo/Heart of Tellur Demo.exe";

        /// <summary>Output folder of the Windows build, relative to the project root.</summary>
        public const string WindowsOutputPath = "Builds/Windows/HeartOfTellur/Heart of Tellur.exe";

        /// <summary>
        /// Entry point for <c>-executeMethod</c>: same scenes and settings as <see cref="BuildMacOS"/>, for 64-bit Windows.
        /// Mono backend: IL2CPP for Windows needs a Windows host, and this is cross-built from a Mac.
        /// Exits 0 on success, 1 on failure.
        /// </summary>
        public static void BuildWindows()
        {
            var demo = DemoFromArgs();
            try
            {
                if (demo != null) BeginDemo();
                MakeGrietaScene(demo);
                // The shipped game is the one scene: the developer test scenes stay out of the player (roadmap 0b).
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GrietaScenePath, true) };
                ApplyPlayerSettings();
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                PlayerSettings.enableFrameTimingStats = false;
                if (demo != null) ApplyDemoSettings();
                var output = Out(demo != null ? DemoWindowsOutputPath : WindowsOutputPath);
                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { GrietaScenePath },
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.StrictMode,
                    extraScriptingDefines = demo != null ? new[] { Demo.Define } : null,
                };
                BuildReport report = BuildPipeline.BuildPlayer(opts);
                var sum = report.summary;
                Debug.Log($"[NucleoBuild] result {sum.result}, errors {sum.totalErrors}, warnings {sum.totalWarnings}, time {sum.totalTime.TotalSeconds:F0} s -> {output}{(demo != null ? " (demo)" : "")}");
                if (demo != null) EndDemo();
                if (sum.result != BuildResult.Succeeded) { Fail("build " + sum.result); return; }
                // Leave the editor on macOS so the next macOS build/test run does not pay a platform switch.
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e) { if (demo != null) EndDemo(); Fail(e.ToString()); }
        }

        // -nucleoBuildOut <path> builds elsewhere (tests never overwrite the app the developer is playing).
        static string Out(string fallback = OutputPath)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nucleoBuildOut");
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }

        static void Fail(string why)
        {
            Debug.LogError("[NucleoBuild] FAILED: " + why);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
