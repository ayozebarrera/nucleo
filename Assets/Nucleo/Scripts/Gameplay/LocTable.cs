using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Pure string-table lookup for localization: one flat <c>"key": "text"</c> table per language, with a fallback
    /// language (Spanish) and, last of all, the key itself. No Unity calls: <c>Nucleo.World.Loc</c> loads the tables.
    /// </summary>
    public sealed class LocTable
    {
        /// <summary>The base language: every key must exist here; others fall back to it.</summary>
        public const string BaseLanguage = "es";

        readonly Dictionary<string, Dictionary<string, string>> tables = new();
        readonly HashSet<string> warned = new();

        /// <summary>Called once per missing key (language, key). Wire it to a log; null means silent.</summary>
        public Action<string, string> OnMissing;

        /// <summary>Adds or replaces the table of <paramref name="lang"/>.</summary>
        public void Set(string lang, IDictionary<string, string> table) => tables[lang] = new Dictionary<string, string>(table);

        /// <summary>True if a table for <paramref name="lang"/> is loaded.</summary>
        public bool Has(string lang) => tables.ContainsKey(lang);

        /// <summary>The loaded table of <paramref name="lang"/>, or null.</summary>
        public IReadOnlyDictionary<string, string> Table(string lang) => tables.TryGetValue(lang, out var t) ? t : null;

        /// <summary>
        /// Text of <paramref name="key"/> in <paramref name="lang"/>; if absent there, in <see cref="BaseLanguage"/>;
        /// if absent there too, the key itself. Each missing (language, key) pair is reported once to <see cref="OnMissing"/>.
        /// </summary>
        public string Get(string lang, string key)
        {
            if (key == null) return "";
            if (tables.TryGetValue(lang ?? BaseLanguage, out var t) && t.TryGetValue(key, out var s)) return s;
            Warn(lang, key);
            if (lang != BaseLanguage && tables.TryGetValue(BaseLanguage, out var b) && b.TryGetValue(key, out var bs)) return bs;
            if (lang != BaseLanguage) Warn(BaseLanguage, key);
            return key;
        }

        /// <summary><see cref="Get"/> then <c>string.Format</c> (invariant culture) with <paramref name="args"/>; a bad format returns the raw text.</summary>
        public string Format(string lang, string key, params object[] args)
        {
            string s = Get(lang, key);
            if (args == null || args.Length == 0) return s;
            try { return string.Format(CultureInfo.InvariantCulture, s, args); }
            catch (FormatException) { Warn(lang, key + " (format)"); return s; }
        }

        void Warn(string lang, string key)
        {
            if (warned.Add(lang + "|" + key)) OnMissing?.Invoke(lang, key);
        }

        static readonly Regex Placeholder = new(@"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}", RegexOptions.Compiled);

        /// <summary>The sorted, distinct placeholder indices (<c>{0}</c>, <c>{1:F1}</c>...) used in <paramref name="text"/>.</summary>
        public static SortedSet<int> Placeholders(string text)
        {
            var set = new SortedSet<int>();
            if (text == null) return set;
            foreach (Match m in Placeholder.Matches(text)) set.Add(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture));
            return set;
        }

        /// <summary>The language to use when nothing is saved: Spanish if the system is Spanish, English otherwise.</summary>
        public static string DefaultFor(bool systemIsSpanish) => systemIsSpanish ? "es" : "en";

        /// <summary>
        /// Parses a flat JSON object of string values (<c>{"a.b": "text", ...}</c>). Handles the standard escapes,
        /// including <c>\uXXXX</c>. Throws <see cref="FormatException"/> on anything else (nested objects, numbers).
        /// </summary>
        public static Dictionary<string, string> ParseFlatJson(string json)
        {
            var d = new Dictionary<string, string>();
            int i = 0;
            void Ws() { while (i < json.Length && char.IsWhiteSpace(json[i])) i++; }
            void Expect(char c) { Ws(); if (i >= json.Length || json[i] != c) throw new FormatException($"loc json: expected '{c}' at {i}"); i++; }
            string Str()
            {
                Expect('"');
                var sb = new StringBuilder();
                while (true)
                {
                    if (i >= json.Length) throw new FormatException("loc json: unterminated string");
                    char c = json[i++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = json[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(json.Substring(i, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
            }
            Expect('{'); Ws();
            if (i < json.Length && json[i] == '}') return d;
            while (true)
            {
                string k = Str(); Expect(':'); string v = Str();
                if (d.ContainsKey(k)) throw new FormatException($"loc json: duplicate key '{k}'");
                d[k] = v;
                Ws();
                if (i < json.Length && json[i] == ',') { i++; continue; }
                Expect('}');
                return d;
            }
        }
    }

    /// <summary>
    /// Pure path logic of the one-time save move when the product name changed from "Nucleo" to "Heart of Tellur":
    /// Unity's persistent data folder is <c>.../&lt;company&gt;/&lt;product&gt;</c>, so the old folder is the sibling.
    /// </summary>
    public static class SaveFolderMigration
    {
        /// <summary>Product name of earlier builds.</summary>
        public const string OldProduct = "Nucleo";
        /// <summary>File pattern of save slots.</summary>
        public const string SavePattern = "nucleo-save*.json";

        /// <summary>The old data folder next to <paramref name="current"/>, or null when they would be the same folder.</summary>
        public static string OldFolder(string current, string oldProduct = OldProduct)
        {
            if (string.IsNullOrEmpty(current)) return null;
            string trimmed = current.TrimEnd('/', '\\');
            string parent = System.IO.Path.GetDirectoryName(trimmed);
            if (string.IsNullOrEmpty(parent)) return null;
            string old = System.IO.Path.Combine(parent, oldProduct);
            return string.Equals(old, trimmed, StringComparison.Ordinal) ? null : old;
        }

        /// <summary>True if <paramref name="name"/> is a save file name (<c>nucleo-save.json</c>, <c>nucleo-save-2.json</c>).</summary>
        public static bool IsSave(string name) => name != null && name.StartsWith("nucleo-save", StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal);

        /// <summary>The file names to copy: all old saves, but only when the new folder has no save at all.</summary>
        public static List<string> ToCopy(IEnumerable<string> newNames, IEnumerable<string> oldNames)
        {
            var list = new List<string>();
            foreach (var n in newNames) if (IsSave(n)) return list;
            foreach (var n in oldNames) if (IsSave(n)) list.Add(n);
            return list;
        }
    }
}
