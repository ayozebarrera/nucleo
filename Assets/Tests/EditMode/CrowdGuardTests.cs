using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The bosses' answer to a hero glued to them (Gameplay/CrowdGuard.cs; Story: jefes-castigo): the triggers,
    /// the transition table and the shipped tuning of the four floor bosses.</summary>
    public sealed class CrowdGuardTests
    {
        const float Dt = 1f / 60f;
        const float Far = 10f;

        static CrowdGuardConfig Cfg() => new() { hits = 5, chainGap = 0.9f, closeRange = 2.2f, closeTime = 2.6f, telegraph = 0.5f, active = 0.15f, recover = 0.7f, cooldown = 1.5f, minFree = 0f, reach = 2.4f, height = 1.4f };

        static void Run(CrowdGuard g, float seconds, float gap, bool free)
        {
            for (float t = 0f; t < seconds; t += Dt) g.Tick(Dt, gap, free);
        }

        // punches every `every` s, `n` times, the hero standing far (only the chain counts)
        static bool Punch(CrowdGuard g, int n, float every, bool free = true)
        {
            bool started = false;
            for (int i = 0; i < n; i++)
            {
                g.NoteHit();
                for (float t = 0f; t < every; t += Dt) started |= g.Tick(Dt, Far, free);
            }
            return started;
        }

        [Test]
        public void ChainOfHits_StartsTheWarning()
        {
            var g = new CrowdGuard(Cfg());
            Punch(g, 4, 0.3f);
            Assert.AreEqual(CrowdGuardState.Idle, g.State, "4 punches: not yet");
            g.NoteHit(); g.Tick(Dt, Far, true);
            Assert.AreEqual(CrowdGuardState.Telegraph, g.State);
        }

        [Test]
        public void PunchesWithPauses_NeverStartIt()
        {
            var g = new CrowdGuard(Cfg());
            Punch(g, 20, 1.0f); // a pause longer than chainGap after every punch
            Assert.AreEqual(CrowdGuardState.Idle, g.State);
        }

        [Test]
        public void StandingAtHisFeet_StartsIt_LeavingResets()
        {
            var g = new CrowdGuard(Cfg());
            Run(g, 2.0f, 1f, true);
            Run(g, 0.1f, 5f, true); // stepped away
            Run(g, 2.0f, 1f, true);
            Assert.AreEqual(CrowdGuardState.Idle, g.State);
            Run(g, 0.7f, 1f, true);
            Assert.AreEqual(CrowdGuardState.Telegraph, g.State);
        }

        [Test]
        public void Armed_WaitsForTheBossToBeFree()
        {
            var g = new CrowdGuard(Cfg());
            Punch(g, 5, 0.1f, false);
            Assert.AreEqual(CrowdGuardState.Idle, g.State, "the boss is mid-attack");
            Assert.IsTrue(g.Armed);
            Assert.IsTrue(g.Tick(Dt, Far, true));
            Assert.AreEqual(CrowdGuardState.Telegraph, g.State);
        }

        [Test]
        public void Transitions_TelegraphBurstRecoverIdle_ThenCooldown()
        {
            var c = Cfg();
            var g = new CrowdGuard(c) { Forced = true };
            Assert.IsTrue(g.Tick(Dt, Far, true));
            Assert.AreEqual(0.5f, g.TimeToBurst, 0.02f);
            Run(g, c.telegraph + Dt, Far, true);
            Assert.AreEqual(CrowdGuardState.Burst, g.State);
            Assert.IsTrue(g.Hurts);
            Run(g, c.active + Dt, Far, true);
            Assert.AreEqual(CrowdGuardState.Recover, g.State);
            Run(g, c.recover + Dt, Far, true);
            Assert.AreEqual(CrowdGuardState.Idle, g.State);
            Run(g, c.cooldown - 0.1f, Far, true);
            Assert.AreEqual(CrowdGuardState.Idle, g.State, "cooldown");
            Run(g, 0.2f, Far, true);
            Assert.AreEqual(CrowdGuardState.Telegraph, g.State);
        }

        [Test]
        public void Armed_WaitsUntilTheBossHasBeenFreeForMinFree()
        {
            var c = Cfg(); c.minFree = 0.6f;
            var g = new CrowdGuard(c) { Forced = true };
            Run(g, 0.5f, Far, true);
            Assert.AreEqual(CrowdGuardState.Idle, g.State, "just out of his own attack");
            Run(g, 0.2f, Far, true);
            Assert.AreEqual(CrowdGuardState.Telegraph, g.State);
        }

        [Test]
        public void Disabled_NeverAnswers()
        {
            var c = Cfg(); c.enabled = false;
            var g = new CrowdGuard(c);
            Punch(g, 30, 0.2f);
            Run(g, 5f, 0f, true);
            Assert.AreEqual(CrowdGuardState.Idle, g.State);
        }

        [Test]
        public void Area_CoversTheBodyAndReach_Gap_IsToTheEdge()
        {
            var g = new CrowdGuard(Cfg());
            var r = g.Area(10f, 1f, 2f);
            Assert.AreEqual(10f - 3.4f, r.xMin, 1e-4f);
            Assert.AreEqual(10f + 3.4f, r.xMax, 1e-4f);
            Assert.AreEqual(2f, r.yMin, 1e-4f);
            Assert.AreEqual(1.4f, r.height, 1e-4f);
            Assert.AreEqual(1.5f, CrowdGuard.Gap(12.5f, 10f, 1f), 1e-4f);
            Assert.AreEqual(0f, CrowdGuard.Gap(10.5f, 10f, 1f), 1e-4f);
        }

        [Test]
        public void Telegraph_NeverBelowTheMinimum()
        {
            var c = Cfg(); c.telegraph = 0.05f;
            Assert.GreaterOrEqual(new CrowdGuard(c).TelegraphTime, EnemyCatalog.MinTelegraph);
        }

        // Roadmap 0n (decided 2026-12-07): the anti-crowd burst is off in every boss: it punished the one thing the player
        // can do (punch him); only real attacks hurt. A disabled guard never arms, never braces, never hurts.
        [TestCase("Assets/Nucleo/Data/capataz.json")]
        [TestCase("Assets/Nucleo/Data/centinela-jefe.json")]
        [TestCase("Assets/Nucleo/Data/ahogado.json")]
        [TestCase("Assets/Nucleo/Data/sombra.json")]
        public void ShippedBosses_CrowdAnswerIsOff(string path)
        {
            var holder = new Holder();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), holder);
            Assert.IsFalse(holder.crowd.enabled);
            var g = new CrowdGuard(holder.crowd);
            for (int i = 0; i < 40; i++) { g.NoteHit(); Assert.IsFalse(g.Tick(0.1f, 0f, true)); }
            Assert.IsFalse(g.Busy); Assert.IsFalse(g.Braced); Assert.IsFalse(g.Hurts);
        }

        [System.Serializable]
        sealed class Holder { public CrowdGuardConfig crowd = new(); }
    }
}
