using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The embestida as a Hollow-Knight-style dash (roadmap 0o; design/prototipos/movimiento.md): i-frames,
    /// distance and time, the air dash once per airtime, never ending inside a body.</summary>
    public sealed class DashTests
    {
        const float Dt = 1f / 120f;
        const float GolemHalf = 0.65f;       // GiantController.BodySize.x / 2
        const float WidestBody = 3f;         // the widest boss body (m)
        const float GolemWidth = 2.2f;       // the golem's drawn width (m)

        static GiantMotorConfig Config() => new GiantMotorConfig(); // the documented values (= giant-motor.json)
        static GiantInput Ram(float move = 0f) => new GiantInput { ramPressed = true, move = move };

        static GiantMotor Airborne(GiantMotorConfig c)
        {
            var m = new GiantMotor(c);
            m.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, true, Dt);
            for (int i = 0; i < 10; i++) m.Step(new GiantInput { jumpHeld = true }, false, Dt);
            return m;
        }

        [Test]
        public void Dash_StartsAtFullSpeed_OnThePressFrame()
        {
            var c = Config(); var m = new GiantMotor(c);
            var ev = m.Step(Ram(), true, Dt);
            Assert.That(ev.HasFlag(GiantEvents.RamStarted), Is.True);
            Assert.That(m.Velocity.x, Is.EqualTo(c.ramSpeed));
            Assert.That(m.Dodging, Is.True);
        }

        [Test]
        public void Dash_IsInvulnerable_ForTheWholeDashPlusTheGrace()
        {
            var c = Config(); var m = new GiantMotor(c);
            m.Step(Ram(), true, Dt);
            float t = Dt, ended = -1f;
            while (t < 1f)
            {
                var ev = m.Step(default, true, Dt); t += Dt;
                if (ev.HasFlag(GiantEvents.RamEnded)) ended = t;
                if (ended < 0f) Assert.That(m.Dodging, Is.True, $"dodging during the dash at {t:F3}");
                else if (t - ended < c.ramGrace - Dt) Assert.That(m.Dodging, Is.True, $"grace at {t:F3}");
                else if (t - ended > c.ramGrace + Dt) { Assert.That(m.Dodging, Is.False); break; }
            }
            Assert.That(ended, Is.EqualTo(c.ramTime).Within(2 * Dt));
        }

        [Test]
        public void Dash_Distance_IsAboutSixMetres_InAQuarterSecond_AndClearsTheWidestBoss()
        {
            var c = Config(); var m = new GiantMotor(c);
            float x = 0f, t = 0f;
            var ev = m.Step(Ram(), true, Dt);
            x += m.Velocity.x * Dt; t += Dt;
            while (!ev.HasFlag(GiantEvents.RamEnded) && t < 1f) { ev = m.Step(default, true, Dt); if (!ev.HasFlag(GiantEvents.RamEnded)) x += m.Velocity.x * Dt; t += Dt; }
            Assert.That(x, Is.EqualTo(c.RamDistance).Within(c.ramSpeed * Dt * 1.5f));
            Assert.That(c.RamDistance, Is.InRange(5.5f, 7f));
            Assert.That(c.ramTime, Is.LessThanOrEqualTo(0.3f));
            Assert.That(c.RamDistance, Is.GreaterThan(WidestBody + GolemWidth), "clears a 3 m boss with the golem's width");
            Assert.That(m.Velocity.x, Is.EqualTo(c.ramEndSpeed).Within(c.decel * Dt + 1e-3f), "leaves with the tail's end speed (one frame of braking)");
        }

        [Test]
        public void Dash_SpeedEasesDown_OnlyInTheTail()
        {
            var c = Config();
            Assert.That(c.RamSpeedAt(0f), Is.EqualTo(c.ramSpeed));
            Assert.That(c.RamSpeedAt(c.ramTime - c.ramTail), Is.EqualTo(c.ramSpeed));
            Assert.That(c.RamSpeedAt(c.ramTime), Is.EqualTo(c.ramEndSpeed).Within(1e-4f));
            Assert.That(c.RamSpeedAt(c.ramTime - c.ramTail * 0.5f), Is.EqualTo((c.ramSpeed + c.ramEndSpeed) * 0.5f).Within(1e-3f));
        }

        [Test]
        public void AirDash_IsHorizontal_WithoutGravity()
        {
            var c = Config(); var m = Airborne(c);
            m.Step(Ram(1f), false, Dt);
            for (float t = 0f; t < c.ramTime - 2 * Dt; t += Dt)
            {
                Assert.That(m.Action, Is.EqualTo(GiantAction.Ram));
                Assert.That(m.Velocity.y, Is.EqualTo(0f));
                m.Step(default, false, Dt);
            }
        }

        [Test]
        public void AirDash_OncePerAirtime_LandingGivesItBack()
        {
            var c = Config(); var m = Airborne(c);
            Assert.That(m.Step(Ram(1f), false, Dt).HasFlag(GiantEvents.RamStarted), Is.True);
            Assert.That(m.AirRamUsed, Is.True);
            for (float t = 0f; t < c.ramTime + c.ramCooldown + 0.1f; t += Dt) m.Step(default, false, Dt);
            Assert.That(m.Step(Ram(1f), false, Dt).HasFlag(GiantEvents.RamStarted), Is.False, "a second air dash");
            m.Step(default, true, Dt); // lands
            Assert.That(m.AirRamUsed, Is.False);
            m.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, true, Dt);
            for (int i = 0; i < 5; i++) m.Step(new GiantInput { jumpHeld = true }, false, Dt);
            Assert.That(m.Step(Ram(1f), false, Dt).HasFlag(GiantEvents.RamStarted), Is.True, "the next airtime");
        }

        [Test]
        public void GroundDash_OffALedge_KeepsTheAirDash()
        {
            var c = Config(); var m = new GiantMotor(c);
            m.Step(Ram(1f), true, Dt);
            for (float t = 0f; t < c.ramTime + c.ramCooldown + 0.05f; t += Dt) m.Step(default, false, Dt); // ran off the edge
            Assert.That(m.Step(Ram(1f), false, Dt).HasFlag(GiantEvents.RamStarted), Is.True);
        }

        [Test]
        public void AirDash_WallSlide_GivesItBack()
        {
            var c = Config(); var m = Airborne(c);
            m.Abilities |= GiantAbilities.WallJump;
            m.Step(Ram(1f), false, Dt);
            for (float t = 0f; t < c.ramTime + c.ramCooldown + 0.1f; t += Dt) m.Step(default, false, Dt);
            Assert.That(m.AirRamUsed, Is.True);
            m.WallDir = 1;
            for (int i = 0; i < 40 && !m.WallSliding; i++) m.Step(new GiantInput { move = 1f }, false, Dt);
            Assert.That(m.WallSliding, Is.True);
            Assert.That(m.AirRamUsed, Is.False);
        }

        // Dashes the golem from x along +x past a body spanning [left, left + width] (1D), telling the motor each step
        // whether the box overlaps it; returns where the dash ended.
        static float DashPast(GiantMotor m, float x, float left, float width, out bool endedInside, float wallX = float.PositiveInfinity)
        {
            bool Overlap(float px) => px + GolemHalf > left && px - GolemHalf < left + width;
            m.InsideBody = Overlap(x);
            var ev = m.Step(Ram(1f), true, Dt);
            for (int i = 0; i < 240 && !ev.HasFlag(GiantEvents.RamEnded); i++)
            {
                float nx = x + m.Velocity.x * Dt;
                if (nx + GolemHalf > wallX) { nx = wallX - GolemHalf; m.Block(true, false); }
                x = nx;
                m.InsideBody = m.Action == GiantAction.Ram && Overlap(x);
                ev = m.Step(default, true, Dt);
            }
            endedInside = Overlap(x);
            return x;
        }

        [Test]
        public void Dash_NeverEndsInsideABody_ItCarriesThrough()
        {
            var c = Config(); var m = new GiantMotor(c);
            // a nominal dash would stop in the middle of the 3 m body
            float start = 0f, left = c.RamDistance - 1.5f - WidestBody * 0.5f;
            float end = DashPast(m, start, left, WidestBody, out bool inside);
            Assert.That(inside, Is.False, $"ended at {end:F2}, body {left:F2}..{left + WidestBody:F2}");
            Assert.That(end - GolemHalf, Is.GreaterThanOrEqualTo(left + WidestBody - 1e-3f));
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
        }

        [Test]
        public void Dash_InsideABody_AgainstAWall_StillEnds()
        {
            var c = Config(); var m = new GiantMotor(c);
            float left = c.RamDistance - 2f;
            DashPast(m, 0f, left, WidestBody, out bool inside, left + WidestBody - 0.5f); // a wall inside the far side
            Assert.That(inside, Is.True);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free), "the wall holds it: the dash ends, it never sticks");
        }

        [Test]
        public void Dash_InsideABody_IsCapped()
        {
            var c = Config(); var m = new GiantMotor(c);
            // an absurdly wide body: the carry-through stops after ramThroughMax
            float t = 0f;
            m.InsideBody = true;
            var ev = m.Step(Ram(1f), true, Dt);
            while (!ev.HasFlag(GiantEvents.RamEnded) && t < 2f) { m.InsideBody = true; ev = m.Step(default, true, Dt); t += Dt; }
            Assert.That(t, Is.EqualTo(c.ramTime + c.ramThroughMax).Within(2 * Dt));
        }

        [Test]
        public void Dash_CancelsAPunchRecovery()
        {
            var c = Config(); var m = new GiantMotor(c);
            m.Step(new GiantInput { punchPressed = true }, true, Dt);
            int guard = 0;
            while (m.Action != GiantAction.PunchRecover && guard++ < 200) m.Step(default, true, Dt);
            Assert.That(m.Step(Ram(), true, Dt).HasFlag(GiantEvents.RamStarted), Is.True);
        }

        [Test]
        public void Dash_NotWhileReelingFromAHit()
        {
            var c = Config(); var m = new GiantMotor(c);
            m.Knockback(new Vector2(-4f, 5f));
            Assert.That(m.Step(Ram(), false, Dt).HasFlag(GiantEvents.RamStarted), Is.False);
        }
    }
}
