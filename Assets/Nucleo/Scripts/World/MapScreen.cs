using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The map and progress overlay (M / Tab; Q/E or LB/RB switch pages). Map: visited rooms drawn with their real
    /// shape, rooms seen through a door but not entered as dim outlines, laid out from the real door geometry (MapLayout), things still blocking the way marked with the
    /// colour of what removes them, rest altars, and where the giant is. Progress: abilities, memories, fragments,
    /// vetas. No words explain the blockers: the legend only names colours of things the player has already met.
    /// </summary>
    public sealed class MapScreen
    {
        /// <summary>0 map, 1 progress.</summary>
        public int Page;

        readonly Dictionary<string, Texture2D> shapes = new();

        /// <summary>Map colours and the colouring effect (Assets/Nucleo/Data/mapa-color.json).</summary>
        public MapColorsDef Colors = new();
        // The state as last shown: a room purified since then colours in once (grey to its zone's colour) when the map opens.
        GameState shownState;
        readonly MapColouring colouring = new();
        // The map's own clock (s): one step per drawn frame, the capture step in unattended captures (MapColouring.Step),
        // so the colouring is the same at a capture's "2.5 s" as after 2.5 s of play. OnGUI runs several times a frame.
        float clock; int clockFrame = -1, lastDrawFrame = -10;

        /// <summary>Remembers <paramref name="state"/> as already shown (on load): only what is purified after this
        /// colours in with the effect.</summary>
        public void Remember(GameState state)
        {
            shownState = state == null ? null : GameState.FromJson(state.ToJson());
            colouring.Reset();
        }

        // 0..1 colour of a purified room: 1 once shown; the first time, a delay then a smooth fade from grey. Closing the
        // map mid-fade restarts it on the next open, so the change is always seen once whole.
        float Colouring(ZoneDef zone, RoomDef r, MapZoneColors zc, bool reopened)
        {
            bool already = shownState != null && shownState.visited.Contains(r.id)
                && MapRooms.State(r, shownState, false, MapRooms.ZoneCured(zc, shownState)) == MapRoomState.Purified;
            return colouring.Value(r.id, already, clock, reopened, Colors.fadeDelay, Colors.fadeSeconds);
        }

        static readonly (char ch, string color, string key)[] Blockers =
        {
            ('c', "d055c9", "map.legend.crust"), ('D', "a8262c", "map.legend.deep_corruption"), ('F', "a99f8f", "map.legend.reinforced_wall"),
            ('k', "d97a3e", "map.legend.cracked_wall"), ('w', "4a2156", "map.legend.murky_water"), ('M', "f2d27a", "map.legend.trapdoor"),
        };

        /// <summary>Abilities in the order the player meets them, with what they do.</summary>
        static readonly (string key, string name, string how)[] Abilities =
        {
            ("PURIFICAR", "Purificar", "Mantén K y suelta: devuelve la vida a lo que toca la onda."),
            ("LIANAS", "Lianas", "W/S para trepar por las lianas que han vuelto."),
            ("LEER", "Glifos", "Puedes leer las inscripciones antiguas."),
            ("FUERZA", "Embestida", "L o Mayús: rompe los muros reforzados."),
            ("CARGA", "Purificación profunda", "Una carga completa deshace la corrupción profunda."),
            ("SETAS", "Setas", "Las setas del bosque vuelven a impulsarte."),
        };

        static readonly (string key, string text)[] Memories =
        {
            ("MEMORIA_1", "Una ciudad de piedra, muy abajo…"),
        };

        static string Controls => Loc.T("map.controls");
        static string[] Tabs => new[] { Loc.T("map.tab.map"), Loc.T("map.tab.progress") };
        const int TabW = 84, TabH = 18, TabGap = 10;
        static readonly Color StoneLight = PixelUi.Hex("a39d88"), StoneDark = PixelUi.Hex("3d3a33");

        /// <summary>Draws the overlay (inside OnGUI), on the <see cref="PixelUi"/> kit.</summary>
        public void Draw(ZoneDef zone, GameState state, string currentRoom, Vector2 giantLocal, bool secrets = false, VetaCatalog catalog = null)
        {
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.7f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            var panel = new Rect(16, 8, Mathf.Round(W - 32), Mathf.Round(H - 32));
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 11);
            PixelUi.PanelHeading(panel, null);
            // Page tabs: stone slabs, the open page lit with the crystal cursor.
            float tx = Mathf.Round(panel.center.x - (Tabs.Length * TabW + (Tabs.Length - 1) * TabGap) / 2f);
            for (int i = 0; i < Tabs.Length; i++)
            {
                var r = new Rect(tx + i * (TabW + TabGap), panel.y + 12, TabW, TabH);
                bool on = i == Page;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 30 + i);
                PixelUi.TextCentered(r.center.x, r.y + 4, Tabs[i], on ? PixelUi.AmberLight : PixelUi.Dim);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            if (Page == 0) DrawMap(panel, zone, state, currentRoom, giantLocal, secrets); else DrawProgress(panel, state, catalog);
            PixelUi.TextCentered(panel.center.x, panel.yMax + 6, Controls, PixelUi.Dim);
            PixelUi.End();
        }

        void DrawMap(Rect panel, ZoneDef zone, GameState state, string currentRoom, Vector2 giantLocal, bool secrets)
        {
            PixelUi.TextCentered(panel.center.x, panel.y + 43, zone.name, PixelUi.Amber);
            // The map sits in a dark carved well inside the panel.
            var well = new Rect(panel.x + 16, panel.y + 58, panel.width - 32, panel.height - 58 - 26);
            PixelUi.Fill(well, PixelUi.Ink);
            PixelUi.Outline(well, StoneDark);

            var byId = new Dictionary<string, RoomDef>();
            foreach (var r in zone.rooms) byId[r.id] = r;
            // Seen: any room behind a door of a visited room. Purity: design/progresion-y-mapa.md § El mapa cuenta lo purificado.
            var seen = MapRooms.SeenRooms(zone, state);
            var zc = Colors.Find(zone.zone);
            bool zoneCured = MapRooms.ZoneCured(zc, state);
            Color muted = PixelUi.Hex(Colors.muted), corrupt = PixelUi.Hex(Colors.corrupt), pure = zc != null ? PixelUi.Hex(zc.purified) : StoneLight;
            int frame = Time.frameCount;
            if (frame != clockFrame) { clockFrame = frame; clock += MapColouring.Step(Time.captureDeltaTime, Time.unscaledDeltaTime); }
            bool reopened = frame - lastDrawFrame > 1; // not drawn last frame: the map was closed (or another page shown)
            lastDrawFrame = frame;

            // Positions from the real geometry (MapLayout): each room sits right past the door that leads to it, as in
            // Hollow Knight; no connecting lines, the doors show as short tabs across the one-tile gap.
            var pos = MapLayout.Positions(zone);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var r in zone.rooms)
            {
                if (!state.visited.Contains(r.id) && !seen.Contains(r.id)) continue;
                var p = pos[r.id];
                minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x + r.grid[0].Length); maxY = Mathf.Max(maxY, p.y + r.grid.Length);
            }
            if (minX > maxX) return;
            // The zone fills the well: tile size in whole screen pixels (a game pixel is PixelUi.Scale of them), so room
            // shapes stay crisp at the largest step that fits; never above 4 game pixels a tile.
            int k = PixelUi.Scale;
            float P(float v) => Mathf.Round(v * k) / k; // snap to the screen-pixel grid
            float fit = Mathf.Min((well.width - 12f) / (maxX - minX), (well.height - 12f) / (maxY - minY));
            float s = fit * k >= 1f ? Mathf.Min(4f, Mathf.Floor(fit * k) / k) : fit;
            float ox = P(well.center.x - (maxX - minX) * s / 2f - minX * s);
            float oy = P(well.center.y - (maxY - minY) * s / 2f - minY * s);
            Rect RoomRect(RoomDef r) => new(P(ox + pos[r.id].x * s), P(oy + pos[r.id].y * s), P(r.grid[0].Length * s), P(r.grid.Length * s));
            // Doors of visited rooms into this zone: a tab one tile out over the gap, so facing doors meet.
            foreach (var r in zone.rooms)
                if (state.visited.Contains(r.id) && r.exits != null)
                    foreach (var e in r.exits)
                    {
                        if (!byId.ContainsKey(e.to)) continue; // another zone: not drawn
                        var d = MapLayout.DoorSpan(r, e.door);
                        if (d.edge == MapLayout.Edge.None) continue;
                        var rr = RoomRect(r);
                        float a0 = d.from * s, len = Mathf.Max(1f, (d.to - d.from + 1) * s), g = Mathf.Max(1f, MapLayout.Gap * s);
                        var tab = d.edge switch
                        {
                            MapLayout.Edge.Right => new Rect(rr.xMax, rr.y + a0, g, len),
                            MapLayout.Edge.Left => new Rect(rr.x - g, rr.y + a0, g, len),
                            MapLayout.Edge.Bottom => new Rect(rr.x + a0, rr.yMax, len, g),
                            _ => new Rect(rr.x + a0, rr.y - g, len, g),
                        };
                        PixelUi.Fill(new Rect(P(tab.x), P(tab.y), Mathf.Max(1f / k, P(tab.width)), Mathf.Max(1f / k, P(tab.height))), muted);
                    }

            string hereName = null;
            foreach (var r in zone.rooms)
            {
                bool visited = state.visited.Contains(r.id);
                if (!visited && !seen.Contains(r.id)) continue;
                var rect = RoomRect(r);
                if (!visited)
                {
                    // Dim outline only: you know something is there.
                    PixelUi.Outline(rect, new Color(PixelUi.Dim.r, PixelUi.Dim.g, PixelUi.Dim.b, 0.6f));
                    continue;
                }
                bool here = r.id == currentRoom;
                var look = MapRooms.State(r, state, true, zoneCured);
                // Muted stone when visited; the zone's colour once cured (colouring in once); the giant's blinking point
                // and the teal name say where he is.
                var tone = look == MapRoomState.Purified ? Color.Lerp(muted, pure, Colouring(zone, r, zc, reopened)) : muted;
                PixelUi.Mask(rect, Shape(r), tone);
                if (look == MapRoomState.Corrupt)
                {
                    // Something still corrupt in here: a magenta corner mark with an ink rim (top right, inside the room).
                    PixelUi.Fill(new Rect(rect.xMax - 7, rect.y + 1, 6, 6), PixelUi.Ink);
                    PixelUi.Fill(new Rect(rect.xMax - 6, rect.y + 2, 4, 4), corrupt);
                }
                if (here) hereName = r.name;

                var grid = new RoomGrid(r.grid);
                Rect Cell(Rect cells) => new(rect.x + cells.xMin * s, rect.y + (grid.H - cells.yMax) * s, Mathf.Max(1f, cells.width * s), Mathf.Max(1f, cells.height * s));
                foreach (var b in Blockers)
                    foreach (var cells in grid.Groups(b.ch))
                    {
                        string id = b.ch == 'M' ? "mech:G2-G8" : $"{r.id}:{b.ch}:{cells[0].x},{cells[0].y}";
                        if (state.Flag(id)) continue;
                        PixelUi.Fill(Cell(RoomGrid.Bounds(cells)), PixelUi.Hex(b.color)); // the colour of the thing in the world
                    }
                // Rest altars: an amber crystal.
                foreach (var cells in grid.Groups('S'))
                {
                    var c = Cell(RoomGrid.Bounds(cells)).center;
                    PixelUi.Crystal(c.x - 3, c.y - 3);
                }
                // Veta Eco hondo: altars not yet taken show as small amber pips.
                if (secrets)
                    foreach (var cells in grid.Groups('K'))
                        if (!state.Flag($"{r.id}:K:{cells[0].x},{cells[0].y}"))
                        {
                            var c = Cell(RoomGrid.Bounds(cells)).center;
                            PixelUi.Pip(c.x - 2, c.y - 2, true);
                        }
                // Boss still there: a corruption-magenta mark with an ink rim.
                if (r.boss && !state.Flag(r.id + ":boss"))
                    foreach (var cells in grid.Groups('B'))
                    {
                        var c = Cell(RoomGrid.Bounds(cells)).center;
                        PixelUi.Fill(new Rect(c.x - 3, c.y - 3, 7, 7), PixelUi.Ink);
                        PixelUi.Fill(new Rect(c.x - 2, c.y - 2, 5, 5), PixelUi.Hex("d055c9"));
                    }
                // The giant: a blinking pale-amber point.
                if (here && Mathf.Repeat(Time.unscaledTime, 1f) < 0.7f)
                {
                    float gx = rect.x + giantLocal.x * s, gy = rect.y + (grid.H - giantLocal.y - 1.5f) * s;
                    PixelUi.Fill(new Rect(gx - 2, gy - 2, 5, 5), PixelUi.Ink);
                    PixelUi.Fill(new Rect(gx - 1, gy - 1, 3, 3), PixelUi.AmberLight);
                }
            }
            // Passages (design/progresion-y-mapa.md): a door pair the layout could not draw joined (a shortcut closing a
            // loop) gets the same small mark at both ends, each once its room is visited, so the link is readable.
            bool passages = false;
            foreach (var m in MapLayout.Misaligned(zone, pos))
                foreach (var (roomId, door) in new[] { (m.a, m.doorA), (m.b, m.doorB) })
                {
                    if (!state.visited.Contains(roomId)) continue;
                    var r = byId[roomId];
                    var d = MapLayout.DoorSpan(r, door);
                    var rr = RoomRect(r);
                    float mid = (d.from + d.to + 1) * 0.5f * s, g = Mathf.Max(1f, MapLayout.Gap * s) * 0.5f;
                    var c = d.edge switch
                    {
                        MapLayout.Edge.Right => new Vector2(rr.xMax + g, rr.y + mid),
                        MapLayout.Edge.Left => new Vector2(rr.x - g, rr.y + mid),
                        MapLayout.Edge.Bottom => new Vector2(rr.x + mid, rr.yMax + g),
                        _ => new Vector2(rr.x + mid, rr.y - g),
                    };
                    PixelUi.Passage(c.x, c.y, PixelUi.Bone);
                    passages = true;
                }
            // Legend: only the blockers the player has met somewhere on a visited room.
            float lx = well.x, ly = panel.yMax - 21;
            foreach (var b in Blockers)
            {
                bool met = false;
                foreach (var r in zone.rooms) if (state.visited.Contains(r.id) && System.Array.Exists(r.grid, row => row.IndexOf(b.ch) >= 0)) { met = true; break; }
                if (!met) continue;
                PixelUi.Fill(new Rect(lx, ly + 3, 8, 8), PixelUi.Ink);
                PixelUi.Fill(new Rect(lx + 1, ly + 4, 6, 6), PixelUi.Hex(b.color));
                string label = Loc.T(b.key);
                PixelUi.Text(lx + 12, ly + 1, label, PixelUi.Bone);
                lx += 12 + PixelUi.Measure(label) + 16;
            }
            // The 7x7 mark with its outline is 9 px wide: the text starts one pixel further than after an 8 px swatch.
            if (passages) { PixelUi.Passage(lx + 4, ly + 7, PixelUi.Bone); string pass = Loc.T("map.legend.passage"); PixelUi.Text(lx + 13, ly + 1, pass, PixelUi.Bone); lx += 13 + PixelUi.Measure(pass) + 16; }
            // As in Hollow Knight, no names over the rooms: only the current room's, at the right of the legend bar; when
            // the legend is long enough to reach it, on the zone title's line instead (never one over the other).
            if (hereName != null)
            {
                float nx = well.xMax - PixelUi.Measure(hereName);
                PixelUi.Text(nx, lx > nx ? panel.y + 43 : panel.yMax - 20, hereName, PixelUi.Teal);
            }
        }

        void DrawProgress(Rect panel, GameState state, VetaCatalog catalog)
        {
            float x = panel.x + 40, w = panel.width - 80, y = panel.y + 48;
            void Heading(string t) { PixelUi.Text(x, y, t, PixelUi.Amber); PixelUi.CarvedLine(x, y + 12, w); y += 17; }

            Heading(Loc.T("map.progress.recovered"));
            foreach (var a in Abilities)
            {
                bool has = state.Has(a.key);
                PixelUi.Crystal(x + 2, y + 3, !has);
                PixelUi.Text(x + 14, y, has ? $"{a.name} — {a.how}" : "· · ·", has ? PixelUi.Bone : PixelUi.Dim);
                y += 13;
            }
            y += 6;
            Heading(Loc.T("map.progress.memories"));
            int mem = 0;
            foreach (var m in Memories)
                if (state.Has(m.key)) { PixelUi.Text(x + 14, y, m.text, PixelUi.Bone); y += 13; mem++; }
            if (mem == 0) { PixelUi.Text(x + 14, y, "· · ·", PixelUi.Dim); y += 13; }
            y += 6;
            Heading(Loc.T("map.progress.core"));
            for (int i = 0; i < 7; i++) PixelUi.Slot(x + 14 + i * (PixelUi.SlotSize + 4), y + 1, i < state.fragments ? PixelUi.SlotLook.Filled : PixelUi.SlotLook.Empty);
            y += 18;
            Heading(Loc.T("map.progress.vetas"));
            var names = new List<string>();
            if (state.equippedVetas != null)
                foreach (var id in state.equippedVetas) names.Add(catalog?.Find(id)?.name ?? id);
            if (names.Count > 0) PixelUi.TextWrapped(new Rect(x + 14, y, w - 14, 30), string.Join(" · ", names), PixelUi.Teal);
            else PixelUi.TextWrapped(new Rect(x + 14, y, w - 14, 30), Loc.T("map.progress.vetas_none"), PixelUi.Dim);
        }

        // The room's walkable space as a white mask (rock transparent), with a darker rim so shapes read.
        Texture2D Shape(RoomDef r)
        {
            if (shapes.TryGetValue(r.id, out var t)) return t;
            int w = r.grid[0].Length, h = r.grid.Length;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = r.grid[h - 1 - y][x];
                    bool air = c != '#';
                    bool rim = air && (x == 0 || y == 0 || x == w - 1 || y == h - 1 || r.grid[h - 1 - y][x - 1] == '#' || r.grid[h - 1 - y][x + 1] == '#' || r.grid[h - y][x] == '#' || r.grid[h - 2 - y][x] == '#');
                    px[y * w + x] = air ? (rim ? new Color32(255, 255, 255, 255) : new Color32(200, 200, 200, 150)) : new Color32(0, 0, 0, 0);
                }
            t.SetPixels32(px); t.Apply();
            shapes[r.id] = t;
            return t;
        }
    }
}
