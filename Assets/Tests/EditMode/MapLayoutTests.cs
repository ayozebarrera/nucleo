using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The map layout from the real geometry (MapLayout, mirrored by tools/design/mapa_layout.py): joined rooms
    /// come out adjacent with their doors at the same height or column; overlaps are reported.</summary>
    public sealed class MapLayoutTests
    {
        static RoomDef Room(string id, string[] grid, params (string door, string to, string toDoor)[] exits)
        {
            var ex = new ExitDef[exits.Length];
            for (int i = 0; i < exits.Length; i++) ex[i] = new ExitDef { door = exits[i].door, to = exits[i].to, toDoor = exits[i].toDoor };
            return new RoomDef { id = id, grid = grid, exits = ex };
        }

        // A: door 1 on the right edge at rows 2-3. B: door 1 on the left edge at rows 1-2 (one row higher in its room).
        static readonly string[] Left = { "######", "#....#", "#....1", "#....1", "######" };
        static readonly string[] Right = { "#####", "1...#", "1...#", "#####" };
        // C: door 2 in the floor at columns 2-3. D: door 1 in the ceiling at columns 1-2.
        static readonly string[] Upper = { "######", "#....#", "##22##" };
        static readonly string[] Lower = { "#11##", "#...#", "#####" };

        [Test]
        public void RightExit_PlacesTheNeighbourRightAfter_WithTheDoorsAtTheSameHeight()
        {
            var zone = new ZoneDef { zone = "T", rooms = new[] { Room("A", Left, ("1", "B", "1")), Room("B", Right, ("1", "A", "1")) } };
            var pos = MapLayout.Positions(zone);
            Assert.That(pos["A"], Is.EqualTo(Vector2Int.zero));
            Assert.That(pos["B"].x, Is.EqualTo(6 + MapLayout.Gap), "just past A's right edge");
            Assert.That(pos["B"].y + 1, Is.EqualTo(pos["A"].y + 2), "B's door row lines up with A's");
        }

        [Test]
        public void LeftExit_PlacesTheNeighbourToTheLeft()
        {
            var zone = new ZoneDef { zone = "T", rooms = new[] { Room("B", Right, ("1", "A", "1")), Room("A", Left, ("1", "B", "1")) } };
            var pos = MapLayout.Positions(zone);
            Assert.That(pos["A"].x + 6 + MapLayout.Gap, Is.EqualTo(pos["B"].x));
            Assert.That(pos["A"].y + 2, Is.EqualTo(pos["B"].y + 1));
        }

        [Test]
        public void FloorExit_PlacesTheNeighbourBelow_WithTheDoorsInTheSameColumn()
        {
            var zone = new ZoneDef { zone = "T", rooms = new[] { Room("C", Upper, ("2", "D", "1")), Room("D", Lower, ("1", "C", "2")) } };
            var pos = MapLayout.Positions(zone);
            Assert.That(pos["D"].y, Is.EqualTo(3 + MapLayout.Gap));
            Assert.That(pos["D"].x + 1, Is.EqualTo(pos["C"].x + 2));
        }

        [Test]
        public void OtherZoneExits_AreSkipped_AndUnreachedRoomsKeepMapXY()
        {
            var lone = new RoomDef { id = "Z", grid = Right, mapX = 2, mapY = 1 };
            var zone = new ZoneDef { zone = "T", rooms = new[] { Room("A", Left, ("1", "B9", "1")), lone } };
            var pos = MapLayout.Positions(zone);
            Assert.That(pos.ContainsKey("B9"), Is.False);
            Assert.That(pos["Z"], Is.EqualTo(new Vector2Int(Mathf.RoundToInt(2 * MapLayout.UnitX), Mathf.RoundToInt(MapLayout.UnitY))));
        }

        [Test]
        public void Overlaps_AreReported_AndAdjacentRoomsAreNot()
        {
            var zone = new ZoneDef { zone = "T", rooms = new[] { Room("A", Left, ("1", "B", "1")), Room("B", Right), new RoomDef { id = "Z", grid = Right } } };
            var pos = MapLayout.Positions(zone);
            pos["Z"] = new Vector2Int(2, 1); // inside A
            var found = MapLayout.Overlaps(zone, pos);
            Assert.That(found.Contains(("A", "Z")), Is.True);
            Assert.That(found.Contains(("A", "B")), Is.False);
        }

        [Test]
        public void ALoopThatDoesNotClose_YieldsToTheRouteThatFits()
        {
            // A -> D (floor), A -> B (right). C is reached from D (would land on B: the loop does not close) and from B
            // (free space to B's right): the free placement wins and nothing overlaps.
            string[] a = { "######", "#....1", "#....1", "##33##" };
            string[] d = { "##11##", "#....2", "######" };
            string[] b = { "######", "1....2", "1....2", "######" };
            string[] c = { "######", "1....#", "1....#", "#....#", "3....#", "######" };
            var zone = new ZoneDef
            {
                zone = "T",
                rooms = new[]
                {
                    Room("A", a, ("3", "D", "1"), ("1", "B", "1")),
                    Room("D", d, ("2", "C", "3")),
                    Room("B", b, ("2", "C", "1")),
                    Room("C", c),
                },
            };
            var pos = MapLayout.Positions(zone);
            Assert.That(MapLayout.Overlaps(zone, pos), Is.Empty);
            Assert.That(pos["C"], Is.EqualTo(new Vector2Int(14, 0)));
        }

        [Test]
        public void Misaligned_ListsTheDoorPairOfALoopThatDoesNotClose_Once()
        {
            // The loop above, with the way back declared too: D.2 <-> C.3 is the pair the layout could not join.
            string[] a = { "######", "#....1", "#....1", "##33##" };
            string[] d = { "##11##", "#....2", "######" };
            string[] b = { "######", "1....2", "1....2", "######" };
            string[] c = { "######", "1....#", "1....#", "#....#", "3....#", "######" };
            var zone = new ZoneDef
            {
                zone = "T",
                rooms = new[]
                {
                    Room("A", a, ("3", "D", "1"), ("1", "B", "1")),
                    Room("D", d, ("1", "A", "3"), ("2", "C", "3")),
                    Room("B", b, ("1", "A", "1"), ("2", "C", "1")),
                    Room("C", c, ("1", "B", "2"), ("3", "D", "2")),
                },
            };
            var pos = MapLayout.Positions(zone);
            Assert.That(MapLayout.Misaligned(zone, pos), Is.EqualTo(new[] { ("D", "2", "C", "3") }));
        }

        [Test]
        public void Misaligned_IsEmptyWhenEveryDoorMeets_AndSkipsOtherZones()
        {
            var zone = new ZoneDef { zone = "T", rooms = new[] { Room("A", Left, ("1", "B", "1")), Room("B", Right, ("1", "A", "1"), ("9", "Z1", "1")) } };
            Assert.That(MapLayout.Misaligned(zone, MapLayout.Positions(zone)), Is.Empty);
        }
    }
}
