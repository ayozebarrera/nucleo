using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Nucleo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests.EditMode
{
    /// <summary>
    /// Each material keeps its own rhythm (pulsos-propios, audit row 16): no two families share one function, every
    /// instance runs at its own rate, each family has the trait it is rooted in (a flame gutters and flares, a crystal
    /// glints rarely, a resting breath pauses, a hover drops faster than it rises, a heart beats twice), and nothing is
    /// left on the round stepped lamp glow (NucleoLight mode 7).
    /// </summary>
    public class PulsesTests
    {
        static ZoneLightFile File() => ZoneLight.Load();

        const float Rate = 30f, Seconds = 40f;

        static float[] Curve(string rhythm, PulseDef def, Vector2 inst)
        {
            int n = Mathf.RoundToInt(Rate * Seconds);
            var c = new float[n];
            for (int i = 0; i < n; i++) c[i] = Pulses.Sample(rhythm, i / Rate, inst, def);
            return c;
        }

        static float Correlation(float[] a, float[] b)
        {
            int n = Mathf.Min(a.Length, b.Length);
            double ma = 0, mb = 0;
            for (int i = 0; i < n; i++) { ma += a[i]; mb += b[i]; }
            ma /= n; mb /= n;
            double sab = 0, saa = 0, sbb = 0;
            for (int i = 0; i < n; i++) { double x = a[i] - ma, y = b[i] - mb; sab += x * y; saa += x * x; sbb += y * y; }
            if (saa < 1e-9 || sbb < 1e-9) return saa < 1e-9 && sbb < 1e-9 ? 1f : 0f;
            return (float)(sab / System.Math.Sqrt(saa * sbb));
        }

        // a def of the family with the data's numbers where one of that family exists, at a shared period: the
        // comparison is of the functions, not of their tempo
        static PulseDef Of(string rhythm)
        {
            var f = File();
            PulseDef src = null;
            foreach (var e in f.emitters) if (e.rhythm == rhythm) { src = e; break; }
            if (src == null) foreach (var p in f.pulses) if (p.rhythm == rhythm) { src = p; break; }
            var d = new PulseDef { kind = rhythm, rhythm = rhythm, period = 1.5f, periodSpread = 0f, depth = 0.3f, dipSteps = 3f };
            if (src != null) { d.shape = src.shape; d.dipSteps = Mathf.Max(2f, src.dipSteps); }
            return d;
        }

        [Test]
        public void NoTwoFamilies_ShareOneRhythmFunction()
        {
            var fams = new List<string>();
            foreach (var r in Pulses.Families) if (r != "steady" && r != "beat") fams.Add(r); // steady is flat; beat follows the giant's heart (GPU)
            var curves = new Dictionary<string, float[]>();
            var inst = new Vector2(1.5f, 0.3f);
            foreach (var r in fams) curves[r] = Curve(r, Of(r), inst);
            for (int i = 0; i < fams.Count; i++)
                for (int j = i + 1; j < fams.Count; j++)
                {
                    float c = Correlation(curves[fams[i]], curves[fams[j]]);
                    Assert.That(Mathf.Abs(c), Is.LessThan(0.85f), $"{fams[i]} and {fams[j]} move alike (r = {c:0.00})");
                }
        }

        [Test]
        public void Materials_GetTheFamilyOfWhatTheyAre()
        {
            var f = File();
            string R(string k) => f.EmitterFor(k)?.rhythm;
            foreach (var k in new[] { "lamp", "fire", "flame", "brazier", "kiln", "door" }) Assert.That(R(k), Is.EqualTo("flame"), k);
            Assert.That(R("crystal"), Is.EqualTo("crystal"));
            Assert.That(R("algae"), Is.EqualTo("current"), "algae ride the water current");
            Assert.That(R("jelly"), Is.EqualTo("current"));
            Assert.That(R("relic"), Is.EqualTo("hover"));
            Assert.That(R("camp"), Is.EqualTo("rest"));
            Assert.That(R("barrier"), Is.EqualTo("crawl"));
            Assert.That(R("underglow"), Is.EqualTo("beat"));
            Assert.That(f.PulseFor("rest").rhythm, Is.EqualTo("rest"), "the rest altar");
            Assert.That(f.PulseFor("core").rhythm, Is.EqualTo("heart"), "the golem's core");
            Assert.That(f.PulseFor("relicBob").rhythm, Is.EqualTo("hover"));
            Assert.That(f.PulseFor("orb").rhythm, Is.EqualTo("hover"));
            Assert.That(f.PulseFor("node").rhythm, Is.EqualTo("throb"));
            foreach (var p in f.pulses) Assert.That(Pulses.Families, Does.Contain(p.rhythm), p.kind);
        }

        [Test]
        public void EveryInstance_RunsAtItsOwnRate_NotJustAnOffset()
        {
            var f = File();
            foreach (var k in new[] { "lamp", "crystal", "algae", "relic", "camp", "barrier" })
            {
                var def = f.EmitterFor(k);
                Assert.That(def.periodSpread, Is.GreaterThan(0.1f), k + ": instances stray from the period");
                var periods = new HashSet<int>();
                var phases = new HashSet<int>();
                for (int i = 0; i < 8; i++)
                {
                    var r = Pulses.Instance(new Vector3(3f + i * 3.7f, 2f + (i % 3) * 1.3f, 1f), def);
                    periods.Add(Mathf.RoundToInt(r.x * 100f));
                    phases.Add(Mathf.RoundToInt(r.y * 20f));
                }
                Assert.That(periods.Count, Is.GreaterThanOrEqualTo(6), k + ": own rates");
                Assert.That(phases.Count, Is.GreaterThanOrEqualTo(4), k + ": own phases");
            }
            // two lamps side by side drift apart: in step at one moment, out of step later
            var lamp = f.EmitterFor("lamp");
            var a = Pulses.Instance(new Vector3(4f, 2f, 1f), lamp);
            var b = Pulses.Instance(new Vector3(9f, 2f, 1f), lamp);
            Assert.That(Mathf.Abs(a.x - b.x), Is.GreaterThan(0.01f));
        }

        [Test]
        public void AFlame_GuttersAndFlares()
        {
            var d = File().EmitterFor("brazier");
            var inst = new Vector2(d.period, 0.21f);
            float lo = 9f, hi = -9f;
            for (int i = 0; i < 6000; i++) { float k = Pulses.Flame(i / 30f, inst, d); lo = Mathf.Min(lo, k); hi = Mathf.Max(hi, k); }
            Assert.That(lo, Is.LessThan(1f - d.depth - 0.5f * Pulses.S(d, 1, 0f)), "a gust gutters it below its flicker");
            Assert.That(hi, Is.GreaterThan(1f), "a burst flares it");
            Assert.That(hi - lo, Is.LessThan(0.75f), "subtle");
        }

        [Test]
        public void ACrystal_GlintsRarely_AndTheGlintTravels()
        {
            var d = File().EmitterFor("crystal");
            var inst = new Vector2(d.period, 0.4f);
            int on = 0, n = 6000; float first = float.NaN, last = float.NaN; bool run = false, done = false;
            for (int i = 0; i < n; i++)
            {
                var g = Pulses.Glint(i / 30f, inst, d);
                if (g.y <= 0f) { if (run) done = true; continue; }
                on++;
                if (i == 0) continue; // a glint already running at t 0 is not watched from its start
                if (!done) { if (!run) first = g.x; run = true; last = g.x; }
            }
            float share = on / (float)n;
            Assert.That(share, Is.GreaterThan(0f), "it glints");
            Assert.That(share, Is.LessThan(0.2f), "rarely");
            Assert.That(last, Is.GreaterThan(first), "the glint moves along the edge");
        }

        [Test]
        public void TheRestAltar_PausesBetweenBreaths()
        {
            var d = File().PulseFor("rest");
            var inst = new Vector2(d.period, 0f);
            int still = 0, n = 3000;
            for (int i = 0; i < n; i++) if (Pulses.Rest(i / 30f, inst, d) <= 0.001f) still++;
            Assert.That(still / (float)n, Is.InRange(0.15f, 0.5f), "a pause after each breath, not a sine");
        }

        [Test]
        public void ARelic_RisesSlowly_DropsWithWeight_AndSettles()
        {
            var d = File().PulseFor("relicBob");
            float rise = 0f, fall = 0f, under = 0f, prev = Pulses.HoverLift(0f, d);
            for (int i = 1; i <= 1000; i++)
            {
                float y = Pulses.HoverLift(i / 1000f, d), dy = y - prev;
                if (dy > 0f) rise += 1f; else fall += 1f;
                under = Mathf.Min(under, y);
                prev = y;
            }
            Assert.That(rise, Is.GreaterThan(fall * 0.9f), "it takes its time going up");
            Assert.That(under, Is.LessThan(-0.01f), "it overshoots and settles at the bottom");
            Assert.That(d.depth, Is.InRange(0.03f, 0.15f), "a small bob (m)");
        }

        [Test]
        public void TheCore_BeatsTwice_ThenRests()
        {
            var d = File().PulseFor("core");
            var inst = new Vector2(1.2f, 0f);
            int peaks = 0; float a = 0f, b = Pulses.Heart(0f, inst, d);
            for (int i = 1; i < 1200; i++)
            {
                float c = Pulses.Heart(i * 0.001f, inst, d);
                if (b > a && b >= c && b > 0.3f) peaks++;
                a = b; b = c;
            }
            Assert.That(peaks, Is.EqualTo(2), "lub-dub");
        }

        [Test]
        public void ADriftingStrand_FollowsTheCurrent()
        {
            var d = File().EmitterFor("algae");
            var inst = new Vector2(d.period, 0.5f);
            var o = new Vector3(5f, 4f, 2f);
            var light = new float[900]; var wave = new float[900];
            for (int i = 0; i < 900; i++) { float t = i / 30f; light[i] = Pulses.Current(t, inst, d, o, 0.6f); wave[i] = Pulses.CurrentWave(t, o, 0.6f); }
            Assert.That(Correlation(light, wave), Is.GreaterThan(0.5f), "its light rides the wave it sways in");
        }

        [Test]
        public void NothingLeft_OnTheRoundStepGlow()
        {
            // mode 7 (NucleoLight's round lamp glow in three rings) has no users: every emitter grows its light from its
            // own shape (mode 13). Allowed users, if one ever must stay, are listed here by file.
            var allowed = new HashSet<string>();
            var setMode = new Regex(@"""_Mote""\s*,\s*7(\.0)?f?\s*\)");
            var glowDefault = new Regex(@"float\s+mode\s*=\s*7f");
            var glowCall = new Regex(@"\.Glow\(room,[^;]*,\s*7f\)");
            var found = new List<string>();
            foreach (var path in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo"), "*.cs", SearchOption.AllDirectories))
            {
                var text = System.IO.File.ReadAllText(path);
                if ((setMode.IsMatch(text) || glowDefault.IsMatch(text) || glowCall.IsMatch(text)) && !allowed.Contains(Path.GetFileName(path)))
                    found.Add(Path.GetFileName(path));
            }
            Assert.That(found, Is.Empty, "mode-7 round glow still used by: " + string.Join(", ", found));
        }
    }
}
