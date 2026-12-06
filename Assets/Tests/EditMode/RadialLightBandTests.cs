using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Audit row 9 (anillos-fondo): the zone's key light and the local light pools (a room's pool, the one carried
    /// round the golem in the Pozo) were radial falloffs rounded to a few flat values in the composite, which drew huge
    /// faint concentric rings across the Pozo's and the Nucleo's dark walls and K1's sky. They must go through the
    /// dithered quantiser, never a plain floor/round of a distance.</summary>
    public sealed class RadialLightBandTests
    {
        static string Composite() => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Shaders/NucleoComposite.shader"));

        [Test]
        public void KeyAndPool_AreDithered_NotRoundedIntoRings()
        {
            string s = Composite();
            Assert.That(s, Does.Contain("float LightSteps(float v, float steps, int2 p)"), "the dithered quantiser is gone");
            Assert.That(s, Does.Contain("Bayer4(float2(p)), f - b)"), "LightSteps must pick its step by the Bayer threshold");
            Assert.That(s, Does.Contain("float keyB = LightSteps("), "the zone's key light is not dithered");
            Assert.That(s, Does.Contain("pool = LightSteps("), "the local light pool is not dithered");
            // the old pattern: a distance's falloff rounded to steps (floor(saturate(1 - d...) * n + 0.5) / n)
            Assert.That(Regex.IsMatch(s, @"floor\(saturate\(\(?1\.0 - (dist|length)\([^\n]*\* *(steps|ps) *\+ *0\.5\)"), Is.False,
                "a radial falloff is rounded to flat steps again: concentric rings on flat walls and skies");
        }

        [Test]
        public void FogBank_IsDithered_NotASmoothBlobTheSnapCutsIntoRings()
        {
            string s = File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Shaders/NucleoLight.shader"));
            int at = s.IndexOf("// soft fog bank", System.StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThan(0), "NucleoLight's fog bank branch is gone");
            string branch = s.Substring(at, System.Math.Min(900, s.Length - at));
            Assert.That(branch, Does.Contain("Bayer4(i.positionCS.xy)"), "the fog bank's falloff is smooth again: the palette snap bands it");
        }

        [Test]
        public void OpeningHaze_IsDithered_NotOneHardDiscRoundTheMoon()
        {
            string s = File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Shaders/NucleoCommon.hlsl"));
            int at = s.IndexOf("float3 NucleoHazeColor(", System.StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThan(0), "NucleoHazeColor is gone");
            string body = s.Substring(at, System.Math.Min(400, s.Length - at));
            Assert.That(body, Does.Contain("Bayer4(pixel)"), "the haze toward the opening is smooth again: the snap makes a disc of it");
        }
    }
}
