using System;
using System.Collections.Generic;
using UnityEngine;

// The friend's shop and the guardians' cores (design/sistemas/economia-y-mejoras.md § 3, § 9 steps 2-3 and § 11.3).
// Pure rules over GameState; stock, prices and the two core items' numbers in Assets/Nucleo/Data/tienda.json.
// The screen is Nucleo.World.ShopScreen; combat reads GolemUpgrades where damage is computed (ZoneGame, Enemy, guardians).
namespace Nucleo.Gameplay
{
    /// <summary>One line of the friend's list (tienda.json "items").</summary>
    [Serializable]
    public sealed class ShopItemDef
    {
        /// <summary>Stable id, saved in <see cref="GameState.shopBought"/> once per purchase.</summary>
        public string id = "";
        /// <summary>What it is: "veta", "grieta" (+1 crack), "corazon" (a heart stone), "nudillos" or "coraza" (core items).</summary>
        public string kind = "";
        /// <summary>For kind "veta": the veta id of vetas.json (name and text come from there).</summary>
        public string veta = "";
        /// <summary>Display name and text for kinds that are not vetas (Spanish).</summary>
        public string name = "", desc = "";
        /// <summary>Amber price of each purchase in order; its length is the stock (a veta: one price). Core items pay
        /// one núcleo de guardián per level and leave this empty.</summary>
        public int[] prices = Array.Empty<int>();
        /// <summary>Conditions to appear on the list ("KEY" or "flag:ID", like the dialogue): the list grows with the story (§ 3).</summary>
        public string[] need = Array.Empty<string>();
    }

    /// <summary>The numbers of Nudillos de magma (§ 11.3, strength).</summary>
    [Serializable]
    public sealed class KnuckleConfig
    {
        /// <summary>Most levels.</summary>
        public int maxLevel = 4;
        /// <summary>Damage added per level to the punch and the stomp, in the target's punch units (a small enemy: hits;
        /// a guardian: its health points, where a bare punch is its punchDamage).</summary>
        public float damagePerLevel = 1f;
        /// <summary>On a boss each level multiplies the punch (and the stomp) by 1 + this instead (roadmap 0j, 2026-12-07):
        /// a flat +1 on the new, lower boss punchDamage (1.2-1.8) would let 4 levels cut a fight to a third.</summary>
        public float bossMultPerLevel = 0.15f;
        /// <summary>Chest-core light (0-1 of a full core) each landed hit gives per level ("pegar más es curarse antes").</summary>
        public float coreGainPerHit = 0.04f;
    }

    /// <summary>The numbers of Coraza de basalto (§ 11.3, defence).</summary>
    [Serializable]
    public sealed class CarapaceConfig
    {
        /// <summary>Most levels.</summary>
        public int maxLevel = 4;
        /// <summary>A hit counts as strong from this damage on (health units; the game's smallest unit is "medio corazón").</summary>
        public int strongHit = 2;
        /// <summary>Damage taken off a strong hit per level.</summary>
        public int reductionPerLevel = 1;
        /// <summary>A strong hit never deals less than this.</summary>
        public int minDamage = 1;
        /// <summary>Level from which the first hit while gathering (Recogerse) does not interrupt it.</summary>
        public int steadyFromLevel = 1;
    }

    /// <summary>tienda.json (economia-y-mejoras.md § 3 and § 11.3).</summary>
    [Serializable]
    public sealed class ShopConfig
    {
        /// <summary>Conditions for the friend to trade at all (after his greeting).</summary>
        public string[] unlock = Array.Empty<string>();
        /// <summary>The list, in display order.</summary>
        public ShopItemDef[] items = Array.Empty<ShopItemDef>();
        /// <summary>Nudillos de magma.</summary>
        public KnuckleConfig knuckles = new();
        /// <summary>Coraza de basalto.</summary>
        public CarapaceConfig carapace = new();
        /// <summary>Screen sounds: a purchase, and a refusal (too poor, sold out).</summary>
        public string buySound = "amber_recover", refuseSound = "resist";

        /// <summary>Reads tienda.json over the defaults (null/empty = defaults).</summary>
        public static ShopConfig FromJson(string json)
        {
            var c = new ShopConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.unlock ??= Array.Empty<string>();
            c.items ??= Array.Empty<ShopItemDef>();
            c.knuckles ??= new KnuckleConfig();
            c.carapace ??= new CarapaceConfig();
            foreach (var i in c.items) { if (i == null) continue; i.prices ??= Array.Empty<int>(); i.need ??= Array.Empty<string>(); }
            return c;
        }

        /// <summary>Finds an item by id, or null.</summary>
        public ShopItemDef Find(string id) => Array.Find(items, i => i != null && i.id == id);

        /// <summary>Checks the data against the vetas catalogue. Empty = valid.</summary>
        public List<string> Validate(VetaCatalog vetas)
        {
            var e = new List<string>();
            var ids = new HashSet<string>();
            foreach (var i in items)
            {
                if (i == null) { e.Add("null item"); continue; }
                if (string.IsNullOrEmpty(i.id) || !ids.Add(i.id)) e.Add($"item '{i.id}': empty or duplicate id");
                if (!Shop.IsKind(i.kind)) e.Add($"{i.id}: unknown kind '{i.kind}'");
                if (i.kind == Shop.Veta && vetas?.Find(i.veta) == null) e.Add($"{i.id}: unknown veta '{i.veta}'");
                if (i.kind != Shop.Veta && !Shop.IsCoreItem(i.kind) && string.IsNullOrWhiteSpace(i.name)) e.Add($"{i.id}: no name");
                if (Shop.IsCoreItem(i.kind)) { if (i.prices.Length > 0) e.Add($"{i.id}: core items pay a core, not amber"); }
                else if (i.prices.Length == 0) e.Add($"{i.id}: no price");
                if (i.kind == Shop.Veta && i.prices.Length != 1) e.Add($"{i.id}: a veta has exactly one price");
                foreach (var p in i.prices) if (p < 1 || p > 9999) e.Add($"{i.id}: price {p} outside [1, 9999]");
                for (int k = 1; k < i.prices.Length; k++) if (i.prices[k] < i.prices[k - 1]) e.Add($"{i.id}: prices must not go down");
            }
            if (knuckles.maxLevel < 1 || knuckles.maxLevel > 10) e.Add("knuckles.maxLevel outside [1, 10]");
            if (knuckles.damagePerLevel <= 0f || knuckles.damagePerLevel > 3f) e.Add("knuckles.damagePerLevel outside (0, 3]");
            if (knuckles.coreGainPerHit < 0f || knuckles.coreGainPerHit > 0.25f) e.Add("knuckles.coreGainPerHit outside [0, 0.25]");
            if (carapace.maxLevel < 1 || carapace.maxLevel > 10) e.Add("carapace.maxLevel outside [1, 10]");
            if (carapace.minDamage < 1) e.Add("carapace.minDamage must be >= 1");
            if (carapace.strongHit <= carapace.minDamage) e.Add("carapace.strongHit must be above minDamage");
            if (carapace.reductionPerLevel < 1) e.Add("carapace.reductionPerLevel must be >= 1");
            return e;
        }
    }

    /// <summary>Why a purchase did or did not happen.</summary>
    public enum ShopResult
    {
        /// <summary>Bought.</summary>
        Ok,
        /// <summary>Nothing left (stock spent, veta owned, cracks or hearts at their cap, item at its top level).</summary>
        SoldOut,
        /// <summary>Not enough amber.</summary>
        TooPoor,
        /// <summary>No núcleo de guardián to trade.</summary>
        NoCore,
        /// <summary>Not on the list now (unknown, or its conditions do not hold).</summary>
        Hidden,
    }

    /// <summary>The friend's trade rules over a state (economia-y-mejoras.md § 3 and § 11.3).</summary>
    public sealed class Shop
    {
        /// <summary>Item kinds.</summary>
        public const string Veta = "veta", Crack = "grieta", HeartStone = "corazon", Knuckles = "nudillos", Carapace = "coraza";

        /// <summary>True for a known kind.</summary>
        public static bool IsKind(string k) => k is Veta or Crack or HeartStone or Knuckles or Carapace;
        /// <summary>True for the two items paid with a núcleo de guardián.</summary>
        public static bool IsCoreItem(string k) => k is Knuckles or Carapace;

        readonly ShopConfig cfg;
        readonly VetaCatalog vetas;
        readonly HeartStoneConfig hearts;

        /// <summary>The rules over the shop data, the vetas catalogue (names, crack cap) and the heart-stone config (cap).</summary>
        public Shop(ShopConfig config, VetaCatalog vetas, HeartStoneConfig hearts)
        {
            cfg = config ?? new ShopConfig();
            this.vetas = vetas ?? new VetaCatalog();
            this.hearts = hearts ?? new HeartStoneConfig();
        }

        /// <summary>The data.</summary>
        public ShopConfig Config => cfg;

        /// <summary>Fills the lists an old save (from before the shop) lacks.</summary>
        public static void Ensure(GameState s)
        {
            s.shopBought ??= new List<string>();
            s.coreBosses ??= new List<string>();
            s.ownedVetas ??= new List<string>();
            s.equippedVetas ??= new List<string>();
        }

        static bool AllHold(GameState s, string[] conds)
        {
            if (conds == null) return true;
            foreach (var c in conds) if (!string.IsNullOrEmpty(c) && !DialogueDef.Holds(s, c)) return false;
            return true;
        }

        /// <summary>True once the friend trades (tienda.json "unlock").</summary>
        public bool Open(GameState s) => AllHold(s, cfg.unlock);

        /// <summary>The items on the list now, in order (conditions hold; sold-out ones stay, marked).</summary>
        public List<ShopItemDef> Visible(GameState s)
        {
            var l = new List<ShopItemDef>();
            foreach (var i in cfg.items) if (i != null && IsKind(i.kind) && AllHold(s, i.need)) l.Add(i);
            return l;
        }

        /// <summary>Times <paramref name="item"/> was bought in this save.</summary>
        public static int Bought(GameState s, ShopItemDef item)
        {
            Ensure(s);
            int n = 0;
            foreach (var b in s.shopBought) if (b == item.id) n++;
            return n;
        }

        /// <summary>Current level of a core item (0 for anything else).</summary>
        public static int Level(GameState s, string kind) => kind == Knuckles ? Math.Max(0, s.knuckleLevel) : kind == Carapace ? Math.Max(0, s.carapaceLevel) : 0;

        /// <summary>Top level of a core item.</summary>
        public int MaxLevel(string kind) => kind == Knuckles ? cfg.knuckles.maxLevel : kind == Carapace ? cfg.carapace.maxLevel : 0;

        /// <summary>True when nothing of <paramref name="item"/> is left to get.</summary>
        public bool SoldOut(GameState s, ShopItemDef item)
        {
            switch (item.kind)
            {
                case Veta: return s.ownedVetas != null && s.ownedVetas.Contains(item.veta) || Bought(s, item) >= 1;
                case Crack: return Bought(s, item) >= item.prices.Length || new VetaLoadout(s, vetas).Slots >= vetas.rules.maxSlots;
                case HeartStone: return Bought(s, item) >= item.prices.Length || HeartStones.AtCap(s.heartStones, hearts);
                case Knuckles: case Carapace: return Level(s, item.kind) >= MaxLevel(item.kind);
                default: return true;
            }
        }

        /// <summary>Amber price of the next purchase of <paramref name="item"/>: the escalating list in order; 0 for core
        /// items; -1 when sold out.</summary>
        public int Price(GameState s, ShopItemDef item)
        {
            if (SoldOut(s, item)) return -1;
            if (IsCoreItem(item.kind)) return 0;
            int n = Bought(s, item);
            return item.prices.Length == 0 ? -1 : item.prices[Math.Min(n, item.prices.Length - 1)];
        }

        /// <summary>Whether <paramref name="item"/> can be bought now (without buying).</summary>
        public ShopResult CanBuy(GameState s, ShopItemDef item)
        {
            Ensure(s);
            if (item == null || !IsKind(item.kind) || !AllHold(s, item.need) || !Open(s)) return ShopResult.Hidden;
            if (SoldOut(s, item)) return ShopResult.SoldOut;
            if (IsCoreItem(item.kind)) return s.guardianCores >= 1 ? ShopResult.Ok : ShopResult.NoCore;
            return Amber.CanAfford(s, Price(s, item)) ? ShopResult.Ok : ShopResult.TooPoor;
        }

        /// <summary>
        /// Buys <paramref name="item"/>: pays (amber, or one núcleo de guardián) and gives it — a veta to the owned list
        /// (not equipped), +1 crack (<see cref="GameState.extraSlots"/>), one heart stone through
        /// <see cref="HeartStones.Collect"/> (<paramref name="heart"/> tells whether it completed a heart), or one level of
        /// a core item. Nothing changes unless the result is <see cref="ShopResult.Ok"/>.
        /// </summary>
        public ShopResult Buy(GameState s, ShopItemDef item, out HeartStoneResult heart)
        {
            heart = HeartStoneResult.Capped;
            var r = CanBuy(s, item);
            if (r != ShopResult.Ok) return r;
            if (IsCoreItem(item.kind)) s.guardianCores--;
            else if (!Amber.Spend(s, Price(s, item))) return ShopResult.TooPoor;
            switch (item.kind)
            {
                case Veta: new VetaLoadout(s, vetas).Grant(item.veta); break;
                case Crack: s.extraSlots = Math.Max(0, s.extraSlots) + 1; break;
                case HeartStone: heart = HeartStones.Collect(s, hearts); break;
                case Knuckles: s.knuckleLevel = Level(s, Knuckles) + 1; break;
                case Carapace: s.carapaceLevel = Level(s, Carapace) + 1; break;
            }
            s.shopBought.Add(item.id);
            return ShopResult.Ok;
        }
    }

    /// <summary>The núcleos de guardián (§ 11.3): every boss beaten gives one, once.</summary>
    public static class GuardianCores
    {
        /// <summary>Suffix of the world flag a beaten boss sets ("G11:boss").</summary>
        public const string BossSuffix = ":boss";

        /// <summary>
        /// Gives one core per beaten boss not paid yet (its flag set, its id not in <see cref="GameState.coreBosses"/>).
        /// Idempotent; run when a boss falls and after loading a save (an old save with bosses beaten gets their cores).
        /// Returns the cores given now.
        /// </summary>
        public static int Reconcile(GameState s)
        {
            Shop.Ensure(s);
            int given = 0;
            foreach (var f in s.flags)
            {
                if (f == null || !f.EndsWith(BossSuffix, StringComparison.Ordinal) || s.coreBosses.Contains(f)) continue;
                s.coreBosses.Add(f);
                s.guardianCores = Math.Max(0, s.guardianCores) + 1;
                given++;
            }
            return given;
        }
    }

    /// <summary>The two core items in combat (§ 11.3). Pure formulas; the callers sit where damage is computed.</summary>
    public static class GolemUpgrades
    {
        /// <summary>Nudillos: a punch or stomp of base damage <paramref name="baseDamage"/> (the target's units) with
        /// <paramref name="level"/> levels: base + level × damagePerLevel (multipliers of vetas and the finisher go on top).</summary>
        public static float Damage(float baseDamage, int level, KnuckleConfig k) => baseDamage + Math.Max(0, level) * k.damagePerLevel;

        /// <summary>Nudillos on a boss: its <paramref name="punchDamage"/> × (1 + level × bossMultPerLevel) (roadmap 0j).</summary>
        public static float BossDamage(float punchDamage, int level, KnuckleConfig k) => punchDamage * (1f + Math.Max(0, level) * Math.Max(0f, k.bossMultPerLevel));

        /// <summary>Nudillos: whole hits a stomp deals to a small enemy: round((stompHits + bonus) × the stomp vetas), at least 1.</summary>
        public static int StompEnemyHits(float stompHits, float stompDamageMul, int level, KnuckleConfig k)
            => Math.Max(1, Mathf.RoundToInt(Damage(stompHits, level, k) * stompDamageMul));

        /// <summary>Nudillos: chest-core light a landed hit gives (0 without the item).</summary>
        public static float HitCoreGain(int level, KnuckleConfig k) => Math.Max(0, level) * Math.Max(0f, k.coreGainPerHit);

        /// <summary>Coraza: damage actually taken from a hit of <paramref name="amount"/> (after the vetas): a strong hit
        /// loses reductionPerLevel per level, never below minDamage; weaker hits and 0 are unchanged.</summary>
        public static int DamageTaken(int amount, int level, CarapaceConfig c)
        {
            if (amount < c.strongHit || level <= 0) return amount;
            return Math.Max(c.minDamage, amount - level * c.reductionPerLevel);
        }

        /// <summary>Coraza: true if a hit while gathering (Recogerse) must not interrupt it — the item is on and this
        /// gathering has not taken its first hit yet.</summary>
        public static bool SteadyGather(int level, bool firstHitSpent, CarapaceConfig c)
            => level >= Math.Max(1, c.steadyFromLevel) && !firstHitSpent;
    }
}
