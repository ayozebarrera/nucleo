using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Rendering;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The night sky (cielo, audit 2026-12-05 row 10): no disc-and-halo moon left, clouds that are not
    /// ellipses, the P2 moon clear of the towers, stars out of step, and every sky colour on the palette.</summary>
    public sealed class NightSkyTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);
        static BiomeDef Biome(string id) => JsonUtility.FromJson<BiomeDef>(File.ReadAllText(DataPath($"Biomes/{id}.json")));
        static readonly string[] SkyBiomes = { "pueblo", "cornisa" };

        [Test]
        public void Moon_NoDiscAndHaloModeLeft()
        {
            Assert.That(NightSky.MoonMode, Is.Not.EqualTo(6f), "the moon must not use the old disc-and-halo mode 6");
            string shader = File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Shaders/NucleoLight.shader"));
            Assert.That(shader, Does.Not.Contain("_HaloInner"), "the round halo's colours are still in NucleoLight");
            Assert.That(shader, Does.Not.Contain("_Mote > 5.5"), "NucleoLight still has the mode 6 moon branch");
            Assert.That(shader, Does.Not.Contain("Bayer4(i.positionCS.xy), saturate((0.42"), "the dithered halo is back");
            foreach (var b in SkyBiomes)
                Assert.That(File.ReadAllText(DataPath($"Biomes/{b}.json")), Does.Not.Contain("\"moonHalo\""), $"{b}: moonHalo is gone");
        }

        static (int x0, int x1, int y0, int y1, int n) Bounds(byte[,] c)
        {
            int x0 = int.MaxValue, x1 = -1, y0 = int.MaxValue, y1 = -1, n = 0;
            for (int x = 0; x < c.GetLength(0); x++)
                for (int y = 0; y < c.GetLength(1); y++)
                    if (c[x, y] != NightSky.Empty) { n++; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            return (x0, x1, y0, y1, n);
        }

        /// <summary>Overlap (intersection over union) of the filled cells with the ellipse inscribed in their box:
        /// a lens or an ellipse scores near 1.</summary>
        static float EllipseIoU(byte[,] c)
        {
            var b = Bounds(c);
            float cx = (b.x0 + b.x1 + 1) * 0.5f, cy = (b.y0 + b.y1 + 1) * 0.5f, rx = (b.x1 - b.x0 + 1) * 0.5f, ry = (b.y1 - b.y0 + 1) * 0.5f;
            int inter = 0, uni = 0;
            for (int x = b.x0; x <= b.x1; x++)
                for (int y = b.y0; y <= b.y1; y++)
                {
                    float qx = (x + 0.5f - cx) / rx, qy = (y + 0.5f - cy) / ry;
                    bool e = qx * qx + qy * qy <= 1f, f = c[x, y] != NightSky.Empty;
                    if (e && f) inter++;
                    if (e || f) uni++;
                }
            return uni == 0 ? 1f : (float)inter / uni;
        }

        [Test]
        public void Clouds_AreNotEllipses_AndHaveFlatBaseLobedTopAndAsymmetry()
        {
            for (int s = 1; s <= 24; s++)
            {
                int side = s % 2 == 0 ? 1 : -1;
                var c = NightSky.CloudCells(s * 7919, 56, 10, side);
                var b = Bounds(c);
                Assert.That(b.n, Is.GreaterThan(150), $"seed {s}: too few cells");
                Assert.That(EllipseIoU(c), Is.LessThan(0.8f), $"seed {s}: the group reads as an ellipse");
                // flat base: the second row is about as wide as the widest row (a lens tapers to a point)
                int Row(int y) { int n = 0; for (int x = 0; x < c.GetLength(0); x++) if (c[x, y] != NightSky.Empty) n++; return n; }
                int widest = 0; for (int y = b.y0; y <= b.y1; y++) widest = Mathf.Max(widest, Row(y));
                Assert.That(Row(1), Is.GreaterThan(widest * 0.55f), $"seed {s}: no flat base");
                // a top of several lobes: the smoothed top profile has at least two peaks
                var top = new float[c.GetLength(0)];
                for (int x = 0; x < top.Length; x++) for (int y = c.GetLength(1) - 1; y >= 0; y--) if (c[x, y] != NightSky.Empty) { top[x] = y; break; }
                var sm = new float[top.Length];
                for (int x = 0; x < top.Length; x++) { float a = 0; int k = 0; for (int d = -2; d <= 2; d++) if (x + d >= 0 && x + d < top.Length) { a += top[x + d]; k++; } sm[x] = a / k; }
                // peaks that stand at least a cell above the dip toward any higher ground (prominence)
                int peaks = 0;
                for (int x = 1; x < sm.Length - 1; x++)
                {
                    if (!(sm[x] >= sm[x - 1] && sm[x] > sm[x + 1]) || sm[x] < 1f) continue;
                    float lmin = sm[x], rmin = sm[x];
                    for (int l = x - 1; l >= 0 && sm[l] <= sm[x]; l--) lmin = Mathf.Min(lmin, sm[l]);
                    for (int r = x + 1; r < sm.Length && sm[r] <= sm[x]; r++) rmin = Mathf.Min(rmin, sm[r]);
                    if (sm[x] - Mathf.Max(lmin, rmin) >= 1f) peaks++;
                }
                Assert.That(peaks, Is.GreaterThanOrEqualTo(2), $"seed {s}: the top is one smooth dome");
                // not mirror-symmetric
                int same = 0, any = 0;
                for (int x = b.x0; x <= b.x1; x++)
                    for (int y = b.y0; y <= b.y1; y++)
                    {
                        bool f = c[x, y] != NightSky.Empty, m = c[b.x1 - (x - b.x0), y] != NightSky.Empty;
                        if (f && m) same++;
                        if (f || m) any++;
                    }
                Assert.That((float)same / any, Is.LessThan(0.85f), $"seed {s}: the group is symmetric");
            }
        }

        [Test]
        public void Clouds_LitOnTheMoonSide()
        {
            var c = NightSky.CloudCells(4242, 56, 10, 1);
            var b = Bounds(c);
            int litRight = 0, litLeft = 0, mid = (b.x0 + b.x1) / 2;
            for (int x = b.x0; x <= b.x1; x++)
                for (int y = b.y0; y <= b.y1; y++)
                    if (c[x, y] == NightSky.Lit) { if (x > mid) litRight++; else litLeft++; }
            Assert.That(litRight, Is.GreaterThan(litLeft), "the moon is to the right: the right side should catch more light");
            Assert.That(c.Cast<byte>().Count(v => v == NightSky.Shade), Is.GreaterThan(0), "no shaded underside");
        }

        [Test]
        public void Clouds_DifferBetweenThePuebloAndTheCornisa()
        {
            var p = Biome("pueblo").nightSky.CloudsFor("calles");
            var k = Biome("cornisa").nightSky.CloudsFor("risco");
            Assert.That(p, Is.Not.Null); Assert.That(k, Is.Not.Null);
            Assert.That(p.salt, Is.Not.EqualTo(k.salt), "same shapes in both zones");
            Assert.That(p.yFrom, Is.Not.EqualTo(k.yFrom).Within(0.01f), "same band in both zones");
            var a = NightSky.CloudCells(1000 + p.salt, 56, 10, 1);
            var b = NightSky.CloudCells(1000 + k.salt, 56, 10, 1);
            int diff = 0;
            for (int x = 0; x < a.GetLength(0); x++) for (int y = 0; y < a.GetLength(1); y++) if ((a[x, y] == 0) != (b[x, y] == 0)) diff++;
            Assert.That(diff, Is.GreaterThan(60), "two seeds gave the same shape");
        }

        [Test]
        public void Moon_InP2_ClearsTheTowers()
        {
            var bio = Biome("pueblo");
            var spot = bio.nightSky.MoonFor("calles");
            Assert.That(spot, Is.Not.Null, "P2 (calles) needs its own moon spot");
            var towers = bio.landmarks.Where(l => l.scene == "calles").Select(l => (l.x, l.height * 0.25f, l.z)).ToList();
            Assert.That(towers.Count, Is.GreaterThanOrEqualTo(2));
            float r = bio.nightSky.moonRadius * 1.6f; // disc plus its near glow
            const float roomW = 78f, camHalf = 13f;
            Assert.That(NightSky.MoonClear(spot.x, r, 16.44f, towers, camHalf, roomW - camHalf), Is.True, "the moon sits on a tower for some camera x");
            Assert.That(NightSky.MoonClear(43f, r, 16.44f, towers, camHalf, roomW - camHalf), Is.False, "the check would not catch the old spot over the bell tower");
            var p3 = bio.nightSky.MoonFor("borde");
            var t3 = bio.landmarks.Where(l => l.scene == "borde").Select(l => (l.x, l.height * 0.25f, l.z)).ToList();
            Assert.That(NightSky.MoonClear(p3.x, r, 16.44f, t3, camHalf, 40f - camHalf), Is.True, "P3's moon sits on a tower");
        }

        [Test]
        public void Stars_TwinkleOutOfStep()
        {
            var rates = new List<float>(); var phases = new List<float>();
            for (int i = 0; i < 40; i++) { float s = (i * 0.618034f) % 1f; rates.Add(NightSky.TwinkleRate(s, 0.5f, 1.9f)); phases.Add(NightSky.TwinklePhase(s)); }
            float mean = rates.Average(), sd = Mathf.Sqrt(rates.Select(v => (v - mean) * (v - mean)).Average());
            Assert.That(sd, Is.GreaterThan(0.25f), "the stars' rates are nearly the same: they blink in sync");
            Assert.That(rates.Distinct().Count(), Is.GreaterThan(35));
            Assert.That(phases.Max() - phases.Min(), Is.GreaterThan(4f), "the stars share a phase");
        }

        [Test]
        public void SkyColours_AreOnThePalette()
        {
            var all = new HashSet<string>(NucleoPalette.All());
            foreach (var id in SkyBiomes)
            {
                var b = Biome(id);
                var pal = new HashSet<string>(all.Concat(b.backPalette));
                var n = b.nightSky;
                foreach (var h in n.moonColors.Concat(n.cloudColors).Concat(n.starColors))
                    Assert.That(pal.Contains(h), Is.True, $"{id}: sky colour {h} is off the palette (the composite would snap it)");
                Assert.That(n.moonColors.Length, Is.EqualTo(4)); Assert.That(n.cloudColors.Length, Is.EqualTo(3)); Assert.That(n.starColors.Length, Is.EqualTo(2));
            }
        }
    }
}
