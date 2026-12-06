using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Visual anchoring of floating platforms: a rock block that touches no wall stands on a natural pillar set
    /// behind the play plane (no collision), so it never reads as a chunk hanging in the air with a void behind it.
    /// Auditoría 2026-12-05 row 8 ("mesas clonadas"): the pillars were one perfectly symmetric hourglass and the slabs one
    /// rounded disc, repeated two or three times a room. Now each pillar takes one of five silhouettes (leaning, forked,
    /// twisted, root-bound, broken; <see cref="Variety.Sequence"/>: never the same as its neighbour), its two sides curve
    /// differently, and each slab is lopsided with chipped edges. Only the drawing changes: the walkable top and the
    /// colliders stay on the grid.</summary>
    public sealed partial class RoomView
    {
        const float PillarZ = 2.7f;

        /// <summary>The five pillar silhouettes, in the order <see cref="Variety.Sequence"/> indexes them.</summary>
        public enum SupportKind { Leaning, Forked, Twisted, RootBound, Broken }

        /// <summary>A floating block found in the room's rock: its cells' bounds, whether water touches it, its salt.</summary>
        public struct Slab
        {
            /// <summary>The block's cells' bounds (room space).</summary>
            public Rect Bounds;
            /// <summary>Water touches it (an islet).</summary>
            public bool Wet;
            /// <summary>Its salt (cell count and first cell), as the pillars always used.</summary>
            public int Key;
        }

        List<Slab> slabs;
        Dictionary<Vector2Int, Vector3> slabShape;

        /// <summary>Slabs this many cells tall or less get the lopsided, chipped outline (a thick block keeps its mass).</summary>
        const int SlabMaxHeight = 3;
        /// <summary>Slab outline: how far the heavy end's underside hangs below the grid (m), how much thinner the light
        /// end is (m), how far the light end is undercut (m), a chip's depth (m) and how far back the top's back rim
        /// wanders (m, only backwards: the grass stays on the rock).</summary>
        const float SlabHeavyDrop = 0.34f, SlabLightLift = 0.24f, SlabUndercut = 0.5f, SlabChip = 0.3f, SlabBackWander = 0.75f;

        List<Slab> Slabs() => slabs ??= FindSlabs(Grid);

        static float GroundUnder(RoomGrid g, int x, int y)
        {
            for (int yy = y - 1; yy >= 0; yy--) if (IsRock(g.At(x, yy))) return yy + 1f;
            return 0f;
        }

        /// <summary>The floating blocks of a room (rock touching no edge, with air under it): the same test the pillars
        /// always used.</summary>
        public static List<Slab> FindSlabs(RoomGrid g)
        {
            var list = new List<Slab>();
            var seen = new HashSet<Vector2Int>();
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                {
                    var start = new Vector2Int(x, y);
                    if (!IsRock(g.At(x, y)) || seen.Contains(start)) continue;
                    var comp = new List<Vector2Int>(); var q = new Stack<Vector2Int>();
                    q.Push(start); seen.Add(start);
                    bool border = false, wet = false;
                    while (q.Count > 0)
                    {
                        var p = q.Pop(); comp.Add(p);
                        if (p.x == 0 || p.y == 0 || p.x == g.W - 1 || p.y == g.H - 1) border = true;
                        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        {
                            var n = p + d;
                            if (n.x < 0 || n.y < 0 || n.x >= g.W || n.y >= g.H) continue;
                            if (WaterCells.IsWater(g.At(n.x, n.y))) wet = true;
                            if (seen.Contains(n) || !IsRock(g.At(n.x, n.y))) continue;
                            seen.Add(n); q.Push(n);
                        }
                    }
                    if (border) continue;
                    var b = RoomGrid.Bounds(comp);
                    float ground = GroundUnder(g, Mathf.FloorToInt(b.center.x), (int)b.yMin);
                    if (b.yMin - ground < 0.6f) continue;
                    list.Add(new Slab { Bounds = b, Wet = wet, Key = comp.Count + x * 31 + y * 7 });
                }
            return list;
        }

        /// <summary>The offset of a rock corner that belongs to a floating slab's outline (see the class summary): x, y
        /// for every ring; z only for the back ring (<paramref name="layer"/> 2), and only backwards. The top row never
        /// moves in x or y: the golem's feet stay on the grid.</summary>
        Vector3 SlabShape(int cx, int cy, int layer)
        {
            if (slabShape == null) BuildSlabShapes();
            if (!slabShape.TryGetValue(new Vector2Int(cx, cy), out var o)) return Vector3.zero;
            return layer == 2 ? o : new Vector3(o.x, o.y, 0f);
        }

        void BuildSlabShapes()
        {
            // Ruinas' carved slabs stay cut stone
            slabShape = Def == null || (kit.biome != null && kit.biome.supportColumns) ? new Dictionary<Vector2Int, Vector3>() : SlabOutline(Grid, seed);
        }

        /// <summary>The outline offsets of every floating slab of a room (see <see cref="SlabShape"/>), by rock corner:
        /// x and y move the corner on every ring, z pushes the back ring back. Corners on a slab's top row never move in
        /// x or y. Islets in water keep their own rounding (waterLook.isletRound) and get none.</summary>
        public static Dictionary<Vector2Int, Vector3> SlabOutline(RoomGrid grid, int seed)
        {
            var outline = new Dictionary<Vector2Int, Vector3>();
            foreach (var s in FindSlabs(grid))
            {
                var b = s.Bounds;
                if (s.Wet || b.height > SlabMaxHeight || b.width < 2f) continue;
                int x0 = (int)b.xMin, x1 = (int)b.xMax, y0 = (int)b.yMin, y1 = (int)b.yMax;
                bool heavyLeft = Variety.U(s.Key, 1, seed) < 0.5f;
                // one or two chips along the underside, never at the ends
                int span = x1 - x0;
                int chipA = x0 + 1 + (int)(Variety.U(s.Key, 2, seed) * Mathf.Max(1, span - 1));
                int chipB = span >= 6 && Variety.U(s.Key, 3, seed) < 0.6f ? x0 + 1 + (int)(Variety.U(s.Key, 4, seed) * (span - 1)) : -99;
                for (int cy = y0; cy <= y1; cy++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        // only corners whose rock is all this slab's (no other block shares them)
                        bool any = false, foreign = false;
                        for (int dx = -1; dx <= 0; dx++)
                            for (int dy = -1; dy <= 0; dy++)
                            {
                                int ax = cx + dx, ay = cy + dy;
                                if (!IsRock(grid.At(ax, ay))) continue;
                                if (ax < x0 || ax >= x1 || ay < y0 || ay >= y1) foreign = true; else any = true;
                            }
                        if (!any || foreign) continue;
                        float u = span > 0 ? (cx - x0) / (float)span : 0.5f;
                        float hv = heavyLeft ? 1f - u : u; // 1 at the heavy end
                        var o = Vector3.zero;
                        if (cy < y1)
                        {
                            // the underside and the ends below the top: lopsided, the heavy end hangs lower
                            float lift = Mathf.Lerp(SlabLightLift, -SlabHeavyDrop, Mathf.Pow(hv, 1.3f));
                            o.y = cy == y0 ? lift : lift * 0.5f;
                            if (cy == y0 && (cx == chipA || cx == chipB)) o.y += SlabChip * (0.8f + 0.5f * Variety.U(cx, 5, seed));
                            if (cx == x0 || cx == x1)
                            {
                                bool lightEnd = hv < 0.5f;
                                float inward = (lightEnd ? SlabUndercut : 0.12f) * (cy == y0 ? 1f : 0.5f);
                                o.x = cx == x0 ? inward : -inward;
                            }
                        }
                        // the back rim wanders backwards (slow, lopsided): the top reads as a worn rock, not a disc
                        float wander = 0.5f + 0.5f * ProcMesh.Noise3(new Vector3(cx * 0.45f, s.Key * 0.13f, 41f), seed);
                        o.z = SlabBackWander * Mathf.Clamp01(wander * (0.5f + 0.7f * hv));
                        outline[new Vector2Int(cx, cy)] = o;
                    }
            }
            return outline;
        }

        void BuildSupports()
        {
            var verts = new List<Vector3>(); var tris = new List<int>();
            var plain = new List<Slab>();
            foreach (var s in Slabs())
            {
                var b = s.Bounds;
                float cx = b.center.x;
                float ground = GroundBelow(Mathf.FloorToInt(cx), (int)b.yMin);
                int x = (int)b.xMin, y = (int)b.yMin;
                if (kit.biome != null && kit.biome.supportColumns && kit.mats != null && kit.mats.TryGetValue("carved", out var carved))
                {
                    // the stone people's column under it (Ruinas): straight, with its base and capital
                    float top = b.yMin + 0.3f, foot = ground - 0.4f;
                    Put("Supports", ProcMesh.RuinColumn(seed + s.Key, top - foot, Mathf.Clamp(b.width * 0.12f, 0.45f, 0.75f)),
                        carved, new Vector3(cx + 0.6f * ProcMesh.Hash(x, y, 3, seed), foot, PillarZ), false);
                    continue;
                }
                plain.Add(s);
            }
            // left to right, so "neighbour" means the next pillar across the room
            plain.Sort((a, b) => a.Bounds.center.x.CompareTo(b.Bounds.center.x));
            var kinds = Variety.Sequence(plain.Count, 5, seed * 3 + 17);
            for (int i = 0; i < plain.Count; i++)
            {
                var s = plain[i]; var b = s.Bounds;
                var kind = (SupportKind)kinds[i];
                // an islet in water keeps its pillar inside its own span (it breaks loose in L8): no roots over the water
                if (s.Wet && kind == SupportKind.RootBound)
                    kind = (i > 0 && kinds[i - 1] == (int)SupportKind.Twisted) || (i + 1 < kinds.Length && kinds[i + 1] == (int)SupportKind.Twisted)
                        ? SupportKind.Leaning : SupportKind.Twisted;
                float cx = b.center.x;
                float ground = GroundBelow(Mathf.FloorToInt(cx), (int)b.yMin);
                Support(verts, tris, kind, cx, ground - 0.6f, b.yMin + 0.4f, Mathf.Clamp(b.width * 0.6f, 1.4f, 3f), s.Key, b.width * 0.5f + (s.Wet ? 0f : 1f));
            }
            if (verts.Count > 0) Put("Supports", ProcMesh.Flat(verts, tris, "Supports_" + Def.id), kit.rockDark);
        }

        /// <summary>Pillar side profile: share of the half width at the neck, how far foot and crown flare out, and how
        /// sharply (a high power: a flare that stays narrow and opens late).</summary>
        struct PillarSide { public float Neck, Foot, Crown, FootPow, CrownPow; }

        float PH(int k, int salt) => Variety.U(k, salt, seed);

        PillarSide RandomSide(int k, int salt, float footK, float crownK) => new PillarSide
        {
            Neck = 0.38f + 0.14f * PH(k, salt),
            Foot = footK * (0.45f + 0.55f * PH(k, salt + 1)),
            Crown = crownK * (0.4f + 0.6f * PH(k, salt + 2)),
            FootPow = 1.6f + 1.6f * PH(k, salt + 3),
            CrownPow = 1.4f + 2.2f * PH(k, salt + 4),
        };

        /// <summary>Half width share at height share <paramref name="t"/> for one side, narrowest at <paramref name="waist"/>.</summary>
        static float Profile(PillarSide s, float t, float waist)
        {
            float r = s.Neck;
            if (t < waist) r += s.Foot * Mathf.Pow((waist - t) / waist, s.FootPow);
            else r += s.Crown * Mathf.Pow((t - waist) / (1f - waist), s.CrownPow);
            return r;
        }

        /// <summary>One pillar of <paramref name="kind"/> from y0 (buried) to y1 (under the slab) at cx, reaching at most
        /// about <paramref name="reach"/> m to either side of cx.</summary>
        void Support(List<Vector3> verts, List<int> tris, SupportKind kind, float cx, float y0, float y1, float width, int k, float reach)
        {
            float h = y1 - y0, half = width * 0.5f;
            float dir = PH(k, 9) < 0.5f ? -1f : 1f;
            float waist = 0.35f + 0.3f * PH(k, 10);
            switch (kind)
            {
                case SupportKind.Leaning:
                {
                    // the foot stands off to one side and the trunk leans across to the slab; the side it leans over
                    // flares at the crown, the other at the foot
                    float lean = Mathf.Max(0.2f, Mathf.Min(reach - half, half * (0.6f + 0.5f * PH(k, 11))));
                    var outer = RandomSide(k, 20, 0.5f, 1.0f); var inner = RandomSide(k, 30, 0.9f, 0.35f);
                    Column(verts, tris, cx, y0, h, t => dir * lean * (0.55f - t) * 1.2f + 0.1f * width * Mathf.Sin(t * Mathf.PI),
                        t => half * Profile(dir > 0 ? inner : outer, t, waist), t => half * Profile(dir > 0 ? outer : inner, t, waist), 0f, k, 0.1f);
                    break;
                }
                case SupportKind.Forked:
                {
                    // two trunks from two feet that meet in one crown under the slab ("de dos troncos")
                    float spread = Mathf.Max(0.3f, Mathf.Min(reach - half * 0.6f, half * (0.8f + 0.4f * PH(k, 12))));
                    float merge = 0.5f + 0.2f * PH(k, 13);
                    for (int f = 0; f < 2; f++)
                    {
                        float side = f == 0 ? -dir : dir;
                        float footX = side * spread * (f == 0 ? 1f : 0.7f + 0.2f * PH(k, 14));
                        var l = RandomSide(k, 40 + f * 10, 0.6f, 0.5f); var r = RandomSide(k, 45 + f * 10, 0.6f, 0.5f);
                        float thin = f == 0 ? 0.62f : 0.48f;
                        float myMerge = merge * (f == 0 ? 1f : 0.88f);
                        float topX = side * half * 0.15f;
                        Column(verts, tris, cx, y0, h, t => Mathf.Lerp(footX, topX, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / myMerge))),
                            t => half * thin * Profile(l, t, myMerge * 0.6f) * (t > myMerge ? 1.25f : 1f),
                            t => half * thin * Profile(r, t, myMerge * 0.6f) * (t > myMerge ? 1.25f : 1f), 0f, k + f * 101, 0.12f);
                    }
                    break;
                }
                case SupportKind.Twisted:
                {
                    // a wrung column: its axis wanders in a slow S and its flutes spiral round it
                    var l = RandomSide(k, 60, 0.7f, 0.8f); var r = RandomSide(k, 66, 0.7f, 0.8f);
                    float amp = Mathf.Max(0.15f, Mathf.Min(reach - half, half * (0.35f + 0.25f * PH(k, 15))));
                    float ph = PH(k, 16) * Mathf.PI * 2f;
                    Column(verts, tris, cx, y0, h, t => amp * Mathf.Sin(ph + t * Mathf.PI * 1.6f) * Mathf.Sin(t * Mathf.PI),
                        t => half * Profile(l, t, waist), t => half * Profile(r, t, waist), dir * Mathf.PI * (1.2f + 0.8f * PH(k, 17)), k, 0.2f);
                    break;
                }
                case SupportKind.RootBound:
                {
                    // a slimmer column whose foot breaks into roots that grip the rock below, more on one side
                    var l = RandomSide(k, 70, 0.25f, 0.8f); var r = RandomSide(k, 76, 0.25f, 0.8f);
                    float sway = 0.15f * width * (PH(k, 18) - 0.5f);
                    Column(verts, tris, cx, y0, h, t => sway * Mathf.Sin(t * Mathf.PI * 1.3f),
                        t => half * 0.85f * Profile(l, t, waist * 0.8f), t => half * 0.85f * Profile(r, t, waist * 0.8f), 0f, k, 0.1f);
                    int n = 3 + (int)(PH(k, 19) * 2.99f);
                    for (int i = 0; i < n; i++)
                    {
                        float side = i == 1 ? -dir : dir; // most of them on one side
                        float from = 0.1f + 0.22f * PH(k, 80 + i);
                        float fy = y0 + 0.6f + (h - 0.6f) * from;
                        float footX = side * Mathf.Min(reach + 0.5f, half * (1.1f + 1.4f * PH(k, 90 + i)));
                        float footZ = PillarZ + (PH(k, 100 + i) - 0.5f) * 1.6f;
                        Root(verts, tris, new Vector3(cx + side * half * 0.45f, fy, PillarZ + (PH(k, 110 + i) - 0.5f) * 0.6f),
                            new Vector3(cx + footX, y0 + 0.45f, footZ), half * (0.22f + 0.12f * PH(k, 120 + i)), 0.4f + 0.5f * PH(k, 130 + i));
                    }
                    break;
                }
                default: // Broken
                {
                    // snapped: a stump with a ragged top, and the upper part hanging from the slab, slipped sideways
                    // and resting into the stump (still touching: the slab never floats)
                    float cut = 0.38f + 0.2f * PH(k, 21);
                    float slip = dir * Mathf.Max(0.15f, Mathf.Min(reach - half, half * (0.3f + 0.25f * PH(k, 22))));
                    var l = RandomSide(k, 140, 0.8f, 0.3f); var r = RandomSide(k, 146, 0.8f, 0.3f);
                    float lowH = h * (cut + 0.04f);
                    Column(verts, tris, cx, y0, lowH, t => 0.05f * width * Mathf.Sin(t * 2f),
                        t => half * (Profile(l, t * cut, waist) + 0.08f), t => half * (Profile(r, t * cut, waist) + 0.08f), 0f, k, 0.12f, ragged: true);
                    var ul = RandomSide(k, 150, 0.3f, 1f); var ur = RandomSide(k, 156, 0.3f, 1f);
                    float upFrom = y0 + h * (cut - 0.07f);
                    float upH = y1 - upFrom;
                    Column(verts, tris, cx, upFrom, upH, t => slip * (1f - t) * (1f - t),
                        t => half * Profile(ul, cut + t * (1f - cut), waist) * (0.75f + 0.25f * t),
                        t => half * Profile(ur, cut + t * (1f - cut), waist) * (0.75f + 0.25f * t), 0f, k + 7, 0.1f, raggedFoot: true);
                    break;
                }
            }
        }

        /// <summary>
        /// A worn column from <paramref name="y0"/> up <paramref name="h"/> m: its axis at cx + <paramref name="axis"/>(t),
        /// its left and right half widths from their own profiles (so one curve can be deeper than the other), its
        /// flutes turning <paramref name="twist"/> radians bottom to top. Ragged: the top ring breaks unevenly (a snapped
        /// stump); raggedFoot: the bottom ring does.
        /// </summary>
        void Column(List<Vector3> verts, List<int> tris, float cx, float y0, float h, System.Func<float, float> axis,
            System.Func<float, float> radL, System.Func<float, float> radR, float twist, int k, float flute, bool ragged = false, bool raggedFoot = false)
        {
            const int Sides = 10;
            int rings = Mathf.Max(5, Mathf.CeilToInt(h / 0.45f) + 1);
            int baseIndex = verts.Count;
            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1);
                float slow = 1f + 0.16f * ProcMesh.Noise3(new Vector3(k * 0.37f, t * h * 0.35f, 5f), seed);
                float rl = radL(t) * slow, rr = radR(t) * slow;
                float ox = axis(t) + 0.12f * ProcMesh.Noise3(new Vector3(k * 0.53f, t * h * 0.22f, 9f), seed);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    float c = Mathf.Cos(a);
                    float rad = Mathf.Lerp(rl, rr, c * 0.5f + 0.5f);
                    // ridges run down the column (water-worn flutes), turning with the twist
                    float fl = 1f + flute * ProcMesh.Noise3(new Vector3(s * 0.9f + k + twist * t * 1.6f, t * h * 0.12f, 13f), seed)
                             + (twist != 0f ? 0.12f * Mathf.Sin(a * 3f + twist * t) : 0f);
                    float y = y0 + h * t;
                    if (ragged && r == rings - 1) y -= 0.15f + 0.45f * Variety.U(s, k, seed);
                    if (raggedFoot && r == 0) y += 0.1f + 0.35f * Variety.U(s, k + 1, seed);
                    verts.Add(new Vector3(cx + ox + c * rad * fl, y, PillarZ + Mathf.Sin(a) * (rl + rr) * 0.4f * fl));
                }
            }
            for (int r = 0; r < rings - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a0 = baseIndex + r * Sides + s, a1 = baseIndex + r * Sides + (s + 1) % Sides;
                    int b0 = a0 + Sides, b1 = a1 + Sides;
                    tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            // caps, so a ragged end is not an open ring
            if (ragged || raggedFoot)
            {
                int ring = ragged ? rings - 1 : 0;
                int c0 = verts.Count;
                var mid = Vector3.zero;
                for (int s = 0; s < Sides; s++) mid += verts[baseIndex + ring * Sides + s];
                verts.Add(mid / Sides);
                for (int s = 0; s < Sides; s++)
                {
                    int a = baseIndex + ring * Sides + s, b = baseIndex + ring * Sides + (s + 1) % Sides;
                    if (ragged) tris.AddRange(new[] { a, c0, b }); else tris.AddRange(new[] { a, b, c0 });
                }
            }
        }

        /// <summary>A root from the column's flank down to the rock below: a tapering tube that arches out and then
        /// down to grip the ground.</summary>
        void Root(List<Vector3> verts, List<int> tris, Vector3 from, Vector3 to, float r0, float arch)
        {
            const int Sides = 6, Rings = 9;
            int b = verts.Count;
            for (int j = 0; j < Rings; j++)
            {
                float t = j / (Rings - 1f);
                var p = Vector3.Lerp(from, to, t);
                // out first, then down: the root bulges up and outward from a straight line
                p.y += Mathf.Sin(t * Mathf.PI) * arch * Mathf.Abs(to.x - from.x) * 0.35f;
                var d = (Vector3.Lerp(from, to, Mathf.Min(1f, t + 0.1f)) - Vector3.Lerp(from, to, Mathf.Max(0f, t - 0.1f))).normalized;
                var side = Vector3.Cross(d, Vector3.forward).normalized;
                if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                var up = Vector3.Cross(side, d).normalized;
                float r = Mathf.Lerp(r0, r0 * 0.3f, t) * (j == Rings - 1 ? 1.6f : 1f); // the tip spreads where it grips
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    verts.Add(p + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r);
                }
            }
            for (int j = 0; j < Rings - 1; j++)
                for (int s = 0; s < Sides; s++)
                {
                    int a0 = b + j * Sides + s, a1 = b + j * Sides + (s + 1) % Sides;
                    int b0 = a0 + Sides, b1 = a1 + Sides;
                    tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
        }
    }
}
