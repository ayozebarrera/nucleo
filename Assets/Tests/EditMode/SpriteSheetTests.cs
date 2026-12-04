using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The UI's text sprites (<see cref="SpriteSheet"/>): parsing, the outline, the carved locked look, the
    /// memory tablet's pieces, and the shipped file.</summary>
    public class SpriteSheetTests
    {
        const string Small = "# a comment\n= a ffaa00\n= s 808080\n\n@ dot outline lock\naa\nas\n\n@ rune over:dot:1:0\ns\n\n@ pieces map\n01\n.A\n";
        static SpriteSheet Shipped() => SpriteSheet.Parse(File.ReadAllText("Assets/Nucleo/Data/Resources/ui-sprites.txt"));

        [Test]
        public void Parse_ReadsPaletteSpritesAndFlags()
        {
            var sheet = SpriteSheet.Parse(Small);
            Assert.That(sheet.Palette['a'], Is.EqualTo(0xffaa00ffu));
            Assert.That(sheet.Names, Is.EqualTo(new[] { "dot", "rune", "pieces" }));
            var dot = sheet.Find("dot");
            Assert.That((dot.Width, dot.Height), Is.EqualTo((2, 2)));
            Assert.That(dot.Has("outline") && dot.Has("lock") && !dot.Has("map"));
            Assert.That(sheet.Find("nothing"), Is.Null);
            Assert.That(sheet.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_ReportsRaggedRowsUnknownColoursAndBadBases()
        {
            var bad = SpriteSheet.Parse("= a ffaa00\n\n@ ragged\naa\na\n\n@ colour\naz\n\n@ base over:missing:0:0\na\n");
            var errors = string.Join("|", bad.Validate());
            StringAssert.Contains("ragged: ragged rows", errors);
            StringAssert.Contains("colour: unknown colour 'z'", errors);
            StringAssert.Contains("base: bad flag", errors);
        }

        [Test]
        public void Pixels_Outline_GrowsByOne_WithInkRoundTheShape()
        {
            var p = SpriteSheet.Parse(Small).Pixels("dot");
            Assert.That((p.w, p.h), Is.EqualTo((4, 4)));
            Assert.That(p.At(1, 1), Is.EqualTo(0xffaa00ffu));
            Assert.That(p.At(2, 2), Is.EqualTo(0x808080ffu));
            Assert.That(p.At(1, 0), Is.EqualTo(SpriteSheet.Ink));
            Assert.That(p.At(0, 2), Is.EqualTo(SpriteSheet.Ink));
            Assert.That(p.At(0, 0), Is.EqualTo(0u), "corners stay open: 4-neighbours only");
        }

        [Test]
        public void Pixels_Over_DrawsOnACopyOfTheBase()
        {
            var sheet = SpriteSheet.Parse(Small);
            var p = sheet.Pixels("rune");
            Assert.That((p.w, p.h), Is.EqualTo((2, 2)));
            Assert.That(p.At(1, 0), Is.EqualTo(0x808080ffu), "the rune's pixel");
            Assert.That(p.At(0, 0), Is.EqualTo(0xffaa00ffu), "the base under it");
            Assert.That(sheet.Pixels("dot").At(2, 1), Is.EqualTo(0xffaa00ffu), "the base itself is untouched");
        }

        [Test]
        public void Pixels_Swap_ReplacesCharactersBeforeColouring()
        {
            var p = SpriteSheet.Parse(Small).Pixels("rune", (x, y, c) => 'a');
            Assert.That(p.At(1, 0), Is.EqualTo(0xffaa00ffu));
        }

        [Test]
        public void Locked_KeepsTheInk_AndCarvesTheRest()
        {
            var sheet = SpriteSheet.Parse("= a ffaa00\n\n@ block outline\naaa\naaa\naaa\n");
            var l = SpriteSheet.Locked(sheet.Pixels("block"));
            Assert.That(l.At(2, 0), Is.EqualTo(SpriteSheet.Ink));
            Assert.That(l.At(1, 1), Is.EqualTo(SpriteSheet.LockShade), "shadow under the top-left rim");
            Assert.That(l.At(2, 2), Is.EqualTo(SpriteSheet.LockFill));
            Assert.That(l.At(3, 3), Is.EqualTo(SpriteSheet.LockLip), "light on the bottom-right rim");
            Assert.That(l.At(0, 0), Is.EqualTo(0u));
        }

        [Test]
        public void PieceMap_ReadsDigitsAndLetters()
        {
            var m = SpriteSheet.Parse(Small).PieceMap("pieces", out int w, out int h);
            Assert.That((w, h), Is.EqualTo((2, 2)));
            Assert.That(m, Is.EqualTo(new[] { 0, 1, -1, 10 }));
            Assert.That(SpriteSheet.Parse(Small).Pixels("pieces"), Is.Null, "a map is not a picture");
        }

        [TestCase(0, 11, 11, 0)]
        [TestCase(1, 11, 11, 1)]
        [TestCase(5, 11, 11, 5)]
        [TestCase(11, 11, 11, 11)]
        [TestCase(12, 11, 11, 11)]
        [TestCase(1, 30, 11, 1)]   // at least one piece per first find
        [TestCase(29, 30, 11, 10)] // never whole before the last
        [TestCase(3, 7, 11, 5)]
        [TestCase(2, 0, 11, 0)]
        public void PiecesShown_NoneWithNone_AllWithAll_NeverWholeBefore(int have, int total, int pieces, int expected)
        {
            Assert.That(SpriteSheet.PiecesShown(have, total, pieces), Is.EqualTo(expected));
        }

        [Test]
        public void ShippedFile_IsValid_AndItsSizesMatchTheLayout()
        {
            var sheet = Shipped();
            Assert.That(sheet.Validate(), Is.Empty);
            var golem = sheet.Pixels("golem");
            Assert.That((golem.w, golem.h), Is.EqualTo((Inventory.GolemW, Inventory.GolemH)));
            var tablet = sheet.Pixels("tablet");
            Assert.That((tablet.w, tablet.h), Is.EqualTo((Inventory.TabletSize, Inventory.TabletSize)));
            foreach (var n in sheet.Names)
            {
                if (sheet.Find(n).Has("map")) continue;
                var p = sheet.Pixels(n);
                Assert.That(p, Is.Not.Null, n);
                bool any = false; foreach (uint c in p.px) any |= c != 0;
                Assert.That(any, n + " is empty");
            }
        }

        [Test]
        public void ShippedTablet_EveryPieceHasPixels_AndThePiecesCoverOnlyTheTablet()
        {
            var sheet = Shipped();
            var map = sheet.PieceMap("tablet_map", out int w, out int h);
            var tablet = sheet.Find("tablet");
            Assert.That((w, h), Is.EqualTo((tablet.Width, tablet.Height)), "the map lies on the raw picture");
            int pieces = 0; foreach (int v in map) pieces = System.Math.Max(pieces, v + 1);
            var count = new int[pieces];
            for (int i = 0; i < map.Length; i++)
            {
                if (map[i] < 0) continue;
                count[map[i]]++;
                Assert.That(tablet.rows[i / w][i % w], Is.Not.EqualTo('.'), $"piece pixel outside the tablet at {i % w},{i / w}");
            }
            for (int k = 0; k < pieces; k++) Assert.That(count[k], Is.GreaterThan(8), "piece " + k);
            Assert.That(pieces, Is.GreaterThanOrEqualTo(8));
        }
    }
}
