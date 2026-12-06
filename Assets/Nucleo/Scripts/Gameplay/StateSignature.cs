using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// What the inventory page reads from the game, kept to tell whether it changed since the page was last worked out
    /// (World.InventoryPage keeps its tiles and the completion while it has not): the state object and every field the
    /// tiles, the vetas' slots, the traces and the completion read, the catalogue and world objects, the panel and the
    /// language. The state's lists only ever grow, so their lengths stand for their contents; the equipped vetas can be
    /// swapped in place, so they are compared one by one.
    /// </summary>
    public sealed class StateSignature
    {
        object state, catalog, world; Rect panel; string lang;
        readonly List<int> ints = new();
        readonly List<string> equipped = new();
        static readonly List<int> Scratch = new();

        /// <summary>True if nothing the page reads differs from the last <see cref="Take"/>.</summary>
        public bool Matches(GameState s, object vetaCatalog, IReadOnlyList<ZoneDef> zones, Rect pagePanel, string language)
        {
            if (!ReferenceEquals(s, state) || !ReferenceEquals(vetaCatalog, catalog) || !ReferenceEquals(zones, world) || !pagePanel.Equals(panel) || language != lang)
                return false;
            if (s == null) return true;
            Fill(Scratch, s, zones);
            if (Scratch.Count != ints.Count) return false;
            for (int i = 0; i < ints.Count; i++) if (Scratch[i] != ints[i]) return false;
            var eq = s.equippedVetas;
            int n = eq?.Count ?? 0;
            if (n != equipped.Count) return false;
            for (int i = 0; i < n; i++) if (eq[i] != equipped[i]) return false;
            return true;
        }

        /// <summary>Remembers what the page read this time.</summary>
        public void Take(GameState s, object vetaCatalog, IReadOnlyList<ZoneDef> zones, Rect pagePanel, string language)
        {
            state = s; catalog = vetaCatalog; world = zones; panel = pagePanel; lang = language;
            ints.Clear(); equipped.Clear();
            if (s == null) return;
            Fill(ints, s, zones);
            if (s.equippedVetas != null) equipped.AddRange(s.equippedVetas);
        }

        static void Fill(List<int> o, GameState s, IReadOnlyList<ZoneDef> zones)
        {
            o.Clear();
            o.Add(s.keys?.Count ?? -1); o.Add(s.flags?.Count ?? -1); o.Add(s.visited?.Count ?? -1);
            o.Add(s.ownedVetas?.Count ?? -1); o.Add(s.shopBought?.Count ?? -1); o.Add(s.coreBosses?.Count ?? -1);
            o.Add(s.fragments); o.Add(s.extraSlots); o.Add(s.heartStones); o.Add(s.heartStoneHearts); o.Add(s.amber);
            o.Add(s.guardianCores); o.Add(s.knuckleLevel); o.Add(s.carapaceLevel); o.Add(s.maxHealth);
            o.Add(zones?.Count ?? -1);
        }
    }
}
