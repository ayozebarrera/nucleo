using Nucleo.Audio;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// Options › Controls (design/prototipos/movimiento.md, "Controles"; Hollow Knight's own screen as the model): two
    /// tabs (keyboard, gamepad), one slab per action with its icon and its key on a plaque, "Restablecer" and "Volver".
    /// Choose an action, confirm, press the new key: it is bound at once. A key that another action already has is not
    /// refused: both slabs turn red and the line under the panel offers to swap them (confirm) or keep it (back). Saved in
    /// settings.json (<see cref="GameSettings.bindings"/>, <see cref="ControlMap"/>) and applied at once
    /// (<see cref="ControlKeys.Changed"/>). Only the chosen slab is named, in the line under the panel (icons, not text).
    /// </summary>
    public sealed class ControlsScreen
    {
        const int SlabW = 104, SlabH = 20, Gap = 4, Cols = 2;
        const int TabRow = 0;

        bool pad;                 // the gamepad tab
        int row, col;             // cursor: row 0 = tabs, 1..n = actions, last = reset / back
        int heard = -1;
        GameAction? waiting;      // capturing a new key for this action
        int waitFrom;
        // The swap the warning offers: the action just bound, the one that also has the key, the key it had before.
        GameAction? clashWith; GameAction clashOf; string clashPrev;
        // Mouse: the slot clicked in the last draw.
        int clickRow = -1, clickCol;

        /// <summary>True while the screen is shown.</summary>
        public bool Open { get; private set; }

        /// <summary>Opens on the keyboard tab (the pad tab when <paramref name="gamepad"/>).</summary>
        public void Show(bool gamepad = false)
        {
            Open = true; pad = gamepad; row = 1; col = 0; waiting = null; clashWith = null; clickRow = -1;
            NucleoAudio.Ui("ui_open");
        }

        /// <summary>Closes the screen.</summary>
        public void Close() { if (!Open) return; Open = false; waiting = null; clashWith = null; NucleoAudio.Ui("ui_confirm"); }

        static GameSettings S => SettingsStore.Current;
        GameAction[] Actions => pad ? ControlMap.PadRebindable : ControlMap.Rebindable;
        int ActionRows => (Actions.Length + Cols - 1) / Cols;
        int LastRow => ActionRows + 1;

        /// <summary>For captures: shows the screen waiting for a key for <paramref name="a"/>.</summary>
        public void ShowWaiting(GameAction a) { Show(); waiting = a; waitFrom = Time.frameCount + 1; }

        /// <summary>Reads input; call every frame while <see cref="Open"/>.</summary>
        public void HandleInput()
        {
            if (!Open) return;
            var gp = Gamepad.current;
            if (waiting is GameAction w) { Capture(w, gp); return; }
            if (clashWith is GameAction other)
            {
                if (ControlKeys.Confirm)
                {
                    ControlMap.Swap(S, other, clashPrev, pad); Saved(); clashWith = null; NucleoAudio.Ui("ui_confirm");
                    return;
                }
                if (ControlKeys.Back) { clashWith = null; NucleoAudio.Ui("ui_move"); return; }
            }
            bool up = ControlKeys.MenuUp || gp != null && (gp.dpad.up.wasPressedThisFrame || gp.leftStick.up.wasPressedThisFrame);
            bool down = ControlKeys.MenuDown || gp != null && (gp.dpad.down.wasPressedThisFrame || gp.leftStick.down.wasPressedThisFrame);
            bool left = ControlKeys.MenuLeft || gp != null && (gp.dpad.left.wasPressedThisFrame || gp.leftStick.left.wasPressedThisFrame);
            bool right = ControlKeys.MenuRight || gp != null && (gp.dpad.right.wasPressedThisFrame || gp.leftStick.right.wasPressedThisFrame);
            if (ControlKeys.Back || gp != null && gp.startButton.wasPressedThisFrame) { Close(); return; }
            if (up) row = (row + LastRow) % (LastRow + 1);
            if (down) row = (row + 1) % (LastRow + 1);
            if (row == TabRow && (left || right)) { pad = !pad; clashWith = null; row = TabRow; NucleoAudio.Ui("ui_move"); }
            else if (left || right) col = 1 - col;
            if (row > 0 && row <= ActionRows && Index(row, col) >= Actions.Length) col = 0;
            int now = row * 2 + col;
            if (now != heard) { if (heard >= 0) NucleoAudio.Ui("ui_move"); heard = now; }
            if (clickRow >= 0) { row = clickRow; col = clickCol; clickRow = -1; Activate(); return; }
            if (ControlKeys.Confirm) Activate();
        }

        static int Index(int r, int c) => (r - 1) * Cols + c;

        void Activate()
        {
            if (row == TabRow) { pad = !pad; NucleoAudio.Ui("ui_move"); return; }
            if (row == LastRow)
            {
                if (col == 0) { ControlMap.Reset(S, pad); Saved(); clashWith = null; NucleoAudio.Ui("ui_confirm"); }
                else Close();
                return;
            }
            int i = Index(row, col);
            if (i < 0 || i >= Actions.Length) return;
            waiting = Actions[i]; waitFrom = Time.frameCount + 1; clashWith = null;
            NucleoAudio.Ui("ui_open");
        }

        // Waiting for the new key: Esc (keyboard) or Start (pad) cancels; Enter and Esc are never bound (the menus need them).
        void Capture(GameAction a, Gamepad gp)
        {
            if (Time.frameCount < waitFrom) return;
            if (pad)
            {
                if (gp != null && gp.startButton.wasPressedThisFrame || ControlKeys.Key("escape") is { wasPressedThisFrame: true }) { waiting = null; NucleoAudio.Ui("ui_move"); return; }
                string b = ControlKeys.PadDownNow();
                if (b != null) Bind(a, b);
                return;
            }
            string k = ControlKeys.KeyDownNow();
            if (k == null) return;
            if (k == "escape") { waiting = null; NucleoAudio.Ui("ui_move"); return; }
            if (ControlMap.Reserved(k)) { NucleoAudio.Ui("resist", 0.5f); return; }
            Bind(a, k);
        }

        void Bind(GameAction a, string control)
        {
            string prev = pad ? ControlMap.Pad(S, a) : ControlMap.Key(S, a);
            var clash = ControlMap.Bind(S, a, control, pad);
            waiting = null;
            Saved();
            if (clash is GameAction other && prev != control) { clashWith = other; clashOf = a; clashPrev = prev; NucleoAudio.Ui("resist", 0.5f); }
            else NucleoAudio.Ui("ui_confirm");
        }

        static void Saved() { SettingsStore.Save(); ControlKeys.Changed(); }

        static string ActionName(GameAction a) { string key = "action." + a; return Loc.T(key); } // keys checked by LocTests

        static string Icon(GameAction a) => a switch
        {
            GameAction.Jump => "ctl_jump",
            GameAction.Punch => "ctl_punch",
            GameAction.Charge => "PURIFICAR",
            GameAction.Ram => "ESQUIVE",
            GameAction.Throw => "LANZAR",
            GameAction.Interact => "ctl_interact",
            GameAction.Map => "ctl_map",
            GameAction.Inventory => "ctl_inventory",
            GameAction.Up => "ctl_up",
            GameAction.Down => "ctl_down",
            GameAction.Left => "ctl_left",
            GameAction.Right => "ctl_right",
            _ => "opt_controls",
        };

        string KeyOf(GameAction a) => ControlKeys.Label(a, pad);

        bool Clashing(GameAction a)
        {
            foreach (var (x, y) in ControlMap.Conflicts(S, pad)) if (x == a || y == a) return true;
            return false;
        }

        /// <summary>Draws the screen (inside OnGUI), the Options panel's composition.</summary>
        public void Draw()
        {
            if (!Open) return;
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = Cols * SlabW + (Cols - 1) * Gap + 40;
            int ph = 46 + 22 + 6 + ActionRows * (SlabH + Gap) + 4 + SlabH + 30;
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 10;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 5);
            PixelUi.PanelHeading(panel, Loc.T("ui.controls.title"));
            var e = Event.current;
            bool press = e.type == EventType.MouseDown && e.button == 0;
            float ix = px + 20, y = py + 46;

            // Device tabs: two icon tiles, the one shown lit (the layout pair of the Options screen).
            float mid = Mathf.Round(px + pw / 2f);
            var ta = new Rect(mid - 33, y, 30, 20); var tb = new Rect(mid + 3, y, 30, 20);
            PixelUi.Tile(ta, !pad, 90); PixelUi.Tile(tb, pad, 91);
            PixelUi.IconCentered("ctl_keyboard", ta.center.x, ta.center.y, brightness: pad ? 0.5f : 1f);
            PixelUi.IconCentered("ctl_pad", tb.center.x, tb.center.y, brightness: pad ? 1f : 0.5f);
            if (row == TabRow) PixelUi.TileCursor(pad ? tb : ta);
            if (press && ta.Contains(e.mousePosition)) { pad = false; row = TabRow; e.Use(); }
            else if (press && tb.Contains(e.mousePosition)) { pad = true; row = TabRow; e.Use(); }
            y += 22 + 6;

            var acts = Actions;
            for (int i = 0; i < acts.Length; i++)
            {
                int r = i / Cols + 1, c = i % Cols;
                var slab = new Rect(ix + c * (SlabW + Gap), y + (r - 1) * (SlabH + Gap), SlabW, SlabH);
                bool on = row == r && col == c;
                var a = acts[i];
                PixelUi.DrawFrame(slab, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 100 + i);
                if (on) PixelUi.Cursor(slab.x - 3, slab.center.y);
                PixelUi.IconCentered(Icon(a), slab.x + 14, Mathf.Round(slab.center.y), brightness: on ? 1f : 0.8f);
                PixelUi.Fill(new Rect(slab.x + 27, slab.y + 4, 1, SlabH - 8), PixelUi.Ink);
                bool wait = waiting == a;
                string key = wait ? "…" : KeyOf(a);
                bool bad = !wait && Clashing(a);
                int kw = Mathf.Max(PixelUi.Measure(key) + 12, 22);
                var plaque = new Rect(Mathf.Round(slab.x + 27 + (SlabW - 27 - kw) / 2f), slab.y + 2, kw, SlabH - 4);
                PixelUi.DrawFrame(plaque, PixelUi.Frame.Plaque, 120 + i);
                float blink = wait ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
                var kc = bad ? PixelUi.Danger : on ? PixelUi.AmberLight : PixelUi.Amber; kc.a = blink;
                PixelUi.TextCentered(plaque.center.x, plaque.y + 3, key, kc);
                if (press && slab.Contains(e.mousePosition) && waiting == null) { clickRow = r; clickCol = c; e.Use(); }
            }
            y += ActionRows * (SlabH + Gap) + 4;

            // Reset and Back.
            for (int c = 0; c < 2; c++)
            {
                var slab = new Rect(ix + c * (SlabW + Gap), y, SlabW, SlabH);
                bool on = row == LastRow && col == c;
                PixelUi.DrawFrame(slab, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 140 + c);
                if (on) PixelUi.Cursor(slab.x - 3, slab.center.y);
                PixelUi.IconCentered(c == 0 ? "ctl_reset" : "opt_back", slab.x + 14, Mathf.Round(slab.center.y), brightness: on ? 1f : 0.8f);
                PixelUi.Fill(new Rect(slab.x + 27, slab.y + 4, 1, SlabH - 8), PixelUi.Ink);
                PixelUi.Text(slab.x + 34, slab.y + 5, Loc.T(c == 0 ? "ui.controls.reset" : "ui.controls.back"), on ? PixelUi.AmberLight : PixelUi.Bone);
                if (press && slab.Contains(e.mousePosition) && waiting == null) { clickRow = LastRow; clickCol = c; e.Use(); }
            }
            y += SlabH + 6;

            // The line under the slabs: what is chosen, the capture, or the clash and its swap.
            string line; Color lc = PixelUi.AmberLight;
            if (waiting is GameAction wa)
                line = Loc.T(pad ? "ui.controls.waiting_pad" : "ui.controls.waiting", ActionName(wa), pad ? "Menu" : "Esc");
            else if (clashWith is GameAction other)
            {
                line = Loc.T("ui.controls.clash", KeyOf(clashOf), ActionName(other), ControlKeys.ConfirmLabel, ControlKeys.BackLabel);
                lc = PixelUi.Danger;
            }
            else if (row == TabRow) line = Loc.T(pad ? "ui.controls.pad" : "ui.controls.keyboard") + (pad ? " · " + Loc.T("ui.controls.fixed") : "");
            else if (row == LastRow) line = Loc.T(col == 0 ? "ui.controls.reset" : "ui.controls.back");
            else
            {
                int i = Index(row, col);
                line = i < acts.Length ? ActionName(acts[i]) : "";
            }
            PixelUi.TextCentered(px + pw / 2f, y, line, lc);
            PixelUi.TextCentered(W / 2f, py + ph + 10, ControlKeys.T("ui.controls.help"), PixelUi.Dim);
            PixelUi.End();
        }
    }
}
