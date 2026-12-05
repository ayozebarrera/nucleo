using Nucleo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The per-zone light data (Resources/luz-zonas.json, plan in design/arte/luz-zonas.md): it parses, every built
    /// biome has a light block, values sit in sane ranges, and a biome without a block gets no light.</summary>
    public sealed class ZoneLightTests
    {
        static readonly string[] Built = { "pueblo", "grieta", "bosque", "lagos" };

        static ZoneLightFile File()
        {
            var f = ZoneLight.Load();
            Assert.That(f, Is.Not.Null, "Resources/luz-zonas.json missing or not valid JSON");
            return f;
        }

        [Test]
        public void LightData_Parses_AndEveryBuiltBiomeHasALightBlock()
        {
            var f = File();
            foreach (var b in Built) Assert.That(f.LightFor(b), Is.Not.Null, $"no light block for built biome '{b}'");
        }

        [Test]
        public void LightData_ValuesAreInSaneRanges()
        {
            foreach (var l in File().lights)
            {
                string at = $"biome '{l.biome}'";
                foreach (var hex in new[] { l.color, l.shadow, l.rim })
                    Assert.That(ColorUtility.TryParseHtmlString("#" + hex, out _), Is.True, $"{at}: bad colour '{hex}'");
                Assert.That(l.exposure, Is.InRange(0.3f, 1.2f), $"{at}: exposure (below 0.3 the golem is lost)");
                Assert.That(l.colorK, Is.InRange(0f, 1f), $"{at}: colorK");
                Assert.That(l.shadowK, Is.InRange(0f, 1f), $"{at}: shadowK");
                Assert.That(l.rimK, Is.InRange(0f, 1f), $"{at}: rimK");
                Assert.That(l.shadowFloor, Is.InRange(0.3f, 1f), $"{at}: shadowFloor (darks must stay readable)");
                Assert.That(l.contrast, Is.InRange(0.5f, 2f), $"{at}: contrast");
                Assert.That(l.keyFalloff, Is.InRange(0f, 1f), $"{at}: keyFalloff");
                Assert.That(l.keySteps, Is.InRange(1f, 8f), $"{at}: keySteps");
                Assert.That(l.shaftStrength, Is.InRange(0f, 1f), $"{at}: shaftStrength");
                Assert.That(l.shaftWidth, Is.InRange(0f, 1f), $"{at}: shaftWidth");
                Assert.That(l.corruptDark, Is.InRange(0f, 1f), $"{at}: corruptDark");
                Assert.That(l.rimMinDepth, Is.LessThan(l.rimMaxDepth), $"{at}: rim depth range");
            }
        }

        [Test]
        public void LightData_GrietaIsDarkerThanBosque_AndPuebloHasNoShafts()
        {
            var f = File();
            Assert.That(f.LightFor("grieta").exposure, Is.LessThan(f.LightFor("bosque").exposure), "the grieta is penumbra");
            // arte-zonas (2026-12-05): the deeper, the darker (except the Bosque and the Lagos): the 2nd shallowest zone
            // is never darker than the deep dark ones
            foreach (var deep in new[] { "sima", "nucleo" })
                Assert.That(f.LightFor("grieta").exposure, Is.GreaterThanOrEqualTo(f.LightFor(deep).exposure), $"grieta: not darker than {deep}");
            Assert.That(f.LightFor("pueblo").shaftStrength, Is.EqualTo(0f), "pueblo: soft moonlight, no shaft fan");
            var lagos = f.LightFor("lagos");
            Assert.That(lagos, Is.Not.Null, "lagos: the lake cavern");
            Assert.That(lagos.shaftStrength, Is.GreaterThan(0f), "lagos: shafts fall from the crystal vault (lagos-dia, 2026-12-04)");
            Assert.That(lagos.keyY, Is.GreaterThan(1f), "lagos: the light comes from the vault above the screen, not from the water");
        }

        [Test]
        public void LightData_LagosIsUndergroundByDay_AndTheNucleoStaysDark()
        {
            // the developer's idea (lagos-dia, 2026-12-04): coming from dark zones, the lakes are suddenly bright as day
            var f = File();
            float lagos = f.LightFor("lagos").exposure;
            Assert.That(lagos, Is.EqualTo(f.LightFor("bosque").exposure).Within(0.1f), "lagos: as bright as the Bosque's last sun");
            foreach (var dark in new[] { "grieta", "aguas", "nucleo" })
                Assert.That(lagos, Is.GreaterThan(f.LightFor(dark).exposure + 0.2f), $"lagos: clearly brighter than {dark}");
            Assert.That(f.LightFor("nucleo").exposure, Is.LessThanOrEqualTo(0.6f), "the Nucleo keeps its dark red light");
        }

        [Test]
        public void LightData_ThePozoIsDarkAsh_BelowTheSimaAndTheNucleo()
        {
            // arte-final (2026-12-05): El Pozo has its own biome (brown-grey ash), deeper than the Sima so no brighter;
            // the Núcleo's heart light is the leap after it
            var f = File();
            var pozo = f.LightFor("pozo");
            Assert.That(pozo, Is.Not.Null, "pozo: own light block");
            Assert.That(pozo.exposure, Is.LessThanOrEqualTo(f.LightFor("sima").exposure), "pozo: deeper than the Sima");
            Assert.That(pozo.exposure, Is.LessThanOrEqualTo(f.LightFor("nucleo").exposure), "pozo: the Núcleo's light is the leap");
            Assert.That(f.LightFor("grieta").exposure, Is.GreaterThanOrEqualTo(pozo.exposure), "grieta: not darker than the Pozo");
            // its light tints the embers' highlights (2nd pass: d07a40), but stays less saturated than the Núcleo's red
            Assert.That(ColorUtility.TryParseHtmlString("#" + pozo.color, out var c), Is.True);
            Assert.That(ColorUtility.TryParseHtmlString("#" + f.LightFor("nucleo").color, out var nc), Is.True);
            Color.RGBToHSV(c, out _, out float sat, out _);
            Color.RGBToHSV(nc, out _, out float nsat, out _);
            Assert.That(sat, Is.LessThan(nsat), "pozo: ash with embers, not the Núcleo's red");
        }

        [Test]
        public void LightFor_UnknownOrEmptyBiome_IsNoLight()
        {
            var f = File();
            Assert.That(f.LightFor("no-such-biome"), Is.Null, "a biome with no light block");
            Assert.That(f.LightFor(null), Is.Null);
            Assert.That(ZoneLight.Parse("not json"), Is.Null);
            Assert.That(ZoneLight.Parse(""), Is.Null);
        }
    }
}
