using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="UiGamma"/>: the decision of the pixel-kit UI's gamma self-check.</summary>
    public sealed class UiGammaTests
    {
        [Test]
        public void ExpectedValues_AreTheGreyAndItsLinearValue()
        {
            Assert.That(UiGamma.ExpectedByte, Is.EqualTo(128));
            Assert.That(UiGamma.DarkByte, Is.EqualTo(55));
        }

        [TestCase(128, UiGamma.Reading.Correct)]
        [TestCase(127, UiGamma.Reading.Correct)]
        [TestCase(140, UiGamma.Reading.Correct)]
        [TestCase(55, UiGamma.Reading.Dark)]
        [TestCase(54, UiGamma.Reading.Dark)]
        [TestCase(70, UiGamma.Reading.Dark)]
        [TestCase(0, UiGamma.Reading.Unclear)]
        [TestCase(92, UiGamma.Reading.Unclear)]
        [TestCase(188, UiGamma.Reading.Unclear)]
        [TestCase(255, UiGamma.Reading.Unclear)]
        public void Classify(int read, UiGamma.Reading want)
        {
            Assert.That(UiGamma.Classify(read), Is.EqualTo(want));
        }

        [Test]
        public void Classify_ToleranceEdges()
        {
            Assert.That(UiGamma.Classify(UiGamma.ExpectedByte + UiGamma.Tolerance), Is.EqualTo(UiGamma.Reading.Correct));
            Assert.That(UiGamma.Classify(UiGamma.ExpectedByte + UiGamma.Tolerance + 1), Is.EqualTo(UiGamma.Reading.Unclear));
            Assert.That(UiGamma.Classify(UiGamma.DarkByte - UiGamma.Tolerance), Is.EqualTo(UiGamma.Reading.Dark));
            Assert.That(UiGamma.Classify(UiGamma.DarkByte - UiGamma.Tolerance - 1), Is.EqualTo(UiGamma.Reading.Unclear));
        }

        [Test]
        public void Compensate_AutoFollowsReading_ForcedModesIgnoreIt()
        {
            Assert.That(UiGamma.Compensate(UiGamma.Mode.Auto, UiGamma.Reading.Dark), Is.True);
            Assert.That(UiGamma.Compensate(UiGamma.Mode.Auto, UiGamma.Reading.Correct, true), Is.False);
            Assert.That(UiGamma.Compensate(UiGamma.Mode.Auto, UiGamma.Reading.Unclear, true), Is.True);
            Assert.That(UiGamma.Compensate(UiGamma.Mode.Auto, UiGamma.Reading.Unclear, false), Is.False);
            Assert.That(UiGamma.Compensate(UiGamma.Mode.Fix, UiGamma.Reading.Correct), Is.True);
            Assert.That(UiGamma.Compensate(UiGamma.Mode.Off, UiGamma.Reading.Dark), Is.False);
        }

        [Test]
        public void ParseMode()
        {
            Assert.That(UiGamma.ParseMode(new[] { "game.exe" }), Is.EqualTo(UiGamma.Mode.Auto));
            Assert.That(UiGamma.ParseMode(null), Is.EqualTo(UiGamma.Mode.Auto));
            Assert.That(UiGamma.ParseMode(new[] { "game.exe", "-nucleoUiGamma", "fix" }), Is.EqualTo(UiGamma.Mode.Fix));
            Assert.That(UiGamma.ParseMode(new[] { "game.exe", "-nucleouigamma", "OFF" }), Is.EqualTo(UiGamma.Mode.Off));
            Assert.That(UiGamma.ParseMode(new[] { "game.exe", "-nucleoUiGamma", "auto" }), Is.EqualTo(UiGamma.Mode.Auto));
            Assert.That(UiGamma.ParseMode(new[] { "game.exe", "-nucleoUiGamma", "what" }), Is.EqualTo(UiGamma.Mode.Auto));
            Assert.That(UiGamma.ParseMode(new[] { "game.exe", "-nucleoUiGamma" }), Is.EqualTo(UiGamma.Mode.Auto));
        }

        [Test]
        public void Out_LinearisesUnlessTintRaw()
        {
            try
            {
                var amber = new Color(0.96f, 0.71f, 0.36f, 0.5f);
                PixelUi.SetGamma(false, false);
                var o = PixelUi.Out(amber);
                Assert.That(o.r, Is.EqualTo(amber.linear.r).Within(1e-5f));
                Assert.That(o.a, Is.EqualTo(0.5f));
                PixelUi.SetGamma(true, true);
                Assert.That(PixelUi.Out(amber), Is.EqualTo(amber));
                Assert.That(PixelUi.CacheOff, Is.True, "the compensated kit draws directly (the check measured that path)");
            }
            finally { PixelUi.SetGamma(false, false); }
        }
    }
}
