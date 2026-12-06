using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="UiLayerPlan"/>: which draws of a cached UI layer are made every frame.</summary>
    public sealed class UiLayerPlanTests
    {
        static readonly Rect Region = new(0, 0, 100, 100);

        static List<bool> Split(Rect[] bounds, bool[] live, out bool fits, Rect? region = null)
        {
            var moved = new List<bool>();
            fits = UiLayerPlan.Split(bounds, live, region ?? Region, moved);
            return moved;
        }

        [Test]
        public void AllStill_NothingMoved()
        {
            var m = Split(new[] { new Rect(0, 0, 100, 100), new Rect(10, 10, 5, 5) }, new[] { false, false }, out bool fits);
            Assert.That(fits, Is.True);
            Assert.That(m, Is.EqualTo(new[] { false, false }));
        }

        [Test]
        public void LiveDraw_IsMoved_EarlierStillOnesStay()
        {
            var m = Split(new[] { new Rect(0, 0, 100, 100), new Rect(10, 10, 5, 5) }, new[] { false, true }, out _);
            Assert.That(m, Is.EqualTo(new[] { false, true }), "the panel under the cursor stays in the texture");
        }

        [Test]
        public void LaterDrawOverALiveOne_IsMovedToo()
        {
            // cursor, then a name plate over it, then a far legend
            var m = Split(new[] { new Rect(10, 10, 5, 5), new Rect(12, 12, 20, 5), new Rect(60, 60, 10, 10) }, new[] { true, false, false }, out _);
            Assert.That(m, Is.EqualTo(new[] { true, true, false }));
        }

        [Test]
        public void MovedDraws_PullInWhatCoversThem_Transitively()
        {
            var m = Split(new[] { new Rect(10, 10, 5, 5), new Rect(14, 10, 10, 5), new Rect(23, 10, 10, 5), new Rect(40, 40, 5, 5) },
                new[] { true, false, false, false }, out _);
            Assert.That(m, Is.EqualTo(new[] { true, true, true, false }));
        }

        [Test]
        public void TouchingEdges_DoNotOverlap()
        {
            Assert.That(UiLayerPlan.Overlaps(new Rect(0, 0, 10, 10), new Rect(10, 0, 10, 10)), Is.False);
            Assert.That(UiLayerPlan.Overlaps(new Rect(0, 0, 10, 10), new Rect(9.5f, 0, 10, 10)), Is.True);
        }

        [Test]
        public void StillDrawOutsideTheRegion_CannotCache()
        {
            // the Cover margin (1 px) is allowed past the region; a real pixel outside is not
            Split(new[] { new Rect(-1, -1, 102, 102) }, new[] { false }, out bool edge);
            Assert.That(edge, Is.True, "a draw filling the region exactly (with the rounding margin) fits");
            Split(new[] { new Rect(-2, 0, 50, 50) }, new[] { false }, out bool outside);
            Assert.That(outside, Is.False);
        }

        [Test]
        public void LiveDrawOutsideTheRegion_IsFine()
        {
            Split(new[] { new Rect(0, 0, 100, 100), new Rect(150, 150, 5, 5) }, new[] { false, true }, out bool fits);
            Assert.That(fits, Is.True, "live draws are made directly on the screen, anywhere");
        }

        [Test]
        public void Cover_ScalesAndGrowsToWholePixels()
        {
            var c = UiLayerPlan.Cover(new Rect(10.25f, 5f, 2f, 1f), new Vector2(3f, 3f), Vector2.zero);
            Assert.That(c.xMin, Is.EqualTo(29f)); // floor(30.75) - 1
            Assert.That(c.xMax, Is.EqualTo(38f)); // ceil(36.75) + 1
            Assert.That(c.yMin, Is.EqualTo(14f));
            Assert.That(c.yMax, Is.EqualTo(19f));
        }

        [Test]
        public void Cover_HonoursTheOffset()
        {
            var c = UiLayerPlan.Cover(new Rect(0, 0, 4, 4), Vector2.one, new Vector2(10, 20));
            Assert.That(c, Is.EqualTo(Rect.MinMaxRect(9, 19, 15, 25)));
        }
    }
}
