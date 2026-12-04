using Nucleo.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The altar screen (design/sistemas/vetas.md §3.6): opened by pressing up again while resting. Left: the curled
    /// giant's cracks, lit by the vetas set in them; right: the vetas found, with cost and effect. Up/down choose,
    /// punch sets or removes, jump closes. Nothing explains a refusal: the free cracks just flicker.
    /// </summary>
    public sealed class VetaScreen
    {
        /// <summary>True while the screen is shown.</summary>
        public bool Open { get; private set; }

        int sel;
        float refusedT = -10f;

        /// <summary>True while resting at a connected root altar with somewhere to go: Q / LB / RB open the root
        /// network (<see cref="RootScreen"/>).</summary>
        public bool RootsOffered;
        /// <summary>Set on the frame the screen closed to open the root network instead.</summary>
        public bool WantsRoots { get; private set; }

        /// <summary>Shows the screen.</summary>
        public void Show() { Open = true; WantsRoots = false; sel = 0; shownFrame = Time.frameCount; Nucleo.Audio.NucleoAudio.Ui("ui_open"); }
        int shownFrame = -10;

        /// <summary>Reads input; returns true on the frame the screen closes.</summary>
        public bool HandleInput(VetaLoadout loadout, GameState state)
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            int n = state.ownedVetas.Count;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool act = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool close = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
                || (Time.frameCount > shownFrame + 1 && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))); // interact opened it, interact closes it
            if (n > 0)
            {
                if (up) sel = (sel + n - 1) % n;
                if (down) sel = (sel + 1) % n;
                if (up || down) Nucleo.Audio.NucleoAudio.Ui("ui_move");
                if (act)
                {
                    string id = state.ownedVetas[sel];
                    var r = loadout.IsEquipped(id) ? loadout.Unequip(id, true) : loadout.Equip(id, true);
                    if (r != VetaResult.Ok) { refusedT = Time.unscaledTime; Nucleo.Audio.NucleoAudio.Ui("resist", 0.5f); }
                    else Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
                }
            }
            if (RootsOffered && Time.frameCount > shownFrame + 1 && ((kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))))
            { Open = false; WantsRoots = true; Nucleo.Audio.NucleoAudio.Ui("ui_move"); return true; }
            if (close) { Open = false; Nucleo.Audio.NucleoAudio.Ui("ui_move"); return true; }

            return false;
        }

        /// <summary>Draws the screen (inside OnGUI), on the <see cref="PixelUi"/> kit.</summary>
        public void Draw(VetaLoadout loadout, VetaCatalog catalog, GameState state, string altarName)
        {
            // The world stays visible on the left, darkened: the curled giant glowing in its altar is the picture.
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.4f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = PanelW, ph = Mathf.Min(PanelMaxH, Mathf.RoundToInt(H) - 40);
            float px = Mathf.Round(W - pw - 20), py = Mathf.Round((H - ph) / 2f) - 8;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 7);
            float y = PixelUi.PanelHeading(panel, (altarName ?? "").ToUpperInvariant());

            // Cracks: filled ones glow amber, free ones are dark sockets; they flicker when something did not fit.
            int slots = loadout.Slots, used = loadout.UsedSlots;
            bool flicker = Time.unscaledTime - refusedT < 0.5f && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f;
            float gy = y + 5, ix = px + 24, iw = pw - 48;
            string cracks = Loc.T("vetas.cracks");
            PixelUi.Text(ix, gy, cracks, PixelUi.Bone);
            float sx = ix + PixelUi.Measure(cracks) + 10;
            for (int i = 0; i < slots; i++)
                PixelUi.Slot(sx + i * (PixelUi.SlotSize + 4), gy + 1,
                    i < used ? PixelUi.SlotLook.Filled : flicker ? PixelUi.SlotLook.Flash : PixelUi.SlotLook.Empty);

            // The list: one slab per veta found, the chosen one lit with the crystal cursor. Long lists scroll.
            var owned = state.ownedVetas;
            float listTop = gy + 20, plaqueTop = py + ph - PlaqueH - 12;
            int visible = Mathf.Max(1, Mathf.FloorToInt((plaqueTop - 10 - listTop) / (RowH + RowGap)));
            int cur = Mathf.Clamp(sel, 0, Mathf.Max(0, owned.Count - 1));
            int first = Mathf.Clamp(cur - visible / 2, 0, Mathf.Max(0, owned.Count - visible));
            if (owned.Count == 0)
                PixelUi.TextWrapped(new Rect(ix, listTop + 4, iw, 40), Loc.T("vetas.none"), PixelUi.Dim);
            string onText = Loc.T("vetas.on");
            int puestaW = PixelUi.Measure(onText);
            for (int i = first; i < owned.Count && i < first + visible; i++)
            {
                var v = catalog.Find(owned[i]);
                if (v == null) continue;
                bool on = loadout.IsEquipped(v.id), fits = on || loadout.CanEquip(v.id, true) == VetaResult.Ok, chosen = i == cur;
                var r = new Rect(ix, listTop + (i - first) * (RowH + RowGap), iw, RowH);
                PixelUi.DrawFrame(r, chosen ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 40 + i);
                // Its rune stone, then its name.
                PixelUi.Icon("veta_" + v.id, r.x + 4, r.y + 2, false, 1f, fits ? 1f : 0.55f);
                PixelUi.Text(r.x + 25, r.y + 5, Loc.Or("veta." + v.id + ".name", v.name), chosen ? PixelUi.AmberLight : fits ? PixelUi.Bone : PixelUi.Dim);
                float right = r.xMax - 8;
                if (on) PixelUi.TextRight(right, r.y + 5, onText, PixelUi.Teal);
                float pipX = right - puestaW - 8 - v.cost * (PixelUi.PipSize + 2) + 2;
                for (int k = 0; k < v.cost; k++) PixelUi.Pip(pipX + k * (PixelUi.PipSize + 2), r.y + 8, on);
                if (chosen) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            float arrowX = px + pw / 2f - 3;
            if (first > 0) PixelUi.ArrowUp(arrowX, listTop - 7);
            if (first + visible < owned.Count) PixelUi.ArrowDown(arrowX, listTop + visible * (RowH + RowGap) - 1);

            // The chosen veta, on a plaque: its name and what it does.
            if (owned.Count > 0)
            {
                var v = catalog.Find(owned[cur]);
                if (v != null)
                {
                    // Sized to the text, sitting on the panel's floor (the list keeps its room for the tallest one).
                    string vName = Loc.Or("veta." + v.id + ".name", v.name), vDesc = Loc.Or("veta." + v.id + ".desc", v.desc);
                    int lines = Mathf.Clamp(PixelUi.Wrap(vDesc, (int)iw - 16).Count, 1, 3);
                    int h = 21 + lines * (PixelUi.LineHeight + 1) + 2;
                    var plaque = new Rect(ix, plaqueTop + PlaqueH - h, iw, h);
                    PixelUi.DrawFrame(plaque, PixelUi.Frame.Plaque, 3);
                    PixelUi.Text(plaque.x + 8, plaque.y + 5, vName, PixelUi.Amber);
                    PixelUi.TextWrapped(new Rect(plaque.x + 8, plaque.y + 19, plaque.width - 16, h - 20), vDesc, PixelUi.Bone);
                }
            }
            PixelUi.TextCentered(px + pw / 2f, py + ph + 6, Loc.T(RootsOffered ? "vetas.controls_roots" : "vetas.controls"), PixelUi.Dim);
            PixelUi.End();
        }

        const int PanelW = 300, PanelMaxH = 320, RowH = 20, RowGap = 2, PlaqueH = 62;
    }
}
