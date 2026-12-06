using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// Soft, smooth-shaded shapes for the background layers (design/arte/capas-de-vida.md): rounded tree canopies made
    /// of a few overlapping blobs, trunks with a couple of branches, bush clusters and smooth boulders. With the toon
    /// ramp they read as 2-3 calm value bands instead of the noise that faceted shapes and leaf cards make at low res.
    /// </summary>
    public static partial class ProcMesh
    {
        /// <summary>A built background tree: trunk + branches (bark material) and the canopy (leaf material).</summary>
        public struct SoftTree { public Mesh Trunk, Canopy; public float Height; }

        /// <summary>
        /// How much of its modelled depth (z, toward the camera) a tree crown keeps. The crown is shaded as a full
        /// volume (normals come from the unsquashed blobs) but built almost flat: the haze grows with view depth and
        /// the composite snaps the result to the biome's few background colours, so a crown that bulged 2-3 m toward
        /// the camera had its nearest part one palette step darker than the rest: a dark oval, or two "eyes" where
        /// two lobes came forward (design/arte/auditoria-salas.md, C6). At 0.3 a crown spans well under one step.
        /// </summary>
        const float CrownDepthKept = 0.3f;

        sealed class Builder
        {
            public readonly List<Vector3> V = new(), N = new();
            public readonly List<int> T = new();
            /// <summary>Half extents (x, y) of the cluster the blobs belong to, for the shared dome normal.</summary>
            public Vector2 GroupR = Vector2.one;

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(V); m.SetNormals(N); m.SetTriangles(T, 0);
                m.RecalculateBounds();
                return m;
            }

            /// <summary>
            /// A smooth blob (icosphere, low-frequency radius wobble). Normals blend the blob's own with the direction
            /// from <paramref name="group"/>, so a cluster of blobs shades as one soft mass with gentle lobes.
            /// </summary>
            public void Blob(Vector3 c, Vector3 r, int seed, Vector3 group, float unify, float flatBottom, int subdiv = 2)
            {
                var sv = new List<Vector3>(); var st = new List<int>();
                Icosphere(subdiv, sv, st);
                int b = V.Count;
                foreach (var d in sv)
                {
                    float k = 1f + 0.12f * Noise3(d * 1.3f + Vector3.one * (seed * 0.31f), seed);
                    var p = c + Vector3.Scale(d * k, r);
                    if (flatBottom > 0f && d.y < -(1f - flatBottom)) p.y = c.y - r.y * (1f - flatBottom);
                    V.Add(p);
                    var own = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
                    // the whole cluster shades as one dome facing the camera (no bullseye on lobes that face it)
                    float qx = (p.x - group.x) / GroupR.x, qy = (p.y - group.y) / GroupR.y;
                    var whole = new Vector3(qx, qy, -Mathf.Sqrt(Mathf.Max(0.08f, 1f - qx * qx - qy * qy))).normalized;
                    N.Add(Vector3.Lerp(own, whole, unify).normalized);
                }
                foreach (int i in st) T.Add(b + i);
            }

            /// <summary>Squashes every vertex toward the plane through <paramref name="c"/> with unit normal
            /// <paramref name="n"/>, keeping <paramref name="kept"/> of its distance; normals stay as built, so the
            /// shape still shades as the full volume.</summary>
            public void Squash(Vector3 c, Vector3 n, float kept)
            {
                for (int i = 0; i < V.Count; i++) V[i] = SquashPoint(V[i], c, n, kept);
            }

            /// <summary>A tapered tube along <paramref name="spine"/> with radial (smooth) normals; closed at the tip.</summary>
            public void Tube(IReadOnlyList<Vector3> spine, float r0, float r1, int sides = 7)
            {
                int b = V.Count, rings = spine.Count;
                for (int j = 0; j < rings; j++)
                {
                    Vector3 dir = (spine[Mathf.Min(j + 1, rings - 1)] - spine[Mathf.Max(j - 1, 0)]).normalized;
                    Vector3 side = Vector3.Cross(dir, Vector3.forward).normalized;
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    Vector3 up = Vector3.Cross(side, dir).normalized;
                    float t = j / (float)(rings - 1);
                    float r = Mathf.Lerp(r0, r1, t) * (j == 0 ? 1.5f : 1f); // root flare
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s / (float)sides * Mathf.PI * 2f;
                        Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                        V.Add(spine[j] + n * r); N.Add(n);
                    }
                }
                for (int j = 0; j < rings - 1; j++)
                    for (int s = 0; s < sides; s++)
                    {
                        int a = b + j * sides + s, bb = b + j * sides + (s + 1) % sides, c = a + sides, d = bb + sides;
                        T.AddRange(new[] { a, c, bb, bb, c, d });
                    }
            }
        }

        static Vector3 SquashPoint(Vector3 p, Vector3 c, Vector3 n, float kept) => p - n * (Vector3.Dot(p - c, n) * (1f - kept));

        /// <summary>
        /// A background tree, base at the origin, <paramref name="height"/> tall. <paramref name="kind"/>: "round"
        /// (broad crown), "tall" (narrow, high crown) or "lean" (leaning trunk, crown off to one side).
        /// </summary>
        /// <param name="crownSize">If &gt; 0, the crown, branches and trunk girth are sized as for a tree this tall while
        /// the trunk still reaches <paramref name="height"/> (tall rooms: long trunks, crowns up in the ceiling).</param>
        /// <param name="yawDeg">The turn about y the placed tree will get: the crown is flattened along the view axis
        /// (world z after that turn), not along the tree's own z, so a turned crown does not put one side nearer the
        /// camera than the other (see <see cref="CrownDepthKept"/>).</param>
        /// <param name="branches">False: the trunk without its two branches (the canopy keeps its lobes), for a crown that
        /// is placed and scaled on its own.</param>
        public static SoftTree Tree(int seed, float height, string kind, float crownSize = 0f, float yawDeg = 0f, bool branches = true)
        {
            if (IsWildKind(kind)) return WildTree(seed, height, kind, crownSize, yawDeg); // ProcMesh.Trees.cs
            Vector3 viewAxis = Quaternion.Euler(0f, -yawDeg, 0f) * Vector3.forward; // world z, in the tree's space
            float H(int a) => Hash(a, seed, 71, 5);                  // [-1, 1]
            float full = height;
            float h = crownSize > 0f ? Mathf.Min(crownSize, height) : height; // crown / branch / girth scale
            float crownW = kind == "tall" ? 0.17f : 0.24f, crownH = kind == "tall" ? 0.26f : 0.21f;
            float lean = (kind == "lean" ? 0.22f : 0.07f) * h * (H(1) >= 0 ? 1f : -1f);
            // the crown sits where it would on an h-tall tree, raised by the extra trunk length
            float topY = h * (kind == "tall" ? 0.66f : 0.6f) + (full - h);
            // trunk spine: gentle S curve, ending inside the crown
            var spine = new List<Vector3>();
            for (int j = 0; j <= 6; j++)
            {
                float t = j / 6f;
                float x = lean * t * t + 0.04f * h * Mathf.Sin(t * 3.1f + seed) * t;
                spine.Add(new Vector3(x, -0.6f + (topY + 0.6f) * t, 0.03f * h * H(2) * t));
            }
            Vector3 crown = spine[6] + new Vector3(0, h * crownH * 0.35f, 0);
            float r0 = h * 0.035f;
            var bark = new Builder();
            bark.Tube(spine, r0, r0 * 0.4f);
            // two branches from the upper trunk, out and up into the side lobes
            var lobes = new List<Vector3>();
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Vector3 from = spine[4];
                Vector3 to = crown + new Vector3(side * h * crownW * (0.75f + 0.2f * H(3 + s)), -h * crownH * 0.25f, 0.1f * h * H(5 + s));
                // the branch ends where its lobe will sit once the crown is squashed in depth
                Vector3 tip = SquashPoint(to, crown, viewAxis, CrownDepthKept);
                var br = new List<Vector3>();
                for (int j = 0; j <= 4; j++)
                {
                    float t = j / 4f;
                    var p = Vector3.Lerp(from, tip, t); p.y += Mathf.Sin(t * Mathf.PI) * h * 0.03f;
                    br.Add(p);
                }
                if (branches) bark.Tube(br, r0 * 0.5f, r0 * 0.22f, 5);
                lobes.Add(to);
            }
            // canopy: one big central mass, the two branch lobes, and 2-3 lobes on top
            var leaves = new Builder();
            leaves.GroupR = new Vector2(h * crownW * 1.7f, h * crownH * 1.5f);
            Vector3 rc = new Vector3(h * crownW, h * crownH, h * crownW * 0.75f);
            leaves.Blob(crown, rc, seed, crown, 0.6f, 0.15f);
            foreach (var l in lobes) leaves.Blob(l, rc * (0.62f + 0.08f * H(9)), seed + 3, crown, 0.55f, 0.4f);
            int tops = 2 + (H(10) > 0.2f ? 1 : 0);
            for (int k = 0; k < tops; k++)
            {
                float a = Mathf.Lerp(-0.8f, 0.8f, (k + 0.5f) / tops) + 0.2f * H(11 + k);
                var p = crown + new Vector3(Mathf.Sin(a) * rc.x * 0.75f, Mathf.Cos(a) * rc.y * 0.7f, 0.25f * rc.z * H(14 + k));
                leaves.Blob(p, rc * (0.5f + 0.12f * H(17 + k)), seed + 7 + k, crown, 0.55f, 0.3f);
            }
            // small clumps breaking the rim at uneven angles: the lobes alone could merge into one smooth capsule (a
            // tall crown read as a rounded rectangle, salas-flojas B10), these keep the outline leafy and irregular
            int rimN = 3 + (H(20) > 0f ? 1 : 0);
            for (int k = 0; k < rimN; k++)
            {
                float a = (k + 0.5f) / rimN * Mathf.PI * 2f + 0.9f * H(21 + k);
                var p = crown + new Vector3(Mathf.Cos(a) * rc.x * 1.05f, Mathf.Sin(a) * rc.y * 0.95f - rc.y * 0.1f, 0.2f * rc.z * H(26 + k));
                leaves.Blob(p, rc * (0.3f + 0.12f * Mathf.Abs(H(31 + k))), seed + 13 + k, crown, 0.55f, 0.35f);
            }
            // the crown keeps its volume shading (normals above) but only a fraction of its depth: see CrownDepthKept
            leaves.Squash(crown, viewAxis, CrownDepthKept);
            return new SoftTree { Trunk = bark.ToMesh("SoftTrunk" + seed), Canopy = leaves.ToMesh("SoftCanopy" + seed), Height = full };
        }

        /// <summary>A low bush: 3-4 soft blobs sitting on the ground (base at the origin), <paramref name="height"/> tall.</summary>
        public static Mesh Bush(int seed, float height)
        {
            var b = new Builder();
            b.GroupR = new Vector2(height * 1.2f, height * 0.8f);
            float r = height * 0.55f;
            Vector3 c = new Vector3(0, r * 0.75f, 0);
            b.Blob(c, new Vector3(r * 1.3f, r, r), seed, c, 0.5f, 0.45f);
            int n = 2 + (Hash(seed, 1, 2, 3) > 0f ? 1 : 0);
            for (int k = 0; k < n; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * r * (0.9f + 0.3f * Hash(k, seed, 3, 3)), r * 0.5f, r * 0.3f * Hash(k, seed, 4, 3));
                b.Blob(p, Vector3.one * r * (0.6f + 0.15f * Hash(k, seed, 5, 3)), seed + k, c, 0.5f, 0.5f);
            }
            return b.ToMesh("SoftBush" + seed);
        }

        /// <summary>
        /// A smooth boulder (base around the origin, full extents <paramref name="size"/>), soft normals.
        /// <paramref name="chisel"/> big cutting planes (mostly on the top and the sides) flatten it into a few broad
        /// faces with soft edges: with the toon ramp each face is one value, so it reads as rock, not a balloon.
        /// </summary>
        public static Mesh SmoothRock(int seed, Vector3 size, float flattenBottom = 0.3f, int chisel = 0)
        {
            var verts = new List<Vector3>(); var tris = new List<int>();
            Icosphere(3, verts, tris);
            var planes = new Vector4[chisel];
            for (int k = 0; k < chisel; k++)
            {
                // around the body in azimuth, tilted up (tops and shoulders catch the light), cutting 10-25% deep
                float az = (k + 0.5f * Hash(k, seed, 81, 1)) / chisel * Mathf.PI * 2f;
                // never flat-topped: a level face would turn into one big moss patch (moss = up-facing normals)
                float up = k == 0 ? 0.9f : 0.2f + 0.5f * Mathf.Abs(Hash(k, seed, 82, 1));
                var n = new Vector3(Mathf.Cos(az), up, Mathf.Sin(az)).normalized;
                planes[k] = new Vector4(n.x, n.y, n.z, 0.75f + 0.15f * Mathf.Abs(Hash(k, seed, 83, 1)));
            }
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i];
                float r = 1f + 0.16f * Noise3(d * 1.2f + Vector3.one * seed * 0.37f, seed) + 0.05f * Noise3(d * 2.6f, seed + 11);
                Vector3 u = d * r;
                foreach (var pl in planes)
                {
                    var n = new Vector3(pl.x, pl.y, pl.z);
                    float over = Vector3.Dot(u, n) - pl.w;
                    if (over > 0f) u -= n * over;
                }
                Vector3 p = Vector3.Scale(u, size * 0.5f);
                if (p.y < -size.y * 0.5f * (1f - flattenBottom)) p.y = -size.y * 0.5f * (1f - flattenBottom);
                verts[i] = p;
            }
            var m = new Mesh { name = "SmoothRock" + seed };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// A soft rock spire (a stalagmite; turned upside down, a stalactite) for the background bands: a lathe of a few
        /// sides tapering from a flared foot to a blunt tip, with a slow lean and a little noise on the radius, smooth
        /// normals. Base at the origin, tip at <paramref name="height"/>; <paramref name="radius"/> is the foot's radius.
        /// Kept shallow in z (like the tree crowns) so the haze shades it as one silhouette, not a dark near side.
        /// </summary>
        public static Mesh Spire(int seed, float height, float radius)
        {
            const int sides = 8, levels = 9;
            var v = new List<Vector3>(); var t = new List<int>();
            float lean = 0.35f * radius * Hash(seed, 3, 91, 1);
            for (int j = 0; j < levels; j++)
            {
                float u = j / (levels - 1f);
                float r = radius * (0.12f + 0.88f * Mathf.Pow(1f - u, 1.15f)) * (1f + 0.35f * Mathf.Pow(1f - u, 6f));
                float y = height * u - height * 0.08f;
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.25f * Hash(i, j, seed, 92)) / sides * Mathf.PI * 2f;
                    float rr = r * (1f + 0.16f * Noise3(new Vector3(i * 0.7f, j * 0.9f, seed * 0.13f), seed));
                    v.Add(new Vector3(Mathf.Cos(a) * rr + lean * u * u, y, Mathf.Sin(a) * rr * 0.6f));
                }
            }
            int tip = v.Count;
            v.Add(new Vector3(lean, height * 1.02f, 0f));
            for (int j = 0; j < levels - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            int top = (levels - 1) * sides;
            for (int i = 0; i < sides; i++) t.AddRange(new[] { top + i, tip, top + (i + 1) % sides });
            var m = new Mesh { name = "Spire" + seed };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// A ruined column of the stone people (Ruinas, Hornos; arte-salas-dia 2026-12-04): a lathe of ten flat facets so
        /// the toon ramp gives it a few clean vertical bands (round, never a box), standing on a stepped square-ish plinth,
        /// its shaft built of drums that read as one round piece (no visible joint, salas-flojas-3), chips knocked out
        /// of the edges, a slight lean, and a jagged break at the top (one side lower, the stump of the last drum). Base
        /// at the origin, broken top at about <paramref name="height"/>; <paramref name="radius"/> is the shaft's radius.
        /// Flat shaded, deterministic for a seed.
        /// </summary>
        public static Mesh RuinColumn(int seed, float height, float radius)
        {
            const int sides = 10;
            var v = new List<Vector3>(); var t = new List<int>();
            float H01(int a, int b) => Mathf.Abs(Hash(a, b, seed, 97));
            float lean = 0.035f * Hash(seed, 1, 96, 1), leanZ = 0.02f * Hash(seed, 2, 96, 1);
            // profile: (y, radius factor, chip allowed). Plinth: two square steps (a 4-lobed radius reads as a square
            // block in the side view), a torus moulding, then drums up to the break.
            var rings = new List<(float y, float r, bool square, bool chip, Vector2 off)>();
            float pl = Mathf.Min(radius * 0.7f, height * 0.12f);
            // the plinth is a worn round base (a square one stepped the silhouette into stacked boxes, salas-flojas F5)
            rings.Add((-0.3f, 1.5f, false, false, Vector2.zero));
            rings.Add((pl * 0.45f, 1.48f, false, true, Vector2.zero));
            rings.Add((pl * 0.75f, 1.32f, false, false, Vector2.zero));
            rings.Add((pl, 1.24f, false, true, Vector2.zero));
            rings.Add((pl, 1.16f, false, false, Vector2.zero));
            rings.Add((pl + radius * 0.22f, 1.18f, false, true, Vector2.zero));
            rings.Add((pl + radius * 0.34f, 1.0f, false, false, Vector2.zero));
            float shaftTop = height - radius * 0.3f;
            int drums = Mathf.Clamp(Mathf.RoundToInt((shaftTop - pl) / (radius * 4.5f)), 1, 5);
            float dh = (shaftTop - pl - radius * 0.34f) / drums;
            for (int d = 0; d < drums; d++)
            {
                float y0 = pl + radius * 0.34f + d * dh;
                // each drum slightly off the one below (the courses shifted when the city fell)
                // (salas-flojas-3 F5: no shift any more; even a small one read as a joint between two stacked boxes)
                var off = Vector2.zero;
                // entasis: narrower up the shaft, continuous along it (a taper fixed per drum stepped the silhouette at
                // every joint into stacked boxes, salas-flojas-2 F5)
                float Taper(float yy) => 1f - 0.2f * (yy / Mathf.Max(1f, height));
                float ya = y0 + Mathf.Min(0.12f, dh * 0.1f), yb = y0 + dh * 0.5f, yc = y0 + dh - Mathf.Min(0.12f, dh * 0.1f);
                // no groove ring and no chips next to a joint (salas-flojas-3 F5): a notch cut at the same height on
                // both sides of the shaft read as the seam of two stacked drums; chips stay mid-drum, where they read
                // as wear on one round shaft
                rings.Add((ya, Taper(ya), false, false, off));
                rings.Add((yb, Taper(yb) * (1f + 0.02f * Hash(d, 5, seed, 98)), false, true, off));
                rings.Add((yc, Taper(yc), false, false, off));
            }
            int levels = rings.Count;
            float breakTilt = (0.6f + 0.6f * H01(6, 0)) * radius, breakDir = H01(7, 0) * Mathf.PI * 2f;
            for (int j = 0; j < levels; j++)
            {
                var (y, rf, square, chip, off) = rings[j];
                bool top = j == levels - 1;
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                    float r = radius * rf;
                    if (square) r /= Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))) * 1.18f; // round to square
                    // a chip knocked out of an edge: about one vertex in five, deep enough to cut the silhouette
                    if (chip && H01(i * 31 + j, 8) < 0.2f) r *= 0.72f + 0.12f * H01(i, j + 9);
                    float yy = y;
                    if (top)
                    {
                        // the break: a slanting, jagged edge, one side lower; and some vertices bitten further in
                        yy += Mathf.Cos(a - breakDir) * breakTilt * 0.5f + Hash(i, 10, seed, 98) * radius * 0.35f;
                        r *= 0.88f + 0.1f * H01(i, 11);
                    }
                    v.Add(new Vector3(Mathf.Cos(a) * r + off.x + lean * yy, yy, Mathf.Sin(a) * r + off.y + leanZ * yy));
                }
            }
            for (int j = 0; j < levels - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            // the broken face: a low jagged cone into the core, so the top is rough stone, not a lid
            int ring = (levels - 1) * sides, tip = v.Count;
            var lastOff = rings[levels - 1].off;
            float ty = rings[levels - 1].y - radius * 0.1f;
            v.Add(new Vector3(lastOff.x + lean * ty + radius * 0.2f * Hash(12, 0, seed, 98), ty, lastOff.y + leanZ * ty));
            for (int i = 0; i < sides; i++) t.AddRange(new[] { ring + i, tip, ring + (i + 1) % sides });
            // smooth normals: the toon bands run down the shaft (lit side, mid, shadow side) and it reads as a round
            // worn column; faceted, its few front faces took one flat value and it read as stacked boxes (salas-flojas-2)
            var m = new Mesh { name = "RuinColumn" + seed };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// A soft rock arch (the water carved it) for the background bands: a thick tube swept up one leg, over a round
        /// top and down the other, thicker at the feet, with a little noise on the radius, smooth normals. Base at the
        /// origin, <paramref name="height"/> tall, about as wide as it is tall. Shallow in z like <see cref="Spire"/>.
        /// </summary>
        public static Mesh Arch(int seed, float height)
        {
            const int sides = 8;
            float rt = height * 0.11f, rr = height * (0.3f + 0.06f * Hash(seed, 1, 93, 1)), leg = height - rr - rt;
            // never a mirror image (auditoría 2026-12-05, row 8): one leg stands higher, the span reaches further to one
            // side, the crown peaks off centre and one leg is thicker
            float flip = Hash(seed, 2, 93, 1) >= 0f ? 1f : -1f;
            float rrL = rr * (flip > 0 ? 1.18f : 0.82f), rrR = rr * (flip > 0 ? 0.82f : 1.18f);
            float legL = leg * (flip > 0 ? 1f : 0.78f), legR = leg * (flip > 0 ? 0.78f : 1f);
            float rise = rr * (0.85f + 0.2f * Mathf.Abs(Hash(seed, 3, 93, 1)));
            var path = new List<Vector3>();
            for (int j = 0; j <= 4; j++) path.Add(new Vector3(-rrL, -height * 0.08f + (legL + height * 0.08f) * j / 4f, 0f));
            for (int j = 1; j < 12; j++)
            {
                float a = Mathf.PI * (1f - j / 12f), c = Mathf.Cos(a);
                path.Add(new Vector3(c * (c < 0f ? rrL : rrR), Mathf.Lerp(legL, legR, j / 12f) + Mathf.Sin(a) * rise * (1f + 0.18f * flip * c), 0f));
            }
            for (int j = 4; j >= 0; j--) path.Add(new Vector3(rrR, -height * 0.08f + (legR + height * 0.08f) * j / 4f, 0f));
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j < path.Count; j++)
            {
                var tan = (path[Mathf.Min(j + 1, path.Count - 1)] - path[Mathf.Max(j - 1, 0)]).normalized;
                var nrm = new Vector3(-tan.y, tan.x, 0f);
                float u = j / (path.Count - 1f), foot = Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 4f);
                float r = rt * (0.85f + 0.55f * foot) * (1f + 0.22f * flip * (0.5f - u) * 2f);
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    float n = 1f + 0.2f * Noise3(new Vector3(j * 0.45f, i * 0.8f, seed * 0.17f), seed);
                    v.Add(path[j] + (nrm * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a) * 0.6f) * r * n);
                }
            }
            for (int j = 0; j < path.Count - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    t.AddRange(new[] { a, b, c, b, d, c });
                }
            var m = new Mesh { name = "Arch" + seed };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
            /// <summary>
        /// A crystal cluster (the Lagos' vault, lagos-dia 2026-12-04): one big six-sided prism with a pointed tip and a
        /// ring of smaller ones leaning out of the same foot, all in one flat-shaded mesh, so the toon ramp gives each
        /// facet one clean band and the cluster reads as one composed piece, not loose spikes. Base at the origin,
        /// growing up (+y) to about <paramref name="height"/>; turned upside down it hangs from a ceiling. Kept shallow
        /// in z (like <see cref="Spire"/>) so it keeps its silhouette in the side view. Deterministic for a seed.
        /// </summary>
        public static Mesh CrystalCluster(int seed, float height, int stubs = 0)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var skips = new List<int>();
            void Prism(Vector3 foot, Vector3 dir, float len, float r, int sd)
            {
                dir.Normalize();
                var side = Vector3.Cross(dir, Vector3.forward);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                side.Normalize();
                var fwd = Vector3.Cross(side, dir);
                const int sides = 6;
                float shoulder = len * (0.66f + 0.12f * Mathf.Abs(Hash(sd, 1, 7, 3)));
                float twist = Hash(sd, 2, 7, 3) * 0.5f;
                int b = v.Count;
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + twist) / sides * Mathf.PI * 2f;
                    var off = (side * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * r;
                    off.z *= CrystalDepthKept;
                    v.Add(foot - dir * len * 0.15f + off * 0.85f);   // buried in the ceiling
                    v.Add(foot + dir * shoulder + off);
                }
                int tip = v.Count;
                v.Add(foot + dir * len);
                // skip: the vertex facing the quad's diagonal (that edge is not a facet edge: no edge light along it)
                void Tri(int x, int y, int z, int skip)
                {
                    // outward winding, whatever way the basis turned: the face looks away from the prism's axis
                    Vector3 c = (v[x] + v[y] + v[z]) / 3f, axis = foot + dir * Vector3.Dot(c - foot, dir);
                    if (Vector3.Dot(Vector3.Cross(v[y] - v[x], v[z] - v[x]), c - axis) < 0f) t.AddRange(new[] { x, z, y });
                    else t.AddRange(new[] { x, y, z });
                    skips.Add(skip);
                }
                for (int i = 0; i < sides; i++)
                {
                    int lo = b + i * 2, hi = lo + 1, lo2 = b + (i + 1) % sides * 2, hi2 = lo2 + 1;
                    Tri(lo, hi, lo2, lo); Tri(hi, hi2, lo2, hi2); Tri(hi, tip, hi2, -1);
                }
            }
            // the big one, leaning a little
            float lean = 0.18f * Hash(seed, 3, 95, 1);
            Prism(Vector3.zero, new Vector3(lean, 1f, 0.1f * Hash(seed, 4, 95, 1)), height, height * 0.15f, seed);
            // the ring: 4 to 6 smaller crystals out of the same foot, fanning out, longer on one side than the other
            int n = 4 + Mathf.Abs(seed) % 3;
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.35f * Hash(seed, k, 96, 2)) / n * Mathf.PI * 2f;
                float spread = 0.45f + 0.55f * Mathf.Abs(Hash(seed, k, 97, 2));
                float len = height * (0.3f + 0.42f * Mathf.Abs(Hash(seed, k, 98, 2))) * (Mathf.Cos(a) * lean > 0f ? 1.15f : 0.9f);
                var foot = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.5f) * height * 0.11f;
                var dir = new Vector3(Mathf.Cos(a) * spread, 1f, Mathf.Sin(a) * spread * 0.4f);
                Prism(foot, dir, len, len * (0.16f + 0.05f * Mathf.Abs(Hash(seed, k, 99, 2))), seed * 31 + k);
            }
            // stubs (the Lagos' clusters, arte-zonas): short thick crystals at the foot, lying out almost sideways
            for (int k = 0; k < stubs; k++)
            {
                float a = (k + 0.5f + 0.4f * Hash(seed, k, 100, 2)) / Mathf.Max(1, stubs) * Mathf.PI * 2f;
                float len = height * (0.14f + 0.12f * Mathf.Abs(Hash(seed, k, 101, 2)));
                var foot = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.5f) * height * 0.16f;
                var dir = new Vector3(Mathf.Cos(a) * 1.6f, 0.7f, Mathf.Sin(a) * 0.5f);
                Prism(foot, dir, len, len * (0.34f + 0.08f * Mathf.Abs(Hash(seed, k, 102, 2))), seed * 47 + k);
            }
            return FlatEdges(v, t, skips, "Crystals" + seed);
        }

        /// <summary>
        /// As <see cref="Flat(List{Vector3}, List{int}, string)"/>, plus each corner's barycentric coordinate in the vertex
        /// colour (rgb), so a shader can draw the facets' edges one low-res pixel wide (NucleoToon _Iris, the Lagos'
        /// crystals, arte-zonas 2026-12-05). <paramref name="skips"/> holds, per triangle, the vertex facing an edge that
        /// is not a facet edge (a quad's diagonal; -1 none): its channel is 1 at all three corners, so that edge never
        /// draws.
        /// </summary>
        public static Mesh FlatEdges(List<Vector3> verts, List<int> tris, List<int> skips, string name)
        {
            var m = Flat(verts, tris, name);
            var col = new Color[tris.Count];
            for (int i = 0, f = 0; i < tris.Count; i += 3, f++)
            {
                int skip = f < skips.Count ? skips[f] : -1;
                for (int j = 0; j < 3; j++)
                {
                    var c = new Color(j == 0 ? 1f : 0f, j == 1 ? 1f : 0f, j == 2 ? 1f : 0f, 1f);
                    for (int q = 0; q < 3; q++)
                        if (tris[i + q] == skip) c[q] = 1f;
                    col[i + j] = c;
                }
            }
            m.colors = col;
            return m;
        }

        /// <summary>How much of its modelled depth (z) a crystal cluster keeps (see <see cref="CrownDepthKept"/>).</summary>
        const float CrystalDepthKept = 0.55f;
    }
}
