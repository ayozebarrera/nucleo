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

        IGiantInputSource input;
        StoneGiant giant;
        LayerMask solid;
        float walkPhase, clock, lastCharge;
        float visualScale;
        GiantMotorConfig config;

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
            var ev = Motor.Step(input.Read(Clock != null ? Clock() : clock), IsGrounded(), dt);
            if (!wasInHitstop || Motor.Hitstop <= 0f) MoveBody(Motor.Velocity * dt);

            if (ev.HasFlag(GiantEvents.Landed)) Landed?.Invoke(Motor.LastLandingSpeed, ev.HasFlag(GiantEvents.HeavyLanded));
            if (ev.HasFlag(GiantEvents.PunchHitFrame)) DoPunch();
            if (ev.HasFlag(GiantEvents.Purify))
            {
                lastCharge = Motor.Charge;
                Purified?.Invoke(giant.ImpactPoint, Motor.PurifyRadius, Motor.Charge);
            }
            Animate(dt);
        }

        Vector3 Center => transform.position + new Vector3(0, BodySize.y * 0.5f, 0);
        Vector3 Half => new(BodySize.x * 0.5f - Skin, BodySize.y * 0.5f - Skin, 1.0f);

        bool IsGrounded() =>
            Motor.Velocity.y <= 0.01f && Physics.BoxCast(Center, Half, Vector3.down, out _, Quaternion.identity, 2f * Skin + 0.03f, solid);

        void MoveBody(Vector2 d)
        {
            Vector3 pos = transform.position;
            bool blockedX = false, blockedY = false;
            if (Mathf.Abs(d.x) > 1e-6f)
            {
                var dir = new Vector3(Mathf.Sign(d.x), 0, 0);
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
                walkPhase += dt * (2.2f + 5.5f * speed01);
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
                    p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(-0.4f, 0.6f), Mathf.Clamp01(at / 0.12f));
                    p.lean = 4f;
                    break;
                case GiantAction.PunchActive:
                    p.frontHand = StoneGiant.PunchHand; p.lean = -18f; p.legSwing = 14f;
                    break;
                case GiantAction.PunchRecover:
                    p.frontHand = Vector2.Lerp(StoneGiant.PunchHand, p.frontHand, Mathf.Clamp01(at / 0.22f)); p.lean = Mathf.Lerp(-18f, p.lean, at / 0.22f);
                    break;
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
                case GiantAction.HeavyLanding:
                {
                    float k = 1f - Mathf.Clamp01(at / 0.16f);
                    p.crouch = -0.28f * k; p.lean = -16f * k - 8f * (1 - k); p.legSwing = 0f;
                    p.frontHand = StoneGiant.IdleFrontHand + new Vector2(0.2f, -0.2f * k);
                    break;
                }
            }
            giant.Apply(p);
        }
    }
}
