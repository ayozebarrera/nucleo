using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Eco del puño (design/sistemas/vetas.md § 3.5): the chain of landed punches and its finisher.</summary>
    public sealed class PunchComboTests
    {
        const string CatalogPath = "Assets/Nucleo/Data/vetas.json";
        const float Window = 0.4f, Step = 0.25f; // a punch every 0.25 s chains; Window + 0.01 breaks

        static PunchCombo Eco() => new PunchCombo(2, Window);

        [Test]
        public void ThirdLandedPunch_IsFinisherAndRestarts()
        {
            var c = Eco();
            Assert.IsFalse(c.NextIsFinisher);
            Assert.IsFalse(c.Land()); c.Tick(Step);
            Assert.IsFalse(c.Land()); c.Tick(Step);
            Assert.IsTrue(c.NextIsFinisher);
            Assert.IsTrue(c.Land());
            Assert.AreEqual(0, c.Count);
            c.Tick(Step);
            Assert.IsFalse(c.Land()); c.Tick(Step);
            Assert.IsFalse(c.Land()); c.Tick(Step);
            Assert.IsTrue(c.Land(), "the 6th landed punch is the second finisher");
        }

        [Test]
        public void Miss_ResetsChain()
        {
            var c = Eco();
            c.Land(); c.Land();
            c.Reset(); // a punch that hit no enemy
            Assert.IsFalse(c.Land());
            Assert.IsFalse(c.Land());
            Assert.IsTrue(c.Land());
        }

        [Test]
        public void GapLongerThanWindow_ResetsChain()
        {
            var c = Eco();
            c.Land(); c.Tick(Step); c.Land();
            c.Tick(Window + 0.01f);
            Assert.AreEqual(0, c.Count);
            Assert.IsFalse(c.Land());
        }

        [Test]
        public void GapWithinWindow_Chains()
        {
            var c = Eco();
            c.Land(); c.Tick(Window - 0.01f); c.Land(); c.Tick(Window - 0.01f);
            Assert.IsTrue(c.Land());
        }

        [Test]
        public void OtherAction_BreaksChain_JumpDoesNot()
        {
            var c = Eco();
            c.Land(); c.Tick(0.05f, otherAction: false); // a jump is not "another action"
            Assert.AreEqual(1, c.Count);
            c.Tick(0.05f, otherAction: true); // ram, charge, climb
            Assert.AreEqual(0, c.Count);
        }

        [Test]
        public void WithoutVeta_NeverFinishes()
        {
            var c = new PunchCombo(0, Window);
            for (int i = 0; i < 6; i++) Assert.IsFalse(c.Land());
            Assert.IsFalse(c.NextIsFinisher);
            Assert.AreEqual(0, c.Count);
        }

        [Test]
        public void Configure_ChangingChainResetsCount()
        {
            var c = Eco();
            c.Land();
            c.Configure(2, Window);
            Assert.AreEqual(1, c.Count, "same tuning keeps the chain");
            c.Configure(0, Window);
            Assert.AreEqual(0, c.Count);
            Assert.IsFalse(c.Enabled);
        }

        [Test]
        public void FinisherDamage_DoublesBossAndEnemyDamage()
        {
            Assert.AreEqual(1f, PunchCombo.DamageMult(false, 2f));
            Assert.AreEqual(2f, PunchCombo.DamageMult(true, 2f));
            Assert.AreEqual(1, PunchCombo.EnemyHits(false, 2f));
            Assert.AreEqual(2, PunchCombo.EnemyHits(true, 2f));
            Assert.AreEqual(1, PunchCombo.EnemyHits(true, 0.5f), "a finisher never deals less than a punch");
        }

        [Test]
        public void ChainDamage_AveragesFourThirds()
        {
            // vetas.md § 3.5: (1 + 1 + 2) / 3 = ×1.33
            var c = Eco();
            float total = 0f;
            for (int i = 0; i < 3; i++) { total += PunchCombo.DamageMult(c.NextIsFinisher, 2f); c.Land(); c.Tick(Step); }
            Assert.AreEqual(4f / 3f, total / 3f, 1e-4f);
        }

        [Test]
        public void CatalogFile_HasEcoRulesAndThreeHitChain()
        {
            var cat = VetaCatalog.FromJson(System.IO.File.ReadAllText(CatalogPath));
            Assert.IsEmpty(cat.Validate());
            Assert.AreEqual(2f, cat.rules.comboFinisherDamage, 1e-4f);
            Assert.AreEqual(4f, cat.rules.comboKnockback, 1e-4f);
            Assert.Greater(cat.rules.comboHitstop, new GiantMotorConfig().hitstop, "the finisher freezes longer than a punch");
            Assert.IsFalse(string.IsNullOrEmpty(cat.rules.comboSound));
            var eco = cat.Find("eco_del_puno");
            Assert.IsNotNull(eco);
            var mods = VetaModifiers.None;
            foreach (var e in eco.effects) mods.Apply(e);
            Assert.AreEqual(3, new PunchCombo(mods.punchComboExtra, cat.rules.comboWindow).HitsToFinish);
        }

        [Test]
        public void CatalogFile_ComboSoundExists()
        {
            var cat = VetaCatalog.FromJson(System.IO.File.ReadAllText(CatalogPath));
            FileAssert.Exists($"Assets/Audio/Sfx/{cat.rules.comboSound}.wav");
        }
    }
}
