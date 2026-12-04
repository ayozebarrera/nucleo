using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The Options screen's settings (GameSettings): save / load with defaults, slider limits, the gains the
    /// mixer applies and the -nucleoMute flag winning over them, and the window size.</summary>
    public sealed class GameSettingsTests
    {
        [Test]
        public void Defaults_FullVolume_ShakeOn_NoDisplayChoice()
        {
            var s = new GameSettings();
            Assert.That(s.music, Is.EqualTo(GameSettings.Steps));
            Assert.That(s.sfx, Is.EqualTo(GameSettings.Steps));
            Assert.That(s.cameraShake, Is.True);
            Assert.That(s.display, Is.Empty);
            Assert.That(s.language, Is.Empty);
        }

        [Test]
        public void RoundTrip_KeepsEveryField()
        {
            var s = new GameSettings { language = "en", music = 3, sfx = 7, display = GameSettings.Windowed, cameraShake = false };
            var r = GameSettings.FromJson(s.ToJson());
            Assert.That(r.language, Is.EqualTo("en"));
            Assert.That(r.music, Is.EqualTo(3));
            Assert.That(r.sfx, Is.EqualTo(7));
            Assert.That(r.display, Is.EqualTo(GameSettings.Windowed));
            Assert.That(r.cameraShake, Is.False);
        }

        [Test]
        public void FromJson_OldFileWithOnlyLanguage_KeepsDefaults()
        {
            var r = GameSettings.FromJson("{\"language\":\"es\"}");
            Assert.That(r.language, Is.EqualTo("es"));
            Assert.That(r.music, Is.EqualTo(GameSettings.Steps));
            Assert.That(r.cameraShake, Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json {")]
        public void FromJson_MissingOrBroken_GivesDefaults(string json)
        {
            var r = GameSettings.FromJson(json);
            Assert.That(r.music, Is.EqualTo(GameSettings.Steps));
            Assert.That(r.sfx, Is.EqualTo(GameSettings.Steps));
        }

        [Test]
        public void FromJson_OutOfRange_IsClamped()
        {
            var r = GameSettings.FromJson("{\"music\":42,\"sfx\":-3,\"display\":\"sideways\"}");
            Assert.That(r.music, Is.EqualTo(GameSettings.Steps));
            Assert.That(r.sfx, Is.EqualTo(0));
            Assert.That(r.display, Is.Empty);
        }

        [Test]
        public void Step_StopsAtTheLimits_AndReportsChange()
        {
            var s = new GameSettings { music = 1, sfx = GameSettings.Steps - 1 };
            Assert.That(s.StepMusic(-1), Is.True);
            Assert.That(s.music, Is.EqualTo(0));
            Assert.That(s.StepMusic(-1), Is.False);
            Assert.That(s.music, Is.EqualTo(0));
            Assert.That(s.StepSfx(1), Is.True);
            Assert.That(s.StepSfx(1), Is.False);
            Assert.That(s.sfx, Is.EqualTo(GameSettings.Steps));
            Assert.That(s.StepSfx(-25), Is.True);
            Assert.That(s.sfx, Is.EqualTo(0));
        }

        [Test]
        public void Gain_IsZeroToOne_AndRisesWithEveryNotch()
        {
            Assert.That(GameSettings.Gain(0), Is.EqualTo(0f));
            Assert.That(GameSettings.Gain(GameSettings.Steps), Is.EqualTo(1f));
            for (int i = 1; i <= GameSettings.Steps; i++) Assert.That(GameSettings.Gain(i), Is.GreaterThan(GameSettings.Gain(i - 1)));
            Assert.That(GameSettings.Gain(-4), Is.EqualTo(0f));
            Assert.That(GameSettings.Gain(99), Is.EqualTo(1f));
        }

        [Test]
        public void Mute_WinsOverTheSliders()
        {
            var s = new GameSettings { music = GameSettings.Steps, sfx = GameSettings.Steps };
            Assert.That(s.MusicOut(true), Is.EqualTo(0f));
            Assert.That(s.SfxOut(true), Is.EqualTo(0f));
            Assert.That(s.MusicOut(false), Is.EqualTo(1f));
            Assert.That(s.SfxOut(false), Is.EqualTo(1f));
        }

        [Test]
        public void SliderAtZero_SilencesThatBusOnly()
        {
            var s = new GameSettings { music = 0, sfx = 5 };
            Assert.That(s.MusicOut(false), Is.EqualTo(0f));
            Assert.That(s.SfxOut(false), Is.EqualTo(GameSettings.Gain(5)));
        }

        [Test]
        public void Percent_FollowsTheNotch()
        {
            Assert.That(GameSettings.Percent(0), Is.EqualTo(0));
            Assert.That(GameSettings.Percent(7), Is.EqualTo(70));
            Assert.That(GameSettings.Percent(GameSettings.Steps), Is.EqualTo(100));
        }

        [TestCase(1920, 1080, 1280, 720)]
        [TestCase(2560, 1440, 1920, 1080)]
        [TestCase(3840, 2160, 3200, 1800)]
        [TestCase(1280, 800, 640, 360)]
        [TestCase(800, 500, 640, 360)]
        public void WindowSize_WholeMultipleOfTheGrid_SmallerThanTheDisplay(int dw, int dh, int w, int h)
        {
            Assert.That(GameSettings.WindowSize(dw, dh), Is.EqualTo(new Vector2Int(w, h)));
        }
    }
}
