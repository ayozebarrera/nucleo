using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Free map markers (MapMarkers, economia-y-mejoras.md § 6): anchoring, place/remove, the cursor, saving
    /// (old saves load with none), and the zone names of the world page (MapLabels) beside their own zone on the
    /// shipped world.</summary>
    public sealed class MapMarkersTests
    {
        static Dictionary<string, Rect> Rooms() => new()
        {
            ["A"] = new Rect(0, 0, 40, 20),
            ["B"] = new Rect(50, 0, 20, 20),
        };

        [Test]
        public void Anchor_PinsToTheRoomUnderThePoint_RelativeToItsBox()
        {
            var m = MapMarkers.Anchor(Rooms(), new Vector2(10, 5), 3);
            Assert.AreEqual("A", m.room);
            Assert.AreEqual(0.25f, m.u, 1e-4f);
            Assert.AreEqual(0.25f, m.v, 1e-4f);
            Assert.AreEqual(3, m.glyph);
        }

        [Test]
        public void Anchor_InTheGap_PinsToTheNearestRoom_AndKeepsTheSpot()
        {
            var m = MapMarkers.Anchor(Rooms(), new Vector2(48, 10), 0);
            Assert.AreEqual("B", m.room);
            var p = MapMarkers.Position(m, Rooms()["B"]);
            Assert.AreEqual(48f, p.x, 1e-3f);
            Assert.AreEqual(10f, p.y, 1e-3f);
        }

        [Test]
        public void Anchor_NoRooms_IsNull() => Assert.IsNull(MapMarkers.Anchor(new Dictionary<string, Rect>(), Vector2.zero, 0));

        [Test]
        public void Position_FollowsTheRoomOnTheOtherPage()
        {
            var m = new MapMarker { room = "A", u = 0.5f, v = 0.5f };
            Assert.AreEqual(new Vector2(150, 75), MapMarkers.Position(m, new Rect(100, 50, 100, 50)));
        }

        [Test]
        public void Toggle_PlacesThenRemovesTheMarkerUnderTheCursor()
        {
            var list = new List<MapMarker>();
            Assert.IsTrue(MapMarkers.Toggle(list, Rooms(), new Vector2(10, 10), 1, 6f));
            Assert.AreEqual(1, list.Count);
            Assert.IsTrue(MapMarkers.Toggle(list, Rooms(), new Vector2(30, 10), 2, 6f), "far from the first: a second marker");
            Assert.AreEqual(2, list.Count);
            Assert.IsFalse(MapMarkers.Toggle(list, Rooms(), new Vector2(12, 11), 4, 6f), "near the first: removes it");
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(2, list[0].glyph);
        }

        [Test]
        public void Toggle_KeepsAtMostMax_DroppingTheOldest()
        {
            var list = new List<MapMarker>();
            for (int i = 0; i < MapMarkers.Max; i++) list.Add(new MapMarker { room = "Z", u = i });
            MapMarkers.Toggle(list, Rooms(), new Vector2(10, 10), 0, 6f);
            Assert.AreEqual(MapMarkers.Max, list.Count);
            Assert.AreEqual(1f, list[0].u);
            Assert.AreEqual("A", list[^1].room);
        }

        [Test]
        public void Under_IgnoresMarkersOfRoomsNotDrawn()
        {
            var list = new List<MapMarker> { new() { room = "Z", u = 0, v = 0 } };
            Assert.AreEqual(-1, MapMarkers.Under(list, Rooms(), Vector2.zero, 6f));
        }

        [Test]
        public void Cycle_WrapsBothWays()
        {
            Assert.AreEqual(0, MapMarkers.Cycle(MapMarkers.Glyphs - 1));
            Assert.AreEqual(MapMarkers.Glyphs - 1, MapMarkers.Cycle(0, -1));
        }

        [Test]
        public void Move_StartsSlowSpeedsUp_StaysInside()
        {
            var b = new Rect(0, 0, 100, 100);
            var slow = MapMarkers.Move(new Vector2(50, 50), Vector2.right, 0.1f, 0f, b);
            var fast = MapMarkers.Move(new Vector2(50, 50), Vector2.right, 0.1f, 5f, b);
            Assert.AreEqual(50f + MapMarkers.SpeedStart * 0.1f, slow.x, 1e-3f);
            Assert.AreEqual(50f + MapMarkers.SpeedTop * 0.1f, fast.x, 1e-3f);
            Assert.AreEqual(new Vector2(100, 0), MapMarkers.Move(new Vector2(99, 1), new Vector2(1, -1), 1f, 5f, b));
        }

        [Test]
        public void Parse_ReadsTheCaptureArgument_SkippingBadEntries()
        {
            var l = MapMarkers.Parse("G1:0.5:0.25:2;bad;G3:x:1:0;B2:1.5:-0.2:9");
            Assert.AreEqual(2, l.Count);
            Assert.AreEqual("G1", l[0].room); Assert.AreEqual(0.25f, l[0].v, 1e-5f); Assert.AreEqual(2, l[0].glyph);
            Assert.AreEqual(3, l[1].glyph, "glyph wraps into range");
        }

        [Test]
        public void Save_KeepsMarkers_AndAnOldSaveLoadsWithNone()
        {
            var s = new GameState();
            s.markers.Add(new MapMarker { room = "G4", u = 0.3f, v = 0.7f, glyph = 5 });
            var back = GameState.FromJson(s.ToJson());
            Assert.AreEqual(1, back.markers.Count);
            Assert.AreEqual("G4", back.markers[0].room); Assert.AreEqual(5, back.markers[0].glyph);
            // A save written before markers existed: no "markers" field at all.
            var old = GameState.FromJson("{\"keys\":[\"PURIFICAR\"],\"visited\":[\"G1\",\"G2\"],\"saveRoom\":\"G2\",\"health\":4,\"maxHealth\":5}");
            Assert.IsNotNull(old.markers);
            Assert.AreEqual(0, old.markers.Count);
            Assert.AreEqual("G2", old.saveRoom);
            Assert.IsTrue(old.Has("PURIFICAR"));
        }

        // ---- Zone names on the world page (MapLabels) ----

        static List<ZoneDef> Shipped()
        {
            var list = new List<ZoneDef>();
            foreach (var f in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json"))
                list.Add(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)));
            return list;
        }

        [Test]
        public void Labels_PlacedBesideTheirOwnZone()
        {
            // Two zones side by side: each name beside its own rooms, never over a room.
            var a = new List<Rect> { new(10, 40, 30, 20) };
            var b = new List<Rect> { new(44, 40, 30, 20) };
            var zones = new List<MapLabels.Zone> { new() { size = new Vector2(30, 11), anchors = a }, new() { size = new Vector2(30, 11), anchors = b } };
            var rooms = new List<(int, Rect)> { (0, a[0]), (1, b[0]) };
            var p = MapLabels.Place(zones, rooms, new Rect(0, 0, 200, 120));
            for (int i = 0; i < 2; i++)
            {
                foreach (var (_, r) in rooms) Assert.IsFalse(r.Overlaps(p[i]), $"label {i} over a room");
                var own = (i == 0 ? a : b)[0]; var other = (i == 0 ? b : a)[0];
                Assert.Less(MapLabels.Distance(p[i], own), MapLabels.Distance(p[i], other), $"label {i} nearer its own zone");
            }
            Assert.IsFalse(p[0].Overlaps(p[1]));
        }

        [Test]
        public void Labels_OnTheShippedWorld_AllVisited_SitBesideTheirOwnZone()
        {
            var world = Shipped();
            var b = WorldMap.Bounds(world);
            // The world page's well at the game's 640x360 (MapScreen: panel 16,8 inset 16 / 58 / 26).
            var panel = new Rect(16, 8, 640 - 32, 360 - 32);
            var well = new Rect(panel.x + 16, panel.y + 58, panel.width - 32, panel.height - 58 - 26);
            var (cw, ch, ox, oy) = WorldMap.Layout(b, well);
            var zones = new List<MapLabels.Zone>();
            var rooms = new List<(int, Rect)>();
            var named = world.Where(z => z?.rooms != null && z.rooms.Length > 0).ToList();
            for (int i = 0; i < named.Count; i++)
            {
                var anchors = new List<Rect>();
                foreach (var r in named[i].rooms)
                {
                    var c = WorldMap.Rect(r);
                    var box = new Rect(ox + (c.x - b.x) * cw + 1, oy + (c.y - b.y) * ch + 1, c.width * cw - 2, c.height * ch - 2);
                    anchors.Add(box); rooms.Add((i, box));
                }
                zones.Add(new MapLabels.Zone { size = new Vector2(PixelUi.Measure(named[i].name) + 4, 11), anchors = anchors });
            }
            var inner = new Rect(well.x + 2, well.y + 2, well.width - 4, well.height - 4);
            var p = MapLabels.Place(zones, rooms, inner);
            for (int i = 0; i < named.Count; i++)
            {
                string n = named[i].name;
                Assert.IsTrue(inner.Contains(p[i].min) && inner.Contains(p[i].max), n + " inside the well");
                foreach (var (_, r) in rooms) Assert.IsFalse(r.Overlaps(p[i]), n + " over a room");
                for (int j = 0; j < i; j++) Assert.IsFalse(p[i].Overlaps(p[j]), n + " over " + named[j].name);
                float own = rooms.Where(x => x.Item1 == i).Min(x => MapLabels.Distance(p[i], x.Item2));
                float other = rooms.Where(x => x.Item1 != i).Select(x => MapLabels.Distance(p[i], x.Item2)).DefaultIfEmpty(float.MaxValue).Min();
                Assert.LessOrEqual(own, MapLabels.Gap + 1.01f, n + " right beside its own zone");
                Assert.Less(own, other, n + " nearer its own zone than any other");
            }
        }

        // ---- Credits wrap ----

        [Test]
        public void WrapBalanced_LeavesNoLoneFragment_OnTheShippedCredits()
        {
            var data = CreditsData.FromJson(File.ReadAllText("Assets/Nucleo/Data/creditos.json"));
            foreach (var l in data.lines)
            {
                if (l.kind == "title" || l.kind == "gap" || string.IsNullOrEmpty(l.text) || l.text.StartsWith("loc:")) continue;
                var lines = PixelUi.WrapBalanced(l.text, CreditsScreen.Column);
                Assert.AreEqual(PixelUi.Wrap(l.text, CreditsScreen.Column).Count, lines.Count, "no more lines than the plain wrap");
                Assert.AreEqual(l.text, string.Join(" ", lines), "nothing lost");
                foreach (var w in lines) Assert.LessOrEqual(PixelUi.Measure(w), CreditsScreen.Column);
                if (lines.Count < 2) continue;
                int widest = lines.Max(x => PixelUi.Measure(x));
                foreach (var w in lines) Assert.GreaterOrEqual(PixelUi.Measure(w), widest / 2, $"'{w}' alone in: {l.text}");
            }
        }
    }
}
