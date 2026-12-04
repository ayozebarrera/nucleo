using System;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>A world object the giant's punch can break.</summary>
    public interface IPunchable
    {
        /// <summary>Called on the punch's hit frame; returns true if it reacted (for hitstop).</summary>
        bool OnPunched(Vector3 from, int facing);
    }

    /// <summary>A world object the giant's ram (embestida) can break.</summary>
    public interface IRammable
    {
        /// <summary>Called when the ram hits it; returns true if it broke (the ram carries on).</summary>
        bool OnRammed(int facing);
    }

    /// <summary>
    /// Runs the <see cref="GiantMotor"/> against the level (box sweeps in the x/y play plane), poses the
    /// <see cref="StoneGiant"/> procedurally from the motor state (walk cycle, jump, punch, charge, slam, landing) and
    /// reports world events. Implements design/prototipos/movimiento.md.
    /// </summary>
    public sealed class GiantController : MonoBehaviour
    {
        /// <summary>Collision box size (m): about the giant's body, not its arms.</summary>
        public Vector2 BodySize = new(1.3f, 2.3f);
        const float Skin = 0.02f;

        /// <summary>Clock handed to the input source (the scene's timeline); defaults to the controller's own time.</summary>
        public Func<float> Clock;

        /// <summary>The motor (exposed for the HUD).</summary>
        public GiantMotor Motor { get; private set; }
        /// <summary>Raised on a landing with the landing speed (m/s) and whether it was heavy.</summary>
        public event Action<float, bool> Landed;
        /// <summary>Raised when the purifying slam lands: world point, radius, charge.</summary>
        public event Action<Vector3, float, float> Purified;
        /// <summary>Raised when the punch connects with something.</summary>
        public event Action<Vector3> PunchConnected;
        /// <summary>Raised after every punch's hit frame, once all targets reacted: world point and whether anything did.</summary>
        public event Action<Vector3, bool> PunchResolved;
        /// <summary>Raised when a ram starts, and when it breaks something.</summary>
        public event Action RamStarted, RamBroke;
        /// <summary>Raw motor events of each step (jump, landing, punch frame...), for sound.</summary>
        public event Action<GiantEvents> Stepped;
        /// <summary>Pisotón (pisoton.md § 3.4): called every frame of the plumb fall with the foot box under the body; the
        /// world resolves the contact table (bounce, break, launch) through the motor.</summary>
        public Action<Bounds> StompFoot;
        /// <summary>LANZAR: raised on the frame the throw button is pressed in free play (after locks, rest and
        /// Recogerse are applied), with the aim (unit vector). The world decides whether a stone flies.</summary>
        public event Action<Vector2> ThrowPressed;
        /// <summary>Raised on a wall jump (TREPAR), for sound and dust.</summary>
        public event Action WallJumped;
        /// <summary>Raised on damage with the remaining invulnerability (s).</summary>
        public event Action<int> Hurt;
        /// <summary>Raised on every enemy hit that reaches the body, true if it hurts (false while invulnerable);
        /// stops Recogerse either way (design/sistemas/recogerse.md § 3.5).</summary>
        public event Action<bool> Struck;
        /// <summary>Recogerse: curling or gathering (no movement, no attacks).</summary>
        public bool Gathering;
        /// <summary>Coraza de basalto (economia-y-mejoras.md § 11.3): asked on a hit while gathering; true = the golem
        /// stands its ground (no knockback), so the hit does not break Recogerse.</summary>
        public System.Func<bool> SteadyHit;
        /// <summary>Recogerse: how far into the rest pose (0–1; below 0 = not recogiéndose).</summary>
        public float GatherCurl = -1f;
        /// <summary>Recogerse: crack glow while the light leaves the chest for the body (0–1).</summary>
        public float GatherGlow;

        /// <summary>Asks the world whether a body box (world bounds) touches a climbable vine.</summary>
        public Func<Bounds, bool> VineQuery;
        /// <summary>World x of the centre of the vine the body box touches (null: none). Climbing hands grip there.</summary>
        public Func<Bounds, float?> VineCenterQuery;
        /// <summary>This frame's input (for world interactions such as resting).</summary>
        public GiantInput LastInput { get; private set; }
        /// <summary>While true the giant ignores input (dialogue).</summary>
        public bool InputLocked;
        /// <summary>Held still while the map is open (its cursor uses the move keys); kept apart from
        /// <see cref="InputLocked"/> so closing the map never undoes another screen's lock.</summary>
        public bool MapHeld;
        /// <summary>True while curled up resting; any movement wakes it.</summary>
        public bool Resting { get; private set; }
        /// <summary>Materials that glow through the cracks while resting.</summary>
        public Material[] GlowMaterials;
        float restT, glow;
        /// <summary>The told prologue drives the giant through this source while it plays (input lock ignored); null:
        /// the player's input.</summary>
        public IGiantInputSource ScriptInput;
        /// <summary>Scene pose: how far curled up (0 standing .. 1 curled); negative: the rest decides (PrologueStory).</summary>
        public float SceneCurl = -1f;
        /// <summary>Scene glow through the cracks (0..1, the larger of this and the rest glow).</summary>
        public float SceneGlow;
        /// <summary>How far (m) the visible body is sunk into the rock below its feet (the root network trip); the body
        /// itself, its collisions and the camera stay where they are.</summary>
        public float SinkDepth;

        /// <summary>Curls up into a stone and rests until the player moves.</summary>
        public void Rest() { Resting = true; restT = 0f; Motor.Velocity = Vector2.zero; }
        /// <summary>Ends a rest at once (the title's resting golem when a game starts).</summary>
        public void Wake() { Resting = false; restT = 0f; }

        /// <summary>Invulnerability after a hit (s).</summary>
        public float Invulnerable { get; private set; }
        /// <summary>Body bounds in world space.</summary>
        public Bounds BodyBounds => new(Center, new Vector3(BodySize.x, BodySize.y, 1f));

        IGiantInputSource input;
        StoneGiant giant;
        LayerMask solid;
        float walkPhase, clock, lastCharge;
        float visualScale;
        GiantMotorConfig config;
        StoneGiant.GiantPose shown; bool hasPose;
        // Animation state: jump anticipation/stretch, landing squash, climb cycle, walk follow-through.
        float jumpT = -1f, launchY; bool anticipate;
        float landT = -1f, landSquash, landRecover, landHeavy;
        float climbPhase, climbMove; int lastGripHalf = int.MinValue;
        float prevVx, accelLean;
        float throwT = -1f; Vector2 throwAim;
        Vector3 visualBase;

        /// <summary>Raised when a hand takes a new grip on a vine while climbing (for sound).</summary>
        public event Action ClimbGrip;
        const float PoseSharpness = 25f, PunchSharpness = 90f, TurnSharpness = 14f;
        static readonly Vector2 PunchBack = new(-0.35f, 0.7f);
        // Deep water (design/zonas/lagos-turquesa.md § "El poder del Agua"): last firm floor, sink without AGUA, swim with it.
        readonly FirmFloor floor = new();
        Vector3 arrival;
        Swimmer swimmer; WaterSink sink; AguaConfig agua;
        Color coreBase; bool coreBaseSet;

        /// <summary>Water at a world point: the current's push (m/s, zero in still water), or null when not water.</summary>
        public Func<Vector3, Vector2?> WaterQuery;
        /// <summary>True when the giant has AGUA (swims instead of sinking).</summary>
        public Func<bool> HasAgua;
        /// <summary>The core's material, dimmed while the cold water sinks the giant (LD1).</summary>
        public Material CoreMaterial;
        /// <summary>True while the body's centre is in deep water or a current.</summary>
        public bool InWater { get; private set; }
        /// <summary>True while sinking without AGUA (input ignored).</summary>
        public bool Sinking => sink != null && sink.Active;
        /// <summary>Raised when the water puts the giant back on firm floor (no damage).</summary>
        public event Action WaterReturned;
        /// <summary>Raised when the giant disturbs the surface (agua-viva): at the body's centre, true for a splash
        /// (breaking through, in or out) or false for a ring while swimming at the surface, and a strength 0-1.</summary>
        public event Action<Vector3, bool, float> WaterDisturbed;
        readonly WaterWake wake = new();

        /// <summary>Sets the water tuning (agua.json).</summary>
        public void SetAgua(AguaConfig config) { agua = config; swimmer = new Swimmer(config); sink = new WaterSink(config); }

        /// <summary>A new room or a placement: forgets the firm floor and returns here until a new one is stood on.</summary>
        public void ResetWater(Vector3 feet) { floor.Clear(); arrival = feet; swimmer?.Reset(); wake.Reset(); }

        /// <summary>Falling below this height (m) respawns the giant on the last safe ground.</summary>
        public float KillY = -2.5f;
        /// <summary>Raised when the giant falls out and is put back on safe ground.</summary>
        public event Action Respawned;

        /// <summary>Puts the giant at <paramref name="position"/> at rest.</summary>
        public void Teleport(Vector3 position)
        {
            transform.position = position;
            Motor.Velocity = Vector2.zero;
        }

        /// <summary>Swaps the motor tuning (vetas), keeping abilities; the giant is at rest when this is called.</summary>
        public void Reconfigure(GiantMotorConfig c)
        {
            var abilities = Motor.Abilities;
            Motor = new GiantMotor(c) { Abilities = abilities };
            config = c;
        }

        /// <summary>Wires the controller. <paramref name="giantVisual"/> is a child built at <paramref name="visualScale"/>.</summary>
        public void Init(GiantMotorConfig config, IGiantInputSource source, StoneGiant giantVisual, float scale, LayerMask solidMask)
        {
            Motor = new GiantMotor(config);
            this.config = config;
            input = source; giant = giantVisual; solid = solidMask; visualScale = scale;
        }

        void Update()
        {
            if (Motor == null) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            clock += dt;
            bool wasInHitstop = Motor.Hitstop > 0f;
            Invulnerable -= dt;
            Motor.TouchingVine = VineQuery != null && VineQuery(BodyBounds);
            Vector2? water = agua != null && WaterQuery != null ? WaterQuery(Center) : null;
            InWater = water.HasValue;
            Motor.InDeepWater = InWater;
            Motor.WallDir = WallTouch();
            var inp = (ScriptInput ?? input).Read(Clock != null ? Clock() : clock);
            LastInput = inp;
            if ((InputLocked || MapHeld) && ScriptInput == null) inp = default;
            if (Resting)
            {
                restT += dt;
                bool wake = restT > 0.8f && (Mathf.Abs(inp.move) > 0.3f || inp.jumpPressed || inp.punchPressed || inp.vertical < -0.5f);
                if (wake) Resting = false;
                inp = default;
            }
            if (Sinking) inp = default;
            if (Gathering) { inp.move = 0f; inp.jumpPressed = inp.jumpHeld = inp.punchPressed = inp.ramPressed = inp.chargeHeld = inp.throwPressed = false; }
            glow = Mathf.MoveTowards(glow, Resting ? 1f : 0f, dt * (Resting ? 1.2f : 2.5f));
            if (GlowMaterials != null) foreach (var m in GlowMaterials) m.SetFloat("_CrackGlow", Mathf.Max(Mathf.Max(glow, SceneGlow), GatherGlow));
            bool groundedBefore = Motor.Grounded; var actionBefore = Motor.Action;
            float vyBefore = Motor.Velocity.y; // the swimmer rises from it (Agua.cs Swimmer.Step)
            var ev = Motor.Step(inp, IsGrounded(), dt);
            if (ev.HasFlag(GiantEvents.Jumped))
            {
                // A standing takeoff gets the crouch; coyote jumps and jumps off a vine only get the stretch.
                jumpT = 0f; launchY = transform.position.y; landT = -1f;
                anticipate = groundedBefore && actionBefore != GiantAction.Climbing;
            }
            if (ev.HasFlag(GiantEvents.Landed) && actionBefore != GiantAction.Climbing)
            {
                var A = config.anim ?? new GiantAnimConfig();
                landHeavy = Mathf.Clamp01(Motor.LastLandingSpeed / Mathf.Max(0.1f, A.heavyLookSpeed));
                landHeavy *= landHeavy;
                landSquash = Mathf.Lerp(A.landSquashSoft, A.landSquashHeavy, landHeavy);
                landRecover = Mathf.Lerp(A.landRecoverSoft, A.landRecoverHeavy, landHeavy);
                landT = Motor.LastLandingSpeed > 1f ? 0f : -1f; jumpT = -1f;
            }
            Vector2 push = Vector2.zero;
            if (Sinking)
            {
                Motor.Velocity = sink.Velocity;
                if (sink.Tick(dt)) { Teleport(floor.ReturnPoint(arrival) + Vector3.up * 0.05f); swimmer.Reset(); WaterReturned?.Invoke(); }
            }
            else if (InWater && HasAgua != null && HasAgua())
            {
                bool atSurface = WaterQuery(transform.position + new Vector3(0f, BodySize.y - 0.2f, 0f)) == null;
                Motor.Velocity = swimmer.Step(Motor.Velocity, inp.move, inp.jumpHeld, inp.jumpPressed, atSurface,
                    ev.HasFlag(GiantEvents.Jumped), config.maxSpeed, config.Gravity, config.JumpSpeed, dt, vyBefore);
                push = water.Value;
            }
            else if (InWater) { sink.Begin(); Motor.Velocity = sink.Velocity; }
            // LD5: a submerged mushroom's launch lasts until the feet leave the water (the body's centre is already out)
            else if (swimmer != null && swimmer.Launch > 0f && Motor.Velocity.y > 0f && WaterQuery != null && WaterQuery(transform.position + new Vector3(0f, 0.05f, 0f)).HasValue)
                Motor.Velocity = new Vector2(Motor.Velocity.x, swimmer.Launch);
            else swimmer?.Reset();
            DimCore(sink != null ? sink.Glow : 1f);
            if (!wasInHitstop || Motor.Hitstop <= 0f) { MoveBody(Motor.Velocity * dt); if (push != Vector2.zero) MoveBody(push * dt); }

            // Safe ground: grounded with both sides of the body over ground (not hanging off an edge), out of water.
            floor.Observe(Motor.Grounded, OverGround(-BodySize.x * 0.5f) && OverGround(BodySize.x * 0.5f), InWater, transform.position);
            if (transform.position.y < KillY && floor.Point.HasValue) { Teleport(floor.Point.Value + Vector3.up * 0.05f); Respawned?.Invoke(); }

            if (Motor.Action == GiantAction.StompFall && StompFoot != null)
            {
                float d = config.stompFootDepth;
                StompFoot(new Bounds(transform.position + new Vector3(0f, -d * 0.5f + 0.05f, 0f), new Vector3(config.stompFootWidth, d, 1f)));
            }
            if (ev.HasFlag(GiantEvents.WallJumped)) WallJumped?.Invoke();
            if (inp.throwPressed && !Sinking && !Resting)
            {
                var aim = StoneThrower.Aim(inp.move, inp.vertical, Motor.Facing);
                throwT = 0f; throwAim = aim;
                ThrowPressed?.Invoke(aim);
            }
            if (ev.HasFlag(GiantEvents.Landed)) Landed?.Invoke(Motor.LastLandingSpeed, ev.HasFlag(GiantEvents.HeavyLanded));
            if (ev != GiantEvents.None) Stepped?.Invoke(ev);
            if (ev.HasFlag(GiantEvents.PunchHitFrame)) DoPunch();
            if (ev.HasFlag(GiantEvents.RamStarted)) RamStarted?.Invoke();
            if (ev.HasFlag(GiantEvents.Purify))
            {
                lastCharge = Motor.Charge;
                Purified?.Invoke(giant.ImpactPoint, Motor.PurifyRadius, Motor.Charge);
            }
            Animate(dt);
            if (agua != null && WaterQuery != null)
            {
                // the torso is at the surface when the water reaches the chest but not the top of the head
                bool torso = InWater && WaterQuery(Center + Vector3.up * (BodySize.y * 0.4f)) == null;
                var hit = wake.Step(InWater, torso, Motor.Velocity, dt);
                if (hit.HasValue) WaterDisturbed?.Invoke(Center, hit.Value.splash, hit.Value.strength);
            }
        }

        // LD1: the cold water puts the core out while sinking.
        void DimCore(float k)
        {
            if (CoreMaterial == null || !CoreMaterial.HasProperty("_Emission")) return;
            if (!coreBaseSet) { coreBase = CoreMaterial.GetColor("_Emission"); coreBaseSet = true; }
            var c = coreBase * k; c.a = coreBase.a;
            CoreMaterial.SetColor("_Emission", c);
        }

        Vector3 Center => transform.position + new Vector3(0, BodySize.y * 0.5f, 0);
        Vector3 Half => new(BodySize.x * 0.5f - Skin, BodySize.y * 0.5f - Skin, 1.0f);

        /// <summary>Damage from a source at world x: knockback away from it, brief invulnerability.</summary>
        public bool TakeHit(float fromX, int amount)
        {
            Struck?.Invoke(Invulnerable <= 0f);
            if (Invulnerable > 0f) return false;
            Invulnerable = config.hurtInvulnerable;
            float dir = Mathf.Sign(transform.position.x - fromX); if (dir == 0) dir = -Motor.Facing;
            if (!(Gathering && SteadyHit != null && SteadyHit())) Motor.Knockback(new Vector2(dir * config.hurtKnockbackX, config.hurtKnockbackY));
            Hurt?.Invoke(amount);
            return true;
        }

        // Bodies the giant can hit but walk through (bosses) are triggers: movement ignores them, punches find them.
        const QueryTriggerInteraction Ig = QueryTriggerInteraction.Ignore;

        bool IsGrounded() =>
            Motor.Velocity.y <= 0.01f && Physics.BoxCast(Center, Half, Vector3.down, out _, Quaternion.identity, 2f * Skin + 0.03f, solid, Ig);

        // TREPAR: a solid wall touching the body's side (+1 right, -1 left, 0 none). The probe box is a little shorter
        // than the body so the floor and the ceiling at a corner do not count as a wall.
        int WallTouch()
        {
            if ((Motor.Abilities & GiantAbilities.WallJump) == 0 || Motor.Grounded) return 0;
            var half = new Vector3(Half.x, Half.y - 0.25f, Half.z);
            const float probe = Skin + 0.05f;
            if (Physics.BoxCast(Center, half, Vector3.right, out _, Quaternion.identity, probe, solid, Ig)) return 1;
            if (Physics.BoxCast(Center, half, Vector3.left, out _, Quaternion.identity, probe, solid, Ig)) return -1;
            return 0;
        }

        bool OverGround(float dx) =>
            Physics.Raycast(transform.position + new Vector3(dx, 0.3f, 0f), Vector3.down, 0.5f, solid, Ig);

        void MoveBody(Vector2 d)
        {
            Vector3 pos = transform.position;
            bool blockedX = false, blockedY = false;
            if (Mathf.Abs(d.x) > 1e-6f)
            {
                var dir = new Vector3(Mathf.Sign(d.x), 0, 0);
                if (Motor.Action == GiantAction.Ram &&
                    Physics.BoxCast(Center, Half, dir, out RaycastHit rh, Quaternion.identity, Mathf.Abs(d.x) + Skin + 0.1f, solid, Ig) &&
                    rh.collider.GetComponentInParent<IRammable>() is IRammable r && r.OnRammed(Motor.Facing))
                { RamBroke?.Invoke(); Physics.SyncTransforms(); }
                if (Physics.BoxCast(Center, Half, dir, out RaycastHit hit, Quaternion.identity, Mathf.Abs(d.x) + Skin, solid, Ig))
                { d.x = Mathf.Sign(d.x) * Mathf.Max(0f, hit.distance - Skin); blockedX = true; }
                pos.x += d.x;
                transform.position = pos;
            }
            if (Mathf.Abs(d.y) > 1e-6f)
            {
                var dir = new Vector3(0, Mathf.Sign(d.y), 0);
                if (Physics.BoxCast(Center, Half, dir, out RaycastHit hit, Quaternion.identity, Mathf.Abs(d.y) + Skin, solid, Ig))
                { d.y = Mathf.Sign(d.y) * Mathf.Max(0f, hit.distance - Skin); blockedY = true; }
                pos.y += d.y;
                transform.position = pos;
            }
            if (blockedX || blockedY) Motor.Block(blockedX, blockedY && d.y >= 0f);
        }

        void DoPunch()
        {
            Vector3 p = giant.PunchPoint;
            var hits = Physics.OverlapBox(p, new Vector3(0.7f, 0.9f, 1.5f), Quaternion.identity, solid, QueryTriggerInteraction.Collide);
            bool any = false;
            foreach (var h in hits)
                if (h.GetComponentInParent<IPunchable>() is IPunchable target && target.OnPunched(p, Motor.Facing)) any = true;
            if (any) { Motor.RegisterHit(); PunchConnected?.Invoke(p); }
            PunchResolved?.Invoke(p, any);
        }

        // ---------- procedural animation ----------
        void Animate(float dt)
        {
            // Facing: mirror the whole visual in x (the near arm stays on the camera side).
            giant.transform.localScale = new Vector3(Motor.Facing * visualScale, visualScale, visualScale);

            var A = config.anim ?? new GiantAnimConfig();
            var p = StoneGiant.GiantPose.Idle;
            float speed01 = Mathf.Clamp01(Mathf.Abs(Motor.Velocity.x) / config.maxSpeed);
            // Lean into acceleration and settle back on stopping (follow-through of a heavy body).
            float ax = (Motor.Velocity.x - prevVx) / Mathf.Max(dt, 1e-4f); prevVx = Motor.Velocity.x;
            float wantAccelLean = Motor.Grounded && Motor.Action == GiantAction.Free ? Mathf.Clamp(-ax * Motor.Facing * 0.35f, -7f, 7f) : 0f;
            accelLean = Mathf.Lerp(accelLean, wantAccelLean, 1f - Mathf.Exp(-dt * 8f));
            if (Motor.Grounded)
            {
                walkPhase += dt * (2.2f + 8.5f * speed01); // cadence follows speed so the feet do not skate
                float sw = Mathf.Sin(walkPhase);
                float arm = Mathf.Sin(walkPhase - A.armLag); // the arms trail the legs: swing follows through
                float breath = Mathf.Sin(clock * 1.6f) * 0.012f * (1f - speed01);
                p.legSwing = sw * 24f * speed01 + Mathf.Sin(clock * 0.7f) * 1.5f * (1f - speed01); // idle: slow weight shift
                p.crouch = -Mathf.Abs(Mathf.Cos(walkPhase)) * A.walkBob * speed01 + breath;
                p.lean = -8f - 6f * speed01 + Mathf.Sin(2f * walkPhase) * 1.5f * speed01 + accelLean + breath * 40f;
                p.frontHand += new Vector2(-arm * 0.38f * speed01, Mathf.Max(0, arm) * 0.16f * speed01 + breath * 0.6f);
                p.backHand += new Vector2(arm * 0.38f * speed01, Mathf.Max(0, -arm) * 0.16f * speed01 + breath * 0.6f);
            }
            else
            {
                // Airborne, three keys blended by vertical speed: rising (arms thrust up, knees tucked), apex (arms out,
                // tucked) and falling (arms up and out for balance, legs reaching down for the ground).
                float vyN = Motor.Velocity.y / Mathf.Max(0.1f, config.JumpSpeed);
                var rise = new StoneGiant.GiantPose { lean = -2f, frontHand = new Vector2(0.55f, 1.05f), backHand = new Vector2(0.25f, 1.15f), legTuck = 22f, legSwing = 6f };
                var apex = new StoneGiant.GiantPose { lean = -6f, frontHand = new Vector2(1.05f, 0.15f), backHand = new Vector2(-0.1f, 0.25f), legTuck = 26f };
                var fall = new StoneGiant.GiantPose { lean = 3f, frontHand = new Vector2(0.95f, 0.55f), backHand = new Vector2(0.0f, 0.7f), legTuck = -2f, legSwing = 6f, crouch = 0.03f };
                p = vyN >= 0f ? Blend(apex, rise, Mathf.SmoothStep(0f, 1f, vyN / 0.6f))
                              : Blend(apex, fall, Mathf.SmoothStep(0f, 1f, -vyN / 0.7f));
            }

            // Jump anticipation. The takeoff is physical on the press frame (no input latency); the model is held on
            // the launch ground and crouches for jumpCrouchTime, then springs up to the body, stretched.
            float holdY = 0f; bool snappy = false;
            if (jumpT >= 0f)
            {
                jumpT += dt;
                float tc = anticipate ? A.jumpCrouchTime : 0f, tr = anticipate ? A.jumpReleaseTime : 0f;
                float rose = Mathf.Max(0f, transform.position.y - launchY);
                if (jumpT < tc)
                {
                    float u = jumpT / tc, e = 1f - (1f - u) * (1f - u);
                    holdY = -rose; snappy = true;
                    p = StoneGiant.GiantPose.Idle;
                    p.squash = A.jumpCrouchSquash * e; p.crouch = -A.jumpCrouchDrop * e; p.lean = -8f - 9f * e;
                    p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand, new Vector2(0.1f, -0.95f), e); // arms swing back
                    p.backHand = Vector2.Lerp(StoneGiant.IdleBackHand, new Vector2(-0.2f, -0.85f), e);
                    p.legSwing = 6f * e; p.legTuck = 8f * e;
                }
                else if (jumpT < tc + tr)
                {
                    float u = (jumpT - tc) / tr, s = Mathf.SmoothStep(0f, 1f, u);
                    holdY = -rose * (1f - u * u); snappy = true; // accelerates up to the body
                    var crouched = StoneGiant.GiantPose.Idle;
                    crouched.squash = A.jumpCrouchSquash; crouched.crouch = -A.jumpCrouchDrop; crouched.lean = -17f;
                    crouched.frontHand = new Vector2(0.1f, -0.95f); crouched.backHand = new Vector2(-0.2f, -0.85f); crouched.legTuck = 8f;
                    var launch = p; launch.squash = -A.jumpStretch; launch.legTuck = 0f; launch.legSwing = -6f;
                    p = Blend(crouched, launch, s);
                }
                else
                {
                    float k = 1f - Mathf.Clamp01((jumpT - tc - tr) / Mathf.Max(0.01f, A.jumpStretchTime));
                    p.squash -= A.jumpStretch * k * k;
                    if (jumpT > 2f || Motor.Grounded || Motor.Action == GiantAction.Climbing) jumpT = -1f;
                }
            }

            // Landing: an instant squash on contact, the knuckles drop towards the ground, then a slow heavy rise with
            // a slight overshoot. Added on top of whatever the giant does next (walking out of a landing keeps it).
            if (landT >= 0f && Motor.Grounded)
            {
                landT += dt;
                float u = landT / Mathf.Max(0.05f, landRecover);
                if (u >= 1f) landT = -1f;
                else
                {
                    float k = u < 0.12f ? u / 0.12f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.12f) / 0.88f);
                    float over = Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.55f) / 0.45f)) * 0.25f;
                    p.squash += landSquash * (k - over);
                    p.crouch -= landSquash * 1.3f * k;
                    p.lean -= (6f + 12f * landHeavy) * k;
                    p.legTuck += 4f * k;
                    p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(0.95f, -1.35f), k * (0.4f + 0.6f * landHeavy));
                    p.backHand = Vector2.Lerp(p.backHand, new Vector2(0.55f, -1.3f), k * (0.3f + 0.5f * landHeavy));
                    snappy |= u < 0.12f;
                }
            }
            else if (!Motor.Grounded) landT = -1f;

            // TREPAR: sliding down a wall, back to it: the back hand grips the rock behind, knees up against it.
            if (Motor.WallSliding && Motor.Action == GiantAction.Free)
            {
                p.backHand = new Vector2(-0.75f, 0.95f); p.frontHand = new Vector2(0.55f, 0.35f);
                p.lean = 8f; p.legTuck = 20f; p.legSwing = -10f;
            }
            // LANZAR: the front arm snaps out along the aim for a moment.
            if (throwT >= 0f)
            {
                throwT += dt;
                float k = 1f - Mathf.Clamp01(throwT / 0.22f);
                var reach = new Vector2(Mathf.Abs(throwAim.x), throwAim.y) * 1.3f + new Vector2(0.1f, 0.6f);
                p.frontHand = Vector2.Lerp(p.frontHand, reach, k);
                if (throwT > 0.22f) throwT = -1f;
            }
            float at = Motor.ActionTime;
            switch (Motor.Action)
            {
                case GiantAction.PunchWindup:
                {
                    // First 65 %: pull the fist back and up, lean back. Last 35 %: throw it, accelerating, so the fist
                    // arrives exactly on the hit frame (end of the windup).
                    float k = Mathf.Clamp01(at / config.punchWindup);
                    if (k < 0.65f)
                    {
                        float a = Mathf.SmoothStep(0f, 1f, k / 0.65f);
                        p.frontHand = Vector2.Lerp(p.frontHand, PunchBack, a);
                        p.lean = Mathf.Lerp(p.lean, 8f, a); p.legSwing = -10f * a;
                    }
                    else
                    {
                        float a = (k - 0.65f) / 0.35f; a *= a;
                        p.frontHand = Vector2.Lerp(PunchBack, StoneGiant.PunchHand, a);
                        p.lean = Mathf.Lerp(8f, -20f, a); p.legSwing = Mathf.Lerp(-10f, 16f, a); p.crouch = -0.06f * a;
                    }
                    break;
                }
                case GiantAction.PunchActive:
                    // Fist out, body lunged: holds while the hit lands.
                    p.frontHand = StoneGiant.PunchHand; p.lean = -20f; p.legSwing = 16f; p.crouch = -0.06f;
                    break;
                case GiantAction.PunchRecover:
                {
                    float k = Mathf.SmoothStep(0f, 1f, at / config.punchRecover);
                    p.frontHand = Vector2.Lerp(StoneGiant.PunchHand, p.frontHand, k);
                    p.lean = Mathf.Lerp(-20f, p.lean, k); p.legSwing = Mathf.Lerp(16f, p.legSwing, k); p.crouch = Mathf.Lerp(-0.06f, p.crouch, k);
                    break;
                }
                case GiantAction.Charging:
                {
                    // Concentrating: arms rise over the head, the core brightens (shake grows with the charge).
                    float c = Motor.Charge;
                    float tremble = Mathf.Sin(clock * 50f) * 0.02f * c;
                    p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand, StoneGiant.RaisedHand, Mathf.SmoothStep(0, 1, Mathf.Min(1f, at * 4f))) + new Vector2(tremble, 0);
                    p.backHand = p.frontHand + new Vector2(-0.35f, -0.1f);
                    p.lean = 6f; p.crouch = -0.06f * c + tremble;
                    break;
                }
                case GiantAction.Slam:
                {
                    float k = Mathf.Clamp01(at / 0.08f); k *= k;
                    float rec = Mathf.Clamp01((at - 0.12f) / 0.23f);
                    p.frontHand = Vector2.Lerp(Vector2.Lerp(StoneGiant.RaisedHand, StoneGiant.SlamHand, k), StoneGiant.IdleFrontHand, rec);
                    p.backHand = p.frontHand + new Vector2(-0.3f, 0.05f);
                    p.lean = Mathf.Lerp(Mathf.Lerp(6f, -30f, k), -8f, rec);
                    p.crouch = Mathf.Lerp(-0.3f * k, 0f, rec);
                    break;
                }
                case GiantAction.Climbing:
                    p = ClimbPose(A, dt);
                    break;
                case GiantAction.Ram:
                    p.lean = -32f; p.crouch = -0.12f; p.legSwing = Mathf.Sin(clock * 30f) * 20f;
                    p.frontHand = new Vector2(1.4f, 0.2f); p.backHand = new Vector2(1.2f, 0.0f);
                    break;
                // HeavyLanding: drawn by the landing squash above (it outlasts the control lock).
            }
            if (Motor.Action != GiantAction.Climbing) climbMove = 0f;
            if (Motor.Stomping)
            {
                // Pisotón (pisoton.md § 3.9): its own pose from the windup on. Tucked into the stone like the rest curl
                // (arms wrapped, head down), but airborne and feet first: the legs stay under him, the body is not
                // lowered onto them, and he stretches a little along the fall. Amounts: the anim block of giant-motor.json.
                float crouch = p.crouch;
                CurlInto(ref p, Mathf.Clamp01(A.stompCurl));
                p.crouch = crouch; p.legTuck = A.stompLegTuck; p.legSwing = 0f; p.squash -= A.stompStretch;
                snappy = true; // the whole fall lasts a few frames
            }
            if (Resting || glow > 0.01f || SceneCurl >= 0f || GatherCurl > 0f)
            {
                // Curled into a stone: knees in, arms wrapped, head down (a scene can hold it half way: sitting up).
                float k = SceneCurl >= 0f ? Mathf.SmoothStep(0f, 1f, SceneCurl) : GatherCurl > 0f && !Resting ? Mathf.SmoothStep(0f, 1f, GatherCurl) : Mathf.SmoothStep(0f, 1f, Resting ? Mathf.Min(1f, restT * 1.6f) : glow);
                CurlInto(ref p, k);
            }
            // Critically damped blend towards the wanted pose: no snaps between states, still fast (~40 ms).
            bool punching = Motor.Action == GiantAction.PunchWindup || Motor.Action == GiantAction.PunchActive;
            float b = 1f - Mathf.Exp(-dt * (punching || snappy ? PunchSharpness : PoseSharpness));
            if (!hasPose) { shown = p; hasPose = true; visualBase = giant.transform.localPosition; }
            shown.lean = Mathf.Lerp(shown.lean, p.lean, b);
            shown.crouch = Mathf.Lerp(shown.crouch, p.crouch, b);
            shown.legSwing = Mathf.Lerp(shown.legSwing, p.legSwing, b);
            shown.legTuck = Mathf.Lerp(shown.legTuck, p.legTuck, b);
            shown.frontHand = Vector2.Lerp(shown.frontHand, p.frontHand, b);
            shown.backHand = Vector2.Lerp(shown.backHand, p.backHand, b);
            shown.frontHandZ = Mathf.Lerp(shown.frontHandZ, p.frontHandZ, b);
            shown.backHandZ = Mathf.Lerp(shown.backHandZ, p.backHandZ, b);
            shown.elbowPole = Vector3.Lerp(shown.elbowPole, p.elbowPole, b);
            shown.turn = Mathf.Lerp(shown.turn, p.turn, 1f - Mathf.Exp(-dt * TurnSharpness)); // the heavy body turns a bit slower
            shown.squash = p.squash; // squash curves are already continuous; smoothing would eat the fast crouch
            giant.transform.localPosition = visualBase + new Vector3(0f, (holdY - SinkDepth) / Mathf.Max(1e-4f, transform.lossyScale.y), 0f);
            giant.Apply(shown);
            // Invulnerable after a hit: the body blinks (hard on/off, reads at the pixel scale).
            bool visible = Invulnerable <= 0f || Mathf.Repeat(Invulnerable * A.hurtBlinkRate, 1f) < 0.5f;
            if (visible != shownVisible)
            {
                shownVisible = visible;
                renderers ??= giant.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers) if (r != null) r.enabled = visible;
            }
        }
        Renderer[] renderers; bool shownVisible = true;

        // Curled into a stone by k (0 as given .. 1 fully curled): knees in, arms wrapped, head down.
        static void CurlInto(ref StoneGiant.GiantPose p, float k)
        {
            p.lean = Mathf.Lerp(p.lean, -48f, k); p.crouch = Mathf.Lerp(p.crouch, -0.55f, k); p.legSwing = Mathf.Lerp(p.legSwing, 0f, k);
            p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(0.55f, -0.95f), k);
            p.backHand = Vector2.Lerp(p.backHand, new Vector2(0.35f, -0.95f), k);
        }

        static StoneGiant.GiantPose Blend(StoneGiant.GiantPose a, StoneGiant.GiantPose b, float t) => new()
        {
            lean = Mathf.Lerp(a.lean, b.lean, t), crouch = Mathf.Lerp(a.crouch, b.crouch, t),
            frontHand = Vector2.Lerp(a.frontHand, b.frontHand, t), backHand = Vector2.Lerp(a.backHand, b.backHand, t),
            legSwing = Mathf.Lerp(a.legSwing, b.legSwing, t), legTuck = Mathf.Lerp(a.legTuck, b.legTuck, t),
            squash = Mathf.Lerp(a.squash, b.squash, t), turn = Mathf.Lerp(a.turn, b.turn, t),
            frontHandZ = Mathf.Lerp(a.frontHandZ, b.frontHandZ, t), backHandZ = Mathf.Lerp(a.backHandZ, b.backHandZ, t),
            elbowPole = Vector3.Lerp(a.elbowPole, b.elbowPole, t),
        };

        /// <summary>
        /// Hand-over-hand climb, hugging the vine: the body turns towards the vine plane (back three-quarters to the
        /// camera) and both hands hold the vine column in front of the chest, either side of its centre (world x from
        /// <see cref="VineCenterQuery"/>), one above the other — never spread sideways. The phase advances with the
        /// distance climbed so the gripping hand stays fixed on the vine: it slides down in body space exactly as fast
        /// as the body rises, while the other lets go and reaches up close to the vine; the knees stay bent into the
        /// vine and the leg under the pulling hand pushes. Still on the vine: both hands above the head, breathing.
        /// </summary>
        StoneGiant.GiantPose ClimbPose(GiantAnimConfig A, float dt)
        {
            Vector2 v = Motor.Velocity;
            float along = Mathf.Abs(v.y) >= Mathf.Abs(v.x) ? v.y : Mathf.Abs(v.x); // down the vine plays it backwards
            float cycle = Mathf.Max(0.2f, A.climbCycle);
            climbPhase += along / cycle * 2f * Mathf.PI * dt;
            climbMove = Mathf.MoveTowards(climbMove, v.sqrMagnitude > 0.09f ? 1f : 0f, dt * 5f);

            float h = climbPhase / Mathf.PI;
            int half = Mathf.FloorToInt(h);
            float f = h - half;
            if (half != lastGripHalf) { if (lastGripHalf != int.MinValue && climbMove > 0.3f) ClimbGrip?.Invoke(); lastGripHalf = half; }

            // The vine's centre in the giant's own (pre-turn) x: the root is mirrored by facing and scaled.
            float s = Mathf.Max(0.1f, visualScale), facing = Motor.Facing == 0 ? 1f : Motor.Facing;
            float vine = 0f;
            if (VineCenterQuery != null && VineCenterQuery(BodyBounds) is float vx)
                vine = Mathf.Clamp((vx - giant.transform.position.x) / (facing * s), -0.8f, 0.8f);
            float spread = A.climbHandSpread / s, depth = A.climbHandDepth, turn = A.climbTurn;
            // Elbows down and away from the vine (behind the hands, never pointing into the vine), a little out to the side.
            Vector3 pole = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad) * 0.9f, -1f, 0.15f);
            float frontSide = 1f, backSide = -1f; // after the turn the near (camera-side) shoulder sits on +x: each hand keeps its own side

            const float Top = 2.2f; // past the arm's reach: the IK straightens the arm fully, hanging from the grip like a climber
            float span = Mathf.Min(0.95f, cycle * 0.5f / s); // model units per half cycle
            float reachE = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f / 0.75f)); // the free hand gets there early, then waits
            float gripY = Top - span * f;
            float reachY = Mathf.Lerp(Top - span, Top, reachE);
            float off = 0.12f * Mathf.Sin(Mathf.PI * reachE); // the free hand comes off the vine a little, towards the chest
            bool frontGrips = (half & 1) == 0;

            var move = StoneGiant.GiantPose.Idle;
            move.turn = turn; move.elbowPole = pole;
            SetHand(ref move, true, turn, vine + frontSide * spread, frontGrips ? gripY : reachY, depth - (frontGrips ? 0f : off));
            SetHand(ref move, false, turn, vine + backSide * spread, frontGrips ? reachY : gripY, depth - (frontGrips ? off : 0f));
            move.crouch = -0.1f - 0.07f * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * f)); // hunched; sag on the new grip, pull through
            move.lean = -10f + 2f * Mathf.Sin(climbPhase); // chest in to the vine, a small sway between grips
            float push = Mathf.Sin(Mathf.PI * f);
            move.legSwing = (frontGrips ? 1f : -1f) * 12f * push; // the leg under the pulling hand steps up and pushes
            move.legTuck = 22f + 8f * push; // knees bent into the vine, feet against it below

            var hang = StoneGiant.GiantPose.Idle;
            float breath = Mathf.Sin(clock * A.hangBreathRate);
            hang.turn = turn; hang.elbowPole = pole;
            SetHand(ref hang, true, turn, vine + frontSide * spread, Top + 0.02f, depth);
            SetHand(ref hang, false, turn, vine + backSide * spread, Top - 0.12f, depth);
            hang.crouch = -0.08f + breath * A.hangBreath; // the body hangs from the fixed hands and breathes
            hang.lean = -8f + breath * 1.2f; hang.legTuck = 20f; hang.legSwing = 5f;
            return Blend(hang, move, Mathf.SmoothStep(0f, 1f, climbMove));
        }

        /// <summary>Puts a hand at a screen-lateral offset <paramref name="lateral"/> (giant-local x, before the turn),
        /// height <paramref name="y"/> and depth <paramref name="depth"/> towards the vine plane.</summary>
        static void SetHand(ref StoneGiant.GiantPose p, bool front, float turn, float lateral, float y, float depth)
        {
            Vector3 hnd = StoneGiant.TurnedHand(turn, lateral, y, depth);
            float shoulderZ = front ? StoneGiant.FrontShoulderZ : -StoneGiant.FrontShoulderZ;
            if (front) { p.frontHand = new Vector2(hnd.x, hnd.y); p.frontHandZ = hnd.z - shoulderZ; }
            else { p.backHand = new Vector2(hnd.x, hnd.y); p.backHandZ = hnd.z - shoulderZ; }
        }
    }
}
