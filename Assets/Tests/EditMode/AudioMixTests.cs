using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The mix rules of design/audio/mezcla.md section 5: ducking, corruption bed by distance.</summary>
    public sealed class AudioMixTests
    {
        static AudioMix Mix() => AudioMix.FromJson("{\"duckGain\":0.5,\"duckAttack\":0.1,\"duckRelease\":0.4," +
            "\"corruptionNearVolume\":0.6,\"corruptionFarVolume\":0.35,\"corruptionNear\":3,\"corruptionFar\":14}");

        [Test]
        public void FromJson_KeepsDefaults_AndReadsFields()
        {
            var m = AudioMix.FromJson("{\"voiceVolume\":0.9}");
            Assert.That(m.voiceVolume, Is.EqualTo(0.9f));
            Assert.That(m.musicVolume, Is.EqualTo(new AudioMix().musicVolume));
            Assert.That(AudioMix.FromJson(null).voiceVolume, Is.EqualTo(1f));
        }

        [Test]
        public void DuckStep_ReachesTheDuckGainInTheAttackTime()
        {
            var m = Mix();
            float level = 1f;
            for (int i = 0; i < 5; i++) level = m.DuckStep(level, true, 0.02f); // 0.1 s
            Assert.That(level, Is.EqualTo(0.5f).Within(1e-4f));
            level = m.DuckStep(level, true, 1f);
            Assert.That(level, Is.EqualTo(0.5f).Within(1e-4f), "never goes below the duck gain");
        }

        [Test]
        public void DuckStep_ComesBackInTheReleaseTime()
        {
            var m = Mix();
            float level = m.DuckStep(0.5f, false, 0.2f);
            Assert.That(level, Is.EqualTo(0.75f).Within(1e-4f), "half way after half the release");
            level = m.DuckStep(level, false, 0.2f);
            Assert.That(level, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void CorruptionVolume_FollowsDistance_AndIsSilentWithoutCorruption()
        {
            var m = Mix();
            Assert.That(m.CorruptionVolume(0f), Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(m.CorruptionVolume(3f), Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(m.CorruptionVolume(14f), Is.EqualTo(0.35f).Within(1e-4f));
            Assert.That(m.CorruptionVolume(40f), Is.EqualTo(0.35f).Within(1e-4f));
            Assert.That(m.CorruptionVolume(8.5f), Is.EqualTo(0.475f).Within(1e-4f));
            Assert.That(m.CorruptionVolume(-1f), Is.EqualTo(0f));
        }
    }
}
