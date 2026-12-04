using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The title's Achievements screen (design/arte/titulo.md, design/arte/ui-estilo.md): the pause's panel with one slab
    /// per achievement (Resources/logros.json): its icon on a tile (the dark carved silhouette while not earned), its name,
    /// what earns it, and earned / not earned. An achievement counts as earned when any save slot holds it
    /// (<see cref="Achievements"/>). Closes on Esc / B / Enter.
    /// </summary>
    public sealed class AchievementsScreen
    {
        /// <summary>True while shown.</summary>
        public bool Open { get; private set; }

        AchievementList list;
        bool[] earned = new bool[0];
        int sel, heardSel;
        Vector2 lastMouse = new(-1f, -1f);

        /// <summary>Slab size and spacing (grid px).</summary>
        public const int RowW = 300, RowH = 36, RowGap = 5;

        /// <summary>Shows the list, earned by any of <paramref name="saves"/> (nulls are empty slots).</summary>
        public void Show(IList<GameState> saves)
        {
            list ??= AchievementList.FromJson(Resources.Load<TextAsset>("logros")?.text);
            earned = new bool[list.achievements.Length];
            for (int i = 0; i < earned.Length; i++) earned[i] = Achievements.EarnedAny(list.achievements[i], saves);
            Open = true; sel = heardSel = 0; lastMouse = new Vector2(-1f, -1f);
        }

        /// <summary>Closes the screen.</summary>
        public void Close() => Open = false;

        /// <summary>Reads keyboard / gamepad; Esc, B, Enter or the confirm key close it. Call every frame while open.</summary>
        public void HandleInput()
        {
            if (!Open) return;
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool back = (kb != null && (ControlKeys.BackKey || ControlKeys.ConfirmKey || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                        || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
            if (back) { Close(); Nucleo.Audio.NucleoAudio.Ui("ui_move"); return; }
            int n = Mathf.Max(1, earned.Length);
            if (ControlKeys.MenuUp || (pad != null && pad.dpad.up.wasPressedThisFrame)) sel = (sel + n - 1) % n;
            if (ControlKeys.MenuDown || (pad != null && pad.dpad.down.wasPressedThisFrame)) sel = (sel + 1) % n;
            if (sel != heardSel) { heardSel = sel; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
        }

        /// <summary>Loc key prefix of an achievement's texts.</summary>
        public static string AchievementKey(AchievementDef a) => "ach." + a.id;

        /// <summary>Draws the panel over the title.</summary>
        public void Draw()
        {
            if (!Open || list == null) return;
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int n = list.achievements.Length;
            int got = 0; foreach (var b in earned) if (b) got++;
            int pw = RowW + 40, ph = 46 + n * (RowH + RowGap) + 22;
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 10;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 7);
            PixelUi.PanelHeading(panel, Loc.T("ui.achievements.title"));

            var e = Event.current;
            bool moved = lastMouse.x >= 0f && e.mousePosition != lastMouse;
            float ix = px + 20, iy = py + 46;
            for (int i = 0; i < n; i++)
            {
                var a = list.achievements[i];
                var r = new Rect(ix, iy + i * (RowH + RowGap), RowW, RowH);
                if (moved && e.type == EventType.Repaint && r.Contains(e.mousePosition)) sel = i;
                bool on = i == sel, has = earned[i];
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 70 + i);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
                // the icon on its tile: lit when earned, its carved silhouette when not
                var tile = new Rect(r.x + 5, r.y + 5, 26, 26);
                PixelUi.Tile(tile, has && on, 80 + i);
                PixelUi.IconCentered(a.icon, Mathf.Round(tile.center.x), Mathf.Round(tile.center.y), locked: !has, brightness: has ? 1f : 0.8f);
                float tx = r.x + 38;
                string k = AchievementKey(a); // ach.<id>.name / .desc (data texts, checked by AchievementsTests)
                PixelUi.Text(tx, r.y + 5, Loc.T(k + ".name"), has ? (on ? PixelUi.AmberLight : PixelUi.Amber) : (on ? PixelUi.Bone : PixelUi.Dim));
                PixelUi.Text(tx, r.y + 19, Loc.T(k + ".desc"), PixelUi.Dim);
                PixelUi.TextRight(r.xMax - 10, r.y + 5, Loc.T(has ? "ui.achievements.earned" : "ui.achievements.locked"), has ? PixelUi.Teal : PixelUi.Dim);
            }
            // how many, small, at the panel's foot
            PixelUi.TextCentered(px + pw / 2f, iy + n * (RowH + RowGap) + 2, Loc.T("ui.achievements.count", got, n), PixelUi.Dim);
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;
            PixelUi.TextCentered(W / 2f, py + ph + 10, ControlKeys.T("ui.achievements.controls"), PixelUi.Dim);
            PixelUi.End();
        }
    }
}
