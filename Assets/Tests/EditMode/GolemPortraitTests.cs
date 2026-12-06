using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The inventory's golem portrait (<see cref="GolemPortrait"/>): the pixel look applied to the bake's two
    /// renders, and the shipped picture's cracks, which the vetas sit in.</summary>
    public class GolemPortraitTests
    {
        static readonly Rect Panel = new(16, 8, 608, 328); // the map screen's panel on the 640x360 grid
        const int MaxSlots = 7; // vetas.json rules.maxSlots
        static readonly Vector3[] Pal = { new(0f, 0f, 0f), new(0.5f, 0.5f, 0.5f), new(1f, 1f, 1f) };

        static SpriteSheet Shipped() => SpriteSheet.Parse(File.ReadAllText("Assets/Nucleo/Data/Resources/ui-sprites.txt"));

        // a w x h render: empty everywhere but the given box, a flat facing-the-camera surface at depth d
        static (Vector3[] col, Vector4[] nd) Flat(int w, int h, RectInt box, Vector3 colour, float d = 0.06f)
        {
            var col = new Vector3[w * h]; var nd = new Vector4[w * h];
            for (int i = 0; i < nd.Length; i++) nd[i] = new Vector4(0, 0, 0, 1f);
            for (int y = box.yMin; y < box.yMax; y++)
                for (int x = box.xMin; x < box.xMax; x++) { col[y * w + x] = colour; nd[y * w + x] = new Vector4(0.5f, 0.5f, 0f, d); }
            return (col, nd);
        }

        [Test]
        public void Composite_EmptyStaysEmpty_SilhouetteDarkens_InsideKeepsItsColour()
        {
            var (col, nd) = Flat(8, 8, new RectInt(2, 2, 4, 4), new Vector3(1f, 1f, 1f));
            var idx = GolemPortrait.Composite(col, nd, 8, 8, Pal);
            Assert.That(idx[0], Is.EqualTo(-1));
            Assert.That(idx[3 * 8 + 3], Is.EqualTo(2), "inside: white");
            Assert.That(idx[2 * 8 + 3], Is.EqualTo(1), "edge against the empty: darkened to the grey");
        }

        [Test]
        public void Composite_NoOutlineFlag_KeepsTheEdgeColour()
        {
            var (col, nd) = Flat(8, 8, new RectInt(2, 2, 4, 4), new Vector3(1f, 1f, 1f));
            for (int i = 0; i < nd.Length; i++) if (nd[i].w < 1f) nd[i].w = -nd[i].w;
            var idx = GolemPortrait.Composite(col, nd, 8, 8, Pal);
            Assert.That(idx[2 * 8 + 3], Is.EqualTo(2));
        }

        [Test]
        public void Despeckle_LonePixelTakesItsNeighbours_KeptColoursStay()
        {
            var idx = new int[9]; for (int i = 0; i < 9; i++) idx[i] = 1;
            idx[4] = 2;
            Assert.That(GolemPortrait.Despeckle(idx, 3, 3)[4], Is.EqualTo(1));
            Assert.That(GolemPortrait.Despeckle(idx, 3, 3, c => c == 2)[4], Is.EqualTo(2));
        }

        [Test]
        public void Bounds_AndCrop_CutToTheDrawnPixels()
        {
            var idx = new int[25]; for (int i = 0; i < 25; i++) idx[i] = -1;
            idx[1 * 5 + 2] = 0; idx[3 * 5 + 3] = 1;
            var b = GolemPortrait.Bounds(idx, 5, 5);
            Assert.That(b, Is.EqualTo(new RectInt(2, 1, 2, 3)));
            var c = GolemPortrait.Crop(idx, 5, b);
            Assert.That(c, Is.EqualTo(new[] { 0, -1, -1, -1, -1, 1 }));
        }

        [Test]
        public void CrackAnchors_SpreadOut_ClearOfTheCore_OrderedLikeTheArch()
        {
            const int W = 40, H = 40;
            var idx = new int[W * H];
            for (int i = 0; i < idx.Length; i++) idx[i] = 0;
            for (int x = 0; x < W; x++) idx[20 * W + x] = 1; // a crack across the middle
            for (int y = 0; y < H; y++) idx[y * W + 20] = 1;   // and one down it
            var core = new Vector2(20, 20);
            var a = GolemPortrait.CrackAnchors(idx, W, H, c => c == 1, 4, core, 6f, new Vector2(19.5f, 19.5f));
            Assert.That(a.Count, Is.EqualTo(4));
            foreach (var p in a)
            {
                Assert.That(idx[p.y * W + p.x], Is.EqualTo(1));
                Assert.That((p - core).magnitude, Is.GreaterThan(6f));
            }
            for (int k = 1; k < a.Count; k++)
                Assert.That(GolemPortrait.ArcAngle(a[k], new Vector2(19.5f, 19.5f)), Is.LessThanOrEqualTo(GolemPortrait.ArcAngle(a[k - 1], new Vector2(19.5f, 19.5f))));
            Assert.That(a[0].x, Is.LessThan(20), "the first crack is the left one, like the arch's first slot");
        }

        [Test]
        public void AnchorRows_RoundTripThroughThePieceMap()
        {
            var a = new List<Vector2Int> { new(1, 2), new(4, 0), new(0, 4) };
            var rows = GolemPortrait.AnchorRows(a, 5, 5);
            var sheet = SpriteSheet.Parse("@ m map\n" + string.Join("\n", rows) + "\n");
            var map = sheet.PieceMap("m", out int w, out int h);
            Assert.That(GolemPortrait.Anchors(map, w, h), Is.EqualTo(a));
        }

        [Test]
        public void ShippedPortrait_HasACrackForEverySlot_OnTheFiguresAmber()
        {
            var sheet = Shipped();
            var def = sheet.Find("golem");
            var map = sheet.PieceMap("golem_cracks", out int w, out int h);
            Assert.That((w, h), Is.EqualTo((def.Width, def.Height)), "the crack map is the picture's size");
            var anchors = GolemPortrait.Anchors(map, w, h);
            Assert.That(anchors.Count, Is.GreaterThanOrEqualTo(MaxSlots));
            var amber = new HashSet<uint> { 0xf5b45cffu, 0xf2d27affu, 0xd97a3effu, 0xfffbe3ffu, 0xf2a65affu };
            foreach (var a in anchors)
            {
                char c = def.rows[a.y][a.x];
                Assert.That(c, Is.Not.EqualTo('.'), $"crack {a} is off the figure");
                Assert.That(amber.Contains(sheet.Palette[c]), Is.True, $"crack {a} is not on the amber light ({c})");
            }
        }

        [Test]
        public void ShippedPortrait_UsesOnlyTheGolemsColours()
        {
            // stone, moss, the core's amber, earth and cave dark from the game palette (GolemPortraitBake.Palette)
            var allowed = new HashSet<string> { "26232c", "3f3b45", "5f5a5c", "837b75", "a99f8f", "cfc5ae", "1d4a2c", "2b6b35", "3e8c3a",
                "110e17", "1c1924", "3a2921", "5a3d2b", "7f5738", "a6784b", "c99e68", "d97a3e", "f5b45c", "f2d27a", "fffbe3", "f2a65a" };
            var sheet = Shipped();
            foreach (var row in sheet.Find("golem").rows)
                foreach (char c in row)
                    if (c != '.') Assert.That(allowed.Contains(((sheet.Palette[c] >> 8) & 0xffffff).ToString("x6")), Is.True, $"colour {c}");
        }

        [Test]
        public void CrackPoints_LieOnTheGolem_AndFaceTheirSlots()
        {
            var sheet = Shipped();
            var map = sheet.PieceMap("golem_cracks", out int w, out int h);
            var pts = Inventory.CrackPoints(Panel, GolemPortrait.Anchors(map, w, h));
            var o = Inventory.GolemTopLeft(Panel);
            var box = new Rect(o.x, o.y, Inventory.GolemW, Inventory.GolemH);
            foreach (var p in pts) Assert.That(box.Contains(p), Is.True, p.ToString());
            var c = Inventory.GolemCentre(Panel);
            var arc = Inventory.Arc(MaxSlots, c, Inventory.ArcRx, Inventory.ArcRy);
            // the first and last slots are the lower left and lower right: their cracks are on those sides of the body
            Assert.That(pts[0].x, Is.LessThan(c.x));
            Assert.That(pts[MaxSlots - 1].x, Is.GreaterThan(c.x));
            Assert.That(arc[0].x, Is.LessThan(c.x));
        }
    }
}
