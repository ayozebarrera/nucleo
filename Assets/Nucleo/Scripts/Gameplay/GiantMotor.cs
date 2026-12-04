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
        public float maxSpeed = 6.5f;
        /// <summary>Ground acceleration towards the wanted speed (m/s²).</summary>
        public float accel = 45f;
        /// <summary>Ground deceleration when there is no input or the input points the other way (m/s²).</summary>
        public float decel = 60f;
        /// <summary>Fraction of accel/decel available in the air.</summary>
        public float airControl = 0.9f;
        /// <summary>Apex height of a full jump (m).</summary>
        public float jumpHeight = 2.3f;
        /// <summary>Time to reach the apex of a full jump (s).</summary>
        public float timeToApex = 0.46f;
        /// <summary>Gravity multiplier when falling or after the jump is cut.</summary>
        public float fallGravityMult = 1.7f;
        /// <summary>Terminal fall speed (m/s).</summary>
        public float maxFallSpeed = 20f;
        /// <summary>Vertical speed multiplier when jump is released while rising.</summary>
        public float jumpCutMult = 0.45f;
        /// <summary>Height of a bounce off a living mushroom (m); the jump button cannot cut it short.</summary>
        public float bounceHeight = 5.75f;
        /// <summary>Seconds before the same mushroom can launch again.</summary>
        public float bounceCooldown = 0.25f;
        /// <summary>Grace time after leaving a ledge in which a jump still works (s).</summary>
        public float coyoteTime = 0.1f;
        /// <summary>How early a jump press before landing is remembered (s).</summary>
        public float jumpBuffer = 0.12f;
        /// <summary>Landing speed from which the landing is heavy (m/s).</summary>
        public float heavyLandingSpeed = 17f;
        /// <summary>Control lock after a heavy landing (s); a jump or a punch cancels it (design/concepto.md,
        /// "Decisión de combate": the golem looks heavy but must feel light).</summary>
        public float heavyLandingLock = 0.06f;
        /// <summary>Punch phases (s). The giant can move during all of them; the recovery is cancelled by a jump or by
        /// the next punch, so punches chain.</summary>
        public float punchWindup = 0.05f, punchActive = 0.06f, punchRecover = 0.12f;
        /// <summary>How early a punch press during a punch is remembered for the next one (s).</summary>
        public float punchBuffer = 0.15f;
        /// <summary>Freeze on a punch hit (s).</summary>
        public float hitstop = 0.04f;
        /// <summary>Invulnerability after taking a hit (s); the giant blinks meanwhile.</summary>
        public float hurtInvulnerable = 1.2f;
        /// <summary>Knockback away from the source on a hit (m/s): horizontal and upward.</summary>
        public float hurtKnockbackX = 4.5f, hurtKnockbackY = 5f;
        /// <summary>After a hit, horizontal input is ignored this long (s) so the knockback reads.</summary>
        public float hurtStun = 0.12f;
        /// <summary>Time to a full charge (s).</summary>
        public float chargeTime = 0.6f;
        /// <summary>Purification radius at zero and at full charge (m).</summary>
        public float purifyRadiusMin = 2.5f, purifyRadiusMax = 8f;
        /// <summary>Recovery after the purifying slam (s).</summary>
        public float slamRecover = 0.25f;
        /// <summary>Time constant of the purification wave's ease-out (s): smaller = faster spread.</summary>
        public float waveTau = 1.1f;
        /// <summary>Climbing speed on vines (m/s); sideways is 60 % of it.</summary>
        public float climbSpeed = 3.4f;
        /// <summary>Upward hop when climbing off the top of a vine (m/s).</summary>
        public float climbTopHop = 6.5f;
        /// <summary>Ram (embestida) speed (m/s), duration (s) and cooldown (s).</summary>
        public float ramSpeed = 13f, ramTime = 0.3f, ramCooldown = 0.45f;
        /// <summary>Pisotón (design/sistemas/pisoton.md § 4/§ 7): hang in the air (s), plumb drop speed (m/s), bounce
        /// speed without jump held (m/s), stomp-landing recovery (s, also scaled by heavyLandingLock vetas: Peso de
        /// piedra 0.10 → 0.15), foot box (m), contact grace after a bounce (s) and the minimum drop for the Peso de piedra
        /// wave (m).</summary>
        public float stompWindup = 0.06f, stompSpeed = 24f, stompBounceSpeed = 9f, stompLandRecover = 0.10f,
            stompFootWidth = 1.1f, stompFootDepth = 0.4f, stompGrace = 0.15f, stompShockMinDrop = 1.5f;
        /// <summary>Multiplier of both stomp bounces (with and without jump held); vetas scale it (Talón de roca 0.85).
        /// Not in giant-motor.json: it is 1 unless a veta changes it.</summary>
        public float stompBounceMult = 1f;
        /// <summary>TREPAR (wall jump, Hollow Knight's mantis claw model; design/mapa/grafo-mundo-c.json "TREPAR"):
        /// fall speed cap while sliding down a wall pressed into (m/s, positive).</summary>
        public float wallSlideSpeed = 2.6f;
        /// <summary>TREPAR: horizontal speed away from the wall on a wall jump (m/s).</summary>
        public float wallJumpSpeedX = 7f;
        /// <summary>TREPAR: apex height of a wall jump (m); the jump button cuts it like a normal jump.</summary>
        public float wallJumpHeight = 2.3f;
        /// <summary>TREPAR: horizontal input is ignored this long after a wall jump (s), so the push away reads; after
        /// it, pressing back into the wall re-grips higher up (climbing a single wall).</summary>
        public float wallJumpLock = 0.14f;
        /// <summary>TREPAR: grace after leaving a wall in which a wall jump still works (s).</summary>
        public float wallCoyote = 0.08f;

        /// <summary>Gravity while rising (m/s²): 2h/t².</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);
        /// <summary>Initial jump speed (m/s): g·t.</summary>
        public float JumpSpeed => Gravity * timeToApex;
        /// <summary>Initial vertical speed of a wall jump (m/s): √(2·g·h).</summary>
        public float WallJumpSpeed => Mathf.Sqrt(2f * Gravity * Mathf.Max(0f, wallJumpHeight));

        /// <summary>Presentation timings of the procedural animation (the motor never reads them).</summary>
        public GiantAnimConfig anim = new();
    }

    /// <summary>
    /// Timings and amounts of the giant's procedural animation (the <c>anim</c> block of giant-motor.json). Purely
    /// visual: the motor never reads them, so tuning them cannot change how the giant plays.
    /// </summary>
    [Serializable]
    public sealed class GiantAnimConfig
    {
        /// <summary>Visual crouch before a jump (s). The physical takeoff stays on the press frame; the model is held on
        /// the ground and squashed for this long, so the press is answered on the same frame with no added latency.</summary>
        public float jumpCrouchTime = 0.05f;
        /// <summary>Time for the held-back model to catch up with the body after the crouch, stretched (s).</summary>
        public float jumpReleaseTime = 0.07f;
        /// <summary>Squash at the bottom of the crouch (fraction of height) and body drop (model units).</summary>
        public float jumpCrouchSquash = 0.16f, jumpCrouchDrop = 0.12f;
        /// <summary>Stretch at takeoff (fraction of height); it fades over <see cref="jumpStretchTime"/> (s).</summary>
        public float jumpStretch = 0.12f, jumpStretchTime = 0.16f;
        /// <summary>Landing squash for a soft and for a heavy landing (fraction of height).</summary>
        public float landSquashSoft = 0.07f, landSquashHeavy = 0.2f;
        /// <summary>Landing recovery (s) for a soft and for a heavy landing.</summary>
        public float landRecoverSoft = 0.2f, landRecoverHeavy = 0.38f;
        /// <summary>Breathing rate while hanging still (rad/s) and its depth (model units).</summary>
        public float hangBreathRate = 1.6f, hangBreath = 0.025f;
        /// <summary>On a vine: body yaw towards the vine plane (deg, 90 = back to the camera), the hands' distance
        /// either side of the vine's centre (m, world) and the farthest in depth the fists reach for the strands
        /// (model units ahead of the body's root).</summary>
        public float climbTurn = 75f, climbHandSpread = 0.1f, climbHandDepth = 0.95f;
        /// <summary>How far the turned, hunched body reaches in depth ahead of its root (model units): the body steps in
        /// towards the vine only while its chest stays in front of the strands.</summary>
        public float climbChestDepth = 1.3f;
        /// <summary>Hand-over-hand on a vine (model units, feet at -1.5): a hand takes a new grip at
        /// <see cref="climbGripTop"/> (arm bent, never locked straight) and holds while the body rises past it, letting
        /// go at <see cref="climbGripLow"/> (about the head) to reach above the other. Climbing down mirrors it.</summary>
        public float climbGripTop = 2.0f, climbGripLow = 1.05f;
        /// <summary>Hanging still, a hand held below this height (model units) re-grips above the head.</summary>
        public float climbHangLow = 1.7f;
        /// <summary>Time a free hand takes to reach for its next grip (s): the longer value at a slow climb, the shorter
        /// at full speed (the reach must land before the other hand runs out of arm).</summary>
        public float climbReachSlow = 0.3f, climbReachFast = 0.17f;
        /// <summary>How much a shoulder rises (model units) with its hand fully overhead, and how far the free hand
        /// swings off the vine towards the camera while it reaches (model units).</summary>
        public float climbShrug = 0.13f, climbReachOff = 0.28f;
        /// <summary>Body drop (model units) when a hand takes its weight on a new grip; it settles in about 0.2 s.</summary>
        public float climbGripSag = 0.06f;
        /// <summary>TREPAR: how far the visible body stands off the wall it slides down (m), so its hunched back and the
        /// hand that claws the rock stay at the wall's face instead of sinking into it.</summary>
        public float wallSlideOffset = 0.25f;
        /// <summary>Walk: torso bob depth (model units) and how far the arms trail the legs (rad).</summary>
        public float walkBob = 0.07f, armLag = 0.55f;
        /// <summary>Landing speed (m/s) at which the landing squash looks fully heavy. Visual only: the control lock uses
        /// <see cref="GiantMotorConfig.heavyLandingSpeed"/>, so normal jumps look heavy without locking control.</summary>
        public float heavyLookSpeed = 12f;
        /// <summary>Blink rate while invulnerable after a hit (blinks per second).</summary>
        public float hurtBlinkRate = 12f;
        /// <summary>Pisotón (pisoton.md § 3.9), while hanging and falling: how far into the curled-stone pose (0–1), the
        /// knee tuck of the legs that lead the fall (deg, small = feet first) and the stretch along the fall (fraction
        /// of height).</summary>
        public float stompCurl = 0.55f, stompLegTuck = 4f, stompStretch = 0.08f;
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
        /// <summary>Vertical intent in [-1, 1] (climbing).</summary>
        public float vertical;
        /// <summary>Ram pressed this frame (edge).</summary>
        public bool ramPressed;
        /// <summary>Interact pressed this frame (edge): talk, rest, read. The motor ignores it.</summary>
        public bool interactPressed;
        /// <summary>Interact held (Recogerse: design/sistemas/recogerse.md § 3.6).</summary>
        public bool interactHeld;
        /// <summary>Throw pressed this frame (edge): LANZAR, the thrown stone. The motor ignores it.</summary>
        public bool throwPressed;
    }

    /// <summary>Abilities the giant has unlocked (keys of design/progresion-y-mapa.md that change how it moves).</summary>
    [Flags]
    public enum GiantAbilities { None = 0, Purify = 1, Climb = 2, Ram = 4, All = Purify | Climb | Ram, Stomp = 8, WallJump = 16 }

    /// <summary>What the giant is doing (drives presentation).</summary>
    public enum GiantAction { Free, PunchWindup, PunchActive, PunchRecover, Charging, Slam, HeavyLanding, Climbing, Ram, StompWindup, StompFall, StompLand }

    /// <summary>Events of one step, for presentation and world effects.</summary>
    [Flags]
    public enum GiantEvents { None = 0, Jumped = 1, Landed = 2, HeavyLanded = 4, PunchHitFrame = 8, Purify = 16, RamStarted = 32, StompStarted = 64, StompFell = 128, StompLanded = 256, WallJumped = 512 }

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
        /// <summary>Turns the giant to face right (<paramref name="dir"/> &gt;= 0) or left, e.g. when it is placed in a scene.</summary>
        public void Face(int dir) => Facing = dir >= 0 ? 1 : -1;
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

        /// <summary>Unlocked abilities (default: all, for the movement prototype).</summary>
        public GiantAbilities Abilities = GiantAbilities.All;
        /// <summary>Multiplier on the run speed (1 = normal): set each frame by whatever slows the hero (El Ahogado's
        /// puddles of drowned water, docs/enemigos.md "El Ahogado").</summary>
        public float SpeedScale = 1f;
        /// <summary>Set by the caller before each step: the body overlaps a climbable vine.</summary>
        public bool TouchingVine;
        /// <summary>Set by the caller: the giant is in deep water (no stomp there, pisoton.md § 3.2).</summary>
        public bool InDeepWater;
        /// <summary>Set by the caller before each step: a solid wall touches the body on the right (+1), the left (-1)
        /// or neither (0). Only used with <see cref="GiantAbilities.WallJump"/> (TREPAR).</summary>
        public int WallDir;
        /// <summary>True while sliding down a wall (TREPAR): airborne, pressing into it, falling at most
        /// <see cref="GiantMotorConfig.wallSlideSpeed"/>. The giant faces away from the wall.</summary>
        public bool WallSliding { get; private set; }
        float wallLockT, wallCoyoteT; int wallCoyoteDir;
        /// <summary>True during the stomp's hang and plumb drop.</summary>
        public bool Stomping => Action == GiantAction.StompWindup || Action == GiantAction.StompFall;
        /// <summary>Distance dropped in the current plumb fall (m), and that of the last stomp landing.</summary>
        public float StompDrop { get; private set; }
        /// <summary>Drop of the last stomp that ended on the ground (m).</summary>
        public float LastStompDrop { get; private set; }
        /// <summary>Remaining contact grace after a stomp bounce (s): what was just stomped does not hurt.</summary>
        public float StompGrace { get; private set; }
        bool launched;

        float coyote, buffer, punchBuf, ramCooldown, hurtT;
        bool jumpCut, rising;

        /// <summary>Creates a motor with the given tuning.</summary>
        public GiantMotor(GiantMotorConfig config) { c = config ?? throw new ArgumentNullException(nameof(config)); }

        /// <summary>Tells the motor a punch connected; starts the hitstop.</summary>
        public void RegisterHit() => Hitstop = Math.Max(Hitstop, c.hitstop);

        /// <summary>A longer hitstop (a defeat lands): keeps whichever freeze is longer.</summary>
        public void RegisterHit(float seconds) => Hitstop = Math.Max(Hitstop, Math.Max(c.hitstop, seconds));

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

            StompGrace -= dt;
            // A bounce off a solid (corrupt root) leaves while the ground test still sees it: not a landing.
            if (launched) { if (Velocity.y > 0f) groundedNow = false; else launched = false; }
            // Landing.
            if (groundedNow && !Grounded && Action == GiantAction.StompFall)
            {
                LastLandingSpeed = c.stompSpeed; LastStompDrop = StompDrop;
                ev |= GiantEvents.Landed | GiantEvents.StompLanded;
                SetAction(GiantAction.StompLand);
            }
            else if (groundedNow && !Grounded)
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
            if (input.punchPressed) punchBuf = c.punchBuffer; else punchBuf -= dt;
            hurtT -= dt;

            ActionTime += dt;
            ramCooldown -= dt;
            wallLockT -= dt;
            ev |= UpdateAction(input, dt);

            if (Action == GiantAction.StompWindup) { Velocity = Vector2.zero; return ev; }
            if (Action == GiantAction.StompFall)
            {
                Velocity = new Vector2(0f, -c.stompSpeed);
                StompDrop += c.stompSpeed * dt;
                return ev;
            }
            if (Action == GiantAction.Climbing) return ev | StepClimb(input);
            if (Action == GiantAction.Ram)
            {
                Velocity = new Vector2(Facing * c.ramSpeed, 0f);
                return ev;
            }

            // Horizontal.
            // The giant keeps moving while it punches (light, responsive combat); it only turns when free or recovering.
            bool punching = Action == GiantAction.PunchWindup || Action == GiantAction.PunchActive;
            bool locked = Action != GiantAction.Free && Action != GiantAction.PunchRecover && !punching;
            ev |= StepWall(input, locked, dt);
            float want = locked ? 0f : Mathf.Clamp(input.move, -1f, 1f) * c.maxSpeed * Mathf.Clamp01(SpeedScale);
            float control = Grounded ? 1f : c.airControl;
            bool speedingUp = Mathf.Abs(want) > 0.01f && Mathf.Sign(want) == Mathf.Sign(Velocity.x == 0f ? want : Velocity.x) && Mathf.Abs(want) >= Mathf.Abs(Velocity.x);
            float rate = (speedingUp ? c.accel : c.decel) * control;
            bool pushedOff = wallLockT > 0f; // just wall-jumped: the push away carries, input waits
            if (hurtT <= 0f && !pushedOff) Velocity.x = Mathf.MoveTowards(Velocity.x, want, rate * dt); // knocked back: the throw carries
            if (!locked && !punching && hurtT <= 0f && !pushedOff && Mathf.Abs(input.move) > 0.2f) Facing = input.move > 0 ? 1 : -1;
            if (WallSliding) Facing = -WallDir; // back to the wall, like a clinging climber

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
                Velocity.y = Mathf.Max(Velocity.y - g * dt, -(WallSliding ? Mathf.Min(c.wallSlideSpeed, c.maxFallSpeed) : c.maxFallSpeed));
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
                    if (input.ramPressed && Has(GiantAbilities.Ram) && ramCooldown <= 0f)
                    {
                        if (Mathf.Abs(input.move) > 0.2f) Facing = input.move > 0 ? 1 : -1;
                        SetAction(GiantAction.Ram); ev |= GiantEvents.RamStarted;
                    }
                    // down + punch in the air is the stomp even beside a vine (pisoton.md 3.2: only an actual climb blocks it)
                    else if ((input.punchPressed || punchBuf > 0f) && CanStomp(input)) ev |= StartStomp();
                    else if (TouchingVine && Has(GiantAbilities.Climb) && (input.vertical > 0.5f || (!Grounded && input.vertical < -0.5f)))
                        SetAction(GiantAction.Climbing);
                    else if (input.punchPressed || punchBuf > 0f) StartPunch(input);
                    else if (input.chargeHeld && Grounded && Has(GiantAbilities.Purify)) { SetAction(GiantAction.Charging); Charge = 0f; }
                    break;
                case GiantAction.Ram:
                    if (ActionTime >= c.ramTime)
                    {
                        SetAction(GiantAction.Free);
                        Velocity = new Vector2(Facing * c.maxSpeed, 0f);
                        ramCooldown = c.ramCooldown;
                    }
                    break;
                case GiantAction.Climbing:
                    break;
                case GiantAction.PunchWindup:
                    if (ActionTime >= c.punchWindup) { SetAction(GiantAction.PunchActive); ev |= GiantEvents.PunchHitFrame; }
                    break;
                case GiantAction.PunchActive:
                    if (ActionTime >= c.punchActive) SetAction(GiantAction.PunchRecover);
                    break;
                case GiantAction.PunchRecover:
                    // Cancellable: the next punch chains at once, a jump leaves it (the jump itself runs below).
                    if (punchBuf > 0f && CanStomp(input)) ev |= StartStomp();
                    else if (punchBuf > 0f) StartPunch(input);
                    else if (buffer > 0f || ActionTime >= c.punchRecover) SetAction(GiantAction.Free);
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
                case GiantAction.StompWindup:
                    if (ActionTime >= c.stompWindup - 1e-5f) { SetAction(GiantAction.StompFall); ev |= GiantEvents.StompFell; }
                    break;
                case GiantAction.StompFall:
                    break; // ends on contact: the ground (above), StompBounce, or StompEnd
                case GiantAction.StompLand:
                    // Cancellable like the heavy landing: a punch chains, a jump leaves it.
                    if (punchBuf > 0f) StartPunch(input);
                    else if (buffer > 0f || ActionTime >= c.stompLandRecover - 1e-5f) SetAction(GiantAction.Free);
                    break;
                case GiantAction.HeavyLanding:
                    if (punchBuf > 0f) StartPunch(input);
                    else if (buffer > 0f || ActionTime >= c.heavyLandingLock) SetAction(GiantAction.Free);
                    break;
            }
            return ev;
        }

        // TREPAR (wall jump): slide while airborne and pressing into a wall; jump off it up and away. Runs before the
        // horizontal step, so a wall jump's push is not eaten by this frame's input. Not on the ground (a normal jump
        // there), not while ramming, climbing, stomping, charging or swimming (those return before this is reached).
        GiantEvents StepWall(GiantInput input, bool locked, float dt)
        {
            bool can = Has(GiantAbilities.WallJump) && !Grounded && !InDeepWater && !locked && hurtT <= 0f;
            bool pressing = can && WallDir != 0 && input.move * WallDir > 0.2f && wallLockT <= 0f;
            WallSliding = pressing && Velocity.y <= 0f;
            if (pressing) { wallCoyoteT = c.wallCoyote; wallCoyoteDir = WallDir; }
            else wallCoyoteT -= dt;
            if (can && Action == GiantAction.Free && buffer > 0f && coyote <= 0f && wallCoyoteT > 0f)
            {
                Velocity = new Vector2(-wallCoyoteDir * c.wallJumpSpeedX, c.WallJumpSpeed);
                Facing = -wallCoyoteDir;
                wallLockT = c.wallJumpLock; wallCoyoteT = 0f; WallSliding = false;
                buffer = 0f; rising = true; jumpCut = false;
                return GiantEvents.Jumped | GiantEvents.WallJumped;
            }
            return GiantEvents.None;
        }

        void StartPunch(GiantInput input)
        {
            punchBuf = 0f;
            if (Mathf.Abs(input.move) > 0.2f) Facing = input.move > 0 ? 1 : -1; // a quick turnaround punch
            SetAction(GiantAction.PunchWindup);
        }

        bool Has(GiantAbilities a) => (Abilities & a) == a;

        // Pisotón (pisoton.md § 3.2): down + punch in the air with the key; never on a vine, ramming, charging, stunned or
        // in deep water (those states never reach the Free/PunchRecover branches that call this, except the stun).
        bool CanStomp(GiantInput input) => !Grounded && input.vertical <= -0.5f && Has(GiantAbilities.Stomp) && hurtT <= 0f && !InDeepWater;

        GiantEvents StartStomp()
        {
            punchBuf = 0f; StompDrop = 0f; launched = false;
            Velocity = Vector2.zero; rising = false;
            SetAction(GiantAction.StompWindup);
            return GiantEvents.StompStarted;
        }

        /// <summary>The stomp's foot hit an enemy or corrupt root: up at stompBounceSpeed, or at the jump speed with the
        /// jump held (§ 3.6), both scaled by the vetas' stompBounceMult. Normal air control afterwards; stomping again works.</summary>
        public void StompBounce(bool jumpHeld)
        {
            SetAction(GiantAction.Free);
            Velocity = new Vector2(0f, (jumpHeld ? c.JumpSpeed : c.stompBounceSpeed) * c.stompBounceMult);
            Grounded = false; rising = false; jumpCut = false; coyote = 0f; buffer = 0f; punchBuf = 0f;
            StompGrace = c.stompGrace; launched = true;
        }

        /// <summary>The stomp ends without a landing (a mushroom launch, deep water): back to free.</summary>
        public void StompEnd() { if (Stomping) SetAction(GiantAction.Free); }

        // On a vine: no gravity, move with both axes; jump pushes off; leaving the vine (top) hops up over the edge.
        GiantEvents StepClimb(GiantInput input)
        {
            var ev = GiantEvents.None;
            if (input.jumpPressed)
            {
                SetAction(GiantAction.Free);
                Velocity = new Vector2(Mathf.Clamp(input.move, -1f, 1f) * c.maxSpeed, c.JumpSpeed * 0.85f);
                rising = true; jumpCut = false; buffer = 0f;
                return GiantEvents.Jumped;
            }
            if (!TouchingVine)
            {
                SetAction(GiantAction.Free);
                // the hop over the top is not a jump: the jump button is not held while climbing, and a "rising" hop was
                // cut to jumpCutMult on the next step (6.5 -> 2.9 m/s, 0.2 m), too little to leave by a ceiling door
                // above the vine (B12 -> G7, atascos-dia)
                if (input.vertical > 0.5f) { Velocity = new Vector2(Facing * c.maxSpeed * 0.5f, c.climbTopHop); rising = false; jumpCut = false; }
                return ev;
            }
            if (Grounded && input.vertical < -0.5f) { SetAction(GiantAction.Free); return ev; }
            Velocity = new Vector2(Mathf.Clamp(input.move, -1f, 1f) * c.climbSpeed * 0.6f, Mathf.Clamp(input.vertical, -1f, 1f) * c.climbSpeed);
            if (Mathf.Abs(input.move) > 0.2f) Facing = input.move > 0 ? 1 : -1;
            return ev;
        }

        /// <summary>A living mushroom launches the giant: rises to <see cref="GiantMotorConfig.bounceHeight"/>, no jump cut.</summary>
        public void Bounce()
        {
            Velocity.y = Mathf.Sqrt(2f * c.Gravity * c.bounceHeight);
            Grounded = false; rising = false; jumpCut = false; coyote = 0f; buffer = 0f;
        }

        /// <summary>A small hop off an enemy it landed on (the beetle): up at <paramref name="speed"/> m/s, no jump cut.</summary>
        public void Hop(float speed)
        {
            Velocity.y = Mathf.Max(Velocity.y, speed);
            Grounded = false; rising = false; jumpCut = false; coyote = 0f;
        }

        /// <summary>Cooldown of a mushroom launch (s), from the config.</summary>
        public float BounceCooldown => c.bounceCooldown;

        /// <summary>Damage knockback: interrupts any action and throws the giant (m/s).</summary>
        public void Knockback(Vector2 velocity)
        {
            SetAction(GiantAction.Free);
            Velocity = velocity; Grounded = false; rising = false; jumpCut = true; Charge = 0f;
            hurtT = c.hurtStun; punchBuf = 0f;
        }

        void SetAction(GiantAction a) { Action = a; ActionTime = 0f; }
    }
}
