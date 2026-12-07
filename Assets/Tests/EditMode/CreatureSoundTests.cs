using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The newest creatures' own sounds (tools/audio/synth/gen_criaturas.py): every clip name the data json
    /// wires for the root bat, escoria, centinela, Serpiente de cristal, El Capataz, cangrejo and medusa exists as a WAV in
    /// Assets/Audio/Sfx, is no longer a borrowed sound, and each new WAV is a sane one-shot (44.1 kHz mono 16-bit,
    /// 0.3-6 s, sample peak at or below -1 dBFS, RMS within the existing set's range). Nobody listened to them: these are
    /// the objective checks.</summary>
    public sealed class CreatureSoundTests
    {
        static string DataDir => Path.Combine(Application.dataPath, "Nucleo", "Data");
        static string SfxDir => Path.Combine(Application.dataPath, "Audio", "Sfx");

        static readonly string[] Borrowed = { "tell_polilla", "tell_brote", "tell_escarabajo", "punch_swing", "land_heavy", "crystal_fall", "deep_reject" };

        static Dictionary<string, string> Wired()
        {
            var cat = EnemyCatalog.FromJson(File.ReadAllText(Path.Combine(DataDir, "enemigos.json")));
            var s = SerpentConfig.FromJson(File.ReadAllText(Path.Combine(DataDir, "serpiente.json")));
            var f = ForemanConfig.FromJson(File.ReadAllText(Path.Combine(DataDir, "capataz.json")));
            return new Dictionary<string, string>
            {
                ["murcielago.telegraph"] = cat.murcielago.telegraphSound, ["murcielago.attack"] = cat.murcielago.attackSound,
                ["escoria.telegraph"] = cat.escoria.telegraphSound, ["escoria.attack"] = cat.escoria.attackSound,
                ["escoria.land"] = cat.escoria.landSound, ["escoria.ember"] = cat.escoria.emberSound,
                ["centinela.telegraph"] = cat.centinela.telegraphSound, ["centinela.attack"] = cat.centinela.attackSound,
                ["centinela.deflect"] = cat.centinela.deflectSound, ["centinela.turn"] = cat.centinela.turnSound,
                ["serpiente.tell"] = s.tellSound, ["serpiente.dive"] = s.diveSound, ["serpiente.sweep"] = s.sweepSound,
                ["serpiente.spit"] = s.spitSound, ["serpiente.crossTell"] = s.crossTellSound, ["serpiente.cross"] = s.crossSound,
                ["capataz.raise"] = f.raiseSound, ["capataz.scrape"] = f.scrapeSound, ["capataz.slam"] = f.slamSound,
                ["capataz.shock"] = f.shockSound, ["capataz.slagWarn"] = f.slagWarnSound, ["capataz.slagLand"] = f.slagLandSound,
                ["capataz.cool"] = f.coolSound,
                // lake crab and medusa (tools/audio/synth/gen_agua_sfx.py)
                ["cangrejo.telegraph"] = cat.cangrejo.telegraphSound, ["cangrejo.attack"] = cat.cangrejo.attackSound,
                ["cangrejo.deflect"] = cat.cangrejo.deflectSound, ["cangrejo.defeat"] = cat.cangrejo.defeatSound,
                ["medusa.telegraph"] = cat.medusa.telegraphSound, ["medusa.attack"] = cat.medusa.attackSound,
                ["medusa.defeat"] = cat.medusa.defeatSound,
            };
        }

        [Test]
        public void EveryWiredSound_IsAnOwnClipThatExists()
        {
            foreach (var kv in Wired())
            {
                Assert.That(kv.Value, Is.Not.Null.And.Not.Empty, kv.Key);
                Assert.That(File.Exists(Path.Combine(SfxDir, kv.Value + ".wav")), Is.True, $"{kv.Key}: {kv.Value}.wav missing");
                Assert.That(Array.IndexOf(Borrowed, kv.Value), Is.EqualTo(-1), $"{kv.Key} still borrows {kv.Value}");
            }
        }

        internal static (int rate, int channels, int bits, float[] x) ReadWav(string path)
        {
            var b = File.ReadAllBytes(path);
            Assert.That(System.Text.Encoding.ASCII.GetString(b, 0, 4), Is.EqualTo("RIFF"), path);
            int pos = 12, rate = 0, ch = 0, bits = 0;
            while (pos + 8 <= b.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, pos, 4);
                int size = BitConverter.ToInt32(b, pos + 4);
                if (id == "fmt ") { ch = BitConverter.ToInt16(b, pos + 10); rate = BitConverter.ToInt32(b, pos + 12); bits = BitConverter.ToInt16(b, pos + 22); }
                if (id == "data")
                {
                    int n = Math.Min(size, b.Length - pos - 8) / 2;
                    var x = new float[n];
                    for (int i = 0; i < n; i++) x[i] = BitConverter.ToInt16(b, pos + 8 + 2 * i) / 32768f;
                    return (rate, ch, bits, x);
                }
                pos += 8 + size + (size & 1);
            }
            Assert.Fail($"{path}: no data chunk");
            return default;
        }

        internal static (float peakDb, float rmsDb) Levels(float[] x)
        {
            float peak = 0f;
            foreach (var v in x) peak = Mathf.Max(peak, Mathf.Abs(v));
            int a = 0, z = x.Length - 1;
            while (a < z && Mathf.Abs(x[a]) < peak * 0.01f) a++;
            while (z > a && Mathf.Abs(x[z]) < peak * 0.01f) z--;
            double sum = 0; for (int i = a; i <= z; i++) sum += x[i] * x[i];
            float rms = (float)Math.Sqrt(sum / Math.Max(1, z - a + 1));
            return (20f * Mathf.Log10(peak + 1e-9f), 20f * Mathf.Log10(rms + 1e-9f));
        }

        [Test]
        public void EveryNewClip_IsASaneOneShot()
        {
            // the RMS range of the sounds that existed before (bounds of the reference set, tools/audio/synth/analyse_sfx.py)
            const float rmsLo = -36f, rmsHi = -8f;
            var seen = new HashSet<string>();
            foreach (var name in Wired().Values)
            {
                if (!seen.Add(name) || name == "ram") continue;
                var (rate, ch, bits, x) = ReadWav(Path.Combine(SfxDir, name + ".wav"));
                Assert.That((rate, ch, bits), Is.EqualTo((44100, 1, 16)), name);
                float dur = x.Length / (float)rate;
                Assert.That(dur, Is.InRange(0.3f, 6f), name + " duration");
                var (peak, rms) = Levels(x);
                Assert.That(peak, Is.LessThanOrEqualTo(-0.99f), name + " peak dBFS");
                Assert.That(rms, Is.InRange(rmsLo, rmsHi), name + " RMS dBFS");
                foreach (var v in x) if (float.IsNaN(v)) Assert.Fail(name + " NaN");
            }
        }
    }
}
