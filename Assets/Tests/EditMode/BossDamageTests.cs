using System.IO;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>What pegs 2 (design/sistemas/economia-y-mejoras.md § 13.3, decided by recommendation 2026-12-04): small
    /// enemies always take 1 heart; the big attacks of the deep-zone bosses (Capataz, Centinela, Ahogado, Sombra) take 2,
    /// their other hazards 1; the Coraza de basalto turns those 2 into 1 from its first level.</summary>
    public sealed class BossDamageTests
    {
        static string Data(string file) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", file));

        [Test] public void Hearts_UsesTheAttacksOwnNumber_FallsBackToTheBase_NeverBelowOne()
        {
            Assert.That(BossDamage.Hearts(2, 1), Is.EqualTo(2));
            Assert.That(BossDamage.Hearts(0, 1), Is.EqualTo(1), "0 = the boss's base damage");
            Assert.That(BossDamage.Hearts(-3, 1), Is.EqualTo(1));
            Assert.That(BossDamage.Hearts(0, 0), Is.EqualTo(1), "a hit always hurts");
        }

        [Test] public void Capataz_SlamAndCharge2_WavesAndSlag1()
        {
            var c = ForemanConfig.FromJson(Data("capataz.json"));
            Assert.That(BossDamage.Hearts(c.slamHearts, c.damage), Is.EqualTo(2));
            Assert.That(BossDamage.Hearts(c.chargeHearts, c.damage), Is.EqualTo(2));
            Assert.That(c.damage, Is.EqualTo(1));
        }

        [Test] public void Centinela_BashAndLeap2_BeamAndPillars1()
        {
            var c = WardenConfig.FromJson(Data("centinela-jefe.json"));
            Assert.That(BossDamage.Hearts(c.bashHearts, c.damage), Is.EqualTo(2));
            Assert.That(BossDamage.Hearts(c.leapHearts, c.damage), Is.EqualTo(2));
            Assert.That(c.damage, Is.EqualTo(1));
        }

        [Test] public void Ahogado_Stomp2_WavesGlobsAndLandings1()
        {
            var c = DrownedConfig.FromJson(Data("ahogado.json"));
            Assert.That(BossDamage.Hearts(c.stompHearts, c.damage), Is.EqualTo(2));
            Assert.That(c.damage, Is.EqualTo(1));
        }

        [Test] public void Sombra_PunchStompAndCharge2_WavesOrbsAndSpikes1()
        {
            var c = ShadowConfig.FromJson(Data("sombra.json"));
            Assert.That(BossDamage.Hearts(c.punchHearts, c.damage), Is.EqualTo(2));
            Assert.That(BossDamage.Hearts(c.stompHearts, c.damage), Is.EqualTo(2));
            Assert.That(BossDamage.Hearts(c.chargeHearts, c.damage), Is.EqualTo(2));
            Assert.That(c.damage, Is.EqualTo(1));
        }

        [Test] public void ShallowBosses_StayAtOne()
        {
            Assert.That(GuardianConfig.FromJson(Data("guardian-grieta.json")).damage, Is.EqualTo(1));
            Assert.That(ForestGuardianConfig.FromJson(Data("guardian-bosque.json")).damage, Is.EqualTo(1));
            Assert.That(SerpentConfig.FromJson(Data("serpiente.json")).damage, Is.EqualTo(1));
        }

        [Test] public void SmallEnemies_AlwaysTakeOne()
        {
            var found = Regex.Matches(Data("enemigos.json"), "\"damage\"\\s*:\\s*(\\d+)");
            Assert.That(found.Count, Is.GreaterThan(0));
            foreach (Match m in found) Assert.That(m.Groups[1].Value, Is.EqualTo("1"));
        }

        [Test] public void Carapace_TurnsABigAttackIntoOne_AndLeavesSmallHitsAlone()
        {
            var carapace = ShopConfig.FromJson(Data("tienda.json")).carapace;
            var c = ForemanConfig.FromJson(Data("capataz.json"));
            int big = BossDamage.Hearts(c.slamHearts, c.damage);
            Assert.That(GolemUpgrades.DamageTaken(big, 0, carapace), Is.EqualTo(2));
            Assert.That(GolemUpgrades.DamageTaken(big, 1, carapace), Is.EqualTo(1));
            Assert.That(GolemUpgrades.DamageTaken(big, 4, carapace), Is.EqualTo(1));
            Assert.That(GolemUpgrades.DamageTaken(c.damage, 4, carapace), Is.EqualTo(1));
        }
    }
}
