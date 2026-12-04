using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>La Sombra del núcleo (N2, the final boss): shipped tuning, the geometry rules and the state machine
    /// (docs/enemigos.md "La Sombra del núcleo"; design/concepto.md "Decisión de combate").</summary>
    public sealed class ShadowLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/sombra.json";
        // N2 as built by tools/design/salas_nucleo.py: inner walls at x = 1 and x = 59 (60 wide).
        const float ArenaMin = 1f, ArenaMax = 59f;
        static ShadowConfig Shipped() => ShadowConfig.FromJson(File.ReadAllText(ConfigPath));
        static ShadowBrain Brain(ShadowConfig c, float x = 30f) => new(c, ArenaMin, ArenaMax, x);

        static float RunUntil(ShadowBrain b, ShadowState state, float heroX, float limit = 30f, float dt = 1f / 60f)
        {
            float t = 0f;
            while (b.State != state && t < limit) { b.Tick(dt, heroX); t += dt; }
            return t;
        }

        [Test]
        public void ShippedConfig_ParsesWithDesignedValues()
        {
            var c = Shipped();
            Assert.AreEqual(2.2f, c.punchDamage, 1e-4f);
            Assert.AreEqual(1, c.damage, "1 heart per hit");
            Assert.AreEqual(66f, c.phase2Health, 1e-4f);
            Assert.AreEqual(33f, c.phase3Health, 1e-4f);
            Assert.AreEqual(6f, c.height, 1e-4f, "2.5 times the player's 2.4 m golem");
        }

        [Test]
        public void EveryTelegraph_IsAtLeastTheMinimum_InEveryPhase()
        {
            var c = Shipped();
            foreach (var t in c.Telegraphs)
                for (int ph = 1; ph <= 3; ph++)
                    Assert.GreaterOrEqual(c.Telegraph(t, ph), EnemyCatalog.MinTelegraph);
            Assert.GreaterOrEqual(c.Telegraph(0.05f, 3), EnemyCatalog.MinTelegraph, "the floor holds for tiny values too");
        }

        [Test]
        public void PunishWindows_AreLongerThanAPunch()
        {
            var c = Shipped();
            foreach (var r in new[] { c.punchRecover, c.stompRecover, c.chargeRecover, c.throwRecover, c.floorRecover })
                Assert.GreaterOrEqual(r, 1f);
            Assert.Greater(c.chargeCrashRecover, c.chargeRecover);
        }

        [Test]
        public void WavesAndCharge_AreLowEnoughToJump()
        {
            var c = Shipped();
            Assert.Less(c.shockHeight, 2.3f);
            Assert.Less(c.chargeHurtHeight, 2.3f);
            Assert.Less(c.spikeHeight, 2.3f);
        }

        [Test]
        public void PhaseFor_SplitsHealthInThirds()
        {
            var c = Shipped();
            Assert.AreEqual(1, ShadowRules.PhaseFor(100f, c));
            Assert.AreEqual(1, ShadowRules.PhaseFor(66.1f, c));
            Assert.AreEqual(2, ShadowRules.PhaseFor(66f, c));
            Assert.AreEqual(2, ShadowRules.PhaseFor(33.1f, c));
            Assert.AreEqual(3, ShadowRules.PhaseFor(33f, c));
        }

        [Test]
        public void Options_GrowWithThePhases()
        {
            var c = Shipped();
            var b = Brain(c);
            var p1 = b.Options(40f);
            CollectionAssert.DoesNotContain(p1, ShadowAttack.Charge);
            CollectionAssert.DoesNotContain(p1, ShadowAttack.Throw);
            CollectionAssert.DoesNotContain(p1, ShadowAttack.Floor);
            b.SetHealth(50f);
            var p2 = b.Options(40f);
            CollectionAssert.Contains(p2, ShadowAttack.Charge);
            CollectionAssert.Contains(p2, ShadowAttack.Throw);
            CollectionAssert.DoesNotContain(p2, ShadowAttack.Floor);
            b.SetHealth(20f);
            CollectionAssert.Contains(b.Options(40f), ShadowAttack.Floor);
        }

        [Test]
        public void FloorSections_LeaveSafeSectionsAsWide_AndCoverTheHero()
        {
            var c = Shipped();
            int par = ShadowRules.ParityUnder(20f, ArenaMin, ArenaMax, c.sectionWidth);
            var s = ShadowRules.FloorSections(ArenaMin, ArenaMax, c.sectionWidth, par);
            Assert.IsTrue(s.Any(v => v.x <= 20f && v.y >= 20f), "the hero's section corrupts: he has to move");
            for (int i = 1; i < s.Count; i++)
            {
                float gap = s[i].x - s[i - 1].y;
                Assert.AreEqual(s[0].y - s[0].x, gap, 1e-3f, "a safe section as wide as a corrupt one");
                Assert.Greater(gap, 2f, "wider than the golem");
            }
        }

        [Test]
        public void OrbSpots_StartOnTheHero_AndStayInside()
        {
            var xs = ShadowRules.OrbSpots(3f, 4, 3.2f, ArenaMin, ArenaMax);
            Assert.AreEqual(4, xs.Length);
            Assert.AreEqual(3f, xs[0], 1e-4f);
            foreach (var x in xs) Assert.That(x, Is.InRange(ArenaMin, ArenaMax));
        }

        [Test]
        public void LeapLift_StartsAndEndsOnTheFloor()
        {
            Assert.AreEqual(0f, ShadowRules.LeapLift(0f, 3.6f), 1e-4f);
            Assert.AreEqual(3.6f, ShadowRules.LeapLift(0.65f, 3.6f), 1e-3f);
            Assert.AreEqual(0f, ShadowRules.LeapLift(1f, 3.6f), 1e-4f);
        }

        [Test]
        public void Stomp_LandsWhereTheHeroStoodWhenAnnounced_AndRecovers()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = ShadowAttack.Stomp; b.Engage();
            float? landed = null; b.Stomped += x => landed = x;
            RunUntil(b, ShadowState.StompTelegraph, 22f);
            Assert.AreEqual(22f, b.StompX, 1e-3f);
            RunUntil(b, ShadowState.StompRecover, 10f); // the hero moved away: he still lands on the marked spot
            Assert.AreEqual(22f, landed ?? -1f, 1e-3f);
            Assert.AreEqual(0f, b.Lift, 1e-4f);
            RunUntil(b, ShadowState.Walk, 10f);
            Assert.AreEqual(ShadowState.Walk, b.State);
        }

        [Test]
        public void Punch_IsTelegraphedThenLunges()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = ShadowAttack.Punch; b.Engage();
            float tTel = RunUntil(b, ShadowState.PunchTelegraph, 26f);
            float x0 = b.X;
            float t = RunUntil(b, ShadowState.Punch, 26f);
            Assert.GreaterOrEqual(t + 1e-3f, c.punchTelegraph - 1f / 60f);
            RunUntil(b, ShadowState.PunchRecover, 26f);
            Assert.Less(b.X, x0, "lunged toward the hero (left)");
            Assert.Greater(tTel, 0f);
        }

        [Test]
        public void Charge_StopsShortOfTheWall()
        {
            var c = Shipped();
            var b = Brain(c, 40f); b.SetHealth(50f); b.Forced = ShadowAttack.Charge; b.Engage();
            RunUntil(b, ShadowState.ChargeRecover, 4f);
            Assert.GreaterOrEqual(b.X, ArenaMin + c.bodyWidth * 0.5f);
            Assert.IsTrue(b.ChargeCrash, "4 + 5 overshoot runs into the left wall");
        }

        [Test]
        public void PhaseShift_PlaysOnce_ThenTheNewMoveOpens()
        {
            var c = Shipped();
            var b = Brain(c); b.Engage();
            var shifts = new List<int>(); b.PhaseShifted += p => shifts.Add(p);
            b.Hit(40f); // 60: phase 2
            RunUntil(b, ShadowState.Shift, 10f);
            Assert.AreEqual(ShadowState.Shift, b.State);
            RunUntil(b, ShadowState.ChargeTelegraph, 10f);
            Assert.AreEqual(ShadowState.ChargeTelegraph, b.State, "phase 2 opens with the charge (hero far)");
            b.Hit(30f); // 30: phase 3
            RunUntil(b, ShadowState.FloorTelegraph, 20f);
            Assert.AreEqual(ShadowState.FloorTelegraph, b.State, "phase 3 opens with the corrupted floor");
            CollectionAssert.AreEqual(new[] { 2, 3 }, shifts);
        }

        [Test]
        public void Floor_KeepsHimKneelingThroughTheWarning()
        {
            var c = Shipped();
            var b = Brain(c); b.SetHealth(20f); b.Forced = ShadowAttack.Floor; b.Engage();
            List<Vector2> marked = null; b.FloorMarked += s => marked = s;
            RunUntil(b, ShadowState.FloorRecover, 20f);
            Assert.IsNotNull(marked);
            Assert.GreaterOrEqual(b.RecoverTime, c.floorWarn + c.floorActive + 1f);
        }

        [Test]
        public void NeverTheSameAttackTwiceInARow()
        {
            var c = Shipped();
            var b = Brain(c); b.SetHealth(20f); b.Engage();
            var seen = new List<ShadowState>();
            ShadowState last = b.State;
            for (int i = 0; i < 60 * 90; i++)
            {
                b.Tick(1f / 60f, 26f);
                if (b.State != last && b.IsTelegraph) seen.Add(b.State);
                last = b.State;
            }
            Assert.Greater(seen.Count, 6);
            for (int i = 1; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i]);
        }

        [Test]
        public void Defeat_IsFinal()
        {
            var b = Brain(Shipped()); b.Engage();
            Assert.IsTrue(b.Hit(200f));
            Assert.AreEqual(ShadowState.Defeated, b.State);
            Assert.IsFalse(b.Hit(1f));
            b.Tick(1f, 10f);
            Assert.AreEqual(ShadowState.Defeated, b.State);
        }
    }
}
