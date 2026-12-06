using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>R9's own mechanic (design/combate/jefes-mecanicas.md, "R9, El Último Centinela"): the phase-2 pillars
    /// grind up and are platforms, a landing on his head from above stuns him (×2), and he cracks the pillar a hero camps
    /// on; it crumbles and reforms.</summary>
    public sealed class WardenPillarTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/centinela-jefe.json";
        const float ArenaMin = 24f, ArenaMax = 59f, Dt = 1f / 60f;
        // The hero (GiantController.BodySize, giant-motor.json jumpHeight).
        const float HeroW = 1.3f, HeroJump = 2.3f, HeroHalf = HeroW * 0.5f;
        static WardenConfig Shipped() => WardenConfig.FromJson(File.ReadAllText(ConfigPath));

        /// <summary>A brain already in phase 2 with its pillars up (the hero waited at <paramref name="heroX"/>).</summary>
        static WardenBrain Phase2Up(WardenConfig c, float x = 42f, float heroX = 40f)
        {
            var b = new WardenBrain(c, ArenaMin, ArenaMax, x);
            b.Engage(); b.SetHealth(c.phase2Health - 5f);
            for (int i = 0; i < 60 * 3; i++) b.Tick(Dt, heroX);
            Assert.IsNotNull(b.Pillars);
            for (int i = 0; i < b.Pillars.Count; i++) Assert.AreEqual(WardenPillarPhase.Standing, b.Pillars.Pillars[i].Phase);
            return b;
        }

        static float Until(System.Func<bool> done, System.Action step, float limit = 20f)
        {
            float t = 0f;
            while (!done() && t < limit) { step(); t += Dt; }
            Assert.IsTrue(done(), "timed out");
            return t;
        }

        // ------------------------------------------------------------------ shipped geometry
        [Test]
        public void ShippedPillars_AreClimbable_AndTheirTopClearsHisHead()
        {
            var c = Shipped();
            Assert.Less(c.stepHeight, HeroJump - 0.5f, "floor → drum in one jump, with room");
            Assert.Less(c.ledgeHeight - c.stepHeight, HeroJump - 0.5f, "drum → stump in one jump");
            Assert.Less(c.pillarHeight - c.ledgeHeight, HeroJump - 0.5f, "stump → column top in one jump");
            Assert.Greater(c.ledgeHeight, HeroJump, "not from the floor: the drum is the first step");
            Assert.Greater(c.pillarHeight - c.stepHeight, HeroJump, "nor from the drum: the stump is the second");
            Assert.Greater(c.pillarHeight, c.height, "the top is over his head: the hero drops onto it");
            Assert.Greater(c.ledgeHeight + HeroJump, c.height + 0.5f, "a jump off the stump clears it too");
            Assert.Greater(c.pillarWidth, HeroW, "the top holds the golem");
            Assert.Greater(c.ledgeWidth, HeroW, "so does the stump");
            Assert.Greater(c.stepWidth, HeroW, "and the drum");
            Assert.GreaterOrEqual(c.stunTime, 1.2f); Assert.LessOrEqual(c.stunTime, 1.5f);
            Assert.AreEqual(2f, c.stunMult, 1e-4f);
        }

        [Test]
        public void ShippedPillars_StandOnHisFloor_WithTheDrumsFacingTheMiddle()
        {
            var c = Shipped();
            var set = new WardenPillarSet(c, c.pillarSpots, ArenaMin, ArenaMax);
            Assert.AreEqual(1, set.Pillars[0].StepSide);
            Assert.AreEqual(-1, set.Pillars[1].StepSide);
            for (int i = 0; i < set.Count; i++)
            {
                var (a, b) = set.Footprint(i);
                Assert.Greater(a, ArenaMin + c.bodyWidth, "room behind it to hide (and for him to stand)");
                Assert.Less(b, ArenaMax - c.bodyWidth);
            }
            Assert.Greater(set.Footprint(1).min - set.Footprint(0).max, 3f * c.bodyWidth, "the middle stays his");
        }

        // ------------------------------------------------------------------ the rise
        [Test]
        public void GrindRise_EasesInAndOut_AndCatchesOnTheWay()
        {
            Assert.AreEqual(0f, WardenRules.GrindRise(0f, 4, 0.25f), 1e-5f);
            Assert.AreEqual(1f, WardenRules.GrindRise(1f, 4, 0.25f), 1e-5f);
            Assert.Less(WardenRules.GrindRise(0.05f, 4, 0.25f), 0.02f, "no snap at the start");
            Assert.Greater(WardenRules.GrindRise(0.95f, 4, 0.25f), 0.98f, "nor at the end");
            float prev = 0f, minV = float.MaxValue, maxV = 0f;
            for (int i = 1; i <= 400; i++)
            {
                float k = i / 400f, h = WardenRules.GrindRise(k, 4, 0.25f);
                Assert.GreaterOrEqual(h + 1e-6f, prev, "always rising");
                if (k > 0.3f && k < 0.7f) { float v = h - prev; minV = Mathf.Min(minV, v); maxV = Mathf.Max(maxV, v); }
                prev = h;
            }
            Assert.Greater(maxV / Mathf.Max(1e-6f, minV), 3f, "stick and lurch: never a linear slide");
        }

        [Test]
        public void Pillars_WarnThenGrindUp_OneAfterTheOther()
        {
            var c = Shipped();
            var b = new WardenBrain(c, ArenaMin, ArenaMax, 42f);
            b.Engage(); b.SetHealth(c.phase2Health - 1f);
            b.Tick(Dt, 40f);
            Assert.AreEqual(WardenState.Awaken, b.State);
            var p0 = b.Pillars.Pillars[0]; var p1 = b.Pillars.Pillars[1];
            float t = 0f, rising0 = -1f, standing0 = -1f, rising1 = -1f;
            while (t < 4f)
            {
                b.Tick(Dt, 40f); t += Dt;
                if (rising0 < 0f && p0.Phase == WardenPillarPhase.Rising) rising0 = t;
                if (standing0 < 0f && p0.Phase == WardenPillarPhase.Standing) standing0 = t;
                if (rising1 < 0f && p1.Phase == WardenPillarPhase.Rising) rising1 = t;
                if (p0.Phase == WardenPillarPhase.Warn) Assert.IsFalse(p0.Solid, "the tell is not solid");
            }
            Assert.AreEqual(c.pillarRiseWarn, rising0, 0.05f, "a short tell, then it rises");
            Assert.AreEqual(c.pillarRiseWarn + c.pillarRise, standing0, 0.05f);
            Assert.AreEqual(rising0 + c.pillarRiseStagger, rising1, 0.05f, "one after the other");
            Assert.Less(standing0, c.awakenTime + c.pillarRise, "up by the end of the waking (or just after)");
        }

        [Test]
        public void Pillar_NeverRisesUnderTheHero_ItWaits()
        {
            var c = Shipped();
            var b = new WardenBrain(c, ArenaMin, ArenaMax, 42f);
            b.Engage(); b.SetHealth(c.phase2Health - 1f);
            float onSpot = c.pillarSpots[0];
            for (int i = 0; i < 60 * 3; i++) b.Tick(Dt, onSpot);
            Assert.AreEqual(WardenPillarPhase.Waiting, b.Pillars.Pillars[0].Phase);
            Assert.AreEqual(WardenPillarPhase.Standing, b.Pillars.Pillars[1].Phase);
            for (int i = 0; i < 60 * 4; i++) b.Tick(Dt, 40f);
            Assert.AreEqual(WardenPillarPhase.Standing, b.Pillars.Pillars[0].Phase, "the hero stepped off: it rose");
        }

        // ------------------------------------------------------------------ standing support
        [Test]
        public void Hero_StandsOnTheColumnTop_NotOnTheFloorOrTheSteps()
        {
            var c = Shipped();
            var b = Phase2Up(c);
            var set = b.Pillars;
            float x = c.pillarSpots[0];
            Assert.IsTrue(set.OnTop(0, x, c.pillarHeight, HeroHalf));
            Assert.IsTrue(set.OnTop(0, x + c.pillarWidth * 0.5f + HeroHalf * 0.4f, c.pillarHeight + 0.1f, HeroHalf), "on the edge");
            Assert.IsFalse(set.OnTop(0, x, 0f, HeroHalf), "at its foot");
            Assert.IsFalse(set.OnTop(0, x + c.pillarWidth * 0.5f + c.ledgeWidth * 0.5f, c.ledgeHeight, HeroHalf), "on the stump");
            Assert.IsFalse(set.OnTop(0, x + c.pillarWidth * 0.5f + c.ledgeWidth + c.stepWidth * 0.5f, c.stepHeight, HeroHalf), "on the drum");
            Assert.AreEqual(0, set.HeroOnTop(x, c.pillarHeight, HeroHalf));
            var col = set.Column(0); var ledge = set.Ledge(0); var step = set.Step(0);
            Assert.AreEqual(c.pillarHeight, col.yMax, 1e-4f);
            Assert.AreEqual(c.ledgeHeight, ledge.yMax, 1e-4f);
            Assert.AreEqual(c.stepHeight, step.yMax, 1e-4f);
            Assert.AreEqual(col.xMax, ledge.xMin, 1e-4f, "the stump leans on the column");
            Assert.AreEqual(ledge.xMax, step.xMin, 1e-4f, "the drum lies against the stump");
            var (fa, fb) = set.Footprint(0);
            Assert.AreEqual(col.xMin, fa, 1e-4f); Assert.AreEqual(step.xMax, fb, 1e-4f);
            var right = set.Step(1);
            Assert.AreEqual(set.Ledge(1).xMin, right.xMax, 1e-4f, "the right pillar's steps face left, toward the middle");
        }

        [Test]
        public void Pillars_AreWallsToHim_AndStopHisBeam_AndHisLeapNeverLandsOnOne()
        {
            var c = Shipped();
            var b = Phase2Up(c, 45f);
            var (a, _) = b.Pillars.Footprint(1);
            for (int i = 0; i < 60 * 4; i++)
            {
                b.Tick(Dt, 57f);
                // a wall while it stands (hiding behind it makes him crack it; once it is down he walks on)
                if (b.Pillars.Pillars[1].Solid && b.State is WardenState.Walk or WardenState.CrackApproach) Assert.LessOrEqual(b.X, a - c.bodyWidth * 0.5f + 1e-3f);
            }
            var b2 = Phase2Up(c, 45f); b2.Forced = WardenAttack.BeamLow;
            Until(() => b2.State == WardenState.Beam, () => b2.Tick(Dt, 38f));
            var r = b2.BeamRect(0f);
            Assert.AreEqual(b2.Pillars.Footprint(0).max, r.xMin, 1e-3f, "the beam breaks on the pillar");
            var b3 = Phase2Up(c, 45f); b3.Forced = WardenAttack.Leap;
            Until(() => b3.State == WardenState.LeapTelegraph, () => b3.Tick(Dt, c.pillarSpots[0] + 1.5f));
            var (la, lb) = b3.Pillars.Footprint(0);
            Assert.IsTrue(b3.LeapToX + c.bodyWidth * 0.5f <= la + 1e-3f || b3.LeapToX - c.bodyWidth * 0.5f >= lb - 1e-3f, "beside the pillar");
        }

        // ------------------------------------------------------------------ from above
        [Test]
        public void LandsOnHead_OnlyComingDownOntoHisTop()
        {
            const float top = 4.4f, x = 40f, half = 0.95f, from = 0.1f, band = 0.9f;
            Assert.IsTrue(WardenRules.LandsOnHead(40.3f, HeroHalf, 4.6f, 4.3f, -5f, x, half, top, from, band), "falling onto it");
            Assert.IsTrue(WardenRules.LandsOnHead(41.2f, HeroHalf, 4.6f, 4.3f, -5f, x, half, top, from, band), "on the edge of his helm");
            Assert.IsTrue(WardenRules.LandsOnHead(40f, HeroHalf, 5.0f, 3.6f, -24f, x, half, top, from, band), "a Pisotón crossing it in one frame");
            Assert.IsFalse(WardenRules.LandsOnHead(40f, HeroHalf, 4.6f, 4.3f, 3f, x, half, top, from, band), "going up");
            Assert.IsFalse(WardenRules.LandsOnHead(41.6f, HeroHalf, 4.6f, 4.3f, -5f, x, half, top, from, band), "beside him");
            Assert.IsFalse(WardenRules.LandsOnHead(40f, HeroHalf, 4.0f, 3.8f, -5f, x, half, top, from, band), "from under his top (a jump off the drum)");
            Assert.IsFalse(WardenRules.LandsOnHead(40f, HeroHalf, 5.2f, 4.9f, -5f, x, half, top, from, band), "still above");
        }

        [Test]
        public void HeadLanding_StunsHim_PunchesDoubleAndLandFromTheFront()
        {
            var c = Shipped();
            var b = Phase2Up(c);
            Assert.IsTrue(b.StunReady);
            int stunned = 0; b.Stunned += () => stunned++;
            Assert.IsTrue(b.HeadLanding());
            Assert.AreEqual(WardenState.Stunned, b.State);
            Assert.AreEqual(1, stunned);
            Assert.IsTrue(b.Takes(-b.Facing, false), "his shield is down: from the front too");
            Assert.IsFalse(b.Deflects);
            float h = b.Health;
            b.Hit(1f);
            Assert.AreEqual(h - c.stunMult, b.Health, 1e-4f, "×2");
            Assert.AreEqual(2f, b.DamageMult, 1e-4f);
            float t = Until(() => b.State != WardenState.Stunned, () => b.Tick(Dt, 40f));
            Assert.AreEqual(c.stunTime, t + Dt, 0.05f);
            Assert.AreEqual(WardenState.Walk, b.State);
            Assert.AreEqual(1f, b.DamageMult, 1e-4f);
            Assert.IsTrue(b.Deflects, "the stun was the window: composed until his next telegraph");
        }

        [Test]
        public void Stun_EndsEarlyOnItsLastPunch_AndHasACooldown()
        {
            var c = Shipped();
            var b = Phase2Up(c);
            b.HeadLanding();
            for (int i = 0; i < c.stunHits; i++) b.Hit(0.5f);
            Assert.GreaterOrEqual(b.StateTime, c.stunTime - c.stunRecover - 1e-4f, "he starts pulling himself together");
            Until(() => b.State == WardenState.Walk, () => b.Tick(Dt, 40f), 1f);
            Assert.IsFalse(b.StunReady);
            Assert.IsFalse(b.HeadLanding(), "shrugged off");
            Assert.AreEqual(WardenState.Walk, b.State);
            for (int i = 0; i < Mathf.CeilToInt(c.stunCooldown * 60f) + 2; i++) b.Tick(Dt, 30f);
            if (b.State is not (WardenState.Leap or WardenState.Awaken)) Assert.IsTrue(b.StunReady, "ready again");
        }

        [Test]
        public void NoStun_WhileHeLeaps_OrWakesThePillars_OrIsDormant()
        {
            var c = Shipped();
            var d = new WardenBrain(c, ArenaMin, ArenaMax, 42f);
            Assert.IsFalse(d.HeadLanding(), "dormant");
            var w = new WardenBrain(c, ArenaMin, ArenaMax, 42f);
            w.Engage(); w.SetHealth(c.phase2Health - 1f); w.Tick(Dt, 40f);
            Assert.AreEqual(WardenState.Awaken, w.State);
            Assert.IsFalse(w.HeadLanding(), "waking (braced)");
            var l = new WardenBrain(c, ArenaMin, ArenaMax, 50f); l.Forced = WardenAttack.Leap; l.Engage();
            Until(() => l.State == WardenState.Leap, () => l.Tick(Dt, 30f));
            Assert.IsFalse(l.HeadLanding(), "in the air");
        }

        [Test]
        public void HeadLanding_CancelsTheCrackHeWasSetting()
        {
            var c = Shipped();
            var b = Phase2Up(c, 45f);
            float top = c.pillarHeight, x = c.pillarSpots[1];
            Until(() => b.State == WardenState.CrackTelegraph, () => b.Tick(Dt, x, top, HeroHalf));
            Assert.IsTrue(b.HeadLanding());
            Until(() => b.State != WardenState.Stunned, () => b.Tick(Dt, x, top, HeroHalf));
            Assert.AreEqual(WardenPillarPhase.Standing, b.Pillars.Pillars[1].Phase, "the pillar was saved");
        }

        // ------------------------------------------------------------------ the crack
        [Test]
        public void CampingOnAColumn_HeCracksIt_ItCrumbles_ThenReforms()
        {
            var c = Shipped();
            var b = Phase2Up(c, 45f);
            float x = c.pillarSpots[1], top = c.pillarHeight;
            int struck = -1; b.PillarStruck += i => struck = i;
            var states = new List<WardenState>();
            float t = 0f, telAt = -1f, crackAt = -1f;
            var p = b.Pillars.Pillars[1];
            while (t < 10f && p.Phase != WardenPillarPhase.Crumbling)
            {
                b.Tick(Dt, x, top, HeroHalf); t += Dt;
                if (states.Count == 0 || states[^1] != b.State) states.Add(b.State);
                if (telAt < 0f && b.State == WardenState.CrackTelegraph) telAt = t;
                if (crackAt < 0f && b.State == WardenState.Crack) crackAt = t;
            }
            CollectionAssert.IsSubsetOf(new[] { WardenState.CrackApproach, WardenState.CrackTelegraph, WardenState.Crack, WardenState.CrackRecover }, states);
            Assert.AreEqual(1, struck);
            Assert.GreaterOrEqual(crackAt - telAt + 1e-3f, EnemyCatalog.MinTelegraph, "the crack is telegraphed");
            Assert.LessOrEqual(crackAt - telAt, c.crackTelegraph + 0.05f, "and short");
            Assert.AreEqual(b.CrackStandX(1), b.X, 0.1f, "he struck it from beside the drum");
            Assert.IsFalse(p.Solid, "crumbling: the hero falls");
            Until(() => p.Phase == WardenPillarPhase.Down, () => b.Tick(Dt, 40f));
            for (int i = 0; i < Mathf.FloorToInt((c.pillarReform - 0.3f) * 60f); i++) b.Tick(Dt, 40f);
            Assert.AreEqual(WardenPillarPhase.Down, p.Phase, "down for pillarReform");
            Until(() => p.Phase == WardenPillarPhase.Standing, () => b.Tick(Dt, 40f), c.pillarRiseWarn + c.pillarRise + 1f);
            Assert.AreEqual(2, p.Rises, "it ground up again");
        }

        [Test]
        public void HidingBehindAPillar_CountsAsCamping()
        {
            var c = Shipped();
            var b = Phase2Up(c, 45f);
            Assert.AreEqual(1, b.CampPillar(57f, 0f, HeroHalf), "the right pillar between them");
            Assert.AreEqual(-1, b.CampPillar(40f, 0f, HeroHalf));
            Until(() => b.State == WardenState.CrackApproach, () => b.Tick(Dt, 57f, 0f, HeroHalf));
            Assert.AreEqual(1, b.CrackTarget);
        }

        [Test]
        public void TheHeroJumpsDown_TheCrackIsCalledOff()
        {
            var c = Shipped();
            var b = Phase2Up(c, 38f);
            float x = c.pillarSpots[1];
            Until(() => b.State == WardenState.CrackApproach, () => b.Tick(Dt, x, c.pillarHeight, HeroHalf));
            b.Tick(Dt, 44f, 0f, HeroHalf);
            Assert.AreEqual(WardenState.Walk, b.State);
            Assert.AreEqual(WardenPillarPhase.Standing, b.Pillars.Pillars[1].Phase);
        }

        [Test]
        public void ACrumbledPillar_DoesNotPulse()
        {
            var c = Shipped();
            var b = Phase2Up(c, 45f);
            var pulses = new List<int>(); b.PillarPulse += pulses.Add;
            float x = c.pillarSpots[1];
            Until(() => b.Pillars.Pillars[1].Phase == WardenPillarPhase.Crumbling, () => b.Tick(Dt, x, c.pillarHeight, HeroHalf));
            pulses.Clear();
            for (int i = 0; i < 60 * 4; i++) b.Tick(Dt, 40f);
            Assert.IsFalse(pulses.Contains(1), "pillar 1 is down");
        }

        [Test]
        public void Defeat_BringsThePillarsDown_ForGood()
        {
            var c = Shipped();
            var b = Phase2Up(c);
            Assert.IsTrue(b.Hit(1000f));
            foreach (var p in b.Pillars.Pillars) Assert.IsFalse(p.Solid);
            Assert.IsTrue(b.Pillars.Cleared);
            b.Pillars.Tick(10f, 0f, 0f, 42f, 1f);
            foreach (var p in b.Pillars.Pillars) Assert.AreNotEqual(WardenPillarPhase.Standing, p.Phase);
        }

        // ------------------------------------------------------------------ phase 2
        [Test]
        public void Phase2_ShortensHisTells_ButNeverBelowTheMinimum()
        {
            var c = Shipped();
            foreach (var t in c.Telegraphs)
            {
                Assert.LessOrEqual(c.Telegraph(t, true), c.Telegraph(t, false) + 1e-5f);
                Assert.GreaterOrEqual(c.Telegraph(t, true), EnemyCatalog.MinTelegraph);
            }
            Assert.LessOrEqual(c.crackTelegraph, 0.7f, "Ritmo del juego: short tells");
            Assert.LessOrEqual(c.beamTelegraph, 0.8f);
            Assert.LessOrEqual(c.attackGap, 0.8f);
        }
    }
}
