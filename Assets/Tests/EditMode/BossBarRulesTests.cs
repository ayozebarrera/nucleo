using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The boss bar's rules (<see cref="BossBarRules"/>, barra-jefe.json): fill, fractures, the draining
    /// ghost, phase marks and the break.</summary>
    public class BossBarRulesTests
    {
        [TestCase(100f, 200, 200)]
        [TestCase(99.9f, 200, 199)] // hurt: never full
        [TestCase(50f, 200, 100)]
        [TestCase(0.1f, 200, 1)]    // alive: never empty
        [TestCase(0f, 200, 0)]
        [TestCase(-5f, 200, 0)]
        [TestCase(50f, 0, 0)]
        public void FillWidth_FollowsHealth_NeverEmptyAlive_NeverFullHurt(float health, int width, int expected)
        {
            Assert.That(BossBarRules.FillWidth(health, width), Is.EqualTo(expected));
        }

        [Test]
        public void Cracks_NoneAtFull_MoreAsItFalls_AllNearDeath()
        {
            Assert.That(BossBarRules.Cracks(100f, 6), Is.EqualTo(0));
            Assert.That(BossBarRules.Cracks(5f, 6), Is.EqualTo(6));
            Assert.That(BossBarRules.Cracks(0f, 6), Is.EqualTo(6));
            Assert.That(BossBarRules.Cracks(50f, 0), Is.EqualTo(0));
            int last = 0;
            for (float h = 100f; h >= 0f; h -= 5f)
            {
                int c = BossBarRules.Cracks(h, 6);
                Assert.That(c, Is.GreaterThanOrEqualTo(last), "at " + h);
                last = c;
            }
        }

        [Test]
        public void Drain_WaitsThenFallsToTheHealth_AndNeverSitsBelowIt()
        {
            Assert.That(BossBarRules.Drain(80f, 60f, 0.1f, 0.1f, 0.25f, 60f), Is.EqualTo(80f), "still waiting");
            Assert.That(BossBarRules.Drain(80f, 60f, 0.3f, 0.1f, 0.25f, 60f), Is.EqualTo(74f).Within(1e-4f));
            Assert.That(BossBarRules.Drain(62f, 60f, 0.3f, 0.1f, 0.25f, 60f), Is.EqualTo(60f), "stops at the health");
            Assert.That(BossBarRules.Drain(40f, 60f, 0f, 0.1f, 0.25f, 60f), Is.EqualTo(60f), "never below");
        }

        [Test]
        public void Spent_AtOrUnderTheMark()
        {
            Assert.That(BossBarRules.Spent(50f, 50f));
            Assert.That(BossBarRules.Spent(49f, 50f));
            Assert.That(BossBarRules.Spent(51f, 50f), Is.False);
        }

        [Test]
        public void BreakPiece_SlidesToItsSide_Falls_AndFadesInTheSecondHalf()
        {
            Assert.That(BossBarRules.BreakPiece(0f, 1), Is.EqualTo((0f, 0f, 1f)));
            var mid = BossBarRules.BreakPiece(0.5f, -1);
            Assert.That(mid.dx, Is.LessThan(0f)); Assert.That(mid.dy, Is.GreaterThan(0f)); Assert.That(mid.alpha, Is.EqualTo(1f));
            var end = BossBarRules.BreakPiece(1f, 1);
            Assert.That(end.dx, Is.GreaterThan(0f)); Assert.That(end.dy, Is.GreaterThan(mid.dy)); Assert.That(end.alpha, Is.EqualTo(0f));
            Assert.That(BossBarRules.BreakPiece(7f, 1), Is.EqualTo(end), "clamped");
        }

        [Test]
        public void CleanMarks_InsideTheBar_Once_HighestFirst()
        {
            Assert.That(BossBarRules.CleanMarks(new[] { 33f, 0f, 66f, 100f, 33f, 120f }), Is.EqualTo(new[] { 66f, 33f }));
            Assert.That(BossBarRules.CleanMarks(null), Is.Empty);
        }

        [Test]
        public void Config_RoomMarks_ElseTheDefault()
        {
            var cfg = BossBarConfig.FromJson("{\"defaultMarks\":[50],\"rooms\":[{\"room\":\"B10\",\"marks\":[66,33]}]}");
            Assert.That(cfg.Marks("B10"), Is.EqualTo(new[] { 66f, 33f }));
            Assert.That(cfg.Marks("R9"), Is.EqualTo(new[] { 50f }), "a boss nobody listed gets the default");
            Assert.That(BossBarConfig.FromJson("").Marks("G11"), Is.EqualTo(new[] { 50f }));
        }

        [Test]
        public void ShippedConfig_IsSane()
        {
            var cfg = BossBarConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/barra-jefe.json"));
            Assert.That(cfg.widthFraction, Is.InRange(0.2f, 0.8f));
            Assert.That(cfg.hitFlash, Is.GreaterThan(0f)); Assert.That(cfg.breakSeconds, Is.GreaterThan(0f)); Assert.That(cfg.drainPerSecond, Is.GreaterThan(0f));
            foreach (var r in cfg.rooms) Assert.That(BossBarRules.CleanMarks(r.marks).Count, Is.EqualTo(r.marks.Length), r.room);
        }
    }
}
