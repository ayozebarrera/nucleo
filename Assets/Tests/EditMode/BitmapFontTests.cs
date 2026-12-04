using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The alternative fonts under comparison (font-a|b|c.txt, -nucleoFont; rama tipografia).</summary>
    public class BitmapFontTests
    {
        static readonly string[] Ids = { "a", "b", "c" };
        const string Required = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789ÁÉÍÓÚáéíóúñÑüÜ.,:;!¡?¿-()'\"←↑↓→ ";

        static BitmapFontFile Load(string id) =>
            BitmapFontFile.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/font-" + id + ".txt")));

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
        public void Fonts_DefineEveryLetterDigitAndCommonSign([ValueSource(nameof(Ids))] string id)
        {
            var f = Load(id);
            var missing = new List<char>();
            foreach (char c in Required) if (!f.Glyphs.ContainsKey(c)) missing.Add(c);
            Assert.IsEmpty(missing, $"font-{id} lacks: {new string(missing.ToArray())}");
        }

        [Test]
        public void Fonts_NoGlyphWiderThanTheBuiltIn_SoNoLaidOutTextGrows([ValueSource(nameof(Ids))] string id)
        {
            var wider = new List<string>();
            foreach (var kv in Load(id).Glyphs)
                if (PixelUi.HasGlyph(kv.Key) && kv.Value.w > PixelUi.Measure(kv.Key.ToString()))
                    wider.Add($"{kv.Key} ({kv.Value.w} > {PixelUi.Measure(kv.Key.ToString())})");
            Assert.IsEmpty(wider, $"font-{id}: " + string.Join(", ", wider));
        }

        [Test]
        public void Fonts_InkStaysInTheCell_AndLettersHaveInk([ValueSource(nameof(Ids))] string id)
        {
            foreach (var kv in Load(id).Glyphs)
            {
                Assert.AreEqual(BitmapFontFile.CellRows, kv.Value.ink.GetLength(1), $"'{kv.Key}' cell rows");
                if (kv.Key == ' ') continue;
                bool any = false;
                foreach (bool b in kv.Value.ink) any |= b;
                Assert.IsTrue(any, $"font-{id} '{kv.Key}' has no ink");
            }
        }
    }
}
