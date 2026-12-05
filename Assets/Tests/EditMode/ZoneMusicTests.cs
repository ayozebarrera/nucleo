using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Zone exploration music (production/qa/evidence/musica-zonas, tools/audio/synth/gen_zonas_musica.py): with
    /// the shipped audio-mix.json and Biomes/*.json every zone (keyed by its biome, as ZoneGame asks) plays a theme of its
    /// own that exists, is not a boss theme and is not borrowed from another zone; the music after beating a boss is
    /// the theme of the boss's zone; and the new themes are sane seamless loops imported as Vorbis.</summary>
    public sealed class ZoneMusicTests
    {
        static string DataDir => Path.Combine(Application.dataPath, "Nucleo", "Data");
        static string MusicDir => Path.Combine(Application.dataPath, "Audio", "Music");
        static readonly string[] NewThemes =
            { "theme_lagos", "theme_hornos", "theme_ruinas", "theme_aguas", "theme_sima", "theme_cornisa", "theme_nucleo" };

        [Serializable]
        sealed class BiomeMusic { public string music; }

        static AudioMix Mix() => AudioMix.FromJson(File.ReadAllText(Path.Combine(DataDir, "audio-mix.json")));

        static string BiomeMusicOf(string biome)
        {
            var p = Path.Combine(DataDir, "Biomes", biome + ".json");
            return File.Exists(p) ? JsonUtility.FromJson<BiomeMusic>(File.ReadAllText(p))?.music : null;
        }

        static IEnumerable<ZoneDef> Zones()
        {
            foreach (var f in Directory.GetFiles(Path.Combine(DataDir, "Zones"), "*.json"))
            {
                var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f));
                if (z?.rooms != null && !string.IsNullOrEmpty(z.biome)) yield return z;
            }
        }

        [Test]
        public void ShippedData_EveryZoneHasItsOwnTheme_ThatExists()
        {
            var mix = Mix();
            var themeOf = new Dictionary<string, string>();   // biome -> theme
            int zones = 0;
            foreach (var z in Zones())
            {
                zones++;
                var bio = BiomeMusicOf(z.biome);
                foreach (var r in z.rooms)
                {
                    if (r == null || r.boss) continue;
                    var t = mix.ZoneMusicFor(z.biome, r.id, bio);
                    Assert.That(t, Is.Not.Null.And.Not.Empty, $"{z.name} {r.id}: silent");
                    if (themeOf.TryGetValue(z.biome, out var prev)) Assert.That(t, Is.EqualTo(prev), $"{z.name} {r.id}: one theme per zone");
                    else themeOf[z.biome] = t;
                }
                if (!string.IsNullOrEmpty(bio))
                    Assert.That(bio, Is.EqualTo(themeOf[z.biome]), $"Biomes/{z.biome}.json music must agree with audio-mix.json");
            }
            Assert.That(zones, Is.GreaterThanOrEqualTo(11), "every zone file");
            var owner = new Dictionary<string, string>();
            foreach (var kv in themeOf)
            {
                Assert.That(File.Exists(Path.Combine(MusicDir, kv.Value + ".wav")), Is.True, $"{kv.Key}: {kv.Value}.wav missing");
                Assert.That(kv.Value.StartsWith("boss_", StringComparison.Ordinal), Is.False, $"{kv.Key}: plays a boss theme");
                // arte-final (2026-12-05): El Pozo has its own biome (ash) but keeps the Núcleo's theme, as it always had
                string family = kv.Key == "pozo" ? "nucleo" : kv.Key;
                Assert.That(owner.TryGetValue(kv.Value, out var other) && other != family, Is.False, $"{kv.Key} borrows {kv.Value} from {other}");
                owner[kv.Value] = family;
            }
            foreach (var t in NewThemes) Assert.That(owner.ContainsKey(t), Is.True, $"{t} is assigned to no zone");
            Assert.That(themeOf["lagos"], Is.EqualTo("theme_lagos"));
            Assert.That(themeOf["hornos"], Is.EqualTo("theme_hornos"));
            Assert.That(themeOf["ruinas"], Is.EqualTo("theme_ruinas"));
            Assert.That(themeOf["aguas"], Is.EqualTo("theme_aguas"));
        }

        [Test]
        public void ShippedData_AfterABossFalls_TheMusicIsItsZonesTheme()
        {
            var mix = Mix();
            int bosses = 0;
            foreach (var z in Zones())
            {
                var bio = BiomeMusicOf(z.biome);
                foreach (var r in z.rooms)
                {
                    if (r == null || !r.boss) continue;
                    bosses++;
                    var t = new BossMusicTracker(mix);
                    var fight = t.Start(r.id);
                    Assert.That(fight, Does.StartWith("boss_"), $"{r.id}: boss theme");
                    var back = t.Victory(z.biome, bio);
                    Assert.That(back, Is.EqualTo(mix.ZoneMusicFor(z.biome, null, bio)), $"{r.id}: back to {z.name}'s theme");
                    Assert.That(back, Does.StartWith("theme_"), $"{r.id}: an exploration theme, got {back}");
                    if (z.biome != "bosque") Assert.That(back, Is.Not.EqualTo("theme_bosque"), $"{r.id}: {z.name} must not fall back to the forest's theme");
                    Assert.That(t.Active, Is.False);
                }
            }
            Assert.That(bosses, Is.GreaterThanOrEqualTo(7), "the seven bosses");
        }

        [Test]
        public void NewThemes_AreSeamlessStereoLoops_WithHeadroom_ImportedAsVorbis()
        {
            foreach (var name in NewThemes)
            {
                var path = Path.Combine(MusicDir, name + ".wav");
                var (rate, ch, bits, x) = CreatureSoundTests.ReadWav(path);
                Assert.That((rate, ch, bits), Is.EqualTo((22050, 2, 16)), name);
                double secs = x.Length / (double)ch / rate;
                Assert.That(secs, Is.InRange(30.0, 45.0), $"{name}: loop length (short, to keep Assets/Audio small)");
                float peak = 0f;
                foreach (var v in x) { Assert.That(float.IsNaN(v), Is.False, name); peak = Math.Max(peak, Math.Abs(v)); }
                Assert.That(peak, Is.LessThan(0.9f), $"{name}: no clipping (true peak <= -1 dBTP when written)");
                int last = x.Length - ch;
                for (int c = 0; c < ch; c++)
                    Assert.That(Math.Abs(x[last + c] - x[c]), Is.LessThan(0.03f), $"{name}: loop seam, channel {c}");
                var meta = File.ReadAllText(path + ".meta");
                StringAssert.Contains("compressionFormat: 1", meta, $"{name}: Vorbis");
                StringAssert.Contains("quality: 0.7", meta, $"{name}: Vorbis quality");
            }
        }
    }
}
