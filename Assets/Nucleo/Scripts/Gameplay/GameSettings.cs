using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The player's options (the Options screen, reachable from the pause and the title): music and effects volume in
    /// <see cref="Steps"/> notches, fullscreen or window, the language and the camera shake. Saved as JSON in
    /// settings.json next to the saves (the file that already held the language). Pure data plus pure rules so it is
    /// tested without a player: parsing with defaults and clamping, stepping, the gains the mixer applies (the
    /// <c>-nucleoMute</c> flag always wins) and the window size.
    /// </summary>
    [Serializable]
    public sealed class GameSettings
    {
        /// <summary>Notches of a volume slider (0 = silent, <see cref="Steps"/> = the mix's own loudness).</summary>
        public const int Steps = 10;
        /// <summary><see cref="display"/> value for fullscreen.</summary>
        public const string Fullscreen = "full";
        /// <summary><see cref="display"/> value for a window.</summary>
        public const string Windowed = "window";

        /// <summary>Language code ("es", "en"); empty until the player picks one (then the system language decides).</summary>
        public string language = "";
        /// <summary>Music volume notch, 0..<see cref="Steps"/>.</summary>
        public int music = Steps;
        /// <summary>Effects volume notch (one-shots, ambience, voices, menu sounds), 0..<see cref="Steps"/>.</summary>
        public int sfx = Steps;
        /// <summary><see cref="Fullscreen"/>, <see cref="Windowed"/> or empty (never chosen: the player's own launch mode).</summary>
        public string display = "";
        /// <summary>Camera shake on hits and bosses.</summary>
        public bool cameraShake = true;
        /// <summary><see cref="controls"/> value for the Hollow Knight layout (the default).</summary>
        public const string ControlsClassic = "hk";
        /// <summary><see cref="controls"/> value for the WASD layout.</summary>
        public const string ControlsAlternative = "wasd";
        /// <summary>Keyboard layout: <see cref="ControlsClassic"/> or <see cref="ControlsAlternative"/> (ControlMap).</summary>
        public string controls = ControlsClassic;
        /// <summary>The keys and buttons the player rebound (ControlMap.Bind); empty: the presets.</summary>
        public List<BindingOverride> bindings = new();

        /// <summary>Parses <paramref name="json"/> (fields left out keep their defaults; null, empty or broken JSON gives
        /// the defaults) and clamps it.</summary>
        public static GameSettings FromJson(string json)
        {
            var s = new GameSettings();
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, s); }
                catch (Exception) { s = new GameSettings(); }
            }
            s.Clamp();
            return s;
        }

        /// <summary>The JSON written to settings.json.</summary>
        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>Puts every field back in range (notches 0..<see cref="Steps"/>, an unknown display mode forgotten).</summary>
        public void Clamp()
        {
            music = Math.Clamp(music, 0, Steps);
            sfx = Math.Clamp(sfx, 0, Steps);
            language ??= "";
            if (display != Fullscreen && display != Windowed) display = "";
            if (controls != ControlsClassic && controls != ControlsAlternative) controls = ControlsClassic;
            bindings ??= new List<BindingOverride>();
            bindings.RemoveAll(b => b == null || string.IsNullOrEmpty(b.control) || !Enum.TryParse(b.action, out GameAction _)
                                    || (!b.pad && b.layout != nameof(ControlLayout.Classic) && b.layout != nameof(ControlLayout.Alternative)));
        }

        /// <summary>Moves the music notch by <paramref name="delta"/> (clamped); true when it changed.</summary>
        public bool StepMusic(int delta) { int v = Math.Clamp(music + delta, 0, Steps); bool c = v != music; music = v; return c; }

        /// <summary>Moves the effects notch by <paramref name="delta"/> (clamped); true when it changed.</summary>
        public bool StepSfx(int delta) { int v = Math.Clamp(sfx + delta, 0, Steps); bool c = v != sfx; sfx = v; return c; }

        /// <summary>The gain of notch <paramref name="step"/>: squared, so each notch sounds like a similar drop (the ear
        /// hears loudness roughly logarithmically; a linear slider would do almost nothing until its last notches).</summary>
        public static float Gain(int step)
        {
            float k = Math.Clamp(step, 0, Steps) / (float)Steps;
            return k * k;
        }

        /// <summary>The music gain to apply; 0 when <paramref name="muted"/> (the mute flag overrides the slider).</summary>
        public float MusicOut(bool muted) => muted ? 0f : Gain(music);

        /// <summary>The effects gain to apply; 0 when <paramref name="muted"/>.</summary>
        public float SfxOut(bool muted) => muted ? 0f : Gain(sfx);

        /// <summary>Percentage shown next to a slider (the notch, not the squared gain).</summary>
        public static int Percent(int step) => Math.Clamp(step, 0, Steps) * 100 / Steps;

        /// <summary>The window for <see cref="Windowed"/> on a <paramref name="displayW"/> x <paramref name="displayH"/>
        /// display: the largest whole multiple of the game's 640x360 grid that leaves room for the title bar and the dock
        /// (at most 90 % of the display height), at least 640x360.</summary>
        public static Vector2Int WindowSize(int displayW, int displayH)
        {
            int k = Math.Max(1, Math.Min(displayW / 640, (int)(displayH * 0.9f) / 360));
            if (k > 1 && k * 640 >= displayW) k--;
            return new Vector2Int(640 * k, 360 * k);
        }
    }
}
