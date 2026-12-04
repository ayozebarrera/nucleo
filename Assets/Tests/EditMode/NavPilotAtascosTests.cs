using System;
using Nucleo.Gameplay;
using Nucleo.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The world-walk pilot (Movement/NavPilot.cs; production/qa/recorrido-mundo.md, pasada atascos-dia) on the
    /// three stops of the afternoon walk that were the pilot's: G12 (a jump onto a vine touched it in the air and pressed
    /// jump instead of grabbing), B12 (the wall climb ran without TREPAR) and K5 (a floor seal under the feet was never
    /// read).</summary>
    public sealed class NavPilotAtascosTests
    {
        Vector3 feet;
        bool grounded, touching, holding;
        int wallDir;
        Func<int, int, bool> solid = (x, y) => false;

        NavPilot Pilot(string[] grid, string side, int[] cells, bool trepar = true)
        {
            var leg = new NavPilot.Leg
            {
                room = "R", entry = "1", exit = "2", side = side, zone = "z", w = grid[0].Length, h = grid.Length, grid = grid,
                cells = cells,
            };
            var plan = new NavPilot.Plan { name = "t", zone = "z", legs = new[] { leg } };
            return new NavPilot(plan, () => "R", () => feet, () => grounded, () => touching || holding, () => false,
                (x, y) => solid(x, y))
            { WallDir = () => wallDir, CanWallClimb = () => trepar, Gripping = () => holding };
        }

        // ---------------------------------------------------------------- G12: a vine over a floor gap
        // 12 x 8, row 0 = top: floor row 6 with a gap at cols 5..8, a vine at cols 6..7 from row 1 down through the gap.
        static readonly string[] VineGrid =
        {
            "############",
            "#.....vv...#",
            "#.....vv...#",
            "#.....vv...#",
            "#.....vv...#",
            "1.....vv...2",
            "#####.vv.###",
            "#####9vv9###",
        };

        [Test]
        public void TouchingAVineInTheAir_StepOntoIt_HoldsUpToGrabInsteadOfJumping()
        {
            // the field walks from beside the vine onto it (the validator's grab)
            var p = Pilot(VineGrid, "R", new[] { 5, 5, 6, 5, NavPilot.Walk, 4, 6, 5, 9, 5, NavPilot.Hop, 3 });
            feet = new Vector3(6f, 2.2f); grounded = false; touching = true; holding = false;
            var i = p.Read(0f);
            Assert.AreEqual(1f, i.vertical, "up grabs the vine it touches");
            Assert.IsFalse(i.jumpPressed, "a jump press in the air beside a vine does nothing: no hop");
        }

        [Test]
        public void HoldingAVine_StepAcross_StillHopsOff()
        {
            // on the vine's centre, the field steps off it to the right
            var p = Pilot(VineGrid, "R", new[] { 6, 5, 8, 5, NavPilot.Walk, 3 });
            feet = new Vector3(7f, 2.2f); grounded = false; touching = false; holding = true;
            p.Read(0f);                                    // the hop starts
            var i = p.Read(0.05f);
            Assert.IsTrue(i.jumpPressed, "held, a sideways step off the vine is a small jump");
        }

        [Test]
        public void HoldingAVineOffCentre_StepOntoItsCentre_SlidesWithoutHoppingOff()
        {
            // G12: the grab caught the vine at its left edge (cell 5) and the field's next cell (6) is the vine itself
            var p = Pilot(VineGrid, "R", new[] { 5, 5, 6, 5, NavPilot.Walk, 4, 6, 5, 9, 5, NavPilot.Hop, 3 });
            feet = new Vector3(6.4f, 2.2f); grounded = false; touching = false; holding = true;
            GiantInput i = default;
            for (int k = 0; k < 5; k++) i = p.Read(k * 0.05f);
            Assert.IsFalse(i.jumpHeld, "no jump off the vine it is moving onto");
            Assert.Greater(i.move, 0f, "slides across to the vine's centre");
        }

        [Test]
        public void AJumpOntoAVine_TouchingItInTheAir_GrabsIt()
        {
            // the field jumps 1 row up from the floor edge (3,5) onto the vine (6,4)
            var p = Pilot(VineGrid, "R", new[] { 3, 5, 6, 4, NavPilot.JumpBase + 1, 5, 6, 4, 9, 5, NavPilot.Hop, 3 });
            feet = new Vector3(4f, 2f); grounded = true; touching = false; holding = false;
            p.Read(0f);                                    // the jump starts
            grounded = false;
            feet = new Vector3(5.5f, 3f);
            p.Read(0.3f);                                  // rising, across
            feet = new Vector3(6.6f, 2.5f); touching = true;
            var i = p.Read(0.65f);                         // falling past the vine, touching it
            Assert.AreEqual(1f, i.vertical, "up while touching the vine the jump lands on: the grab");
            StringAssert.StartsWith("salto", p.Status, "touching is not landing: the jump goes on until the vine is held");
        }

        // ---------------------------------------------------------------- B12: no wall climb without TREPAR
        // 10 x 10: a ceiling door (cols 4..7) over a shaft between walls; the body is under it, in the air.
        static readonly string[] ShaftGrid =
        {
            "####2222##",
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

        GiantInput UnderTheDoor(bool trepar, out NavPilot p)
        {
            p = Pilot(ShaftGrid, "T", new[] { 5, 4, 5, 3, NavPilot.Climb, 0 }, trepar);
            feet = new Vector3(6f, 5f); grounded = false; touching = false; holding = false; wallDir = 0;
            return p.Read(0f);
        }

        [Test]
        public void UnderACeilingDoorBesideAWall_WithoutTrepar_DoesNotWallClimb()
        {
            UnderTheDoor(false, out var p);
            StringAssert.DoesNotStartWith("trepa", p.Status);
        }

        [Test]
        public void UnderACeilingDoorBesideAWall_WithTrepar_WallClimbs()
        {
            UnderTheDoor(true, out var p);
            StringAssert.StartsWith("trepa", p.Status);
        }

        // ---------------------------------------------------------------- K5: a floor seal under the feet
        // 10 x 9: standing on row 4 over a seal Q (cols 4..6, row 5) that opens down to a floor door at row 8.
        static readonly string[] SealGrid =
        {
            "##########",
            "1........#",
            "1........#",
            "1........#",
            "1........#",
            "####QQQ###",
            "####...###",
            "####...###",
            "####222###",
        };

        [Test]
        public void StandingOnAFloorSealTheWayGoesThrough_ReadsIt()
        {
            var p = Pilot(SealGrid, "B", new[] { 4, 4, 5, 8, NavPilot.Walk, 1 });
            solid = (x, y) => SealGrid[y][x] == 'Q';
            feet = new Vector3(5.4f, 4f); grounded = true; touching = false; holding = false;
            for (int k = 0; k < 40; k++) p.Read(k * 0.05f);
            Assert.AreEqual('Q', p.Obstacle, "the seal under the feet is what blocks the way");
            var i = p.Read(2.05f);
            Assert.AreEqual(1f, i.vertical, "reads it with up, standing on it");
        }
    }
}
