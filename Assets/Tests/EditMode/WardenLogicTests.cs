using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>El Último Centinela (R9): shipped tuning, the shield and geometry rules and the state machine
    /// (docs/enemigos.md "El Último Centinela"; design/concepto.md "Decisión de combate").</summary>
    public sealed class WardenLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/centinela-jefe.json";
        // R9 as built by tools/design/salas_ruinas.py: his floor runs from the pit's edge (x = 24) to the wall (x = 59).
        const float ArenaMin = 24f, ArenaMax = 59f;
        // The hero's body (GiantController.BodySize) and jump height (giant-motor.json).
        const float HeroW = 1.3f, HeroH = 2.3f, HeroJump = 2.3f;
        static WardenConfig Shipped() => WardenConfig.FromJson(File.ReadAllText(ConfigPath));

        static WardenBrain Brain(WardenConfig c, float x = 45f) => new(c, ArenaMin, ArenaMax, x);

        static float RunUntil(WardenBrain b, WardenState state, float heroX, float limit = 20f, float dt = 1f / 60f)
        {
            float t = 0f;
            while (b.State != state && t < limit) { b.Tick(dt, heroX); t += dt; }
            return t;
        }

        static Rect Hero(float x, float feetY) => new(x - HeroW * 0.5f, feetY, HeroW, HeroH);

        [Test]
        public void ShippedConfig_ParsesWithDesignedValues()
        {
            var c = Shipped();
            Assert.AreEqual(1.33f, c.punchDamage, 1e-4f);
            Assert.AreEqual(1, c.damage, "1 heart per hit");
            Assert.AreEqual(50f, c.phase2Health, 1e-4f);
            Assert.AreEqual(2, c.pillarSpots.Length, "two pillars, one each side (jefes-mecanicas.md R9)");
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
        }

        [Test]
        public void PunishWindows_AreLongerThanAPunch()
        {
            var c = Shipped();
            Assert.GreaterOrEqual(c.beamRecover, 1f);
            Assert.GreaterOrEqual(c.bashRecover, 1f);
            Assert.GreaterOrEqual(c.leapRecover, 1f);
        }

        [Test]
        public void LowBeam_IsJumpable_HighBeam_MissesAStandingHero()
        {
            var c = Shipped();
            Assert.Less(c.beamLowBottom + c.beamThickness, HeroJump * 0.6f, "the low beam is cleared well before the peak");
            Assert.Greater(c.beamHighBottom, HeroH, "the high beam passes over a hero on the floor");
            Assert.Less(c.beamHighBottom, HeroH + HeroJump * 0.5f, "and catches one who jumps");
        }

        [Test]
        public void Shield_BlocksTheFront_LandsFromBehindAboveOrWhenOpen()
        {
            Assert.IsFalse(WardenRules.Takes(-1, 1, false, false), "facing left, punched by a hero facing right: front");
            Assert.IsTrue(WardenRules.Takes(-1, -1, false, false), "the hero faces the way he faces: his back");
            Assert.IsTrue(WardenRules.Takes(-1, 1, true, false), "recovering: open");
            Assert.IsTrue(WardenRules.Takes(-1, 1, false, true), "from above");
        }

        [Test]
        public void PillarXs_SpreadEvenly_InsideTheMargins()
        {
            var xs = WardenRules.PillarXs(ArenaMin, ArenaMax, 4, 3.5f);
            Assert.AreEqual(4, xs.Length);
            Assert.AreEqual(ArenaMin + 3.5f, xs[0], 1e-4f);
            Assert.AreEqual(ArenaMax - 3.5f, xs[3], 1e-4f);
            Assert.AreEqual(xs[1] - xs[0], xs[3] - xs[2], 1e-4f);
            Assert.IsEmpty(WardenRules.PillarXs(0f, 10f, 0, 1f));
        }

        [Test]
        public void PillarPulse_LeavesRoomToStandBetween()
        {
            var c = Shipped();
            var xs = c.pillarSpots;
            Assert.Greater(xs[1] - xs[0] - c.pillarPulseWidth, HeroW * 2f);
            Assert.Less(c.pillarPulseHeight, c.pillarHeight, "a hero on a column top is over the pulse");
        }

        [Test]
        public void LeapTarget_IsTheHero_ClampedFromTheWalls()
        {
            Assert.AreEqual(40f, WardenRules.LeapTarget(40f, ArenaMin, ArenaMax, 1f, 1.5f), 1e-4f);
            Assert.AreEqual(ArenaMax - 2.5f, WardenRules.LeapTarget(80f, ArenaMin, ArenaMax, 1f, 1.5f), 1e-4f);
            Assert.AreEqual(0f, WardenRules.LeapArc(0f, 4f), 1e-4f);
            Assert.AreEqual(4f, WardenRules.LeapArc(0.5f, 4f), 1e-4f);
        }

        [Test]
        public void BeamRect_RunsFromTheLensToTheWall()
        {
            var r = WardenRules.BeamRect(40f, -1, 1f, 0f, 2.5f, 0.8f);
            Assert.AreEqual(1f, r.xMin, 1e-4f); Assert.AreEqual(40f, r.xMax, 1e-4f);
            Assert.AreEqual(2.5f, r.yMin, 1e-4f);
            Assert.IsTrue(r.Overlaps(Hero(10f, 1.5f)), "a jumping hero meets the high beam");
            Assert.IsFalse(r.Overlaps(Hero(10f, 0f)), "a standing one does not");
        }

        [Test]
        public void Dormant_UntilEngaged()
        {
            var b = Brain(Shipped());
            for (int i = 0; i < 300; i++) b.Tick(1f / 60f, 30f);
            Assert.AreEqual(WardenState.Dormant, b.State);
            b.Engage();
            Assert.AreEqual(WardenState.Walk, b.State);
        }

        [Test]
        public void Beam_TelegraphsThenFiresThenRecovers()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = WardenAttack.BeamHigh; b.Engage();
            RunUntil(b, WardenState.BeamTelegraph, 35f);
            Assert.IsTrue(b.BeamHigh);
            float tel = RunUntil(b, WardenState.Beam, 35f);
            Assert.GreaterOrEqual(tel + 1e-3f, EnemyCatalog.MinTelegraph);
            RunUntil(b, WardenState.BeamRecover, 35f);
            Assert.IsTrue(b.IsRecovering);
            Assert.IsTrue(b.Takes(b.Facing * -1, false), "open in the recover even from the front");
            RunUntil(b, WardenState.Walk, 35f);
        }

        [Test]
        public void Leap_LandsOnTheHerosSpot_AndFiresLanded()
        {
            var c = Shipped();
            var b = Brain(c, 50f); b.Forced = WardenAttack.Leap; b.Engage();
            float landed = float.NaN;
            b.Landed += x => landed = x;
            RunUntil(b, WardenState.LeapRecover, 36f);
            Assert.AreEqual(36f, landed, 0.05f);
            Assert.AreEqual(0f, b.Y, 1e-4f);
            Assert.AreEqual(-1, b.Facing, "he lands facing the way he leapt");
        }

        [Test]
        public void Bash_LungesForward()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Forced = WardenAttack.Bash; b.Engage();
            RunUntil(b, WardenState.Bash, 42f);
            float x0 = b.X;
            RunUntil(b, WardenState.BashRecover, 42f);
            Assert.AreEqual(x0 - c.bashLunge, b.X, 0.1f);
        }

        [Test]
        public void Options_NeverRepeat_AndFollowDistance()
        {
            var b = Brain(Shipped(), 45f);
            CollectionAssert.AreEquivalent(new[] { WardenAttack.Bash, WardenAttack.BeamLow, WardenAttack.BeamHigh }, b.Options(41f));
            CollectionAssert.Contains(b.Options(30f), WardenAttack.Leap);
            CollectionAssert.DoesNotContain(b.Options(30f), WardenAttack.Bash);
            b.Engage();
            var seen = new List<WardenState>();
            WardenState last = b.State;
            for (int i = 0; i < 60 * 40; i++)
            {
                b.Tick(1f / 60f, 38f);
                if (b.IsTelegraph && b.State != last) seen.Add(b.State);
                last = b.State;
            }
            Assert.GreaterOrEqual(seen.Count, 5);
        }

        [Test]
        public void Turn_IsSlow_TheHeroBehindHasAWindow()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Engage();
            Assert.AreEqual(-1, b.Facing);
            for (int i = 0; i < Mathf.FloorToInt(c.turnDelay * 60f) - 2; i++) b.Tick(1f / 60f, 48f);
            Assert.AreEqual(-1, b.Facing, "still facing away");
            Assert.IsTrue(b.Takes(-1, false), "the hero behind punches the way he faces: it lands");
            for (int i = 0; i < 10; i++) b.Tick(1f / 60f, 48f);
            Assert.AreEqual(1, b.Facing, "he turned");
        }

        [Test]
        public void Phase2_Awakens_ThePillars_ThatPulseInSequence()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Engage();
            b.SetHealth(c.phase2Health - 1f);
            float[] rose = null;
            var warns = new List<int>(); var pulses = new List<int>();
            b.PillarsRise += xs => rose = xs;
            b.PillarWarn += i => warns.Add(i);
            b.PillarPulse += i => pulses.Add(i);
            b.Tick(1f / 60f, 40f);
            Assert.AreEqual(WardenState.Awaken, b.State);
            Assert.IsNotNull(rose); Assert.AreEqual(c.pillarSpots.Length, rose.Length);
            for (int i = 0; i < 60 * 6; i++) b.Tick(1f / 60f, 40f);
            CollectionAssert.AreEqual(new[] { 0, 1 }, warns.GetRange(0, 2), "first sequence left to right");
            CollectionAssert.AreEqual(new[] { 0, 1 }, pulses.GetRange(0, 2));
            for (int i = 0; i < 60 * 7; i++) b.Tick(1f / 60f, 40f);
            Assert.GreaterOrEqual(warns.Count, 4);
            CollectionAssert.AreEqual(new[] { 1, 0 }, warns.GetRange(2, 2), "the next one alternates");
        }

        [Test]
        public void PillarPulse_ComesAtLeastTheMinimumAfterItsWarning()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Engage(); b.SetHealth(10f);
            float t = 0f, warnAt = -1f, pulseAt = -1f;
            b.PillarWarn += i => { if (i == 0 && warnAt < 0f) warnAt = t; };
            b.PillarPulse += i => { if (i == 0 && pulseAt < 0f) pulseAt = t; };
            for (int i = 0; i < 60 * 8; i++) { t += 1f / 60f; b.Tick(1f / 60f, 40f); }
            Assert.GreaterOrEqual(pulseAt - warnAt + 0.02f, EnemyCatalog.MinTelegraph);
        }

        [Test]
        public void Defeat_IsFinal()
        {
            var b = Brain(Shipped()); b.Engage();
            Assert.IsTrue(b.Hit(1000f));
            Assert.AreEqual(WardenState.Defeated, b.State);
            Assert.IsFalse(b.Hit(1f));
            Assert.IsFalse(b.Takes(-1, true));
            b.Tick(1f, 30f);
            Assert.AreEqual(WardenState.Defeated, b.State);
        }
    }
}
