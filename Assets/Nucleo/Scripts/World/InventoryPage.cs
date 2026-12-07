using System.Collections.Generic;
using System.Globalization;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The inventory page of the map screen (design/arte/ui-estilo.md § Inventario): things are shown, not listed.
    /// Left: the golem (the picture baked from the playable golem's model, GolemPortraitBake) with the vetas set in
    /// its cracks on an arch round it, each slot joined to its own crack on the body (the golem_cracks map), the nudillos and the coraza with their
    /// levels as pips, the amber and the guardians' cores. Middle: one icon tile per power (not found: a dark carved
    /// silhouette), the key items, the memory tablet that the esquirlas assemble piece by piece, the memories and the
    /// heart the heart stones are forming. Right: the chosen tile's picture, name and one or two lines; the completion
    /// in the corner. Arrows / WASD / pad move the cursor between tiles. Rules and layout in <see cref="Inventory"/>.
    /// </summary>
    public sealed class InventoryPage
    {
        /// <summary>Top levels of the nudillos and the coraza (tienda.json), and the heart-stone rules.</summary>
        public int KnuckleMax = 4, CarapaceMax = 4;
        /// <summary>Heart-stone rules (piedras-corazon.json).</summary>
        public HeartStoneConfig Hearts = new();

        MapProgressDef progress;
        MapProgressDef Progress => progress ??= MapProgressDef.FromJson(Resources.Load<TextAsset>("mapa-progreso")?.text);
        TrailConfig trails;
        TrailConfig Trails => trails ??= TrailConfig.FromJson(Resources.Load<TextAsset>("rastros")?.text);

        List<InvTile> tiles = new();
        int sel = -1, shardTotal = -1;
        List<(string id, string name)> bosses;
        string wanted; // a tile asked for by id before the page was first drawn (captures)
        float held; Vector2Int heldDir;
        const float RepeatDelay = 0.32f, RepeatEvery = 0.11f;

        /// <summary>Chooses the tile whose id or kind is <paramref name="what"/> ("PURIFICAR", "talon_de_roca",
        /// "Shards", "Amber"…), for captures.</summary>
        public void Select(string what) { wanted = what; }

        /// <summary>Moves the cursor with the arrows / WASD / pad (inside Update, the page open).</summary>
        public void HandleInput(float dt)
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            var dir = Vector2Int.zero;
            if (kb != null)
            {
                if (ControlKeys.MenuLeftHeld) dir.x -= 1;
                if (ControlKeys.MenuRightHeld) dir.x += 1;
                if (ControlKeys.MenuUpHeld) dir.y -= 1;
                if (ControlKeys.MenuDownHeld) dir.y += 1;
            }
            if (pad != null && dir == Vector2Int.zero)
            {
                var st = pad.leftStick.ReadValue(); var dp = pad.dpad.ReadValue();
                var v = st.sqrMagnitude > dp.sqrMagnitude ? st : dp;
                if (Mathf.Abs(v.x) > 0.5f) dir.x = v.x > 0 ? 1 : -1;
                if (Mathf.Abs(v.y) > 0.5f) dir.y = v.y > 0 ? -1 : 1;
            }
            if (dir == Vector2Int.zero) { held = 0f; heldDir = dir; return; }
            bool step = dir != heldDir;
            if (step) held = 0f;
            else
            {
                float before = held; held += dt;
                step = held >= RepeatDelay && Mathf.FloorToInt((held - RepeatDelay) / RepeatEvery) != Mathf.FloorToInt((before - RepeatDelay) / RepeatEvery);
            }
            heldDir = dir;
            if (!step || tiles.Count == 0) return;
            int next = Inventory.Move(tiles, sel, dir.x, dir.y);
            if (next != sel) { sel = next; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
        }

        /// <summary>Draws the page inside the map screen's <paramref name="panel"/> (between PixelUi.Begin and End).</summary>
        public void Draw(Rect panel, GameState state, VetaCatalog catalog, IReadOnlyList<ZoneDef> world)
        {
            if (shardTotal < 0) { shardTotal = Inventory.ShardTotal(world); bosses = Inventory.BossRooms(world); }
            // The tiles and the completion are worked out again only when something they read changed (or the page was
            // not drawn last frame): the world is stopped under the map, so most frames they are the same.
            int frame = Time.frameCount;
            bool reopened = frame - lastDrawFrame > 1;
            lastDrawFrame = frame;
            if (reopened || input == null || !sig.Matches(state, catalog, world, panel, Loc.Language))
            {
                sig.Take(state, catalog, world, panel, Loc.Language);
                BuildTiles(panel, state, catalog, world);
                chosenFor = -1;
            }
            if (wanted != null)
            {
                for (int k = 0; k < tiles.Count; k++)
                    if (string.Equals(tiles[k].id, wanted, System.StringComparison.OrdinalIgnoreCase) || string.Equals(tiles[k].kind.ToString(), wanted, System.StringComparison.OrdinalIgnoreCase)) { sel = k; break; }
                wanted = null;
            }
            if (sel < 0 || sel >= tiles.Count) sel = Mathf.Max(0, Inventory.Find(tiles, InvKind.Ability));
            DrawPage(panel);
        }

        // What the page shows, from the state (Draw keeps it while nothing it reads changes).
        InventoryInput input;
        string done;
        int lastDrawFrame = -10;
        readonly StateSignature sig = new();

        // The crack points round the golem (they depend on the panel only).
        List<Vector2> cracks; Rect cracksPanel;

        // "3 / 7", "3/7", "× 3": the tile counts, made once per value (the page is drawn every frame).
        readonly Dictionary<(int, int, string), string> countTexts = new();

        string CountText(int count, int of, string sep)
        {
            var key = (count, of, sep);
            if (countTexts.TryGetValue(key, out var t)) return t;
            t = of < 0 ? sep + count.ToString(CultureInfo.InvariantCulture)
                : count.ToString(CultureInfo.InvariantCulture) + sep + of.ToString(CultureInfo.InvariantCulture);
            if (countTexts.Count > 256) countTexts.Clear();
            return countTexts[key] = t;
        }

        void BuildTiles(Rect panel, GameState state, VetaCatalog catalog, IReadOnlyList<ZoneDef> world)
        {
            var loadout = catalog != null ? new VetaLoadout(state, catalog) : null;
            input = new InventoryInput
            {
                state = state, progress = Progress,
                slots = loadout?.Slots ?? 3, usedSlots = loadout?.UsedSlots ?? 0, maxSlots = catalog?.rules.maxSlots ?? 7,
                knuckleMax = KnuckleMax, carapaceMax = CarapaceMax,
                looseStones = HeartStones.Loose(state.heartStones, Hearts), stonesPerHeart = Hearts.fragmentsPerHeart,
                shardTotal = shardTotal, bosses = bosses,
            };
            // the traces of history (mundo-vivo.md B.4): the four lost objects, the slabs read and the echoes seen
            foreach (var td in Trails.trails) if (td != null && td.Kind == TrailKind.Object && !string.IsNullOrEmpty(td.key)) input.traceObjects.Add(td.key);
            (input.slabsRead, input.slabTotal) = Nucleo.Gameplay.Trails.Count(state, world, Trails, TrailKind.Inscription);
            (input.echoesSeen, input.echoTotal) = Nucleo.Gameplay.Trails.Count(state, world, Trails, TrailKind.Echo);
            tiles = Inventory.Build(input);
            Inventory.Layout(tiles, panel);
            done = Loc.T("inv.completion", Completion.Percent(state, world ?? new List<ZoneDef>(), catalog?.vetas.Length ?? 0));
        }

        void DrawPage(Rect panel)
        {

            // The three columns, parted by carved lines.
            var (divL, divR) = Inventory.Dividers(panel);
            float top = panel.y + 48, bottom = panel.yMax - 14;
            for (int d = 0; d < 2; d++)
            {
                float dx = d == 0 ? divL : divR;
                PixelUi.Fill(new Rect(dx, top, 1, bottom - top), PixelUi.Ink);
                PixelUi.Fill(new Rect(dx + 1, top, 1, bottom - top), PixelUi.Hex("3d3a33"));
            }

            // The golem on its plinth.
            var gc = Inventory.GolemCentre(panel);
            PixelUi.CarvedLine(gc.x - 50, Mathf.Round(gc.y + Inventory.GolemH / 2f), 100);
            PixelUi.IconCentered("golem", gc.x, gc.y);
            // Its cracks: each slot of the arch has its crack on the body (baked with the picture); a veta set there
            // glows in it, an open crack waits dark with an ember, a closed one is sealed. The chosen slot's crack is
            // joined to it by a dotted thread of light.
            if (cracks == null || !cracksPanel.Equals(panel)) { cracks = Inventory.CrackPoints(panel, CrackAnchors()); cracksPanel = panel; }
            int ck = 0;
            foreach (var t in tiles)
            {
                if (t.kind is not (InvKind.Veta or InvKind.FreeSlot or InvKind.LockedSlot)) continue;
                if (ck < cracks.Count) DrawCrack(cracks[ck], t, sel >= 0 && sel < tiles.Count && tiles[sel] == t);
                ck++;
            }
            // The arch its cracks sit on: a dotted groove from one to the next.
            for (float a = 205f; a >= -25f; a -= 3.5f)
            {
                var p = new Vector2(Mathf.Round(gc.x + Inventory.ArcRx * Mathf.Cos(a * Mathf.Deg2Rad)), Mathf.Round(gc.y - Inventory.ArcRy * Mathf.Sin(a * Mathf.Deg2Rad)));
                bool under = false;
                foreach (var t in tiles)
                    if ((t.kind is InvKind.Veta or InvKind.FreeSlot or InvKind.LockedSlot) && new Rect(t.rect.x - 3, t.rect.y - 3, t.rect.width + 6, t.rect.height + 6).Contains(p)) { under = true; break; }
                if (under) continue;
                PixelUi.Fill(new Rect(p.x, p.y, 2, 2), PixelUi.Ink);
                PixelUi.Fill(new Rect(p.x + 1, p.y + 1, 1, 1), PixelUi.Hex("3d3a33"));
            }
            // The carved lines between the middle column's bands.
            int powerRows = 0; foreach (var t in tiles) if (t.kind == InvKind.Ability) powerRows++;
            powerRows = (powerRows + Inventory.PowersPerRow - 1) / Inventory.PowersPerRow;
            float bandY = Inventory.BandY(panel, powerRows), mid = Mathf.Round((divL + divR) / 2f);
            for (int li = 0; li < 2; li++)
            {
                float ly = li == 0 ? bandY - 13 : bandY + 2 * (Inventory.TileSize + Inventory.Gap) + 16;
                PixelUi.CarvedLine(divL + 24, ly, divR - divL - 48);
                PixelUi.Crystal(mid - 3, ly - 3, true);
            }

            for (int k = 0; k < tiles.Count; k++) DrawTile(tiles[k], k == sel, k);
            PixelUi.TileCursor(tiles[sel].rect);
            DrawChosen(panel, divR, tiles[sel], input);

            PixelUi.TextRight(panel.xMax - 16, panel.yMax - 22, done, PixelUi.Dim);
        }

        List<Vector2Int> crackAnchors;
        List<Vector2Int> CrackAnchors()
        {
            if (crackAnchors != null) return crackAnchors;
            var map = PixelUi.Sheet.PieceMap("golem_cracks", out int w, out int h);
            return crackAnchors = GolemPortrait.Anchors(map, w, h);
        }

        static readonly Color CrackWhite = PixelUi.Hex("fffbe3"), CrackEmber = PixelUi.Hex("8a4a26");
        static readonly (int, int)[] Sealed = { (0, 0), (-1, 0), (1, 0), (0, -1), (0, 1) };
        static readonly (int, int)[] Socket = { (0, -2), (-1, -1), (1, -1), (-2, 0), (2, 0), (-1, 1), (1, 1), (0, 2) };
        static readonly (int, int)[] Cross = { (-1, 0), (1, 0), (0, -1), (0, 1) };

        // A crack on the golem's body at p: the veta set in it (a small lit gem), an open one (dark, an ember at its
        // heart) or a closed one (sealed in ink); the chosen slot's thread of light runs to it from the slot.
        void DrawCrack(Vector2 p, InvTile t, bool chosen)
        {
            float x = p.x, y = p.y;
            void Px(float dx, float dy, Color c) => PixelUi.Fill(new Rect(x + dx, y + dy, 1, 1), c);
            if (chosen)
            {
                var from = t.rect.center; var d = p - from; float len = d.magnitude;
                var grow = new Rect(t.rect.x - 2, t.rect.y - 2, t.rect.width + 4, t.rect.height + 4);
                for (float s = 0f; s < len - 3f; s += 3f)
                {
                    var q = from + d * (s / len);
                    q = new Vector2(Mathf.Round(q.x), Mathf.Round(q.y));
                    if (grow.Contains(q)) continue;
                    PixelUi.Fill(new Rect(q.x, q.y, 1, 1), PixelUi.AmberLight);
                }
            }
            if (t.kind == InvKind.LockedSlot)
            {
                foreach (var (dx, dy) in Sealed) Px(dx, dy, PixelUi.Ink);
                return;
            }
            // the socket: a 5 px ink diamond
            foreach (var (dx, dy) in Socket) Px(dx, dy, PixelUi.Ink);
            if (t.kind == InvKind.Veta)
            {
                foreach (var (dx, dy) in Cross) Px(dx, dy, chosen ? PixelUi.AmberLight : PixelUi.Amber);
                Px(0, 0, CrackWhite);
            }
            else
            {
                foreach (var (dx, dy) in Cross) Px(dx, dy, PixelUi.Ink);
                Px(0, 0, chosen ? PixelUi.Amber : CrackEmber);
            }
        }

        void DrawTile(InvTile t, bool chosen, int seed)
        {
            var r = t.rect;
            float cx = r.center.x, cy = r.center.y;
            // A crack not opened yet is no tile: only the dark socket where it will be.
            if (t.kind == InvKind.LockedSlot) { PixelUi.Slot(Mathf.Round(cx - PixelUi.SlotSize / 2f), Mathf.Round(cy - PixelUi.SlotSize / 2f), PixelUi.SlotLook.Empty); return; }
            PixelUi.Tile(r, chosen, seed);
            switch (t.kind)
            {
                case InvKind.Shards:
                    PixelUi.Tablet(Mathf.Round(cx - PixelUi.TabletSize.x / 2f), Mathf.Round(cy - PixelUi.TabletSize.y / 2f), SpriteSheet.PiecesShown(t.count, t.of, PixelUi.TabletPieces));
                    PixelUi.TextCentered(cx, r.yMax + 2, CountText(t.count, t.of, " / "), t.count > 0 ? PixelUi.AmberLight : PixelUi.Dim);
                    break;
                case InvKind.HeartStones:
                {
                    var hs = PixelUi.HeartSize;
                    PixelUi.HeartPart(Mathf.Round(cx - hs.x / 2f), Mathf.Round(cy - hs.y / 2f), t.count, t.of);
                    Pips(cx, r.yMax + 3, t.count, t.of);
                    break;
                }
                case InvKind.FreeSlot: PixelUi.IconCentered("slot_free", cx, cy); break;
                default: PixelUi.IconCentered(t.icon, cx, cy, !t.owned); break;
            }
            switch (t.kind)
            {
                case InvKind.Knuckles: case InvKind.Carapace: Pips(cx, r.yMax + 3, t.count, t.of); break;
                case InvKind.Amber: PixelUi.Text(r.xMax + 5, r.y + 8, t.count.ToString(CultureInfo.InvariantCulture), PixelUi.AmberLight); break;
                case InvKind.Cores: PixelUi.Text(r.xMax + 5, r.y + 8, CountText(t.count, -1, "× "), t.count > 0 ? PixelUi.Bone : PixelUi.Dim); break;
                case InvKind.Trace when t.of > 0:
                    PixelUi.TextCentered(cx, r.yMax + 2, CountText(t.count, t.of, "/"), t.count > 0 ? PixelUi.AmberLight : PixelUi.Dim);
                    break;
            }
        }

        static void Pips(float cx, float y, int lit, int of)
        {
            int step = PixelUi.PipSize + 1, w = of * step - 1;
            float x = Mathf.Round(cx - w / 2f);
            for (int k = 0; k < of; k++) PixelUi.Pip(x + k * step, y, k < lit);
        }

        // The right column: the chosen tile's picture on a plinth of its own, its name, and one or two lines.
        void DrawChosen(Rect panel, float divR, InvTile t, InventoryInput input)
        {
            float x0 = divR + 12, x1 = panel.xMax - 16, w = x1 - x0, cx = Mathf.Round((x0 + x1) / 2f), y = panel.y + 54;
            var box = new Rect(cx - 28, y, 56, 56);
            PixelUi.DrawFrame(box, PixelUi.Frame.TileLit, 91);
            if (t.kind == InvKind.Shards) PixelUi.Tablet(Mathf.Round(box.center.x - PixelUi.TabletSize.x / 2f), Mathf.Round(box.center.y - PixelUi.TabletSize.y / 2f), SpriteSheet.PiecesShown(t.count, t.of, PixelUi.TabletPieces));
            else if (t.kind == InvKind.HeartStones) { var hs = PixelUi.HeartSize; PixelUi.HeartPart(Mathf.Round(box.center.x - hs.x / 2f), Mathf.Round(box.center.y - hs.y / 2f), t.count, t.of); }
            else if (t.kind == InvKind.LockedSlot) PixelUi.Slot(Mathf.Round(box.center.x - PixelUi.SlotSize / 2f), Mathf.Round(box.center.y - PixelUi.SlotSize / 2f), PixelUi.SlotLook.Empty);
            else PixelUi.IconScaled(t.icon, box.center.x, box.center.y, 2, !t.owned);
            y = box.yMax + 8;

            // The texts of the chosen tile, worked out once per choice (Loc, the key names, the wrapping).
            if (chosenFor != sel || !ReferenceEquals(chosenTile, t) || chosenW != (int)w || chosenPad != DeviceGiantInput.UsingGamepad) Choose(t, (int)w);
            bool hidden = chosenHidden;
            foreach (var line in chosenName)
            {
                PixelUi.TextCentered(cx, y, line, hidden ? PixelUi.Dim : PixelUi.Amber);
                y += PixelUi.LineHeight + 1;
            }
            y += 3;
            PixelUi.CarvedLine(x0 + 10, y, w - 20);
            PixelUi.Crystal(cx - 3, y - 3, hidden);
            y += 9;
            y += PixelUi.TextLines(new Rect(x0, y, w, 120), chosenDesc, hidden ? PixelUi.Dim : PixelUi.Bone, 1, int.MaxValue, true, 2);
            if (chosenExtra != null) PixelUi.TextCentered(cx, y + 5, chosenExtra, PixelUi.AmberLight);
        }

        int chosenFor = -1, chosenW; InvTile chosenTile; bool chosenHidden, chosenPad; // chosenPad: the key names follow the device
        List<string> chosenName, chosenDesc; string chosenExtra;

        void Choose(InvTile t, int w)
        {
            chosenFor = sel; chosenTile = t; chosenW = w; chosenPad = DeviceGiantInput.UsingGamepad;
            bool hidden = !t.owned && (t.kind is InvKind.Ability or InvKind.KeyItem or InvKind.Memory or InvKind.Guardian || t.kind == InvKind.Trace && t.of == 0);
            string name = hidden ? Loc.T("inv.unknown.name") : t.kind == InvKind.Guardian && t.label != null ? Loc.Or(DataText.RoomKey(t.id), t.label) : t.label ?? Loc.T(t.textKey + ".name"), desc, extra = null;
            if (hidden) desc = Loc.T(t.kind == InvKind.Guardian ? "inv.guardian.none" : "inv.unknown.desc");
            else switch (t.kind)
            {
                case InvKind.Knuckles: case InvKind.Carapace:
                    desc = Loc.T(t.textKey + (t.count > 0 ? ".desc" : ".none"));
                    if (t.count > 0) extra = Loc.T("inv.level", t.count, t.of);
                    break;
                case InvKind.Cores: desc = Loc.T(t.textKey + (t.count > 0 ? ".desc" : ".none")); break;
                case InvKind.Shards:
                    desc = Loc.T(t.textKey + (t.count <= 0 ? ".none" : t.count >= t.of ? ".full" : ".desc"));
                    extra = Loc.T("inv.count", t.count, t.of);
                    break;
                case InvKind.HeartStones:
                    desc = Loc.T(t.textKey + ".desc", t.of);
                    extra = Loc.T("inv.count", t.count, t.of);
                    break;
                case InvKind.Trace when t.of > 0:
                    desc = Loc.T(t.textKey + ".desc");
                    extra = Loc.T("inv.count", t.count, t.of);
                    break;
                default: desc = Loc.T(t.textKey + ".desc"); break;
            }
            desc = ControlKeys.Text(desc); // power texts name their keys as "{charge}", "{down} + {punch}"
            chosenHidden = hidden;
            chosenName = PixelUi.WrapBalanced(name, w);
            chosenDesc = PixelUi.Wrap(desc, w, 1);
            chosenExtra = extra;
        }
    }
}
