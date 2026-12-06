using System;
using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>What the golem may look at (golem-anim.json <c>life.gaze</c> gives each kind its priority).</summary>
    public enum InterestKind { Critter, Orin, Enemy, Corruption, Collectable, Rest, Door }

    /// <summary>A point of interest near the golem: where (world), what, and a stable id (for its cooldown).</summary>
    public struct Interest
    {
        public Vector2 pos;
        public InterestKind kind;
        public int id;
        /// <summary>A point of interest.</summary>
        public Interest(Vector2 pos, InterestKind kind, int id) { this.pos = pos; this.kind = kind; this.id = id; }
    }

    /// <summary>Gaze numbers: reach, priority per kind, how long a look lasts, cooldowns and limits.</summary>
    [Serializable]
    public sealed class GazeTuning
    {
        /// <summary>How far he notices things (m).</summary>
        public float radius = 7f;
        /// <summary>Priority per <see cref="InterestKind"/> (same order): higher wins.</summary>
        public float[] priority = { 2f, 5f, 4f, 3f, 3f, 2f, 1f };
        /// <summary>A look lasts this long (s, between the two), then that thing is left alone this long (s); between
        /// two looks he looks ahead at least this long (s). A new enemy is looked at at once.</summary>
        public float holdMin = 1.2f, holdMax = 2.4f, cooldown = 7f, gap = 1f;
        /// <summary>Head limits (deg): up/down, and the turn over the shoulder for something behind; the torso's share.</summary>
        public float maxPitch = 30f, behindYaw = 34f, behindTwist = 10f;
        /// <summary>How much the chest leans with a look up or down (share of the head's pitch).</summary>
        public float bodyShare = 0.25f;
        /// <summary>Above this share of the run speed the gaze is gone (it never fights the movement).</summary>
        public float speedFade = 0.55f;
        /// <summary>How fast the head turns (1/s).</summary>
        public float turnRate = 7f;
    }

    /// <summary>The golem living in the world (golem-anim.json <c>life</c>): gaze, gestures, tiredness, water, ledges.</summary>
    [Serializable]
    public sealed class LifeTuning
    {
        public GazeTuning gaze = new();
        /// <summary>Gestures answering Orin's lines (one per line, in turn), and the clips for a roar's flinch, the
        /// shake off out of the water and catching breath after an effort.</summary>
        public string[] gestures = { "nod", "tilt", "raiseHand" };
        public string flinch = "flinch", shakeOff = "shakeOff", catchBreath = "catchBreath";
        /// <summary>Low hearts: at or under this share of health he hunches (pose) and breathes heavier (rate Hz,
        /// depth model units).</summary>
        public float tiredBelow = 0.34f;
        public string tiredPose = "tired";
        public float tiredBreathRate = 0.9f, tiredBreathDepth = 0.035f;
        /// <summary>Effort: seconds of running plus this per strike; past <see cref="effortNeeded"/> and standing still
        /// <see cref="catchAfter"/> s, he catches his breath (once, then the effort is spent).</summary>
        public float effortPerStrike = 0.8f, effortNeeded = 6f, effortFade = 0.3f, catchAfter = 0.35f;
        /// <summary>Walking underwater: the balance pose and the arms' slow sway (Hz, model units).</summary>
        public string waterPose = "waterBalance";
        public float waterSwayRate = 0.7f, waterSway = 0.12f;
        /// <summary>Out of the water: the shake off plays if he stands within this long (s).</summary>
        public float shakeWindow = 0.8f;
        /// <summary>Toes over a ledge, standing: after this long (s) the balance pose, wobbling (Hz, model units, deg).</summary>
        public string ledgePose = "ledgeLean";
        public float ledgeAfter = 0.35f, ledgeRate = 1.7f, ledgeWobble = 0.16f, ledgeLeanWobble = 3f;
        /// <summary>Idle glances by zone (first letter of the room id): the canopy zones look up, the village zones look
        /// round at the houses; every this many seconds of standing (between the two), lasting <see cref="glanceTime"/>.</summary>
        public string canopyZones = "B", villageZones = "P";
        public float glanceMin = 5f, glanceMax = 8f, glanceTime = 1.6f, canopyPitch = -20f, villageYaw = 22f, villagePitch = -8f;
    }

    /// <summary>The frame's facts the life layer reads.</summary>
    public struct LifeInput
    {
        public float dt;
        /// <summary>The head (world) and the motor's facing.</summary>
        public Vector2 head;
        public int facing;
        /// <summary>Horizontal speed as a share of the run speed (0..1).</summary>
        public float speed01;
        /// <summary>On the ground; free (no action, climb, rest or scene owns the body); a strike or power plays.</summary>
        public bool grounded, free, acting;
        /// <summary>In water; walking on the floor under it.</summary>
        public bool inWater, waterWalk;
        /// <summary>Health share (0..1).</summary>
        public float health01;
        /// <summary>Toes over a ledge ahead.</summary>
        public bool ledge;
        /// <summary>Talking with Orin, and where his head is.</summary>
        public bool talking;
        public Vector2 talkTo;
        /// <summary>A move input this frame (cancels catching breath and gestures at once).</summary>
        public bool moving;
        /// <summary>The room id (its first letter is the zone).</summary>
        public string room;
    }

    /// <summary>
    /// The golem as a character in the world (batch 4, production/qa/evidence/golem-anim/plan.md): the head turns to
    /// things near him by priority with cooldowns (fading out with speed and during actions, so it never fights the
    /// movement), he answers Orin's lines with small gestures, hunches and breathes harder on low health, catches his
    /// breath after an effort, balances underwater and at a ledge's edge, shakes the water off and flinches at a roar.
    /// Purely visual: nothing here touches the motor.
    /// </summary>
    public sealed class GolemLife
    {
        readonly GolemAnimConfig c;
        readonly MovePlayer act;
        readonly Dictionary<int, float> cool = new();
        readonly HashSet<int> seenEnemies = new();
        float clock, holdT, gapT, pitch, yaw, twist, weight;
        int curId = -1; Vector2 curPos; InterestKind curKind;
        float effort, stillT, tiredW, waterW, ledgeT, ledgeW, shakeT = -1f, glanceT = -1f, nextGlance = 6f;
        bool wasInWater; int gestureN;
        float gPitch, gYaw;

        /// <summary>A life layer over <paramref name="config"/>.</summary>
        public GolemLife(GolemAnimConfig config) { c = config ?? new GolemAnimConfig(); act = new MovePlayer(c); }

        /// <summary>The thing looked at (-1 = none), its kind, and the gaze's weight (0..1).</summary>
        public int LookingAt => curId;
        public InterestKind LookKind => curKind;
        public float GazeWeight => weight;
        /// <summary>Accumulated effort (s of running; strikes add).</summary>
        public float Effort => effort;
        /// <summary>The gesture or reaction playing (null = none).</summary>
        public string Playing => act.Playing;
        /// <summary>Head angles of the gaze this frame (deg, before the weight).</summary>
        public float Pitch => pitch;
        public float Yaw => yaw;

        /// <summary>A strike was thrown (adds effort).</summary>
        public void Strike() => effort += c.life.effortPerStrike;
        /// <summary>Orin says a line: a small gesture in answer (nod, tilt, raised hand, in turn).</summary>
        public void Gesture()
        {
            var g = c.life.gestures;
            if (g == null || g.Length == 0) return;
            act.Play(g[gestureN++ % g.Length]);
        }
        /// <summary>A big roar nearby: a short flinch.</summary>
        public void Flinch() => act.Play(c.life.flinch);
        /// <summary>Forgets everything (a room change, a teleport).</summary>
        public void Reset() { curId = -1; cool.Clear(); seenEnemies.Clear(); act.Stop(); effort = 0f; ledgeT = 0f; shakeT = -1f; glanceT = -1f; }

        /// <summary>Advances and adds the layer to <paramref name="p"/>; <paramref name="near"/> are the points of interest.</summary>
        public void Step(in LifeInput i, IReadOnlyList<Interest> near, ref StoneGiant.GiantPose p)
        {
            var L = c.life; var G = L.gaze; float dt = i.dt;
            clock += dt;
            bool still = i.grounded && i.speed01 < 0.05f && i.free && !i.acting;
            stillT = still ? stillT + dt : 0f;

            // ---- gaze
            Gaze(i, near, G, dt);

            // ---- gestures and reactions (cancelled by a move: never slows control)
            if (i.moving && !i.talking && act.Playing != null && act.Playing != L.flinch) act.Stop();
            act.Step(dt, ref p);

            // ---- tiredness: low hearts hunch him and the breath gets heavy
            tiredW = Mathf.MoveTowards(tiredW, i.health01 <= L.tiredBelow && i.health01 > 0f ? 1f : 0f, dt * 1.5f);
            if (tiredW > 0f && (i.free || i.talking))
            {
                float w = tiredW * (1f - 0.6f * Mathf.Clamp01(i.speed01));
                c.Pose(L.tiredPose).AddTo(ref p, w);
                float b = Mathf.Sin(clock * L.tiredBreathRate * 2f * Mathf.PI) * L.tiredBreathDepth * tiredW;
                p.crouch += b * 0.6f; p.frontShoulder.y += b; p.backShoulder.y += b; p.headPitch -= b * 60f;
            }

            // ---- effort: running and striking add up; standing still afterwards he catches his breath once
            if (i.grounded && i.speed01 > 0.7f) effort += dt;
            else if (stillT > 1.5f) effort = Mathf.MoveTowards(effort, 0f, dt * L.effortFade);
            if (effort >= L.effortNeeded && stillT >= L.catchAfter && act.Playing == null && !i.talking)
            { act.Play(L.catchBreath); effort = 0f; }

            // ---- water: underwater he walks heavy, arms out for balance, slowly swaying
            waterW = Mathf.MoveTowards(waterW, i.waterWalk ? 1f : i.inWater ? 0.5f : 0f, dt * 3f);
            if (waterW > 0f)
            {
                c.Pose(L.waterPose).AddTo(ref p, waterW);
                float s = Mathf.Sin(clock * L.waterSwayRate * 2f * Mathf.PI) * L.waterSway * waterW;
                p.frontHand.y += s; p.backHand.y -= s; p.lean += s * 10f;
            }
            if (wasInWater && !i.inWater) shakeT = 0f;
            wasInWater = i.inWater;
            if (shakeT >= 0f)
            {
                shakeT += dt;
                if (i.grounded && i.speed01 < 0.3f && i.free && act.Playing == null) { act.Play(L.shakeOff); shakeT = -1f; }
                else if (shakeT > L.shakeWindow) shakeT = -1f;
            }

            // ---- a ledge under the toes: he leans back and his arms wobble for balance
            ledgeT = i.ledge && still ? ledgeT + dt : 0f;
            ledgeW = Mathf.MoveTowards(ledgeW, ledgeT > L.ledgeAfter ? 1f : 0f, dt * 4f);
            if (ledgeW > 0f)
            {
                c.Pose(L.ledgePose).AddTo(ref p, ledgeW);
                float s = Mathf.Sin(clock * L.ledgeRate * 2f * Mathf.PI);
                p.frontHand.y += s * L.ledgeWobble * ledgeW; p.backHand.y -= s * L.ledgeWobble * ledgeW;
                p.lean += s * L.ledgeLeanWobble * ledgeW;
            }
            ApplyGaze(ref p);
        }

        void Gaze(in LifeInput i, IReadOnlyList<Interest> near, GazeTuning G, float dt)
        {
            var L = c.life;
            bool can = (i.free || i.talking) && !i.acting;
            float speedW = 1f - Mathf.SmoothStep(0f, 1f, i.speed01 / Mathf.Max(0.05f, G.speedFade));
            float wTarget = can ? speedW : 0f;
            Vector2? target = null;

            if (i.talking) { target = i.talkTo; curId = -2; curKind = InterestKind.Orin; holdT = 0.5f; }
            else
            {
                if (curId == -2) curId = -1;
                // the current look goes on while it lasts and the thing is still near
                if (curId >= 0)
                {
                    bool found = false;
                    if (near != null) foreach (var n in near) if (n.id == curId) { curPos = n.pos; found = true; break; }
                    holdT -= dt;
                    if (!found || holdT <= 0f || (curPos - i.head).sqrMagnitude > G.radius * G.radius * 1.4f)
                    { cool[curId] = clock + G.cooldown; curId = -1; gapT = G.gap; }
                }
                gapT -= dt;
                if (curId < 0 && near != null && can)
                {
                    float best = float.MinValue; Interest pick = default; bool any = false;
                    foreach (var n in near)
                    {
                        float d = Vector2.Distance(n.pos, i.head);
                        if (d > G.radius) continue;
                        bool fresh = n.kind == InterestKind.Enemy && !seenEnemies.Contains(n.id);
                        if (!fresh && (gapT > 0f || (cool.TryGetValue(n.id, out var until) && until > clock))) continue;
                        int k = (int)n.kind;
                        float score = (G.priority != null && k < G.priority.Length ? G.priority[k] : 1f) * 10f - d + (fresh ? 100f : 0f);
                        if (score > best) { best = score; pick = n; any = true; }
                    }
                    if (any)
                    {
                        curId = pick.id; curPos = pick.pos; curKind = pick.kind;
                        if (pick.kind == InterestKind.Enemy) seenEnemies.Add(pick.id);
                        holdT = Mathf.Lerp(G.holdMin, G.holdMax, Hash01(pick.id, clock));
                    }
                }
                if (curId >= 0) target = curPos;
            }

            // idle glances by zone when nothing holds his eye
            float tp = 0f, ty = 0f, tt = 0f;
            if (target.HasValue)
            {
                var d = target.Value - i.head;
                float ahead = d.x * i.facing;
                tp = Mathf.Clamp(-Mathf.Atan2(d.y, Mathf.Max(0.6f, Mathf.Abs(d.x))) * Mathf.Rad2Deg, -G.maxPitch, G.maxPitch);
                if (ahead < -0.3f) { ty = G.behindYaw; tt = G.behindTwist; }
                glanceT = -1f;
            }
            else if (stillT > 0f && can && !string.IsNullOrEmpty(i.room))
            {
                char z = i.room[0];
                bool canopy = L.canopyZones != null && L.canopyZones.IndexOf(z) >= 0, village = L.villageZones != null && L.villageZones.IndexOf(z) >= 0;
                if (canopy || village)
                {
                    if (glanceT < 0f && stillT > nextGlance) { glanceT = 0f; }
                    if (glanceT >= 0f)
                    {
                        glanceT += dt;
                        if (canopy) tp = L.canopyPitch; else { tp = L.villagePitch; ty = L.villageYaw; }
                        if (glanceT > L.glanceTime) { glanceT = -1f; nextGlance = stillT + Mathf.Lerp(L.glanceMin, L.glanceMax, Hash01(7, clock)); }
                    }
                }
            }
            else { glanceT = -1f; nextGlance = Mathf.Lerp(L.glanceMin, L.glanceMax, Hash01(3, clock)); }

            float k2 = 1f - Mathf.Exp(-G.turnRate * dt);
            pitch = Mathf.Lerp(pitch, tp, k2); yaw = Mathf.Lerp(yaw, ty, k2); twist = Mathf.Lerp(twist, tt, k2);
            weight = Mathf.Lerp(weight, wTarget, k2);
            gPitch = pitch; gYaw = yaw;
        }

        /// <summary>Adds the gaze to the head (last, so the look wins only as much as its weight).</summary>
        void ApplyGaze(ref StoneGiant.GiantPose p)
        {
            p.headPitch += gPitch * weight; p.headYaw += gYaw * weight; p.twist += twist * weight;
            p.lean -= gPitch * c.life.gaze.bodyShare * weight; // the chest follows the look a little (up: weight back)
        }

        static float Hash01(int a, float b)
        {
            uint h = (uint)a * 2654435761u ^ (uint)(b * 1000f) * 2246822519u;
            h ^= h >> 15; h *= 2654435761u; h ^= h >> 13;
            return (h & 0xFFFF) / 65535f;
        }
    }
}
