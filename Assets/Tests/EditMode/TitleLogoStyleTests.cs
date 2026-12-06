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

        [Test] public void ParseLogoVariant_OneToFive_AndNothingElse()
        {
            Assert.That(TitleProps.ParseLogoVariant("1"), Is.EqualTo(1));
            Assert.That(TitleProps.ParseLogoVariant(" 5 "), Is.EqualTo(5));
            Assert.That(TitleProps.ParseLogoVariant("0"), Is.EqualTo(0));
            Assert.That(TitleProps.ParseLogoVariant("6"), Is.EqualTo(0));
            Assert.That(TitleProps.ParseLogoVariant("C"), Is.EqualTo(0));
            Assert.That(TitleProps.ParseLogoVariant(null), Is.EqualTo(0));
        }

        /// <summary>Each logo variant (tools/art/titulo_logos.py) has its json and model, and laying it over the title's
        /// look changes the letters only: the room, blur and menu stay the title's.</summary>
        [Test] public void EveryLogoVariant_HasItsModel_AndKeepsTheTitlesRoom()
        {
            var baseText = Resources.Load<TextAsset>(TitleProps.Resource);
            Assert.That(baseText, Is.Not.Null);
            for (int v = 1; v <= TitleProps.LogoVariants; v++)
            {
                var over = Resources.Load<TextAsset>(TitleProps.VariantResource(v));
                Assert.That(over, Is.Not.Null, $"variant {v} json");
                var def = TitleLookDef.FromJson(baseText.text);
                string room = def.room;
                float blur = def.blurRadius;
                TitleProps.ApplyVariant(def, over.text);
                Assert.That(def.model, Is.EqualTo($"titulo-logo-{v}.obj"), $"variant {v} model name");
                Assert.That(Resources.Load<TextAsset>(def.model), Is.Not.Null, $"variant {v} model file");
                Assert.That(def.room, Is.EqualTo(room));
                Assert.That(def.blurRadius, Is.EqualTo(blur));
                Assert.That(def.unitsWide, Is.GreaterThan(0f));
                foreach (var m in def.materials) Assert.That(m.crackGlow, Is.EqualTo(0f), $"variant {v} {m.name}: no golem veins");
            }
        }
    }
}
