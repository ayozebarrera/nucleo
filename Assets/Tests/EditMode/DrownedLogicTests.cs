using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>El Ahogado (M3), the frog: shipped tuning, the jump and puddle rules and the state machine
    /// (design/combate/jefes-mecanicas.md "M3 — El Ahogado: la rana"; design/concepto.md "Decisión de combate").</summary>
    public sealed class DrownedLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/ahogado.json";
        // M3 as built by tools/design/salas_aguas.py: inner walls at x = 1 and x = 43 (the grate x = 10..34 is kept by
        // the constructor for the call site; the frog fights on the whole floor).
        const float ArenaMin = 1f, ArenaMax = 43f, PitMin = 10f, PitMax = 34f;
        const float Dt = 1f / 60f;
        static DrownedConfig Shipped() => DrownedConfig.FromJson(File.ReadAllText(ConfigPath));

        static DrownedBrain Brain(DrownedConfig c, float x = 22.5f) => new(c, ArenaMin, ArenaMax, PitMin, PitMax, x);

        static float RunUntil(DrownedBrain b, DrownedState state, float heroX, float limit = 20f)
        {
            float t = 0f;
            while (b.State != state && t < limit) { b.Tick(Dt, heroX); t += Dt; }
            return t;
        }

        // ------------------------------------------------------------------ tuning
        [Test]
        public void ShippedConfig_ParsesWithDesignedValues()
        {
            var c = Shipped();
            Assert.AreEqual(1.43f, c.punchDamage, 1e-4f);
            Assert.AreEqual(1, c.damage, "1 heart per hit");
            Assert.AreEqual(2, BossDamage.Hearts(c.stompHearts, c.damage), "the stomp's body is a big attack");
            Assert.AreEqual(50f, c.phase2Health, 1e-4f);
            Assert.AreEqual(2, c.spitCount);
            Assert.AreEqual(3, c.spitCountPhase2, "phase 2: a fan of three");
            Assert.AreEqual(2f, c.slipDamageMult, 1e-4f);
            Assert.Greater(c.hopCountMaxPhase2, c.hopCountMax, "phase 2: longer chains");
        }

        [Test]
        public void EveryTelegraph_IsAtLeastTheMinimum_AndShort()
        {
            var c = Shipped();
            foreach (var t in c.Telegraphs)
            {
                Assert.GreaterOrEqual(c.Telegraph(t, false), EnemyCatalog.MinTelegraph);
                Assert.GreaterOrEqual(c.Telegraph(t, true), EnemyCatalog.MinTelegraph);
                Assert.LessOrEqual(t, 0.6f, "SPEED: readable but short tells");
            }
            Assert.GreaterOrEqual(c.spitFlight, EnemyCatalog.MinTelegraph, "a glob in the air is its own warning");
            float locked = (1f - c.stompTrack) * DrownedRules.AirTime(c.stompHeight, c.gravity);
            Assert.GreaterOrEqual(locked, EnemyCatalog.MinTelegraph, "once the stomp's spot locks, there is time to leave it");
        }

        [Test]
        public void PunishWindows_AreGenerous_TheWavesAreJumpable_ThePausesShort()
        {
            var c = Shipped();
            Assert.GreaterOrEqual(c.stompRecover, 1f);
            Assert.GreaterOrEqual(c.slipTime, 1.5f, "the slip is the big opening");
            Assert.AreEqual(0, c.slipHits, "roadmap 0aa: no punch cap, the slip lasts its whole time");
            Assert.Less(c.waveHeight, new GiantMotorConfig().jumpHeight * 0.6f, "the hero clears the waves with a jump");
            Assert.LessOrEqual(c.poiseMax, 0.5f, "SPEED: little idle between moves");
            Assert.LessOrEqual(c.hopCrouchMax + DrownedRules.AirTime(c.hopHeightMax, c.gravity) + c.hopLandMax, 1f, "a hop is quick");
        }

        // ------------------------------------------------------------------ rules
        [Test]
        public void Jumps_AreParabolas_AirTimeFollowsTheApex()
        {
            Assert.AreEqual(0f, DrownedRules.JumpHeight(3f, 0f), 1e-5f);
            Assert.AreEqual(3f, DrownedRules.JumpHeight(3f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, DrownedRules.JumpHeight(3f, 1f), 1e-5f);
            Assert.AreEqual(2f * Mathf.Sqrt(2f * 2f / 40f), DrownedRules.AirTime(2f, 40f), 1e-5f);
            Assert.Greater(DrownedRules.AirTime(6f, 38f), DrownedRules.AirTime(1f, 38f));
        }

        [Test]
        public void SlipOn_FindsTheNearestLivePuddle_WithinReach()
        {
            var ps = new List<DrownedPuddle> { new(10f, 2f, 1f), new(13f, 2f, 1f), new(20f, 2f, 0f) };
            Assert.AreEqual(0, DrownedRules.SlipOn(10.4f, ps, 0.5f));
            Assert.AreEqual(0, DrownedRules.SlipOn(11.4f, ps, 0.5f), "half width + reach");
            Assert.AreEqual(1, DrownedRules.SlipOn(11.6f, ps, 0.5f), "the nearer one");
            Assert.AreEqual(-1, DrownedRules.SlipOn(16f, ps, 0.5f));
            Assert.AreEqual(-1, DrownedRules.SlipOn(20f, ps, 0.5f), "a dried puddle");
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

        // ------------------------------------------------------------------ moves
        [Test]
        public void HopChains_VaryInLengthApexAndRhythm_AndNeverLandOnTheHero()
        {
            var c = Shipped();
            var b = Brain(c, 24f); b.Forced = DrownedAttack.Spit; b.Engage();
            const float hero = 30f;
            var chains = new List<int>(); var apex = new List<float>(); var crouch = new List<float>(); var landings = new List<float>();
            int hops = 0;
            b.TookOff += (from, to, big) => { if (!big && b.State == DrownedState.Hop) { hops++; apex.Add(b.JumpApex); crouch.Add(b.JumpCrouch); } };
            b.Landed += (x, big) => { if (!big) landings.Add(x); };
            var prev = b.State;
            for (float t = 0f; t < 90f; t += Dt)
            {
                b.Tick(Dt, hero);
                if (b.State == DrownedState.SpitTelegraph && prev != DrownedState.SpitTelegraph) { if (hops > 0) chains.Add(hops); hops = 0; }
                prev = b.State;
            }
            Assert.Greater(chains.Count, 8);
            Assert.That(chains, Is.All.InRange(c.hopCountMin, c.hopCountMax));
            Assert.Greater(chains.Distinct().Count(), 1, "chain lengths vary");
            Assert.Greater(apex.Select(a => Mathf.Round(a * 20f)).Distinct().Count(), 5, "apexes vary");
            Assert.Greater(crouch.Select(a => Mathf.Round(a * 100f)).Distinct().Count(), 3, "crouches vary: never a metronome");
            Assert.That(landings.Select(x => Mathf.Abs(x - hero)), Is.All.GreaterThanOrEqualTo(c.keepFromHero - 1e-3f));
        }

        [Test]
        public void Phase2_ChainsRunLonger()
        {
            var c = Shipped();
            var b = Brain(c, 24f); b.Forced = DrownedAttack.Spit; b.Engage(); b.SetHealth(40f);
            int hops = 0, longest = 0;
            b.TookOff += (from, to, big) => { if (!big && b.State == DrownedState.Hop) hops++; };
            var prev = b.State;
            for (float t = 0f; t < 120f; t += Dt)
            {
                b.Tick(Dt, 30f);
                if (b.State == DrownedState.SpitTelegraph && prev != DrownedState.SpitTelegraph) { longest = Mathf.Max(longest, hops); hops = 0; }
                prev = b.State;
            }
            Assert.Greater(longest, c.hopCountMax);
            Assert.LessOrEqual(longest, c.hopCountMaxPhase2);
        }

        [Test]
        public void FarHero_SheLeaps_InABigArc()
        {
            var c = Shipped();
            var b = Brain(c, 5f); b.Forced = DrownedAttack.Spit; b.Engage();
            bool big = false; float to = 0f; b.TookOff += (f, t, g) => { big = g; to = t; };
            RunUntil(b, DrownedState.Leap, 35f);
            Assert.AreEqual(DrownedState.Leap, b.State);
            float top = 0f;
            for (int i = 0; i < 200 && b.State == DrownedState.Leap; i++) { b.Tick(Dt, 35f); top = Mathf.Max(top, b.Height); }
            Assert.IsTrue(big);
            Assert.AreEqual(c.leapHeight, top, 0.1f);
            Assert.GreaterOrEqual(Mathf.Abs(to - 35f), c.keepFromHero - 1e-3f);
        }

        [Test]
        public void Hops_StepAroundHerOwnPuddles()
        {
            var c = Shipped();
            var b = Brain(c, 24f); b.Forced = DrownedAttack.Spit; b.Engage();
            int hops = 0, slips = 0;
            b.TookOff += (f, t, big) => { if (b.State == DrownedState.Hop) hops++; };
            for (float t = 0f; t < 60f; t += Dt)
            {
                if (b.Puddles.Count == 0) foreach (var x in new[] { 18f, 21f, 24f, 34f, 37f }) b.AddPuddle(x);
                var before = b.State;
                b.Tick(Dt, 30f);
                if (before == DrownedState.Hop && b.State == DrownedState.Slipped) slips++;
            }
            Assert.Greater(hops, 20);
            Assert.AreEqual(0, slips, "only the big landings catch her");
        }

        // ------------------------------------------------------------------ the stomp and the slip
        [Test]
        public void Stomp_FollowsTheHero_ThenLocks_AndLandsDryIntoItsWindow()
        {
            var c = Shipped();
            var b = Brain(c, 24f); b.Forced = DrownedAttack.Stomp; b.Engage();
            float landed = float.NaN; bool slipped = true; b.Stomped += (x, s) => { landed = x; slipped = s; };
            RunUntil(b, DrownedState.StompAir, 30f);
            Assert.AreEqual(DrownedState.StompAir, b.State);
            float lockedAt = float.NaN;
            while (b.State == DrownedState.StompAir)
            {
                float hero = b.StompLocked ? 20f : 30f;       // the hero runs off once the spot locks
                if (b.StompLocked && float.IsNaN(lockedAt)) lockedAt = b.StompTargetX;
                b.Tick(Dt, hero);
            }
            Assert.AreEqual(30f, lockedAt, 1e-3f);
            Assert.AreEqual(30f, landed, 1e-3f, "it lands where it locked, not on the fleeing hero");
            Assert.IsFalse(slipped);
            Assert.AreEqual(DrownedState.StompRecover, b.State);
            Assert.IsTrue(b.InOpening);
        }

        [Test]
        public void Stomp_OntoHerOwnPuddle_Slips_UsesItUp_AndDoublesTheDamage()
        {
            var c = Shipped();
            var b = Brain(c, 24f); b.Forced = DrownedAttack.Stomp; b.Engage();
            bool slipped = false; float used = float.NaN; int recomposed = 0;
            b.Stomped += (x, s) => slipped = s;
            b.PuddleUsed += x => used = x;
            b.Recomposed += () => recomposed++;
            RunUntil(b, DrownedState.StompTelegraph, 30f);
            b.AddPuddle(30.4f); b.AddPuddle(14f);
            RunUntil(b, DrownedState.Slipped, 30f, 5f);
            Assert.AreEqual(DrownedState.Slipped, b.State);
            Assert.IsTrue(slipped);
            Assert.AreEqual(30.4f, used, 1e-3f);
            Assert.AreEqual(1, b.Puddles.Count, "that puddle is used up, the other stays");
            Assert.AreEqual(14f, b.Puddles[0].x, 1e-3f);
            float h = b.Health;
            Assert.IsTrue(b.Hit(1f, out _));
            Assert.AreEqual(h - c.slipDamageMult, b.Health, 1e-4f, "punches do double damage on her back");
            for (int i = 1; i < 8; i++) Assert.IsTrue(b.Hit(1f, out _));
            Assert.AreEqual(0, recomposed, "roadmap 0aa: hitting fast never ends the slip");
            Assert.AreEqual(DrownedState.Slipped, b.State);
        }

        [Test]
        public void Slip_LastsItsTime_ThenSheIsUp()
        {
            var c = Shipped();
            var b = Brain(c, 24f); b.Forced = DrownedAttack.Stomp; b.Engage();
            RunUntil(b, DrownedState.StompTelegraph, 30f);
            b.AddPuddle(30f);
            RunUntil(b, DrownedState.Slipped, 30f, 5f);
            float t = RunUntil(b, DrownedState.Wade, 30f, 5f);
            Assert.AreEqual(c.slipTime, t, 0.05f);
        }

        [Test]
        public void Leap_OntoAPuddle_SlipsToo()
        {
            var c = Shipped();
            var b = Brain(c, 5f); b.Forced = DrownedAttack.Spit; b.Engage();
            b.AddPuddle(27f); b.AddPuddle(33.9f);   // both of the leap's landing bands around a hero at 30
            RunUntil(b, DrownedState.Leap, 30f);
            RunUntil(b, DrownedState.Slipped, 30f, 3f);
            Assert.AreEqual(DrownedState.Slipped, b.State);
            Assert.AreEqual(1, b.Puddles.Count);
        }

        // ------------------------------------------------------------------ attacks
        [Test]
        public void Spit_ThrowsTwoGlobs_ThreeInPhase2_AndGlobsMakePuddles()
        {
            var c = Shipped();
            var b = Brain(c, 10f); b.Forced = DrownedAttack.Spit; b.Engage();
            float[] got = null; b.Spat += xs => got = xs;
            RunUntil(b, DrownedState.Spit, 16f, 30f);
            Assert.AreEqual(2, got.Length);
            b.AddPuddle(got[0]);
            Assert.AreEqual(1, b.Puddles.Count);
            Assert.AreEqual(c.puddleTime, b.Puddles[0].life, 1e-4f);
            for (float t = 0f; t < c.puddleTime + 0.2f; t += Dt) b.Tick(Dt, 30f);
            Assert.AreEqual(0, b.Puddles.Count, "puddles dry up");
            var b2 = Brain(c, 10f); b2.Forced = DrownedAttack.Spit; b2.Engage(); b2.SetHealth(30f);
            b2.Spat += xs => got = xs;
            RunUntil(b2, DrownedState.Spit, 16f, 30f);
            Assert.AreEqual(3, got.Length);
        }

        [Test]
        public void HeroStuckToHer_SheStillSpitsOften_FromAHopBack()
        {
            // roadmap 0q: she spat only 1–2 times a fight because the spit needed the golem 4 m away
            var c = Shipped();
            var b = Brain(c, 22f); b.Engage();
            int spits = 0, attacks = 0;
            DrownedState prev = b.State;
            for (float t = 0f; t < 60f; t += Dt)
            {
                float hero = Mathf.Clamp(b.X + 1.5f, ArenaMin + 1f, ArenaMax - 1f); // glued to her
                b.Tick(Dt, hero);
                if (b.State != prev && b.State is DrownedState.StompTelegraph or DrownedState.SpitTelegraph) attacks++;
                if (b.State != prev && b.State == DrownedState.SpitTelegraph) spits++;
                prev = b.State;
            }
            Assert.GreaterOrEqual(attacks, 10);
            Assert.GreaterOrEqual(spits, attacks / 3, $"she spits often ({spits} of {attacks})");
        }

        [Test]
        public void Options_NeverRepeat_AndTheSpitIsAlwaysOpen()
        {
            var c = Shipped();
            var b = Brain(c, 20f); b.Engage();
            CollectionAssert.AreEquivalent(new[] { DrownedAttack.Stomp, DrownedAttack.Spit }, b.Options(21f), "close: she hops back to spit (roadmap 0q)");
            CollectionAssert.AreEquivalent(new[] { DrownedAttack.Stomp, DrownedAttack.Spit }, b.Options(30f));
            var seen = new List<DrownedAttack>();
            DrownedState prev = b.State;
            for (float t = 0f; t < 60f; t += Dt)
            {
                b.Tick(Dt, b.X < 22f ? 32f : 12f);  // the hero keeps his distance
                if (b.State != prev && b.State is DrownedState.StompTelegraph or DrownedState.SpitTelegraph)
                    seen.Add(b.State == DrownedState.StompTelegraph ? DrownedAttack.Stomp : DrownedAttack.Spit);
                prev = b.State;
            }
            Assert.Greater(seen.Count, 5);
            Assert.Contains(DrownedAttack.Spit, seen);
            for (int i = 1; i < seen.Count; i++)
                if (seen[i] == DrownedAttack.Spit) Assert.AreNotEqual(DrownedAttack.Spit, seen[i - 1], "never the spit twice in a row");
        }

        [Test]
        public void ForcedCycle_RunsItsAttacksInOrder()
        {
            var c = Shipped();
            var b = Brain(c, 20f); b.ForcedCycle = new[] { DrownedAttack.Spit, DrownedAttack.Stomp }; b.Engage();
            var seen = new List<DrownedState>();
            DrownedState prev = b.State;
            for (float t = 0f; t < 30f && seen.Count < 4; t += Dt)
            {
                b.Tick(Dt, 30f);
                if (b.State != prev && b.State is DrownedState.StompTelegraph or DrownedState.SpitTelegraph) seen.Add(b.State);
                prev = b.State;
            }
            CollectionAssert.AreEqual(new[] { DrownedState.SpitTelegraph, DrownedState.StompTelegraph, DrownedState.SpitTelegraph, DrownedState.StompTelegraph }, seen);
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
