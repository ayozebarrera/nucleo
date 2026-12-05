using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Boss tuning (design/progresion-y-mapa.md "El guardián de la grieta", design/zonas/bosque-hundido.md
    /// "La jefa", design/concepto.md "Decisión de combate (2026-12-02, tarde)"): the shipped files parse and the fairness
    /// rules hold — telegraphs ≥ 0.6 s (phase 2 ≥ 0.5 s), ground waves slower than the hero's run, 1 heart per hit, a
    /// fight won by punching in a reasonable number of punches.</summary>
    public sealed class GuardianConfigTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/guardian-grieta.json";
        const string ForestPath = "Assets/Nucleo/Data/guardian-bosque.json";
        const string MotorPath = "Assets/Nucleo/Data/giant-motor.json";

        static GuardianConfig Shipped() => GuardianConfig.FromJson(File.ReadAllText(ConfigPath));
        static ForestGuardianConfig ShippedForest() => ForestGuardianConfig.FromJson(File.ReadAllText(ForestPath));
        static GiantMotorConfig Motor() => UnityEngine.JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText(MotorPath));

        // 60–90 s for a decent player: between 40 and 90 punches (vetas can double the damage).
        static int PunchesToWin(float damage) => UnityEngine.Mathf.CeilToInt(100f / damage);

        [Test]
        public void ShippedConfig_EveryTelegraph_IsAtLeastMinimumInBothPhases()
        {
            var c = Shipped();
            foreach (float t in c.Telegraphs)
            {
                Assert.GreaterOrEqual(t, GuardianConfig.MinBaseTelegraph);
                Assert.GreaterOrEqual(c.Telegraph(t, false), GuardianConfig.MinBaseTelegraph);
                Assert.GreaterOrEqual(c.Telegraph(t, true), GuardianConfig.MinTelegraph);
            }
        }

        [Test]
        public void ShippedConfig_Shockwave_IsSlowerThanTheHerosRun()
        {
            Assert.Less(Shipped().shockSpeed, Motor().maxSpeed);
            Assert.Less(ShippedForest().rootSpeed, Motor().maxSpeed);
        }

        [Test]
        public void ShippedConfig_HitsTakeOneHeart_AndPhase2StartsMidFight()
        {
            var c = Shipped();
            Assert.AreEqual(1, c.damage);
            Assert.Greater(c.phase2Health, 0f);
            Assert.Less(c.phase2Health, 100f);
            Assert.Less(c.arenaMinX, c.arenaMaxX);
            Assert.Greater(c.attackGap * c.phase2GapMult, 0.5f);
        }

        [Test]
        public void ShippedConfig_FightIsWonByPunching_InAReasonableNumberOfPunches()
        {
            Assert.That(PunchesToWin(Shipped().punchDamage), Is.InRange(40, 90));
            Assert.That(PunchesToWin(ShippedForest().punchDamage), Is.InRange(40, 90));
            Assert.Greater(Shipped().defeatPurifyDelay, 0f);
            Assert.Greater(ShippedForest().defeatPurifyDelay, 0f);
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
            Assert.AreEqual(new GuardianConfig().punchDamage, GuardianConfig.FromJson(null).punchDamage, 1e-5f);
        }

        [Test]
        public void ForestConfig_EveryTelegraph_IsAtLeastMinimum_AndHitsTakeOneHeart()
        {
            var c = ShippedForest();
            foreach (float t in c.Telegraphs) Assert.GreaterOrEqual(t, ForestGuardianConfig.MinTelegraph);
            Assert.AreEqual(1, c.damage);
        }

        [Test]
        public void ShippedConfig_Leap_IsAnArcWithAShortHang_AndKeepsItsTiming()
        {
            var c = Shipped();
            Assert.AreEqual(0f, c.LeapHeight(0f), 1e-4f);
            Assert.AreEqual(0f, c.LeapHeight(1f), 1e-4f);
            Assert.AreEqual(c.leapArc, c.LeapHeight(c.leapRiseFrac), 1e-3f);
            Assert.LessOrEqual(c.LeapHangTime, 0.25f);                      // audit #5: no more hanging in the air
            Assert.Greater(c.LeapVerticalSpeed(0.1f), 0f);
            Assert.Less(c.LeapVerticalSpeed(0.9f), 0f);
            Assert.That(c.leapCrouch, Is.InRange(0.25f, 0.35f));            // the anticipation fits inside the telegraph
            Assert.Less(c.leapCrouch, c.Telegraph(c.leapWindup, true));
        }

        [Test]
        public void ForestConfig_PhaseFor_UnlocksAttacksAtThresholds()
        {
            var c = new ForestGuardianConfig { phaseThresholds = new[] { 66f, 33f } };
            Assert.AreEqual(0, c.PhaseFor(100f));
            Assert.AreEqual(1, c.PhaseFor(66f));
            Assert.AreEqual(1, c.PhaseFor(40f));
            Assert.AreEqual(2, c.PhaseFor(33f));
            Assert.AreEqual(2, c.PhaseFor(0f));
        }
    }
}
