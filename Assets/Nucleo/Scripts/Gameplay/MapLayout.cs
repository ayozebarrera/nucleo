using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Where each room sits on the map, from the real room geometry (as Hollow Knight draws it): a greedy walk from the zone's
    /// first room (doors in breadth-first order, the first landing on free space wins) places each neighbour right past the edge of the door that leads to it (<see cref="Gap"/>
    /// tiles away), its own door at the same height (or column). Exits to another zone are skipped; rooms the walk never
    /// reaches keep their authored mapX/mapY. Positions are in tiles, top-left of the room, y down. Mirrored by
    /// tools/design/mapa_layout.py, which the room lint (tools/design/check_rooms.sh) runs to show overlaps.
    /// </summary>
    public static class MapLayout
    {
        /// <summary>Tiles between two joined rooms.</summary>
        public const int Gap = 1;
        /// <summary>Map units of mapX / mapY in tiles (fallback for rooms no door reaches).</summary>
        public const float UnitX = 190f / 2.6f, UnitY = 120f / 2.6f;

        /// <summary>Edge of a door: left, right, top, bottom, or none (not on an edge / not found).</summary>
        public enum Edge { None, Left, Right, Top, Bottom }

        /// <summary>The edge a door digit is on and its first and last row (left/right) or column (top/bottom), rows
        /// counted from the top of the grid.</summary>
        public static (Edge edge, int from, int to) DoorSpan(RoomDef room, string door)
        {
            if (room?.grid == null || string.IsNullOrEmpty(door)) return (Edge.None, 0, 0);
            int h = room.grid.Length, w = room.grid[0].Length;
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < room.grid[y].Length; x++)
                    if (room.grid[y][x] == door[0]) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            if (maxX < 0) return (Edge.None, 0, 0);
            if (maxX == 0) return (Edge.Left, minY, maxY);
            if (minX == w - 1) return (Edge.Right, minY, maxY);
            if (maxY == 0) return (Edge.Top, minX, maxX);
            if (maxY == h - 1) return (Edge.Bottom, minX, maxX);
            return (Edge.None, 0, 0);
        }

        /// <summary>Top-left of <paramref name="b"/> reached from <paramref name="a"/> (top-left <paramref name="at"/>)
        /// through <paramref name="exit"/>, or null when either door is not on an edge.</summary>
        public static Vector2Int? Place(Vector2Int at, RoomDef a, RoomDef b, ExitDef exit)
        {
            var da = DoorSpan(a, exit.door);
            var db = DoorSpan(b, string.IsNullOrEmpty(exit.toDoor) ? "1" : exit.toDoor);
            if (da.edge == Edge.None || db.edge == Edge.None) return null;
            int wa = a.grid[0].Length, ha = a.grid.Length, wb = b.grid[0].Length, hb = b.grid.Length;
            switch (da.edge)
            {
                case Edge.Right: return new Vector2Int(at.x + wa + Gap, at.y + da.from - db.from);
                case Edge.Left: return new Vector2Int(at.x - Gap - wb, at.y + da.from - db.from);
                case Edge.Bottom: return new Vector2Int(at.x + da.from - db.from, at.y + ha + Gap);
                default: return new Vector2Int(at.x + da.from - db.from, at.y - Gap - hb);
            }
        }

        /// <summary>Top-left (tiles, y down) of every room of <paramref name="zone"/>.</summary>
        public static Dictionary<string, Vector2Int> Positions(ZoneDef zone)
        {
            var pos = new Dictionary<string, Vector2Int>();
            if (zone?.rooms == null || zone.rooms.Length == 0) return pos;
            var byId = new Dictionary<string, RoomDef>();
            foreach (var r in zone.rooms) byId[r.id] = r;
            // Greedy walk: of the doors from placed rooms to unplaced ones (breadth-first order), take the first whose room
            // lands on free space; only when all would overlap take the first anyway. A loop that does not close (a
            // shortcut whose doors disagree with the main route) then yields to the route that fits.
            pos[zone.rooms[0].id] = Vector2Int.zero;
            var order = new List<string> { zone.rooms[0].id };
            while (true)
            {
                string pickId = null; Vector2Int pick = default; bool pickFree = false;
                foreach (var id in order)
                {
                    var a = byId[id];
                    if (a.exits == null) continue;
                    foreach (var e in a.exits)
                    {
                        if (!byId.TryGetValue(e.to, out var b) || pos.ContainsKey(b.id)) continue; // other zone, or placed
                        var p = Place(pos[a.id], a, b, e);
                        if (p == null) continue;
                        bool free = true;
                        foreach (var kv in pos) if (Rect(b, p.Value).Overlaps(Rect(byId[kv.Key], kv.Value))) { free = false; break; }
                        if (pickId == null || (free && !pickFree)) { pickId = b.id; pick = p.Value; pickFree = free; }
                        if (pickFree) break;
                    }
                    if (pickFree) break;
                }
                if (pickId == null) break;
                pos[pickId] = pick;
                order.Add(pickId);
            }
            foreach (var r in zone.rooms)
                if (!pos.ContainsKey(r.id)) pos[r.id] = new Vector2Int(Mathf.RoundToInt(r.mapX * UnitX), Mathf.RoundToInt(r.mapY * UnitY));
            return pos;
        }

        /// <summary>Door pairs of <paramref name="zone"/> that do not meet on the map: going through the door from its
        /// room's place (<paramref name="pos"/>) would not land the other room where it is drawn (a shortcut closing a
        /// loop the greedy layout could not close). Each pair once, ends in zone order; doors off an edge, exits to
        /// other zones and rooms without a place are skipped. The map marks both ends as a passage.</summary>
        public static List<(string a, string doorA, string b, string doorB)> Misaligned(ZoneDef zone, Dictionary<string, Vector2Int> pos)
        {
            var list = new List<(string, string, string, string)>();
            if (zone?.rooms == null || pos == null) return list;
            var byId = new Dictionary<string, RoomDef>();
            foreach (var r in zone.rooms) byId[r.id] = r;
            var seen = new HashSet<string>();
            foreach (var a in zone.rooms)
            {
                if (a.exits == null || !pos.ContainsKey(a.id)) continue;
                foreach (var e in a.exits)
                {
                    if (!byId.TryGetValue(e.to, out var b) || !pos.ContainsKey(b.id)) continue;
                    string toDoor = string.IsNullOrEmpty(e.toDoor) ? "1" : e.toDoor;
                    var p = Place(pos[a.id], a, b, e);
                    if (p == null || p.Value == pos[b.id]) continue;
                    if (!seen.Add($"{a.id}.{e.door}|{b.id}.{toDoor}") | !seen.Add($"{b.id}.{toDoor}|{a.id}.{e.door}")) continue; // the way back
                    list.Add((a.id, e.door, b.id, toDoor));
                }
            }
            return list;
        }

        static RectInt Rect(RoomDef r, Vector2Int at) => new(at, new Vector2Int(r.grid[0].Length, r.grid.Length));

        /// <summary>Pairs of rooms whose rectangles overlap on the map (a room design to fix, never hidden).</summary>
        public static List<(string a, string b)> Overlaps(ZoneDef zone, Dictionary<string, Vector2Int> pos)
        {
            var list = new List<(string, string)>();
            for (int i = 0; i < zone.rooms.Length; i++)
                for (int j = i + 1; j < zone.rooms.Length; j++)
                {
                    RoomDef a = zone.rooms[i], b = zone.rooms[j];
                    var ra = new RectInt(pos[a.id], new Vector2Int(a.grid[0].Length, a.grid.Length));
                    var rb = new RectInt(pos[b.id], new Vector2Int(b.grid[0].Length, b.grid.Length));
                    if (ra.Overlaps(rb)) list.Add((a.id, b.id));
                }
            return list;
        }
    }
}
