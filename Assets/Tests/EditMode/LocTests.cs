using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>String tables (es/en) and the <see cref="LocTable"/> lookup and fallback.</summary>
    public class LocTests
    {
        static string LocDir => Path.Combine(Application.dataPath, "Nucleo/Data/Resources/loc");
        static Dictionary<string, string> Load(string lang) => LocTable.ParseFlatJson(File.ReadAllText(Path.Combine(LocDir, lang + ".json")));

        [Test]
        public void Tables_EsAndEn_HaveSameKeys()
        {
            var es = Load("es"); var en = Load("en");
            var onlyEs = new List<string>(); var onlyEn = new List<string>();
            foreach (var k in es.Keys) if (!en.ContainsKey(k)) onlyEs.Add(k);
            // data text (room, zone, dialogue, ability) has its Spanish in the data files: only en carries those keys
            foreach (var k in en.Keys) if (!es.ContainsKey(k) && !DataText.IsDataKey(k)) onlyEn.Add(k);
            Assert.IsEmpty(onlyEs, "missing in en: " + string.Join(", ", onlyEs));
            Assert.IsEmpty(onlyEn, "missing in es: " + string.Join(", ", onlyEn));
        }

        [Test]
        public void Tables_Placeholders_MatchBetweenLanguages()
        {
            var es = Load("es"); var en = Load("en");
            var bad = new List<string>();
            foreach (var kv in es)
                if (en.TryGetValue(kv.Key, out var t) && !LocTable.Placeholders(kv.Value).SetEquals(LocTable.Placeholders(t))) bad.Add(kv.Key);
            Assert.IsEmpty(bad, "placeholder mismatch: " + string.Join(", ", bad));
        }

        [Test]
        public void Tables_NoEmptyValues()
        {
            foreach (var lang in new[] { "es", "en" })
                foreach (var kv in Load(lang)) Assert.IsNotEmpty(kv.Value, $"{lang}:{kv.Key}");
        }

        [Test]
        public void Code_EveryLiteralKey_ExistsInEs()
        {
            var es = Load("es");
            var rx = new Regex(@"Loc\.T\(\s*""([^""]+)""");
            var missing = new List<string>(); int seen = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Scripts"), "*.cs", SearchOption.AllDirectories))
                foreach (Match m in rx.Matches(File.ReadAllText(f)))
                {
                    seen++;
                    if (!es.ContainsKey(m.Groups[1].Value)) missing.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
                }
            Assert.Greater(seen, 20, "the scan found almost no Loc.T calls");
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        static List<(string key, string text)> ShippedDataTexts()
        {
            var zones = new List<ZoneDef>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Zones"), "*.json"))
                zones.Add(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)));
            var dialogues = new List<(string, DialogueDef)>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Dialogue"), "*.json"))
                dialogues.Add((Path.GetFileNameWithoutExtension(f), JsonUtility.FromJson<DialogueDef>(File.ReadAllText(f))));
            var abilities = AbilityCatalog.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/abilities.json")));
            return DataText.Texts(zones, dialogues, abilities);
        }

        [Test]
        public void DataTexts_EveryRoomZoneLineAndAbility_HasEnglish_AndNoStaleKeys()
        {
            var es = Load("es"); var en = Load("en");
            var texts = ShippedDataTexts();
            Assert.Greater(texts.Count, 150, "the scan found almost no data text");
            var keys = new HashSet<string>(); var missing = new List<string>(); var inEs = new List<string>();
            foreach (var (k, t) in texts)
            {
                keys.Add(k);
                if (!en.TryGetValue(k, out var v) || string.IsNullOrEmpty(v)) missing.Add(k + " (" + t + ")");
                if (es.ContainsKey(k)) inEs.Add(k);
            }
            var stale = new List<string>();
            foreach (var k in en.Keys) if (DataText.IsDataKey(k) && !keys.Contains(k)) stale.Add(k);
            Assert.IsEmpty(missing, "missing in en: " + string.Join(", ", missing));
            Assert.IsEmpty(inEs, "data text duplicated in es.json (the data file is the Spanish): " + string.Join(", ", inEs));
            Assert.IsEmpty(stale, "en keys of data that no longer exists: " + string.Join(", ", stale));
        }

        [Test]
        public void DataFiles_EveryLocPrefixedKey_ExistsInBothTables()
        {
            var es = Load("es"); var en = Load("en");
            var rx = new Regex(@"""loc:([^""]+)""");
            var missing = new List<string>(); int seen = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data"), "*.json", SearchOption.AllDirectories))
                foreach (Match m in rx.Matches(File.ReadAllText(f)))
                {
                    seen++;
                    string k = m.Groups[1].Value;
                    if (!es.ContainsKey(k)) missing.Add("es: " + k);
                    if (!en.ContainsKey(k)) missing.Add("en: " + k);
                }
            Assert.Greater(seen, 20, "the scan found almost no loc: keys");
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        [Test]
        public void Code_BuiltKeys_ExistInBothTables()
        {
            var es = Load("es"); var en = Load("en");
            var keys = new List<string> { "say.defeat.core", "hud.verb.coger", "hud.verb.llenar" };
            foreach (var d in new[] { "forest", "serpent", "foreman", "warden", "shadow", "drowned", "guardian" }) keys.Add("say.defeat." + d);
            foreach (var k in new[] { "INSCRIPCION", "MEMORIA_1", "MEMORIA_2", "MEMORIA_3", "MEMORIA_4", "FRAGMENTO", "CORAZON" }) keys.Add("say.key." + k);
            foreach (Nucleo.Gameplay.GameAction a in System.Enum.GetValues(typeof(Nucleo.Gameplay.GameAction))) keys.Add("action." + a); // ControlsScreen
            foreach (var w in new[] { "space", "enter", "numpadEnter", "backspace", "leftShift", "rightShift", "leftCtrl", "rightCtrl", "leftAlt", "rightAlt" }) keys.Add("key." + w); // ControlKeys.Word
            foreach (var k in keys) { Assert.IsTrue(es.ContainsKey(k), "es: " + k); Assert.IsTrue(en.ContainsKey(k), "en: " + k); }
        }

        // ---- guard: no player-visible text in the data files bypasses Loc (docs/idiomas.md, "Comprobaciones")

        // Spanish prose: an accent, ñ, ¿ ¡, or a common Spanish function word.
        static readonly Regex SpanishText = new(@"[áéíóúñÁÉÍÓÚÑ¿¡]|\b(el|la|los|las|de|del|que|y|en|un|una|con|por|para|se|tu|te|al|lo|su|sus|es|no)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // Fields that hold text the player reads, whatever the language.
        static readonly HashSet<string> TextFields = new() { "name", "desc", "description", "text", "lines", "title", "subtitle", "speaker", "how", "caption", "label", "control", "controlPad", "action" };
        // Text a person would read (spaces, or a capitalised word), not an id or a camelCase material name.
        static readonly Regex Readable = new(@"\s|^[A-ZÁÉÍÓÚÑ][a-záéíóúñ]+$");
        // Data text the player never sees, with the reason (file relative to Assets/Nucleo/Data, field path).
        static readonly Dictionary<string, string> NotShown = new()
        {
            ["Biomes/*.json .name"] = "the biome's label for designers; the player sees the zone's name (Zones/*.json, zone.<id>)",
        };
        // Text the same in both languages: the game title and the credits' names and licences (checked for Spanish only).
        static readonly HashSet<string> SameInBoth = new() { "creditos.json .lines[].text" };

        /// <summary>Calls <paramref name="visit"/>(path, last field, value) for every string of a JSON document.</summary>
        static void WalkJson(string json, System.Action<string, string, string> visit)
        {
            int i = 0;
            void Ws() { while (i < json.Length && char.IsWhiteSpace(json[i])) i++; }
            string Str()
            {
                var sb = new System.Text.StringBuilder(); i++; // opening quote
                while (json[i] != '"')
                {
                    if (json[i] == '\\')
                    {
                        char e = json[++i];
                        if (e == 'u') { sb.Append((char)System.Convert.ToInt32(json.Substring(i + 1, 4), 16)); i += 4; }
                        else sb.Append(e switch { 'n' => '\n', 't' => '\t', 'r' => '\r', _ => e });
                        i++; continue;
                    }
                    sb.Append(json[i++]);
                }
                i++;
                return sb.ToString();
            }
            void Value(string path, string field)
            {
                Ws();
                char c = json[i];
                if (c == '{')
                {
                    i++; Ws();
                    if (json[i] == '}') { i++; return; }
                    while (true)
                    {
                        Ws(); string k = Str(); Ws(); i++; // ':'
                        Value(path + "." + k, k); Ws();
                        if (json[i++] == '}') return;
                    }
                }
                if (c == '[')
                {
                    i++; Ws();
                    if (json[i] == ']') { i++; return; }
                    while (true) { Value(path + "[]", field); Ws(); if (json[i++] == ']') return; }
                }
                if (c == '"') { visit(path, field, Str()); return; }
                while (i < json.Length && ",}] \t\r\n".IndexOf(json[i]) < 0) i++; // number, true, false, null
            }
            Value("", "");
        }

        [Test]
        public void DataFiles_NoPlayerTextBypassesLoc()
        {
            var es = Load("es"); var en = Load("en");
            // Spanish that already has its English: data text with its key in en.json, or the source of a table key.
            var covered = new HashSet<string>();
            foreach (var (k, t) in ShippedDataTexts()) if (en.ContainsKey(k)) covered.Add(t);
            foreach (var kv in es) if (en.ContainsKey(kv.Key)) covered.Add(kv.Value);
            string dataDir = Path.Combine(Application.dataPath, "Nucleo/Data");
            var bad = new List<string>(); int seen = 0;
            foreach (var f in Directory.GetFiles(dataDir, "*.json", SearchOption.AllDirectories))
            {
                string rel = f.Substring(dataDir.Length + 1).Replace('\\', '/');
                if (rel.StartsWith("Resources/loc/")) continue;
                string dir = rel.Contains("/") ? rel.Substring(0, rel.IndexOf('/')) + "/*.json" : null;
                WalkJson(File.ReadAllText(f), (path, field, v) =>
                {
                    seen++;
                    // designers' notes ("_doc", "note", "_spec"...), ids and references
                    if (field.StartsWith("_") || field.StartsWith("note") || field is "doc" or "source" or "comment" or "id") return;
                    if (v.StartsWith("loc:") || es.ContainsKey(v) || covered.Contains(v)) return;
                    if (NotShown.ContainsKey(rel + " " + path) || (dir != null && NotShown.ContainsKey(dir + " " + path))) return;
                    bool spanish = SpanishText.IsMatch(v) && Regex.IsMatch(v, "[A-Za-z]{2}");
                    bool text = TextFields.Contains(field) && Readable.IsMatch(v) && !SameInBoth.Contains(rel + " " + path);
                    if (spanish || text) bad.Add($"{rel} {path}: \"{v}\"");
                });
            }
            Assert.Greater(seen, 1000, "the scan found almost no data strings");
            Assert.IsEmpty(bad, "player text without a loc key (use \"loc:<key>\" or a DataText key; notes go in a \"_\" or \"note\" field):\n" + string.Join("\n", bad));
        }

        [Test]
        public void Code_PixelUiTextCalls_HaveNoLiteralWords()
        {
            // A word in a string literal handed straight to the kit's text calls bypasses Loc. Interpolations are
            // checked outside their {holes}; the title is TitleScreen.GameTitle, not a literal here.
            var call = new Regex(@"PixelUi\.(Text\w*|Title|CarvedTitle|Measure|Wrap\w*)\((.*)$");
            var lit = new Regex(@"(\$?)""((?:[^""\\]|\\.)*)""");
            var bad = new List<string>(); int seen = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains("VisualTest") || f.Contains("MovementPrototype")) continue; // developer test scenes
                var lines = File.ReadAllLines(f);
                for (int n = 0; n < lines.Length; n++)
                {
                    var m = call.Match(lines[n]);
                    if (!m.Success || lines[n].TrimStart().StartsWith("//")) continue;
                    seen++;
                    foreach (Match s in lit.Matches(m.Groups[2].Value))
                    {
                        string body = s.Groups[1].Value == "$" ? Regex.Replace(s.Groups[2].Value, @"\{[^}]*\}", "") : s.Groups[2].Value;
                        // keys ("ui.ability.continue"), ids and hex colours are not words
                        if (Regex.IsMatch(body, @"[A-Za-zÁÉÍÓÚÑáéíóúñ]{2}") && !Regex.IsMatch(body, @"^[a-z0-9_.\-]+$")) bad.Add($"{Path.GetFileName(f)}:{n + 1}: {s.Value}");
                    }
                }
            }
            Assert.Greater(seen, 30, "the scan found almost no PixelUi text calls");
            Assert.IsEmpty(bad, "literal words drawn without Loc.T:\n" + string.Join("\n", bad));
        }

        [Test]
        public void English_HasNoSpanishLeft()
        {
            // Values that are Spanish on purpose: the language's own name.
            var same = new HashSet<string> { "lang.name.es" };
            var bad = new List<string>();
            foreach (var kv in Load("en"))
                if (!same.Contains(kv.Key) && Regex.IsMatch(kv.Value, @"[áéíóúñÁÉÍÓÚÑ¿¡]|\b(vetas?|esquirlas?|grietas?|núcleo|gólem|pulsa|mantén|para|con|del|los|las)\b", RegexOptions.IgnoreCase))
                    bad.Add(kv.Key + ": " + kv.Value);
            Assert.IsEmpty(bad, "Spanish in en.json:\n" + string.Join("\n", bad));
        }

        [Test]
        public void DataText_LocalizeDialogue_UsesKeysAndFallsBack()
        {
            var e = new DialogueEntry { id = "hola", giveKey = "X", lines = new[] { "uno", "dos" } };
            var en = new Dictionary<string, string> { [DataText.LineKey("amigo", "hola", 0)] = "one" };
            var l = DataText.Localize(e, "amigo", (k, fb) => en.TryGetValue(k, out var v) ? v : fb);
            CollectionAssert.AreEqual(new[] { "one", "dos" }, l.lines);
            Assert.AreEqual("X", l.giveKey);
            CollectionAssert.AreEqual(new[] { "uno", "dos" }, e.lines, "the source entry is left alone");
        }

        static LocTable Sample(List<string> missed = null)
        {
            var t = new LocTable();
            t.Set("es", new Dictionary<string, string> { ["a"] = "hola", ["only.es"] = "solo", ["f"] = "{0} de {1}" });
            t.Set("en", new Dictionary<string, string> { ["a"] = "hello", ["f"] = "{0} of {1}" });
            if (missed != null) t.OnMissing = (l, k) => missed.Add(l + ":" + k);
            return t;
        }

        [Test]
        public void Get_FoundInLanguage_ReturnsIt() => Assert.AreEqual("hello", Sample().Get("en", "a"));

        [Test]
        public void Get_MissingInEn_FallsBackToSpanish() => Assert.AreEqual("solo", Sample().Get("en", "only.es"));

        [Test]
        public void Get_MissingEverywhere_ReturnsKey_WarnsOncePerKey()
        {
            var missed = new List<string>(); var t = Sample(missed);
            Assert.AreEqual("nope.key", t.Get("en", "nope.key"));
            t.Get("en", "nope.key");
            CollectionAssert.AreEqual(new[] { "en:nope.key", "es:nope.key" }, missed);
        }

        [Test]
        public void Get_UnknownLanguage_UsesSpanish() => Assert.AreEqual("hola", Sample().Get("fr", "a"));

        [Test]
        public void Format_FillsPlaceholders() => Assert.AreEqual("3 of 7", Sample().Format("en", "f", 3, 7));

        [Test]
        public void Placeholders_ReadsIndicesAndFormats()
            => CollectionAssert.AreEqual(new[] { 0, 1 }, LocTable.Placeholders("{1:F1} y {0} {{2}}"));

        [Test]
        public void ParseFlatJson_HandlesEscapes()
        {
            var d = LocTable.ParseFlatJson("{ \"k\": \"a\\\"b\\nc\\u00f1\" }");
            Assert.AreEqual("a\"b\ncñ", d["k"]);
        }

        [Test]
        public void DefaultFor_SpanishSystem_Es_ElseEn()
        {
            Assert.AreEqual("es", LocTable.DefaultFor(true));
            Assert.AreEqual("en", LocTable.DefaultFor(false));
        }

        [Test]
        public void SaveFolder_OldFolder_IsSiblingNucleo()
        {
            Assert.AreEqual("/Users/x/Library/Application Support/Capua Studios/Nucleo",
                SaveFolderMigration.OldFolder("/Users/x/Library/Application Support/Capua Studios/Heart of Tellur"));
            Assert.IsNull(SaveFolderMigration.OldFolder("/Users/x/Library/Application Support/Capua Studios/Nucleo"));
        }

        [Test]
        public void SaveFolder_ToCopy_OnlySaves_OnlyWhenNewHasNone()
        {
            var old = new[] { "nucleo-save-1.json", "nucleo-save-3.json", "Player.log", "settings.json" };
            CollectionAssert.AreEqual(new[] { "nucleo-save-1.json", "nucleo-save-3.json" }, SaveFolderMigration.ToCopy(new[] { "settings.json" }, old));
            CollectionAssert.IsEmpty(SaveFolderMigration.ToCopy(new[] { "nucleo-save-2.json" }, old));
        }
    }
}
