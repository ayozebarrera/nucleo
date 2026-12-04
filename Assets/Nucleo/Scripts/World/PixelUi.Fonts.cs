using System;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // The alternative fonts under comparison (rama tipografia, production/qa/evidence/tipografia): -nucleoFont A|B|C
    // loads Assets/Nucleo/Data/Resources/font-a|b|c.txt over the built-in font; without the flag nothing changes.
    // Characters a file does not define keep their built-in glyph, so Measure/Text/HasGlyph cover the same set.
    public static partial class PixelUi
    {
        /// <summary>The alternative font chosen with <c>-nucleoFont A|B|C</c> ("a", "b", "c"), or null for the built-in.</summary>
        public static string FontId
        {
            get
            {
                if (fontIdRead) return fontId;
                fontIdRead = true;
                string[] a = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(a, "-nucleoFont");
                if (i >= 0 && i + 1 < a.Length && a[i + 1].Length == 1) fontId = a[i + 1].ToLowerInvariant();
                return fontId;
            }
        }
        static string fontId;
        static bool fontIdRead;

        /// <summary>Cap-top row of the active font in the cell (the baked titles shade from it).</summary>
        static int capTop = Top;

        /// <summary>Replaces the built-in glyphs with those of the font file <c>font-&lt;id&gt;</c>, if one was chosen.</summary>
        static void ApplyFontFile()
        {
            capTop = Top;
            if (FontId == null) return;
            var text = Resources.Load<TextAsset>("font-" + FontId);
            if (text == null) { Debug.LogWarning($"[PixelUi] no font file font-{FontId}; keeping the built-in font"); return; }
            var file = BitmapFontFile.Parse(text.text);
            foreach (var kv in file.Glyphs)
                glyphs[kv.Key] = new Glyph { W = kv.Value.w, Px = kv.Value.ink };
            capTop = file.Top;
            Debug.Log($"[PixelUi] font {FontId.ToUpperInvariant()} \"{file.Name}\": {file.Glyphs.Count} glyphs");
        }
    }
}
