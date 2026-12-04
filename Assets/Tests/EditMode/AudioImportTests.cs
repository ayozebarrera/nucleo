using System.Linq;
using Nucleo.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Audio import rules (Assets/Nucleo/Editor/AudioImport.cs, tools/audio/README.md "Importación en Unity"):
    /// music and ambience stay compressed in memory, one-shots are decoded on load, everything preloads, and every
    /// committed clip in Assets/Audio is imported as its folder's rule says.</summary>
    public sealed class AudioImportTests
    {
        [TestCase("Assets/Audio/Music/theme_grieta.wav")]
        [TestCase("Assets/Audio/Music/boss_sombra_3.wav")]
        public void Music_IsVorbisCompressedInMemory_Preloaded(string path)
        {
            var r = AudioImportRules.For(path);
            Assert.That(r.HasValue, path);
            Assert.That(r.Value.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory));
            Assert.That(r.Value.format, Is.EqualTo(AudioCompressionFormat.Vorbis));
            Assert.That(r.Value.quality, Is.EqualTo(0.7f).Within(1e-4f));
            Assert.That(r.Value.preload, Is.True, "loaded with the scene, not on first play");
            Assert.That(r.Value.loadInBackground, Is.False, "in memory before a synced boss phase change reads timeSamples");
        }

        [Test]
        public void Ambience_IsCompressedInMemory()
        {
            var r = AudioImportRules.For("Assets/Audio/Ambience/cave_drone.wav");
            Assert.That(r.HasValue);
            Assert.That(r.Value.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory));
            Assert.That(r.Value.preload, Is.True);
        }

        [TestCase("Assets/Audio/Sfx/jump.wav")]
        [TestCase("Assets/Audio/Voice/voice_friend_01.wav")]
        public void OneShots_DecompressOnLoad_InBackground(string path)
        {
            var r = AudioImportRules.For(path);
            Assert.That(r.HasValue, path);
            Assert.That(r.Value.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
            Assert.That(r.Value.preload, Is.True);
            Assert.That(r.Value.loadInBackground, Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Assets/Audio/loose.wav")]
        [TestCase("Assets/Audio/Other/x.wav")]
        [TestCase("Assets/Art/Music/x.wav")]
        [TestCase("Assets/Audio/Musical/x.wav")]
        public void PathsOutsideTheKnownFolders_HaveNoRule(string path)
        {
            Assert.That(AudioImportRules.For(path).HasValue, Is.False, path ?? "null");
        }

        [Test]
        public void WindowsSeparators_AreAccepted()
        {
            Assert.That(AudioImportRules.For("Assets\\Audio\\Music\\theme_lagos.wav"), Is.EqualTo(AudioImportRules.Music));
        }

        [Test]
        public void EveryCommittedClip_IsImportedByItsRule()
        {
            var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.GreaterThan(100), "the synthesised clips are in Assets/Audio");
            foreach (var path in paths)
            {
                var rule = AudioImportRules.For(path);
                Assert.That(rule.HasValue, $"{path}: in a folder with a rule (Music, Ambience, Sfx, Voice)");
                var ai = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = ai.defaultSampleSettings;
                Assert.That(s.loadType, Is.EqualTo(rule.Value.loadType), $"{path}: load type");
                Assert.That(s.compressionFormat, Is.EqualTo(rule.Value.format), $"{path}: format");
                Assert.That(s.quality, Is.EqualTo(rule.Value.quality).Within(1e-4f), $"{path}: quality");
                Assert.That(s.preloadAudioData, Is.EqualTo(rule.Value.preload), $"{path}: preload");
                Assert.That(ai.loadInBackground, Is.EqualTo(rule.Value.loadInBackground), $"{path}: load in background");
            }
        }
    }
}
