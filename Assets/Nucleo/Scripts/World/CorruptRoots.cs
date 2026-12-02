using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nucleo.World
{
    /// <summary>Shape parameters of a corruption root tangle (design/arte/corrupcion.md). One preset per kind; tune
    /// here, not in the builders.</summary>
    [System.Serializable]
    public sealed class RootStyle
    {
        /// <summary>Main root radius and its random spread (m).</summary>
        public float mainRadius = 0.15f, mainRadiusJitter = 0.05f;
        /// <summary>Main roots per metre of anchored side.</summary>
        public float mainsPerMetre = 1.3f;
        /// <summary>Thin branches per main root and their base radius.</summary>
        public int branchesPerMain = 2; public float branchRadius = 0.06f;
        /// <summary>Glowing knots per square metre of blocked area (at least one) and their size.</summary>
        public float knotsPerSquareMetre = 0.2f, knotSize = 0.4f;
        /// <summary>Bark plates per main root (old, resisting roots).</summary>
        public int plates;
        /// <summary>Bark plate size, as a multiple of the main root radius.</summary>
        public float plateSize = 1f;
        /// <summary>Roots laid flush along each free (air) edge, at several depths: they draw the exact outline.</summary>
        public int edgeRoots = 3;
        /// <summary>Sideways wander of a main root, as a fraction of its length.</summary>
        public float wobble = 0.3f;
        /// <summary>Front of the dark mass behind the tangle (local z); the mass fills exactly the cells. 1.5 or more = no
        /// mass (the default): a solid mass behind the weave reads as a pasted block.</summary>
        public float backingFront = 2f;

        /// <summary>'c' crust: young roots, a dense weave of medium roots and many branches.</summary>
        public static readonly RootStyle Crust = new() { mainRadius = 0.17f, mainsPerMetre = 2.4f, branchesPerMain = 3, edgeRoots = 4, knotsPerSquareMetre = 0.25f };
        /// <summary>'D'/'n' deep corruption: old petrified roots, thick and straight, few branches, heavy stone-grey bark
        /// plates (their own submesh) and few, large knots.</summary>
        public static readonly RootStyle Deep = new() { mainRadius = 0.28f, mainRadiusJitter = 0.06f, mainsPerMetre = 1.7f, branchesPerMain = 1, edgeRoots = 4, branchRadius = 0.1f, knotsPerSquareMetre = 0.2f, knotSize = 0.6f, plates = 4, plateSize = 1.1f, wobble = 0.15f };
        /// <summary>'w' murky pool: a mat of roots sealing the surface, a few dipping into the water.</summary>
        public static readonly RootStyle Water = new() { mainRadius = 0.14f, mainsPerMetre = 1.4f, branchesPerMain = 2, knotsPerSquareMetre = 0.15f, edgeRoots = 6, backingFront = 0.2f };
    }

    /// <summary>A procedural tangle of tapered tubes (roots) plus attached blobs (knots, plates, barbs) in one mesh with
    /// one submesh per material. Every vertex remembers its tube and its distance from the tube's tree anchor (the crack
    /// it grows from), so the whole tangle can contract back along its length into the cracks on the CPU
    /// (<see cref="Animate"/>), twitch, and thin out, without a special shader.</summary>
    public sealed class RootTangle
    {
        sealed class Tube { public readonly List<Vector3> pts = new(); public readonly List<float> s = new(); public int parent = -1, tree; }
        readonly List<Tube> tubes = new();
        readonly List<float> treeLen = new();
        readonly List<Vector3> pos = new(), centre = new();
        readonly List<int> vTube = new();
        readonly List<float> vS = new();
        readonly List<int>[] tris;
        Vector3[] work, collapse;
        /// <summary>The built mesh (after <see cref="Finish"/>).</summary>
        public Mesh Mesh { get; private set; }
        const int Sides = 5;

        /// <summary>A tangle with <paramref name="submeshes"/> materials.</summary>
        public RootTangle(int submeshes) { tris = new List<int>[submeshes]; for (int i = 0; i < submeshes; i++) tris[i] = new List<int>(); }

        /// <summary>Distance from the anchor of point <paramref name="i"/> of tube <paramref name="tube"/>.</summary>
        public float SAt(int tube, int i) => tubes[tube].s[i];
        /// <summary>Point count of a tube.</summary>
        public int Count(int tube) => tubes[tube].pts.Count;
        /// <summary>A point of a tube.</summary>
        public Vector3 Point(int tube, int i) => tubes[tube].pts[i];

        /// <summary>Adds a root along <paramref name="pts"/> (first point = where it grows from), tapering from
        /// <paramref name="r0"/> to <paramref name="r1"/>. A branch passes its <paramref name="parent"/> tube and the
        /// index of the parent point it springs from.</summary>
        public int AddTube(List<Vector3> pts, float r0, float r1, int sub, int seed, int parent = -1, int parentPoint = 0)
        {
            var t = new Tube { parent = parent };
            float s = 0f;
            if (parent >= 0) { t.tree = tubes[parent].tree; s = tubes[parent].s[parentPoint]; }
            else { t.tree = treeLen.Count; treeLen.Add(0f); }
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) s += Vector3.Distance(pts[i - 1], pts[i]);
                t.pts.Add(pts[i]); t.s.Add(s);
            }
            treeLen[t.tree] = Mathf.Max(treeLen[t.tree], s);
            int id = tubes.Count; tubes.Add(t);
            int n = pts.Count;
            var ring = new Vector3[n * Sides];
            for (int i = 0; i < n; i++)
            {
                Vector3 T = (pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                Vector3 N = Vector3.Cross(T, Vector3.forward);
                if (N.sqrMagnitude < 0.01f) N = Vector3.Cross(T, Vector3.up);
                N.Normalize();
                Vector3 B = Vector3.Cross(N, T);
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float r = Mathf.Lerp(r0, r1, k) * (1f + 0.18f * ProcMesh.Hash(i, seed, 4, 13)); // knobbly, not a pipe
                for (int j = 0; j < Sides; j++)
                {
                    float a = (j + 0.5f * (i & 1)) / Sides * Mathf.PI * 2f;
                    ring[i * Sides + j] = pts[i] + (N * Mathf.Cos(a) + B * Mathf.Sin(a)) * r;
                }
            }
            for (int i = 1; i < n; i++)
                for (int j = 0; j < Sides; j++)
                {
                    int a0 = (i - 1) * Sides + j, a1 = (i - 1) * Sides + (j + 1) % Sides, b0 = a0 + Sides, b1 = a1 + Sides;
                    Tri(sub, ring[a0], ring[b0], ring[a1], pts[i - 1], pts[i], pts[i - 1], t.s[i - 1], t.s[i], t.s[i - 1], id, (pts[i - 1] + pts[i]) * 0.5f);
                    Tri(sub, ring[a1], ring[b0], ring[b1], pts[i - 1], pts[i], pts[i], t.s[i - 1], t.s[i], t.s[i], id, (pts[i - 1] + pts[i]) * 0.5f);
                }
            // close the tip
            for (int j = 0; j < Sides; j++)
                Tri(sub, ring[(n - 1) * Sides + j], ring[(n - 1) * Sides + (j + 1) % Sides], pts[n - 1] + (pts[n - 1] - pts[Mathf.Max(0, n - 2)]).normalized * r1,
                    pts[n - 1], pts[n - 1], pts[n - 1], t.s[n - 1], t.s[n - 1], t.s[n - 1], id, pts[Mathf.Max(0, n - 2)]);
            return id;
        }

        /// <summary>Attaches a mesh (knot, bark plate, barb) to point <paramref name="i"/> of <paramref name="tube"/>:
        /// it rides the root and is pulled in with it.</summary>
        public void AddBlob(Mesh m, Matrix4x4 xf, int tube, int i, int sub)
        {
            var v = m.vertices; var t = m.triangles;
            var c = xf.MultiplyPoint3x4(Vector3.zero);
            float s = tubes[tube].s[i];
            for (int k = 0; k < t.Length; k += 3)
                Tri(sub, xf.MultiplyPoint3x4(v[t[k]]), xf.MultiplyPoint3x4(v[t[k + 1]]), xf.MultiplyPoint3x4(v[t[k + 2]]), c, c, c, s, s, s, tube, c, true);
        }

        void Tri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc, float sa, float sb, float sc, int tube, Vector3 inside, bool keepWinding = false)
        {
            if (!keepWinding && Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - inside) < 0f)
            { (b, c) = (c, b); (cb, cc) = (cc, cb); (sb, sc) = (sc, sb); }
            int i0 = pos.Count;
            pos.Add(a); pos.Add(b); pos.Add(c);
            centre.Add(ca); centre.Add(cb); centre.Add(cc);
            vS.Add(sa); vS.Add(sb); vS.Add(sc);
            vTube.Add(tube); vTube.Add(tube); vTube.Add(tube);
            tris[sub].Add(i0); tris[sub].Add(i0 + 1); tris[sub].Add(i0 + 2);
        }

        /// <summary>Builds the mesh (flat shaded, one submesh per material).</summary>
        public Mesh Finish(string name)
        {
            Mesh = new Mesh { name = name, indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            Mesh.SetVertices(pos);
            Mesh.subMeshCount = tris.Length;
            for (int i = 0; i < tris.Length; i++) Mesh.SetTriangles(tris[i], i, false);
            Mesh.RecalculateNormals(); Mesh.RecalculateBounds();
            work = pos.ToArray(); collapse = new Vector3[tubes.Count];
            return Mesh;
        }

        /// <summary>Poses the tangle: <paramref name="reach"/> 1 = fully grown, 0 = pulled back into the cracks;
        /// <paramref name="thick"/> scales the girth; <paramref name="twitch"/> (m) shakes the roots sideways, more
        /// towards their tips.</summary>
        public void Animate(float reach, float thick, float twitch, float time)
        {
            if (Mesh == null) return;
            for (int t = 0; t < tubes.Count; t++)
            {
                var tb = tubes[t];
                float L = reach * (treeLen[tb.tree] + 0.25f);
                if (L <= tb.s[0]) { collapse[t] = tb.parent >= 0 ? collapse[tb.parent] : tb.pts[0]; continue; }
                collapse[t] = tb.pts[tb.pts.Count - 1];
                for (int i = 1; i < tb.pts.Count; i++)
                    if (tb.s[i] >= L) { collapse[t] = Vector3.Lerp(tb.pts[i - 1], tb.pts[i], Mathf.InverseLerp(tb.s[i - 1], tb.s[i], L)); break; }
            }
            for (int v = 0; v < work.Length; v++)
            {
                var tb = tubes[vTube[v]];
                float L = reach * (treeLen[tb.tree] + 0.25f), s = vS[v];
                Vector3 off = pos[v] - centre[v];
                float tip = Mathf.Clamp01((L - s) / 0.35f); // the tip end thins as it is drawn in
                Vector3 p = s <= L ? centre[v] + off * (thick * Mathf.Lerp(0.35f, 1f, reach >= 1f ? 1f : tip)) : collapse[vTube[v]] + off * (thick * 0.1f);
                if (twitch > 0f)
                {
                    float w = twitch * Mathf.Clamp01(s / Mathf.Max(0.5f, treeLen[tb.tree]));
                    p += new Vector3(Mathf.Sin(time * 47f + s * 3.1f + tb.tree), Mathf.Sin(time * 61f + s * 2.3f + tb.tree * 1.7f), 0f) * w;
                }
                work[v] = p;
            }
            Mesh.vertices = work;
            Mesh.RecalculateNormals();
        }
    }

    /// <summary>Builders of the corruption root language: blockers (a tangle that fills exactly the blocked cells and
    /// grows out of cracks in the rock around them) and thorn runners (roots along a pit floor with barbs).</summary>
    public static class CorruptRoots
    {
        /// <summary>Depth range the roots weave through (the rock's front face is at -1.6).</summary>
        const float ZMin = -1.45f, ZMax = 1.4f, IntoRock = 0.4f, CreeperZ = -1.63f;

        /// <summary>Sides of a cell rect: 0 left, 1 right, 2 bottom, 3 top.</summary>
        public static bool[] Anchored(RoomGrid g, Rect cells)
        {
            int x0 = Mathf.RoundToInt(cells.xMin), x1 = Mathf.RoundToInt(cells.xMax), y0 = Mathf.RoundToInt(cells.yMin), y1 = Mathf.RoundToInt(cells.yMax);
            float Frac(int ax, int ay, int bx, int by)
            {
                int n = 0, rock = 0;
                for (int x = ax; x <= bx; x++) for (int y = ay; y <= by; y++) { n++; if (g.At(x, y) == '#') rock++; }
                return rock / (float)Mathf.Max(1, n);
            }
            return new[] { Frac(x0 - 1, y0, x0 - 1, y1 - 1) >= 0.5f, Frac(x1, y0, x1, y1 - 1) >= 0.5f, Frac(x0, y0 - 1, x1 - 1, y0 - 1) >= 0.5f, Frac(x0, y1, x1 - 1, y1) >= 0.5f };
        }

        static float H(int a, int b, int c, int s) => ProcMesh.Hash(a, b, c, s);
        static float U(int a, int b, int c, int s) => Mathf.Abs(ProcMesh.Hash(a, b, c, s));

        // Keeps a point within the cells plus a ragged margin: on free sides the roots may spill a little past the cell
        // border (more on sides and undersides than on top, where the golem walks); on anchored ones they enter the rock.
        static Vector3 Clamp(Vector3 p, float hw, float hh, bool[] anc, float r)
        {
            // the free outline waves in and out (bulges and waists), so even a root pressed against it draws no straight line
            p.x = Mathf.Clamp(p.x, anc[0] ? -hw - IntoRock : -hw - Outline(0, p.y, hw, hh) + r, anc[1] ? hw + IntoRock : hw + Outline(1, p.y, hw, hh) - r);
            p.y = Mathf.Clamp(p.y, anc[2] ? -hh - IntoRock : -hh - Outline(2, p.x, hw, hh) + r, anc[3] ? hh + IntoRock : hh + Outline(3, p.x, hw, hh) - r);
            p.z = Mathf.Clamp(p.z, ZMin, ZMax);
            return p;
        }

        static int outlineSeed;

        /// <summary>How far past (positive) or short of (negative) a free side the tangle's outline reaches at
        /// <paramref name="along"/>: two waves of different length, so the side has lobes and waists, never a straight
        /// border. The top stays within a few centimetres of the floor line (it is walked on).</summary>
        static float Outline(int side, float along, float hw, float hh)
        {
            float a = along + side * 3.7f, s = (outlineSeed % 997) * 0.37f;
            if (side == 3) return TopSpill * (0.4f + 0.6f * Mathf.Sin(a * 2.3f + s));
            float across = side < 2 ? hw : hh;
            float big = side == 2 ? 0.45f : 0.3f; // undersides hang in lobes
            float w = big * Mathf.Sin(a * (side == 2 ? 1.1f : 1.7f) + s) + 0.17f * Mathf.Sin(a * 4.3f + s * 1.9f) - 0.08f;
            return Mathf.Max(w, -0.45f * across);
        }

        /// <summary>How far (m) roots may spill past a free side / a free top (the top stays nearly flush: it is walked on).</summary>
        const float SideSpill = 0.3f, TopSpill = 0.07f;

        static Vector3 Inward(int side) => side switch { 0 => Vector3.right, 1 => Vector3.left, 2 => Vector3.up, _ => Vector3.down };
        static Vector3 Along(int side) => side < 2 ? Vector3.up : Vector3.right;
        static Vector3 EdgePoint(int side, float u, float hw, float hh) => side switch
        {
            0 => new Vector3(-hw, Mathf.Lerp(-hh, hh, u), 0f), 1 => new Vector3(hw, Mathf.Lerp(-hh, hh, u), 0f),
            2 => new Vector3(Mathf.Lerp(-hw, hw, u), -hh, 0f), _ => new Vector3(Mathf.Lerp(-hw, hw, u), hh, 0f),
        };

        static List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 bend, float hw, float hh, bool[] anc, float r, int seed, float weave)
        {
            var pts = new List<Vector3>();
            float len = Vector3.Distance(a, b);
            int n = Mathf.Max(3, Mathf.CeilToInt(len / 0.22f));
            Vector3 c1 = Vector3.Lerp(a, b, 0.33f) + bend, c2 = Vector3.Lerp(a, b, 0.66f) - bend * 0.6f;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                var p = u * u * u * a + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * b;
                p.z += Mathf.Sin(t * Mathf.PI * (1.5f + U(seed, 1, 9, 3))) * weave;
                p += new Vector3(H(i, seed, 1, 5), H(i, seed, 2, 5), 0f) * 0.04f;
                pts.Add(Clamp(p, hw, hh, anc, r));
            }
            return pts;
        }

        /// <summary>A tangle that blocks <paramref name="cells"/> (local space centred on the cells): main roots from
        /// every anchored side, flush roots drawing each free edge, branches, glowing knots (submesh 1), bark plates
        /// for old roots, and creepers on the rock face where the roots come out of their cracks.</summary>
        public static RootTangle Blocker(RoomGrid g, Rect cells, RootStyle st, int seed, out bool[] anchored)
        {
            float hw = cells.width * 0.5f, hh = cells.height * 0.5f;
            var anc = anchored = Anchored(g, cells);
            outlineSeed = seed;
            if (!anc[0] && !anc[1] && !anc[2] && !anc[3]) anc[2] = true; // never float: grow from below
            var tg = new RootTangle(st.plates > 0 ? 3 : 2); // submesh 2: bark plates (old roots only)
            var mains = new List<int>();
            int k = 0;
            for (int side = 0; side < 4; side++)
            {
                if (!anc[side]) continue;
                float sideLen = side < 2 ? cells.height : cells.width, across = side < 2 ? cells.width : cells.height;
                int n = Mathf.Max(2, Mathf.RoundToInt(sideLen * st.mainsPerMetre));
                int opp = side ^ 1;
                for (int i = 0; i < n; i++, k++)
                {
                    float r = st.mainRadius + st.mainRadiusJitter * H(k, 1, 0, seed);
                    float u = (i + 0.5f + 0.6f * H(k, 2, 0, seed)) / n;
                    var a = EdgePoint(side, Mathf.Clamp01(u), hw, hh) - Inward(side) * IntoRock;
                    a.z = Mathf.Lerp(ZMin, ZMax, U(k, 3, 0, seed));
                    // Reach across into the far rock when it is anchored too; otherwise stop somewhere inside.
                    float reach = anc[opp] ? across + IntoRock * 2f : across * (0.55f + 0.4f * U(k, 4, 0, seed));
                    var b = a + Inward(side) * reach + Along(side) * H(k, 5, 0, seed) * sideLen * 0.6f;
                    if (!anc[opp]) // no rock across: cross the cells and end on a free edge, so the weave is a net, not a frame
                    {
                        int fs = (side + 1 + Mathf.FloorToInt(U(k, 11, 0, seed) * 3f)) % 4;
                        for (int tries = 0; tries < 4 && anc[fs]; tries++) fs = (fs + 1) % 4;
                        b = EdgePoint(fs, 0.1f + 0.8f * U(k, 12, 0, seed), hw, hh) + Inward(fs) * (r - (fs == 3 ? 0.05f : 0.3f) * U(k, 13, 0, seed)); // ends poke out a little, raggedly
                    }
                    b.z = Mathf.Lerp(ZMin, ZMax, U(k, 6, 0, seed));
                    var bend = Along(side) * H(k, 7, 0, seed) * reach * st.wobble;
                    int id = tg.AddTube(Curve(a, b, bend, hw, hh, anc, r, seed + k, 0.35f), r, r * (anc[opp] ? 0.6f : 0.3f), 0, seed + k);
                    mains.Add(id);
                }
            }
            // Free edges: no straight outline. Overlapping roots of random length lie along each free edge at several
            // depths, wandering in and out of the border and tapering at their ends; on the top (walked on) they stay
            // within a few centimetres of the floor line.
            for (int side = 0; side < 4; side++)
            {
                if (anc[side]) continue;
                bool top = side == 3;
                float edgeLen = side < 2 ? cells.height : cells.width;
                for (int j = 0; j < st.edgeRoots; j++)
                {
                    float z = Mathf.Lerp(ZMin, ZMax, (j + 0.5f) / st.edgeRoots) + H(k, 2, 1, seed) * 0.15f;
                    float u = -0.1f - 0.25f * U(j, side, 7, seed);
                    while (u < 1.05f)
                    {
                        float len = Mathf.Max(0.6f, edgeLen * (0.35f + 0.45f * U(k, 4, 1, seed)));
                        float u1 = u + len / edgeLen;
                        float r = st.mainRadius * (0.7f + 0.4f * U(k, 1, 1, seed));
                        float depth0 = top ? r * 0.9f : r * 0.4f, wave = top ? 0.08f : 0.28f;
                        var pts = new List<Vector3>();
                        int n = Mathf.Max(3, Mathf.CeilToInt(len / 0.2f));
                        bool rev = ((k + j) & 1) == 1;
                        for (int i = 0; i <= n; i++)
                        {
                            float t = rev ? 1f - i / (float)n : i / (float)n;
                            var p = EdgePoint(side, Mathf.Lerp(u, u1, t), hw, hh);
                            // in and out of the border: positive = inside the cells
                            float inset = depth0 + wave * Mathf.Sin(t * Mathf.PI * (1.3f + U(k, 5, 1, seed)) + k * 1.7f) + (j > 0 ? 0.25f * j * U(i, k, 3, seed) : 0f);
                            p += Inward(side) * inset - Inward(side) * Outline(side, side < 2 ? p.y : p.x, hw, hh);
                            p.z = z + Mathf.Sin(i * 0.9f + k) * 0.14f;
                            pts.Add(Clamp(p, hw, hh, anc, r * 0.5f));
                        }
                        mains.Add(tg.AddTube(pts, r, r * 0.2f, 0, seed + 900 + k));
                        u = u1 - (u1 - u) * (0.15f + 0.25f * U(k, 6, 1, seed)); k++; // the next one overlaps this one's tail
                    }
                }
                // Tendrils past the free border: thin tapering roots that leave the cells (hanging down from an underside,
                // reaching out sideways from a side; on the top only short low curls), so the edge thins out raggedly.
                int tn = Mathf.Max(2, Mathf.RoundToInt(edgeLen * (top ? 1.0f : 1.1f)));
                for (int i = 0; i < tn; i++, k++)
                {
                    float uu = (i + 0.5f + 0.8f * H(k, 1, 8, seed)) / tn;
                    var start = EdgePoint(side, Mathf.Clamp01(uu), hw, hh) + Inward(side) * (0.25f + 0.3f * U(k, 2, 8, seed));
                    start -= Inward(side) * Outline(side, side < 2 ? start.y : start.x, hw, hh);
                    start.z = Mathf.Lerp(ZMin, 0.6f, U(k, 3, 8, seed));
                    float reach = top ? 0.15f + 0.25f * U(k, 4, 8, seed) : 0.35f + 0.8f * U(k, 4, 8, seed);
                    Vector3 outward = -Inward(side);
                    var pts = new List<Vector3>();
                    int n = 5;
                    float drift = H(k, 5, 8, seed) * (top ? 0.5f : 0.35f);
                    for (int q = 0; q <= n; q++)
                    {
                        float t = q / (float)n;
                        Vector3 p = start + outward * (reach * t + (top ? 0f : 0.25f) * t) + Along(side) * drift * t * t;
                        if (top) p.y = Mathf.Min(p.y, hh + TopSpill - 0.03f) - (t > 0.5f ? (t - 0.5f) * 0.12f : 0f); // curls over the lip, stays low
                        else if (side < 2) p.y -= 0.35f * t * t * U(k, 6, 8, seed); // sideways ones droop
                        p += Along(side) * Mathf.Sin(t * 5f + k * 2.1f) * 0.07f * t; // a crooked, rootlike line, not a thorn
                        p.z += Mathf.Sin(t * 3f + k) * 0.1f;
                        pts.Add(p);
                    }
                    tg.AddTube(pts, 0.06f + 0.05f * U(k, 7, 8, seed), 0.015f, 0, seed + 1500 + k);
                }
            }
            // Anchored sides: the tangle overgrows the rock around it. Roots leave the cells in front of the rock face and
            // crawl over it for 0.5-1.5 m, tapering, past the corners too, so the hole in the rock has no clean border.
            for (int side = 0; side < 4; side++)
            {
                if (!anc[side]) continue;
                float edgeLen = side < 2 ? cells.height : cells.width;
                int on = Mathf.Max(2, Mathf.RoundToInt(edgeLen * 1.8f));
                for (int i = 0; i < on; i++, k++)
                {
                    float uu = -0.12f + 1.24f * (i + 0.5f + 0.7f * H(k, 1, 9, seed)) / on;
                    var e = EdgePoint(side, uu, hw, hh);
                    var start = e + Inward(side) * (0.3f + 0.5f * U(k, 2, 9, seed)); start.z = -1.2f;
                    float len = 0.5f + 1.0f * U(k, 3, 9, seed), drift = H(k, 4, 9, seed) * 0.6f;
                    float r = st.mainRadius * (0.5f + 0.4f * U(k, 5, 9, seed));
                    var mid = Vector3.Lerp(start, e, 0.6f); mid.z = -1.55f;
                    var pts = new List<Vector3> { start, mid };
                    int n = Mathf.Max(3, Mathf.CeilToInt(len / 0.2f));
                    for (int q = 0; q <= n; q++)
                    {
                        float t = q / (float)n;
                        var p = e - Inward(side) * (len * t) + Along(side) * (drift * t * t + Mathf.Sin(t * 6f + k) * 0.16f * t); // crooked, like a root on stone
                        p.z = CreeperZ - 0.05f - 0.06f * (1f - t);
                        pts.Add(p);
                    }
                    int id = tg.AddTube(pts, r, 0.014f, 0, seed + 500 + k);
                    // a side shoot or two on the longer ones: the overgrowth forks over the stone
                    if (len > 0.9f)
                    {
                        int at = 2 + Mathf.FloorToInt(n * (0.3f + 0.3f * U(k, 6, 9, seed)));
                        at = Mathf.Min(at, tg.Count(id) - 2);
                        var p0 = tg.Point(id, at);
                        var dir = (tg.Point(id, at + 1) - tg.Point(id, at - 1)).normalized;
                        dir = Quaternion.Euler(0f, 0f, (H(k, 7, 9, seed) > 0f ? 1f : -1f) * 40f) * dir;
                        var sp = new List<Vector3>();
                        for (int q = 0; q <= 3; q++) { var p = p0 + dir * (0.45f * len * q / 3f); p.z = CreeperZ - 0.06f; sp.Add(p); }
                        tg.AddTube(sp, r * 0.5f, 0.01f, 0, seed + 600 + k, id, at);
                    }
                }
            }
            // Where the top is open and the neighbouring floor runs level with it, roots spill out over that floor too.
            if (!anc[3])
            {
                int x0 = Mathf.RoundToInt(cells.xMin), x1 = Mathf.RoundToInt(cells.xMax), yTop = Mathf.RoundToInt(cells.yMax);
                for (int side = 0; side < 2; side++)
                {
                    int nx = side == 0 ? x0 - 1 : x1;
                    if (g.At(nx, yTop - 1) != '#' || g.At(nx, yTop) == '#') continue;
                    float dir = side == 0 ? -1f : 1f, ex = side == 0 ? -hw : hw;
                    for (int i = 0; i < 3; i++, k++)
                    {
                        float len = 0.4f + 0.8f * U(k, 1, 10, seed), z = Mathf.Lerp(-1.4f, 0.9f, (i + U(k, 2, 10, seed)) / 3f);
                        float r = st.mainRadius * (0.45f + 0.3f * U(k, 3, 10, seed));
                        var pts = new List<Vector3>();
                        for (int q = 0; q <= 5; q++)
                        {
                            float t = q / 5f;
                            pts.Add(new Vector3(ex - dir * 0.4f + dir * (0.4f + len) * t, hh + r * 0.35f * (1f - t), z + Mathf.Sin(t * 4f + k) * 0.15f));
                        }
                        tg.AddTube(pts, r, 0.012f, 0, seed + 1800 + k);
                    }
                }
            }
            // Branches and bark plates.
            foreach (int m in mains.ToArray())
            {
                int cnt = tg.Count(m);
                for (int b = 0; b < st.branchesPerMain; b++, k++)
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt(cnt * (0.25f + 0.55f * U(k, 1, 2, seed))), 1, cnt - 2);
                    var p = tg.Point(m, at);
                    var dir = (tg.Point(m, at + 1) - tg.Point(m, at - 1)).normalized;
                    dir = Quaternion.Euler(0f, 0f, (H(k, 2, 2, seed) > 0f ? 1f : -1f) * (35f + 30f * U(k, 3, 2, seed))) * dir;
                    float len = 0.5f + 0.9f * U(k, 4, 2, seed);
                    var end = p + dir * len + new Vector3(0f, 0f, H(k, 5, 2, seed) * 0.5f);
                    var bend = Vector3.Cross(dir, Vector3.forward) * H(k, 6, 2, seed) * 0.25f;
                    tg.AddTube(Curve(p, end, bend, hw, hh, anc, st.branchRadius, seed + 2000 + k, 0.1f), st.branchRadius, 0.02f, 0, seed + 2000 + k, m, at);
                }
                for (int pl = 0; pl < st.plates; pl++, k++)
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt(cnt * (pl + 0.5f) / st.plates), 0, cnt - 1);
                    var p = tg.Point(m, at);
                    var dir = (tg.Point(m, Mathf.Min(cnt - 1, at + 1)) - tg.Point(m, Mathf.Max(0, at - 1))).normalized;
                    float r = st.mainRadius * st.plateSize;
                    var rot = Quaternion.LookRotation(Vector3.back, dir) * Quaternion.Euler(0f, 0f, H(k, 1, 3, seed) * 20f);
                    tg.AddBlob(ProcMesh.Rock(seed + 3000 + k, new Vector3(r * 2.2f, r * 2.6f, r * 0.9f), 0, 0.25f), Matrix4x4.TRS(p + Vector3.back * r * 0.75f, rot, Vector3.one), m, at, 2);
                }
            }
            // Knots: bulbous swellings on the main roots with the slow inner glow.
            int knots = Mathf.Max(1, Mathf.RoundToInt(cells.width * cells.height * st.knotsPerSquareMetre));
            for (int q = 0; q < knots && mains.Count > 0; q++, k++)
            {
                int m = mains[Mathf.FloorToInt(U(k, 1, 4, seed) * mains.Count) % mains.Count];
                int at = Mathf.Clamp(Mathf.RoundToInt(tg.Count(m) * (0.3f + 0.4f * U(k, 2, 4, seed))), 0, tg.Count(m) - 1);
                float sz = st.knotSize * (0.8f + 0.4f * U(k, 3, 4, seed));
                var p = Clamp(tg.Point(m, at), hw, hh, anc, sz * 0.5f);
                tg.AddBlob(ProcMesh.Rock(seed + 4000 + k, new Vector3(sz, sz * 0.85f, sz), 1, 0.25f), Matrix4x4.Translate(p), m, at, 1);
            }
            tg.Finish("Roots");
            return tg;
        }

        /// <summary>Thorn runners: roots along the bottom of the cells from wall to wall at several depths, bristling
        /// with barbs (submesh 1) that reach <paramref name="tipY"/> (local) at most, so the hurt line matches.</summary>
        public static RootTangle Thorns(RoomGrid g, Rect cells, float tipY, int seed)
        {
            float hw = cells.width * 0.5f, hh = cells.height * 0.5f;
            var anc = Anchored(g, cells);
            anc[3] = false; anc[2] = false; // barbs stay inside the cells; runners lie on the floor
            var tg = new RootTangle(2);
            float[] rows = { 1.0f, 0.3f, -0.45f, -1.2f };
            int k = 0;
            for (int rIdx = 0; rIdx < rows.Length; rIdx++)
            {
                bool front = rIdx == rows.Length - 1;
                float r = 0.1f + 0.03f * U(rIdx, 1, 5, seed);
                var p0 = new Vector3(-hw - (anc[0] ? IntoRock : -r), -hh + r * 0.7f, rows[rIdx]);
                var p1 = new Vector3(hw + (anc[1] ? IntoRock : -r), -hh + r * 0.7f, rows[rIdx] + H(rIdx, 2, 5, seed) * 0.3f);
                bool fromRight = (rIdx & 1) == 1;
                if (fromRight) (p0, p1) = (p1, p0);
                var pts = new List<Vector3>();
                int n = Mathf.Max(4, Mathf.CeilToInt(cells.width / 0.2f));
                for (int i = 0; i <= n; i++)
                {
                    var p = Vector3.Lerp(p0, p1, i / (float)n);
                    p.y += Mathf.Abs(Mathf.Sin(i * 0.7f + rIdx * 2f)) * 0.08f;
                    p.z += Mathf.Sin(i * 0.5f + rIdx) * 0.12f;
                    pts.Add(p);
                }
                int id = tg.AddTube(pts, r, r * 0.85f, 0, seed + rIdx);
                // barbs every ~0.2 m along the runner, broad based and sharp, leaning both ways
                for (int i = 1; i < n; i++, k++)
                {
                    var p = tg.Point(id, i);
                    if (p.x < -hw + 0.08f || p.x > hw - 0.08f) continue;
                    float h0 = U(k, 1, 6, seed), lean = H(k, 2, 6, seed) * 32f;
                    float room = tipY - (p.y + r * 0.6f);
                    float len = Mathf.Max(0.15f, room * (front ? 0.35f + 0.25f * h0 : 0.6f + 0.4f * h0)) / Mathf.Cos(lean * Mathf.Deg2Rad);
                    var rot = Quaternion.Euler(H(k, 3, 6, seed) * 15f, k * 41f, lean);
                    tg.AddBlob(ProcMesh.Spike(seed + 100 + k, len, 0.07f + 0.03f * h0), Matrix4x4.TRS(p + Vector3.up * r * 0.5f, rot, Vector3.one), id, i, 1);
                    if ((k & 3) == 0) // a small sideways barb as well
                        tg.AddBlob(ProcMesh.Spike(seed + 300 + k, len * 0.4f, 0.05f), Matrix4x4.TRS(p, Quaternion.Euler(0f, 0f, lean > 0f ? 70f : -70f), Vector3.one), id, i, 1);
                }
                // creepers where each runner comes out of the wall
                foreach (int side in new[] { 0, 1 })
                {
                    if (!anc[side]) continue;
                    var e = new Vector3(side == 0 ? -hw : hw, -hh + 0.15f + 0.2f * rIdx, CreeperZ);
                    var far = e + (side == 0 ? Vector3.left : Vector3.right) * (0.35f + 0.3f * U(rIdx, side, 7, seed)) + Vector3.up * H(rIdx, side, 8, seed) * 0.3f;
                    if (rIdx < 2) tg.AddTube(new List<Vector3> { far, Vector3.Lerp(far, e, 0.5f), e }, 0.025f, 0.06f, 0, seed + 700 + rIdx * 2 + side);
                }
            }
            tg.Finish("ThornRoots");
            return tg;
        }

        /// <summary>A box mesh filling exactly the local rect, from <paramref name="zFront"/> to <paramref name="zBack"/>.</summary>
        public static Mesh Box(float hw, float hh, float zFront, float zBack, float topInset = 0f)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float y1 = hh - topInset;
            Vector3[] c = { new(-hw, -hh, zFront), new(hw, -hh, zFront), new(hw, y1, zFront), new(-hw, y1, zFront), new(-hw, -hh, zBack), new(hw, -hh, zBack), new(hw, y1, zBack), new(-hw, y1, zBack) };
            v.AddRange(c);
            int[] q = { 0, 3, 2, 1, /*front*/ 3, 7, 6, 2, /*top*/ 4, 0, 1, 5, /*bottom*/ 4, 7, 3, 0, /*left*/ 1, 2, 6, 5 /*right*/ };
            for (int i = 0; i < q.Length; i += 4) t.AddRange(new[] { q[i], q[i + 1], q[i + 2], q[i], q[i + 2], q[i + 3] });
            return ProcMesh.Flat(v, t, "Backing");
        }
    }
}
