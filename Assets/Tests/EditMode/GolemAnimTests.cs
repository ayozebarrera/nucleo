using System.Collections.Generic;
using System.IO;
using Nucleo.Movement;
using Nucleo.VisualTest;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The playable golem's animation layer (batch 1, production/qa/evidence/golem-anim/plan.md): the data, the pose
    /// math (blending, clips, breath), the feet (cadence from speed, planted feet that never slide, reachable plants),
    /// no scale on any pose and a rest pose that keeps the approved silhouette. The look itself is checked on videos.
    /// </summary>
    public sealed class GolemAnimTests
    {
        // The golem's model is 2.7 units tall and stands 2.4 m (ZoneGame.GiantHeight): metres per model unit.
        const float Scale = 2.4f / 2.7f, Dt = 1f / 60f, MaxSpeed = 6.5f;

        static GolemAnimConfig Load() =>
            GolemAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/golem-anim.json")));

        readonly List<GameObject> made = new();

        [TearDown] public void Clean() { foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); }

        StoneGiant BuildGiant()
        {
            var obj = new TextAsset(File.ReadAllText(Path.Combine(Application.dataPath, "Art/Models/Golem/Golem.obj.txt")));
            var mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
            var go = new GameObject("TestGiant");
            made.Add(go);
            var g = go.AddComponent<StoneGiant>();
            g.Build(obj, mat, mat, mat);
            return g;
        }

        static GolemAnimInput Ground(float vx, int facing = 1) => new()
        {
            dt = Dt, vx = vx, maxSpeed = MaxSpeed, jumpSpeed = 10f, scale = Scale, facing = facing, grounded = true, free = true,
            heavyLookSpeed = 12f, crouchTime = 0.05f, releaseTime = 0.07f,
        };

        [Test] public void Data_IsValid()
        {
            var c = Load();
            Assert.That(c.Validate(), Is.Empty);
            Assert.That(c.idle.fidgets.Length, Is.GreaterThanOrEqualTo(4), "enough fidgets that the idle never repeats visibly");
        }

        [Test] public void Ease_HitsItsEnds()
        {
            foreach (var k in new[] { "linear", "in", "out", "inOut", "back" })
            {
                Assert.That(Ease.Apply(k, 0f), Is.EqualTo(0f).Within(1e-5f), k);
                Assert.That(Ease.Apply(k, 1f), Is.EqualTo(1f).Within(1e-5f), k);
            }
            Assert.That(Ease.Apply("back", 0.8f), Is.GreaterThan(1f), "back overshoots before it settles");
        }

        [Test] public void PoseLerp_BlendsEveryField()
        {
            var a = StoneGiant.GiantPose.Idle;
            var b = new StoneGiant.GiantPose { lean = 10f, crouch = -0.4f, hipX = 0.2f, twist = 8f, headPitch = 12f, headYaw = -6f,
                nearFoot = new Vector2(0.4f, 0.2f), farFoot = new Vector2(-0.2f, 0.1f), nearToe = 20f, farToe = -10f,
                frontShoulder = new Vector2(0f, 0.1f), backShoulder = new Vector2(0.1f, 0f), frontHand = Vector2.one, backHand = Vector2.one };
            var m = StoneGiant.GiantPose.Lerp(a, b, 0.5f);
            Assert.That(m.lean, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(m.crouch, Is.EqualTo(-0.2f).Within(1e-5f));
            Assert.That(m.hipX, Is.EqualTo(0.1f).Within(1e-5f));
            Assert.That(m.twist, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(m.headPitch, Is.EqualTo(6f).Within(1e-5f));
            Assert.That(m.nearFoot.x, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(m.farToe, Is.EqualTo(-5f).Within(1e-5f));
            Assert.That(m.backShoulder.x, Is.EqualTo(0.05f).Within(1e-5f));
            var end = StoneGiant.GiantPose.Lerp(a, b, 1f);
            Assert.That(end.headYaw, Is.EqualTo(-6f).Within(1e-5f));
        }

        [Test] public void Clips_StartAndEndAtRest_AndHitTheirKeys()
        {
            var c = Load();
            var anim = new GolemAnimator(c);
            var into = new PoseData();
            foreach (var clip in c.clips)
            {
                anim.Sample(clip, 0f, into);
                Assert.That(Mathf.Abs(into.lean) + into.frontHand.magnitude + Mathf.Abs(into.headYaw), Is.LessThan(1e-4f), clip.name + " starts at rest");
                anim.Sample(clip, clip.Length, into);
                Assert.That(Mathf.Abs(into.lean) + into.frontHand.magnitude + Mathf.Abs(into.headYaw), Is.LessThan(1e-4f), clip.name + " ends at rest");
                var key = clip.keys[1];
                anim.Sample(clip, key.t, into);
                var want = c.Pose(key.pose);
                Assert.That((into.frontHand - want.frontHand).magnitude + Mathf.Abs(into.headYaw - want.headYaw) + Mathf.Abs(into.lean - want.lean),
                    Is.LessThan(1e-4f), clip.name + " reaches its key");
            }
        }

        [Test] public void Breath_InIsQuickerThanOut_AndStaysInRange()
        {
            float prev = GolemAnimator.BreathCurve(0f, 0.4f);
            Assert.That(prev, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(GolemAnimator.BreathCurve(0.4f, 0.4f), Is.EqualTo(1f).Within(1e-5f), "full at the end of the breath in");
            for (float t = 0.01f; t < 1f; t += 0.01f)
            {
                float b = GolemAnimator.BreathCurve(t, 0.4f);
                Assert.That(b, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(b - prev), Is.LessThan(0.1f), "continuous");
                prev = b;
            }
        }

        [Test] public void Cadence_FollowsGroundSpeed()
        {
            var t = Load().loco;
            foreach (float mps in new[] { 1.5f, 3f, 5f, MaxSpeed })
            {
                var f = new FootPlanner();
                float v = mps / Scale;
                int plants = 0; float time = 0f;
                for (int n = 0; n < 60 * 4; n++)
                {
                    f.Step(Dt, v, t);
                    if (n > 60) { time += Dt; if ((f.TouchedDown & 1) != 0) plants++; if ((f.TouchedDown & 2) != 0) plants++; }
                }
                float cycles = v * f.Duty / (2f * f.Stride);
                Assert.That(plants / time, Is.EqualTo(2f * cycles).Within(0.15f * 2f * cycles + 0.3f), $"steps per second at {mps} m/s");
            }
        }

        [Test] public void PlantedFeet_DoNotSlide()
        {
            // A run-up from rest to full speed, a cruise, a stop and a turn back: while a foot stays planted its world x
            // must not move (the body passes over it).
            var t = Load().loco;
            var f = new FootPlanner();
            float root = 0f, worst = 0f;
            var planted = new bool[2]; var at = new float[2];
            float[] speeds = new float[60 * 5];
            for (int n = 0; n < speeds.Length; n++)
            {
                float time = n * Dt;
                speeds[n] = time < 0.3f ? 0f : time < 0.45f ? MaxSpeed * (time - 0.3f) / 0.15f : time < 2.5f ? MaxSpeed : time < 2.6f ? MaxSpeed * (2.6f - time) / 0.1f : time < 3.5f ? 0f : 2f;
            }
            foreach (float mps in speeds)
            {
                float v = mps / Scale;
                root += v * Dt;
                f.Step(Dt, v, t);
                for (int i = 0; i < 2; i++)
                {
                    float world = root + f.feet[i].x;
                    if (f.feet[i].planted && planted[i] && (f.TouchedDown & (1 << i)) == 0) worst = Mathf.Max(worst, Mathf.Abs(world - at[i]));
                    planted[i] = f.feet[i].planted; at[i] = world;
                }
            }
            Assert.That(worst * Scale, Is.LessThan(1e-4f), "a planted foot slid (m)");
        }

        [Test] public void Mirror_KeepsThePlantedFeetInTheWorld()
        {
            var f = new FootPlanner();
            f.Land(0.3f, -0.4f);
            float w0 = f.feet[0].x, w1 = f.feet[1].x; // facing +1: world = root + x
            f.Mirror();                                // facing -1: world = root - x
            Assert.That(-f.feet[0].x, Is.EqualTo(w0).Within(1e-6f));
            Assert.That(-f.feet[1].x, Is.EqualTo(w1).Within(1e-6f));
        }

        [Test] public void StandingStill_FeetSettleBackToRest()
        {
            var t = Load().loco;
            var f = new FootPlanner();
            for (int n = 0; n < 90; n++) f.Step(Dt, MaxSpeed / Scale, t);
            for (int n = 0; n < 120; n++) f.Step(Dt, 0f, t);
            for (int i = 0; i < 2; i++)
            {
                Assert.That(f.feet[i].planted, Is.True);
                Assert.That(Mathf.Abs(f.feet[i].x - f.restX[i]), Is.LessThanOrEqualTo(t.settleTolerance + 1e-4f), "foot " + i);
            }
        }

        [Test] public void Run_PlantedAnklesAreReached_NoIkSlide()
        {
            // The legs must actually reach where the planter plants them, or the IK would drag the foot.
            var g = BuildGiant();
            var anim = new GolemAnimator(Load());
            anim.Reset(1);
            float worst = 0f;
            for (int n = 0; n < 60 * 3; n++)
            {
                float mps = Mathf.Min(MaxSpeed, n * Dt * 40f);
                var p = anim.Step(Ground(mps));
                g.Apply(p);
                for (int i = 0; i < 2; i++)
                {
                    if (!anim.Feet.feet[i].planted || n < 30) continue;
                    Vector2 want = (i == 0 ? StoneGiant.NearAnkleRest : StoneGiant.FarAnkleRest) + (i == 0 ? p.nearFoot : p.farFoot);
                    want.y += StoneGiant.ToeLift(i == 0 ? p.nearToe : p.farToe);
                    Vector2 got = i == 0 ? g.NearAnkleNow : g.FarAnkleNow;
                    worst = Mathf.Max(worst, (got - want).magnitude);
                }
            }
            Assert.That(worst, Is.LessThan(0.01f), "a planted ankle out of the leg's reach (model units)");
        }

        [Test] public void NoPose_ScalesTheBody()
        {
            var g = BuildGiant();
            var all = g.GetComponentsInChildren<Transform>(true);
            var before = new Dictionary<Transform, Vector3>();
            foreach (var t in all) before[t] = t.localScale;
            var poses = new List<StoneGiant.GiantPose>
            {
                StoneGiant.GiantPose.Idle,
                new() { squash = 0.3f, crouch = -0.5f, lean = -40f }, new() { squash = -0.3f, legTuck = 48f },
                new() { turn = 75f, twist = 10f, headPitch = 20f, headYaw = -25f, hipX = 0.2f },
                StoneGiant.StrikePose(1.9f, 2f),
            };
            var anim = new GolemAnimator(Load());
            for (int n = 0; n < 120; n++) poses.Add(anim.Step(Ground(n < 60 ? MaxSpeed : 0f)));
            var air = Ground(3f); air.grounded = false; air.vy = -8f;
            poses.Add(anim.Step(air));
            foreach (var p in poses)
            {
                g.Apply(p);
                foreach (var t in all) Assert.That(t.localScale, Is.EqualTo(before[t]), t.name + " scaled by a pose");
            }
        }

        [Test] public void RestPose_KeepsTheApprovedSilhouette()
        {
            // Standing, every new joint is at its rest: the legs, feet and head have no rotation, so the idle looks as
            // approved before the legs were split.
            var g = BuildGiant();
            g.Apply(StoneGiant.GiantPose.Idle);
            foreach (string n in new[] { "NearThigh", "NearShin", "NearFoot", "FarThigh", "FarShin", "FarFoot", "Head" })
            {
                var t = Find(g.transform, n);
                Assert.That(t, Is.Not.Null, n);
                Assert.That(Quaternion.Angle(t.localRotation, Quaternion.identity), Is.LessThan(0.5f), n + " rotated at rest");
            }
            Assert.That((g.NearAnkleNow - StoneGiant.NearAnkleRest).magnitude, Is.LessThan(1e-3f));
            Assert.That((g.FarAnkleNow - StoneGiant.FarAnkleRest).magnitude, Is.LessThan(1e-3f));
        }

        [Test] public void Crouch_BendsTheKnees_FeetStayOnTheGround()
        {
            var g = BuildGiant();
            var p = StoneGiant.GiantPose.Idle; p.crouch = -0.35f;
            g.Apply(p);
            Assert.That(g.NearAnkleNow.y, Is.EqualTo(StoneGiant.NearAnkleRest.y).Within(1e-3f), "the hips drop, the feet stay");
            Assert.That(Quaternion.Angle(Find(g.transform, "NearShin").localRotation, Quaternion.identity), Is.GreaterThan(10f), "the knee bends");
        }

        [Test] public void Fidgets_PlayWhenStill_AndStopAtOnceOnInput()
        {
            var anim = new GolemAnimator(Load());
            anim.Reset(1);
            bool saw = false;
            for (int n = 0; n < 60 * 14 && !saw; n++) { anim.Step(Ground(0f)); saw = anim.Fidget != null; }
            Assert.That(saw, Is.True, "a fidget within 14 s of standing still");
            for (int n = 0; n < 9; n++) anim.Step(Ground(MaxSpeed));
            Assert.That(anim.Fidget, Is.Null, "moving cancels the fidget within 0.15 s");
        }

        [Test] public void Turnaround_FlipsThePictureFast_AndAtOnceForAnAction()
        {
            var c = Load();
            var anim = new GolemAnimator(c);
            anim.Reset(1);
            anim.Step(Ground(0f, -1));
            Assert.That(anim.VisualFacing, Is.EqualTo(1), "first half of the swing keeps the old picture");
            Assert.That(anim.TurnYaw, Is.GreaterThan(0f));
            for (int n = 0; n * Dt < c.turn.outTime + Dt; n++) anim.Step(Ground(0f, -1));
            Assert.That(anim.VisualFacing, Is.EqualTo(-1), "flipped by the middle of the swing");
            for (int n = 0; n * Dt < c.turn.backTime + Dt; n++) anim.Step(Ground(0f, -1));
            Assert.That(anim.TurnYaw, Is.EqualTo(0f), "back to profile");
            var busy = Ground(0f, 1); busy.free = false;
            anim.Step(busy);
            Assert.That(anim.VisualFacing, Is.EqualTo(1), "an action turns the picture on the same frame");
        }

        [Test] public void Takeoff_CrouchesOnTheSameFrame_AndLandingBendsDeeperFromHigher()
        {
            var anim = new GolemAnimator(Load());
            anim.Reset(1);
            var rest = anim.Step(Ground(0f));
            var j = Ground(0f); j.grounded = false; j.jumped = true; j.anticipate = true; j.vy = 10f;
            var p = anim.Step(j);
            Assert.That(p.crouch, Is.LessThan(rest.crouch - 0.01f), "the crouch starts on the press frame");
            Assert.That(anim.HoldY, Is.LessThanOrEqualTo(0f));
            float Depth(float speed)
            {
                var a = new GolemAnimator(Load()); a.Reset(1);
                var air = Ground(0f); air.grounded = false; air.vy = -speed;
                for (int n = 0; n < 20; n++) a.Step(air);
                var land = Ground(0f); land.landed = true; land.landSpeed = speed;
                float deepest = 0f;
                var q = a.Step(land); deepest = Mathf.Min(deepest, q.crouch);
                for (int n = 0; n < 20; n++) { q = a.Step(Ground(0f)); deepest = Mathf.Min(deepest, q.crouch); }
                return deepest;
            }
            Assert.That(Depth(14f), Is.LessThan(Depth(5f) - 0.05f), "a high fall sinks deeper into the knees");
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
    }
}
