using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The map and inventory overlay (M / Tab; Q/E or LB/RB switch pages: zone, world, inventory). Zone: visited rooms drawn with their real
    /// shape, rooms seen through a door but not entered as dim outlines, laid out from the real door geometry (MapLayout), things still blocking the way marked with the
    /// colour of what removes them, rest altars, and where the giant is. Inventory: <see cref="InventoryPage"/>.
    /// World: every zone on one grid (WorldMap, from the rooms' mapX/mapY), each room a block in its zone's colour
    /// once purified, rest altars, living guardians and where the giant is, the names of the zones already entered.
    /// No words explain the blockers: the legend only names colours of things the player has already met.
    /// On the zone and world pages a cursor places free markers (economia-y-mejoras.md § 6; rules in MapMarkers): arrows /
    /// WASD / stick move it, J / Enter / pad X places or removes, K / 1-6 / pad Y picks the glyph; markers live in
    /// GameState and show on both pages.
    /// </summary>
    public sealed class MapScreen
    {
        /// <summary>0 zone map, 1 world map, 2 inventory.</summary>
        public int Page;

        /// <summary>Number of pages.</summary>
        public const int Pages = 3;

        /// <summary>The third page: the inventory (the golem, what it wears and what it has found).</summary>
        public readonly InventoryPage Inventory = new();

        readonly Dictionary<string, (Texture2D fill, Texture2D light, Texture2D shade)> shapes = new();
        readonly PixelUi.Layer layer = new();

        /// <summary>The screen's cached drawing (QA, perf: how often it was redrawn).</summary>
        public PixelUi.Layer Layer => layer;

        /// <summary>Map colours and the colouring effect (Assets/Nucleo/Data/mapa-color.json).</summary>
        public MapColorsDef Colors = new();
        // The state as last shown: a room purified since then colours in once (grey to its zone's colour) when the map opens.
        GameState shownState;
        // The world page's zone names, kept until the names or the rooms drawn change (DrawWorld).
        string labelKey; Rect[] labelPicks; WorldBlocks labelBlocks;
        readonly MapColouring colouring = new();
        // The map's own clock (s): one step per drawn frame, the capture step in unattended captures (MapColouring.Step),
        // so the colouring is the same at a capture's "2.5 s" as after 2.5 s of play. OnGUI runs several times a frame.
        float clock; int clockFrame = -1, lastDrawFrame = -10;

        /// <summary>Remembers <paramref name="state"/> as already shown (on load): only what is purified after this
        /// colours in with the effect.</summary>
        public void Remember(GameState state)
        {
            shownState = state == null ? null : GameState.FromJson(state.ToJson());
            shownLooks.Clear();
            colouring.Reset();
        }

        // 0..1 colour of a purified room: 1 once shown; the first time, a delay then a smooth fade from grey. Closing the
        // map mid-fade restarts it on the next open, so the change is always seen once whole.
        float Colouring(ZoneDef zone, RoomDef r, MapZoneColors zc, bool reopened)
        {
            bool already = false;
            if (shownState != null && shownState.visited.Contains(r.id))
            {
                if (!shownLooks.TryGetValue(r.id, out var was)) shownLooks[r.id] = was = MapRooms.State(r, shownState, false, MapRooms.ZoneCured(zc, shownState));
                already = was == MapRoomState.Purified;
            }
            return colouring.Value(r.id, already, clock, reopened, Colors.fadeDelay, Colors.fadeSeconds);
        }

        static readonly (char ch, string color, string key)[] Blockers =
        {
            ('c', "d055c9", "map.legend.crust"), ('D', "a8262c", "map.legend.deep_corruption"), ('F', "a99f8f", "map.legend.reinforced_wall"),
            ('k', "d97a3e", "map.legend.cracked_wall"), ('w', "4a2156", "map.legend.murky_water"), ('M', "f2d27a", "map.legend.trapdoor"),
        };

        // The controls line: its keys are filled once per open (the bindings cannot change with the map open), again if
        // the page group, the device or the language changes.
        string Controls
        {
            get
            {
                bool marks = Page < 2, pad = Nucleo.Movement.DeviceGiantInput.UsingGamepad;
                if (controlsText == null || controlsMarks != marks || controlsPad != pad)
                {
                    controlsText = ControlKeys.T(marks ? "map.controls_mark" : "map.controls_inventory");
                    controlsMarks = marks; controlsPad = pad;
                }
                return controlsText;
            }
        }
        string controlsText; bool controlsMarks, controlsPad;

        /// <summary>True if a room holds an altar joined to the root network (red de raíces sanas): its rest mark
        /// becomes the rooted flame. Set by the game; null: none.</summary>
        public System.Func<string, bool> RootConnected;
        string RestIcon(string roomId) => RootConnected != null && RootConnected(roomId) ? "map_root" : "map_rest";

        /// <summary>The glyph the next marker gets (0..MapMarkers.Glyphs-1).</summary>
        public int Glyph;
        // The cursor (game px), reset onto the giant's room whenever the page is shown anew; the well it lives in and
        // the rooms drawn under it (by id) as of the last frame drawn; a place/remove press waiting for the next repaint.
        Vector2 cursor; bool cursorSet; int cursorFrame = -10, cursorPage = -1;
        Rect cursorBounds; bool hasBounds;
        bool togglePending; float held;
        Keyboard digitsKb; UnityEngine.InputSystem.Controls.KeyControl[] digits; // the glyph keys 1–6, looked up once per keyboard
        const float MarkerRadius = 6f;

        /// <summary>Reads the marker controls (inside Update, map open): moves the cursor, picks the glyph, asks for a
        /// place/remove (done on the next repaint, where the rooms are known). On the inventory page the same keys
        /// move its tile cursor.</summary>
        public void HandleInput(float dt)
        {
            if (Page >= 2) { Inventory.HandleInput(dt); return; }
            var kb = Keyboard.current; var pad = Gamepad.current;
            var dir = Vector2.zero;
            if (kb != null)
            {
                if (ControlKeys.MenuLeftHeld) dir.x -= 1;
                if (ControlKeys.MenuRightHeld) dir.x += 1;
                if (ControlKeys.MenuUpHeld) dir.y -= 1;
                if (ControlKeys.MenuDownHeld) dir.y += 1;
            }
            if (pad != null)
            {
                var st = pad.leftStick.ReadValue(); var dp = pad.dpad.ReadValue();
                var v = st.sqrMagnitude > dp.sqrMagnitude ? st : dp;
                if (v.magnitude > 0.25f) dir += new Vector2(v.x, -v.y);
            }
            if (dir == Vector2.zero) held = 0f;
            else if (hasBounds) { cursor = MapMarkers.Move(cursor, dir, dt, held, cursorBounds); held += dt; }
            int pick = -1;
            if (kb != null)
            {
                if (digitsKb != kb) { digitsKb = kb; digits = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key, kb.digit6Key }; }
                for (int i = 0; i < digits.Length; i++) if (digits[i].wasPressedThisFrame) pick = i;
                if (ControlKeys.KeyPressed(GameAction.Charge)) pick = MapMarkers.Cycle(Glyph);
            }
            if (pad != null && pad.buttonNorth.wasPressedThisFrame) pick = MapMarkers.Cycle(Glyph);
            if (pick >= 0 && pick != Glyph) { Glyph = pick; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
            if ((kb != null && (ControlKeys.ConfirmKey || kb.enterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame))
                togglePending = true;
        }

        // The markers and cursor over a page: every marker pinned to a drawn room, the place/remove press applied, the
        // cursor (reset onto <paramref name="home"/> when the page is shown anew) with the chosen glyph faint inside it,
        // and the glyph picker on the title line.
        void DrawMarkers(Rect panel, Rect well, GameState state, Dictionary<string, Rect> drawn, Vector2 home)
        {
            int frame = Time.frameCount;
            if (!cursorSet || frame - cursorFrame > 1 || cursorPage != Page) { cursor = home; cursorSet = true; held = 0f; togglePending = false; }
            cursorFrame = frame; cursorPage = Page;
            cursorBounds = new Rect(well.x + 4, well.y + 4, well.width - 8, well.height - 8); hasBounds = true;
            cursor = new Vector2(Mathf.Clamp(cursor.x, cursorBounds.xMin, cursorBounds.xMax), Mathf.Clamp(cursor.y, cursorBounds.yMin, cursorBounds.yMax));
            state.markers ??= new List<MapMarker>();
            if (togglePending && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                togglePending = false;
                MapMarkers.Toggle(state.markers, drawn, cursor, Glyph, MarkerRadius);
                Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
            }
            int under = MapMarkers.Under(state.markers, drawn, cursor, MarkerRadius);
            for (int i = 0; i < state.markers.Count; i++)
            {
                var m = state.markers[i];
                if (m?.room == null || !drawn.TryGetValue(m.room, out var r)) continue;
                var p = MapMarkers.Position(m, r);
                PixelUi.MarkerGlyph(m.glyph, Mathf.Clamp(p.x, well.x + 5, well.xMax - 5), Mathf.Clamp(p.y, well.y + 5, well.yMax - 5));
            }
            // The cursor: brackets; the glyph it would place, faint, unless it is over a marker (then the press removes).
            PixelUi.LiveBegin(); // the cursor moves and breathes: never in the cached layer
            if (under < 0) PixelUi.MarkerGlyph(Glyph, cursor.x, cursor.y, 0.45f);
            PixelUi.MapCursor(cursor.x, cursor.y);
            PixelUi.LiveEnd();
            // Glyph picker, left of the title line: the chosen one lit in a slab, the rest faint.
            float gx = well.x + 2, gy = panel.y + 40;
            for (int g = 0; g < MapMarkers.Glyphs; g++)
            {
                var box = new Rect(gx + g * 14, gy, 13, 13);
                if (g == Glyph) PixelUi.DrawFrame(box, PixelUi.Frame.SlabLit, 60 + g);
                PixelUi.MarkerGlyph(g, box.center.x, box.center.y, g == Glyph ? 1f : 0.4f);
            }
        }
        string[] Tabs => tabs ??= new[] { Loc.T("map.tab.map"), Loc.T("map.tab.world"), Loc.T("map.tab.inventory") };
        string[] tabs; // the page names, made again with the language (MemoCheck)

        // ---- What the pages read from the state, kept while it does not change (production/qa/rendimiento/analisis.md
        // «Mapa e inventario: basura por frame»): the world is stopped under the map, so most frames read the very same
        // state; working the rooms' purity, the rooms seen and the names out again on every GUI event made 6–10 KB of
        // garbage a frame. Dropped whenever the map is opened anew or anything StateSignature watches changes.
        readonly StateSignature memoSig = new();
        readonly Dictionary<string, MapRoomState> looks = new(), shownLooks = new();
        readonly Dictionary<ZoneDef, HashSet<string>> seenOf = new();
        readonly Dictionary<string, string> roomNames = new();
        readonly Dictionary<string, Rect> zoneDrawn = new();
        int memoFrame = -10;

        void MemoCheck(GameState state)
        {
            int f = Time.frameCount;
            bool reopened = f - memoFrame > 1;
            memoFrame = f;
            if (!reopened && memoSig.Matches(state, null, null, default, Loc.Language)) return;
            memoSig.Take(state, null, null, default, Loc.Language);
            looks.Clear(); seenOf.Clear(); roomNames.Clear();
            worldMemo.Valid = false; worldBlocks = null; controlsText = null; tabs = null;
        }

        MapRoomState Look(RoomDef r, GameState state, bool zoneCured)
        {
            if (!looks.TryGetValue(r.id, out var v)) looks[r.id] = v = MapRooms.State(r, state, true, zoneCured);
            return v;
        }

        HashSet<string> Seen(ZoneDef zone, GameState state)
        {
            if (!seenOf.TryGetValue(zone, out var v)) seenOf[zone] = v = MapRooms.SeenRooms(zone, state);
            return v;
        }

        string RoomName(RoomDef r)
        {
            if (!roomNames.TryGetValue(r.id, out var v)) roomNames[r.id] = v = Loc.RoomName(r);
            return v;
        }
        const int TabW = 84, TabH = 18, TabGap = 10;
        static readonly Color StoneLight = PixelUi.Hex("a39d88");

        /// <summary>Draws the overlay (inside OnGUI), on the <see cref="PixelUi"/> kit.</summary>
        public void Draw(ZoneDef zone, GameState state, string currentRoom, Vector2 giantLocal, bool secrets = false, VetaCatalog catalog = null,
            IReadOnlyList<ZoneDef> world = null, AbilityCatalog abilities = null)
        {
            MemoCheck(state);
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.7f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            var panel = new Rect(16, 8, Mathf.Round(W - 32), Mathf.Round(H - 32));
            PixelUi.BeginLayer(layer); // drawn once into a texture while nothing in it changes (PixelUi.Cache.cs)
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 11);
            PixelUi.PanelHeading(panel, null);
            // Page tabs: stone slabs, the open page lit with the crystal cursor.
            var tabs = Tabs;
            float tx = Mathf.Round(panel.center.x - (tabs.Length * TabW + (tabs.Length - 1) * TabGap) / 2f);
            for (int i = 0; i < tabs.Length; i++)
            {
                var r = new Rect(tx + i * (TabW + TabGap), panel.y + 12, TabW, TabH);
                bool on = i == Page;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 30 + i);
                PixelUi.TextCentered(r.center.x, r.y + 4, tabs[i], on ? PixelUi.AmberLight : PixelUi.Dim);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            Page = ((Page % Pages) + Pages) % Pages;
            if (Page == 0) DrawMap(panel, zone, state, currentRoom, giantLocal, secrets);
            else if (Page == 1) DrawWorld(panel, zone, world, state, currentRoom, giantLocal);
            else Inventory.Draw(panel, state, catalog, world != null && world.Count > 0 ? world : OneZone(zone));
            PixelUi.EndLayer(layer, panel);
            PixelUi.TextCentered(panel.center.x, panel.yMax + 6, Controls, PixelUi.Dim);
            PixelUi.End();
        }

        ZoneDef[] oneZone;
        IReadOnlyList<ZoneDef> OneZone(ZoneDef zone)
        {
            if (oneZone == null || oneZone[0] != zone) oneZone = new[] { zone };
            return oneZone;
        }

        void DrawMap(Rect panel, ZoneDef zone, GameState state, string currentRoom, Vector2 giantLocal, bool secrets)
        {
            PixelUi.TextCentered(panel.center.x, panel.y + 43, Loc.ZoneName(zone), PixelUi.Amber);
            // The map is carved on a sunken slab of dark stone inside the panel (PixelUi.Well).
            var well = new Rect(panel.x + 16, panel.y + 58, panel.width - 32, panel.height - 58 - 26);
            PixelUi.Well(well, 1);

            var zd = ZoneData(zone);
            var byId = zd.byId;
            // Seen: any room behind a door of a visited room. Purity: design/progresion-y-mapa.md § El mapa cuenta lo purificado.
            var seen = Seen(zone, state);
            var zc = Colors.Find(zone.zone);
            bool zoneCured = MapRooms.ZoneCured(zc, state);
            Color muted = PixelUi.Hex(Colors.muted), corrupt = PixelUi.Hex(Colors.corrupt), pure = zc != null ? PixelUi.Hex(zc.purified) : StoneLight;
            int frame = Time.frameCount;
            if (frame != clockFrame) { clockFrame = frame; clock += MapColouring.Step(Time.captureDeltaTime, Time.unscaledDeltaTime); }
            bool reopened = frame - lastDrawFrame > 1; // not drawn last frame: the map was closed (or another page shown)
            lastDrawFrame = frame;

            // Positions from the real geometry (MapLayout): each room sits right past the door that leads to it, as in
            // Hollow Knight; no connecting lines, the doors show as short tabs across the one-tile gap.
            var pos = zd.pos;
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
            var drawn = zoneDrawn; drawn.Clear();
            foreach (var r in zone.rooms)
            {
                bool visited = state.visited.Contains(r.id);
                if (!visited && !seen.Contains(r.id)) continue;
                var rect = RoomRect(r);
                drawn[r.id] = rect;
                if (!visited)
                {
                    // Dim outline only: you know something is there.
                    PixelUi.Outline(rect, new Color(PixelUi.Dim.r, PixelUi.Dim.g, PixelUi.Dim.b, 0.6f));
                    continue;
                }
                bool here = r.id == currentRoom;
                var look = Look(r, state, zoneCured);
                // Muted stone when visited; the zone's colour once cured (colouring in once); the giant's blinking point
                // and the teal name say where he is.
                var tone = look == MapRoomState.Purified ? Color.Lerp(muted, pure, Colouring(zone, r, zc, reopened)) : muted;
                // A carved stone tile: its shadow on the bed, the room in its tone, light on the rims that face up and
                // left, shade on the ones that face down and right.
                var shape = Shape(r);
                float px1 = 1f / k * Mathf.Max(1, Mathf.RoundToInt(k / 2f));
                PixelUi.Mask(new Rect(rect.x + px1, rect.y + px1, rect.width, rect.height), shape.fill, new Color(PixelUi.Ink.r, PixelUi.Ink.g, PixelUi.Ink.b, 0.8f));
                PixelUi.Mask(rect, shape.fill, tone);
                PixelUi.Mask(rect, shape.light, Color.Lerp(tone, PixelUi.Bone, 0.4f));
                PixelUi.Mask(rect, shape.shade, Color.Lerp(tone, PixelUi.Ink, 0.5f));
                if (look == MapRoomState.Corrupt)
                {
                    // Something still corrupt in here: a magenta corner mark with an ink rim (top right, inside the room).
                    PixelUi.Fill(new Rect(rect.xMax - 7, rect.y + 1, 6, 6), PixelUi.Ink);
                    PixelUi.Fill(new Rect(rect.xMax - 6, rect.y + 2, 4, 4), corrupt);
                }
                if (here) hereName = RoomName(r);

                var rd = RoomData(r);
                var grid = rd.grid;
                Rect Cell(Rect cells) => new(rect.x + cells.xMin * s, rect.y + (grid.H - cells.yMax) * s, Mathf.Max(1f, cells.width * s), Mathf.Max(1f, cells.height * s));
                for (int bi = 0; bi < Blockers.Length; bi++)
                    foreach (var g in rd.Groups(Blockers[bi].ch))
                    {
                        if (state.Flag(g.flag)) continue;
                        PixelUi.Fill(Cell(g.bounds), PixelUi.Hex(Blockers[bi].color)); // the colour of the thing in the world
                    }
                // Rest altars: a flame of core light on its stone.
                foreach (var g in rd.Groups('S'))
                {
                    var c = Cell(g.bounds).center;
                    PixelUi.IconCentered(RestIcon(r.id), c.x, c.y);
                }
                // Veta Eco hondo: altars not yet taken show as small amber pips.
                if (secrets)
                    foreach (var g in rd.Groups('K'))
                        if (!state.Flag(g.flag))
                        {
                            var c = Cell(g.bounds).center;
                            PixelUi.Pip(c.x - 2, c.y - 2, true);
                        }
                // Boss still there: a shard of corruption.
                if (r.boss && !state.Flag(rd.bossFlag))
                    foreach (var g in rd.Groups('B'))
                    {
                        var c = Cell(g.bounds).center;
                        PixelUi.IconCentered("map_guardian", c.x, c.y);
                    }
                // The giant: his mossy head, blinking.
                if (here && Mathf.Repeat(Time.unscaledTime, 1f) < 0.7f)
                {
                    float gx = rect.x + giantLocal.x * s, gy = rect.y + (grid.H - giantLocal.y - 1.5f) * s;
                    PixelUi.LiveBegin(); PixelUi.IconCentered("map_golem", gx, gy); PixelUi.LiveEnd();
                }
            }
            // Passages (design/progresion-y-mapa.md): a door pair the layout could not draw joined (a shortcut closing a
            // loop) gets the same small mark at both ends, each once its room is visited, so the link is readable.
            bool passages = false;
            foreach (var m in zd.misaligned)
                for (int end = 0; end < 2; end++)
                {
                    string roomId = end == 0 ? m.a : m.b, door = end == 0 ? m.doorA : m.doorB;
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
            DrawMarkers(panel, well, state, drawn, currentRoom != null && drawn.TryGetValue(currentRoom, out var hr) ? hr.center : well.center);
            // Legend: only the blockers the player has met somewhere on a visited room.
            float lx = well.x, ly = panel.yMax - 21;
            foreach (var b in Blockers)
            {
                bool met = false;
                foreach (var r in zone.rooms) if (state.visited.Contains(r.id) && RoomData(r).chars.IndexOf(b.ch) >= 0) { met = true; break; }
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

        /// <summary>What <see cref="DrawWorldRooms"/> drew: the room boxes by id (visited and seen), the zones entered and
        /// their room boxes (for the names), the marks shown (for the legend) and the current room's name.</summary>
        public sealed class WorldBlocks
        {
            /// <summary>Every room of the world by id, and its zone.</summary>
            public Dictionary<string, RoomDef> byId; public readonly Dictionary<string, ZoneDef> zoneOf = new();
            /// <summary>Boxes drawn (game px), by room id.</summary>
            public readonly Dictionary<string, Rect> drawn = new();
            /// <summary>Zones with a visited room, in drawing order, and their visited boxes.</summary>
            public readonly List<ZoneDef> named = new(); public readonly Dictionary<ZoneDef, List<Rect>> anchors = new();
            /// <summary>Marks drawn (only with marks on).</summary>
            public bool rests, bosses, rootsShown, passages;
            /// <summary>Name of the current room, if drawn.</summary>
            public string hereName;
            /// <summary>The box of any room of the world (drawn or not), on this layout.</summary>
            public System.Func<RoomDef, Rect> Box;
            /// <summary>A zone's purified colour.</summary>
            public System.Func<ZoneDef, Color> ZoneColor;
        }

        /// <summary>The world as the World page draws it, fitted into <paramref name="well"/>: every zone on one grid
        /// (WorldMap: the rooms' real size and place), doors as bars, each visited room a carved stone block in its zone's
        /// colour once purified, rooms seen through a door as dim outlines, the current room outlined in teal. With
        /// <paramref name="marks"/> it also draws the passage, guardian, corruption and rest marks. Shared with the root
        /// network screen (<see cref="RootScreen"/>, marks off). Null if the world is empty.</summary>
        public WorldBlocks DrawWorldRooms(Rect well, IReadOnlyList<ZoneDef> world, GameState state, string currentRoom, bool marks)
        {
            // Nothing it reads changed since the last time: the same blocks, the same draws (PixelUi.Memo).
            MemoCheck(state);
            if (worldBlocks != null && worldMemo.Valid && ReferenceEquals(worldKeyWorld, world) && worldKeyCount == world.Count && worldKeyWell.Equals(well)
                && worldKeyRoom == currentRoom && worldKeyMarks == marks && worldKeyScreen == new Vector2Int(Screen.width, Screen.height)
                && PixelUi.MemoReplay(worldMemo))
                return worldBlocks;
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                worldKeyWorld = world; worldKeyCount = world.Count; worldKeyWell = well; worldKeyRoom = currentRoom; worldKeyMarks = marks;
                worldKeyScreen = new Vector2Int(Screen.width, Screen.height);
            }
            PixelUi.MemoBegin(worldMemo);
            var w = DrawWorldRoomsNow(well, world, state, currentRoom, marks);
            PixelUi.MemoEnd(worldMemo);
            if (Event.current == null || Event.current.type == EventType.Repaint) worldBlocks = w;
            if (w == null) worldMemo.Valid = false;
            return w;
        }

        readonly PixelUi.Memo worldMemo = new();
        WorldBlocks worldBlocks;
        IReadOnlyList<ZoneDef> worldKeyWorld; int worldKeyCount; Rect worldKeyWell; string worldKeyRoom; bool worldKeyMarks; Vector2Int worldKeyScreen;

        WorldBlocks DrawWorldRoomsNow(Rect well, IReadOnlyList<ZoneDef> world, GameState state, string currentRoom, bool marks)
        {
            var w = new WorldBlocks();
            var wd = WorldData(world);
            var byId = w.byId = wd.byId;
            var zoneOf = w.zoneOf;
            foreach (var z in world) if (z?.rooms != null) foreach (var r in z.rooms) zoneOf[r.id] = z;
            var seen = new HashSet<string>();
            foreach (var r in byId.Values)
                if (state.visited.Contains(r.id) && r.exits != null)
                    foreach (var e in r.exits) if (e.to != null && byId.ContainsKey(e.to)) seen.Add(e.to);

            // The whole world sets the scale (as in Hollow Knight: the map does not zoom as it fills in). A cell keeps the
            // as tall as fits, never taller than wide, at whole game pixels.
            var b = wd.bounds;
            if (b.width <= 0 || b.height <= 0) return null;
            var (cw, ch, ox, oy) = WorldMap.Layout(b, well);
            Rect Cells(RectInt r) => new(ox + (r.x - b.x) * cw, oy + (r.y - b.y) * ch, r.width * cw, r.height * ch);
            Rect Box(RoomDef r) { var c = Cells(WorldMap.Rect(r)); return new Rect(c.x + 1, c.y + 1, c.width - 2, c.height - 2); }
            Color muted = PixelUi.Hex(Colors.muted), corrupt = PixelUi.Hex(Colors.corrupt);
            Color ZoneColor(ZoneDef z) { var zc = Colors.Find(z.zone); return zc != null ? PixelUi.Hex(zc.purified) : StoneLight; }
            w.Box = Box; w.ZoneColor = ZoneColor;

            // Doors: a bar across the gutter (or the whole gap, for a door in line further away) once either end is visited.
            foreach (var (l, fit, inside, insideB) in wd.links)
            {
                bool va = state.visited.Contains(l.a), vb = state.visited.Contains(l.b);
                if (!va && !vb) continue;
                RoomDef ra = byId[l.a], rb = byId[l.b];
                var dc = Cells(new RectInt(inside, Vector2Int.one));
                if (fit == WorldMap.Fit.Meets || fit == WorldMap.Fit.Far)
                {
                    Rect ba = Box(ra), bb = Box(rb);
                    var bar = l.edge switch
                    {
                        MapLayout.Edge.Right => new Rect(ba.xMax, dc.center.y - 1, bb.x - ba.xMax, 2),
                        MapLayout.Edge.Left => new Rect(bb.xMax, dc.center.y - 1, ba.x - bb.xMax, 2),
                        MapLayout.Edge.Bottom => new Rect(dc.center.x - 1, ba.yMax, 2, bb.y - ba.yMax),
                        _ => new Rect(dc.center.x - 1, bb.yMax, 2, ba.y - bb.yMax),
                    };
                    PixelUi.Fill(new Rect(Mathf.Round(bar.x), Mathf.Round(bar.y), Mathf.Max(1f, bar.width), Mathf.Max(1f, bar.height)), muted);
                    continue;
                }
                // A door the grid cannot join (a shortcut, a fall): the passage mark on the edge of each visited end.
                if (!marks) continue;
                for (int end = 0; end < 2; end++)
                {
                    var (room, cell, edge, visited) = end == 0 ? (ra, inside, l.edge, va) : (rb, insideB, Flip(l.edge), vb);
                    if (!visited) continue;
                    var c = Cells(new RectInt(cell, Vector2Int.one));
                    var bx = Box(room);
                    var at = edge switch
                    {
                        MapLayout.Edge.Right => new Vector2(bx.xMax, c.center.y), MapLayout.Edge.Left => new Vector2(bx.x, c.center.y),
                        MapLayout.Edge.Bottom => new Vector2(c.center.x, bx.yMax), _ => new Vector2(c.center.x, bx.y),
                    };
                    PixelUi.Passage(at.x, at.y, PixelUi.Bone);
                    w.passages = true;
                }
            }

            // Rooms.
            var named = w.named; var anchors = w.anchors; var drawn = w.drawn;
            foreach (var r in byId.Values)
            {
                bool visited = state.visited.Contains(r.id);
                if (!visited && !seen.Contains(r.id)) continue;
                var box = Box(r);
                drawn[r.id] = box;
                if (!visited) { PixelUi.Outline(box, new Color(PixelUi.Dim.r, PixelUi.Dim.g, PixelUi.Dim.b, 0.6f)); continue; }
                var z = zoneOf[r.id];
                if (!anchors.TryGetValue(z, out var al)) { anchors[z] = al = new List<Rect>(); named.Add(z); }
                al.Add(box);
                var look = Look(r, state, MapRooms.ZoneCured(Colors.Find(z.zone), state));
                var tone = look == MapRoomState.Purified ? ZoneColor(z) : muted;
                // A carved stone block: its shadow on the bed, a lit top and left edge, a shaded bottom and right one.
                PixelUi.Fill(new Rect(box.x + 1, box.y + 1, box.width, box.height), new Color(PixelUi.Ink.r, PixelUi.Ink.g, PixelUi.Ink.b, 0.8f));
                PixelUi.Fill(box, tone);
                PixelUi.Outline(box, Color.Lerp(tone, PixelUi.Ink, 0.45f));
                if (box.width >= 4 && box.height >= 4)
                {
                    var lit = Color.Lerp(tone, PixelUi.Bone, 0.4f);
                    PixelUi.Fill(new Rect(box.x, box.y, box.width - 1, 1), lit);
                    PixelUi.Fill(new Rect(box.x, box.y + 1, 1, box.height - 2), lit);
                }
                bool bossAlive = r.boss && !state.Flag(r.id + ":boss");
                if (marks && bossAlive)
                {
                    // Guardian still there: the shard of corruption, in the middle of the room.
                    PixelUi.IconCentered("map_guardian", box.center.x, box.center.y);
                    w.bosses = true;
                }
                else if (marks && look == MapRoomState.Corrupt)
                {
                    PixelUi.Fill(new Rect(box.xMax - 5, box.y + 1, 4, 4), PixelUi.Ink);
                    PixelUi.Fill(new Rect(box.xMax - 4, box.y + 2, 2, 2), corrupt);
                }
                if (marks && RoomData(r).chars.IndexOf('S') >= 0) /* WorldMap.HasRest */ { string ic = RestIcon(r.id); PixelUi.IconCentered(ic, box.center.x, box.center.y); if (ic == "map_root") w.rootsShown = true; else w.rests = true; }
                if (r.id == currentRoom)
                {
                    w.hereName = RoomName(r);
                    PixelUi.Outline(new Rect(box.x - 1, box.y - 1, box.width + 2, box.height + 2), PixelUi.Teal);
                }
            }
            return w;
        }

        // The world page: every zone on one grid of cells (WorldMap). A room is a block over its cells, one pixel in from
        // each side so neighbours read apart; joined doors bridge the gutter, doors the grid cannot join show the passage
        // mark at the visited end. Muted stone when visited, the zone's colour once purified, a dim outline when only seen.
        void DrawWorld(Rect panel, ZoneDef zone, IReadOnlyList<ZoneDef> world, GameState state, string currentRoom, Vector2 giantLocal)
        {
            PixelUi.TextCentered(panel.center.x, panel.y + 43, Loc.T("map.world.title"), PixelUi.Amber);
            var well = new Rect(panel.x + 16, panel.y + 58, panel.width - 32, panel.height - 58 - 26);
            PixelUi.Well(well, 1);
            if (world == null || world.Count == 0) world = OneZone(zone);
            var w = DrawWorldRooms(well, world, state, currentRoom, true);
            if (w == null) return;
            var byId = w.byId; var zoneOf = w.zoneOf; var drawn = w.drawn; var named = w.named; var anchors = w.anchors;
            bool rests = w.rests, bosses = w.bosses, rootsShown = w.rootsShown, passages = w.passages;
            string hereName = w.hereName;
            Rect Box(RoomDef r) => w.Box(r);
            Color ZoneColor(ZoneDef z) => w.ZoneColor(z);

            // The giant: the same blinking pale-amber point as on the zone page, where he is in his room.
            if (currentRoom != null && byId.TryGetValue(currentRoom, out var here) && Mathf.Repeat(Time.unscaledTime, 1f) < 0.7f)
            {
                if (!drawn.TryGetValue(currentRoom, out var box)) box = Box(here); // the box already drawn (no recount of its cells each frame)
                float gx = box.x + Mathf.Clamp01(giantLocal.x / here.grid[0].Length) * box.width;
                float gy = box.y + Mathf.Clamp01(1f - (giantLocal.y + 1.5f) / here.grid.Length) * box.height;
                gx = Mathf.Clamp(Mathf.Round(gx), box.x + 2, box.xMax - 3); gy = Mathf.Clamp(Mathf.Round(gy), box.y + 2, box.yMax - 3);
                PixelUi.LiveBegin(); PixelUi.IconCentered("map_golem", gx, gy); PixelUi.LiveEnd();
            }
            // Zone names of the zones already entered, in their colour on an ink plaque, right beside one of their own
            // rooms, covering no room and no other name, nearer their zone than any other (MapLabels).
            // the names' places are worked out only when the blocks were (the same blocks: the same places)
            if (!ReferenceEquals(w, labelBlocks))
            {
                labelBlocks = w;
                var lz = new List<MapLabels.Zone>();
                foreach (var z in named) lz.Add(new MapLabels.Zone { size = new Vector2(PixelUi.Measure(Loc.ZoneName(z)) + 4, 11), anchors = anchors[z] });
                var lr = new List<(int, Rect)>();
                foreach (var kv in drawn) lr.Add((zoneOf.TryGetValue(kv.Key, out var oz) ? named.IndexOf(oz) : -1, kv.Value));
                // Placing the names tries every spot around every room: with the whole world drawn that is far too slow to
                // redo on every GUI event, so it is kept until what it depends on changes (the names, the rooms drawn).
                var sb = new System.Text.StringBuilder().Append(well).Append('|');
                foreach (var z in lz) sb.Append(z.size.x).Append(',').Append(z.anchors.Count).Append(';');
                foreach (var (zi, r) in lr) sb.Append(zi).Append(r.x).Append(',').Append(r.y).Append(';');
                string key = sb.ToString();
                if (key != labelKey) { labelPicks = MapLabels.Place(lz, lr, new Rect(well.x + 2, well.y + 2, well.width - 4, well.height - 4)); labelKey = key; }
            }
            var picks = labelPicks;
            for (int i = 0; i < named.Count; i++)
            {
                PixelUi.Fill(picks[i], new Color(PixelUi.Ink.r, PixelUi.Ink.g, PixelUi.Ink.b, 0.85f));
                PixelUi.Text(picks[i].x + 2, picks[i].y, Loc.ZoneName(named[i]), ZoneColor(named[i]));
            }
            DrawMarkers(panel, well, state, drawn, currentRoom != null && drawn.TryGetValue(currentRoom, out var hb) ? hb.center : well.center);
            // Legend: only the marks on screen.
            float lx = well.x, ly = panel.yMax - 21;
            if (rests) { PixelUi.Icon("map_rest", lx, ly + 3); string t = Loc.T("map.legend.rest"); PixelUi.Text(lx + 12, ly + 1, t, PixelUi.Bone); lx += 12 + PixelUi.Measure(t) + 16; }
            if (rootsShown) { PixelUi.Icon("map_root", lx, ly + 2); string t = Loc.T("map.legend.root"); PixelUi.Text(lx + 12, ly + 1, t, PixelUi.Bone); lx += 12 + PixelUi.Measure(t) + 16; }
            if (bosses)
            {
                PixelUi.Icon("map_guardian", lx, ly + 3);
                string t = Loc.T("map.legend.guardian"); PixelUi.Text(lx + 12, ly + 1, t, PixelUi.Bone); lx += 12 + PixelUi.Measure(t) + 16;
            }
            if (passages) { PixelUi.Passage(lx + 4, ly + 7, PixelUi.Bone); string t = Loc.T("map.legend.passage"); PixelUi.Text(lx + 13, ly + 1, t, PixelUi.Bone); lx += 13 + PixelUi.Measure(t) + 16; }
            if (hereName != null)
            {
                float nx = well.xMax - PixelUi.Measure(hereName);
                PixelUi.Text(nx, lx > nx ? panel.y + 43 : panel.yMax - 20, hereName, PixelUi.Teal);
            }
        }

        static MapLayout.Edge Flip(MapLayout.Edge e) => e switch
        {
            MapLayout.Edge.Left => MapLayout.Edge.Right, MapLayout.Edge.Right => MapLayout.Edge.Left,
            MapLayout.Edge.Top => MapLayout.Edge.Bottom, MapLayout.Edge.Bottom => MapLayout.Edge.Top, _ => e,
        };

        // Static data the zone page used to work out again on every GUI event (the rooms' layout, their marks): kept per
        // zone and per room, which never change while the game runs (the state's flags are still read every time).
        sealed class ZoneCache
        {
            public Dictionary<string, RoomDef> byId; public Dictionary<string, Vector2Int> pos;
            public List<(string a, string doorA, string b, string doorB)> misaligned;
        }

        sealed class RoomCache
        {
            public RoomGrid grid; public string chars, bossFlag, id;
            readonly Dictionary<char, List<(Rect bounds, string flag)>> groups = new();

            // The 4-connected groups of ch, their cell bounds and their state flag (ids as the world writes them).
            public List<(Rect bounds, string flag)> Groups(char ch)
            {
                if (groups.TryGetValue(ch, out var list)) return list;
                list = new List<(Rect, string)>();
                if (chars.IndexOf(ch) >= 0)
                    foreach (var cells in grid.Groups(ch))
                        list.Add((RoomGrid.Bounds(cells), ch == 'M' ? "mech:G2-G8" : $"{id}:{ch}:{cells[0].x},{cells[0].y}"));
                groups[ch] = list;
                return list;
            }
        }

        readonly Dictionary<ZoneDef, ZoneCache> zoneData = new();

        // The world page's static part: every room by id, the world's bounds and its door pairs (how each meets, the
        // door cell inside each end), worked out once per world list.
        sealed class WorldCache
        {
            public IReadOnlyList<ZoneDef> world; public int count; public Dictionary<string, RoomDef> byId; public RectInt bounds;
            public List<(WorldMap.Link l, WorldMap.Fit fit, Vector2Int insideA, Vector2Int insideB)> links;
        }

        WorldCache worldData;

        WorldCache WorldData(IReadOnlyList<ZoneDef> world)
        {
            if (worldData != null && ReferenceEquals(worldData.world, world) && worldData.count == world.Count) return worldData;
            var c = new WorldCache { world = world, count = world.Count, byId = WorldMap.Index(world), bounds = WorldMap.Bounds(world), links = new() };
            foreach (var l in WorldMap.Links(world))
            {
                RoomDef ra = c.byId[l.a], rb = c.byId[l.b];
                c.links.Add((l, WorldMap.Classify(ra, rb, l).fit, WorldMap.DoorCells(ra, l.doorA, l.edge).inside, WorldMap.DoorCells(rb, l.doorB, Flip(l.edge)).inside));
            }
            return worldData = c;
        }
        readonly Dictionary<RoomDef, RoomCache> roomData = new();

        ZoneCache ZoneData(ZoneDef zone)
        {
            if (zoneData.TryGetValue(zone, out var z)) return z;
            z = new ZoneCache { byId = new Dictionary<string, RoomDef>(), pos = MapLayout.Positions(zone) };
            foreach (var r in zone.rooms) z.byId[r.id] = r;
            z.misaligned = MapLayout.Misaligned(zone, z.pos);
            zoneData[zone] = z;
            return z;
        }

        RoomCache RoomData(RoomDef r)
        {
            if (roomData.TryGetValue(r, out var c)) return c;
            var set = new HashSet<char>();
            foreach (var row in r.grid) foreach (char ch in row) set.Add(ch);
            c = new RoomCache { grid = new RoomGrid(r.grid), chars = new string(System.Linq.Enumerable.ToArray(set)), bossFlag = r.id + ":boss", id = r.id };
            roomData[r] = c;
            return c;
        }

        // The room's walkable space as white masks (rock transparent): the fill (a solid rim, a fainter inside, so the
        // shape reads), the rim cells that face up or left (lit) and the ones that face down or right (shaded).
        (Texture2D fill, Texture2D light, Texture2D shade) Shape(RoomDef r)
        {
            if (shapes.TryGetValue(r.id, out var t)) return t;
            int w = r.grid[0].Length, h = r.grid.Length;
            Texture2D New() => new(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h]; var lp = new Color32[w * h]; var sp = new Color32[w * h];
            bool Rock(int gx, int row) => gx < 0 || row < 0 || gx >= w || row >= h || r.grid[row][gx] == '#';
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int row = h - 1 - y; // grid rows run top-down, texture rows bottom-up
                    if (Rock(x, row)) continue;
                    bool up = Rock(x, row - 1), left = Rock(x - 1, row), down = Rock(x, row + 1), right = Rock(x + 1, row);
                    bool rim = up || left || down || right;
                    px[y * w + x] = rim ? new Color32(255, 255, 255, 255) : new Color32(200, 200, 200, 150);
                    if (up || left) lp[y * w + x] = new Color32(255, 255, 255, 255);
                    else if (down || right) sp[y * w + x] = new Color32(255, 255, 255, 255);
                }
            t = (New(), New(), New());
            t.Item1.SetPixels32(px); t.Item1.Apply(); t.Item2.SetPixels32(lp); t.Item2.Apply(); t.Item3.SetPixels32(sp); t.Item3.Apply();
            shapes[r.id] = t;
            return t;
        }
    }
}
