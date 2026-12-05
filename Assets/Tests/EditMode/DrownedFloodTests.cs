using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>M3's own mechanic, the flood (design/combate/jefes-mecanicas.md "M3"; Gameplay/DrownedFlood.cs): the tide's
    /// timing and smoothness, its cycle, the phase trigger, the water moveset and the reset.</summary>
    public sealed class DrownedFloodTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/ahogado.json";
        // M3 as built by tools/design/salas_aguas.py (as DrownedLogicTests)
        const float ArenaMin = 1f, ArenaMax = 43f, PitMin = 10f, PitMax = 34f;
        /// <summary>The golem's body height (GiantController.BodySize.y): the flood must cover it.</summary>
        const float GolemHeight = 2.3f;
        const float Dt = 1f / 60f;

        static DrownedConfig Shipped() => DrownedConfig.FromJson(File.ReadAllText(ConfigPath));

        static DrownedBrain Brain(DrownedConfig c, bool swims = true, float x = 22.5f) =>
            new(c, ArenaMin, ArenaMax, PitMin, PitMax, x) { FloodAllowed = swims };

        /// <summary>Engaged straight into phase 2 and run until the water is up; returns the states seen on the way.</summary>
        static List<DrownedState> ToHighWater(DrownedBrain b, float heroX = 30f)
        {
            var seen = new List<DrownedState>();
            b.Engage(); b.SetHealth(40f);
            for (float t = 0f; b.Tide.Phase != TidePhase.High && t < 15f; t += Dt)
            {
                b.Tick(Dt, heroX);
                if (seen.Count == 0 || seen[^1] != b.State) seen.Add(b.State);
            }
            return seen;
        }

        [Test]
        public void ShippedFlood_ParsesWithDesignedValues_AndFitsTheBodies()
        {
            var c = Shipped(); var f = c.flood;
            Assert.AreEqual(3.2f, f.depth, 1e-4f);
            Assert.AreEqual(1.4f, f.warn, 1e-4f);
            Assert.AreEqual(2.6f, f.rise, 1e-4f);
            Assert.AreEqual(11f, f.hold, 1e-4f);
            Assert.AreEqual(2.4f, f.drain, 1e-4f);
            Assert.AreEqual(9f, f.dry, 1e-4f);
            Assert.Greater(f.depth, GolemHeight, "the golem cannot stand with its head out: it swims");
            Assert.Less(f.depth, c.height, "she can always stand up out of it");
            Assert.That(f.rise, Is.InRange(2f, 3f), "a rise of 2-3 s");
            foreach (float tel in f.Telegraphs)
                Assert.GreaterOrEqual(c.Telegraph(tel, true), EnemyCatalog.MinTelegraph);
            Assert.Greater(f.breachRecover, c.riseRecover, "swimming is slower: the exposed float is longer than the land window");
            Assert.Greater(f.depth + f.breachAbove, f.depth, "the breach reaches over the surface");
        }

        [Test]
        public void Tide_StaysLow_UntilPhaseTwoBegins()
        {
            var t = new DrownedTide(Shipped().flood);
            for (int i = 0; i < 60 * 30; i++) t.Tick(Dt, true);
            Assert.AreEqual(TidePhase.Low, t.Phase);
            Assert.AreEqual(0f, t.Level);
            Assert.IsFalse(t.Started);
        }

        [Test]
        public void Tide_WarnsThenRisesSmoothly_InTheRiseTime()
        {
            var f = Shipped().flood;
            var t = new DrownedTide(f);
            t.Begin();
            Assert.AreEqual(TidePhase.Warning, t.Phase);
            float clock = 0f;
            while (t.Phase == TidePhase.Warning) { Assert.AreEqual(0f, t.Depth, "the level waits for the warning"); t.Tick(Dt, false); clock += Dt; }
            Assert.AreEqual(f.warn, clock, Dt * 1.5f);
            float prev = t.Depth, first = -1f, maxStep = 0f, riseClock = 0f;
            while (t.Phase == TidePhase.Rising)
            {
                t.Tick(Dt, false); riseClock += Dt;
                float step = t.Depth - prev;
                Assert.GreaterOrEqual(step, -1e-5f, "it only rises");
                if (first < 0f) first = step;
                maxStep = UnityEngine.Mathf.Max(maxStep, step);
                prev = t.Depth;
            }
            Assert.AreEqual(TidePhase.High, t.Phase);
            Assert.AreEqual(f.rise, riseClock, Dt * 1.5f);
            Assert.AreEqual(f.depth, t.Depth, 1e-4f);
            Assert.Less(first, 0.002f, "it starts gently: no snap");
            // smootherstep peaks at 1.875x the mean speed: never faster than that (no lift jerking up)
            Assert.LessOrEqual(maxStep, f.depth / f.rise * 1.875f * Dt * 1.02f);
        }

        [Test]
        public void Tide_HoldsThenDrainsOnlyBetweenAttacks_ThenRisesAgainAfterTheDryStretch()
        {
            var f = Shipped().flood;
            var t = new DrownedTide(f);
            t.Begin();
            while (t.Phase != TidePhase.High) t.Tick(Dt, false);
            for (float s = 0f; s < f.hold + 4f; s += Dt) t.Tick(Dt, false);
            Assert.AreEqual(TidePhase.High, t.Phase, "mid-attack the water waits");
            t.Tick(Dt, true);
            Assert.AreEqual(TidePhase.Draining, t.Phase);
            float clock = 0f, prev = t.Depth;
            while (t.Phase == TidePhase.Draining) { t.Tick(Dt, true); clock += Dt; Assert.LessOrEqual(t.Depth, prev + 1e-5f); prev = t.Depth; }
            Assert.AreEqual(f.drain, clock, Dt * 1.5f);
            Assert.AreEqual(TidePhase.Low, t.Phase);
            Assert.AreEqual(0f, t.Depth);
            for (float s = 0f; s < f.dry - 0.1f; s += Dt) t.Tick(Dt, true);
            Assert.AreEqual(TidePhase.Low, t.Phase, "the floor stays dry for the dry stretch");
            for (int i = 0; i < 12; i++) t.Tick(Dt, true);
            Assert.AreEqual(TidePhase.Warning, t.Phase, "then the next rumble");
        }

        [Test]
        public void Tide_Recede_DrainsFromWhereItIs_AndNeverRisesAgain()
        {
            var f = Shipped().flood;
            var t = new DrownedTide(f);
            t.Begin();
            while (t.Phase != TidePhase.Rising) t.Tick(Dt, false);
            for (float s = 0f; s < f.rise * 0.5f; s += Dt) t.Tick(Dt, false);
            float before = t.Depth;
            t.Recede();
            Assert.AreEqual(TidePhase.Draining, t.Phase);
            Assert.AreEqual(before, t.Depth, 1e-4f, "no jump when it turns");
            for (int i = 0; i < 60 * 40; i++) t.Tick(Dt, true);
            Assert.AreEqual(TidePhase.Low, t.Phase);
            Assert.AreEqual(0f, t.Depth);
            Assert.IsTrue(t.Stopped);
            t.Begin();
            Assert.AreEqual(TidePhase.Low, t.Phase);
        }

        [Test]
        public void PhaseTwo_OverflowStartsTheFlood_AndNoAttackStartsWhileTheLevelTurns()
        {
            var c = Shipped();
            var b = Brain(c);
            b.Engage();
            for (int i = 0; i < 60 * 5; i++) b.Tick(Dt, 30f);
            Assert.IsFalse(b.Tide.Started, "phase 1 is dry");
            var seen = ToHighWater(b);
            Assert.AreEqual(TidePhase.High, b.Tide.Phase);
            Assert.Contains(DrownedState.Overflow, seen);
            foreach (var s in seen)
                Assert.That(s, Is.EqualTo(DrownedState.Overflow).Or.EqualTo(DrownedState.Wade), "only the roar and the wait while the water comes");
        }

        [Test]
        public void WithoutAgua_PhaseTwoStaysDry()
        {
            var b = Brain(Shipped(), swims: false);
            b.Engage(); b.SetHealth(40f);
            for (int i = 0; i < 60 * 30; i++) b.Tick(Dt, 30f);
            Assert.IsFalse(b.Tide.Started);
            Assert.AreEqual(0f, b.Tide.Depth);
        }

        [Test]
        public void HighWater_SheSwimsUnder_AndOnlySurfacesToStrike()
        {
            var c = Shipped();
            var b = Brain(c);
            b.Forced = DrownedAttack.Rise;
            ToHighWater(b, 5f);
            CollectionAssert.DoesNotContain(b.Options(40f), DrownedAttack.Sweep, "no tentacles through deep water");
            CollectionAssert.Contains(b.Options(40f), DrownedAttack.Spit);
            for (float t = 0f; b.State == DrownedState.Wade && t < 5f; t += Dt)
            {
                Assert.IsTrue(b.Submerged, "under the surface between attacks");
                Assert.IsFalse(b.Hit(1f, out _), "a punch passes over her");
                b.Tick(Dt, 5f);
            }
            while (b.State != DrownedState.RiseTelegraph) b.Tick(Dt, 5f);
            Assert.AreEqual(5f, b.RiseX, 1e-4f, "the breach comes up under the hero, outside the pit too");
            Assert.Less(b.RiseX, PitMin);
            Assert.AreEqual(c.Telegraph(c.flood.breachTelegraph, true), b.TelegraphTime, 1e-4f);
            while (b.State != DrownedState.RiseRecover) b.Tick(Dt, 5f);
            Assert.AreEqual(c.flood.breachRecover, b.RecoverTime, 1e-4f);
            Assert.IsFalse(b.Submerged);
            Assert.IsTrue(b.Hit(1f, out _), "floating exposed after the breach: punches land");
        }

        [Test]
        public void TheFlood_WashesThePuddlesAway_AndGlobsInItMakeNone()
        {
            var b = Brain(Shipped());
            b.Engage(); b.SetHealth(40f);
            b.AddPuddle(20f);
            Assert.AreEqual(1, b.Puddles.Count);
            while (b.Tide.Phase != TidePhase.Rising) b.Tick(Dt, 30f);
            b.Tick(Dt, 30f);
            Assert.AreEqual(0, b.Puddles.Count);
            b.AddPuddle(25f);
            Assert.AreEqual(0, b.Puddles.Count);
        }

        [Test]
        public void Defeat_DrainsTheWater_AndARematchStartsLow()
        {
            var c = Shipped();
            var b = Brain(c);
            ToHighWater(b);
            while (b.Submerged) b.Tick(Dt, 30f); // wait until she surfaces
            while (!b.Hit(200f, out _)) b.Tick(Dt, 30f);
            Assert.AreEqual(DrownedState.Defeated, b.State);
            Assert.AreEqual(TidePhase.Draining, b.Tide.Phase);
            for (int i = 0; i < 60 * 10; i++) b.TickTide(Dt);
            Assert.AreEqual(0f, b.Tide.Depth);
            Assert.AreEqual(TidePhase.Low, b.Tide.Phase);
            // the room is reloaded (death, rematch): a new boss, a new tide, the water low
            var again = Brain(c);
            Assert.AreEqual(TidePhase.Low, again.Tide.Phase);
            Assert.AreEqual(0f, again.Tide.Depth);
            Assert.IsFalse(again.Tide.Started);
        }
    }
}
