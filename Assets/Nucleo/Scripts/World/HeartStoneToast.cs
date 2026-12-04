using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The heart-stone notice (design/sistemas/piedras-de-corazon.md § 8): a carved stone panel at the top of the screen
    /// in the composition of the "NUEVO PODER" panel (<see cref="AbilityPanel"/>: Panel frame, amber heading, carved
    /// line), but small and without pausing the game. It shows the stones towards the next heart as hearts being
    /// filled, and what is missing; when a heart is completed, the new heart and "La vida máxima sube".
    /// </summary>
    public sealed class HeartStoneToast
    {
        const int PanelW = 250, PanelH = 86;
        const float FadeSeconds = 0.25f;

        /// <summary>True while the notice is on screen.</summary>
        public bool Open => left > 0f;
        /// <summary>What the last pickup did.</summary>
        public HeartStoneResult Result { get; private set; }

        float left, total;
        int loose, perHeart;

        /// <summary>Shows the notice for <paramref name="seconds"/>: <paramref name="looseStones"/> of
        /// <paramref name="fragmentsPerHeart"/> towards the next heart, or the completed heart.</summary>
        public void Show(HeartStoneResult result, int looseStones, int fragmentsPerHeart, float seconds)
        {
            Result = result; loose = looseStones; perHeart = Mathf.Max(1, fragmentsPerHeart); left = total = Mathf.Max(0.5f, seconds);
        }

        /// <summary>Advances the notice's clock.</summary>
        public void Tick(float dt) { if (left > 0f) left -= dt; }

        /// <summary>Draws the notice (between PixelUi.Begin and End).</summary>
        public void Draw()
        {
            if (!Open) return;
            float a = Mathf.Clamp01(Mathf.Min(left, total - left) / FadeSeconds);
            if (a < 0.5f) { PixelUi.DrawFrame(Panel, PixelUi.Frame.Panel, 61, a); return; } // text has no alpha: the stone comes first
            var panel = Panel;
            bool heart = Result == HeartStoneResult.Heart;
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 61, a);
            float y = PixelUi.PanelHeading(panel, Loc.T(heart ? "heart.toast.title_new" : "heart.toast.title_stone")) + 4;
            var hs = PixelUi.HeartSize;
            float cx = panel.x + panel.width / 2f;
            if (heart) PixelUi.Heart(Mathf.Round(cx - hs.x / 2f), y, true);
            else
            {
                // One small stone per fragment of the heart: the ones held are lit.
                int gap = 4, w = perHeart * PixelUi.CrystalSize + (perHeart - 1) * gap;
                float x = Mathf.Round(cx - w / 2f - hs.x / 2f - 5);
                for (int i = 0; i < perHeart; i++) PixelUi.Crystal(x + i * (PixelUi.CrystalSize + gap), y + 2, i >= loose);
                PixelUi.HeartPart(x + w + 10, y, loose, perHeart);
            }
            y += hs.y + 5;
            int missing = perHeart - loose;
            string text = heart ? Loc.T("heart.toast.up") : missing == 1 ? Loc.T("heart.toast.one") : Loc.T("heart.toast.many", missing);
            PixelUi.TextCentered(cx, y, text, heart ? PixelUi.AmberLight : PixelUi.Bone);
        }

        static Rect Panel => new(Mathf.Round((PixelUi.Width - PanelW) / 2f), 34, PanelW, PanelH);
    }
}
