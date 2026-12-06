using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Where the moon stands in the rooms of one scene (or every sky room with scene ""): room x (m) and height
    /// as a share of the room's height.</summary>
    [Serializable]
    public sealed class SkyMoonSpot
    {
        /// <summary>Room scene this spot is for ("" = any).</summary>
        public string scene = "";
        /// <summary>Room-space x (m) of the moon's centre.</summary>
        public float x = 20f;
        /// <summary>Height of the moon's centre as a share of the room's height.</summary>
        public float y = 0.86f;
    }

    /// <summary>The cloud groups of the rooms of one scene (or of every sky room with scene "").</summary>
    [Serializable]
    public sealed class SkyCloudSet
    {
        /// <summary>Room scene ("" = any).</summary>
        public string scene = "";
        /// <summary>How many groups drift across the room; the salt makes this set's shapes its own.</summary>
        public int count = 3, salt = 1;
        /// <summary>Band the groups' bases sit in, as shares of the room's height.</summary>
        public float yFrom = 0.7f, yTo = 0.82f;
        /// <summary>Width and height range of a group's body (m; wisps trail past the width).</summary>
        public float widthMin = 5f, widthMax = 9f, heightMin = 0.8f, heightMax = 1.6f;
        /// <summary>Drift speed (m/s, + to the right) and its spread between groups (share).</summary>
        public float speed = 0.06f, speedSpread = 0.4f;
    }

    /// <summary>The night sky of rooms open to it (cielo, audit 2026-12-05 row 10): a pixel moon, drifting cloud groups
    /// and twinkling stars. Every number lives in the biome json ("nightSky"); colours are hex from the palette.</summary>
    [Serializable]
    public sealed class NightSkyLook
    {
        /// <summary>Why the values are what they are (free text).</summary>
        public string note = "";
        /// <summary>Moon spots per scene; none = the hashed spot of the room (old behaviour).</summary>
        public SkyMoonSpot[] moons = Array.Empty<SkyMoonSpot>();
        /// <summary>Disc radius (m, at the moon's depth) and the glow's reach past the disc (in disc radii).</summary>
        public float moonRadius = 0.75f, glowReach = 1.6f;
        /// <summary>Lit share of the disc's width (1 = full moon, 0.8 = gibbous: a crescent of shade on the far side).</summary>
        public float moonLit = 0.8f;
        /// <summary>Speed (noise units/s) of the thin cloud drifting across the moon's glow.</summary>
        public float wispSpeed = 0.05f;
        /// <summary>Disc, shade (terminator and craters), near glow, far glow (hex, palette).</summary>
        public string[] moonColors = { "e8f4e8", "a8c4a4", "4a8a88", "2a5f6e" };
        /// <summary>Cloud shade (underside, away from the moon), body, lit rim (hex, palette).</summary>
        public string[] cloudColors = { "2a5f6e", "4a8a88", "8fb8a2" };
        /// <summary>Cloud groups per scene.</summary>
        public SkyCloudSet[] clouds = Array.Empty<SkyCloudSet>();
        /// <summary>Star colours: bright, dim (hex, palette).</summary>
        public string[] starColors = { "e8f4e8", "8fb8a2" };
        /// <summary>Star size (m) and twinkle rate range (rad/s, each star its own).</summary>
        public float starSize = 0.07f, twinkleMin = 0.5f, twinkleMax = 1.9f;

        /// <summary>The moon spot for a room scene: the scene's own, else the "" one, else null.</summary>
        public SkyMoonSpot MoonFor(string scene)
        {
            SkyMoonSpot any = null;
            foreach (var m in moons)
            {
                if (m == null) continue;
                if (!string.IsNullOrEmpty(scene) && m.scene == scene) return m;
                if (string.IsNullOrEmpty(m.scene)) any = m;
            }
            return any;
        }

        /// <summary>The cloud set for a room scene: the scene's own, else the "" one, else null.</summary>
        public SkyCloudSet CloudsFor(string scene)
        {
            SkyCloudSet any = null;
            foreach (var c in clouds)
            {
                if (c == null) continue;
                if (!string.IsNullOrEmpty(scene) && c.scene == scene) return c;
                if (string.IsNullOrEmpty(c.scene)) any = c;
            }
            return any;
        }
    }

    /// <summary>Pure logic of the night sky: cloud shapes as pixel cells, their mesh, the moon's clearance from
    /// silhouettes and the stars' twinkle. NucleoLight modes 14 (moon), 15 (cloud) and 16 (star).</summary>
    public static class NightSky
    {
        /// <summary>NucleoLight modes of the moon, a cloud and a star. The old disc-and-halo moon (mode 6) is gone.</summary>
        public const float MoonMode = 14f, CloudMode = 15f, StarMode = 16f;
        /// <summary>A cloud cell (m): about two screen pixels at the sky's depth.</summary>
        public const float Cell = 0.125f;
        /// <summary>Cell levels: empty, shade, body, lit.</summary>
        public const byte Empty = 0, Shade = 1, Body = 2, Lit = 3;
        /// <summary>Distance (m) from the camera to the play plane (ZoneGame.PlaneDistance).</summary>
        public const float CameraDistance = 30f;

        static float H(int a, int b, int seed)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        /// <summary>One cloud group as cells [x, y] (y up), <paramref name="cols"/> × <paramref name="rows"/> for its
        /// body plus room for wisps on both sides. A flat ragged base, a cumulus top of 3-5 uneven lobes, broken edges,
        /// a few holes, loose fragments and thin trailing wisps; lit (level 3) on the side of <paramref name="moonSide"/>
        /// (+1 the moon to the right) and on top, shaded underneath and on the far side.</summary>
        public static byte[,] CloudCells(int seed, int cols, int rows, int moonSide)
        {
            cols = Mathf.Max(cols, 12); rows = Mathf.Max(rows, 5);
            int pad = Mathf.Max(4, cols / 3), W = cols + pad * 2, Hh = rows + 3;
            var c = new byte[W, Hh];
            // lobes: uneven widths and heights, the tallest off centre so no group is symmetric
            int nl = 3 + (int)(H(1, 0, seed) * 3f);
            var lc = new float[nl]; var lw = new float[nl]; var lh = new float[nl];
            int tall = (int)(H(2, 0, seed) * nl) % nl;
            if (nl % 2 == 1 && tall == nl / 2) tall = (tall + 1) % nl;
            for (int i = 0; i < nl; i++)
            {
                float u = (i + 0.5f) / nl + (H(i, 3, seed) - 0.5f) * 0.4f / nl;
                lc[i] = pad + u * cols;
                lw[i] = Mathf.Min(cols * (0.08f + 0.08f * H(i, 4, seed)), cols / (float)nl * 0.58f); // apart: dips between lobes
                lh[i] = rows * (i == tall ? 0.92f + 0.08f * H(i, 5, seed) : 0.52f + 0.3f * H(i, 5, seed));
            }
            float x0 = float.MaxValue, x1 = float.MinValue;
            for (int i = 0; i < nl; i++) { x0 = Mathf.Min(x0, lc[i] - lw[i] * 0.9f); x1 = Mathf.Max(x1, lc[i] + lw[i] * 0.9f); }
            // the body under the lobes: a low slab joining them, its ends tapering (shorter on the trailing side)
            float slab = rows * (0.3f + 0.1f * H(9, 9, seed));
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f;
                if (fx < x0 || fx > x1) continue;
                float t = slab * Mathf.Clamp01(Mathf.Min(fx - x0, x1 - fx) / 3f);
                for (int i = 0; i < nl; i++)
                {
                    float q = (fx - lc[i]) / lw[i];
                    if (q * q < 1f) t = Mathf.Max(t, slab * 0.6f + (lh[i] - slab * 0.6f) * Mathf.Sqrt(1f - q * q));
                }
                // a little unevenness on the rim, in steps of a few cells (pixel lumps, not noise)
                t += (H(x / 3, 6, seed) - 0.5f) * 1.2f;
                int top = Mathf.RoundToInt(t);
                // the base: flat, a cell up here and there toward the ends (a ragged line, not a ruled one)
                int b = (fx - x0 < 4f || x1 - fx < 4f) && H(x / 2, 7, seed) > 0.5f ? 1 : 0;
                for (int y = b; y < Mathf.Min(top, Hh); y++) c[x, y] = Body;
            }
            // light, on the lobes' own shape (before the bites, so a notch does not light its neighbours): from the moon's
            // side, shade underneath and on the far side
            var outside = Outside(c);
            var s = (byte[,])c.Clone();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < Hh; y++)
                {
                    if (s[x, y] == Empty) continue;
                    bool Out(int px, int py) => px < 0 || py < 0 || px >= W || py >= Hh || outside[px, py];
                    int lowest = y; while (lowest > 0 && s[x, lowest - 1] != Empty) lowest--;
                    bool up = Out(x, y + 1), toMoon = Out(x + moonSide, y) || Out(x + 2 * moonSide, y), away = Out(x - moonSide, y);
                    if (y - lowest < 1 && lowest <= 1) c[x, y] = Shade;               // the flat underside
                    else if (toMoon && y >= 2) c[x, y] = Lit;                          // the slopes facing the moon, two cells deep
                    else if (up && y >= rows * 0.5f && H(x * 7 + y, 30, seed) < 0.15f) c[x, y] = Lit; // a glint here and there on top
                    else if (away && y < rows * 0.55f) c[x, y] = Shade;
                    else c[x, y] = Body;
                }
            // broken edges: bites out of the upper rim and the ends, a lump above it here and there
            var o = (byte[,])c.Clone();
            for (int x = 0; x < W; x++)
                for (int y = 2; y < Hh; y++)
                {
                    bool filled = o[x, y] != Empty;
                    if (filled && Get(o, x, y + 1) == Empty && H(x * 31 + y, 8, seed) < 0.22f) c[x, y] = Empty;
                    else if (filled && (Get(o, x - 1, y) == Empty || Get(o, x + 1, y) == Empty) && H(x * 29 + y, 10, seed) < 0.3f) c[x, y] = Empty;
                    else if (!filled && Get(o, x, y - 1) != Empty && Get(o, x - 1, y - 1) != Empty && Get(o, x + 1, y - 1) != Empty && H(x * 17 + y, 9, seed) < 0.12f) c[x, y] = o[x, y - 1];
                }
            // the base: flat but not ruled, a few cells missing from its bottom row and a few hanging under it
            for (int x = 0; x < W; x++)
            {
                if (c[x, 0] != Empty && c[x, 1] != Empty && H(x / 2, 31, seed) < 0.18f) c[x, 0] = Empty;
            }
            // loose fragments: small pieces off the top and the trailing end
            int nf = 2 + (int)(H(11, 0, seed) * 3f);
            for (int f = 0; f < nf; f++)
            {
                bool trail = H(f, 13, seed) < 0.6f;
                int fw = 2 + (int)(H(f, 15, seed) * 4f);
                int fx = trail ? (moonSide > 0 ? (int)x0 - fw - 2 - (int)(H(f, 12, seed) * pad * 0.5f) : (int)x1 + 2 + (int)(H(f, 12, seed) * pad * 0.5f))
                               : (int)(x0 + (x1 - x0) * (0.2f + 0.6f * H(f, 12, seed)));
                int fy = trail ? 1 + (int)(H(f, 14, seed) * rows * 0.4f) : 0;
                if (!trail) { while (fy < Hh - 1 && Get(c, fx, fy) != Empty) fy++; fy += 1; }
                for (int x = fx; x < fx + fw; x++) for (int y = fy; y < fy + (fw > 3 ? 2 : 1); y++) if (!(y == fy + 1 && (x == fx || x == fx + fw - 1))) Set(c, x, y, Body);
            }
            // wisps: thin, broken streaks trailing from the base on the side away from the moon (one shorter ahead)
            int nw = 2 + (int)(H(16, 0, seed) * 2f);
            for (int w = 0; w < nw; w++)
            {
                int dir = w == 0 ? -moonSide : (H(w, 17, seed) < 0.6f ? -moonSide : moonSide);
                int y = (int)(H(w, 18, seed) * rows * 0.35f);
                int start = dir < 0 ? (int)x0 + 1 : (int)x1 - 1;
                int len = (int)(pad * (0.6f + 0.6f * H(w, 19, seed)) * (dir == -moonSide ? 1f : 0.5f));
                for (int k = 0; k < len; k++)
                {
                    if (H(k / 2, 20 + w, seed) < 0.15f + 0.55f * k / Mathf.Max(1, len)) continue; // thinner toward the tip
                    Set(c, start + dir * k, y, Body);
                }
            }
            return c;
        }

        /// <summary>Empty cells reachable from the grid's border (the open sky, not a hole inside the group).</summary>
        static bool[,] Outside(byte[,] c)
        {
            int W = c.GetLength(0), Hh = c.GetLength(1);
            var o = new bool[W, Hh]; var q = new Queue<(int, int)>();
            void Push(int x, int y) { if (x >= 0 && y >= 0 && x < W && y < Hh && !o[x, y] && c[x, y] == Empty) { o[x, y] = true; q.Enqueue((x, y)); } }
            for (int x = 0; x < W; x++) { Push(x, 0); Push(x, Hh - 1); }
            for (int y = 0; y < Hh; y++) { Push(0, y); Push(W - 1, y); }
            while (q.Count > 0) { var (x, y) = q.Dequeue(); Push(x + 1, y); Push(x - 1, y); Push(x, y + 1); Push(x, y - 1); }
            return o;
        }

        static byte Get(byte[,] c, int x, int y) => x < 0 || y < 0 || x >= c.GetLength(0) || y >= c.GetLength(1) ? Empty : c[x, y];
        static void Set(byte[,] c, int x, int y, byte v) { if (x >= 0 && y >= 0 && x < c.GetLength(0) && y < c.GetLength(1) && c[x, y] == Empty) c[x, y] = v; }

        /// <summary>The cells as one mesh, horizontally centred on x 0 with the base at y 0: one quad per run of equal
        /// level on a row; uv1.x carries the level (NucleoLight mode 15 picks the colour).</summary>
        public static Mesh CloudMesh(byte[,] cells, float cell)
        {
            int W = cells.GetLength(0), Hh = cells.GetLength(1);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Vector4>(); var t = new List<int>();
            float ox = -W * cell * 0.5f;
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W;)
                {
                    byte l = cells[x, y];
                    int e = x + 1; while (e < W && cells[e, y] == l) e++;
                    if (l != Empty)
                    {
                        int b = v.Count;
                        float a0 = ox + x * cell, a1 = ox + e * cell, y0 = y * cell, y1 = (y + 1) * cell;
                        v.Add(new Vector3(a0, y0, 0f)); v.Add(new Vector3(a1, y0, 0f)); v.Add(new Vector3(a0, y1, 0f)); v.Add(new Vector3(a1, y1, 0f));
                        for (int k = 0; k < 4; k++) { uv.Add(new Vector2(k & 1, k >> 1)); c.Add(new Vector4(l, 0f, 0f, 0f)); }
                        t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                    }
                    x = e;
                }
            var m = new Mesh { name = "Cloud" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>Where x (room metres) at depth z (room z, the play plane at 0) shows on screen, as an angle-like
        /// offset from a camera at <paramref name="camX"/>.</summary>
        public static float ScreenX(float x, float z, float camX) => (x - camX) / (z + CameraDistance);

        /// <summary>True when the moon (centre x, disc radius r plus its glow, depth z) never covers any of
        /// <paramref name="silhouettes"/> (x, half width, depth) for every camera x from <paramref name="camFrom"/> to
        /// <paramref name="camTo"/> (parallax: the far moon and a nearer tower slide past each other).</summary>
        public static bool MoonClear(float moonX, float r, float moonZ, IEnumerable<(float x, float halfW, float z)> silhouettes, float camFrom, float camTo)
        {
            foreach (var s in silhouettes)
                for (float cx = camFrom; cx <= camTo + 0.01f; cx += 0.5f)
                {
                    float gap = Mathf.Abs(ScreenX(moonX, moonZ, cx) - ScreenX(s.x, s.z, cx));
                    if (gap < r / (moonZ + CameraDistance) + s.halfW / (s.z + CameraDistance)) return false;
                }
            return true;
        }

        /// <summary>A star's twinkle rate (rad/s) from its seed (0-1): spread over [min, max] so no two keep step
        /// (NucleoLight mode 16 uses the same formula).</summary>
        public static float TwinkleRate(float seed, float min, float max) => Mathf.Lerp(min, max, Frac(seed * 7.31f));

        /// <summary>A star's twinkle phase (rad) from its seed (NucleoLight mode 16).</summary>
        public static float TwinklePhase(float seed) => Frac(seed * 13.7f) * 6.2831853f;

        static float Frac(float x) => x - Mathf.Floor(x);
    }
}
