using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="Trails"/> (design/narrativa/mundo-vivo.md part B): the record of traces, what counts
    /// for the completion, and how a save keeps them.</summary>
    public sealed class TrailsTests
    {
        const string DataPath = "Assets/Nucleo/Data/Resources/rastros.json";

        static TrailConfig Cfg() => new()
        {
            trails = new[]
            {
                new TrailDef { id = "o", kind = "object", key = "RASTRO_TEST" },
                new TrailDef { id = "i", kind = "inscription", glyphs = new[] { 0, 1 }, text = "rastro.i" },
                new TrailDef { id = "e", kind = "echo", actors = new[] { new TrailActorDef { model = "golem", pose = "stand" } } },
            },
            golemPoses = new[] { new TrailPoseDef { name = "stand" } },
        };

        static ZoneDef Zone(bool corrupt = false) => new()
        {
            zone = "T", name = "Test",
            rooms = new[]
            {
                new RoomDef { id = "T1", grid = new[] { corrupt ? "#c#" : "#.#", "###" }, rastros = new[] { new TrailPlaceDef { id = "o", x = 1, row = 0 }, new TrailPlaceDef { id = "i", x = 1, row = 0 } } },
                new RoomDef { id = "T2", grid = new[] { corrupt ? "#c#" : "#.#", "###" }, rastros = new[] { new TrailPlaceDef { id = "e", x = 1, row = 0 } } },
            },
        };

        static List<ZoneDef> World() =>
            new() { JsonUtilityZone("grieta"), JsonUtilityZone("bosque"), JsonUtilityZone("lagos"), JsonUtilityZone("aguas"), JsonUtilityZone("hornos"),
                    JsonUtilityZone("sima"), JsonUtilityZone("cornisa"), JsonUtilityZone("ruinas"), JsonUtilityZone("pozo"), JsonUtilityZone("nucleo"), JsonUtilityZone("pueblo") };

        static ZoneDef JsonUtilityZone(string name) => UnityEngine.JsonUtility.FromJson<ZoneDef>(File.ReadAllText($"Assets/Nucleo/Data/Zones/{name}.json"));

        [Test]
        public void Record_Object_GivesItsKeyAndCountsOnce()
        {
            var s = new GameState(); var c = Cfg();
            Assert.That(Trails.Record(s, c.Find("o"), c), Is.True);
            Assert.That(s.Has("RASTRO_TEST"), Is.True);
            Assert.That(Trails.Found(s, "o"), Is.True);
            Assert.That(Trails.Record(s, c.Find("o"), c), Is.False, "taken twice counts once");
        }

        [Test]
        public void Record_InscriptionWithoutLeer_DoesNotCount()
        {
            var s = new GameState(); var c = Cfg();
            Assert.That(Trails.Record(s, c.Find("i"), c), Is.False);
            Assert.That(Trails.Found(s, "i"), Is.False);
            s.Give("LEER");
            Assert.That(Trails.Record(s, c.Find("i"), c), Is.True);
            Assert.That(Trails.Found(s, "i"), Is.True);
        }

        [Test]
        public void Record_EchoSeenAgain_ChangesNothing()
        {
            var s = new GameState(); var c = Cfg();
            Assert.That(Trails.Record(s, c.Find("e"), c), Is.True);
            int flags = s.flags.Count;
            Assert.That(Trails.Record(s, c.Find("e"), c), Is.False);
            Assert.That(s.flags.Count, Is.EqualTo(flags));
        }

        [Test]
        public void EchoAwake_OnlyInACleanRoom()
        {
            var s = new GameState();
            Assert.That(Trails.EchoAwake(s, Zone(true).rooms[1]), Is.False, "asleep while its room is corrupt");
            Assert.That(Trails.EchoAwake(s, Zone(false).rooms[1]), Is.True);
            foreach (var f in MapRooms.CureFlags(Zone(true).rooms[1])) s.SetFlag(f);
            Assert.That(Trails.EchoAwake(s, Zone(true).rooms[1]), Is.True, "awake once purified");
        }

        [Test]
        public void ObjectThere_UntilTaken()
        {
            var s = new GameState(); var c = Cfg();
            Assert.That(Trails.ObjectThere(s, c.Find("o")), Is.True);
            Trails.Record(s, c.Find("o"), c);
            Assert.That(Trails.ObjectThere(s, c.Find("o")), Is.False);
        }

        [Test]
        public void Count_PerKind_And_Total()
        {
            var s = new GameState(); var c = Cfg(); var z = new[] { Zone() };
            Assert.That(Trails.Total(z), Is.EqualTo(3));
            Trails.Record(s, c.Find("e"), c);
            Assert.That(Trails.Count(s, z, c, TrailKind.Echo), Is.EqualTo((1, 1)));
            Assert.That(Trails.Count(s, z, c, TrailKind.Object), Is.EqualTo((0, 1)));
            Assert.That(Trails.FoundCount(s, z), Is.EqualTo(1));
        }

        [Test]
        public void Completion_CountsTraces_SameWeightAsTheRest()
        {
            // 2 rooms + 11 abilities + 3 traces = 16 things; every one done but the traces: 13/16 = 81.25 %
            var z = new[] { Zone() };
            var s = new GameState();
            s.Visit("T1"); s.Visit("T2");
            foreach (var a in Completion.Abilities) s.Give(a);
            Assert.That(Completion.Percent(s, z, 0), Is.EqualTo(81));
            var c = Cfg(); s.Give("LEER");
            foreach (var t in c.trails) Trails.Record(s, t, c);
            Assert.That(Completion.Percent(s, z, 0), Is.EqualTo(100));
        }

        [Test]
        public void Save_OldSaveLoadsWithNoneFound_AndFlagsSurviveTheRoundTrip()
        {
            var old = GameState.FromJson("{\"keys\":[\"PURIFICAR\"],\"flags\":[\"G1:c:37,4\"],\"visited\":[\"G1\"]}");
            Assert.That(Trails.FoundCount(old, new[] { Zone() }), Is.EqualTo(0));
            var c = Cfg();
            Trails.Record(old, c.Find("o"), c); Trails.Record(old, c.Find("e"), c);
            var back = GameState.FromJson(old.ToJson());
            Assert.That(Trails.Found(back, "o") && Trails.Found(back, "e"), Is.True);
            Assert.That(back.Has("RASTRO_TEST"), Is.True);
        }

        [Test]
        public void Data_IsValid_AndPlacesEighteenTracesOfTheRightKinds()
        {
            var cfg = TrailConfig.FromJson(File.ReadAllText(DataPath));
            CollectionAssert.IsEmpty(cfg.Validate());
            var world = World();
            var placed = Trails.Placed(world);
            Assert.That(placed.Count, Is.EqualTo(18), "mundo-vivo.md B.3: 18 traces in the rooms");
            foreach (var (room, p) in placed)
            {
                var d = cfg.Find(p.id);
                Assert.That(d, Is.Not.Null, $"trace {p.id} in {room} has no entry in rastros.json");
                Assert.That(d.room, Is.EqualTo(room), $"trace {p.id}: rastros.json says {d.room}, the room data {room}");
            }
            Assert.That(Trails.Count(new GameState(), world, cfg, TrailKind.Object).total, Is.EqualTo(4));
            Assert.That(Trails.Count(new GameState(), world, cfg, TrailKind.Inscription).total, Is.EqualTo(6));
            Assert.That(Trails.Count(new GameState(), world, cfg, TrailKind.Echo).total, Is.EqualTo(8));
        }

        [Test]
        public void Data_EveryTextExists_InBothLanguages()
        {
            var cfg = TrailConfig.FromJson(File.ReadAllText(DataPath));
            string es = File.ReadAllText("Assets/Nucleo/Data/Resources/loc/es.json"), en = File.ReadAllText("Assets/Nucleo/Data/Resources/loc/en.json");
            foreach (var t in cfg.trails)
            {
                var keys = new List<string>();
                if (t.Kind == TrailKind.Inscription) keys.Add(t.text);
                if (t.Kind == TrailKind.Object) { keys.Add("say.key." + t.key); keys.Add("inv.item." + t.key + ".name"); keys.Add("inv.item." + t.key + ".desc"); }
                foreach (var k in keys)
                {
                    StringAssert.Contains("\"" + k + "\"", es, k + " missing in es.json");
                    StringAssert.Contains("\"" + k + "\"", en, k + " missing in en.json");
                }
            }
        }

        [Test]
        public void Decisions_OfTheDeveloper_AreInTheData()
        {
            // 2026-12-05: no reason given for the friend in the crack; no precedent of the sacrifice in H1 and N1.
            string amigo = File.ReadAllText("Assets/Nucleo/Data/Dialogue/amigo.json");
            StringAssert.Contains("Cuerda del pueblo. Conozco este nudo.", amigo);
            StringAssert.DoesNotContain("bajaban a los niños", amigo);
            string es = File.ReadAllText("Assets/Nucleo/Data/Resources/loc/es.json");
            StringAssert.Contains("El núcleo nos hizo. Lo velábamos.", es);
            StringAssert.DoesNotContain("Uno bajó", es);
            var h1 = TrailConfig.FromJson(File.ReadAllText(DataPath)).Find("17");
            Assert.That(h1.actors.Length, Is.EqualTo(1), "H1: one giant looking down the well");
        }
    }
}
