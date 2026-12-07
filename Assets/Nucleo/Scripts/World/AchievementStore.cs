using System;
using System.IO;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Holds the player's <see cref="AchievementProfile"/> (design/sistemas/logros.md): the achievements are the player's,
    /// not a save's, so they live in logros-perfil.json in the persistent data folder beside the save slots and the
    /// settings; deleting a slot keeps them. Unattended runs (shots, pilots, the tour) start from an empty profile and never
    /// write it, so a QA run neither reads nor changes the player's achievements. The data (Resources/logros.json) is
    /// loaded here once too.
    /// </summary>
    public static class AchievementStore
    {
        static AchievementProfile current;
        static AchievementList list;

        /// <summary>The profile in use (loaded on first use).</summary>
        public static AchievementProfile Current => current ??= Load();

        /// <summary>The achievements' data (Resources/logros.json).</summary>
        public static AchievementList List => list ??= Demo.Achievements(AchievementList.FromJson(Resources.Load<TextAsset>("logros")?.text),
            DemoConfig.FromJson(Resources.Load<TextAsset>("demo")?.text), Demo.Active); // the demo: only the ones it can award


        /// <summary>The profile's file.</summary>
        public static string FilePath => Path.Combine(Application.persistentDataPath, "logros-perfil.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { current = null; list = null; } // Play Mode may skip the domain reload (Unity 6.6 default)

        static AchievementProfile Load()
        {
            if (ZoneGame.Unattended) return new AchievementProfile();
            try { return AchievementProfile.FromJson(File.Exists(FilePath) ? File.ReadAllText(FilePath) : null); }
            catch (Exception e) { Debug.LogWarning("[Achievements] load: " + e.Message); return new AchievementProfile(); }
        }

        /// <summary>Writes <see cref="Current"/> (not in unattended runs).</summary>
        public static void Save()
        {
            if (ZoneGame.Unattended || current == null) return;
            try { File.WriteAllText(FilePath, current.ToJson()); }
            catch (Exception e) { Debug.LogWarning("[Achievements] save: " + e.Message); }
        }
    }
}
