using System;
using System.Collections.Generic;
using UnityEngine;

// Heart stones (design/sistemas/piedras-de-corazon.md): fragments hidden as exploration rewards; several of them form a
// new heart. Pure rules over GameState; values in Assets/Nucleo/Data/piedras-corazon.json. The veta bonus (Corteza) is
// added on top by VetaLoadout.MaxHealth and is not part of the cap.
namespace Nucleo.Gameplay
{
    /// <summary>Sound hooks of piedras-corazon.json.</summary>
    [Serializable]
    public sealed class HeartStoneSounds
    {
        /// <summary>Clip for a loose stone and for the stone that completes a heart.</summary>
        public string stone = "heart_stone", heart = "heart_stone_full";
        /// <summary>Their volumes (0..1).</summary>
        public float stoneVolume = 0.8f, heartVolume = 0.9f;
    }

    /// <summary>piedras-corazon.json (piedras-de-corazon.md § 7).</summary>
    [Serializable]
    public sealed class HeartStoneConfig
    {
        /// <summary>Stones that form one heart.</summary>
        public int fragmentsPerHeart = 3;
        /// <summary>Most hearts the stones can add (the veta bonus is apart).</summary>
        public int maxExtraHearts = 4;
        /// <summary>Completing a heart heals to full.</summary>
        public bool healOnHeart = true;
        /// <summary>Seconds the pickup notice stays on screen.</summary>
        public float toastSeconds = 4f;
        /// <summary>Sound hooks.</summary>
        public HeartStoneSounds sounds = new();

        /// <summary>Most stones that count: <see cref="fragmentsPerHeart"/> × <see cref="maxExtraHearts"/>.</summary>
        public int MaxStones => Math.Max(1, fragmentsPerHeart) * Math.Max(0, maxExtraHearts);

        /// <summary>Reads piedras-corazon.json over the defaults (null/empty = defaults).</summary>
        public static HeartStoneConfig FromJson(string json)
        {
            var c = new HeartStoneConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.sounds ??= new HeartStoneSounds();
            return c;
        }

        /// <summary>Checks every value against its sane range (§ 7). Empty = valid.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (fragmentsPerHeart < 2 || fragmentsPerHeart > 5) e.Add($"fragmentsPerHeart {fragmentsPerHeart} outside [2, 5]");
            if (maxExtraHearts < 0 || maxExtraHearts > 6) e.Add($"maxExtraHearts {maxExtraHearts} outside [0, 6]");
            if (float.IsNaN(toastSeconds) || toastSeconds < 1f || toastSeconds > 8f) e.Add($"toastSeconds {toastSeconds} outside [1, 8]");
            if (string.IsNullOrEmpty(sounds.stone) || string.IsNullOrEmpty(sounds.heart)) e.Add("sounds.stone and sounds.heart must name a clip");
            if (sounds.stoneVolume < 0f || sounds.stoneVolume > 1f || sounds.heartVolume < 0f || sounds.heartVolume > 1f) e.Add("sound volumes outside [0, 1]");
            return e;
        }
    }

    /// <summary>What picking up a heart stone did.</summary>
    public enum HeartStoneResult
    {
        /// <summary>Nothing: the cap was already reached.</summary>
        Capped,
        /// <summary>One more loose stone.</summary>
        Stone,
        /// <summary>The stone completed a heart: max health went up.</summary>
        Heart,
    }

    /// <summary>The heart-stone rules (piedras-de-corazon.md § 3 and § 4).</summary>
    public static class HeartStones
    {
        /// <summary>The reward key rooms give (`gives` / `gifts` in tools/design/salas_*.py).</summary>
        public const string Key = "PIEDRA_CORAZON";

        /// <summary>Stones that count: the collected ones, never above the cap.</summary>
        public static int Counted(int stones, HeartStoneConfig c) => Mathf.Clamp(stones, 0, c.MaxStones);
        /// <summary>Hearts formed by <paramref name="stones"/> stones.</summary>
        public static int Hearts(int stones, HeartStoneConfig c) => Counted(stones, c) / Math.Max(1, c.fragmentsPerHeart);
        /// <summary>Loose stones towards the next heart (0 once the cap is reached).</summary>
        public static int Loose(int stones, HeartStoneConfig c) => Counted(stones, c) % Math.Max(1, c.fragmentsPerHeart);
        /// <summary>True when no more stones count.</summary>
        public static bool AtCap(int stones, HeartStoneConfig c) => stones >= c.MaxStones;

        /// <summary>
        /// Brings <paramref name="state"/> in line with its stones: clamps them to the cap and raises maxHealth by the
        /// hearts not granted yet (never lowers it). Idempotent; run after loading a save or forcing state. Does not
        /// heal. Returns the hearts granted now.
        /// </summary>
        public static int Reconcile(GameState state, HeartStoneConfig c)
        {
            state.heartStones = Counted(state.heartStones, c);
            int owed = Hearts(state.heartStones, c) - Math.Max(0, state.heartStoneHearts);
            if (owed <= 0) return 0;
            state.maxHealth += owed;
            state.heartStoneHearts += owed;
            return owed;
        }

        /// <summary>
        /// The golem picks up one stone. At the cap nothing changes; otherwise the stone is counted and, if it completes
        /// a heart, maxHealth goes up by one and (config) health is filled to maxHealth. The caller tops health up to
        /// the veta-adjusted maximum (<see cref="VetaLoadout.MaxHealth"/>).
        /// </summary>
        public static HeartStoneResult Collect(GameState state, HeartStoneConfig c)
        {
            Reconcile(state, c);
            if (AtCap(state.heartStones, c)) return HeartStoneResult.Capped;
            state.heartStones++;
            if (Reconcile(state, c) == 0) return HeartStoneResult.Stone;
            if (c.healOnHeart) state.health = state.maxHealth;
            return HeartStoneResult.Heart;
        }

        /// <summary>How many stones the rooms of <paramref name="zone"/> give (room `gives` and altar `gifts`).</summary>
        public static int CountInZone(ZoneDef zone)
        {
            int n = 0;
            if (zone?.rooms == null) return 0;
            foreach (var r in zone.rooms)
            {
                if (r.gives != null) foreach (var k in r.gives) if (k == Key) n++;
                if (r.gifts != null) foreach (var g in r.gifts) if (g.gives != null) foreach (var k in g.gives) if (k == Key) n++;
            }
            return n;
        }
    }
}
