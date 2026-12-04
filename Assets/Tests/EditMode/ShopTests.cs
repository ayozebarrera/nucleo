using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The friend's shop and the guardians' cores (design/sistemas/economia-y-mejoras.md § 3, § 11.3, § 12):
    /// the shipped data, stock and escalating prices, sold out, paying, persistence, old saves, and the pure combat
    /// formulas of Nudillos de magma and Coraza de basalto.</summary>
    public sealed class ShopTests
    {
        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));
        static ShopConfig FileConfig() => ShopConfig.FromJson(Data("tienda.json"));
        static VetaCatalog Vetas() => VetaCatalog.FromJson(Data("vetas.json"));
        static HeartStoneConfig Hearts() => HeartStoneConfig.FromJson(Data("piedras-corazon.json"));
        static Shop FileShop() => new(FileConfig(), Vetas(), Hearts());

        /// <summary>A save that can trade: the friend greeted, some amber.</summary>
        static GameState Trader(int amber, params string[] keys)
        {
            var s = new GameState { amber = amber };
            s.SetFlag("dlg:hola");
            foreach (var k in keys) s.Give(k);
            return s;
        }

        static ShopItemDef Item(Shop shop, string id) => shop.Config.Find(id) ?? throw new AssertionException("no item " + id);

        [Test] public void ShippedData_IsValid_AndSellsOnlyVetasNoAltarGives()
        {
            var cfg = FileConfig(); var vetas = Vetas();
            Assert.That(cfg.Validate(vetas), Is.Empty);
            var rooms = Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Zones"), "*.json").Select(File.ReadAllText).ToArray();
            foreach (var i in cfg.items.Where(i => i.kind == Shop.Veta))
            {
                Assert.That(rooms.Any(r => r.Contains("VETA:" + i.veta)), Is.False, $"{i.veta} is already given by a room");
                Assert.That(vetas.Find(i.veta).where, Is.EqualTo("tienda"));
            }
            Assert.That(cfg.items.Count(i => i.kind == Shop.Veta), Is.GreaterThanOrEqualTo(2));
            Assert.That(cfg.items.Any(i => i.kind == Shop.Crack) && cfg.items.Any(i => i.kind == Shop.HeartStone), Is.True);
            Assert.That(cfg.items.Any(i => i.kind == Shop.Knuckles) && cfg.items.Any(i => i.kind == Shop.Carapace), Is.True);
        }

        [Test] public void Validate_CatchesBrokenData()
        {
            var c = new ShopConfig
            {
                items = new[]
                {
                    new ShopItemDef { id = "a", kind = Shop.Veta, veta = "nope", prices = new[] { 10 } },
                    new ShopItemDef { id = "a", kind = "x", name = "x", prices = new[] { 10 } },
                    new ShopItemDef { id = "b", kind = Shop.Crack, name = "g", prices = new[] { 300, 100 } },
                    new ShopItemDef { id = "c", kind = Shop.Knuckles, prices = new[] { 5 } },
                },
            };
            var e = c.Validate(Vetas());
            Assert.That(e.Any(m => m.Contains("unknown veta")), Is.True);
            Assert.That(e.Any(m => m.Contains("duplicate")), Is.True);
            Assert.That(e.Any(m => m.Contains("unknown kind")), Is.True);
            Assert.That(e.Any(m => m.Contains("must not go down")), Is.True);
            Assert.That(e.Any(m => m.Contains("core items pay a core")), Is.True);
        }

        [Test] public void Closed_UntilTheFriendHasGreeted()
        {
            var shop = FileShop();
            var s = new GameState { amber = 999 };
            Assert.That(shop.Open(s), Is.False);
            Assert.That(shop.CanBuy(s, Item(shop, "grieta")), Is.EqualTo(ShopResult.Hidden));
            s.SetFlag("dlg:hola");
            Assert.That(shop.Open(s), Is.True);
        }

        [Test] public void List_GrowsWithTheStory()
        {
            var shop = FileShop();
            var s = Trader(0);
            Assert.That(shop.Visible(s).Any(i => i.id == "veta-corazon-de-vidrio"), Is.False);
            Assert.That(shop.CanBuy(s, Item(shop, "veta-corazon-de-vidrio")), Is.EqualTo(ShopResult.Hidden));
            s.SetFlag("G11:boss");
            Assert.That(shop.Visible(s).Any(i => i.id == "veta-corazon-de-vidrio"), Is.True);
        }

        [Test] public void Veta_IsBoughtOnce_OwnedNotEquipped_AndPaid()
        {
            var shop = FileShop();
            var item = Item(shop, "veta-raiz-tensa");
            int price = item.prices[0];
            var s = Trader(price);
            Assert.That(shop.Price(s, item), Is.EqualTo(price));
            Assert.That(shop.Buy(s, item, out _), Is.EqualTo(ShopResult.Ok));
            Assert.That(s.amber, Is.EqualTo(0));
            Assert.That(s.ownedVetas, Does.Contain(item.veta));
            Assert.That(s.equippedVetas, Does.Not.Contain(item.veta));
            Assert.That(shop.SoldOut(s, item), Is.True);
            Assert.That(shop.Price(s, item), Is.EqualTo(-1));
            s.amber = 9999;
            Assert.That(shop.Buy(s, item, out _), Is.EqualTo(ShopResult.SoldOut));
            Assert.That(s.amber, Is.EqualTo(9999), "a refused purchase costs nothing");
        }

        [Test] public void Veta_AlreadyOwned_IsSoldOut()
        {
            var shop = FileShop();
            var s = Trader(9999);
            s.ownedVetas.Add("raiz_tensa");
            Assert.That(shop.CanBuy(s, Item(shop, "veta-raiz-tensa")), Is.EqualTo(ShopResult.SoldOut));
        }

        [Test] public void TooPoor_ChangesNothing()
        {
            var shop = FileShop();
            var item = Item(shop, "grieta");
            var s = Trader(item.prices[0] - 1);
            Assert.That(shop.Buy(s, item, out _), Is.EqualTo(ShopResult.TooPoor));
            Assert.That(s.amber, Is.EqualTo(item.prices[0] - 1));
            Assert.That(s.extraSlots, Is.EqualTo(0));
            Assert.That(s.shopBought, Is.Empty);
        }

        [Test] public void Crack_PricesEscalate_ThenSoldOut()
        {
            var shop = FileShop(); var vetas = Vetas();
            var item = Item(shop, "grieta");
            var s = Trader(item.prices.Sum());
            int slots0 = new VetaLoadout(s, vetas).Slots;
            for (int k = 0; k < item.prices.Length; k++)
            {
                Assert.That(shop.Price(s, item), Is.EqualTo(item.prices[k]), $"purchase {k + 1}");
                Assert.That(shop.Buy(s, item, out _), Is.EqualTo(ShopResult.Ok));
            }
            Assert.That(s.amber, Is.EqualTo(0));
            Assert.That(new VetaLoadout(s, vetas).Slots, Is.EqualTo(slots0 + item.prices.Length));
            Assert.That(shop.SoldOut(s, item), Is.True);
        }

        [Test] public void Crack_SoldOut_WhenTheCracksAreAtTheirCap()
        {
            var shop = FileShop(); var vetas = Vetas();
            var s = Trader(9999);
            s.extraSlots = vetas.rules.maxSlots;
            Assert.That(shop.CanBuy(s, Item(shop, "grieta")), Is.EqualTo(ShopResult.SoldOut));
        }

        [Test] public void HeartStone_GoesThroughTheHeartStoneRules()
        {
            var shop = FileShop(); var hearts = Hearts();
            var item = Item(shop, "piedra-corazon");
            var s = Trader(9999);
            s.heartStones = hearts.fragmentsPerHeart - 1;
            int max0 = s.maxHealth;
            Assert.That(shop.Buy(s, item, out var heart), Is.EqualTo(ShopResult.Ok));
            Assert.That(heart, Is.EqualTo(HeartStoneResult.Heart));
            Assert.That(s.maxHealth, Is.EqualTo(max0 + 1));
            Assert.That(shop.Price(s, item), Is.EqualTo(item.prices[1]));
        }

        [Test] public void HeartStone_SoldOut_AtTheCap()
        {
            var shop = FileShop(); var hearts = Hearts();
            var s = Trader(9999);
            s.heartStones = hearts.MaxStones;
            Assert.That(shop.CanBuy(s, Item(shop, "piedra-corazon")), Is.EqualTo(ShopResult.SoldOut));
        }

        [Test] public void CoreItems_CostOneCore_UpToTheirTopLevel()
        {
            var shop = FileShop();
            var k = Item(shop, "nudillos");
            var s = Trader(0);
            Assert.That(shop.CanBuy(s, k), Is.EqualTo(ShopResult.NoCore));
            int max = shop.MaxLevel(Shop.Knuckles);
            s.guardianCores = max + 1;
            for (int i = 0; i < max; i++) Assert.That(shop.Buy(s, k, out _), Is.EqualTo(ShopResult.Ok));
            Assert.That(s.knuckleLevel, Is.EqualTo(max));
            Assert.That(s.guardianCores, Is.EqualTo(1));
            Assert.That(s.amber, Is.EqualTo(0), "cores, not amber");
            Assert.That(shop.Buy(s, k, out _), Is.EqualTo(ShopResult.SoldOut));
            Assert.That(shop.Buy(s, Item(shop, "coraza"), out _), Is.EqualTo(ShopResult.Ok));
            Assert.That(s.carapaceLevel, Is.EqualTo(1));
            Assert.That(s.guardianCores, Is.EqualTo(0));
        }

        [Test] public void GuardianCores_OnePerBoss_Once()
        {
            var s = new GameState();
            Assert.That(GuardianCores.Reconcile(s), Is.EqualTo(0));
            s.SetFlag("G11:boss");
            Assert.That(GuardianCores.Reconcile(s), Is.EqualTo(1));
            Assert.That(GuardianCores.Reconcile(s), Is.EqualTo(0), "idempotent");
            s.SetFlag("L8:boss"); s.SetFlag("G1:c:3,4");
            Assert.That(GuardianCores.Reconcile(s), Is.EqualTo(1));
            Assert.That(s.guardianCores, Is.EqualTo(2));
            s.guardianCores = 0; // traded
            Assert.That(GuardianCores.Reconcile(s), Is.EqualTo(0), "a traded core does not come back");
        }

        [Test] public void Purchases_SurviveTheSave()
        {
            var shop = FileShop();
            var s = Trader(9999);
            s.guardianCores = 1;
            shop.Buy(s, Item(shop, "grieta"), out _);
            shop.Buy(s, Item(shop, "veta-raiz-tensa"), out _);
            shop.Buy(s, Item(shop, "coraza"), out _);
            s.SetFlag("G11:boss"); GuardianCores.Reconcile(s);
            var back = GameState.FromJson(s.ToJson());
            Assert.That(back.shopBought, Is.EquivalentTo(s.shopBought));
            Assert.That(back.extraSlots, Is.EqualTo(1));
            Assert.That(back.carapaceLevel, Is.EqualTo(1));
            Assert.That(back.guardianCores, Is.EqualTo(1));
            Assert.That(back.coreBosses, Does.Contain("G11:boss"));
            Assert.That(shop.Price(back, Item(shop, "grieta")), Is.EqualTo(Item(shop, "grieta").prices[1]));
            Assert.That(shop.SoldOut(back, Item(shop, "veta-raiz-tensa")), Is.True);
        }

        [Test] public void OldSave_WithoutShopFields_Loads_AndGetsCoresForBeatenBosses()
        {
            // A save written before the shop (phase 1 fields only), with the first guardian beaten and fragments.
            const string old = "{\"keys\":[\"PURIFICAR\",\"LIANAS\"],\"flags\":[\"dlg:hola\",\"G11:boss\"],\"visited\":[\"G1\"],"
                + "\"fragments\":2,\"ownedVetas\":[\"latido_breve\"],\"equippedVetas\":[],\"extraSlots\":0,\"playTime\":12.5,"
                + "\"health\":5,\"maxHealth\":5,\"heartStones\":0,\"heartStoneHearts\":0,\"amber\":300,\"amberChunkRoom\":\"\","
                + "\"saveRoom\":\"G13\",\"saveX\":3.0,\"saveY\":3.0}";
            var s = GameState.FromJson(old);
            Assert.That(s.fragments, Is.EqualTo(2));
            Assert.That(s.amber, Is.EqualTo(300));
            Assert.That(GuardianCores.Reconcile(s), Is.EqualTo(1));
            var shop = FileShop();
            Assert.That(shop.Buy(s, Item(shop, "grieta"), out _), Is.EqualTo(ShopResult.Ok));
            Assert.That(shop.Buy(s, Item(shop, "nudillos"), out _), Is.EqualTo(ShopResult.Ok));
            Assert.That(s.knuckleLevel, Is.EqualTo(1));
            Assert.That(new VetaLoadout(s, Vetas()).Slots, Is.EqualTo(Vetas().rules.baseSlots + 1 + 1), "base + 2 fragments + 1 bought");
        }

        // ------------------------------------------------------------------ combat formulas (§ 11.3)
        [Test] public void Knuckles_AddDamagePerLevel_BeforeTheMultipliers()
        {
            var k = new KnuckleConfig { damagePerLevel = 1f };
            Assert.That(GolemUpgrades.Damage(1f, 0, k), Is.EqualTo(1f));
            Assert.That(GolemUpgrades.Damage(1f, 2, k), Is.EqualTo(3f));
            Assert.That(GolemUpgrades.Damage(1.6f, 1, k), Is.EqualTo(2.6f).Within(1e-5f), "a guardian: its punchDamage + 1");
            Assert.That(GolemUpgrades.StompEnemyHits(1, 1f, 0, k), Is.EqualTo(1));
            Assert.That(GolemUpgrades.StompEnemyHits(1, 1f, 1, k), Is.EqualTo(2));
            Assert.That(GolemUpgrades.StompEnemyHits(1, 2f, 1, k), Is.EqualTo(4), "Talón de roca doubles the whole stomp");
        }

        [Test] public void Knuckles_HitsFillTheCore_OnlyWithTheItem()
        {
            var k = new KnuckleConfig { coreGainPerHit = 0.04f };
            Assert.That(GolemUpgrades.HitCoreGain(0, k), Is.EqualTo(0f));
            Assert.That(GolemUpgrades.HitCoreGain(3, k), Is.EqualTo(0.12f).Within(1e-5f));
        }

        [Test] public void Carapace_StrongHitsLoseDamage_NeverBelowTheFloor()
        {
            var c = new CarapaceConfig { strongHit = 2, reductionPerLevel = 1, minDamage = 1 };
            Assert.That(GolemUpgrades.DamageTaken(1, 4, c), Is.EqualTo(1), "a weak hit is not reduced");
            Assert.That(GolemUpgrades.DamageTaken(0, 4, c), Is.EqualTo(0));
            Assert.That(GolemUpgrades.DamageTaken(3, 0, c), Is.EqualTo(3));
            Assert.That(GolemUpgrades.DamageTaken(3, 1, c), Is.EqualTo(2));
            Assert.That(GolemUpgrades.DamageTaken(3, 2, c), Is.EqualTo(1));
            Assert.That(GolemUpgrades.DamageTaken(3, 4, c), Is.EqualTo(1), "never below minDamage");
        }

        [Test] public void Carapace_FirstHitWhileGathering_DoesNotInterrupt()
        {
            var c = new CarapaceConfig { steadyFromLevel = 1 };
            Assert.That(GolemUpgrades.SteadyGather(0, false, c), Is.False);
            Assert.That(GolemUpgrades.SteadyGather(1, false, c), Is.True);
            Assert.That(GolemUpgrades.SteadyGather(1, true, c), Is.False, "only the first hit");
        }

        // ---------------------------------------------------------------- § 13 (decided by recommendation 2026-12-04)

        [Test] public void RequestItems_AppearOnlyOnceTheFriendsRequestIsFulfilled() // § 13.11
        {
            var shop = FileShop();
            var s = Trader(1000);
            var luz = Item(shop, "veta-luz-de-piedra"); var brote = Item(shop, "veta-brote");
            Assert.That(shop.Visible(s), Has.No.Member(luz).And.No.Member(brote));
            Assert.That(shop.CanBuy(s, luz), Is.EqualTo(ShopResult.Hidden));
            s.SetFlag(Camp.SaidFlag("pide-piedra")); // asked is not enough
            Assert.That(shop.Visible(s), Has.No.Member(luz));
            s.SetFlag(Camp.SaidFlag("trae-piedra"));
            Assert.That(shop.Visible(s), Has.Member(luz).And.No.Member(brote));
            s.SetFlag(Camp.SaidFlag("trae-semilla"));
            Assert.That(shop.Visible(s), Has.Member(luz).And.Member(brote));
            Assert.That(shop.CanBuy(s, brote), Is.EqualTo(ShopResult.Ok));
        }

        [Test] public void EveryRequestOfTheCamp_AddsOneOrTwoItems() // § 13.11 "1-2 objetos por petición"
        {
            var cfg = FileConfig();
            var camp = CampConfig.FromJson(Data("campamento.json"));
            Assert.That(camp.requests, Is.Not.Empty);
            foreach (var r in camp.requests)
            {
                string flag = "flag:" + Camp.SaidFlag(r.deliver);
                int n = cfg.items.Count(i => i.need.Contains(flag));
                Assert.That(n, Is.InRange(1, 2), r.id);
            }
        }

        [Test] public void NoGlyphInkNorLantern_OnTheList() // § 13.8 (markers are free), § 13.9 (no Farolillo for now)
        {
            foreach (var i in FileConfig().items)
            {
                string text = (i.id + " " + i.name).ToLowerInvariant();
                Assert.That(text, Does.Not.Contain("tinta").And.Not.Contain("glifo").And.Not.Contain("farol"), i.id);
            }
        }
    }
}
