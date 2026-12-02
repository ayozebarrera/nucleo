using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Recogerse (design/sistemas/recogerse.md § 8, criteria 1–16): the chest core and its state machine.</summary>
    public sealed class RecogerseTests
    {
        const float Dt = 1f / 60f;
        const float LarvaGain = 0.25f, MediumGain = 0.34f;

        static RecogerseConfig Cfg() => new RecogerseConfig(); // defaults mirror recogerse.json

        /// <summary>Holds the button for <paramref name="steps"/> frames, grounded and free; returns hearts healed.</summary>
        static int Hold(CoreEnergy c, int steps, ref int health, int max = 5)
        {
            int total = 0;
            for (int i = 0; i < steps; i++)
            {
                c.Tick(Dt, true, health, max, true, true, false, out int h);
                health += h; total += h;
            }
            return total;
        }

        [Test] public void NewCore_And_FillToMax_AreFull()
        {
            var c = new CoreEnergy(Cfg());
            Assert.AreEqual(1f, c.E, 1e-6f);
            c.Set(0f); c.FillToMax();
            Assert.AreEqual(1f, c.E, 1e-6f);
        }

        [Test] public void Gain_IsCapped()
        {
            var c = new CoreEnergy(Cfg()); c.Set(0.9f);
            c.Gain(MediumGain);
            Assert.AreEqual(1f, c.E, 1e-6f);
        }

        [Test] public void FourLarvas_FillFromEmpty_ThreeDoNot()
        {
            var c = new CoreEnergy(Cfg()); c.Set(0f);
            for (int i = 0; i < 3; i++) c.Gain(LarvaGain);
            Assert.IsFalse(c.IsFull);
            Assert.IsTrue(c.Gain(LarvaGain));
            Assert.IsTrue(c.IsFull);
        }

        [Test] public void PartialCore_DoesNotStart()
        {
            var c = new CoreEnergy(Cfg()); c.Set(0.99f);
            int hp = 3;
            Assert.AreEqual(RecogerseEvent.Denied, c.Tick(Dt, true, hp, 5, true, true, false, out _));
            Hold(c, 90, ref hp);
            Assert.AreEqual(RecogersePhase.Idle, c.Phase);
            Assert.AreEqual(0.99f, c.E, 1e-6f);
            Assert.AreEqual(3, hp);
        }

        [Test] public void FullHealth_DoesNotStart()
        {
            var c = new CoreEnergy(Cfg());
            int hp = 5;
            Assert.AreEqual(RecogerseEvent.Denied, c.Tick(Dt, true, hp, 5, true, true, false, out _));
            Hold(c, 90, ref hp);
            Assert.AreEqual(RecogersePhase.Idle, c.Phase);
            Assert.AreEqual(1f, c.E, 1e-6f);
        }

        [Test] public void NotFree_DoesNotStart_ThenStartsWhenFreeWhileHeld()
        {
            var c = new CoreEnergy(Cfg());
            for (int i = 0; i < 30; i++) Assert.AreEqual(RecogerseEvent.None, c.Tick(Dt, true, 3, 5, false, false, false, out _));
            Assert.AreEqual(RecogersePhase.Idle, c.Phase);
            Assert.AreEqual(RecogerseEvent.Started, c.Tick(Dt, true, 3, 5, true, true, false, out _));
        }

        [Test] public void HoldOneSecond_HealsOneHeart_EmptiesCore()
        {
            var c = new CoreEnergy(Cfg());
            int hp = 3;
            Hold(c, 1, ref hp); // starts
            Hold(c, 60, ref hp);
            Assert.AreEqual(4, hp);
            Assert.AreEqual(0f, c.E, 1e-6f);
        }

        [Test] public void Quietud_HealsAt0_6s_NotBefore()
        {
            var c = new CoreEnergy(Cfg()) { TimeMult = 0.6f };
            int hp = 3;
            Hold(c, 1, ref hp);
            Hold(c, 35, ref hp);
            Assert.AreEqual(3, hp, "no heal before 0.6 s");
            Hold(c, 1, ref hp);
            Assert.AreEqual(4, hp, "heal at 0.6 s");
        }

        [Test] public void HitWhileCurling_KeepsFullCore()
        {
            var c = new CoreEnergy(Cfg());
            int hp = 3;
            Hold(c, 1, ref hp); Hold(c, 6, ref hp); // 0.1 s
            Assert.AreEqual(RecogerseEvent.Interrupted, c.Tick(Dt, true, hp, 5, true, true, true, out _));
            Assert.AreEqual(3, hp);
            Assert.AreEqual(1f, c.E, 1e-6f);
        }

        static CoreEnergy CutAt065(bool byHit)
        {
            var c = new CoreEnergy(Cfg());
            int hp = 3;
            Hold(c, 1, ref hp); Hold(c, 39, ref hp); // 0.65 s: 0.5 s into the gather phase
            Assert.AreEqual(RecogerseEvent.Interrupted, c.Tick(Dt, !byHit ? false : true, hp, 5, true, true, byHit, out int h));
            Assert.AreEqual(0, h);
            Assert.AreEqual(3, hp);
            return c;
        }

        [Test] public void HitMidGather_KeepsUnspentLight() => Assert.AreEqual(1f - 0.5f / 0.85f, CutAt065(true).E, 1e-3f);

        [Test] public void ReleaseMidGather_SameAsHit() => Assert.AreEqual(CutAt065(true).E, CutAt065(false).E, 1e-6f);

        [Test] public void HitWhileInvulnerable_StillStops()
        {
            // The game passes hit = true for a blocked hit when interruptWhileInvulnerable is set (recogerse.md § 3.5).
            var cfg = Cfg();
            Assert.IsTrue(cfg.interruptWhileInvulnerable);
            var c = new CoreEnergy(cfg);
            int hp = 3;
            Hold(c, 1, ref hp); Hold(c, 20, ref hp);
            bool blockedHitCounts = cfg.interruptWhileInvulnerable;
            Assert.AreEqual(RecogerseEvent.Interrupted, c.Tick(Dt, true, hp, 5, true, true, blockedHitCounts, out _));
            Assert.AreEqual(RecogersePhase.Idle, c.Phase);
        }

        [Test] public void LightGainedWhileGathering_AddedAfterHeal()
        {
            var c = new CoreEnergy(Cfg());
            int hp = 3;
            Hold(c, 1, ref hp); Hold(c, 30, ref hp);
            c.Gain(MediumGain);
            Hold(c, 30, ref hp);
            Assert.AreEqual(4, hp);
            Assert.AreEqual(MediumGain, c.E, 1e-5f);
        }

        [Test] public void Savia_FullChargeThatCleans_AddsHalf()
        {
            var c = new CoreEnergy(Cfg()); c.Set(0f);
            Assert.IsTrue(c.GainFromPurify(1f, 1f, true, 0.5f));
            Assert.AreEqual(0.5f, c.E, 1e-6f);
            Assert.IsFalse(c.GainFromPurify(0.7f, 1f, true, 0.5f));
            Assert.IsFalse(c.GainFromPurify(1f, 1f, false, 0.5f));
            Assert.IsFalse(c.GainFromPurify(1f, 1f, true, 0f));
            Assert.AreEqual(0.5f, c.E, 1e-6f);
        }

        [Test] public void DataFiles_InRange()
        {
            var cfg = RecogerseConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/recogerse.json"));
            CollectionAssert.IsEmpty(cfg.Validate());
            Assert.AreEqual(0f, cfg.bossPhaseGain, "developer decision: bosses give no light");
            var en = EnemyCatalog.FromJson(File.ReadAllText("Assets/Nucleo/Data/enemigos.json"));
            foreach (var t in new EnemyTuning[] { en.larva, en.polilla, en.brote, en.escarabajo, en.raiz, en.enjambre })
                Assert.That(t.coreGain, Is.InRange(RecogerseConfig.EnemyGainMin, RecogerseConfig.EnemyGainMax));
            Assert.AreEqual(0.25f, en.larva.coreGain, 1e-6f);
            Assert.AreEqual(0.34f, en.brote.coreGain, 1e-6f);
            Assert.AreEqual(0.10f, en.enjambre.coreGain, 1e-6f);
        }

        [Test] public void Vetas_UseNewEffects_NoOldHealing()
        {
            var cat = VetaCatalog.FromJson(File.ReadAllText("Assets/Nucleo/Data/vetas.json"));
            CollectionAssert.IsEmpty(cat.Validate());
            var stats = cat.vetas.SelectMany(v => v.effects).Select(e => e.stat).ToList();
            CollectionAssert.DoesNotContain(stats, "purifyHeal");
            CollectionAssert.DoesNotContain(stats, "regenPerSecond");
            var savia = cat.Find("savia"); var quietud = cat.Find("quietud");
            Assert.AreEqual(1, savia.cost);
            Assert.AreEqual(VetaStats.PurifyCoreGain, savia.effects[0].stat);
            Assert.AreEqual("B1", quietud.where);
            Assert.AreEqual(VetaStats.RecogerseTime, quietud.effects[0].stat);
            var m = VetaModifiers.None; foreach (var e in quietud.effects) m.Apply(e);
            Assert.AreEqual(0.6f, m.recogerseTimeMult, 1e-6f);
        }
    }
}
