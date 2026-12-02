using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>G11 guardian tuning (design/progresion-y-mapa.md, "El guardián de la grieta"): the shipped file parses,
    /// and the fairness rules hold — every telegraph ≥ 0.4 s in both phases, 1 heart per hit, phase 2 inside the fight.</summary>
    public sealed class GuardianConfigTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/guardian-grieta.json";

        static GuardianConfig Shipped() => GuardianConfig.FromJson(File.ReadAllText(ConfigPath));

        [Test]
        public void ShippedConfig_Parses_WithThreeNodeThresholdsEndingAtZero()
        {
            var c = Shipped();
            Assert.AreEqual(3, c.nodeThresholds.Length);
            Assert.AreEqual(0f, c.nodeThresholds[2]);
            for (int i = 1; i < c.nodeThresholds.Length; i++) Assert.Less(c.nodeThresholds[i], c.nodeThresholds[i - 1]);
        }

        [Test]
        public void ShippedConfig_EveryTelegraph_IsAtLeastMinimumInBothPhases()
        {
            var c = Shipped();
            foreach (float t in c.Telegraphs)
            {
                Assert.GreaterOrEqual(c.Telegraph(t, false), GuardianConfig.MinTelegraph);
                Assert.GreaterOrEqual(c.Telegraph(t, true), GuardianConfig.MinTelegraph);
            }
        }

        [Test]
        public void ShippedConfig_HitsTakeOneHeart_AndPhase2StartsMidFight()
        {
            var c = Shipped();
            Assert.AreEqual(1, c.damage);
            Assert.Greater(c.phase2Health, 0f);
            Assert.Less(c.phase2Health, 100f);
            Assert.Less(c.arenaMinX, c.arenaMaxX);
        }

        [Test]
        public void Telegraph_Phase2SpeedUp_NeverGoesBelowMinimum()
        {
            var c = new GuardianConfig { phase2TelegraphMult = 0.1f };
            Assert.AreEqual(GuardianConfig.MinTelegraph, c.Telegraph(1f, true), 1e-5f);
            Assert.AreEqual(1f, c.Telegraph(1f, false), 1e-5f);
        }

        [Test]
        public void FromJson_MissingFields_KeepDefaults()
        {
            var c = GuardianConfig.FromJson("{\"slamWindup\": 2.0}");
            Assert.AreEqual(2.0f, c.slamWindup, 1e-5f);
            Assert.AreEqual(new GuardianConfig().chargeSpeed, c.chargeSpeed, 1e-5f);
            Assert.AreEqual(3, GuardianConfig.FromJson(null).nodeThresholds.Length);
        }
    }
}
