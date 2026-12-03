using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Lake enemies (design/zonas/lagos-turquesa.md, "Enemigos de los Lagos: de uno en uno"): the shipped
    /// tuning of the crab and the jellyfish; the crab's state machine (claws up, pinch, the front-only punish window, the
    /// shell that a landing never hurts); the jellyfish's drift and light-pulse clock.</summary>
    public sealed class LakeEnemyLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        static EnemyCatalog Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath));
        const float Dt = 0.02f;

        static void Run(CrabBrain b, float seconds, Vector2 crab, Vector2 golem)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) b.Tick(Dt, crab, golem);
        }

        // ---------------------------------------------------------------- shipped data
        [Test]
        public void ShippedConfig_Crab_MatchesSpec()
        {
            var c = Shipped().cangrejo;
            Assert.AreEqual(3, c.hits);
            Assert.AreEqual(1, c.damage);
            Assert.AreEqual(3f, c.triggerRange, 1e-4f);
            Assert.GreaterOrEqual(c.telegraph, 0.5f);
            Assert.AreEqual(0.6f, c.recover, 1e-4f);
            Assert.Greater(c.stompBounce, 0f);
            Assert.Greater(c.speed, 0f);
            Assert.IsNotEmpty(c.paint);
        }

        [Test]
        public void ShippedConfig_Jelly_MatchesSpec()
        {
            var m = Shipped().medusa;
            Assert.AreEqual(1, m.hits);
            Assert.AreEqual(1, m.damage);
            Assert.AreEqual(3f, m.bobPeriod, 0.5f);
            Assert.AreEqual(4f, m.interval, 0.5f);
            Assert.GreaterOrEqual(m.telegraph, 0.5f);
            Assert.AreEqual(2f, m.pulseRadius, 1e-4f);
            Assert.Less(m.telegraph + m.pulse, m.interval);
            Assert.IsNotEmpty(m.paint);
        }

        // ---------------------------------------------------------------- crab
        [Test]
        public void Crab_GolemFar_KeepsWalking()
        {
            var b = new CrabBrain(Shipped().cangrejo, 1);
            Run(b, 2f, Vector2.zero, new Vector2(6f, 0f));
            Assert.AreEqual(AttackPhase.Ready, b.Cycle.Phase);
            Assert.IsTrue(b.Patrolling);
        }

        [Test]
        public void Crab_GolemWithin3m_ClawsUpTowardIt_ThenPinch_ThenRecover_ThenCooldown()
        {
            var t = Shipped().cangrejo;
            var b = new CrabBrain(t, 1);
            var golem = new Vector2(-2.5f, 0f);
            Assert.AreEqual(AttackPhase.Telegraph, b.Tick(Dt, Vector2.zero, golem));
            Assert.AreEqual(-1, b.Facing, "it turns its claws to the golem");
            Run(b, t.telegraph - 2 * Dt, Vector2.zero, golem);
            Assert.AreEqual(AttackPhase.Telegraph, b.Cycle.Phase, "claws up lasts the whole telegraph");
            Run(b, 3 * Dt, Vector2.zero, golem);
            Assert.AreEqual(AttackPhase.Active, b.Cycle.Phase);
            Run(b, t.pinch, Vector2.zero, golem);
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Run(b, t.recover + Dt, Vector2.zero, golem);
            Assert.AreEqual(AttackPhase.Cooldown, b.Cycle.Phase);
        }

        [Test]
        public void Crab_PunchFromFront_LandsOnlyWhileRecovering()
        {
            var t = Shipped().cangrejo;
            var b = new CrabBrain(t, 1);
            var golem = new Vector2(2f, 0f);
            Assert.IsFalse(b.Takes(0f, 1f, false), "walking: the shell takes the punch");
            b.Tick(Dt, Vector2.zero, golem);
            Assert.IsFalse(b.Takes(0f, 1f, false), "claws up");
            Run(b, t.telegraph + Dt, Vector2.zero, golem);
            Assert.IsFalse(b.Takes(0f, 1f, false), "pinching");
            Run(b, t.pinch, Vector2.zero, golem);
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Assert.IsTrue(b.Takes(0f, 1f, false), "front, recovering");
            Assert.IsFalse(b.Takes(0f, -1f, false), "behind, recovering");
        }

        [Test]
        public void Crab_StompFromAbove_NeverHurtsIt()
        {
            var t = Shipped().cangrejo;
            Assert.AreEqual(0, CrabRules.StompHits(1));
            Assert.AreEqual(0, CrabRules.StompHits(3));
            foreach (AttackPhase p in System.Enum.GetValues(typeof(AttackPhase)))
            {
                Assert.IsFalse(CrabRules.Takes(p, 1, 0f, 0.5f, true), p.ToString());
                Assert.IsFalse(CrabRules.Takes(p, 1, 0f, 0f, true), p.ToString());
            }
            Assert.Greater(t.stompBounce, 0f, "the golem bounces off the shell");
        }

        [Test]
        public void Crab_PinchReaches_OnlyAhead()
        {
            var body = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1f, 2f));
            var ahead = new Bounds(new Vector3(1.6f, 1.5f, 0f), new Vector3(1f, 3f, 1f));
            var behind = new Bounds(new Vector3(-1.6f, 1.5f, 0f), new Vector3(1f, 3f, 1f));
            var far = new Bounds(new Vector3(4f, 1.5f, 0f), new Vector3(1f, 3f, 1f));
            Assert.IsTrue(CrabRules.PinchReaches(body, 1, ahead, 1.3f, 1.4f));
            Assert.IsFalse(CrabRules.PinchReaches(body, 1, behind, 1.3f, 1.4f));
            Assert.IsFalse(CrabRules.PinchReaches(body, 1, far, 1.3f, 1.4f));
            Assert.IsTrue(CrabRules.PinchReaches(body, -1, behind, 1.3f, 1.4f));
        }

        [Test]
        public void Crab_TurnIsIgnored_WhileAttacking()
        {
            var b = new CrabBrain(Shipped().cangrejo, 1);
            b.Turn(-1); Assert.AreEqual(-1, b.Facing);
            b.Tick(Dt, Vector2.zero, new Vector2(1f, 0f));
            b.Turn(-1); Assert.AreEqual(1, b.Facing);
        }

        // ---------------------------------------------------------------- jellyfish
        [Test]
        public void Jelly_Cycle_CalmThenGlowThenPulse_EveryInterval()
        {
            var m = Shipped().medusa;
            float glowStart = m.interval - m.pulse - m.telegraph, pulseStart = m.interval - m.pulse;
            Assert.AreEqual(JellyPhase.Calm, JellyRules.PhaseAt(m, 0f));
            Assert.AreEqual(JellyPhase.Calm, JellyRules.PhaseAt(m, glowStart - 0.01f));
            Assert.AreEqual(JellyPhase.Glow, JellyRules.PhaseAt(m, glowStart + 0.01f));
            Assert.AreEqual(JellyPhase.Glow, JellyRules.PhaseAt(m, pulseStart - 0.01f));
            Assert.AreEqual(JellyPhase.Pulse, JellyRules.PhaseAt(m, pulseStart + 0.01f));
            Assert.AreEqual(JellyPhase.Calm, JellyRules.PhaseAt(m, m.interval + 0.01f));
            Assert.AreEqual(JellyPhase.Pulse, JellyRules.PhaseAt(m, 2f * m.interval - 0.01f));
        }

        [Test]
        public void Jelly_GlowTell_LastsTheTelegraph_AndRises()
        {
            var m = Shipped().medusa;
            float glow = 0f, last = -1f;
            for (float t = 0f; t < m.interval; t += 0.01f)
            {
                if (JellyRules.PhaseAt(m, t) != JellyPhase.Glow) continue;
                glow += 0.01f;
                float k = JellyRules.GlowProgress(m, t);
                Assert.GreaterOrEqual(k, last); last = k;
            }
            Assert.AreEqual(m.telegraph, glow, 0.03f);
            Assert.GreaterOrEqual(glow, EnemyCatalog.MinTelegraph);
        }

        [Test]
        public void Jelly_Bob_IsASineOfItsPeriod()
        {
            var m = Shipped().medusa;
            Assert.AreEqual(0f, JellyRules.Bob(m, 0f), 1e-4f);
            Assert.AreEqual(m.bobY, JellyRules.Bob(m, m.bobPeriod * 0.25f), 1e-4f);
            Assert.AreEqual(-m.bobY, JellyRules.Bob(m, m.bobPeriod * 0.75f), 1e-4f);
            Assert.AreEqual(0f, JellyRules.Bob(m, m.bobPeriod), 1e-3f);
        }

        [Test]
        public void Jelly_Pulse_ReachesWithinItsRadiusOnly()
        {
            var golem = new Bounds(new Vector3(0f, 0f, 0f), new Vector3(1f, 3f, 1f));
            Assert.IsTrue(JellyRules.PulseReaches(new Vector3(2.4f, 0f, 0f), golem, 2f));
            Assert.IsFalse(JellyRules.PulseReaches(new Vector3(2.6f, 0f, 0f), golem, 2f));
        }
    }
}
