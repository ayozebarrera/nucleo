using System;
using System.IO;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Holds the player's <see cref="GameSettings"/>: read once from settings.json in the persistent data folder (the file
    /// that held only the language before), saved on every change and applied at once (the audio gains read
    /// <see cref="Current"/> every frame; the display mode is set here). Unattended runs (shots, pilots, the tour)
    /// never write it, so a QA run cannot change the player's options.
    /// </summary>
    public static class SettingsStore
    {
        static GameSettings current;

        /// <summary>The settings in use (loaded on first use).</summary>
        public static GameSettings Current => current ??= Load();

        static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null; // Play Mode may skip the domain reload (Unity 6.6 default)

        static GameSettings Load()
        {
            GameSettings s;
            try { s = GameSettings.FromJson(File.Exists(FilePath) ? File.ReadAllText(FilePath) : null); }
            catch (Exception e) { Debug.LogWarning("[Settings] load: " + e.Message); s = new GameSettings(); }
            // -nucleoControls hk|wasd: the layout for this run (captures of both); unattended runs never save it.
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nucleoControls");
            if (i >= 0 && i + 1 < a.Length) { s.controls = a[i + 1]; s.bindings.Clear(); s.Clamp(); }
            return s;
        }

        /// <summary>Writes <see cref="Current"/> to settings.json (not in unattended runs).</summary>
        public static void Save()
        {
            Current.Clamp();
            if (ZoneGame.Unattended) return;
            try { File.WriteAllText(FilePath, Current.ToJson()); }
            catch (Exception e) { Debug.LogWarning("[Settings] save: " + e.Message); }
        }

        /// <summary>True when the command line fixed the display mode (QA captures pass -screen-fullscreen).</summary>
        static bool DisplayFromCommandLine => Array.IndexOf(Environment.GetCommandLineArgs(), "-screen-fullscreen") >= 0;

        /// <summary>Applies the saved display mode at start (only when the player chose one and the command line and
        /// an unattended run do not decide it).</summary>
        public static void ApplyDisplayAtStart()
        {
            if (ZoneGame.Unattended || DisplayFromCommandLine) return;
            if (string.IsNullOrEmpty(Current.display)) { FitFirstWindow(); return; }
            ApplyDisplay(Current.display == GameSettings.Fullscreen);
        }

        /// <summary>True when the game shows fullscreen now.</summary>
        public static bool IsFullscreen => Screen.fullScreenMode != FullScreenMode.Windowed;

        /// <summary>Switches to fullscreen (borderless, the display's own size) or to a window sized to the pixel grid,
        /// and saves the choice.</summary>
        public static void SetFullscreen(bool on)
        {
            Current.display = on ? GameSettings.Fullscreen : GameSettings.Windowed;
            Save();
            if (!ZoneGame.Unattended) ApplyDisplay(on);
        }

        // Windows, first launch (no display mode chosen yet): the player's default 1920x1080 window does not fit a
        // 1920x1080 laptop screen once the title bar and the taskbar are counted, so it starts as the same pixel-grid
        // window the Options screen would pick (GameSettings.WindowSize). Nothing is saved. macOS keeps its behaviour.
        static void FitFirstWindow()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Screen.fullScreenMode != FullScreenMode.Windowed) return;
            int dw = Display.main.systemWidth, dh = Display.main.systemHeight;
            if (Screen.width < dw && Screen.height <= dh * 0.9f) return;
            var w = GameSettings.WindowSize(dw, dh);
            Screen.SetResolution(w.x, w.y, FullScreenMode.Windowed);
#endif
        }

        static void ApplyDisplay(bool on)
        {
            int dw = Display.main.systemWidth, dh = Display.main.systemHeight;
            if (on) Screen.SetResolution(dw, dh, FullScreenMode.FullScreenWindow);
            else
            {
                var w = GameSettings.WindowSize(dw, dh);
                Screen.SetResolution(w.x, w.y, FullScreenMode.Windowed);
            }
        }
    }
}
