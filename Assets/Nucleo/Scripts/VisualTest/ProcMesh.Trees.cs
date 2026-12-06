using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// More background tree silhouettes (auditoría 2026-12-05, row 14): the "lollipop" tree (a trunk with a round stack
    /// of blobs) repeated along the middle ground. These keep the same soft blobs and bark tubes, the same shared dome
    /// normal and the same flattening in depth (<see cref="CrownDepthKept"/>), so they sit in the same toon look; what
    /// changes is the outline: crowns in flat pads and lopsided clumps, a snapped top, two leaders, a fallen trunk, a bare
    /// tree with a few tufts, and an old giant for a room's hero mass.
    /// </summary>
    public static partial class ProcMesh
    {
        /// <summary>The tree kinds built here (besides round, tall and lean): see <see cref="WildTree"/>.</summary>
        public static readonly string[] WildKinds = { "tiers", "broken", "fork", "sparse", "fallen", "ancient" };

        /// <summary>True for a kind <see cref="WildTree"/> builds.</summary>
        public static bool IsWildKind(string kind) => System.Array.IndexOf(WildKinds, kind) >= 0;

        static List<Vector3> Bend(Vector3 a, Vector3 b, Vector3 bow, int n)
        {
            var list = new List<Vector3>(n + 1);
            for (int j = 0; j <= n; j++)
            {
                float t = j / (float)n;
                list.Add(Vector3.Lerp(a, b, t) + bow * Mathf.Sin(t * Mathf.PI));
            }
            return list;
        }

        /// <summary>A canopy pad: a few soft blobs spread sideways (wider than tall), sizes falling off unevenly from a
        /// lead that sits off centre, so the outline is lumpy and never a circle.</summary>
        static void Pad(Builder b, Vector3 c, float w, float th, int seed, Vector3 group, float flat = 0.5f)
        {
            int n = 3 + (Hash(seed, 1, 5, 7) > 0f ? 1 : 0);
            float lead = Hash(seed, 2, 5, 7) * 0.5f; // where along the pad the biggest blob sits (-0.5..0.5)
            for (int i = 0; i < n; i++)
            {
                float u = (i / (float)(n - 1)) * 2f - 1f;
                float x = (u * 0.62f + 0.12f * Hash(i, seed, 6, 7)) * w * 0.5f;
                float size = Mathf.Clamp(1f - 0.55f * Mathf.Abs(u - lead) + 0.15f * Hash(i, seed, 7, 7), 0.35f, 1.1f);
                var r = new Vector3(w * 0.3f * size, th * (0.6f + 0.4f * Mathf.Abs(Hash(i, seed, 8, 7))) * size, w * 0.22f * size);
                var p = c + new Vector3(x, th * 0.35f * Hash(i, seed, 9, 7) + th * 0.25f * (size - 0.7f), 0.15f * w * Hash(i, seed, 10, 7));
                b.Blob(p, r, seed + i * 3, group, 0.5f, flat);
            }
            // one or two small nibs breaking the rim, on uneven sides
            int nibs = 1 + (Hash(seed, 3, 5, 7) > 0.3f ? 1 : 0);
            for (int i = 0; i < nibs; i++)
            {
                float side = Hash(seed, 11 + i, 5, 7) >= 0f ? 1f : -1f;
                var p = c + new Vector3(side * w * (0.42f + 0.1f * Hash(i, seed, 12, 7)), th * (0.2f + 0.4f * Hash(i, seed, 13, 7)), 0f);
                b.Blob(p, new Vector3(w * 0.1f, th * 0.45f, w * 0.08f), seed + 40 + i, group, 0.5f, 0.4f);
            }
        }

        /// <summary>
        /// A background tree of one of <see cref="WildKinds"/>, base at the origin, <paramref name="height"/> tall:
        /// "tiers" (two or three flat pads off alternate sides of the trunk), "broken" (a snapped top, one lopsided crown
        /// on a limb and a dead branch), "fork" (two leaders with two crowns of different size and height), "sparse" (a
        /// bare tree with a few tufts), "fallen" (a trunk leaning hard over, root plate up, crown drooping at its end) and
        /// "ancient" (a room's hero: a thick old trunk with buttress roots, a long limb with a broad pad and a big lumpy
        /// crown off to the other side). Same parameters as <see cref="Tree"/>.
        /// </summary>
        public static SoftTree WildTree(int seed, float height, string kind, float crownSize = 0f, float yawDeg = 0f)
        {
            Vector3 viewAxis = Quaternion.Euler(0f, -yawDeg, 0f) * Vector3.forward;
            float H(int a) => Hash(a, seed, 73, 5);   // [-1, 1]
            float A(int a) => Mathf.Abs(H(a));         // [0, 1]
            float full = height;
            float h = crownSize > 0f ? Mathf.Min(crownSize, height) : height;
            float extra = full - h;                      // a tall room's long trunk
            float s = H(1) >= 0f ? 1f : -1f;            // which side the tree favours
            float r0 = h * (kind == "ancient" ? 0.055f : kind == "sparse" ? 0.03f : 0.035f);
            var bark = new Builder(); var leaves = new Builder();
            Vector3 crown;
            switch (kind)
            {
                case "tiers":
                {
                    float topY = h * 0.66f + extra;
                    var spine = Bend(new Vector3(0f, -0.6f, 0f), new Vector3(s * h * 0.06f, topY + h * 0.1f, 0f), new Vector3(-s * h * 0.05f, 0f, 0f), 7);
                    bark.Tube(spine, r0, r0 * 0.35f);
                    crown = spine[5];
                    leaves.GroupR = new Vector2(h * 0.36f, h * 0.32f);
                    float[] at = { 0.55f, 0.76f, 0.95f }, wide = { 0.36f, 0.27f, 0.17f };
                    int tiers = A(2) > 0.35f ? 3 : 2;
                    for (int i = 0; i < tiers; i++)
                    {
                        float side = (i % 2 == 0 ? s : -s);
                        var from = spine[Mathf.Clamp(Mathf.RoundToInt(at[i] * 7f) - 1, 1, 7)];
                        float w = h * wide[i + (3 - tiers)] * (0.85f + 0.3f * A(3 + i));
                        var c = from + new Vector3(side * w * (0.38f + 0.25f * A(6 + i)), h * 0.03f, 0f);
                        bark.Tube(Bend(from, c, new Vector3(0f, h * 0.02f, 0f), 3), r0 * 0.6f, r0 * 0.3f, 5);
                        Pad(leaves, c, w, h * (0.07f + 0.025f * A(9 + i)), seed + 100 + i, crown, 0.65f);
                    }
                    break;
                }
                case "broken":
                {
                    float topY = h * 0.6f + extra;
                    var spine = Bend(new Vector3(0f, -0.6f, 0f), new Vector3(-s * h * 0.04f, topY * 0.95f, 0f), new Vector3(s * h * 0.04f, 0f, 0f), 6);
                    bark.Tube(spine, r0, r0 * 0.75f); // snapped: the top stays thick
                    var from = spine[4];
                    var limbEnd = new Vector3(s * h * (0.24f + 0.08f * A(2)), topY * 0.8f + h * 0.04f, 0f);
                    bark.Tube(Bend(from, limbEnd, new Vector3(0f, h * 0.05f, 0f), 4), r0 * 0.55f, r0 * 0.25f, 5);
                    crown = limbEnd + new Vector3(s * h * 0.04f, h * 0.06f, 0f);
                    leaves.GroupR = new Vector2(h * 0.24f, h * 0.18f);
                    Pad(leaves, crown, h * (0.34f + 0.06f * A(3)), h * 0.13f, seed + 200, crown, 0.4f);
                    // a smaller clump lower on the same side and a dead branch on the other
                    Pad(leaves, Vector3.Lerp(from, limbEnd, 0.45f) + new Vector3(0f, -h * 0.03f, 0f), h * 0.16f, h * 0.08f, seed + 210, crown, 0.5f);
                    var dead = new Vector3(-s * h * (0.16f + 0.06f * A(4)), topY * 0.97f, 0f);
                    bark.Tube(Bend(spine[5], dead, new Vector3(0f, h * 0.03f, 0f), 3), r0 * 0.3f, r0 * 0.08f, 5);
                    break;
                }
                case "fork":
                {
                    float topY = h * 0.62f + extra;
                    var forkAt = new Vector3(s * h * 0.02f, topY * (0.42f + 0.1f * A(2)), 0f);
                    bark.Tube(Bend(new Vector3(0f, -0.6f, 0f), forkAt, new Vector3(-s * h * 0.03f, 0f, 0f), 4), r0, r0 * 0.75f);
                    var aEnd = new Vector3(-s * h * (0.2f + 0.06f * A(3)), topY * 1.02f, 0f);
                    var bEnd = new Vector3(s * h * (0.15f + 0.05f * A(4)), topY * (0.8f + 0.06f * A(5)), 0f);
                    bark.Tube(Bend(forkAt, aEnd, new Vector3(-s * h * 0.03f, 0f, 0f), 4), r0 * 0.7f, r0 * 0.3f, 6);
                    bark.Tube(Bend(forkAt, bEnd, new Vector3(s * h * 0.03f, 0f, 0f), 4), r0 * 0.6f, r0 * 0.25f, 6);
                    crown = (aEnd + bEnd) * 0.5f;
                    leaves.GroupR = new Vector2(h * 0.34f, h * 0.24f);
                    Pad(leaves, aEnd + new Vector3(0f, h * 0.06f, 0f), h * 0.3f, h * 0.15f, seed + 300, crown, 0.35f);
                    Pad(leaves, bEnd + new Vector3(0f, h * 0.05f, 0f), h * 0.2f, h * 0.11f, seed + 310, crown, 0.4f);
                    break;
                }
                case "sparse":
                {
                    float topY = h * 0.85f + extra;
                    var spine = Bend(new Vector3(0f, -0.6f, 0f), new Vector3(s * h * 0.05f, topY, 0f), new Vector3(-s * h * 0.06f, 0f, 0f), 7);
                    bark.Tube(spine, r0, r0 * 0.25f);
                    crown = spine[6];
                    leaves.GroupR = new Vector2(h * 0.22f, h * 0.22f);
                    int n = 4 + (A(2) > 0.5f ? 1 : 0);
                    for (int i = 0; i < n; i++)
                    {
                        float side = (i % 2 == 0 ? s : -s);
                        var from = spine[Mathf.Clamp(3 + i * 4 / n, 2, 6)];
                        float len = h * (0.12f + 0.12f * A(3 + i)) * (1f - 0.12f * i);
                        var to = from + new Vector3(side * len, len * (0.35f + 0.5f * A(9 + i)), 0f);
                        bark.Tube(Bend(from, to, new Vector3(0f, len * 0.15f, 0f), 3), r0 * 0.45f, r0 * 0.14f, 5);
                        if (i % 2 == 0 || i == n - 1)
                            Pad(leaves, to, h * (0.08f + 0.05f * A(15 + i)), h * 0.05f, seed + 400 + i, crown, 0.45f);
                    }
                    break;
                }
                case "fallen":
                {
                    // never stretched: a fallen tree does not reach the ceiling of a tall room
                    float ang = (38f + 10f * A(2)) * Mathf.Deg2Rad;
                    float len = h * 0.78f;
                    var tip = new Vector3(s * Mathf.Sin(ang) * len, Mathf.Cos(ang) * len * 0.8f, 0f);
                    var spine = Bend(new Vector3(0f, -0.5f, 0f), tip, new Vector3(-s * h * 0.05f, h * 0.06f, 0f), 7);
                    bark.Tube(spine, r0 * 1.1f, r0 * 0.4f);
                    // the root plate torn up behind the foot
                    for (int i = 0; i < 3; i++)
                    {
                        var to = new Vector3(-s * h * (0.06f + 0.05f * A(3 + i)), -0.4f + h * (0.02f + 0.06f * i * A(6 + i)), (i - 1) * 0.3f);
                        bark.Tube(Bend(new Vector3(0f, -0.2f, 0f), to, new Vector3(0f, h * 0.03f, 0f), 3), r0 * 0.5f, r0 * 0.12f, 5);
                    }
                    crown = tip + new Vector3(s * h * 0.05f, -h * 0.02f, 0f);
                    leaves.GroupR = new Vector2(h * 0.3f, h * 0.16f);
                    Pad(leaves, crown, h * 0.36f, h * 0.12f, seed + 500, crown, 0.3f);
                    Pad(leaves, Vector3.Lerp(spine[4], tip, 0.4f) + new Vector3(0f, h * 0.05f, 0f), h * 0.16f, h * 0.07f, seed + 510, crown, 0.5f);
                    break;
                }
                default: // ancient
                {
                    float topY = h * 0.56f + extra;
                    var spine = Bend(new Vector3(0f, -0.6f, 0f), new Vector3(-s * h * 0.05f, topY, 0f), new Vector3(s * h * 0.05f, 0f, 0f), 8);
                    bark.Tube(spine, r0, r0 * 0.55f, 9);
                    // buttress roots splaying into the ground, more on one side
                    for (int i = 0; i < 4; i++)
                    {
                        float side = i == 3 ? -s : (i % 2 == 0 ? s : -s);
                        var to = new Vector3(side * h * (0.08f + 0.07f * A(2 + i)), -0.5f, (A(6 + i) - 0.5f) * h * 0.08f);
                        bark.Tube(Bend(spine[1] + new Vector3(0f, h * 0.02f * i, 0f), to, new Vector3(side * h * 0.02f, h * 0.02f, 0f), 3), r0 * 0.55f, r0 * 0.2f, 6);
                    }
                    // a long limb reaching out to one side with a broad flat pad
                    var limbFrom = spine[5];
                    var limbEnd = new Vector3(s * h * (0.36f + 0.06f * A(10)), topY * 0.84f + h * 0.04f, 0f);
                    bark.Tube(Bend(limbFrom, limbEnd, new Vector3(0f, h * 0.06f, 0f), 5), r0 * 0.5f, r0 * 0.18f, 7);
                    // the main crown, big and lumpy, leaning the other way
                    var mainC = spine[8] + new Vector3(-s * h * 0.1f, h * 0.12f, 0f);
                    bark.Tube(Bend(spine[7], mainC, new Vector3(-s * h * 0.03f, 0f, 0f), 3), r0 * 0.5f, r0 * 0.25f, 6);
                    crown = (mainC + limbEnd) * 0.5f;
                    leaves.GroupR = new Vector2(h * 0.5f, h * 0.3f);
                    Pad(leaves, mainC, h * 0.42f, h * 0.2f, seed + 600, crown, 0.35f);
                    Pad(leaves, mainC + new Vector3(s * h * 0.12f, h * 0.12f, 0f), h * 0.24f, h * 0.12f, seed + 610, crown, 0.4f);
                    Pad(leaves, limbEnd + new Vector3(s * h * 0.03f, h * 0.04f, 0f), h * 0.3f, h * 0.09f, seed + 620, crown, 0.6f);
                    // a dead snag above it all
                    var snag = spine[8] + new Vector3(s * h * 0.1f, h * 0.2f, 0f);
                    bark.Tube(Bend(spine[8], snag, new Vector3(0f, 0f, 0f), 2), r0 * 0.22f, r0 * 0.06f, 5);
                    break;
                }
            }
            leaves.Squash(crown, viewAxis, CrownDepthKept);
            return new SoftTree { Trunk = bark.ToMesh("WildTrunk" + seed), Canopy = leaves.ToMesh("WildCanopy" + seed), Height = full };
        }
    }
}
