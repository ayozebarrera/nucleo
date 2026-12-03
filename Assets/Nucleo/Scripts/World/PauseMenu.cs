using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The pause menu (Esc / Start): a carved stone panel with the options as stone slabs; the chosen one lights its
    /// cracks and carries the crystal cursor. W/S or arrows or the d-pad choose, J / Enter / Space / A confirm, B closes,
    /// and the mouse can point and click. It only reports the choice; <see cref="ZoneGame"/> acts on it.
    /// </summary>
    public sealed class PauseMenu
    {
        /// <summary>What the player can pick.</summary>
        public enum Choice
        {
            /// <summary>Nothing this frame.</summary>
            None = -1,
            /// <summary>Close the menu.</summary>
            Continue,
            /// <summary>Back to the last save stone.</summary>
            LastSave,
            /// <summary>Back to the title.</summary>
            Title,
            /// <summary>Switch the language (handled by the menu itself; never returned).</summary>
            Language,
            /// <summary>Open the movement prototype scene.</summary>
            Prototype,
            /// <summary>Quit the game.</summary>
            Quit,
        }

        /// <summary>Labels, in <see cref="Choice"/> order, in the current language.</summary>
        public static string[] Items => new[]
        {
            Loc.T("ui.pause.resume"), Loc.T("ui.pause.last_save"), Loc.T("ui.pause.title_screen"),
            Loc.T("ui.pause.language", Loc.NativeName(Loc.Language)), Loc.T("ui.pause.prototype"), Loc.T("ui.pause.quit"),
        };
        const int ItemCount = 6;
        const int ItemW = 168, ItemH = 18, ItemGap = 4;

        int sel;
        Choice clicked = Choice.None;
        Vector2 lastMouse = new(-1f, -1f);

        /// <summary>Selects the first item (call when the menu opens).</summary>
        public void Reset() { sel = 0; heardSel = 0; clicked = Choice.None; lastMouse = new Vector2(-1f, -1f); }
        int heardSel;


        /// <summary>Reads keyboard / gamepad (and a click from the last draw); returns the confirmed choice or None.</summary>
        public Choice HandleInput()
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool go = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool back = pad != null && pad.buttonEast.wasPressedThisFrame;
            if (up) sel = (sel + ItemCount - 1) % ItemCount;
            if (down) sel = (sel + 1) % ItemCount;
            bool left = (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame);
            if (sel == (int)Choice.Language && (left || right)) { Loc.Cycle(left ? -1 : 1); Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
            if (sel != heardSel) { heardSel = sel; Nucleo.Audio.NucleoAudio.Ui("ui_move"); } // keys or the mouse moved it
            if (clicked != Choice.None) { var c = clicked; clicked = Choice.None; Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); return Act(c); }
            if (back) return Choice.Continue;
            if (go) Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
            return go ? Act((Choice)sel) : Choice.None;
        }

        // The language item acts in place: the menu stays open in the new language.
        static Choice Act(Choice c) { if (c != Choice.Language) return c; Loc.Cycle(); return Choice.None; }

        /// <summary>Draws the menu (inside OnGUI). A mouse click is remembered and returned by the next HandleInput.</summary>
        public void Draw()
        {
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            var items = Items;
            int pw = ItemW + 40, ph = 44 + items.Length * (ItemH + ItemGap) + 10;
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 10;
            PixelUi.DrawFrame(new Rect(px, py, pw, ph), PixelUi.Frame.Panel, 3);
            PixelUi.TextCentered(px + pw / 2f, py + 10, Loc.T("ui.pause.title"), PixelUi.Amber, 2);
            // A carved line under the heading.
            PixelUi.Fill(new Rect(px + 24, py + 36, pw - 48, 1), PixelUi.Ink);
            PixelUi.Fill(new Rect(px + 24, py + 37, pw - 48, 1), PixelUi.Hex("3d3a33"));
            PixelUi.Crystal(px + pw / 2f - 3, py + 33);

            var e = Event.current;
            bool moved = lastMouse.x >= 0f && e.mousePosition != lastMouse; // the first frame only records where the mouse is
            float iy = py + 46, ix = px + 20;
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rect(ix, iy + i * (ItemH + ItemGap), ItemW, ItemH);
                if (r.Contains(e.mousePosition))
                {
                    if (moved && e.type == EventType.Repaint) sel = i;
                    if (e.type == EventType.MouseDown && e.button == 0) { sel = i; clicked = (Choice)i; e.Use(); }
                }
                bool on = i == sel;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 20 + i);
                PixelUi.TextCentered(r.x + r.width / 2f, r.y + 4, items[i], on ? PixelUi.AmberLight : PixelUi.Bone);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;
            PixelUi.TextCentered(W / 2f, py + ph + 10, Loc.T("ui.pause.controls"), PixelUi.Dim);
            PixelUi.End();
        }
    }
}
