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

        static AudioMix.Voice V(bool playing, string group, float started) => new() { playing = playing, group = group, started = started };

        [Test]
        public void ChooseSlot_AtTheLimit_ReusesTheClipsOldestInstance()
        {
            var m = AudioMix.FromJson("{\"limits\":[{\"clip\":\"boss_slam\",\"max\":2}]}");
            var pool = new[] { V(true, "boss_slam", 2f), V(false, null, 0f), V(true, "boss_slam", 1f), V(true, "hurt", 0.5f) };
            int slot = m.ChooseSlot(pool, "boss_slam", out bool limited);
            Assert.That(limited, Is.True);
            Assert.That(slot, Is.EqualTo(2), "the older boss_slam, not the free voice");
        }

        [Test]
        public void ChooseSlot_UnderTheLimit_TakesAFreeVoice()
        {
            var m = AudioMix.FromJson("{\"limits\":[{\"clip\":\"boss_slam\",\"max\":2}]}");
            var pool = new[] { V(true, "boss_slam", 2f), V(false, null, 0f) };
            Assert.That(m.ChooseSlot(pool, "boss_slam", out bool limited), Is.EqualTo(1));
            Assert.That(limited, Is.False);
        }

        [Test]
        public void ChooseSlot_PoolFull_NeverStealsAProtectedClip()
        {
            var m = AudioMix.FromJson("{\"protectedClips\":[\"hurt\"]}");
            var pool = new[] { V(true, "hurt", 0f), V(true, "jump", 3f), V(true, "land", 1f) };
            Assert.That(m.ChooseSlot(pool, "ram", out _), Is.EqualTo(2), "oldest unprotected voice");
        }

        [Test]
        public void LimitFor_UsesTheDefaultForUnlistedClips()
        {
            var m = AudioMix.FromJson("{\"defaultMaxInstances\":4,\"limits\":[{\"clip\":\"rest\",\"max\":1}]}");
            Assert.That(m.LimitFor("rest"), Is.EqualTo(1));
            Assert.That(m.LimitFor("jump"), Is.EqualTo(4));
        }

        [Test]
        public void LimitFor_PrologueDoors_KeepAFlurryOfClosingDoorsFromSaturating()
        {
            var m = AudioMix.FromJson("{\"defaultMaxInstances\":4,\"limits\":[{\"clip\":\"door_close\",\"max\":2},{\"clip\":\"door_slam\",\"max\":1}]}");
            Assert.That(m.LimitFor("door_close"), Is.EqualTo(2));
            Assert.That(m.LimitFor("door_slam"), Is.EqualTo(1));
            var pool = new[] { V(true, "door_close", 2f), V(true, "door_close", 1f), V(false, null, 0f) };
            Assert.That(m.ChooseSlot(pool, "door_close", out bool limited), Is.EqualTo(1), "a third door steals the oldest door, not the free voice");
            Assert.That(limited, Is.True);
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

        const string MusicJson = "{\"defaultZoneMusic\":\"dflt\",\"zoneMusic\":[{\"zone\":\"bosque\",\"music\":\"theme_b\"}]," +
            "\"roomMusic\":[{\"room\":\"B5\",\"music\":\"\"}]," +
            "\"bossMusic\":[{\"room\":\"B10\",\"phase1\":\"boss_1\",\"phase2\":\"boss_2\",\"phase2At\":2},{\"room\":\"G11\",\"phase1\":\"g_1\"}]}";

        [Test]
        public void ZoneMusicFor_ZoneEntry_RoomOverrideIsSilence_FallsBackToBiomeThenDefault()
        {
            var m = AudioMix.FromJson(MusicJson);
            Assert.That(m.ZoneMusicFor("bosque", "B1", "biome_b"), Is.EqualTo("theme_b"));
            Assert.That(m.ZoneMusicFor("bosque", "B5", "biome_b"), Is.EqualTo(""));
            Assert.That(m.ZoneMusicFor("grieta", "G1", "biome_g"), Is.EqualTo("biome_g"));
            Assert.That(m.ZoneMusicFor("grieta", "G1", null), Is.EqualTo("dflt"));
        }

        [Test]
        public void BossMusicFor_SwitchesAtPhase2At_FallsBackToPhase1_NullWithoutEntry()
        {
            var m = AudioMix.FromJson(MusicJson);
            Assert.That(m.BossMusicFor("B10", 0), Is.EqualTo("boss_1"));
            Assert.That(m.BossMusicFor("B10", 1), Is.EqualTo("boss_1"));
            Assert.That(m.BossMusicFor("B10", 2), Is.EqualTo("boss_2"));
            Assert.That(m.BossMusicFor("G11", 3), Is.EqualTo("g_1"));
            Assert.That(m.BossMusicFor("G1", 0), Is.Null);
        }
    }
}
