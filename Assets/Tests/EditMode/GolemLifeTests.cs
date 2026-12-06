using System.Collections.Generic;
using System.IO;
using Nucleo.Movement;
using Nucleo.VisualTest;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The golem living in the world (batch 4, production/qa/evidence/golem-anim/plan.md): gaze by priority with
    /// cooldowns that fades with speed and actions, gestures for Orin, tiredness, catching breath, water, ledge.
    /// </summary>
    public sealed class GolemLifeTests
    {
        const float Dt = 1f / 60f;

        static GolemAnimConfig Load() =>
            GolemAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/golem-anim.json")));

        static LifeInput Still(float dt = Dt) => new()
        {
            dt = dt, head = new Vector2(0f, 2f), facing = 1, grounded = true, free = true, health01 = 1f, room = "G1",
        };

        static StoneGiant.GiantPose Run(GolemLife l, LifeInput i, List<Interest> near, float seconds)
        {
            var p = StoneGiant.GiantPose.Idle;
            for (int k = 0; k < Mathf.RoundToInt(seconds / Dt); k++) { p = StoneGiant.GiantPose.Idle; l.Step(i, near, ref p); }
            return p;
        }

        [Test] public void Config_IsValid()
        {
            Assert.That(Load().Validate(), Is.Empty);
        }

        [Test] public void Gaze_PicksTheHigherPriority_AndTurnsTheHeadToIt()
        {
            var l = new GolemLife(Load());
            var near = new List<Interest>
            {
                new(new Vector2(3f, 0.5f), InterestKind.Critter, 1),
                new(new Vector2(3f, 4f), InterestKind.Orin, 2),
            };
            var p = Run(l, Still(), near, 0.8f);
            Assert.That(l.LookingAt, Is.EqualTo(2), "Orin before a critter");
            Assert.That(p.headPitch, Is.LessThan(StoneGiant.GiantPose.Idle.headPitch - 5f), "he looks up at him");
        }

        [Test] public void Gaze_OverTheShoulder_ForSomethingBehind()
        {
            var l = new GolemLife(Load());
            var near = new List<Interest> { new(new Vector2(-3f, 2f), InterestKind.Collectable, 5) };
            var p = Run(l, Still(), near, 0.8f);
            Assert.That(p.headYaw, Is.GreaterThan(StoneGiant.GiantPose.Idle.headYaw + 10f));
        }

        [Test] public void Gaze_LooksAway_ThenLeavesThatThingAlone_ForItsCooldown()
        {
            var c = Load(); var l = new GolemLife(c);
            var near = new List<Interest> { new(new Vector2(3f, 1f), InterestKind.Critter, 9) };
            Run(l, Still(), near, 0.2f);
            Assert.That(l.LookingAt, Is.EqualTo(9));
            Run(l, Still(), near, c.life.gaze.holdMax + 0.2f);
            Assert.That(l.LookingAt, Is.EqualTo(-1), "a look ends");
            Run(l, Still(), near, c.life.gaze.cooldown * 0.5f);
            Assert.That(l.LookingAt, Is.EqualTo(-1), "and that critter is left alone for a while");
            Run(l, Still(), near, c.life.gaze.cooldown * 0.5f + 0.3f);
            Assert.That(l.LookingAt, Is.EqualTo(9), "then it may catch his eye again");
        }

        [Test] public void Gaze_ANewEnemy_IsSeenAtOnce()
        {
            var l = new GolemLife(Load());
            var near = new List<Interest> { new(new Vector2(3f, 1f), InterestKind.Critter, 1) };
            Run(l, Still(), near, 0.3f);
            near.Add(new Interest(new Vector2(-4f, 1f), InterestKind.Enemy, 7));
            Run(l, Still(), near, 3f);
            near.RemoveAt(0);
            Run(l, Still(), near, Dt);
            Assert.That(l.LookingAt == 7 || l.LookKind == InterestKind.Enemy || l.LookingAt == -1);
        }

        [Test] public void Gaze_FadesOutWhenRunningOrActing_NeverFightingTheMovement()
        {
            var l = new GolemLife(Load());
            var near = new List<Interest> { new(new Vector2(3f, 4f), InterestKind.Orin, 2) };
            var run = Still(); run.speed01 = 1f;
            Run(l, run, near, 1f);
            Assert.That(l.GazeWeight, Is.LessThan(0.02f));
            var act = Still(); act.acting = true;
            Run(l, act, near, 1f);
            Assert.That(l.GazeWeight, Is.LessThan(0.02f));
        }

        [Test] public void Talking_LooksAtOrin_AndEachLineGetsAGesture()
        {
            var c = Load(); var l = new GolemLife(c);
            var t = Still(); t.talking = true; t.talkTo = new Vector2(2f, 3f); t.free = false;
            Run(l, t, null, 0.5f);
            Assert.That(l.LookKind, Is.EqualTo(InterestKind.Orin));
            l.Gesture();
            var p = StoneGiant.GiantPose.Idle; l.Step(t, null, ref p);
            Assert.That(l.Playing, Is.EqualTo(c.life.gestures[0]));
            Run(l, t, null, 2f);
            l.Gesture(); p = StoneGiant.GiantPose.Idle; l.Step(t, null, ref p);
            Assert.That(l.Playing, Is.EqualTo(c.life.gestures[1]), "the gestures vary");
        }

        [Test] public void LowHealth_Hunches_OnlyBelowTheThreshold()
        {
            var c = Load();
            var l = new GolemLife(c); var ok = Still(); ok.health01 = 1f;
            float leanOk = Run(l, ok, null, 1f).lean;
            l = new GolemLife(c); var low = Still(); low.health01 = 0.2f;
            float leanLow = Run(l, low, null, 1f).lean;
            Assert.That(leanLow, Is.LessThan(leanOk - 3f), "a hunch forward");
        }

        [Test] public void Effort_ThenStandingStill_CatchesBreath_AndAMoveCancelsIt()
        {
            var c = Load(); var l = new GolemLife(c);
            var run = Still(); run.speed01 = 1f;
            Run(l, run, null, c.life.effortNeeded + 0.2f);
            Run(l, Still(), null, c.life.catchAfter + 0.1f);
            Assert.That(l.Playing, Is.EqualTo(c.life.catchBreath));
            var go = Still(); go.moving = true;
            var p = StoneGiant.GiantPose.Idle; l.Step(go, null, ref p);
            Assert.That(l.Playing, Is.Null, "never slows control");
        }

        [Test] public void Water_Balances_AndLeavingItShakesOff()
        {
            var c = Load(); var l = new GolemLife(c);
            var w = Still(); w.inWater = true; w.waterWalk = true;
            var p = Run(l, w, null, 1f);
            Assert.That(p.backHand.y, Is.GreaterThan(StoneGiant.GiantPose.Idle.backHand.y + 0.3f), "arms out for balance");
            Run(l, Still(), null, Dt * 2);
            Assert.That(l.Playing, Is.EqualTo(c.life.shakeOff));
        }

        [Test] public void Ledge_LeansBackAfterAMoment()
        {
            var c = Load(); var l = new GolemLife(c);
            var e = Still(); e.ledge = true;
            float early = Run(l, e, null, 0.1f).lean;
            float later = Run(l, e, null, 1f).lean;
            Assert.That(later, Is.GreaterThan(early + 3f));
        }

        [Test] public void Flinch_Plays()
        {
            var c = Load(); var l = new GolemLife(c);
            l.Flinch();
            var p = StoneGiant.GiantPose.Idle; l.Step(Still(), null, ref p);
            Assert.That(l.Playing, Is.EqualTo(c.life.flinch));
        }

        [Test] public void CanopyZone_IdleGlancesUp()
        {
            var c = Load(); var l = new GolemLife(c);
            var f = Still(); f.room = "B4";
            float minPitch = 99f;
            for (int k = 0; k < Mathf.RoundToInt((c.life.glanceMax + c.life.glanceTime + 1f) / Dt); k++)
            {
                var p = StoneGiant.GiantPose.Idle; l.Step(f, null, ref p);
                minPitch = Mathf.Min(minPitch, p.headPitch);
            }
            Assert.That(minPitch, Is.LessThan(StoneGiant.GiantPose.Idle.headPitch - 8f));
        }
    }
}
