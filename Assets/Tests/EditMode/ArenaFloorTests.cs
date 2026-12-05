using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The shaped arenas' floor reader (design/mapa/salas-repetitivas.md P10): F6's crucibles and N2's pit are
    /// the gaps in the floor row.</summary>
    public sealed class ArenaFloorTests
    {
        [Test]
        public void Gaps_FindsEveryRunOfAir_LeftToRight()
        {
            // F6's floor: crucibles at cells 5..10 and 49..54 (tools/design/salas_hornos.py)
            bool Solid(int x) => !(x >= 5 && x <= 10 || x >= 49 && x <= 54);
            var g = ArenaFloor.Gaps(Solid, 1, 58);
            CollectionAssert.AreEqual(new[] { (5, 11), (49, 55) }, g.ToArray());
            Assert.AreEqual(0, ArenaFloor.Gaps(_ => true, 1, 58).Count, "a whole floor has no gaps");
            CollectionAssert.AreEqual(new[] { (1, 4) }, ArenaFloor.Gaps(_ => false, 1, 3).ToArray(), "edges inclusive");
        }

        [Test]
        public void Slabs_SplitTheRunEvenly()
        {
            var s = ArenaFloor.Slabs(27f, 33f, 3);
            Assert.AreEqual(3, s.Count);
            Assert.AreEqual(27f, s[0].x0, 1e-4f); Assert.AreEqual(29f, s[0].x1, 1e-4f);
            Assert.AreEqual(33f, s[2].x1, 1e-4f);
            Assert.AreEqual(0, ArenaFloor.Slabs(5f, 5f, 3).Count);
        }
    }
}
