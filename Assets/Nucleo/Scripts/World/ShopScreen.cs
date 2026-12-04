using System.Collections.Generic;
using System.Globalization;
using Nucleo.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The friend's workshop (design/sistemas/economia-y-mejoras.md § 3 and § 11.3): opened when a conversation with him
    /// ends with nothing new to tell. A panel on the right (the camp and the friend stay visible on the left, darkened),
    /// on the <see cref="PixelUi"/> kit like the altar screen: what the golem carries (amber, núcleos de guardián), the
    /// items as icon tiles with their price, and a plaque with the chosen item's text. Arrows / WASD or the pad choose, J/Enter/pad west buys,
    /// Esc/Space/E/pad south or east closes. Rules in <see cref="Shop"/>; this only shows them and reads input.
    /// </summary>
    public sealed class ShopScreen
    {
        /// <summary>True while the screen is shown.</summary>
        public bool Open { get; private set; }

        /// <summary>A purchase went through (the caller saves, heals on a new heart, refreshes the loadout).</summary>
        public System.Action<ShopItemDef, HeartStoneResult> Bought;

        int sel, shownFrame = -10;
        float noteT = -10f; string note; bool noteGood;

        /// <summary>Index of the chosen row.</summary>
        public int Selected => sel;

        /// <summary>Shows the screen with the first row chosen.</summary>
        public void Show() { Open = true; sel = 0; note = null; shownFrame = Time.frameCount; Nucleo.Audio.NucleoAudio.Ui("ui_open"); }

        /// <summary>Closes it.</summary>
        public void Close() { if (!Open) return; Open = false; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }

        /// <summary>Chooses a row (captures).</summary>
        public void Select(int i) => sel = Mathf.Max(0, i);

        /// <summary>Reads input; returns true on the frame the screen closes.</summary>
        public bool HandleInput(Shop shop, GameState state)
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            int n = shop.Visible(state).Count;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame));
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame));
            bool left = (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame));
            bool right = (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || (pad != null && (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame));
            bool act = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool close = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                || (Time.frameCount > shownFrame + 1 && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)));
            if (n > 0)
            {
                int next = Inventory.GridMove(sel, n, Cols, (right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
                if (next != sel) { sel = next; Nucleo.Audio.NucleoAudio.Ui("ui_move"); note = null; }
                if (act && Time.frameCount > shownFrame + 1) BuySelected(shop, state);
            }
            if (close) { Close(); return true; }
            return false;
        }

        /// <summary>Buys the chosen row (input, or a capture's scripted purchase).</summary>
        public ShopResult BuySelected(Shop shop, GameState state)
        {
            var list = shop.Visible(state);
            if (list.Count == 0) return ShopResult.Hidden;
            var item = list[Mathf.Clamp(sel, 0, list.Count - 1)];
            var r = shop.Buy(state, item, out var heart);
            noteT = Time.unscaledTime; noteGood = r == ShopResult.Ok;
            note = r switch
            {
                ShopResult.Ok => Loc.T(Shop.IsCoreItem(item.kind) ? "shop.note.ok_core" : "shop.note.ok"),
                ShopResult.TooPoor => Loc.T("shop.note.poor"),
                ShopResult.NoCore => Loc.T("shop.note.no_core"),
                ShopResult.SoldOut => Loc.T("shop.note.sold_out"),
                _ => null,
            };
            if (r == ShopResult.Ok)
            {
                Nucleo.Audio.NucleoAudio.Ui(shop.Config.buySound);
                Bought?.Invoke(item, heart);
            }
            else Nucleo.Audio.NucleoAudio.Ui(shop.Config.refuseSound, 0.5f);
            Debug.Log($"[Shop] {item.id}: {r} amber={state.amber} cores={state.guardianCores}");
            return r;
        }

        // Names and texts: the loc tables (veta.<id>.*, shop.item.<id>.*), else what the data file says.
        static string Name(ShopItemDef i, VetaCatalog vetas) => i.kind == Shop.Veta ? Loc.Or("veta." + i.veta + ".name", vetas?.Find(i.veta)?.name ?? i.veta) : Loc.Or("shop.item." + i.id + ".name", i.name);
        static string Desc(ShopItemDef i, VetaCatalog vetas) => i.kind == Shop.Veta ? Loc.Or("veta." + i.veta + ".desc", vetas?.Find(i.veta)?.desc ?? "") : Loc.Or("shop.item." + i.id + ".desc", i.desc);

        /// <summary>The sprite that stands for a shop item.</summary>
        public static string IconOf(ShopItemDef i) => i.kind switch
        {
            Shop.Veta => "veta_" + i.veta, Shop.Crack => "crack_slot", Shop.HeartStone => "heart_stone",
            Shop.Knuckles => "knuckles", Shop.Carapace => "carapace", _ => "crack_slot",
        };

        /// <summary>Draws the screen (inside OnGUI), on the <see cref="PixelUi"/> kit: what the golem carries, one
        /// icon tile per item with its price under it, and the chosen item's name and text on a plaque.</summary>
        public void Draw(Shop shop, VetaCatalog vetas, GameState state)
        {
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.4f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = PanelW, ph = Mathf.Min(PanelMaxH, Mathf.RoundToInt(H) - 40);
            float px = Mathf.Round(W - pw - 20), py = Mathf.Round((H - ph) / 2f) - 8;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 11);
            float y = PixelUi.PanelHeading(panel, Loc.T("shop.title"));
            float ix = px + 24, iw = pw - 48, cx = px + pw / 2f;

            // What the golem carries: the amber and the guardians' cores, each beside its picture.
            float gy = y + 2;
            var ap = PixelUi.IconSize("amber_pile"); var cp = PixelUi.IconSize("core_guardian");
            PixelUi.Icon("amber_pile", ix, gy);
            PixelUi.Text(ix + ap.x + 5, gy + 3, state.amber.ToString(CultureInfo.InvariantCulture), PixelUi.AmberLight);
            string cores = "× " + state.guardianCores.ToString(CultureInfo.InvariantCulture);
            PixelUi.TextRight(ix + iw, gy + 3, cores, state.guardianCores > 0 ? PixelUi.Bone : PixelUi.Dim);
            PixelUi.Icon("core_guardian", ix + iw - PixelUi.Measure(cores) - 5 - cp.x, gy, state.guardianCores <= 0);
            PixelUi.CarvedLine(ix, gy + ap.y + 5, iw);

            var list = shop.Visible(state);
            int cur = Mathf.Clamp(sel, 0, Mathf.Max(0, list.Count - 1));
            float gridTop = gy + ap.y + 14, plaqueTop = py + ph - PlaqueH - 12;
            if (list.Count == 0) PixelUi.TextWrapped(new Rect(ix, gridTop + 4, iw, 40), Loc.T("shop.empty"), PixelUi.Dim);
            float gx0 = Mathf.Round(cx - (Cols * (Tile + TileGap) - TileGap) / 2f);
            var ds = PixelUi.AmberDropSize;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                bool chosen = i == cur, sold = shop.SoldOut(state, it);
                var r = new Rect(gx0 + i % Cols * (Tile + TileGap), gridTop + i / Cols * RowPitch, Tile, Tile);
                PixelUi.Tile(r, chosen, 60 + i);
                PixelUi.IconScaled(IconOf(it), r.center.x, r.center.y - (Shop.IsCoreItem(it.kind) ? 3 : 0), 2, false, sold ? 0.45f : 1f);
                if (Shop.IsCoreItem(it.kind))
                {
                    // The level reached, as pips along the tile's foot.
                    int max = shop.MaxLevel(it.kind), lvl = Shop.Level(state, it.kind), step = PixelUi.PipSize + 1;
                    float pxs = Mathf.Round(r.center.x - (max * step - 1) / 2f);
                    for (int k = 0; k < max; k++) PixelUi.Pip(pxs + k * step, r.yMax - 9, k < lvl);
                }
                bool afford = !sold && shop.CanBuy(state, it) == ShopResult.Ok;
                float py2 = r.yMax + 3;
                if (sold) PixelUi.TextCentered(r.center.x, py2, Loc.T("shop.sold_out"), PixelUi.Dim);
                else if (Shop.IsCoreItem(it.kind))
                {
                    // Paid with a guardian's core: its small crystal and the count.
                    float w = PixelUi.CrystalSize + 3 + PixelUi.Measure("1"), x0 = Mathf.Round(r.center.x - w / 2f);
                    PixelUi.Crystal(x0, py2 + 2, !afford);
                    PixelUi.Text(x0 + PixelUi.CrystalSize + 3, py2, "1", afford ? PixelUi.Bone : PixelUi.Dim);
                }
                else
                {
                    string p = shop.Price(state, it).ToString(CultureInfo.InvariantCulture);
                    float w = ds.x + 3 + PixelUi.Measure(p), x0 = Mathf.Round(r.center.x - w / 2f);
                    PixelUi.AmberDrop(x0, py2 + 1, !afford);
                    PixelUi.Text(x0 + ds.x + 3, py2, p, afford ? PixelUi.Bone : PixelUi.Dim);
                }
                if (chosen) PixelUi.TileCursor(r);
            }

            // The chosen item on a plaque: its name, what it does, and the answer to the last purchase.
            if (list.Count > 0)
            {
                var it = list[cur];
                string desc = Desc(it, vetas), name = Name(it, vetas);
                if (Shop.IsCoreItem(it.kind)) name += "  " + Shop.Level(state, it.kind).ToString(CultureInfo.InvariantCulture) + "/" + shop.MaxLevel(it.kind).ToString(CultureInfo.InvariantCulture);
                bool showNote = !string.IsNullOrEmpty(note) && Time.unscaledTime - noteT < 2.5f;
                int lines = Mathf.Clamp(PixelUi.Wrap(desc, (int)iw - 16).Count, 1, 3);
                int h = 21 + lines * (PixelUi.LineHeight + 1) + 2 + (showNote ? PixelUi.LineHeight + 3 : 0);
                var plaque = new Rect(ix, plaqueTop + PlaqueH - h, iw, h);
                PixelUi.DrawFrame(plaque, PixelUi.Frame.Plaque, 5);
                PixelUi.Text(plaque.x + 8, plaque.y + 5, name, PixelUi.Amber);
                PixelUi.TextWrapped(new Rect(plaque.x + 8, plaque.y + 19, plaque.width - 16, lines * (PixelUi.LineHeight + 1) + 2), desc, PixelUi.Bone);
                if (showNote) PixelUi.Text(plaque.x + 8, plaque.yMax - PixelUi.LineHeight - 5, note, noteGood ? PixelUi.Teal : PixelUi.Dim);
            }
            PixelUi.TextCentered(px + pw / 2f, py + ph + 6, Loc.T("shop.controls"), PixelUi.Dim);
            PixelUi.End();
        }

        const int PanelW = 300, PanelMaxH = 320, PlaqueH = 74, Cols = 4, Tile = 44, TileGap = 18, RowPitch = 68;
    }
}
