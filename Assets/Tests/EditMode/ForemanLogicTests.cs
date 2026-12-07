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
            Assert.AreEqual(1.54f, c.punchDamage, 1e-4f);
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
        public void Charge_IsLowEnough_ThatAJumpClearsHisWholeLength()
        {
            // The real jump (giant-motor.json): time the golem's feet spend above the charge's hurt box against the time
            // his box takes to pass under a golem 1.2 m wide, at full speed (coming down on him is a bounce, not a hit).
            var c = Shipped();
            var m = JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText("Assets/Nucleo/Data/giant-motor.json"));
            float g = m.Gravity, v = m.JumpSpeed, top = c.chargeHurtHeight;
            Assert.Less(top, m.jumpHeight, "the box is under the jump's apex");
            float up = (v - Mathf.Sqrt(v * v - 2f * g * top)) / g;                               // rising through the top
            float down = m.timeToApex + Mathf.Sqrt(2f * (m.jumpHeight - top) / (g * m.fallGravityMult)); // falling back past it
            float pass = (c.chargeHurtWidth + 1.2f) / c.chargeSpeed;
            Assert.Greater(down - up, pass * 1.2f, "the airtime above him beats the time he takes to pass, with room to spare");
            Assert.LessOrEqual(c.chargeHurtHeight, 1.6f, "he runs bent low (developer feedback 2026-12-05)");
        }

        [Test]
        public void ChargeBox_SitsAheadOfHisFeet_OnTheSideHeFaces()
        {
            var c = Shipped();
            var r = ForemanRules.ChargeBox(c, 20f, 1, 3f);
            Assert.AreEqual(20f + c.chargeHurtAhead, r.center.x, 1e-4f);
            Assert.AreEqual(3f, r.yMin, 1e-4f);
            Assert.AreEqual(c.chargeHurtHeight, r.height, 1e-4f);
            var l = ForemanRules.ChargeBox(c, 20f, -1, 3f);
            Assert.AreEqual(20f - c.chargeHurtAhead, l.center.x, 1e-4f);
        }

        [Test]
        public void LandingOnHisBack_OnlyWhenFallingOntoTheTop()
        {
            var c = Shipped();
            var box = ForemanRules.ChargeBox(c, 20f, 1, 0f);
            var onTop = new Rect(20f, box.yMax - 0.2f, 1f, 1.7f);
            Assert.IsTrue(ForemanRules.LandsOnBack(box, onTop, -3f, c.chargeBackBand), "falling onto his back");
            Assert.IsFalse(ForemanRules.LandsOnBack(box, onTop, 2f, c.chargeBackBand), "still rising: no");
            Assert.IsFalse(ForemanRules.LandsOnBack(box, new Rect(20f, 0f, 1f, 1.7f), -3f, c.chargeBackBand), "on the floor in front of him: hit, not a landing");
            Assert.IsFalse(ForemanRules.LandsOnBack(box, new Rect(20f, box.yMax + 0.5f, 1f, 1.7f), -3f, c.chargeBackBand), "still above him");
            Assert.IsFalse(ForemanRules.LandsOnBack(box, new Rect(box.xMax + 0.1f, box.yMax - 0.2f, 1f, 1.7f), -3f, c.chargeBackBand), "beside him");
            Assert.Greater(c.chargeBackHop, 0f);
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

        // ---------------------------------------------------------------- F6: the charge through a full crucible
        // F6's basins (tools/design/salas_hornos.py): x 5..11 and 49..55; his floor between them, 11..49.
        static readonly (float, float)[] Basins = { (5f, 11f), (49f, 55f) };
        const float FloorMin = 11f, FloorMax = 49f;

        static ForemanBrain ForgeBrain(ForemanConfig c, float x = 30f)
        {
            var b = new ForemanBrain(c, FloorMin, FloorMax, x);
            b.SetCrucibles(Basins, ArenaMin, ArenaMax);
            return b;
        }

        static void FillAll(ForemanBrain b) => b.Crucibles.Tick(60f, false);

        [Test]
        public void Crucibles_FillOverTime_InTurn_AndStayFull()
        {
            var c = Shipped();
            var set = new ForemanCrucibles(c, Basins);
            Assert.AreEqual(2, set.Count);
            Assert.AreEqual(CrucibleState.Cold, set.State(0), "cold before the fight");
            set.Tick(c.crucibleStart - 0.05f, false);
            Assert.AreEqual(0f, set.Fill(0), 1e-5f, "waits crucibleStart");
            set.Tick(0.05f + c.crucibleFill * 0.5f, false);
            Assert.AreEqual(CrucibleState.Filling, set.State(0));
            Assert.AreEqual(0.5f, set.Fill(0), 1e-3f, "fills at 1/crucibleFill per second");
            Assert.AreEqual(0f, set.Fill(1), 1e-5f, "the second starts crucibleOffset s later");
            set.Tick(c.crucibleFill * 0.5f + 0.01f, false);
            Assert.IsTrue(set.Full(0));
            Assert.AreEqual(CrucibleState.Full, set.State(0));
            set.Tick(60f, false);
            Assert.IsTrue(set.Full(0) && set.Full(1), "a full crucible stays full until spent");
            Assert.AreEqual(0f, set.UntilFull(0, false), 1e-5f);
        }

        [Test]
        public void Crucible_Spent_StaysEmpty_ThenRefills_FasterInPhase2()
        {
            var c = Shipped();
            Assert.Less(c.crucibleFillPhase2, c.crucibleFill);
            Assert.Less(c.crucibleRefillPhase2, c.crucibleRefill);
            var set = new ForemanCrucibles(c, Basins);
            set.Tick(60f, false);
            set.Spend(0, false);
            Assert.AreEqual(CrucibleState.Cold, set.State(0));
            Assert.AreEqual(c.crucibleRefill + c.crucibleFill, set.UntilFull(0, false), 1e-3f);
            set.Tick(c.crucibleRefill - 0.05f, false);
            Assert.AreEqual(0f, set.Fill(0), 1e-5f, "empty for the refill delay");
            set.Tick(0.05f + c.crucibleFill - 0.02f, false);
            Assert.IsFalse(set.Full(0));
            set.Tick(0.03f, false);
            Assert.IsTrue(set.Full(0), "full again after refill + fill");
            Assert.IsTrue(set.Full(1), "the other one was not touched");
            set.Spend(1, true);
            Assert.AreEqual(c.crucibleRefillPhase2 + c.crucibleFillPhase2, set.UntilFull(1, true), 1e-3f, "phase 2: faster");
            set.Tick(c.crucibleRefillPhase2 + c.crucibleFillPhase2 + 0.01f, true);
            Assert.IsTrue(set.Full(1));
            set.Reset();
            Assert.IsFalse(set.Full(0) || set.Full(1), "a rematch starts cold");
        }

        [Test]
        public void FirstAlong_FindsTheCrucibleTheRunMeets()
        {
            var set = new ForemanCrucibles(Shipped(), Basins);
            Assert.AreEqual(0, set.FirstAlong(30f, 6f, 1.1f, out float lip)); Assert.AreEqual(11f, lip, 1e-5f);
            Assert.AreEqual(1, set.FirstAlong(30f, 50f, 1.1f, out lip)); Assert.AreEqual(49f, lip, 1e-5f);
            Assert.AreEqual(-1, set.FirstAlong(30f, 20f, 1.1f, out _), "a run that stops on his floor meets none");
            Assert.AreEqual(0, set.FirstAlong(30f, 10.5f, 1.1f, out _), "his front reaches the lip before his feet");
            Assert.AreEqual(-1, set.FirstAlong(30f, 13f, 1.1f, out _));
        }

        [Test]
        public void Charge_IntoAFullCrucible_Burns_StunsWithDoubleDamage_ThenClimbsOut()
        {
            var c = Shipped();
            var b = ForgeBrain(c, 30f);
            int burned = -1; b.Burned += i => burned = i;
            b.Forced = ForemanAttack.Charge; b.Engage();
            FillAll(b);
            // the golem baits him from beside the left crucible: the overshoot carries him over its lip
            const float hero = 13.5f;
            RunUntil(b, ForemanState.ChargeTelegraph, hero);
            Assert.AreEqual(0, b.PlungeIndex, "the run is planned into the full crucible");
            RunUntil(b, ForemanState.Burn, hero);
            Assert.AreEqual(ForemanState.Burn, b.State);
            Assert.AreEqual(0, burned);
            Assert.IsTrue(b.X > 5f && b.X < 11f, $"his feet in the basin (x={b.X:F2})");
            Assert.AreEqual(11f - c.bodyWidth * 0.5f - c.burnInset, b.X, 1e-3f);
            Assert.IsFalse(b.Crucibles.Full(0), "the crucible splashed out");
            Assert.IsTrue(b.IsBurning && b.IsRecovering, "a punish window");
            Assert.AreEqual(c.burnDamageMult, b.DamageMult, 1e-5f);
            float h = b.Health;
            b.Hit(2f);
            Assert.AreEqual(h - 2f * c.burnDamageMult, b.Health, 1e-4f, "punches take double");
            float stun = RunUntil(b, ForemanState.BurnClimb, hero);
            Assert.AreEqual(c.burnStun, stun, 0.03f, "stunned burnStun s");
            Assert.AreEqual(1f, b.DamageMult, 1e-5f, "climbing out: normal damage");
            RunUntil(b, ForemanState.Walk, hero);
            Assert.GreaterOrEqual(b.X, FloorMin + c.bodyWidth * 0.5f - 1e-4f, "back on his floor");
            Assert.AreEqual(-1, b.PlungeIndex);
        }

        [Test]
        public void Charge_AtACrucibleNotFull_StopsAtTheLip()
        {
            var c = Shipped();
            var b = ForgeBrain(c, 30f);
            b.Forced = ForemanAttack.Charge; b.Engage();
            RunUntil(b, ForemanState.ChargeRecover, 13.5f);
            Assert.AreEqual(ForemanState.ChargeRecover, b.State);
            Assert.IsTrue(b.ChargeAtLip);
            Assert.IsFalse(b.ChargeCrash);
            Assert.GreaterOrEqual(b.X, FloorMin + c.bodyWidth * 0.5f - 1e-4f, "he does not wade into it");
            Assert.AreEqual(c.chargeRecover, b.RecoverTime, 1e-4f);
        }

        [Test]
        public void Charge_AtACrucibleThatFillsOnTheWay_StillBurns()
        {
            var c = Shipped();
            var b = ForgeBrain(c, 30f);
            b.Forced = ForemanAttack.Charge; b.Engage();
            // left crucible full 0.3 s from now: after the paw starts, before he reaches it
            b.Crucibles.Tick(b.Crucibles.UntilFull(0, false) - 0.3f - c.firstAttackDelay, false);
            RunUntil(b, ForemanState.ChargeTelegraph, 13.5f);
            Assert.IsFalse(b.Crucibles.Full(0));
            RunUntil(b, ForemanState.Burn, 13.5f, 6f);
            Assert.AreEqual(ForemanState.Burn, b.State, "the stop is re-planned while he runs");
        }

        [Test]
        public void Charge_Accelerates_ThenSkidsToAStop()
        {
            var c = Shipped();
            var b = Brain(c, 45f); b.Forced = ForemanAttack.Charge; b.Engage();
            RunUntil(b, ForemanState.Charge, 20f);
            b.Tick(1f / 60f, 20f);
            float first = b.ChargeSpeedNow;
            Assert.Less(first, c.chargeSpeed * 0.6f, "starts slow");
            float top = 0f, last = 0f; bool skid = false, slowedInSkid = true;
            while (b.State == ForemanState.Charge)
            {
                b.Tick(1f / 60f, 20f);
                if (b.State != ForemanState.Charge) break;
                top = Mathf.Max(top, b.ChargeSpeedNow);
                if (b.Skidding) { if (skid && b.ChargeSpeedNow > last + 1e-4f) slowedInSkid = false; skid = true; }
                last = b.ChargeSpeedNow;
            }
            Assert.AreEqual(c.chargeSpeed, top, 1e-3f, "reaches top speed");
            Assert.IsTrue(skid, "brakes at the end");
            Assert.IsTrue(slowedInSkid, "the skid only slows him");
            Assert.Less(last, c.chargeSpeed * 0.5f);
        }

        [Test]
        public void Phase2_ChainsASecondCharge_WithAShortPaw()
        {
            var c = Shipped(); c.chargeChainChance = 1f;
            var b = Brain(c, 45f); b.Forced = ForemanAttack.Charge; b.Engage(); b.SetHealth(30f);
            RunUntil(b, ForemanState.Charge, 30f);
            int dir = b.Facing;
            RunUntil(b, ForemanState.ChargeTelegraph, 30f);
            Assert.IsTrue(b.Chained);
            Assert.AreEqual(-dir, b.Facing, "straight back at the hero");
            Assert.AreEqual(Mathf.Max(EnemyCatalog.MinTelegraph, c.chargeChainTelegraph * c.phase2TelegraphMult), b.TelegraphTime, 1e-4f);
            RunUntil(b, ForemanState.Charge, 30f);
            RunUntil(b, ForemanState.ChargeRecover, 30f);
            Assert.AreEqual(ForemanState.ChargeRecover, b.State, "only one chained charge");

            var p1 = Brain(c, 45f); p1.Forced = ForemanAttack.Charge; p1.Engage();
            RunUntil(p1, ForemanState.Charge, 30f);
            RunUntil(p1, ForemanState.ChargeRecover, 30f);
            Assert.IsFalse(p1.Chained, "phase 1 never chains");
        }

        [Test]
        public void Phase2_CruciblesFillFaster_InTheFight()
        {
            var c = Shipped();
            float Until(bool phase2)
            {
                var b = ForgeBrain(c, 30f); b.Forced = ForemanAttack.Slam; b.Engage();
                if (phase2) b.SetHealth(30f);
                float t = 0f;
                while (!b.Crucibles.Full(0) && t < 30f) { b.Tick(1f / 60f, 30f); t += 1f / 60f; }
                return t;
            }
            Assert.AreEqual(c.crucibleStart + c.crucibleFill, Until(false), 0.05f);
            Assert.AreEqual(c.crucibleStart + c.crucibleFillPhase2, Until(true), 0.05f);
            var d = ForgeBrain(c, 30f);
            d.Tick(10f, 30f);
            Assert.AreEqual(0f, d.Crucibles.Fill(0), 1e-5f, "dormant: the forge waits for the fight");
        }
    
        // ---------------------------------------------------------------- roadmap 0r: no safe spot; the hanging crucible
        const float HeroHalf = 0.8f, Dt = 1f / 60f;

        [Test]
        public void HeroOutOfReach_OnlySlagRain_AimedAtHim_NeverAFloorAttack()
        {
            var c = Shipped();
            var b = ForgeBrain(c, 20f); b.Engage();
            float[] last = null; int rains = 0;
            b.SlagMarked += xs => { last = xs; rains++; };
            for (float t = 0f; t < 20f; t += Dt)
            {
                b.Tick(Dt, 30f, true);
                Assert.IsFalse(b.State is ForemanState.ChargeTelegraph or ForemanState.ShoveTelegraph, $"a floor attack at t={t:F2}");
                if (b.State == ForemanState.SlamTelegraph) Assert.IsTrue(b.Raining);
            }
            Assert.GreaterOrEqual(rains, 4, "he keeps raining slag on him");
            Assert.IsTrue(last.Any(x => Mathf.Abs(x - 30f) <= c.slagWidth * 0.5f + HeroHalf), "a lump over the golem");
        }

        [Test]
        public void IdleHeroAtEveryStandableSpot_IsAttackedWithinAFewSeconds()
        {
            var c = Shipped();
            var spots = new System.Collections.Generic.List<(float x, bool high, string where)>();
            for (float x = 12.5f; x <= 47.5f; x += 2.5f) spots.Add((x, false, "floor"));
            for (float x = 25.5f; x <= 34.5f; x += 1.5f) spots.Add((x, true, "walkway"));
            spots.Add((23.5f, true, "left vines")); spots.Add((35.5f, true, "right vines"));
            spots.Add((7f, true, "left basin")); spots.Add((52f, true, "right basin"));
            foreach (var (hx, high, where) in spots)
            {
                var b = ForgeBrain(c, hx < 30f ? 40f : 20f); b.Engage();
                float hitAt = -1f, t = 0f;
                b.Slammed += x => { if (!high && hx > FloorMin + 0.4f && hx < FloorMax - 0.4f && Mathf.Abs(hx - x) <= c.slamWidth * 0.5f + c.shockRange && hitAt < 0f) hitAt = t; };
                b.SlagMarked += xs => { if (hitAt < 0f && xs.Any(x => Mathf.Abs(x - hx) <= c.slagWidth * 0.5f + HeroHalf)) hitAt = t; };
                for (; t < 8f && hitAt < 0f; t += Dt)
                {
                    b.Tick(Dt, hx, high);
                    if (high) continue;
                    if (b.State == ForemanState.Charge && Mathf.Abs(b.X - hx) <= c.chargeHurtWidth * 0.5f + HeroHalf) hitAt = t;
                    if (b.State == ForemanState.Shove && Mathf.Abs(b.ShoveX - hx) <= c.shoveReach * 0.5f + HeroHalf) hitAt = t;
                }
                Assert.GreaterOrEqual(hitAt, 0f, $"{where} x={hx}: never attacked");
                Assert.LessOrEqual(hitAt, 6f, $"{where} x={hx}: attacked only after {hitAt:F1} s");
            }
        }

        [Test]
        public void HangingCrucible_OnHim_BurnsHimInPlace_LikeABasin()
        {
            var c = Shipped();
            var b = ForgeBrain(c, c.hangX); b.Engage();
            bool? poured = null; b.HangPoured += on => poured = on;
            b.Tick(Dt, c.hangX, true);
            Assert.IsTrue(b.Hanging.Tip());
            Assert.IsFalse(b.Hanging.Tip(), "once");
            float t = 0f;
            while (poured == null && t < 2f) { b.Tick(Dt, c.hangX, true); t += Dt; }
            Assert.AreEqual(true, poured);
            Assert.AreEqual(c.hangTip, t, 2f * Dt);
            Assert.AreEqual(ForemanState.Burn, b.State);
            Assert.IsTrue(b.BurnInPlace);
            Assert.AreEqual(c.burnStun, b.RecoverTime, 1e-4f);
            float h = b.Health; b.Hit(1f);
            Assert.AreEqual(h - c.burnDamageMult, b.Health, 1e-4f, "punches ×2, as in a basin");
            Assert.AreEqual(0f, b.Hanging.PuddleLeft, "all of it went on him");
            float x0 = b.X;
            RunUntil(b, ForemanState.Walk, c.hangX, 5f);
            Assert.AreEqual(x0, b.X, 1e-3f, "he climbs out where he stands");
            Assert.IsFalse(b.BurnInPlace);
        }

        [Test]
        public void HangingCrucible_Missed_SpillsABurningPuddle_AndTakesLongToRefill()
        {
            var c = Shipped();
            var b = ForgeBrain(c, 15f); b.Engage();
            bool? poured = null; b.HangPoured += on => poured = on;
            Assert.IsTrue(b.Hanging.Tip());
            for (float t = 0f; t < c.hangTip + 0.1f; t += Dt) b.Tick(Dt, 15f, true);
            Assert.AreEqual(false, poured);
            Assert.AreNotEqual(ForemanState.Burn, b.State);
            Assert.Greater(b.Hanging.PuddleLeft, c.hangPuddle - 0.2f);
            Assert.AreEqual(HangState.Refilling, b.Hanging.State);
            Assert.GreaterOrEqual(c.hangRefill, 10f, "a long refill: one good try, then the floor again");
            for (float t = 0f; t < c.hangRefill - 0.5f; t += Dt) b.Hanging.Tick(Dt, false);
            Assert.IsFalse(b.Hanging.Tip(), "still refilling");
            for (float t = 0f; t < 1f; t += Dt) b.Hanging.Tick(Dt, false);
            Assert.AreEqual(HangState.Full, b.Hanging.State);
            Assert.IsTrue(b.Hanging.Tip());
        }

        [Test]
        public void HangingCrucible_PoursOnHisFloor_BesideTheWalkway_ItsChainReachedFromIt()
        {
            // F6: the walkway is the cells x 25..34 of row 8 (top y = 9), between the vines at 23-24 and 35-36
            var c = Shipped();
            Assert.IsTrue(c.hangEnabled);
            Assert.GreaterOrEqual(c.hangX - c.hangHalf, 37f, "it pours beside the walkway, not onto it or the vines");
            Assert.LessOrEqual(c.hangX + c.hangHalf, FloorMax - 1f, "on his floor");
            Assert.LessOrEqual(c.hangChainX - c.hangChainW * 0.5f, 35.8f, "a punch from the walkway's end reaches the chain");
            Assert.LessOrEqual(c.hangChainY - c.hangChainH * 0.5f, 9.6f);
            Assert.Greater(c.hangChainY - c.hangChainH * 0.5f, 3f + 4.5f, "out of reach from the floor");
            Assert.GreaterOrEqual(c.hangRefill, c.crucibleFill, "refills slower than a floor crucible");
        }
}
}
