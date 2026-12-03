using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The squash of a stomped enemy (design/sistemas/pisoton.md § 3.9, pisoton.json enemySquash*).</summary>
    public sealed class StompSquashTests
    {
        const float Squash = 0.6f, Widen = 0.5f;

        [Test]
        public void SquashScale_FlattensTheHeight_AndWidensByPartOfWhatIsLost()
        {
            var s = StompRules.SquashScale(Squash, Widen);
            Assert.That(s.y, Is.EqualTo(Squash));
            Assert.That(s.x, Is.EqualTo(1f + (1f - Squash) * Widen).Within(1e-5f));
        }

        [Test]
        public void SquashScale_NoWiden_KeepsTheWidth()
        {
            Assert.That(StompRules.SquashScale(Squash, 0f), Is.EqualTo(new Vector2(1f, Squash)));
            Assert.That(StompRules.SquashScale(Squash, -1f).x, Is.EqualTo(1f));
        }

        [Test]
        public void SquashScale_OutOfRange_LeavesTheEnemyWhole()
        {
            Assert.That(StompRules.SquashScale(0f, Widen), Is.EqualTo(Vector2.one));
            Assert.That(StompRules.SquashScale(1f, Widen), Is.EqualTo(Vector2.one));
            Assert.That(StompRules.SquashScale(float.NaN, Widen), Is.EqualTo(Vector2.one));
        }

        [Test]
        public void Config_ReadsTheWidenFromJson_AndValidatesIt()
        {
            var c = StompConfig.FromJson("{\"enemySquashWiden\":0.25}");
            Assert.That(c.enemySquashWiden, Is.EqualTo(0.25f));
            Assert.That(c.Validate(), Is.Empty);
            c.enemySquashWiden = 2f;
            Assert.That(c.Validate(), Is.Not.Empty);
        }
    }
}
