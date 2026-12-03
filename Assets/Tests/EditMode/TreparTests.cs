using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>TREPAR, the wall jump (Hollow Knight's mantis claw model; design/mapa/grafo-mundo-c.json "TREPAR"):
    /// wall slide, wall jump up and away, input lock, and climbing a single wall by repeated wall jumps (what the level
    /// validator assumes: walls act as vines).</summary>
    public sealed class TreparTests
    {
        const float Dt = 1f / 120f;
        static GiantMotorConfig Cfg() => new GiantMotorConfig();
        static GiantMotor Motor(bool trepar = true) =>
            new GiantMotor(Cfg()) { Abilities = GiantAbilities.Purify | (trepar ? GiantAbilities.WallJump : 0) };

        /// <summary>A point body beside a wall at x = 0 (on its right) over a floor at y = 0: integrates the motor,
        /// clamps against the wall and the floor like the controller's sweeps do.</summary>
        sealed class WallWorld
        {
            public readonly GiantMotor m; public float x = -0.5f, y;
            public WallWorld(GiantMotor motor) { m = motor; }
            public GiantEvents Step(GiantInput i)
            {
                m.WallDir = x >= -1e-4f ? 1 : 0;
                var ev = m.Step(i, y <= 0f && m.Velocity.y <= 0.01f, Dt);
                x += m.Velocity.x * Dt; y += m.Velocity.y * Dt;
                bool bx = false, by = false;
                if (x > 0f) { x = 0f; bx = true; }
                if (y < 0f) { y = 0f; by = true; }
                if (bx || by) m.Block(bx, false);
                return ev;
            }
        }

        static WallWorld FallingAgainstTheWall(bool trepar = true)
        {
            var w = new WallWorld(Motor(trepar)) { x = 0f, y = 200f };
            for (int i = 0; i < 240; i++) w.Step(new GiantInput { move = 1f });
            return w;
        }

        [Test]
        public void WallSlide_PressingIntoTheWall_CapsTheFallSpeed()
        {
            var w = FallingAgainstTheWall();
            Assert.That(w.m.WallSliding, Is.True);
            Assert.That(w.m.Velocity.y, Is.EqualTo(-Cfg().wallSlideSpeed).Within(1e-3f));
            Assert.That(w.m.Facing, Is.EqualTo(-1), "back to the wall");
        }

        [Test]
        public void WallSlide_WithoutTrepar_FallsFreely()
        {
            var w = FallingAgainstTheWall(false);
            Assert.That(w.m.WallSliding, Is.False);
            Assert.That(w.m.Velocity.y, Is.LessThan(-Cfg().wallSlideSpeed * 2f));
        }

        [Test]
        public void WallSlide_NotPressingIntoTheWall_FallsFreely()
        {
            var w = new WallWorld(Motor()) { x = 0f, y = 200f };
            for (int i = 0; i < 240; i++) w.Step(default);
            Assert.That(w.m.WallSliding, Is.False);
            Assert.That(w.m.Velocity.y, Is.LessThan(-Cfg().wallSlideSpeed * 2f));
        }

        [Test]
        public void WallJump_GoesUpAndAway_AndLocksInputForTheLockTime()
        {
            var c = Cfg();
            var w = FallingAgainstTheWall();
            var ev = w.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true });
            Assert.That(ev.HasFlag(GiantEvents.WallJumped), Is.True);
            Assert.That(w.m.Velocity.x, Is.EqualTo(-c.wallJumpSpeedX).Within(1e-3f));
            Assert.That(w.m.Velocity.y, Is.GreaterThan(c.WallJumpSpeed * 0.9f));
            // Still pressing into the wall: during the lock the push away is kept.
            int lockFrames = Mathf.FloorToInt(c.wallJumpLock / Dt) - 1;
            for (int i = 0; i < lockFrames; i++) w.Step(new GiantInput { move = 1f, jumpHeld = true });
            Assert.That(w.m.Velocity.x, Is.EqualTo(-c.wallJumpSpeedX).Within(1e-3f));
            for (int i = 0; i < 4; i++) w.Step(new GiantInput { move = 1f, jumpHeld = true });
            Assert.That(w.m.Velocity.x, Is.GreaterThan(-c.wallJumpSpeedX), "after the lock the input steers back");
        }

        [Test]
        public void WallJump_WithinWallCoyote_AfterLettingGo_StillWorks()
        {
            var c = Cfg();
            var w = FallingAgainstTheWall();
            w.Step(default); // let go of the wall this frame
            var ev = w.Step(new GiantInput { jumpPressed = true, jumpHeld = true });
            Assert.That(ev.HasFlag(GiantEvents.WallJumped), Is.True);
            var late = FallingAgainstTheWall();
            for (int i = 0; i < Mathf.CeilToInt(c.wallCoyote / Dt) + 2; i++) late.Step(default);
            Assert.That(late.Step(new GiantInput { jumpPressed = true, jumpHeld = true }).HasFlag(GiantEvents.WallJumped), Is.False);
        }

        [Test]
        public void Jump_OnTheGroundBesideAWall_IsANormalJump()
        {
            var w = new WallWorld(Motor()) { x = 0f, y = 0f };
            w.Step(new GiantInput { move = 1f });
            var ev = w.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true });
            Assert.That(ev.HasFlag(GiantEvents.Jumped), Is.True);
            Assert.That(ev.HasFlag(GiantEvents.WallJumped), Is.False);
            Assert.That(w.m.Velocity.x, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void SingleWall_RepeatedWallJumps_ClimbIt()
        {
            // The player holds into the wall and presses jump each time the golem is back on it (the first from the floor).
            var c = Cfg();
            var w = new WallWorld(Motor()) { x = 0f, y = 0f };
            float held = 0f, maxY = 0f; int wallJumps = 0;
            for (float t = 0f; t < 6f; t += Dt)
            {
                bool backOnWall = w.x >= -1e-4f && held <= 0f && (w.y <= 0f || w.m.Velocity.y <= 0f);
                if (backOnWall) held = 0.3f;
                var ev = w.Step(new GiantInput { move = 1f, jumpPressed = backOnWall, jumpHeld = held > 0f });
                if (ev.HasFlag(GiantEvents.WallJumped)) wallJumps++;
                held -= Dt;
                maxY = Mathf.Max(maxY, w.y);
            }
            Assert.That(wallJumps, Is.GreaterThanOrEqualTo(5));
            Assert.That(maxY, Is.GreaterThan(c.jumpHeight * 4f), "each wall jump gains height on the same wall");
        }

        [Test]
        public void Abilities_TreparKey_GivesTheWallJump()
        {
            var s = new GameState();
            Assert.That(s.Abilities.HasFlag(GiantAbilities.WallJump), Is.False);
            s.Give("TREPAR");
            Assert.That(s.Abilities.HasFlag(GiantAbilities.WallJump), Is.True);
        }
    }
}
