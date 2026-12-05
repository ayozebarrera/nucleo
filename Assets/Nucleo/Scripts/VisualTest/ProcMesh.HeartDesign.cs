using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// Hand-authored pieces of the giant's heart proposals (corazon-n3, 2026-12-05; design/arte/luz-zonas.md "Tres
    /// propuestas"). Every shape is an authored outline (in units of the heart's radius) turned into flat-shaded facets,
    /// so the toon ramp gives each facet one flat band: no noise, no scatter. Meshes are built in the space of the caller
    /// (room space), so a shader can measure distances from the heart in object space (NucleoToon _BeatWave).
    /// </summary>
    public static partial class ProcMesh
    {
        /// <summary>
        /// A faceted slab from an outline: the outline at z 0, a ring pulled toward <paramref name="apex"/> (share
        /// <paramref name="ring"/>) and raised toward the camera (-z), and the apex raised by <paramref name="lift"/>; its
        /// sides run back by <paramref name="depth"/>. Outline and apex in units, scaled by <paramref name="scale"/>
        /// about <paramref name="at"/>.
        /// </summary>
        public static Mesh FacetSlab(IList<Vector2> outline, Vector3 at, float scale, Vector2 apex, float ring, float lift, float depth)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int n = outline.Count;
            Vector3 P(Vector2 q, float z) => at + new Vector3(q.x * scale, q.y * scale, z);
            for (int i = 0; i < n; i++) v.Add(P(outline[i], 0f));
            for (int i = 0; i < n; i++) v.Add(P(Vector2.Lerp(apex, outline[i], ring), -lift * 0.7f));
            int ap = v.Count; v.Add(P(apex, -lift));
            int bk = v.Count; for (int i = 0; i < n; i++) v.Add(P(outline[i], depth));
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Tri(v, t, i, j, n + j, Vector3.back); Tri(v, t, i, n + j, n + i, Vector3.back);
                Tri(v, t, n + i, n + j, ap, Vector3.back);
                var mid = (outline[i] + outline[j]) * 0.5f - apex;
                var outv = new Vector3(mid.x, mid.y, 0f);
                Tri(v, t, i, j, bk + j, outv); Tri(v, t, i, bk + j, bk + i, outv);
            }
            return Flat(v, t, "FacetSlab");
        }

        /// <summary>A flat polygon facing the camera (fan from its centroid; the outline must be star-shaped from it).</summary>
        public static Mesh FlatPoly(IList<Vector2> outline, Vector3 at, float scale)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            var c = Vector2.zero; foreach (var q in outline) c += q; c /= outline.Count;
            v.Add(at + new Vector3(c.x * scale, c.y * scale, 0f));
            foreach (var q in outline) v.Add(at + new Vector3(q.x * scale, q.y * scale, 0f));
            for (int i = 0; i < outline.Count; i++) Tri(v, t, 0, 1 + i, 1 + (i + 1) % outline.Count, Vector3.back);
            return Flat(v, t, "FlatPoly");
        }

        /// <summary>
        /// A carved stone ring of <paramref name="sides"/> straight sides (never round): outer edge, a raised ridge between
        /// the edges, inner edge, so each side shows two bevels in two bands. Radii in m, rotated by <paramref name="rot"/>
        /// degrees, sides running back by <paramref name="depth"/>.
        /// </summary>
        public static Mesh CarvedRing(int sides, float rOut, float rIn, float lift, float depth, Vector3 at, float rot)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 P(float r, int i, float z)
            {
                float a = (i / (float)sides * 360f + rot) * Mathf.Deg2Rad;
                return at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            }
            float rMid = (rOut + rIn) * 0.5f;
            for (int i = 0; i < sides; i++) { v.Add(P(rOut, i, 0f)); v.Add(P(rMid, i, -lift)); v.Add(P(rIn, i, 0f)); v.Add(P(rOut, i, depth)); v.Add(P(rIn, i, depth)); }
            for (int i = 0; i < sides; i++)
            {
                int a = i * 5, b = (i + 1) % sides * 5;
                Tri(v, t, a, b, b + 1, Vector3.back); Tri(v, t, a, b + 1, a + 1, Vector3.back);
                Tri(v, t, a + 1, b + 1, b + 2, Vector3.back); Tri(v, t, a + 1, b + 2, a + 2, Vector3.back);
                var mid = (v[a] + v[b]) * 0.5f - at; mid.z = 0f;
                Tri(v, t, a, b, b + 3, mid); Tri(v, t, a, b + 3, a + 3, mid);
                Tri(v, t, a + 2, b + 2, b + 4, -mid); Tri(v, t, a + 2, b + 4, a + 4, -mid);
            }
            return Flat(v, t, "CarvedRing");
        }

        /// <summary>The outline grown outward by <paramref name="d"/> units (negative shrinks it), mitred at the corners.</summary>
        public static Vector2[] Dilate(IList<Vector2> outline, float d)
        {
            int n = outline.Count;
            float area = 0f;
            for (int i = 0; i < n; i++) { var a = outline[i]; var b = outline[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            float s = area > 0f ? 1f : -1f; // counter-clockwise: the outward normal of an edge (dx, dy) is (dy, -dx)
            var r = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var p = outline[(i + n - 1) % n]; var q = outline[i]; var nx = outline[(i + 1) % n];
                var e0 = (q - p).normalized; var e1 = (nx - q).normalized;
                var n0 = new Vector2(e0.y, -e0.x) * s; var n1 = new Vector2(e1.y, -e1.x) * s;
                var m = (n0 + n1); m = m.sqrMagnitude < 1e-6f ? n0 : m.normalized;
                float k = Mathf.Max(0.5f, Vector2.Dot(m, n0));
                r[i] = q + m * (d / k);
            }
            return r;
        }

        /// <summary>A right half (top to bottom, x ≥ 0) mirrored into a whole outline (counter-clockwise).</summary>
        public static Vector2[] Mirrored(IList<Vector2> rightHalf)
        {
            var r = new List<Vector2>();
            for (int i = rightHalf.Count - 1; i >= 0; i--) r.Add(rightHalf[i]);
            for (int i = 1; i < rightHalf.Count - 1; i++) r.Add(new Vector2(-rightHalf[i].x, rightHalf[i].y));
            return r.ToArray();
        }

        static void Tri(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 outward)
        {
            var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, outward) < 0f) t.AddRange(new[] { a, c, b }); else t.AddRange(new[] { a, b, c });
        }
    }
}
