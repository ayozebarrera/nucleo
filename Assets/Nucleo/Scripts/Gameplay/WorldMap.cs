using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The world page of the map: every room of every zone on one grid of cells, at its authored mapX/mapY (top-left
    /// cell, y down), covering cells sized from its grid (<see cref="CellW"/> x <see cref="CellH"/> tiles a cell, at
    /// least one, and along an edge at least one per room its doors there lead to). A door sits on the cell of its edge
    /// nearest the door's middle (doors to different rooms on one cell spread to neighbouring cells); two linked rooms
    /// meet when their door cells touch across that edge. The map has to add up so the player does not get lost
    /// (design/mapa/mapa-cuadra.md): every pair is in line, a drop straight below its hole, a side door at its height. Mirrored by tools/design/mapa_mundo.py, which reports the same findings for the
    /// room scripts (observations, never verdicts).
    /// </summary>
    public static class WorldMap
    {
        /// <summary>Tiles a map cell covers, across and down.</summary>
        public const int CellW = 40, CellH = 22;

        /// <summary>How a door pair sits on the world grid.</summary>
        public enum Fit
        {
            /// <summary>The door cells touch across the edge.</summary>
            Meets,
            /// <summary>In line with the door, but further than one step.</summary>
            Far,
            /// <summary>On the door's side but not in line.</summary>
            Skewed,
            /// <summary>Not on the door's side at all.</summary>
            Reversed,
        }

        /// <summary>One door pair of the world, once: room <c>a</c>'s door <c>doorA</c> on <c>edge</c> of <c>a</c>,
        /// to room <c>b</c>'s door <c>doorB</c>.</summary>
        public readonly struct Link
        {
            /// <summary>Room ids and their door digits.</summary>
            public readonly string a, doorA, b, doorB;
            /// <summary>Edge of <c>a</c> the door is on.</summary>
            public readonly MapLayout.Edge edge;
            /// <summary>Builds a link.</summary>
            public Link(string a, string doorA, string b, string doorB, MapLayout.Edge edge) { this.a = a; this.doorA = doorA; this.b = b; this.doorB = doorB; this.edge = edge; }
        }

        /// <summary>Size of <paramref name="room"/> in cells: from its grid (at least 1x1), and along each edge at least as
        /// many cells as rooms its doors on that edge lead to, so a drop to one room and a drop to another get a cell each
        /// (design/mapa/mapa-cuadra.md).</summary>
        public static Vector2Int Cells(RoomDef room)
        {
            int w = room.grid[0].Length, h = room.grid.Length;
            int cw = Mathf.Max(1, Round(w / (float)CellW)), ch = Mathf.Max(1, Round(h / (float)CellH));
            foreach (var e in new[] { MapLayout.Edge.Left, MapLayout.Edge.Right, MapLayout.Edge.Top, MapLayout.Edge.Bottom })
            {
                var targets = new HashSet<string>();
                foreach (var d in EdgeDoors(room, e)) targets.Add(d.to);
                if (e == MapLayout.Edge.Top || e == MapLayout.Edge.Bottom) cw = Mathf.Max(cw, targets.Count);
                else ch = Mathf.Max(ch, targets.Count);
            }
            return new Vector2Int(cw, ch);
        }

        /// <summary>Doors of <paramref name="room"/> on <paramref name="edge"/>, top to bottom / left to right: the door
        /// digit, the room it leads to and its middle along the edge (in tiles).</summary>
        public static List<(string door, string to, float mid)> EdgeDoors(RoomDef room, MapLayout.Edge edge)
        {
            var list = new List<(string door, string to, float mid)>();
            if (room?.exits == null) return list;
            foreach (var e in room.exits)
            {
                var d = MapLayout.DoorSpan(room, e.door);
                if (d.edge == edge) list.Add((e.door, e.to, (d.from + d.to + 1) / 2f));
            }
            list.Sort((a, b) => a.mid != b.mid ? a.mid.CompareTo(b.mid) : string.CompareOrdinal(a.door, b.door));
            return list;
        }

        // Python's round (half to even), so the C# and the checker agree on every size.
        static int Round(float v) => (int)System.Math.Round(v, System.MidpointRounding.ToEven);

        /// <summary>Top-left cell of <paramref name="room"/>.</summary>
        public static Vector2Int At(RoomDef room) => new(room.mapX, room.mapY);

        /// <summary>The rectangle of cells <paramref name="room"/> covers.</summary>
        public static RectInt Rect(RoomDef room) => new(At(room), Cells(room));

        static MapLayout.Edge Opposite(MapLayout.Edge e) => e switch
        {
            MapLayout.Edge.Left => MapLayout.Edge.Right, MapLayout.Edge.Right => MapLayout.Edge.Left,
            MapLayout.Edge.Top => MapLayout.Edge.Bottom, MapLayout.Edge.Bottom => MapLayout.Edge.Top, _ => MapLayout.Edge.None,
        };

        static Vector2Int Step(MapLayout.Edge e) => e switch
        {
            MapLayout.Edge.Left => Vector2Int.left, MapLayout.Edge.Right => Vector2Int.right,
            MapLayout.Edge.Top => new Vector2Int(0, -1), _ => new Vector2Int(0, 1),
        };

        /// <summary>Offset, inside <paramref name="room"/>, of the cell its door <paramref name="door"/> on
        /// <paramref name="edge"/> sits on: the cell nearest the door's middle; doors to different rooms that land on one
        /// cell are spread, in order, to neighbouring cells (doors to the same room may share one). A door not on that
        /// edge (a fall point) takes the edge's middle cell.</summary>
        public static Vector2Int DoorCell(RoomDef room, string door, MapLayout.Edge edge)
        {
            var c = Cells(room);
            int w = room.grid[0].Length, h = room.grid.Length;
            bool side = edge == MapLayout.Edge.Left || edge == MapLayout.Edge.Right;
            int n = side ? c.y : c.x;
            var ds = EdgeDoors(room, edge);
            var k = new int[ds.Count];
            for (int i = 0; i < ds.Count; i++) k[i] = Mathf.Min((int)(ds[i].mid * n / (side ? h : w)), n - 1);
            for (int i = 1; i < ds.Count; i++) k[i] = Mathf.Max(k[i], k[i - 1] + (ds[i].to != ds[i - 1].to ? 1 : 0));
            for (int i = ds.Count - 1; i >= 0; i--)
            {
                k[i] = i == ds.Count - 1 ? Mathf.Min(k[i], n - 1) : Mathf.Min(k[i], k[i + 1] - (ds[i].to != ds[i + 1].to ? 1 : 0));
                k[i] = Mathf.Max(k[i], 0);
            }
            // A door no exit names (or a fall point) sits on the cell nearest its middle, or the edge's middle cell.
            var own = MapLayout.DoorSpan(room, door);
            int at = own.edge == edge ? Mathf.Min((int)((own.from + own.to + 1) / 2f * n / (side ? h : w)), n - 1) : (n - 1) / 2;
            for (int i = 0; i < ds.Count; i++) if (ds[i].door == door) { at = k[i]; break; }
            return edge switch
            {
                MapLayout.Edge.Left => new Vector2Int(0, at), MapLayout.Edge.Right => new Vector2Int(c.x - 1, at),
                MapLayout.Edge.Top => new Vector2Int(at, 0), _ => new Vector2Int(at, c.y - 1),
            };
        }

        /// <summary>Every door pair between rooms of <paramref name="zones"/>, once, with the edge of the first room's
        /// door (a door off every edge takes the other end's edge reversed; pairs with neither on an edge are skipped).</summary>
        public static List<Link> Links(IEnumerable<ZoneDef> zones)
        {
            var byId = Index(zones);
            var list = new List<Link>();
            var seen = new HashSet<string>();
            foreach (var a in byId.Values)
            {
                if (a.exits == null) continue;
                foreach (var e in a.exits)
                {
                    if (e.to == null || !byId.TryGetValue(e.to, out var b)) continue;
                    string db = string.IsNullOrEmpty(e.toDoor) ? "1" : e.toDoor;
                    string k1 = $"{a.id}.{e.door}", k2 = $"{b.id}.{db}";
                    string key = string.CompareOrdinal(k1, k2) < 0 ? k1 + "|" + k2 : k2 + "|" + k1;
                    if (!seen.Add(key)) continue;
                    var edge = MapLayout.DoorSpan(a, e.door).edge;
                    if (edge == MapLayout.Edge.None) edge = Opposite(MapLayout.DoorSpan(b, db).edge);
                    if (edge == MapLayout.Edge.None) continue;
                    list.Add(new Link(a.id, e.door, b.id, db, edge));
                }
            }
            return list;
        }

        /// <summary>All rooms of <paramref name="zones"/> by id.</summary>
        public static Dictionary<string, RoomDef> Index(IEnumerable<ZoneDef> zones)
        {
            var byId = new Dictionary<string, RoomDef>();
            if (zones == null) return byId;
            foreach (var z in zones)
                if (z?.rooms != null)
                    foreach (var r in z.rooms) byId[r.id] = r;
            return byId;
        }

        /// <summary>The cell of <paramref name="a"/>'s door and the cell just outside it, where the other room's door
        /// cell has to be for the pair to meet.</summary>
        public static (Vector2Int inside, Vector2Int outside) DoorCells(RoomDef a, string door, MapLayout.Edge edge)
        {
            var c = At(a) + DoorCell(a, door, edge);
            return (c, c + Step(edge));
        }

        /// <summary>How the link sits: where <c>b</c>'s door cell is compared with the cell just outside <c>a</c>'s door,
        /// and how many cells the gap spans along the door (1 when they meet).</summary>
        public static (Fit fit, int along) Classify(RoomDef a, RoomDef b, Link l)
        {
            var (_, outside) = DoorCells(a, l.doorA, l.edge);
            var cb = At(b) + DoorCell(b, l.doorB, Opposite(l.edge));
            var d = cb - outside;
            var u = Step(l.edge);
            int along = d.x * u.x + d.y * u.y;
            int across = Mathf.Abs(d.x * u.y) + Mathf.Abs(d.y * u.x);
            if (d == Vector2Int.zero) return (Fit.Meets, 1);
            if (along < 0) return (Fit.Reversed, along);
            if (across != 0) return (Fit.Skewed, along);
            return (Fit.Far, along + 1);
        }

        /// <summary>Pairs of rooms whose cells overlap.</summary>
        public static List<(string a, string b)> Overlaps(IEnumerable<ZoneDef> zones)
        {
            var rooms = new List<RoomDef>(Index(zones).Values);
            var list = new List<(string, string)>();
            for (int i = 0; i < rooms.Count; i++)
                for (int j = i + 1; j < rooms.Count; j++)
                    if (Rect(rooms[i]).Overlaps(Rect(rooms[j]))) list.Add((rooms[i].id, rooms[j].id));
            return list;
        }

        /// <summary>Cell bounds of all rooms of <paramref name="zones"/> (empty rect when none).</summary>
        public static RectInt Bounds(IEnumerable<ZoneDef> zones)
        {
            bool any = false;
            int x0 = 0, y0 = 0, x1 = 0, y1 = 0;
            foreach (var r in Index(zones).Values)
            {
                var rr = Rect(r);
                if (!any) { x0 = rr.xMin; y0 = rr.yMin; x1 = rr.xMax; y1 = rr.yMax; any = true; continue; }
                x0 = Mathf.Min(x0, rr.xMin); y0 = Mathf.Min(y0, rr.yMin); x1 = Mathf.Max(x1, rr.xMax); y1 = Mathf.Max(y1, rr.yMax);
            }
            return any ? new RectInt(x0, y0, x1 - x0, y1 - y0) : new RectInt();
        }

        /// <summary>Cell size and top-left of the world page for <paramref name="b"/> (cell bounds) in
        /// <paramref name="well"/> (game px): the whole world sets the scale, a cell as wide as fits (at most 24 px), as
        /// tall as fits but never taller than wide, at whole game pixels, centred.</summary>
        public static (float cw, float ch, float ox, float oy) Layout(RectInt b, Rect well)
        {
            float cw = Mathf.Min(24f, Mathf.Floor((well.width - 12f) / b.width));
            float ch = Mathf.Min(Mathf.Floor((well.height - 12f) / b.height), cw);
            return (cw, ch, Mathf.Round(well.center.x - b.width * cw / 2f), Mathf.Round(well.center.y - b.height * ch / 2f));
        }

        /// <summary>True when the room has a rest altar ('S' in its grid).</summary>
        public static bool HasRest(RoomDef r) => r?.grid != null && System.Array.Exists(r.grid, row => row.IndexOf('S') >= 0);

        /// <summary>Where the rest altar sits in <paramref name="r"/>, as a fraction of the room (x from the left, y from the
        /// top, 0..1): the middle of its 'S' cells. Null when the room has none. The root network screen puts the altar
        /// there on the room's block.</summary>
        public static Vector2? RestPoint(RoomDef r)
        {
            if (r?.grid == null || r.grid.Length == 0) return null;
            int h = r.grid.Length, w = 0, n = 0; float sx = 0f, sy = 0f;
            for (int row = 0; row < h; row++)
            {
                var line = r.grid[row] ?? "";
                w = Mathf.Max(w, line.Length);
                for (int x = 0; x < line.Length; x++)
                    if (line[x] == 'S') { sx += x + 0.5f; sy += row + 0.5f; n++; }
            }
            if (n == 0 || w == 0) return null;
            return new Vector2(sx / n / w, sy / n / h);
        }
    }
}
