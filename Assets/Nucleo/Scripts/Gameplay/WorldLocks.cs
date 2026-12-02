using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>What one altar 'K' gives when a room has more than one (or an altar besides its node): the cell (column,
    /// row from the top, as in tools/design/salas_*.py) and its keys. Altars without an entry give the room's gives.</summary>
    [Serializable]
    public sealed class GiftDef
    {
        /// <summary>Column of the altar cell.</summary>
        public int x;
        /// <summary>Row of the altar cell, from the top.</summary>
        public int row;
        /// <summary>Keys this altar gives.</summary>
        public string[] gives;
    }

    /// <summary>
    /// The world locks of the Bosque Hundido M3 (design/zonas/bosque-hundido-m3.md, design/mapa/puzzle-del-mundo.md § 3),
    /// as pure rules the room entities and the tests share, mirroring tools/design/salas_lib.py:
    /// the CORAZON world state (dormant roots 'r' are solid without it), the root plug 't' and its source 'f' (one shared
    /// flag, possibly across two rooms), and the heart's feeders 'a'.
    /// </summary>
    public static class WorldLocks
    {
        /// <summary>The world state set by healing the forest heart (B6). Held as a key, but not a power (no relic).</summary>
        public const string Heart = "CORAZON";
        /// <summary>Prefix of a plug's shared flag; the rest is the id of the room holding its source.</summary>
        public const string PlugPrefix = "TAPON:";

        /// <summary>
        /// The flag that opens the plugs of <paramref name="def"/>: "TAPON:&lt;room&gt;" where the room holds the source 'f'
        /// (this room if it has one, else the room behind the door nearest to the plug). Null if the room has no plug
        /// and no source.
        /// </summary>
        public static string PlugFlag(RoomDef def)
        {
            if (def?.grid == null) return null;
            var g = new RoomGrid(def.grid);
            if (g.Cells(c => c == 'f').Count > 0) return PlugPrefix + def.id;
            var plugs = g.Cells(c => c == 't');
            if (plugs.Count == 0 || def.exits == null) return null;
            string best = null; int bestD = int.MaxValue;
            foreach (var e in def.exits)
            {
                if (string.IsNullOrEmpty(e.door)) continue;
                foreach (var d in g.Cells(c => c == e.door[0]))
                    foreach (var p in plugs)
                    {
                        int dist = Math.Abs(d.x - p.x) + Math.Abs(d.y - p.y);
                        if (dist < bestD) { bestD = dist; best = e.to; }
                    }
            }
            return best == null ? null : PlugPrefix + best;
        }

        /// <summary>True when a dormant root no longer blocks: the heart is healed.</summary>
        public static bool RootAwake(GameState state) => state != null && state.Has(Heart);

        /// <summary>True when the heart can be purified: every feeder of its room is cleaned (by its flag id).</summary>
        public static bool HeartExposed(IEnumerable<string> feederIds, GameState state)
        {
            foreach (var id in feederIds) if (!state.Flag(id)) return false;
            return true;
        }

        /// <summary>The keys the altar covering <paramref name="cells"/> (room space, y up) gives: its gift if one is
        /// listed for a cell inside, else the room's gives.</summary>
        public static string[] GivesAt(RoomDef def, Rect cells)
        {
            if (def?.gifts != null && def.grid != null)
            {
                int h = def.grid.Length;
                foreach (var gift in def.gifts)
                {
                    var c = new Vector2(gift.x + 0.5f, h - 1 - gift.row + 0.5f);
                    if (cells.Contains(c)) return gift.gives ?? Array.Empty<string>();
                }
            }
            return def?.gives ?? Array.Empty<string>();
        }
    }
}
