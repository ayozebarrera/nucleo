using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>Tuning values of the giant's movement, loaded from <c>Assets/Nucleo/Data/giant-motor.json</c>.
    /// See design/prototipos/movimiento.md for what each one is for.</summary>
    [Serializable]
    public sealed class GiantMotorConfig
    {
        /// <summary>Top walking speed (m/s).</summary>
        public float maxSpeed = 5.2f;
        /// <summary>Ground acceleration towards the wanted speed (m/s²).</summary>
        public float accel = 18f;
        /// <summary>Ground deceleration when there is no input or the input points the other way (m/s²).</summary>
        public float decel = 26f;
        /// <summary>Fraction of accel/decel available in the air.</summary>
        public float airControl = 0.65f;
        /// <summary>Apex height of a full jump (m).</summary>
        public float jumpHeight = 1.7f;
        /// <summary>Time to reach the apex of a full jump (s).</summary>
        public float timeToApex = 0.42f;
        /// <summary>Gravity multiplier when falling or after the jump is cut.</summary>
        public float fallGravityMult = 1.7f;
        /// <summary>Terminal fall speed (m/s).</summary>
        public float maxFallSpeed = 20f;
        /// <summary>Vertical speed multiplier when jump is released while rising.</summary>
        public float jumpCutMult = 0.45f;
        /// <summary>Grace time after leaving a ledge in which a jump still works (s).</summary>
        public float coyoteTime = 0.1f;
        /// <summary>How early a jump press before landing is remembered (s).</summary>
        public float jumpBuffer = 0.12f;
        /// <summary>Landing speed from which the landing is heavy (m/s).</summary>
        public float heavyLandingSpeed = 12f;
        /// <summary>Control lock after a heavy landing (s).</summary>
        public float heavyLandingLock = 0.16f;
        /// <summary>Punch phases (s).</summary>
        public float punchWindup = 0.16f, punchActive = 0.12f, punchRecover = 0.28f;
        /// <summary>Freeze on a punch hit (s).</summary>
        public float hitstop = 0.07f;
        /// <summary>Time to a full charge (s).</summary>
        public float chargeTime = 0.6f;
        /// <summary>Purification radius at zero and at full charge (m).</summary>
        public float purifyRadiusMin = 2.5f, purifyRadiusMax = 8f;
        /// <summary>Recovery after the purifying slam (s).</summary>
        public float slamRecover = 0.25f;
        /// <summary>Time constant of the purification wave's ease-out (s): smaller = faster spread.</summary>
        public float waveTau = 1.1f;

        /// <summary>Gravity while rising (m/s²): 2h/t².</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);
        /// <summary>Initial jump speed (m/s): g·t.</summary>
        public float JumpSpeed => Gravity * timeToApex;
    }

    /// <summary>One frame of player intent.</summary>
    public struct GiantInput
    {
        /// <summary>Horizontal intent in [-1, 1].</summary>
        public float move;
        /// <summary>Jump button held this frame.</summary>
        public bool jumpHeld;
        /// <summary>Jump pressed this frame (edge).</summary>
        public bool jumpPressed;
        /// <summary>Punch pressed this frame (edge).</summary>
        public bool punchPressed;
        /// <summary>Charge button held this frame.</summary>
        public bool chargeHeld;
    }

    /// <summary>What the giant is doing (drives presentation).</summary>
    public enum GiantAction { Free, PunchWindup, PunchActive, PunchRecover, Charging, Slam, HeavyLanding }

    /// <summary>Events of one step, for presentation and world effects.</summary>
    [Flags]
    public enum GiantEvents { None = 0, Jumped = 1, Landed = 2, HeavyLanded = 4, PunchHitFrame = 8, Purify = 16 }

    /// <summary>
    /// Pure movement logic of the giant (no Unity scene access): velocity, jump with coyote/buffer/cut, punch and
    /// charge state machines. The caller resolves collisions and tells it whether it is grounded.
    /// </summary>
    public sealed class GiantMotor
    {
        readonly GiantMotorConfig c;

        /// <summary>Current velocity (m/s).</summary>
        public Vector2 Velocity;
        /// <summary>True when standing on ground (set by <see cref="Step"/> from the caller's ground test).</summary>
        public bool Grounded { get; private set; }
        /// <summary>Facing: +1 right, -1 left.</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>Current action.</summary>
        public GiantAction Action { get; private set; }
        /// <summary>Time spent in the current action (s).</summary>
        public float ActionTime { get; private set; }
        /// <summary>Charge in [0, 1] while charging; kept at the release value during the slam.</summary>
        public float Charge { get; private set; }
        /// <summary>Radius of the purification released this step (valid with <see cref="GiantEvents.Purify"/>).</summary>
        public float PurifyRadius { get; private set; }
        /// <summary>Remaining hitstop (s); the caller freezes presentation and world while it is positive.</summary>
        public float Hitstop { get; private set; }
        /// <summary>Speed at the last landing (m/s, positive).</summary>
        public float LastLandingSpeed { get; private set; }

        float coyote, buffer;
        bool jumpCut, rising;

        /// <summary>Creates a motor with the given tuning.</summary>
        public GiantMotor(GiantMotorConfig config) { c = config ?? throw new ArgumentNullException(nameof(config)); }

        /// <summary>Tells the motor a punch connected; starts the hitstop.</summary>
        public void RegisterHit() => Hitstop = c.hitstop;

        /// <summary>Velocity was blocked by a wall or ceiling; the caller zeroes the blocked axis through this.</summary>
        public void Block(bool horizontal, bool vertical)
        {
            if (horizontal) Velocity.x = 0f;
            if (vertical && Velocity.y > 0f) Velocity.y = 0f;
        }

        /// <summary>Advances the motor by <paramref name="dt"/> seconds. <paramref name="groundedNow"/> is the caller's
        /// ground test after the previous move.</summary>
        public GiantEvents Step(GiantInput input, bool groundedNow, float dt)
        {
            var ev = GiantEvents.None;
            if (Hitstop > 0f) { Hitstop -= dt; return ev; }

            // Landing.
            if (groundedNow && !Grounded)
            {
                LastLandingSpeed = Mathf.Max(0f, -Velocity.y);
                ev |= GiantEvents.Landed;
                if (LastLandingSpeed >= c.heavyLandingSpeed && Action == GiantAction.Free)
                {
                    ev |= GiantEvents.HeavyLanded;
                    SetAction(GiantAction.HeavyLanding);
                }
            }
            Grounded = groundedNow;
            if (Grounded) { coyote = c.coyoteTime; jumpCut = false; rising = false; if (Velocity.y < 0f) Velocity.y = 0f; }
            else coyote -= dt;

            if (input.jumpPressed) buffer = c.jumpBuffer; else buffer -= dt;

            ActionTime += dt;
            ev |= UpdateAction(input, dt);

            // Horizontal.
            bool locked = Action != GiantAction.Free && Action != GiantAction.PunchRecover;
            float want = locked ? 0f : Mathf.Clamp(input.move, -1f, 1f) * c.maxSpeed;
            float control = Grounded ? 1f : c.airControl;
            bool speedingUp = Mathf.Abs(want) > 0.01f && Mathf.Sign(want) == Mathf.Sign(Velocity.x == 0f ? want : Velocity.x) && Mathf.Abs(want) >= Mathf.Abs(Velocity.x);
            float rate = (speedingUp ? c.accel : c.decel) * control;
            Velocity.x = Mathf.MoveTowards(Velocity.x, want, rate * dt);
            if (!locked && Mathf.Abs(input.move) > 0.2f) Facing = input.move > 0 ? 1 : -1;

            // Jump.
            if (Action == GiantAction.Free && buffer > 0f && coyote > 0f)
            {
                Velocity.y = c.JumpSpeed;
                buffer = 0f; coyote = 0f; rising = true; jumpCut = false; Grounded = false;
                ev |= GiantEvents.Jumped;
            }
            if (rising && !input.jumpHeld && Velocity.y > 0f && !jumpCut)
            {
                Velocity.y *= c.jumpCutMult;
                jumpCut = true;
            }

            // Gravity.
            if (!Grounded)
            {
                bool falling = Velocity.y <= 0f || jumpCut;
                float g = c.Gravity * (falling ? c.fallGravityMult : 1f);
                Velocity.y = Mathf.Max(Velocity.y - g * dt, -c.maxFallSpeed);
                if (Velocity.y <= 0f) rising = false;
            }
            return ev;
        }

        GiantEvents UpdateAction(GiantInput input, float dt)
        {
            var ev = GiantEvents.None;
            switch (Action)
            {
                case GiantAction.Free:
                    if (input.punchPressed) SetAction(GiantAction.PunchWindup);
                    else if (input.chargeHeld && Grounded) { SetAction(GiantAction.Charging); Charge = 0f; }
                    break;
                case GiantAction.PunchWindup:
                    if (ActionTime >= c.punchWindup) { SetAction(GiantAction.PunchActive); ev |= GiantEvents.PunchHitFrame; }
                    break;
                case GiantAction.PunchActive:
                    if (ActionTime >= c.punchActive) SetAction(GiantAction.PunchRecover);
                    break;
                case GiantAction.PunchRecover:
                    if (ActionTime >= c.punchRecover) SetAction(GiantAction.Free);
                    break;
                case GiantAction.Charging:
                    Charge = Mathf.Clamp01(Charge + dt / c.chargeTime);
                    if (!input.chargeHeld)
                    {
                        PurifyRadius = Mathf.Lerp(c.purifyRadiusMin, c.purifyRadiusMax, Charge);
                        SetAction(GiantAction.Slam);
                        ev |= GiantEvents.Purify;
                    }
                    break;
                case GiantAction.Slam:
                    if (ActionTime >= c.slamRecover) { SetAction(GiantAction.Free); Charge = 0f; }
                    break;
                case GiantAction.HeavyLanding:
                    if (ActionTime >= c.heavyLandingLock) SetAction(GiantAction.Free);
                    break;
            }
            return ev;
        }

        void SetAction(GiantAction a) { Action = a; ActionTime = 0f; }
    }
}
