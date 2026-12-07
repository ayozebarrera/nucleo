using Nucleo.Gameplay;
using Nucleo.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The world-walk pilot (Movement/NavPilot.cs) climbing a 4 m wall shaft from its floor with the real motor
    /// (roadmap 0y): R8's first shaft and R2's tower are this shape. Since roadmap 0ah the first grip only starts pushing
    /// into the wall after 0.1 s of falling and a wall-jump chain re-grips at once, so the pilot must press when the grip
    /// is on (GiantMotor.WallJumpReady), push off, push into the far wall while falling and press again.</summary>
    public sealed class NavPilotShaftTests
    {
        const float Dt = 1f / 120f, Half = 0.65f;
        const int W = 12, H = 24, Left = 4, Right = 8;   // the shaft's free columns are 4..7 (4 m), floor at row 23

        static string[] Grid()
        {
            var g = new string[H];
            for (int y = 0; y < H; y++)
                g[y] = y == H - 1 ? new string('#', W) : "####....####";
            return g;
        }

        static NavPilot.Leg Leg()
        {
            // the validator's field: from the floor cell (4, 22) straight up the wall to the top door
            var cells = new System.Collections.Generic.List<int>();
            for (int y = H - 2; y >= 1; y--) cells.AddRange(new[] { Left, y, Left, y - 1, NavPilot.Climb, y });
            return new NavPilot.Leg { room = "R", entry = "1", exit = "2", side = "T", zone = "z", w = W, h = H, grid = Grid(), cells = cells.ToArray() };
        }

        /// <summary>Height (m) the pilot climbs in <paramref name="seconds"/>: a body 1.3 m wide clamped between the
        /// shaft's walls and on its floor, like the controller's sweeps.</summary>
        static float Climb(bool readyHook, float seconds)
        {
            var m = new GiantMotor(new GiantMotorConfig()) { Abilities = GiantAbilities.Purify | GiantAbilities.WallJump };
            float x = Left + 1f, y = 1f, top = y;
            bool grounded = true;
            var plan = new NavPilot.Plan { name = "t", zone = "z", legs = new[] { Leg() } };
            var pilot = new NavPilot(plan, () => "R", () => new Vector3(x, y), () => grounded, () => false, () => false, (cx, cy) => false)
            {
                WallDir = () => m.WallDir, CanWallClimb = () => true, VelocityY = () => m.Velocity.y,
                WallReady = readyHook ? () => m.WallJumpReady : null,
            };
            for (float t = 0f; t < seconds; t += Dt)
            {
                m.WallDir = x <= Left + Half + 1e-3f ? -1 : x >= Right - Half - 1e-3f ? 1 : 0;
                var i = pilot.Read(t);
                m.Step(i, grounded, Dt);
                x += m.Velocity.x * Dt; y += m.Velocity.y * Dt;
                bool bx = false, by = false;
                if (x < Left + Half) { x = Left + Half; bx = true; }
                if (x > Right - Half) { x = Right - Half; bx = true; }
                if (y < 1f) { y = 1f; by = true; }
                if (bx || by) m.Block(bx, false);
                grounded = y <= 1f + 1e-4f && m.Velocity.y <= 0.01f;
                top = Mathf.Max(top, y);
            }
            return top - 1f;
        }

        /// <summary>R8's first shaft: the field jumps off a cell the body only holds as a wall (airborne, beside the
        /// lintel) to the floor above. In the game that is a wall jump; a field jump pressed in mid-air did nothing, cut
        /// the wall jump's rise and dropped the golem to the shaft foot. With the grip hook the climb goes on.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void FieldJumpFromAnAirborneWallCell_StaysAWallClimb(bool readyHook)
        {
            // 10 x 10, row 0 = top: a shaft (x 4..7) down to row 4 over an open street, floor row 9 (NavPilotWallTests)
            var grid = new[] { "####....##", "####....##", "####....##", "####....##", "####....##",
                               "#........#", "#........#", "#........#", "#........#", "##########" };
            var leg = new NavPilot.Leg
            {
                room = "R", entry = "1", exit = "2", side = "T", zone = "z", w = 10, h = 10, grid = grid,
                cells = new[]
                {
                    4, 8, 4, 6, NavPilot.JumpBase + 2, 9,
                    4, 6, 4, 5, NavPilot.Climb, 8,
                    4, 5, 4, 3, NavPilot.JumpBase + 2, 7,     // off the wall, up to the next cells
                },
            };
            Vector3 feet = new Vector3(5f, 1f); bool grounded = true; int wall = 0;
            var p = new NavPilot(new NavPilot.Plan { name = "t", zone = "z", legs = new[] { leg } }, () => "R", () => feet,
                () => grounded, () => false, () => false, (x, y) => false)
            { WallDir = () => wall, CanWallClimb = () => true, WallReady = readyHook ? () => false : null };
            p.Read(0f);                                                  // the floor jump
            grounded = false; feet = new Vector3(5f, 2.2f); p.Read(0.1f);
            feet = new Vector3(5f, 3.2f); wall = -1; p.Read(0.25f);     // the wall climb takes over (cell 4,6)
            feet = new Vector3(5f, 4.2f); p.Read(0.3f);                 // now on cell (4,5), still airborne
            // without the hook (the old pilot) the wall climb ends there and the field's jump takes over in mid-air
            Assert.That(p.Status.StartsWith("trepa"), Is.EqualTo(readyHook), p.Status);
        }

        [Test]
        public void FourMetreShaft_FromItsFloor_ChainsWallJumpsUpIt()
        {
            float after = Climb(true, 4f);
            TestContext.WriteLine($"4 m shaft, 4 s: {after:F1} m pressing on the grip");
            Assert.That(after, Is.GreaterThan(12f), "a chain of wall jumps, not a hop at the foot");
        }
    }
}
