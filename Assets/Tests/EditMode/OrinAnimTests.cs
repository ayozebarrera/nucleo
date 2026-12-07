using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>Orin's key-posed clips for the ending's vignettes (Resources/orin-anim.json, OrinAnim).</summary>
    public sealed class OrinAnimTests
    {
        const string AnimPath = "Assets/Nucleo/Data/Resources/orin-anim.json";
        static OrinAnimConfig Cfg() => OrinAnimConfig.FromJson(File.ReadAllText(AnimPath));

        [Test]
        public void TheFile_IsValid_AndHasEveryClipTheEndingsPlay()
        {
            var c = Cfg();
            CollectionAssert.IsEmpty(c.Validate());
            foreach (var path in new[] { "Assets/Nucleo/Data/final-escena.json", "Assets/Nucleo/Data/final-b-escena.json" })
                foreach (var cue in StoryScript.FromJson(File.ReadAllText(path)).shots.SelectMany(s => s.cues).Where(q => q.who == "friend" && q.what == "play"))
                    Assert.IsNotNull(c.Clip(cue.text), $"{path}: no clip {cue.text}");
        }

        [Test]
        public void AHeldClip_StaysOnItsLastKey_AndTheNextStartsFromThePoseShowing()
        {
            var c = Cfg();
            var a = new OrinAnim(c);
            Assert.IsTrue(a.Play("backTurned", true));
            a.Step(5f);
            Assert.AreEqual(c.Pose("backTurned").yaw, a.Current.yaw, 1e-3f, "held: his back stays to us");
            Assert.AreEqual("backTurned", a.Playing);
            a.Play("turnLookDown", true);
            Assert.AreEqual(c.Pose("backTurned").yaw, a.Current.yaw, 1e-3f, "no snap: it starts where he was");
            a.Step(1f);
            Assert.Greater(a.Current.yaw, c.Pose("backTurned").yaw, "turning round");
            a.Step(10f);
            Assert.AreEqual(c.Pose("lookDown").headPitch, a.Current.headPitch, 1e-3f, "ends looking down");
        }

        [Test]
        public void AClipNotHeld_LetsGoAtItsEnd()
        {
            var a = new OrinAnim(Cfg());
            a.Play("startle", false);
            a.Step(0.18f);
            Assert.Greater(a.Current.lean, 0f, "startled back");
            a.Step(1f);
            Assert.IsNull(a.Playing);
            Assert.AreEqual(0f, a.Current.lean, 1e-4f);
            Assert.IsFalse(a.Play("noSuchClip", true));
        }

        [Test]
        public void ThePoseIsTheSame_WhateverTheFrameRate()
        {
            var slow = new OrinAnim(Cfg()); var fast = new OrinAnim(Cfg());
            slow.Play("wipeFace", true); fast.Play("wipeFace", true);
            for (int i = 0; i < 10; i++) slow.Step(0.1f);
            for (int i = 0; i < 120; i++) fast.Step(1f / 120f);
            Assert.AreEqual(slow.Current.nearUp, fast.Current.nearUp, 0.5f);
            Assert.AreEqual(slow.Current.nearElbow, fast.Current.nearElbow, 0.5f);
        }
    }
}
