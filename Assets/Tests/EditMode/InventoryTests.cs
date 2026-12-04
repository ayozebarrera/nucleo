using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The inventory page's pure rules (<see cref="Inventory"/>): which tiles there are, where they sit, how
    /// the cursor moves, and that every tile has its picture and its text in both languages.</summary>
    public class InventoryTests
    {
        static readonly Rect Panel = new(16, 8, 608, 328); // the map screen's panel on the 640x360 grid
        const string Data = "Assets/Nucleo/Data/";

        static SpriteSheet Sheet() => SpriteSheet.Parse(File.ReadAllText(Data + "Resources/ui-sprites.txt"));
        static MapProgressDef Progress() => MapProgressDef.FromJson(File.ReadAllText(Data + "Resources/mapa-progreso.json"));
        static Dictionary<string, string> Loc(string lang) => LocTable.ParseFlatJson(File.ReadAllText(Data + "Resources/loc/" + lang + ".json"));

        static List<ZoneDef> Shipped()
        {
            var list = new List<ZoneDef>();
            foreach (var f in Directory.GetFiles(Data + "Zones", "*.json")) list.Add(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)));
            return list;
        }

        static InventoryInput Input(GameState s = null, int slots = 3, int used = 0) => new()
        {
            state = s ?? new GameState(), progress = Progress(), slots = slots, usedSlots = used, maxSlots = 7,
            shardTotal = Inventory.ShardTotal(Shipped()), bosses = Inventory.BossRooms(Shipped()),
        };

        [Test]
        public void Build_NewGame_ThreeFreeCracksFourClosed_NothingOwned()
        {
            var tiles = Inventory.Build(Input());
            Assert.That(tiles.FindAll(t => t.kind == InvKind.FreeSlot).Count, Is.EqualTo(3));
            Assert.That(tiles.FindAll(t => t.kind == InvKind.LockedSlot).Count, Is.EqualTo(4));
            Assert.That(tiles.FindAll(t => t.kind == InvKind.Veta), Is.Empty);
            foreach (var t in tiles)
                if (t.kind is InvKind.Ability or InvKind.KeyItem or InvKind.Memory or InvKind.Guardian or InvKind.Knuckles or InvKind.Carapace or InvKind.Cores or InvKind.Shards)
                    Assert.That(t.owned, Is.False, t.kind + " " + t.id);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Shards)].count, Is.EqualTo(0));
        }

        [Test]
        public void Build_VetasSet_TakeCracksFirst_AndNeverMoreThanTheMost()
        {
            var s = new GameState(); s.equippedVetas = new List<string> { "talon_de_roca", "latido_breve" };
            var tiles = Inventory.Build(Input(s, slots: 4, used: 2));
            Assert.That(tiles[0].kind, Is.EqualTo(InvKind.Veta)); Assert.That(tiles[0].icon, Is.EqualTo("veta_talon_de_roca"));
            Assert.That(tiles[1].id, Is.EqualTo("latido_breve"));
            int cracks = tiles.FindAll(t => t.kind is InvKind.Veta or InvKind.FreeSlot or InvKind.LockedSlot).Count;
            Assert.That(cracks, Is.EqualTo(7));
            Assert.That(tiles.FindAll(t => t.kind == InvKind.FreeSlot).Count, Is.EqualTo(2));
            // A veta that takes two cracks is still one tile: the free cracks are the ones really left.
            Assert.That(Inventory.Build(Input(s, slots: 4, used: 3)).FindAll(t => t.kind == InvKind.FreeSlot).Count, Is.EqualTo(1));
        }

        [Test]
        public void Build_OwnedThings_AreLit_AndCountsFollowTheState()
        {
            var s = new GameState(); s.amber = 312; s.guardianCores = 2; s.knuckleLevel = 3; s.fragments = 5;
            s.keys.Add("PURIFICAR"); s.keys.Add("MEMORIA_1"); s.keys.Add("BRUJULA");
            s.flags.Add("G11" + GuardianCores.BossSuffix);
            var tiles = Inventory.Build(Input(s));
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Ability, "PURIFICAR")].owned);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Ability, "LIANAS")].owned, Is.False);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Memory, "MEMORIA_1")].owned);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.KeyItem, "BRUJULA")].owned);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Guardian, "G11")].owned);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Guardian, "B10")].owned, Is.False);
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Amber)].count, Is.EqualTo(312));
            Assert.That(tiles[Inventory.Find(tiles, InvKind.Cores)].count, Is.EqualTo(2));
            var k = tiles[Inventory.Find(tiles, InvKind.Knuckles)]; Assert.That((k.count, k.of), Is.EqualTo((3, 4)));
            var sh = tiles[Inventory.Find(tiles, InvKind.Shards)]; Assert.That((sh.count, sh.of), Is.EqualTo((5, Inventory.ShardTotal(Shipped()))));
        }

        [Test]
        public void ShippedWorld_ShardsAndGuardians_AreCountedFromTheRooms()
        {
            var world = Shipped();
            Assert.That(Inventory.ShardTotal(world), Is.GreaterThan(0));
            Assert.That(Inventory.ShardTotal(null), Is.EqualTo(0));
            var bosses = Inventory.BossRooms(world);
            Assert.That(bosses.Exists(b => b.id == "G11"));
            foreach (var b in bosses) Assert.That(b.name, Is.Not.Empty, b.id);
        }

        [Test]
        public void Layout_EveryTileInsideThePanel_NoneOverlap_ColumnsKept()
        {
            var s = new GameState(); s.equippedVetas = new List<string> { "talon_de_roca", "latido_breve" };
            var tiles = Inventory.Build(Input(s, slots: 5, used: 2));
            Inventory.Layout(tiles, Panel);
            var (divL, divR) = Inventory.Dividers(Panel);
            for (int a = 0; a < tiles.Count; a++)
            {
                var r = tiles[a].rect;
                Assert.That(r.width, Is.GreaterThan(0), tiles[a].kind.ToString());
                Assert.That(r.xMin >= Panel.xMin + 4 && r.xMax <= divR && r.yMin >= Panel.yMin + 30 && r.yMax <= Panel.yMax - 8, tiles[a].kind + " " + tiles[a].id + " " + r);
                bool left = tiles[a].kind is InvKind.Veta or InvKind.FreeSlot or InvKind.LockedSlot or InvKind.Knuckles or InvKind.Carapace or InvKind.Amber or InvKind.Cores;
                Assert.That(left ? r.xMax < divL : r.xMin > divL, tiles[a].kind + " on the wrong side of the divider");
                for (int b = a + 1; b < tiles.Count; b++)
                    Assert.That(r.Overlaps(tiles[b].rect), Is.False, $"{tiles[a].kind} {tiles[a].id} overlaps {tiles[b].kind} {tiles[b].id}");
            }
        }

        [Test]
        public void Layout_CracksLeaveTheGolemClear()
        {
            var tiles = Inventory.Build(Input());
            Inventory.Layout(tiles, Panel);
            var c = Inventory.GolemCentre(Panel);
            // The picture's body: its box without the empty corners round the head and under the fists.
            const int Corner = 8;
            var golem = new Rect(c.x - Inventory.GolemW / 2f + Corner, c.y - Inventory.GolemH / 2f + Corner, Inventory.GolemW - 2 * Corner, Inventory.GolemH - 2 * Corner);
            foreach (var t in tiles)
                if (t.kind is InvKind.FreeSlot or InvKind.LockedSlot) Assert.That(golem.Overlaps(t.rect), Is.False, t.rect.ToString());
        }

        [Test]
        public void Arc_IsSymmetric_WithOnePointOnTopWhenOdd()
        {
            var c = new Vector2(100, 100);
            var pts = Inventory.Arc(7, c, 80, 70);
            Assert.That(pts[3], Is.EqualTo(new Vector2(100, 30)));
            for (int k = 0; k < 3; k++)
            {
                Assert.That(pts[k].x - c.x, Is.EqualTo(-(pts[6 - k].x - c.x)).Within(1f));
                Assert.That(pts[k].y, Is.EqualTo(pts[6 - k].y).Within(1f));
            }
            Assert.That(Inventory.Arc(0, c, 80, 70), Is.Empty);
            Assert.That(Inventory.Arc(1, c, 80, 70)[0], Is.EqualTo(new Vector2(100, 30)));
        }

        [Test]
        public void Move_GoesToTheNeighbourThatWay_AndStaysAtTheEdge()
        {
            var tiles = Inventory.Build(Input());
            Inventory.Layout(tiles, Panel);
            int first = Inventory.Find(tiles, InvKind.Ability, "PURIFICAR");
            int right = Inventory.Move(tiles, first, 1, 0);
            Assert.That(tiles[right].kind, Is.EqualTo(InvKind.Ability));
            Assert.That(tiles[right].rect.center.y, Is.EqualTo(tiles[first].rect.center.y));
            Assert.That(tiles[right].rect.x, Is.GreaterThan(tiles[first].rect.x));
            Assert.That(Inventory.Move(tiles, right, -1, 0), Is.EqualTo(first), "left undoes right");
            int down = Inventory.Move(tiles, first, 0, 1);
            Assert.That(tiles[down].rect.center.y, Is.GreaterThan(tiles[first].rect.center.y));
            Assert.That(Inventory.Move(tiles, first, 0, -1), Is.EqualTo(first), "nothing above the first row");
            Assert.That(Inventory.Move(tiles, first, 0, 0), Is.EqualTo(first));
            Assert.That(Inventory.Move(new List<InvTile>(), 3, 1, 0), Is.EqualTo(0));
        }

        [Test]
        public void Move_EveryTileCanBeReachedFromTheFirstPower()
        {
            var tiles = Inventory.Build(Input());
            Inventory.Layout(tiles, Panel);
            var seen = new HashSet<int>(); var todo = new Queue<int>();
            todo.Enqueue(Inventory.Find(tiles, InvKind.Ability)); seen.Add(todo.Peek());
            while (todo.Count > 0)
            {
                int k = todo.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int n = Inventory.Move(tiles, k, dx, dy);
                    if (seen.Add(n)) todo.Enqueue(n);
                }
            }
            for (int k = 0; k < tiles.Count; k++) Assert.That(seen.Contains(k), $"{tiles[k].kind} {tiles[k].id} cannot be reached");
        }

        [Test]
        public void GridMove_StepsStopAtTheEnds_AndRowsKeepTheColumn()
        {
            Assert.That(Inventory.GridMove(0, 7, 4, 1, 0), Is.EqualTo(1));
            Assert.That(Inventory.GridMove(0, 7, 4, -1, 0), Is.EqualTo(0));
            Assert.That(Inventory.GridMove(6, 7, 4, 1, 0), Is.EqualTo(6));
            Assert.That(Inventory.GridMove(1, 7, 4, 0, 1), Is.EqualTo(5));
            Assert.That(Inventory.GridMove(3, 7, 4, 0, 1), Is.EqualTo(6), "a short last row takes its last tile");
            Assert.That(Inventory.GridMove(5, 7, 4, 0, -1), Is.EqualTo(1));
            Assert.That(Inventory.GridMove(5, 7, 4, 0, 1), Is.EqualTo(5));
            Assert.That(Inventory.GridMove(2, 0, 4, 1, 0), Is.EqualTo(0));
        }

        [Test]
        public void EveryTile_HasItsPicture_AndItsTextInBothLanguages()
        {
            var sheet = Sheet(); var es = Loc("es"); var en = Loc("en");
            var s = new GameState(); s.equippedVetas = new List<string> { "talon_de_roca" };
            foreach (var t in Inventory.Build(Input(s, slots: 4, used: 1)))
            {
                Assert.That(sheet.Find(t.icon), Is.Not.Null, "no sprite " + t.icon);
                foreach (var suffix in new[] { ".name", ".desc" })
                {
                    if (t.label != null && suffix == ".name") continue;
                    Assert.That(es.ContainsKey(t.textKey + suffix), "es: " + t.textKey + suffix);
                    Assert.That(en.ContainsKey(t.textKey + suffix), "en: " + t.textKey + suffix);
                }
            }
        }

        [Test]
        public void EveryVetaAndShopItem_HasItsPicture_AndItsTextInBothLanguages()
        {
            var sheet = Sheet(); var es = Loc("es"); var en = Loc("en");
            foreach (var v in VetaCatalog.FromJson(File.ReadAllText(Data + "vetas.json")).vetas)
            {
                Assert.That(sheet.Find("veta_" + v.id), Is.Not.Null, "no sprite for veta " + v.id);
                foreach (var d in new[] { es, en }) { Assert.That(d.ContainsKey("veta." + v.id + ".name"), v.id); Assert.That(d.ContainsKey("veta." + v.id + ".desc"), v.id); }
            }
            foreach (var i in ShopConfig.FromJson(File.ReadAllText(Data + "tienda.json")).items)
            {
                if (i.kind == Shop.Veta) continue;
                foreach (var d in new[] { es, en }) { Assert.That(d.ContainsKey("shop.item." + i.id + ".name"), i.id); Assert.That(d.ContainsKey("shop.item." + i.id + ".desc"), i.id); }
            }
        }
    }
}
