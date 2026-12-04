using System;
using System.Collections.Generic;
using System.Globalization;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// One of the kit's alternative bitmap fonts as text (Assets/Nucleo/Data/Resources/font-&lt;id&gt;.txt; rama
    /// tipografia). Pure parsing, no Unity: <c>Nucleo.World.PixelUi</c> builds its atlas from the result. Every glyph is a
    /// bitmap in the kit's 11-row cell (row 8 the baseline); accents are separate marks composed over a base glyph.
    /// Format (also in the header of each file):
    /// <c>name &lt;text&gt;</c>, <c>top &lt;row&gt;</c> (cap-top row), <c>@ &lt;char&gt; &lt;row&gt;</c> followed by its
    /// rows ('#' ink) until a blank line (<c>@ space</c> sets the width of ' '; a longer name is a mark), and
    /// <c>+ &lt;char&gt; &lt;base&gt; &lt;mark&gt; [dx]</c> for a composed glyph. Comment lines start with '#'.
    /// </summary>
    public sealed class BitmapFontFile
    {
        /// <summary>Rows in a glyph cell (PixelUi.LineHeight).</summary>
        public const int CellRows = 11;

        /// <summary>The font's name (<c>name</c> line).</summary>
        public string Name = "";
        /// <summary>The cap-top row in the cell (<c>top</c> line; 2 like the built-in font when absent).</summary>
        public int Top = 2;
        /// <summary>Glyphs by character: width and ink, <c>ink[x, row]</c> over the whole cell.</summary>
        public readonly Dictionary<char, (int w, bool[,] ink)> Glyphs = new();

        /// <summary>Parses a font file; unknown lines are ignored, a compose line with an unknown base or mark is skipped.</summary>
        public static BitmapFontFile Parse(string text)
        {
            var f = new BitmapFontFile();
            if (string.IsNullOrEmpty(text)) return f;
            var marks = new Dictionary<string, (int w, bool[,] ink)>();
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                if (ln.Length == 0 || ln[0] == '#') continue;
                string[] t = ln.Split(' ');
                if (t[0] == "name") f.Name = ln.Length > 5 ? ln.Substring(5) : "";
                else if (t[0] == "top" && t.Length > 1) f.Top = int.Parse(t[1], CultureInfo.InvariantCulture);
                else if (t[0] == "@" && t.Length > 2)
                {
                    string key = t[1];
                    int row0 = int.Parse(t[2], CultureInfo.InvariantCulture);
                    var rows = new List<string>();
                    while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0) rows.Add(lines[++i]);
                    int w = 0;
                    foreach (var r in rows) w = Math.Max(w, r.Length);
                    var ink = new bool[w, CellRows];
                    for (int y = 0; y < rows.Count; y++)
                        for (int x = 0; x < rows[y].Length; x++)
                            if (rows[y][x] == '#' && y + row0 >= 0 && y + row0 < CellRows) ink[x, y + row0] = true;
                    if (key == "space") f.Glyphs[' '] = (w, new bool[w, CellRows]);
                    else if (key.Length == 1) f.Glyphs[key[0]] = (w, ink);
                    else marks[key] = (w, ink);
                }
                else if (t[0] == "+" && t.Length > 3 && t[1].Length == 1 && t[2].Length == 1)
                {
                    if (!f.Glyphs.TryGetValue(t[2][0], out var b) || !marks.TryGetValue(t[3], out var m)) continue;
                    int dx = t.Length > 4 ? int.Parse(t[4], CultureInfo.InvariantCulture) : 0;
                    var ink = (bool[,])b.ink.Clone();
                    int ox = (b.w - m.w + 1) / 2 + dx;
                    for (int y = 0; y < CellRows; y++)
                        for (int x = 0; x < m.w; x++)
                            if (m.ink[x, y] && x + ox >= 0 && x + ox < b.w) ink[x + ox, y] = true;
                    f.Glyphs[t[1][0]] = (b.w, ink);
                }
            }
            return f;
        }
    }
}
