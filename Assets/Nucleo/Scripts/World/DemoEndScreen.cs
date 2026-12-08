using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The demo's closing screen (design/lanzamiento/demo.md): over the first room of the Bosque, darkened, the game's logo,
    /// "thanks for playing the demo" in amber with a carved line and a crystal, "the full game is out now on itch.io" in bone,
    /// and two stone slabs as in the pause menu (back to the title, quit). It fades in over <c>fadeSeconds</c>; the options
    /// answer once it is fully in. Drawn with the PixelUi kit only (design/arte/ui-estilo.md).
    /// </summary>
    public sealed class DemoEndScreen
    {
        /// <summary>What the player picked.</summary>
        public enum Choice
        {
            /// <summary>Nothing this frame.</summary>
            None = -1,
            /// <summary>Back to the title.</summary>
            Title,
            /// <summary>Quit the game.</summary>
            Quit,
        }

        /// <summary>The logo's ink width (grid px), as in the credits.</summary>
        public const float LogoWidth = 260f;
        const int ItemCount = 2, ItemW = 168, ItemH = 18, ItemGap = 4;

        readonly DemoConfig cfg;
        float t;
        int sel, heardSel;
        Choice clicked = Choice.None;
        Vector2 lastMouse = new(-1f, -1f);

        /// <summary>A closing screen starting its fade now.</summary>
        public DemoEndScreen(DemoConfig cfg) { this.cfg = cfg ?? new DemoConfig(); }

        /// <summary>0..1 how far the fade-in is.</summary>
        public float In => cfg.fadeSeconds <= 0f ? 1f : Mathf.Clamp01(t / cfg.fadeSeconds);

        /// <summary>Labels, in <see cref="Choice"/> order, in the current language.</summary>
        public static string[] Items => new[] { Loc.T("ui.demo.to_title"), Loc.T("ui.demo.quit") };

        /// <summary>Advances the fade and reads keyboard / gamepad (and a click from the last draw).</summary>
        public Choice Tick(float dt)
        {
            t += dt;
            if (In < 1f) { clicked = Choice.None; return Choice.None; }
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool up = ControlKeys.MenuUp || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = ControlKeys.MenuDown || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool go = (kb != null && (ControlKeys.ConfirmKey || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (up) sel = (sel + ItemCount - 1) % ItemCount;
            if (down) sel = (sel + 1) % ItemCount;
            if (sel != heardSel) { heardSel = sel; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
            if (clicked != Choice.None) { var c = clicked; clicked = Choice.None; Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); return c; }
            if (!go) return Choice.None;
            Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
            return (Choice)sel;
        }

        /// <summary>Draws the screen (inside OnGUI).</summary>
        public void Draw()
        {
            float k = In;
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, cfg.dim * k));
            PixelUi.Begin();
            PixelUi.Fade = k;
            float W = PixelUi.Width, H = PixelUi.Height;
            float logoH = Mathf.Ceil(TitleLogo.InkHeight(LogoWidth));
            float block = logoH + 14 + 24 + 10 + 14 + 22 + ItemCount * (ItemH + ItemGap);
            float top = Mathf.Round((H - block) / 2f) - 6;
            TitleLogo.Draw(Mathf.Round(W / 2f), top + logoH / 2f, LogoWidth, t, false, k); // with its dark bed: it reads over the lit forest

            float y = top + logoH + 14;
            string thanks = Loc.T("ui.demo.thanks");
            int scale = PixelUi.Measure(thanks, 2) <= W - 40 ? 2 : 1;
            PixelUi.TextOutlinedCentered(W / 2f, y, thanks, PixelUi.Amber, scale);
            y += scale == 2 ? 24 : 14;
            float lw = Mathf.Min(W - 80, PixelUi.Measure(thanks, scale) + 24);
            PixelUi.CarvedLine(Mathf.Round(W / 2f - lw / 2f), y, Mathf.Round(lw));
            PixelUi.Crystal(Mathf.Round(W / 2f) - 3, y - 3);
            y += 10;
            PixelUi.TextOutlinedCentered(W / 2f, y, Loc.T("ui.demo.out_now"), PixelUi.Bone);
            y += 14 + 22;

            var items = Items;
            var e = Event.current;
            bool live = k >= 1f;
            bool moved = live && lastMouse.x >= 0f && e.mousePosition != lastMouse;
            float ix = Mathf.Round((W - ItemW) / 2f);
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rect(ix, y + i * (ItemH + ItemGap), ItemW, ItemH);
                if (live && r.Contains(e.mousePosition))
                {
                    if (moved && e.type == EventType.Repaint) sel = i;
                    if (e.type == EventType.MouseDown && e.button == 0) { sel = i; clicked = (Choice)i; e.Use(); }
                }
                bool on = i == sel;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 40 + i);
                PixelUi.TextCentered(r.x + r.width / 2f, r.y + 4, items[i], on ? PixelUi.AmberLight : PixelUi.Bone);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            if (live && e.type == EventType.Repaint) lastMouse = e.mousePosition;
            PixelUi.TextOutlinedCentered(W / 2f, H - 14, ControlKeys.T("ui.title.menu_controls"), PixelUi.Dim);
            PixelUi.Fade = 1f;
            PixelUi.End();
        }
    }
}
