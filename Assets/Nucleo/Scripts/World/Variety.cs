using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Deterministic variety for room dressing (auditoría 2026-12-05, rows 8, 13 and 14): which of several silhouettes a
    /// placement takes, and how hanging things are grouped along a ceiling. Everything is seeded by the room and the
    /// placement's index, so the same room always looks the same; nothing here rolls per cell at a fixed pitch (the
    /// "comb" the audit found) and no two neighbours take the same shape.
    /// </summary>
    public static class Variety
    {
        /// <summary>A stable hash of a room id (string.GetHashCode is not guaranteed stable across runtimes).</summary>
        public static int RoomSeed(string id)
        {
            unchecked
            {
                uint h = 2166136261u;
                if (id != null) foreach (char c in id) { h ^= c; h *= 16777619u; }
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>Integer hash in [0, 1).</summary>
        public static float U(int a, int b, int seed)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        /// <summary>
        /// <paramref name="count"/> picks among <paramref name="kinds"/> shapes: every shape is used before one repeats
        /// (shuffled bags, one after the other) and two neighbours are never the same shape (with two or more kinds).
        /// </summary>
        public static int[] Sequence(int count, int kinds, int seed)
        {
            var result = new int[Mathf.Max(0, count)];
            if (kinds <= 1) return result;
            var bag = new List<int>(kinds);
            int prev = -1, bagNo = 0, i = 0;
            while (i < result.Length)
            {
                bag.Clear();
                for (int k = 0; k < kinds; k++) bag.Add(k);
                // Fisher-Yates with the bag's own seed
                for (int k = kinds - 1; k > 0; k--)
                {
                    int j = Mathf.Min(k, (int)(U(bagNo, k, seed) * (k + 1)));
                    (bag[k], bag[j]) = (bag[j], bag[k]);
                }
                if (bag[0] == prev) (bag[0], bag[kinds - 1]) = (bag[kinds - 1], bag[0]);
                foreach (int b in bag) { if (i >= result.Length) break; result[i++] = b; prev = b; }
                bagNo++;
            }
            return result;
        }

        /// <summary>One hanging thing of a ceiling group: where along the run (cells, room x), how big (0..1 of the
        /// slot's size range: 1 is the group's hero) and whether it leads its group.</summary>
        public struct Pendant
        {
            /// <summary>Room x of its root (cells).</summary>
            public float X;
            /// <summary>Size share: 1 for a hero, about 0.6 for a group's lead, 0.2–0.5 for the small ones.</summary>
            public float Scale;
            /// <summary>The first of its group (the one that may glow or drop a ray).</summary>
            public bool Lead;
            /// <summary>The largest of its stretch of ceiling (one per screen at most).</summary>
            public bool Hero;
        }

        /// <summary>How a ceiling's pendants are grouped: the gaps between groups (cells, at density 1), how many small
        /// ones go round a lead and how far they hang from it, and the stretch of ceiling that may have one hero.</summary>
        public struct PendantStyle
        {
            /// <summary>Short and long gap between groups (cells, at density 1).</summary>
            public float GapShort, GapLong;
            /// <summary>Most small ones round a lead (0 to this).</summary>
            public int SatMax;
            /// <summary>How far (cells) the small ones hang from their lead, at most.</summary>
            public float SatReach;
            /// <summary>Cells of ceiling between two heroes, at least (about a screen).</summary>
            public float HeroEvery;

            /// <summary>Stalactites, crystals: a few strong groups and bare rock between.</summary>
            public static PendantStyle Spikes => new() { GapShort = 3.5f, GapLong = 9f, SatMax = 2, SatReach = 1.8f, HeroEvery = 22f };
            /// <summary>Hanging grass and roots: tighter tufts, still with bare stretches.</summary>
            public static PendantStyle Tufts => new() { GapShort = 2.2f, GapLong = 6.5f, SatMax = 3, SatReach = 1.6f, HeroEvery = 18f };
        }

        /// <summary>
        /// Composes the pendants of one straight ceiling run [<paramref name="x0"/>, <paramref name="x1"/>) (cells):
        /// groups of one lead and 0..SatMax small ones round it, separated by gaps that alternate short and long with
        /// jitter (never two equal gaps in a row), a hero (the biggest) at most once per <see cref="PendantStyle.HeroEvery"/>
        /// cells. A higher <paramref name="density"/> shortens the gaps; at 0 the run is bare.
        /// </summary>
        public static List<Pendant> Pendants(float x0, float x1, float density, PendantStyle style, int seed)
        {
            var list = new List<Pendant>();
            if (density <= 0f || x1 - x0 < 1f) return list;
            float k = 1f / Mathf.Max(0.2f, density);
            float x = x0 + 0.5f + U(1, 0, seed) * style.GapShort * k;
            float lastHero = x0 - style.HeroEvery * (0.4f + 0.5f * U(2, 0, seed));
            float lastGap = -1f;
            int g = 0;
            while (x < x1 - 0.5f)
            {
                // the group: a hero where enough ceiling has passed, else a lead of middle size
                bool hero = x - lastHero >= style.HeroEvery && (U(g, 3, seed) < 0.75f || x - lastHero >= style.HeroEvery * 1.5f);
                float lead = hero ? 0.85f + 0.15f * U(g, 4, seed) : 0.45f + 0.3f * U(g, 4, seed);
                if (hero) lastHero = x;
                list.Add(new Pendant { X = x, Scale = lead, Lead = true, Hero = hero });
                int sats = Mathf.Min(style.SatMax, Mathf.FloorToInt(U(g, 5, seed) * (style.SatMax + 1)) + (hero ? 1 : 0));
                float leftmost = x, rightmost = x;
                for (int s = 0; s < sats; s++)
                {
                    // alternate sides, but not always starting on the same one; each further out and smaller
                    float side = ((s + g) % 2 == 0) ? -1f : 1f;
                    float d = (0.6f + style.SatReach * U(g * 7 + s, 6, seed)) * (1f + 0.35f * (s / 2));
                    float sx = x + side * d;
                    if (sx < x0 + 0.2f || sx > x1 - 0.2f) continue;
                    float sc = lead * (0.28f + 0.3f * U(g * 7 + s, 7, seed));
                    list.Add(new Pendant { X = sx, Scale = sc, Lead = false, Hero = false });
                    leftmost = Mathf.Min(leftmost, sx); rightmost = Mathf.Max(rightmost, sx);
                }
                // the gap after the group: short or long, never the same twice running
                bool longGap = hero || U(g, 8, seed) < 0.45f;
                float gap = (longGap ? style.GapLong : style.GapShort) * (0.75f + 0.55f * U(g, 9, seed)) * k;
                if (lastGap > 0f && Mathf.Abs(gap - lastGap) < 2f) gap += gap >= lastGap ? 2.5f : -2.5f;
                gap = Mathf.Max(gap, 1.6f);
                lastGap = gap;
                x = rightmost + gap;
                g++;
            }
            list.Sort((a, b) => a.X.CompareTo(b.X));
            return list;
        }
    }
}
