using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The credits roll of the ending (design/narrativa/final.md), drawn with the PixelUi kit on black: the carved logo
    /// of the title, amber headings with a carved line, names in bone, the small print in dim. Lines wider than the
    /// column are wrapped first (balanced: no lone word on a last line), so the roll's timing (<see cref="CreditsRoll"/>) sees the lines as drawn.
    /// </summary>
    public sealed class CreditsScreen
    {
        /// <summary>Widest text line (game pixels).</summary>
        public const int Column = 400;

        readonly CreditsData data;
        readonly CreditsRoll roll;
        readonly float titleH;

        /// <summary>The roll's timing.</summary>
        public CreditsRoll Roll => roll;

        /// <summary>Builds the roll from <paramref name="source"/> (already localised) for a screen
        /// <paramref name="screenH"/> game pixels high.</summary>
        public CreditsScreen(CreditsData source, float screenH)
        {
            source ??= new CreditsData();
            var lines = new List<CreditLine>();
            foreach (var l in source.lines ?? new CreditLine[0])
            {
                if (l == null) continue;
                if (l.kind == "title" || l.kind == "gap" || string.IsNullOrEmpty(l.text)) { lines.Add(l); continue; }
                foreach (var w in PixelUi.WrapBalanced(l.text, Column)) lines.Add(new CreditLine { kind = l.kind, text = w });
            }
            data = new CreditsData { speed = source.speed, startDelay = source.startDelay, endHold = source.endHold, fadeOut = source.fadeOut, music = source.music, lines = lines.ToArray() };
            titleH = PixelUi.CarvedTitleSize(TitleScreen.GameTitle, 1).y;
            roll = new CreditsRoll(data, screenH, titleH);
        }

        /// <summary>Draws the roll at <paramref name="t"/> seconds (inside PixelUi.Begin/End; the caller paints the black).</summary>
        public void Draw(float t, float W, float H)
        {
            float y0 = Mathf.Round(roll.FirstLineY(t));
            var tops = roll.Tops;
            for (int i = 0; i < data.lines.Length; i++)
            {
                var l = data.lines[i];
                float y = y0 + tops[i], h = CreditsData.Height(l.kind, titleH);
                if (y + h < -4f || y > H + 4f) continue;
                switch (l.kind)
                {
                    case "title":
                        PixelUi.CarvedTitle(W / 2f, y, l.text, 1, 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI * 2f / TitleScreen.CorePulsePeriod));
                        break;
                    case "heading":
                        PixelUi.TextCentered(W / 2f, y, l.text, PixelUi.Amber);
                        float lw = PixelUi.Measure(l.text) + 24f;
                        PixelUi.CarvedLine(Mathf.Round(W / 2f - lw / 2f), y + 12f, Mathf.Round(lw));
                        break;
                    case "small": PixelUi.TextCentered(W / 2f, y, l.text, PixelUi.Dim); break;
                    case "gap": break;
                    default: PixelUi.TextCentered(W / 2f, y, l.text, PixelUi.Bone); break;
                }
            }
        }
    }
}
