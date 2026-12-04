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
        /// <summary>World width of the vine column the body box touches (null: none): on a two-cell vine each hand takes
        /// its own strand pair.</summary>
        public Func<Bounds, float?> VineWidthQuery;
        /// <summary>World z of the plane the climbable vines hang in (NaN: unknown). While climbing, the visible body is
        /// moved towards it so the hands close on the strands instead of holding the air in front of them.</summary>
        public float VinePlaneZ = float.NaN;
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
        float climbMove, climbW, climbSag;
        // Hand-over-hand grips (index 0 = front/near hand, 1 = back/far hand): a holding hand keeps a world height on the
        // vine; a reaching hand travels in body space from where it let go (model y) to its next grip.
        readonly float[] gripWorldY = new float[2], reachT = new float[2], reachFrom = new float[2], reachTo = new float[2];
        readonly bool[] reaching = new bool[2];
        bool climbInit;
        float wallW; // TREPAR: how far the visible body has stepped off the wall it slides down (0..1)
        Vector2 climbShift; // visible body moved towards the vine while climbing (model units: lateral, depth)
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
        public void SetAgua(AguaConfig config) { agua = config; swimmer = new Swimmer(config); sink = new WaterSink(config); wake.Configure(config); }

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

            // TREPAR: sliding down a wall, back to it: the back hand claws the rock behind at the wall's face (the body
            // box edge: touching, never sunk in), its elbow bent forward and down, away from the rock; the front hand
            // out for balance; knees up against the wall.
            if (Motor.WallSliding && Motor.Action == GiantAction.Free)
            {
                float wall = -(BodySize.x * 0.5f + A.wallSlideOffset) / Mathf.Max(0.1f, visualScale);
                p.backHand = new Vector2(wall + 0.04f, 0.85f); p.frontHand = new Vector2(0.65f, 0.25f);
                p.elbowPole = new Vector3(0.3f, -1f, -0.4f); p.backElbowPole = new Vector3(0.7f, -1f, 0.35f);
                p.lean = 2f; p.legTuck = 20f; p.legSwing = -10f;
            }
            wallW = Mathf.MoveTowards(wallW, Motor.WallSliding && Motor.Action == GiantAction.Free ? 1f : 0f, dt * 10f);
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
            if (Motor.Action != GiantAction.Climbing) { climbMove = 0f; climbInit = false; }
            climbW = Mathf.MoveTowards(climbW, Motor.Action == GiantAction.Climbing ? 1f : 0f, dt * 8f);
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
            shown.backElbowPole = Vector3.Lerp(shown.backElbowPole, p.backElbowPole, b);
            shown.shrug = Mathf.Lerp(shown.shrug, p.shrug, b);
            shown.turn = Mathf.Lerp(shown.turn, p.turn, 1f - Mathf.Exp(-dt * TurnSharpness)); // the heavy body turns a bit slower
            shown.squash = p.squash; // squash curves are already continuous; smoothing would eat the fast crouch
            float ls = Mathf.Max(1e-4f, transform.lossyScale.y), fs = Motor.Facing == 0 ? 1f : Motor.Facing;
            float vs = Mathf.Max(0.1f, visualScale) / ls;
            // On a vine the visible body steps in towards the vine plane (and centres its shoulders on it); collisions stay.
            float tw = Mathf.SmoothStep(0f, 1f, climbW);
            // Sliding down a wall the hunched back would sink into the rock: the visible body stands off it a little.
            float wallOff = A.wallSlideOffset * fs * Mathf.SmoothStep(0f, 1f, wallW) / ls;
            giant.transform.localPosition = visualBase + new Vector3(climbShift.x * vs * fs * tw + wallOff, (holdY - SinkDepth) / ls, climbShift.y * vs * tw);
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
            elbowPole = Vector3.Lerp(a.elbowPole, b.elbowPole, t), backElbowPole = Vector3.Lerp(a.backElbowPole, b.backElbowPole, t),
            shrug = Mathf.Lerp(a.shrug, b.shrug, t),
        };

        /// <summary>
        /// Hand-over-hand climb, hugging the vine (design/arte/golem-escalada.md): the body turns its back to the camera
        /// towards the vine plane and steps in to it, shoulders centred on the vine. Each hand holds a fixed height on
        /// the vine while the body rises past it (it slides down in body space exactly as fast as the body climbs) and
        /// lets go at about the head to reach above the other hand, off the vine and back on; climbing down mirrors
        /// it. Grips are kept in world space, so stopping leaves both hands where they hold and the heavy body hangs and
        /// breathes under them. Elbows bend down and out to their own side, away from the vine; a shoulder rises with
        /// its hand.
        /// </summary>
        StoneGiant.GiantPose ClimbPose(GiantAnimConfig A, float dt)
        {
            Vector2 v = Motor.Velocity;
            climbMove = Mathf.MoveTowards(climbMove, v.sqrMagnitude > 0.09f ? 1f : 0f, dt * 5f);
            float s = Mathf.Max(0.1f, visualScale), facing = Motor.Facing == 0 ? 1f : Motor.Facing;
            float turn = A.climbTurn, tr = turn * Mathf.Deg2Rad;
            float top = A.climbGripTop, low = Mathf.Min(A.climbGripLow, top - 0.3f), range = top - low;

            // The body's own reference (without this frame's visual shift): feet at model y = -1.5.
            Vector3 root = transform.TransformPoint(visualBase);
            float ToModelY(float worldY) => (worldY - root.y) / s - 1.5f;
            float ToWorldY(float modelY) => root.y + (modelY + 1.5f) * s;

            // Where the vine is, in the giant's own pre-turn x, and where its plane is in depth.
            float vine = 0f;
            if (VineCenterQuery != null && VineCenterQuery(BodyBounds) is float vx)
                vine = Mathf.Clamp((vx - root.x) / (facing * s), -0.8f, 0.8f);
            // Shoulders centred on the vine: their mid point is the shoulders' forward x (about 0.4 with the lean) turned
            // by the yaw.
            float mid = 0.4f * Mathf.Cos(tr);
            climbShift.x = Mathf.Clamp(vine - mid, -0.35f, 0.35f);
            // In depth the hunched body is deep once turned (head and chest about climbChestDepth ahead of the root): it
            // steps in only as far as keeps its chest in front of the strands, and the fists close on the strands' front
            // (no further than climbHandDepth, the arms' comfortable reach).
            float plane = float.IsNaN(VinePlaneZ) ? float.NaN : (VinePlaneZ - root.z) / s;
            climbShift.y = float.IsNaN(plane) ? 0f : Mathf.Clamp(plane - A.climbChestDepth - 0.1f, 0f, 1f);
            float tw = Mathf.SmoothStep(0f, 1f, climbW);
            float vineL = vine - climbShift.x * tw; // the vine relative to the shifted body
            float vineD = float.IsNaN(plane) ? A.climbHandDepth : Mathf.Min(A.climbHandDepth, plane - climbShift.y * tw - 0.12f);

            if (!climbInit)
            {
                // Takes the vine: the near hand high, the far one lower, both already holding.
                climbInit = true;
                gripWorldY[0] = ToWorldY(top - 0.1f); gripWorldY[1] = ToWorldY(top - 0.55f * range);
                reaching[0] = reaching[1] = false;
            }

            float speed = Mathf.Abs(v.y) / s; // model units per second along the vine
            float reachTime = Mathf.Lerp(A.climbReachSlow, A.climbReachFast, Mathf.Clamp01(speed / (config.climbSpeed / s)));
            float[] rel = new float[2];
            for (int h = 0; h < 2; h++)
            {
                if (reaching[h])
                {
                    reachT[h] += dt / Mathf.Max(0.05f, reachTime);
                    if (reachT[h] >= 1f)
                    {
                        reaching[h] = false; gripWorldY[h] = ToWorldY(reachTo[h]);
                        climbSag = 1f; ClimbGrip?.Invoke(); // the weight drops onto the new grip
                    }
                }
                rel[h] = reaching[h] ? 0f : ToModelY(gripWorldY[h]);
            }
            // Let go of the hand that runs out of arm (only one hand travels at a time; the other always holds).
            if (!reaching[0] && !reaching[1])
            {
                if (v.y > 0.05f)
                {
                    int lo = rel[0] <= rel[1] ? 0 : 1;
                    if (rel[lo] < low) { reaching[lo] = true; reachT[lo] = 0f; reachFrom[lo] = rel[lo]; reachTo[lo] = top; }
                }
                else if (v.y < -0.05f)
                {
                    int hi = rel[0] >= rel[1] ? 0 : 1;
                    if (rel[hi] > top) { reaching[hi] = true; reachT[hi] = 0f; reachFrom[hi] = rel[hi]; reachTo[hi] = low + 0.3f * range; }
                }
                else if (climbMove < 0.05f)
                {
                    // Still on the vine: a hand left low (after a climb down) takes a new grip above the head, so the body
                    // hangs from both arms raised, never from a hand at the shoulder.
                    int lo = rel[0] <= rel[1] ? 0 : 1;
                    if (rel[lo] < A.climbHangLow) { reaching[lo] = true; reachT[lo] = 0f; reachFrom[lo] = rel[lo]; reachTo[lo] = top - (lo == 0 ? 0f : 0.2f); }
                }
            }
            climbSag = Mathf.MoveTowards(climbSag, 0f, dt / 0.22f);

            var p = StoneGiant.GiantPose.Idle;
            p.turn = turn; p.shrug = A.climbShrug;
            // Elbows down and out to each arm's own side, a little back towards the camera (never into the vine):
            // screen-lateral/depth directions turned into the body's facing space.
            p.elbowPole = StoneGiant.TurnedHand(turn, 0.55f, -1f, -0.5f);
            p.backElbowPole = StoneGiant.TurnedHand(turn, -0.55f, -1f, -0.5f);
            // One strand pair per cell: on a wide vine each hand holds its own pair (the outer cell centres, at most 0.5 m
            // out), on a single pair both hands hold it, just apart.
            float vineWidth = VineWidthQuery != null && VineWidthQuery(BodyBounds) is float vw ? vw : 1f;
            float spread = Mathf.Max(A.climbHandSpread, Mathf.Min(0.5f, (vineWidth - 1f) * 0.5f)) / s;
            float[] y = new float[2];
            for (int h = 0; h < 2; h++)
            {
                float side = h == 0 ? 1f : -1f, lat = vineL + side * spread, d = vineD - 0.04f;
                if (reaching[h])
                {
                    // Off the vine towards the camera and a little out, then on again above (or below) the other hand.
                    float e = Mathf.SmoothStep(0f, 1f, reachT[h]), arc = Mathf.Sin(Mathf.PI * e);
                    y[h] = Mathf.Lerp(reachFrom[h], reachTo[h], e);
                    d -= A.climbReachOff * arc; lat += side * 0.1f * arc;
                }
                else y[h] = Mathf.Clamp(rel[h], low - 0.3f, top + 0.15f); // past that the grip slides (never a locked arm)
                SetHand(ref p, h == 0, turn, lat, y[h], d);
            }

            float breath = Mathf.Sin(clock * A.hangBreathRate) * (1f - climbMove);
            // The weight hangs from the hands: lower when both are high, pulled in when one is low; a drop on each grip.
            float hang = Mathf.InverseLerp(low, top, Mathf.Max(y[0], y[1]));
            p.crouch = -0.04f - 0.06f * hang - A.climbGripSag * climbSag * climbSag + breath * A.hangBreath;
            p.lean = -7f - 3f * (1f - hang) + breath * 1.2f;
            // Knees a little bent towards the vine; the leg opposite the higher hand steps up (a ladder's contralateral beat).
            float beat = Mathf.Clamp((y[1] - y[0]) / range, -1f, 1f);
            p.legSwing = 12f * beat;
            p.legTuck = 12f + 6f * Mathf.Abs(beat) * climbMove; // shallow: tucked deeper the feet sink into the vine's leaves
            return p;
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
