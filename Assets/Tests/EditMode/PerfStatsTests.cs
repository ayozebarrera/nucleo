using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Aggregation of the performance mode (-nucleoPerf, tools/qa/rendimiento.sh): average fps, 1 % low, spikes.</summary>
    public class PerfStatsTests
    {
        static PerfFrame F(string label, float since, float ms, long gc = 0, int dc = 10) =>
            new PerfFrame { label = label, sinceStart = since, ms = ms, mainMs = ms / 2f, gcBytes = gc, drawCalls = dc, batches = dc, setPass = dc / 2, triangles = 1000, usedBytes = 100L << 20 };

        [Test]
        public void AvgFps_IsFramesOverTotalTime()
        {
            Assert.That(PerfStats.AvgFps(new List<float> { 10f, 10f, 10f, 10f }), Is.EqualTo(100f).Within(1e-3f));
            // not the mean of per-frame fps: one 30 ms frame and one 10 ms frame are 50 fps, not 66.7
            Assert.That(PerfStats.AvgFps(new List<float> { 30f, 10f }), Is.EqualTo(50f).Within(1e-3f));
        }

        [Test]
        public void Low1Fps_AveragesTheSlowestOnePercent()
        {
            var ms = new List<float>();
            for (int i = 0; i < 198; i++) ms.Add(5f);
            ms.Add(20f); ms.Add(30f); // 200 frames: the slowest 1 % is 2 frames, mean 25 ms
            Assert.That(PerfStats.Low1Fps(ms), Is.EqualTo(40f).Within(1e-3f));
        }

        [Test]
        public void Low1Fps_UsesAtLeastOneFrame()
        {
            Assert.That(PerfStats.Low1Fps(new List<float> { 4f, 8f, 5f }), Is.EqualTo(125f).Within(1e-3f));
            Assert.That(PerfStats.Low1Fps(new List<float>()), Is.EqualTo(0f));
        }

        [Test]
        public void Summarize_SplitsBySection_InOrder_AndLeavesWarmupOut()
        {
            var frames = new List<PerfFrame>
            {
                F("G1", 0.0f, 50f), F("G1", 0.5f, 40f), F("G1", 1.0f, 10f, gc: 100), F("G1", 1.1f, 20f, gc: 0),
                F("G2", 0.0f, 80f), F("G2", 1.0f, 5f),
            };
            var s = PerfStats.Summarize(frames, 0.75f);
            Assert.That(s.Count, Is.EqualTo(2));
            Assert.That(s[0].label, Is.EqualTo("G1"));
            Assert.That(s[0].frames, Is.EqualTo(2));
            Assert.That(s[0].warmupMaxMs, Is.EqualTo(50f));
            Assert.That(s[0].maxMs, Is.EqualTo(20f));
            Assert.That(s[0].spikes, Is.EqualTo(1)); // 20 ms is over 16.67
            Assert.That(s[0].avgFps, Is.EqualTo(2000f / 30f).Within(1e-2f));
            Assert.That(s[0].avgGcBytes, Is.EqualTo(50f).Within(1e-3f));
            Assert.That(s[0].gcFrameShare, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(s[1].label, Is.EqualTo("G2"));
            Assert.That(s[1].warmupMaxMs, Is.EqualTo(80f));
            Assert.That(s[1].spikes, Is.EqualTo(0));
        }

        [Test]
        public void Summarize_UnmeasuredCounters_StayMinusOne()
        {
            var f = new PerfFrame { label = "B1", sinceStart = 2f, ms = 4f, mainMs = -1f, gcBytes = -1, drawCalls = -1, batches = -1, setPass = -1, triangles = -1, usedBytes = -1 };
            var s = PerfStats.Summarize(new List<PerfFrame> { f })[0];
            Assert.That(s.avgMainMs, Is.EqualTo(-1f));
            Assert.That(s.avgGcBytes, Is.EqualTo(-1f));
            Assert.That(s.avgDrawCalls, Is.EqualTo(-1f));
            Assert.That(s.memStart, Is.EqualTo(-1));
            StringAssert.StartsWith("B1,1,250.0,250.0,", PerfStats.CsvRow(s));
        }
    }

    /// <summary>The cached hex parse (NucleoPalette.Hex): the same colour as a fresh parse, every time.</summary>
    public class HexCacheTests
    {
        [Test]
        public void Hex_Cached_EqualsAFreshParse()
        {
            UnityEngine.ColorUtility.TryParseHtmlString("#5fb3a3", out var want);
            Assert.That(Nucleo.Rendering.NucleoPalette.Hex("5fb3a3"), Is.EqualTo(want));
            Assert.That(Nucleo.Rendering.NucleoPalette.Hex("5fb3a3"), Is.EqualTo(want)); // second call: from the cache
            Assert.That(Nucleo.World.PixelUi.Hex("5fb3a3"), Is.EqualTo(want));
            Assert.That(Nucleo.Rendering.ZoneLight.Lin("5fb3a3"), Is.EqualTo((UnityEngine.Vector4)want.linear));
        }

        [Test]
        public void Hex_NullOrBad_GivesTheParseFailureColour()
        {
            UnityEngine.ColorUtility.TryParseHtmlString("#zz", out var bad);
            Assert.That(Nucleo.Rendering.NucleoPalette.Hex("zz"), Is.EqualTo(bad));
            Assert.That(Nucleo.Rendering.NucleoPalette.Hex(null), Is.EqualTo(bad));
        }
    }
}
