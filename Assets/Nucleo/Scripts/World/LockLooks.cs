using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Looks of the breakable walls ('k' cracked, 'F' reinforced) and the murky pool ('w'), see
    /// design/arte/corrupcion.md ("Bloqueos de más adelante") and design/arte/nivel-de-estilo.md. Visual only: the
    /// entities keep their cell box collider. Everything is built in local space centred on the cells (1 unit = 1 cell).</summary>
    public static class LockLooks
    {
        static float H(int a, int b, int c, int s) => ProcMesh.Hash(a, b, c, s);
        static float U(int a, int b, int c, int s) => Mathf.Abs(ProcMesh.Hash(a, b, c, s));

        /// <summary>Front of the cave rock face (local z).</summary>
        public const float RockFace = -1.6f;

        /// <summary>A breakable wall built as a section of the cave rock.</summary>
        public sealed class Wall
        {
            /// <summary>Slab meshes, one per tint group (base, darker, lighter): 3 draw calls, never a stack of clones.</summary>
            public readonly Mesh[] groups = new Mesh[3];
            /// <summary>Glowing seams (cracked) or ancient bands with rivets (reinforced).</summary>
            public Mesh detail;
        }

        static readonly Dictionary<Material, Material[]> tints = new();

        /// <summary>Three tints of a wall material (base, a little darker, a little lighter), cached per material.</summary>
        public static Material[] Tints(Material m)
        {
            if (tints.TryGetValue(m, out var t) && t[0] != null) return t;
            string[] bands = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
            Material Shift(float k)
            {
                var c = new Material(m);
                foreach (var b in bands) { var col = m.GetColor(b); c.SetColor(b, k < 0f ? Color.Lerp(col, Color.black, -k) : Color.Lerp(col, Color.white, k)); }
                return c;
            }
            t = new[] { m, Shift(-0.18f), Shift(0.1f) };
            tints[m] = t;
            return t;
        }

        struct Piece { public Rect r; public int depth; }

        /// <summary>The wall: a few large irregular slabs of different shapes and sizes (a random split of the cells,
        /// never rows of equal blocks), each turned and pushed in or out a little, flaring where it meets an anchored
        /// floor or ceiling so it is continuous with the cave rock, rubble at its foot; and the seams between slabs
        /// glowing amber (cracked) or crossed by dark ancient bands (reinforced).</summary>
        public static Wall BuildWall(float width, float height, int seed, bool reinforced, bool floor, bool ceiling)
        {
            float hw = width * 0.5f, hh = height * 0.5f;
            var w = new Wall();
            var pieces = new List<Piece>();
            var splits = new List<(Vector3 a, Vector3 b)>();
            // Random split: always across the longer side, at an uneven ratio, until pieces are slab-sized (sizes vary).
            var stack = new Stack<Piece>();
            const float Wide = 0.3f; // the plates cover the pillar body, which reaches past the cell box
            stack.Push(new Piece { r = new Rect(-hw - Wide, -hh - (floor ? 0.25f : 0f), width + Wide * 2f, height + (floor ? 0.25f : 0f) + (ceiling ? 0.25f : 0f)) });
            int k = 0;
            while (stack.Count > 0)
            {
                var p = stack.Pop(); k++;
                float area = p.r.width * p.r.height, target = 0.9f + 2.0f * U(k, 1, 0, seed);
                bool tall = p.r.height > p.r.width;
                if ((area <= target && Mathf.Max(p.r.width, p.r.height) < 3.2f) || p.depth > 8) { pieces.Add(p); continue; }
                // a narrow tall piece is sometimes split lengthwise, so the wall is not one column of courses
                bool vertical = p.r.width > 0.9f && (!tall || (p.r.height < 2.8f && U(k, 2, 0, seed) < 0.7f)); // some sections two slabs wide
                float f = 0.32f + 0.36f * U(k, 3, 0, seed);
                Piece a = p, b = p; a.depth = b.depth = p.depth + 1;
                if (vertical)
                {
                    float x = p.r.xMin + p.r.width * f;
                    a.r = Rect.MinMaxRect(p.r.xMin, p.r.yMin, x, p.r.yMax); b.r = Rect.MinMaxRect(x, p.r.yMin, p.r.xMax, p.r.yMax);
                    splits.Add((new Vector3(x, p.r.yMin), new Vector3(x, p.r.yMax)));
                }
                else
                {
                    float y = p.r.yMin + p.r.height * f;
                    a.r = Rect.MinMaxRect(p.r.xMin, p.r.yMin, p.r.xMax, y); b.r = Rect.MinMaxRect(p.r.xMin, y, p.r.xMax, p.r.yMax);
                    // a horizontal split is a tilted seam: the slabs on either side are cut on the slant
                    float tilt = (H(k, 4, 0, seed) > 0f ? 1f : -1f) * (0.25f + 0.35f * U(k, 5, 0, seed)) * p.r.width;
                    splits.Add((new Vector3(p.r.xMin, y - tilt), new Vector3(p.r.xMax, y + tilt)));
                }
                stack.Push(a); stack.Push(b);
            }
            var combine = new List<CombineInstance>[3] { new(), new(), new() };
            void Add(Mesh m, Matrix4x4 xf, int g) => combine[g].Add(new CombineInstance { mesh = m, transform = xf });
            int i = 0;
            foreach (var p in pieces)
            {
                i++;
                var c = p.r.center;
                // flare: the slabs nearest an anchored floor/ceiling widen into it, so the wall grows out of the rock
                float endT = Mathf.Clamp01((Mathf.Abs(c.y) / Mathf.Max(0.5f, hh) - 0.5f) / 0.5f);
                bool atEnd = (c.y < 0f && floor) || (c.y > 0f && ceiling);
                float flare = atEnd ? 1f + 0.9f * endT * endT : 1f;
                // a faceted plate like the slabs of the cave rock face: polygonal outline, broad flat faces, each one
                // turned, sized and pushed out differently; neighbours overlap so the joints wander
                var size = new Vector3(p.r.width * (1.0f + 0.15f * U(i, 1, 1, seed)) * Mathf.Min(flare, 1.5f), p.r.height * (1.0f + 0.15f * U(i, 2, 1, seed)), 0.3f + 0.2f * U(i, 3, 1, seed));
                var pos = new Vector3(c.x + H(i, 4, 1, seed) * 0.06f, c.y + H(i, 11, 1, seed) * 0.06f, RockFace - 0.12f - 0.1f * U(i, 5, 1, seed)); // set in the face, a little proud
                var rot = Quaternion.Euler(H(i, 6, 1, seed) * 8f, H(i, 7, 1, seed) * 10f, H(i, 8, 1, seed) * 25f);
                var mesh = ProcMesh.Rock(seed + 97 * i, size, 0, 0.22f); // icosahedral: angular plates like the cave slabs, not pebbles
                Add(mesh, Matrix4x4.TRS(pos, rot, Vector3.one), Mathf.FloorToInt(U(i, 10, 1, seed) * 2.999f));
            }
            // The pillar body: one continuous piece of rock whose sides wander and flare into the anchored floor and
            // ceiling; its silhouette is the wall's, so the plates read as slabs set in one rock, not a stack of stones.
            Add(Pillar(hw, hh, seed, floor, ceiling), Matrix4x4.identity, 1);
            // Rubble at the foot: stones of very different sizes spilling onto the floor either side.
            if (floor)
            {
                int n = 5 + (int)(U(1, 1, 2, seed) * 4f);
                for (int r = 0; r < n; r++)
                {
                    float sz = 0.14f + 0.42f * U(r, 2, 2, seed) * U(r, 3, 2, seed) + 0.08f * U(r, 4, 2, seed);
                    float x = H(r, 5, 2, seed) * (hw + 1.1f);
                    var size = new Vector3(sz * (1f + 0.6f * U(r, 6, 2, seed)), sz * (0.6f + 0.4f * U(r, 7, 2, seed)), sz * (1f + 0.5f * U(r, 8, 2, seed)));
                    var pos = new Vector3(x, -hh + size.y * 0.3f, -1.75f + 1.3f * U(r, 9, 2, seed));
                    Add(ProcMesh.Rock(seed + 700 + r, size, 1, 0.3f, 0.4f), Matrix4x4.TRS(pos, Quaternion.Euler(0f, H(r, 10, 2, seed) * 180f, H(r, 11, 2, seed) * 25f), Vector3.one), r % 3);
                }
            }
            for (int g = 0; g < 3; g++)
            {
                var m = new Mesh { name = "WallSlabs" + g, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                if (combine[g].Count > 0) m.CombineMeshes(combine[g].ToArray(), true, true);
                w.groups[g] = m;
            }
            w.detail = reinforced ? Bands(hw, hh, seed) : Seams(splits, hw, hh, seed, floor, ceiling);
            return w;
        }

        // A faceted pillar: a strip from bottom to top with wandering, flaring sides and a ridge down its front.
        static Mesh Pillar(float hw, float hh, int seed, bool floor, bool ceiling)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int n = Mathf.Max(4, Mathf.CeilToInt(hh * 2f / 0.4f));
            float y0 = -hh - (floor ? 0.3f : 0f), y1 = hh + (ceiling ? 0.3f : 0f);
            Vector3 L(int i, out Vector3 m, out Vector3 r)
            {
                float y = Mathf.Lerp(y0, y1, i / (float)n), e0 = Mathf.Clamp01(1f - (y - y0) / 1.6f), e1 = Mathf.Clamp01(1f - (y1 - y) / 1.6f);
                float flare = (floor ? 1.1f * e0 * e0 : 0f) + (ceiling ? 0.9f * e1 * e1 : 0f);
                float wl = hw + 0.22f + 0.12f * H(i, 1, 30, seed) + 0.08f * Mathf.Sin(y * 1.3f + seed % 7) + flare * (0.7f + 0.6f * U(1, 2, 30, seed));
                float wr = hw + 0.22f + 0.12f * H(i, 2, 30, seed) + 0.08f * Mathf.Sin(y * 1.1f + seed % 5) + flare * (0.7f + 0.6f * U(2, 2, 30, seed));
                m = new Vector3(0.15f * H(i, 3, 30, seed), y + 0.08f * H(i, 4, 30, seed), RockFace - 0.05f - 0.04f * U(i, 5, 30, seed));
                r = new Vector3(wr, y, RockFace + 0.05f);
                return new Vector3(-wl, y, RockFace + 0.05f);
            }
            for (int i = 0; i <= n; i++)
            {
                var l = L(i, out var m, out var r);
                v.Add(l); v.Add(m); v.Add(r); // front strip
                v.Add(new Vector3(l.x, l.y, 1.6f)); v.Add(new Vector3(r.x, r.y, 1.6f)); // back edge of the sides
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 5, b = a + 5;
                // front: left half and right half (clockwise seen from the camera)
                t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a + 1, b + 1, a + 2, a + 2, b + 1, b + 2 });
                // sides
                t.AddRange(new[] { a + 3, b + 3, a, a, b + 3, b });
                t.AddRange(new[] { a + 2, b + 2, a + 4, a + 4, b + 2, b + 4 });
            }
            return ProcMesh.Flat(v, t, "Pillar");
        }

        // Amber seams along most of the splits (not all, never the full length: cracks), jagged, thin hairline forks,
        // and a crack or two running on into the floor/ceiling rock.
        static Mesh Seams(List<(Vector3 a, Vector3 b)> splits, float hw, float hh, int seed, bool floor, bool ceiling)
        {
            var tg = new RootTangle(1);
            const float Z = -1.92f;
            int k = 0;
            void Crack(Vector3 a, Vector3 b, float r, int s)
            {
                var pts = new List<Vector3>();
                float len = Vector3.Distance(a, b);
                int n = Mathf.Max(2, Mathf.CeilToInt(len / 0.14f));
                var nrm = Vector3.Cross(b - a, Vector3.forward).normalized;
                for (int q = 0; q <= n; q++)
                {
                    float t = q / (float)n;
                    var p = Vector3.Lerp(a, b, t) + nrm * (q == 0 || q == n ? 0f : H(q, s, 1, seed) * 0.035f);
                    p.z = Z + H(q, s, 2, seed) * 0.03f; pts.Add(p);
                }
                int id = tg.AddTube(pts, r, r * 0.35f, 0, seed + s);
                if (len > 0.7f && U(s, 3, 3, seed) < 0.35f) // now and then a hairline fork
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt(n * (0.3f + 0.4f * U(s, 4, 3, seed))), 1, n - 1);
                    var p0 = tg.Point(id, at);
                    var dir = Quaternion.Euler(0f, 0f, (H(s, 5, 3, seed) > 0f ? 1f : -1f) * (35f + 25f * U(s, 6, 3, seed))) * (b - a).normalized;
                    var fp = new List<Vector3>();
                    for (int q = 0; q <= 3; q++) { var p = p0 + dir * (0.12f * q * (1f + U(q, s, 7, seed))) + nrm * H(q, s, 8, seed) * 0.03f; p.z = Z; fp.Add(p); }
                    tg.AddTube(fp, r * 0.6f, r * 0.2f, 0, seed + s + 50, id, at);
                }
            }
            foreach (var (a, b) in splits)
            {
                k++;
                if (U(k, 1, 4, seed) < 0.35f) continue; // some joints are closed
                float t0 = 0.1f * U(k, 2, 4, seed), t1 = 1f - 0.25f * U(k, 3, 4, seed);
                Crack(Vector3.Lerp(a, b, t0), Vector3.Lerp(a, b, t1), 0.022f + 0.015f * U(k, 4, 4, seed), k * 13);
            }
            // a crack or two that run on into the anchored rock, so the wall reads as part of it
            if (floor) Crack(new Vector3(H(1, 1, 5, seed) * hw * 0.5f, -hh + 0.4f, 0f), new Vector3(H(1, 2, 5, seed) * (hw + 0.6f), -hh - 0.7f, 0f), 0.035f, 901);
            if (ceiling) Crack(new Vector3(H(2, 1, 5, seed) * hw * 0.5f, hh - 0.4f, 0f), new Vector3(H(2, 2, 5, seed) * (hw + 0.6f), hh + 0.7f, 0f), 0.035f, 902);
            return tg.Finish("WallSeams");
        }

        // Two or three old dark bands across the slabs at uneven heights, slightly tilted, of different widths, with a
        // few rivets: binding that only a ram (FUERZA) can burst.
        static Mesh Bands(float hw, float hh, int seed)
        {
            var parts = new List<CombineInstance>();
            int n = 2 + (int)(U(1, 1, 6, seed) * 1.999f);
            for (int b = 0; b < n; b++)
            {
                float y = Mathf.Lerp(-hh + 0.8f, hh - 0.8f, (b + 0.3f + 0.4f * U(b, 2, 6, seed)) / n);
                float th = 0.16f + 0.1f * U(b, 3, 6, seed), len = hw * 2f + 0.45f + 0.2f * U(b, 4, 6, seed);
                var rot = Quaternion.Euler(0f, 0f, H(b, 5, 6, seed) * 7f);
                parts.Add(new CombineInstance { mesh = ProcMesh.Rock(seed + 40 + b, new Vector3(len, th, 0.2f), 1, 0.06f), transform = Matrix4x4.TRS(new Vector3(H(b, 6, 6, seed) * 0.1f, y, -1.82f), rot, Vector3.one) });
                int rv = 2 + (int)(U(b, 7, 6, seed) * 2.999f);
                for (int q = 0; q < rv; q++)
                {
                    float x = Mathf.Lerp(-len * 0.4f, len * 0.4f, (q + 0.5f) / rv) + H(q, b, 8, seed) * 0.08f;
                    var p = new Vector3(x, y, -1.9f); p = rot * (p - new Vector3(0f, y, 0f)) + new Vector3(0f, y, 0f); p.z = -1.92f;
                    float rs = 0.07f + 0.03f * U(q, b, 9, seed);
                    parts.Add(new CombineInstance { mesh = ProcMesh.Rock(seed + 80 + b * 7 + q, Vector3.one * rs, 0, 0.1f), transform = Matrix4x4.Translate(p) });
                }
            }
            var m = new Mesh { name = "WallBands" };
            m.CombineMeshes(parts.ToArray(), true, true);
            return m;
        }

        // The water seen from the front: a level top, and banks that bow in irregularly at the sides and bottom (a bowl
        // in the rock, not the cell rectangle); behind it the room's rock face (PoolBed); the surface runs back flat.
        /// <summary>How far the murky pool's bowl is squashed toward its cells' box (0 a half-ellipse, 1 the box).</summary>
        const float PoolBoxiness = 0.45f;

        static Mesh PoolBody(float hw, float hh, float top, int seed, bool[] anc)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const float Z = -1.58f;
            var rim = new List<Vector3>();
            int n = 28;
            for (int i = 0; i <= n; i++)
            {
                // walk the outline from the top-left corner down, along the bottom, and up to the top-right corner
                float u = i / (float)n, ang = Mathf.PI * u;
                float x = -Mathf.Cos(ang) * hw, y = top - Mathf.Sin(ang) * (top + hh);
                float bow = (anc[0] || anc[1] || anc[2] ? 1f : 0f) * (0.3f + 0.3f * (0.5f + 0.5f * ProcMesh.Noise3(new Vector3(u * 4f, 1f, 21f), seed)));
                var dir = new Vector3(-x, -(y - top) * 0.6f, 0f).normalized; // inward
                var p = new Vector3(x, y, Z) + (i == 0 || i == n ? Vector3.right * (i == 0 ? 0.08f : -0.08f) : dir * bow);
                // corners rounded: keep inside the box
                p.x = Mathf.Clamp(p.x, -hw + 0.06f, hw - 0.06f); p.y = Mathf.Clamp(p.y, -hh + 0.12f, top);
                rim.Add(p);
            }
            // squash the half-ellipse towards the box: flatter bottom, steep sides
            for (int i = 0; i < rim.Count; i++)
            {
                var p = rim[i];
                float sx = Mathf.Sign(p.x) * Mathf.Pow(Mathf.Abs(p.x) / hw, 0.55f) * (hw - 0.2f);
                float sy = top - Mathf.Pow(Mathf.Clamp01((top - p.y) / (top + hh)), 0.6f) * (top + hh - 0.25f);
                // only half way to the box (salas-flojas G2: at 0.8 the bowl read as the cell rectangle)
                rim[i] = new Vector3(Mathf.Lerp(p.x, sx, PoolBoxiness), Mathf.Lerp(p.y, sy, PoolBoxiness), Z);
            }
            var c = new Vector3(0f, top - (top + hh) * 0.4f, Z);
            v.Add(c);
            foreach (var p in rim) v.Add(p);
            for (int i = 1; i < rim.Count; i++) { t.Add(0); t.Add(i + 1); t.Add(i); }
            // close the top edge (straight water line)
            t.Add(0); t.Add(1); t.Add(rim.Count);
            // the surface running back
            int s0 = v.Count;
            v.Add(new Vector3(-hw, top, Z)); v.Add(new Vector3(hw, top, Z)); v.Add(new Vector3(hw, top, 1.6f)); v.Add(new Vector3(-hw, top, 1.6f));
            t.Add(s0); t.Add(s0 + 3); t.Add(s0 + 2); t.Add(s0); t.Add(s0 + 2); t.Add(s0 + 1);
            return ProcMesh.Flat(v, t, "PoolBody");
        }

        /// <summary>The murk floating on clean water: a straight water line on top, a soft rolling underside (a column
        /// every 0.125 m) with a few rounded tongues sinking 0.25 to 0.8 m into the water below, and the surface running back.</summary>
        static Mesh FilmBody(float hw, float hh, float top, int seed)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const float Z = -1.58f;
            int n = Mathf.Max(4, Mathf.RoundToInt(hw * 8f));
            // a soft, rolling underside (two slow waves) with a few rounded tongues of murk sinking into the water
            int nd = 1 + Mathf.RoundToInt(hw * 0.5f);
            float ph = U(0, 9, 31, seed) * 6.28f;
            float Bottom(int i)
            {
                float x = -hw + 2f * hw * i / n;
                float b = -hh + 0.22f + 0.12f * Mathf.Sin(x * 0.9f + ph) + 0.07f * Mathf.Sin(x * 2.3f + ph * 1.7f);
                for (int d = 0; d < nd; d++)
                {
                    float xc = Mathf.Lerp(-hw + 1f, hw - 1f, (d + 0.2f + 0.6f * U(d, 1, 32, seed)) / nd), w = 0.35f + 0.5f * U(d, 2, 32, seed);
                    b -= (0.25f + 0.55f * U(d, 3, 32, seed)) * Mathf.Exp(-((x - xc) / w) * ((x - xc) / w));
                }
                return Mathf.Min(b, top - 0.2f);
            }
            for (int i = 0; i <= n; i++)
            {
                float x = -hw + 2f * hw * i / n;
                v.Add(new Vector3(x, top, Z)); v.Add(new Vector3(x, Bottom(i), Z));
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = a + 2; // a: top i, a+1: bottom i
                t.Add(a); t.Add(b); t.Add(b + 1);
                t.Add(a); t.Add(b + 1); t.Add(a + 1);
            }
            int s0 = v.Count;
            v.Add(new Vector3(-hw, top, Z)); v.Add(new Vector3(hw, top, Z)); v.Add(new Vector3(hw, top, 1.6f)); v.Add(new Vector3(-hw, top, 1.6f));
            t.Add(s0); t.Add(s0 + 3); t.Add(s0 + 2); t.Add(s0); t.Add(s0 + 2); t.Add(s0 + 1);
            return ProcMesh.Flat(v, t, "PoolFilm");
        }

        /// <summary>The rock face behind a murky pool, in the room rock's own material: a grid of quads whose uv carries the
        /// depth below the floor's top (uv.x) and a large height over any underside (uv.y), so the toon shader paints the
        /// same soil band and boulders as the rock round it and no dark box shows the cells' outline (salas-flojas G2).
        /// Centred on the pool's cells, <paramref name="width"/> x <paramref name="height"/>, at depth <paramref name="z"/>.</summary>
        public static Mesh PoolBed(float width, float height, float z)
        {
            float hw = width * 0.5f, hh = height * 0.5f;
            int nx = Mathf.Max(1, Mathf.CeilToInt(width * 2f)), ny = Mathf.Max(1, Mathf.CeilToInt(height * 2f));
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = -hw + width * i / nx, y = -hh + height * j / ny;
                    v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(hh - y, 99f));
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    t.AddRange(new[] { a, c, d, a, d, b });
                }
            return ProcMesh.Flat(v, t, "PoolBed", uv);
        }

        /// <summary>The murky pool: a still, near-black teal body flush with the floor (the golem stands on its surface),
        /// a few pale streaks of sheen and two or three bubbles on the surface, dead roots and sludge at its banks reaching
        /// over the surface and down the rock face, and bank stones overlapping the edges so the pool has no clean
        /// rectangular border. Returns (body, sheen, dead roots + sludge, bank stones).
        /// <para>With <paramref name="overWater"/> (the mat lies on deeper clean water, L4's spring basin) the pool is a
        /// layer of murk floating on that water: no rock bank behind it, a ragged underside with drips of murk sinking into
        /// the clear water and dead roots trailing down from it, so it never reads as a black slab with a straight edge.</para></summary>
        public static (Mesh body, Mesh sheen, Mesh dead, Mesh banks) BuildPool(float width, float height, int seed, bool[] anc, bool overWater = false, bool backing = true)
        {
            float hw = width * 0.5f, hh = height * 0.5f, top = hh - 0.03f;
            var body = overWater ? FilmBody(hw, hh, top, seed) : PoolBody(hw, hh, top, seed, anc);
            // sheen: thin flat streaks lying on the surface, of different lengths, never evenly spaced
            var sheen = new List<CombineInstance>();
            int ns = 2 + Mathf.RoundToInt(width * 0.5f);
            for (int i = 0; i < ns; i++)
            {
                float len = 0.4f + 1.4f * U(i, 1, 1, seed), x = H(i, 2, 1, seed) * (hw - len * 0.5f - 0.2f);
                float z = -1.45f + 2.2f * U(i, 3, 1, seed);
                sheen.Add(new CombineInstance { mesh = ProcMesh.Rock(seed + 10 + i, new Vector3(len, 0.02f, 0.08f + 0.1f * U(i, 4, 1, seed)), 0, 0.05f), transform = Matrix4x4.TRS(new Vector3(x, top + 0.012f, z), Quaternion.Euler(0f, H(i, 5, 1, seed) * 8f, 0f), Vector3.one) });
            }
            // bubbles: a few low domes on the surface, different sizes
            int nb = 2 + (int)(U(2, 1, 2, seed) * 2.999f);
            for (int i = 0; i < nb; i++)
            {
                float r = 0.07f + 0.1f * U(i, 2, 2, seed);
                sheen.Add(new CombineInstance { mesh = ProcMesh.Rock(seed + 30 + i, new Vector3(r * 2f, r * 1.2f, r * 2f), 1, 0.05f, 0.5f), transform = Matrix4x4.Translate(new Vector3(H(i, 3, 2, seed) * (hw - 0.5f), top, -1.3f + 1.6f * U(i, 4, 2, seed))) });
            }
            var sheenMesh = new Mesh { name = "PoolSheen" }; sheenMesh.CombineMeshes(sheen.ToArray(), true, true);
            // dead roots: from each anchored bank, some reaching out over the surface (half sunk), some down the face
            var tg = new RootTangle(1);
            int k = 0;
            for (int side = 0; side < 2; side++)
            {
                if (!anc[side]) continue;
                float sx = side == 0 ? -1f : 1f, ex = sx * hw;
                for (int i = 0; i < 3; i++, k++)
                {
                    float len = 0.5f + 1.1f * U(k, 1, 3, seed), z = -1.5f + 2.3f * U(k, 2, 3, seed), r = 0.05f + 0.05f * U(k, 3, 3, seed);
                    var pts = new List<Vector3>();
                    for (int q = 0; q <= 5; q++) { float t = q / 5f; pts.Add(new Vector3(ex + sx * 0.6f - sx * (0.6f + len) * t, top + 0.03f + 0.06f * Mathf.Sin(t * 3f + k) - 0.08f * t, z + Mathf.Sin(t * 4f + k) * 0.15f)); }
                    tg.AddTube(pts, r, 0.012f, 0, seed + 200 + k);
                }
                for (int i = 0; i < 2 + Mathf.RoundToInt(height * 0.6f); i++, k++)
                {
                    float y = Mathf.Lerp(top - 0.1f, -hh + 0.3f, U(k, 4, 3, seed)), len = 0.4f + 0.9f * U(k, 5, 3, seed), r = 0.04f + 0.04f * U(k, 6, 3, seed);
                    var pts = new List<Vector3>();
                    for (int q = 0; q <= 5; q++) { float t = q / 5f; pts.Add(new Vector3(ex + sx * 0.5f - sx * (0.5f + len) * t * 0.6f, y - len * t * 0.7f + H(q, k, 7, seed) * 0.04f, -1.66f)); }
                    tg.AddTube(pts, r, 0.01f, 0, seed + 300 + k);
                }
            }
            for (int i = 0; i < 4; i++, k++) // sludge: dark flat lumps on the surface against the banks
            {
                float sz = 0.2f + 0.35f * U(k, 1, 8, seed);
                bool left = (i & 1) == 0;
                var p = new Vector3((left ? -hw : hw) + (left ? 1f : -1f) * sz * 0.4f, top, -1.5f + 2.4f * U(k, 2, 8, seed));
                tg.AddTube(new List<Vector3> { p - Vector3.right * sz * 0.5f, p, p + Vector3.right * sz * 0.5f }, sz * 0.22f, sz * 0.15f, 0, seed + 400 + k);
            }
            if (overWater)
            {
                // dead roots trailing down from the underside into the clear water, of different lengths, never a comb
                int nr = 2 + Mathf.RoundToInt(width * 0.45f);
                for (int i = 0; i < nr; i++, k++)
                {
                    float x = Mathf.Lerp(-hw + 0.6f, hw - 0.6f, (i + 0.2f + 0.6f * U(k, 1, 16, seed)) / nr);
                    float len = 0.6f + 1.8f * U(k, 2, 16, seed) * U(k, 3, 16, seed), r = 0.035f + 0.04f * U(k, 4, 16, seed);
                    var pts = new List<Vector3>();
                    for (int q = 0; q <= 5; q++) { float t = q / 5f; pts.Add(new Vector3(x + H(k, 5, 16, seed) * 0.5f * t + Mathf.Sin(t * 5f + k) * 0.08f, -hh + 0.25f - len * t, -1.62f)); }
                    tg.AddTube(pts, r, 0.01f, 0, seed + 500 + k);
                }
            }
            var dead = tg.Finish("PoolDeadRoots");
            // bank stones: overlap the sides and the bottom of the pool's face, of very different sizes
            var banks = new List<CombineInstance>();
            int nk = 0;
            void Stone(Vector3 at, float sz)
            {
                nk++;
                var size = new Vector3(sz * (0.8f + 0.6f * U(nk, 1, 9, seed)), sz * (0.7f + 0.5f * U(nk, 2, 9, seed)), 0.5f + 0.3f * sz);
                banks.Add(new CombineInstance { mesh = ProcMesh.Rock(seed + 600 + nk, size, 1, 0.28f), transform = Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, H(nk, 3, 9, seed) * 40f), Vector3.one) });
            }
            // a few stones of very different sizes, staggered in and out, never a row of beads
            for (int side = 0; side < 2; side++)
            {
                if (!anc[side]) continue;
                float ex = (side == 0 ? -1f : 1f) * hw;
                int n = 1 + Mathf.RoundToInt(height * 0.8f * (0.6f + 0.6f * U(side, 1, 10, seed)));
                for (int i = 0; i < n; i++)
                {
                    float sz = 0.25f + 0.65f * U(i, side, 12, seed) * U(i, side, 13, seed) + 0.15f * U(i, side, 14, seed);
                    float y = Mathf.Lerp(-hh + 0.2f, top - 0.45f, (i + 0.2f + 0.6f * U(i, side, 15, seed)) / n);
                    Stone(new Vector3(ex + (side == 0 ? 1f : -1f) * (0.05f + 0.2f * U(i, side, 11, seed)), y, -1.62f), sz);
                }
            }
            if (anc[2])
            {
                int n = 1 + Mathf.RoundToInt(width * 0.35f);
                for (int i = 0; i < n; i++)
                {
                    float sz = 0.3f + 0.7f * U(i, 4, 12, seed) * U(i, 4, 13, seed);
                    Stone(new Vector3(Mathf.Lerp(-hw + 0.5f, hw - 0.5f, (i + 0.15f + 0.7f * U(i, 4, 15, seed)) / n), -hh + 0.1f * U(i, 4, 11, seed), -1.62f), sz);
                }
            }
            // the dark rock bank behind the water face, filling the cells (just under the surface); none over water
            if (!overWater && backing) banks.Add(new CombineInstance { mesh = CorruptRoots.Box(hw, hh, -1.5f, 1.6f, 0.1f), transform = Matrix4x4.identity });
            var bankAll = new Mesh { name = "PoolBanks" }; bankAll.CombineMeshes(banks.ToArray(), true, true);
            return (body, sheenMesh, dead, bankAll);
        }
    }
}
