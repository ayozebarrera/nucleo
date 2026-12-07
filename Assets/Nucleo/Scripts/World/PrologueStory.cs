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
    /// The prologue told in still vignettes (design/narrativa/prologo-escena.md, "Las viñetas"): plays
    /// Assets/Nucleo/Data/prologo-escena.json (<see cref="StoryScript"/>, timed by <see cref="StoryTimeline"/>) in the
    /// village rooms P1-P3. Each vignette is a still composed in the engine (<see cref="StoryShot.actors"/> placed in
    /// their poses, <see cref="StoryShot.props"/>, the cell's bars and the chain), alive only by breathing, the core's
    /// beat, flames and dust, under a slow push of the camera; it fades in from black and, once its time is up, waits for
    /// the accept button (<see cref="StoryAdvance"/>). Cinema bars frame it (<see cref="ZoneGame.Cinema"/>) and its one
    /// line is written over the bottom bar. Holding any key 1 s skips (<see cref="SkipHold"/>). At the end
    /// <see cref="ZoneGame.EndStory"/> opens the playable edge (PrologueEdge).
    /// <para>The two endings (design/narrativa/final.md, "Final con elección") play through the same player with their own
    /// vignettes (final-escena.json, A; final-b-escena.json, B) and an <c>onFinish</c> callback; their bars came in when the
    /// choice was made and stay. Their cues: room corrupt|wave|lamps-out (the village's lanterns and lit windows go out one by one)|grey (the whole frame drained to the corruption's grey)|roots-climb (grey roots up the houses);
    /// altar glow (G1's altar beats amber) | wake (N3's altar awake, the door's warm light) | fade (N3's altar goes out);
    /// light; sound; music set|duck|ambience; line. Friend poses add "sit" (on a stone, leaning).</para>
    /// </summary>
    public sealed class PrologueStory : MonoBehaviour
    {
        /// <summary>Flag set once the scene has been seen (played or skipped).</summary>
        public const string SeenFlag = "prologo:visto";
        // Unattended runs (pilots, captures) cannot press the button: a waiting vignette goes on after this long.
        const float UnattendedWait = 0.6f;

        ZoneGame game; StoryScript script; StoryTimeline timeline; SkipHold skip;
        readonly StoryAdvance advance = new();
        float t, endT = -1f, waitT; int shot = -1, composed = -1; string loadedRoom; bool skipping, ended, released;
        int lineIndex = -1; string lineShown;

        /// <summary>True while the scene plays.</summary>
        public bool Active => !ended;
        /// <summary>The giant's driver while the scene plays.</summary>
        public IGiantInputSource GiantInput => drive;
        /// <summary>Black over the picture (0..1).</summary>
        public float Black { get; private set; } = 1f;
        /// <summary>The script played.</summary>
        public StoryScript Script => script;
        /// <summary>Id of the vignette on screen (captures, logs).</summary>
        public string ShotId => shot >= 0 ? timeline.Shot(shot).id : "";

        readonly Drive drive = new();
        Action<bool> finish;
        Material altarGlow, altarStone; Color altarTint;

        // the current room and the still of the vignette on screen
        RoomView room; CellBarsEntity bars;
        Transform still;
        Friend friend; Transform friendT; GameObject friendLantern;
        readonly List<Villager> humans = new();
        readonly List<Material> stoneMats = new(); bool stonesSync;
        readonly List<(Transform t, Vector3 home)> swaying = new();
        readonly List<Transform> links = new(); Vector3 chainA, chainB; bool chainOnWrist;
        float glow, glowWant, coreBase, corePeriod = 1.6f;
        // the village's lanterns going out (ending B): each lamp's lights, the time it starts to go and its own intensity
        readonly List<(Material m, float at, float from)> lampsOut = new();
        // ending B in the village: the lit windows going dark (emission and the ramp to unlit glass) and the grey roots
        // climbing the houses (grown from 0 to their length)
        readonly List<(Material m, float at, Color emis, Color[] ramp)> windowsOut = new();
        readonly List<(Transform t, float at, float grow)> climbing = new();
        float drain, drainWant;
        static readonly string[] RampProps = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
        static readonly Color[] UnlitGlass = { NucleoPalette.Hex("0a1f22"), NucleoPalette.Hex("0f2b2e"), NucleoPalette.Hex("17434a"), NucleoPalette.Hex("1f3f44") };
        GameObject moonBeam;
        Transform markOn; float markHead, markAt = float.NaN;
        // the ending's life (final.md, 2026-12-07): Orin walking to a mark, the core's colour and strength easing within a
        // vignette, the light of the room easing to another preset, the village's lamps lighting and its roots coming apart
        float friendWalkTo = float.NaN, friendWalkSpeed;
        Color coreFrom, coreTo; float coreT = 1f, coreSecs = 1f, coreBaseWant = -1f;
        string lightFrom = "", lightTo = ""; float lightT = 1f, lightSecs = 1f;
        readonly List<(Material m, float at, float to)> lampsOn = new();
        readonly List<(Material m, float at, Color emis, Color[] ramp)> windowsOn = new();
        readonly List<(Transform t, float at, bool motes)> rootsClear = new();
        /// <summary>The sky's colours easing within a shot (A5: night to dawn; B4: to grey stone).</summary>
        readonly List<(Material m, string prop, Color from, Color to)> skyMats = new();
        float skyT = 1f, skySecs = 3f;
        static OrinAnimConfig orinCfg;
        static OrinAnimConfig OrinCfg => orinCfg ??= OrinAnimConfig.FromJson(Resources.Load<TextAsset>("orin-anim")?.text);

        /// <summary>Starts the scene. <paramref name="skipAtOnce"/>: skip it from the first frame (-nucleoStorySkip).</summary>
        public void Init(ZoneGame g, StoryScript s, bool skipAtOnce, Action<bool> onFinish = null)
        {
            finish = onFinish;
            game = g; script = s ?? new StoryScript();
            timeline = new StoryTimeline(script);
            skip = new SkipHold(script.skipHold, script.skipLock, script.skipHide);
            drive.position = () => game.PlayerPosition;
            foreach (var bad in timeline.Validate()) Debug.LogWarning("[Story] " + bad);
            Debug.Log($"[Story] start: {timeline.Count} shots, {timeline.Total:F1} s");
            Nucleo.Audio.NucleoAudio.Current?.SetMusic(script.music, 3f);
            if (script.letterbox != null && script.letterbox.px > 0f) game.Cinema.In();
            if (skipAtOnce) { skipping = true; endT = 0f; }
            EnterShot(0);
        }

        // ------------------------------------------------------------------ the clock
        /// <summary>Advances the scene by <paramref name="dt"/> seconds (called by ZoneGame while it plays).</summary>
        public void Tick(float dt)
        {
            if (ended) return;
            bool down = AnyDown();
            if (!skipping && skip.Tick(down, dt))
            {
                skipping = true; endT = 0f;
                Nucleo.Audio.NucleoAudio.Current?.SetMusic(null, script.skipFade);
                Debug.Log($"[Story] skipped at t={t:F1} ({ShotId})");
            }
            if (skipping)
            {
                endT += dt;
                Black = Mathf.Max(Black, Mathf.Clamp01(endT / Mathf.Max(0.01f, script.skipFade)));
                if (endT >= script.skipFade + script.endBlack) Finish(true);
                return;
            }
            // a held vignette: the clock stops at its hold point until the button (or, unattended, a moment)
            float holdAt = shot >= 0 ? timeline.HoldAt(shot) : float.NaN;
            float step = dt;
            if (!float.IsNaN(holdAt) && !released)
            {
                float start = timeline.Start(shot), min = holdAt - start, local = t - start;
                if (AcceptPressed())
                {
                    var r = advance.Press(local, min, LineDone());
                    if (r == StoryAdvance.Result.Next) released = true;
                }
                if (t >= holdAt - 1e-4f)
                {
                    // QA (-nucleoStoryShots): each vignette captured once, at its hold point, by its id
                    if (ZoneGame.StoryShots && waitT == 0f) game.CaptureNamed(ShotId);
                    waitT += dt;
                    if (StoryAdvance.Auto(min + waitT, min, script.autoAdvance) || (ZoneGame.Unattended && waitT >= UnattendedWait)) released = true;
                }
                if (!released) step = Mathf.Min(dt, Mathf.Max(0f, holdAt - t));
            }
            float prev = t; t += step;
            foreach (var f in timeline.Between(prev, t))
            {
                if (f.shot != shot) EnterShot(f.shot);
                Fire(f.cue);
            }
            int now = timeline.ShotAt(t);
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

        /// <summary>The accept button this frame: interact or jump (the keys the player has bound), Enter, or the pad's south
        /// button.</summary>
        public static bool AcceptPressed()
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            return ControlKeys.Pressed(GameAction.Interact) || ControlKeys.Pressed(GameAction.Jump)
                || (kb != null && kb.enterKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }

        bool LineDone()
        {
            string line = timeline.LineAt(t, out float el);
            return line == null || advance.TextForced || el * ZoneGame.TalkCps >= line.Length;
        }

        void Finish(bool skipped)
        {
            if (ended) return;
            ended = true;
            Debug.Log($"[Story] end ({(skipped ? "skipped" : "watched")}) t={t:F1}");
            if (finish != null) finish(skipped);
            else game.EndStory(skipped);
        }

        // ------------------------------------------------------------------ shots and rooms
        void EnterShot(int i)
        {
            if (i == shot || i < 0) return;
            shot = i; released = false; waitT = 0f; advance.Reset();
            var s = timeline.Shot(i);
            string id = s.room; int next = i;
            // a black shot loads the next room and composes the next vignette behind the black, so the cut needs no hitch
            if (string.IsNullOrEmpty(id))
                for (int k = i + 1; k < timeline.Count && string.IsNullOrEmpty(id); k++) { id = timeline.Shot(k).room; next = k; }
            if (!string.IsNullOrEmpty(id) && id != loadedRoom) LoadRoom(id);
            var lit = timeline.Shot(next);
            if (room != null && next != composed && IsVignette(lit)) Compose(next);
            game.StoryLight(lit.light);
            Debug.Log($"[Story] shot {s.id} ({s.room}) t={timeline.Start(i):F1} clock={game.ShotClock:F1}");
        }

        static bool IsVignette(StoryShot s) => s.hold || (s.actors != null && s.actors.Length > 0);

        void LoadRoom(string id)
        {
            loadedRoom = id;
            game.StoryRoom(id);
            room = game.Room;
            Debug.Log($"[Recorrido] sala {id} t={t:F2}");
            friend = null; friendT = null; friendLantern = null; still = null; composed = -1; moonBeam = null;
            altarGlow = null; altarStone = null; links.Clear(); humans.Clear(); stoneMats.Clear(); swaying.Clear(); lampsOut.Clear();
            windowsOut.Clear(); climbing.Clear(); lampsOn.Clear(); windowsOn.Clear(); rootsClear.Clear(); skyMats.Clear(); skyT = 1f; drain = drainWant = 0f; Shader.SetGlobalFloat("_NucleoStoryDrain", 0f);
            bars = null;
            foreach (var e in room.Entities) if (e is CellBarsEntity b) bars = b;
            // the camp's own friend steps out of the vignettes: the friend of each one is placed in its pose
            foreach (var e in room.Entities)
                if (e is FriendEntity fe) foreach (var f in fe.GetComponentsInChildren<Friend>(true)) f.gameObject.SetActive(false);
            drive.target = float.NaN;
            game.Giant.gameObject.SetActive(true);
        }

        Transform Root(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : room.transform, false);
            return go.transform;
        }

        Vector3 Local(Vector3 world) => room != null ? room.transform.InverseTransformPoint(world) : world;

        float FloorTop(float x)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = g.H - 1; cy >= 0; cy--) if (g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#' && cy + 1 < g.H) return cy + 1f;
            return 0f;
        }

        // ------------------------------------------------------------------ a vignette's still
        void Compose(int i)
        {
            composed = i;
            var s = timeline.Shot(i);
            if (still != null) Destroy(still.gameObject);
            still = Root("Still_" + s.id);
            friend = null; friendT = null; friendLantern = null; humans.Clear(); stoneMats.Clear(); swaying.Clear(); links.Clear();
            stonesSync = false; markOn = null; markAt = float.NaN; glowWant = 0f; glow = 0f; corePeriod = 1.6f;
            friendWalkTo = float.NaN; coreT = 1f; coreTo = coreFrom = ZoneGame.CoreAmber; game.StoryCoreTint = ZoneGame.CoreAmber; coreBaseWant = -1f; lightT = 1f;
            var giant = game.Giant;
            giant.SceneGlow = 0f; giant.ScenePoseEnd();
            StoryActor giantActor = null;
            foreach (var a in s.actors ?? Array.Empty<StoryActor>()) if (a != null && a.who == "giant") giantActor = a;
            if (giantActor == null) giant.gameObject.SetActive(false);
            else PlaceGiant(giantActor);
            if (bars != null && !string.IsNullOrEmpty(s.bars)) bars.Show(s.bars == "open");
            if (!string.IsNullOrEmpty(s.chain)) BuildChain(s.chain == "wrist");
            foreach (var a in s.actors ?? Array.Empty<StoryActor>())
            {
                if (a == null) continue;
                Transform who = a.who switch { "friend" => PlaceFriend(a), "human" => PlaceHuman(a), _ => null };
                if (who != null && a.mark >= 0f)
                {
                    markOn = who; markHead = a.who == "friend" ? 1.85f : 1.8f;
                    float lineAt = float.NaN;
                    foreach (var c in s.cues ?? Array.Empty<StoryCue>()) if (c != null && c.who == "line") { lineAt = c.at; break; }
                    markAt = timeline.Start(i) + (float.IsNaN(lineAt) ? 0f : lineAt + script.textDelay) + a.mark;
                }
            }
            foreach (var p in s.props ?? Array.Empty<StoryProp>()) if (p != null) PlaceProp(p);
            // the moon's beam over the cell at night, falling on the giant
            if (moonBeam != null) { Destroy(moonBeam); moonBeam = null; }
            if (s.light == "noche" && giantActor != null && FindDeep(room.transform, "Skylight") != null) MoonBeam(giantActor.x);
            var moon = FindDeep(room.transform, "WinMoon");
            if (moon != null) moon.gameObject.SetActive(s.light != "atardecer");
            var ms = FindDeep(room.transform, "MoonShaft");
            if (ms != null && ms.GetComponent<Renderer>() is { } msr)
            {
                var m = msr.material;
                m.SetColor("_Color", NucleoPalette.Hex(s.light == "atardecer" ? "f5a05c" : "9fb4e8").linear);
                m.SetFloat("_Intensity", s.light == "atardecer" ? 0.16f : 0.1f);
            }
            Physics.SyncTransforms();
        }

        void PlaceGiant(StoryActor a)
        {
            var giant = game.Giant;
            giant.gameObject.SetActive(true);
            giant.transform.position = room.transform.TransformPoint(new Vector3(a.x, FloorTop(a.x), 0f));
            giant.Motor.Velocity = Vector2.zero;
            if (a.face != 0f) giant.Motor.Face(a.face > 0f ? 1 : -1);
            drive.target = float.NaN;
            switch (a.pose)
            {
                case "rest": giant.Rest(); giant.SceneCurl = 1f; coreBase = 0.3f; break;
                case "kneel": giant.Rest(); giant.SceneCurl = game.FinalConfig.kneelTo; giant.ScenePose("sceneBow", 1.1f); coreBase = 0.6f; break; // ending A: kneeling, head bowed, his chest to the altar
                case "sit": giant.Rest(); giant.SceneCurl = 0.5f; coreBase = 0.35f; break;
                case "rising": giant.Rest(); giant.SceneCurl = 0.25f; coreBase = 0.45f; break;
                default: giant.Wake(); giant.SceneCurl = -1f; coreBase = 0.3f; break;
            }
            if (a.prop == "dim") coreBase = 0.08f;
            if (a.prop == "bright") { coreBase = 1f; corePeriod = 0.8f; } // ending A: the core at its brightest, beating fast
        }

        Transform PlaceFriend(StoryActor a)
        {
            friend = new GameObject("StoryFriend").AddComponent<Friend>();
            friendT = friend.transform;
            friendT.SetParent(still, false);
            friendT.localPosition = new Vector3(a.x, FloorTop(a.x), 0.45f + a.z);
            bool sit = a.pose == "sit";
            friend.Build(room.Kit.coat, null, false, sit);
            friend.Seated = sit;
            if (sit)
            {
                // a low stone to sit on (the camp's seat in E0), on his own depth
                var seat = Root("Seat", still);
                seat.localPosition = friendT.localPosition + new Vector3(0.05f, 0f, 0.12f);
                PrologueProps.Part(seat, ProcMesh.Rock(464, new Vector3(0.7f, 0.44f, 0.5f), 1, 0.06f, 0.3f), game.MakeToon("3f3b45", "5f5a5c", "837b75", "a39d88"), new Vector3(0f, 0.2f, 0f));
            }
            friend.FaceOverride = a.face;
            friend.Anim = new OrinAnim(OrinCfg);
            friend.Gaze = game.Giant.gameObject.activeSelf;
            friend.Crouch = a.pose == "crouch";
            friend.Reach = a.pose == "reach" ? 0.6f : a.pose == "point" ? 1f : 0f;
            if (a.prop == "lantern") { friendLantern = PrologueProps.Lantern(game, room, friendT, 1.1f); }
            else if (a.prop == "lantern-ground")
            {
                var l = PrologueProps.Lantern(game, room, still, 1.4f);
                float side = a.face != 0f ? a.face : 1f;
                l.transform.localPosition = new Vector3(a.x + side * 0.55f, FloorTop(a.x) + 0.12f, friendT.localPosition.z - 0.2f);
                swaying.Add((l.transform, l.transform.localPosition));
            }
            return friendT;
        }

        Transform PlaceHuman(StoryActor a)
        {
            var p = script.Human(a.id);
            if (p == null) { Debug.LogWarning("[Story] no human profile " + a.id); return null; }
            var v = new GameObject("Human_" + a.id).AddComponent<Villager>();
            v.transform.SetParent(still, false);
            v.transform.localPosition = new Vector3(a.x, FloorTop(a.x), 0.45f + a.z);
            v.Build(room.Kit.coat, p, a.face, a.pose, a.prop);
            humans.Add(v);
            return v.transform;
        }

        void PlaceProp(StoryProp p)
        {
            float floor = p.y > 0f ? p.y : FloorTop(p.x);
            switch (p.kind)
            {
                case "stone":
                {
                    var go = Root("GlowStone", still);
                    go.localPosition = new Vector3(p.x, floor + 0.07f, p.z);
                    var mat = game.MakeToon("0e4f5c", "22a6a6", "4fd0c4", "f2d27a");
                    mat.SetFloat("_CorruptImmune", 1f);
                    PrologueProps.Part(go, ProcMesh.Rock(31, new Vector3(0.2f, 0.14f, 0.18f), 1, 0.1f), mat, Vector3.zero);
                    // its light is the stone's own shape grown in flat steps (luces-emisor); its strength is driven below
                    var halo = PrologueProps.Emitter(room, "stone", "4fd0c4", 1f);
                    halo.SetFloat("_Intensity", 0.22f);
                    EmitterLight.GlowUnder(go, halo, EmitterLight.Def("stone"), 0.25f, Mathf.RoundToInt(p.x * 10f));
                    stoneMats.Add(mat); stoneMats.Add(halo);
                    stonesSync = p.value > 0f;
                    break;
                }
                case "flask":
                {
                    var go = Root("Flask", still);
                    go.localPosition = new Vector3(p.x, floor, p.z);
                    go.localRotation = Quaternion.Euler(0f, 0f, p.value > 0f ? 0f : 78f); // the empty one lies on its side
                    var glass = p.value > 0f ? game.MakeToon("d97a3e", "f5b45c", "f2d27a", "fffbe3") : game.MakeToon("1c1924", "26232c", "3f3b45", "5f5a5c");
                    glass.SetFloat("_CorruptImmune", 1f);
                    if (p.value > 0f) glass.SetColor("_Emission", NucleoPalette.Hex("f5b45c") * 0.8f);
                    PrologueProps.Part(go, ProcMesh.Rock(51, new Vector3(0.16f, 0.2f, 0.16f), 1, 0.04f), glass, new Vector3(0f, 0.1f, 0f));
                    PrologueProps.Part(go, ProcMesh.Rock(52, new Vector3(0.07f, 0.1f, 0.07f), 1, 0.04f), glass, new Vector3(0f, 0.24f, 0f));
                    if (p.value > 0f) EmitterLight.GlowUnder(go, PrologueProps.Emitter(room, "stone", "f5b45c", 1f), EmitterLight.Def("stone"), 0.2f, Mathf.RoundToInt(p.x * 10f) + 1);
                    break;
                }
                case "grass":
                {
                    // fresh grass where the golem used to sit (A6): the room's own grass, value = the patch's width (m)
                    var roots = new List<Vector3>(); var heights = new List<float>(); var flowers = new List<Color>();
                    float w = p.value > 0f ? p.value : 1.4f;
                    for (int k = 0; k < 64; k++)
                    {
                        float u = ProcMesh.Hash(k, 7, 3, 1), v = ProcMesh.Hash(k, 9, 5, 2);
                        float edge = 1f - Mathf.Abs(u - 0.5f) * 2f; // shorter toward the patch's ends
                        roots.Add(new Vector3(p.x + (u - 0.5f) * w, floor, p.z + (v - 0.5f) * 0.5f));
                        heights.Add(0.12f + 0.22f * edge * (0.6f + 0.4f * ProcMesh.Hash(k, 11, 2, 4)));
                        flowers.Add(k % 13 == 0 ? NucleoPalette.Hex("f2d27a") : new Color(0, 0, 0, 0));
                    }
                    var go = Root("Grass", still);
                    var mf = go.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = ProcMesh.Grass(roots, heights, flowers, 77);
                    go.gameObject.AddComponent<MeshRenderer>().sharedMaterial = room.Kit.grass;
                    break;
                }
                case "lantern":
                {
                    var l = PrologueProps.Lantern(game, room, still, 1.4f);
                    l.transform.localPosition = new Vector3(p.x, floor + 0.12f, p.z);
                    swaying.Add((l.transform, l.transform.localPosition));
                    break;
                }
                case "guards":
                    // three guards' lanterns far off, carried: they sway and flicker, never come closer
                    foreach (float dx in new[] { 0f, 2.2f, 3.9f })
                    {
                        var l = PrologueProps.Lantern(game, room, still, 2.2f);
                        l.transform.localPosition = new Vector3(p.x + dx, floor + 1.25f + dx * 0.04f, p.z + dx * 0.3f);
                        swaying.Add((l.transform, l.transform.localPosition));
                    }
                    break;
            }
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var c in root.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        // ------------------------------------------------------------------ cues (the ending; music and sounds)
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
                            giant.gameObject.SetActive(true);
                            giant.transform.position = room.transform.TransformPoint(new Vector3(c.x, FloorTop(c.x), 0f));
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
                        case "hide": drive.target = float.NaN; giant.gameObject.SetActive(false); break;
                        case "pose": giant.ScenePose(c.text, c.value > 0f ? c.value : 1f); break;
                        case "pose-end": giant.ScenePoseEnd(); break;
                        case "core": coreFrom = game.StoryCoreTint; coreTo = NucleoPalette.Hex(c.text); coreT = 0f; coreSecs = Mathf.Max(0.05f, c.x > 0f ? c.x : 1.5f); if (c.value >= 0f) coreBaseWant = c.value; break;
                        case "period": corePeriod = Mathf.Max(0.3f, c.value); break;
                        case "show": giant.gameObject.SetActive(true); break;
                    }
                    break;
                case "room":
                    if (c.what == "corrupt") game.EndingCorrupt();
                    else if (c.what == "wave") game.EndingWave(c.x, c.value > 0f ? c.value : 30f, c.text == "motes");
                    else if (c.what == "sky") SkyTo(c.text, c.x > 0f ? c.x : 3f); // text: top,high,low,horizon[,shade,body,lit]
                    else if (c.what == "moon-set") SkyNight(false);
                    else if (c.what == "lamps-out") LampsOut(timeline.Start(shot) + c.at, c.value > 0f ? c.value : 4f);
                    else if (c.what == "grey") drainWant = Mathf.Clamp01(c.value);
                    else if (c.what == "roots-climb") RootsClimb(timeline.Start(shot) + c.at, c.value > 0f ? c.value : 4f);
                    else if (c.what == "roots-grown") RootsClimb(-99f, 0.1f);
                    else if (c.what == "roots-clear") RootsClear(timeline.Start(shot) + c.at + c.x, c.value > 0f ? c.value : 3f); // x: delay (s)
                    else if (c.what == "lamps-on") LampsOn(timeline.Start(shot) + c.at + c.x, c.value > 0f ? c.value : 4f); // dark now, lit from x s
                    break;
                case "light":
                    if (c.value > 0f) { lightFrom = string.IsNullOrEmpty(lightTo) ? timeline.Shot(shot).light : lightTo; lightTo = c.what; lightT = 0f; lightSecs = c.value; }
                    else { game.StoryLight(c.what); lightTo = c.what; lightT = 1f; }
                    break;
                case "altar":
                    if (c.what == "wake") game.FinalLook?.WakeUp(true);
                    else if (c.what == "fade") game.FinalLook?.FadeOut(c.value > 0f ? c.value : 4f);
                    else if (c.what == "clear") game.FinalLook?.Clear(game.Fx);
                    else if (c.what == "lean") { if (game.FinalLook != null) game.FinalLook.Lean = c.value; }
                    else AltarGlow(string.IsNullOrEmpty(c.text) ? "f2d27a" : c.text);
                    break;
                case "friend": FriendCue(c); break;
                case "sound":
                    audio?.Play(c.text, room.transform.TransformPoint(new Vector3(c.x != 0f ? c.x : Local(game.PlayerPosition).x, 1f, 0f)), c.value > 0f ? c.value : 1f);
                    break;
                case "music":
                    if (c.what == "duck") audio?.Duck(c.value);
                    else if (c.what == "ambience") audio?.SetAmbience(c.text, c.value > 0f ? c.value : 0.5f, 2f);
                    else audio?.SetMusic(c.text, c.value > 0f ? c.value : 2f);
                    break;
            }
        }

        void FriendCue(StoryCue c)
        {
            if (c.what == "place")
            {
                if (friend != null) Destroy(friend.gameObject);
                if (still == null) still = Root("Still");
                PlaceFriend(new StoryActor { who = "friend", x = c.x, face = c.value });
                return;
            }
            if (friend == null) return;
            switch (c.what)
            {
                case "face": friend.FaceOverride = c.value; break;
                case "sit": case "crouch": friend.Crouch = true; break;
                case "stand": friend.StandUp(); break;
                case "play": friend.Anim?.Play(c.text, c.value > 0f); break;
                case "walk": friendWalkTo = c.x; friendWalkSpeed = c.value > 0f ? c.value : 0.9f; break;
                case "gaze": friend.Gaze = c.value > 0f; break;
                case "lantern": if (friendLantern != null) friendLantern.SetActive(c.value > 0f); break;
                case "reach": friend.Reach = c.value; break;
            }
        }

        /// <summary>A cold moonbeam falling slantwise from the cell's skylight onto x (the chained giant), with dust
        /// turning in it (NucleoLight mode 0 shaft, mode 1 motes). Night vignettes only.</summary>
        void MoonBeam(float x)
        {
            const float W = 0.9f;
            var sky = FindDeep(room.transform, "Skylight");
            var src = sky != null ? room.transform.InverseTransformPoint(sky.position) - new Vector3(0f, 0.55f, 0f) : new Vector3(x + 1f, FloorTop(x) + 4.6f, 0f);
            float dx = src.x - x, dy = src.y - FloorTop(x), Len = Mathf.Sqrt(dx * dx + dy * dy), Tilt = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
            moonBeam = new GameObject("StoryMoonBeam");
            moonBeam.transform.SetParent(room.transform, false);
            moonBeam.transform.localPosition = new Vector3(src.x, src.y, -0.35f);
            var shaftMat = PrologueProps.Glow(room, "9fb4e8", 0.13f, 0f);
            var sm = new Mesh { name = "MoonBeam" };
            sm.vertices = new[] { new Vector3(-W / 2, 0, 0), new Vector3(W / 2, 0, 0), new Vector3(-W * 0.85f, -Len, 0), new Vector3(W * 0.85f, -Len, 0) };
            sm.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            sm.triangles = new[] { 0, 1, 2, 1, 3, 2 }; sm.RecalculateBounds();
            var shaft = new GameObject("Shaft"); shaft.transform.SetParent(moonBeam.transform, false);
            shaft.transform.localRotation = Quaternion.Euler(0f, 0f, -Tilt);
            PrologueProps.Part(shaft.transform, sm, shaftMat, Vector3.zero);
            // dust: camera-facing motes (centre in uv1.xyz, seed in uv1.w) scattered inside the beam
            const int N = 46;
            var v = new Vector3[N * 4]; var uv = new Vector2[N * 4]; var cen = new List<Vector4>(N * 4); var tri = new int[N * 6];
            static float H(int i, int k) { float f = Mathf.Sin(i * 127.1f + k * 311.7f) * 43758.5453f; return f - Mathf.Floor(f); }
            for (int i = 0; i < N; i++)
            {
                float u = 0.12f + 0.85f * H(i, 1), half = W * (0.5f + 0.35f * u) * 0.8f;
                var p = new Vector4(-dx * u + (H(i, 2) - 0.5f) * 2f * half, -dy * u, (H(i, 3) - 0.5f) * 0.5f, H(i, 4));
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; cen.Add(p); }
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4;
                tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b + 1; tri[i * 6 + 4] = b + 3; tri[i * 6 + 5] = b + 2;
            }
            var dm = new Mesh { name = "MoonDust" };
            dm.vertices = v; dm.uv = uv; dm.SetUVs(1, cen); dm.triangles = tri;
            dm.bounds = new Bounds(new Vector3(-dx / 2f, -dy / 2f, 0f), new Vector3(Mathf.Abs(dx) + 4f, dy + 4f, 4f));
            var dustMat = PrologueProps.Glow(room, "c8d6f0", 0.9f, 1f);
            dustMat.SetFloat("_Mote", 1f); dustMat.SetFloat("_MoteSize", 0.05f); dustMat.SetFloat("_Drift", 0.35f);
            PrologueProps.Part(moonBeam.transform, dm, dustMat, Vector3.zero);
        }

        /// <summary>Ending B in the village (design/narrativa/final.md, B4): its street lanterns go out one by one, left to
        /// right, over <paramref name="seconds"/> from scene time <paramref name="from"/>.</summary>
        void LampsOut(float from, float seconds)
        {
            lampsOut.Clear();
            var found = new List<(Renderer r, float x)>();
            foreach (var r in room.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n != "LampHalo" && n != "LampPool" && n != "LampGlow" && n != "Moths" && n != "BellLantern") continue;
                if (!r.sharedMaterial || !r.sharedMaterial.HasProperty("_Intensity")) continue;
                found.Add((r, Local(r.bounds.center).x));
            }
            if (found.Count == 0) return;
            float x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var (_, x) in found) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); }
            foreach (var (r, x) in found)
            {
                var m = r.material; // its own copy: each lamp goes out on its own
                float u = x1 > x0 ? (x - x0) / (x1 - x0) : 0f;
                lampsOut.Add((m, from + u * seconds * 0.8f, m.GetFloat("_Intensity")));
            }
            // the lit windows and doors of the houses (the materials with an emission) go dark the same way, left to right
            windowsOut.Clear();
            var houses = new List<Renderer>();
            foreach (var r in room.GetComponentsInChildren<Renderer>(true))
                if (r is MeshRenderer && r.transform.parent != null && r.transform.parent.name.StartsWith("house-")) houses.Add(r);
            if (houses.Count > 0) foreach (var r in houses) { x0 = Mathf.Min(x0, Local(r.bounds.center).x); x1 = Mathf.Max(x1, Local(r.bounds.center).x); }
            foreach (var r in houses)
            {
                var mats = r.materials; // this house's own copies
                float u = x1 > x0 ? (Local(r.bounds.center).x - x0) / (x1 - x0) : 0f;
                foreach (var m in mats)
                {
                    if (!m.HasProperty("_Emission") || !m.HasProperty("_ColHigh")) continue;
                    var e = m.GetColor("_Emission");
                    if (e.maxColorComponent < 0.01f) continue;
                    var ramp = new Color[4];
                    for (int k = 0; k < 4; k++) ramp[k] = m.GetColor(RampProps[k]);
                    windowsOut.Add((m, from + u * seconds * 0.8f, e, ramp));
                }
            }
            Debug.Log($"[Story] lamps out: {found.Count} lights and {windowsOut.Count} lit windows over {seconds:F1} s");
        }

        /// <summary>Ending B in the village: grey roots climb every house's front and over its roof, growing over
        /// <paramref name="seconds"/> from scene time <paramref name="from"/>, left to right.</summary>
        void RootsClimb(float from, float seconds)
        {
            climbing.Clear();
            var mat = game.MakeToon("141019", "2a2630", "4a4650", "6a6468", 0f);
            mat.SetFloat("_CorruptImmune", 1f);
            var houses = new List<(Bounds b, string name)>();
            foreach (Transform h in room.GetComponentsInChildren<Transform>(true))
            {
                if (!h.name.StartsWith("house-") || h.parent == null || h.parent.name.StartsWith("house-")) continue;
                Bounds b = default; bool any = false;
                foreach (var r in h.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (any) houses.Add((b, h.name));
            }
            if (houses.Count == 0) return;
            float x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var (b, _) in houses) { x0 = Mathf.Min(x0, b.center.x); x1 = Mathf.Max(x1, b.center.x); }
            int i = 0;
            foreach (var (b, name) in houses)
            {
                float u = x1 > x0 ? (b.center.x - x0) / (x1 - x0) : 0f;
                bool far = name.StartsWith("house-k"); // the far houses: fewer, finer roots
                int n = far ? 2 : 3;
                for (int k = 0; k < n; k++, i++)
                {
                    float fx = (k + 0.5f) / n;
                    // from the foot of the front wall, up the wall and over the roof toward its ridge
                    var foot = new Vector3(Mathf.Lerp(b.min.x, b.max.x, fx), b.min.y - 0.1f, b.min.z - 0.08f);
                    var top = new Vector3(Mathf.Lerp(b.center.x, Mathf.Lerp(b.min.x, b.max.x, fx), 0.45f), b.max.y - b.size.y * (0.04f + 0.12f * (k % 2)), b.min.z + b.size.z * 0.25f);
                    var d = top - foot;
                    var t = new GameObject("ClimbRoot").transform;
                    t.SetParent(room.transform, true);
                    t.position = foot;
                    t.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                    float w = Mathf.Clamp(b.size.x * (far ? 0.012f : 0.02f), 0.05f, 0.14f);
                    PrologueProps.Part(t, ProcMesh.Strand(611 + i, d.magnitude, w, 0.3f), mat, Vector3.zero);
                    t.localScale = new Vector3(1f, 0.001f, 1f);
                    climbing.Add((t, from + u * seconds * 0.55f + 0.15f * k, seconds * 0.45f));
                }
            }
            Debug.Log($"[Story] roots climb {houses.Count} houses ({climbing.Count} roots) over {seconds:F1} s");
        }

        /// <summary>The ending, in G1: the room's altar lights up with the golem's light and beats like his core
        /// (final.md, A4 and A8): the altar's own outline grown in flat steps behind it (luces-emisor), never a disc.</summary>
        void AltarGlow(string hex)
        {
            AltarEntity altar = null;
            foreach (var e in room.Entities) if (e is AltarEntity a) { altar = a; break; }
            if (altar == null) return;
            var at = room.transform.InverseTransformPoint(altar.WorldBounds.center);
            altarGlow = PrologueProps.Emitter(room, "finalAltar", hex, 0f);
            // the stone itself takes the light on each beat (its own material copy: only this altar)
            altarTint = NucleoPalette.Hex(hex);
            var ped = altar.transform.Find("Pedestal");
            altarStone = ped != null && ped.GetComponent<Renderer>() is { } pr ? pr.material : null;
            var go = new GameObject("EndingAltarGlow");
            go.transform.SetParent(still != null ? still : room.transform, false);
            var pts = EmitterLight.FrontPoints(altar.gameObject, go.transform);
            if (pts.Count < 3) return;
            var outline = EmitterLight.Silhouette(pts, out var ac);
            go.transform.localPosition = new Vector3(0f, 0f, 0f);
            var halo = new GameObject("Steps").transform;
            halo.SetParent(go.transform, false);
            halo.localPosition = new Vector3(ac.x, ac.y, at.z + 0.6f);
            PrologueProps.Part(halo, EmitterLight.Glow(EmitterLight.Around(outline, ac), Vector2.zero, EmitterLight.Def("finalAltar"), Vector2.zero, 1.3f), altarGlow, Vector3.zero);
            Debug.Log($"[Story] altar glow {altar.Id} at x={at.x:F1} ({pts.Count} points)");
            game.Fx.Play("rest-glow", room.transform.TransformPoint(at), 1f, false, -1.3f);
        }

        static readonly Color[] MoteColors = { NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("f5b45c"), NucleoPalette.Hex("fffbe3") };

        /// <summary>Ending A in the village (A5): the lanterns and the windows, dark at first, light one by one left to
        /// right over <paramref name="seconds"/> from scene time <paramref name="from"/>.</summary>
        void LampsOn(float from, float seconds)
        {
            LampsOut(from, seconds); // the same lights and windows, in the same order
            lampsOn.Clear(); windowsOn.Clear();
            foreach (var (m, at, i0) in lampsOut) { lampsOn.Add((m, at, i0)); m.SetFloat("_Intensity", 0f); }
            foreach (var (m, at, emis, ramp) in windowsOut)
            {
                windowsOn.Add((m, at, emis, ramp));
                m.SetColor("_Emission", Color.black);
                for (int j = 0; j < 4; j++) m.SetColor(RampProps[j], UnlitGlass[j]);
            }
            lampsOut.Clear(); windowsOut.Clear();
        }

        /// <summary>Eases the room's sky gradient (and its clouds, given three more) to the palette colours in
        /// <paramref name="hexes"/> ("top,high,low,horizon[,cloudShade,cloudBody,cloudLit]") over
        /// <paramref name="seconds"/>: the morning coming up over the healed village (A5), the grey over the lost one (B4).
        /// Each renderer gets its own material copy, so the room's shared sky is untouched for play.</summary>
        void SkyTo(string hexes, float seconds)
        {
            skyMats.Clear();
            var h = (hexes ?? "").Split(',');
            void Ease(Transform tr, string[] props, int from)
            {
                if (tr == null) return;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.material;
                    for (int i = 0; i < props.Length && from + i < h.Length; i++)
                        if (m.HasProperty(props[i])) skyMats.Add((m, props[i], m.GetColor(props[i]), NucleoPalette.Hex(h[from + i].Trim())));
                }
            }
            Ease(FindDeep(room.transform, "SkyGradient"), new[] { "_SkyTop", "_SkyHigh", "_SkyLow", "_SkyHorizon" }, 0);
            if (h.Length >= 7)
                foreach (var r in room.GetComponentsInChildren<SkyDrift>(true)) Ease(r.transform, new[] { "_CloudShade", "_CloudBody", "_CloudLit" }, 4);
            skyT = 0f; skySecs = Mathf.Max(0.05f, seconds);
        }

        /// <summary>Shows or hides the night's moon and stars (the dawn has set them).</summary>
        void SkyNight(bool on)
        {
            foreach (var n in new[] { "Moon", "Stars", "MoonGlow" })
            {
                var t = FindDeep(room.transform, n);
                if (t != null) t.gameObject.SetActive(on);
            }
        }

        /// <summary>Ending A in the village (A5): the grey roots on the houses come apart into motes, left to right, over
        /// <paramref name="seconds"/> from scene time <paramref name="from"/>.</summary>
        void RootsClear(float from, float seconds)
        {
            rootsClear.Clear();
            float x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var (tr, _, _) in climbing) if (tr != null) { x0 = Mathf.Min(x0, tr.position.x); x1 = Mathf.Max(x1, tr.position.x); }
            foreach (var (tr, _, _) in climbing)
            {
                if (tr == null) continue;
                float u = x1 > x0 ? (tr.position.x - x0) / (x1 - x0) : 0f;
                rootsClear.Add((tr, from + u * seconds * 0.8f, true));
            }
            climbing.Clear();
        }

        // ------------------------------------------------------------------ the chain (P1)
        void BuildChain(bool onWrist)
        {
            var iron = game.MakeToon("110e17", "1c1924", "3f3b45", "5f5a5c");
            var mesh = PrologueArt.Link(0.3f, 0.035f);
            var gp = Local(game.PlayerPosition);
            float floor = FloorTop(gp.x);
            chainA = new Vector3(1.25f, floor + 3.1f, 0.5f);
            chainOnWrist = onWrist;
            // on the wrist while he is chained; open, its shackle lying on the floor by his ankle once he is free
            chainB = onWrist ? new Vector3(gp.x + 0.2f, floor + 0.55f, -0.2f) : new Vector3(gp.x + 0.6f, floor + 0.05f, -0.35f);
            for (int i = 0; i < 18; i++)
            {
                var go = new GameObject("Link");
                go.transform.SetParent(still, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
                links.Add(go.transform);
            }
            LayChain(onWrist ? 0.18f : 0.05f);
        }

        void LayChain(float sagK)
        {
            int n = links.Count;
            float sag = Mathf.Max(0.2f, Vector3.Distance(chainA, chainB) * sagK);
            Vector3 P(float u)
            {
                var p = Vector3.Lerp(chainA, chainB, u) + Vector3.down * sag * 4f * u * (1f - u);
                if (!chainOnWrist) p.y = Mathf.Max(p.y, chainB.y); // lying: it runs along the floor, never through it
                return p;
            }
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, u2 = (i + 1.5f) / n;
                var a = P(u); var b = P(Mathf.Min(1f, u2));
                var d = (b - a).sqrMagnitude > 1e-6f ? (b - a).normalized : Vector3.down;
                links[i].localPosition = a;
                links[i].localRotation = Quaternion.FromToRotation(Vector3.right, d) * Quaternion.Euler(i % 2 == 0 ? 0f : 90f + ProcMesh.Hash(i, 1, 2, 3) * 12f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------ per frame: what is alive in a still
        void UpdateActors(float dt)
        {
            var giant = game.Giant;
            var gp = Local(game.PlayerPosition);
            // the giant walking (the ending): a step up hops it
            if (!float.IsNaN(drive.target) && giant.Motor.Grounded)
            {
                float dir = Mathf.Sign(drive.target - gp.x);
                var g = room.Grid; int cx = Mathf.FloorToInt(gp.x + dir * 1.1f), cy = Mathf.FloorToInt(gp.y + 0.5f);
                if (g.At(cx, cy) == '#') drive.jump = true;
            }
            // the core: a slow beat in every vignette (dimmer when he has given up), beating with the stone when it is there
            glow = Mathf.MoveTowards(glow, glowWant, dt * (glowWant > glow ? 4f : 1.2f));
            float beat = Pulses.Heart(Time.timeSinceLevelLoad, new Vector2(Mathf.Max(0.1f, corePeriod), 0f), Pulses.Def("core")); // the core's double beat (pulsos-propios)
            foreach (var (m, at, from) in lampsOut)
            {
                // a lamp gutters (two flickers) and goes out in about a second
                float k = Mathf.Clamp01((t - at) / 1.1f);
                float flick = k > 0f && k < 0.6f ? 0.6f + 0.4f * Mathf.Sin(t * 37f) : 1f;
                m.SetFloat("_Intensity", from * (1f - Mathf.SmoothStep(0f, 1f, k)) * flick);
            }
            foreach (var (m, at, emis, ramp) in windowsOut)
            {
                float k = Mathf.Clamp01((t - at) / 1.1f);
                float flick = k > 0f && k < 0.6f ? 0.5f + 0.5f * Mathf.Sin(t * 41f) : 1f;
                float off = Mathf.SmoothStep(0f, 1f, k);
                m.SetColor("_Emission", emis * (1f - off) * flick);
                for (int j = 0; j < 4; j++) m.SetColor(RampProps[j], Color.Lerp(ramp[j], UnlitGlass[j], off));
            }
            foreach (var (tr, at, grow) in climbing)
                if (tr != null) tr.localScale = new Vector3(1f, Mathf.Max(0.001f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - at) / Mathf.Max(0.1f, grow)))), 1f);
            if (!Mathf.Approximately(drain, drainWant))
            {
                drain = Mathf.MoveTowards(drain, drainWant, dt / 1.2f);
                Shader.SetGlobalFloat("_NucleoStoryDrain", drain);
            }
            if (altarGlow != null) altarGlow.SetFloat("_Intensity", 0.4f + 0.45f * beat);
            if (altarStone != null) altarStone.SetColor("_Emission", altarTint * (0.18f + 0.4f * beat));
            float core = composed >= 0 ? coreBase * (0.55f + 0.45f * beat) : 0f;
            game.CoreGlow(Mathf.Max(glow, Mathf.Max(core, stonesSync ? beat * 0.6f : 0f)));
            for (int i = 0; i + 1 < stoneMats.Count; i += 2)
            {
                float k = stonesSync ? 0.5f + beat : 0.8f + 0.1f * Mathf.Sin(Time.time * 1.3f + i);
                stoneMats[i].SetColor("_Emission", NucleoPalette.Hex("4fd0c4") * 0.6f * k);
                stoneMats[i + 1].SetFloat("_Intensity", 0.22f * k);
            }
            // lanterns (their flames flicker on their own periods, EmitterLight): the far ones are carried and sway
            for (int i = 0; i < swaying.Count; i++)
            {
                var (tr, home) = swaying[i];
                if (tr == null) continue;
                bool carried = home.y - FloorTop(home.x) > 0.6f;
                if (carried) tr.localPosition = home + new Vector3(Mathf.Sin(Time.time * 1.6f + i * 1.9f) * 0.08f, Mathf.Abs(Mathf.Sin(Time.time * 1.6f + i * 1.9f)) * 0.05f, 0f);
            }
            // Orin walking to his mark (B2, A7): his own gait, his feet on the floor
            if (friend != null && !float.IsNaN(friendWalkTo))
            {
                var fp = friendT.localPosition;
                float dx = friendWalkTo - fp.x, stepX = Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx), friendWalkSpeed * dt);
                friend.WalkSpeed = Mathf.Abs(dx) > 0.02f ? friendWalkSpeed : 0f; friend.WalkDir = Mathf.Sign(dx);
                fp.x += stepX; fp.y = FloorTop(fp.x); friendT.localPosition = fp;
                if (Mathf.Abs(dx) <= 0.02f) { friendWalkTo = float.NaN; friend.WalkSpeed = 0f; }
            }
            // the core's colour easing within a vignette (A1: amber to white) and its strength (A2: the stone goes still)
            if (coreT < 1f) { coreT = Mathf.Min(1f, coreT + dt / coreSecs); game.StoryCoreTint = Color.Lerp(coreFrom, coreTo, Mathf.SmoothStep(0f, 1f, coreT)); }
            if (coreBaseWant >= 0f) coreBase = Mathf.MoveTowards(coreBase, coreBaseWant, dt / Mathf.Max(0.05f, coreSecs));
            // the room's light easing to another preset (B6: the camp goes dark round the two lights)
            if (skyT < 1f && skyMats.Count > 0)
            {
                skyT = Mathf.Min(1f, skyT + dt / skySecs);
                float k = Mathf.SmoothStep(0f, 1f, skyT);
                for (int i = 0; i < skyMats.Count; i++)
                {
                    var (m, prop, from, to) = skyMats[i];
                    if (m != null) m.SetColor(prop, Color.Lerp(from, to, k));
                }
            }
            if (lightT < 1f) { lightT = Mathf.Min(1f, lightT + dt / Mathf.Max(0.05f, lightSecs)); game.StoryLightBlend(lightFrom, lightTo, Mathf.SmoothStep(0f, 1f, lightT)); }
            foreach (var (m, at, to) in lampsOn)
            {
                // a lamp catches (two flickers) and burns in about a second
                float k = Mathf.Clamp01((t - at) / 1.1f);
                float flick = k > 0f && k < 0.6f ? 0.6f + 0.4f * Mathf.Sin(t * 37f) : 1f;
                m.SetFloat("_Intensity", to * Mathf.SmoothStep(0f, 1f, k) * flick);
            }
            foreach (var (m, at, emis, ramp) in windowsOn)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - at) / 1.1f));
                m.SetColor("_Emission", emis * k);
                for (int j = 0; j < 4; j++) m.SetColor(RampProps[j], Color.Lerp(UnlitGlass[j], ramp[j], k));
            }
            for (int i = 0; i < rootsClear.Count; i++)
            {
                var (tr, at, motes) = rootsClear[i];
                if (tr == null) continue;
                // each root comes apart from its tip back to where it grows from, shedding motes of light at the tip
                float k = Mathf.Clamp01((t - at) / 1.4f);
                if (k <= 0f) continue;
                tr.localScale = new Vector3(1f, Mathf.Max(0.001f, 1f - Mathf.SmoothStep(0f, 1f, k)), 1f);
                if (motes && k > 0.05f)
                {
                    rootsClear[i] = (tr, at, false);
                    foreach (var r in tr.GetComponentsInChildren<Renderer>()) game.Fx?.Motes(r.bounds, 10, MoteColors, -1.2f, 500 + i, 1.2f, 1.6f);
                }
                if (k >= 1f) tr.gameObject.SetActive(false);
            }
            foreach (var h in humans) if (h != null) h.LookAt = gp;
            if (friend != null)
            {
                friend.LookAt = game.PlayerPosition;
                friend.Talking = lineShown != null && LineIsFriends() && !friend.Crouch && friend.Anim?.Playing == null;
                friend.TalkLine = lineIndex;
                if (friendLantern != null)
                {
                    float side = friend.FaceOverride != 0f ? friend.FaceOverride : Mathf.Sign(gp.x - friendT.localPosition.x);
                    friendLantern.transform.localPosition = new Vector3(side * 0.28f, (friend.Crouch ? 0.25f : 0.72f) + Mathf.Sin(Time.time * 1.4f) * 0.01f, -0.25f);
                }
            }
        }

        bool LineIsFriends()
        {
            timeline.LineAt(t, out _, out string sp);
            return sp == null || sp == script.speaker;
        }

        void UpdateLine()
        {
            string line = timeline.LineAt(t, out _, out string speaker);
            if (line != null && line != lineShown)
            {
                lineIndex++;
                if (speaker == script.speaker) Nucleo.Audio.NucleoAudio.Current?.Utter(game.FriendVoice, line);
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
            if (IsBlack(i) && composed > i) i = composed; // under the black the camera is already on the next vignette
            float local = Mathf.Max(0f, t - timeline.Start(i));
            float x = timeline.CameraX(i, local);
            var cam = timeline.Shot(i).camera ?? new StoryCamera();
            if (float.IsNaN(x)) { smooth = true; x = Local(game.PlayerPosition).x + game.Giant.Motor.Facing * 2f; }
            return game.StoryFrame(x, cam.y, timeline.CameraPush(i, local));
        }

        bool IsBlack(int i) => string.IsNullOrEmpty(timeline.Shot(i).room);

        // ------------------------------------------------------------------ the line, the "!" and the skip (PixelUi)
        /// <summary>Draws the line, the "go on" mark, the "!" and the hold-to-skip plaque (inside PixelUi.Begin/End).
        /// With cinema bars (<paramref name="bar"/> &gt; 0) the line is written over the bottom bar; without them (the
        /// ending) it goes in the dialogue box.</summary>
        public void DrawGui(float W, float H, float bar)
        {
            if (ended) return;
            string line = timeline.LineAt(t, out float el, out string speaker);
            bool waiting = !skipping && shot >= 0 && !released && !float.IsNaN(timeline.HoldAt(shot)) && t >= timeline.HoldAt(shot) - 1e-4f;
            if (!skipping && bar > 0f)
            {
                int shown = line == null ? 0 : advance.TextForced ? line.Length : Mathf.Clamp((int)(el * ZoneGame.TalkCps), 0, line.Length);
                DrawCinemaLine(W, H, bar, speaker, line, shown, waiting);
            }
            else if (line != null && !skipping)
            {
                int shown = Mathf.Clamp((int)(el * ZoneGame.TalkCps), 0, line.Length);
                float w = Mathf.Round(Mathf.Min(W - 40f, 440f)), h = 48f, x = Mathf.Round((W - w) / 2f), y = Mathf.Round(H - h - 10f);
                PixelUi.DrawFrame(new Rect(x, y, w, h), PixelUi.Frame.Panel, 5);
                if (!string.IsNullOrEmpty(speaker))
                {
                    int nw = PixelUi.Measure(speaker) + 16;
                    PixelUi.DrawFrame(new Rect(x + 14, y - 8, nw, 17), PixelUi.Frame.SlabLit, 9);
                    PixelUi.Text(x + 22, y - 5, speaker, PixelUi.AmberLight);
                }
                PixelUi.TextWrapped(new Rect(x + 14, y + 14, w - 28, h - 22), line, PixelUi.Bone, 1, shown, lineGap: 2);
            }
            // the "!" over the friend: pops up with a 2 px hop and stays
            if (!skipping && markOn != null && !float.IsNaN(markAt) && t >= markAt)
            {
                var sp = game.GridPoint(markOn.position + Vector3.up * markHead);
                float hop = t - markAt < 0.12f ? -2f : 0f;
                var sz = PixelUi.IconSize("mark_alert");
                PixelUi.Icon("mark_alert", Mathf.Round(sp.x - sz.x / 2f), Mathf.Round(sp.y - sz.y + hop));
            }
            if (!skipping)
            {
                if (bar > 0f) DrawSkipInBar(skip, W, bar);
                else DrawSkip(skip, W, H, line != null);
            }
        }

        /// <summary>A cinematic line over the bottom bar (prologo-escena.md, "Texto"): the speaker's name small in amber,
        /// then the line in bone, centred in the bar, written letter by letter up to <paramref name="shown"/>; the kit's
        /// amber arrow blinks after it when the button can go on (<paramref name="next"/>). Shared with the edge.</summary>
        public static void DrawCinemaLine(float W, float H, float bar, string speaker, string line, int shown, bool next)
        {
            float y = Mathf.Round(H - bar + (bar - PixelUi.LineHeight) / 2f);
            float lw = line != null ? PixelUi.Measure(line) : 0f, sw = !string.IsNullOrEmpty(speaker) && line != null ? PixelUi.Measure(speaker) + 8f : 0f;
            float x = Mathf.Round((W - lw - sw) / 2f);
            if (line != null)
            {
                if (sw > 0f) PixelUi.Text(x, y, speaker, PixelUi.Amber);
                PixelUi.Text(x + sw, y, line, PixelUi.Bone, 1, true, shown);
            }
            if (next && (line == null || shown >= line.Length) && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.55f)
                PixelUi.ArrowDown(line != null ? x + sw + lw + 6f : Mathf.Round(W / 2f - 3f), y + 1f);
        }

        /// <summary>The cinema bars: pure black, <paramref name="bar"/> grid px top and bottom.</summary>
        public static void DrawBars(float W, float H, float bar)
        {
            if (bar <= 0f) return;
            PixelUi.Fill(new Rect(0, 0, W, bar), Color.black);
            PixelUi.Fill(new Rect(0, H - bar, W, bar + 1f), Color.black);
        }

        /// <summary>"Mantén para saltar" inside the top bar, on the right, small: no plaque over the picture.</summary>
        public static void DrawSkipInBar(SkipHold skip, float W, float bar)
        {
            if (skip == null || !skip.Visible) return;
            string label = Loc.T("ui.story.hold_skip");
            float lw = PixelUi.Measure(label), x = Mathf.Round(W - lw - 12f), y = Mathf.Round((bar - PixelUi.LineHeight - 5f) / 2f);
            PixelUi.Text(x, y, label, PixelUi.Dim);
            PixelUi.Fill(new Rect(x, y + PixelUi.LineHeight + 2f, lw, 2), PixelUi.Ink);
            PixelUi.Fill(new Rect(x, y + PixelUi.LineHeight + 2f, Mathf.Round(lw * skip.Progress), 2), PixelUi.Amber);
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

        // ------------------------------------------------------------------ the giant's driver (the ending's walks)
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
