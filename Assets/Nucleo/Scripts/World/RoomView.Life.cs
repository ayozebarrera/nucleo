using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Hands the room's surfaces to its <see cref="RoomLife"/> (design/arte/capas-de-vida.md, "El mundo reacciona al
    /// gólem"): the walkable floor runs where small creatures scuttle, the ceiling undersides where bats hang and debris
    /// falls from, and open air for the moths and the circling birds.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>The room's reacting life (null in rooms without it: the prologue's lab, or no vida.json).</summary>
        public RoomLife Life { get; private set; }

        void BuildLife()
        {
            var game = ZoneGame.Current;
            var cfg = game != null ? game.LifeCfg : null;
            var biome = cfg != null && kit.biome != null ? cfg.Biome(kit.biome.id) : null;
            if (cfg == null) return;
            if (kit.look != null) biome = kit.look.LifeOf(biome); // mundo-vivo.md A.3: an alive room adds its zone's fauna
            // floor runs: contiguous walkable tops at the same height, dry (no water over them) with head room
            var runs = new List<RoomLife.Floor>();
            var tops = new HashSet<Vector2Int>(floors);
            foreach (var f in floors)
            {
                if (tops.Contains(new Vector2Int(f.x - 1, f.y))) continue; // not the left end of a run
                int x = f.x;
                while (tops.Contains(new Vector2Int(x + 1, f.y)) && Dry(x + 1, f.y)) x++;
                if (!Dry(f.x, f.y)) continue;
                var a = transform.TransformPoint(new Vector3(f.x + 0.15f, f.y + 1f, 0f));
                var b = transform.TransformPoint(new Vector3(x + 0.85f, f.y + 1f, 0f));
                if (b.x - a.x >= 2.5f) runs.Add(new RoomLife.Floor { y = a.y, minX = a.x, maxX = b.x });
            }
            // ceiling spots with at least 2.5 m of air under them (a bat hangs there; debris falls from there)
            var spots = new List<Vector2>();
            foreach (var c in ceilings)
            {
                if (Lid(c.x, c.y)) continue;
                bool open = true;
                for (int d = 1; d <= 3 && open; d++) open = !IsSolidish(Grid.At(c.x, c.y - d));
                if (open) spots.Add(transform.TransformPoint(new Vector3(c.x + 0.5f, c.y, 0f)));
            }
            // pools: connected water cells, as world rects (fish and jellyfish swim inside them)
            var pools = new List<Rect>();
            var shores = new List<Vector2>();
            var seen = new HashSet<Vector2Int>();
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                {
                    if (Grid.At(x, y) != '~' || !seen.Add(new Vector2Int(x, y))) continue;
                    var cells = new List<Vector2Int>();
                    var open = new Stack<Vector2Int>(); open.Push(new Vector2Int(x, y));
                    while (open.Count > 0)
                    {
                        var c = open.Pop();
                        cells.Add(c);
                        // the surface: water with air over it; a shore if rock or a dry floor is right beside it
                        char above = Grid.At(c.x, c.y + 1);
                        if (above != '~' && !IsSolidish(above) && (IsSolidish(Grid.At(c.x - 1, c.y + 1)) || IsSolidish(Grid.At(c.x + 1, c.y + 1))
                                                                   || IsSolidish(Grid.At(c.x - 1, c.y)) || IsSolidish(Grid.At(c.x + 1, c.y))))
                            shores.Add(transform.TransformPoint(new Vector3(c.x + 0.5f, c.y + 1f, 0f)));
                        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        {
                            var n = c + d;
                            if (n.x < 0 || n.y < 0 || n.x >= Grid.W || n.y >= Grid.H || Grid.At(n.x, n.y) != '~' || !seen.Add(n)) continue;
                            open.Push(n);
                        }
                    }
                    // the body of the pool: the rows at least 60 % as wide as its widest (not the shafts and inlets
                    // that feed it, where a fish would swim through rock)
                    var rows = new Dictionary<int, int>();
                    foreach (var c in cells) rows[c.y] = rows.TryGetValue(c.y, out int n) ? n + 1 : 1;
                    int widest = 0; foreach (var n in rows.Values) widest = Mathf.Max(widest, n);
                    int x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;
                    foreach (var c in cells)
                    {
                        if (rows[c.y] < widest * 0.6f) continue;
                        x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
                    }
                    var lo = transform.TransformPoint(new Vector3(x0, y0, 0f));
                    var hi = transform.TransformPoint(new Vector3(x1 + 1, y1 + 1, 0f));
                    if (hi.x - lo.x >= 2f && hi.y - lo.y >= 1f) pools.Add(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y));
                }
            // wall faces: vertical runs of solid cells with dry air beside them (lizards and salamanders cling there)
            var walls = new List<RoomLife.Wall>();
            for (int side = -1; side <= 1; side += 2)
                for (int x = 0; x < Grid.W; x++)
                {
                    int run = 0;
                    for (int y = 0; y <= Grid.H; y++)
                    {
                        bool face = y < Grid.H && Grid.At(x, y) == '#' && x + side >= 0 && x + side < Grid.W
                                    && !IsSolidish(Grid.At(x + side, y)) && Grid.At(x + side, y) != '~' && !IsSolidish(Grid.At(x + 2 * side, y));
                        if (face) { run++; continue; }
                        if (run >= 3)
                        {
                            float wx = side > 0 ? x + 1 : x;
                            var lo = transform.TransformPoint(new Vector3(wx, y - run + 0.6f, 0f));
                            var hi = transform.TransformPoint(new Vector3(wx, y - 0.6f, 0f));
                            walls.Add(new RoomLife.Wall { x = lo.x, minY = lo.y, maxY = hi.y, side = side });
                        }
                        run = 0;
                    }
                }
            var go = new GameObject("Life");
            go.transform.SetParent(transform, false);
            Life = go.AddComponent<RoomLife>();
            var min = transform.TransformPoint(Vector3.zero);
            Life.Init(game, cfg, biome, runs, spots, pools, shores, walls, new Rect(min.x, min.y, Grid.W, Grid.H), Def.sky, seed,
                p => { var l = transform.InverseTransformPoint(p); return !IsSolidish(Grid.At(Mathf.FloorToInt(l.x), Mathf.FloorToInt(l.y))); });
        }

        bool Dry(int x, int y) { char up = Grid.At(x, y + 1); return up != '~' && !IsSolidish(Grid.At(x, y + 2)); }
    }
}
