using System.IO;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>La Guardiana's key-posed animation (roadmap 0ad, Resources/guardiana-anim.json): the data resolves, every
    /// clip and layer the boss uses exists, the leg IK reaches its targets, hooves stay planted in the gait, the death
    /// never shrinks her, and the faster pace keeps readable tells.</summary>
    public sealed class DoeAnimTests
    {
        static DoeAnim Shipped() => new(DoeAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/guardiana-anim.json"))));
        static ForestGuardianConfig Pace() => ForestGuardianConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/guardian-bosque.json")));

        [Test]
        public void ShippedData_IsValid()
        {
            var e = Shipped().Validate();
            Assert.That(e, Is.Empty, string.Join("\n", e));
        }

        [TestCase("dIntro")] [TestCase("dChargeTell")] [TestCase("dChargeSkid")] [TestCase("dRootTell")] [TestCase("dRootSlam")]
        [TestCase("dSporeTell")] [TestCase("dSporeBack")] [TestCase("dLeapTell")] [TestCase("dLeap")] [TestCase("dStagger")] [TestCase("dDeath")]
        public void EveryClipTheBossPlays_Exists(string clip) => Assert.That(Shipped().Clip(clip), Is.Not.Null);

        [TestCase("dStand")] [TestCase("dGraze")] [TestCase("dTrot")] [TestCase("dGallop")] [TestCase("dBreath")] [TestCase("dFlinch")] [TestCase("dLandImpact")]
        public void EveryPoseTheBossAdds_Exists(string pose) => Assert.That(Shipped().HasPose(pose), Is.True);

        [Test]
        public void Sample_AtAKey_GivesThatKeysPose()
        {
            var a = Shipped();
            var p = a.Sample("dRootTell", 0.85f);
            Assert.That(p.pitch, Is.EqualTo(a.Pose("dRootRear").pitch).Within(1e-3f));
            Assert.That(p.f0y, Is.EqualTo(a.Pose("dRootRear").f0y).Within(1e-3f));
        }

        [Test]
        public void RootTell_GathersBeforeRearing_AndEndsWithTheHoovesDown()
        {
            var a = Shipped();
            Assert.That(a.Sample("dRootTell", 0.2f).rise, Is.LessThan(0f), "anticipation: she sinks first");
            Assert.That(a.Sample("dRootTell", 0.62f).f0y, Is.GreaterThan(0.8f), "action: the front hooves go up");
            Assert.That(a.Sample("dRootTell", 1f).f0y, Is.EqualTo(0f).Within(1e-4f), "the stamp lands as the wave leaves");
        }

        [Test]
        public void Death_LiesDown_NeverScaled()
        {
            var p = Shipped().Sample("dDeath", 5f);
            Assert.That(p.rise, Is.InRange(-1.3f, -1f), "lies on the ground, full size");
            Assert.That(p.f0y + p.f1y + p.f2y + p.f3y, Is.EqualTo(0f).Within(1e-4f), "legs folded on the ground, not floating");
        }

        [TestCase(0f, -1.7f, true)] [TestCase(0.4f, -1.2f, true)] [TestCase(-0.5f, -1.0f, false)] [TestCase(0.6f, -0.6f, false)]
        public void LegIK_ReachesTheTarget(float x, float y, bool front)
        {
            var hip = new Vector2(1f, 2f);
            var foot = hip + new Vector2(x, y);
            DoeAnim.LegIK(hip, foot, front, out float t, out float k);
            Assert.That(Vector2.Distance(DoeAnim.LegFK(hip, t, k), foot), Is.LessThan(1e-3f));
            Assert.That(front ? k : -k, Is.LessThanOrEqualTo(1e-3f), "front knees point forward, hind hocks back");
        }

        [Test]
        public void Gait_HoofOnTheGround_StaysPlanted()
        {
            // in stance the hoof slides back under the body by exactly the distance the body covers
            const float stride = 2.6f, duty = 0.55f, step = 0.01f;
            for (float ph = 0f; ph + step < duty; ph += step)
            {
                var a = DoeAnim.GaitFoot(ph, duty, stride, 0.4f);
                var b = DoeAnim.GaitFoot(ph + step, duty, stride, 0.4f);
                Assert.That(a.y, Is.EqualTo(0f));
                Assert.That(b.x - a.x, Is.EqualTo(-step * stride).Within(1e-4f));
            }
            Assert.That(DoeAnim.GaitFoot(duty + (1f - duty) * 0.5f, duty, stride, 0.4f).y, Is.EqualTo(0.4f).Within(1e-4f), "lifts in swing");
        }

        [Test]
        public void Spring_Settles()
        {
            var s = new Spring1();
            for (int i = 0; i < 60; i++) s.Step(1f, 6f, 0.6f, 1f / 60f);
            Assert.That(s.x, Is.EqualTo(1f).Within(0.02f));
        }

        [Test]
        public void Pace_IsFast_TellsStayReadable()
        {
            var c = Pace();
            Assert.That(c.trotSpeed, Is.InRange(4.5f, 6.4f), "faster than before (3.2), still slower than the hero (6.5)");
            Assert.That(c.attackGap + c.attackGapJitter, Is.LessThan(1.2f), "short gaps between attacks");
            foreach (float t in new[] { c.chargeWindup, c.rootWindup, c.sporeWindup, c.leapWindup, c.fanWindup })
                Assert.That(t, Is.InRange(0.6f, 0.9f));
            Assert.That(c.chargeRecover, Is.GreaterThanOrEqualTo(0.8f), "a generous punish window after the charge");
        }
    }
}
