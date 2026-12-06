using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Logic tests for <see cref="GiantMotor"/> (design/prototipos/movimiento.md, acceptance criterion 1).</summary>
    public sealed class GiantMotorTests
    {
        const float Dt = 1f / 120f;

        static GiantMotorConfig Config() => new GiantMotorConfig(); // the documented initial values

        static GiantInput Move(float x) => new GiantInput { move = x };

        /// <summary>Runs the motor on flat ground at y = 0 (simple integration) and returns the maximum height reached.</summary>
        static float SimulateJump(GiantMotor m, bool holdJump, float seconds)
        {
            float y = 0f, maxY = 0f;
            bool first = true;
            for (float t = 0; t < seconds; t += Dt)
            {
                bool grounded = y <= 0f;
                var input = new GiantInput { jumpPressed = first, jumpHeld = holdJump || first };
                first = false;
                m.Step(input, grounded, Dt);
                y = System.Math.Max(0f, y + m.Velocity.y * Dt);
                if (y > maxY) maxY = y;
            }
            return maxY;
        }

        [Test]
        public void Walk_ReachesMaxSpeed_InAboutMaxSpeedOverAccel()
        {
            var c = Config();
            var m = new GiantMotor(c);
            float expected = c.maxSpeed / c.accel, t = 0f;
            while (m.Velocity.x < c.maxSpeed - 1e-4f && t < 2f) { m.Step(Move(1f), true, Dt); t += Dt; }
            Assert.That(m.Velocity.x, Is.EqualTo(c.maxSpeed).Within(1e-3f));
            Assert.That(t, Is.EqualTo(expected).Within(2 * Dt));
        }

        [Test]
        public void Walk_ReleasingInput_StopsWithDecel()
        {
            var c = Config();
            var m = new GiantMotor(c);
            for (int i = 0; i < 120; i++) m.Step(Move(1f), true, Dt);
            float t = 0f;
            while (m.Velocity.x > 0f && t < 2f) { m.Step(Move(0f), true, Dt); t += Dt; }
            Assert.That(t, Is.EqualTo(c.maxSpeed / c.decel).Within(2 * Dt));
        }

        [Test]
        public void Walk_TurnsFacing()
        {
            var m = new GiantMotor(Config());
            m.Step(new GiantInput { move = -1f }, true, Dt);
            Assert.That(m.Facing, Is.EqualTo(-1));
        }

        [Test]
        public void Jump_FullHold_ReachesConfiguredHeight()
        {
            var c = Config();
            float h = SimulateJump(new GiantMotor(c), true, 1.5f);
            Assert.That(h, Is.EqualTo(c.jumpHeight).Within(c.jumpHeight * 0.05f));
        }

        [Test]
        public void Jump_ReleasedEarly_IsLower()
        {
            var c = Config();
            float full = SimulateJump(new GiantMotor(c), true, 1.5f);
            float cut = SimulateJump(new GiantMotor(c), false, 1.5f);
            Assert.That(cut, Is.LessThan(full * 0.6f));
        }

        [Test]
        public void Jump_WorksDuringCoyoteTime_NotAfter()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Step(default, true, Dt);                 // standing
            m.Step(default, false, c.coyoteTime * 0.5f); // just walked off a ledge
            var ev = m.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, false, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.True);

            var late = new GiantMotor(c);
            late.Step(default, true, Dt);
            late.Step(default, false, c.coyoteTime + 0.05f);
            ev = late.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, false, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.False);
        }

        [Test]
        public void Jump_PressedJustBeforeLanding_IsBuffered()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Step(default, false, Dt);
            m.Velocity = new UnityEngine.Vector2(0, -5f);
            m.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, false, c.jumpBuffer * 0.5f);
            var ev = m.Step(new GiantInput { jumpHeld = true }, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.True);
        }

        [Test]
        public void Landing_Fast_IsHeavyAndLocksControl()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Step(default, false, Dt);
            m.Velocity = new UnityEngine.Vector2(0, -(c.heavyLandingSpeed + 1f));
            var ev = m.Step(Move(1f), true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.HeavyLanded), Is.True);
            Assert.That(m.Action, Is.EqualTo(GiantAction.HeavyLanding));
            Assert.That(m.Velocity.x, Is.EqualTo(0f));
        }

        [Test]
        public void Punch_GoesThroughPhases_AndFiresHitFrameOnce()
        {
            var c = Config();
            var m = new GiantMotor(c);
            int hits = 0;
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.PunchWindup));
            for (float t = 0; t < c.punchWindup + c.punchActive + c.punchRecover + 0.1f; t += Dt)
                if (m.Step(default, true, Dt).HasFlag(GiantEvents.PunchHitFrame)) hits++;
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
        }

        [Test]
        public void Hitstop_FreezesTheMotor()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Velocity = new UnityEngine.Vector2(2f, 0f);
            m.RegisterHit();
            m.Step(Move(-1f), true, c.hitstop * 0.5f);
            Assert.That(m.Velocity.x, Is.EqualTo(2f));
        }

        [Test]
        public void Charge_FullHold_ReleasesMaxRadius()
        {
            var c = Config();
            var m = new GiantMotor(c);
            var held = new GiantInput { chargeHeld = true };
            for (float t = 0; t < c.chargeTime + 0.2f; t += Dt) m.Step(held, true, Dt);
            Assert.That(m.Charge, Is.EqualTo(1f));
            var ev = m.Step(default, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Purify), Is.True);
            Assert.That(m.PurifyRadius, Is.EqualTo(c.purifyRadiusMax).Within(1e-4f));
        }

        [Test]
        public void Charge_Tap_ReleasesSmallRadius_AndBlocksWalking()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Step(new GiantInput { chargeHeld = true, move = 1f }, true, Dt);
            m.Step(new GiantInput { chargeHeld = true, move = 1f }, true, Dt);
            Assert.That(m.Velocity.x, Is.EqualTo(0f));
            m.Step(default, true, Dt);
            Assert.That(m.PurifyRadius, Is.LessThan(c.purifyRadiusMin + 0.5f));
        }
    }
}

namespace Nucleo.Tests
{
    /// <summary>Climbing, ram and ability gating (design/progresion-y-mapa.md: LIANAS, FUERZA, PURIFICAR).</summary>
    public sealed class GiantMotorAbilityTests
    {
        const float Dt = 1f / 120f;
        static GiantMotorConfig Config() => new GiantMotorConfig();

        [Test]
        public void Climb_WithoutAbility_DoesNotStart()
        {
            var m = new GiantMotor(Config()) { Abilities = GiantAbilities.None, TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
        }

        [Test]
        public void Climb_OnVine_MovesUpWithoutGravity()
        {
            var c = Config();
            var m = new GiantMotor(c) { TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            m.Step(new GiantInput { vertical = 1f }, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Climbing));
            Assert.That(m.Velocity.y, Is.EqualTo(c.climbSpeed).Within(1e-4f));
            m.Step(default, false, 0.5f);
            Assert.That(m.Velocity.y, Is.EqualTo(0f));
        }

        [Test]
        public void Climb_DownPlusJump_LetsGoAndDrops_WithoutRegrabbing()
        {
            var c = Config();
            var m = new GiantMotor(c) { TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            m.Step(new GiantInput { vertical = 1f }, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Climbing));
            var ev = m.Step(new GiantInput { vertical = -1f, jumpPressed = true, jumpHeld = true }, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.False, "a drop, not a jump");
            Assert.That(m.Velocity.y, Is.LessThanOrEqualTo(0f));
            Assert.That(m.Velocity.x, Is.EqualTo(0f));
            // down still held beside the same vine: it does not catch it again at once
            m.Step(new GiantInput { vertical = -1f }, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            for (int i = 0; i < (int)System.Math.Ceiling(c.vineDropRegrab / Dt) + 1; i++) m.Step(new GiantInput { vertical = -1f }, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Climbing), "after the window a held down grabs a vine again");
        }

        [Test]
        public void Climb_JumpWithoutDown_StillJumpsOff()
        {
            var c = Config();
            var m = new GiantMotor(c) { TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            m.Step(new GiantInput { vertical = 1f }, false, Dt);
            var ev = m.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true }, false, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped));
            Assert.That(m.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Climb_LeavingTheTop_HopsUp()
        {
            var c = Config();
            var m = new GiantMotor(c) { TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            m.TouchingVine = false;
            m.Step(new GiantInput { vertical = 1f }, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            Assert.That(m.Velocity.y, Is.GreaterThan(c.climbTopHop * 0.8f));
        }

        [Test]
        public void Climb_LeavingTheTopHoldingUp_TheHopIsNotCutLikeAReleasedJump()
        {
            // B12 (atascos-dia): the hop was flagged as a rising jump, so with the jump button up it was cut on the next
            // step and rose 0.2 m instead of climbTopHop²/2g
            var c = Config();
            var m = new GiantMotor(c) { TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            m.TouchingVine = false;
            float rise = 0f;
            for (int i = 0; i < 120 && (i == 0 || m.Velocity.y > 0f); i++)
            {
                m.Step(new GiantInput { vertical = 1f }, false, Dt);
                rise += System.Math.Max(0f, m.Velocity.y) * Dt;
            }
            float full = c.climbTopHop * c.climbTopHop / (2f * c.Gravity);
            Assert.That(rise, Is.GreaterThan(full * 0.85f));
        }

        [Test]
        public void Climb_JumpPressed_PushesOff()
        {
            var m = new GiantMotor(Config()) { TouchingVine = true };
            m.Step(new GiantInput { vertical = 1f }, true, Dt);
            var ev = m.Step(new GiantInput { jumpPressed = true, jumpHeld = true, move = -1f }, false, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.True);
            Assert.That(m.Velocity.x, Is.LessThan(0f));
        }

        [Test]
        public void Ram_MovesFastForItsDuration_ThenCoolsDown()
        {
            var c = Config();
            var m = new GiantMotor(c);
            var ev = m.Step(new GiantInput { ramPressed = true }, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.RamStarted), Is.True);
            Assert.That(m.Velocity.x, Is.EqualTo(c.ramSpeed));
            for (float t = 0; t < c.ramTime + 0.02f; t += Dt) m.Step(default, true, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            ev = m.Step(new GiantInput { ramPressed = true }, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.RamStarted), Is.False);
        }

        [Test]
        public void Ram_WithoutAbility_DoesNothing()
        {
            var m = new GiantMotor(Config()) { Abilities = GiantAbilities.Purify };
            var ev = m.Step(new GiantInput { ramPressed = true }, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.RamStarted), Is.False);
        }

        [Test]
        public void Charge_WithoutPurify_DoesNotStart()
        {
            var m = new GiantMotor(Config()) { Abilities = GiantAbilities.None };
            m.Step(new GiantInput { chargeHeld = true }, true, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
        }

        [Test]
        public void Knockback_InterruptsCharge()
        {
            var m = new GiantMotor(Config());
            m.Step(new GiantInput { chargeHeld = true }, true, Dt);
            m.Knockback(new UnityEngine.Vector2(-4f, 6f));
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            Assert.That(m.Velocity.y, Is.EqualTo(6f));
        }

        // Combat decision (design/concepto.md, "Decisión de combate"): light, responsive punch and hit reaction.

        static GiantMotor PunchToRecover(GiantMotorConfig c)
        {
            var m = new GiantMotor(c);
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            while (m.Action != GiantAction.PunchRecover) m.Step(default, true, Dt);
            return m;
        }

        [Test]
        public void PunchRecover_JumpPressed_CancelsIntoJumpSameStep()
        {
            var m = PunchToRecover(Config());
            var ev = m.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.True);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
        }

        [Test]
        public void PunchRecover_PunchPressed_ChainsNextPunchAtOnce()
        {
            var m = PunchToRecover(Config());
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.PunchWindup));
        }

        [Test]
        public void PunchActive_PunchPressed_IsBufferedIntoNextPunch()
        {
            var m = new GiantMotor(Config());
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            while (m.Action != GiantAction.PunchActive) m.Step(default, true, Dt);
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            int windups = 0;
            for (int i = 0; i < 40; i++) { m.Step(default, true, Dt); if (m.Action == GiantAction.PunchWindup) { windups++; break; } }
            Assert.That(windups, Is.EqualTo(1));
        }

        [Test]
        public void PunchWindup_MoveHeld_KeepsMovingButKeepsFacing()
        {
            var m = new GiantMotor(Config());
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            m.Step(new GiantInput { move = -1f }, true, Dt);
            Assert.That(m.Velocity.x, Is.LessThan(0f));
            Assert.That(m.Facing, Is.EqualTo(1));
        }

        [Test]
        public void HeavyLanding_JumpPressed_CancelsLock()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Step(default, false, Dt);
            m.Velocity = new UnityEngine.Vector2(0, -(c.heavyLandingSpeed + 1f));
            m.Step(default, true, Dt);
            var ev = m.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.True);
        }

        [Test]
        public void Knockback_DuringHurtStun_IgnoresHorizontalInput()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Knockback(new UnityEngine.Vector2(-c.hurtKnockbackX, c.hurtKnockbackY));
            m.Step(new GiantInput { move = 1f }, false, Dt);
            Assert.That(m.Velocity.x, Is.EqualTo(-c.hurtKnockbackX).Within(1e-4f));
            for (float t = 0; t < c.hurtStun + 0.1f; t += Dt) m.Step(new GiantInput { move = 1f }, false, Dt);
            Assert.That(m.Velocity.x, Is.GreaterThan(-c.hurtKnockbackX));
        }

        /// <summary>Bounce off a living mushroom: reaches bounceHeight even with the jump button released.</summary>
        [Test]
        public void Bounce_WithoutHoldingJump_ReachesBounceHeight()
        {
            var c = Config();
            var m = new GiantMotor(c);
            m.Step(default, true, Dt);
            m.Bounce();
            float y = 0f, maxY = 0f;
            for (float t = 0; t < 2f; t += Dt)
            {
                m.Step(default, y <= 0f && m.Velocity.y <= 0f, Dt);
                y = System.Math.Max(0f, y + m.Velocity.y * Dt);
                if (y > maxY) maxY = y;
            }
            Assert.That(maxY, Is.EqualTo(c.bounceHeight).Within(0.15f));
        }
    }
}
