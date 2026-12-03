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
    /// list with prices, and a plaque with the chosen item's text. W/S or the pad choose, J/Enter/pad west buys,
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
            bool act = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool close = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                || (Time.frameCount > shownFrame + 1 && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)));
            if (n > 0)
            {
                if (up) sel = (sel + n - 1) % n;
                if (down) sel = (sel + 1) % n;
                if (up || down) { Nucleo.Audio.NucleoAudio.Ui("ui_move"); note = null; }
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
                ShopResult.Ok => Shop.IsCoreItem(item.kind) ? "Lo engarza en tu cuerpo." : "Hecho. Es tuyo.",
                ShopResult.TooPoor => "Te falta ámbar.",
                ShopResult.NoCore => "Hace falta un núcleo de guardián.",
                ShopResult.SoldOut => "No le queda.",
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

        static string Name(ShopItemDef i, VetaCatalog vetas) => i.kind == Shop.Veta ? vetas?.Find(i.veta)?.name ?? i.veta : i.name;
        static string Desc(ShopItemDef i, VetaCatalog vetas) => i.kind == Shop.Veta ? vetas?.Find(i.veta)?.desc ?? "" : i.desc;

        /// <summary>Draws the screen (inside OnGUI), on the <see cref="PixelUi"/> kit.</summary>
        public void Draw(Shop shop, VetaCatalog vetas, GameState state)
        {
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.4f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = PanelW, ph = Mathf.Min(PanelMaxH, Mathf.RoundToInt(H) - 40);
            float px = Mathf.Round(W - pw - 20), py = Mathf.Round((H - ph) / 2f) - 8;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 11);
            float y = PixelUi.PanelHeading(panel, "EL TALLER");
            float ix = px + 24, iw = pw - 48;

            // What the golem carries: amber and guardians' cores.
            float gy = y + 5;
            var ds = PixelUi.AmberDropSize;
            PixelUi.AmberDrop(ix, gy);
            PixelUi.Text(ix + ds.x + 4, gy + 1, state.amber.ToString(CultureInfo.InvariantCulture), PixelUi.Bone);
            string cores = $"Núcleos de guardián {state.guardianCores}";
            float cw = PixelUi.CrystalSize + 4 + PixelUi.Measure(cores);
            PixelUi.Crystal(ix + iw - cw, gy + 2, state.guardianCores <= 0);
            PixelUi.Text(ix + iw - cw + PixelUi.CrystalSize + 4, gy + 1, cores, state.guardianCores > 0 ? PixelUi.Bone : PixelUi.Dim);

            var list = shop.Visible(state);
            float listTop = gy + 20, plaqueTop = py + ph - PlaqueH - 12;
            int visible = Mathf.Max(1, Mathf.FloorToInt((plaqueTop - 10 - listTop) / (RowH + RowGap)));
            int cur = Mathf.Clamp(sel, 0, Mathf.Max(0, list.Count - 1));
            int first = Mathf.Clamp(cur - visible / 2, 0, Mathf.Max(0, list.Count - visible));
            if (list.Count == 0) PixelUi.TextWrapped(new Rect(ix, listTop + 4, iw, 40), "Aún no tiene nada para ti.", PixelUi.Dim);
            for (int i = first; i < list.Count && i < first + visible; i++)
            {
                var it = list[i];
                bool chosen = i == cur, sold = shop.SoldOut(state, it);
                var r = new Rect(ix, listTop + (i - first) * (RowH + RowGap), iw, RowH);
                PixelUi.DrawFrame(r, chosen ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 60 + i);
                string label = Name(it, vetas);
                if (Shop.IsCoreItem(it.kind)) label += $"  {Shop.Level(state, it.kind)}/{shop.MaxLevel(it.kind)}";
                bool afford = !sold && shop.CanBuy(state, it) == ShopResult.Ok;
                PixelUi.Text(r.x + 8, r.y + 4, label, chosen ? PixelUi.AmberLight : sold ? PixelUi.Dim : PixelUi.Bone);
                float right = r.xMax - 11; // clear of the slab's carved end
                if (sold) PixelUi.TextRight(right, r.y + 4, "agotado", PixelUi.Dim);
                else if (Shop.IsCoreItem(it.kind))
                {
                    string p = "1";
                    PixelUi.TextRight(right, r.y + 4, p, afford ? PixelUi.Bone : PixelUi.Dim);
                    PixelUi.Crystal(right - PixelUi.Measure(p) - 3 - PixelUi.CrystalSize, r.y + 5, !afford);
                }
                else
                {
                    string p = shop.Price(state, it).ToString(CultureInfo.InvariantCulture);
                    PixelUi.TextRight(right, r.y + 4, p, afford ? PixelUi.Bone : PixelUi.Dim);
                    PixelUi.AmberDrop(right - PixelUi.Measure(p) - 3 - ds.x, r.y + Mathf.Floor((RowH - ds.y) / 2f), !afford);
                }
                if (chosen) PixelUi.Cursor(r.x - 3, r.center.y);
            }
            float arrowX = px + pw / 2f - 3;
            if (first > 0) PixelUi.ArrowUp(arrowX, listTop - 7);
            if (first + visible < list.Count) PixelUi.ArrowDown(arrowX, listTop + visible * (RowH + RowGap) - 1);

            // The chosen item on a plaque: its name, what it does, and the answer to the last purchase.
            if (list.Count > 0)
            {
                var it = list[cur];
                string desc = Desc(it, vetas);
                bool showNote = !string.IsNullOrEmpty(note) && Time.unscaledTime - noteT < 2.5f;
                int lines = Mathf.Clamp(PixelUi.Wrap(desc, (int)iw - 16).Count, 1, 3);
                int h = 21 + lines * (PixelUi.LineHeight + 1) + 2 + (showNote ? PixelUi.LineHeight + 3 : 0);
                var plaque = new Rect(ix, plaqueTop + PlaqueH - h, iw, h);
                PixelUi.DrawFrame(plaque, PixelUi.Frame.Plaque, 5);
                PixelUi.Text(plaque.x + 8, plaque.y + 5, Name(it, vetas), PixelUi.Amber);
                PixelUi.TextWrapped(new Rect(plaque.x + 8, plaque.y + 19, plaque.width - 16, lines * (PixelUi.LineHeight + 1) + 2), desc, PixelUi.Bone);
                if (showNote) PixelUi.Text(plaque.x + 8, plaque.yMax - PixelUi.LineHeight - 5, note, noteGood ? PixelUi.Teal : PixelUi.Dim);
            }
            PixelUi.TextCentered(px + pw / 2f, py + ph + 6, Controls, PixelUi.Dim);
            PixelUi.End();
        }

        const string Controls = "W/S elegir · J comprar · Esc o Espacio cerrar";
        const int PanelW = 300, PanelMaxH = 320, RowH = 18, RowGap = 2, PlaqueH = 74;
    }
}
