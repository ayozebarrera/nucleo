using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Purifying shows in the world (design/narrativa/mundo-vivo.md part A, C.5 point 5): room states, growth by
    /// rests, zone cures and their exceptions, the save's records and the migration of old saves, over the shipped data.</summary>
    public sealed class LivingWorldTests
    {
        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));
        static LivingWorldConfig Cfg() => LivingWorldConfig.FromJson(Data("Resources/mundo-vivo.json"));
        static ZoneDef Zone(string file) => JsonUtility.FromJson<ZoneDef>(Data("Zones/" + file + ".json"));
        static List<ZoneDef> AllZones()
        {
            var list = new List<ZoneDef>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Zones"), "*.json"))
                list.Add(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)));
            return list;
        }

        /// <summary>A room with one crust ('c') at x=3 and no boss: corrupt until its flag is set.</summary>
        static RoomDef CrustRoom(string id = "T1") => new RoomDef
        {
            id = id,
            grid = new[] { "#######", "#.....#", "#..c..#", "#######" },
        };

        static ZoneDef ZoneOf(string letter, params RoomDef[] rooms) => new ZoneDef { zone = letter, biome = "grieta", rooms = rooms };

        static void Cure(RoomDef r, GameState s) { foreach (var f in MapRooms.CureFlags(r)) s.SetFlag(f); }

        [Test]
        public void ShippedData_IsValid()
        {
            var c = Cfg();
            Assert.That(c.Validate(), Is.Empty);
            Assert.That(c.stages.Length, Is.EqualTo(3));
            Assert.That(c.stages[1].rests, Is.EqualTo(1));
            Assert.That(c.stages[2].rests, Is.EqualTo(3));
            Assert.That(c.revealSeconds, Is.EqualTo(2f));
        }

        [Test]
        public void EnemyRespawn_ShippedData_IsHalf_GateSentinelsKept()
        {
            var c = Cfg();
            Assert.That(c.aliveRespawn, Is.EqualTo("half"), "decision 3 of 2026-12-05: half the enemies come back in alive rooms");
            Assert.That(c.aliveRespawnKeep, Does.Contain("d"));
        }

        [Test]
        public void EnemyRespawn_Half_InAliveRoom_KeepsEvenIndices()
        {
            var c = new LivingWorldConfig { aliveRespawn = "half", aliveRespawnKeep = "d" };
            var back = new List<int>();
            for (int i = 0; i < 5; i++) if (LivingWorld.EnemyReturns(RoomLifeState.Alive, 'e', i, c)) back.Add(i);
            Assert.That(back, Is.EqualTo(new[] { 0, 2, 4 }), "half, rounded up, by even index");
            Assert.That(LivingWorld.EnemyReturns(RoomLifeState.Alive, 'e', 0, c), Is.True, "a lone enemy still comes back");
        }

        [Test]
        public void EnemyRespawn_Half_IsDeterministic()
        {
            var c = new LivingWorldConfig { aliveRespawn = "half" };
            for (int i = 0; i < 8; i++)
                Assert.That(LivingWorld.EnemyReturns(RoomLifeState.Alive, 'o', i, c), Is.EqualTo(LivingWorld.EnemyReturns(RoomLifeState.Alive, 'o', i, c)));
        }

        [Test]
        public void EnemyRespawn_CorruptAndClean_KeepAll()
        {
            var c = new LivingWorldConfig { aliveRespawn = "half" };
            for (int i = 0; i < 4; i++)
            {
                Assert.That(LivingWorld.EnemyReturns(RoomLifeState.Corrupt, 'e', i, c), Is.True);
                Assert.That(LivingWorld.EnemyReturns(RoomLifeState.Clean, 'e', i, c), Is.True);
            }
        }

        [Test]
        public void EnemyRespawn_KeptKinds_And_Always_BringAllBack()
        {
            var half = new LivingWorldConfig { aliveRespawn = "half", aliveRespawnKeep = "d" };
            Assert.That(LivingWorld.CountsForRespawn('d', half), Is.False, "gate sentinels stay on guard");
            Assert.That(LivingWorld.CountsForRespawn('B', half), Is.False, "bosses are not grid enemies");
            Assert.That(LivingWorld.CountsForRespawn('c', half), Is.False, "corruption is not an enemy");
            Assert.That(LivingWorld.EnemyReturns(RoomLifeState.Alive, 'd', 1, half), Is.True);
            var always = new LivingWorldConfig { aliveRespawn = "always" };
            Assert.That(LivingWorld.EnemyReturns(RoomLifeState.Alive, 'e', 1, always), Is.True);
        }

        [Test]
        public void Water_ClearsOnlyWhereListed_MurkyWhileCorrupt()
        {
            var c = Cfg();
            Assert.That(LivingWorld.WaterClarity(RoomLifeState.Corrupt, "L", "L3", c), Is.EqualTo(0f), "Lagos water is murky while the room is corrupt");
            Assert.That(LivingWorld.WaterClarity(RoomLifeState.Clean, "L", "L3", c), Is.EqualTo(1f));
            Assert.That(LivingWorld.WaterClarity(RoomLifeState.Alive, "L", "L3", c), Is.EqualTo(1f));
            Assert.That(c.water.Applies("R", "R5"), Is.True, "the Ruinas cistern");
            Assert.That(c.water.Applies("R", "R6"), Is.False);
            Assert.That(LivingWorld.WaterClarity(RoomLifeState.Corrupt, "G", "G2", c), Is.EqualTo(1f), "elsewhere the water never changes");
            Assert.That(c.water.clearCaustics, Is.EqualTo(1.5f), "A.3: caustics x1.5");
            Assert.That(c.water.seconds, Is.EqualTo(4f), "A.2: clears in 4 s");
        }

        [Test]
        public void Flowers_GrowWithTheLevel_NoneWhenCorrupt()
        {
            var f = Cfg().flowers;
            Assert.That(f.Per10m(-1), Is.EqualTo(0f));
            for (int lv = 0; lv < 3; lv++) Assert.That(f.Per10m(lv + 1), Is.GreaterThan(f.Per10m(lv)));
            Assert.That(f.Per10m(LivingWorld.AliveLevel), Is.GreaterThan(f.Per10m(2)));
            Assert.That(Cfg().Zone("N").flowerK, Is.EqualTo(0f), "the Núcleo gets no flowers");
        }

        [Test]
        public void StateLight_NeverDarkensCleanRooms_CorruptKeepsTodaysLight()
        {
            var l = Cfg().stateLight;
            Assert.That(l.corrupt.Identity, Is.True);
            Assert.That(l.clean.shaftStrength, Is.GreaterThanOrEqualTo(1f));
            Assert.That(l.alive.shaftStrength, Is.GreaterThanOrEqualTo(l.clean.shaftStrength));
        }

        [Test]
        public void EnemyRespawn_UnknownMode_IsInvalid()
        {
            var c = new LivingWorldConfig { aliveRespawn = "none", stages = new[] { new LivingStageDef { rests = 0 } } };
            Assert.That(c.Validate(), Has.Some.Contains("aliveRespawn"));
            c.aliveRespawn = "half";
            Assert.That(c.Validate(), Is.Empty);
        }

        [Test]
        public void PendingCorruption_IsCorrupt_ThenCleanOnceCured()
        {
            var c = Cfg(); var r = CrustRoom(); var z = ZoneOf("G", r); var s = new GameState();
            Assert.That(LivingWorld.State(r, z, s, c), Is.EqualTo(RoomLifeState.Corrupt));
            Cure(r, s);
            Assert.That(LivingWorld.State(r, z, s, c), Is.EqualTo(RoomLifeState.Clean));
        }

        [Test]
        public void Alive_IsCleanPlusZoneCured()
        {
            var c = Cfg(); var r = CrustRoom(); var z = ZoneOf("G", r); var s = new GameState();
            Cure(r, s);
            Assert.That(LivingWorld.State(r, z, s, c), Is.EqualTo(RoomLifeState.Clean));
            s.SetFlag("G11:boss");
            Assert.That(LivingWorld.State(r, z, s, c), Is.EqualTo(RoomLifeState.Alive));
        }

        [Test]
        public void PendingWins_InACuredZone()
        {
            var c = Cfg(); var r = CrustRoom(); var z = ZoneOf("G", r); var s = new GameState();
            s.SetFlag("G11:boss");
            Assert.That(LivingWorld.State(r, z, s, c), Is.EqualTo(RoomLifeState.Corrupt));
            Assert.That(LivingWorld.CuredHere(z, r.id, s, c), Is.True, "light and music still follow the cured zone");
        }

        [Test]
        public void N3_NeverComesAlive()
        {
            var c = Cfg();
            var n3 = new RoomDef { id = "N3", grid = new[] { "####", "#..#", "####" } };
            var n1 = new RoomDef { id = "N1", grid = new[] { "####", "#..#", "####" } };
            var z = ZoneOf("N", n1, n3); var s = new GameState();
            s.SetFlag("N2:boss");
            Assert.That(LivingWorld.State(n1, z, s, c), Is.EqualTo(RoomLifeState.Alive));
            Assert.That(LivingWorld.State(n3, z, s, c), Is.EqualTo(RoomLifeState.Clean));
            Assert.That(LivingWorld.CuredHere(z, "N3", s, c), Is.False);
        }

        [Test]
        public void Pozo_IsNeverCured()
        {
            var c = Cfg(); var s = new GameState();
            foreach (var f in new[] { "N2:boss", "fin:completado", "H1:boss" }) s.SetFlag(f);
            Assert.That(LivingWorld.ZoneCured("H", s, c), Is.False);
            var h = AllZones().Find(z => z.zone == "H");
            Assert.That(h, Is.Not.Null);
            foreach (var r in h.rooms) Cure(r, s);
            Assert.That(LivingWorld.UpdateZoneFlags(new[] { h }, s, c), Is.Empty);
            Assert.That(LivingWorld.ZoneCured("H", s, c), Is.False);
        }

        [Test]
        public void ZonesWithoutBoss_NotCuredBeforeTheGolemHasBeenInEveryRoom()
        {
            var c = Cfg(); var a = new RoomDef { id = "S1", grid = new[] { "###", "#.#", "###" } }; var b = new RoomDef { id = "S2", grid = new[] { "###", "#.#", "###" } };
            var z = ZoneOf("S", a, b); var s = new GameState();
            Assert.That(LivingWorld.UpdateZoneFlags(new[] { z }, s, c), Is.Empty, "a zone with no corruption is not cured at the start of the game");
            s.visited.Add("S1");
            Assert.That(LivingWorld.UpdateZoneFlags(new[] { z }, s, c), Is.Empty);
            s.visited.Add("S2");
            Assert.That(LivingWorld.UpdateZoneFlags(new[] { z }, s, c), Is.EqualTo(new[] { "S" }));
        }

        [Test]
        public void ZonesWithoutBoss_CureWhenAllRoomsClean_AndStayCured()
        {
            var c = Cfg(); var a = CrustRoom("S1"); var b = CrustRoom("S2"); var z = ZoneOf("S", a, b); var s = new GameState();
            s.visited.Add("S1"); s.visited.Add("S2");
            Cure(a, s);
            Assert.That(LivingWorld.UpdateZoneFlags(new[] { z }, s, c), Is.Empty);
            Cure(b, s);
            Assert.That(LivingWorld.UpdateZoneFlags(new[] { z }, s, c), Is.EqualTo(new[] { "S" }));
            Assert.That(s.Flag("zona:S:curada"), Is.True);
            s.flags.RemoveAll(f => f.StartsWith("S1:"));
            Assert.That(LivingWorld.ZoneCured("S", s, c), Is.True, "the flag is never taken away");
        }

        [Test]
        public void Grieta_CureKeepsItsExposure()
        {
            var lights = JsonUtility.FromJson<Nucleo.Rendering.ZoneLightFile>(Data("Resources/luz-zonas.json"));
            var g = lights.LightFor("grieta");
            var cured = Nucleo.Rendering.ZoneLight.Cure(g, 1f);
            Assert.That(cured.exposure, Is.EqualTo(g.exposure), "La Grieta stays dark (developer)");
            // arte-zonas (2026-12-05): the crack shafts rose to 0.38, cured 0.5 (the cure still only grows the shafts)
            Assert.That(cured.shaftStrength, Is.EqualTo(0.50f).Within(1e-4f));
            Assert.That(cured.shaftStrength, Is.GreaterThan(g.shaftStrength));
            var a = lights.LightFor("aguas");
            Assert.That(Nucleo.Rendering.ZoneLight.Cure(a, 1f).exposure, Is.EqualTo(0.80f).Within(1e-4f)); // arte-zonas 2nd pass: 0.72 -> 0.8 cured
            Assert.That(Nucleo.Rendering.ZoneLight.Cure(a, 0f).exposure, Is.EqualTo(a.exposure));
        }

        [Test]
        public void Stages_GrowWithRests()
        {
            var c = Cfg(); var r = CrustRoom(); var z = ZoneOf("G", r); var s = new GameState { rests = 5 };
            Cure(r, s);
            LivingWorld.CleanedLive(s, r.id);
            Assert.That(LivingWorld.Stage(s, LivingWorld.Mark(s, r.id), c), Is.EqualTo(0));
            LivingWorld.Rest(s);
            Assert.That(LivingWorld.Stage(s, LivingWorld.Mark(s, r.id), c), Is.EqualTo(1));
            LivingWorld.Rest(s);
            Assert.That(LivingWorld.Stage(s, LivingWorld.Mark(s, r.id), c), Is.EqualTo(1));
            LivingWorld.Rest(s);
            Assert.That(LivingWorld.Stage(s, LivingWorld.Mark(s, r.id), c), Is.EqualTo(2));
            LivingWorld.Rest(s); LivingWorld.Rest(s);
            Assert.That(LivingWorld.Stage(s, LivingWorld.Mark(s, r.id), c), Is.EqualTo(2));
        }

        [Test]
        public void Enter_RevealsOnlyWhenHigherThanSeen()
        {
            var c = Cfg(); var r = CrustRoom(); var z = ZoneOf("G", r); var s = new GameState();
            Cure(r, s);
            LivingWorld.CleanedLive(s, r.id);
            s.Visit(r.id);
            var look = LivingWorld.Enter(r, z, s, c);
            Assert.That(look.Level, Is.EqualTo(0)); Assert.That(look.Reveal, Is.False);
            LivingWorld.Rest(s);
            look = LivingWorld.Enter(r, z, s, c);
            Assert.That(look.Level, Is.EqualTo(1)); Assert.That(look.Reveal, Is.True);
            look = LivingWorld.Enter(r, z, s, c);
            Assert.That(look.Reveal, Is.False, "seen now: no second reveal");
            s.SetFlag("G11:boss");
            look = LivingWorld.Enter(r, z, s, c);
            Assert.That(look.Level, Is.EqualTo(LivingWorld.AliveLevel)); Assert.That(look.Reveal, Is.True);
        }

        [Test]
        public void RoomWithoutCorruption_CountsFromFirstVisit_WithoutReveal()
        {
            var c = Cfg(); var r = new RoomDef { id = "T9", grid = new[] { "####", "#..#", "####" } }; var z = ZoneOf("G", r);
            var s = new GameState { rests = 4 };
            var look = LivingWorld.Enter(r, z, s, c);
            Assert.That(look.State, Is.EqualTo(RoomLifeState.Clean));
            Assert.That(look.Reveal, Is.False);
            Assert.That(LivingWorld.Mark(s, "T9").since, Is.EqualTo(4));
        }

        [Test]
        public void Scales_FollowTheTables()
        {
            var c = Cfg();
            var corrupt = LivingWorld.Scales(-1, "G", c);
            Assert.That(corrupt["air.fireflies"], Is.EqualTo(0f));
            Assert.That(corrupt["play.accents"], Is.EqualTo(0f), "Grieta's accents are flowers: closed");
            Assert.That(LivingWorld.Scales(-1, "F", c).ContainsKey("play.accents"), Is.False, "Hornos' accents are amber stones: they stay");
            Assert.That(LivingWorld.Scales(0, "G", c)["air.fireflies"], Is.EqualTo(0.5f));
            // mundo-vivo-2 raised the doc's A.2 numbers so the stages read at the game's zoom (mundo-vivo.md, "Hecho: parte A completada")
            Assert.That(LivingWorld.Scales(1, "G", c)["air.fireflies"], Is.EqualTo(1.0f));
            Assert.That(LivingWorld.Scales(2, "G", c)["play.accents"], Is.EqualTo(1.5f));
            var alive = LivingWorld.Scales(LivingWorld.AliveLevel, "G", c);
            Assert.That(alive["air.fireflies"], Is.EqualTo(1.4f * 1.6f).Within(1e-5f));
            Assert.That(alive["air.fog"], Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(LivingWorld.StageDef(1, c).sprouts, Is.InRange(2, 4));
            Assert.That(LivingWorld.StageDef(2, c).sproutScale, Is.EqualTo(1.7f));
        }

        [Test]
        public void OldSave_LoadsGrownWithoutReveal()
        {
            var c = Cfg(); var r = CrustRoom("G1"); var z = ZoneOf("G", r);
            var old = new GameState { rests = 0 }; Cure(r, old); old.Visit(r.id);
            // a save written before part A: no rests, no records, no version
            string json = old.ToJson().Replace("\"lifeVersion\"", "\"_gone\"");
            var s = GameState.FromJson(json);
            Assert.That(s.lifeVersion, Is.EqualTo(0));
            Assert.That(LivingWorld.Migrate(s, new[] { z }, c), Is.True);
            var look = LivingWorld.Enter(r, z, s, c);
            Assert.That(look.Stage, Is.EqualTo(2), "loads grown");
            Assert.That(look.Reveal, Is.False, "no transition");
            Assert.That(LivingWorld.Migrate(s, new[] { z }, c), Is.False, "once only");
        }

        [Test]
        public void NewSave_NeedsNoMigration_AndRoundTrips()
        {
            var s = new GameState { rests = 7 };
            s.roomLife.Add(new LivingRoomMark { room = "G3", since = 2, seen = 1 });
            var back = GameState.FromJson(s.ToJson());
            Assert.That(back.lifeVersion, Is.EqualTo(LivingWorld.Version));
            Assert.That(back.rests, Is.EqualTo(7));
            Assert.That(LivingWorld.Mark(back, "G3").since, Is.EqualTo(2));
            Assert.That(LivingWorld.Migrate(back, new ZoneDef[0], Cfg()), Is.False);
        }

        [Test]
        public void OldShippedSave_ShapedLikeBefore_Loads()
        {
            // the fields a save had on 2026-12-03, nothing of part A
            const string json = "{\"keys\":[\"PURIFICAR\"],\"flags\":[],\"visited\":[\"G1\",\"G2\"],\"fragments\":0,\"health\":5,\"maxHealth\":5,\"saveRoom\":\"G1\",\"saveX\":3,\"saveY\":3}";
            var s = GameState.FromJson(json);
            Assert.That(s.lifeVersion, Is.EqualTo(0));
            Assert.That(s.roomLife, Is.Not.Null);
            var zones = AllZones();
            Assert.DoesNotThrow(() => LivingWorld.Migrate(s, zones, Cfg()));
            Assert.That(s.lifeVersion, Is.EqualTo(LivingWorld.Version));
        }

        [Test]
        public void CuredCells_ComeFromTheCureIds()
        {
            var r = CrustRoom(); var s = new GameState();
            Assert.That(LivingWorld.CuredCells(r, s), Is.Empty);
            Cure(r, s);
            var cells = LivingWorld.CuredCells(r, s);
            Assert.That(cells.Count, Is.EqualTo(1));
            Assert.That(cells[0], Is.EqualTo(new Vector2Int(3, 1)));
        }

        [Test]
        public void CuredFauna_IsKnownAndOnlyInAliveRooms()
        {
            var life = LifeConfig.FromJson(Data("Resources/vida.json"));
            Assert.That(life.Validate(), Is.Empty);
            var g = life.Biome("grieta");
            Assert.That(g.cured, Is.Not.Empty);
            Assert.That(g.Alive().life[0].species, Is.EqualTo(g.cured[0].species));
            Assert.That(Array.Exists(g.life, e => e.species == g.cured[0].species), Is.False, "not in the plain life");
        }

        [Test]
        public void CuredMusic_HasAVariantPerCurableZone_NoneForTheCore()
        {
            var mix = AudioMix.FromJson(Data("audio-mix.json"));
            foreach (var b in new[] { "grieta", "bosque", "lagos", "aguas", "hornos", "sima", "cornisa", "ruinas" })
                Assert.That(mix.CuredMusicFor(b), Is.EqualTo("theme_" + b + "_viva"));
            Assert.That(mix.CuredMusicFor("nucleo"), Is.Null);
        }
    }
}
