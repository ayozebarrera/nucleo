using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    public static partial class ProcMesh
    {
        /// <summary>
        /// A vein of light (the giant's heart, N3 and N1, arte-final 2026-12-05): a five-sided tube along
        /// <paramref name="path"/>, thinning from <paramref name="r0"/> at its first point to <paramref name="r1"/> at its
        /// last, flat-shaded so the toon ramp gives each side one band. A few sides only: at the background's depth it
        /// reads as a line of a pixel or two with a lit edge, never a smooth gradient. Deterministic for a path.
        /// </summary>
        public static Mesh Vein(IReadOnlyList<Vector3> path, float r0, float r1)
        {
            const int sides = 5;
            var v = new List<Vector3>(); var t = new List<int>();
            int n = path.Count;
            if (n < 2) return new Mesh { name = "Vein" };
            for (int i = 0; i < n; i++)
            {
                var dir = (i < n - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1]);
                if (i > 0 && i < n - 1) dir = (path[i + 1] - path[i - 1]);
                dir = dir.sqrMagnitude < 1e-6f ? Vector3.up : dir.normalized;
                var side = Vector3.Cross(dir, Vector3.forward);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                side.Normalize();
                var fwd = Vector3.Cross(side, dir);
                float r = Mathf.Lerp(r0, r1, i / (float)(n - 1));
                for (int j = 0; j < sides; j++)
                {
                    float a = (j + 0.5f) / sides * Mathf.PI * 2f;
                    v.Add(path[i] + (side * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * r);
                }
                if (i == 0) continue;
                for (int j = 0; j < sides; j++)
                {
                    int a0 = (i - 1) * sides + j, a1 = (i - 1) * sides + (j + 1) % sides, b0 = a0 + sides, b1 = a1 + sides;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            }
            return Flat(v, t, "Vein");
        }

        /// <summary>
        /// A flat crack of light on a rock face (the corruption's veins, venas-corrupcion): a strip facing the camera at
        /// depth <paramref name="z"/> along the polyline <paramref name="pts"/>, <paramref name="halfW"/> wide at each point
        /// (mitred at the joints), closing to a point just past its last one. uv.x carries <paramref name="dist"/> (m along
        /// the veins from their origin: the pulse runs out along it).
        /// </summary>
        public static Mesh VeinStrip(IReadOnlyList<Vector2> pts, IReadOnlyList<float> halfW, IReadOnlyList<float> dist, float z)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            int n = pts.Count;
            if (n < 2) return new Mesh { name = "VeinStrip" };
            for (int i = 0; i < n; i++)
            {
                var a = i > 0 ? (pts[i] - pts[i - 1]).normalized : Vector2.zero;
                var b = i < n - 1 ? (pts[i + 1] - pts[i]).normalized : Vector2.zero;
                var dir = (a + b).sqrMagnitude > 1e-6f ? (a + b).normalized : (b.sqrMagnitude > 0f ? b : a);
                var side = new Vector2(-dir.y, dir.x);
                // mitre: keep the strip's width across a bend
                float k = 1f / Mathf.Max(0.5f, Vector2.Dot(side, new Vector2(-(b.sqrMagnitude > 0f ? b : a).y, (b.sqrMagnitude > 0f ? b : a).x)));
                var p = pts[i];
                v.Add(new Vector3(p.x + side.x * halfW[i] * k, p.y + side.y * halfW[i] * k, z));
                v.Add(new Vector3(p.x - side.x * halfW[i] * k, p.y - side.y * halfW[i] * k, z));
                uv.Add(new Vector2(dist[i], 0f)); uv.Add(new Vector2(dist[i], 0f));
            }
            // the tip: a point a little past the last one
            var last = pts[n - 1]; var end = (pts[n - 1] - pts[n - 2]).normalized;
            var tip = last + end * halfW[n - 1] * 2.5f;
            v.Add(new Vector3(tip.x, tip.y, z)); uv.Add(new Vector2(dist[n - 1] + halfW[n - 1] * 2.5f, 0f));
            void Tri(int i0, int i1, int i2)
            {
                // wound to face the camera (-z)
                if (Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]).z > 0f) t.AddRange(new[] { i0, i2, i1 });
                else t.AddRange(new[] { i0, i1, i2 });
            }
            for (int i = 0; i < n - 1; i++)
            {
                int l0 = i * 2, r0 = l0 + 1, l1 = l0 + 2, r1 = l0 + 3;
                Tri(l0, r0, l1); Tri(l1, r0, r1);
            }
            Tri((n - 1) * 2, (n - 1) * 2 + 1, v.Count - 1);
            return Flat(v, t, "VeinStrip", uv);
        }
    }
}
