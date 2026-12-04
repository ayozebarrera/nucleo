using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>A climbable vine's drawn strand never ends in mid-air (VineSpan; lianas-corte, 2026-12-04): unit cases
    /// on small grids, and a lint over every room of every zone.</summary>
    public sealed class VineSpanTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);

        // Column x and the climbable run (lowest 'v' row from the bottom, one past the highest) of the first vine.
        static VineStrandSpan FirstVine(RoomGrid g, out int x)
        {
            for (x = 0; x < g.W; x++)
                for (int y = 0; y < g.H; y++)
                    if (g.At(x, y) == 'v')
                    {
                        int top = y;
                        while (top < g.H && g.At(x, top) == 'v') top++;
                        return VineSpan.Of(g, x, y, top);
                    }
            throw new AssertionException("no vine");
        }

        [Test]
        public void Of_UnderACrust_RunsOnBehindItToTheRockAbove()
        {
            // G1: the vine hangs under a crust floor that purifying removes; the strand must reach the ceiling.
            var g = new RoomGrid(new[]
            {
                "######",
                "#....#",
                "#.DD.#",
                "#.v..#",
                "#.v..#",
                "######",
            });
            var s = FirstVine(g, out _);
            Assert.AreEqual(VineEnd.Rock, s.TopEnd);
            Assert.AreEqual(5f, s.Top);
            Assert.AreEqual(VineEnd.Rock, s.BottomEnd);
            Assert.AreEqual(1f, s.Bottom);
        }

        [Test]
        public void Of_UnderAMechanismBelowADoor_LeavesThroughTheDoor()
        {
            // G2: a mechanism that opens sits between the vine and the door in the roof.
            var g = new RoomGrid(new[]
            {
                "##4##",
                "##M##",
                "#.v.#",
                "#.v.#",
                "#####",
            });
            var s = FirstVine(g, out _);
            Assert.AreEqual(VineEnd.Door, s.TopEnd);
            Assert.Greater(s.Top, g.H);
        }

        [Test]
        public void Of_OneCellOverTheFloor_RestsOnTheFloor()
        {
            // G3: the vine stops a cell over the floor; the strand bridges down to it.
            var g = new RoomGrid(new[]
            {
                "##3##",
                "#.v.#",
                "#.v.#",
                "#...#",
                "#####",
            });
            var s = FirstVine(g, out _);
            Assert.AreEqual(VineEnd.Rock, s.BottomEnd);
            Assert.AreEqual(1f, s.Bottom);
            Assert.AreEqual(VineEnd.Door, s.TopEnd);
        }

        [Test]
        public void Of_HighOverTheFloor_EndsInANaturalTip()
        {
            var g = new RoomGrid(new[]
            {
                "#####",
                "#.v.#",
                "#.v.#",
                "#...#",
                "#...#",
                "#...#",
                "#####",
            });
            var s = FirstVine(g, out _);
            Assert.AreEqual(VineEnd.Tip, s.BottomEnd);
            Assert.AreEqual(4f, s.Bottom);
        }

        [Test]
        public void Of_RisingOutOfAFloorHole_EndsAtTheRim()
        {
            // G8: the climb back up out of a shaft, under a mechanism with the room above it.
            var g = new RoomGrid(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#.M.#",
                "#.v.#",
                "#.2.#",
            });
            var s = FirstVine(g, out _);
            Assert.AreEqual(VineEnd.Door, s.BottomEnd);
            Assert.AreEqual(VineEnd.HoleRim, s.TopEnd);
            Assert.AreEqual(3f, s.Top);
        }

        [Test]
        public void Of_UnderADryRootFloorOfATallRoom_EndsAtTheHolesRim()
        {
            // G3/G4: a vine under a dry-root floor; the room above is tall, so no fake vine stands up through it.
            var g = new RoomGrid(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#...#",
                "#...#",
                "#...#",
                "#.p.#",
                "#.v.#",
                "#####",
            });
            var s = FirstVine(g, out _);
            Assert.AreEqual(VineEnd.HoleRim, s.TopEnd);
            Assert.AreEqual(3f, s.Top);
        }

        /// <summary>Lint over every shipped room: each vine column's strand hangs from rock, a door/edge, the next vine
        /// or a hole's rim, and rests on rock, water, a door/edge or the next vine, or is a free tip out of reach.</summary>
        [Test]
        public void Lint_EveryShippedVine_HangsFromSomethingAndEndsNaturally()
        {
            var bad = new List<string>();
            int count = 0;
            foreach (var file in Directory.GetFiles(DataPath("Zones"), "*.json"))
            {
                var zone = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(file));
                foreach (var room in zone.rooms)
                {
                    var g = new RoomGrid(room.grid);
                    for (int x = 0; x < g.W; x++)
                        for (int y = 0; y < g.H; y++)
                        {
                            if (g.At(x, y) != 'v' || (y > 0 && g.At(x, y - 1) == 'v')) continue;
                            int top = y;
                            while (top < g.H && g.At(x, top) == 'v') top++;
                            var s = VineSpan.Of(g, x, y, top);
                            count++;
                            string where = $"{room.id} col {x} (filas {g.H - top}-{g.H - 1 - y})";
                            bool topOk = s.TopEnd switch
                            {
                                VineEnd.Door => s.Top > g.H,
                                VineEnd.Rock => g.At(x, (int)s.Top) == '#',
                                VineEnd.Vine => g.At(x, (int)s.Top) == 'v',
                                VineEnd.HoleRim => s.Top > top && VineSpan.Removable.IndexOf(g.At(x, (int)s.Top - 1)) >= 0,
                                _ => false,
                            };
                            bool bottomOk = s.BottomEnd switch
                            {
                                VineEnd.Door => s.Bottom < 0f,
                                VineEnd.Rock => g.At(x, (int)s.Bottom - 1) == '#',
                                VineEnd.Vine => g.At(x, (int)s.Bottom - 1) == 'v',
                                VineEnd.Water => s.Bottom < y,
                                VineEnd.Tip => s.Bottom == y && GapBelow(g, x, y) > VineSpan.MaxGroundGap,
                                _ => false,
                            };
                            if (!topOk) bad.Add($"{where}: arriba acaba en {s.TopEnd} y={s.Top}");
                            if (!bottomOk) bad.Add($"{where}: abajo acaba en {s.BottomEnd} y={s.Bottom}");
                        }
                }
            }
            Assert.Greater(count, 20, "the zones have vines");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        // Empty cells under row y of column x before something a strand can rest on.
        static int GapBelow(RoomGrid g, int x, int y)
        {
            int n = 0;
            for (int yy = y - 1; yy >= 0; yy--, n++)
            {
                char c = g.At(x, yy);
                if (c == '#' || c == 'v' || char.IsDigit(c) || WaterCells.IsWater(c) || c == 'w') break;
            }
            return n;
        }
    }
}
