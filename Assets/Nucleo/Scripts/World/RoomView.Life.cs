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
            var go = new GameObject("Life");
            go.transform.SetParent(transform, false);
            Life = go.AddComponent<RoomLife>();
            var min = transform.TransformPoint(Vector3.zero);
            Life.Init(game, cfg, biome, runs, spots, new Rect(min.x, min.y, Grid.W, Grid.H), Def.sky, seed,
                p => { var l = transform.InverseTransformPoint(p); return !IsSolidish(Grid.At(Mathf.FloorToInt(l.x), Mathf.FloorToInt(l.y))); });
        }

        bool Dry(int x, int y) { char up = Grid.At(x, y + 1); return up != '~' && !IsSolidish(Grid.At(x, y + 2)); }
    }
}
