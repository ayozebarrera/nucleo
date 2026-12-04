using Nucleo.Gameplay;
using Nucleo.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The world-walk pilot (Movement/NavPilot.cs; production/qa/recorrido-mundo.md, pasada piloto-r2) climbing
    /// a wall shaft that starts above open floor, as R2's tower foot: the field jumps 2 rows to a cell beside the wall and
    /// climbs from there (salas_lib plays a wall like a vine with TREPAR). The floor jump alone tops out below the wall, so
    /// the pilot hopped in place at the foot; now the jump hands over to the wall climb, leans into the wall and wall-jumps.</summary>
    public sealed class NavPilotWallTests
    {
        // 10 x 10 room, row 0 = top: a shaft (x 4..7) between walls down to row 4, open street rows 5..8, floor row 9.
        static readonly string[] Grid =
        {
            "####....##",
            "####....##",
            "####....##",
            "####....##",
            "####....##",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "##########",
        };
        const float FloorFeet = 1f, BodyCentre = 5f;

        Vector3 feet;
        bool grounded;
        int wallDir;

        NavPilot Pilot()
        {
            // the validator: from the floor (4,8) a jump of 2 rows to (4,6), beside the left wall; then climb it
            var leg = new NavPilot.Leg
            {
                room = "R", entry = "1", exit = "2", side = "T", zone = "z", w = 10, h = 10, grid = Grid,
                cells = new[]
                {
                    4, 8, 4, 6, NavPilot.JumpBase + 2, 9,
                    4, 6, 4, 5, NavPilot.Climb, 6,
                    4, 5, 4, 4, NavPilot.Climb, 5,
                },
            };
            var plan = new NavPilot.Plan { name = "t", zone = "z", legs = new[] { leg } };
            return new NavPilot(plan, () => "R", () => feet, () => grounded, () => false, () => false, (x, y) => false)
            { WallDir = () => wallDir };
        }

        NavPilot Airborne(out GiantInput last)
        {
            var p = Pilot();
            feet = new Vector3(BodyCentre, FloorFeet); grounded = true; wallDir = 0;
            p.Read(0f);                                       // the floor jump starts
            grounded = false;
            feet = new Vector3(BodyCentre, FloorFeet + 1.2f);
            p.Read(0.1f);                                     // rising, the wall still above the body
            feet = new Vector3(BodyCentre, FloorFeet + 2.2f);
            last = p.Read(0.25f);                             // near the apex: the wall is level with the head
            return p;
        }

        [Test]
        public void FloorJumpUnderAWallShaft_LeansIntoTheWallWithoutCuttingTheJump()
        {
            Airborne(out var i);
            Assert.Less(i.move, 0f, "leans into the left wall");
            Assert.IsTrue(i.jumpHeld, "keeps the floor jump held (a release would cut the rise)");
            Assert.IsFalse(i.jumpPressed);
        }

        [Test]
        public void TouchingTheWall_LetsGoThenPressesAFreshWallJump()
        {
            var p = Airborne(out _);
            wallDir = -1;
            var release = p.Read(0.3f);
            Assert.IsFalse(release.jumpHeld, "one frame released after the floor jump");
            var press = p.Read(0.32f);
            Assert.IsTrue(press.jumpPressed, "a fresh press is the wall jump (GiantMotor.StepWall)");
            Assert.Less(press.move, 0f, "pressed into the wall, as the wall jump needs");
        }
    }
}
