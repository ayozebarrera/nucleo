using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The world page of the map (WorldMap, mirrored by tools/design/mapa_mundo.py) and the progress page data
    /// (MapProgressDef): cells, door fits, the shipped world laid out without overlaps, every power listed.</summary>
    public sealed class WorldMapTests
    {
        static RoomDef Room(string id, string[] grid, int x, int y, params (string door, string to, string toDoor)[] exits)
        {
            var ex = new ExitDef[exits.Length];
            for (int i = 0; i < exits.Length; i++) ex[i] = new ExitDef { door = exits[i].door, to = exits[i].to, toDoor = exits[i].toDoor };
            return new RoomDef { id = id, grid = grid, exits = ex, mapX = x, mapY = y };
        }

        static string[] Grid(int w, int h, char door, int doorRow, bool right)
        {
            var rows = new string[h];
            for (int r = 0; r < h; r++)
            {
                var c = new string('.', w).ToCharArray();
                if (r == doorRow) c[right ? w - 1 : 0] = door;
                rows[r] = new string(c);
            }
            return rows;
        }

        static List<ZoneDef> Shipped()
        {
            var list = new List<ZoneDef>();
            foreach (var f in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json"))
                list.Add(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)));
            return list;
        }

        [Test]
        public void Cells_FromGridSize_AtLeastOne()
        {
            Assert.That(WorldMap.Cells(new RoomDef { grid = Grid(10, 5, '1', 0, true) }), Is.EqualTo(new Vector2Int(1, 1)));
            Assert.That(WorldMap.Cells(new RoomDef { grid = Grid(WorldMap.CellW * 3, WorldMap.CellH * 2, '1', 0, true) }), Is.EqualTo(new Vector2Int(3, 2)));
        }

        [Test]
        public void Classify_SideBySide_Meets_FurtherInLine_IsFar_OffLine_IsSkewed_Behind_IsReversed()
        {
            var a = Room("A", Grid(40, 22, '1', 10, true), 0, 0, ("1", "B", "1"));
            foreach (var (bx, by, want) in new[] { (1, 0, WorldMap.Fit.Meets), (3, 0, WorldMap.Fit.Far), (1, 1, WorldMap.Fit.Skewed), (-1, 0, WorldMap.Fit.Reversed) })
            {
                var b = Room("B", Grid(40, 22, '1', 10, false), bx, by, ("1", "A", "1"));
                var zones = new[] { new ZoneDef { zone = "T", rooms = new[] { a, b } } };
                var links = WorldMap.Links(zones);
                Assert.That(links.Count, Is.EqualTo(1), "each door pair once");
                Assert.That(WorldMap.Classify(a, b, links[0]).fit, Is.EqualTo(want), $"B at {bx},{by}");
            }
        }

        [Test]
        public void DoorCell_TallRoom_UsesTheCellOfTheDoorsHeight()
        {
            var tall = new RoomDef { grid = Grid(20, WorldMap.CellH * 3, '2', WorldMap.CellH * 3 - 2, true) };
            Assert.That(WorldMap.DoorCell(tall, "2", MapLayout.Edge.Right), Is.EqualTo(new Vector2Int(0, 2)));
        }

        [Test]
        public void ShippedWorld_EveryZoneAndRoom_NoOverlaps_NoDoorBehindItsRoom()
        {
            var world = Shipped();
            Assert.That(world.Count, Is.EqualTo(11), "G B P L S M F K R H N");
            Assert.That(WorldMap.Overlaps(world), Is.Empty);
            var byId = WorldMap.Index(world);
            foreach (var l in WorldMap.Links(world))
                Assert.That(WorldMap.Classify(byId[l.a], byId[l.b], l).fit, Is.Not.EqualTo(WorldMap.Fit.Reversed), $"{l.a}.{l.doorA} -> {l.b}");
        }

        // design/mapa/mapa-cuadra.md (2026-12-04): "if there is a drop and I look at the map, the room below has to be
        // that one". Every door pair lines up: a floor/ceiling door has its other end straight below/above it, a side
        // door has its other end at its height; a pair further apart (a loop that does not close) stays in line.
        [Test]
        public void ShippedWorld_EveryDoorPairInLine_DropsStraightBelow_SideDoorsAtTheirHeight()
        {
            var world = Shipped();
            var byId = WorldMap.Index(world);
            foreach (var l in WorldMap.Links(world))
            {
                var fit = WorldMap.Classify(byId[l.a], byId[l.b], l).fit;
                bool drop = l.edge == MapLayout.Edge.Top || l.edge == MapLayout.Edge.Bottom;
                Assert.That(fit, Is.EqualTo(WorldMap.Fit.Meets).Or.EqualTo(WorldMap.Fit.Far),
                    $"{(drop ? "drop" : "side door")} {l.a}.{l.doorA} -> {l.b}.{l.doorB} is {fit}");
            }
        }

        // A pair in line but further apart is drawn as a bar across the gap: no room may sit in that gap, or the bar
        // hides under it and the door seems to lead into the wrong room.
        [Test]
        public void ShippedWorld_ABarAcrossAGap_PassesUnderNoRoom()
        {
            var world = Shipped();
            var byId = WorldMap.Index(world);
            foreach (var l in WorldMap.Links(world))
            {
                var (fit, along) = WorldMap.Classify(byId[l.a], byId[l.b], l);
                if (fit != WorldMap.Fit.Far) continue;
                var (inside, outside) = WorldMap.DoorCells(byId[l.a], l.doorA, l.edge);
                var u = outside - inside;
                for (int k = 0; k < along - 1; k++)
                {
                    var cell = outside + u * k;
                    foreach (var r in byId.Values)
                        if (r.id != l.a && r.id != l.b)
                            Assert.That(WorldMap.Rect(r).Contains(cell), Is.False, $"{l.a}.{l.doorA} -> {l.b}: the bar passes under {r.id}");
                }
            }
        }

        // G7 has two floor holes, one to G6 and one to B12: on a one-cell room both would sit on the same cell and one of
        // the two rooms could not be straight below its hole. The room gets a cell per room its floor leads to.
        [Test]
        public void Cells_TwoFloorHolesToTwoRooms_TwoCellsWide_EachHoleItsOwnCell()
        {
            var g = new string[22];
            for (int r = 0; r < 22; r++) g[r] = r == 21 ? new string('.', 10) + "1" + new string('.', 4) + "2" + new string('.', 24) : new string('.', 40);
            var room = new RoomDef { id = "A", grid = g, exits = new[] { new ExitDef { door = "1", to = "B" }, new ExitDef { door = "2", to = "C" } } };
            Assert.That(WorldMap.Cells(room), Is.EqualTo(new Vector2Int(2, 1)));
            Assert.That(WorldMap.DoorCell(room, "1", MapLayout.Edge.Bottom), Is.EqualTo(new Vector2Int(0, 0)));
            Assert.That(WorldMap.DoorCell(room, "2", MapLayout.Edge.Bottom), Is.EqualTo(new Vector2Int(1, 0)));
            // Two holes to the same room share the cell, as before.
            room.exits[1].to = "B";
            Assert.That(WorldMap.Cells(room), Is.EqualTo(new Vector2Int(1, 1)));
        }

        [Test]
        public void Classify_FloorDoor_StraightBelow_Meets_OneColumnOff_IsSkewed()
        {
            var top = new string[22];
            for (int r = 0; r < 22; r++) top[r] = r == 21 ? new string('.', 19) + "1" + new string('.', 20) : new string('.', 40);
            var bottom = new string[22];
            for (int r = 0; r < 22; r++) bottom[r] = r == 0 ? new string('.', 19) + "1" + new string('.', 20) : new string('.', 40);
            foreach (var (bx, by, want) in new[] { (0, 1, WorldMap.Fit.Meets), (0, 3, WorldMap.Fit.Far), (1, 1, WorldMap.Fit.Skewed) })
            {
                var a = Room("A", top, 0, 0, ("1", "B", "1"));
                var b = Room("B", bottom, bx, by, ("1", "A", "1"));
                var zones = new[] { new ZoneDef { zone = "T", rooms = new[] { a, b } } };
                var links = WorldMap.Links(zones);
                Assert.That(links[0].edge, Is.EqualTo(MapLayout.Edge.Bottom));
                Assert.That(WorldMap.Classify(a, b, links[0]).fit, Is.EqualTo(want), $"B at {bx},{by}");
            }
        }

        [Test]
        public void ShippedColours_EveryZoneHasOne()
        {
            var colors = MapColorsDef.FromJson(File.ReadAllText("Assets/Nucleo/Data/mapa-color.json"));
            foreach (var z in Shipped()) Assert.That(colors.Find(z.zone), Is.Not.Null, z.zone);
        }

        [Test]
        public void ProgressPage_ListsEveryPowerOfTheCatalog_AndAgua()
        {
            var catalog = AbilityCatalog.FromJson(File.ReadAllText("Assets/Nucleo/Data/abilities.json"));
            var page = MapProgressDef.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/mapa-progreso.json"));
            Assert.That(page.Missing(catalog), Is.Empty);
            var rows = page.Rows(catalog);
            Assert.That(rows.Exists(r => r.key == "AGUA" && r.name == "loc:inv.power.AGUA.name"), "AGUA has no relic: its name comes from the page (a loc key)");
            Assert.That(rows.Find(r => r.key == "FUERZA").name, Is.EqualTo("Embestida de piedra"), "names from the catalog");
            foreach (var r in rows) Assert.That(r.how, Is.Not.Empty, r.key);
            // Every power a room gives is on the page (keys of the catalog, and AGUA).
            foreach (var z in Shipped())
                foreach (var room in z.rooms)
                    foreach (var k in room.gives ?? new string[0])
                        if (catalog.IsAbility(k) || k == "AGUA") Assert.That(rows.Exists(r => r.key == k), k);
            Assert.That(page.memories.Length, Is.EqualTo(4));
        }

        [Test]
        public void ProgressPage_EmptyJson_IsEmpty()
        {
            Assert.That(MapProgressDef.FromJson("").Rows(null), Is.Empty);
            Assert.That(MapProgressDef.FromJson(null).Missing(null), Is.Empty);
        }
    }
}
