using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>La copia (N2, design/combate/jefes-mecanicas.md "N2, La Sombra del núcleo: la copia"): in phase 3 La Sombra
    /// copies the golem's last combat ability. Tracking, the move each ability becomes, the fallback for the non-combat
    /// abilities, when in phase 3 he copies, the tell and the punish windows, and the crystal punched back.</summary>
    public sealed class ShadowMimicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/sombra.json";
        const float ArenaMin = 1f, ArenaMax = 59f, Dt = 1f / 60f;
        static ShadowConfig Shipped() => ShadowConfig.FromJson(File.ReadAllText(ConfigPath));

        static ShadowBrain Phase3(ShadowConfig c, HeroAbilityTrack track, float x = 30f)
        {
            var b = new ShadowBrain(c, ArenaMin, ArenaMax, x) { Track = track };
            b.SetHealth(c.phase3Health - 3f); // phase 3 shown (no roar, no floor intro)
            b.Engage();
            return b;
        }

        static float RunUntil(ShadowBrain b, ShadowState state, float heroX, float limit = 30f)
        {
            float t = 0f;
            while (b.State != state && t < limit) { b.Tick(Dt, heroX); t += Dt; }
            return t;
        }

        static HeroAbilityTrack Used(params HeroAbility[] abilities)
        {
            var t = new HeroAbilityTrack();
            foreach (var a in abilities) t.Note(a);
            return t;
        }

        // ---------------------------------------------------------------- tracking and mapping

        [Test]
        public void Track_RemembersTheLastAbility_AndTheLastCombatOne()
        {
            var t = new HeroAbilityTrack();
            Assert.AreEqual(HeroAbility.None, t.Last);
            Assert.AreEqual(HeroAbility.None, t.LastCombat);
            t.Note(HeroAbility.Stomp);
            t.Note(HeroAbility.Throw);
            Assert.AreEqual(HeroAbility.Throw, t.Last);
            Assert.AreEqual(HeroAbility.Throw, t.LastCombat);
            t.Note(HeroAbility.WallJump);
            Assert.AreEqual(HeroAbility.WallJump, t.Last, "the wall jump is remembered as the last thing he did");
            Assert.AreEqual(HeroAbility.Throw, t.LastCombat, "but the copy falls back to the combat ability before it");
            t.Note(HeroAbility.None);
            Assert.AreEqual(HeroAbility.WallJump, t.Last, "None is not an ability");
            t.Clear();
            Assert.AreEqual(HeroAbility.None, t.LastCombat);
        }

        [TestCase(HeroAbility.Stomp, MimicMove.Stomp)]
        [TestCase(HeroAbility.Ram, MimicMove.Charge)]
        [TestCase(HeroAbility.Throw, MimicMove.Throw)]
        [TestCase(HeroAbility.Purify, MimicMove.Purify)]
        public void EveryCombatAbility_BecomesItsOwnCopy(HeroAbility a, MimicMove m)
        {
            Assert.AreEqual(m, MimicRules.MoveFor(a));
            Assert.AreEqual(m, MimicRules.Choose(Used(a), MimicMove.Purify == m ? MimicMove.Stomp : MimicMove.Purify));
        }

        [TestCase(HeroAbility.Glyph)]
        [TestCase(HeroAbility.Vine)]
        [TestCase(HeroAbility.WallJump)]
        [TestCase(HeroAbility.Bounce)]
        [TestCase(HeroAbility.None)]
        public void NonCombatAbilities_AreNotCopied_TheyFallBack(HeroAbility a)
        {
            Assert.IsNull(MimicRules.MoveFor(a));
            Assert.AreEqual(MimicMove.Charge, MimicRules.Choose(Used(HeroAbility.Ram, a), MimicMove.Stomp), "the combat ability used before it");
            Assert.AreEqual(MimicMove.Stomp, MimicRules.Choose(Used(a), MimicMove.Stomp), "none before it: the default move");
        }

        [Test]
        public void TheDefaultMove_ComesFromTheJson()
        {
            Assert.AreEqual(MimicMove.Stomp, Shipped().MimicFallback);
            Assert.AreEqual(MimicMove.Throw, MimicRules.Parse("throw"));
            Assert.AreEqual(MimicMove.Stomp, MimicRules.Parse("nonsense"));
            Assert.AreEqual(MimicMove.Stomp, MimicRules.Choose(null, MimicMove.Stomp));
        }

        // ---------------------------------------------------------------- when he copies

        [Test]
        public void IsTurn_TheSecondAttackThenEveryThird()
        {
            var c = Shipped();
            Assert.AreEqual(3, c.mimicPhase);
            var turns = new List<int>();
            for (int n = 1; n <= 11; n++) if (MimicRules.IsTurn(n, c.mimicFirst, c.mimicEvery)) turns.Add(n);
            CollectionAssert.AreEqual(new[] { 2, 5, 8, 11 }, turns);
            Assert.IsFalse(MimicRules.IsTurn(5, 0, 3), "first 0: never");
            Assert.IsTrue(MimicRules.IsTurn(2, 2, 0) && !MimicRules.IsTurn(5, 2, 0), "every 0: only once");
        }

        [Test]
        public void NoCopy_BeforePhase3()
        {
            var c = Shipped();
            var b = new ShadowBrain(c, ArenaMin, ArenaMax, 30f) { Track = Used(HeroAbility.Stomp) };
            b.SetHealth(50f); // phase 2
            b.Engage();
            int copies = 0; b.Mimicked += (m, a) => copies++;
            for (int i = 0; i < 60 * 40; i++) b.Tick(Dt, 22f);
            Assert.AreEqual(0, copies);
        }

        [Test]
        public void Phase3_AfterTheRoar_FloorFirst_ThenTheCopy()
        {
            var c = Shipped();
            var b = new ShadowBrain(c, ArenaMin, ArenaMax, 30f) { Track = Used(HeroAbility.Ram) };
            b.Engage();
            b.SetHealth(c.phase3Health - 2f, false); // the shift into phase 3 plays
            var order = new List<ShadowState>();
            var last = b.State;
            for (int i = 0; i < 60 * 30 && order.Count < 3; i++)
            {
                b.Tick(Dt, 18f);
                if (b.State != last && (b.State == ShadowState.MimicRead || (b.IsTelegraph && b.State != ShadowState.MimicTelegraph))) order.Add(b.State);
                last = b.State;
            }
            Assert.AreEqual(ShadowState.FloorTelegraph, order[0], "the phase opens with its corrupted floor");
            Assert.AreEqual(ShadowState.MimicRead, order[1], "the second attack of phase 3 is the copy");
            Assert.AreEqual(MimicMove.Charge, b.Mimic, "he copies the golem's embestida");
            Assert.AreEqual(HeroAbility.Ram, b.MimicSource);
        }

        [Test]
        public void Phase3_CopiesEveryThirdAttack_TheLatestAbility()
        {
            var c = Shipped();
            var track = Used(HeroAbility.Stomp);
            var b = Phase3(c, track);
            var copies = new List<MimicMove>();
            b.Mimicked += (m, a) =>
            {
                copies.Add(m);
                track.Note(copies.Count == 1 ? HeroAbility.Purify : HeroAbility.Vine); // what the golem does next
            };
            int attacks = 0; var last = b.State;
            for (int i = 0; i < 60 * 120 && attacks < 8; i++)
            {
                b.Tick(Dt, 18f);
                if (b.State != last && (b.State == ShadowState.MimicRead || (b.IsTelegraph && b.State != ShadowState.MimicTelegraph))) attacks++;
                last = b.State;
            }
            Assert.AreEqual(8, attacks);
            CollectionAssert.AreEqual(new[] { MimicMove.Stomp, MimicMove.Purify, MimicMove.Purify }, copies,
                "attacks 2, 5, 8: the stomp, then the purify he saw, then still the purify (Lianas falls back)");
        }

        // ---------------------------------------------------------------- the tell and the punish windows

        [Test]
        public void TheTell_IsShortButReadable_AndAlwaysOpensWithTheRead()
        {
            var c = Shipped();
            foreach (MimicMove m in System.Enum.GetValues(typeof(MimicMove)))
            {
                float total = c.Telegraph(c.mimicRead + c.MimicTelegraph(m), 3);
                Assert.That(total, Is.InRange(EnemyCatalog.MinTelegraph, 1.0f), $"{m}: ritmo del juego, no slow wind-ups");
                Assert.Greater(c.mimicRead, 0.15f, "the read is a beat you can see");
            }
            var b = Phase3(c, Used(HeroAbility.Throw)); b.Forced = ShadowAttack.Mimic;
            RunUntil(b, ShadowState.MimicRead, 18f);
            Assert.AreEqual(ShadowState.MimicRead, b.State);
            Assert.IsTrue(b.IsTelegraph);
            float read = RunUntil(b, ShadowState.MimicTelegraph, 18f);
            Assert.AreEqual(c.mimicRead, read, 2f * Dt);
            float windup = RunUntil(b, ShadowState.MimicActive, 18f);
            Assert.AreEqual(b.MimicWindup, windup, 2f * Dt);
        }

        [Test]
        public void EveryCopy_EndsInAnOpening_LongerAndRicherThanTheUsualWindow()
        {
            var c = Shipped();
            Assert.Greater(c.mimicWindowHits, c.rhythm.windowHits, "more punches than a normal window");
            foreach (var (ability, move) in new[] { (HeroAbility.Stomp, MimicMove.Stomp), (HeroAbility.Ram, MimicMove.Charge), (HeroAbility.Throw, MimicMove.Throw), (HeroAbility.Purify, MimicMove.Purify) })
            {
                var b = Phase3(c, Used(ability), 40f); b.Forced = ShadowAttack.Mimic;
                RunUntil(b, ShadowState.MimicExposed, 18f);
                Assert.AreEqual(ShadowState.MimicExposed, b.State, move.ToString());
                Assert.AreEqual(move, b.Mimic);
                Assert.IsTrue(b.IsRecovering && b.InOpening);
                Assert.GreaterOrEqual(b.RecoverTime, c.MimicExposed(move) - 1e-4f);
                Assert.GreaterOrEqual(b.RecoverTime, 1f, "a generous punish window");
                Assert.AreEqual(0f, b.Lift, 1e-4f);
                for (int i = 0; i < c.mimicWindowHits - 1; i++) { b.Hit(0.1f); Assert.IsFalse(b.Deflects, $"{move}: punch {i + 1} counts"); }
                b.Hit(0.1f);
                Assert.AreEqual(ShadowState.Walk, b.State, "the last punch of the window: he pulls himself together");
            }
        }

        [Test]
        public void CopiedStomp_DropsOnTheGolemsSpotAtTakeOff_AndSendsTheWaves()
        {
            var c = Shipped();
            var b = Phase3(c, Used(HeroAbility.Stomp)); b.Forced = ShadowAttack.Mimic;
            float? landed = null; b.MimicStomped += x => landed = x;
            RunUntil(b, ShadowState.MimicTelegraph, 20f);
            Assert.AreEqual(20f, b.MimicStompX, 1e-3f, "follows the golem through the tell");
            RunUntil(b, ShadowState.MimicActive, 24f);
            float maxLift = 0f;
            while (b.State == ShadowState.MimicActive) { b.Tick(Dt, 10f); maxLift = UnityEngine.Mathf.Max(maxLift, b.Lift); } // the golem ran: too late
            Assert.AreEqual(24f, landed ?? -1f, 1e-3f, "fixed at take-off");
            Assert.AreEqual(c.mimicStompApex, maxLift, 0.2f);
            Assert.Less(c.mimicWaveHeight, 2.3f, "the wave is jumped (the golem jumps 2.3 m)");
            Assert.Greater(c.mimicWaveHeight, c.shockHeight, "taller than his own stomp's waves");
        }

        [Test]
        public void CopiedCharge_LungesAtTheGolem_AimLockedAtTheWindup_Braking_OrIntoTheWall()
        {
            var c = Shipped();
            var b = Phase3(c, Used(HeroAbility.Ram), 40f); b.Forced = ShadowAttack.Mimic;
            float? end = null; b.MimicCrashed += x => end = x;
            RunUntil(b, ShadowState.MimicTelegraph, 35f);
            float from = b.MimicChargeFromX;
            Assert.AreEqual(b.X, from, 1e-3f, "the line starts at his feet");
            float want = from - UnityEngine.Mathf.Clamp(from - (35f - c.mimicChargePast + c.mimicChargeHurtAhead + c.mimicChargeHurtWidth * 0.5f), c.mimicChargeMinReach, c.mimicChargeReach);
            Assert.AreEqual(want, b.MimicChargeEndX, 1e-3f, "aimed at the golem: the front stops a short step past it");
            Assert.AreEqual(35f - c.mimicChargePast, b.MimicChargeEndX - c.mimicChargeHurtAhead - c.mimicChargeHurtWidth * 0.5f, 0.05f);
            RunUntil(b, ShadowState.MimicActive, 60f); // the golem jumped behind him in the wind-up: too late, the line is locked
            Assert.AreEqual(want, b.MimicChargeEndX, 1e-3f, "locked from the wind-up on");
            Assert.AreEqual(-1, b.Facing);
            float top = 0f, last = 0f;
            while (b.State == ShadowState.MimicActive) { b.Tick(Dt, 60f); if (b.State == ShadowState.MimicActive) { top = UnityEngine.Mathf.Max(top, b.MimicChargeSpeedNow); last = b.MimicChargeSpeedNow; } }
            Assert.AreEqual(c.mimicChargeSpeed, top, 0.5f, "full speed almost at once");
            Assert.Less(last, top * 0.6f, "he brakes over the last stretch (the skid)");
            Assert.AreEqual(want, end ?? -1f, 1e-3f);
            Assert.IsFalse(b.MimicChargeCrash);
            Assert.AreEqual(c.mimicChargeExposed, b.RecoverTime, 1e-4f);

            var w = Phase3(c, Used(HeroAbility.Ram), 6f); w.Forced = ShadowAttack.Mimic;
            RunUntil(w, ShadowState.MimicExposed, 1.5f); // the golem backed against the left wall: his shoulder goes into it (the golem's answer there is the clash)
            Assert.IsTrue(w.MimicChargeCrash);
            Assert.LessOrEqual(w.X, ArenaMin + c.bodyWidth * 0.5f + 0.5f);
            Assert.AreEqual(c.mimicChargeCrashExposed, w.RecoverTime, 1e-4f, "the wall dazes him longer");
            Assert.Greater(c.mimicChargeCrashExposed, c.mimicChargeExposed);
        }

        [Test]
        public void CopiedCharge_TheLineIsLeftInTime_AndHeStopsAPunchAway()
        {
            // a golem standing where he keeps it (keepDistance), or at his feet punching, leaves the marked line backwards,
            // reacting late, before the lunge's front reaches it; he stops close enough to punish without a chase. Full
            // size: not jumped.
            var c = Shipped();
            var m = UnityEngine.JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText("Assets/Nucleo/Data/giant-motor.json"));
            const float heroHalf = 0.65f, reaction = 0.3f;
            foreach (float range in new[] { c.keepDistance, c.bodyWidth * 0.5f + 1.5f })
            {
                var b = Phase3(c, Used(HeroAbility.Ram), 40f); b.Forced = ShadowAttack.Mimic;
                RunUntil(b, ShadowState.MimicRead, 40f - range);
                float heroX = b.X - range, t = 0f, contact = -1f;
                while (b.State is ShadowState.MimicRead or ShadowState.MimicTelegraph or ShadowState.MimicActive && t < 5f)
                {
                    b.Tick(Dt, heroX); t += Dt;
                    float front = b.X - c.mimicChargeHurtAhead - c.mimicChargeHurtWidth * 0.5f;
                    if (contact < 0f && front <= heroX + heroHalf) contact = t;
                }
                float frontEnd = b.MimicChargeEndX - c.mimicChargeHurtAhead - c.mimicChargeHurtWidth * 0.5f;
                Assert.Less(frontEnd, heroX - heroHalf, $"{range}: a golem that stands still is hit");
                if (contact < c.mimicRead) contact = c.Telegraph(c.mimicRead + c.mimicChargeTelegraph, 3); // already under his front: the tell is the time
                float escape = (heroX + heroHalf - frontEnd) / m.maxSpeed;
                Assert.Greater(contact, reaction + escape + 0.05f, $"{range}: backing out of the line beats the lunge");
                float body = b.X - c.bodyWidth * 0.5f, standing = frontEnd - heroHalf - 0.3f;
                Assert.LessOrEqual(body - standing, 2.4f, $"{range}: out of the line, he is a step and a punch away");
            }
            Assert.Less(c.mimicChargeHurtHeight, c.height, "his body, not a shrunken ball");
            Assert.Greater(c.mimicChargeHurtHeight, m.jumpHeight, "and not jumped: the dodge is out of the line");
        }

        [Test]
        public void CopiedCharge_MetHeadOnByTheGolemsOwn_StaggersHim()
        {
            var c = Shipped();
            var b = Phase3(c, Used(HeroAbility.Ram), 40f); b.Forced = ShadowAttack.Mimic;
            int staggers = 0; b.Staggered += () => staggers++;
            RunUntil(b, ShadowState.MimicTelegraph, 20f);
            Assert.IsFalse(b.CanClash);
            Assert.IsFalse(b.ClashHit(), "not in the wind-up");
            Assert.AreEqual(ShadowState.MimicTelegraph, b.State);
            RunUntil(b, ShadowState.MimicActive, 20f);
            for (int i = 0; i < 6; i++) b.Tick(Dt, 20f);
            Assert.IsTrue(b.CanClash);
            float h0 = b.Health, x0 = b.X;
            Assert.IsFalse(b.ClashHit());
            Assert.AreEqual(ShadowState.MimicStagger, b.State);
            Assert.IsTrue(b.MimicClashed);
            Assert.AreEqual(1, staggers);
            Assert.AreEqual(h0 - c.mimicClashDamage, b.Health, 1e-4f);
            Assert.AreEqual(c.mimicClashStagger, b.RecoverTime, 1e-4f);
            Assert.GreaterOrEqual(c.mimicClashStagger, c.mimicChargeExposed, "meeting it is worth at least dodging it");
            for (int i = 0; i < 30; i++) b.Tick(Dt, 20f);
            Assert.AreEqual(x0 + c.mimicClashPush, b.X, 0.05f, "thrown back along his own line");
            for (int i = 0; i < c.mimicWindowHits - 1; i++) { b.Hit(0.1f); Assert.AreEqual(ShadowState.MimicStagger, b.State); }
            RunUntil(b, ShadowState.Walk, 20f);
            Assert.AreEqual(ShadowState.Walk, b.State);
        }

        [Test]
        public void CopiedThrow_PunchedBack_StaggersHimWithABiggerWindow()
        {
            var c = Shipped();
            var b = Phase3(c, Used(HeroAbility.Throw)); b.Forced = ShadowAttack.Mimic;
            float? thrownAt = null; b.MimicThrown += x => thrownAt = x;
            int staggers = 0; b.Staggered += () => staggers++;
            RunUntil(b, ShadowState.MimicExposed, 20f);
            Assert.AreEqual(20f, thrownAt ?? -1f, 1e-3f);
            float h0 = b.Health;
            Assert.IsFalse(b.ReflectHit());
            Assert.AreEqual(ShadowState.MimicStagger, b.State);
            Assert.AreEqual(1, staggers);
            Assert.AreEqual(h0 - c.mimicReflectDamage, b.Health, 1e-4f);
            Assert.AreEqual(c.mimicStaggerTime, b.RecoverTime, 1e-4f);
            Assert.Greater(c.mimicStaggerTime, c.mimicThrowExposed, "punching it back is worth more than dodging it");
            Assert.Greater(c.mimicReflectDamage, c.punchDamage);
            for (int i = 0; i < c.mimicWindowHits - 1; i++) { b.Hit(0.1f); Assert.AreEqual(ShadowState.MimicStagger, b.State); }
            RunUntil(b, ShadowState.Walk, 20f);
            Assert.AreEqual(ShadowState.Walk, b.State, "he straightens up");
        }

        [Test]
        public void CopiedThrow_AtCloseRange_HeHopsBackFirst()
        {
            var c = Shipped();
            var b = Phase3(c, Used(HeroAbility.Throw)); b.Forced = ShadowAttack.Mimic;
            float x0 = -1f; b.Mimicked += (m, a) => x0 = b.X;
            RunUntil(b, ShadowState.MimicActive, 28f); // the golem at his feet
            Assert.Greater(b.X, x0 + c.mimicThrowBackstep * 0.8f, "away from the golem");
            Assert.LessOrEqual(b.X, x0 + c.mimicThrowBackstep + 1e-3f);
            var far = Phase3(c, Used(HeroAbility.Throw)); far.Forced = ShadowAttack.Mimic;
            float f0 = -1f; far.Mimicked += (m, a) => f0 = far.X;
            RunUntil(far, ShadowState.MimicActive, 10f);
            Assert.AreEqual(f0, far.X, 1e-3f, "with room to throw he stays put");
        }

        [Test]
        public void ReflectHit_DoesNothingDuringTheRoar_OrInTheAir()
        {
            var c = Shipped();
            var b = new ShadowBrain(c, ArenaMin, ArenaMax, 30f);
            b.Engage();
            b.SetHealth(c.phase3Health - 1f, false);
            RunUntil(b, ShadowState.Shift, 20f);
            float h = b.Health;
            Assert.IsFalse(b.ReflectHit());
            Assert.AreEqual(ShadowState.Shift, b.State);
            Assert.AreEqual(h, b.Health, 1e-4f);
            var a = Phase3(c, Used(HeroAbility.Stomp)); a.Forced = ShadowAttack.Mimic;
            RunUntil(a, ShadowState.MimicActive, 20f);
            for (int i = 0; i < 10; i++) a.Tick(Dt, 20f);
            Assert.Greater(a.Lift, 0.5f);
            a.ReflectHit();
            Assert.AreEqual(ShadowState.MimicActive, a.State, "in the air the crystal cannot reach him");
        }

        [Test]
        public void ReflectHit_CanFinishHim()
        {
            var c = Shipped();
            var b = Phase3(c, Used(HeroAbility.Throw));
            b.Hit(b.Health - 1f);
            Assert.IsTrue(b.ReflectHit());
            Assert.AreEqual(ShadowState.Defeated, b.State);
        }

        [Test]
        public void CopiedPurify_ReachIsEscapableDuringTheTell()
        {
            var c = Shipped();
            float tell = c.Telegraph(c.mimicRead + c.mimicPurifyTelegraph, 3);
            const float run = 6.5f, golemHalf = 0.65f; // giant-motor.json maxSpeed; half the golem's body
            // touching his body, the golem has to run the whole reach before the front gets there (it runs out from his fists)
            Assert.Less(c.mimicPurifyReach, (tell + c.mimicPurifyReach / c.mimicPurifySpeed) * run, "from his feet the golem runs out of it in the tell");
            Assert.Greater(golemHalf, 0f);
            Assert.Less(c.mimicPurifyHeight, 2.3f, "or jumps it");
            var b = Phase3(c, Used(HeroAbility.Purify)); b.Forced = ShadowAttack.Mimic;
            float? at = null, bodyX = null; b.MimicPurified += x => { at = x; bodyX = b.X; };
            RunUntil(b, ShadowState.MimicExposed, 20f);
            Assert.IsNotNull(at);
            Assert.AreEqual(bodyX.Value, at.Value, 1e-3f, "from his own fists");
        }
    }
}
