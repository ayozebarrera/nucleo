using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The notice of an achievement earned in play (design/sistemas/logros.md, design/arte/ui-estilo.md rule 8): a small
    /// stone plaque in the top-right corner, away from the life HUD (top-left), the boss bar and the prompts (bottom): the
    /// achievement's icon on a tile, "Logro conseguido" in Dim and its name in amber. It slides in from the right edge,
    /// stays and slides out (about 3 s, logros.json tuning), never takes input and never pauses the game. Several earned
    /// at once queue up, one after another; each plays the notice sound as it comes in.
    /// </summary>
    public sealed class AchievementToast
    {
        /// <summary>Tile size (game px) and the plaque's height.</summary>
        public const int TileSize = 22, PlaqueH = 32;
        /// <summary>Margin from the screen's top and right edges (game px).</summary>
        public const int Margin = 6;

        readonly Queue<AchievementDef> queue = new();
        AchievementDef shown;
        float t, seconds = 3.2f, slide = 0.3f;

        /// <summary>The achievement on screen, or null.</summary>
        public AchievementDef Shown => shown;
        /// <summary>True while a notice is on screen or waiting.</summary>
        public bool Busy => shown != null || queue.Count > 0;

        /// <summary>Queues the notice of <paramref name="a"/>.</summary>
        public void Push(AchievementDef a) { if (a != null) queue.Enqueue(a); }

        /// <summary>Advances the clock; returns the achievement whose notice just came in (play its sound), or null.</summary>
        public AchievementDef Tick(float dt, AchievementTuning tuning)
        {
            if (tuning != null) { seconds = Mathf.Max(1f, tuning.toastSeconds); slide = Mathf.Clamp(tuning.toastSlideSeconds, 0.05f, seconds * 0.4f); }
            if (shown != null) { t += dt; if (t >= seconds) shown = null; }
            if (shown != null || queue.Count == 0) return null;
            shown = queue.Dequeue(); t = 0f;
            return shown;
        }

        /// <summary>How far in the plaque is (0 out of the screen, 1 in place): eased in and out.</summary>
        public float Slide
        {
            get
            {
                if (shown == null) return 0f;
                float k = Mathf.Min(t / slide, (seconds - t) / slide);
                k = Mathf.Clamp01(k);
                return 1f - (1f - k) * (1f - k);
            }
        }

        /// <summary>Draws the notice (opens and closes its own PixelUi block).</summary>
        public void Draw()
        {
            if (shown == null) return;
            PixelUi.Begin();
            string head = Loc.T("ui.achievements.toast"), name = Loc.T(AchievementsScreen.AchievementKey(shown) + ".name"); // data texts, checked by AchievementsTests
            int textW = Mathf.Max(PixelUi.Measure(head), PixelUi.Measure(name));
            float bw = TileSize + textW + 22, bh = PlaqueH;
            float inX = PixelUi.Width - bw - Margin, outX = PixelUi.Width + 2;
            float bx = Mathf.Round(Mathf.Lerp(outX, inX, Slide)), by = Margin;
            PixelUi.DrawFrame(new Rect(bx, by, bw, bh), PixelUi.Frame.Plaque, 57);
            var tile = new Rect(bx + 5, by + 5, TileSize, TileSize);
            PixelUi.Tile(tile, true, 58);
            PixelUi.IconCentered(shown.icon, Mathf.Round(tile.center.x), Mathf.Round(tile.center.y));
            float tx = tile.xMax + 6;
            PixelUi.Text(tx, by + 5, head, PixelUi.Dim);
            PixelUi.Text(tx, by + 17, name, PixelUi.AmberLight);
            PixelUi.End();
        }
    }
}
