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
        /// <summary>Charge level "ready" (roadmap 0l, PurifyCharge): the fraction of a charge that undoes the big node.</summary>
        public float chargeReady = 0.4f;
        /// <summary>Roadmap 0s (developer, 2026-12-07): with CARGA, holding the charge this long (s) reaches the deep level
        /// (the deep roots); the golem only trembles from then on, so the two levels are well apart in time.</summary>
        public float chargeDeepTime = 2f;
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
        /// <summary>Down + jump on a vine lets go: the giant drops straight down and cannot grab a vine again for this
        /// long (s), so the held down does not catch the same vine at once.</summary>
        public float vineDropRegrab = 0.35f;
        /// <summary>Embestida, the dash (Hollow Knight's model; roadmap 0o, design/prototipos/movimiento.md): top speed
        /// (m/s) from the press frame, total duration (s, the tail included) and cooldown after it ends (s).</summary>
        public float ramSpeed = 26f, ramTime = 0.26f, ramCooldown = 0.2f;
        /// <summary>Embestida: the last <see cref="ramTail"/> s ease the speed down from ramSpeed to
        /// <see cref="ramEndSpeed"/> (m/s), the speed it leaves the dash with.</summary>
        public float ramTail = 0.06f, ramEndSpeed = 8f;
        /// <summary>Embestida: invulnerable for the whole dash plus this grace after it (s).</summary>
        public float ramGrace = 0.08f;
        /// <summary>Embestida: if the dash would end inside an enemy's or a boss's body it carries on at full speed for at
        /// most this long (s) to come out on the far side.</summary>
        public float ramThroughMax = 0.2f;
        /// <summary>Pisotón (design/sistemas/pisoton.md § 4/§ 7): hang in the air (s), plumb drop speed (m/s), bounce
        /// speed without jump held (m/s), stomp-landing recovery (s, also scaled by heavyLandingLock vetas: Peso de
        /// piedra 0.10 → 0.15), foot box (m), contact grace after a bounce (s) and the minimum drop for the Peso de piedra
        /// wave (m).</summary>
        public float stompWindup = 0.06f, stompSpeed = 24f, stompBounceSpeed = 9f, stompLandRecover = 0.10f,
            stompFootWidth = 1.1f, stompFootDepth = 0.4f, stompGrace = 0.15f, stompShockMinDrop = 1.5f;
        /// <summary>Ledges (roadmap 0h): a grounded giant whose centre is within <see cref="edgeSlipInset"/> m of a drop
        /// (the drawn lip is rounded about that far in) slides off it at <see cref="edgeSlipSpeed"/> m/s instead of hanging
        /// in the air on the corner of his body box (<see cref="EdgeSlip"/>).</summary>
        public float edgeSlipInset = 0.3f, edgeSlipSpeed = 5f;
        /// <summary>The pad stick's dead zone for walking (0..1, <see cref="StickInput.Shape"/>): below it the stick is no
        /// input (drift never walks the golem off a ledge), past it the tilt is rescaled to 0..1. Keys are unaffected.</summary>
        public float stickDeadzone = 0.2f;
        /// <summary>Multiplier of both stomp bounces (with and without jump held); vetas scale it (Talón de roca 0.85).
        /// Not in giant-motor.json: it is 1 unless a veta changes it.</summary>
        public float stompBounceMult = 1f;
        /// <summary>TREPAR (wall jump, Hollow Knight's mantis claw model; design/mapa/grafo-mundo-c.json "TREPAR"):
        /// fall speed cap while sliding down a wall pressed into (m/s, positive).</summary>
        public float wallSlideSpeed = 2.6f;
        /// <summary>TREPAR: horizontal speed away from the wall on a wall jump (m/s).</summary>
        public float wallJumpSpeedX = 8.5f;
        /// <summary>TREPAR: apex height of a wall jump (m); the jump button cuts it like a normal jump.</summary>
        public float wallJumpHeight = 2.8f;
        /// <summary>TREPAR (roadmap 0y, "el salto por la pared es un poco lento"): time to the wall jump's apex (s). Shorter
        /// than a floor jump's <see cref="timeToApex"/>, so the push off a wall is a snap, not a float: the rise uses its
        /// own gravity, 2h/t². 0 = the floor jump's gravity.</summary>
        public float wallJumpTimeToApex = 0.36f;
        /// <summary>TREPAR: horizontal input is ignored this long after a wall jump (s), so the push away reads; after
        /// it, pressing back into the wall re-grips higher up (climbing a single wall).</summary>
        public float wallJumpLock = 0.1f;
        /// <summary>TREPAR: grace after leaving a wall in which a wall jump still works (s).</summary>
        public float wallCoyote = 0.08f;
        /// <summary>TREPAR (roadmap 0ah, R9's pillars): how hard the stick must push into the wall to grip it (0..1), so
        /// brushing a pillar on the way past never clings.</summary>
        public float wallClingPush = 0.5f;
        /// <summary>TREPAR (roadmap 0ah): a grip only starts after falling this long (s). Never while rising off the
        /// ground, a step, a drum or a shaft, nor at the apex of a hop; the exception is a wall-jump chain (after a wall
        /// jump the golem re-grips at once, rising or not, so K6/R7/R8 climbs stay snappy).</summary>
        public float wallClingFall = 0.1f;

        /// <summary>Gravity while rising (m/s²): 2h/t².</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);
        /// <summary>Initial jump speed (m/s): g·t.</summary>
        public float JumpSpeed => Gravity * timeToApex;
        /// <summary>Gravity while a wall jump rises (m/s²): 2h/t² with <see cref="wallJumpTimeToApex"/>, else
        /// <see cref="Gravity"/>.</summary>
        public float WallJumpGravity => wallJumpTimeToApex > 0f ? 2f * Mathf.Max(0f, wallJumpHeight) / (wallJumpTimeToApex * wallJumpTimeToApex) : Gravity;
        /// <summary>Initial vertical speed of a wall jump (m/s): √(2·g·h) with the wall jump's gravity.</summary>
        public float WallJumpSpeed => Mathf.Sqrt(2f * WallJumpGravity * Mathf.Max(0f, wallJumpHeight));
        /// <summary>Embestida speed (m/s) at <paramref name="t"/> s into the dash: ramSpeed, then a linear ease to
        /// ramEndSpeed over the last ramTail s.</summary>
        public float RamSpeedAt(float t)
        {
            float tail = Mathf.Clamp(ramTail, 0f, ramTime), from = ramTime - tail;
            if (t <= from || tail <= 0f) return ramSpeed;
            return Mathf.Lerp(ramSpeed, Mathf.Min(ramEndSpeed, ramSpeed), Mathf.Clamp01((t - from) / tail));
        }
        /// <summary>Distance of a dash on open ground (m): ramSpeed·(ramTime − tail) + the tail's mean speed·tail.</summary>
        public float RamDistance
        {
            get { float tail = Mathf.Clamp(ramTail, 0f, ramTime); return ramSpeed * (ramTime - tail) + 0.5f * (ramSpeed + Mathf.Min(ramEndSpeed, ramSpeed)) * tail; }
        }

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
        /// the ground and crouches on bent knees for this long, so the press is answered on the same frame with no added
        /// latency. The poses are in Resources/golem-anim.json (jumpCrouch, jumpLaunch).</summary>
        public float jumpCrouchTime = 0.05f;
        /// <summary>Time for the held-back model to catch up with the body after the crouch, extending (s).</summary>
        public float jumpReleaseTime = 0.07f;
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
        /// <summary>Landing speed (m/s) at which the landing looks fully heavy (the knees take it all). Visual only: the control lock uses
        /// <see cref="GiantMotorConfig.heavyLandingSpeed"/>, so normal jumps look heavy without locking control.</summary>
        public float heavyLookSpeed = 12f;
        /// <summary>Blink rate while invulnerable after a hit (blinks per second).</summary>
        public float hurtBlinkRate = 12f;
        /// <summary>The embestida's look (after-images, streaks, dust, camera nudge).</summary>
        public DashLookConfig dash = new();
    }

    /// <summary>
    /// The look of the embestida dash (roadmap 0o; the <c>anim.dash</c> block of giant-motor.json; World/DashTrail.cs).
    /// Purely visual. After-images are copies of the golem's own body in its pose, left along the path and stepping
    /// through flat colour ramps (amber, then stone) while the toon shader's ordered dither eats them: pixel art, never
    /// a soft fade or a round halo.
    /// </summary>
    [Serializable]
    public sealed class DashLookConfig
    {
        /// <summary>World distance between two after-images (m) and how many can be alive at once.</summary>
        public float ghostSpacing = 1.6f; public int ghostMax = 6;
        /// <summary>Seconds each after-image holds each step of <see cref="ghostRamps"/>/<see cref="ghostCoverage"/>.</summary>
        public float ghostStep = 0.06f;
        /// <summary>Per step: the toon ramp "shadow,mid,light,high" (hex) and the share of pixels drawn (the toon
        /// dither; below 1 the composite edge-lights every kept pixel and the copy turns into a pale haze, so the
        /// shipped steps are solid and fade by colour: amber, then deep amber, then gone).</summary>
        public string[] ghostRamps = { "8a4a2a,d97a3e,f5b45c,f5b45c", "5a2e22,8a4a2a,d97a3e,d97a3e" };
        public float[] ghostCoverage = { 1f, 1f };
        /// <summary>Depth of the after-images behind the play plane (m): the golem always draws over them.</summary>
        public float ghostDepth = 0.6f;
        /// <summary>Speed streaks: how many at the start, one more every <see cref="streakEvery"/> s of the dash, their
        /// length range (m), life (s) and colours (hex). Thickness is one or two low-res pixels.</summary>
        public int streaksAtStart = 5; public float streakEvery = 0.03f;
        public float streakMin = 0.6f, streakMax = 1.8f, streakLife = 0.16f;
        public string[] streakColors = { "fffbe3", "f2d27a", "a99f8f" };
        /// <summary>Camera nudge along the dash (m) and its length (s); a small shake on the start.</summary>
        public float nudge = 0.35f, nudgeTime = 0.22f, shake = 0.06f;
        /// <summary>Dust kicked back at the start (Fx scale) and the skid puff at the end on the ground.</summary>
        public float startDust = 0.45f, endDust = 0.5f;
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

    /// <summary>Abilities the giant has unlocked (keys of design/progresion-y-mapa.md that change how it moves).
    /// <see cref="Ram"/> is the dash itself (ESQUIVE, G11: i-frames, air dash, through bodies); <see cref="Break"/> is the
    /// "embestida de piedra" (FUERZA, L8): with it the dash also breaks what is <c>IRammable</c> (roadmap 0ab).</summary>
    [Flags]
    public enum GiantAbilities { None = 0, Purify = 1, Climb = 2, Ram = 4, Break = 32, All = Purify | Climb | Ram | Break, Stomp = 8, WallJump = 16 }

    /// <summary>What the giant is doing (drives presentation).</summary>
    public enum GiantAction { Free, PunchWindup, PunchActive, PunchRecover, Charging, Slam, HeavyLanding, Climbing, Ram, StompWindup, StompFall, StompLand }

    /// <summary>Events of one step, for presentation and world effects.</summary>
    [Flags]
    public enum GiantEvents { None = 0, Jumped = 1, Landed = 2, HeavyLanded = 4, PunchHitFrame = 8, Purify = 16, RamStarted = 32, StompStarted = 64, StompFell = 128, StompLanded = 256, WallJumped = 512, RamEnded = 1024 }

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
        /// <summary>Seconds the charge has been held (roadmap 0s: the deep level); kept at the release value during the slam.</summary>
        public float ChargeHeld { get; private set; }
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
        /// <summary>True while a jump press would be a wall jump (TREPAR): the grip is on, or was within
        /// <see cref="GiantMotorConfig.wallCoyote"/>. Read by the QA pilot (NavPilot) to time chained wall jumps under the
        /// roadmap 0ah grip rule (a first grip only after falling, a chain re-grips at once); no gameplay reads it.</summary>
        public bool WallJumpReady => wallCoyoteT > 0f && Has(GiantAbilities.WallJump);
        // roadmap 0ah: falling time (for the grip delay) and whether the golem is in a wall-jump chain (since the last
        // wall jump, until it lands or jumps off anything else)
        float wallFallT; bool wallChain;
        /// <summary>True during the stomp's hang and plumb drop.</summary>
        public bool Stomping => Action == GiantAction.StompWindup || Action == GiantAction.StompFall;
        /// <summary>Distance dropped in the current plumb fall (m), and that of the last stomp landing.</summary>
        public float StompDrop { get; private set; }
        /// <summary>Drop of the last stomp that ended on the ground (m).</summary>
        public float LastStompDrop { get; private set; }
        /// <summary>Remaining contact grace after a stomp bounce (s): what was just stomped does not hurt.</summary>
        public float StompGrace { get; private set; }
        bool launched;
        /// <summary>Set by the caller before each step: during a dash the body overlaps an enemy's or a boss's body, so
        /// the dash does not end there (<see cref="GiantMotorConfig.ramThroughMax"/>).</summary>
        public bool InsideBody;
        /// <summary>True while the embestida makes the giant invulnerable: the whole dash plus
        /// <see cref="GiantMotorConfig.ramGrace"/>. Damage, shoves and contact are ignored meanwhile.</summary>
        public bool Dodging => Action == GiantAction.Ram || dodgeT > 0f;
        /// <summary>True once a dash was started in the air; landing, a wall, a vine or a bounce give it back.</summary>
        public bool AirRamUsed { get; private set; }
        float dodgeT; bool ramBlocked;

        float coyote, buffer, punchBuf, ramCooldown, hurtT, vineDropT;
        bool jumpCut, rising, wallRise; // wallRise: this rise is a wall jump's (its own gravity)

        /// <summary>Creates a motor with the given tuning.</summary>
        public GiantMotor(GiantMotorConfig config) { c = config ?? throw new ArgumentNullException(nameof(config)); }

        /// <summary>Tells the motor a punch connected; starts the hitstop.</summary>
        public void RegisterHit() => Hitstop = Math.Max(Hitstop, c.hitstop);

        /// <summary>A longer hitstop (a defeat lands): keeps whichever freeze is longer.</summary>
        public void RegisterHit(float seconds) => Hitstop = Math.Max(Hitstop, Math.Max(c.hitstop, seconds));

        /// <summary>Velocity was blocked by a wall or ceiling; the caller zeroes the blocked axis through this.</summary>
        public void Block(bool horizontal, bool vertical)
        {
            if (horizontal) { Velocity.x = 0f; if (Action == GiantAction.Ram) ramBlocked = true; }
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
            if (Grounded) { coyote = c.coyoteTime; jumpCut = false; rising = false; if (Velocity.y < 0f) Velocity.y = 0f; AirRamUsed = false; }
            else coyote -= dt;

            if (input.jumpPressed) buffer = c.jumpBuffer; else buffer -= dt;
            if (input.punchPressed) punchBuf = c.punchBuffer; else punchBuf -= dt;
            hurtT -= dt;

            ActionTime += dt;
            ramCooldown -= dt; vineDropT -= dt; dodgeT -= dt;
            wallLockT -= dt;
            ev |= UpdateAction(input, dt);
            // roadmap 0u: a stomp that reaches deep water ends at once (pisoton.md § 3.4, DeepWater → EndInWater): the
            // golem swims (or sinks, without AGUA) from here. Before, the plumb fall went on to the bottom with no control.
            if (InDeepWater && Stomping) { SetAction(GiantAction.Free); Velocity.x = 0f; }

            if (Action == GiantAction.StompWindup) { Velocity = Vector2.zero; return ev; }
            if (Action == GiantAction.StompFall)
            {
                Velocity = new Vector2(0f, -c.stompSpeed);
                StompDrop += c.stompSpeed * dt;
                return ev;
            }
            if (Action == GiantAction.Climbing) { AirRamUsed = false; return ev | StepClimb(input); }
            if (Action == GiantAction.Ram)
            {
                // horizontal, no gravity; inside a body past the nominal time it keeps full speed to come out
                Velocity = new Vector2(Facing * (InsideBody ? c.ramSpeed : c.RamSpeedAt(ActionTime)), 0f);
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
            if (WallSliding) { Facing = -WallDir; AirRamUsed = false; } // back to the wall, like a clinging climber

            // Jump.
            if (Action == GiantAction.Free && buffer > 0f && coyote > 0f)
            {
                Velocity.y = c.JumpSpeed;
                buffer = 0f; coyote = 0f; rising = true; jumpCut = false; wallRise = false; Grounded = false;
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
                float g = falling ? c.Gravity * c.fallGravityMult : wallRise ? c.WallJumpGravity : c.Gravity;
                Velocity.y = Mathf.Max(Velocity.y - g * dt, -(WallSliding ? Mathf.Min(c.wallSlideSpeed, c.maxFallSpeed) : c.maxFallSpeed));
                if (Velocity.y <= 0f) { rising = false; wallRise = false; }
            }
            if (!rising) wallRise = false;
            return ev;
        }

        GiantEvents UpdateAction(GiantInput input, float dt)
        {
            var ev = GiantEvents.None;
            switch (Action)
            {
                case GiantAction.Free:
                    if (CanRam(input)) ev |= StartRam(input);
                    // down + punch in the air is the stomp even beside a vine (pisoton.md 3.2: only an actual climb blocks it)
                    else if ((input.punchPressed || punchBuf > 0f) && CanStomp(input)) ev |= StartStomp();
                    else if (TouchingVine && vineDropT <= 0f && Has(GiantAbilities.Climb) && (input.vertical > 0.5f || (!Grounded && input.vertical < -0.5f)))
                        SetAction(GiantAction.Climbing);
                    else if (input.punchPressed || punchBuf > 0f) StartPunch(input);
                    else if (input.chargeHeld && Grounded && Has(GiantAbilities.Purify)) { SetAction(GiantAction.Charging); Charge = 0f; ChargeHeld = 0f; }
                    break;
                case GiantAction.Ram:
                    // never ends inside a body (carried on, capped), unless a wall holds it there
                    if (ActionTime >= c.ramTime && (!InsideBody || ramBlocked || ActionTime >= c.ramTime + c.ramThroughMax))
                    {
                        SetAction(GiantAction.Free);
                        Velocity = new Vector2(Facing * Mathf.Min(c.ramEndSpeed, c.ramSpeed), 0f);
                        ramCooldown = c.ramCooldown; dodgeT = c.ramGrace;
                        ev |= GiantEvents.RamEnded;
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
                    // Cancellable: the next punch chains at once, a jump leaves it (the jump itself runs below), a dash too.
                    if (CanRam(input)) ev |= StartRam(input);
                    else if (punchBuf > 0f && CanStomp(input)) ev |= StartStomp();
                    else if (punchBuf > 0f) StartPunch(input);
                    else if (buffer > 0f || ActionTime >= c.punchRecover) SetAction(GiantAction.Free);
                    break;
                case GiantAction.Charging:
                    Charge = Mathf.Clamp01(Charge + dt / c.chargeTime);
                    ChargeHeld += dt;
                    if (!input.chargeHeld)
                    {
                        PurifyRadius = Mathf.Lerp(c.purifyRadiusMin, c.purifyRadiusMax, Charge);
                        SetAction(GiantAction.Slam);
                        ev |= GiantEvents.Purify;
                    }
                    break;
                case GiantAction.Slam:
                    if (ActionTime >= c.slamRecover) { SetAction(GiantAction.Free); Charge = 0f; ChargeHeld = 0f; }
                    break;
                case GiantAction.StompWindup:
                    if (ActionTime >= c.stompWindup - 1e-5f) { SetAction(GiantAction.StompFall); ev |= GiantEvents.StompFell; }
                    break;
                case GiantAction.StompFall:
                    break; // ends on contact: the ground (above), StompBounce, or StompEnd
                case GiantAction.StompLand:
                    // Cancellable like the heavy landing: a punch chains, a jump or a dash leaves it.
                    if (CanRam(input)) ev |= StartRam(input);
                    else if (punchBuf > 0f) StartPunch(input);
                    else if (buffer > 0f || ActionTime >= c.stompLandRecover - 1e-5f) SetAction(GiantAction.Free);
                    break;
                case GiantAction.HeavyLanding:
                    if (CanRam(input)) ev |= StartRam(input);
                    else if (punchBuf > 0f) StartPunch(input);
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
            if (Grounded || Action == GiantAction.Climbing || InDeepWater) wallChain = false;
            wallFallT = Velocity.y <= 0f && !Grounded ? wallFallT + dt : 0f;
            bool pushing = can && WallDir != 0 && input.move * WallDir > c.wallClingPush && wallLockT <= 0f;
            // the grip starts only pushing in while falling (or chaining wall jumps); once on, it holds while pushing
            bool pressing = pushing && (WallSliding || wallChain || wallFallT >= c.wallClingFall);
            WallSliding = pressing && Velocity.y <= 0f;
            if (pressing) { wallCoyoteT = c.wallCoyote; wallCoyoteDir = WallDir; }
            else wallCoyoteT -= dt;
            if (can && Action == GiantAction.Free && buffer > 0f && coyote <= 0f && wallCoyoteT > 0f)
            {
                Velocity = new Vector2(-wallCoyoteDir * c.wallJumpSpeedX, c.WallJumpSpeed);
                Facing = -wallCoyoteDir;
                wallLockT = c.wallJumpLock; wallCoyoteT = 0f; WallSliding = false; wallChain = true;
                buffer = 0f; rising = true; jumpCut = false; wallRise = true;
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

        /// <summary>True when the dash breaks reinforced walls, gates and crystal (FUERZA, "embestida de piedra"); without
        /// it the dash (ESQUIVE) just stops against them (roadmap 0ab).</summary>
        public bool CanBreak => Has(GiantAbilities.Break);

        // The dash (ESQUIVE; with FUERZA it also breaks): with the key, off cooldown, not reeling from a hit; in the air once per airtime.
        bool CanRam(GiantInput input) => input.ramPressed && Has(GiantAbilities.Ram) && ramCooldown <= 0f && hurtT <= 0f && (Grounded || !AirRamUsed);

        GiantEvents StartRam(GiantInput input)
        {
            if (Mathf.Abs(input.move) > 0.2f) Facing = input.move > 0 ? 1 : -1;
            if (!Grounded) AirRamUsed = true;
            punchBuf = 0f; rising = false; jumpCut = false; ramBlocked = false; WallSliding = false;
            SetAction(GiantAction.Ram);
            Velocity = new Vector2(Facing * c.ramSpeed, 0f); // full speed on the press frame: no wind-up
            return GiantEvents.RamStarted;
        }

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
            StompGrace = c.stompGrace; launched = true; AirRamUsed = false; // a pogo gives the air dash back (HK)
        }

        /// <summary>The stomp ends without a landing (a mushroom launch, deep water): back to free.</summary>
        public void StompEnd() { if (Stomping) SetAction(GiantAction.Free); }

        // On a vine: no gravity, move with both axes; jump pushes off; leaving the vine (top) hops up over the edge.
        GiantEvents StepClimb(GiantInput input)
        {
            var ev = GiantEvents.None;
            // down held + jump: let go and drop straight down (no jump); down must already be held on the press
            if (input.jumpPressed && input.vertical < -0.5f)
            {
                SetAction(GiantAction.Free);
                Velocity = new Vector2(0f, Mathf.Min(0f, Velocity.y));
                rising = false; jumpCut = false; buffer = 0f; coyote = 0f; vineDropT = c.vineDropRegrab;
                return ev;
            }
            if (input.jumpPressed)
            {
                SetAction(GiantAction.Free);
                Velocity = new Vector2(Mathf.Clamp(input.move, -1f, 1f) * c.maxSpeed, c.JumpSpeed * 0.85f);
                rising = true; jumpCut = false; wallRise = false; buffer = 0f; wallChain = false;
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
            bouncePending = true;
            Velocity.y = Mathf.Sqrt(2f * c.Gravity * c.bounceHeight); wallRise = false;
            Grounded = false; rising = false; jumpCut = false; coyote = 0f; buffer = 0f; AirRamUsed = false;
        }

        bool bouncePending;
        /// <summary>True once after <see cref="Bounce"/> (a living mushroom's launch), then false until the next one: the
        /// swimmer only turns a fast rise under water into a launch on that frame (roadmap 0af).</summary>
        public bool ConsumeBounce() { bool b = bouncePending; bouncePending = false; return b; }

        /// <summary>A small hop off an enemy it landed on (the beetle): up at <paramref name="speed"/> m/s, no jump cut.</summary>
        public void Hop(float speed)
        {
            Velocity.y = Mathf.Max(Velocity.y, speed); wallRise = false;
            Grounded = false; rising = false; jumpCut = false; coyote = 0f;
        }

        /// <summary>Cooldown of a mushroom launch (s), from the config.</summary>
        public float BounceCooldown => c.bounceCooldown;

        /// <summary>Damage knockback: interrupts any action and throws the giant (m/s).</summary>
        public void Knockback(Vector2 velocity)
        {
            SetAction(GiantAction.Free);
            Velocity = velocity; Grounded = false; rising = false; jumpCut = true; Charge = 0f; ChargeHeld = 0f;
            hurtT = c.hurtStun; punchBuf = 0f;
        }

        void SetAction(GiantAction a) { Action = a; ActionTime = 0f; }
    }
}
