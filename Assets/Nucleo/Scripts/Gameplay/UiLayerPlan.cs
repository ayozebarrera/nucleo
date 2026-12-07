using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// How a cached UI layer (World.PixelUi.Cache) splits the draws of one frame: the "still" ones are drawn once into a
    /// texture and reused while they do not change; the "live" ones (a blinking cursor, a bobbing crystal) are drawn
    /// on top every frame. Moving a live draw after the still ones changes no pixel as long as no still draw that came
    /// after it covers it, so any later draw that touches a live one (or a draw already moved) is moved too, in its
    /// order. All rectangles are in screen pixels and already grown to cover every pixel the draw can touch.
    /// </summary>
    public static class UiLayerPlan
    {
        static readonly List<Rect> Tail = new(); // reused: called every frame the layer is drawn (main thread only)

        /// <summary>Marks in <paramref name="moved"/> the draws to make every frame on top of the cached texture (the
        /// live ones and every later draw overlapping one of them). Returns false if a still draw reaches outside
        /// <paramref name="region"/> (the cached part of the screen): then nothing can be cached this frame.</summary>
        public static bool Split(IReadOnlyList<Rect> bounds, IReadOnlyList<bool> live, Rect region, List<bool> moved)
        {
            moved.Clear();
            var tail = Tail; tail.Clear();
            bool fits = true;
            // The box round every moved draw: a draw outside it cannot touch any of them (most of the panel's draws), so
            // the pairwise check only runs near the moved ones (it was O(n²) on the map's ~500 draws every frame).
            float ux0 = float.MaxValue, uy0 = float.MaxValue, ux1 = float.MinValue, uy1 = float.MinValue;
            for (int i = 0; i < bounds.Count; i++)
            {
                var b = bounds[i];
                bool m = live[i];
                if (!m && tail.Count > 0)
                {
                    float bx0 = b.xMin, by0 = b.yMin, bx1 = b.xMax, by1 = b.yMax;
                    if (bx0 < ux1 && ux0 < bx1 && by0 < uy1 && uy0 < by1)
                        for (int j = 0; j < tail.Count; j++)
                        {
                            var t = tail[j];
                            if (bx0 < t.xMax && t.xMin < bx1 && by0 < t.yMax && t.yMin < by1) { m = true; break; }
                        }
                }
                moved.Add(m);
                if (m)
                {
                    tail.Add(b);
                    ux0 = Mathf.Min(ux0, b.xMin); uy0 = Mathf.Min(uy0, b.yMin); ux1 = Mathf.Max(ux1, b.xMax); uy1 = Mathf.Max(uy1, b.yMax);
                }
                else if (!Inside(Rect.MinMaxRect(b.xMin + 1f, b.yMin + 1f, b.xMax - 1f, b.yMax - 1f), region)) fits = false; // the pixels it touches, without the rounding margin
            }
            return fits;
        }

        /// <summary>True if the two rectangles share any area (touching edges do not count).</summary>
        public static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        /// <summary>True if <paramref name="r"/> lies inside <paramref name="region"/> (edges included).</summary>
        public static bool Inside(Rect r, Rect region) => r.xMin >= region.xMin && r.yMin >= region.yMin && r.xMax <= region.xMax && r.yMax <= region.yMax;

        /// <summary>The screen pixels a draw of <paramref name="r"/> (GUI units) under a GUI matrix that scales by
        /// <paramref name="scale"/> and moves by <paramref name="offset"/> can touch: whole pixels, one more on each
        /// side for rounding.</summary>
        public static Rect Cover(Rect r, Vector2 scale, Vector2 offset)
        {
            float x0 = r.xMin * scale.x + offset.x, x1 = r.xMax * scale.x + offset.x;
            float y0 = r.yMin * scale.y + offset.y, y1 = r.yMax * scale.y + offset.y;
            if (x1 < x0) (x0, x1) = (x1, x0);
            if (y1 < y0) (y0, y1) = (y1, y0);
            x0 = Mathf.Floor(x0) - 1f; y0 = Mathf.Floor(y0) - 1f; x1 = Mathf.Ceil(x1) + 1f; y1 = Mathf.Ceil(y1) + 1f;
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}
