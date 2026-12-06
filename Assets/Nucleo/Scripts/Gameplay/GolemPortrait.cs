using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The inventory's golem portrait as pure rules: the in-game pixel look applied to two small renders of the real
    /// golem (colour, and normal + depth), the crop, and the cracks its vetas sit in. The render itself is done by
    /// <c>Nucleo.EditorTools.GolemPortraitBake</c> (tools/art/golem-retrato.sh), which writes the result into
    /// ui-sprites.txt as the <c>golem</c> picture and the <c>golem_cracks</c> map.
    /// <para>The look is the pixel rig's composite (NucleoComposite.shader) without the room: a pixel whose neighbour is
    /// clearly behind it is darkened (the outline of the nearer part), a convex crease is lightened, and every pixel
    /// snaps to the nearest palette entry in OKLab, lightness weighted 1.4.</para>
    /// </summary>
    public static class GolemPortrait
    {
        /// <summary>Composite constants, as in NucleoComposite.shader.</summary>
        public const float DepthEdge = 0.004f, NormalEdge = 0.75f, OutlineDark = 0.55f, CreaseLight = 1.3f;
        /// <summary>Depth (fraction of far) at or beyond which a pixel is empty.</summary>
        public const float Empty = 0.999f;

        /// <summary>The composite of one render, as palette indices (-1 = empty). <paramref name="colour"/> holds linear
        /// rgb, <paramref name="nd"/> the normal pass (xyz = normal * 0.5 + 0.5, w = depth / far, negative = no outline),
        /// both row-major from the top, <paramref name="w"/> x <paramref name="h"/>. <paramref name="palette"/> is linear rgb.</summary>
        public static int[] Composite(Vector3[] colour, Vector4[] nd, int w, int h, IReadOnlyList<Vector3> palette)
        {
            var lab = new Vector3[palette.Count];
            for (int k = 0; k < lab.Length; k++) lab[k] = Oklab(palette[k]);
            var o = new int[w * h];
            Vector4 N(int x, int y) => nd[Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1)];
            var offs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var me = N(x, y);
                    float dMe = Mathf.Abs(me.w);
                    if (dMe >= Empty) { o[y * w + x] = -1; continue; }
                    bool outline = me.w >= 0;
                    Vector3 nMe = new Vector3(me.x, me.y, me.z) * 2f - Vector3.one;
                    bool edge = false, crease = false;
                    foreach (var d in offs)
                    {
                        // rows run from the top here, the shader's from the bottom: flip the neighbour's y for the crease side
                        var on = N(x + d.x, y - d.y);
                        float dN = Mathf.Abs(on.w);
                        if (outline && dN - dMe > DepthEdge) edge = true;
                        Vector3 nN = new Vector3(on.x, on.y, on.z) * 2f - Vector3.one;
                        if (outline && on.w >= 0 && Mathf.Abs(dN - dMe) < DepthEdge && Vector3.Dot(nMe, nN) < NormalEdge
                            && Vector3.Dot(nN - nMe, new Vector3(d.x, d.y, 0)) < 0) crease = true;
                    }
                    var c = colour[y * w + x];
                    if (edge) c *= OutlineDark; else if (crease) c *= CreaseLight;
                    o[y * w + x] = Nearest(Oklab(c), lab);
                }
            return o;
        }

        /// <summary>Single pixels whose four neighbours are all one other colour take that colour (render noise that
        /// reads as dirt at the portrait's size). Empty pixels and pixels of <paramref name="keep"/> stay.</summary>
        public static int[] Despeckle(int[] idx, int w, int h, Func<int, bool> keep = null)
        {
            var o = (int[])idx.Clone();
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int c = idx[y * w + x];
                    if (c < 0 || keep != null && keep(c)) continue;
                    int a = idx[y * w + x - 1];
                    if (a < 0 || a == c) continue;
                    if (idx[y * w + x + 1] == a && idx[(y - 1) * w + x] == a && idx[(y + 1) * w + x] == a) o[y * w + x] = a;
                }
            return o;
        }

        /// <summary>The smallest rectangle holding every non-empty pixel (x, y, width, height; zero size when none).</summary>
        public static RectInt Bounds(int[] idx, int w, int h)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (idx[y * w + x] >= 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            return x1 < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        /// <summary><paramref name="idx"/> cut to <paramref name="r"/>.</summary>
        public static int[] Crop(int[] idx, int w, RectInt r)
        {
            var o = new int[r.width * r.height];
            for (int y = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++) o[y * r.width + x] = idx[(r.y + y) * w + r.x + x];
            return o;
        }

        /// <summary>
        /// Where the vetas sit: <paramref name="n"/> crack pixels (<paramref name="isCrack"/>) spread over the figure as
        /// far from each other as they can be, none within <paramref name="clear"/> px of <paramref name="core"/> (the
        /// chest's own light), ordered like the arch of slots round the golem (<see cref="Inventory.Arc"/>: from the
        /// lower left, over the top, to the lower right of <paramref name="centre"/>), so slot k and crack k face each
        /// other. Fewer when there are fewer crack pixels.
        /// </summary>
        public static List<Vector2Int> CrackAnchors(int[] idx, int w, int h, Func<int, bool> isCrack, int n, Vector2 core, float clear, Vector2 centre)
        {
            var cand = new List<Vector2Int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int c = idx[y * w + x];
                    if (c >= 0 && isCrack(c) && (new Vector2(x, y) - core).magnitude > clear) cand.Add(new Vector2Int(x, y));
                }
            var pick = new List<Vector2Int>();
            if (cand.Count == 0 || n <= 0) return pick;
            // farthest-point sampling from the crack farthest from the core: deterministic, spread over the body
            Vector2Int first = cand[0]; float best = -1f;
            foreach (var p in cand) { float d = (p - core).sqrMagnitude; if (d > best) { best = d; first = p; } }
            pick.Add(first);
            var dist = new float[cand.Count];
            for (int i = 0; i < cand.Count; i++) dist[i] = (cand[i] - first).sqrMagnitude;
            while (pick.Count < n)
            {
                int bi = -1; float bd = 0f;
                for (int i = 0; i < cand.Count; i++) if (dist[i] > bd) { bd = dist[i]; bi = i; }
                if (bi < 0) break;
                pick.Add(cand[bi]);
                for (int i = 0; i < cand.Count; i++) dist[i] = Mathf.Min(dist[i], (cand[i] - cand[bi]).sqrMagnitude);
            }
            pick.Sort((a, b) => ArcAngle(b, centre).CompareTo(ArcAngle(a, centre)));
            return pick;
        }

        /// <summary>Angle of <paramref name="p"/> round <paramref name="centre"/> on the arch's scale (degrees, y up,
        /// counter-clockwise from the right, in (-90, 270]): the seam is straight down, so everything left of it comes
        /// first (205 is the arch's lower left, 90 its top) and everything right of it last (-25 its lower right).</summary>
        public static float ArcAngle(Vector2 p, Vector2 centre)
        {
            float a = Mathf.Atan2(-(p.y - centre.y), p.x - centre.x) * Mathf.Rad2Deg;
            if (a <= -90f) a += 360f;
            return a;
        }

        /// <summary>The pixel-art rows of a picture: one character per pixel, '.' empty.</summary>
        public static List<string> Rows(int[] idx, int w, int h, IReadOnlyList<char> chars)
        {
            var rows = new List<string>(h);
            var sb = new System.Text.StringBuilder(w);
            for (int y = 0; y < h; y++)
            {
                sb.Clear();
                for (int x = 0; x < w; x++) { int c = idx[y * w + x]; sb.Append(c < 0 ? '.' : chars[c]); }
                rows.Add(sb.ToString());
            }
            return rows;
        }

        /// <summary>The rows of a piece map of <paramref name="w"/> x <paramref name="h"/> with the anchor k marked by
        /// its number (1-9, then A-Z) and '.' elsewhere.</summary>
        public static List<string> AnchorRows(IReadOnlyList<Vector2Int> anchors, int w, int h)
        {
            var g = new char[h][];
            for (int y = 0; y < h; y++) { g[y] = new char[w]; for (int x = 0; x < w; x++) g[y][x] = '.'; }
            for (int k = 0; k < anchors.Count && k < 35; k++)
            {
                var a = anchors[k];
                if (a.x >= 0 && a.y >= 0 && a.x < w && a.y < h) g[a.y][a.x] = k < 9 ? (char)('1' + k) : (char)('A' + k - 9);
            }
            var rows = new List<string>(h);
            foreach (var r in g) rows.Add(new string(r));
            return rows;
        }

        /// <summary>The anchors of a piece map as written by <see cref="AnchorRows"/> (PieceMap numbers 1..), in order;
        /// the k-th entry is the pixel numbered k + 1. Missing numbers end the list.</summary>
        public static List<Vector2Int> Anchors(int[] map, int w, int h)
        {
            var found = new Dictionary<int, Vector2Int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int v = map[y * w + x];
                    if (v > 0 && !found.ContainsKey(v)) found[v] = new Vector2Int(x, y);
                }
            var list = new List<Vector2Int>();
            for (int k = 1; found.TryGetValue(k, out var p); k++) list.Add(p);
            return list;
        }

        static int Nearest(Vector3 lab, Vector3[] pal)
        {
            int best = 0; float be = float.MaxValue;
            for (int k = 0; k < pal.Length; k++)
            {
                var d = lab - pal[k]; d.x *= 1.4f;
                float e = Vector3.Dot(d, d);
                if (e < be) { be = e; best = k; }
            }
            return best;
        }

        /// <summary>OKLab of a linear rgb colour (as NucleoPalette.LinearToOklab and the composite).</summary>
        public static Vector3 Oklab(Vector3 c)
        {
            float l = 0.4122214708f * c.x + 0.5363325363f * c.y + 0.0514459929f * c.z;
            float m = 0.2119034982f * c.x + 0.6806995451f * c.y + 0.1073969566f * c.z;
            float s = 0.0883024619f * c.x + 0.2817188376f * c.y + 0.6299787005f * c.z;
            l = Mathf.Pow(Mathf.Max(l, 0f), 1f / 3f); m = Mathf.Pow(Mathf.Max(m, 0f), 1f / 3f); s = Mathf.Pow(Mathf.Max(s, 0f), 1f / 3f);
            return new Vector3(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
        }
    }
}
