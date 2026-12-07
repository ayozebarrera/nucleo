using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>The demo's data (Resources/demo.json; design/lanzamiento/demo.md).</summary>
    [Serializable]
    public sealed class DemoConfig
    {
        /// <summary>The room where the demo ends (the first room of the Bosque).</summary>
        public string cutRoom = "B1";
        /// <summary>Seconds in the cut room before the closing screen fades in.</summary>
        public float endAfterSeconds = 5f;
        /// <summary>The closing screen comes sooner when the feet are this close (m) to the room's left or right wall.</summary>
        public float endEdgeMargin = 11f;
        /// <summary>Fade-in of the closing screen (s).</summary>
        public float fadeSeconds = 1.4f;
        /// <summary>Darkening of the world behind the closing screen (0..1).</summary>
        public float dim = 0.74f;
        /// <summary>Zone letters shipped whole.</summary>
        public string[] keepZones = { "P", "G" };
        /// <summary>The only rooms shipped of any other zone.</summary>
        public string[] keepRooms = { "B1" };
        /// <summary>Title backdrop: "ROOM" or "ROOM:x,y".</summary>
        public string titleRoom = "G12";
        /// <summary>The only music clips shipped (names without extension).</summary>
        public string[] music = Array.Empty<string>();
        /// <summary>The only achievements the demo awards and shows.</summary>
        public string[] achievements = Array.Empty<string>();

        /// <summary>Parses the json (defaults on null, empty or broken).</summary>
        public static DemoConfig FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new DemoConfig();
            try
            {
                var c = JsonUtility.FromJson<DemoConfig>(json) ?? new DemoConfig();
                c.keepZones ??= Array.Empty<string>(); c.keepRooms ??= Array.Empty<string>();
                c.music ??= Array.Empty<string>(); c.achievements ??= Array.Empty<string>();
                return c;
            }
            catch (ArgumentException e) { Debug.LogWarning("[Demo] demo.json: " + e.Message); return new DemoConfig(); }
        }
    }

    /// <summary>
    /// The free demo (design/lanzamiento/demo.md): the prologue and La Grieta up to the guardian G11, then a look at the
    /// first room of the Bosque (B1) and a closing screen. The same project builds it with the NUCLEO_DEMO define
    /// (tools/build/build-*.sh --demo); every rule is here, pure, so the tests prove it in the editor (no define).
    /// </summary>
    public static class Demo
    {
#if NUCLEO_DEMO
        /// <summary>True in the demo build (NUCLEO_DEMO). False in the full game and the editor.</summary>
        public static readonly bool Active = true;
#else
        /// <summary>True in the demo build (NUCLEO_DEMO). False in the full game and the editor.</summary>
        public static readonly bool Active = false;
#endif
        /// <summary>The scripting define that makes the demo.</summary>
        public const string Define = "NUCLEO_DEMO";
        /// <summary>The demo's product name: its data folder is "…/Capua Studios/Heart of Tellur Demo", beside the full game's.</summary>
        public const string ProductName = "Heart of Tellur Demo";
        /// <summary>The demo's bundle identifier. On macOS the data folder is named by it
        /// ("~/Library/Application Support/com.capuastudios.nucleo.demo"); on Windows by company and product.</summary>
        public const string Identifier = "com.capuastudios.nucleo.demo";
        /// <summary>A flag set in the save when the closing screen was reached (harmless in the full game).</summary>
        public const string EndFlag = "demo:fin";
        /// <summary>Written in the full game's folder once the demo's files were looked at (import happens once).</summary>
        public const string ImportMarker = "demo-importada.txt";

        /// <summary>True when the closing screen should start: in the cut room after <c>endAfterSeconds</c>, or with the
        /// feet within <c>endEdgeMargin</c> of the left or right wall (every door of B1 is on a side wall or the top).</summary>
        public static bool ShouldEnd(DemoConfig c, string roomId, float secondsInRoom, float feetX, float roomWidth)
        {
            if (c == null || string.IsNullOrEmpty(roomId) || roomId != c.cutRoom) return false;
            if (secondsInRoom >= c.endAfterSeconds) return true;
            return feetX <= c.endEdgeMargin || feetX >= roomWidth - c.endEdgeMargin;
        }

        /// <summary>True when an exit to <paramref name="toRoom"/> leaves the demo (a room not shipped): the closing
        /// screen instead of "to be continued".</summary>
        public static bool EndsAtExit(bool active, bool roomShipped) => active && !roomShipped;

        /// <summary>True if zone <paramref name="zone"/> ships whole.</summary>
        public static bool KeepsZone(DemoConfig c, string zone) => c != null && Array.IndexOf(c.keepZones, zone) >= 0;

        /// <summary>True if room <paramref name="room"/> of zone <paramref name="zone"/> ships.</summary>
        public static bool KeepsRoom(DemoConfig c, string zone, string room) => KeepsZone(c, zone) || (c != null && Array.IndexOf(c.keepRooms, room) >= 0);

        /// <summary>True if any room of <paramref name="z"/> ships (its biome file goes in).</summary>
        public static bool Ships(DemoConfig c, ZoneDef z) =>
            z != null && (KeepsZone(c, z.zone) || (z.rooms != null && Array.Exists(z.rooms, r => r != null && KeepsRoom(c, z.zone, r.id))));

        /// <summary>True if the music clip <paramref name="name"/> ships (only the music folder is filtered).</summary>
        public static bool KeepsMusic(DemoConfig c, string name) => c != null && Array.IndexOf(c.music, name) >= 0;

        /// <summary>The achievements of <paramref name="list"/> the demo awards and shows (a new list, same tuning);
        /// with <paramref name="active"/> false the list itself.</summary>
        public static AchievementList Achievements(AchievementList list, DemoConfig c, bool active)
        {
            if (!active || list == null || c == null) return list;
            var keep = new List<AchievementDef>();
            foreach (var a in list.achievements) if (a != null && Array.IndexOf(c.achievements, a.id) >= 0) keep.Add(a);
            return new AchievementList { note = list.note, tuning = list.tuning, achievements = keep.ToArray() };
        }

        /// <summary>
        /// The text of zone file <paramref name="json"/> with only the rooms in <paramref name="keep"/> (the room objects
        /// are copied verbatim, so the game reads exactly what it reads from the full file). Null when no room is kept.
        /// </summary>
        public static string StripZone(string json, ICollection<string> keep)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int key = json.IndexOf("\"rooms\"", StringComparison.Ordinal);
            if (key < 0) return null;
            int open = json.IndexOf('[', key);
            if (open < 0) return null;
            var kept = new List<string>();
            int i = open + 1, close = -1;
            while (i < json.Length)
            {
                char ch = json[i];
                if (ch == ']') { close = i; break; }
                if (ch == '{')
                {
                    int end = MatchBrace(json, i);
                    if (end < 0) return null;
                    string obj = json.Substring(i, end - i + 1);
                    var room = JsonUtility.FromJson<RoomDef>(obj);
                    if (room != null && keep.Contains(room.id)) kept.Add(obj);
                    i = end + 1; continue;
                }
                i++;
            }
            if (close < 0 || kept.Count == 0) return null;
            var sb = new StringBuilder();
            sb.Append(json, 0, open + 1).Append('\n');
            for (int k = 0; k < kept.Count; k++) sb.Append("  ").Append(kept[k]).Append(k < kept.Count - 1 ? ",\n" : "\n");
            sb.Append(json, close, json.Length - close);
            return sb.ToString();
        }

        // Index of the brace closing the one at <open>, skipping strings; -1 if unbalanced.
        static int MatchBrace(string s, int open)
        {
            int depth = 0; bool str = false;
            for (int i = open; i < s.Length; i++)
            {
                char c = s[i];
                if (str) { if (c == '\\') i++; else if (c == '"') str = false; continue; }
                if (c == '"') str = true;
                else if (c == '{') depth++;
                else if (c == '}' && --depth == 0) return i;
            }
            return -1;
        }

        /// <summary>The demo's data folders that may sit beside the full game's <paramref name="current"/>: by product name
        /// (Windows, "…/Capua Studios/Heart of Tellur Demo") and by bundle identifier (macOS). Never the folder itself.</summary>
        public static List<string> DemoFolders(string current)
        {
            var list = new List<string>();
            foreach (var name in new[] { ProductName, Identifier })
            {
                string f = SaveFolderMigration.OldFolder(current, name);
                if (f != null && !list.Contains(f)) list.Add(f);
            }
            return list;
        }

        /// <summary>
        /// Files to copy from the demo's data folder into the full game's (names only): every demo save when the full game
        /// has no save at all, and the achievements profile and the settings when the full game has none. Empty once
        /// <see cref="ImportMarker"/> is in the full game's folder (the import happens once: a slot erased later does not
        /// come back).
        /// </summary>
        public static List<string> ImportFiles(IEnumerable<string> fullNames, IEnumerable<string> demoNames)
        {
            var list = new List<string>();
            var have = new HashSet<string>(fullNames ?? Array.Empty<string>());
            if (have.Contains(ImportMarker)) return list;
            bool fullHasSave = false;
            foreach (var n in have) if (SaveFolderMigration.IsSave(n)) { fullHasSave = true; break; }
            foreach (var n in demoNames ?? Array.Empty<string>())
            {
                if (SaveFolderMigration.IsSave(n)) { if (!fullHasSave) list.Add(n); }
                else if ((n == "logros-perfil.json" || n == "settings.json") && !have.Contains(n)) list.Add(n);
            }
            return list;
        }
    }
}
