using System.Collections.Generic;
using System.IO;
using System.Text;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The game's font, Tallada (Resources/font.txt, design/arte/ui-estilo.md § Tipografía).</summary>
    public class BitmapFontTests
    {
        static string DataDir => Path.Combine(Application.dataPath, "Nucleo/Data");
        static BitmapFontFile Load() => BitmapFontFile.Parse(File.ReadAllText(Path.Combine(DataDir, "Resources/font.txt")));

        // Printable ASCII, the Spanish letters and the signs the code writes itself (× in counters, › … · – —, arrows).
        static string Required()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) sb.Append(c);
            return sb + "ÁÉÍÓÚÜÑáéíóúüñöÖ¡¿·…←↑→↓×–—›";
        }

        [Test]
        public void Parse_GlyphRowsStartAtTheirRow_AndMarksCompose()
        {
            var f = BitmapFontFile.Parse("name T\ntop 1\n@ o 5\n.#.\n#.#\n.#.\n\n@ acute 2\n#\n\n+ ó o acute\n");
            Assert.AreEqual("T", f.Name);
            Assert.AreEqual(1, f.Top);
            var (w, ink) = f.Glyphs['ó'];
            Assert.AreEqual(3, w);
            Assert.IsTrue(ink[1, 5] && ink[0, 6] && ink[1, 7], "the base glyph is copied at its rows");
            Assert.IsTrue(ink[1, 2], "the mark is centred over the base");
            Assert.IsFalse(f.Glyphs['o'].ink[1, 2], "composing does not touch the base");
        }

        [Test]
        public void Font_DefinesAsciiSpanishAndTheCodesSigns()
        {
            var f = Load();
            var missing = new List<char>();
            foreach (char c in Required()) if (!f.Glyphs.ContainsKey(c)) missing.Add(c);
            Assert.IsEmpty(missing, "font.txt lacks: " + new string(missing.ToArray()));
        }

        [Test]
        public void Font_CoversEveryCharacterOfTheLocTablesAndGameTexts()
        {
            var f = Load();
            var missing = new SortedDictionary<char, string>();
            foreach (var path in Directory.GetFiles(DataDir, "*.json", SearchOption.AllDirectories))
                foreach (var s in JsonStrings(File.ReadAllText(path)))
                    foreach (char c in s)
                        if (!f.Glyphs.ContainsKey(c) && !missing.ContainsKey(c)) missing[c] = Path.GetFileName(path) + ": " + s;
            var lines = new List<string>();
            foreach (var kv in missing) lines.Add($"'{kv.Key}' (U+{(int)kv.Key:X4}) in {kv.Value}");
            Assert.IsEmpty(lines, string.Join("\n", lines));
        }

        [Test]
        public void Font_InkStaysInTheCell_AndGlyphsHaveInk()
        {
            foreach (var kv in Load().Glyphs)
            {
                Assert.AreEqual(BitmapFontFile.CellRows, kv.Value.ink.GetLength(1), $"'{kv.Key}' cell rows");
                if (kv.Key == ' ') continue;
                bool any = false;
                foreach (bool b in kv.Value.ink) any |= b;
                Assert.IsTrue(any, $"'{kv.Key}' has no ink");
            }
        }

        [Test]
        public void PixelUi_DrawsWithTheFontFile()
        {
            foreach (var kv in Load().Glyphs)
            {
                Assert.IsTrue(PixelUi.HasGlyph(kv.Key), $"'{kv.Key}'");
                Assert.AreEqual(kv.Value.w, PixelUi.Measure(kv.Key.ToString()), $"'{kv.Key}' width");
            }
            Assert.IsFalse(PixelUi.HasGlyph('一'), "a character outside the file has no glyph (it draws '?')");
        }

        // The string values of a JSON document, unescaped; keys are skipped, and so are the values of "_doc"-style keys.
        static IEnumerable<string> JsonStrings(string json)
        {
            int i = 0;
            string lastKey = null;
            while (i < json.Length)
            {
                if (json[i] != '"') { i++; continue; }
                var sb = new StringBuilder();
                i++;
                while (i < json.Length && json[i] != '"')
                {
                    if (json[i] == '\\' && i + 1 < json.Length)
                    {
                        char e = json[++i];
                        if (e == 'u' && i + 4 < json.Length) { sb.Append((char)System.Convert.ToInt32(json.Substring(i + 1, 4), 16)); i += 4; }
                        else sb.Append(e switch { 'n' => '\n', 't' => '\t', _ => e });
                    }
                    else sb.Append(json[i]);
                    i++;
                }
                i++;
                int j = i;
                while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                string s = sb.ToString();
                if (j < json.Length && json[j] == ':') { lastKey = s; continue; }
                if (lastKey != null && lastKey.StartsWith("_")) continue;
                yield return s.Replace("\n", "").Replace("\t", "");
            }
        }
    }
}
