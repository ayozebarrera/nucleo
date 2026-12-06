using Nucleo.World;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The press pan across a room (PaseoMath, -nucleoPaseo): starts at the left edge, ends at the right edge,
    /// never leaves the room, moves at a constant speed in the middle and has no jump anywhere.</summary>
    public sealed class PaseoMathTests
    {
        const float W = 80f, Half = 13.333f, Secs = 30f;

        [Test]
        public void Starts_and_ends_at_the_clamped_edges()
        {
            Assert.AreEqual(Half, PaseoMath.X(0f, Secs, W, Half), 1e-4f);
            Assert.AreEqual(W - Half, PaseoMath.X(Secs, Secs, W, Half), 1e-4f);
            Assert.AreEqual(Half, PaseoMath.X(-5f, Secs, W, Half), 1e-4f);
            Assert.AreEqual(W - Half, PaseoMath.X(Secs + 5f, Secs, W, Half), 1e-4f);
        }

        [Test]
        public void Narrow_room_holds_its_centre()
        {
            Assert.AreEqual(10f, PaseoMath.X(7f, Secs, 20f, Half), 1e-4f);
        }

        [Test]
        public void Middle_speed_is_constant()
        {
            float d1 = PaseoMath.X(10f, Secs, W, Half) - PaseoMath.X(9f, Secs, W, Half);
            float d2 = PaseoMath.X(20f, Secs, W, Half) - PaseoMath.X(19f, Secs, W, Half);
            Assert.AreEqual(d1, d2, 1e-4f);
            Assert.Greater(d1, 0f);
        }

        [Test]
        public void No_jump_and_never_backwards()
        {
            float prev = PaseoMath.X(0f, Secs, W, Half), maxStep = 0f;
            for (int i = 1; i <= 1800; i++) // 60 steps per second
            {
                float x = PaseoMath.X(i / 60f, Secs, W, Half);
                Assert.GreaterOrEqual(x, prev - 1e-5f);
                maxStep = System.Math.Max(maxStep, x - prev);
                prev = x;
            }
            float constStep = (W - 2f * Half) / (Secs * (1f - 0.12f)) / 60f; // the middle's step
            Assert.LessOrEqual(maxStep, constStep * 1.01f);
        }

        [Test]
        public void Progress_is_continuous_at_the_ramp_joints()
        {
            const float e = 0.12f, h = 1e-4f;
            Assert.AreEqual(PaseoMath.Progress(e - h, e), PaseoMath.Progress(e + h, e), 1e-3f);
            Assert.AreEqual(PaseoMath.Progress(1f - e - h, e), PaseoMath.Progress(1f - e + h, e), 1e-3f);
            Assert.AreEqual(0.5f, PaseoMath.Progress(0.5f, e), 1e-5f);
        }
    }
}
