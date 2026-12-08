using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The camera shake's global scale and cap (CameraShake, Resources/camara-sacudida.json; player feedback 2026-12-08:
    /// the shake was far too strong): every shake and the dash nudge are scaled by shakeScale, their sum never moves the
    /// camera more than maxOffset, the Options toggle turns it all off, and an old big shake does not linger.
    /// </summary>
    public sealed class CameraShakeTests
    {
        static CameraShakeConfig Shipped() =>
            CameraShakeConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/camara-sacudida.json")));

        // a known config, independent of the shipped tuning
        static CameraShakeConfig Cfg(float scale = 0.5f, float max = 1f) => new() { shakeScale = scale, maxOffset = max, decay = 9f, freqX = 71f, freqY = 53f };

        [Test] public void ShippedConfig_IsValid_AndReduced()
        {
            var c = Shipped();
            Assert.That(c.Validate(), Is.Empty);
            Assert.That(c.shakeScale, Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(c.maxOffset, Is.EqualTo(0.15f).Within(1e-6f));
        }

        [Test] public void FromJson_EmptyGivesDefaults_MatchingTheFile()
        {
            var d = CameraShakeConfig.FromJson(null);
            var f = Shipped();
            Assert.That(d.shakeScale, Is.EqualTo(f.shakeScale));
            Assert.That(d.maxOffset, Is.EqualTo(f.maxOffset));
            Assert.That(d.decay, Is.EqualTo(f.decay));
        }

        [Test] public void Amplitude_IsScaled_AndDecays()
        {
            var c = Cfg(scale: 0.3f);
            Assert.That(CameraShake.Amplitude(c, 0.5f, 0f, true), Is.EqualTo(0.15f).Within(1e-5f));
            Assert.That(CameraShake.Amplitude(c, 0.5f, 0.2f, true), Is.LessThan(CameraShake.Amplitude(c, 0.5f, 0.1f, true)));
            Assert.That(CameraShake.Amplitude(c, 0.5f, 1f, true), Is.LessThan(0.001f));
        }

        [Test] public void Off_GivesNoOffset_EvenWithANudge()
        {
            var o = CameraShake.Offset(Cfg(), 0.5f, 0.01f, new Vector3(0.35f, 0f, 0f), Quaternion.identity, false);
            Assert.That(o, Is.EqualTo(Vector3.zero));
            Assert.That(CameraShake.Amplitude(Cfg(), 0.5f, 0f, false), Is.EqualTo(0f));
        }

        [Test] public void Nudge_IsScaled()
        {
            var o = CameraShake.Offset(Cfg(scale: 0.3f), 0f, 0f, new Vector3(0.35f, 0f, 0f), Quaternion.identity, true);
            Assert.That(o.x, Is.EqualTo(0.105f).Within(1e-5f));
        }

        [Test] public void StackedShakeAndNudge_NeverExceedTheCap()
        {
            var c = Cfg(scale: 1f, max: 0.15f); // unscaled, so only the cap holds it
            var rot = Quaternion.Euler(12f, 0f, 0f);
            for (int i = 0; i < 200; i++)
            {
                float t = i * 0.005f;
                var o = CameraShake.Offset(c, 0.5f, t, new Vector3(0.35f, 0f, 0f), rot, true);
                Assert.That(o.magnitude, Is.LessThanOrEqualTo(0.15f + 1e-5f), "t=" + t);
            }
        }

        [Test] public void Clamp_KeepsDirection_AndLeavesSmallOffsets()
        {
            var big = CameraShake.Clamp(new Vector3(3f, 4f, 0f), 0.5f);
            Assert.That(big.x, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(big.y, Is.EqualTo(0.4f).Within(1e-5f));
            var small = new Vector3(0.01f, -0.02f, 0f);
            Assert.That(CameraShake.Clamp(small, 0.5f), Is.EqualTo(small));
        }

        [Test] public void Combine_NewShakeAfterAnOldOneDied_UsesOnlyTheNewStrength()
        {
            // a boss slam of 0.5 long over, then a footstep of 0.03: the footstep must not shake like the slam
            Assert.That(CameraShake.Combine(Cfg(), 0.5f, 2f, 0.03f), Is.EqualTo(0.03f).Within(1e-4f));
        }

        [Test] public void Combine_NeverAdds_KeepsTheStrongerOfLeftAndNew()
        {
            var c = Cfg();
            Assert.That(CameraShake.Combine(c, 0.3f, 0f, 0.3f), Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(CameraShake.Combine(c, 0.5f, 0f, 0.1f), Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(CameraShake.Combine(c, 0.1f, 0f, 0.5f), Is.EqualTo(0.5f).Within(1e-6f));
        }
    }
}
