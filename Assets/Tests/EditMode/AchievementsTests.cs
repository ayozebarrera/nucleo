using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The achievements (design/sistemas/logros.md): the conditions, the global profile and its counters, the
    /// sensors, and the data file with its texts and icons.</summary>
    public sealed class AchievementsTests
    {
        const string DataPath = "Assets/Nucleo/Data/Resources/logros.json";
        const string SpritesPath = "Assets/Nucleo/Data/Resources/ui-sprites.txt";

        static AchievementCondition Cond(string type, string id = "", int n = 1, params string[] ids) => new() { type = type, id = id, n = n, ids = ids };
        static AchievementDef Def(string id, params AchievementCondition[] all) => new() { id = id, icon = "ach_libre", all = all };
        static AchievementContext Ctx(GameState s, AchievementProfile p = null, AchievementWorld w = null) => new(s, p ?? new AchievementProfile(), w);

        // A small world: two map rooms (one a boss, one with a rest altar), a prologue room, two memories, three vetas.
        static AchievementWorld SmallWorld()
        {
            var map = new ZoneDef
            {
                zone = "G",
                rooms = new[]
                {
                    new RoomDef { id = "G1", grid = new[] { "#S.#" }, gives = new[] { "FRAGMENTO", HeartStones.Key } },
                    new RoomDef { id = "G2", grid = new[] { "#..#" }, boss = true },
                },
            };
            var village = new ZoneDef { zone = Completion.PrologueZone, rooms = new[] { new RoomDef { id = "P1", grid = new[] { "...." } } } };
            var progress = new MapProgressDef { memories = new[] { new ProgressMemory { key = "MEMORIA_1" }, new ProgressMemory { key = "MEMORIA_2" } } };
            return AchievementWorld.From(new[] { map, village }, progress, 3);
        }

        [Test]
        public void World_CountsRoomsRestsBossesAndCollectibles_FromTheZones()
        {
            var w = SmallWorld();
            CollectionAssert.AreEqual(new[] { "G1", "G2" }, w.rooms); // the village does not count
            CollectionAssert.AreEqual(new[] { "G1" }, w.restRooms);
            CollectionAssert.AreEqual(new[] { "G2" }, w.bosses);
            Assert.AreEqual(2, w.Total("memories"));
            Assert.AreEqual(3, w.Total("vetas"));
            Assert.AreEqual(1, w.Total("fragments"));
            Assert.AreEqual(1, w.Total("heartStones"));
            Assert.AreEqual(0, w.Total("deaths"));
        }

        [Test]
        public void FlagAndKey_HoldOnlyWhenTheSaveHasThem()
        {
            var s = new GameState();
            Assert.IsFalse(Achievements.Met(Cond("flag", "P1:libre"), Ctx(s)));
            Assert.IsFalse(Achievements.Met(Cond("key", "PURIFICAR"), Ctx(s)));
            s.SetFlag("P1:libre"); s.Give("PURIFICAR");
            Assert.IsTrue(Achievements.Met(Cond("flag", "P1:libre"), Ctx(s)));
            Assert.IsTrue(Achievements.Met(Cond("key", "PURIFICAR"), Ctx(s)));
            Assert.IsFalse(Achievements.Met(Cond("flag", "P1:libre"), Ctx(null)), "no save: save conditions fail");
            Assert.IsFalse(Achievements.Met(Cond("nonsense", "P1:libre"), Ctx(s)), "unknown types never hold");
        }

        [Test]
        public void FlagSets_AllAndAny()
        {
            var s = new GameState(); s.SetFlag("a");
            Assert.IsFalse(Achievements.Met(Cond("flags", ids: new[] { "a", "b" }), Ctx(s)));
            Assert.IsTrue(Achievements.Met(Cond("anyFlag", ids: new[] { "a", "b" }), Ctx(s)));
            s.SetFlag("b");
            Assert.IsTrue(Achievements.Met(Cond("flags", ids: new[] { "a", "b" }), Ctx(s)));
            Assert.IsFalse(Achievements.Met(Cond("flags"), Ctx(s)), "an empty set never holds");
        }

        [Test]
        public void Counter_IsGlobal_AndNeedsItsNumber()
        {
            var p = new AchievementProfile();
            var c = Cond("counter", "muertes", 20);
            p.Add("muertes", 19);
            Assert.IsFalse(Achievements.Met(c, Ctx(null, p)));
            p.Add("muertes");
            Assert.IsTrue(Achievements.Met(c, Ctx(null, p)), "a counter needs no save");
            Assert.IsTrue(Achievements.Met(c, Ctx(new GameState(), p)));
        }

        [Test]
        public void Stat_MinusOneIsEverythingTheWorldHas()
        {
            var w = SmallWorld();
            var s = new GameState();
            var all = Cond("stat", "rooms", -1);
            s.Visit("G1"); s.Visit("P1"); // the village is not on the map
            Assert.IsFalse(Achievements.Met(all, Ctx(s, null, w)));
            s.Visit("G2");
            Assert.IsTrue(Achievements.Met(all, Ctx(s, null, w)));
            Assert.IsFalse(Achievements.Met(all, Ctx(s, null, new AchievementWorld())), "nothing in the world: never earned");

            Assert.IsFalse(Achievements.Met(Cond("stat", "rests", -1), Ctx(s, null, w)));
            s.SetFlag(Achievements.RestFlagPrefix + "G1");
            Assert.IsTrue(Achievements.Met(Cond("stat", "rests", -1), Ctx(s, null, w)));

            s.Give("MEMORIA_1");
            Assert.IsFalse(Achievements.Met(Cond("stat", "memories", -1), Ctx(s, null, w)));
            s.Give("MEMORIA_2");
            Assert.IsTrue(Achievements.Met(Cond("stat", "memories", -1), Ctx(s, null, w)));

            s.ownedVetas.AddRange(new[] { "a", "b", "b" });
            Assert.AreEqual(2, Achievements.Stat("vetas", s, w), "a veta counts once");
            s.SetFlag("G2:boss");
            Assert.AreEqual(1, Achievements.Stat("bosses", s, w));
        }

        [Test]
        public void StatMax_NoDeaths()
        {
            var s = new GameState();
            var c = Cond("statMax", "deaths", 0);
            Assert.IsTrue(Achievements.Met(c, Ctx(s)));
            s.deaths = 1;
            Assert.IsFalse(Achievements.Met(c, Ctx(s)));
            Assert.IsFalse(Achievements.Met(c, Ctx(null)));
        }

        [Test]
        public void Earned_NeedsEveryCondition()
        {
            var a = Def("SIN_MORIR", Cond("flag", "fin:completado"), Cond("flag", Achievements.TrackedFlag), Cond("statMax", "deaths", 0));
            var s = new GameState(); s.SetFlag("fin:completado");
            Assert.IsFalse(Achievements.Earned(a, Ctx(s)), "an old save (no tracked flag) cannot prove no deaths");
            s.SetFlag(Achievements.TrackedFlag);
            Assert.IsTrue(Achievements.Earned(a, Ctx(s)));
            s.deaths = 3;
            Assert.IsFalse(Achievements.Earned(a, Ctx(s)));
            Assert.IsFalse(Achievements.Earned(Def("EMPTY"), Ctx(s)), "no conditions: never");
        }

        [Test]
        public void Evaluate_EarnsOnce_AndFollowsAchievementsThatAskForOthers()
        {
            var list = new AchievementList
            {
                achievements = new[]
                {
                    Def("BOTH", Cond("achievements", ids: new[] { "A", "B" })), // listed first on purpose
                    Def("A", Cond("flag", "fin:sacrificio")),
                    Def("B", Cond("flag", "fin:sobrevive")),
                },
            };
            var p = new AchievementProfile();
            var s = new GameState(); s.SetFlag("fin:sacrificio");
            CollectionAssert.AreEqual(new[] { "A" }, Achievements.Evaluate(list, Ctx(s, p)).ConvertAll(a => a.id));
            Assert.IsEmpty(Achievements.Evaluate(list, Ctx(s, p)), "never twice");
            var other = new GameState(); other.SetFlag("fin:sobrevive"); // the other ending, in another slot
            CollectionAssert.AreEqual(new[] { "B", "BOTH" }, Achievements.Evaluate(list, Ctx(other, p)).ConvertAll(a => a.id));
            Assert.AreEqual(3, Achievements.Count(list, p));
        }

        [Test]
        public void Earned_StaysWhenTheSaveIsGone()
        {
            var list = new AchievementList { achievements = new[] { Def("LIBRE", Cond("flag", "P1:libre")) } };
            var p = new AchievementProfile();
            var s = new GameState(); s.SetFlag("P1:libre");
            Achievements.Evaluate(list, Ctx(s, p));
            Assert.IsEmpty(Achievements.Evaluate(list, Ctx(new GameState(), p)));
            Assert.IsTrue(p.Has("LIBRE"), "the profile keeps it with a fresh save");
        }

        [Test]
        public void Migrate_BringsInWhatTheSlotsHold()
        {
            var list = new AchievementList { achievements = new[] { Def("LIBRE", Cond("flag", "P1:libre")), Def("PURIFICADOR", Cond("key", "PURIFICAR")) } };
            var p = new AchievementProfile();
            var got = new GameState(); got.Give("PURIFICAR");
            Assert.AreEqual(1, Achievements.Migrate(list, p, null, new[] { null, new GameState(), got }));
            Assert.IsTrue(p.Has("PURIFICADOR"));
            Assert.IsFalse(p.Has("LIBRE"));
            Assert.AreEqual(0, Achievements.Migrate(list, p, null, null));
        }

        [Test]
        public void Progress_IsTheCounterOrTheStatAgainstItsNeed()
        {
            var w = SmallWorld();
            var p = new AchievementProfile(); p.Add("muertes", 12);
            Assert.IsTrue(Achievements.Progress(Def("M", Cond("counter", "muertes", 20)), Ctx(null, p, w), out int h, out int n));
            Assert.AreEqual((12, 20), (h, n));
            p.Add("muertes", 100);
            Achievements.Progress(Def("M", Cond("counter", "muertes", 20)), Ctx(null, p, w), out h, out n);
            Assert.AreEqual(20, h, "never past the need");
            var s = new GameState(); s.Visit("G1");
            Assert.IsTrue(Achievements.Progress(Def("MAPA", Cond("stat", "rooms", -1)), Ctx(s, p, w), out h, out n));
            Assert.AreEqual((1, 2), (h, n));
            Assert.IsFalse(Achievements.Progress(Def("ONE", Cond("counter", "muertes", 1)), Ctx(s, p, w), out _, out _), "a single step shows no progress");
            Assert.IsFalse(Achievements.Progress(Def("F", Cond("flag", "x")), Ctx(s, p, w), out _, out _));
        }

        [Test]
        public void Profile_Counters_AddSetClampAndRoundTrip()
        {
            var p = new AchievementProfile();
            Assert.AreEqual(0, p.Count("agua"));
            Assert.AreEqual(1, p.Add("agua"));
            Assert.AreEqual(4, p.Add("agua", 3));
            Assert.AreEqual(0, p.Add("agua", -10), "never below zero");
            p.Add("agua", int.MaxValue); p.Add("agua", 5);
            Assert.AreEqual(int.MaxValue, p.Count("agua"), "never overflows");
            p.Set("romper", 7);
            Assert.AreEqual(7, p.Count("romper"));
            Assert.IsTrue(p.Earn("LIBRE")); Assert.IsFalse(p.Earn("LIBRE"));

            var back = AchievementProfile.FromJson(p.ToJson());
            Assert.AreEqual(7, back.Count("romper"));
            Assert.AreEqual(int.MaxValue, back.Count("agua"));
            Assert.IsTrue(back.Has("LIBRE"));
        }

        [Test]
        public void Profile_FromMissingText_IsEmpty()
        {
            foreach (var text in new[] { null, "", "{}" })
            {
                var p = AchievementProfile.FromJson(text);
                Assert.IsNotNull(p.earned); Assert.IsNotNull(p.counters);
                Assert.AreEqual(0, p.earned.Count);
            }
        }

        [Test]
        public void GameState_Deaths_SaveAndLoad_OldSavesLoadWithNone()
        {
            var s = new GameState { deaths = 4 };
            Assert.AreEqual(4, GameState.FromJson(s.ToJson()).deaths);
            Assert.AreEqual(0, GameState.FromJson("{\"saveRoom\":\"G1\"}").deaths);
        }

        [Test]
        public void WaterEntry_CountsAFall_NotTheBobbing()
        {
            var w = new WaterEntryCounter();
            const float rearm = 1.5f, dt = 0.1f;
            Assert.IsTrue(w.Step(true, dt, rearm), "the first fall counts");
            Assert.IsFalse(w.Step(true, dt, rearm), "staying in is not a new fall");
            Assert.IsFalse(w.Step(false, dt, rearm));
            Assert.IsFalse(w.Step(true, dt, rearm), "out and in at once (surface) is not a fall");
            for (int i = 0; i < 20; i++) w.Step(false, dt, rearm);
            Assert.IsTrue(w.Step(true, dt, rearm), "out long enough: a new fall");
        }

        [Test]
        public void StillTimer_FiresOncePerStreak()
        {
            var t = new StillTimer();
            int fired = 0;
            for (int i = 0; i < 300; i++) if (t.Step(true, 1f, 120f)) fired++;
            Assert.AreEqual(1, fired);
            t.Step(false, 1f, 120f);
            Assert.AreEqual(0f, t.Seconds);
            for (int i = 0; i < 119; i++) Assert.IsFalse(t.Step(true, 1f, 120f));
            Assert.IsTrue(t.Step(true, 1f, 120f));
        }

        [Test]
        public void FlawlessFight_OnlyWithoutAHitSinceEngaged()
        {
            var f = new FlawlessFight();
            Assert.IsFalse(f.Defeated(), "not engaged: not a fight");
            f.Hit(); // a hit before the fight does not count
            f.Engage();
            Assert.IsTrue(f.Defeated());
            f.Engage(); f.Hit();
            Assert.IsFalse(f.Defeated());
            f.Engage(); f.Hit(); f.Engage(); // died and came back: clean again
            Assert.IsTrue(f.Defeated());
        }

        // ------------------------------------------------------------------ the data file

        static AchievementList Data() => AchievementList.FromJson(File.ReadAllText(DataPath));

        [Test]
        public void DataFile_EveryAchievement_HasTextsInBothLanguages_AndAnIcon()
        {
            var list = Data();
            Assert.Greater(list.achievements.Length, 20);
            string sprites = File.ReadAllText(SpritesPath);
            foreach (var lang in new[] { "es", "en" })
            {
                var table = LocTable.ParseFlatJson(File.ReadAllText($"Assets/Nucleo/Data/Resources/loc/{lang}.json"));
                foreach (var a in list.achievements)
                {
                    Assert.IsTrue(table.ContainsKey($"ach.{a.id}.name") && table.ContainsKey($"ach.{a.id}.desc"), $"{lang}: texts of {a.id}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(table[$"ach.{a.id}.name"]), $"{lang}: name of {a.id}");
                }
                foreach (var c in list.categories) Assert.IsTrue(table.ContainsKey("ach.cat." + c), $"{lang}: category {c}");
                foreach (var k in new[] { "ui.achievements.toast", "ui.achievements.hidden.name", "ui.achievements.hidden.desc", "ui.achievements.progress" })
                    Assert.IsTrue(table.ContainsKey(k), $"{lang}: {k}");
            }
            foreach (var a in list.achievements) Assert.IsTrue(sprites.Contains("@ " + a.icon + " ") || sprites.Contains("@ " + a.icon + "\n"), $"icon {a.icon} of {a.id}");
            Assert.IsTrue(sprites.Contains("@ ach_hidden "), "the hidden tile's icon");
        }

        [Test]
        public void DataFile_IdsUnique_CategoriesKnown_ConditionsValid()
        {
            var list = Data();
            var ids = new HashSet<string>();
            foreach (var a in list.achievements)
            {
                Assert.IsTrue(ids.Add(a.id), $"duplicate {a.id}");
                Assert.Contains(a.category, list.categories, $"{a.id}: category");
                Assert.IsNotEmpty(a.all, $"{a.id}: conditions");
                foreach (var c in a.all)
                {
                    Assert.Contains(c.type, Achievements.Types, $"{a.id}: type {c.type}");
                    if (c.type == "counter") Assert.Contains(c.id, Achievements.Counters, $"{a.id}: counter {c.id} is moved by the game");
                    if (c.type == "stat" || c.type == "statMax") Assert.Contains(c.id, Achievements.Stats, $"{a.id}: stat {c.id}");
                    if (c.type == "achievements") foreach (var other in c.ids) Assert.IsNotNull(list.Find(other), $"{a.id}: asks for {other}");
                }
            }
            foreach (var a in list.achievements) if (a.category == "historia") Assert.IsTrue(a.hidden, $"{a.id}: story ones are hidden");
        }

        [Test]
        public void DataFile_OneAchievementPerBoss_AndTheFriendsRequestsMatchTheCamp()
        {
            var list = Data();
            foreach (var path in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json"))
            {
                var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(path));
                foreach (var r in z.rooms ?? Array.Empty<RoomDef>())
                    if (r.boss)
                        Assert.IsTrue(Array.Exists(list.achievements, a => Array.Exists(a.all, c => c.type == "flag" && c.id == r.id + ":boss")), $"boss {r.id} has an achievement");
            }
            var camp = CampConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/campamento.json"));
            var req = list.Find("PETICIONES");
            Assert.IsNotNull(req);
            var flags = req.all[0].ids;
            Assert.AreEqual(camp.requests.Length, flags.Length);
            foreach (var r in camp.requests) Assert.Contains(Camp.SaidFlag(r.deliver), flags, $"request {r.id}");
        }

        [Test]
        public void DataFile_EverythingAchievements_HaveSomethingToFindInTheWorld()
        {
            var zones = new List<ZoneDef>();
            foreach (var path in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json")) zones.Add(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(path)));
            var progress = MapProgressDef.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/mapa-progreso.json"));
            var vetas = JsonUtility.FromJson<VetaCatalog>(File.ReadAllText("Assets/Nucleo/Data/vetas.json"));
            var w = AchievementWorld.From(zones, progress, vetas.vetas.Length);
            foreach (var a in Data().achievements)
                foreach (var c in a.all)
                    if (c.type == "stat" && c.n < 0) Assert.Greater(w.Total(c.id), 0, $"{a.id}: the world has {c.id}");
        }
    }
}
