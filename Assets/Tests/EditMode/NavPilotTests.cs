using Nucleo.Gameplay;
using Nucleo.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The world-walk pilot (Movement/NavPilot.cs; production/qa/recorrido-mundo.md), swimming across at the
    /// surface. M2 (1>2) stopped at (66,3): the field steps down one row then hops across at the float row; the pilot
    /// let go of jump while the body's centre was out of the water and pressed it again when the water took it back, and
    /// a press with the head out is a jump out (Agua.cs Swimmer), so the body hopped in place under the ceiling.</summary>
    public sealed class NavPilotTests
    {
        // 12 x 6 room, row 0 = top: air at row 1, water rows 2-4 (world y 1..4), floor at row 5.
        static readonly string[] Grid =
        {
            "############",
            "#..........#",
            "#~~~~~~~~~~#",
            "#~~~~~~~~~~#",
            "#~~~~~~~~~~#",
            "############",
        };
        // feet with the body's centre at the water line (the float height) and just above it
        const float FloatFeet = 2.85f, OutFeet = 3.0f, DeepFeet = 1.0f;

        Vector3 feet;
        bool inWater;

        NavPilot Pilot()
        {
            // the validator's surface swim: down one row (Climb), then a hop across at the float row
            var leg = new NavPilot.Leg
            {
                room = "R", entry = "1", exit = "2", side = "R", zone = "z", w = 12, h = 6, grid = Grid,
                cells = new[] { 2, 2, 2, 3, NavPilot.Climb, 6, 2, 3, 7, 2, NavPilot.Hop, 5, 7, 2, 8, 2, NavPilot.Walk, 4 },
            };
            var plan = new NavPilot.Plan { name = "t", zone = "z", legs = new[] { leg } };
            return new NavPilot(plan, () => "R", () => feet, () => false, () => false, () => inWater, (x, y) => false);
        }

        [Test]
        public void FloatingWithTheCentreOut_SwimsAcrossWithoutLettingGo()
        {
            var p = Pilot();
            feet = new Vector3(3f, OutFeet); inWater = false;
            var i = p.Read(0.2f);
            Assert.Greater(i.move, 0f, "swims across towards the hop's landing");
            Assert.IsFalse(i.jumpPressed);
        }

        [Test]
        public void BackInTheWaterAtTheSurface_NeverPressesJump()
        {
            var p = Pilot();
            feet = new Vector3(3f, OutFeet); inWater = false;
            p.Read(0.2f);
            feet = new Vector3(3f, FloatFeet); inWater = true;
            for (int k = 0; k < 30; k++)
            {
                var i = p.Read(0.2f + k / 60f);
                Assert.IsFalse(i.jumpPressed, $"frame {k}: a press with the head out jumps out of the water");
                Assert.Greater(i.move, 0f);
            }
        }

        [Test]
        public void RisingFromBelow_KeepsJumpHeldAtTheSurface()
        {
            var p = Pilot();
            feet = new Vector3(3f, DeepFeet); inWater = true;
            Assert.IsTrue(p.Read(0.2f).jumpHeld, "under water it swims up");
            feet = new Vector3(3f, FloatFeet);
            var i = p.Read(0.22f);
            Assert.IsTrue(i.jumpHeld, "held through the surface: the body floats");
            Assert.IsFalse(i.jumpPressed);
        }

        [Test]
        public void HeadOutTest_MatchesTheSwimmersSurfaceCell()
        {
            // the game's surface test: water at feet + body height − 0.2 (GiantController, BodySize.y 2.3)
            Assert.IsTrue(WaterCells.IsWater(Grid[6 - 1 - Mathf.FloorToInt(DeepFeet + 2.1f)][3]));
            Assert.IsFalse(WaterCells.IsWater(Grid[6 - 1 - Mathf.FloorToInt(FloatFeet + 2.1f)][3]));
        }
    }
}
