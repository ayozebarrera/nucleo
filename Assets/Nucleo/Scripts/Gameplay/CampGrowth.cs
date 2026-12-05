using System;
using System.Collections.Generic;
using UnityEngine;

// The camp that evolves (design/narrativa/mundo-vivo.md part C): stages by completion (25/50/75/100 %), set once as
// flags the friend then talks about; things that appear by milestones (the chalk map of the descent, one band per cured
// zone, the core; one object per zone without a jar). Pure rules; data in campamento.json ("stages", "extras", "chalk").
// The trails of part B (RASTRO_*) only have their lines for now: their objects wait for the developer's canon.
namespace Nucleo.Gameplay
{
    /// <summary>One completion stage of the camp (C.1).</summary>
    [Serializable]
    public sealed class CampGrowthStageDef
    {
        /// <summary>Completion (%) that sets it.</summary>
        public int percent;
        /// <summary>Flag set once crossed, never removed ("campamento:etapa:1").</summary>
        public string flag = "";
    }

    /// <summary>A thing of the camp that shows while every condition holds (C.1, C.2): a look of campamento.json at a
    /// position local to the friend.</summary>
    [Serializable]
    public sealed class CampExtraDef
    {
        /// <summary>Slot id ("mesa", "cuenco").</summary>
        public string id = "";
        /// <summary>Look name in campamento.json.</summary>
        public string look = "";
        /// <summary>Position local to the friend (x right, y up, z back).</summary>
        public float[] at = Array.Empty<float>();
        /// <summary>Conditions, all needed: a key, or "flag:&lt;id&gt;" (the dialogue's rule, <see cref="DialogueDef.Holds"/>).</summary>
        public string[] need = Array.Empty<string>();
    }

    /// <summary>The chalk map on the rock behind the awning (C.2).</summary>
    [Serializable]
    public sealed class CampChalkDef
    {
        /// <summary>Conditions to start it (all), and alternatives that also start it (any): G11 beaten and the friend
        /// has said tras-guardian (or a save that is past it).</summary>
        public string[] need = Array.Empty<string>();
        /// <summary>Any one of these also counts as "said" (an old save past tras-guardian).</summary>
        public string[] orAny = Array.Empty<string>();
        /// <summary>The core's circle at its foot: conditions (all).</summary>
        public string[] core = Array.Empty<string>();
        /// <summary>Zone letters of the bands, top to bottom (no band for El Pozo).</summary>
        public string[] zones = Array.Empty<string>();
        /// <summary>Where the map's top-left sits, local to the friend, and its size in game pixels.</summary>
        public float[] at = Array.Empty<float>();
        /// <summary>Width and height in game pixels (24 to the metre).</summary>
        public int width = 22, height = 58;
    }

    /// <summary>The rules of part C.</summary>
    public static class CampGrowth
    {
        /// <summary>Sets the flag of every stage whose percent <paramref name="percent"/> reaches. Returns the flags newly set.</summary>
        public static List<string> UpdateStages(GameState s, int percent, CampGrowthStageDef[] stages)
        {
            var set = new List<string>();
            if (stages == null) return set;
            foreach (var st in stages)
                if (st != null && !string.IsNullOrEmpty(st.flag) && percent >= st.percent && !s.Flag(st.flag)) { s.SetFlag(st.flag); set.Add(st.flag); }
            return set;
        }

        /// <summary>True when every condition holds (none = always).</summary>
        public static bool All(GameState s, string[] need)
        {
            if (need == null) return true;
            foreach (var n in need) if (!string.IsNullOrEmpty(n) && !DialogueDef.Holds(s, n)) return false;
            return true;
        }

        /// <summary>True when any condition holds (none = false).</summary>
        public static bool Any(GameState s, string[] any)
        {
            if (any == null) return false;
            foreach (var n in any) if (!string.IsNullOrEmpty(n) && DialogueDef.Holds(s, n)) return true;
            return false;
        }

        /// <summary>True if <paramref name="e"/> shows in the camp.</summary>
        public static bool Shows(GameState s, CampExtraDef e) => e != null && Camp.CampSet(s) && All(s, e.need);

        /// <summary>True if the chalk map is on the rock.</summary>
        public static bool ChalkShown(GameState s, CampChalkDef c) =>
            c != null && Camp.CampSet(s) && (c.need?.Length ?? 0) > 0 && All(s, c.need) && (c.orAny == null || c.orAny.Length == 0 || Any(s, c.orAny));

        /// <summary>Per band of the map (in <see cref="CampChalkDef.zones"/> order): its chalk colour if that zone is
        /// cured, else null. Empty when the map is not shown.</summary>
        public static string[] ChalkBands(GameState s, CampChalkDef c, LivingWorldConfig living)
        {
            if (!ChalkShown(s, c) || c.zones == null) return Array.Empty<string>();
            var bands = new string[c.zones.Length];
            for (int i = 0; i < bands.Length; i++)
            {
                var z = living?.Zone(c.zones[i]);
                bands[i] = z != null && !string.IsNullOrEmpty(z.chalk) && LivingWorld.ZoneCured(c.zones[i], s, living) ? z.chalk : null;
            }
            return bands;
        }

        /// <summary>True if the core's circle is drawn at the map's foot.</summary>
        public static bool ChalkCore(GameState s, CampChalkDef c) => ChalkShown(s, c) && (c.core?.Length ?? 0) > 0 && All(s, c.core);

        /// <summary>Words of a line (spaces), for the ≤ 10 words rule of C.3.</summary>
        public static int Words(string line) => string.IsNullOrWhiteSpace(line) ? 0 : line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
    }
}
