using System;
using System.Collections.Generic;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// How much of the game a save has seen, as a percentage (shown on each save slot). Every item weighs the same:
    /// a room visited, an ability recovered, a core fragment, a veta found, a boss purified, a trace of history found
    /// (design/narrativa/mundo-vivo.md B.4: taken, read with LEER, or its echo seen). Totals come from the zone files and
    /// the vetas catalogue, so the number grows with the game instead of being hand-kept.
    /// </summary>
    public static class Completion
    {
        /// <summary>The abilities that count (keys that change how the giant moves or purifies).</summary>
        public static readonly string[] Abilities = { "PURIFICAR", "LIANAS", "LEER", "ESQUIVE", "FUERZA", "SETAS", "CARGA", "PISOTON", "TREPAR", "LANZAR", "AGUA" };

        /// <summary>The prologue (El Pueblo) is played once on the way in: it does not count towards completion.</summary>
        public const string PrologueZone = "P";

        /// <summary>Esquirlas de memoria in <paramref name="zones"/>: counted from the room altars and gifts
        /// (<see cref="Inventory.ShardTotal"/>), never hand-kept (it was a constant 7 while the world had 11).</summary>
        public static int Fragments(IEnumerable<ZoneDef> zones) => Inventory.ShardTotal(zones);

        /// <summary>Percentage 0–100 (floored) of <paramref name="s"/> over the given zones and veta count.</summary>
        public static int Percent(GameState s, IEnumerable<ZoneDef> zones, int vetaCount)
        {
            if (s == null) return 0;
            int have = 0, total = 0;
            foreach (var z in zones)
            {
                if (z?.rooms == null || z.zone == PrologueZone) continue;
                foreach (var r in z.rooms)
                {
                    total++; if (s.visited.Contains(r.id)) have++;
                    if (r.boss) { total++; if (s.Flag(r.id + ":boss")) have++; }
                }
            }
            foreach (var a in Abilities) { total++; if (s.Has(a)) have++; }
            int shards = Fragments(zones);
            total += shards; have += Math.Min(shards, Math.Max(0, s.fragments));
            total += Math.Max(0, vetaCount); have += Math.Min(Math.Max(0, vetaCount), s.ownedVetas?.Count ?? 0);
            total += Trails.Total(zones); have += Trails.FoundCount(s, zones); // B.4: a save from before them has none found
            return total == 0 ? 0 : (int)Math.Floor(100.0 * have / total);
        }

        /// <summary>Play time as "h:mm".</summary>
        public static string Time(float seconds)
        {
            int m = (int)(Math.Max(0f, seconds) / 60f);
            return $"{m / 60}:{m % 60:00}";
        }
    }
}
