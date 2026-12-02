using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The building blocks of the code-built low-poly humans (the friend, <see cref="Friend"/>, and the villagers of the
    /// prologue, <see cref="Villager"/>): flat-shaded lofts and boxes, pivots, toon materials recoloured from the
    /// palette, and the two-bone limbs posed by swing angles. Model space: feet at y = 0, facing +x.
    /// </summary>
    public static class HumanKit
    {
        /// <summary>A two-bone limb: upper pivot (hip or shoulder), lower pivot (knee or elbow), and its side (-1: the
        /// -z side, the camera side when facing +x; +1: the +z side).</summary>
        public sealed class Limb { public Transform upper, lower; public float side; }

        /// <summary>A toon material cloned from <paramref name="template"/> with a four-step ramp (shadow, mid, light, high),
        /// hex colours; optional emission.</summary>
        public static Material Toon(Material template, string shadow, string mid, string light, string high, string emission = null, float emissionK = 0f)
        {
            var m = new Material(template);
            m.SetColor("_ColShadow", NucleoPalette.Hex(shadow)); m.SetColor("_ColMid", NucleoPalette.Hex(mid));
            m.SetColor("_ColLight", NucleoPalette.Hex(light)); m.SetColor("_ColHigh", NucleoPalette.Hex(high));
            m.SetFloat("_MossAmount", 0f);
            m.SetColor("_Emission", emission != null ? NucleoPalette.Hex(emission) * emissionK : Color.black);
            return m;
        }

        /// <summary>A toon material from a <see cref="HumanRamp"/> (falls back to grey stone when the ramp is empty).</summary>
        public static Material Toon(Material template, HumanRamp ramp)
        {
            var c = ramp?.colors;
            if (c == null || c.Length < 4) return Toon(template, "26232c", "3f3b45", "5f5a5c", "837b75");
            return Toon(template, c[0], c[1], c[2], c[3]);
        }

        /// <summary>One ring of a loft: (y, radius along x, radius along z, centre x).</summary>
        public static Vector4 R(float y, float rx, float rz, float cx = 0f) => new(y, rx, rz, cx);

        /// <summary>An empty transform under <paramref name="parent"/> at <paramref name="at"/>.</summary>
        public static Transform Pivot(string name, Transform parent, Vector3 at)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false);
            p.localPosition = at;
            return p;
        }

        /// <summary>A mesh part under <paramref name="parent"/>.</summary>
        public static Transform Part(Transform parent, string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go.transform;
        }

        /// <summary>Poses a limb: swing about z (positive = forward for a hanging limb), rolled about x away from the body.</summary>
        public static void SetLimb(Limb l, float upper, float lower, float spread)
        {
            l.upper.localRotation = Quaternion.Euler(-l.side * spread, 0, upper);
            l.lower.localRotation = Quaternion.Euler(0, 0, lower);
        }

        /// <summary>Smoothstep of 0..1.</summary>
        public static float Smooth(float k) => k * k * (3f - 2f * k);

        /// <summary>An axis-aligned box (flat shaded) centred on <paramref name="c"/>.</summary>
        public static Mesh Box(Vector3 c, Vector3 size)
        {
            float k = Mathf.Sqrt(2f) * 0.5f;
            var m = Loft(4, 45f, new Vector4(c.y - size.y * 0.5f, size.x * k, size.z * k, c.x), new Vector4(c.y + size.y * 0.5f, size.x * k, size.z * k, c.x));
            if (Mathf.Abs(c.z) > 1e-5f)
            {
                var v = m.vertices;
                for (int i = 0; i < v.Length; i++) v[i].z += c.z;
                m.vertices = v; m.RecalculateBounds();
            }
            return m;
        }

        /// <summary>
        /// A closed, flat-shaded loft along +y: each ring is (y, radius along x, radius along z, centre x), with
        /// <paramref name="sides"/> corners starting at <paramref name="phase"/> degrees. Faces are oriented outwards.
        /// </summary>
        public static Mesh Loft(int sides, float phase, params Vector4[] rings)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            foreach (var r in rings)
                for (int s = 0; s < sides; s++)
                {
                    float a = (phase + 360f * s / sides) * Mathf.Deg2Rad;
                    v.Add(new Vector3(r.w + Mathf.Max(0.004f, r.y) * Mathf.Cos(a), r.x, Mathf.Max(0.004f, r.z) * Mathf.Sin(a)));
                }
            void Tri(int a, int b, int c, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (Vector3.Dot(n, outward) < 0f) tris.AddRange(new[] { a, c, b }); else tris.AddRange(new[] { a, b, c });
            }
            for (int i = 0; i + 1 < rings.Length; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    float my = (rings[i].x + rings[i + 1].x) * 0.5f, mcx = (rings[i].w + rings[i + 1].w) * 0.5f;
                    Vector3 mid = (v[a] + v[b] + v[c] + v[d]) * 0.25f;
                    Vector3 o = mid - new Vector3(mcx, my, 0f);
                    Tri(a, c, d, o); Tri(a, d, b, o);
                }
            int bot = v.Count; v.Add(new Vector3(rings[0].w, rings[0].x, 0f));
            int top = v.Count; var last = rings[rings.Length - 1]; v.Add(new Vector3(last.w, last.x, 0f));
            int lo = (rings.Length - 1) * sides;
            for (int s = 0; s < sides; s++)
            {
                Tri(bot, s, (s + 1) % sides, Vector3.down);
                Tri(top, lo + s, lo + (s + 1) % sides, Vector3.up);
            }
            return ProcMesh.Flat(v, tris, "FriendLoft");
        }

        /// <summary>
        /// The walk of a two-legged human from its gait (shared by the friend and the villagers): thigh and knee angles
        /// of both legs, arm swing and the hip dip at <paramref name="phase"/> (radians).
        /// </summary>
        public static void Walk(HumanGait g, float phase, out float thighA, out float thighB, out float kneeA, out float kneeB,
                                out float armA, out float armB, out float dip)
        {
            float sw = Mathf.Sin(phase);
            thighA = g.stride * sw; thighB = -g.stride * sw;
            kneeA = -8f - g.kneeLift * Mathf.Max(0f, Mathf.Sin(phase - 0.9f));
            kneeB = -8f - g.kneeLift * Mathf.Max(0f, -Mathf.Sin(phase - 0.9f));
            armA = -g.armSwing * sw; armB = g.armSwing * sw;
            dip = -g.bob * Mathf.Abs(Mathf.Cos(phase));
        }
    }
}
