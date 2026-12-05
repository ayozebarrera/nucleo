using Nucleo.Rendering;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The living shafts (ShaftLife, Resources/luz-zonas.json "shaftLife"): a biome's block overrides the global
    /// one value by value, the foot's slide follows the camera against it and is clamped, periods stay in their range,
    /// the reduced-motion option stills the motion but keeps the light, and the data sits in calm ranges.</summary>
    public sealed class ShaftLifeTests
    {
        [Test]
        public void Resolve_BiomeOverridesOnlyWhatItSets()
        {
            var global = new ShaftLifeDef { parallax = 0.2f, sway = 1f, breath = 0.1f };
            var biome = new ShaftLifeDef { sway = 2f };
            var r = ShaftLifeDef.Resolve(global, biome);
            Assert.That(r.sway, Is.EqualTo(2f));
            Assert.That(r.parallax, Is.EqualTo(0.2f));
            Assert.That(r.breath, Is.EqualTo(0.1f));
            Assert.That(r.periodMin, Is.EqualTo(ShaftLifeDef.Defaults.periodMin), "unset everywhere: the default");
        }

        [Test]
        public void Resolve_NullBlocks_GiveTheDefaults()
        {
            var r = ShaftLifeDef.Resolve(null, null);
            Assert.That(r.sway, Is.EqualTo(ShaftLifeDef.Defaults.sway));
            Assert.That(r.moteGlow, Is.EqualTo(ShaftLifeDef.Defaults.moteGlow));
        }

        [Test]
        public void Lean_SlidesAgainstTheCamera_AndIsClamped()
        {
            Assert.That(ShaftLife.Lean(0.1f, 2f, 15f, 10f), Is.EqualTo(-0.5f).Within(1e-5f), "camera right of the top: foot slides left");
            Assert.That(ShaftLife.Lean(0.1f, 2f, 5f, 10f), Is.EqualTo(0.5f).Within(1e-5f), "camera left: foot slides right");
            Assert.That(ShaftLife.Lean(0.1f, 2f, 100f, 10f), Is.EqualTo(-2f), "far away: clamped");
            Assert.That(ShaftLife.Lean(0f, 2f, 100f, 10f), Is.EqualTo(0f), "no parallax: still");
        }

        [Test]
        public void Period_StaysInTheRange_EitherOrder()
        {
            var d = new ShaftLifeDef { periodMin = 12f, periodMax = 6f };
            Assert.That(ShaftLife.Period(d, 0f), Is.EqualTo(6f));
            Assert.That(ShaftLife.Period(d, 1f), Is.EqualTo(12f));
            Assert.That(ShaftLife.Period(d, 2f), Is.EqualTo(12f));
        }

        [Test]
        public void Effective_ReducedMotion_StillsParallaxAndSway_KeepsTheLight()
        {
            var d = ShaftLifeDef.Resolve(new ShaftLifeDef { reducedMotion = 0f }, null);
            var e = ShaftLife.Effective(d, true);
            Assert.That(e.parallax, Is.EqualTo(0f));
            Assert.That(e.sway, Is.EqualTo(0f));
            Assert.That(e.breath, Is.EqualTo(d.breath));
            Assert.That(e.moteGlow, Is.EqualTo(d.moteGlow));
            Assert.That(e.streakSpeed, Is.EqualTo(0f), "the dust bands stop running");
            Assert.That(e.streak, Is.EqualTo(d.streak), "but the shade stays");
            Assert.That(ShaftLife.Effective(d, false), Is.SameAs(d));
        }

        [Test]
        public void Data_EveryBiomeResolvesToCalmValues()
        {
            var f = ZoneLight.Load();
            Assert.That(f, Is.Not.Null);
            foreach (var l in f.lights)
            {
                var s = f.ShaftLifeFor(l.biome);
                string at = $"biome '{l.biome}'";
                Assert.That(s.parallax, Is.InRange(0f, 0.5f), $"{at}: parallax (more reads as the light swimming)");
                Assert.That(s.parallaxMax, Is.InRange(0f, 8f), $"{at}: parallaxMax");
                Assert.That(s.sway, Is.InRange(0f, 4f), $"{at}: sway (degrees; subtle, not seasick)");
                Assert.That(s.periodMin, Is.InRange(3f, 20f), $"{at}: periodMin");
                Assert.That(s.periodMax, Is.InRange(s.periodMin, 20f), $"{at}: periodMax");
                Assert.That(s.breath, Is.InRange(0f, 0.3f), $"{at}: breath");
                Assert.That(s.moteGlow, Is.InRange(0f, 4f), $"{at}: moteGlow");
                Assert.That(s.reducedMotion, Is.InRange(0f, 1f), $"{at}: reducedMotion");
                Assert.That(s.streak, Is.InRange(0f, 0.6f), $"{at}: streak (soft dust bands, not flicker)");
                Assert.That(s.streakSpeed, Is.InRange(0f, 3f), $"{at}: streakSpeed (slow)");
                Assert.That(s.streakLength, Is.InRange(0.5f, 10f), $"{at}: streakLength");
                Assert.That(s.drift, Is.InRange(0f, 0.3f), $"{at}: drift");
            }
        }
    }
}
