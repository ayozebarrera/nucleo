using System;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>A damped spring for follow-through: kicked by velocity changes, it swings and settles back to zero.</summary>
    public sealed class LagSpring
    {
        /// <summary>Displacement and its rate.</summary>
        public float x, v;

        /// <summary>Adds an impulse (a change of rate).</summary>
        public void Kick(float dv) => v += dv;

        /// <summary>Advances the spring (semi-implicit Euler; stable at game frame rates for these frequencies).</summary>
        public void Step(float dt, float frequency, float damping, float max)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.1f, frequency);
            v += (-w * w * x - 2f * damping * w * v) * dt;
            x += v * dt;
            if (Mathf.Abs(x) > max) { x = Mathf.Sign(x) * max; v *= 0.5f; }
        }
    }

    /// <summary>
    /// The golem's feet on the ground (design: production/qa/evidence/golem-anim/plan.md, batch 1). A planted foot stays
    /// where it is in the world: in facing space it moves back exactly as fast as the body goes forward, so it cannot
    /// slide. The cycle phase advances with the ground speed (cadence = speed x duty / stride), each foot lifts when its
    /// phase leaves the stance and swings to its next plant ahead of the hip. Standing still, a foot left off its rest
    /// spot takes a settling step. Positions are facing-space ankle x (model units) and height above the ground.
    /// </summary>
    public sealed class FootPlanner
    {
        /// <summary>One foot.</summary>
        public struct Foot
        {
            /// <summary>Ankle x (facing space) and height above the ground (model units); pitch (degrees, heel up > 0).</summary>
            public float x, y, toe;
            /// <summary>True while it holds the ground.</summary>
            public bool planted;
            /// <summary>Swing: where it lifted, where it lands, progress 0..1.</summary>
            public float fromX, target, s;
        }

        /// <summary>Near (0) and far (1) foot.</summary>
        public readonly Foot[] feet = new Foot[2];
        /// <summary>Cycle phase (0..1): the near foot's stance starts at 0, the far one's at 0.5.</summary>
        public float Phase;
        /// <summary>Walk (0) to run (1) blend, stance fraction and half stride of the current step (model units).</summary>
        public float RunBlend, Duty, Stride;
        /// <summary>Bit 0 / bit 1: the near / far foot touched down during the last <see cref="Step"/>.</summary>
        public int TouchedDown;
        /// <summary>Rest ankle x of each foot and the x a moving foot's stride is centred on (under its hip).</summary>
        public readonly float[] restX = { StoneGiant.NearAnkleRest.x, StoneGiant.FarAnkleRest.x };
        public readonly float[] centerX = { StoneGiant.NearHipRest.x + 0.02f, StoneGiant.FarHipRest.x + 0.02f };
        static readonly float[] Offset = { 0f, 0.5f };
        bool moving; float stillT; float lift;

        /// <summary>A new planner with both feet planted at rest.</summary>
        public FootPlanner() => Reset();

        /// <summary>Both feet planted at their rest spots.</summary>
        public void Reset() => Land(restX[0], restX[1]);

        /// <summary>Both feet touch down at these ankle x (a landing).</summary>
        public void Land(float nearX, float farX)
        {
            feet[0] = new Foot { x = nearX, planted = true, target = nearX, fromX = nearX, s = 1f };
            feet[1] = new Foot { x = farX, planted = true, target = farX, fromX = farX, s = 1f };
            moving = false; stillT = 0f;
        }

        /// <summary>The body turned round: the planted feet keep their world spots, mirrored in facing space.</summary>
        public void Mirror()
        {
            for (int i = 0; i < 2; i++) { feet[i].x = -feet[i].x; feet[i].fromX = -feet[i].fromX; feet[i].target = -feet[i].target; }
            stillT = 0f;
        }

        /// <summary>Facing-space ankle offset of foot <paramref name="i"/> from its rest (what a pose takes).</summary>
        public Vector2 Offset2(int i) => new(feet[i].x - restX[i], feet[i].y);

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>
        /// Advances the feet by <paramref name="dt"/> with the body moving at <paramref name="v"/> (facing space, model
        /// units/s; negative = backwards). <paramref name="brakeAhead"/> plants a foot that ends its swing while
        /// stopping that far ahead of its rest (a braking plant).
        /// </summary>
        public void Step(float dt, float v, LocoTuning t, float brakeAhead = 0f)
        {
            TouchedDown = 0;
            float av = Mathf.Abs(v), dir = v >= 0f ? 1f : -1f;
            RunBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t.runFrom, t.runTo, av));
            Duty = Mathf.Lerp(t.dutyWalk, t.dutyRun, RunBlend);
            Stride = Mathf.Min(t.strideMax, t.strideBase + t.strideGain * av);
            lift = Mathf.Lerp(t.liftWalk, t.liftRun, RunBlend);
            // Planted feet hold their world spot: the body passes over them.
            for (int i = 0; i < 2; i++) if (feet[i].planted) feet[i].x -= v * dt;

            bool nowMoving = av > t.moveThreshold;
            if (nowMoving && !moving && feet[0].planted && feet[1].planted)
            {
                // Starting: the trailing foot pushes off first, the other one holds.
                int trail = dir * (feet[0].x - centerX[0]) <= dir * (feet[1].x - centerX[1]) ? 0 : 1;
                Phase = Frac(Duty - Offset[trail] + 1e-4f);
            }
            moving = nowMoving;
            if (moving)
            {
                stillT = 0f;
                Phase = Frac(Phase + av * Duty / (2f * Stride) * dt);
                for (int i = 0; i < 2; i++)
                {
                    ref Foot f = ref feet[i];
                    float u = Frac(Phase + Offset[i]);
                    bool swing = u >= Duty;
                    // A foot left too far behind (a sudden speed-up) steps now rather than drag.
                    if (f.planted && dir * (f.x - centerX[i]) < -(Stride + 0.25f)) swing = true;
                    if (swing)
                    {
                        if (f.planted) { f.planted = false; f.fromX = f.x; f.s = 0f; }
                        f.s = Mathf.Max(f.s, Mathf.Clamp01((u - Duty) / Mathf.Max(0.05f, 1f - Duty)));
                        f.target = centerX[i] + dir * Stride;
                        Swing(ref f, lift, t);
                    }
                    else if (!f.planted)
                    {
                        // Its stance has begun: finish the swing at once (normally it is already there) and plant.
                        f.s = Mathf.Min(1f, f.s + dt / 0.06f);
                        Swing(ref f, lift, t);
                        if (f.s >= 1f) Plant(ref f, i);
                    }
                    else
                    {
                        // Stance: the heel rolls up before the push-off, the toes come down after the heel strike.
                        float late = Mathf.InverseLerp(Duty - 0.18f, Duty, u), early = 1f - Mathf.Clamp01(u / 0.08f);
                        f.toe = t.pushToe * late * late + t.strikeToe * early;
                    }
                }
                return;
            }

            stillT += dt;
            for (int i = 0; i < 2; i++)
            {
                ref Foot f = ref feet[i];
                if (f.planted) { f.toe = Mathf.MoveTowards(f.toe, 0f, dt * 120f); continue; }
                // A swing in progress when the body stops lands on (or a little ahead of) the rest spot.
                f.target = restX[i] + brakeAhead;
                f.s = Mathf.Min(1f, f.s + dt / Mathf.Max(0.05f, t.settleTime));
                Swing(ref f, lift * 0.7f, t);
                if (f.s >= 1f) Plant(ref f, i);
            }
            if (stillT > t.settleDelay && feet[0].planted && feet[1].planted)
            {
                // Standing still with a foot off its rest spot: one settling step (the worse foot first).
                float e0 = Mathf.Abs(feet[0].x - restX[0]), e1 = Mathf.Abs(feet[1].x - restX[1]);
                int w = e0 >= e1 ? 0 : 1;
                if (Mathf.Max(e0, e1) > t.settleTolerance)
                {
                    ref Foot f = ref feet[w];
                    f.planted = false; f.fromX = f.x; f.s = 0f; f.target = restX[w];
                    lift = Mathf.Max(lift, t.liftWalk);
                }
            }
        }

        void Plant(ref Foot f, int i)
        {
            f.planted = true; f.x = f.target; f.y = 0f; f.s = 1f; f.toe = 0f;
            TouchedDown |= 1 << i;
        }

        static void Swing(ref Foot f, float lift, LocoTuning t)
        {
            float e = Mathf.SmoothStep(0f, 1f, f.s);
            f.x = Mathf.Lerp(f.fromX, f.target, e);
            f.y = lift * Mathf.Sin(Mathf.PI * f.s);
            // Toes trail down off the push, come up for the heel strike.
            f.toe = f.s < 0.35f ? t.pushToe * (1f - f.s / 0.35f) : f.s > 0.6f ? t.strikeToe * ((f.s - 0.6f) / 0.4f) : 0f;
        }
    }

    /// <summary>One frame of what the golem's body is doing, for <see cref="GolemAnimator.Step"/>.</summary>
    public struct GolemAnimInput
    {
        /// <summary>Frame time (s).</summary>
        public float dt;
        /// <summary>Body velocity (world, m/s).</summary>
        public float vx, vy;
        /// <summary>Run speed and takeoff speed (m/s), and metres per model unit of the visual.</summary>
        public float maxSpeed, jumpSpeed, scale;
        /// <summary>Facing of the motor (+1 / -1).</summary>
        public int facing;
        /// <summary>Standing on the ground; free to move (no action, climb, rest or scene pose owns the body).</summary>
        public bool grounded, free;
        /// <summary>An action owns the body on top of the locomotion (a strike): no fidgets, and a turn is instant (the
        /// hitboxes and the picture face the same way on the strike's first frame).</summary>
        public bool acting;
        /// <summary>A takeoff this frame; whether it gets the crouch (a standing takeoff).</summary>
        public bool jumped, anticipate;
        /// <summary>A landing this frame and its speed (m/s); speed at which a landing looks fully heavy.</summary>
        public bool landed;
        public float landSpeed, heavyLookSpeed;
        /// <summary>How far the body has risen above its launch ground (m), for the held-back takeoff.</summary>
        public float rise;
        /// <summary>The takeoff's visual crouch and release times (s), giant-motor.json anim block.</summary>
        public float crouchTime, releaseTime;
    }

    /// <summary>
    /// The playable golem's animation layer (batch 1: idle, locomotion, jump, landing, turn, follow-through). It turns
    /// the motor's state into a <see cref="StoneGiant.GiantPose"/> from layered, keyed poses in golem-anim.json plus
    /// procedural cycles. It never adds input latency: the takeoff stays on the press frame (the crouch is drawn while
    /// the visual is held on the ground, as before), the facing flips the hitboxes at once (only the picture swings
    /// round), and every accent overlaps with control. No scale anywhere: weight is bent knees, dropped hips, leads.
    /// </summary>
    public sealed class GolemAnimator
    {
        /// <summary>Key poses the code asks golem-anim.json for.</summary>
        public static readonly string[] RequiredPoses = { "jumpCrouch", "jumpLaunch", "airRise", "airApex", "airFall", "landSoft", "landHeavy" };

        readonly GolemAnimConfig c;
        readonly System.Random rng;
        /// <summary>The feet.</summary>
        public readonly FootPlanner Feet = new();
        readonly LagSpring handX = new(), handY = new(), headLag = new();
        readonly PoseData mix = new(), mix2 = new();

        /// <summary>Facing the picture shows (it lags the motor for the first half of a turnaround).</summary>
        public int VisualFacing { get; private set; }
        /// <summary>World metres the visual is held below the body (the takeoff crouch on the launch ground).</summary>
        public float HoldY { get; private set; }
        /// <summary>True while the pose changes fast (takeoff, impact): the caller blends to it sharply.</summary>
        public bool Snappy { get; private set; }
        /// <summary>True while the feet come from the planter (planted feet must not be smoothed: they would slide).</summary>
        public bool FeetPlanted { get; private set; }
        /// <summary>Core emission factor (breath and effort).</summary>
        public float CoreGlow { get; private set; } = 1f;
        /// <summary>Recent effort (0..1): running, jumping, landing.</summary>
        public float Effort { get; private set; }
        /// <summary>Breath (0 out .. 1 in).</summary>
        public float Breath { get; private set; }
        /// <summary>Dust asked for this frame (0 none; 0..1 strength): a landing or a braking plant.</summary>
        public float Dust { get; private set; }
        /// <summary>Turnaround yaw towards the camera (degrees) this frame: subtract it from the pose's turn after any
        /// smoothing (it is already a fast, eased swing).</summary>
        public float TurnYaw { get; private set; }
        /// <summary>The fidget playing (null none).</summary>
        public string Fidget => clip?.name;

        float time, breathPh, breathPeriod, shiftPh, shiftPeriod;
        float idleT, nextFidget, clipT, fidgetW; AnimClip clip; string lastFidget;
        float jumpT = -1f; bool anticipate;
        float landT = -1f, landRecover, landHeavy;
        float turnT = -1f; int targetFacing;
        float startT = -1f, brakeT = -1f, runPeak, moveW, accelLean;
        float prevVx, prevVy; bool hasPrev, wasGrounded = true;

        /// <summary>A new animator; <paramref name="seed"/> fixes the breath and fidget variation (QA runs repeat).</summary>
        public GolemAnimator(GolemAnimConfig config, int seed = 20261206)
        {
            c = config ?? new GolemAnimConfig();
            rng = new System.Random(seed);
            breathPeriod = c.idle.breathPeriod; shiftPeriod = Mathf.Lerp(c.idle.shiftMin, c.idle.shiftMax, 0.5f);
            nextFidget = c.idle.fidgetDelay + Rand(c.idle.fidgetMin, c.idle.fidgetMax) * 0.5f;
        }

        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// <summary>Forgets motion state (a teleport, a new room): feet planted at rest, no landing or turn under way.</summary>
        public void Reset(int facing)
        {
            Feet.Reset(); VisualFacing = targetFacing = facing == 0 ? 1 : facing;
            jumpT = landT = turnT = startT = brakeT = -1f; hasPrev = false; wasGrounded = true;
        }

        /// <summary>Breath curve over one cycle (0..1 phase): a quicker breath in, a slower breath out.</summary>
        public static float BreathCurve(float ph, float inFraction)
        {
            ph -= Mathf.Floor(ph);
            float f = Mathf.Clamp(inFraction, 0.1f, 0.9f);
            return ph < f ? 0.5f - 0.5f * Mathf.Cos(Mathf.PI * ph / f) : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (ph - f) / (1f - f));
        }

        /// <summary>Samples a clip at <paramref name="t"/> seconds into <paramref name="into"/>.</summary>
        public void Sample(AnimClip k, float t, PoseData into)
        {
            var keys = k.keys;
            int i = 1;
            while (i < keys.Length - 1 && t > keys[i].t) i++;
            var a = keys[i - 1]; var b = keys[i];
            float u = Ease.Apply(b.ease, (t - a.t) / Mathf.Max(1e-4f, b.t - a.t));
            PoseData.Lerp(c.Pose(a.pose), c.Pose(b.pose), u, into);
        }

        /// <summary>Advances the layers one frame and returns the pose.</summary>
        public StoneGiant.GiantPose Step(in GolemAnimInput i)
        {
            float dt = Mathf.Max(1e-4f, i.dt);
            time += dt; Dust = 0f; Snappy = false; HoldY = 0f;
            float s = Mathf.Max(1e-3f, i.scale);
            if (VisualFacing == 0) VisualFacing = targetFacing = i.facing == 0 ? 1 : i.facing;
            var L = c.loco;

            // ---- turnaround: the hitboxes turned on the press frame; the picture swings its chest to the camera.
            int face = i.facing == 0 ? targetFacing : i.facing;
            if (face != targetFacing)
            {
                targetFacing = face;
                turnT = face == VisualFacing && turnT >= 0f && turnT < c.turn.outTime ? c.turn.outTime + c.turn.backTime * (1f - turnT / c.turn.outTime) : 0f;
            }
            float yaw = 0f;
            if (turnT >= 0f)
            {
                turnT += dt;
                if (VisualFacing != targetFacing && (turnT >= c.turn.outTime || !i.free || i.acting))
                {
                    VisualFacing = targetFacing; Feet.Mirror();
                    if (turnT < c.turn.outTime) turnT = c.turn.outTime;
                }
                yaw = turnT < c.turn.outTime ? c.turn.peak * Ease.Apply("inOut", turnT / c.turn.outTime)
                    : c.turn.peak * (1f - Ease.Apply("out", (turnT - c.turn.outTime) / Mathf.Max(0.01f, c.turn.backTime)));
                if (turnT >= c.turn.outTime + c.turn.backTime) turnT = -1f;
            }

            // ---- velocities in facing space, follow-through kicks
            float vf = i.vx * VisualFacing / s;
            float speed01 = Mathf.Clamp01(Mathf.Abs(i.vx) / Mathf.Max(0.1f, i.maxSpeed));
            if (hasPrev)
            {
                float dvx = (i.vx - prevVx) * VisualFacing, dvy = i.vy - prevVy;
                var S = c.secondary;
                handX.Kick(-dvx * S.handX); handY.Kick(-dvy * S.handY); headLag.Kick(dvy * S.head);
                float ax = dvx / dt;
                float want = i.grounded && i.free ? Mathf.Clamp(-ax * 0.35f, -9f, 9f) : 0f;
                accelLean = Mathf.Lerp(accelLean, want, 1f - Mathf.Exp(-dt * 8f));
            }
            prevVx = i.vx; prevVy = i.vy; hasPrev = true;
            {
                var S = c.secondary;
                handX.Step(dt, S.frequency, S.damping, S.handMax); handY.Step(dt, S.frequency, S.damping, S.handMax);
                headLag.Step(dt, S.frequency, S.damping, S.headMax);
            }

            // ---- events
            if (i.jumped) { jumpT = 0f; anticipate = i.anticipate; landT = -1f; Effort = Mathf.Min(1f, Effort + 0.3f); }
            bool groundedNow = i.grounded;
            if (i.landed && i.landSpeed > c.land.minSpeed)
            {
                landHeavy = Mathf.Clamp01(i.landSpeed / Mathf.Max(0.1f, i.heavyLookSpeed)); landHeavy *= landHeavy;
                landRecover = Mathf.Lerp(c.land.recoverSoft, c.land.recoverHeavy, landHeavy);
                landT = 0f; jumpT = -1f;
                Effort = Mathf.Min(1f, Effort + 0.25f + 0.6f * landHeavy);
                if (i.landSpeed >= c.land.dustSpeed) Dust = Mathf.Clamp01(0.35f + 0.65f * landHeavy);
            }
            if (groundedNow && !wasGrounded) Feet.Land(Feet.feet[0].x, Feet.feet[1].x);
            wasGrounded = groundedNow;

            // ---- effort and breath
            Effort = Mathf.Max(Mathf.MoveTowards(Effort, 0f, dt * c.secondary.effortFade), groundedNow ? speed01 * 0.8f : Effort);
            var I = c.idle;
            float rate = Mathf.Lerp(1f, I.effortBreathRate, Effort), depth = Mathf.Lerp(1f, I.effortBreathDepth, Effort);
            breathPh += dt * rate / Mathf.Max(0.5f, breathPeriod);
            if (breathPh >= 1f) { breathPh -= 1f; breathPeriod = I.breathPeriod * (1f + I.breathJitter * Rand(-1f, 1f)); }
            float b = BreathCurve(breathPh, I.breathIn);
            Breath = b;

            var p = StoneGiant.GiantPose.Idle;
            moveW = Mathf.MoveTowards(moveW, groundedNow ? Mathf.SmoothStep(0f, 1f, speed01 / 0.3f) : 0f, dt * 6f);
            float idleW = 1f - moveW;

            bool holding = false; // takeoff crouch: the body is airborne but the picture still stands on the ground
            if (jumpT >= 0f)
            {
                jumpT += dt;
                float tc = anticipate ? i.crouchTime : 0f, tr = anticipate ? i.releaseTime : 0f;
                if (jumpT < tc + tr) holding = true;
                if (jumpT > 2f || (groundedNow && jumpT > tc + tr) ) jumpT = -1f;
            }

            if (groundedNow || holding)
            {
                bool brakingNow = brakeT >= 0f && brakeT < L.brakeTime * 0.5f;
                Feet.Step(dt, i.free && !holding ? vf : 0f, L, brakingNow ? 0.16f : 0f);
                FeetPlanted = true;
                // ---- idle: breath, weight shift, fidgets
                float bw = 0.35f + 0.65f * idleW, bc = (b - 0.5f) * 2f * depth;
                p.frontShoulder.y += I.breathShoulders * b * depth * bw; p.backShoulder.y += I.breathShoulders * b * depth * bw;
                p.frontHand.y += I.breathHands * b * depth * bw; p.backHand.y += I.breathHands * b * depth * bw;
                p.crouch += I.breathCrouch * bc * 0.5f * bw; p.lean += I.breathLean * bc * 0.5f * bw; p.headPitch += I.breathHead * bc * 0.5f * bw;
                shiftPh += dt * 2f * Mathf.PI / Mathf.Max(0.5f, shiftPeriod);
                if (shiftPh > 2f * Mathf.PI) { shiftPh -= 2f * Mathf.PI; shiftPeriod = Rand(I.shiftMin, I.shiftMax); }
                float sh = Mathf.Sin(shiftPh) * idleW;
                p.hipX += I.shiftHip * sh; p.lean -= I.shiftLean * sh; p.crouch -= 0.015f * Mathf.Abs(sh);
                int backFoot = Feet.feet[0].x <= Feet.feet[1].x ? 0 : 1;
                float heel = I.shiftHeel * Mathf.Max(0f, sh), toesUp = -I.shiftHeel * 0.6f * Mathf.Max(0f, -sh);
                if (backFoot == 0) { p.nearToe += heel; p.farToe += toesUp; } else { p.farToe += heel; p.nearToe += toesUp; }
                Fidgets(dt, i.free && !i.acting && !holding && moveW < 0.02f && speed01 < 0.02f, ref p);

                // ---- locomotion: cycle body over the planted feet
                float r = Feet.RunBlend, ph = Feet.Phase, m = moveW;
                p.crouch += Mathf.Lerp(-0.06f, L.crouchRun, r) * m;
                float bob = Mathf.Lerp(L.bobWalk, L.bobRun, r) * m * (0.5f + 0.5f * Mathf.Cos(4f * Mathf.PI * (ph - 0.08f)));
                p.crouch -= bob;
                float extraLean = (Mathf.Lerp(-4f, L.leanRun, r)) * m;
                p.lean += extraLean + accelLean;
                p.headPitch += extraLean * L.headUp + bob * L.headBob;
                float arm = Mathf.Lerp(L.armWalk, L.armRun, r) * m, a = Mathf.Cos(2f * Mathf.PI * (ph - L.armLag));
                p.frontHand += new Vector2(-arm * a, L.armRaise * r * m + 0.3f * arm * Mathf.Max(0f, -a));
                p.backHand += new Vector2(arm * a, L.armRaise * r * m + 0.3f * arm * Mathf.Max(0f, a));
                p.twist += L.twist * m * -a;

                // ---- start and stop accents
                if (i.free && speed01 > 0.05f && runPeak < 0.05f && startT < 0f) startT = 0f;
                runPeak = Mathf.Max(runPeak - dt * 1.5f, speed01);
                if (i.free && speed01 < 0.25f && runPeak > 0.7f && brakeT < 0f) { brakeT = 0f; runPeak = 0f; Dust = Mathf.Max(Dust, 0.2f); }
                if (startT >= 0f)
                {
                    startT += dt;
                    float k = startT < L.startTime ? Mathf.Sin(Mathf.PI * startT / L.startTime) : 0f;
                    p.lean += L.startLean * k; p.crouch += L.startCrouch * k;
                    p.backHand += new Vector2(-0.2f * k, 0f); // the trailing arm drives back on the push
                    if (startT >= L.startTime) startT = -1f;
                }
                if (brakeT >= 0f)
                {
                    brakeT += dt;
                    float u = brakeT / Mathf.Max(0.05f, L.brakeTime);
                    float k = u < 0.2f ? u / 0.2f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.2f) / 0.8f);
                    p.lean += L.brakeLean * k; p.crouch += L.brakeCrouch * k;
                    p.frontHand += new Vector2(L.brakeArms * k, 0.15f * k); p.backHand += new Vector2(L.brakeArms * 0.7f * k, 0.1f * k);
                    p.headPitch -= 6f * k;
                    if (u >= 1f || speed01 > 0.5f) brakeT = -1f;
                }

                // ---- the feet
                p.nearFoot += Feet.Offset2(0); p.farFoot += Feet.Offset2(1);
                p.nearToe += Feet.feet[0].toe; p.farToe += Feet.feet[1].toe;
            }
            else
            {
                FeetPlanted = false;
                startT = brakeT = -1f;
                // ---- airborne: rise, apex and fall keys by vertical speed
                float vyN = i.vy / Mathf.Max(0.1f, i.jumpSpeed);
                if (vyN >= 0f) PoseData.Lerp(c.Pose("airApex"), c.Pose("airRise"), Mathf.SmoothStep(0f, 1f, vyN / Mathf.Max(0.05f, c.air.riseFull)), mix);
                else PoseData.Lerp(c.Pose("airApex"), c.Pose("airFall"), Mathf.SmoothStep(0f, 1f, -vyN / Mathf.Max(0.05f, c.air.fallFull)), mix);
                mix.AddTo(ref p, 1f);
                // the breath goes on, smaller
                p.frontShoulder.y += I.breathShoulders * b * 0.4f; p.backShoulder.y += I.breathShoulders * b * 0.4f;
                // the feet in the air stay where the keys put them; on touchdown the planter takes them from there
                Feet.feet[0].x = Feet.restX[0] + p.nearFoot.x; Feet.feet[1].x = Feet.restX[1] + p.farFoot.x;
                Feet.feet[0].planted = Feet.feet[1].planted = false; Feet.feet[0].y = Feet.feet[1].y = 0f;
                idleT = 0f;
            }

            // ---- takeoff: crouch inside the existing timing, the picture held on the launch ground, then the launch
            if (jumpT >= 0f)
            {
                float tc = anticipate ? i.crouchTime : 0f, tr = anticipate ? i.releaseTime : 0f;
                if (jumpT < tc)
                {
                    float u = jumpT / tc, e = 1f - (1f - u) * (1f - u);
                    HoldY = -i.rise; Snappy = true;
                    c.Pose("jumpCrouch").AddTo(ref p, e);
                }
                else if (jumpT < tc + tr)
                {
                    float u = (jumpT - tc) / tr, sm = Mathf.SmoothStep(0f, 1f, u);
                    HoldY = -i.rise * (1f - u * u); Snappy = true;
                    PoseData.Lerp(c.Pose("jumpCrouch"), c.Pose("jumpLaunch"), sm, mix2);
                    mix2.AddTo(ref p, 1f);
                }
                else if (!groundedNow)
                {
                    // the launch extension fades into the air keys
                    float k = 1f - Mathf.Clamp01((jumpT - tc - tr) / Mathf.Max(0.01f, c.air.launchTime));
                    k *= k;
                    if (k > 0f)
                    {
                        var launch = c.Pose("jumpLaunch");
                        PoseData.Lerp(mix, launch, k, mix2);
                        // replace the air mix by the blend: remove the mix, add the blend
                        mix.AddTo(ref p, -1f); mix2.AddTo(ref p, 1f);
                    }
                }
            }

            // ---- landing: the knees take it, a short recovery with a little overshoot, heavier from high falls
            if (landT >= 0f && groundedNow)
            {
                landT += dt;
                float u = landT / Mathf.Max(0.05f, landRecover);
                if (u >= 1f) landT = -1f;
                else
                {
                    float at = c.land.attack;
                    float k = u < at ? Ease.Apply("out", u / at) : 1f - Mathf.SmoothStep(0f, 1f, (u - at) / (1f - at));
                    float over = Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.55f) / 0.45f)) * c.land.overshoot;
                    PoseData.Lerp(c.Pose("landSoft"), c.Pose("landHeavy"), landHeavy, mix2);
                    mix2.AddTo(ref p, k - over);
                    Snappy |= u < at;
                }
            }
            else if (!groundedNow) landT = -1f;

            // ---- follow-through
            p.frontHand += new Vector2(handX.x, handY.x); p.backHand += new Vector2(handX.x * 0.8f, handY.x * 0.8f);
            p.headPitch += headLag.x;
            TurnYaw = yaw;

            float glowBreath = c.idle.breathCore * (b - 0.5f) * 2f * (0.4f + 0.6f * idleW);
            CoreGlow = Mathf.Max(0.2f, 1f + glowBreath + c.secondary.effortCore * Effort);
            return p;
        }

        void Fidgets(float dt, bool still, ref StoneGiant.GiantPose p)
        {
            var I = c.idle;
            if (still) idleT += dt; else idleT = 0f;
            fidgetW = Mathf.MoveTowards(fidgetW, still ? 1f : 0f, dt * (still ? 4f : 12f));
            if (clip == null && still && idleT > I.fidgetDelay && time >= nextFidget && I.fidgets.Length > 0)
            {
                string pick = I.fidgets[rng.Next(I.fidgets.Length)];
                if (pick == lastFidget && I.fidgets.Length > 1) pick = I.fidgets[(Array.IndexOf(I.fidgets, pick) + 1 + rng.Next(I.fidgets.Length - 1)) % I.fidgets.Length];
                clip = c.Clip(pick); clipT = 0f; lastFidget = pick;
            }
            if (clip == null) return;
            if (!still && fidgetW <= 0f) { clip = null; nextFidget = time + I.fidgetDelay + Rand(0f, I.fidgetMin); return; }
            clipT += still ? dt : 0f;
            if (clipT >= clip.Length) { clip = null; nextFidget = time + Rand(I.fidgetMin, I.fidgetMax); return; }
            Sample(clip, clipT, mix2);
            mix2.AddTo(ref p, fidgetW);
        }
    }
}
