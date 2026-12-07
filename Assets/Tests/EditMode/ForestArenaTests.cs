using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>B10's own mechanic (design/combate/jefes-mecanicas.md, "B10"): mushrooms sprout at fixed spots from
    /// phase 1 with a telegraph, never under the hero or inside the doe, bounce the golem, wilt at the end; a punch from
    /// above after a bounce staggers her once per flight and cooldown.</summary>
    public sealed class ForestArenaTests
    {
        const float Floor = 2f;
        static ForestGuardianConfig Shipped() => ForestGuardianConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/guardian-bosque.json"));
        static bool Free(float x0, float x1) => false;

        static void Run(ForestArena a, float seconds, int phase, System.Func<float, float, bool> taken = null, bool defeated = false)
        {
            for (float t = 0f; t < seconds; t += 0.05f) a.Tick(0.05f, phase, taken ?? Free, defeated);
        }

        [Test]
        public void Shipped_SpotsSitOnTheArenaFloorBetweenTheStumps()
        {
            var c = Shipped();
            Assert.AreEqual(3, c.setaSpots.Length);
            // B10 floor (Zones/bosque.json): root steps at x 15-16 and 42-43 (no stumps in the middle since 0ad)
            foreach (float x in c.setaSpots)
                foreach (var (s0, s1) in new[] { (15f, 17f), (23f, 26f), (34f, 37f), (42f, 44f) })
                    Assert.IsFalse(x + c.setaWidth / 2f > s0 && x - c.setaWidth / 2f < s1, $"seta at {x} on a stump");
            Assert.GreaterOrEqual(c.setaWarn, ForestGuardianConfig.MinTelegraph);
            Assert.AreEqual(1, c.setaFromPhase, "phase 2 of the fight (first threshold)");
        }

        [Test]
        public void Setas_StayHiddenInPhase0_ThenWarn_ThenGrow()
        {
            var c = Shipped(); var a = new ForestArena(c);
            Run(a, 5f, 0);
            foreach (var s in a.Spots) Assert.AreEqual(SetaPhase.Hidden, s.phase);
            Run(a, 0.1f, 1);
            Assert.AreEqual(SetaPhase.Warning, a.Spots[0].phase);
            Assert.IsFalse(a.Spots[0].Bounces, "no bounce during the telegraph");
            Run(a, c.setaWarn + c.setaStagger * 3 + c.setaGrow + 0.2f, 1);
            foreach (var s in a.Spots) { Assert.AreEqual(SetaPhase.Grown, s.phase); Assert.IsTrue(s.Bounces); }
        }

        [Test]
        public void Setas_StayInPhase2()
        {
            var a = new ForestArena(Shipped());
            Run(a, 3f, 1); Run(a, 3f, 2);
            foreach (var s in a.Spots) Assert.AreEqual(SetaPhase.Grown, s.phase);
        }

        [Test]
        public void Seta_NeverGrowsUnderTheHeroOrInsideTheDoe_ItWaits()
        {
            var c = Shipped(); var a = new ForestArena(c);
            float busyX = c.setaSpots[1];
            bool heroThere = true;
            Run(a, 4f, 1, (x0, x1) => heroThere && busyX > x0 && busyX < x1);
            Assert.AreEqual(SetaPhase.Waiting, a.Spots[1].phase);
            Assert.AreEqual(SetaPhase.Grown, a.Spots[0].phase, "the others grow");
            heroThere = false;
            Run(a, c.setaGrow + 0.1f, 1, (x0, x1) => heroThere);
            Assert.AreEqual(SetaPhase.Grown, a.Spots[1].phase);
        }

        [Test]
        public void Setas_WiltWhenSheIsBeaten()
        {
            var c = Shipped(); var a = new ForestArena(c);
            Run(a, 3f, 1);
            Run(a, c.setaWilt + 0.1f, 1, null, defeated: true);
            foreach (var s in a.Spots) { Assert.AreEqual(SetaPhase.Gone, s.phase); Assert.IsFalse(s.Bounces); }
        }

        [Test]
        public void Launch_OnlyWhenGrownAndTheFeetAreOnTheCap()
        {
            var c = Shipped(); var a = new ForestArena(c);
            var s = a.Spots[0];
            Assert.IsFalse(a.Launches(s, s.x, 0.65f, Floor, Floor), "not grown yet");
            Run(a, 3f, 1);
            Assert.IsTrue(a.Launches(s, s.x, 0.65f, Floor + c.setaHeight, Floor));
            Assert.IsTrue(a.Launches(s, s.x + c.setaWidth / 2f + 0.5f, 0.65f, Floor, Floor), "edge overlap");
            Assert.IsFalse(a.Launches(s, s.x + c.setaWidth / 2f + 0.7f, 0.65f, Floor, Floor), "beside it");
            Assert.IsFalse(a.Launches(s, s.x, 0.65f, Floor + c.setaHeight + 1f, Floor), "high above it");
        }

        [Test]
        public void LandingOnHerBack_AfterABounce_OncePerFlight()
        {
            var c = Shipped(); var a = new ForestArena(c);
            const float top = 5f;
            Assert.IsFalse(a.LandsOnHer(30f, 0.65f, top - 0.2f, -5f, 28f, 33f, top), "no bounce");
            a.NoteBounce();
            Assert.IsFalse(a.LandsOnHer(30f, 0.65f, top - 0.2f, 5f, 28f, 33f, top), "rising");
            Assert.IsFalse(a.LandsOnHer(35f, 0.65f, top - 0.2f, -5f, 28f, 33f, top), "beside her");
            Assert.IsFalse(a.LandsOnHer(30f, 0.65f, top - c.landBand - 0.1f, -5f, 28f, 33f, top), "below her back");
            Assert.IsTrue(a.LandsOnHer(30f, 0.65f, top - 0.2f, -5f, 28f, 33f, top));
            Assert.IsFalse(a.LandsOnHer(30f, 0.65f, top - 0.2f, -5f, 28f, 33f, top), "once per flight");
            a.NoteBounce();
            Assert.IsTrue(a.LandsOnHer(30f, 0.65f, top, -5f, 28f, 33f, top), "a new flight");
        }

        [Test]
        public void Stagger_FromAboveAfterABounce_OncePerFlightAndCooldown()
        {
            var c = Shipped(); var a = new ForestArena(c);
            Assert.IsFalse(a.TryStagger(6f, 4f, true), "no bounce, no stagger");
            a.NoteBounce();
            Assert.IsFalse(a.TryStagger(4f - c.staggerAboveMargin - 0.1f, 4f, true), "feet well below her centre");
            Assert.IsFalse(a.TryStagger(6f, 4f, false), "on the ledge or leaping");
            Assert.IsTrue(a.TryStagger(6f, 4f, true));
            Assert.IsFalse(a.TryStagger(6f, 4f, true), "one per flight");
            a.NoteGrounded(); a.NoteBounce();
            Assert.IsFalse(a.TryStagger(6f, 4f, true), "cooldown");
            Run(a, c.staggerCooldown + 0.1f, 0);
            Assert.IsTrue(a.TryStagger(6f, 4f, true));
            a.NoteGrounded();
            Assert.IsFalse(a.AirFromSeta);
        }
    }
}
