using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The rhythm of the deep floor bosses (Gameplay/BossRhythm.cs; Story: jefes-ritmo; production/qa/jefes.md):
    /// invulnerable phase transitions and punish windows that give at most <c>rhythm.windowHits</c> punches.</summary>
    public sealed class BossRhythmTests
    {
        const float Dt = 1f / 60f;

        static WardenConfig Warden() => WardenConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/centinela-jefe.json"));
        static DrownedConfig Drowned() => DrownedConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/ahogado.json"));
        static ShadowConfig Shadow() => ShadowConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/sombra.json"));

        // Arenas as in their logic tests (R9, M3, N2).
        static WardenBrain WardenBrain(WardenConfig c) => new(c, 24f, 59f, 45f);
        static DrownedBrain DrownedBrain(DrownedConfig c) => new(c, 1f, 43f, 10f, 34f, 22.5f);
        static ShadowBrain ShadowBrain(ShadowConfig c) => new(c, 1f, 59f, 30f);

        static void Run(System.Func<bool> until, System.Action tick, float limit = 30f)
        {
            for (float t = 0f; !until() && t < limit; t += Dt) tick();
        }

        // ------------------------------------------------------------------ pure rules
        [Test]
        public void WindowSpent_AtTheLimit_NeverWithoutOne()
        {
            Assert.IsFalse(BossRhythm.WindowSpent(2, 3));
            Assert.IsTrue(BossRhythm.WindowSpent(3, 3));
            Assert.IsTrue(BossRhythm.WindowSpent(4, 3));
            Assert.IsFalse(BossRhythm.WindowSpent(99, 0), "0 = no limit");
        }

        [Test]
        public void PunishWindow_CountsAndReopens()
        {
            var w = new PunishWindow(new BossRhythmConfig { windowHits = 3 });
            Assert.IsFalse(w.Note());
            Assert.IsFalse(w.Note());
            Assert.IsTrue(w.Note(), "the third punch spends it");
            w.Open();
            Assert.AreEqual(0, w.Hits);
            Assert.IsFalse(w.Spent);
        }

        [Test]
        public void ShiftDeflects_OnlyWhileShifting_AndWhenBraced()
        {
            Assert.IsTrue(BossRhythm.ShiftDeflects(true, new BossRhythmConfig()));
            Assert.IsFalse(BossRhythm.ShiftDeflects(false, new BossRhythmConfig()));
            Assert.IsFalse(BossRhythm.ShiftDeflects(true, new BossRhythmConfig { shiftBraced = false }));
        }

        [Test]
        public void ShippedConfigs_CapTheirWindows_AndBraceTheirShifts()
        {
            var w = Warden().rhythm; // roadmap 0x: only the Centinela blocks (he has a shield), after 4 punches
            Assert.AreEqual(4, w.windowHits);
            Assert.IsTrue(w.shiftBraced);
            Assert.IsTrue(w.guardWhenSpent);
            foreach (var r in new[] { Drowned().rhythm, Shadow().rhythm }) // roadmap 0aa: they never block hitting fast
            {
                Assert.AreEqual(0, r.windowHits);
                Assert.IsFalse(r.shiftBraced);
                Assert.IsFalse(r.guardWhenSpent);
            }
            Assert.AreEqual(1.4f, Drowned().phaseShiftTime, 1e-4f);
        }

        // ------------------------------------------------------------------ El Último Centinela
        [Test]
        public void Warden_WindowEndsOnTheThirdPunch()
        {
            var c = Warden();
            c.rhythm.windowHits = 3; c.rhythm.guardWhenSpent = true; // the rule, not the shipped numbers (checked above)
            var b = WardenBrain(c); b.Forced = WardenAttack.BeamLow; b.Engage();
            int recomposed = 0; b.Recomposed += () => recomposed++;
            Run(() => b.State == WardenState.BeamRecover, () => b.Tick(Dt, 35f));
            b.Hit(1f); b.Hit(1f);
            Assert.AreEqual(WardenState.BeamRecover, b.State);
            Assert.AreEqual(2, b.WindowHits);
            b.Hit(1f);
            Assert.AreEqual(WardenState.Walk, b.State, "he pulls himself together");
            Assert.AreEqual(1, recomposed);
        }

        [Test]
        public void Warden_TheWalkAfterAWindow_IsTheSameWindow_ThenHeIsComposedUntilHisNextTelegraph()
        {
            var c = Warden();
            c.rhythm.windowHits = 3; c.rhythm.guardWhenSpent = true; // the rule, not the shipped numbers (checked above)
            var b = WardenBrain(c); b.Forced = WardenAttack.BeamLow; b.Engage();
            Run(() => b.State == WardenState.BeamRecover, () => b.Tick(Dt, 35f));
            b.Hit(1f);
            Run(() => b.State == WardenState.Walk, () => b.Tick(Dt, 35f));
            b.Hit(1f);
            Assert.IsFalse(b.Deflects);
            b.Hit(1f);
            Assert.IsTrue(b.Deflects, "three in the opening: composed");
            float h = b.Health;
            Assert.IsFalse(b.Hit(1f));
            Assert.AreEqual(h, b.Health, 1e-4f, "composed: the punch clangs off");
            Run(() => b.State == WardenState.BeamTelegraph, () => b.Tick(Dt, 35f));
            Assert.IsFalse(b.Deflects, "his telegraph: punches count again (developer's decision)");
            b.Hit(1f);
            Assert.AreEqual(h - 1f, b.Health, 1e-4f);
            Run(() => b.State == WardenState.BeamRecover, () => b.Tick(Dt, 35f));
            Assert.AreEqual(0, b.WindowHits, "a new window");
            Assert.IsFalse(b.Deflects);
        }

        [Test]
        public void GuardWhenSpent_Off_OnlyEndsTheRecover()
        {
            Assert.IsFalse(BossRhythm.Deflects(false, true, true, new BossRhythmConfig { guardWhenSpent = false }));
            Assert.IsTrue(BossRhythm.Deflects(false, true, true, new BossRhythmConfig()));
            Assert.IsFalse(BossRhythm.Deflects(false, false, true, new BossRhythmConfig()), "telegraphs never");
        }

        [Test]
        public void Warden_ReachingPhase2InAWindow_WakesThePillarsAtOnce_AndTheWakingClangs()
        {
            var c = Warden();
            var b = WardenBrain(c); b.Forced = WardenAttack.BeamLow; b.Engage();
            b.SetHealth(c.phase2Health + 1f);
            Run(() => b.State == WardenState.BeamRecover, () => b.Tick(Dt, 35f));
            Assert.IsFalse(b.PillarsAwake, "51 is still phase 1");
            b.Hit(2f);
            Assert.AreEqual(WardenState.Awaken, b.State, "the window ends with the phase change");
            Assert.IsTrue(b.IsShifting && b.Deflects);
            float h = b.Health;
            Assert.IsFalse(b.Takes(b.Facing, true), "not even from behind or above");
            Assert.IsFalse(b.Hit(5f));
            Assert.AreEqual(h, b.Health, 1e-4f, "the waking takes no damage");
            Run(() => b.State != WardenState.Awaken, () => b.Tick(Dt, 35f));
            Assert.IsFalse(b.Deflects);
        }

        // ------------------------------------------------------------------ El Ahogado
        [Test]
        public void Drowned_WindowEndsOnTheThirdPunch()
        {
            var c = Drowned();
            c.rhythm.windowHits = 3; c.rhythm.guardWhenSpent = true; // the rule, not the shipped numbers (checked above)
            var b = DrownedBrain(c); b.Forced = DrownedAttack.Spit; b.Engage();
            int recomposed = 0; b.Recomposed += () => recomposed++;
            Run(() => b.State == DrownedState.SpitRecover, () => b.Tick(Dt, 32f));
            b.Hit(1f, out _); b.Hit(1f, out _);
            Assert.AreEqual(DrownedState.SpitRecover, b.State);
            b.Hit(1f, out _);
            Assert.AreEqual(DrownedState.Wade, b.State);
            Assert.AreEqual(1, recomposed);
        }

        [Test]
        public void Drowned_Phase2_OverflowsOnce_AndTheOverflowClangs()
        {
            var c = Drowned();
            c.rhythm.shiftBraced = true; // the rule, not the shipped setting (she no longer braces: roadmap 0aa)
            var b = DrownedBrain(c); b.Forced = DrownedAttack.Spit; b.Engage();
            int shifts = 0; b.PhaseShifted += () => shifts++;
            b.SetHealth(c.phase2Health + 1f);
            Run(() => b.State == DrownedState.SpitRecover, () => b.Tick(Dt, 32f));
            Assert.IsTrue(b.Hit(2f, out _));
            Assert.AreEqual(DrownedState.Overflow, b.State, "the window ends with the phase change");
            float h = b.Health;
            Assert.IsFalse(b.Hit(5f, out _));
            Assert.AreEqual(h, b.Health, 1e-4f);
            float t = 0f;
            Run(() => b.State != DrownedState.Overflow, () => { b.Tick(Dt, 32f); t += Dt; });
            Assert.AreEqual(c.phaseShiftTime, t, 0.05f);
            Assert.AreEqual(DrownedState.Wade, b.State);
            Run(() => false, () => b.Tick(Dt, 32f), 10f);
            Assert.AreEqual(1, shifts, "once");
        }

        [Test]
        public void Drowned_StartingInPhase2_OverflowsFromTheWade()
        {
            var c = Drowned();
            var b = DrownedBrain(c); b.Engage(); b.SetHealth(40f);
            b.Tick(Dt, 30f);
            Assert.AreEqual(DrownedState.Overflow, b.State);
        }

        [Test]
        public void ShippedDrownedAndShadow_NeverClang_HoweverFastYouHit()
        {
            var d = DrownedBrain(Drowned()); d.Forced = DrownedAttack.Spit; d.Engage();
            Run(() => d.State == DrownedState.SpitRecover, () => d.Tick(Dt, 32f));
            for (int i = 0; i < 10; i++) { Assert.IsFalse(d.Deflects, $"Drowned punch {i + 1}"); d.Hit(0.1f, out _); }
            Assert.AreEqual(DrownedState.SpitRecover, d.State, "no punch cap: the window lasts its time");
            var s = ShadowBrain(Shadow()); s.Forced = ShadowAttack.Stomp; s.Engage();
            Run(() => s.State == ShadowState.StompRecover, () => s.Tick(Dt, 33f));
            for (int i = 0; i < 10; i++) { Assert.IsFalse(s.Deflects, $"Shadow punch {i + 1}"); s.Hit(0.1f); }
            Assert.AreEqual(ShadowState.StompRecover, s.State, "no punch cap: the window lasts its time");
        }

        // ------------------------------------------------------------------ La Sombra
        [Test]
        public void Shadow_WindowEndsOnTheThirdPunch()
        {
            var c = Shadow();
            c.rhythm.windowHits = 3; c.rhythm.guardWhenSpent = true; // the rule, not the shipped numbers (checked above)
            var b = ShadowBrain(c); b.Forced = ShadowAttack.Stomp; b.Engage();
            int recomposed = 0; b.Recomposed += () => recomposed++;
            Run(() => b.State == ShadowState.StompRecover, () => b.Tick(Dt, 33f));
            b.Hit(1f); b.Hit(1f);
            Assert.AreEqual(ShadowState.StompRecover, b.State);
            b.Hit(1f);
            Assert.AreEqual(ShadowState.Walk, b.State);
            Assert.AreEqual(1, recomposed);
        }

        [Test]
        public void Shadow_ReachingANewPhaseInAWindow_ShiftsAtOnce_AndTheShiftClangs()
        {
            var c = Shadow();
            c.rhythm.shiftBraced = true; // the rule, not the shipped setting (he no longer braces: roadmap 0aa)
            var b = ShadowBrain(c); b.Forced = ShadowAttack.Stomp; b.Engage();
            b.SetHealth(c.phase2Health + 1f);
            Run(() => b.State == ShadowState.StompRecover, () => b.Tick(Dt, 33f));
            b.Hit(2f);
            Assert.AreEqual(ShadowState.Shift, b.State);
            Assert.IsTrue(b.Deflects);
            float h = b.Health;
            Assert.IsFalse(b.Hit(5f));
            Assert.AreEqual(h, b.Health, 1e-4f);
            Run(() => b.State != ShadowState.Shift, () => b.Tick(Dt, 33f));
            Assert.AreEqual(ShadowState.Walk, b.State);
            Assert.IsFalse(b.Deflects);
        }
    }
}
