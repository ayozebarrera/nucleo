using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>"El mundo se mueve solo" (design/arte/capas-de-vida.md): the pure rules of Nucleo.Gameplay.WorldMotion and
    /// the shipped Resources/mundo.json.</summary>
    public class WorldMotionTests
    {
        static MotionConfig Shipped() => MotionConfig.FromJson(Resources.Load<TextAsset>("mundo")?.text);

        [Test]
        public void Rng_SameSeed_SameSequence()
        {
            var a = new MotionRng(42); var b = new MotionRng(42);
            for (int i = 0; i < 20; i++) Assert.AreEqual(a.Next(), b.Next());
        }

        [Test]
        public void Rng_StaysInUnitRange_AndSeedZeroWorks()
        {
            var r = new MotionRng(0);
            for (int i = 0; i < 1000; i++) { float v = r.Next(); Assert.GreaterOrEqual(v, 0f); Assert.Less(v, 1f); }
        }

        [Test]
        public void Seed_DependsOnRoomAndVisit()
        {
            Assert.AreEqual(MotionRng.Seed("K3", 1), MotionRng.Seed("K3", 1));
            Assert.AreNotEqual(MotionRng.Seed("K3", 1), MotionRng.Seed("K3", 2));
            Assert.AreNotEqual(MotionRng.Seed("K3", 1), MotionRng.Seed("K4", 1));
        }

        [Test]
        public void Clock_FirstEventWithinFirstRange_ThenWithinEvery()
        {
            var def = new MotionEventDef { first = new[] { 2f, 3f }, every = new[] { 10f, 12f } };
            var c = new EventClock(def, new MotionRng(7));
            Assert.That(c.Left, Is.InRange(2f, 3f));
            float t = 0f; int fired = 0; float firstAt = -1f, secondAt = -1f;
            const float dt = 0.01f;
            while (t < 30f)
            {
                t += dt;
                if (c.Tick(dt)) { fired++; if (fired == 1) firstAt = t; else if (fired == 2) secondAt = t; }
            }
            Assert.That(firstAt, Is.InRange(2f, 3.02f));
            Assert.That(secondAt - firstAt, Is.InRange(9.98f, 12.02f));
        }

        [Test]
        public void Clock_LongFrame_FiresOnce()
        {
            var def = new MotionEventDef { first = new[] { 0.5f, 0.5f }, every = new[] { 1f, 1f } };
            var c = new EventClock(def, new MotionRng(1));
            Assert.IsTrue(c.Tick(5f));
            Assert.Greater(c.Left, 0f);
            Assert.IsFalse(c.Tick(0.01f));
        }

        [Test]
        public void Clock_Force_FiresAtThatTime()
        {
            var c = new EventClock(new MotionEventDef { first = new[] { 50f, 60f } }, new MotionRng(3));
            c.Force(1f);
            Assert.IsFalse(c.Tick(0.9f));
            Assert.IsTrue(c.Tick(0.2f));
        }

        [Test]
        public void Envelope_RiseHoldFall()
        {
            Assert.AreEqual(0f, MotionCurves.Envelope(0f, 1f, 2f, 1f));
            Assert.AreEqual(0.5f, MotionCurves.Envelope(0.5f, 1f, 2f, 1f), 1e-4f);
            Assert.AreEqual(1f, MotionCurves.Envelope(2f, 1f, 2f, 1f));
            Assert.AreEqual(0.5f, MotionCurves.Envelope(3.5f, 1f, 2f, 1f), 1e-4f);
            Assert.AreEqual(0f, MotionCurves.Envelope(4.1f, 1f, 2f, 1f));
            Assert.AreEqual(4f, MotionCurves.Length(1f, 2f, 1f));
        }

        [Test]
        public void Beat_TwoThumps_SecondWeaker_DiesAway()
        {
            float first = MotionCurves.Beat(0.06f, 0.32f, 0.6f, 5f);
            float second = MotionCurves.Beat(0.38f, 0.32f, 0.6f, 5f);
            float between = MotionCurves.Beat(0.3f, 0.32f, 0.6f, 5f);
            Assert.AreEqual(1f, first, 1e-4f);
            Assert.Greater(second, between);
            Assert.Less(second, first);
            Assert.AreEqual(0f, MotionCurves.Beat(-0.1f, 0.32f, 0.6f, 5f));
            Assert.Less(MotionCurves.Beat(2.5f, 0.32f, 0.6f, 5f), 0.01f);
        }

        [Test]
        public void DepthIntensity_ZeroAboveStart_OneAtCore_RisesWithDepth()
        {
            Assert.AreEqual(0f, MotionCurves.DepthIntensity(0.5f, 0.6f, 1f));
            Assert.AreEqual(0f, MotionCurves.DepthIntensity(0.6f, 0.6f, 1f));
            Assert.AreEqual(1f, MotionCurves.DepthIntensity(1f, 0.6f, 1.2f), 1e-5f);
            Assert.AreEqual(0.5f, MotionCurves.DepthIntensity(0.8f, 0.6f, 1f), 1e-5f);
            Assert.Less(MotionCurves.DepthIntensity(0.7f, 0.6f, 1.2f), MotionCurves.DepthIntensity(0.9f, 0.6f, 1.2f));
        }

        [Test]
        public void Breath_NeverBeyondAmplitude()
        {
            for (float t = 0f; t < 60f; t += 0.05f)
                Assert.LessOrEqual(Mathf.Abs(MotionCurves.Breath(t, 7.5f, 0.07f, 0.25f)), 0.07f + 1e-5f);
            Assert.AreEqual(0f, MotionCurves.Breath(0f, 7.5f, 0.07f, 0f), 1e-6f);
        }

        [Test]
        public void Gust_LeansOnlyWherePassed_InItsDirection()
        {
            float front = MotionCurves.Front(0f, 1, 10f, 1f);
            Assert.AreEqual(10f, front, 1e-5f);
            Assert.AreEqual(0f, MotionCurves.LeanAt(12f, front, 1, 0.3f));
            Assert.AreEqual(0.3f, MotionCurves.LeanAt(2f, front, 1, 0.3f), 1e-5f);
            float leftFront = MotionCurves.Front(10f, -1, 10f, 1f); // at 0, moving left
            Assert.AreEqual(-0.3f, MotionCurves.LeanAt(8f, leftFront, -1, 0.3f), 1e-5f);
            Assert.AreEqual(0f, MotionCurves.LeanAt(-3f, leftFront, -1, 0.3f));
        }

        [Test]
        public void EventDef_BiomesAndCaves()
        {
            var d = new MotionEventDef { biomes = new[] { "*" }, cavesOnly = true };
            Assert.IsTrue(d.In("sima", false));
            Assert.IsFalse(d.In("pueblo", true));
            var w = new MotionEventDef { biomes = new[] { "cornisa" } };
            Assert.IsTrue(w.In("cornisa", true));
            Assert.IsFalse(w.In("grieta", false));
        }

        [Test]
        public void Shipped_IsValid_AndEachEventInItsZone()
        {
            var c = Shipped();
            CollectionAssert.IsEmpty(c.Validate());
            Assert.IsTrue(c.wind.In("cornisa", true));
            Assert.IsTrue(c.eruption.In("hornos", false));
            Assert.IsTrue(c.breath.In("lagos", false));
            Assert.IsFalse(c.breath.In("aguas", false));
            Assert.IsTrue(c.rockfall.In("sima", false));
            Assert.IsFalse(c.rockfall.In("pueblo", true));
        }

        [Test]
        public void Shipped_Heartbeat_StrongestInNucleo_FainterHigher_NoneAtSurface()
        {
            var c = Shipped(); var h = c.heartbeat;
            float n = MotionCurves.DepthIntensity(c.DepthOf("N1"), h.start, h.curve);
            float pozo = MotionCurves.DepthIntensity(c.DepthOf("H1"), h.start, h.curve);
            float sima = MotionCurves.DepthIntensity(c.DepthOf("S2"), h.start, h.curve);
            Assert.AreEqual(1f, n, 1e-5f);
            Assert.Greater(n, pozo); Assert.Greater(pozo, sima); Assert.Greater(sima, 0f);
            Assert.AreEqual(0f, MotionCurves.DepthIntensity(c.DepthOf("G1"), h.start, h.curve));
            Assert.AreEqual(0f, MotionCurves.DepthIntensity(c.DepthOf("P1"), h.start, h.curve));
            Assert.AreEqual(0f, c.DepthOf(""));
        }

        [Test]
        public void Shipped_Heartbeat_PeaksInTheHeartsRoom()
        {
            // arte-final (2026-12-05): N3 is the giant's heart: it beats more often there, and stronger
            var h = Shipped().heartbeat;
            Assert.IsTrue(h.IsPeak("N3"));
            Assert.IsFalse(h.IsPeak("N2")); Assert.IsFalse(h.IsPeak("N1")); Assert.IsFalse(h.IsPeak(""));
            Assert.AreEqual(2, h.peakEvery.Length);
            Assert.Less(h.peakEvery[1], h.every[0], "more often than anywhere else");
            Assert.Greater(h.peakGlow, 1f);
            // no round glow round the golem on the beat: it read as a second, stray heartbeat (developer 2026-12-05)
            Assert.AreEqual(0f, h.roomGlow); Assert.AreEqual(0f, h.peakRoomGlow);
        }

        [Test]
        public void Validate_FlagsBadRanges()
        {
            var c = new MotionConfig();
            c.wind.every = new[] { 5f, 2f };
            c.heartbeat.start = 1f;
            Assert.AreEqual(2, c.Validate().Count);
        }
    }
}
