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

        // roadmap 0ah (R9's pillars): the grip starts only pushing into the wall while airborne and falling.

        [Test]
        public void Grip_JumpingOffTheGroundBesideAWall_NeverGripsWhileRising()
        {
            var w = new WallWorld(Motor()) { x = 0f, y = 0f };
            w.Step(new GiantInput { move = 1f });
            w.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true });
            int frames = 0;
            while (w.m.Velocity.y > 0f && frames++ < 400)
            {
                // a second jump press on the way up, brushing the wall: no wall jump, no slide
                var ev = w.Step(new GiantInput { move = 1f, jumpHeld = true, jumpPressed = frames == 10 });
                Assert.That(w.m.WallSliding, Is.False, "rising along a pillar never grips");
                Assert.That(ev.HasFlag(GiantEvents.WallJumped), Is.False, "no wall jump from a brush on the way up");
            }
            Assert.That(frames, Is.GreaterThan(10));
        }

        [Test]
        public void Grip_StartsOnlyAfterFallingTheGripDelay()
        {
            var c = Cfg();
            var w = new WallWorld(Motor()) { x = 0f, y = 0f };
            w.Step(new GiantInput { move = 1f });
            w.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true });
            float fall = 0f; bool gripped = false;
            for (int i = 0; i < 600 && !gripped && w.y > 0f; i++)
            {
                w.Step(new GiantInput { move = 1f, jumpHeld = true });
                if (w.m.Velocity.y <= 0f) fall += Dt;
                gripped = w.m.WallSliding;
            }
            Assert.That(gripped, Is.True, "falling while pushing in grips");
            Assert.That(fall, Is.GreaterThanOrEqualTo(c.wallClingFall - Dt), "not at the apex of the hop");
        }

        [Test]
        public void Grip_ALightPushIntoTheWall_FallsFreely()
        {
            var c = Cfg();
            var w = new WallWorld(Motor()) { x = 0f, y = 200f };
            for (int i = 0; i < 240; i++) w.Step(new GiantInput { move = c.wallClingPush * 0.8f });
            Assert.That(w.m.WallSliding, Is.False, "brushing the wall with the stick half-tilted");
            Assert.That(w.m.Velocity.y, Is.LessThan(-c.wallSlideSpeed * 2f));
        }

        [Test]
        public void Grip_WallJumpChain_RegripsAtOnceEvenRising()
        {
            var c = Cfg();
            var w = FallingAgainstTheWall();
            Assert.That(w.m.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true }, false, Dt).HasFlag(GiantEvents.WallJumped), Is.True);
            // a narrow shaft: right after the lock the body is on a wall again, still rising; the chain grips there and a
            // jump is a wall jump (a ground jump rising along the same wall would not, see above)
            int lockFrames = Mathf.CeilToInt(c.wallJumpLock / Dt) + 1;
            for (int i = 0; i < lockFrames; i++) w.m.Step(new GiantInput { jumpHeld = true }, false, Dt);
            Assert.That(w.m.Velocity.y, Is.GreaterThan(0f), "still rising");
            w.m.WallDir = -1;
            w.m.Step(new GiantInput { move = -1f, jumpHeld = true }, false, Dt);
            var ev = w.m.Step(new GiantInput { move = -1f, jumpHeld = true, jumpPressed = true }, false, Dt);
            Assert.That(ev.HasFlag(GiantEvents.WallJumped), Is.True, "the chain keeps working while rising");
        }

        /// <summary>Height climbed per second by a wall-to-wall chain in a narrow shaft (roadmap 0y): a point body with
        /// <paramref name="gap"/> m of free travel between two walls, the player pushing towards the wall ahead and
        /// pressing jump as soon as it is touched.</summary>
        static float ShaftClimbRate(GiantMotorConfig c, float gap, float seconds = 3f)
        {
            var m = new GiantMotor(c) { Abilities = GiantAbilities.Purify | GiantAbilities.WallJump };
            float x = 0f, y = 0f, maxY = 0f; int dir = 1; bool chained = false;
            for (float t = 0f; t < seconds; t += Dt)
            {
                bool touching = dir > 0 ? x >= -1e-4f : x <= -gap + 1e-4f;
                m.WallDir = touching ? dir : 0;
                // a jump from the floor beside the wall, then a wall jump each time the golem is on a wall it grips
                bool press = t < Dt * 0.5f || (touching && y > 0.01f && (chained || m.WallSliding));
                var ev = m.Step(new GiantInput { move = dir, jumpPressed = press, jumpHeld = true }, y <= 0f && m.Velocity.y <= 0.01f, Dt);
                if (ev.HasFlag(GiantEvents.WallJumped)) { dir = -dir; chained = true; }
                x += m.Velocity.x * Dt; y += m.Velocity.y * Dt;
                bool bx = false, by = false;
                if (x > 0f) { x = 0f; bx = true; }
                if (x < -gap) { x = -gap; bx = true; }
                if (y < 0f) { y = 0f; by = true; }
                if (bx || by) m.Block(bx, by);
                maxY = Mathf.Max(maxY, y);
            }
            return maxY / seconds;
        }

        [Test]
        public void WallJump_SnapsToItsApex_InItsOwnTime()
        {
            // roadmap 0y: the wall jump's rise has its own, shorter time to apex (a snap off the wall, not a float)
            var c = Cfg();
            var w = FallingAgainstTheWall();
            float y0 = w.y, t = 0f;
            Assert.That(w.Step(new GiantInput { move = 1f, jumpPressed = true, jumpHeld = true }).HasFlag(GiantEvents.WallJumped), Is.True);
            while (w.m.Velocity.y > 0f && t < 2f) { w.Step(new GiantInput { jumpHeld = true }); t += Dt; }
            Assert.That(t, Is.EqualTo(c.wallJumpTimeToApex).Within(2f * Dt));
            Assert.That(t, Is.LessThan(c.timeToApex), "quicker than a floor jump");
            Assert.That(w.y - y0, Is.EqualTo(c.wallJumpHeight).Within(0.15f));
        }

        [Test]
        public void ShaftChain_ClimbsFasterThanTheOldTuning([Values(1.5f, 2f)] float gap)
        {
            // roadmap 0y (2026-12-07, "el salto por la pared es un poco lento"): the old numbers, for the comparison
            var old = Cfg(); old.wallJumpSpeedX = 7f; old.wallJumpHeight = 2.3f; old.wallJumpLock = 0.14f; old.wallJumpTimeToApex = 0f;
            float before = ShaftClimbRate(old, gap), after = ShaftClimbRate(Cfg(), gap);
            TestContext.WriteLine($"shaft gap {gap} m: {before:F2} m/s before, {after:F2} m/s after");
            Assert.That(before, Is.GreaterThan(1f), "the old tuning also climbs (the model works)");
            Assert.That(after, Is.GreaterThan(before * 1.15f), "the chain climbs clearly faster");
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
