using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The prologue told in the engine (design/narrativa/prologo-escena.md; design/concepto.md "Prólogo contado, no
    /// jugado"): plays Assets/Nucleo/Data/prologo-escena.json (<see cref="StoryScript"/>, timed by
    /// <see cref="StoryTimeline"/>) in the village rooms P1-P3 with the giant, the friend, the guards and the villagers as
    /// actors. Nobody plays: the giant is moved through <see cref="GiantController.ScriptInput"/>. Holding any key or button
    /// 1 s skips it (<see cref="SkipHold"/>). At the end <see cref="ZoneGame.EndStory"/> starts the game in G1.
    /// <para>Cue vocabulary (who / what): giant place|walk|face|rest|situp|wake|glow|jump; friend place|walk|face|sit|stand|
    /// crouch|lantern|reach|hide|droplantern; guard (id 1..3 by x) walk|back|face|lantern|shout; villagers startle;
    /// bars open; chains drop; stones count|roll|sync; moon place|dusk; sound play; voice giant; music set|duck|ambience;
    /// toast text; line (the friend's line, drawn in the PixelUi dialogue box).</para>
    /// <para>The ending (design/narrativa/final.md) plays through the same player with its own script
    /// (final-escena.json) and an <c>onFinish</c> callback instead of the arrival in G1; it adds: giant hide|show;
    /// room corrupt (the whole room under the grey corruption) | wave (a purification wave from x, radius value);
    /// light (text-less: <c>what</c> is the preset, e.g. "alba").</para>
    /// </summary>
    public sealed class PrologueStory : MonoBehaviour
    {
        /// <summary>Flag set once the scene has been seen (played or skipped).</summary>
        public const string SeenFlag = "prologo:visto";

        ZoneGame game; StoryScript script; StoryTimeline timeline; PrologueConfig cfg; SkipHold skip;
        float t, endT = -1f; int shot = -1; string loadedRoom; bool skipping, ended, keyWasDown = true;
        int lineIndex = -1; string lineShown;

        /// <summary>True while the scene plays.</summary>
        public bool Active => !ended;
        /// <summary>The giant's driver while the scene plays.</summary>
        public IGiantInputSource GiantInput => drive;
        /// <summary>Black over the picture (0..1).</summary>
        public float Black { get; private set; } = 1f;
        /// <summary>The script played.</summary>
        public StoryScript Script => script;

        readonly Drive drive = new();
        Action<bool> finish;
        Material altarGlow; Transform altarHalo;

        // actors of the current room
        RoomView room; Friend friend; Transform friendT; GameObject friendLantern, groundLantern;
        float friendTarget = float.NaN, friendSpeed; bool friendSit;
        readonly List<GuardEntity> guards = new();
        VillagerCrowd crowd; CellBarsEntity bars;
        readonly List<Transform> links = new(); Vector3 chainA, chainB, chainEnd, chainLying; float chainDropT = -1f;
        readonly List<Transform> stones = new(); readonly List<Material> stoneMats = new();
        float rollT = -1f; Vector3 rollFrom, rollTo; bool stonesSync; float glow, glowWant;
        Transform moon; Vector3 moonHome; Renderer moonShaft; GameObject moonBeam;

        /// <summary>Starts the scene. <paramref name="skipAtOnce"/>: skip it from the first frame (-nucleoStorySkip).</summary>
        public void Init(ZoneGame g, StoryScript s, PrologueConfig c, bool skipAtOnce, Action<bool> onFinish = null)
        {
            finish = onFinish;
            game = g; script = s ?? new StoryScript(); cfg = c ?? new PrologueConfig();
            timeline = new StoryTimeline(script);
            skip = new SkipHold(script.skipHold, script.skipLock, script.skipHide);
            drive.position = () => game.PlayerPosition;
            foreach (var bad in timeline.Validate()) Debug.LogWarning("[Story] " + bad);
            Debug.Log($"[Story] start: {timeline.Count} shots, {timeline.Total:F1} s");
            Nucleo.Audio.NucleoAudio.Current?.SetMusic(script.music, 3f);
            if (skipAtOnce) { skipping = true; endT = 0f; }
            EnterShot(0);
        }

        // ------------------------------------------------------------------ the clock
        /// <summary>Advances the scene by <paramref name="dt"/> seconds (called by ZoneGame while it plays).</summary>
        public void Tick(float dt)
        {
            if (ended) return;
            // hold-to-skip: any key or button
            bool down = AnyDown();
            if (!skipping && skip.Tick(down, dt))
            {
                skipping = true; endT = 0f;
                Nucleo.Audio.NucleoAudio.Current?.SetMusic(null, script.skipFade);
                Debug.Log($"[Story] skipped at t={t:F1}");
            }
            keyWasDown = down;
            if (skipping)
            {
                endT += dt;
                Black = Mathf.Max(Black, Mathf.Clamp01(endT / Mathf.Max(0.01f, script.skipFade)));
                if (endT >= script.skipFade + script.endBlack) Finish(true);
                return;
            }
            float prev = t; t += dt;
            int now = timeline.ShotAt(t);
            foreach (var f in timeline.Between(prev, t))
            {
                if (f.shot != shot) EnterShot(f.shot);
                Fire(f.cue);
            }
            if (now != shot) EnterShot(now);
            Black = timeline.Black(t);
            UpdateLine();
            UpdateActors(dt);
            if (t >= timeline.Total) Finish(false);
        }

        static bool AnyDown()
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            if (kb != null && kb.anyKey.isPressed) return true;
            if (pad == null) return false;
            return pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed
                || pad.startButton.isPressed || pad.selectButton.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed;
        }

        void Finish(bool skipped)
        {
            if (ended) return;
            ended = true;
            Debug.Log($"[Story] end ({(skipped ? "skipped" : "watched")}) t={t:F1}");
            if (finish != null) finish(skipped);
            else game.EndStory(skipped, script.arrivalFade);
        }

        // ------------------------------------------------------------------ shots and rooms
        void EnterShot(int i)
        {
            if (i == shot || i < 0) return;
            shot = i;
            var s = timeline.Shot(i);
            string id = s.room;
            // a black shot loads the next room behind the black, so the cut needs no hitch
            if (string.IsNullOrEmpty(id))
                for (int k = i + 1; k < timeline.Count && string.IsNullOrEmpty(id); k++) id = timeline.Shot(k).room;
            if (!string.IsNullOrEmpty(id) && id != loadedRoom) LoadRoom(id);
            game.StoryLight(s.light);
            if (moon != null) moon.gameObject.SetActive(s.light != "atardecer");
            if (moonBeam != null) moonBeam.SetActive(s.light == "noche");
            if (moonShaft != null)
            {
                var m = moonShaft.sharedMaterial;
                m.SetColor("_Color", NucleoPalette.Hex(s.light == "atardecer" ? "f5a05c" : "9fb4e8").linear);
                m.SetFloat("_Intensity", s.light == "atardecer" ? 0.16f : 0.1f);
            }
            Debug.Log($"[Story] shot {s.id} ({s.room}) t={timeline.Start(i):F1}");
        }

        void LoadRoom(string id)
        {
            loadedRoom = id;
            game.StoryRoom(id);
            room = game.Room;
            Debug.Log($"[Recorrido] sala {id} t={t:F2}");
            friend = null; friendT = null; friendLantern = null; groundLantern = null; friendTarget = float.NaN;
            altarGlow = null; altarHalo = null;
            links.Clear(); stones.Clear(); stoneMats.Clear(); chainDropT = -1f; rollT = -1f; stonesSync = false;
            guards.Clear(); bars = null; moon = null; moonShaft = null; moonBeam = null;
            foreach (var e in room.Entities)
            {
                if (e is GuardEntity g) guards.Add(g);
                if (e is CellBarsEntity b) bars = b;
            }
            guards.Sort((a, b) => a.X.CompareTo(b.X));
            crowd = VillagerCrowd.Spawn(room, cfg.villagers, () => game.PlayerPosition, () => game.Busy);
            moon = FindDeep(room.transform, "WinMoon");
            if (moon != null) moonHome = moon.localPosition;
            var ms = FindDeep(room.transform, "MoonShaft");
            if (ms != null) { moonShaft = ms.GetComponent<Renderer>(); if (moonShaft != null) moonShaft.sharedMaterial = new Material(moonShaft.sharedMaterial); }
            var gp = Local(game.PlayerPosition);
            if (bars != null) BuildChain(gp);
            drive.target = float.NaN;
            game.Giant.gameObject.SetActive(true);
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var c in root.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        Vector3 Local(Vector3 world) => room != null ? room.transform.InverseTransformPoint(world) : world;

        float FloorAt(float x, float fromY)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = Mathf.FloorToInt(fromY + 2.6f); cy >= 0; cy--)
                if (cy < g.H && g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#') return cy + 1f;
            return fromY;
        }

        float FloorTop(float x)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = g.H - 1; cy >= 0; cy--) if (g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#' && cy + 1 < g.H) return cy + 1f;
            return 0f;
        }

        // ------------------------------------------------------------------ cues
        void Fire(StoryCue c)
        {
            if (room == null) return;
            var audio = Nucleo.Audio.NucleoAudio.Current;
            var giant = game.Giant;
            switch (c.who)
            {
                case "giant":
                    switch (c.what)
                    {
                        case "place":
                        {
                            float y = FloorTop(c.x);
                            giant.gameObject.SetActive(true);
                            giant.transform.position = room.transform.TransformPoint(new Vector3(c.x, y, 0f));
                            giant.Motor.Velocity = Vector2.zero; Physics.SyncTransforms();
                            if (c.value != 0f) giant.Motor.Face(c.value > 0f ? 1 : -1);
                            drive.target = float.NaN;
                            break;
                        }
                        case "walk": drive.target = c.x; drive.speed = c.value > 0f ? c.value : 0.36f; giant.Wake(); giant.SceneCurl = -1f; break;
                        case "face": drive.target = float.NaN; giant.Motor.Face(c.value >= 0f ? 1 : -1); break;
                        case "rest": giant.Rest(); giant.SceneCurl = -1f; break;
                        case "situp": giant.Rest(); giant.SceneCurl = c.value > 0f ? c.value : 0.45f; break;
                        case "wake": giant.Wake(); giant.SceneCurl = -1f; break;
                        case "glow": glowWant = c.value; break;
                        case "bow": giant.SceneCurl = c.value > 0f ? c.value : -1f; break;
                        case "jump": drive.jump = true; break;
                        case "hide": drive.target = float.NaN; giant.gameObject.SetActive(false); break;
                        case "show": giant.gameObject.SetActive(true); break;
                    }
                    break;
                case "room":
                    if (c.what == "corrupt") game.EndingCorrupt();
                    else if (c.what == "wave") game.EndingWave(c.x, c.value > 0f ? c.value : 30f);
                    break;
                case "light": game.StoryLight(c.what); break;
                case "altar": AltarGlow(); break;
                case "friend": FriendCue(c); break;
                case "guard":
                {
                    int k = int.TryParse(c.id, out int n) ? n - 1 : 0;
                    if (k < 0 || k >= guards.Count) break;
                    var g = guards[k];
                    switch (c.what)
                    {
                        case "walk": g.WalkTo(c.x, c.value); break;
                        case "back": g.WalkTo(c.x, c.value > 0f ? c.value : 0.8f, true); break;
                        case "face": g.Face(c.value); break;
                        case "lantern": g.RaiseLantern(c.value, c.text == "dim" ? 0.5f : 1f); break;
                        case "shout": g.Shout(c.value > 0f ? c.value : -1f); break;
                    }
                    break;
                }
                case "villagers":
                    if (crowd != null) crowd.StartleNear(Local(game.PlayerPosition), c.value > 0f ? c.value : 6f);
                    break;
                case "bars": if (bars != null) bars.Open(); break;
                case "chains":
                    chainDropT = 0f;
                    audio?.Play("hatch_break", game.PlayerPosition, 0.6f);
                    break;
                case "stones":
                    switch (c.what)
                    {
                        case "count": SetStones(Mathf.RoundToInt(c.value)); break;
                        case "roll": RollStone(c.x); break;
                        case "sync": stonesSync = c.value > 0f; break;
                    }
                    break;
                case "moon":
                    if (c.what == "beam") { MoonBeam(c.x); break; }
                    if (moon != null) moon.localPosition = moonHome + new Vector3(c.x, -Mathf.Abs(c.x) * 0.3f, 0f);
                    break;
                case "sound":
                    audio?.Play(c.text, room.transform.TransformPoint(new Vector3(c.x != 0f ? c.x : Local(game.PlayerPosition).x, 1f, 0f)), c.value > 0f ? c.value : 1f);
                    break;
                case "voice":
                    audio?.Utter(c.text == "giant" ? game.GiantVoice : game.FriendVoice, "...");
                    break;
                case "music":
                    if (c.what == "duck") audio?.Duck(c.value);
                    else if (c.what == "ambience") audio?.SetAmbience(c.text, c.value > 0f ? c.value : 0.5f, 2f);
                    else audio?.SetMusic(c.text, c.value > 0f ? c.value : 2f);
                    break;
                case "toast": game.Toast(c.text); break;
            }
        }

        void FriendCue(StoryCue c)
        {
            if (c.what == "place") { SpawnFriend(c.x); if (c.value != 0f) friend.FaceOverride = c.value; return; }
            if (friend == null) return;
            switch (c.what)
            {
                case "walk": friendTarget = c.x; friendSpeed = c.value > 0f ? c.value : cfg.friend.walkSpeed; friendSit = false; friend.FaceOverride = 0f; break;
                case "face": friend.FaceOverride = c.value; break;
                case "sit": case "crouch": friendSit = true; break;
                case "stand": friendSit = false; break;
                case "lantern": if (friendLantern != null) friendLantern.SetActive(c.value > 0f); break;
                case "droplantern":
                {
                    if (friendLantern != null) friendLantern.SetActive(false);
                    var p = friendT.localPosition;
                    groundLantern = Lantern(room.transform, 1.3f);
                    groundLantern.transform.localPosition = new Vector3(p.x + (c.x != 0f ? c.x : 0.6f), FloorAt(p.x, p.y) + 0.12f, p.z - 0.15f);
                    break;
                }
                case "reach": friend.Reach = c.value; break;
                case "hide": friend.gameObject.SetActive(false); break;
            }
        }

        void SpawnFriend(float x)
        {
            if (friend != null) Destroy(friend.gameObject);
            friend = new GameObject("StoryFriend").AddComponent<Friend>();
            friendT = friend.transform;
            friendT.SetParent(room.transform, false);
            friendT.localPosition = new Vector3(x, FloorTop(x), 0.45f);
            var glowMat = new Material(room.Kit.shaft);
            glowMat.SetColor("_Color", NucleoPalette.Hex("f5b45c").linear); glowMat.SetFloat("_Intensity", 0.35f); glowMat.SetFloat("_Mote", 2f);
            friend.Build(room.Kit.coat, glowMat, false);
            friendLantern = Lantern(friendT, 1f);
            friendLantern.SetActive(false);
            friendTarget = float.NaN; friendSit = false;
        }

        /// <summary>A cold moonbeam falling slantwise from the cell's skylight onto x (the chained giant), with dust
        /// turning in it (NucleoLight mode 0 shaft, mode 1 motes). Shown in the night shots only.</summary>
        void MoonBeam(float x)
        {
            if (moonBeam != null) { moonBeam.SetActive(true); return; }
            // it falls from the skylight over the cell (PrologueSets, "Skylight") onto x; without one, from straight above
            const float W = 0.9f;
            var sky = FindDeep(room.transform, "Skylight");
            var src = sky != null ? room.transform.InverseTransformPoint(sky.position) - new Vector3(0f, 0.55f, 0f) : new Vector3(x + 1f, FloorTop(x) + 4.6f, 0f);
            float dx = src.x - x, dy = src.y - FloorTop(x), Len = Mathf.Sqrt(dx * dx + dy * dy), Tilt = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
            var top = new Vector3(src.x, src.y, -0.35f);
            moonBeam = new GameObject("StoryMoonBeam");
            moonBeam.transform.SetParent(room.transform, false);
            moonBeam.transform.localPosition = top;
            var shaftMat = new Material(room.Kit.shaft);
            shaftMat.SetColor("_Color", NucleoPalette.Hex("9fb4e8").linear); shaftMat.SetFloat("_Intensity", 0.13f); shaftMat.SetFloat("_Mote", 0f);
            var sm = new Mesh { name = "MoonBeam" };
            sm.vertices = new[] { new Vector3(-W / 2, 0, 0), new Vector3(W / 2, 0, 0), new Vector3(-W * 0.85f, -Len, 0), new Vector3(W * 0.85f, -Len, 0) };
            sm.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            sm.triangles = new[] { 0, 1, 2, 1, 3, 2 }; sm.RecalculateBounds();
            var shaft = new GameObject("Shaft"); shaft.transform.SetParent(moonBeam.transform, false);
            shaft.transform.localRotation = Quaternion.Euler(0f, 0f, -Tilt);
            Part(shaft.transform, sm, shaftMat, Vector3.zero);
            // dust: camera-facing motes (centre in uv1.xyz, seed in uv1.w) scattered inside the beam
            const int N = 46;
            var v = new Vector3[N * 4]; var uv = new Vector2[N * 4]; var cen = new List<Vector4>(N * 4); var tri = new int[N * 6];
            static float H(int i, int k) { float f = Mathf.Sin(i * 127.1f + k * 311.7f) * 43758.5453f; return f - Mathf.Floor(f); }
            for (int i = 0; i < N; i++)
            {
                float t = 0.12f + 0.85f * H(i, 1), half = W * (0.5f + 0.35f * t) * 0.8f;
                var p = new Vector4(-dx * t + (H(i, 2) - 0.5f) * 2f * half, -dy * t, (H(i, 3) - 0.5f) * 0.5f, H(i, 4));
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; cen.Add(p); }
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4;
                tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b + 1; tri[i * 6 + 4] = b + 3; tri[i * 6 + 5] = b + 2;
            }
            var dm = new Mesh { name = "MoonDust" };
            dm.vertices = v; dm.uv = uv; dm.SetUVs(1, cen); dm.triangles = tri;
            dm.bounds = new Bounds(new Vector3(-dx / 2f, -dy / 2f, 0f), new Vector3(dx + 4f, dy + 4f, 4f));
            var dustMat = new Material(room.Kit.shaft);
            dustMat.SetColor("_Color", NucleoPalette.Hex("c8d6f0").linear); dustMat.SetFloat("_Intensity", 0.9f);
            dustMat.SetFloat("_Mote", 1f); dustMat.SetFloat("_MoteSize", 0.05f); dustMat.SetFloat("_Drift", 0.35f);
            Part(moonBeam.transform, dm, dustMat, Vector3.zero);
        }

        // A small brass lantern with a warm flame and halo (no model: a few parts, by code).
        GameObject Lantern(Transform parent, float halo)
        {
            var root = new GameObject("Lantern");
            root.transform.SetParent(parent, false);
            var brass = game.MakeToon("3a2921", "7f5738", "d97a3e", "f5b45c");
            var flame = game.MakeToon("f5b45c", "f2d27a", "fffbe3", "fffbe3");
            flame.SetFloat("_CorruptImmune", 1f); flame.SetColor("_Emission", NucleoPalette.Hex("f5b45c") * 0.8f);
            Part(root.transform, ProcMesh.Rock(7, new Vector3(0.13f, 0.18f, 0.13f), 1, 0.04f), flame, Vector3.zero);
            Part(root.transform, ProcMesh.Rock(8, new Vector3(0.17f, 0.05f, 0.17f), 1, 0.04f), brass, new Vector3(0f, 0.11f, 0f));
            Part(root.transform, ProcMesh.Rock(9, new Vector3(0.15f, 0.04f, 0.15f), 1, 0.04f), brass, new Vector3(0f, -0.1f, 0f));
            var mat = new Material(room.Kit.shaft);
            mat.SetColor("_Color", NucleoPalette.Hex("f5b45c").linear); mat.SetFloat("_Intensity", 0.3f); mat.SetFloat("_Mote", 2f);
            Part(root.transform, Halo(halo), mat, new Vector3(0f, 0f, 0.3f));
            return root;
        }

        static void Part(Transform parent, Mesh mesh, Material mat, Vector3 at)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(parent, false); go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh Halo(float size)
        {
            float h = size * 0.5f;
            var m = new Mesh { name = "Halo" };
            m.vertices = new[] { new Vector3(-h, -h, 0), new Vector3(h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0) };
            m.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The ending, in G1: the room's altar lights up with the golem's amber and beats like his core
        /// (design/narrativa/final.md, beat 4).</summary>
        void AltarGlow()
        {
            AltarEntity altar = null;
            foreach (var e in room.Entities) if (e is AltarEntity a) { altar = a; break; }
            if (altar == null) return;
            var at = room.transform.InverseTransformPoint(altar.WorldBounds.center);
            altarGlow = new Material(room.Kit.shaft);
            altarGlow.SetColor("_Color", NucleoPalette.Hex("f5b45c").linear); altarGlow.SetFloat("_Intensity", 0.3f); altarGlow.SetFloat("_Mote", 2f);
            var go = new GameObject("EndingAltarGlow");
            go.transform.SetParent(room.transform, false);
            go.transform.localPosition = at + new Vector3(0f, 0.5f, -0.3f);
            Part(go.transform, Halo(4.2f), altarGlow, Vector3.zero);
            altarHalo = go.transform;
            game.Fx.Play("rest-glow", room.transform.TransformPoint(at), 1f, false, -1.3f);
        }

        // ------------------------------------------------------------------ stones that glow (P1)
        void SetStones(int n)
        {
            var gp = Local(game.PlayerPosition);
            float floor = FloorAt(gp.x, gp.y);
            while (stones.Count < n)
            {
                int i = stones.Count;
                var go = new GameObject("GlowStone");
                go.transform.SetParent(room.transform, false);
                go.transform.localPosition = new Vector3(gp.x + 1.25f + i * 0.42f, floor + 0.07f, -0.35f + i * 0.12f);
                var mat = game.MakeToon("0e4f5c", "22a6a6", "4fd0c4", "f2d27a");
                mat.SetFloat("_CorruptImmune", 1f);
                stoneMats.Add(mat);
                Part(go.transform, ProcMesh.Rock(31 + i, new Vector3(0.2f, 0.14f, 0.18f), 1, 0.1f), mat, Vector3.zero);
                var halo = new Material(room.Kit.shaft);
                halo.SetColor("_Color", NucleoPalette.Hex("4fd0c4").linear); halo.SetFloat("_Intensity", 0.22f); halo.SetFloat("_Mote", 2f);
                stoneMats.Add(halo);
                Part(go.transform, Halo(0.9f), halo, new Vector3(0f, 0.05f, 0.25f));
                stones.Add(go.transform);
            }
        }

        void RollStone(float fromX)
        {
            SetStones(Mathf.Max(1, stones.Count + 1));
            var s = stones[stones.Count - 1];
            rollTo = s.localPosition; rollFrom = new Vector3(fromX, rollTo.y, rollTo.z);
            s.localPosition = rollFrom; rollT = 0f;
            Nucleo.Audio.NucleoAudio.Current?.Play("stone_roll", room.transform.TransformPoint(rollFrom), 0.45f, 0.04f);
        }

        // ------------------------------------------------------------------ the chain (P1)
        void BuildChain(Vector3 gp)
        {
            var iron = game.MakeToon("110e17", "1c1924", "3f3b45", "5f5a5c");
            var mesh = PrologueArt.Link(0.3f, 0.035f);
            float floor = FloorTop(gp.x);
            chainA = new Vector3(1.25f, floor + 3.1f, 0.5f);
            chainB = new Vector3(gp.x + 0.2f, floor + 0.9f, -0.2f);
            chainLying = new Vector3(1.9f, floor + 0.05f, 0.5f);
            chainEnd = chainB;
            for (int i = 0; i < 18; i++)
            {
                var go = new GameObject("Link");
                go.transform.SetParent(room.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
                links.Add(go.transform);
            }
            LayChain();
        }

        void LayChain()
        {
            int n = links.Count;
            float sag = Mathf.Max(0.2f, Vector3.Distance(chainA, chainEnd) * 0.18f);
            Vector3 P(float u) => Vector3.Lerp(chainA, chainEnd, u) + Vector3.down * sag * 4f * u * (1f - u);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, u2 = (i + 1.5f) / n;
                var a = P(u); var b = P(Mathf.Min(1f, u2));
                var d = (b - a).sqrMagnitude > 1e-6f ? (b - a).normalized : Vector3.down;
                links[i].localPosition = a;
                links[i].localRotation = Quaternion.FromToRotation(Vector3.right, d) * Quaternion.Euler(i % 2 == 0 ? 0f : 90f + ProcMesh.Hash(i, 1, 2, 3) * 12f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------ per frame
        void UpdateActors(float dt)
        {
            var giant = game.Giant;
            var gp = Local(game.PlayerPosition);
            // the giant: walking up a step hops it (the dais of P1, the market terrace of P2)
            if (!float.IsNaN(drive.target) && giant.Motor.Grounded)
            {
                float dir = Mathf.Sign(drive.target - gp.x);
                if (FloorAt(gp.x + dir * 1.1f, gp.y) > gp.y + 0.5f) drive.jump = true;
            }
            // fell into the crack (P3): out of sight, no respawn
            if (gp.y < -3f && giant.gameObject.activeSelf) giant.gameObject.SetActive(false);
            // core glow (and the stones beating with it)
            glow = Mathf.MoveTowards(glow, glowWant, dt * (glowWant > glow ? 4f : 1.2f));
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / 1.6f);
            if (altarGlow != null) altarGlow.SetFloat("_Intensity", 0.4f + 0.45f * beat);
            game.CoreGlow(Mathf.Max(glow, stonesSync ? beat * 0.45f : 0f));
            for (int i = 0; i < stoneMats.Count; i += 2)
            {
                float k = stonesSync ? 0.5f + beat : 0.8f + 0.1f * Mathf.Sin(Time.time * 1.3f + i);
                stoneMats[i].SetColor("_Emission", NucleoPalette.Hex("4fd0c4") * 0.6f * k);
                stoneMats[i + 1].SetFloat("_Intensity", 0.22f * k);
            }
            if (rollT >= 0f && stones.Count > 0)
            {
                rollT += dt;
                float k = Mathf.Clamp01(rollT / 1.4f), e = 1f - (1f - k) * (1f - k);
                var s = stones[stones.Count - 1];
                s.localPosition = Vector3.Lerp(rollFrom, rollTo, e);
                s.localRotation = Quaternion.Euler(0f, 0f, (rollFrom.x - s.localPosition.x) * 120f);
                if (k >= 1f) { rollT = -1f; glowWant = Mathf.Max(glowWant, 0f); game.CoreGlow(0.6f); }
            }
            if (chainDropT >= 0f)
            {
                chainDropT += dt;
                float k = Mathf.Clamp01(chainDropT / 0.7f);
                chainEnd = Vector3.Lerp(chainB, chainLying, k * k);
                if (k >= 1f) chainDropT = -1f;
                LayChain();
            }
            else if (links.Count > 0 && chainEnd == chainB)
            {
                // the chain stays on his wrist while he is chained
                var b = new Vector3(gp.x + 0.2f, FloorTop(gp.x) + 0.9f - (giant.Resting ? 0.35f : 0f), -0.2f);
                if ((b - chainB).sqrMagnitude > 1e-4f) { chainB = b; chainEnd = b; LayChain(); }
            }
            UpdateFriend(dt, gp);
        }

        void UpdateFriend(float dt, Vector3 gp)
        {
            if (friend == null) return;
            friend.LookAt = game.PlayerPosition;
            friend.Talking = lineShown != null;
            friend.TalkLine = lineIndex;
            var p = friendT.localPosition;
            if (!float.IsNaN(friendTarget))
            {
                float dir = Mathf.Sign(friendTarget - p.x);
                p.x = Mathf.MoveTowards(p.x, friendTarget, friendSpeed * dt);
                friend.WalkSpeed = friendSpeed; friend.WalkDir = dir;
                if (Mathf.Abs(p.x - friendTarget) < 1e-3f) { friendTarget = float.NaN; friend.WalkSpeed = 0f; }
            }
            else friend.WalkSpeed = 0f;
            friend.Crouch = friendSit;
            float floor = FloorAt(p.x, p.y);
            p.y = floor > p.y ? Mathf.MoveTowards(p.y, floor, dt * 7f) : Mathf.MoveTowards(p.y, floor, dt * 9f);
            friendT.localPosition = p;
            if (friendLantern != null && friendLantern.activeSelf)
            {
                // carried at the hand on the camera side, swinging with the walk
                float side = friend.WalkSpeed > 0.05f ? friend.WalkDir : Mathf.Sign(gp.x - p.x);
                friendLantern.transform.localPosition = new Vector3(side * 0.28f, (friendSit ? 0.25f : 0.72f) + Mathf.Sin(Time.time * 6f) * 0.03f * (friend.WalkSpeed > 0.05f ? 1f : 0.2f), -0.25f);
            }
        }

        void UpdateLine()
        {
            string line = timeline.LineAt(t, out _);
            if (line != null && line != lineShown)
            {
                lineIndex++;
                Nucleo.Audio.NucleoAudio.Current?.Utter(game.FriendVoice, line);
                Debug.Log($"[Story] line \"{line}\" t={t:F1}");
            }
            lineShown = line;
        }

        // ------------------------------------------------------------------ camera
        /// <summary>Where the camera wants to be now; <paramref name="smooth"/> when it follows the giant.</summary>
        public Vector3 CameraTarget(out bool smooth)
        {
            smooth = false;
            int i = Mathf.Max(0, shot);
            float local = t - timeline.Start(i);
            float x = timeline.CameraX(i, local);
            var cam = timeline.Shot(i).camera ?? new StoryCamera();
            if (float.IsNaN(x)) { smooth = true; x = Local(game.PlayerPosition).x + game.Giant.Motor.Facing * 2f; }
            return game.StoryFrame(x, cam.y, timeline.CameraPush(i, local));
        }

        // ------------------------------------------------------------------ the friend's lines and the skip bar (PixelUi)
        /// <summary>Draws the line on screen and the hold-to-skip bar (inside PixelUi.Begin/End).</summary>
        public void DrawGui(float W, float H)
        {
            if (ended) return;
            string line = timeline.LineAt(t, out float el);
            if (line != null && !skipping)
            {
                int shown = Mathf.Clamp((int)(el * ZoneGame.TalkCps), 0, line.Length);
                float w = Mathf.Round(Mathf.Min(W - 40f, 440f)), h = 48f, x = Mathf.Round((W - w) / 2f), y = Mathf.Round(H - h - 10f);
                PixelUi.DrawFrame(new Rect(x, y, w, h), PixelUi.Frame.Panel, 5);
                int nw = PixelUi.Measure(script.speaker) + 16;
                PixelUi.DrawFrame(new Rect(x + 14, y - 8, nw, 17), PixelUi.Frame.SlabLit, 9);
                PixelUi.Text(x + 22, y - 5, script.speaker, PixelUi.AmberLight);
                PixelUi.TextWrapped(new Rect(x + 14, y + 14, w - 28, h - 22), line, PixelUi.Bone, 1, shown, lineGap: 2);
            }
            if (!skipping) DrawSkip(skip, W, H, line != null);
        }

        /// <summary>The "hold to skip" plaque with its bar, bottom right (raised over a dialogue box when
        /// <paramref name="overBox"/>). Shared with the credits of the ending.</summary>
        public static void DrawSkip(SkipHold skip, float W, float H, bool overBox)
        {
            if (skip == null || !skip.Visible) return;
            string label = Loc.T("ui.story.hold_skip");
            float lw = PixelUi.Measure(label), bw = lw + 20f, bh = 26f, bx = Mathf.Round(W - bw - 8f), by = Mathf.Round(H - bh - 8f);
            if (overBox) by = Mathf.Round(H - 48f - 10f - bh - 12f);
            PixelUi.DrawFrame(new Rect(bx, by, bw, bh), PixelUi.Frame.Plaque, 3);
            PixelUi.Text(bx + 10, by + 5, label, PixelUi.Bone);
            PixelUi.Fill(new Rect(bx + 10, by + 16, lw, 3), PixelUi.Ink);
            PixelUi.Fill(new Rect(bx + 10, by + 16, Mathf.Round(lw * skip.Progress), 3), PixelUi.Amber);
        }

        /// <summary>True while any key or pad button is held (the skip input).</summary>
        public static bool AnyHeld() => AnyDown();

        // ------------------------------------------------------------------ the giant's driver
        sealed class Drive : IGiantInputSource
        {
            public Func<Vector3> position;
            public float target = float.NaN, speed = 0.36f;
            public bool jump;
            float hold;

            public GiantInput Read(float time)
            {
                var i = default(GiantInput);
                if (!float.IsNaN(target) && position != null)
                {
                    float d = target - position().x;
                    if (Mathf.Abs(d) > 0.12f) i.move = Mathf.Sign(d) * speed * Mathf.Clamp(Mathf.Abs(d) / 0.6f, 0.35f, 1f);
                    else target = float.NaN;
                }
                if (jump) { jump = false; i.jumpPressed = true; hold = 0.3f; }
                if (hold > 0f) { i.jumpHeld = true; hold -= Time.deltaTime; }
                return i;
            }
        }
    }
}
