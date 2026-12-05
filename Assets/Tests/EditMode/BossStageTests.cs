using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The bosses' shared stage (<see cref="BossStageDef"/>, docs/enemigos.md "Entrada, muerte y barreras de los
    /// jefes"): the barrier rule, the long/short intro, the intro's and the death's timelines, and every boss's data.</summary>
    public class BossStageTests
    {
        static bool None(int i) => false;
        static bool All(int i) => true;

        // ------------------------------------------------------------------ barriers
        [Test]
        public void Barriers_StartOpen_StayOpenBeforeTheFightEngages()
        {
            var b = new ArenaBarrierRules(2);
            Assert.That(b[0], Is.EqualTo(BarrierState.Open));
            b.Tick(true, false, true, None); // the hero walks in: the boss waits, not engaged
            Assert.That(b[0], Is.EqualTo(BarrierState.Open));
            Assert.That(b[1], Is.EqualTo(BarrierState.Open));
        }

        [Test]
        public void Barriers_CloseOnlyWhileEngagedAndAlive()
        {
            var b = new ArenaBarrierRules(2);
            Assert.That(b.Tick(true, true, true, None), Is.True);
            Assert.That(b[0], Is.EqualTo(BarrierState.Closed));
            Assert.That(b[1], Is.EqualTo(BarrierState.Closed));
            Assert.That(b.AnyClosed, Is.True);
            Assert.That(ArenaBarrierRules.Want(true, true, true), Is.True);
            Assert.That(ArenaBarrierRules.Want(false, true, true), Is.False, "no boss: never sealed");
            Assert.That(ArenaBarrierRules.Want(true, false, true), Is.False, "not engaged");
            Assert.That(ArenaBarrierRules.Want(true, true, false), Is.False, "dead boss");
        }

        [Test]
        public void Barriers_OpenOnDefeat_AndStayOpenForGood()
        {
            var b = new ArenaBarrierRules(2);
            b.Tick(true, true, true, None);
            b.Tick(true, true, false, None); // the boss fell
            Assert.That(b[0], Is.EqualTo(BarrierState.Open));
            Assert.That(b.Cleared, Is.True);
            b.Tick(true, true, true, None); // whatever the boss reports later, the arena stays open
            Assert.That(b.AnyClosed, Is.False);
        }

        [Test]
        public void Barriers_BossGone_Open()
        {
            var b = new ArenaBarrierRules(1);
            b.Tick(true, true, true, None);
            b.Tick(false, true, true, None); // the boss vanished (destroyed): never sealed in with nothing
            Assert.That(b[0], Is.EqualTo(BarrierState.Open));
        }

        [Test]
        public void Barriers_ResetOnDeath_OpenAndReadyForTheRetry()
        {
            var b = new ArenaBarrierRules(2);
            b.Tick(true, true, true, None);
            b.Reset(); // the golem died
            Assert.That(b.AnyClosed, Is.False);
            Assert.That(b.Cleared, Is.False);
            b.Tick(true, false, true, None); // the retry: the boss waits again
            Assert.That(b.AnyClosed, Is.False);
            b.Tick(true, true, true, None); // engaged again: sealed again
            Assert.That(b.AnyClosed, Is.True);
        }

        [Test]
        public void Barriers_OnLoad_Open()
        {
            // a loaded save builds the room afresh: new rules, open; a beaten boss loads as a corpse (not present)
            var b = new ArenaBarrierRules(3);
            b.Tick(false, false, false, None);
            Assert.That(b.AnyClosed, Is.False);
        }

        [Test]
        public void Barriers_NeverShutOnTheHero_WaitUntilTheDoorwayIsClear()
        {
            var b = new ArenaBarrierRules(2);
            bool heroInDoor0 = true;
            b.Tick(true, true, true, i => i == 0 && heroInDoor0);
            Assert.That(b[0], Is.EqualTo(BarrierState.Waiting));
            Assert.That(b[1], Is.EqualTo(BarrierState.Closed));
            heroInDoor0 = false;
            b.Tick(true, true, true, i => i == 0 && heroInDoor0);
            Assert.That(b[0], Is.EqualTo(BarrierState.Closed));
            // once shut it stays shut (the hero cannot be inside a closed barrier)
            b.Tick(true, true, true, All);
            Assert.That(b[0], Is.EqualTo(BarrierState.Closed));
        }

        [Test]
        public void Barriers_WaitingOpensIfTheFightEnds()
        {
            var b = new ArenaBarrierRules(1);
            b.Tick(true, true, true, All);
            b.Tick(true, true, false, All);
            Assert.That(b[0], Is.EqualTo(BarrierState.Open));
        }

        // ------------------------------------------------------------------ intro: long or short
        [Test]
        public void Intro_LongFirstTime_ShortOnceSeen()
        {
            Assert.That(BossIntroRules.Choose(false), Is.EqualTo(BossIntroKind.Long));
            Assert.That(BossIntroRules.Choose(true), Is.EqualTo(BossIntroKind.Short));
        }

        [Test]
        public void Intro_QaForceWins()
        {
            Assert.That(BossIntroRules.Choose(true, "long"), Is.EqualTo(BossIntroKind.Long));
            Assert.That(BossIntroRules.Choose(false, "short"), Is.EqualTo(BossIntroKind.Short));
            Assert.That(BossIntroRules.Choose(false, ""), Is.EqualTo(BossIntroKind.Long));
        }

        [Test]
        public void Intro_SeenFlag_PerRoom_NotABossFlag()
        {
            Assert.That(BossIntroRules.SeenFlag("F6"), Is.EqualTo("BOSSINTRO:F6"));
            Assert.That(BossIntroRules.SeenFlag("F6"), Is.Not.EqualTo(BossIntroRules.SeenFlag("G11")));
            Assert.That(BossIntroRules.SeenFlag("F6").EndsWith(GuardianCores.BossSuffix), Is.False, "must not count as a beaten boss (cores)");
        }

        [Test]
        public void Intro_Long_RoarsOnce_BarsOutOnce_ThenDone()
        {
            var d = new BossStageDef();
            var t = new BossIntroTimeline(d, BossIntroKind.Long);
            int roars = 0, bars = 0, frames = 0;
            while (!t.Done && frames < 10000) { t.Tick(1f / 60f); if (t.RoarFrame) roars++; if (t.BarsOutFrame) bars++; frames++; }
            Assert.That(roars, Is.EqualTo(1));
            Assert.That(bars, Is.EqualTo(1));
            Assert.That(frames / 60f, Is.EqualTo(d.introSeconds).Within(0.05f));
        }

        [Test]
        public void Intro_Long_PoseCameraAndCard()
        {
            var d = new BossStageDef();
            var t = new BossIntroTimeline(d, BossIntroKind.Long);
            Assert.That(t.Pose, Is.EqualTo(0f));
            Assert.That(t.Camera, Is.EqualTo(0f));
            t.Tick(d.roarAt + 0.01f);
            Assert.That(t.Pose, Is.EqualTo(1f), "the roar at full pose");
            Assert.That(t.Camera, Is.EqualTo(1f).Within(1e-3f), "the boss framed by the roar");
            t.Tick(d.titleAt + d.titleFade + 0.1f - t.T);
            Assert.That(t.TitleAlpha, Is.EqualTo(1f));
            t.Tick(d.introSeconds - t.T);
            Assert.That(t.Pose, Is.EqualTo(0f).Within(1e-3f), "relaxed before the fight");
            Assert.That(t.Camera, Is.EqualTo(0f).Within(1e-3f), "the camera back on the hero");
            Assert.That(t.TitleAlpha, Is.EqualTo(0f));
        }

        [Test]
        public void Intro_Short_QuickRoar_NoCard_NoCameraMove()
        {
            var d = new BossStageDef();
            var t = new BossIntroTimeline(d, BossIntroKind.Short);
            int roars = 0;
            float maxCard = 0f, maxCam = 0f;
            while (!t.Done) { t.Tick(1f / 60f); if (t.RoarFrame) roars++; maxCard = System.Math.Max(maxCard, t.TitleAlpha); maxCam = System.Math.Max(maxCam, t.Camera); if (t.BarsOutFrame) Assert.Fail("no bars on the short intro"); }
            Assert.That(roars, Is.EqualTo(1));
            Assert.That(maxCard, Is.EqualTo(0f));
            Assert.That(maxCam, Is.EqualTo(0f));
            Assert.That(t.Length, Is.EqualTo(d.shortSeconds));
            Assert.That(t.Length, Is.LessThan(1f), "the rematch is quick");
        }

        [Test]
        public void Intro_PausedTickDoesNotAdvance()
        {
            var t = new BossIntroTimeline(new BossStageDef(), BossIntroKind.Long);
            t.Tick(0f); t.Tick(-1f);
            Assert.That(t.T, Is.EqualTo(0f));
        }

        // ------------------------------------------------------------------ death beat
        [Test]
        public void Death_Hitstop_ThenSlowMotion_ThenNormal()
        {
            var d = new BossStageDef { hitstop = 0.15f, slowSeconds = 0.6f, slowScale = 0.3f, slowEase = 0.15f };
            var t = new BossDeathTimeline(d);
            Assert.That(t.ScaleAt(0f), Is.EqualTo(0f));
            Assert.That(t.ScaleAt(0.14f), Is.EqualTo(0f));
            Assert.That(t.ScaleAt(0.16f), Is.EqualTo(0.3f));
            Assert.That(t.ScaleAt(0.74f), Is.EqualTo(0.3f));
            Assert.That(t.ScaleAt(0.75f + 0.075f), Is.EqualTo(0.65f).Within(1e-3f));
            Assert.That(t.ScaleAt(t.SlowEnd), Is.EqualTo(1f));
            Assert.That(t.ScaleAt(5f), Is.EqualTo(1f));
        }

        [Test]
        public void Death_Flash_Stepped_FallsToZero()
        {
            var d = new BossStageDef { flashPeak = 0.6f, flashSeconds = 0.3f, flashSteps = 3 };
            var t = new BossDeathTimeline(d);
            Assert.That(t.FlashAt(0f), Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(t.FlashAt(0.05f), Is.EqualTo(0.6f).Within(1e-5f), "flat inside a step");
            Assert.That(t.FlashAt(0.15f), Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(t.FlashAt(0.25f), Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(t.FlashAt(0.3f), Is.EqualTo(0f));
            Assert.That(t.FlashAt(-0.1f), Is.EqualTo(0f));
        }

        [Test]
        public void Death_BurstOnce_BarriersOpen_ThenDone()
        {
            var d = new BossStageDef();
            var t = new BossDeathTimeline(d);
            int bursts = 0; bool opened = false; int frames = 0;
            while (!t.Done && frames < 10000) { t.Tick(1f / 60f); if (t.BurstFrame) bursts++; opened |= t.BarriersOpen; frames++; }
            Assert.That(bursts, Is.EqualTo(1));
            Assert.That(opened, Is.True);
            Assert.That(t.Length, Is.GreaterThanOrEqualTo(d.burstAt));
            Assert.That(t.Length, Is.LessThan(3f), "the beat is short; the boss's own defeat carries on");
        }

        [Test]
        public void Death_BarriersOpenAfterTheBlow_NotBefore()
        {
            var d = new BossStageDef { barriersOpenAt = 0.9f };
            var t = new BossDeathTimeline(d);
            Assert.That(t.BarriersOpen, Is.False);
            t.Tick(0.89f);
            Assert.That(t.BarriersOpen, Is.False);
            t.Tick(0.02f);
            Assert.That(t.BarriersOpen, Is.True);
        }

        // ------------------------------------------------------------------ the data of the seven bosses
        static readonly (string file, string room)[] Files =
        {
            ("guardian-grieta.json", "G11"), ("guardian-bosque.json", "B10"), ("serpiente.json", "L8"), ("ahogado.json", "M3"),
            ("centinela-jefe.json", "R9"), ("capataz.json", "F6"), ("sombra.json", "N2"),
        };

        static BossStageDef StageOf(string file)
        {
            string json = File.ReadAllText(Path.Combine("Assets/Nucleo/Data", file));
            return file switch
            {
                "guardian-grieta.json" => GuardianConfig.FromJson(json).stage,
                "guardian-bosque.json" => ForestGuardianConfig.FromJson(json).stage,
                "serpiente.json" => SerpentConfig.FromJson(json).stage,
                "ahogado.json" => DrownedConfig.FromJson(json).stage,
                "centinela-jefe.json" => WardenConfig.FromJson(json).stage,
                "capataz.json" => ForemanConfig.FromJson(json).stage,
                _ => ShadowConfig.FromJson(json).stage,
            };
        }

        [Test]
        public void EveryBoss_HasAValidStage_WithItsOwnTitleKeys()
        {
            foreach (var (file, room) in Files)
            {
                var s = StageOf(file);
                Assert.That(s, Is.Not.Null, file);
                Assert.That(s.Validate(), Is.Empty, file + ": " + string.Join("; ", s.Validate()));
                Assert.That(s.title, Is.EqualTo($"boss.{room}.name"), file);
                Assert.That(s.subtitle, Is.EqualTo($"boss.{room}.sub"), file);
                Assert.That(s.roarSound, Does.StartWith("boss_roar_"), file);
            }
        }

        [Test]
        public void EveryBoss_TitleKeys_InBothLanguages()
        {
            string es = File.ReadAllText("Assets/Nucleo/Data/Resources/loc/es.json"), en = File.ReadAllText("Assets/Nucleo/Data/Resources/loc/en.json");
            foreach (var (_, room) in Files)
                foreach (var k in new[] { $"\"boss.{room}.name\"", $"\"boss.{room}.sub\"" })
                {
                    Assert.That(es, Does.Contain(k), "es " + k);
                    Assert.That(en, Does.Contain(k), "en " + k);
                }
        }

        [Test]
        public void EveryBoss_RoarAndStageSounds_Exist()
        {
            foreach (var (file, _) in Files)
            {
                var s = StageOf(file);
                Assert.That(File.Exists($"Assets/Audio/Sfx/{s.roarSound}.wav"), file + " " + s.roarSound);
                Assert.That(File.Exists($"Assets/Audio/Sfx/{s.deathBoom}.wav"), file + " " + s.deathBoom);
            }
            foreach (var n in new[] { "barrier_slam", "barrier_open", "boss_burst" })
                Assert.That(File.Exists($"Assets/Audio/Sfx/{n}.wav"), n);
        }
    }
}
