using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One achievement (Resources/logros.json): earned when a save holds its flag or its key.</summary>
    [Serializable]
    public sealed class AchievementDef
    {
        /// <summary>Id (upper case, as the design names it: LIBRE, PURIFICADOR); its texts are <c>ach.&lt;id&gt;.name</c>
        /// and <c>ach.&lt;id&gt;.desc</c> in the loc tables.</summary>
        public string id;
        /// <summary>Icon in ui-sprites.txt (drawn as its dark carved silhouette while not earned).</summary>
        public string icon;
        /// <summary>Saved flag that earns it (empty: none).</summary>
        public string flag;
        /// <summary>Held key that earns it (empty: none).</summary>
        public string key;
        /// <summary>Where the design defines it.</summary>
        public string source;
    }

    /// <summary>The achievements' data file.</summary>
    [Serializable]
    public sealed class AchievementList
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>The achievements, in the order they are shown.</summary>
        public AchievementDef[] achievements = Array.Empty<AchievementDef>();

        /// <summary>Parses the json, or an empty list when it is missing or broken.</summary>
        public static AchievementList FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new AchievementList();
            try { return JsonUtility.FromJson<AchievementList>(json) ?? new AchievementList(); }
            catch (ArgumentException e) { Debug.LogWarning("[Achievements] logros.json: " + e.Message); return new AchievementList(); }
        }
    }

    /// <summary>
    /// The achievements (design/concepto.md: LIBRE, PURIFICADOR): pure rules over saves, no Unity objects. An achievement
    /// is earned when any save slot holds its flag or its key; the title's Achievements screen shows them.
    /// </summary>
    public static class Achievements
    {
        /// <summary>True if <paramref name="s"/> holds what earns <paramref name="a"/>.</summary>
        public static bool Earned(AchievementDef a, GameState s)
        {
            if (a == null || s == null) return false;
            if (!string.IsNullOrEmpty(a.flag) && s.Flag(a.flag)) return true;
            return !string.IsNullOrEmpty(a.key) && s.Has(a.key);
        }

        /// <summary>True if any of <paramref name="saves"/> (nulls are empty slots) earns <paramref name="a"/>.</summary>
        public static bool EarnedAny(AchievementDef a, IEnumerable<GameState> saves)
        {
            if (saves == null) return false;
            foreach (var s in saves) if (Earned(a, s)) return true;
            return false;
        }

        /// <summary>How many of <paramref name="list"/> are earned by any of <paramref name="saves"/>.</summary>
        public static int Count(AchievementList list, IEnumerable<GameState> saves)
        {
            int n = 0;
            if (list?.achievements == null) return 0;
            var all = new List<GameState>(saves ?? Array.Empty<GameState>());
            foreach (var a in list.achievements) if (EarnedAny(a, all)) n++;
            return n;
        }
    }
}
