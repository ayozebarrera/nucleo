using System.IO;
using Nucleo.Movement;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>La Sombra's key-posed animation (roadmap 0ai, Resources/sombra-anim.json): the data resolves, every clip
    /// the boss plays exists, clips sample their keys, and the death never relies on a scale.</summary>
    public sealed class ShadowAnimTests
    {
        static ShadowAnim Shipped() => new(
            GolemAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/sombra-anim.json"))),
            GolemAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/golem-anim.json"))));

        [Test]
        public void ShippedData_IsValid()
        {
            var e = Shipped().Validate();
            Assert.That(e, Is.Empty, string.Join("\n", e));
        }

        [TestCase("sIntro")] [TestCase("sShift")] [TestCase("sPunchTell")] [TestCase("sPunchHit")] [TestCase("sPunchRecover")]
        [TestCase("sStompTell")] [TestCase("sStompAir")] [TestCase("sStompRecover")] [TestCase("sChargeTell")] [TestCase("sChargeSkid")]
        [TestCase("sChargeCrash")] [TestCase("sThrowTell")] [TestCase("sThrowRecover")] [TestCase("sLavaTell")] [TestCase("sLavaBack")]
        [TestCase("sFloorTell")] [TestCase("sFloorBack")] [TestCase("sStagger")] [TestCase("sDeath")]
        public void EveryClipTheBossPlays_Exists(string clip) => Assert.That(Shipped().Clip(clip), Is.Not.Null);

        [TestCase("sStalk")] [TestCase("sHunch")] [TestCase("sChargeRun")] [TestCase("sFlinch")] [TestCase("sMimicRead")] [TestCase("sCurl")]
        [TestCase("sCurlBall")] [TestCase("sStompLaunch")] [TestCase("sStompDrop")] [TestCase("sStompImpact")] [TestCase("sSprawl")]
        [TestCase("sThrowRelease")] [TestCase("sSlamRaise")] [TestCase("sSlamHit")]
        public void EveryPoseTheBossAdds_Exists(string pose) => Assert.That(Shipped().HasPose(pose), Is.True);

        [Test]
        public void Play_AtAKey_GivesThatKeysPose()
        {
            var a = Shipped();
            var p = StoneGiant.GiantPose.Idle;
            a.Play(ref p, "sPunchTell", 0.78f); // the cocked key
            var q = StoneGiant.GiantPose.Idle;
            a.Add(ref q, "sPunchCock");
            Assert.That(p.lean, Is.EqualTo(q.lean).Within(1e-3f));
            Assert.That(p.frontHand.x, Is.EqualTo(q.frontHand.x).Within(1e-3f));
        }

        [Test]
        public void PunchTell_PullsTheFistBack_BeforeTheHitThrowsItForward()
        {
            var a = Shipped();
            var cocked = StoneGiant.GiantPose.Idle; a.Play(ref cocked, "sPunchTell", 1f);
            var hit = StoneGiant.GiantPose.Idle; a.Play(ref hit, "sPunchHit", 1f);
            Assert.That(cocked.frontHand.x, Is.LessThan(StoneGiant.IdleFrontHand.x), "anticipation: the fist goes back");
            Assert.That(hit.frontHand.x, Is.GreaterThan(StoneGiant.IdleFrontHand.x + 1f), "action: the fist goes far forward");
        }

        [Test]
        public void Death_EndsStandingTall_ArmsUp()
        {
            var a = Shipped();
            var p = StoneGiant.GiantPose.Idle; a.Play(ref p, "sDeath", 0.7f);
            Assert.That(p.frontHand.y, Is.GreaterThan(1f), "the last roar: arms up");
            Assert.That(p.crouch, Is.GreaterThanOrEqualTo(0f), "full height, never sinking");
        }

        [Test]
        public void Pulse_RisesAndFalls()
        {
            Assert.That(ShadowAnim.Pulse(-0.1f, 0.05f, 0.3f), Is.EqualTo(0f));
            Assert.That(ShadowAnim.Pulse(0.05f, 0.05f, 0.3f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(ShadowAnim.Pulse(0.3f, 0.05f, 0.3f), Is.EqualTo(0f));
        }
    }
}
