using System;
using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>
    /// A pose as data (Resources/golem-anim.json): offsets added on top of the standing pose
    /// (<see cref="StoneGiant.GiantPose.Idle"/>), all in the giant's facing space (x forward, y up, model units, degrees).
    /// Layers add these with weights, so a fidget can play over the breathing and a landing over a run.
    /// </summary>
    [Serializable]
    public class PoseData
    {
        /// <summary>Body lean (degrees, negative = forward), body drop (negative = down), hips forward.</summary>
        public float lean, crouch, hipX;
        /// <summary>Torso twist and head nod / turn (degrees; see <see cref="StoneGiant.GiantPose"/>).</summary>
        public float twist, headPitch, headYaw;
        /// <summary>Hand target offsets and their depth offsets.</summary>
        public Vector2 frontHand, backHand;
        public float frontHandZ, backHandZ;
        /// <summary>Shoulder offsets.</summary>
        public Vector2 frontShoulder, backShoulder;
        /// <summary>Ankle offsets from the rest stance, foot pitches (degrees, positive = heel up), knee tuck.</summary>
        public Vector2 nearFoot, farFoot;
        public float nearToe, farToe, legTuck;

        /// <summary>Adds this pose times <paramref name="w"/> to <paramref name="p"/>.</summary>
        public void AddTo(ref StoneGiant.GiantPose p, float w)
        {
            if (w == 0f) return;
            p.lean += lean * w; p.crouch += crouch * w; p.hipX += hipX * w;
            p.twist += twist * w; p.headPitch += headPitch * w; p.headYaw += headYaw * w;
            p.frontHand += frontHand * w; p.backHand += backHand * w;
            p.frontHandZ += frontHandZ * w; p.backHandZ += backHandZ * w;
            p.frontShoulder += frontShoulder * w; p.backShoulder += backShoulder * w;
            p.nearFoot += nearFoot * w; p.farFoot += farFoot * w;
            p.nearToe += nearToe * w; p.farToe += farToe * w; p.legTuck += legTuck * w;
        }

        /// <summary>This pose blended towards <paramref name="b"/> by <paramref name="t"/>, into <paramref name="into"/>.</summary>
        public static void Lerp(PoseData a, PoseData b, float t, PoseData into)
        {
            into.lean = Mathf.Lerp(a.lean, b.lean, t); into.crouch = Mathf.Lerp(a.crouch, b.crouch, t); into.hipX = Mathf.Lerp(a.hipX, b.hipX, t);
            into.twist = Mathf.Lerp(a.twist, b.twist, t); into.headPitch = Mathf.Lerp(a.headPitch, b.headPitch, t); into.headYaw = Mathf.Lerp(a.headYaw, b.headYaw, t);
            into.frontHand = Vector2.Lerp(a.frontHand, b.frontHand, t); into.backHand = Vector2.Lerp(a.backHand, b.backHand, t);
            into.frontHandZ = Mathf.Lerp(a.frontHandZ, b.frontHandZ, t); into.backHandZ = Mathf.Lerp(a.backHandZ, b.backHandZ, t);
            into.frontShoulder = Vector2.Lerp(a.frontShoulder, b.frontShoulder, t); into.backShoulder = Vector2.Lerp(a.backShoulder, b.backShoulder, t);
            into.nearFoot = Vector2.Lerp(a.nearFoot, b.nearFoot, t); into.farFoot = Vector2.Lerp(a.farFoot, b.farFoot, t);
            into.nearToe = Mathf.Lerp(a.nearToe, b.nearToe, t); into.farToe = Mathf.Lerp(a.farToe, b.farToe, t); into.legTuck = Mathf.Lerp(a.legTuck, b.legTuck, t);
        }
    }

    /// <summary>A named key pose.</summary>
    [Serializable]
    public sealed class NamedPose : PoseData
    {
        /// <summary>Name the clips and the code refer to.</summary>
        public string name = "";
    }

    /// <summary>One key of a clip: at <see cref="t"/> seconds the clip is at <see cref="pose"/> (empty = the rest, no
    /// offset), reached from the previous key with the easing <see cref="ease"/> (linear, in, out, inOut, back).</summary>
    [Serializable]
    public sealed class ClipKey
    {
        public float t;
        public string pose = "";
        public string ease = "inOut";
    }

    /// <summary>A short keyed clip (an idle fidget): key poses with easing, played once.</summary>
    [Serializable]
    public sealed class AnimClip
    {
        public string name = "";
        public ClipKey[] keys = Array.Empty<ClipKey>();
        /// <summary>Length (s): the last key's time.</summary>
        public float Length => keys.Length == 0 ? 0f : keys[keys.Length - 1].t;
    }

    /// <summary>Standing still: breathing, weight shifts and fidgets.</summary>
    [Serializable]
    public sealed class IdleTuning
    {
        /// <summary>Breath period (s) and how much each breath varies (fraction), so it never loops visibly.</summary>
        public float breathPeriod = 3.4f, breathJitter = 0.22f;
        /// <summary>Fraction of a breath spent breathing in (the rest is the slower breath out).</summary>
        public float breathIn = 0.4f;
        /// <summary>Breathing in: the stone shoulders rise, the hands with them, the body straightens and lifts a
        /// little, the head lifts (model units / degrees at the top of a breath).</summary>
        public float breathShoulders = 0.07f, breathHands = 0.05f, breathCrouch = 0.025f, breathLean = 2f, breathHead = -3f;
        /// <summary>Core glow swing with the breath (fraction of its emission).</summary>
        public float breathCore = 0.25f;
        /// <summary>After effort (running, landing) the breath is faster and deeper: period divider and depth factor at
        /// full effort.</summary>
        public float effortBreathRate = 1.8f, effortBreathDepth = 1.6f;
        /// <summary>Weight shift between the feet: period range (s), hip travel (model units), lean (degrees), the
        /// unweighted heel's lift (degrees).</summary>
        public float shiftMin = 5f, shiftMax = 9f, shiftHip = 0.06f, shiftLean = 1.5f, shiftHeel = 9f;
        /// <summary>Seconds of standing still before fidgets, and the gap range between them (s).</summary>
        public float fidgetDelay = 1.6f, fidgetMin = 3.2f, fidgetMax = 6.5f;
        /// <summary>Fidget clip names (picked at random, never the same twice running).</summary>
        public string[] fidgets = Array.Empty<string>();
    }

    /// <summary>Walking and running: stride, cadence and the body over it.</summary>
    [Serializable]
    public sealed class LocoTuning
    {
        /// <summary>Half stride (model units: how far either side of its hip a foot plants) = strideBase + strideGain x
        /// speed (model units/s), capped at strideMax (the legs' reach with the running crouch).</summary>
        public float strideBase = 0.2f, strideGain = 0.06f, strideMax = 0.5f;
        /// <summary>Stance fraction of a cycle walking and running (below 0.5 the run has a flight phase), and the speed
        /// range (model units/s) over which the walk turns into the run.</summary>
        public float dutyWalk = 0.62f, dutyRun = 0.3f, runFrom = 2.5f, runTo = 6.5f;
        /// <summary>Swing foot height walking and running (model units).</summary>
        public float liftWalk = 0.14f, liftRun = 0.32f;
        /// <summary>Hip bob (model units) walking and running, the running crouch (model units, negative) and the forward
        /// lean at full run (degrees, negative = forward).</summary>
        public float bobWalk = 0.035f, bobRun = 0.09f, crouchRun = -0.12f, leanRun = -16f;
        /// <summary>Arm swing (model units of hand travel either side) walking and running, how far the hands come up
        /// running (bent arms), the arms' lag behind the legs (fraction of a cycle) and the torso twist with them (deg).</summary>
        public float armWalk = 0.3f, armRun = 0.55f, armRaise = 0.35f, armLag = 0.06f, twist = 7f;
        /// <summary>Head held up against the lean (fraction of the extra lean), and its bob follow-through (deg/unit).</summary>
        public float headUp = 0.45f, headBob = 25f;
        /// <summary>Speed (model units/s) under which the feet stop stepping; time a settling step takes (s) and how far
        /// off its rest spot a foot must be before standing still makes it step back (model units); delay (s).</summary>
        public float moveThreshold = 0.35f, settleTime = 0.2f, settleTolerance = 0.07f, settleDelay = 0.12f;
        /// <summary>Push-off heel lift at the end of a stance and toe lift before a heel strike (degrees).</summary>
        public float pushToe = 22f, strikeToe = -12f;
        /// <summary>Starting: lean and drop into the first step (deg / model units) and how long it lasts (s).
        /// Stopping: the braking plant (lean back, drop, arms forward), its length (s).</summary>
        public float startLean = -9f, startCrouch = -0.07f, startTime = 0.22f;
        public float brakeLean = 9f, brakeCrouch = -0.12f, brakeTime = 0.3f, brakeArms = 0.35f;
    }

    /// <summary>Jumping: the crouch inside the existing takeoff timing, the launch and the air keys.</summary>
    [Serializable]
    public sealed class AirTuning
    {
        /// <summary>Normalised rise speed at which the rise key is full, and fall speed at which the fall key is.</summary>
        public float riseFull = 0.6f, fallFull = 0.7f;
        /// <summary>How long (s) the launch extension lasts after the takeoff.</summary>
        public float launchTime = 0.14f;
    }

    /// <summary>Landing: the knees take the impact, a short recovery, heavier from high falls.</summary>
    [Serializable]
    public sealed class LandTuning
    {
        /// <summary>Recovery (s) of a soft and of a heavy landing (the depth is in the landSoft / landHeavy poses).</summary>
        public float recoverSoft = 0.2f, recoverHeavy = 0.4f;
        /// <summary>Fraction of the recovery spent going down (the impact), and the overshoot on the way up.</summary>
        public float attack = 0.12f, overshoot = 0.22f;
        /// <summary>Landing speed (m/s) under which no landing is shown, and from which a dust puff is asked for.</summary>
        public float minSpeed = 1f, dustSpeed = 3.5f;
    }

    /// <summary>Turning round: the body swings its chest to the camera and round instead of popping to the mirror.</summary>
    [Serializable]
    public sealed class TurnTuning
    {
        /// <summary>Yaw at the middle of the turn (degrees towards the camera), time to get there with the old facing
        /// and time back to profile with the new one (s).</summary>
        public float peak = 70f, outTime = 0.05f, backTime = 0.11f;
    }

    /// <summary>Follow-through: the hands and head lag the body's accelerations on springs.</summary>
    [Serializable]
    public sealed class SecondaryTuning
    {
        /// <summary>Spring frequency (Hz) and damping ratio of the lag.</summary>
        public float frequency = 3.2f, damping = 0.45f;
        /// <summary>Hand offset per unit of acceleration (model units per m/s²) sideways and vertically, and its cap.</summary>
        public float handX = 0.012f, handY = 0.01f, handMax = 0.35f;
        /// <summary>Head nod per unit of vertical acceleration (degrees per m/s²) and its cap.</summary>
        public float head = 0.6f, headMax = 14f;
        /// <summary>Core glow added by full effort, and how fast effort fades (1/s).</summary>
        public float effortCore = 0.35f, effortFade = 0.8f;
    }

    /// <summary>One strike of the combo (or the air strike): three key poses on the motor's own punch timing. The
    /// anticipation lives inside the windup (never added latency), the hit pose holds through the active frames, and the
    /// follow-through and settle run on after the motor has handed control back (they overlap with moving, jumping or
    /// the next strike).</summary>
    [Serializable]
    public sealed class StrikeData
    {
        /// <summary>Name (for QA logs) and its key poses: cocked, connecting, carried through.</summary>
        public string name = "", wind = "", hit = "", follow = "";
        /// <summary>Fraction of the windup spent cocking (the rest is the throw, accelerating into the hit frame).</summary>
        public float windShare = 0.55f;
        /// <summary>Seconds from the hit pose to the follow-through after the active frames, then back to rest.</summary>
        public float followIn = 0.06f, settle = 0.22f;
        /// <summary>A heavy strike: longer hitstop when it connects, a dust puff at the plant, more effort on the core.</summary>
        public bool heavy;
    }
    /// <summary>Combat: the three-hit combo, the air strike, hitstop, hurt and death (the respawn is the shared
    /// <see cref="CurlTuning"/> unfolding).</summary>
    [Serializable]
    public sealed class CombatTuning
    {
        /// <summary>The combo strikes in order (a press within <see cref="chainWindow"/> of the last hit frame goes on to
        /// the next; after the last one it starts again) and the strike thrown in the air.</summary>
        public StrikeData[] combo = Array.Empty<StrikeData>();
        public StrikeData air = new();
        /// <summary>Seconds after a hit frame in which the next press chains to the next strike.</summary>
        public float chainWindow = 0.4f;
        /// <summary>Hitstop (s) of a heavy strike that connects (the light ones keep the motor's), and the shudder of the
        /// body while frozen (metres, alternating each frame; translation only).</summary>
        public float heavyHitstop = 0.07f, hitShake = 0.03f, heavyShake = 0.06f;
        /// <summary>Hurt: poses for a hit from the front (thrown back) and from behind (thrown forward), how fast the
        /// flinch arrives (s) and how long it takes to fade (s). Only the picture: control is the motor's stun.</summary>
        public string hurtFront = "hurtFront", hurtBack = "hurtBack";
        public float hurtIn = 0.04f, hurtTime = 0.3f;
        /// <summary>Death: the collapse clip, when the body starts curling into a stone and when it is curled (s), when it
        /// hits the ground (dust), and how long the game waits before the fade (s).</summary>
        public string death = "death";
        public float deathCurlFrom = 0.32f, deathCurled = 0.62f, deathThud = 0.5f, deathHold = 0.3f;
    }
    /// <summary>The golem curled into a stone (<see cref="GolemCurl"/>): the one curled pose shared by the rest, the stomp
    /// tuck, death and respawn, and the one unfolding out of it.</summary>
    [Serializable]
    public sealed class CurlTuning
    {
        /// <summary>The curled pose (absolute: lean in degrees, drop and hand targets in model units, head nod).</summary>
        public float lean = -48f, crouch = -0.55f, headPitch = 16f;
        public Vector2 frontHand = new(0.55f, -0.95f), backHand = new(0.35f, -0.95f);
        /// <summary>The unfolding clip, when the stone has opened (s), and how much faster it plays when the player is
        /// already moving.</summary>
        public string uncurl = "uncurl";
        public float open = 0.42f, fast = 3f;
    }

    /// <summary>
    /// The playable golem's animation data (Resources/golem-anim.json): layered, keyed poses with easing, and the
    /// numbers of the procedural layers (stride, breath, landing...). Read by <see cref="GolemAnimator"/>; the batch plan
    /// is production/qa/evidence/golem-anim/plan.md.
    /// </summary>
    [Serializable]
    public sealed class GolemAnimConfig
    {
        public IdleTuning idle = new();
        public LocoTuning loco = new();
        public AirTuning air = new();
        public LandTuning land = new();
        public TurnTuning turn = new();
        public SecondaryTuning secondary = new();
        public CombatTuning combat = new();
        public CurlTuning curl = new();
        public PowerTuning powers = new();
        public ClimbTuning climb = new();
        public RestTuning rest = new();
        public LifeTuning life = new();
        public NamedPose[] poses = Array.Empty<NamedPose>();
        public AnimClip[] clips = Array.Empty<AnimClip>();

        Dictionary<string, NamedPose> byName;
        static readonly NamedPose Rest = new();

        /// <summary>Parses the JSON (null or empty: the defaults, no poses or clips).</summary>
        public static GolemAnimConfig FromJson(string json)
        {
            var c = string.IsNullOrEmpty(json) ? new GolemAnimConfig() : JsonUtility.FromJson<GolemAnimConfig>(json) ?? new GolemAnimConfig();
            c.idle ??= new IdleTuning(); c.loco ??= new LocoTuning(); c.air ??= new AirTuning(); c.land ??= new LandTuning();
            c.turn ??= new TurnTuning(); c.secondary ??= new SecondaryTuning();
            c.combat ??= new CombatTuning(); c.curl ??= new CurlTuning();
            c.powers ??= new PowerTuning(); c.climb ??= new ClimbTuning(); c.rest ??= new RestTuning();
            c.life ??= new LifeTuning(); c.life.gaze ??= new GazeTuning(); c.combat.combo ??= Array.Empty<StrikeData>(); c.combat.air ??= new StrikeData();
            c.poses ??= Array.Empty<NamedPose>(); c.clips ??= Array.Empty<AnimClip>(); c.idle.fidgets ??= Array.Empty<string>();
            foreach (var k in c.clips) k.keys ??= Array.Empty<ClipKey>();
            return c;
        }

        /// <summary>The pose named <paramref name="name"/>; the rest (no offset) for an empty or unknown name.</summary>
        public PoseData Pose(string name)
        {
            if (string.IsNullOrEmpty(name)) return Rest;
            return Index().TryGetValue(name, out var found) ? found : Rest;
        }

        /// <summary>True if a pose with that name exists.</summary>
        public bool HasPose(string name) => !string.IsNullOrEmpty(name) && Index().ContainsKey(name);

        Dictionary<string, NamedPose> Index()
        {
            if (byName == null) { byName = new Dictionary<string, NamedPose>(); foreach (var p in poses) if (p != null) byName[p.name] = p; }
            return byName;
        }

        void StrikeErrors(StrikeData k, List<string> e)
        {
            foreach (var n in new[] { k.wind, k.hit, k.follow }) if (!HasPose(n)) e.Add($"strike {k.name}: missing pose '{n}'");
            if (k.windShare <= 0f || k.windShare >= 1f) e.Add($"strike {k.name}: windShare must be inside 0..1");
            if (k.settle <= 0f || k.followIn < 0f) e.Add($"strike {k.name}: followIn >= 0 and settle > 0");
        }

        /// <summary>The clip named <paramref name="name"/>, or null.</summary>
        public AnimClip Clip(string name)
        {
            foreach (var c in clips) if (c != null && c.name == name) return c;
            return null;
        }

        /// <summary>Problems in the data (unknown pose or clip names, unordered keys, bad ranges). Empty = valid.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            foreach (var c in clips)
            {
                if (c.keys.Length < 2) e.Add($"clip {c.name}: needs two keys");
                for (int i = 0; i < c.keys.Length; i++)
                {
                    bool from = c.keys[i].pose == "@" && i == 0 && Array.IndexOf(powers.All(), c.name) >= 0;
                    if (!from && !string.IsNullOrEmpty(c.keys[i].pose) && !HasPose(c.keys[i].pose)) e.Add($"clip {c.name}: unknown pose {c.keys[i].pose}");
                    if (i > 0 && c.keys[i].t <= c.keys[i - 1].t) e.Add($"clip {c.name}: key {i} not after the previous one");
                    if (!Ease.Known(c.keys[i].ease)) e.Add($"clip {c.name}: unknown ease {c.keys[i].ease}");
                }
                if (c.keys.Length > 0 && !string.IsNullOrEmpty(c.keys[0].pose) && !(c.keys[0].pose == "@" && Array.IndexOf(powers.All(), c.name) >= 0)) e.Add($"clip {c.name}: must start at the rest pose (or '@', a move)");
                if (c.keys.Length > 0 && !string.IsNullOrEmpty(c.keys[c.keys.Length - 1].pose)) e.Add($"clip {c.name}: must end at the rest pose");
            }
            foreach (var f in idle.fidgets) if (Clip(f) == null) e.Add($"idle.fidgets: unknown clip {f}");
            foreach (var n in GolemAnimator.RequiredPoses) if (!HasPose(n)) e.Add($"missing pose {n}");
            if (loco.dutyRun <= 0f || loco.dutyWalk >= 1f || loco.dutyRun > loco.dutyWalk) e.Add("loco: duties must be 0 < run <= walk < 1");
            if (loco.strideBase <= 0f || loco.strideMax < loco.strideBase) e.Add("loco: stride must be 0 < base <= max");
            var C = combat;
            foreach (var k in C.combo) StrikeErrors(k, e);
            if (combat.combo.Length > 0) StrikeErrors(C.air, e);
            if (combat.combo.Length > 0)
            {
                foreach (var n in new[] { C.hurtFront, C.hurtBack }) if (!HasPose(n)) e.Add($"combat: missing pose {n}");
                foreach (var n in new[] { C.death, curl.uncurl }) if (Clip(n) == null) e.Add($"missing clip {n}");
                if (C.deathCurled <= C.deathCurlFrom) e.Add("combat: deathCurled must come after deathCurlFrom");
            }
            if (combat.combo.Length > 0)
            {
                foreach (var n in powers.All()) if (Clip(n) == null) e.Add($"powers: missing clip {n}");
                if (Clip(rest.settle) == null) e.Add($"rest: missing clip {rest.settle}");
                if (rest.curlTo <= rest.curlFrom) e.Add("rest: curlTo must come after curlFrom");
                if (climb.footHigh <= climb.footLow) e.Add("climb: footHigh must be above footLow");
                foreach (var n in life.gestures ?? Array.Empty<string>()) if (Clip(n) == null) e.Add($"life: missing gesture clip {n}");
                foreach (var n in new[] { life.flinch, life.shakeOff, life.catchBreath }) if (Clip(n) == null) e.Add($"life: missing clip {n}");
                foreach (var n in new[] { life.tiredPose, life.waterPose, life.ledgePose }) if (!HasPose(n)) e.Add($"life: missing pose {n}");
                if (life.gaze.priority == null || life.gaze.priority.Length != 7) e.Add("life.gaze: one priority per interest kind (7)");
            }
            if (idle.shiftMax < idle.shiftMin || idle.fidgetMax < idle.fidgetMin) e.Add("idle: ranges must be min <= max");
            return e;
        }
    }

    /// <summary>Easing curves for clip keys.</summary>
    public static class Ease
    {
        /// <summary>True for a known easing name.</summary>
        public static bool Known(string kind) => kind is "linear" or "in" or "out" or "inOut" or "back" or "";

        /// <summary>The eased value of <paramref name="t"/> (0..1).</summary>
        public static float Apply(string kind, float t)
        {
            t = Mathf.Clamp01(t);
            switch (kind)
            {
                case "linear": return t;
                case "in": return t * t * t;
                case "out": { float u = 1f - t; return 1f - u * u * u; }
                case "back": { const float s = 1.6f; float u = t - 1f; return 1f + u * u * ((s + 1f) * u + s); } // overshoots, settles
                default: return t * t * (3f - 2f * t);
            }
        }
    }
}
