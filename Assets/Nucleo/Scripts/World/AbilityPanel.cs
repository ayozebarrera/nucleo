using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The "new power" moment (design/progresion-y-mapa.md, "Poderes: reliquia y explicación"). The game is paused while it
    /// is open (<see cref="ZoneGame"/> sets the time scale to 0 and locks the golem). First a short flourish: a flash and a
    /// ring of light bursting out of the relic; then a carved stone panel in the kit's composition (PauseMenu is the
    /// reference): "NUEVO PODER" heading, the ability's name on a lit slab, what it does, the control with its key in amber,
    /// and "Pulsa E para continuar" in Dim under the panel. E / Space / J / Enter or the pad's south button close it; presses
    /// in the first <see cref="InputDelay"/> seconds after the panel shows are ignored, so a held button never skips it.
    /// Runs on its own clock (the world is frozen).
    /// </summary>
    public sealed class AbilityPanel
    {
        /// <summary>Seconds of the flourish before the panel shows.</summary>
        public const float FlourishSeconds = 0.35f;
        /// <summary>Seconds after the panel shows during which presses are ignored.</summary>
        public const float InputDelay = 0.4f;
        const int PanelW = 300;

        /// <summary>True while the panel (or its flourish) is on screen.</summary>
        public bool Open { get; private set; }
        /// <summary>The ability being explained.</summary>
        public AbilityDef Ability { get; private set; }
        /// <summary>Unattended runs (captures, pilots): close by itself after this many seconds (&lt;= 0: never).</summary>
        public float AutoClose = -1f;

        float t;
        Vector2 burst; // game pixels

        /// <summary>Opens the panel for <paramref name="def"/>; the flourish bursts from <paramref name="burstAt"/> (game
        /// pixels; the screen centre when null).</summary>
        public void Show(AbilityDef def, Vector2? burstAt)
        {
            Ability = def; Open = true; t = 0f;
            burst = burstAt ?? new Vector2(PixelUi.Width / 2f, PixelUi.Height / 2f);
        }

        /// <summary>True once presses close the panel.</summary>
        public bool AcceptsInput => t >= FlourishSeconds + InputDelay;

        /// <summary>Advances the panel's clock by <paramref name="dt"/> (unscaled) and reads the close buttons. Returns
        /// true on the frame it closes.</summary>
        public bool Tick(float dt)
        {
            if (!Open) return false;
            t += dt;
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool go = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || ControlKeys.ConfirmKey
                                      || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                      || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if ((go && AcceptsInput) || (AutoClose > 0f && t >= AutoClose)) { Open = false; Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); return true; }

            return false;
        }

        /// <summary>Draws the flourish and the panel (inside OnGUI).</summary>
        public void Draw()
        {
            if (!Open || Ability == null) return;
            float k = Mathf.Clamp01(t / FlourishSeconds);
            // The world stays visible behind, darkened (rule 6 of design/arte/ui-estilo.md).
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.62f * k));
            PixelUi.Begin();
            Flourish();
            if (t >= FlourishSeconds * 0.7f) Panel(Mathf.Clamp01((t - FlourishSeconds * 0.7f) / 0.15f));
            PixelUi.End();
        }

        // A flash of the planet's light and a ring of pixel sparks bursting out of the relic.
        void Flourish()
        {
            float W = PixelUi.Width, H = PixelUi.Height;
            float f = 1f - Mathf.Clamp01(t / 0.3f);
            if (f > 0f) { var c = PixelUi.AmberLight; c.a = 0.45f * f * f; PixelUi.Fill(new Rect(0, 0, W, H), c); }
            float k = Mathf.Clamp01(t / 0.6f);
            if (k >= 1f) return;
            float r = 6f + 90f * (1f - (1f - k) * (1f - k)), a = 1f - k;
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float ang = i * Mathf.PI * 2f / n;
                var c = i % 2 == 0 ? PixelUi.AmberLight : PixelUi.Teal; c.a = a;
                float x = burst.x + Mathf.Cos(ang) * r, y = burst.y + Mathf.Sin(ang) * r;
                PixelUi.Fill(new Rect(Mathf.Round(x) - 1, Mathf.Round(y) - 1, 2, 2), c);
                var c2 = PixelUi.Amber; c2.a = a * 0.7f;
                PixelUi.Fill(new Rect(Mathf.Round(burst.x + Mathf.Cos(ang) * r * 0.6f), Mathf.Round(burst.y + Mathf.Sin(ang) * r * 0.6f), 1, 1), c2);
            }
            PixelUi.Crystal(Mathf.Round(burst.x) - 3, Mathf.Round(burst.y) - 3, false, a);
        }

        void Panel(float alpha)
        {
            float W = PixelUi.Width, H = PixelUi.Height;
            var d = Ability;
            int textW = PanelW - 48;
            var lines = PixelUi.Wrap(d.description ?? "", textW);
            int descH = lines.Count * (PixelUi.LineHeight + 2);
            int ph = 42 + 8 + 18 + 10 + descH + 12 + 17 + 14;
            float px = Mathf.Round((W - PanelW) / 2f), py = Mathf.Round((H - ph) / 2f) - 10;
            var panel = new Rect(px, py, PanelW, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 61, alpha);
            float y = PixelUi.PanelHeading(panel, Loc.T("ui.ability.heading")) + 8;
            // The name on a lit slab with the crystal cursor, like a chosen option.
            int nw = PixelUi.Measure(d.name) + 40;
            var slab = new Rect(Mathf.Round(px + (PanelW - nw) / 2f), y, nw, 18);
            PixelUi.DrawFrame(slab, PixelUi.Frame.SlabLit, 62, alpha);
            PixelUi.TextCentered(slab.x + slab.width / 2f, slab.y + 4, d.name, PixelUi.AmberLight);
            PixelUi.Cursor(slab.x - 3, slab.center.y);
            y += 18 + 10;
            PixelUi.TextWrapped(new Rect(px + 24, y, textW, descH), d.description ?? "", PixelUi.Bone, 1, center: true, lineGap: 2);
            y += descH + 12;
            ControlLine(px + PanelW / 2f, y);
            // Help under the panel, in Dim.
            if (AcceptsInput) PixelUi.TextCentered(W / 2f, py + ph + 10, Loc.T("ui.ability.continue", ControlKeys.ConfirmLabel), PixelUi.Dim);
        }

        // "[K] mantén y suelta": the key on a small plaque, amber; then what to do, in Bone. Passive powers: only the text.
        void ControlLine(float cx, float y)
        {
            var d = Ability;
            string key = ControlKeys.Text(DeviceGiantInput.UsingGamepad ? d.controlPad : d.control); // "{charge}" → the bound key
            string act = d.action ?? "";
            int sp = PixelUi.Measure("a a") - PixelUi.Measure("aa");
            if (string.IsNullOrEmpty(key)) { PixelUi.TextCentered(cx, y + 3, act, PixelUi.Bone); return; }
            int kw = PixelUi.Measure(key) + 12, aw = PixelUi.Measure(act);
            float total = kw + sp * 2 + aw, x = Mathf.Round(cx - total / 2f);
            PixelUi.DrawFrame(new Rect(x, y, kw, 17), PixelUi.Frame.Plaque, 63);
            PixelUi.Text(x + 6, y + 3, key, PixelUi.AmberLight);
            PixelUi.Text(x + kw + sp * 2, y + 3, act, PixelUi.Bone);
        }
    }
}
