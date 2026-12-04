using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>El Ahogado (M3): shipped tuning, the geometry rules and the state machine (docs/enemigos.md "El Ahogado";
    /// design/concepto.md "Decisión de combate").</summary>
    public sealed class DrownedLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/ahogado.json";
        // M3 as built by tools/design/salas_aguas.py: inner walls at x = 1 and x = 43; the drowned pit under the grate
        // spans x = 10..34.
        const float ArenaMin = 1f, ArenaMax = 43f, PitMin = 10f, PitMax = 34f;
        static DrownedConfig Shipped() => DrownedConfig.FromJson(File.ReadAllText(ConfigPath));

        static DrownedBrain Brain(DrownedConfig c, float x = 22.5f) => new(c, ArenaMin, ArenaMax, PitMin, PitMax, x);

        static float RunUntil(DrownedBrain b, DrownedState state, float heroX, float limit = 20f, float dt = 1f / 60f)
        {
            float t = 0f;
            while (b.State != state && t < limit) { b.Tick(dt, heroX); t += dt; }
            return t;
        }

        [Test]
        public void ShippedConfig_ParsesWithDesignedValues()
        {
            var c = Shipped();
            Assert.AreEqual(2.6f, c.punchDamage, 1e-4f);
            Assert.AreEqual(1, c.damage, "1 heart per hit");
            Assert.AreEqual(50f, c.phase2Health, 1e-4f);
            Assert.AreEqual(2, c.spitCount);
            Assert.AreEqual(3, c.spitCountPhase2);
        }

        [Test]
        public void EveryTelegraph_IsAtLeastTheMinimum_InBothPhases()
        {
            var c = Shipped();
            foreach (var t in c.Telegraphs)
            {
                Assert.GreaterOrEqual(c.Telegraph(t, false), EnemyCatalog.MinTelegraph);
                Assert.GreaterOrEqual(c.Telegraph(t, true), EnemyCatalog.MinTelegraph);
            }
            Assert.GreaterOrEqual(c.Telegraph(0.1f, true), EnemyCatalog.MinTelegraph);
            Assert.GreaterOrEqual(c.spitFlight, EnemyCatalog.MinTelegraph, "a glob in the air is its own warning");
        }

        [Test]
        public void PunishWindows_AreLongerThanAPunch_AndTheSweepIsJumpable()
        {
            var c = Shipped();
            Assert.GreaterOrEqual(c.riseRecover, 1f);
            Assert.GreaterOrEqual(c.sweepRecover, 1f);
            Assert.GreaterOrEqual(c.spitRecover, 1f);
            Assert.Less(c.sweepHeight, new GiantMotorConfig().jumpHeight * 0.6f, "the hero clears the tentacles with a jump");
            Assert.Greater(c.puddleSlow, 0.3f, "a puddle slows, never pins the hero");
            Assert.LessOrEqual(c.puddleSlow, 1f);
        }

        [Test]
        public void RiseSpot_FollowsTheHero_InsideThePit()
        {
            Assert.AreEqual(20f, DrownedRules.RiseSpot(20f, PitMin, PitMax, 2.4f), 1e-4f);
            Assert.AreEqual(PitMin + 1.2f, DrownedRules.RiseSpot(3f, PitMin, PitMax, 2.4f), 1e-4f, "hero on the rock: the pit's edge");
            Assert.AreEqual(PitMax - 1.2f, DrownedRules.RiseSpot(42f, PitMin, PitMax, 2.4f), 1e-4f);
        }

        [Test]
        public void Sweep_StartsBehindTheHero_AndRunsTowardTheBoss()
        {
            var (x, dir) = DrownedRules.SweepStart(10f, 30f, ArenaMin, ArenaMax, 1.2f);
            Assert.AreEqual(ArenaMax - 1.2f, x, 1e-4f);
            Assert.AreEqual(-1, dir);
            Assert.Greater(x, 30f, "it starts past the hero");
            (x, dir) = DrownedRules.SweepStart(30f, 10f, ArenaMin, ArenaMax, 1.2f);
            Assert.AreEqual(ArenaMin + 1.2f, x, 1e-4f);
            Assert.AreEqual(1, dir);
            Assert.IsTrue(DrownedRules.SweepDone(DrownedRules.SweepFront(2.2f, 1, 11f, 3f), 1, 30f));
            Assert.IsFalse(DrownedRules.SweepDone(DrownedRules.SweepFront(2.2f, 1, 11f, 1f), 1, 30f));
        }

        [Test]
        public void SpitTargets_AreSpacedAroundTheHero_AndStayInside()
        {
            var xs = DrownedRules.SpitTargets(20f, 3, 3.2f, 2f, 42f);
            CollectionAssert.AreEqual(new[] { 16.8f, 20f, 23.2f }, xs.Select(v => Mathf.Round(v * 10f) / 10f).ToArray());
            xs = DrownedRules.SpitTargets(2.5f, 3, 3.2f, 2f, 42f);
            Assert.AreEqual(2f, xs[0], 1e-4f, "shifted, not squeezed");
            Assert.AreEqual(3.2f, xs[1] - xs[0], 1e-4f);
            Assert.AreEqual(0, DrownedRules.SpitTargets(10f, 0, 3f, 0f, 40f).Length);
        }

        [Test]
        public void GlobArc_StartsAndEndsOnItsPoints_AndRisesBetween()
        {
            var a = new Vector2(10f, 3f); var b = new Vector2(20f, 0f);
            Assert.AreEqual(a, DrownedRules.GlobAt(a, b, 3f, 0f));
            Assert.AreEqual(b, DrownedRules.GlobAt(a, b, 3f, 1f));
            Assert.Greater(DrownedRules.GlobAt(a, b, 3f, 0.5f).y, 3f);
        }

        [Test]
        public void Puddles_SlowOnlyOnTheFloor_AndInside()
        {
            var ps = new List<DrownedPuddle> { new(10f, 2f, 1f), new(20f, 2f, 0f) };
            Assert.AreEqual(0.6f, DrownedRules.SpeedScale(10.9f, true, ps, 0.6f), 1e-4f);
            Assert.AreEqual(1f, DrownedRules.SpeedScale(10.9f, false, ps, 0.6f), 1e-4f, "jumping over it");
            Assert.AreEqual(1f, DrownedRules.SpeedScale(12f, true, ps, 0.6f), 1e-4f);
            Assert.AreEqual(1f, DrownedRules.SpeedScale(20f, true, ps, 0.6f), 1e-4f, "a dried puddle");
        }

        [Test]
        public void Rise_SinksMarksUnderTheHeroRisesThenRecovers()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = DrownedAttack.Rise; b.Engage();
            float risenAt = -1f; b.Risen += x => risenAt = x;
            RunUntil(b, DrownedState.Sink, 15f);
            Assert.AreEqual(DrownedState.Sink, b.State);
            Assert.IsTrue(b.Submerged);
            Assert.IsFalse(b.Hit(10f, out _), "a punch passes over the submerged body");
            Assert.AreEqual(100f, b.Health, 1e-4f);
            RunUntil(b, DrownedState.RiseTelegraph, 15f);
            Assert.AreEqual(15f, b.RiseX, 1e-4f);
            Assert.GreaterOrEqual(b.TelegraphTime, EnemyCatalog.MinTelegraph);
            RunUntil(b, DrownedState.RiseRecover, 15f);
            Assert.AreEqual(15f, risenAt, 1e-4f);
            Assert.AreEqual(15f, b.X, 1e-4f);
            Assert.IsTrue(b.Hit(1f, out _), "the punish window: punches land");
            RunUntil(b, DrownedState.Wade, 15f);
            Assert.AreEqual(DrownedState.Wade, b.State);
        }

        [Test]
        public void Phase2Rise_ThrowsTwoPuddles()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = DrownedAttack.Rise; b.Engage(); b.SetHealth(40f);
            RunUntil(b, DrownedState.RiseRecover, 20f);
            Assert.AreEqual(2, b.Puddles.Count);
            Assert.AreEqual(c.puddleTimePhase2, b.Puddles[0].life, 0.05f);
        }

        [Test]
        public void Sweep_RunsFromTheFarWallToTheBoss_ThenRecovers()
        {
            var c = Shipped();
            var b = Brain(c, 10f); b.Forced = DrownedAttack.Sweep; b.Engage();
            int started = 0; b.SweepStarted += (x, d) => started++;
            RunUntil(b, DrownedState.SweepTelegraph, 30f);
            Assert.AreEqual(ArenaMax - c.sweepWallMargin, b.SweepX, 1e-4f);
            Assert.AreEqual(-1, b.SweepDir);
            RunUntil(b, DrownedState.Sweep, 30f);
            Assert.AreEqual(1, started);
            float t = RunUntil(b, DrownedState.SweepRecover, 30f);
            Assert.AreEqual((ArenaMax - c.sweepWallMargin - b.X) / c.sweepSpeed + c.sweepLinger, t, 0.05f);
        }

        [Test]
        public void Spit_ThrowsTwoGlobs_ThreeInPhase2_AndGlobsMakePuddles()
        {
            var c = Shipped();
            var b = Brain(c, 10f); b.Forced = DrownedAttack.Spit; b.Engage();
            float[] got = null; b.Spat += xs => got = xs;
            RunUntil(b, DrownedState.Spit, 30f);
            Assert.AreEqual(2, got.Length);
            b.AddPuddle(got[0]);
            Assert.AreEqual(1, b.Puddles.Count);
            Assert.AreEqual(c.puddleTime, b.Puddles[0].life, 1e-4f);
            for (int i = 0; i < 400; i++) b.Tick(1f / 60f, 30f);
            Assert.AreEqual(0, b.Puddles.Count, "puddles dry up");
            var b2 = Brain(c, 10f); b2.Forced = DrownedAttack.Spit; b2.Engage(); b2.SetHealth(30f);
            b2.Spat += xs => got = xs;
            RunUntil(b2, DrownedState.Spit, 30f);
            Assert.AreEqual(3, got.Length);
        }

        [Test]
        public void Options_NeverRepeat_AndDependOnDistance()
        {
            var c = Shipped();
            var b = Brain(c, 20f); b.Engage();
            CollectionAssert.AreEquivalent(new[] { DrownedAttack.Rise, DrownedAttack.Sweep }, b.Options(21f), "close: no spit");
            CollectionAssert.AreEquivalent(new[] { DrownedAttack.Rise, DrownedAttack.Sweep, DrownedAttack.Spit }, b.Options(30f));
            var seen = new List<DrownedAttack>();
            DrownedState prev = b.State;
            for (int i = 0; i < 60 * 60; i++)
            {
                b.Tick(1f / 60f, 32f);
                if (b.State != prev && b.State is DrownedState.Sink or DrownedState.SweepTelegraph or DrownedState.SpitTelegraph)
                    seen.Add(b.State == DrownedState.Sink ? DrownedAttack.Rise : b.State == DrownedState.SweepTelegraph ? DrownedAttack.Sweep : DrownedAttack.Spit);
                prev = b.State;
            }
            Assert.Greater(seen.Count, 5);
            for (int i = 1; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i], "never the same twice in a row");
        }

        [Test]
        public void Defeat_IsFinal_AndClearsThePuddles()
        {
            var c = Shipped();
            var b = Brain(c); b.Engage();
            b.AddPuddle(20f);
            Assert.IsTrue(b.Hit(200f, out bool beaten));
            Assert.IsTrue(beaten);
            Assert.AreEqual(DrownedState.Defeated, b.State);
            Assert.AreEqual(0, b.Puddles.Count);
            b.Tick(1f, 20f);
            Assert.AreEqual(DrownedState.Defeated, b.State);
            Assert.IsFalse(b.Hit(1f, out _));
        }
    }
}
