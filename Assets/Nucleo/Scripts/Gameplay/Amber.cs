using System;
using System.Collections.Generic;
using UnityEngine;

// Amber, the game's currency (design/sistemas/economia-y-mejoras.md § 2, § 9 step 1 and § 11.1): what the corruption held
// prisoner and the healed world gives back. Pure rules over GameState; values in Assets/Nucleo/Data/ambar.json.
// The friend's shop (§ 3, next phase) spends through Amber.CanAfford / Amber.Spend.
namespace Nucleo.Gameplay
{
    /// <summary>Sound hooks of ambar.json.</summary>
    [Serializable]
    public sealed class AmberSounds
    {
        /// <summary>A drop reaching the golem, and the chunk broken open to take the amber back.</summary>
        public string pick = "amber_pick", recover = "amber_recover";
        /// <summary>Their volumes (0..1).</summary>
        public float pickVolume = 0.6f, recoverVolume = 0.9f;
    }

    /// <summary>ambar.json (economia-y-mejoras.md § 2).</summary>
    [Serializable]
    public sealed class AmberConfig
    {
        /// <summary>Amber an undone enemy gives (inclusive range).</summary>
        public int enemyMin = 1, enemyMax = 3;
        /// <summary>Amber the first purification of a node or a big crust gives (inclusive range).</summary>
        public int cleanseMin = 5, cleanseMax = 10;
        /// <summary>Cells a plain crust ('c') needs to count as big; deep roots ('D', 'n') and nodes ('N') always count.</summary>
        public int bigCrustCells = 6;
        /// <summary>Most amber carried (§ 2 "Tope": later it grows with the cracks; for now a plain cap).</summary>
        public int maxCarried = 9999;
        /// <summary>Most drops flown to the golem for one reward (each carries a share of the amount).</summary>
        public int maxDrops = 8;
        /// <summary>Seconds a drop hangs where it popped out before flying, and seconds of the flight.</summary>
        public float dropHang = 0.35f, dropFlight = 0.45f;
        /// <summary>Initial speed (m/s) of a drop popping out of what gave it.</summary>
        public float dropPop = 4f;
        /// <summary>Seconds of one beat of the chunk's light, and its emission at rest and at the top of the beat.</summary>
        public float chunkBeat = 1.6f, chunkGlowMin = 0.35f, chunkGlowMax = 1.4f;
        /// <summary>Seconds the HUD counter stays lit after it changes.</summary>
        public float hudFlash = 0.6f;
        /// <summary>Sound hooks.</summary>
        public AmberSounds sounds = new();

        /// <summary>Reads ambar.json over the defaults (null/empty = defaults).</summary>
        public static AmberConfig FromJson(string json)
        {
            var c = new AmberConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.sounds ??= new AmberSounds();
            return c;
        }

        /// <summary>Checks every value against its sane range. Empty = valid.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (enemyMin < 0 || enemyMax < enemyMin || enemyMax > 50) e.Add($"enemy range [{enemyMin}, {enemyMax}] invalid (0 <= min <= max <= 50)");
            if (cleanseMin < 0 || cleanseMax < cleanseMin || cleanseMax > 200) e.Add($"cleanse range [{cleanseMin}, {cleanseMax}] invalid (0 <= min <= max <= 200)");
            if (bigCrustCells < 1 || bigCrustCells > 100) e.Add($"bigCrustCells {bigCrustCells} outside [1, 100]");
            if (maxCarried < 1) e.Add($"maxCarried {maxCarried} must be >= 1");
            if (maxDrops < 1 || maxDrops > 30) e.Add($"maxDrops {maxDrops} outside [1, 30]");
            if (dropHang < 0f || dropHang > 2f || dropFlight < 0.05f || dropFlight > 3f) e.Add("dropHang/dropFlight outside [0, 2] / [0.05, 3]");
            if (chunkBeat < 0.2f || chunkBeat > 6f) e.Add($"chunkBeat {chunkBeat} outside [0.2, 6]");
            if (chunkGlowMin < 0f || chunkGlowMax < chunkGlowMin) e.Add("chunk glow: 0 <= chunkGlowMin <= chunkGlowMax");
            if (string.IsNullOrEmpty(sounds.pick) || string.IsNullOrEmpty(sounds.recover)) e.Add("sounds.pick and sounds.recover must name a clip");
            if (sounds.pickVolume < 0f || sounds.pickVolume > 1f || sounds.recoverVolume < 0f || sounds.recoverVolume > 1f) e.Add("sound volumes outside [0, 1]");
            return e;
        }
    }

    /// <summary>What dying did to the amber (§ 11.1).</summary>
    public readonly struct AmberDeath
    {
        /// <summary>Amber left in the new chunk (0: nothing was carried, no chunk).</summary>
        public readonly int left;
        /// <summary>Amber of the older chunk, lost because the golem fell again before taking it back.</summary>
        public readonly int lost;
        /// <summary>Builds the result.</summary>
        public AmberDeath(int left, int lost) { this.left = left; this.lost = lost; }
    }

    /// <summary>The amber rules (economia-y-mejoras.md § 2 and § 11.1).</summary>
    public static class Amber
    {
        /// <summary>An integer in [min, max] picked by <paramref name="u"/> in [0, 1) (the caller owns the randomness).</summary>
        public static int Roll(int min, int max, float u)
        {
            if (max <= min) return Math.Max(0, min);
            int n = min + (int)Math.Floor(Mathf.Clamp01(u) * (max - min + 1));
            return Math.Max(0, Math.Min(max, n));
        }

        /// <summary>Amber an undone enemy gives.</summary>
        public static int EnemyDrop(AmberConfig c, float u) => Roll(c.enemyMin, c.enemyMax, u);

        /// <summary>True for corruption that pays when first purified: nodes, deep roots and crusts of
        /// <see cref="AmberConfig.bigCrustCells"/> cells or more.</summary>
        public static bool IsBig(char kind, int cells, AmberConfig c) => kind switch
        {
            'N' or 'D' or 'n' => true,
            'c' => cells >= c.bigCrustCells,
            _ => false,
        };

        /// <summary>Amber the purification of corruption <paramref name="id"/> gives: only the first time (its flag not
        /// set yet; the caller sets it after) and only if it is big. Call it before setting the flag.</summary>
        public static int CleanseDrop(GameState s, string id, char kind, int cells, AmberConfig c, float u)
        {
            if (string.IsNullOrEmpty(id) || s.Flag(id) || !IsBig(kind, cells, c)) return 0;
            return Roll(c.cleanseMin, c.cleanseMax, u);
        }

        /// <summary>Adds amber up to the cap; returns what was actually added.</summary>
        public static int Add(GameState s, int n, AmberConfig c)
        {
            if (n <= 0) return 0;
            s.amber = Math.Max(0, s.amber);
            int added = Math.Max(0, Math.Min(n, c.maxCarried - s.amber));
            s.amber += added;
            return added;
        }

        /// <summary>True if <paramref name="price"/> can be paid (the shop, § 3).</summary>
        public static bool CanAfford(GameState s, int price) => price >= 0 && s.amber >= price;

        /// <summary>Pays <paramref name="price"/>; false (and nothing changes) if there is not enough.</summary>
        public static bool Spend(GameState s, int price)
        {
            if (!CanAfford(s, price)) return false;
            s.amber -= price;
            return true;
        }

        /// <summary>True while a chunk of the golem holds amber somewhere.</summary>
        public static bool HasChunk(GameState s) => !string.IsNullOrEmpty(s.amberChunkRoom) && s.amberChunkAmount > 0;

        /// <summary>True if the chunk lies in <paramref name="room"/>.</summary>
        public static bool ChunkIn(GameState s, string room) => HasChunk(s) && s.amberChunkRoom == room;

        /// <summary>
        /// The golem fell at (<paramref name="x"/>, <paramref name="y"/>) of <paramref name="room"/>: an older chunk is
        /// lost, and the amber carried stays there in a new chunk ("una lasca del gigante"). Nothing carried: no new
        /// chunk (the older one is still lost: falling again before going back always costs it).
        /// </summary>
        public static AmberDeath Die(GameState s, string room, float x, float y)
        {
            int lost = HasChunk(s) ? s.amberChunkAmount : 0;
            ClearChunk(s);
            int left = Math.Max(0, s.amber);
            s.amber = 0;
            if (left > 0 && !string.IsNullOrEmpty(room))
            {
                s.amberChunkRoom = room; s.amberChunkX = x; s.amberChunkY = y; s.amberChunkAmount = left;
            }
            else left = 0;
            return new AmberDeath(left, lost);
        }

        /// <summary>One punch breaks the chunk: all its amber comes back (over the cap too: nothing earned is lost).
        /// Returns the amount (0 if there was no chunk).</summary>
        public static int Recover(GameState s)
        {
            if (!HasChunk(s)) return 0;
            int n = s.amberChunkAmount;
            ClearChunk(s);
            s.amber = Math.Max(0, s.amber) + n;
            return n;
        }

        /// <summary>Splits <paramref name="amount"/> into at most <paramref name="maxDrops"/> drops (sizes differ by at
        /// most 1, largest first); empty for 0.</summary>
        public static int[] Drops(int amount, int maxDrops)
        {
            if (amount <= 0) return Array.Empty<int>();
            int n = Math.Max(1, Math.Min(amount, maxDrops));
            var d = new int[n];
            for (int i = 0; i < n; i++) d[i] = amount / n + (i < amount % n ? 1 : 0);
            return d;
        }

        static void ClearChunk(GameState s) { s.amberChunkRoom = ""; s.amberChunkX = 0f; s.amberChunkY = 0f; s.amberChunkAmount = 0; }
    }
}
