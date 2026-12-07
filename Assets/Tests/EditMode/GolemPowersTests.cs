using System.IO;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.VisualTest;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The golem's powers, climbing and rest (batch 3, production/qa/evidence/golem-anim/plan.md): each power is a keyed
    /// move with anticipation, impact and recovery on the motor's own event frame (no added latency), held while the
    /// motor holds; feet that hold on a vine; resting sits, curls, breathes and unfolds with the shared curl.
    /// </summary>
    public sealed class GolemPowersTests
    {
        const float Dt = 1f / 60f;

        static GolemAnimConfig Load() =>
            GolemAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/golem-anim.json")));

        static StoneGiant.GiantPose Step(MovePlayer m, float seconds)
        {
            var p = StoneGiant.GiantPose.Idle;
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) { p = StoneGiant.GiantPose.Idle; m.Step(Dt, ref p); }
            return p;
        }

        [Test] public void Config_IsValid_EveryPowerHasItsClip()
        {
            var c = Load();
            Assert.That(c.Validate(), Is.Empty);
            foreach (var n in c.powers.All()) Assert.That(c.Clip(n), Is.Not.Null, n);
        }

        [Test] public void Moves_HitTheirImpactPoseOnTheFirstFrames_NoAddedLatency()
        {
            var c = Load();
            foreach (var n in c.powers.All())
            {
                var k = c.Clip(n);
                Assert.That(k.keys.Length, Is.GreaterThanOrEqualTo(3), $"{n}: anticipation or impact, then recovery");
                Assert.That(k.keys[1].t, Is.LessThanOrEqualTo(0.1f), $"{n}: its first pose lands within 0.1 s of the event");
                Assert.That(k.Length, Is.LessThanOrEqualTo(0.65f), $"{n}: short (the project's speed rule)");
            }
        }

        [Test] public void Move_PlaysThenReturnsToRest()
        {
            var c = Load();
            var m = new MovePlayer(c);
            m.Play(c.powers.throwAhead);
            var mid = Step(m, 0.06f);
            Assert.That(mid.frontHand.y, Is.GreaterThan(StoneGiant.GiantPose.Idle.frontHand.y + 1f), "the throwing arm is up and out");
            Step(m, 1f);
            Assert.That(m.Playing, Is.Null);
            var after = StoneGiant.GiantPose.Idle; m.Step(Dt, ref after);
            Assert.That(after.lean, Is.EqualTo(StoneGiant.GiantPose.Idle.lean).Within(1e-4f));
        }

        // Roadmap 0g: the stone leaves the fist at lanzar.json "release"; the throw clips must reach their release pose
        // then, after a wind-up (the hand back at the chest first), and the release stays tiny (the speed rule).
        [Test] public void ThrowClips_ReleaseOnTheLanzarReleaseTime_AfterAWindUp()
        {
            var c = Load();
            var lz = Nucleo.Gameplay.LanzarConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/lanzar.json")));
            Assert.That(lz.release, Is.InRange(0.02f, 0.1f));
            foreach (var (clip, release) in new[] { (c.powers.throwAhead, "throwRelease"), (c.powers.throwUp, "throwUpRelease") })
            {
                var k = c.Clip(clip);
                Assert.That(k, Is.Not.Null, clip);
                int i = System.Array.FindIndex(k.keys, x => x.pose == release);
                Assert.That(i, Is.GreaterThan(1), $"{clip}: a wind-up key before the release");
                Assert.That(k.keys[i].t, Is.EqualTo(lz.release).Within(1e-4f), $"{clip}: the release key matches lanzar.json");
                Assert.That(c.Pose(k.keys[i - 1].pose).frontHand.x, Is.LessThan(0f), $"{clip}: the wind-up draws the fist back");
            }
        }

        [Test] public void HeldMove_WaitsAtItsHoldWhileTheMotorHolds()
        {
            var c = Load();
            var m = new MovePlayer(c);
            m.Play(c.powers.charge, c.powers.chargeHold); m.Hold = true;
            Step(m, 2f);
            Assert.That(m.Playing, Is.EqualTo(c.powers.charge));
            Assert.That(m.Time, Is.EqualTo(c.powers.chargeHold).Within(1e-4f));
            m.Hold = false; Step(m, 1f);
            Assert.That(m.Playing, Is.Null);
        }

        [Test] public void Moves_StartFromThePoseShowing_NoSnap()
        {
            var c = Load();
            var m = new MovePlayer(c);
            m.Play(c.powers.charge, c.powers.chargeHold); m.Hold = true;
            var held = Step(m, 0.5f);
            m.Hold = false; m.Play(c.powers.slam);
            var first = StoneGiant.GiantPose.Idle; m.Step(Dt, ref first);
            Assert.That(Vector2.Distance(first.frontHand, held.frontHand), Is.LessThan(0.6f), "the slam starts where the raised arms are");
        }

        [Test] public void Stomp_NoLongerStretchesTheBody()
        {
            var c = Load();
            var m = new MovePlayer(c);
            m.Play(c.powers.stomp, c.powers.stompHold); m.Hold = true;
            for (int i = 0; i < 30; i++)
            {
                var p = StoneGiant.GiantPose.Idle; m.Step(Dt, ref p);
                Assert.That(p.squash, Is.EqualTo(0f), "a pose, never a stretch");
            }
        }

        [Test] public void NoPowerPose_ScalesOrSpins()
        {
            var c = Load();
            foreach (var n in c.powers.All())
                foreach (var key in c.Clip(n).keys)
                {
                    if (key.pose == "@" || string.IsNullOrEmpty(key.pose)) continue;
                    var p = c.Pose(key.pose);
                    Assert.That(Mathf.Abs(p.lean), Is.LessThanOrEqualTo(40f), $"{key.pose}: a lean, not a spin");
                    Assert.That(Mathf.Abs(p.twist), Is.LessThanOrEqualTo(30f), $"{key.pose}: a twist, not a spin");
                }
        }

        [Test] public void ClimbFeet_HoldStillWhileTheBodyRises_ThenStepUpOneAtATime()
        {
            var t = Load().climb;
            var f = new ClimbFeet(t);
            float h0 = f.Height[0];
            f.Step(Dt, 0.02f);
            Assert.That(f.Height[0], Is.EqualTo(h0 - 0.02f).Within(1e-4f), "a holding foot stays on its spot on the vine");
            bool both = false, stepped = false;
            for (int i = 0; i < 300; i++)
            {
                f.Step(Dt, 0.03f);
                both |= f.Stepping[0] && f.Stepping[1];
                stepped |= f.Stepping[0] || f.Stepping[1];
                for (int k = 0; k < 2; k++) Assert.That(f.Height[k], Is.InRange(t.footLow - 0.06f, t.footHigh + 0.15f));
            }
            Assert.That(stepped, "the feet climb");
            Assert.That(both, Is.False, "one foot at a time: he always stands on the other");
        }

        [Test] public void ClimbFeet_HangingStill_OneFootDangles()
        {
            var t = Load().climb;
            var f = new ClimbFeet(t);
            for (int i = 0; i < Mathf.CeilToInt((t.dangleAfter + 1f) / Dt); i++) f.Step(Dt, 0f);
            Assert.That(f.Hold[0], Is.EqualTo(1f));
            Assert.That(f.Hold[1], Is.EqualTo(0f));
        }

        [Test] public void Rest_SitsCurlsBreathes_AndUnfoldsWithTheSharedCurl()
        {
            var c = Load();
            var r = new RestLayer(c);
            r.Begin(0.6f);
            Assert.That(r.SlideOffset, Is.EqualTo(0.6f).Within(1e-4f), "the picture starts where he was");
            var p = StoneGiant.GiantPose.Idle;
            r.Step(c.rest.curlFrom * 0.8f, false, ref p);
            Assert.That(r.Curl, Is.EqualTo(0f), "he sits down before he curls");
            Assert.That(p.crouch, Is.LessThan(StoneGiant.GiantPose.Idle.crouch - 0.1f), "sitting");
            float lo = 9f, hi = -9f;
            for (int i = 0; i < Mathf.RoundToInt(10f / Dt); i++)
            {
                p = StoneGiant.GiantPose.Idle; r.Step(Dt, false, ref p);
                if (i * Dt > 2f) { lo = Mathf.Min(lo, r.Breath); hi = Mathf.Max(hi, r.Breath); }
            }
            Assert.That(r.SlideOffset, Is.EqualTo(0f).Within(1e-4f), "on the seat");
            Assert.That(r.Curl, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(hi - lo, Is.GreaterThan(0.5f), "the stone breathes");
            r.End();
            Assert.That(r.Waking);
            for (int i = 0; i < 120; i++) { p = StoneGiant.GiantPose.Idle; r.Step(Dt, false, ref p); }
            Assert.That(r.Curl, Is.EqualTo(0f), "the shared unfolding opens him");
        }

        [Test] public void MotorStompConfig_HasNoStretch()
        {
            Assert.That(typeof(GiantAnimConfig).GetField("stompStretch"), Is.Null);
        }
    }
}
