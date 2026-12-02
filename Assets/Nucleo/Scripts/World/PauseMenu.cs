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
            /// <summary>Open the movement prototype scene.</summary>
            Prototype,
            /// <summary>Quit the game.</summary>
            Quit,
        }

        /// <summary>Labels, in <see cref="Choice"/> order.</summary>
        public static readonly string[] Items = { "Continuar", "Volver al último guardado", "Volver al título", "Prototipo de movimiento", "Salir" };

        const string Controls = "A/D andar · Espacio saltar · J golpe · K purificar · W/S trepar · L embestida · E hablar/descansar/leer · M mapa";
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
            if (up) sel = (sel + Items.Length - 1) % Items.Length;
            if (down) sel = (sel + 1) % Items.Length;
            if (sel != heardSel) { heardSel = sel; Nucleo.Audio.NucleoAudio.Ui("ui_move"); } // keys or the mouse moved it
            if (clicked != Choice.None) { var c = clicked; clicked = Choice.None; Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); return c; }
            if (back) return Choice.Continue;
            if (go) Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
            return go ? (Choice)sel : Choice.None;
        }

        /// <summary>Draws the menu (inside OnGUI). A mouse click is remembered and returned by the next HandleInput.</summary>
        public void Draw()
        {
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = ItemW + 40, ph = 44 + Items.Length * (ItemH + ItemGap) + 10;
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 10;
            PixelUi.DrawFrame(new Rect(px, py, pw, ph), PixelUi.Frame.Panel, 3);
            PixelUi.TextCentered(px + pw / 2f, py + 10, "PAUSA", PixelUi.Amber, 2);
            // A carved line under the heading.
            PixelUi.Fill(new Rect(px + 24, py + 36, pw - 48, 1), PixelUi.Ink);
            PixelUi.Fill(new Rect(px + 24, py + 37, pw - 48, 1), PixelUi.Hex("3d3a33"));
            PixelUi.Crystal(px + pw / 2f - 3, py + 33);

            var e = Event.current;
            bool moved = lastMouse.x >= 0f && e.mousePosition != lastMouse; // the first frame only records where the mouse is
            float iy = py + 46, ix = px + 20;
            for (int i = 0; i < Items.Length; i++)
            {
                var r = new Rect(ix, iy + i * (ItemH + ItemGap), ItemW, ItemH);
                if (r.Contains(e.mousePosition))
                {
                    if (moved && e.type == EventType.Repaint) sel = i;
                    if (e.type == EventType.MouseDown && e.button == 0) { sel = i; clicked = (Choice)i; e.Use(); }
                }
                bool on = i == sel;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 20 + i);
                PixelUi.TextCentered(r.x + r.width / 2f, r.y + 4, Items[i], on ? PixelUi.AmberLight : PixelUi.Bone);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;
            PixelUi.TextCentered(W / 2f, py + ph + 10, Controls, PixelUi.Dim);
            PixelUi.End();
        }
    }
}
