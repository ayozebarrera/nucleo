using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Where the zone names go on the world page of the map: each name right beside one of its own zone's rooms (above,
    /// below or at a side of a room, never over a room, never over another name), and closer to its own zone than to
    /// any other, so no name reads as the neighbour's. Pure rectangle logic, tested in EditMode.
    /// </summary>
    public static class MapLabels
    {
        /// <summary>One zone to name: the label's size and the rooms it may sit beside (the zone's visited rooms).</summary>
        public struct Zone
        {
            /// <summary>Label size (game px).</summary>
            public Vector2 size;
            /// <summary>Rooms of the zone the name may sit beside.</summary>
            public List<Rect> anchors;
        }

        /// <summary>Gap between a room and a name beside it (game px).</summary>
        public const float Gap = 2f;

        /// <summary>Distance between two rectangles (0 when they touch or overlap).</summary>
        public static float Distance(Rect a, Rect b)
        {
            float dx = Mathf.Max(a.xMin - b.xMax, 0f, b.xMin - a.xMax), dy = Mathf.Max(a.yMin - b.yMax, 0f, b.yMin - a.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static Rect Grow(Rect r, float d) => new(r.x - d, r.y - d, r.width + 2 * d, r.height + 2 * d);

        /// <summary>Candidate places of a <paramref name="size"/> label around <paramref name="r"/>, best-looking first:
        /// centred above, centred below, at the sides, then the corners.</summary>
        public static IEnumerable<Rect> Around(Rect r, Vector2 size)
        {
            float w = size.x, h = size.y;
            float above = r.yMin - h - Gap, below = r.yMax + Gap, right = r.xMax + Gap + 1, left = r.xMin - w - Gap - 1;
            float cx = r.center.x - w / 2f, cy = r.center.y - h / 2f;
            foreach (var p in new[]
            {
                new Vector2(cx, above), new Vector2(cx, below), new Vector2(right, cy), new Vector2(left, cy),
                new Vector2(r.xMin, above), new Vector2(r.xMax - w, above), new Vector2(r.xMin, below), new Vector2(r.xMax - w, below),
                new Vector2(right, r.yMin), new Vector2(right, r.yMax - h), new Vector2(left, r.yMin), new Vector2(left, r.yMax - h),
            })
                yield return new Rect(Mathf.Round(p.x), Mathf.Round(p.y), w, h);
            // Then slid along each side, 3 px a step, still touching the room by at least 4 px.
            for (float x = r.xMin - w + 4; x <= r.xMax - 4; x += 3)
            {
                yield return new Rect(Mathf.Round(x), Mathf.Round(above), w, h);
                yield return new Rect(Mathf.Round(x), Mathf.Round(below), w, h);
            }
            for (float y = r.yMin - h + 4; y <= r.yMax - 4; y += 3)
            {
                yield return new Rect(Mathf.Round(right), Mathf.Round(y), w, h);
                yield return new Rect(Mathf.Round(left), Mathf.Round(y), w, h);
            }
        }

        /// <summary>
        /// One label rectangle per zone of <paramref name="zones"/> (same order), inside <paramref name="bounds"/>.
        /// <paramref name="rooms"/> are every drawn room with the index of its zone in <paramref name="zones"/> (-1: a zone
        /// not named). The zone with the fewest free places is named first. A zone with no free place gets its name over
        /// the middle of its largest room (never the case on the shipped world, see MapLabelsTests).
        /// </summary>
        public static Rect[] Place(IList<Zone> zones, IList<(int zone, Rect rect)> rooms, Rect bounds)
        {
            var result = new Rect[zones.Count];
            var done = new bool[zones.Count];
            var labels = new List<Rect>();
            for (int n = 0; n < zones.Count; n++)
            {
                int pick = -1, fewest = int.MaxValue;
                List<(Rect r, float score)> pickList = null;
                for (int i = 0; i < zones.Count; i++)
                {
                    if (done[i]) continue;
                    var list = Candidates(i, zones[i], rooms, labels, bounds);
                    if (list.Count < fewest) { fewest = list.Count; pick = i; pickList = list; }
                }
                done[pick] = true;
                Rect chosen;
                if (pickList.Count > 0)
                {
                    int b = 0;
                    for (int k = 1; k < pickList.Count; k++) if (pickList[k].score < pickList[b].score) b = k;
                    chosen = pickList[b].r;
                }
                else chosen = Fallback(zones[pick], bounds);
                result[pick] = chosen;
                labels.Add(chosen);
            }
            return result;
        }

        static List<(Rect r, float score)> Candidates(int zi, Zone z, IList<(int zone, Rect rect)> rooms, List<Rect> labels, Rect bounds)
        {
            var list = new List<(Rect, float)>();
            if (z.anchors == null || z.anchors.Count == 0) return list;
            var all = new Rect(); bool any = false;
            foreach (var a in z.anchors) { all = any ? Rect.MinMaxRect(Mathf.Min(all.xMin, a.xMin), Mathf.Min(all.yMin, a.yMin), Mathf.Max(all.xMax, a.xMax), Mathf.Max(all.yMax, a.yMax)) : a; any = true; }
            var seen = new HashSet<Rect>();
            int order = 0;
            foreach (var a in z.anchors)
                foreach (var c in Around(a, z.size))
                {
                    order++;
                    if (!seen.Add(c)) continue;
                    if (c.xMin < bounds.xMin || c.yMin < bounds.yMin || c.xMax > bounds.xMax || c.yMax > bounds.yMax) continue;
                    bool clash = false;
                    foreach (var (_, r) in rooms) if (Grow(r, 0.5f).Overlaps(c)) { clash = true; break; }
                    if (!clash) foreach (var l in labels) if (Grow(l, 1f).Overlaps(c)) { clash = true; break; }
                    if (clash) continue;
                    float own = float.MaxValue, other = float.MaxValue;
                    foreach (var (zone, r) in rooms)
                    {
                        float d = Distance(c, r);
                        if (zone == zi) own = Mathf.Min(own, d); else other = Mathf.Min(other, d);
                    }
                    foreach (var r in z.anchors) own = Mathf.Min(own, Distance(c, r));
                    // Beside its own zone, clearly nearer to it than to any other; then towards the zone's middle.
                    float score = own + (other < own + 3f ? 1000f + (own - other) : 0f)
                        + 0.03f * Vector2.Distance(c.center, all.center) + 0.001f * order;
                    list.Add((c, score));
                }
            return list;
        }

        static Rect Fallback(Zone z, Rect bounds)
        {
            Rect big = z.anchors != null && z.anchors.Count > 0 ? z.anchors[0] : bounds;
            if (z.anchors != null) foreach (var a in z.anchors) if (a.width * a.height > big.width * big.height) big = a;
            float x = Mathf.Clamp(big.center.x - z.size.x / 2f, bounds.xMin, bounds.xMax - z.size.x);
            float y = Mathf.Clamp(big.center.y - z.size.y / 2f, bounds.yMin, bounds.yMax - z.size.y);
            return new Rect(Mathf.Round(x), Mathf.Round(y), z.size.x, z.size.y);
        }
    }
}
