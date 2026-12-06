using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The trailer's closing logo treatment (-nucleoTitleLogoStyle, tools/press/trailer.sh): the flag's parsing and
    /// the per-style parameters with their QA override.</summary>
    public sealed class TitleLogoStyleTests
    {
        [Test] public void ParseLogoStyle_MapsABC_AndNothingElse()
        {
            Assert.That(TitleProps.ParseLogoStyle("A"), Is.EqualTo(1));
            Assert.That(TitleProps.ParseLogoStyle("b"), Is.EqualTo(2));
            Assert.That(TitleProps.ParseLogoStyle(" C "), Is.EqualTo(3));
            Assert.That(TitleProps.ParseLogoStyle("D"), Is.EqualTo(0));
            Assert.That(TitleProps.ParseLogoStyle(null), Is.EqualTo(0));
        }

        [Test] public void LogoParams_NoStyle_IsZero() => Assert.That(TitleProps.LogoParams(0, null), Is.EqualTo(Vector4.zero));

        [Test] public void LogoParams_Override_ReplacesOnlyTheGivenValues()
        {
            var d = TitleProps.LogoParams(2, null);
            var v = TitleProps.LogoParams(2, "3,,0.5");
            Assert.That(v.x, Is.EqualTo(3f));
            Assert.That(v.y, Is.EqualTo(d.y));
            Assert.That(v.z, Is.EqualTo(0.5f));
            Assert.That(v.w, Is.EqualTo(d.w));
        }
    }
}
