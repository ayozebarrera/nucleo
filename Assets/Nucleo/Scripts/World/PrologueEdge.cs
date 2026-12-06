using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The playable edge of the crack in P3, after the vignettes (design/narrativa/prologo-escena.md, "El borde,
    /// jugable"): the golem stands at x 22 with the stake barrier behind him, the friend on the lip. Under the cinema bars
    /// the friend turns round and says his two lines (button to go on), throws his lantern into the crack (a warm light
    /// comes up out of it), says "we go down together" and climbs onto the golem's shoulder. Then the bars slide out, the
    /// HUD fades in and the player has the golem, with the friend riding on its shoulder, until it jumps into the crack
    /// (ZoneGame intercepts that exit: <see cref="ZoneGame.ArriveInG1"/>). Holding any key 1 s during the guided part
    /// goes straight to the playable moment. Data: the <c>edge</c> block of prologo-escena.json (<see cref="StoryEdge"/>).
    /// </summary>
    public sealed class PrologueEdge : MonoBehaviour
    {
        enum Step { Enter, Line, Throw, Climb, Play, Fall }

        ZoneGame game; StoryEdge cfg; RoomView room; SkipHold skip;
        readonly StoryAdvance advance = new();
        Step step; float st, lineT; int line = -1;
        Friend friend; GameObject held, flying; Vector3 throwFrom; Material crackGlow, crackMist; Transform crackLight;
        float lightK = -1f, barrierLookT = -1f, climbFrom;
        FriendRide ride;

        /// <summary>True while the guided part runs (no control, bars on).</summary>
        public bool Guided => step < Step.Play;
        /// <summary>True once the player has the golem.</summary>
        public bool Playing => step == Step.Play;
        /// <summary>The data.</summary>
        public StoryEdge Config => cfg;

        /// <summary>Starts the edge in the room just loaded. <paramref name="skipped"/>: the prologue was skipped, so the
        /// friend is already on the shoulder and the lantern already down (step 7).</summary>
        public void Init(ZoneGame g, StoryEdge e, bool skipped)
        {
            game = g; cfg = e ?? new StoryEdge(); room = g.Room;
            skip = new SkipHold(1f, 1f, 2f);
            var giant = game.Giant;
            giant.ScriptInput = null; giant.InputLocked = true; giant.Wake(); giant.SceneCurl = -1f;
            giant.transform.position = room.transform.TransformPoint(new Vector3(cfg.giantX, Floor(cfg.giantX), 0f));
            giant.Motor.Velocity = Vector2.zero; giant.Motor.Face(1); Physics.SyncTransforms();
            // the friend on the lip, his back to us, looking down into the crack, the lantern in his hand
            friend = new GameObject("EdgeFriend").AddComponent<Friend>();
            friend.transform.SetParent(room.transform, false);
            friend.transform.localPosition = new Vector3(cfg.friendX, Floor(cfg.friendX), 0.35f);
            friend.Build(room.Kit.coat, null, false);
            friend.FaceOverride = 1f;
            held = PrologueProps.Lantern(game, room, friend.transform, 1.1f);
            held.transform.localPosition = new Vector3(0.3f, 0.72f, -0.25f);
            // the guards' lanterns behind the barrier, in the village lane: still, flickering (the reason not to go back)
            foreach (float x in cfg.guardLanterns ?? System.Array.Empty<float>())
            {
                var l = PrologueProps.Lantern(game, room, room.transform, 1.1f);
                l.transform.localPosition = new Vector3(x, Floor(x) + 1.25f, 2.2f + (x % 2f) * 0.3f);
            }
            BuildCrackLight();
            if (skipped) { ToPlay(true); return; }
            game.Cinema.Set();
            step = Step.Enter; st = 0f;
            Debug.Log("[Edge] start");
        }

        float Floor(float x)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = g.H - 1; cy >= 0; cy--) if (g.At(cx, cy) == '#' && cy + 1 < g.H && g.At(cx, cy + 1) != '#') return cy + 1f;
            return 0f;
        }

        // A warm light down in the crack, out of frame below its mouth; the mist's foot turns amber with it.
        void BuildCrackLight()
        {
            float cx = (cfg.throwToX > 0f ? cfg.throwToX : 28.5f), y = Floor(cx - 3f);
            crackLight = new GameObject("CrackLight").transform;
            crackLight.SetParent(room.transform, false);
            crackLight.localPosition = new Vector3(cx, y - 2.2f, 0.6f);
            crackGlow = PrologueProps.Glow(room, "f5b45c", 0f, 4f); // a ragged painted opening of light, not rings
            PrologueProps.Part(crackLight, PrologueProps.Halo(3.6f), crackGlow, Vector3.zero);
            crackMist = PrologueProps.Glow(room, "f2d27a", 0f, 4f);
            PrologueProps.Part(crackLight, PrologueProps.Halo(3f), crackMist, new Vector3(0f, 1.6f, -0.3f));
            lightK = -1f;
        }

        /// <summary>Advances the edge (ZoneGame calls it every frame while it exists).</summary>
        public void Tick(float dt)
        {
            st += dt;
            var giant = game.Giant;
            if (friend != null) friend.LookAt = game.PlayerPosition;
            if (lightK >= 0f)
            {
                lightK = Mathf.Min(1f, lightK + dt / 1.5f);
                var fd = Pulses.Def("crack"); // the fire beyond the crack: a flame's own flicker (pulsos-propios)
                float f = Pulses.Flame(Time.timeSinceLevelLoad, new Vector2(fd.period, 0.37f), fd);
                crackGlow.SetFloat("_Intensity", 0.15f * Mathf.SmoothStep(0f, 1f, lightK) * f);
                crackMist.SetFloat("_Intensity", 0.06f * Mathf.SmoothStep(0f, 1f, lightK) * f);
            }
            if (flying != null)
            {
                flightT += dt;
                float k = Mathf.Clamp01(flightT / Mathf.Max(0.1f, cfg.throwSeconds));
                var to = new Vector3(cfg.throwToX, Floor(cfg.throwToX - 3f) - 3f, 0.3f);
                var p = Vector3.Lerp(throwFrom, to, k) + Vector3.up * 2.2f * 4f * k * (1f - k) * 0.6f;
                flying.transform.localPosition = p;
                flying.transform.localRotation = Quaternion.Euler(0f, 0f, -k * 400f);
                if (k >= 1f) { Destroy(flying); flying = null; }
            }
            if (Guided)
            {
                if (skip.Tick(PrologueStory.AnyHeld(), dt)) { Debug.Log("[Edge] skipped"); game.FadeSwap(() => ToPlay(true), 0.3f); step = Step.Play; return; }
                Guide(dt);
            }
            else if (step == Step.Play && ride != null)
            {
                // against the barrier he looks back at the guards' lanterns, then down into the crack (no words)
                float gx = room.transform.InverseTransformPoint(giant.transform.position).x;
                if (barrierLookT < 0f && gx < cfg.giantX - 2.2f) barrierLookT = 0f;
                if (barrierLookT >= 0f)
                {
                    barrierLookT += dt;
                    ride.Look = barrierLookT < 1.2f ? -1f : barrierLookT < 2.4f ? 1f : 0f;
                    if (barrierLookT > 6f && gx > cfg.giantX - 1f) barrierLookT = -1f;
                }
            }
        }

        void Guide(float dt)
        {
            switch (step)
            {
                case Step.Enter:
                    if (st >= cfg.turnAt) friend.FaceOverride = -1f; // he turns round to the golem
                    if (st >= cfg.turnAt + 0.6f) NextLine();
                    break;
                case Step.Line:
                    lineT += dt;
                    bool done = advance.TextForced || lineT * ZoneGame.TalkCps >= Text.Length;
                    bool go = PrologueStory.AcceptPressed() && advance.Press(lineT, cfg.lineMin, done) == StoryAdvance.Result.Next;
                    if (ZoneGame.Unattended && lineT >= cfg.lineMin + 0.6f) go = true;
                    if (!go) break;
                    if (line == 1) { step = Step.Throw; st = 0f; friend.FaceOverride = 1f; break; }
                    if (line >= 2) { step = Step.Climb; st = 0f; climbFrom = friend.transform.localPosition.x; break; }
                    NextLine();
                    break;
                case Step.Throw:
                    friend.Reach = Mathf.Clamp01(1f - Mathf.Abs(st - 0.35f) / 0.35f);
                    if (held != null && st >= 0.35f)
                    {
                        throwFrom = room.transform.InverseTransformPoint(held.transform.position);
                        flying = held; held = null;
                        flying.transform.SetParent(room.transform, true);
                        flightT = 0f;
                    }
                    if (held == null && flying == null && lightK < 0f)
                    {
                        lightWait += dt;
                        if (lightWait >= Mathf.Max(0f, cfg.lightDelay - cfg.throwSeconds))
                        {
                            lightK = 0f;
                            Nucleo.Audio.NucleoAudio.Current?.Play("land", room.transform.TransformPoint(new Vector3(cfg.throwToX, 0f, 0f)), 0.25f);
                            Debug.Log("[Edge] the lantern landed: light from the crack");
                        }
                    }
                    if (lightK >= 0.35f) { friend.FaceOverride = -1f; NextLine(); }
                    break;
                case Step.Climb:
                {
                    var giant = game.Giant;
                    float k = st / Mathf.Max(0.05f, cfg.crouchSeconds);
                    giant.SceneCurl = st < cfg.crouchSeconds + cfg.climbSeconds * 0.7f ? Mathf.Clamp01(k) * 0.4f : Mathf.Max(0f, 0.4f - (st - cfg.crouchSeconds - cfg.climbSeconds * 0.7f) * 1.4f);
                    // he walks to the golem's side, then up onto the shoulder
                    float gx = room.transform.InverseTransformPoint(giant.transform.position).x + 0.7f;
                    var fp = friend.transform.localPosition;
                    if (ride == null)
                    {
                        fp.x = Mathf.MoveTowards(fp.x, gx, cfg.walkSpeed * Time.deltaTime);
                        friend.WalkSpeed = Mathf.Abs(fp.x - gx) > 0.01f ? cfg.walkSpeed : 0f; friend.WalkDir = -1f;
                        friend.transform.localPosition = fp;
                        if (st >= cfg.crouchSeconds) { ride = friend.gameObject.AddComponent<FriendRide>(); ride.Mount(game, friend, cfg.climbSeconds * 0.6f); }
                    }
                    if (st >= cfg.crouchSeconds + cfg.climbSeconds) { giant.SceneCurl = -1f; ToPlay(false); }
                    break;
                }
            }
        }

        float flightT, lightWait;

        void NextLine()
        {
            line++;
            step = Step.Line; lineT = 0f; advance.Reset();
            friend.TalkLine = line; friend.Talking = true;
            Nucleo.Audio.NucleoAudio.Current?.Utter(game.FriendVoice, Text);
            Debug.Log($"[Edge] line \"{Text}\" clock={game.ShotClock:F1}");
        }

        string Text => cfg.lines != null && line >= 0 && line < cfg.lines.Length ? cfg.lines[line] : "";

        // Step 7: the bars slide out, the HUD fades in, the player has the golem with the friend on the shoulder.
        void ToPlay(bool atOnce)
        {
            step = Step.Play;
            if (held != null) { Destroy(held); held = null; }
            if (flying != null) { Destroy(flying); flying = null; }
            if (lightK < 0f) lightK = atOnce ? 1f : 0f;
            friend.Talking = false; friend.Reach = 0f; friend.WalkSpeed = 0f;
            if (ride == null) { ride = friend.gameObject.AddComponent<FriendRide>(); ride.Mount(game, friend, 0f); }
            var giant = game.Giant;
            giant.SceneCurl = -1f; giant.InputLocked = false;
            if (atOnce) game.Cinema.Set();
            game.Cinema.Out();
            game.Toast(Loc.T("hud.toast.free"));
            game.EdgeControl();
            Debug.Log($"[Edge] control: the bars slide out clock={game.ShotClock:F1}");
        }

        /// <summary>The golem went into the crack: the edge is over (the fall's fade is ZoneGame's).</summary>
        public void Fall() { step = Step.Fall; }

        /// <summary>Draws the friend's line over the bottom bar and the skip (inside PixelUi.Begin/End).</summary>
        public void DrawGui(float W, float H, float bar)
        {
            if (step == Step.Line && bar > 0f)
            {
                int shown = advance.TextForced ? Text.Length : Mathf.Clamp((int)(lineT * ZoneGame.TalkCps), 0, Text.Length);
                PrologueStory.DrawCinemaLine(W, H, bar, cfg.speaker, Text, shown, lineT >= cfg.lineMin);
            }
            if (Guided && bar > 0f) PrologueStory.DrawSkipInBar(skip, W, bar);
        }
    }

    /// <summary>The friend sitting on the golem's shoulder (prologo-escena.md, "Al hombro"): the anchor the camp uses for
    /// what the golem carries (campamento.json <c>pickup.shoulder</c>). <see cref="Mount"/> climbs up over some seconds;
    /// <see cref="Dismount"/> gets down to the floor beside the golem.</summary>
    public sealed class FriendRide : MonoBehaviour
    {
        ZoneGame game; Friend friend; Vector3 from, to; float k = 1f, seconds; bool down;
        /// <summary>Where he looks from up there: -1 left, +1 right, 0 the golem's way.</summary>
        public float Look;
        /// <summary>True once he is up (or back down).</summary>
        public bool Done => k >= 1f;

        /// <summary>Climbs from where he stands onto the shoulder in <paramref name="climb"/> seconds (0: at once).</summary>
        public void Mount(ZoneGame g, Friend f, float climb)
        {
            game = g; friend = f; from = f.transform.position; seconds = climb; k = climb > 0f ? 0f : 1f; down = false;
            friend.Seated = true; friend.WalkSpeed = 0f;
        }

        /// <summary>Gets down to the floor point <paramref name="floor"/> (world) in <paramref name="climb"/> seconds.</summary>
        public void Dismount(Vector3 floor, float climb)
        {
            from = Seat(); to = floor; seconds = climb; k = 0f; down = true;
            friend.Seated = false;
        }

        // the seat: the shoulder anchor, his hips 0.5 m over his feet when seated
        Vector3 Seat() => game.ShoulderPoint + Vector3.down * 0.5f;

        void LateUpdate()
        {
            if (game == null || friend == null) return;
            if (seconds > 0f && k < 1f) k = Mathf.Min(1f, k + Time.deltaTime / seconds);
            float e = Mathf.SmoothStep(0f, 1f, k);
            if (down)
            {
                transform.position = Vector3.Lerp(from, to, e) + Vector3.up * 0.4f * Mathf.Sin(e * Mathf.PI);
                if (k >= 1f) Destroy(this);
                return;
            }
            transform.position = Vector3.Lerp(from, Seat(), e) + Vector3.up * 0.5f * Mathf.Sin(e * Mathf.PI);
            float facing = game.Giant.Motor.Facing;
            friend.FaceOverride = Look != 0f ? Look : facing;
        }
    }

    /// <summary>Little things of the prologue's sets built by code: the brass lantern with its halo, the additive glow.</summary>
    static class PrologueProps
    {
        /// <summary>A small brass lantern with a warm flame; its light is its own shape grown in the lamp's flat steps
        /// (luces-emisor), <paramref name="halo"/> m across scaling the steps (1.4 the lamp's own), flickering on its own
        /// period.</summary>
        public static GameObject Lantern(ZoneGame game, RoomView room, Transform parent, float halo, float glow = 0.3f)
        {
            var root = new GameObject("Lantern");
            root.transform.SetParent(parent, false);
            var brass = game.MakeToon("3a2921", "7f5738", "d97a3e", "f5b45c");
            var flame = game.MakeToon("f5b45c", "f2d27a", "fffbe3", "fffbe3");
            flame.SetFloat("_CorruptImmune", 1f); flame.SetColor("_Emission", NucleoPalette.Hex("f5b45c") * 0.8f);
            Part(root.transform, ProcMesh.Rock(7, new Vector3(0.13f, 0.18f, 0.13f), 1, 0.04f), flame, Vector3.zero);
            Part(root.transform, ProcMesh.Rock(8, new Vector3(0.17f, 0.05f, 0.17f), 1, 0.04f), brass, new Vector3(0f, 0.11f, 0f));
            Part(root.transform, ProcMesh.Rock(9, new Vector3(0.15f, 0.04f, 0.15f), 1, 0.04f), brass, new Vector3(0f, -0.1f, 0f));
            var def = EmitterLight.Def("lamp");
            EmitterLight.GlowUnder(root.transform, Emitter(room, "lamp", "f5b45c", glow / 0.3f), def, 0.3f, ++lanternSalt * 7919, halo / LanternHalo);
            return root;
        }

        /// <summary>The halo size (m) a lantern's lamp steps are written for.</summary>
        const float LanternHalo = 1.4f;
        /// <summary>Each lantern's own rhythm (they are built before they are placed).</summary>
        static int lanternSalt;

        /// <summary>The emitter light (NucleoLight mode 13) of <paramref name="kind"/> in that colour, at a share of its strength.</summary>
        public static Material Emitter(RoomView room, string kind, string hex, float k)
        {
            var def = EmitterLight.Def(kind);
            var m = EmitterLight.Material(room.Kit.shaft, hex, def);
            m.SetFloat("_Intensity", def.intensity * k);
            return m;
        }

        /// <summary>The additive light material of the room's shafts, tinted; <paramref name="mode"/> is the shader's _Mote.</summary>
        public static Material Glow(RoomView room, string hex, float intensity, float mode)
        {
            // no default: the round stepped lamp glow (mode 7) is gone (pulsos-propios); an emitter's light is
            // Emitter(), grown from its shape
            var m = new Material(room.Kit.shaft);
            m.SetColor("_Color", NucleoPalette.Hex(hex).linear); m.SetFloat("_Intensity", intensity); m.SetFloat("_Mote", mode);
            return m;
        }

        /// <summary>A mesh child.</summary>
        public static void Part(Transform parent, Mesh mesh, Material mat, Vector3 at)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(parent, false); go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A camera-facing square of <paramref name="size"/> m for a halo.</summary>
        public static Mesh Halo(float size)
        {
            float h = size * 0.5f;
            var m = new Mesh { name = "Halo" };
            m.vertices = new[] { new Vector3(-h, -h, 0), new Vector3(h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0) };
            m.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

    }
}
