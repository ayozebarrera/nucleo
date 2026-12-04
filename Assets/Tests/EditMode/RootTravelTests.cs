using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Red de raíces, pulido (design/sistemas/red-raices.md; Story: raices-pulido): the trip's sink and rise curves
    /// (RootTravelAnim), where an altar sits on its room's block of the little world (WorldMap.RestPoint) and the shipped
    /// timing data.</summary>
    public sealed class RootTravelTests
    {
        static RootNetworkDef Def(float sink = 1.1f, float emerge = 1.2f, float fadeOut = 0.6f, float fadeIn = 0.7f) =>
            new() { sinkSeconds = sink, emergeSeconds = emerge, fadeOut = fadeOut, fadeIn = fadeIn };

        [Test]
        public void Sink_Start_StandingNoRootsNoFade()
        {
            var p = RootTravelAnim.SinkAt(Def(), 0f);
            Assert.That(p.depth, Is.EqualTo(0f));
            Assert.That(p.reach, Is.EqualTo(0f));
            Assert.That(p.fade, Is.EqualTo(0f));
        }

        [Test]
        public void Sink_End_UnderTheRockAndBlack()
        {
            var d = Def();
            var p = RootTravelAnim.SinkAt(d, RootTravelAnim.SinkLength(d));
            Assert.That(p.depth, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(p.fade, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(p.reach, Is.EqualTo(0f).Within(1e-4f), "the roots have gone down with the golem");
        }

        [Test]
        public void Sink_Length_FadeStartsBeforeTheSinkEnds()
        {
            var d = Def(sink: 1f, fadeOut: 0.6f);
            Assert.That(RootTravelAnim.SinkLength(d), Is.EqualTo(1f * RootTravelAnim.FadeStart + 0.6f).Within(1e-5f));
        }

        [Test]
        public void Sink_RootsFullyOutBeforeTheGolemIsHalfDown()
        {
            var d = Def(sink: 1f);
            var p = RootTravelAnim.SinkAt(d, 0.4f);
            Assert.That(p.reach, Is.EqualTo(1f));
            Assert.That(p.depth, Is.LessThan(0.5f));
        }

        [Test]
        public void Sink_DepthNeverRises()
        {
            var d = Def(); float last = 0f;
            for (float t = 0f; t <= RootTravelAnim.SinkLength(d); t += 1f / 60f)
            {
                float depth = RootTravelAnim.SinkAt(d, t).depth;
                Assert.That(depth, Is.GreaterThanOrEqualTo(last - 1e-6f), $"t={t}");
                last = depth;
            }
        }

        [Test]
        public void Emerge_Start_SunkAndBlack()
        {
            var p = RootTravelAnim.EmergeAt(Def(), 0f);
            Assert.That(p.depth, Is.EqualTo(1f));
            Assert.That(p.fade, Is.EqualTo(1f));
            Assert.That(p.reach, Is.EqualTo(0f));
        }

        [Test]
        public void Emerge_End_StandingNoRootsClear()
        {
            var d = Def();
            var p = RootTravelAnim.EmergeAt(d, RootTravelAnim.EmergeLength(d));
            Assert.That(p.depth, Is.EqualTo(0f));
            Assert.That(p.fade, Is.EqualTo(0f));
            Assert.That(p.reach, Is.EqualTo(0f));
        }

        [Test]
        public void Emerge_FadeClearsBeforeTheGolemIsOut()
        {
            var d = Def(emerge: 1.2f, fadeIn: 0.7f);
            var p = RootTravelAnim.EmergeAt(d, 0.7f);
            Assert.That(p.fade, Is.EqualTo(0f));
            Assert.That(p.depth, Is.GreaterThan(0f), "the rise is seen, not hidden by the black");
        }

        [Test]
        public void ZeroSeconds_NoDivisionByZero()
        {
            var d = Def(sink: 0f, emerge: 0f, fadeOut: 0f, fadeIn: 0f);
            var s = RootTravelAnim.SinkAt(d, RootTravelAnim.SinkLength(d));
            var e = RootTravelAnim.EmergeAt(d, RootTravelAnim.EmergeLength(d));
            Assert.That(float.IsNaN(s.depth) || float.IsNaN(e.depth), Is.False);
            Assert.That(s.depth, Is.EqualTo(1f));
            Assert.That(e.depth, Is.EqualTo(0f));
        }

        [Test]
        public void RestPoint_MiddleOfTheAltarCells()
        {
            var r = new RoomDef { id = "T", grid = new[] { "##########", "#........#", "#...SS...#", "##########" } };
            var p = WorldMap.RestPoint(r);
            Assert.That(p.HasValue, Is.True);
            Assert.That(p.Value.x, Is.EqualTo(5f / 10f).Within(1e-5f));
            Assert.That(p.Value.y, Is.EqualTo(2.5f / 4f).Within(1e-5f));
        }

        [Test]
        public void RestPoint_NoAltar_Null()
        {
            var r = new RoomDef { id = "T", grid = new[] { "####", "#..#", "####" } };
            Assert.That(WorldMap.RestPoint(r).HasValue, Is.False);
            Assert.That(WorldMap.RestPoint(null).HasValue, Is.False);
        }

        [Test]
        public void DataFile_TripTimingParsedAndEveryAltarHasARestPoint()
        {
            var net = RootNetworkDef.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/red-raices.json"));
            Assert.That(net.sinkSeconds, Is.GreaterThan(0f));
            Assert.That(net.emergeSeconds, Is.GreaterThan(0f));
            foreach (var a in net.altars)
            {
                RoomDef room = null;
                foreach (var f in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json"))
                {
                    var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f));
                    if (z.zone == a.zone) room = z.Find(a.room);
                }
                Assert.That(room, Is.Not.Null, a.room);
                var p = WorldMap.RestPoint(room);
                Assert.That(p.HasValue, Is.True, a.room);
                Assert.That(p.Value.x, Is.InRange(0f, 1f), a.room);
                Assert.That(p.Value.y, Is.InRange(0f, 1f), a.room);
            }
        }
    }
}
