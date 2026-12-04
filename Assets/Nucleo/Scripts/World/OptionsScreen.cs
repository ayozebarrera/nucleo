using Nucleo.Audio;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The Options screen, opened from the pause and from the title: a carved stone panel (the pause's composition) with
    /// one slab per option, each led by its icon. Music and effects are sliders of ten amber gems; the display mode,
    /// the camera shake and the controls layout are pairs of icon tiles (confirm on the controls opens the rebinding
    /// screen, ControlsScreen); the language steps between arrows. Only the chosen row is named, in the
    /// line under the slabs. W/S or the d-pad choose, A/D or the arrows change (held: repeats), J / Enter / A toggle,
    /// Esc / B / Start close; the mouse points, clicks a gem, an arrow or a tile and drags a slider.
    /// Every change is saved (<see cref="SettingsStore"/>) and applied at once (the mixer reads the gains every frame).
    /// The screen only edits the options; it never touches game state.
    /// </summary>
    public sealed class OptionsScreen
    {
        /// <summary>The rows, top to bottom.</summary>
        public enum Row
        {
            /// <summary>Music volume slider.</summary>
            Music,
            /// <summary>Effects volume slider.</summary>
            Sfx,
            /// <summary>Fullscreen or window.</summary>
            Display,
            /// <summary>Language.</summary>
            Language,
            /// <summary>Camera shake on or off.</summary>
            Shake,
            /// <summary>Keyboard layout (Hollow Knight or WASD); confirm opens the rebinding screen.</summary>
            Controls,
            /// <summary>Close the screen.</summary>
            Back,
        }

        const int RowCount = 7;
        const int RowW = 200, RowH = 22, RowGap = 4;
        const int Pip0 = 47, PipPitch = 9;           // first gem's x inside the row, gem spacing
        const float RepeatDelay = 0.35f, RepeatEvery = 0.07f;
        static readonly string[] RowIcons = { "opt_music", "opt_sfx", "opt_display", "opt_lang", "opt_camera", "opt_controls", "opt_back" };

        int sel, heardSel;
        Vector2 lastMouse = new(-1f, -1f);
        float repeatAt;
        // Mouse actions found by Draw, applied by the next HandleInput.
        Row? clickRow; int clickSet = -1, clickStep; bool clickToggle;

        /// <summary>True while the screen is shown.</summary>
        public bool Open { get; private set; }

        /// <summary>Options › Controls (rebinding), opened from the Controls row.</summary>
        public readonly ControlsScreen Controls = new();

        /// <summary>The highlighted row.</summary>
        public Row Selected => (Row)sel;

        /// <summary>Opens the screen on <paramref name="row"/> (the first by default).</summary>
        public void Show(Row row = Row.Music)
        {
            Open = true; sel = heardSel = (int)row; clickRow = null; lastMouse = new Vector2(-1f, -1f);
            NucleoAudio.Ui("ui_open");
        }

        /// <summary>Closes the screen.</summary>
        public void Close() { if (!Open) return; Open = false; Controls.Close(); NucleoAudio.Ui("ui_confirm"); }

        static GameSettings S => SettingsStore.Current;

        /// <summary>The display mode shown: the one the player chose, else the one the game runs in.</summary>
        static bool Full => string.IsNullOrEmpty(S.display) ? SettingsStore.IsFullscreen : S.display == GameSettings.Fullscreen;

        /// <summary>Reads keyboard / gamepad and the mouse actions of the last draw; closes the screen on Esc / B / Start
        /// or on Back. Call every frame while <see cref="Open"/>.</summary>
        public void HandleInput()
        {
            if (!Open) return;
            if (Controls.Open) { Controls.HandleInput(); return; }
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool up = ControlKeys.MenuUp || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame));
            bool down = ControlKeys.MenuDown || (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame));
            bool leftNow = ControlKeys.MenuLeft || (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame));
            bool rightNow = ControlKeys.MenuRight || (pad != null && (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame));
            bool leftHeld = ControlKeys.MenuLeftHeld || (pad != null && (pad.dpad.left.isPressed || pad.leftStick.left.isPressed));
            bool rightHeld = ControlKeys.MenuRightHeld || (pad != null && (pad.dpad.right.isPressed || pad.leftStick.right.isPressed));
            bool go = (kb != null && (ControlKeys.ConfirmKey || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool back = (kb != null && ControlKeys.BackKey) || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));

            if (back) { Close(); return; }
            if (up) sel = (sel + RowCount - 1) % RowCount;
            if (down) sel = (sel + 1) % RowCount;
            if (sel != heardSel) { heardSel = sel; NucleoAudio.Ui("ui_move"); }

            // Left / right, repeating while held on a slider.
            float now = Time.unscaledTime;
            int dir = leftNow ? -1 : rightNow ? 1 : 0;
            if (dir != 0) repeatAt = now + RepeatDelay;
            else if ((Selected == Row.Music || Selected == Row.Sfx) && (leftHeld ^ rightHeld) && now >= repeatAt)
            {
                dir = leftHeld ? -1 : 1;
                repeatAt = now + RepeatEvery;
            }
            if (dir != 0) Change(Selected, dir);

            if (clickRow is Row cr)
            {
                clickRow = null;
                sel = heardSel = (int)cr;
                if (clickSet >= 0) SetSlider(cr, clickSet);
                else if (clickStep != 0) Change(cr, clickStep);
                else if (clickToggle) { if (Confirm(cr)) return; }
            }
            if (go && Confirm(Selected)) return;
        }

        // Enter / click on a row: toggles, cycles the language, or closes on Back (returns true when closed).
        bool Confirm(Row r)
        {
            if (r == Row.Back) { Close(); return true; }
            if (r == Row.Controls) { Controls.Show(DeviceGiantInput.UsingGamepad); return false; }
            Change(r, 1);
            return false;
        }

        /// <summary>Moves <paramref name="r"/> by <paramref name="dir"/>: a slider notch, the other display mode, the next
        /// language, the shake toggled. Saves and plays the menu tick (at the new effects volume).</summary>
        void Change(Row r, int dir)
        {
            bool changed = false;
            switch (r)
            {
                case Row.Music: changed = S.StepMusic(dir); if (changed) SettingsStore.Save(); break;
                case Row.Sfx: changed = S.StepSfx(dir); if (changed) SettingsStore.Save(); break;
                case Row.Display: SettingsStore.SetFullscreen(!Full); changed = true; break;
                case Row.Language: Loc.Cycle(dir); changed = true; break;
                case Row.Shake: S.cameraShake = !S.cameraShake; SettingsStore.Save(); changed = true; break;
                case Row.Controls:
                    S.controls = Classic ? GameSettings.ControlsAlternative : GameSettings.ControlsClassic;
                    SettingsStore.Save(); ControlKeys.Changed(); changed = true; break;
            }
            if (changed) NucleoAudio.Ui("ui_move");
        }

        void SetSlider(Row r, int value)
        {
            int cur = r == Row.Music ? S.music : S.sfx;
            if (value != cur) Change(r, value - cur);
        }

        void SetMode(Row r, bool first)
        {
            if (r == Row.Display && first != Full) Change(r, 1);
            if (r == Row.Shake && first != S.cameraShake) Change(r, 1);
            if (r == Row.Controls && first != Classic) Change(r, 1);
        }

        static bool Classic => ControlMap.Layout(S) == ControlLayout.Classic;

        /// <summary>The name (and value) of a row, shown under the slabs for the chosen one.</summary>
        public static string Describe(Row r) => r switch
        {
            Row.Music => Loc.T("ui.options.music", GameSettings.Percent(S.music)),
            Row.Sfx => Loc.T("ui.options.sfx", GameSettings.Percent(S.sfx)),
            Row.Display => Full ? Loc.T("ui.options.fullscreen") : Loc.T("ui.options.window"),
            Row.Language => Loc.T("ui.options.language", Loc.NativeName(Loc.Language)),
            Row.Shake => S.cameraShake ? Loc.T("ui.options.shake_on") : Loc.T("ui.options.shake_off"),
            Row.Controls => Loc.T("ui.options.controls_row", Loc.T(Classic ? "ui.options.layout.classic" : "ui.options.layout.alternative")),
            _ => Loc.T("ui.options.back"),
        };

        /// <summary>Draws the screen (inside OnGUI). Mouse actions are remembered for the next HandleInput.</summary>
        public void Draw()
        {
            if (!Open) return;
            if (Controls.Open) { Controls.Draw(); return; }
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = RowW + 40, ph = 46 + RowCount * (RowH + RowGap) + 32;
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 10;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 5);
            PixelUi.PanelHeading(panel, Loc.T("ui.options.title"));

            var e = Event.current;
            bool moved = lastMouse.x >= 0f && e.mousePosition != lastMouse;
            bool press = e.type == EventType.MouseDown && e.button == 0;
            bool drag = e.type == EventType.MouseDrag && e.button == 0;
            float ix = px + 20, iy = py + 46;
            for (int i = 0; i < RowCount; i++)
            {
                var row = (Row)i;
                var r = new Rect(ix, iy + i * (RowH + RowGap), RowW, RowH);
                bool hover = r.Contains(e.mousePosition);
                if (hover && moved && e.type == EventType.Repaint) sel = i;
                bool on = i == sel;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 60 + i);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
                float cy = Mathf.Round(r.center.y);
                PixelUi.IconCentered(RowIcons[i], r.x + 15, cy, brightness: on ? 1f : 0.8f);
                PixelUi.Fill(new Rect(r.x + 29, r.y + 4, 1, RowH - 8), PixelUi.Ink); // carved divider after the icon
                switch (row)
                {
                    case Row.Music: case Row.Sfx: DrawSlider(r, row, on, e, press, drag); break;
                    case Row.Display: DrawPair(r, row, "opt_full", "opt_window", Full, e, press); break;
                    case Row.Shake: DrawPair(r, row, "opt_shake", "opt_still", S.cameraShake, e, press); break;
                    case Row.Controls: DrawPair(r, row, "ctl_hk", "ctl_wasd", Classic, e, press); break;
                    case Row.Language:
                        DrawArrows(r, row, e, press);
                        PixelUi.TextCentered(Mathf.Round((r.x + 37 + ArrowRight(r)) / 2f), r.y + 6, Loc.NativeName(Loc.Language), on ? PixelUi.AmberLight : PixelUi.Bone);
                        if (press && hover && !clickRow.HasValue) { clickRow = row; clickSet = -1; clickStep = 0; clickToggle = true; e.Use(); }
                        break;
                    case Row.Back:
                        PixelUi.Text(r.x + 36, r.y + 6, Loc.T("ui.options.back"), on ? PixelUi.AmberLight : PixelUi.Bone);
                        if (press && hover) { clickRow = row; clickSet = -1; clickStep = 0; clickToggle = true; e.Use(); }
                        break;
                }
                if (press && hover && e.type != EventType.Used) { clickRow = row; clickSet = -1; clickStep = 0; clickToggle = false; e.Use(); }
            }
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;

            // The chosen row's name and value; under -nucleoMute a reminder that the flag silences everything.
            float dy = iy + RowCount * (RowH + RowGap) + 2;
            PixelUi.TextCentered(px + pw / 2f, dy, Describe(Selected), PixelUi.AmberLight);
            if (NucleoAudio.Muted && (Selected == Row.Music || Selected == Row.Sfx))
                PixelUi.TextCentered(px + pw / 2f, dy + 13, Loc.T("ui.options.muted"), PixelUi.Dim);
            PixelUi.TextCentered(W / 2f, py + ph + 10, ControlKeys.T("ui.options.controls"), PixelUi.Dim);
            PixelUi.End();
        }

        // The ten gems of a volume slider between two arrows, the percentage at the right.
        void DrawSlider(Rect r, Row row, bool on, Event e, bool press, bool drag)
        {
            int value = row == Row.Music ? S.music : S.sfx;
            float cy = Mathf.Round(r.center.y), x0 = r.x + Pip0;
            DrawArrows(r, row, e, press);
            for (int k = 0; k < GameSettings.Steps; k++)
                PixelUi.Icon(k < value ? "opt_gem_on" : "opt_gem_off", x0 + k * PipPitch, cy - 5); // integer x: even gaps
            bool muted = NucleoAudio.Muted;
            PixelUi.TextRight(r.xMax - 8, r.y + 6, GameSettings.Percent(value) + " %", muted ? PixelUi.Dim : on ? PixelUi.Amber : PixelUi.Bone);
            // A press or a drag on the gems sets the value under the pointer (left of the first gem: silence).
            var hit = new Rect(x0 - 4, r.y, GameSettings.Steps * PipPitch + 4, r.height);
            if ((press || drag) && hit.Contains(e.mousePosition))
            {
                int v = Mathf.Clamp(Mathf.FloorToInt((e.mousePosition.x - x0) / PipPitch) + 1, 0, GameSettings.Steps);
                if (e.mousePosition.x < x0) v = 0;
                clickRow = row; clickSet = v; clickStep = 0; clickToggle = false; e.Use();
            }
        }

        // The step arrows of a slider or the language: a click steps the value.
        void DrawArrows(Rect r, Row row, Event e, bool press)
        {
            float cy = Mathf.Round(r.center.y);
            float lx = r.x + 37, rx = ArrowRight(r);
            PixelUi.IconCentered("opt_left", lx, cy);
            PixelUi.IconCentered("opt_right", rx, cy);
            if (!press) return;
            if (new Rect(lx - 5, r.y, 10, r.height).Contains(e.mousePosition)) { clickRow = row; clickSet = -1; clickStep = -1; clickToggle = false; e.Use(); }
            else if (new Rect(rx - 5, r.y, 10, r.height).Contains(e.mousePosition)) { clickRow = row; clickSet = -1; clickStep = 1; clickToggle = false; e.Use(); }
        }

        static float ArrowRight(Rect r) => r.x + Pip0 + GameSettings.Steps * PipPitch + 5;

        // Two icon tiles (display mode, camera shake); the one in force is lit, the other dimmed. A click picks one.
        void DrawPair(Rect r, Row row, string first, string second, bool firstOn, Event e, bool press)
        {
            float mid = Mathf.Round((r.x + 37 + ArrowRight(r)) / 2f); // centred under the sliders' gems
            var a = new Rect(mid - 33, r.y + 2, 30, r.height - 4);
            var b = new Rect(mid + 3, r.y + 2, 30, r.height - 4);
            PixelUi.Tile(a, firstOn, 70 + (int)row);
            PixelUi.Tile(b, !firstOn, 72 + (int)row);
            PixelUi.IconCentered(first, a.center.x, a.center.y, brightness: firstOn ? 1f : 0.5f);
            PixelUi.IconCentered(second, b.center.x, b.center.y, brightness: firstOn ? 0.5f : 1f);
            if (!press) return;
            if (a.Contains(e.mousePosition)) { Pick(row, true, e); }
            else if (b.Contains(e.mousePosition)) { Pick(row, false, e); }
        }

        void Pick(Row row, bool first, Event e)
        {
            // Applied at once (no value to carry): the tile is the choice.
            clickRow = null; sel = heardSel = (int)row;
            SetMode(row, first);
            e.Use();
        }
    }
}
