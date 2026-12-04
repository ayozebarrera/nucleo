using System.Collections.Generic;
using System.Globalization;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The title's Achievements screen (design/sistemas/logros.md, design/arte/ui-estilo.md rules 13 and 14): the pause's
    /// panel with one row of icon tiles per group (Resources/logros.json categories), and on the right the chosen one, like
    /// the inventory: its picture at scale 2, its name, what earns it and how far it is ("12 / 20"). Not earned: the
    /// icon's dark carved silhouette; hidden (the story ones) and not earned: a carved "?" and "???". A thin amber line
    /// under a tile shows a counter on its way. The achievements are the player's profile (<see cref="AchievementStore"/>);
    /// opening the screen first brings in what the save slots already hold. Closes on Esc / B / Enter.
    /// </summary>
    public sealed class AchievementsScreen
    {
        /// <summary>True while shown.</summary>
        public bool Open { get; private set; }

        /// <summary>Tile size and gap (game px), as the inventory's.</summary>
        public const int TileSize = Inventory.TileSize, Gap = Inventory.Gap;
        /// <summary>Height of a group's label over its row, and the space under the row.</summary>
        public const int LabelH = 15, RowGap = 8;
        /// <summary>Width of the right column (the chosen achievement).</summary>
        public const int SideW = 156;

        AchievementList list;
        AchievementProfile profile;
        readonly List<List<int>> rows = new(); // per category: indexes into list.achievements
        readonly List<string> rowCat = new();
        bool[] earned = new bool[0];
        int[] have = new int[0], need = new int[0];
        int row, col, heardRow = -1, heardCol = -1;
        Vector2 lastMouse = new(-1f, -1f);

        /// <summary>Shows the screen: first earns what <paramref name="saves"/> (nulls are empty slots) already hold, then
        /// reads the profile; progress of a save's stat is the best of the slots.</summary>
        public void Show(IList<GameState> saves, AchievementWorld world)
        {
            list = AchievementStore.List;
            profile = AchievementStore.Current;
            if (Achievements.Migrate(list, profile, world, saves) > 0) AchievementStore.Save();
            int n = list.achievements.Length;
            earned = new bool[n]; have = new int[n]; need = new int[n];
            var slots = new List<GameState> { null };
            if (saves != null) foreach (var s in saves) if (s != null) slots.Add(s);
            for (int i = 0; i < n; i++)
            {
                var a = list.achievements[i];
                earned[i] = a != null && profile.Has(a.id);
                // the best slot's progress (counters are global: every slot reads the same)
                foreach (var s in slots)
                    if (Achievements.Progress(a, new AchievementContext(s, profile, world), out int h, out int nd) && (need[i] == 0 || h > have[i])) { have[i] = h; need[i] = nd; }
            }
            BuildRows();
            Open = true; row = col = 0; heardRow = heardCol = -1; lastMouse = new Vector2(-1f, -1f);
        }

        void BuildRows()
        {
            rows.Clear(); rowCat.Clear();
            var cats = new List<string>(list.categories);
            foreach (var a in list.achievements) if (a != null && !cats.Contains(a.category ?? "")) cats.Add(a.category ?? "");
            foreach (var c in cats)
            {
                var r = new List<int>();
                for (int i = 0; i < list.achievements.Length; i++) if (list.achievements[i] != null && (list.achievements[i].category ?? "") == c) r.Add(i);
                if (r.Count == 0) continue;
                rows.Add(r); rowCat.Add(c);
            }
        }

        /// <summary>Closes the screen.</summary>
        public void Close() => Open = false;

        /// <summary>Selects the achievement <paramref name="id"/> (captures).</summary>
        public void Select(string id)
        {
            for (int r = 0; r < rows.Count; r++)
                for (int c = 0; c < rows[r].Count; c++)
                    if (list.achievements[rows[r][c]].id == id) { row = r; col = c; }
        }

        /// <summary>Reads keyboard / gamepad: the arrows move over the tiles; Esc, B, Enter or the confirm key close it.
        /// Call every frame while open.</summary>
        public void HandleInput()
        {
            if (!Open) return;
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool back = (kb != null && (ControlKeys.BackKey || ControlKeys.ConfirmKey || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                        || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
            if (back) { Close(); Nucleo.Audio.NucleoAudio.Ui("ui_move"); return; }
            if (rows.Count == 0) return;
            if (ControlKeys.MenuUp || (pad != null && pad.dpad.up.wasPressedThisFrame)) row = (row + rows.Count - 1) % rows.Count;
            if (ControlKeys.MenuDown || (pad != null && pad.dpad.down.wasPressedThisFrame)) row = (row + 1) % rows.Count;
            int len = rows[row].Count;
            col = Mathf.Clamp(col, 0, len - 1);
            if (ControlKeys.MenuLeft || (pad != null && pad.dpad.left.wasPressedThisFrame)) col = (col + len - 1) % len;
            if (ControlKeys.MenuRight || (pad != null && pad.dpad.right.wasPressedThisFrame)) col = (col + 1) % len;
            if (row != heardRow || col != heardCol)
            {
                if (heardRow >= 0) Nucleo.Audio.NucleoAudio.Ui("ui_move");
                heardRow = row; heardCol = col;
            }
        }

        /// <summary>Loc key prefix of an achievement's texts.</summary>
        public static string AchievementKey(AchievementDef a) => "ach." + a.id;

        /// <summary>Loc key of a group's label (data texts, checked by AchievementsTests).</summary>
        public static string CategoryKey(string category) => "ach.cat." + category;

        /// <summary>Draws the panel over the title.</summary>
        public void Draw()
        {
            if (!Open || list == null) return;
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int maxRow = 1; foreach (var r in rows) maxRow = Mathf.Max(maxRow, r.Count);
            int gridW = maxRow * TileSize + (maxRow - 1) * Gap;
            int pw = 20 + gridW + 18 + SideW + 14;
            int ph = 48 + rows.Count * (LabelH + TileSize + RowGap) + 18;
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 8;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 7);
            PixelUi.PanelHeading(panel, Loc.T("ui.achievements.title"));

            // the carved divider between the grid and the chosen one
            float divX = px + 20 + gridW + 10;
            PixelUi.Fill(new Rect(divX, py + 46, 1, ph - 60), PixelUi.Ink);
            PixelUi.Fill(new Rect(divX + 1, py + 46, 1, ph - 60), PixelUi.Hex("3d3a33"));

            var e = Event.current;
            bool moved = lastMouse.x >= 0f && e.mousePosition != lastMouse;
            float gx = px + 20, gy = py + 46;
            Rect chosenRect = default;
            for (int r = 0; r < rows.Count; r++)
            {
                float ry = gy + r * (LabelH + TileSize + RowGap);
                PixelUi.Text(gx, ry, Loc.T(CategoryKey(rowCat[r])), PixelUi.Dim);
                for (int c = 0; c < rows[r].Count; c++)
                {
                    int i = rows[r][c];
                    var a = list.achievements[i];
                    var t = new Rect(gx + c * (TileSize + Gap), ry + LabelH, TileSize, TileSize);
                    if (moved && e.type == EventType.Repaint && t.Contains(e.mousePosition)) { row = r; col = c; }
                    bool on = r == row && c == col;
                    if (on) chosenRect = t;
                    PixelUi.Tile(t, on, 80 + i);
                    float cx = Mathf.Round(t.center.x), cy = Mathf.Round(t.center.y);
                    if (!earned[i] && a.hidden) PixelUi.IconCentered("ach_hidden", cx, cy, brightness: 0.75f);
                    else PixelUi.IconCentered(a.icon, cx, cy, locked: !earned[i], brightness: earned[i] ? 1f : 0.85f);
                    // a counter on its way: a thin amber line under the tile
                    if (!earned[i] && need[i] > 1 && have[i] > 0)
                    {
                        var bar = new Rect(t.x + 2, t.yMax + 2, TileSize - 4, 2);
                        PixelUi.Fill(bar, PixelUi.Ink);
                        PixelUi.Fill(new Rect(bar.x, bar.y, Mathf.Max(1f, Mathf.Round(bar.width * have[i] / (float)need[i])), 2), PixelUi.Amber);
                    }
                }
            }
            if (chosenRect.width > 0f) PixelUi.TileCursor(chosenRect);
            if (rows.Count > 0) DrawChosen(panel, divX, rows[row][Mathf.Clamp(col, 0, rows[row].Count - 1)]);

            // how many, small, at the panel's foot
            int got = 0; foreach (var b in earned) if (b) got++;
            PixelUi.TextRight(panel.xMax - 16, panel.yMax - 20, Loc.T("ui.achievements.count", got, earned.Length), PixelUi.Dim);
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;
            PixelUi.TextCentered(W / 2f, py + ph + 10, ControlKeys.T("ui.achievements.controls"), PixelUi.Dim);
            PixelUi.End();
        }

        // The right column: the chosen achievement's picture on a plinth of its own, its name, what earns it, progress.
        void DrawChosen(Rect panel, float divX, int i)
        {
            var a = list.achievements[i];
            bool has = earned[i], secret = a.hidden && !has;
            float x0 = divX + 10, x1 = panel.xMax - 14, w = x1 - x0, cx = Mathf.Round((x0 + x1) / 2f), y = panel.y + 50;
            var box = new Rect(cx - 28, y, 56, 56);
            PixelUi.DrawFrame(box, PixelUi.Frame.TileLit, 91);
            PixelUi.IconScaled(secret ? "ach_hidden" : a.icon, box.center.x, box.center.y, 2, !has && !secret, secret ? 0.75f : 1f);
            y = box.yMax + 8;
            string k = AchievementKey(a);
            string name = secret ? Loc.T("ui.achievements.hidden.name") : Loc.T(k + ".name");
            string desc = secret ? Loc.T("ui.achievements.hidden.desc") : Loc.T(k + ".desc");
            foreach (var line in PixelUi.WrapBalanced(name, (int)w))
            {
                PixelUi.TextCentered(cx, y, line, has ? PixelUi.AmberLight : secret ? PixelUi.Dim : PixelUi.Amber);
                y += PixelUi.LineHeight + 1;
            }
            y += 3;
            PixelUi.CarvedLine(x0 + 10, y, w - 20);
            PixelUi.Crystal(cx - 3, y - 3, !has);
            y += 9;
            y += PixelUi.TextWrapped(new Rect(x0, y, w, 60), desc, secret ? PixelUi.Dim : PixelUi.Bone, 1, int.MaxValue, true, 2);
            y += 5;
            if (!has && need[i] > 1)
            {
                PixelUi.TextCentered(cx, y, Loc.T("ui.achievements.progress", have[i].ToString(CultureInfo.InvariantCulture), need[i].ToString(CultureInfo.InvariantCulture)), PixelUi.AmberLight);
                y += PixelUi.LineHeight + 4;
            }
            PixelUi.TextCentered(cx, y, Loc.T(has ? "ui.achievements.earned" : "ui.achievements.locked"), has ? PixelUi.Teal : PixelUi.Dim);
        }
    }
}
