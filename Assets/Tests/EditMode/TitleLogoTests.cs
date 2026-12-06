using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The game's 2D logo (TitleLogo, design/arte/titulo.md): its layers and layout are in Resources, it is laid
    /// out by its ink, it lights up and breathes as designed, its sparks never cross the letters, and the title's menu
    /// always starts under it.</summary>
    public sealed class TitleLogoTests
    {
        [Test] public void Layers_AndLayout_AreInResources()
        {
            foreach (var r in new[] { TitleLogo.LettersRes, TitleLogo.LightRes, TitleLogo.FlashRes, TitleLogo.ShadeRes, TitleLogo.SparkRes, TitleLogo.LayoutRes })
                Assert.That(Resources.Load<TextAsset>(r), Is.Not.Null, r);
            var l = TitleLogo.Layout;
            Assert.That(l.ink, Has.Length.EqualTo(4));
            Assert.That(l.ink[0], Is.LessThan(l.ink[2]));
            Assert.That(l.ink[1], Is.LessThan(l.ink[3]));
            Assert.That(l.InkAspect, Is.InRange(2.5f, 4f), "a wide two-line lockup");
        }

        [Test] public void TextureRect_PutsTheInkBox_WhereAsked()
        {
            var l = new TitleLogoLayout { ink = new[] { 0.1f, 0.2f, 0.9f, 0.8f }, aspect = 2f };
            var r = l.TextureRect(80f, 100f, 50f);
            float x0 = r.x + 0.1f * r.width, x1 = r.x + 0.9f * r.width, y0 = r.y + 0.2f * r.height, y1 = r.y + 0.8f * r.height;
            Assert.That(x1 - x0, Is.EqualTo(80f).Within(1e-3f));
            Assert.That((x0 + x1) / 2f, Is.EqualTo(100f).Within(1e-3f));
            Assert.That((y0 + y1) / 2f, Is.EqualTo(50f).Within(1e-3f));
            Assert.That(y1 - y0, Is.EqualTo(l.InkHeight(80f)).Within(1e-3f));
        }

        [Test] public void LightAt_DarkBefore_ThenLetters_AndTheFlashSettles()
        {
            var before = TitleLogo.LightAt(-0.1f, false);
            Assert.That(before.Letters, Is.EqualTo(0f));
            var late = TitleLogo.LightAt(10f, false);
            Assert.That(late.Letters, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(late.Flash, Is.LessThan(0.01f));
            Assert.That(late.Glow, Is.InRange(TitleLogo.GlowRest - 1e-4f, TitleLogo.GlowRest + TitleLogo.GlowBreath + 1e-4f));
            // the flash peaks a moment after the letters start, then fades
            Assert.That(TitleLogo.LightAt(TitleLogo.FlashAt, false).Flash, Is.GreaterThan(TitleLogo.LightAt(2f, false).Flash));
        }

        [Test] public void LightAt_Hit_IsLitAtOnce_WithTheFlashAtItsPeak()
        {
            var a = TitleLogo.LightAt(TitleLogo.HitFadeIn, true);
            Assert.That(a.Letters, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(a.Flash, Is.GreaterThan(TitleLogo.LightAt(1f, true).Flash));
            Assert.That(TitleLogo.LightAt(0f, true).Flash, Is.EqualTo(0f), "letters not there yet on the very first instant");
        }

        [Test] public void Breath_FollowsTheCore()
        {
            Assert.That(TitleLogo.Breath(0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(TitleLogo.Breath(TitleScreen.CorePulsePeriod / 2f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(TitleLogo.Breath(TitleScreen.CorePulsePeriod), Is.EqualTo(0f).Within(1e-5f));
        }

        /// <summary>Over a minute of drift, no visible spark sits on the letters (inside the ink box, below HEART OF's top).</summary>
        [Test] public void Sparks_NeverCrossTheLetters()
        {
            const float w = 300f; float h = w / 3f;
            for (float t = 0f; t < 60f; t += 0.1f)
                for (int i = 0; i < TitleLogo.Sparks; i++)
                {
                    var s = TitleLogo.Spark(i, TitleLogo.Sparks, t, w, h);
                    if (s.w <= 0.01f) continue;
                    bool inside = Mathf.Abs(s.x) < w / 2f + s.z && s.y > -h / 2f + s.z && s.y < h / 2f;
                    Assert.That(inside, Is.False, $"spark {i} at {t:0.0}s: {s}");
                }
        }

        [Test] public void Menu_StartsUnderTheLogo_AtEveryGridHeight()
        {
            var look = TitleLookDef.FromJson(Resources.Load<TextAsset>(TitleProps.Resource).text);
            foreach (float H in new[] { 360f, 400f, 450f })
            {
                var p = TitleScreen.LogoPlace(look, 640f, H, false);
                float top = p.z - TitleLogo.InkHeight(p.x) / 2f, bottom = p.z + TitleLogo.InkHeight(p.x) / 2f;
                Assert.That(top, Is.GreaterThan(8f), $"H {H}: logo off the top");
                Assert.That(TitleScreen.MenuTopFor(look, 640f, H), Is.GreaterThanOrEqualTo(bottom + look.menuGap - 0.5f), $"H {H}");
                Assert.That(TitleScreen.MenuTopFor(look, 640f, H) + 4 * TitleScreen.MenuStep, Is.LessThan(H - 24f), $"H {H}: menu over the keys line");
            }
        }
    }
}
