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
