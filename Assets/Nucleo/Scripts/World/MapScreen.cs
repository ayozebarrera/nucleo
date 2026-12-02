using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The map and progress overlay (M / Tab; Q/E or LB/RB switch pages). Map: visited rooms drawn with their real
    /// shape, rooms seen through a door but not entered as dim outlines, things still blocking the way marked with the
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
        readonly HashSet<string> shownPurified = new();
        readonly Dictionary<string, float> fadeStart = new();
        float lastDraw = -10f;

        /// <summary>Remembers <paramref name="state"/> as already shown (on load): only what is purified after this
        /// colours in with the effect.</summary>
        public void Remember(GameState state)
        {
            shownState = state == null ? null : GameState.FromJson(state.ToJson());
            shownPurified.Clear(); fadeStart.Clear();
        }

        // 0..1 colour of a purified room: 1 once shown; the first time, a delay then a smooth fade from grey. Closing the
        // map mid-fade restarts it on the next open, so the change is always seen once whole.
        float Colouring(ZoneDef zone, RoomDef r, MapZoneColors zc, bool reopened)
        {
            if (shownPurified.Contains(r.id)) return 1f;
            if (shownState != null && shownState.visited.Contains(r.id)
                && MapRooms.State(r, shownState, false, MapRooms.ZoneCured(zc, shownState)) == MapRoomState.Purified)
            { shownPurified.Add(r.id); return 1f; }
            float now = Time.unscaledTime;
            if (reopened || !fadeStart.TryGetValue(r.id, out float t0)) { t0 = now + Colors.fadeDelay; fadeStart[r.id] = t0; }
            float k = Colors.fadeSeconds <= 0f ? 1f : Mathf.Clamp01((now - t0) / Colors.fadeSeconds);
            if (k >= 1f) { shownPurified.Add(r.id); fadeStart.Remove(r.id); }
            return k * k * (3f - 2f * k);
        }

        static readonly (char ch, string color, string label)[] Blockers =
        {
            ('c', "d055c9", "Costra"), ('D', "a8262c", "Corrupción profunda"), ('F', "a99f8f", "Muro reforzado"),
            ('k', "d97a3e", "Muro agrietado"), ('w', "4a2156", "Agua turbia"), ('M', "f2d27a", "Trampilla"),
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

        const string Controls = "Q / E cambiar · M / Tab cerrar";
        static readonly string[] Tabs = { "Mapa", "Progreso" };
        const int TabW = 84, TabH = 18, TabGap = 10;
        // Map units of the zone file, in tiles (a room's mapX step is 190 / 2.6 tiles wide, mapY 120 / 2.6 tall).
        const float UnitX = 190f / 2.6f, UnitY = 120f / 2.6f;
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
            bool reopened = Time.unscaledTime - lastDraw > 0.25f;
            lastDraw = Time.unscaledTime;

            // Fit the map in the well: bounds of everything visible, in tiles.
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var r in zone.rooms)
            {
                if (!state.visited.Contains(r.id) && !seen.Contains(r.id)) continue;
                minX = Mathf.Min(minX, r.mapX * UnitX); minY = Mathf.Min(minY, r.mapY * UnitY);
                maxX = Mathf.Max(maxX, r.mapX * UnitX + r.grid[0].Length); maxY = Mathf.Max(maxY, r.mapY * UnitY + r.grid.Length);
            }
            if (minX > maxX) return;
            // Game pixels per tile: whole pixels when the map fits, so room shapes stay crisp; never above 3.
            float fit = Mathf.Min((well.width - 24f) / (maxX - minX), (well.height - 28f) / (maxY - minY));
            float s = fit >= 1f ? Mathf.Min(3f, Mathf.Floor(fit)) : fit;
            float ox = Mathf.Round(well.center.x - (maxX - minX) * s / 2f - minX * s);
            float oy = Mathf.Round(well.center.y - (maxY - minY) * s / 2f - minY * s + 5f);
            Rect RoomRect(RoomDef r) => new(Mathf.Round(ox + r.mapX * UnitX * s), Mathf.Round(oy + r.mapY * UnitY * s),
                Mathf.Round(r.grid[0].Length * s), Mathf.Round(r.grid.Length * s));
            Vector2 DoorPoint(RoomDef r, string door)
            {
                var rr = RoomRect(r);
                for (int y = 0; y < r.grid.Length; y++)
                {
                    int x = r.grid[y].IndexOf(door[0]);
                    if (x >= 0) return new Vector2(Mathf.Round(rr.x + (x + 0.5f) * s), Mathf.Round(rr.y + (y + 0.5f) * s));
                }
                return new Vector2(Mathf.Round(rr.center.x), Mathf.Round(rr.center.y));
            }
            // Passages between rooms: one-pixel paths (across, then up or down) from door to door.
            foreach (var r in zone.rooms)
                if (state.visited.Contains(r.id) && r.exits != null)
                    foreach (var e in r.exits)
                        if (byId.TryGetValue(e.to, out var t)) Path(DoorPoint(r, e.door), DoorPoint(t, e.toDoor), PixelUi.Dim);

            var labels = new List<(Rect rect, string name, bool here)>();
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
                labels.Add((rect, r.name, here));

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
            // Room names: the current room first, each above its room, or below when that would overlap a name already
            // placed; a name that fits neither way is left out (the room shape still shows).
            labels.Sort((a, b) => b.here.CompareTo(a.here));
            var placed = new List<Rect>();
            foreach (var (rect, name, here) in labels)
            {
                float lw = PixelUi.Measure(name);
                float nx = Mathf.Clamp(rect.x, well.x + 3, well.xMax - 3 - lw);
                Rect? spot = null;
                foreach (float ny in new[] { rect.y - 11, rect.yMax + 2 })
                {
                    var cand = new Rect(nx - 2, ny, lw + 4, 11);
                    if (ny < well.y + 2 || ny + 11 > well.yMax - 1) continue;
                    if (!placed.Exists(p => p.Overlaps(cand))) { spot = cand; break; }
                }
                if (spot == null && !here) continue;
                var at = spot ?? new Rect(nx - 2, rect.y - 11, lw + 4, 11);
                placed.Add(at);
                PixelUi.Text(at.x + 2, at.y, name, here ? PixelUi.Teal : PixelUi.Bone);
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
                PixelUi.Text(lx + 12, ly + 1, b.label, PixelUi.Bone);
                lx += 12 + PixelUi.Measure(b.label) + 16;
            }
        }

        void DrawProgress(Rect panel, GameState state, VetaCatalog catalog)
        {
            float x = panel.x + 40, w = panel.width - 80, y = panel.y + 48;
            void Heading(string t) { PixelUi.Text(x, y, t, PixelUi.Amber); PixelUi.CarvedLine(x, y + 12, w); y += 17; }

            Heading("Lo que has recuperado");
            foreach (var a in Abilities)
            {
                bool has = state.Has(a.key);
                PixelUi.Crystal(x + 2, y + 3, !has);
                PixelUi.Text(x + 14, y, has ? $"{a.name} — {a.how}" : "· · ·", has ? PixelUi.Bone : PixelUi.Dim);
                y += 13;
            }
            y += 6;
            Heading("Recuerdos");
            int mem = 0;
            foreach (var m in Memories)
                if (state.Has(m.key)) { PixelUi.Text(x + 14, y, m.text, PixelUi.Bone); y += 13; mem++; }
            if (mem == 0) { PixelUi.Text(x + 14, y, "· · ·", PixelUi.Dim); y += 13; }
            y += 6;
            Heading("Núcleo");
            for (int i = 0; i < 7; i++) PixelUi.Slot(x + 14 + i * (PixelUi.SlotSize + 4), y + 1, i < state.fragments ? PixelUi.SlotLook.Filled : PixelUi.SlotLook.Empty);
            y += 18;
            Heading("Vetas");
            var names = new List<string>();
            if (state.equippedVetas != null)
                foreach (var id in state.equippedVetas) names.Add(catalog?.Find(id)?.name ?? id);
            if (names.Count > 0) PixelUi.TextWrapped(new Rect(x + 14, y, w - 14, 30), string.Join(" · ", names), PixelUi.Teal);
            else PixelUi.TextWrapped(new Rect(x + 14, y, w - 14, 30), "Ninguna. Se cambian en un altar, descansando.", PixelUi.Dim);
        }

        // A one-pixel line from a to b on the pixel grid (Bresenham), drawn as straight runs along the major axis so a
        // long line costs one fill per step of the minor axis.
        static void Path(Vector2 a, Vector2 b, Color c)
        {
            int x0 = Mathf.RoundToInt(a.x), y0 = Mathf.RoundToInt(a.y), x1 = Mathf.RoundToInt(b.x), y1 = Mathf.RoundToInt(b.y);
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            bool steep = dy > dx;
            if (steep) { (x0, y0) = (y0, x0); (x1, y1) = (y1, x1); (dx, dy) = (dy, dx); }
            if (x0 > x1) { (x0, x1) = (x1, x0); (y0, y1) = (y1, y0); }
            int ys = y0 < y1 ? 1 : -1, err = dx / 2, y = y0, runStart = x0;
            for (int x = x0; x <= x1; x++)
            {
                err -= dy;
                bool last = x == x1, step = err < 0;
                if (step || last)
                {
                    int len = x - runStart + 1;
                    PixelUi.Fill(steep ? new Rect(y, runStart, 1, len) : new Rect(runStart, y, len, 1), c);
                    runStart = x + 1;
                }
                if (step) { y += ys; err += dx; }
            }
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
