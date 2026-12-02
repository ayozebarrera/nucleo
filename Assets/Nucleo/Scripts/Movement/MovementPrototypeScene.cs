using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nucleo.Movement
{
    /// <summary>
    /// Movement prototype (design/prototipos/movimiento.md): a greybox test course for the 2.4 m giant, rendered with the
    /// pixel rig. Playable with keyboard or gamepad. <c>-nucleoScene visual</c> loads the visual test instead.
    /// <c>-nucleoDemo</c> plays a scripted run; with <c>-nucleoShots "t:name,..."</c> / <c>-nucleoOut dir</c> it captures and quits.
    /// </summary>
    public sealed class MovementPrototypeScene : MonoBehaviour
    {
        [SerializeField] Shader toonShader;
        [SerializeField] Shader compositeShader;
        [SerializeField] TextAsset golemModel;
        [SerializeField] TextAsset motorConfig;

        const float PlaneDistance = 30f, ViewHeight = 15f, GiantHeight = 2.4f;
        const int SolidLayer = 0;

        PixelCameraRig rig;
        GiantController controller;
        CorruptionField field;
        DeviceGiantInput device;
        Vector3 camPos, camVel;
        float shake, shakeT;
        readonly List<(float t, string name)> shots = new();
        string outDir;
        float t0 = -1f; int frames;
        Material crackedMat, chunkMat;
        PilotGiantInput pilot;

        static Color Hex(string h) => NucleoPalette.Hex(h);
        static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
        static string ArgValue(string a, string fallback)
        {
            string[] v = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(v, a);
            return i >= 0 && i + 1 < v.Length ? v[i + 1] : fallback;
        }

        Material Toon(string shadow, string mid, string light, string high, float moss = 0f)
        {
            var m = new Material(toonShader);
            m.SetColor("_ColShadow", Hex(shadow)); m.SetColor("_ColMid", Hex(mid));
            m.SetColor("_ColLight", Hex(light)); m.SetColor("_ColHigh", Hex(high));
            m.SetFloat("_MossAmount", moss);
            m.SetColor("_MossShadow", Hex("1d4a2c")); m.SetColor("_MossMid", Hex("2b6b35")); m.SetColor("_MossLight", Hex("3e8c3a"));
            return m;
        }

        GameObject Block(string name, Vector2 min, Vector2 max, Material m, float zDepth = 3f, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, 0.5f);
            go.transform.localScale = new Vector3(max.x - min.x, max.y - min.y, zDepth);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!solid) Destroy(go.GetComponent<Collider>());
            return go;
        }

        void Awake()
        {
            if (ArgValue("-nucleoScene", "") == "visual") { SceneManager.LoadScene("VisualTest"); return; }
            ParseShots();
            // The demo runs on a fixed 1/60 s step so captures (slow PNG writes) never shift the scripted timeline.
            if (Arg("-nucleoDemo") || Arg("-nucleoDemoFall")) Time.captureDeltaTime = 1f / 60f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = Hex("fff1d6"); sun.intensity = 1.2f;
            sun.shadows = LightShadows.Hard; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.Euler(55f, 28f, 0f);
            Shader.SetGlobalVector("_NucleoFogColor", Hex("a9c47a").linear);
            Shader.SetGlobalVector("_NucleoFogParams", new Vector4(PlaneDistance + 2f, PlaneDistance + 26f, 0.85f, 0.4f));
            Shader.SetGlobalVector("_NucleoNearColor", Hex("0b1a12").linear);
            Shader.SetGlobalVector("_NucleoNearParams", new Vector4(PlaneDistance - 1.8f, PlaneDistance - 5f, 0.9f, 0f));

            BuildCourse();

            var config = JsonUtility.FromJson<GiantMotorConfig>(motorConfig.text);
            var body = new GameObject("Giant");
            body.transform.SetParent(transform, false);
            body.transform.position = new Vector3(-4f, 0f, 0f);
            var visual = new GameObject("GiantVisual").AddComponent<StoneGiant>();
            visual.transform.SetParent(body.transform, false);
            float scale = GiantHeight / 2.7f;
            visual.transform.localScale = Vector3.one * scale;
            var gStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", 0.3f);
            var gDark = Toon("26232c", "3f3b45", "5f5a5c", "837b75", 0.25f);
            var core = Toon("d97a3e", "f5b45c", "f2d27a", "fffbe3");
            core.SetColor("_Emission", Hex("f5b45c") * 0.9f);
            foreach (var m in new[] { gStone, gDark, core }) m.SetFloat("_CorruptImmune", 1);
            visual.Build(golemModel, gStone, gDark, core);

            IGiantInputSource src;
            PilotGiantInput pilot = null;
            float brake = config.maxSpeed * config.maxSpeed / (2f * config.decel);
            if (Arg("-nucleoDemoFall")) src = pilot = new PilotGiantInput(FallScript(), () => body.transform.position, brake);
            else if (Arg("-nucleoDemo")) src = pilot = new PilotGiantInput(DemoScript(), () => body.transform.position, brake);
            else src = device = new DeviceGiantInput();
            controller = body.AddComponent<GiantController>();
            controller.Init(config, src, visual, scale, 1 << SolidLayer);
            controller.Clock = () => t0 < 0f ? -1f : Time.time - t0; // same timeline as the captures
            this.pilot = pilot;
            controller.Landed += (speed, heavy) => { if (heavy) Shake(0.12f + 0.01f * speed); };
            controller.PunchConnected += _ => Shake(0.1f);
            controller.Purified += OnPurified;
            field.WaveTau = config.waveTau;
            controller.Respawned += () => { camVel = Vector3.zero; Shake(0.06f); Debug.Log("[Movement] respawn"); };

            rig = new GameObject("PixelCameraRig").AddComponent<PixelCameraRig>();
            rig.Init(compositeShader, Hex("a9c47a"), ViewHeight, 360, PlaneDistance);
            rig.Rotation = Quaternion.Euler(4f, 0f, 0f);
            rig.Composite.SetFloat("_Vignette", 0f); // greybox: a flat backdrop turns the vignette into a hard ring
            camPos = CameraTarget();
            rig.Position = camPos;
        }

        void OnDestroy() => device?.Dispose();

        // ---------- course ----------
        void BuildCourse()
        {
            var ground = Toon("0b1a12", "1b2a24", "2f4438", "4f6b52", 0.6f);
            var wall = Toon("0b1a12", "1b2a24", "2f4438", "2f4438", 0.3f);
            crackedMat = Toon("3a2921", "5a3d2b", "7f5738", "a6784b");
            chunkMat = crackedMat;
            var back = Toon("1b2a24", "2f4438", "4f6b52", "7d9a6e", 0.4f);
            var crystal = Toon("2e1636", "6b2d78", "d055c9", "f29be6");
            crystal.SetColor("_Emission", Hex("6b2d78") * 0.5f);
            crystal.SetFloat("_CorruptImmune", 1);

            // Floor with a 2.6 m gap (a full jump covers ~2.5 m of centre travel), walls at both ends, a backdrop.
            Block("Floor", new Vector2(-12f, -6f), new Vector2(20f, 0f), ground);
            Block("FloorB", new Vector2(22.6f, -6f), new Vector2(64f, 0f), ground);
            Block("PitBottom", new Vector2(20f, -6f), new Vector2(22.6f, -4f), wall);
            Block("WallL", new Vector2(-14f, 0f), new Vector2(-12f, 16f), wall);
            Block("WallR", new Vector2(64f, 0f), new Vector2(66f, 16f), wall);
            Block("Ceiling", new Vector2(-14f, 14f), new Vector2(66f, 16f), wall);
            Block("Back", new Vector2(-14f, -6f), new Vector2(66f, 16f), back, 1f, false).transform.position += new Vector3(0, 0, 4f);
            // Steps: 1 m, then 1.6 m (jump limit), then an unreachable 2.4 m pillar to show the ceiling of the jump.
            Block("Step1m", new Vector2(4f, 0f), new Vector2(7f, 1f), ground);
            Block("Step1_6m", new Vector2(9f, 0f), new Vector2(12f, 1.6f), ground);
            Block("Pillar2_4m", new Vector2(-9.5f, 0f), new Vector2(-8.5f, 2.4f), wall); // behind the start: shows the jump ceiling
            // Cracked wall: one punch breaks it.
            var cracked = Block("CrackedWall", new Vector2(28f, 0f), new Vector2(29.2f, 4f), crackedMat);
            cracked.AddComponent<BreakableBlock>().Init(chunkMat);
            // Corruption barrier: a cluster of magenta crystals in a corrupted zone; needs a high charge.
            var barrier = new GameObject("CorruptionBarrier");
            barrier.transform.SetParent(transform, false);
            barrier.transform.position = new Vector3(37.7f, 2.25f, 0.5f);
            barrier.AddComponent<BoxCollider>().size = new Vector3(1.4f, 4.5f, 3f);
            for (int k = 0; k < 7; k++)
            {
                var spike = new GameObject("Crystal");
                spike.transform.SetParent(barrier.transform, true);
                spike.transform.position = new Vector3(37.2f + k * 0.18f, 0f, 0.2f + (k % 3) * 0.4f);
                spike.transform.rotation = Quaternion.Euler((k % 2) * 12f, k * 50f, -15f + k * 5f);
                spike.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(k + 7, 2.8f + (k % 3) * 0.8f, 0.45f);
                spike.AddComponent<MeshRenderer>().sharedMaterial = crystal;
            }
            barrier.AddComponent<PurifyBlocker>().Init(0.7f);
            // Ledges after the barrier.
            Block("Ledge1", new Vector2(41f, 1.4f), new Vector2(44f, 2f), ground);
            Block("Ledge2", new Vector2(45.5f, 2.9f), new Vector2(48.5f, 3.5f), ground);
            Block("Ledge3", new Vector2(50f, 4.4f), new Vector2(53f, 5f), ground);

            field = gameObject.AddComponent<CorruptionField>();
            field.Center = new Vector3(37.5f, 2f, 1f);
            field.Radius = 6.5f;
            field.AxisScale = new Vector3(1f, 0.8f, 0.5f);
            field.EdgeSoftness = 1.5f;
            field.Wind = new Vector4(0.3f, 1.2f, 0.35f, 0.3f);
            field.Apply(0f);
        }

        void OnPurified(Vector3 at, float radius, float charge)
        {
            field.Strike(at, Time.time, radius);
            Shake(0.08f + 0.18f * charge);
            foreach (var b in FindObjectsByType<PurifyBlocker>())
                b.TryPurify(at, radius, charge, field.WaveTau);
        }

        void Shake(float amount) { shake = Mathf.Max(shake, amount); shakeT = 0f; }

        Vector3 CameraTarget()
        {
            Vector3 g = controller != null ? controller.transform.position : new Vector3(-4f, 0f, 0f);
            float look = controller != null ? controller.Motor.Facing * 2.2f : 2.2f;
            Vector3 target = new(Mathf.Clamp(g.x + look, -12f + 13.3f, 64f - 13.3f), Mathf.Max(5.4f, g.y + 4.2f), 0f);
            return target - Quaternion.Euler(4f, 0f, 0f) * Vector3.forward * PlaneDistance;
        }

        void LateUpdate()
        {
            if (rig == null) return;
            camPos = Vector3.SmoothDamp(camPos, CameraTarget(), ref camVel, 0.28f);
            shakeT += Time.deltaTime;
            float a = shake * Mathf.Exp(-shakeT * 9f);
            Vector3 sh = new Vector3(Mathf.Sin(shakeT * 71f), Mathf.Sin(shakeT * 53f + 1f), 0f) * a;
            rig.Position = camPos + rig.Rotation * sh;
            field.Apply(Time.time);
        }

        void Update()
        {
            frames++;
            if (frames == 30) t0 = Time.time;
            if (device != null && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame)
                controller.Teleport(new Vector3(-4f, 0f, 0f));
            if (t0 < 0 || shots.Count == 0) return;
            float t = Time.time - t0;
            if (t >= shots[0].t)
            {
                var s = shots[0]; shots.RemoveAt(0);
                StartCoroutine(Capture(Path.Combine(outDir, s.name + ".png"), shots.Count == 0));
            }
            if (frames % 30 == 0 && (Arg("-nucleoDemo") || Arg("-nucleoDemoFall")))
                Debug.Log($"[Movement] t={t:F2} x={controller.transform.position.x:F2} y={controller.transform.position.y:F2} {controller.Motor.Action} charge={controller.Motor.Charge:F2} step={pilot?.Current}");
        }

        void OnGUI()
        {
            if (controller == null || Arg("-nucleoDemo")) return;
            var m = controller.Motor;
            World.PixelUi.Begin();
            World.PixelUi.Text(6, 4, "A/D o stick: andar · Espacio/A: saltar · J/X: golpe · K/B mantener: concentrar y purificar · R: volver al inicio", World.PixelUi.Dim);
            World.PixelUi.Text(6, 16, $"vel {m.Velocity.x:F1} m/s · suelo {(m.Grounded ? "sí" : "no")} · {m.Action} · carga {m.Charge * 100f:F0}%", World.PixelUi.Bone);
            World.PixelUi.End();
        }

        // ---------- demo & capture ----------
        static List<PilotGiantInput.Step> DemoScript() => new()
        {
            new(PilotGiantInput.Kind.Wait, 0.5f),
            new(PilotGiantInput.Kind.JumpAt, 2.2f),     // onto the 1 m step
            new(PilotGiantInput.Kind.JumpAt, 7.2f),     // onto the 1.6 m step (the jump limit)
            new(PilotGiantInput.Kind.JumpAt, 19.4f),    // over the 2.6 m gap
            new(PilotGiantInput.Kind.WalkTo, 26.2f),    // up to the cracked wall
            new(PilotGiantInput.Kind.Punch),
            new(PilotGiantInput.Kind.WalkTo, 33.4f),    // up to the corruption barrier
            new(PilotGiantInput.Kind.Charge, 0.15f),    // weak charge: the barrier resists
            new(PilotGiantInput.Kind.Wait, 0.8f),
            new(PilotGiantInput.Kind.Charge, 0.7f),     // full charge: it dissolves
            new(PilotGiantInput.Kind.Wait, 0.8f),
            new(PilotGiantInput.Kind.WalkTo, 40f),      // walk through
        };

        static List<PilotGiantInput.Step> FallScript() => new()
        {
            new(PilotGiantInput.Kind.JumpAt, 2.2f),
            new(PilotGiantInput.Kind.JumpAt, 7.2f),
            new(PilotGiantInput.Kind.WalkTo, 24f),      // straight into the gap
            new(PilotGiantInput.Kind.Wait, 1f),
            new(PilotGiantInput.Kind.WalkTo, 24f),
        };

        void ParseShots()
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
            }
            if (Array.IndexOf(a, "-nucleoMute") >= 0) AudioListener.volume = 0f;
            shots.Sort((x, y) => x.t.CompareTo(y.t));
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.persistentDataPath, "shots");
        }

        IEnumerator Capture(string path, bool quitAfter)
        {
            yield return new WaitForEndOfFrame();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[Movement] shot {path} at t={Time.time - t0:F2}");
            Destroy(tex);
            if (quitAfter) Application.Quit();
        }
    }

    /// <summary>A block that shatters on one punch (cracked wall).</summary>
    public sealed class BreakableBlock : MonoBehaviour, IPunchable
    {
        Material chunk;
        /// <summary>Sets the chunk material.</summary>
        public void Init(Material chunkMaterial) => chunk = chunkMaterial;

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing)
        {
            var b = GetComponent<Collider>().bounds;
            for (int i = 0; i < 14; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.GetComponent<MeshRenderer>().sharedMaterial = chunk;
                c.transform.position = new Vector3(b.min.x + ProcMesh.Hash(i, 1, 0, 3) * 0.5f * b.size.x + b.size.x * 0.5f, b.min.y + (i / 14f) * b.size.y, 0.3f);
                c.transform.localScale = Vector3.one * (0.25f + 0.25f * Mathf.Abs(ProcMesh.Hash(i, 2, 0, 3)));
                c.AddComponent<Chunk>().velocity = new Vector3(facing * (3f + 4f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, 3))), 2f + 5f * Mathf.Abs(ProcMesh.Hash(i, 4, 0, 3)), ProcMesh.Hash(i, 5, 0, 3));
            }
            gameObject.SetActive(false);
            return true;
        }
    }

    /// <summary>A flying debris chunk: ballistic, spins, shrinks away.</summary>
    public sealed class Chunk : MonoBehaviour
    {
        /// <summary>Current velocity (m/s).</summary>
        public Vector3 velocity;
        float life;
        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            velocity.y -= 20f * dt;
            transform.position += velocity * dt;
            transform.Rotate(velocity.x * 60f * dt, 0, velocity.y * 40f * dt);
            if (transform.position.y < 0.15f && velocity.y < 0) { velocity.y *= -0.3f; velocity.x *= 0.6f; transform.position = new Vector3(transform.position.x, 0.15f, transform.position.z); }
            if (life > 1.2f) transform.localScale *= Mathf.Pow(0.02f, dt);
            if (life > 2.2f) Destroy(gameObject);
        }
    }

    /// <summary>A corruption barrier that dissolves when a purifying wave with enough charge reaches it.</summary>
    public sealed class PurifyBlocker : MonoBehaviour
    {
        float requiredCharge;
        Vector3 baseScale;
        float dissolveAt = -1f, resistAt = -1f;

        /// <summary>Sets the charge (0..1) needed to dissolve it.</summary>
        public void Init(float charge) { requiredCharge = charge; baseScale = transform.localScale; }

        /// <summary>Called on every purifying slam.</summary>
        public void TryPurify(Vector3 at, float radius, float charge, float waveTau)
        {
            var c = GetComponent<Collider>();
            if (c == null || !c.enabled) return;
            float d = Vector3.Distance(c.ClosestPoint(at), at);
            if (d > radius) return;
            // Arrival time of an ease-out wave r(t) = R(1 - e^{-t/tau}).
            float delay = -waveTau * Mathf.Log(Mathf.Max(0.001f, 1f - d / radius));
            if (charge >= requiredCharge) dissolveAt = Time.time + delay;
            else resistAt = Time.time + delay;
        }

        void Update()
        {
            if (resistAt > 0f && Time.time >= resistAt)
            {
                float k = Time.time - resistAt;
                transform.localPosition += new Vector3(Mathf.Sin(k * 80f) * 0.02f * Mathf.Exp(-k * 6f), 0, 0);
                if (k > 0.5f) resistAt = -1f;
            }
            if (dissolveAt > 0f && Time.time >= dissolveAt)
            {
                float k = Mathf.Clamp01((Time.time - dissolveAt) / 0.6f);
                foreach (Transform child in transform) child.localScale = Vector3.one * (1f - k * k);
                if (k >= 1f) { GetComponent<Collider>().enabled = false; dissolveAt = -1f; }
            }
        }
    }
}
