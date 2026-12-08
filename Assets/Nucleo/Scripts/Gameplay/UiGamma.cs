using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The decision behind the pixel-kit UI's gamma self-check (World.PixelUi.Gamma): a mid grey (sRGB 0.5) is drawn
    /// through a UI path and read back from the screen. Where the output is encoded to sRGB on write (macOS, Metal) it
    /// comes back as the grey (128); where it is not (a Windows PC, D3D11/D3D12) it comes back as the grey's linear
    /// value (55): the UI draws one decode too dark and too saturated, and needs compensating. Anything else (the patch
    /// hidden, a capture that did not see it) is unclear and changes nothing.
    /// </summary>
    public static class UiGamma
    {
        /// <summary>How the compensation is chosen: <c>-nucleoUiGamma auto|fix|off</c> on the command line.</summary>
        public enum Mode
        {
            /// <summary>Measured at startup and after a resolution change (the default).</summary>
            Auto,
            /// <summary>Always compensated, whatever the check reads.</summary>
            Fix,
            /// <summary>Never compensated (the kit as it was before the check).</summary>
            Off,
        }

        /// <summary>What a read-back grey says about the path that drew it.</summary>
        public enum Reading
        {
            /// <summary>The grey as authored: the output is encoded, nothing to do.</summary>
            Correct,
            /// <summary>The grey's linear value: the output is shown without the encode.</summary>
            Dark,
            /// <summary>Neither (too far from both): no decision.</summary>
            Unclear,
        }

        /// <summary>The probe grey, in sRGB.</summary>
        public const float Probe = 0.5f;

        /// <summary>Largest distance (0..255) from either expected value that still counts as that value.</summary>
        public const int Tolerance = 20;

        /// <summary>The 8-bit value the probe reads where the output is encoded (128).</summary>
        public static int ExpectedByte => Mathf.RoundToInt(Probe * 255f);

        /// <summary>The 8-bit value the probe reads where the output is not encoded: its linear value (55).</summary>
        public static int DarkByte => Mathf.RoundToInt(Mathf.GammaToLinearSpace(Probe) * 255f);

        /// <summary>Classifies a read-back value (0..255): the nearer of <see cref="ExpectedByte"/> and
        /// <see cref="DarkByte"/> if within <see cref="Tolerance"/>, otherwise <see cref="Reading.Unclear"/>.</summary>
        public static Reading Classify(int read)
        {
            int dOk = Mathf.Abs(read - ExpectedByte), dDark = Mathf.Abs(read - DarkByte);
            if (Mathf.Min(dOk, dDark) > Tolerance) return Reading.Unclear;
            return dOk <= dDark ? Reading.Correct : Reading.Dark;
        }

        /// <summary>Whether to compensate: forced by <see cref="Mode.Fix"/> / <see cref="Mode.Off"/>; in
        /// <see cref="Mode.Auto"/> only on a <see cref="Reading.Dark"/> reading (<paramref name="current"/>, the present
        /// choice, is kept when the reading is unclear).</summary>
        public static bool Compensate(Mode mode, Reading reading, bool current = false) => mode switch
        {
            Mode.Fix => true,
            Mode.Off => false,
            _ => reading switch { Reading.Dark => true, Reading.Correct => false, _ => current },
        };

        /// <summary>The mode given on the command line (<c>-nucleoUiGamma auto|fix|off</c>, any case); Auto when absent
        /// or not understood.</summary>
        public static Mode ParseMode(string[] args)
        {
            if (args == null) return Mode.Auto;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], "-nucleoUiGamma", System.StringComparison.OrdinalIgnoreCase)) continue;
                string v = args[i + 1]?.Trim().ToLowerInvariant();
                return v switch { "fix" or "on" => Mode.Fix, "off" => Mode.Off, _ => Mode.Auto };
            }
            return Mode.Auto;
        }
    }
}
