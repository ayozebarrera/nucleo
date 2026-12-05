using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>El Capataz (F6): shipped tuning, the geometry rules and the state machine (docs/enemigos.md "El Capataz";
    /// design/concepto.md "Decisión de combate").</summary>
    public sealed class ForemanLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/capataz.json";
        // F6 as built by tools/design/salas_hornos.py: inner walls at x = 1 and x = 59 (60 wide).
        const float ArenaMin = 1f, ArenaMax = 59f;
        static ForemanConfig Shipped() => ForemanConfig.FromJson(File.ReadAllText(ConfigPath));

        static ForemanBrain Brain(ForemanConfig c, float x = 30f) => new(c, ArenaMin, ArenaMax, x);

        // Runs the brain until it reaches `state` (or `limit` s), the hero standing still at heroX.
        static float RunUntil(ForemanBrain b, ForemanState state, float heroX, float limit = 20f, float dt = 1f / 60f)
        {
            float t = 0f;
            while (b.State != state && t < limit) { b.Tick(dt, heroX); t += dt; }
            return t;
        }

        [Test]
        public void ShippedConfig_ParsesWithDesignedValues()
        {
            var c = Shipped();
            Assert.AreEqual(2.8f, c.punchDamage, 1e-4f);
            Assert.AreEqual(1, c.damage, "1 heart per hit");
            Assert.AreEqual(50f, c.phase2Health, 1e-4f);
            Assert.AreEqual(3, c.slagCount);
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
            Assert.GreaterOrEqual(c.Telegraph(0.1f, true), EnemyCatalog.MinTelegraph, "the floor holds for tiny values too");
        }

        [Test]
        public void PunishWindows_AreLongerThanAPunch()
        {
            var c = Shipped();
            Assert.GreaterOrEqual(c.slamRecover, 1f);
            Assert.GreaterOrEqual(c.chargeRecover, 1f);
            Assert.Greater(c.chargeCrashRecover, c.chargeRecover);
        }

        [Test]
        public void ShockwaveAndCharge_AreLowEnoughToJump()
        {
            var c = Shipped();
            const float heroJump = 2.3f; // Assets/Nucleo/Data/giant-motor.json jumpHeight
            Assert.Less(c.shockHeight, heroJump * 0.5f);
            Assert.Less(c.chargeHurtHeight, heroJump);
        }

        [Test]
        public void SlagSpots_AreEvenlySpacedAroundTheHero_WithGapsToStandIn()
        {
            var c = Shipped();
            var xs = ForemanRules.SlagSpots(30f, 3, c.slagSpacing, c.slagWidth, ArenaMin, ArenaMax);
            Assert.AreEqual(3, xs.Length);
            Assert.AreEqual(30f, xs[1], 1e-4f, "the middle one on the hero");
            Assert.Greater(c.slagSpacing - c.slagWidth, 1.6f, "the gap fits the golem");
        }

        [Test]
        public void SlagSpots_NearAWall_ShiftTheRowInsteadOfSqueezing()
        {
            var xs = ForemanRules.SlagSpots(2f, 3, 3.4f, 1.3f, ArenaMin, ArenaMax);
            Assert.GreaterOrEqual(xs[0], ArenaMin + 0.65f - 1e-4f);
            Assert.AreEqual(3.4f, xs[1] - xs[0], 1e-4f);
            Assert.AreEqual(3.4f, xs[2] - xs[1], 1e-4f);
            Assert.AreEqual(0, ForemanRules.SlagSpots(30f, 0, 3f, 1f, ArenaMin, ArenaMax).Length);
        }

        [Test]
        public void ChargeEnd_OvershootsTheHero_AndStopsShortOfTheWall()
        {
            Assert.AreEqual(25f, ForemanRules.ChargeEnd(40f, 30f, 5f, ArenaMin, ArenaMax, 1.6f), 1e-4f);
            float end = ForemanRules.ChargeEnd(30f, 56f, 5f, ArenaMin, ArenaMax, 1.6f);
            Assert.AreEqual(ArenaMax - 1.6f, end, 1e-4f);
            Assert.IsTrue(ForemanRules.ChargeCrashes(end, ArenaMin, ArenaMax, 1.6f));
            Assert.IsFalse(ForemanRules.ChargeCrashes(25f, ArenaMin, ArenaMax, 1.6f));
        }

        [Test]
        public void WaveAndTouch_Geometry()
        {
            Assert.AreEqual(39f, ForemanRules.WaveX(30f, 1, 9f, 1f), 1e-4f);
            Assert.AreEqual(30f, ForemanRules.WaveX(30f, -1, 9f, -1f), 1e-4f);
            var hero = new Rect(10f, 0f, 1f, 2.6f);
            Assert.IsTrue(ForemanRules.Touches(10.5f, 0f, 0.9f, 0.7f, hero));
            var jumping = new Rect(10f, 1.0f, 1f, 2.6f);
            Assert.IsFalse(ForemanRules.Touches(10.5f, 0f, 0.9f, 0.7f, jumping), "a hero who jumped clears the wave");
        }

        [Test]
        public void Dormant_UntilEngaged()
        {
            var b = Brain(Shipped());
            for (int i = 0; i < 300; i++) b.Tick(1f / 60f, 20f);
            Assert.AreEqual(ForemanState.Dormant, b.State);
            Assert.AreEqual(30f, b.X, 1e-4f);
            b.Engage();
            Assert.AreEqual(ForemanState.Walk, b.State);
        }

        [Test]
        public void Walk_ClosesInToKeepDistance_AndFacesTheHero()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Forced = ForemanAttack.Slam; b.Engage();
            b.Tick(0.5f, 20f);
            Assert.AreEqual(-1, b.Facing);
            Assert.Less(b.X, 45f);
        }

        [Test]
        public void Slam_TelegraphFallImpactRecover_ThenWalk()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = ForemanAttack.Slam; b.Engage();
            float impact = float.NaN; int marks = 0;
            b.Slammed += x => impact = x;
            b.SlagMarked += _ => marks++;
            RunUntil(b, ForemanState.SlamTelegraph, 27f);
            Assert.AreEqual(b.X - c.slamReach, b.ImpactX, 1e-3f, "the hammer lands ahead of him, toward the hero");
            float tel = RunUntil(b, ForemanState.SlamFall, 27f);
            Assert.GreaterOrEqual(tel, c.slamTelegraph - 0.02f);
            RunUntil(b, ForemanState.SlamRecover, 27f);
            Assert.AreEqual(b.ImpactX, impact, 1e-4f);
            Assert.AreEqual(0, marks, "no slag in phase 1");
            Assert.IsTrue(b.IsRecovering);
            float rec = RunUntil(b, ForemanState.Walk, 27f);
            Assert.GreaterOrEqual(rec, c.slamRecover - 0.02f);
        }

        [Test]
        public void Phase2Slam_MarksSlagAroundTheHero()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = ForemanAttack.Slam; b.Engage();
            b.SetHealth(40f);
            Assert.IsTrue(b.Phase2);
            float[] spots = null;
            b.SlagMarked += s => spots = s;
            RunUntil(b, ForemanState.SlamRecover, 27f);
            Assert.IsNotNull(spots);
            Assert.AreEqual(c.slagCount, spots.Length);
            Assert.AreEqual(27f, spots[c.slagCount / 2], 1e-3f);
        }

        [Test]
        public void Phase2_ShortensTelegraphs_NeverBelowTheMinimum()
        {
            var c = Shipped();
            var b = Brain(c); b.Forced = ForemanAttack.Slam; b.Engage(); b.SetHealth(30f);
            RunUntil(b, ForemanState.SlamTelegraph, 27f);
            Assert.AreEqual(Mathf.Max(EnemyCatalog.MinTelegraph, c.slamTelegraph * c.phase2TelegraphMult), b.TelegraphTime, 1e-4f);
        }

        [Test]
        public void Charge_RunsPastTheHero_ThenIsDazed()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Forced = ForemanAttack.Charge; b.Engage();
            RunUntil(b, ForemanState.ChargeTelegraph, 30f);
            Assert.AreEqual(-1, b.Facing);
            float end = b.ChargeEndX;
            Assert.Less(end, 30f, "past the hero");
            float tel = RunUntil(b, ForemanState.Charge, 30f);
            Assert.GreaterOrEqual(tel, c.chargeTelegraph - 0.02f);
            RunUntil(b, ForemanState.ChargeRecover, 30f);
            Assert.AreEqual(end, b.X, 1e-4f);
            Assert.AreEqual(c.chargeRecover, b.RecoverTime, 1e-4f);
        }

        [Test]
        public void Charge_IntoTheWall_IsAlongerDaze()
        {
            var c = Shipped();
            var b = Brain(c, 30f); b.Forced = ForemanAttack.Charge; b.Engage();
            RunUntil(b, ForemanState.Charge, 57f);
            Assert.IsTrue(b.ChargeCrash);
            RunUntil(b, ForemanState.ChargeRecover, 57f);
            Assert.AreEqual(c.chargeCrashRecover, b.RecoverTime, 1e-4f);
            Assert.LessOrEqual(b.X, ArenaMax - c.chargeWallMargin + 1e-4f);
        }

        [Test]
        public void Options_DependOnDistance_AndNeverRepeatWhenBothOpen()
        {
            var c = Shipped();
            var b = Brain(c, 30f);
            CollectionAssert.AreEqual(new[] { ForemanAttack.Slam }, b.Options(34.5f).ToArray());
            CollectionAssert.AreEqual(new[] { ForemanAttack.Slam, ForemanAttack.Shove }, b.Options(32f).ToArray(), "within shoveRange: the shove opens too");
            CollectionAssert.AreEqual(new[] { ForemanAttack.Charge }, b.Options(45f).ToArray());
            Assert.AreEqual(2, b.Options(24f).Count, "5-6.5 m: both open");
            b.Forced = ForemanAttack.Slam; b.Engage();
            RunUntil(b, ForemanState.SlamTelegraph, 24.5f);
            b.Forced = null;
            CollectionAssert.AreEqual(new[] { ForemanAttack.Charge }, b.Options(b.X - 6f).ToArray());
        }

        [Test]
        public void Fight_IsDeterministic_ForTheSameSeed()
        {
            string Run()
            {
                var b = Brain(Shipped()); b.Engage();
                var log = new System.Text.StringBuilder();
                var last = b.State;
                for (int i = 0; i < 60 * 40; i++)
                {
                    float hero = 30f + 12f * Mathf.Sin(i * 0.004f);
                    b.Tick(1f / 60f, hero);
                    if (b.State != last) { log.Append(b.State).Append(','); last = b.State; }
                }
                return log.ToString();
            }
            string a = Run();
            Assert.AreEqual(a, Run());
            StringAssert.Contains("SlamTelegraph", a);
            StringAssert.Contains("ChargeTelegraph", a);
        }

        [Test]
        public void Hit_TakesHealth_AndDefeatIsFinal()
        {
            var c = Shipped();
            var b = Brain(c); b.Engage();
            int punches = 0;
            while (!b.Hit(c.punchDamage)) punches++;
            Assert.AreEqual(Mathf.CeilToInt(100f / c.punchDamage) - 1, punches);
            Assert.AreEqual(ForemanState.Defeated, b.State);
            Assert.IsFalse(b.Hit(10f));
            b.Tick(1f, 10f);
            Assert.AreEqual(ForemanState.Defeated, b.State);
        }

        [Test]
        public void StaysInsideTheArena()
        {
            var c = Shipped();
            var b = Brain(c, 58f);
            Assert.LessOrEqual(b.X, ArenaMax - c.bodyWidth * 0.5f + 1e-4f);
            b = Brain(c, -5f);
            Assert.GreaterOrEqual(b.X, ArenaMin + c.bodyWidth * 0.5f - 1e-4f);
        }
    
        // ---------------------------------------------------------------- P10: the shove and the crucibles (F6)

        [Test]
        public void Planted_IsGroundedAndNotWalking()
        {
            Assert.IsTrue(ForemanRules.Planted(true, 0f, 0.2f));
            Assert.IsTrue(ForemanRules.Planted(true, 0.19f, 0.2f));
            Assert.IsFalse(ForemanRules.Planted(true, -0.5f, 0.2f), "walking");
            Assert.IsFalse(ForemanRules.Planted(false, 0f, 0.2f), "in the air");
        }

        [Test]
        public void Shove_Telegraphs_Pushes_AndRecoversShort()
        {
            var c = Shipped();
            var b = Brain(c, 30f);
            b.Forced = ForemanAttack.Shove; b.Engage();
            RunUntil(b, ForemanState.ShoveTelegraph, 28f);
            Assert.AreEqual(ForemanState.ShoveTelegraph, b.State);
            Assert.GreaterOrEqual(b.TelegraphTime, EnemyCatalog.MinTelegraph);
            RunUntil(b, ForemanState.Shove, 28f);
            Assert.IsTrue(b.IsActive);
            Assert.Less(b.ShoveX, b.X, "the shoulder pushes toward the hero (left)");
            RunUntil(b, ForemanState.ShoveRecover, 28f);
            Assert.IsFalse(b.ShoveBlocked);
            Assert.AreEqual(c.shoveRecover, b.RecoverTime, 1e-4f);
        }

        [Test]
        public void Shove_BlockedByAPlantedGolem_StaggersHimLonger_OncePerShove()
        {
            var c = Shipped();
            Assert.Greater(c.shoveBlockedRecover, c.shoveRecover, "the weight earns a longer punish window");
            var b = Brain(c, 30f);
            Assert.IsFalse(b.BlockShove(), "only during the shove");
            b.Forced = ForemanAttack.Shove; b.Engage();
            RunUntil(b, ForemanState.Shove, 28f);
            Assert.IsTrue(b.BlockShove());
            Assert.AreEqual(ForemanState.ShoveRecover, b.State);
            Assert.IsTrue(b.ShoveBlocked);
            Assert.AreEqual(c.shoveBlockedRecover, b.RecoverTime, 1e-4f);
            Assert.IsFalse(b.BlockShove(), "once per shove");
            RunUntil(b, ForemanState.ShoveTelegraph, 28f);
            Assert.IsFalse(b.ShoveBlocked, "a new shove starts unblocked");
        }

        [Test]
        public void Crucibles_BurnAtAFixedRhythm_AndAlternate()
        {
            var c = Shipped();
            float cyc = c.crucibleCycle, burnFrom = cyc - c.crucibleBurn, warnFrom = burnFrom - c.crucibleWarn;
            Assert.AreEqual(CrucibleState.Cold, ForemanRules.Crucible(-1f, 0, c), "cold before the fight");
            Assert.AreEqual(CrucibleState.Cold, ForemanRules.Crucible(0f, 0, c));
            Assert.AreEqual(CrucibleState.Cold, ForemanRules.Crucible(warnFrom - 0.01f, 0, c));
            Assert.AreEqual(CrucibleState.Warn, ForemanRules.Crucible(warnFrom + 0.01f, 0, c));
            Assert.AreEqual(CrucibleState.Burning, ForemanRules.Crucible(burnFrom + 0.01f, 0, c));
            Assert.AreEqual(CrucibleState.Burning, ForemanRules.Crucible(cyc - 0.01f, 0, c));
            Assert.AreEqual(CrucibleState.Cold, ForemanRules.Crucible(cyc + 0.01f, 0, c), "the rhythm repeats");
            Assert.AreEqual(ForemanRules.Crucible(burnFrom + 0.3f, 0, c), ForemanRules.Crucible(burnFrom + 0.3f + 3f * cyc, 0, c));
            // the second crucible runs crucibleOffset of a cycle later: with 0.5 they never burn together
            Assert.AreEqual(0.5f, c.crucibleOffset, 1e-4f);
            Assert.AreEqual(CrucibleState.Cold, ForemanRules.Crucible(0.2f, 1, c), "the second starts cold, half a cycle later");
            Assert.AreEqual(CrucibleState.Burning, ForemanRules.Crucible(0.5f * cyc + burnFrom + 0.1f, 1, c));
            for (float t = 0f; t < 2f * cyc; t += 0.05f)
                Assert.IsFalse(ForemanRules.Crucible(t, 0, c) == CrucibleState.Burning && ForemanRules.Crucible(t, 1, c) == CrucibleState.Burning, $"both burning at t={t:F2}");
            Assert.AreEqual(1f, ForemanRules.CrucibleFill(burnFrom + 0.1f, 0, c), 1e-4f);
            Assert.AreEqual(0f, ForemanRules.CrucibleFill(0.1f, 0, c), 1e-4f);
            Assert.AreEqual(0.5f, ForemanRules.CrucibleFill(warnFrom + c.crucibleWarn * 0.5f, 0, c), 1e-3f);
            Assert.GreaterOrEqual(c.crucibleWarn, EnemyCatalog.MinTelegraph, "the burn is announced");
        }
}
}
