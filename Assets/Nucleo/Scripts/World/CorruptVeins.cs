using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The corruption's veins (venas-corrupcion, audit row 4; design/arte/luz-zonas.md "Venas de la corrupción"): the
    /// tuning, read from Resources/venas-corrupcion.json. Every length is in metres (one grid cell is one metre).
    /// </summary>
    [Serializable]
    public sealed class CorruptVeinConfig
    {
        /// <summary>Why the numbers are what they are.</summary>
        public string note;
        /// <summary>At most this many origins grow veins in one room (few and thick, never a net).</summary>
        public int maxOrigins = 3;
        /// <summary>Origins closer than this to one already taken share its veins.</summary>
        public float mergeDistance = 7f;
        /// <summary>Trunks per origin (one along the rock each way).</summary>
        public int trunksPerOrigin = 2;
        /// <summary>How far from an origin (m) its trunk may start: farther and the origin grows nothing.</summary>
        public float anchorSearch = 6f;
        /// <summary>A trunk's length: this share of the corruption's radius, kept between min and max.</summary>
        public float trunkPerRadius = 0.6f, trunkMin = 5f, trunkMax = 9f;
        /// <summary>Where along its trunk each of the two branches leaves (share of the trunk's length) and their length
        /// against the trunk; where a branch's twig leaves and its length against the branch.</summary>
        public float branchAt0 = 0.3f, branchAt1 = 0.62f, branchShare = 0.38f, twigAt = 0.5f, twigShare = 0.45f;
        /// <summary>The turn (degrees) of a branch and of a twig off their parent.</summary>
        public float branchTurn = 42f, twigTurn = 35f;
        /// <summary>Walk: step (m), largest turn per step (degrees), how deep under the rock's surface (m) a trunk, a
        /// branch and a twig keep, and the least depth anything may come to the air (so no vein crosses a silhouette).</summary>
        public float step = 0.45f, maxTurn = 24f, trunkDepth = 0.5f, branchDepth = 1.0f, twigDepth = 1.4f, minDepth = 0.3f;
        /// <summary>A crack is never a ruled line nor a wave: it goes in runs of jogRunMin to jogRunMax steps, each with
        /// its own lean (jogWeight) and a depth off the one it wants by up to this share, picked at random (seeded).</summary>
        public float wobble = 0.45f;
        public int jogRunMin = 2, jogRunMax = 5;
        /// <summary>A vein squeezed in thin rock (no way on deeper than this share of the depth it wants) goes on for at most this
        /// many metres: a thin slab over water carries a short crack, never a tube along its length.</summary>
        public float shallowK = 1.4f, shallowRun = 1.8f;
        /// <summary>Length (m) of a branch or twig forking off in thin rock.</summary>
        public float forkLength = 0.9f;
        /// <summary>No vein comes nearer than this (m) to another, except where it leaves its parent: they never cross.</summary>
        public float clearance = 0.7f;
        /// <summary>Walk weights: holding the depth, keeping straight, going away from the origin, and the crack's jog.</summary>
        public float depthWeight = 1.6f, turnWeight = 0.35f, awayWeight = 0.8f, jogWeight = 0.5f;
        /// <summary>Half-width (m) of the glow at a trunk's root; a branch's and a twig's root against the parent's width
        /// where they leave; how much every vein thins to its tip; the dark lip's half-width against the glow's.</summary>
        public float trunkWidth = 0.16f, branchWidth = 0.7f, twigWidth = 0.7f, taper = 0.22f, lipK = 1.7f;
        /// <summary>The colours (exact palette steps, NucleoPalette.Corrupt). A vein is mostly a dark crack: the lip, then
        /// its body; the pulse lifts the body two steps (behind the front, at the front) as it passes. Only the trunk has
        /// a thin glowing core, and only near its origin.</summary>
        public string lip = "1a0d1f", body = "4a2156", warm = "9c3c9e", hot = "d055c9", core = "d055c9";
        /// <summary>The core: its half-width against the body's, and how far (m) from the origin it reaches, thinning out.</summary>
        public float coreK = 0.45f, coreLength = 5f;
        /// <summary>Twigs are dark cracks only (lip and body, no pulse beyond this level).</summary>
        public int pulseLevels = 2;
        /// <summary>The pulse: speed (m/s) out from the origin, the band's length (m), and the time between pulses (s),
        /// each origin its own between min and max and its own phase, so a room's veins never beat together.</summary>
        public float pulseSpeed = 5f, pulseBand = 2.4f, pulseEveryMin = 3.4f, pulseEveryMax = 4.6f;
        /// <summary>Depth (room z) of the veins: just in front of the rock's front faces (RoomView.ZFront -1.6, its corners up to 0.35 nearer).</summary>
        public float z = -1.98f;

        static CorruptVeinConfig cached;

        /// <summary>The file in Resources (cached), or the defaults.</summary>
        public static CorruptVeinConfig Load()
        {
            if (cached != null) return cached;
            var ta = Resources.Load<TextAsset>("venas-corrupcion");
            cached = ta != null ? JsonUtility.FromJson<CorruptVeinConfig>(ta.text) : new CorruptVeinConfig();
            return cached;
        }
    }

    /// <summary>Where the corruption of a room comes from: a corrupt feature still standing, or the boss.</summary>
    public readonly struct VeinOrigin
    {
        /// <summary>Room-local position (m).</summary>
        public readonly Vector2 at;
        /// <summary>Higher first (the boss, then the nodes and the rest).</summary>
        public readonly int priority;
        /// <summary>Makes an origin.</summary>
        public VeinOrigin(Vector2 at, int priority) { this.at = at; this.priority = priority; }
    }

    /// <summary>One vein: a trunk (level 0), a branch (1) or a twig (2), as a polyline on the rock's front face.</summary>
    public sealed class VeinBranch
    {
        /// <summary>0 trunk, 1 branch, 2 twig.</summary>
        public int level;
        /// <summary>Index of the origin it grows from (in the list <see cref="CorruptVeinGrowth.Grow"/> was given).</summary>
        public int origin;
        /// <summary>Index of the vein it leaves from (-1 for a trunk).</summary>
        public int parent = -1;
        /// <summary>Its points (room-local m), root first.</summary>
        public readonly List<Vector2> points = new();
        /// <summary>Half-width of the glow at each point (thinning to the tip).</summary>
        public readonly List<float> widths = new();
        /// <summary>Distance (m) along the veins from the origin at each point: the pulse runs out along it.</summary>
        public readonly List<float> dist = new();
        /// <summary>Length (m) along its points.</summary>
        public float Length => dist.Count > 1 ? dist[dist.Count - 1] - dist[0] : 0f;
    }

    /// <summary>
    /// Grows the corruption's veins from their origins over a room's rock (pure logic, deterministic for a seed): from
    /// each origin a trunk runs each way along the rock a little under its surface, following the edge (floors, walls,
    /// ceilings); each trunk puts two branches deeper into the rock and each branch one twig, everything thinning to
    /// its tip. A vein never comes closer than <see cref="CorruptVeinConfig.minDepth"/> to the air and never leaves the
    /// room, so it never crosses a silhouette.
    /// </summary>
    public static class CorruptVeinGrowth
    {
        /// <summary>How far (cells) the depth below the surface is measured; deeper reads as this deep.</summary>
        const int DepthWindow = 4;

        /// <summary>The grid kinds whose feature grows veins while it stands: crust, deep crust, node, thorns, murky water,
        /// root crust, source knots (the same as ZoneGame's "anything corrupt left"); and the boss spawn, while unbeaten.</summary>
        public const string CorruptKinds = "cDNXwnaf";

        /// <summary>True if a feature of kind <paramref name="kind"/> grows veins: it is corrupt and not yet cleaned
        /// (<paramref name="cleaned"/>: purified, or for the boss, beaten).</summary>
        public static bool GrowsVeins(char kind, bool cleaned) => !cleaned && (kind == 'B' || CorruptKinds.IndexOf(kind) >= 0);

        /// <summary>Depth (m) of a point under the rock's surface: its distance to the nearest air cell (0 in the air).</summary>
        public static float Depth(Func<int, int, bool> solid, Vector2 p)
        {
            int cx = Mathf.FloorToInt(p.x), cy = Mathf.FloorToInt(p.y);
            if (!solid(cx, cy)) return 0f;
            float best = DepthWindow;
            for (int dy = -DepthWindow; dy <= DepthWindow; dy++)
                for (int dx = -DepthWindow; dx <= DepthWindow; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (solid(x, y)) continue;
                    float ex = Mathf.Max(x - p.x, 0f, p.x - (x + 1)), ey = Mathf.Max(y - p.y, 0f, p.y - (y + 1));
                    float d = Mathf.Sqrt(ex * ex + ey * ey);
                    if (d < best) best = d;
                }
            return best;
        }

        /// <summary>
        /// The origins that grow veins: the highest priority first (then the nearest to the corruption's centre), at
        /// most <see cref="CorruptVeinConfig.maxOrigins"/>, none closer than <see cref="CorruptVeinConfig.mergeDistance"/>
        /// to one already taken, and only those inside the room.
        /// </summary>
        public static List<VeinOrigin> PickOrigins(IEnumerable<VeinOrigin> candidates, Vector2 center, int w, int h, CorruptVeinConfig cfg)
        {
            var all = new List<VeinOrigin>();
            foreach (var c in candidates)
                if (c.at.x >= 0f && c.at.y >= 0f && c.at.x <= w && c.at.y <= h) all.Add(c);
            // stable order: priority, then distance to the centre, then position (ties never depend on the input order)
            all.Sort((a, b) =>
            {
                int k = b.priority.CompareTo(a.priority);
                if (k != 0) return k;
                k = (a.at - center).sqrMagnitude.CompareTo((b.at - center).sqrMagnitude);
                if (k != 0) return k;
                k = a.at.x.CompareTo(b.at.x);
                return k != 0 ? k : a.at.y.CompareTo(b.at.y);
            });
            var taken = new List<VeinOrigin>();
            foreach (var c in all)
            {
                if (taken.Count >= cfg.maxOrigins) break;
                bool near = false;
                foreach (var t in taken) if ((t.at - c.at).magnitude < cfg.mergeDistance) { near = true; break; }
                if (!near) taken.Add(c);
            }
            return taken;
        }

        /// <summary>
        /// The veins of a room: <paramref name="solid"/> says which cells are rock (outside the room too),
        /// <paramref name="w"/> x <paramref name="h"/> is the room, <paramref name="radius"/> the corruption's radius
        /// (it sets the trunks' length). Deterministic for <paramref name="seed"/>.
        /// </summary>
        public static List<VeinBranch> Grow(Func<int, int, bool> solid, int w, int h, IList<VeinOrigin> origins, float radius, int seed, CorruptVeinConfig cfg)
        {
            var veins = new List<VeinBranch>();
            float trunkLen = Mathf.Clamp(radius * cfg.trunkPerRadius, cfg.trunkMin, cfg.trunkMax);
            for (int o = 0; o < origins.Count; o++)
            {
                if (!Anchor(solid, w, h, origins[o].at, cfg, out var anchor, out bool onGround)) continue;
                var normal = onGround ? Vector2.down : Inward(solid, anchor); // under the ground it stands on: along it
                var tangent = new Vector2(-normal.y, normal.x);
                for (int t = 0; t < cfg.trunksPerOrigin; t++)
                {
                    var dir = t % 2 == 0 ? tangent : -tangent;
                    var trunk = new VeinBranch { level = 0, origin = o };
                    Walk(solid, w, h, veins, trunk, anchor, dir, Vector2.Distance(origins[o].at, anchor), trunkLen, cfg.trunkDepth, cfg.trunkWidth,
                        origins[o].at, seed * 31 + o * 7 + t, cfg);
                    if (trunk.points.Count < 3) continue;
                    int ti = veins.Count; veins.Add(trunk);
                    float[] at = { cfg.branchAt0, cfg.branchAt1 };
                    for (int b = 0; b < at.Length; b++)
                    {
                        int bi = Sprout(solid, w, h, veins, ti, at[b], cfg.branchTurn, trunkLen * cfg.branchShare, cfg.branchDepth, cfg.branchWidth, 1,
                            origins[o].at, seed * 31 + o * 7 + t * 3 + b + 101, cfg);
                        if (bi < 0) continue;
                        Sprout(solid, w, h, veins, bi, cfg.twigAt, cfg.twigTurn, veins[bi].Length * cfg.twigShare, cfg.twigDepth, cfg.twigWidth, 2,
                            origins[o].at, seed * 31 + o * 7 + t * 3 + b + 211, cfg);
                    }
                }
            }
            return veins;
        }

        /// <summary>Where an origin's trunk starts: under the ground it stands on (the nearest column whose rock top is
        /// least below it, so a pit beside it does not pull the trunk down), the trunk's depth under that top; failing
        /// that (an origin hanging from a vault), the rock point nearest to it at about the trunk's depth.</summary>
        static bool Anchor(Func<int, int, bool> solid, int w, int h, Vector2 origin, CorruptVeinConfig cfg, out Vector2 anchor, out bool onGround)
        {
            anchor = origin; float best = float.MaxValue; onGround = true;
            for (float dx = 0f; dx <= cfg.anchorSearch; dx += 0.5f)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (dx == 0f && side > 0) continue;
                    float x = origin.x + dx * side;
                    float y = origin.y + 0.5f;
                    if (solid(Mathf.FloorToInt(x), Mathf.FloorToInt(y))) continue; // standing in rock: not this column
                    while (y > origin.y - cfg.anchorSearch && !solid(Mathf.FloorToInt(x), Mathf.FloorToInt(y))) y -= 0.25f;
                    if (!solid(Mathf.FloorToInt(x), Mathf.FloorToInt(y))) continue;
                    float top = Mathf.Floor(y) + 1f;
                    // the trunk's depth under that top, or as near it as a thin slab allows (M3's floor over the water)
                    var p = Vector2.zero; float miss = float.MaxValue;
                    for (float k = cfg.minDepth; k <= cfg.trunkDepth * 1.5f; k += 0.1f)
                    {
                        var q = new Vector2(x, top - k);
                        if (!Inside(q, w, h)) continue;
                        float dq = Depth(solid, q);
                        if (dq < cfg.minDepth) continue;
                        float m = Mathf.Abs(dq - cfg.trunkDepth) + Mathf.Abs(k - cfg.trunkDepth) * 0.1f;
                        if (m < miss) { miss = m; p = q; }
                    }
                    if (miss == float.MaxValue) continue;
                    float cost = dx + 2f * Mathf.Max(0f, origin.y - top);
                    if (cost < best) { best = cost; anchor = p; }
                }
            if (best < float.MaxValue) return true;
            onGround = false;
            int r = Mathf.CeilToInt(cfg.anchorSearch);
            for (int dy = -r * 2; dy <= r * 2; dy++)
                for (int dx = -r * 2; dx <= r * 2; dx++)
                {
                    var p = new Vector2(Mathf.Floor(origin.x * 2f) * 0.5f + dx * 0.5f + 0.25f, Mathf.Floor(origin.y * 2f) * 0.5f + dy * 0.5f + 0.25f);
                    if (!Inside(p, w, h)) continue;
                    float d = Vector2.Distance(p, origin);
                    if (d > cfg.anchorSearch) continue;
                    float depth = Depth(solid, p);
                    if (depth < cfg.minDepth) continue;
                    float score = d + Mathf.Abs(depth - cfg.trunkDepth) * 2f;
                    if (score < best) { best = score; anchor = p; }
                }
            return best < float.MaxValue;
        }

        /// <summary>The way into the rock at a point (toward more depth), from the depth's gradient; down if flat.</summary>
        static Vector2 Inward(Func<int, int, bool> solid, Vector2 p)
        {
            const float e = 0.5f;
            var g = new Vector2(Depth(solid, p + new Vector2(e, 0f)) - Depth(solid, p - new Vector2(e, 0f)),
                Depth(solid, p + new Vector2(0f, e)) - Depth(solid, p - new Vector2(0f, e)));
            return g.sqrMagnitude < 1e-4f ? Vector2.down : g.normalized;
        }

        static bool Inside(Vector2 p, int w, int h) => p.x >= 0.2f && p.y >= 0.2f && p.x <= w - 0.2f && p.y <= h - 0.2f;

        /// <summary>A branch or a twig off vein <paramref name="parent"/>, at share <paramref name="at"/> of its length,
        /// turned toward the deeper rock; its index, or -1 when it found no room to grow.</summary>
        static int Sprout(Func<int, int, bool> solid, int w, int h, List<VeinBranch> veins, int parent, float at, float turn, float len,
            float depth, float widthK, int level, Vector2 origin, int seed, CorruptVeinConfig cfg)
        {
            var pv = veins[parent];
            if (pv.points.Count < 3) return -1; // a spur has no room for a twig
            int i = Mathf.Clamp(Mathf.RoundToInt((pv.points.Count - 1) * at), 1, pv.points.Count - 2);
            var p = pv.points[i];
            var heading = (pv.points[i + 1] - pv.points[i - 1]).normalized;
            // the side that goes deeper into the rock
            Vector2 Rot(float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(heading.x * Mathf.Cos(a) - heading.y * Mathf.Sin(a), heading.x * Mathf.Sin(a) + heading.y * Mathf.Cos(a)); }
            Vector2 l = Rot(turn), r = Rot(-turn);
            var dir = Depth(solid, p + l * 1.2f) >= Depth(solid, p + r * 1.2f) ? l : r;
            var v = new VeinBranch { level = level, origin = pv.origin, parent = parent };
            // never shorter than a few steps: a twig off a branch cut short by its neighbours still shows
            Walk(solid, w, h, veins, v, p, dir, pv.dist[i], Mathf.Max(len, cfg.step * 2.5f), depth, pv.widths[i] * widthK, origin, seed, cfg);
            // in thin rock (a slab over water) a single step is enough: a short spur off the crack
            float roomHere = 0f;
            for (int ri = 0; ri < 8; ri++) { float ra = ri * Mathf.PI / 4f; roomHere = Mathf.Max(roomHere, Depth(solid, p + new Vector2(Mathf.Cos(ra), Mathf.Sin(ra)))); }
            bool thin = roomHere < depth * cfg.shallowK;
            if (v.points.Count < (thin ? 2 : 3)) return -1;
            // squeezed in thin rock all along (a slab over water): only a short fork, never a second line along the trunk
            float deepest = 0f; foreach (var q in v.points) deepest = Mathf.Max(deepest, Depth(solid, q));
            if (deepest < depth * cfg.shallowK)
            {
                int keep = Mathf.Max(3, Mathf.RoundToInt(cfg.forkLength / cfg.step) + 1);
                if (v.points.Count > keep)
                {
                    v.points.RemoveRange(keep, v.points.Count - keep); v.dist.RemoveRange(keep, v.dist.Count - keep);
                    v.widths.Clear();
                    for (int k = 0; k < keep; k++) v.widths.Add(pv.widths[i] * widthK * Mathf.Lerp(1f, cfg.taper, k / (keep - 1f)));
                }
            }
            veins.Add(v);
            return veins.Count - 1;
        }

        /// <summary>
        /// Walks a vein from <paramref name="from"/> along <paramref name="dir"/> for up to <paramref name="len"/> m:
        /// each step picks, among headings within <see cref="CorruptVeinConfig.maxTurn"/>, the one that best keeps
        /// <paramref name="depth"/> under the surface, goes on straight and away from where it leaves, with an irregular jog.
        /// </summary>
        static void Walk(Func<int, int, bool> solid, int w, int h, List<VeinBranch> others, VeinBranch v, Vector2 from, Vector2 dir, float dist0, float len,
            float depth, float width0, Vector2 origin, int seed, CorruptVeinConfig cfg)
        {
            // the crack's character: runs of a few steps, each with its own lean to one side and its own depth, picked
            // at random (seeded) so the jogs are irregular, never a wave
            int runLeft = 0; float jog = 0f, wantK = 1f;
            float shallow = 0f;
            var p = from; var heading = dir.normalized; float run = 0f;
            v.points.Add(p); v.dist.Add(dist0);
            const int Choices = 3;
            int steps = Mathf.Max(1, Mathf.RoundToInt(len / cfg.step));
            for (int s = 0; s < steps; s++)
            {
                if (--runLeft <= 0)
                {
                    runLeft = cfg.jogRunMin + Mathf.FloorToInt(Hash01(seed, 100 + s) * (cfg.jogRunMax - cfg.jogRunMin + 1));
                    jog = Hash01(seed, 200 + s) * 2f - 1f;
                    wantK = 1f + cfg.wobble * (Hash01(seed, 300 + s) * 2f - 1f);
                }
                float bestScore = float.MinValue; Vector2 best = default, bestDir = default;
                // the first step may turn up to three times as far, only when it must: a trunk leaving the edge of a pit
                for (int pass = 0; pass < (s == 0 ? 2 : 1) && bestScore == float.MinValue; pass++)
                {
                    float turnMax = pass == 0 ? cfg.maxTurn : cfg.maxTurn * 3f;
                    for (int k = -Choices; k <= Choices; k++)
                    {
                        float a = k * turnMax / Choices * Mathf.Deg2Rad;
                        var d = new Vector2(heading.x * Mathf.Cos(a) - heading.y * Mathf.Sin(a), heading.x * Mathf.Sin(a) + heading.y * Mathf.Cos(a));
                        var q = p + d * cfg.step;
                        if (!Inside(q, w, h)) continue;
                        float dq = Depth(solid, q);
                        if (dq < cfg.minDepth) continue;
                        if (s >= 4 && Crowded(others, q, cfg.clearance)) continue; // the first steps leave the parent
                        if (Crosses(others, p, q, from)) continue; // and never across another vein, even there
                        float want = depth * wantK;
                        float score = -Mathf.Abs(Mathf.Min(dq, DepthWindow) - Mathf.Max(want, cfg.minDepth)) * cfg.depthWeight
                                      - Mathf.Abs(k) / (float)Choices * cfg.turnWeight
                                      + (Vector2.Distance(q, from) - Vector2.Distance(p, from)) / cfg.step * cfg.awayWeight // away from where it leaves
                                      + (s < 2 ? 0f : k / (float)Choices * jog * cfg.jogWeight); // it leaves straight, then jogs
                        if (score > bestScore) { bestScore = score; best = q; bestDir = d; }
                    }
                }
                if (bestScore == float.MinValue) break;
                // squeezed: the rock round here (a metre any way) is thin, a slab over water
                float room = 0f;
                for (int r = 0; r < 8; r++) { float ra = r * Mathf.PI / 4f; room = Mathf.Max(room, Depth(solid, p + new Vector2(Mathf.Cos(ra), Mathf.Sin(ra)))); }
                if (room < depth * cfg.shallowK && (shallow += cfg.step) > cfg.shallowRun) break;
                run += cfg.step;
                p = best; heading = bestDir;
                v.points.Add(p); v.dist.Add(dist0 + run);
            }
            for (int i = 0; i < v.points.Count; i++)
                v.widths.Add(width0 * Mathf.Lerp(1f, cfg.taper, v.points.Count > 1 ? i / (float)(v.points.Count - 1) : 0f));
        }

        /// <summary>True if <paramref name="q"/> is nearer than <paramref name="r"/> to a point of a vein already grown.</summary>
        static bool Crowded(List<VeinBranch> veins, Vector2 q, float r)
        {
            float r2 = r * r;
            foreach (var v in veins)
                foreach (var p in v.points)
                    if ((p - q).sqrMagnitude < r2) return true;
            return false;
        }

        /// <summary>True if the step <paramref name="a"/>-<paramref name="b"/> crosses a segment of a vein already grown
        /// (segments meeting at <paramref name="root"/>, where this vein leaves its parent, do not count).</summary>
        static bool Crosses(List<VeinBranch> veins, Vector2 a, Vector2 b, Vector2 root)
        {
            static float D(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            foreach (var v in veins)
                for (int i = 0; i + 1 < v.points.Count; i++)
                {
                    Vector2 c = v.points[i], d = v.points[i + 1];
                    if (c == root || d == root) continue;
                    if (D(a, b, c) * D(a, b, d) < 0f && D(c, d, a) * D(c, d, b) < 0f) return true;
                }
            return false;
        }

        static float Hash01(int seed, int k)
        {
            unchecked
            {
                uint x = (uint)(seed * 374761393 + k * 668265263);
                x = (x ^ (x >> 13)) * 1274126177u;
                return ((x ^ (x >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>The pulse's phase (s) and period (s) for an origin: each its own, so the room's veins never beat together.</summary>
        public static Vector2 Pulse(int seed, int origin, CorruptVeinConfig cfg)
        {
            float every = Mathf.Lerp(cfg.pulseEveryMin, cfg.pulseEveryMax, Hash01(seed + origin * 13, 5));
            return new Vector2(Hash01(seed + origin * 13, 6) * every, every);
        }
    }
}
