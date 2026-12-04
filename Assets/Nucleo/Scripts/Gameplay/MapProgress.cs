using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One power on the map's progress page: its key, a name when abilities.json has none, a short how-to.</summary>
    [Serializable]
    public sealed class ProgressAbility
    {
        /// <summary>Key in <see cref="GameState.keys"/>.</summary>
        public string key;
        /// <summary>Name, only for keys the ability catalog does not list (AGUA).</summary>
        public string name;
        /// <summary>One short line: how it is used.</summary>
        public string how;
    }

    /// <summary>One memory on the progress page.</summary>
    [Serializable]
    public sealed class ProgressMemory
    {
        /// <summary>Key (MEMORIA_1…).</summary>
        public string key;
        /// <summary>What the memory shows, in one line.</summary>
        public string text;
    }

    /// <summary>The map's progress page (Assets/Nucleo/Data/Resources/mapa-progreso.json): the powers in the order the
    /// player meets them and the memories that open the seal of the Pozo.</summary>
    [Serializable]
    public sealed class MapProgressDef
    {
        /// <summary>Powers, in order.</summary>
        public ProgressAbility[] abilities = Array.Empty<ProgressAbility>();
        /// <summary>Keys of the things carried for someone (inscription, light stone, seed, compass), in order.</summary>
        public string[] keyItems = Array.Empty<string>();
        /// <summary>Memories, in order.</summary>
        public ProgressMemory[] memories = Array.Empty<ProgressMemory>();

        /// <summary>Parses the JSON text (empty on null/empty).</summary>
        public static MapProgressDef FromJson(string json) =>
            string.IsNullOrEmpty(json) ? new MapProgressDef() : JsonUtility.FromJson<MapProgressDef>(json) ?? new MapProgressDef();

        /// <summary>The rows to show: key, name (the catalog's, else this file's, else the key) and how-to, in order.</summary>
        public List<(string key, string name, string how)> Rows(AbilityCatalog catalog)
        {
            var list = new List<(string, string, string)>();
            foreach (var a in abilities ?? Array.Empty<ProgressAbility>())
            {
                if (a == null || string.IsNullOrEmpty(a.key)) continue;
                string name = catalog?.Find(a.key)?.name;
                if (string.IsNullOrEmpty(name)) name = string.IsNullOrEmpty(a.name) ? a.key : a.name;
                list.Add((a.key, name, a.how ?? ""));
            }
            return list;
        }

        /// <summary>Keys of <paramref name="catalog"/> missing from the page (should be none).</summary>
        public List<string> Missing(AbilityCatalog catalog)
        {
            var have = new HashSet<string>();
            foreach (var a in abilities ?? Array.Empty<ProgressAbility>()) if (a != null) have.Add(a.key);
            var miss = new List<string>();
            if (catalog?.abilities != null)
                foreach (var d in catalog.abilities) if (!have.Contains(d.key)) miss.Add(d.key);
            return miss;
        }
    }
}
