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
        /// <summary>Raised when a ram starts, and when it breaks something.</summary>
        public event Action RamStarted, RamBroke;
        /// <summary>Raw motor events of each step (jump, landing, punch frame...), for sound.</summary>
        public event Action<GiantEvents> Stepped;
        /// <summary>Raised on damage with the remaining invulnerability (s).</summary>
        public event Action<int> Hurt;

        /// <summary>Asks the world whether a body box (world bounds) touches a climbable vine.</summary>
        public Func<Bounds, bool> VineQuery;
        /// <summary>This frame's input (for world interactions such as resting).</summary>
        public GiantInput LastInput { get; private set; }
        /// <summary>While true the giant ignores input (dialogue).</summary>
        public bool InputLocked;
        /// <summary>True while curled up resting; any movement wakes it.</summary>
        public bool Resting { get; private set; }
        /// <summary>Materials that glow through the cracks while resting.</summary>
        public Material[] GlowMaterials;
        float restT, glow;

        /// <summary>Curls up into a stone and rests until the player moves.</summary>
        public void Rest() { Resting = true; restT = 0f; Motor.Velocity = Vector2.zero; }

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
        const float PoseSharpness = 25f, PunchSharpness = 90f;
        static readonly Vector2 PunchBack = new(-0.35f, 0.7f);
        Vector3 lastSafe; bool hasSafe;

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
            var inp = input.Read(Clock != null ? Clock() : clock);
            LastInput = inp;
            if (InputLocked) inp = default;
            if (Resting)
            {
                restT += dt;
                bool wake = restT > 0.8f && (Mathf.Abs(inp.move) > 0.3f || inp.jumpPressed || inp.punchPressed || inp.vertical < -0.5f);
                if (wake) Resting = false;
                inp = default;
            }
            glow = Mathf.MoveTowards(glow, Resting ? 1f : 0f, dt * (Resting ? 1.2f : 2.5f));
            if (GlowMaterials != null) foreach (var m in GlowMaterials) m.SetFloat("_CrackGlow", glow);
            var ev = Motor.Step(inp, IsGrounded(), dt);
            if (!wasInHitstop || Motor.Hitstop <= 0f) MoveBody(Motor.Velocity * dt);

            // Safe ground: grounded with both sides of the body over ground (not hanging off an edge).
            if (Motor.Grounded && OverGround(-BodySize.x * 0.5f) && OverGround(BodySize.x * 0.5f)) { lastSafe = transform.position; hasSafe = true; }
            if (transform.position.y < KillY && hasSafe) { Teleport(lastSafe + Vector3.up * 0.05f); Respawned?.Invoke(); }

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
        }

        Vector3 Center => transform.position + new Vector3(0, BodySize.y * 0.5f, 0);
        Vector3 Half => new(BodySize.x * 0.5f - Skin, BodySize.y * 0.5f - Skin, 1.0f);

        /// <summary>Damage from a source at world x: knockback away from it, brief invulnerability.</summary>
        public bool TakeHit(float fromX, int amount)
        {
            if (Invulnerable > 0f) return false;
            Invulnerable = 1.0f;
            float dir = Mathf.Sign(transform.position.x - fromX); if (dir == 0) dir = -Motor.Facing;
            Motor.Knockback(new Vector2(dir * 6f, 7f));
            Hurt?.Invoke(amount);
            return true;
        }

        bool IsGrounded() =>
            Motor.Velocity.y <= 0.01f && Physics.BoxCast(Center, Half, Vector3.down, out _, Quaternion.identity, 2f * Skin + 0.03f, solid);

        bool OverGround(float dx) =>
            Physics.Raycast(transform.position + new Vector3(dx, 0.3f, 0f), Vector3.down, 0.5f, solid);

        void MoveBody(Vector2 d)
        {
            Vector3 pos = transform.position;
            bool blockedX = false, blockedY = false;
            if (Mathf.Abs(d.x) > 1e-6f)
            {
                var dir = new Vector3(Mathf.Sign(d.x), 0, 0);
                if (Motor.Action == GiantAction.Ram &&
                    Physics.BoxCast(Center, Half, dir, out RaycastHit rh, Quaternion.identity, Mathf.Abs(d.x) + Skin + 0.1f, solid) &&
                    rh.collider.GetComponentInParent<IRammable>() is IRammable r && r.OnRammed(Motor.Facing))
                { RamBroke?.Invoke(); Physics.SyncTransforms(); }
                if (Physics.BoxCast(Center, Half, dir, out RaycastHit hit, Quaternion.identity, Mathf.Abs(d.x) + Skin, solid))
                { d.x = Mathf.Sign(d.x) * Mathf.Max(0f, hit.distance - Skin); blockedX = true; }
                pos.x += d.x;
                transform.position = pos;
            }
            if (Mathf.Abs(d.y) > 1e-6f)
            {
                var dir = new Vector3(0, Mathf.Sign(d.y), 0);
                if (Physics.BoxCast(Center, Half, dir, out RaycastHit hit, Quaternion.identity, Mathf.Abs(d.y) + Skin, solid))
                { d.y = Mathf.Sign(d.y) * Mathf.Max(0f, hit.distance - Skin); blockedY = true; }
                pos.y += d.y;
                transform.position = pos;
            }
            if (blockedX || blockedY) Motor.Block(blockedX, blockedY && d.y >= 0f);
        }

        void DoPunch()
        {
            Vector3 p = giant.PunchPoint;
            var hits = Physics.OverlapBox(p, new Vector3(0.7f, 0.9f, 1.5f), Quaternion.identity, solid);
            bool any = false;
            foreach (var h in hits)
                if (h.GetComponentInParent<IPunchable>() is IPunchable target && target.OnPunched(p, Motor.Facing)) any = true;
            if (any) { Motor.RegisterHit(); PunchConnected?.Invoke(p); }
        }

        // ---------- procedural animation ----------
        void Animate(float dt)
        {
            // Facing: mirror the whole visual in x (the near arm stays on the camera side).
            giant.transform.localScale = new Vector3(Motor.Facing * visualScale, visualScale, visualScale);

            var p = StoneGiant.GiantPose.Idle;
            float speed01 = Mathf.Clamp01(Mathf.Abs(Motor.Velocity.x) / config.maxSpeed);
            if (Motor.Grounded)
            {
                walkPhase += dt * (2.2f + 8.5f * speed01); // cadence follows speed so the feet do not skate
                float sw = Mathf.Sin(walkPhase);
                p.legSwing = sw * 24f * speed01;
                p.crouch = -Mathf.Abs(Mathf.Cos(walkPhase)) * 0.05f * speed01 + Mathf.Sin(clock * 1.6f) * 0.012f;
                p.lean = -8f - 6f * speed01;
                p.frontHand += new Vector2(-sw * 0.35f * speed01, Mathf.Max(0, sw) * 0.15f * speed01);
                p.backHand += new Vector2(sw * 0.35f * speed01, Mathf.Max(0, -sw) * 0.15f * speed01);
            }
            else
            {
                // Airborne: arms up when rising, legs tucked; reaching down when falling.
                float vy = Mathf.Clamp(Motor.Velocity.y / 8f, -1f, 1f);
                p.lean = -4f + vy * 6f;
                p.legSwing = 18f * Mathf.Max(0, vy) - 10f;
                p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand + new Vector2(0.2f, 0.6f), StoneGiant.IdleFrontHand + new Vector2(0.4f, -0.1f), 0.5f - vy * 0.5f);
                p.backHand = p.frontHand + new Vector2(-0.3f, 0.05f);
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
                {
                    float ph = clock * 6f * Mathf.Clamp01(Motor.Velocity.magnitude / 2f);
                    p.lean = 2f; p.crouch = 0f;
                    p.frontHand = new Vector2(0.55f, 1.2f + Mathf.Sin(ph) * 0.35f);
                    p.backHand = new Vector2(0.45f, 1.2f - Mathf.Sin(ph) * 0.35f);
                    p.legSwing = Mathf.Sin(ph) * 14f;
                    break;
                }
                case GiantAction.Ram:
                    p.lean = -32f; p.crouch = -0.12f; p.legSwing = Mathf.Sin(clock * 30f) * 20f;
                    p.frontHand = new Vector2(1.4f, 0.2f); p.backHand = new Vector2(1.2f, 0.0f);
                    break;
                case GiantAction.HeavyLanding:
                {
                    float k = 1f - Mathf.Clamp01(at / 0.16f);
                    p.crouch = -0.28f * k; p.lean = -16f * k - 8f * (1 - k); p.legSwing = 0f;
                    p.frontHand = StoneGiant.IdleFrontHand + new Vector2(0.2f, -0.2f * k);
                    break;
                }
            }
            if (Resting || glow > 0.01f)
            {
                // Curled into a stone: knees in, arms wrapped, head down.
                float k = Mathf.SmoothStep(0f, 1f, Resting ? Mathf.Min(1f, restT * 1.6f) : glow);
                p.lean = Mathf.Lerp(p.lean, -48f, k); p.crouch = Mathf.Lerp(p.crouch, -0.55f, k); p.legSwing = Mathf.Lerp(p.legSwing, 0f, k);
                p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(0.55f, -0.95f), k);
                p.backHand = Vector2.Lerp(p.backHand, new Vector2(0.35f, -0.95f), k);
            }
            // Critically damped blend towards the wanted pose: no snaps between states, still fast (~40 ms).
            bool punching = Motor.Action == GiantAction.PunchWindup || Motor.Action == GiantAction.PunchActive;
            float b = 1f - Mathf.Exp(-dt * (punching ? PunchSharpness : PoseSharpness));
            if (!hasPose) { shown = p; hasPose = true; }
            shown.lean = Mathf.Lerp(shown.lean, p.lean, b);
            shown.crouch = Mathf.Lerp(shown.crouch, p.crouch, b);
            shown.legSwing = Mathf.Lerp(shown.legSwing, p.legSwing, b);
            shown.frontHand = Vector2.Lerp(shown.frontHand, p.frontHand, b);
            shown.backHand = Vector2.Lerp(shown.backHand, p.backHand, b);
            giant.Apply(shown);
        }
    }
}
