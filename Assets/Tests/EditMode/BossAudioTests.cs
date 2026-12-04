using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Boss audio (production/qa/evidence/audio-jefes): the boss-fight music logic (<see cref="BossMusicTracker"/>,
    /// <see cref="AudioMix.BossMusicFor"/> with La Sombra's third phase), the shipped audio-mix.json table (every boss
    /// room has its own themes, every theme exists and the phases of one boss have the same length, so the switch at
    /// the same position lands on the beat), and the own sounds of El Ultimo Centinela, El Ahogado, La Sombra, the
    /// anguila and the draco (tools/audio/synth/gen_jefes_sfx.py): wired, existing, not borrowed, sane one-shots.</summary>
    public sealed class BossAudioTests
    {
        static string DataDir => Path.Combine(Application.dataPath, "Nucleo", "Data");
        static string SfxDir => Path.Combine(Application.dataPath, "Audio", "Sfx");
        static string MusicDir => Path.Combine(Application.dataPath, "Audio", "Music");

        const string Json = "{\"defaultZoneMusic\":\"dflt\",\"fallbackBossMusic\":\"fb\"," +
            "\"zoneMusic\":[{\"zone\":\"nucleo\",\"music\":\"theme_n\"}]," +
            "\"bossMusic\":[{\"room\":\"N2\",\"phase1\":\"s_1\",\"phase2\":\"s_2\",\"phase2At\":1,\"phase3\":\"s_3\",\"phase3At\":2}," +
            "{\"room\":\"R9\",\"phase1\":\"c_1\",\"phase2\":\"c_2\"},{\"room\":\"X1\",\"phase1\":\"x_1\",\"phase2\":\"x_2\",\"phase3\":\"x_3\",\"phase3At\":1}]}";

        [Test]
        public void BossMusicFor_Phase3_FromPhase3At_NeverBeforePhase2()
        {
            var m = AudioMix.FromJson(Json);
            Assert.That(m.BossMusicFor("N2", 0), Is.EqualTo("s_1"));
            Assert.That(m.BossMusicFor("N2", 1), Is.EqualTo("s_2"));
            Assert.That(m.BossMusicFor("N2", 2), Is.EqualTo("s_3"));
            Assert.That(m.BossMusicFor("N2", 5), Is.EqualTo("s_3"));
            Assert.That(m.BossMusicFor("R9", 2), Is.EqualTo("c_2"), "no phase3: phase 2 stays");
            Assert.That(m.BossMusicFor("X1", 1), Is.EqualTo("x_2"), "phase3At 1 would skip phase 2: it waits one phase");
            Assert.That(m.BossMusicFor("X1", 2), Is.EqualTo("x_3"));
        }

        [Test]
        public void Tracker_StartsOnPhase1_SwitchesOnlyWhenTheTrackChanges()
        {
            var t = new BossMusicTracker(AudioMix.FromJson(Json));
            Assert.That(t.Active, Is.False);
            Assert.That(t.Phase(1), Is.Null, "no fight, no switch");
            Assert.That(t.Start("R9"), Is.EqualTo("c_1"));
            Assert.That(t.Active, Is.True);
            Assert.That(t.Phase(0), Is.Null, "same phase");
            Assert.That(t.Phase(1), Is.EqualTo("c_2"));
            Assert.That(t.Phase(1), Is.Null, "asked again: nothing");
            Assert.That(t.Phase(2), Is.Null, "no phase 3 for R9: same track, no switch");
            Assert.That(t.Track, Is.EqualTo("c_2"));
        }

        [Test]
        public void Tracker_Sombra_GoesThroughThreePhases()
        {
            var t = new BossMusicTracker(AudioMix.FromJson(Json));
            Assert.That(t.Start("N2"), Is.EqualTo("s_1"));
            Assert.That(t.Phase(1), Is.EqualTo("s_2"));
            Assert.That(t.Phase(2), Is.EqualTo("s_3"));
        }

        [Test]
        public void Tracker_PhaseSkipped_JumpsStraightToItsTrack()
        {
            var t = new BossMusicTracker(AudioMix.FromJson(Json));
            t.Start("N2");
            Assert.That(t.Phase(2), Is.EqualTo("s_3"));
        }

        [Test]
        public void Tracker_RoomWithoutEntry_UsesTheFallback()
        {
            var t = new BossMusicTracker(AudioMix.FromJson(Json));
            Assert.That(t.Start("Z9"), Is.EqualTo("fb"));
            Assert.That(t.Phase(1), Is.Null);
        }

        [Test]
        public void Tracker_Victory_ReturnsTheZoneThemeAndEndsTheFight()
        {
            var t = new BossMusicTracker(AudioMix.FromJson(Json));
            t.Start("N2");
            t.Phase(1);
            Assert.That(t.Victory("nucleo", "biome_n"), Is.EqualTo("theme_n"));
            Assert.That(t.Active, Is.False);
            Assert.That(t.Track, Is.Null);
            Assert.That(t.Phase(2), Is.Null, "after the victory nothing switches");
            t.Start("R9");
            Assert.That(t.Victory("ruinas", "biome_r"), Is.EqualTo("biome_r"), "no zone entry: the biome's own theme");
        }

        [Test]
        public void Tracker_Reset_ForgetsTheFight_NextStartBeginsAtPhase1()
        {
            var t = new BossMusicTracker(AudioMix.FromJson(Json));
            t.Start("N2");
            t.Phase(2);
            t.Reset();
            Assert.That(t.Active, Is.False);
            Assert.That(t.Phase(1), Is.Null);
            Assert.That(t.Start("N2"), Is.EqualTo("s_1"));
            Assert.That(t.Phase(1), Is.EqualTo("s_2"));
        }

        static int WavFrames(string path)
        {
            var (_, ch, _, x) = CreatureSoundTests.ReadWav(path);
            return x.Length / Math.Max(1, ch);
        }

        [Test]
        public void ShippedTable_EveryBossRoomHasOwnThemes_ThatExist_WithPhasesOfEqualLength()
        {
            var mix = AudioMix.FromJson(File.ReadAllText(Path.Combine(DataDir, "audio-mix.json")));
            var bossRooms = new List<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(DataDir, "Zones"), "*.json"))
            {
                var zone = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f));
                if (zone?.rooms == null) continue;
                foreach (var r in zone.rooms) if (r != null && r.boss) bossRooms.Add(r.id);
            }
            Assert.That(bossRooms.Count, Is.GreaterThanOrEqualTo(7), "the seven bosses");
            var used = new HashSet<string>();
            foreach (var room in bossRooms)
            {
                var p1 = mix.BossMusicFor(room, 0);
                Assert.That(p1, Is.Not.Null.And.Not.Empty, $"{room}: no bossMusic entry");
                Assert.That(used.Add(p1), Is.True, $"{room}: {p1} is another boss's theme");
                int frames = WavFrames(Path.Combine(MusicDir, p1 + ".wav"));
                for (int ph = 1; ph <= 2; ph++)
                {
                    var t = mix.BossMusicFor(room, ph);
                    Assert.That(File.Exists(Path.Combine(MusicDir, t + ".wav")), Is.True, $"{room} phase {ph}: {t}.wav missing");
                    Assert.That(WavFrames(Path.Combine(MusicDir, t + ".wav")), Is.EqualTo(frames), $"{room}: {t} must match {p1} sample for sample");
                }
                Assert.That(mix.BossMusicFor(room, 1), Is.Not.EqualTo(p1), $"{room}: phase 2 has its own track");
            }
            Assert.That(mix.BossMusicFor("N2", 2), Is.EqualTo("boss_sombra_3"), "La Sombra's third phase");
        }

        static readonly string[] Borrowed =
        {
            "glyph_wake", "boss_shockwave", "tell_escarabajo", "tell_brote", "tell_polilla", "ram", "land_heavy", "boss_slam",
            "boss_rain_warning", "deep_reject", "resist", "punch_swing", "jump", "stomp_windup", "stomp_land", "charge_loop",
            "seed_spit", "crystal_fall", "splash", "tell_murcielago", "murcielago_swoop",
        };

        static Dictionary<string, string> Wired()
        {
            var w = WardenConfig.FromJson(File.ReadAllText(Path.Combine(DataDir, "centinela-jefe.json")));
            var d = DrownedConfig.FromJson(File.ReadAllText(Path.Combine(DataDir, "ahogado.json")));
            var s = ShadowConfig.FromJson(File.ReadAllText(Path.Combine(DataDir, "sombra.json")));
            var cat = EnemyCatalog.FromJson(File.ReadAllText(Path.Combine(DataDir, "enemigos.json")));
            var map = new Dictionary<string, string>
            {
                ["anguila.telegraph"] = cat.anguila.telegraphSound, ["anguila.attack"] = cat.anguila.attackSound,
                ["draco.telegraph"] = cat.draco.telegraphSound, ["draco.attack"] = cat.draco.attackSound,
            };
            void Add(string who, object cfg)
            {
                foreach (var f in cfg.GetType().GetFields())
                    if (f.FieldType == typeof(string) && f.Name.EndsWith("Sound", StringComparison.Ordinal))
                        map[who + "." + f.Name] = (string)f.GetValue(cfg);
            }
            Add("centinela-jefe", w); Add("ahogado", d); Add("sombra", s);
            return map;
        }

        [Test]
        public void EveryWiredBossSound_IsAnOwnClipThatExists()
        {
            var all = Wired();
            Assert.That(all.Count, Is.GreaterThanOrEqualTo(46));
            foreach (var kv in all)
            {
                Assert.That(kv.Value, Is.Not.Null.And.Not.Empty, kv.Key);
                Assert.That(File.Exists(Path.Combine(SfxDir, kv.Value + ".wav")), Is.True, $"{kv.Key}: {kv.Value}.wav missing");
                Assert.That(Array.IndexOf(Borrowed, kv.Value), Is.EqualTo(-1), $"{kv.Key} still borrows {kv.Value}");
            }
        }

        [Test]
        public void EveryNewBossClip_IsASaneOneShot()
        {
            const float rmsLo = -36f, rmsHi = -8f; // the existing set's RMS range (tools/audio/synth/analyse_sfx.py)
            foreach (var name in new HashSet<string>(Wired().Values))
            {
                var (rate, ch, bits, x) = CreatureSoundTests.ReadWav(Path.Combine(SfxDir, name + ".wav"));
                Assert.That((rate, ch, bits), Is.EqualTo((44100, 1, 16)), name);
                Assert.That(x.Length / (float)rate, Is.InRange(0.3f, 6f), name + " duration");
                var (peak, rms) = CreatureSoundTests.Levels(x);
                Assert.That(peak, Is.LessThanOrEqualTo(-0.99f), name + " peak dBFS");
                Assert.That(rms, Is.InRange(rmsLo, rmsHi), name + " RMS dBFS");
            }
        }
    }
}
