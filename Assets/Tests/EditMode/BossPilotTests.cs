using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The QA boss-fight pilot (Gameplay/BossPilot.cs; production/qa/jefes.md): its rules, with made-up dangers.</summary>
    public sealed class BossPilotTests
    {
        const float ArenaMin = 0f, ArenaMax = 20f, Floor = 0f;
        // past the default reaction time (0.25 s) after a danger is first seen at t = 0
        const float Reacted = 0.3f;

        static PilotSense Hero(float x, float time, bool target = false, float targetX = 0f, bool open = false) => new()
        {
            heroX = x, heroY = Floor, grounded = true, facing = 1, time = time, hasTarget = target, open = open, always = false,
            targetX = targetX, targetY = Floor + 1.2f, targetHalfWidth = 0.6f, arenaMin = ArenaMin, arenaMax = ArenaMax,
        };

        static PilotDanger Standing(int id, float x0, float x1, float y0, float y1, float eta) =>
            new() { id = id, area = Rect.MinMaxRect(x0, y0, x1, y1), eta = eta, lasts = 0.2f, endX = float.NaN };

        static PilotDanger Front(int id, float x0, float x1, float top, float vx) =>
            new() { id = id, area = Rect.MinMaxRect(x0, Floor, x1, top), eta = 0f, lasts = 0.1f, vx = vx, endX = float.NaN };

        [Test]
        public void Nearest_InsideABlockedSpan_ReturnsItsCloserEdge()
        {
            var blocked = new List<Vector2> { new(8f, 12f) };
            Assert.AreEqual(12f, BossPilotBrain.Nearest(11f, blocked, 0f, 20f, 11f));
            Assert.AreEqual(8f, BossPilotBrain.Nearest(9f, blocked, 0f, 20f, 9f));
            Assert.AreEqual(5f, BossPilotBrain.Nearest(5f, blocked, 0f, 20f, 5f), "a free spot stays");
            Assert.IsTrue(float.IsNaN(BossPilotBrain.Nearest(5f, new List<Vector2> { new(-1f, 21f) }, 0f, 20f, 5f)), "nowhere to go");
        }

        [Test]
        public void Jump_Times_FollowTheHeroJump()
        {
            var c = new BossPilotConfig();
            Assert.AreEqual(0f, c.RiseTime(0f));
            Assert.IsTrue(float.IsPositiveInfinity(c.RiseTime(c.jumpHeight)));
            Assert.Less(c.RiseTime(1f), c.timeToApex);
            Assert.Greater(c.AirAbove(1f), c.AirAbove(2f));
            Assert.AreEqual(0f, c.AirAbove(c.jumpHeight));
        }

        [Test]
        public void StandingDanger_WithTimeToWalkOut_IsLeftOnFoot_AfterTheReactionTime()
        {
            var b = new BossPilotBrain(new BossPilotConfig());
            var dangers = new List<PilotDanger> { Standing(1, 9f, 11f, Floor, 2.6f, 1f) };
            var first = b.Decide(Hero(10f, 0f), dangers);
            Assert.AreEqual(0f, first.move, "not seen long enough yet");
            var o = b.Decide(Hero(10f, Reacted), dangers);
            Assert.AreEqual("leave", o.why);
            Assert.AreNotEqual(0f, o.move);
            Assert.IsFalse(o.jump);
        }

        [Test]
        public void LowFront_AboutToArrive_IsJumped_Once()
        {
            var b = new BossPilotBrain(new BossPilotConfig());
            var dangers = new List<PilotDanger> { Front(1, 4f, 5f, 1.1f, 5.5f) };
            Assert.IsFalse(b.Decide(Hero(6f, 0f), dangers).jump, "reaction time first");
            var o = b.Decide(Hero(6f, Reacted), dangers);
            Assert.AreEqual("jump", o.why);
            Assert.IsTrue(o.jump);
            Assert.AreEqual(1, b.Jumps);
            Assert.IsTrue(b.Decide(Hero(6f, Reacted + 0.1f), dangers).jump, "held to the apex");
            Assert.AreEqual(1, b.Jumps);
        }

        [Test]
        public void Front_GoingAway_IsIgnored()
        {
            var b = new BossPilotBrain(new BossPilotConfig());
            var dangers = new List<PilotDanger> { Front(1, 8f, 9f, 1.1f, 5.5f) }; // already past the hero at x = 6
            b.Decide(Hero(6f, 0f), dangers);
            Assert.IsFalse(b.Decide(Hero(6f, Reacted), dangers).jump);
        }

        [Test]
        public void DangerAboveTheHead_ForbidsTheJump()
        {
            var b = new BossPilotBrain(new BossPilotConfig());
            var dangers = new List<PilotDanger> { Front(1, 4f, 5f, 1.1f, 5.5f), Standing(2, 0f, 20f, 2.4f, 3.4f, 0.5f) };
            b.Decide(Hero(6f, 0f), dangers);
            Assert.IsFalse(b.Decide(Hero(6f, Reacted), dangers).jump);
            Assert.AreEqual(0, b.Jumps);
        }

        [Test]
        public void OpenTarget_InReach_IsPunched_AtThePunchRate()
        {
            var c = new BossPilotConfig();
            var b = new BossPilotBrain(c);
            var none = new List<PilotDanger>();
            Assert.IsTrue(b.Decide(Hero(10.5f, 1f, true, 12f, true), none).punch);
            Assert.IsFalse(b.Decide(Hero(10.5f, 1f + c.punchEvery * 0.5f, true, 12f, true), none).punch);
            Assert.IsTrue(b.Decide(Hero(10.5f, 1f + c.punchEvery + 0.01f, true, 12f, true), none).punch);
            Assert.AreEqual(2, b.Punches);
        }

        [Test]
        public void ClosedTarget_IsWaitedFor_NotPunched()
        {
            var b = new BossPilotBrain(new BossPilotConfig());
            var o = b.Decide(Hero(10.5f, 1f, true, 12f, false), new List<PilotDanger>());
            Assert.IsFalse(o.punch);
            Assert.Less(o.move, 0f, "steps back to the waiting distance");
        }

        [Test]
        public void FarTarget_IsApproached()
        {
            var b = new BossPilotBrain(new BossPilotConfig());
            var o = b.Decide(Hero(3f, 1f, true, 15f, true), new List<PilotDanger>());
            Assert.AreEqual("approach", o.why);
            Assert.Greater(o.move, 0f);
        }
    }
}
