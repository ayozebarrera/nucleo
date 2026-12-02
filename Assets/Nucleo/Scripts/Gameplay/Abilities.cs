using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One ability key (PURIFICAR, LIANAS…) as the "new power" panel explains it (Assets/Nucleo/Data/abilities.json).</summary>
    [Serializable]
    public sealed class AbilityDef
    {
        /// <summary>Key in <see cref="GameState.keys"/>.</summary>
        public string key;
        /// <summary>Name shown under the heading ("Embestida").</summary>
        public string name;
        /// <summary>One or two lines: what it does and where it matters.</summary>
        public string description;
        /// <summary>The control on keyboard ("L o Mayús"); empty for passive abilities.</summary>
        public string control;
        /// <summary>The control on a gamepad ("RB").</summary>
        public string controlPad;
        /// <summary>What the control does, after the glyph ("embestir").</summary>
        public string action;
    }

    /// <summary>
    /// The abilities that are earned as a physical relic and explained by a pausing panel (design/progresion-y-mapa.md,
    /// "Poderes: reliquia y explicación"). Keys not listed here (fragments, vetas, memories) are still given directly.
    /// </summary>
    [Serializable]
    public sealed class AbilityCatalog
    {
        /// <summary>All abilities.</summary>
        public AbilityDef[] abilities = new AbilityDef[0];

        /// <summary>Parses the catalog (empty on null/empty text).</summary>
        public static AbilityCatalog FromJson(string json) =>
            string.IsNullOrEmpty(json) ? new AbilityCatalog() : JsonUtility.FromJson<AbilityCatalog>(json) ?? new AbilityCatalog();

        /// <summary>The ability with this key, or null.</summary>
        public AbilityDef Find(string key) => key == null ? null : Array.Find(abilities, a => a.key == key);

        /// <summary>True when the key is earned through a relic (and explained by the panel).</summary>
        public bool IsAbility(string key) => Find(key) != null;

        /// <summary>
        /// The ability keys of <paramref name="gives"/> whose relic should be in the world: listed in the catalog and not
        /// held yet. Old saves that already hold the key get no relic.
        /// </summary>
        public List<string> Pending(string[] gives, GameState state)
        {
            var list = new List<string>();
            if (gives == null) return list;
            foreach (var k in gives)
                if (IsAbility(k) && !state.Has(k) && !list.Contains(k)) list.Add(k);
            return list;
        }
    }
}
