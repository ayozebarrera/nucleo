using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>A free map marker (design/sistemas/economia-y-mejoras.md § 6, "Marcadores gratis"): one of
    /// <see cref="MapMarkers.Glyphs"/> glyphs pinned to a room. The place is kept relative to that room (u, v: 0..1 across
    /// and down its box; a little outside when placed in the gap beside it), so the same marker sits in the same spot on
    /// the zone page and on the world page, whose room boxes differ in size and layout.</summary>
    [Serializable]
    public sealed class MapMarker
    {
        /// <summary>Room the marker is pinned to.</summary>
        public string room;
        /// <summary>Place across (0 = left edge, 1 = right edge of the room's box).</summary>
        public float u;
        /// <summary>Place down (0 = top edge, 1 = bottom edge of the room's box).</summary>
        public float v;
        /// <summary>Glyph index, 0..<see cref="MapMarkers.Glyphs"/>-1.</summary>
        public int glyph;
    }

    /// <summary>The rules of the free map markers: anchoring a point to the nearest drawn room, finding the marker under
    /// the cursor, placing and removing, moving the cursor. Pure (screen rectangles in, state out), tested in EditMode.</summary>
    public static class MapMarkers
    {
        /// <summary>Number of glyphs: star, question, danger, chest, door, eye.</summary>
        public const int Glyphs = 6;
        /// <summary>Most markers a save holds (placing more removes the oldest).</summary>
        public const int Max = 64;
        /// <summary>How far outside its room a marker may sit, in room sizes (a point in the gap beside it).</summary>
        public const float Outside = 0.75f;
        /// <summary>Cursor speed (game px/s) when the move starts, and after <see cref="RampSeconds"/> held.</summary>
        public const float SpeedStart = 50f, SpeedTop = 160f, RampSeconds = 0.6f;

        /// <summary>Distance from <paramref name="p"/> to <paramref name="r"/> (0 inside).</summary>
        public static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>A marker of <paramref name="glyph"/> at <paramref name="p"/>, pinned to the nearest of
        /// <paramref name="rooms"/> (ties: the smaller room, then the lower id); null when there is no room.</summary>
        public static MapMarker Anchor(IReadOnlyDictionary<string, Rect> rooms, Vector2 p, int glyph)
        {
            string best = null; float bd = float.MaxValue, ba = float.MaxValue;
            foreach (var kv in rooms)
            {
                if (kv.Value.width <= 0f || kv.Value.height <= 0f) continue;
                float d = Distance(kv.Value, p), a = kv.Value.width * kv.Value.height;
                bool better = d < bd - 0.001f || (Mathf.Abs(d - bd) <= 0.001f && (a < ba - 0.001f || (Mathf.Abs(a - ba) <= 0.001f && string.CompareOrdinal(kv.Key, best) < 0)));
                if (!better) continue;
                best = kv.Key; bd = d; ba = a;
            }
            if (best == null) return null;
            var r = rooms[best];
            return new MapMarker
            {
                room = best, glyph = Mod(glyph),
                u = Mathf.Clamp((p.x - r.x) / r.width, -Outside, 1f + Outside),
                v = Mathf.Clamp((p.y - r.y) / r.height, -Outside, 1f + Outside),
            };
        }

        /// <summary>Where <paramref name="m"/> sits for a room drawn at <paramref name="room"/>.</summary>
        public static Vector2 Position(MapMarker m, Rect room) => new(room.x + m.u * room.width, room.y + m.v * room.height);

        /// <summary>Index of the marker nearest <paramref name="p"/> within <paramref name="radius"/> among those whose room
        /// is in <paramref name="rooms"/>, else -1.</summary>
        public static int Under(IList<MapMarker> markers, IReadOnlyDictionary<string, Rect> rooms, Vector2 p, float radius)
        {
            int best = -1; float bd = radius;
            if (markers == null) return -1;
            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                if (m?.room == null || !rooms.TryGetValue(m.room, out var r)) continue;
                float d = Vector2.Distance(Position(m, r), p);
                if (d <= bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>The place / remove button: removes the marker under <paramref name="p"/> if any (returns false),
        /// else places one of <paramref name="glyph"/> there (returns true; the oldest goes past <see cref="Max"/>).
        /// No room drawn: nothing happens (false).</summary>
        public static bool Toggle(List<MapMarker> markers, IReadOnlyDictionary<string, Rect> rooms, Vector2 p, int glyph, float radius)
        {
            int i = Under(markers, rooms, p, radius);
            if (i >= 0) { markers.RemoveAt(i); return false; }
            var m = Anchor(rooms, p, glyph);
            if (m == null) return false;
            markers.Add(m);
            while (markers.Count > Max) markers.RemoveAt(0);
            return true;
        }

        /// <summary>Next (or previous) glyph.</summary>
        public static int Cycle(int glyph, int step = 1) => Mod(glyph + step);

        static int Mod(int g) => ((g % Glyphs) + Glyphs) % Glyphs;

        /// <summary>The cursor after <paramref name="dt"/> s moving along <paramref name="dir"/> (held for
        /// <paramref name="held"/> s: it starts slow for fine placing and speeds up), kept inside <paramref name="bounds"/>.</summary>
        public static Vector2 Move(Vector2 p, Vector2 dir, float dt, float held, Rect bounds)
        {
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            float speed = Mathf.Lerp(SpeedStart, SpeedTop, Mathf.Clamp01(held / RampSeconds));
            p += dir * speed * dt;
            return new Vector2(Mathf.Clamp(p.x, bounds.xMin, bounds.xMax), Mathf.Clamp(p.y, bounds.yMin, bounds.yMax));
        }

        /// <summary>Markers from a capture argument: "room:u:v:glyph;room:u:v:glyph" (invariant numbers; bad entries are
        /// skipped).</summary>
        public static List<MapMarker> Parse(string spec)
        {
            var list = new List<MapMarker>();
            if (string.IsNullOrEmpty(spec)) return list;
            foreach (var e in spec.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = e.Trim().Split(':');
                if (p.Length != 4 || p[0].Length == 0) continue;
                if (!float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float u)) continue;
                if (!float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) continue;
                if (!int.TryParse(p[3], out int g)) continue;
                list.Add(new MapMarker { room = p[0], u = u, v = v, glyph = Mod(g) });
            }
            return list;
        }
    }
}
