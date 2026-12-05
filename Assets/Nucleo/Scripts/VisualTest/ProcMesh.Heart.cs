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
        /// A single thick crystal of the giant's heart (arte-final second pass: fewer, thicker spikes than a cluster): a
        /// six-sided prism from a buried foot (y below 0) through a shoulder to a blunt point at <paramref name="length"/>,
        /// slightly twisted, flat-shaded so each facet takes one band of the toon ramp. Base at the origin, along +y.
        /// </summary>
        public static Mesh HeartPrism(int seed, float length, float radius)
        {
            const int sides = 6;
            var v = new List<Vector3>(); var t = new List<int>();
            float tw = Hash(seed, 1, 160, 1) * 0.5f, shoulder = length * (0.6f + 0.1f * Mathf.Abs(Hash(seed, 2, 160, 1)));
            for (int i = 0; i < sides; i++)
            {
                float a = (i + tw) / sides * Mathf.PI * 2f;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.7f) * radius;
                v.Add(o * 0.8f + Vector3.down * length * 0.2f);
                v.Add(o * (1f + 0.12f * Hash(seed, i, 161, 1)) + Vector3.up * shoulder);
            }
            int tip = v.Count;
            v.Add(new Vector3(radius * 0.15f * Hash(seed, 3, 160, 1), length, 0f));
            for (int i = 0; i < sides; i++)
            {
                int lo = i * 2, hi = lo + 1, lo2 = (i + 1) % sides * 2, hi2 = lo2 + 1;
                void Tri(int x, int y, int z)
                {
                    // outward winding whatever way the ring turned: the face looks away from the axis
                    Vector3 c = (v[x] + v[y] + v[z]) / 3f;
                    if (Vector3.Dot(Vector3.Cross(v[y] - v[x], v[z] - v[x]), new Vector3(c.x, 0f, c.z)) < 0f) t.AddRange(new[] { x, z, y });
                    else t.AddRange(new[] { x, y, z });
                }
                Tri(lo, lo2, hi); Tri(hi, lo2, hi2); Tri(hi, hi2, tip);
            }
            return Flat(v, t, "HeartPrism" + seed);
        }

        /// <summary>
        /// The path of a vein: a jagged walk from <paramref name="from"/> heading along <paramref name="dir"/> (xy) for
        /// <paramref name="length"/> m in steps of about <paramref name="step"/> m, turning up to <paramref name="wander"/>
        /// radians a step (never back on itself), and moving in z from <paramref name="from"/>.z to
        /// <paramref name="zEnd"/> (a vein leaving the heart comes forward over the rock). Deterministic for a seed.
        /// </summary>
        public static List<Vector3> VeinPath(int seed, Vector3 from, Vector2 dir, float length, float step, float wander, float zEnd)
        {
            var pts = new List<Vector3> { from };
            float ang = Mathf.Atan2(dir.y, dir.x), a0 = ang;
            int n = Mathf.Max(2, Mathf.CeilToInt(length / Mathf.Max(0.1f, step)));
            var p = from;
            for (int i = 1; i <= n; i++)
            {
                ang += Hash(seed, i, 140, 1) * wander;
                ang = a0 + Mathf.Clamp(Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, ang * Mathf.Rad2Deg) * Mathf.Deg2Rad, -1.1f, 1.1f);
                float s = step * (0.75f + 0.5f * Mathf.Abs(Hash(seed, i, 141, 1)));
                p += new Vector3(Mathf.Cos(ang) * s, Mathf.Sin(ang) * s, 0f);
                p.z = Mathf.Lerp(from.z, zEnd, i / (float)n);
                pts.Add(p);
            }
            return pts;
        }
    }
}
