using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The free demo (design/lanzamiento/demo.md): the cut in B1, the doors that keep the player inside the demo, the
    /// demo's data set, its saves in the full game and that the full game (no NUCLEO_DEMO, as in the editor) is unchanged.
    /// </summary>
    public class DemoTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);
        static DemoConfig Cfg => DemoConfig.FromJson(File.ReadAllText(DataPath("Resources/demo.json")));

        static List<(string file, string text, ZoneDef zone)> AllZones() =>
            Directory.GetFiles(DataPath("Zones"), "*.json").OrderBy(p => p)
                .Select(p => { var t = File.ReadAllText(p); return (p, t, JsonUtility.FromJson<ZoneDef>(t)); }).ToList();

        /// <summary>The zones the demo ships, as NucleoBuild.DemoZoneFiles makes them.</summary>
        static List<ZoneDef> DemoZones(DemoConfig c)
        {
            var list = new List<ZoneDef>();
            foreach (var (_, text, z) in AllZones())
            {
                if (Demo.KeepsZone(c, z.zone)) { list.Add(z); continue; }
                var cut = Demo.StripZone(text, c.keepRooms);
                if (cut != null) list.Add(JsonUtility.FromJson<ZoneDef>(cut));
            }
            return list;
        }

        static RoomDef Room(IEnumerable<ZoneDef> zones, string id) => zones.Select(z => z.Find(id)).FirstOrDefault(r => r != null);

        // ------------------------------------------------------------------ the full game is unchanged

        [Test]
        public void Demo_Inactive_WithoutTheDefine()
        {
            Assert.IsFalse(Demo.Active, "the editor and the full game compile without NUCLEO_DEMO");
        }

        [Test]
        public void Achievements_FullGame_KeepsTheWholeList()
        {
            var full = AchievementList.FromJson(File.ReadAllText(DataPath("Resources/logros.json")));
            Assert.AreSame(full, Demo.Achievements(full, Cfg, false));
            Assert.AreEqual(full.achievements.Length, AchievementStore.List.achievements.Length);
        }

        [Test]
        public void DemoExit_FullGame_NeverEnds()
        {
            Assert.IsFalse(Demo.EndsAtExit(false, false), "a missing room keeps the full game's 'to be continued'");
            Assert.IsFalse(Demo.EndsAtExit(true, true), "a shipped room is a normal door in the demo");
            Assert.IsTrue(Demo.EndsAtExit(true, false));
        }

        // ------------------------------------------------------------------ the cut

        [Test]
        public void Cut_IsTheFirstBosqueRoom_ReachedFromG12()
        {
            var c = Cfg;
            var zones = AllZones().Select(z => z.zone).ToList();
            var g12 = Room(zones, "G12");
            Assert.IsTrue(g12.exits.Any(e => e.to == c.cutRoom), "the guardian's lookout drops into the cut room");
            Assert.AreEqual("B", zones.First(z => z.Find(c.cutRoom) != null).zone);
        }

        [Test]
        public void ShouldEnd_OnlyInTheCutRoom_AfterTheTimeOrNearASideWall()
        {
            var c = Cfg;
            const float W = 44f, mid = 21f;
            Assert.IsFalse(Demo.ShouldEnd(c, "G12", 99f, 2f, W), "only the cut room");
            Assert.IsFalse(Demo.ShouldEnd(c, c.cutRoom, 0.5f, mid, W), "landing in the middle: look first");
            Assert.IsTrue(Demo.ShouldEnd(c, c.cutRoom, c.endAfterSeconds, mid, W));
            Assert.IsTrue(Demo.ShouldEnd(c, c.cutRoom, 0.5f, c.endEdgeMargin - 0.1f, W), "walking left");
            Assert.IsTrue(Demo.ShouldEnd(c, c.cutRoom, 0.5f, W - c.endEdgeMargin + 0.1f, W), "walking right");
            Assert.IsFalse(Demo.ShouldEnd(null, c.cutRoom, 99f, mid, W));
        }

        [Test]
        public void Cut_EndsBeforeAnySideDoor_AndNotOnLanding()
        {
            var c = Cfg;
            var b1 = Room(AllZones().Select(z => z.zone), c.cutRoom);
            var g = new RoomGrid(b1.grid);
            foreach (var e in b1.exits)
            {
                char side = g.DoorSide(e.door[0]);
                var r = RoomGrid.Bounds(g.Cells(ch => ch == e.door[0]));
                if (side == 'T') { Assert.AreEqual("G12", e.to, "the only top door is the way back up"); continue; }
                // the golem's feet reach a side door's column only after crossing the margin
                Assert.IsTrue(r.xMax <= c.endEdgeMargin || r.xMin >= g.W - c.endEdgeMargin, $"door {e.door} to {e.to} is inside the margin");
            }
            // the drop from G12 lands in the middle, well away from the margins
            var top = RoomGrid.Bounds(g.Cells(ch => ch == '9'));
            Assert.Greater(top.xMin, c.endEdgeMargin + 2f);
            Assert.Less(top.xMax, g.W - c.endEdgeMargin - 2f);
        }

        // ------------------------------------------------------------------ the doors keep the player inside

        [Test]
        public void StripZone_KeepsOnlyTheCutRoom_Verbatim()
        {
            var c = Cfg;
            var (_, text, full) = AllZones().First(z => z.zone.zone == "B");
            var cut = JsonUtility.FromJson<ZoneDef>(Demo.StripZone(text, c.keepRooms));
            CollectionAssert.AreEqual(new[] { c.cutRoom }, cut.rooms.Select(r => r.id).ToArray());
            Assert.AreEqual(full.zone, cut.zone); Assert.AreEqual(full.biome, cut.biome); Assert.AreEqual(full.name, cut.name);
            Assert.AreEqual(JsonUtility.ToJson(full.Find(c.cutRoom)), JsonUtility.ToJson(cut.rooms[0]), "the room reads exactly as in the full file");
            Assert.IsNull(Demo.StripZone(AllZones().First(z => z.zone.zone == "L").text, c.keepRooms), "a zone with no kept room is left out");
        }

        [Test]
        public void Ships_OnlyPrologueGrietaAndBosque()
        {
            var c = Cfg;
            var shipped = AllZones().Where(z => Demo.Ships(c, z.zone)).Select(z => z.zone.biome).OrderBy(b => b).ToArray();
            CollectionAssert.AreEqual(new[] { "bosque", "grieta", "pueblo" }, shipped);
        }

        [Test]
        public void DemoSet_IsPrologueGrietaAndTheCutRoom()
        {
            var c = Cfg;
            var ids = DemoZones(c).SelectMany(z => z.rooms).Select(r => r.id).ToList();
            var expect = AllZones().Where(z => z.zone.zone is "P" or "G").SelectMany(z => z.zone.rooms).Select(r => r.id).Append(c.cutRoom);
            CollectionAssert.AreEquivalent(expect.ToArray(), ids.ToArray());
            Assert.IsTrue(ids.Contains(c.titleRoom.Split(':')[0]), "the title's backdrop is shipped");
        }

        [Test]
        public void EveryWayOut_IsLockedByAKeyTheDemoNeverGives()
        {
            var c = Cfg;
            var demo = DemoZones(c);
            var shipped = new HashSet<string>(demo.SelectMany(z => z.rooms).Select(r => r.id));
            // every key or state the demo's rooms can give (altars, gifts, the friend's reading of the inscription)
            var keys = new HashSet<string> { "LEER" };
            foreach (var r in demo.SelectMany(z => z.rooms))
            {
                foreach (var k in r.gives ?? Array.Empty<string>()) keys.Add(k);
                foreach (var gift in r.gifts ?? Array.Empty<GiftDef>()) foreach (var k in gift.gives ?? Array.Empty<string>()) keys.Add(k);
            }
            // the world graph's edges (design/mapa/grafo-mundo-c.json): [from, to, [keys], note]
            string graph = File.ReadAllText(Path.Combine(Application.dataPath, "../design/mapa/grafo-mundo-c.json"));
            var edges = Regex.Matches(graph, "\\[\\s*\"(\\w+)\",\\s*\"(\\w+)\",\\s*\\[([^\\]]*)\\]").Cast<Match>()
                .Select(m => (from: m.Groups[1].Value, to: m.Groups[2].Value, need: Regex.Matches(m.Groups[3].Value, "\"([^\"]+)\"").Cast<Match>().Select(x => x.Groups[1].Value).ToArray())).ToList();
            Assert.Greater(edges.Count, 20);
            foreach (var r in demo.SelectMany(z => z.rooms))
            {
                if (r.id == c.cutRoom) continue; // the closing screen ends the demo in there
                foreach (var e in r.exits)
                {
                    if (shipped.Contains(e.to)) continue;
                    var edge = edges.FirstOrDefault(x => (x.from == r.id && x.to == e.to) || (x.from == e.to && x.to == r.id));
                    Assert.IsNotNull(edge.from, $"{r.id} -> {e.to} is not in the world graph");
                    Assert.IsTrue(edge.need.Any(k => !keys.Contains(k)), $"{r.id} -> {e.to} opens with keys the demo gives ({string.Join(",", edge.need)})");
                }
            }
            // and the cut room's own exits only lead back up or out of the demo (the closing screen catches them)
            foreach (var e in Room(demo, c.cutRoom).exits) Assert.IsTrue(e.to == "G12" || !shipped.Contains(e.to), e.to);
        }

        // ------------------------------------------------------------------ saves

        [Test]
        public void DemoRooms_AllExistInTheFullGame()
        {
            var full = AllZones().Select(z => z.zone).ToList();
            foreach (var z in DemoZones(Cfg))
                foreach (var r in z.rooms)
                {
                    var fz = full.FirstOrDefault(f => f.Find(r.id) != null);
                    Assert.IsNotNull(fz, r.id);
                    Assert.AreEqual(z.zone, fz.zone, r.id);
                }
        }

        [Test]
        public void DemoSave_LoadsUnchangedInTheFullGame()
        {
            var s = new GameState { saveRoom = "G12", saveX = 16f, saveY = 3f };
            s.Give("PURIFICAR"); s.Give("LIANAS"); s.Give("ESQUIVE");
            s.SetFlag("G11:boss"); s.SetFlag(Demo.EndFlag); s.Visit("B1");
            string json = s.ToJson();
            var back = GameState.FromJson(json);
            Assert.AreEqual(json, back.ToJson(), "same format: the full game reads the demo's save as it is");
            Assert.IsTrue(back.Flag(Demo.EndFlag)); Assert.IsTrue(back.visited.Contains("B1"));
        }

        [Test]
        public void ImportFiles_CopiesSavesOnlyIntoAnEmptyFullGame_Once()
        {
            var demo = new[] { "nucleo-save-1.json", "nucleo-save-3.json", "logros-perfil.json", "settings.json", "Player.log" };
            CollectionAssert.AreEquivalent(new[] { "nucleo-save-1.json", "nucleo-save-3.json", "logros-perfil.json", "settings.json" },
                Demo.ImportFiles(Array.Empty<string>(), demo));
            CollectionAssert.AreEquivalent(new[] { "logros-perfil.json" },
                Demo.ImportFiles(new[] { "nucleo-save-2.json", "settings.json" }, demo), "the full game's own saves win");
            CollectionAssert.IsEmpty(Demo.ImportFiles(new[] { Demo.ImportMarker }, demo), "once only");
        }

        [Test]
        public void DemoFolder_IsBesideTheFullGames()
        {
            string full = "/Users/x/Library/Application Support/Capua Studios/Heart of Tellur";
            CollectionAssert.Contains(Demo.DemoFolders(full), "/Users/x/Library/Application Support/Capua Studios/Heart of Tellur Demo");
            // macOS names the folder by bundle identifier
            string mac = "/Users/x/Library/Application Support/com.capuastudios.nucleo";
            CollectionAssert.Contains(Demo.DemoFolders(mac), "/Users/x/Library/Application Support/com.capuastudios.nucleo.demo");
            CollectionAssert.DoesNotContain(Demo.DemoFolders(mac), mac);
        }

        // ------------------------------------------------------------------ achievements, music, text

        [Test]
        public void DemoAchievements_ExistAndAreReachable()
        {
            var c = Cfg;
            var full = AchievementList.FromJson(File.ReadAllText(DataPath("Resources/logros.json")));
            var demo = Demo.Achievements(full, c, true);
            Assert.AreEqual(c.achievements.Length, demo.achievements.Length, "every listed id exists in logros.json");
            var shipped = new HashSet<string>(DemoZones(c).SelectMany(z => z.rooms).Select(r => r.id));
            foreach (var a in demo.achievements)
                foreach (var cond in a.all)
                {
                    Assert.AreNotEqual("stat", cond.type, $"{a.id}: a world total counts rooms the demo does not ship");
                    if (cond.type == "flag" && cond.id.EndsWith(":boss")) Assert.IsTrue(shipped.Contains(cond.id.Split(':')[0]), a.id);
                    Assert.IsFalse(cond.type == "flag" && cond.id.StartsWith("fin:"), $"{a.id}: no ending in the demo");
                }
        }

        [Test]
        public void DemoMusic_HasEveryThemeItPlays()
        {
            var c = Cfg;
            foreach (var m in c.music) Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Audio/Music", m + ".wav")), m);
            var mix = AudioMix.FromJson(File.ReadAllText(DataPath("audio-mix.json")));
            Assert.IsTrue(Demo.KeepsMusic(c, mix.titleMusic), "the title's music");
            foreach (var t in new[] { "theme_grieta", "theme_bosque", "prologue_theme" }) Assert.IsTrue(Demo.KeepsMusic(c, t), t);
            Assert.IsFalse(Demo.KeepsMusic(c, "theme_nucleo"));
        }

        [Test]
        public void DemoTexts_InBothLanguages()
        {
            foreach (var lang in new[] { "es", "en" })
            {
                string t = File.ReadAllText(DataPath($"Resources/loc/{lang}.json"));
                foreach (var k in new[] { "ui.demo.mark", "ui.demo.thanks", "ui.demo.out_now", "ui.demo.to_title", "ui.demo.quit" })
                    StringAssert.Contains($"\"{k}\"", t, lang);
            }
        }
    }
}
