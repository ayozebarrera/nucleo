using System;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>The powers' numbers (golem-anim.json <c>powers</c>): which clip each move plays and where a held move waits.</summary>
    [Serializable]
    public sealed class PowerTuning
    {
        /// <summary>Concentrating (CARGA/purify): the clip, the time it holds at while the button is held, the tremble
        /// (model units at a full charge) and its rate (Hz), and the core light added at a full charge.</summary>
        public string charge = "charge";
        public float chargeHold = 0.3f, chargeTremble = 0.025f, chargeTrembleRate = 22f, chargeCore = 0.8f;
        /// <summary>Charge level cues (roadmap 0l): the vein flash's length (s, three hard steps), the tremble's pause at a
        /// level (s), the veins' flash, the glow they keep while ready / deep, the deep beat (Hz), the core's flash.</summary>
        public float chargeCueTime = 0.24f, chargePause = 0.1f, chargeVeinFlash = 1.6f, chargeVeinReady = 0.35f, chargeVeinDeep = 0.8f,
            chargeDeepBeat = 1.6f, chargeCoreFlash = 1.4f;
        /// <summary>Vein colours: the ready flash (white-hot) and the deep level (the core's deepest amber).</summary>
        public string chargeReadyColor = "fffbe3", chargeDeepColor = "d97a3e";
        /// <summary>The purifying slam, played from the release (the purify frame is its first frame: no latency).</summary>
        public string slam = "slam";
        /// <summary>The ram: the clip, the time it holds at while the ram lasts.</summary>
        public string ram = "ram";
        public float ramHold = 0.12f;
        /// <summary>Throws ahead and up (the stone leaves on the press: the clip starts on the release).</summary>
        public string throwAhead = "throwAhead", throwUp = "throwUp";
        /// <summary>The stomp: the tuck and dive (held during the fall) and the impact on landing.</summary>
        public string stomp = "stomp", stompLand = "stompLand";
        public float stompHold = 0.12f;
        /// <summary>A mushroom's launch (SETAS) and the push off a wall (TREPAR).</summary>
        public string bounce = "bounce", wallPush = "wallPush";
        /// <summary>Sliding down a wall: a puff of the zone's dust at the clawing hand every this many seconds, above this
        /// fall speed (m/s).</summary>
        public float wallDustEvery = 0.14f, wallDustSpeed = 1f;
        /// <summary>The move clips (they may start from the pose already showing: key pose "@").</summary>
        public string[] All() => new[] { charge, slam, ram, throwAhead, throwUp, stomp, stompLand, bounce, wallPush };
    }

    /// <summary>Climbing a vine (golem-anim.json <c>climb</c>): feet that hold, the body's weight swinging under the hands.</summary>
    [Serializable]
    public sealed class ClimbTuning
    {
        /// <summary>Foot hold heights above the standing foot (model units): a foot steps up to <see cref="footHigh"/>
        /// when the climb leaves it at <see cref="footLow"/> (leg straight), and down the other way; the step's time (s)
        /// and how far the foot swings off the vine on the way (model units).</summary>
        public float footLow = 0.02f, footHigh = 0.65f, footStep = 0.2f, footArc = 0.14f;
        /// <summary>Feet pressed towards the vine (model units, facing x) while they hold.</summary>
        public float footIn = 0.12f;
        /// <summary>Hanging still this long (s), one foot lets go and dangles.</summary>
        public float dangleAfter = 1.2f;
        /// <summary>The body's weight swinging sideways under the hands: spring frequency (Hz), damping, cap (model
        /// units), how far it hangs under the higher hand (model units), the kick of a sideways start, and the idle sway.</summary>
        public float swayFreq = 1.4f, swayDamping = 0.22f, swayMax = 0.3f, swayGrip = 0.3f, swayMove = 0.6f, swayIdle = 0.03f;
    }

    /// <summary>Resting at an altar (golem-anim.json <c>rest</c>): sit, curl, breathe as stone, uncurl (the shared curl).</summary>
    [Serializable]
    public sealed class RestTuning
    {
        /// <summary>The sit-and-curl clip, and when the curl starts and ends (s).</summary>
        public string settle = "restSettle";
        public float curlFrom = 0.3f, curlTo = 0.85f;
        /// <summary>The steps from where he was to the seat (s).</summary>
        public float slideTime = 0.3f;
        /// <summary>Breathing as stone: period (s), the rise (model units) and the crack and core glow swing (fraction).</summary>
        public float breathPeriod = 4.2f, breathRise = 0.04f, breathGlow = 0.35f;
        /// <summary>Where the curled stone sits over the seat (model units forward of the hips: centres its mass).</summary>
        public float seatHipX = -0.18f;
    }

    /// <summary>
    /// Plays one keyed move (a power) on the motor's events, additively, owning the arms while it plays. A clip's first
    /// key may be "@": the pose showing when it started (no snap). <see cref="Hold"/> keeps a held move (a charge, a
    /// ram, a stomp's fall) at its hold time while the motor stays in it.
    /// </summary>
    public sealed class MovePlayer
    {
        readonly GolemAnimConfig c;
        readonly PoseData from = new(), cur = new(), a = new(), b = new();
        AnimClip clip; float t = -1f, holdAt = -1f;

        /// <summary>A player over <paramref name="config"/>.</summary>
        public MovePlayer(GolemAnimConfig config) => c = config ?? new GolemAnimConfig();
        /// <summary>The move playing (null = none).</summary>
        public string Playing => t >= 0f ? clip?.name : null;
        /// <summary>Seconds into the move.</summary>
        public float Time => t;
        /// <summary>Arm ownership (0..1): the locomotion swing is taken off the arms by this.</summary>
        public float ArmOwn { get; private set; }

        /// <summary>Starts <paramref name="name"/> from the pose showing; <paramref name="hold"/> &gt;= 0 holds there while
        /// <see cref="Hold"/> is true.</summary>
        public void Play(string name, float hold = -1f)
        {
            var k = c.Clip(name);
            if (k == null) return;
            Copy(cur, from); clip = k; t = 0f; holdAt = hold;
        }

        /// <summary>Stops at once.</summary>
        public void Stop() { t = -1f; clip = null; ArmOwn = 0f; Zero(cur); }

        /// <summary>True while the motor stays in the held part of the move.</summary>
        public bool Hold;

        /// <summary>Advances and adds the move to <paramref name="p"/>.</summary>
        public void Step(float dt, ref StoneGiant.GiantPose p)
        {
            Zero(cur); ArmOwn = 0f;
            if (t < 0f || clip == null) return;
            t += dt;
            if (holdAt >= 0f && Hold && t > holdAt) t = holdAt;
            if (t >= clip.Length) { Stop(); return; }
            Sample(t);
            float tail = clip.keys.Length > 1 ? clip.keys[clip.keys.Length - 2].t : 0f;
            ArmOwn = t <= tail ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (t - tail) / Mathf.Max(1e-3f, clip.Length - tail));
            var idle = StoneGiant.GiantPose.Idle;
            p.frontHand = Vector2.Lerp(p.frontHand, idle.frontHand, ArmOwn);
            p.backHand = Vector2.Lerp(p.backHand, idle.backHand, ArmOwn);
            cur.AddTo(ref p, 1f);
        }

        void Sample(float time)
        {
            var keys = clip.keys;
            int i = 1;
            while (i < keys.Length - 1 && time > keys[i].t) i++;
            var ka = keys[i - 1]; var kb = keys[i];
            float u = Ease.Apply(kb.ease, Mathf.Clamp01((time - ka.t) / Mathf.Max(1e-4f, kb.t - ka.t)));
            PoseData.Lerp(Key(ka.pose), Key(kb.pose), u, cur);
        }

        PoseData Key(string pose) => pose == "@" ? from : c.Pose(pose);

        static void Copy(PoseData s, PoseData d) => PoseData.Lerp(s, s, 0f, d);
        static void Zero(PoseData d) => PoseData.Lerp(Rest, Rest, 0f, d);
        static readonly PoseData Rest = new();
    }

    /// <summary>
    /// Feet on a vine: each foot holds a height on the vine (it does not move in the world while it holds) and steps to
    /// a new hold when the climb leaves it out of reach: up to <see cref="ClimbTuning.footHigh"/> when the leg is
    /// straight, down when the knee is folded. One foot moves at a time, so the body always stands on one. Hanging
    /// still, one foot lets go and dangles. Heights are model units above the standing foot.
    /// </summary>
    public sealed class ClimbFeet
    {
        readonly ClimbTuning c;
        /// <summary>Each foot's height above the standing foot (model units), and whether it is stepping.</summary>
        public readonly float[] Height = new float[2];
        public readonly bool[] Stepping = new bool[2];
        readonly float[] from = new float[2], to = new float[2], st = new float[2];
        float still;
        /// <summary>How much each foot is pressed in towards the vine (0 = dangling).</summary>
        public readonly float[] Hold = { 1f, 1f };

        /// <summary>Feet on a vine tuned by <paramref name="tuning"/>.</summary>
        public ClimbFeet(ClimbTuning tuning) { c = tuning ?? new ClimbTuning(); Reset(); }

        /// <summary>Takes the vine: the near foot high, the far one low.</summary>
        public void Reset()
        {
            Height[0] = c.footHigh * 0.8f; Height[1] = c.footLow + 0.1f;
            Stepping[0] = Stepping[1] = false; Hold[0] = Hold[1] = 1f; still = 0f;
        }

        /// <summary>The body rose <paramref name="rise"/> model units this frame (negative = down); holding feet stay.</summary>
        public void Step(float dt, float rise)
        {
            for (int i = 0; i < 2; i++)
            {
                if (Stepping[i])
                {
                    // a fast climb shortens the step so the foot arrives before the other one runs out of leg
                    float speed = Mathf.Abs(rise) / Mathf.Max(1e-4f, dt);
                    float dur = Mathf.Min(c.footStep, 0.9f * (c.footHigh - c.footLow) / Mathf.Max(0.01f, speed));
                    st[i] += dt / Mathf.Max(0.05f, dur);
                    Height[i] = Mathf.Lerp(from[i], to[i], Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, st[i])));
                    if (st[i] >= 1f) Stepping[i] = false;
                }
                else Height[i] -= rise;
            }
            bool moving = Mathf.Abs(rise) > 1e-5f;
            still = moving ? 0f : still + dt;
            for (int i = 0; i < 2; i++) Hold[i] = Mathf.MoveTowards(Hold[i], i == 1 && still > c.dangleAfter ? 0f : 1f, dt * 3f);
            // Past its reach a holding foot slips along the vine (never a locked or folded-through leg).
            for (int i = 0; i < 2; i++) if (!Stepping[i]) Height[i] = Mathf.Clamp(Height[i], c.footLow - 0.04f, c.footHigh + 0.12f);
            if (!Stepping[0] && !Stepping[1])
            {
                if (rise > 0f)
                {
                    int lo = Height[0] <= Height[1] ? 0 : 1;
                    if (Height[lo] <= c.footLow) Begin(lo, c.footHigh);
                }
                else if (rise < 0f)
                {
                    int hi = Height[0] >= Height[1] ? 0 : 1;
                    if (Height[hi] >= c.footHigh + 0.08f) Begin(hi, c.footLow + 0.05f);
                }
            }
        }

        /// <summary>The foot's offset from its standing spot (facing space: in towards the vine and up), with the arc of a
        /// step off the vine.</summary>
        public Vector2 Offset(int i)
        {
            float arc = Stepping[i] ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(st[i])) : 0f;
            float dangle = 1f - Hold[i];
            return new Vector2(c.footIn * Hold[i] - c.footArc * arc, Mathf.Lerp(Height[i], 0f, dangle));
        }

        void Begin(int i, float target) { Stepping[i] = true; st[i] = 0f; from[i] = Height[i]; to[i] = target; }
    }

    /// <summary>
    /// Resting at an altar: a short walk onto the seat, sitting down and curling into the shared stone
    /// (<see cref="GolemCurl"/>), breathing as stone while the cracks and core glow with it, and the shared unfolding
    /// out (<see cref="GolemCurl.Uncurler"/>; moving hurries it).
    /// </summary>
    public sealed class RestLayer
    {
        readonly GolemAnimConfig c;
        readonly PoseData clipPose = new();
        readonly GolemCurl.Uncurler uncurl;
        float t = -1f, breathPh, slide;

        /// <summary>A rest layer over <paramref name="config"/>.</summary>
        public RestLayer(GolemAnimConfig config) { c = config ?? new GolemAnimConfig(); uncurl = new GolemCurl.Uncurler(c); }
        /// <summary>Curl amount (0..1) for <see cref="GolemCurl.Apply"/>.</summary>
        public float Curl { get; private set; }
        /// <summary>Breath (0..1) as stone; glow factor for the cracks and the core.</summary>
        public float Breath { get; private set; }
        public float Glow { get; private set; } = 1f;
        /// <summary>Visual offset still to walk onto the seat (m, world x).</summary>
        public float SlideOffset => slide * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, c.rest.slideTime))));
        /// <summary>Settling or resting.</summary>
        public bool Resting => t >= 0f;
        /// <summary>Getting up.</summary>
        public bool Waking => uncurl.Playing;

        /// <summary>Sits down and curls; <paramref name="fromOffset"/> is where the body was relative to the seat (m).</summary>
        public void Begin(float fromOffset) { t = 0f; slide = fromOffset; uncurl.Stop(); breathPh = 0f; }

        /// <summary>Gets up: the shared unfolding.</summary>
        public void End() { if (t < 0f) return; t = -1f; uncurl.Start(1f); }

        /// <summary>Stops at once (a teleport).</summary>
        public void Stop() { t = -1f; uncurl.Stop(); Curl = 0f; Glow = 1f; Breath = 0f; }

        /// <summary>Advances and adds the layer to <paramref name="p"/>.</summary>
        public void Step(float dt, bool moving, ref StoneGiant.GiantPose p)
        {
            var R = c.rest;
            Curl = 0f; Glow = 1f; Breath = 0f;
            if (t >= 0f)
            {
                t += dt;
                var clip = c.Clip(R.settle);
                if (clip != null && t < clip.Length) { GolemCombat.SampleClip(c, clip, t, clipPose); clipPose.AddTo(ref p, 1f); }
                Curl = Mathf.SmoothStep(0f, 1f, (t - R.curlFrom) / Mathf.Max(0.01f, R.curlTo - R.curlFrom));
                // breathing as stone, once curled
                breathPh += dt / Mathf.Max(0.5f, R.breathPeriod);
                Breath = GolemAnimator.BreathCurve(breathPh, 0.4f) * Curl;
                Glow = 1f + R.breathGlow * (Breath - 0.5f) * 2f * Curl;
            }
            else if (uncurl.Playing)
            {
                uncurl.Step(dt, moving, ref p);
                Curl = uncurl.Curl; Glow = uncurl.Core;
            }
        }

        /// <summary>After the curl is applied: the stone's breath (it rises and settles) and its place over the seat.</summary>
        public void AfterCurl(ref StoneGiant.GiantPose p)
        {
            var R = c.rest;
            p.crouch += R.breathRise * Breath; p.frontShoulder.y += R.breathRise * Breath; p.backShoulder.y += R.breathRise * Breath;
            p.frontHand.y += R.breathRise * Breath; p.backHand.y += R.breathRise * Breath;
            p.hipX += R.seatHipX * Curl;
        }
    }
}
