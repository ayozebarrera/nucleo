using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Forest enemies (design/zonas/bosque-hundido-m3.md, "Enemigos del bosque: de uno en uno"): the shipped
    /// tuning keeps the fairness rules; the beetle's armour, landing and sight; where the lurking root strikes and when it
    /// can be hit; the swarm's count, wake line, heart rule (BD4) and one-at-a-time dives.</summary>
    public sealed class ForestEnemyLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        static EnemyCatalog Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath));

        // ---------------------------------------------------------------- shipped data
        [Test]
        public void ShippedConfig_ForestTelegraphs_AreAtLeastMinimum()
        {
            var c = Shipped();
            Assert.GreaterOrEqual(c.escarabajo.telegraph, EnemyCatalog.MinTelegraph);
            Assert.GreaterOrEqual(c.raiz.telegraph, EnemyCatalog.MinTelegraph);
            Assert.GreaterOrEqual(c.enjambre.telegraph, EnemyCatalog.MinTelegraph);
        }

        [Test]
        public void ShippedConfig_ForestEnemies_TakeOneHeart_FireflyDiesInOneHit()
        {
            var c = Shipped();
            foreach (var t in new EnemyTuning[] { c.escarabajo, c.raiz, c.enjambre }) Assert.AreEqual(1, t.damage);
            Assert.AreEqual(1, c.enjambre.hits);
        }

        [Test]
        public void ShippedConfig_SwarmSize_IsFourToSix()
        {
            int n = SwarmRules.Count(Shipped().enjambre);
            Assert.That(n, Is.InRange(4, 6));
        }

        [Test]
        public void ShippedConfig_B5_WakesPast22_AndIsTheNest()
        {
            var t = Shipped().enjambre;
            Assert.AreEqual(22f, SwarmRules.WakeX(t, "B5"));
            Assert.IsFalse(SwarmRules.Spawns(t, "B5", true));
        }

        [Test]
        public void ShippedConfig_RootStaysUp_LongEnoughToPunish()
        {
            Assert.GreaterOrEqual(Shipped().raiz.up, 1f);
        }

        // ---------------------------------------------------------------- beetle
        [Test]
        public void Beetle_PunchFromTheSideItFaces_Deflects()
        {
            Assert.IsTrue(BeetleRules.Deflects(1, 0f, 1.2f, false));
            Assert.IsTrue(BeetleRules.Deflects(-1, 0f, -1.2f, false));
        }

        [Test]
        public void Beetle_PunchFromBehind_Hits()
        {
            Assert.IsFalse(BeetleRules.Deflects(1, 0f, -1.2f, false));
            Assert.IsFalse(BeetleRules.Deflects(-1, 0f, 1.2f, false));
        }

        [Test]
        public void Beetle_FromAbove_NeverDeflects_AndTiesGoToTheArmour()
        {
            Assert.IsFalse(BeetleRules.Deflects(1, 0f, 1.2f, true));
            Assert.IsTrue(BeetleRules.Deflects(1, 0f, 0f, false));
        }

        [Test]
        public void Beetle_FallingOntoItsBack_IsAStomp()
        {
            var beetle = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1.7f, 1f, 2f));
            var golem = new Bounds(new Vector3(0.3f, 1.0f + 1.4f, 0f), new Vector3(1.6f, 2.8f, 2f)); // feet at 1.0 = top
            Assert.IsTrue(BeetleRules.IsStomp(beetle, golem, -4f, 0.45f));
        }

        [Test]
        public void Beetle_RisingOrBesideIt_IsNoStomp()
        {
            var beetle = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1.7f, 1f, 2f));
            var onTop = new Bounds(new Vector3(0.3f, 2.4f, 0f), new Vector3(1.6f, 2.8f, 2f));
            Assert.IsFalse(BeetleRules.IsStomp(beetle, onTop, 2f, 0.45f), "rising");
            var beside = new Bounds(new Vector3(0.3f, 1.4f, 0f), new Vector3(1.6f, 2.8f, 2f)); // feet at 0 (standing next to it)
            Assert.IsFalse(BeetleRules.IsStomp(beetle, beside, -1f, 0.45f), "feet at floor level");
            var away = new Bounds(new Vector3(3f, 2.4f, 0f), new Vector3(1.6f, 2.8f, 2f));
            Assert.IsFalse(BeetleRules.IsStomp(beetle, away, -4f, 0.45f), "no overlap in x");
        }

        [Test]
        public void Beetle_SeesOnlyAhead_InRange()
        {
            Assert.IsTrue(BeetleRules.Sees(Vector2.zero, 1, new Vector2(5f, 0f), 7f, 2.5f));
            Assert.IsFalse(BeetleRules.Sees(Vector2.zero, 1, new Vector2(-5f, 0f), 7f, 2.5f), "behind");
            Assert.IsFalse(BeetleRules.Sees(Vector2.zero, 1, new Vector2(8f, 0f), 7f, 2.5f), "too far");
            Assert.IsFalse(BeetleRules.Sees(Vector2.zero, 1, new Vector2(3f, 4f), 7f, 2.5f), "on a ledge above");
        }

        [Test]
        public void Beetle_ChargeCycle_TelegraphsBeforeItCharges()
        {
            var t = Shipped().escarabajo;
            var c = new AttackCycle(t.telegraph, t.chargeTime, t.recover, t.cooldown);
            Assert.IsTrue(c.Begin());
            Assert.IsNull(c.Tick(EnemyCatalog.MinTelegraph - 0.01f));
            Assert.AreEqual(AttackPhase.Telegraph, c.Phase);
        }

        // ---------------------------------------------------------------- lurking root
        [Test]
        public void Root_StrikesUnderTheGolem_HeldByItsLeash()
        {
            Assert.AreEqual(3f, RootRules.StrikeX(0f, 3f, 6f));
            Assert.AreEqual(6f, RootRules.StrikeX(0f, 10f, 6f));
            Assert.AreEqual(-6f, RootRules.StrikeX(0f, -10f, 6f));
        }

        [Test]
        public void Root_StalksOnlyNearItsFloor()
        {
            Assert.IsTrue(RootRules.Stalks(Vector2.zero, new Vector2(4f, 0f), 7f, 3f));
            Assert.IsFalse(RootRules.Stalks(Vector2.zero, new Vector2(9f, 0f), 7f, 3f), "far");
            Assert.IsFalse(RootRules.Stalks(Vector2.zero, new Vector2(2f, 5f), 7f, 3f), "on a ledge high above");
            Assert.IsFalse(RootRules.Stalks(Vector2.zero, new Vector2(2f, -3f), 7f, 3f), "below its floor");
        }

        [Test]
        public void Root_CanBeHit_OnlyWhileOut()
        {
            Assert.IsFalse(RootRules.Exposed(AttackPhase.Ready));
            Assert.IsFalse(RootRules.Exposed(AttackPhase.Telegraph));
            Assert.IsTrue(RootRules.Exposed(AttackPhase.Active));
            Assert.IsTrue(RootRules.Exposed(AttackPhase.Recover));
            Assert.IsFalse(RootRules.Exposed(AttackPhase.Cooldown));
        }

        // ---------------------------------------------------------------- swarm
        [Test]
        public void Swarm_Count_IsClampedToTheDesign()
        {
            Assert.AreEqual(4, SwarmRules.Count(new EnjambreTuning { count = 2 }));
            Assert.AreEqual(6, SwarmRules.Count(new EnjambreTuning { count = 9 }));
        }

        [Test]
        public void Swarm_NestNeverReturns_OnceTheHeartIsHealed_OtherSwarmsDo()
        {
            var t = new EnjambreTuning { nests = new[] { "B5" } };
            Assert.IsTrue(SwarmRules.Spawns(t, "B5", false));
            Assert.IsFalse(SwarmRules.Spawns(t, "B5", true));
            Assert.IsTrue(SwarmRules.Spawns(t, "B9", true));
        }

        [Test]
        public void Swarm_WakesPastTheLine_TowardTheNest()
        {
            Assert.IsFalse(SwarmRules.Wakes(22f, 29f, 21.5f));
            Assert.IsTrue(SwarmRules.Wakes(22f, 29f, 22.5f));
            Assert.IsTrue(SwarmRules.Wakes(22f, 10f, 21f), "nest on the left: wakes going left");
            Assert.IsNull(SwarmRules.WakeX(new EnjambreTuning { wake = new SwarmWake[0] }, "B9"));
        }

        [Test]
        public void Swarm_OneAtATime_RoundRobin()
        {
            var alive = new[] { true, true, false, true };
            var ready = new[] { true, true, true, true };
            Assert.AreEqual(-1, SwarmRules.NextDiver(alive, ready, true, 0), "another is busy");
            Assert.AreEqual(1, SwarmRules.NextDiver(alive, ready, false, 0));
            Assert.AreEqual(3, SwarmRules.NextDiver(alive, ready, false, 1), "skips the dead one");
            Assert.AreEqual(0, SwarmRules.NextDiver(alive, ready, false, 3), "wraps round");
            Assert.AreEqual(-1, SwarmRules.NextDiver(new[] { false, false }, new[] { true, true }, false, 0));
        }
    }
}
