using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Localization service. Tables live in <c>Assets/Nucleo/Data/Resources/loc/&lt;lang&gt;.json</c> (flat
    /// <c>"key": "text"</c>). <see cref="T(string)"/> looks a key up in the current language, falling back to Spanish
    /// and then to the key (one warning per key). The language is saved in <c>settings.json</c> in the persistent data
    /// folder; the first launch follows the system language. <c>-nucleoLang en|es</c> overrides it for one run (not saved).
    /// </summary>
    public static class Loc
    {
        /// <summary>Languages offered by the selector, in cycling order.</summary>
        public static readonly string[] Languages = { "es", "en" };

        /// <summary>Raised after the language changes, so open screens can rebuild cached text.</summary>
        public static event Action LanguageChanged;

        static LocTable table;
        static string lang;

        static void Ensure()
        {
            if (table != null) return;
            table = new LocTable { OnMissing = (l, k) => Debug.LogWarning($"[Loc] missing '{k}' in {l}") };
            foreach (var l in Languages)
            {
                var ta = Resources.Load<TextAsset>("loc/" + l);
                if (ta == null) { Debug.LogWarning("[Loc] no table loc/" + l); continue; }
                try { table.Set(l, LocTable.ParseFlatJson(ta.text)); }
                catch (Exception e) { Debug.LogWarning($"[Loc] loc/{l}: {e.Message}"); }
            }
            lang = ArgLanguage() ?? SavedLanguage() ?? LocTable.DefaultFor(Application.systemLanguage == SystemLanguage.Spanish);
            if (!table.Has(lang)) lang = LocTable.BaseLanguage;
        }

        static string ArgLanguage()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nucleoLang");
            return i >= 0 && i + 1 < a.Length && Array.IndexOf(Languages, a[i + 1]) >= 0 ? a[i + 1] : null;
        }

        static string SavedLanguage()
        {
            var l = SettingsStore.Current.language;
            return Array.IndexOf(Languages, l) >= 0 ? l : null;
        }

        /// <summary>The current language code ("es" or "en").</summary>
        public static string Language { get { Ensure(); return lang; } }

        /// <summary>Text of <paramref name="key"/> in the current language.</summary>
        public static string T(string key) { Ensure(); return table.Get(lang, key); }

        /// <summary>Text of <paramref name="key"/> formatted with <paramref name="args"/> (<c>{0}</c>, <c>{1}</c>...).</summary>
        public static string T(string key, params object[] args) { Ensure(); return table.Format(lang, key, args); }

        /// <summary>Text of <paramref name="key"/> in the current language (else in Spanish), or
        /// <paramref name="fallback"/> when no table has it; never warns (for keys built from data ids).</summary>
        public static string Or(string key, string fallback)
        {
            Ensure();
            if (table.Table(lang) is { } t && t.TryGetValue(key, out var s)) return s;
            return table.Table(LocTable.BaseLanguage) is { } b && b.TryGetValue(key, out s) ? s : fallback;
        }

        /// <summary>A room's name in the current language (data text, <see cref="DataText"/>); also a boss's name.</summary>
        public static string RoomName(RoomDef r) => r == null ? "" : Or(DataText.RoomKey(r.id), r.name ?? r.id);

        /// <summary>A zone's name in the current language (data text, <see cref="DataText"/>).</summary>
        public static string ZoneName(ZoneDef z) => z == null ? "" : Or(DataText.ZoneKey(z.zone), z.name ?? z.zone);

        /// <summary>The friend's dialogue file id (Assets/Nucleo/Data/Dialogue/amigo.json).</summary>
        public const string FriendDialogue = "amigo";

        /// <summary>A language's own name ("Español", "English"), the same in every language.</summary>
        public static string NativeName(string code) => T("lang.name." + code);

        /// <summary>Switches to <paramref name="code"/>, saves it and raises <see cref="LanguageChanged"/>.</summary>
        public static void SetLanguage(string code)
        {
            Ensure();
            if (code == lang || !table.Has(code)) return;
            lang = code;
            SettingsStore.Current.language = code;
            SettingsStore.Save();
            LanguageChanged?.Invoke();
        }

        /// <summary>Moves to the next language in <see cref="Languages"/>.</summary>
        public static void Cycle(int dir = 1)
        {
            int i = Array.IndexOf(Languages, Language);
            SetLanguage(Languages[((i + dir) % Languages.Length + Languages.Length) % Languages.Length]);
        }

        /// <summary>
        /// One-time copy of the saves of builds named "Nucleo" into this product's folder, when it has none. Never
        /// deletes the old files. Safe to call at every start.
        /// </summary>
        public static void MigrateSaveFolder()
        {
            try
            {
                string cur = Application.persistentDataPath, old = SaveFolderMigration.OldFolder(cur);
                Debug.Log($"[Loc] data folder {cur}");
                if (old == null || !Directory.Exists(old)) return;
                Directory.CreateDirectory(cur);
                var names = new List<string>(); var oldNames = new List<string>();
                foreach (var f in Directory.GetFiles(cur)) names.Add(Path.GetFileName(f));
                foreach (var f in Directory.GetFiles(old)) oldNames.Add(Path.GetFileName(f));
                foreach (var n in SaveFolderMigration.ToCopy(names, oldNames))
                {
                    File.Copy(Path.Combine(old, n), Path.Combine(cur, n), false);
                    Debug.Log($"[Loc] copied save {n} from {old}");
                }
            }
            catch (Exception e) { Debug.LogWarning("[Loc] save migration: " + e.Message); }
            if (!Demo.Active && !ZoneGame.Unattended) ImportDemoFolder(); // design/lanzamiento/demo.md, "Partidas" (QA runs never import)
        }

        /// <summary>
        /// The full game only: once, copies the free demo's saves (when the full game has none), achievements profile and
        /// settings (when absent) from "…/Heart of Tellur Demo" beside this folder (<see cref="Demo.ImportFiles"/>). The
        /// demo's files are never changed. Safe to call at every start.
        /// </summary>
        static void ImportDemoFolder()
        {
            try
            {
                string cur = Application.persistentDataPath, demo = SaveFolderMigration.OldFolder(cur, Demo.ProductName);
                if (demo == null || !Directory.Exists(demo)) return;
                Directory.CreateDirectory(cur);
                var names = new List<string>(); var demoNames = new List<string>();
                foreach (var f in Directory.GetFiles(cur)) names.Add(Path.GetFileName(f));
                foreach (var f in Directory.GetFiles(demo)) demoNames.Add(Path.GetFileName(f));
                if (names.Contains(Demo.ImportMarker)) return;
                foreach (var n in Demo.ImportFiles(names, demoNames))
                {
                    File.Copy(Path.Combine(demo, n), Path.Combine(cur, n), false);
                    Debug.Log($"[Loc] imported {n} from the demo ({demo})");
                }
                File.WriteAllText(Path.Combine(cur, Demo.ImportMarker), "The demo's files were imported once from " + demo + "\n");
            }
            catch (Exception e) { Debug.LogWarning("[Loc] demo import: " + e.Message); }
        }
    }
}
