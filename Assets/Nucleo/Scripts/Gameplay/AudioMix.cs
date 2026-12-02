using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The mix settings (Assets/Nucleo/Data/audio-mix.json, spec design/audio/mezcla.md section 5): bus gains, the music
    /// ducking under a voice phrase or a big cue, the corruption bed's volume by distance and the per-clip instance limits.
    /// Pure data plus pure rules (<see cref="DuckStep"/>, <see cref="LimitFor"/>, <see cref="ChooseSlot"/>,
    /// <see cref="CorruptionVolume"/>) so it is tested without audio.
    /// </summary>
    [Serializable]
    public sealed class AudioMix
    {
        /// <summary>Bus gains (multiply every call's volume; 1 = the file's own loudness).</summary>
        public float sfxVolume = 1f, musicVolume = 0.55f, ambienceVolume = 0.8f, voiceVolume = 1f;
        /// <summary>Music gain while ducked (0.5 = -6 dB) and the seconds to get there and back.</summary>
        public float duckGain = 0.5f, duckAttack = 0.1f, duckRelease = 0.4f;
        /// <summary>corruption_hum (second bed): volume when the nearest live corruption is at or within
        /// <see cref="corruptionNear"/> m, and at or beyond <see cref="corruptionFar"/> m.</summary>
        public float corruptionNearVolume = 0.6f, corruptionFarVolume = 0.35f, corruptionNear = 3f, corruptionFar = 14f;
        /// <summary>Second bed in the friend's room (his camp fire) and its volume.</summary>
        public string campBed = "camp_fire";
        /// <summary>Volume of <see cref="campBed"/>.</summary>
        public float campBedVolume = 0.6f;
        /// <summary>The title screen's music and main bed (the camp on the lip of La Grieta at blue hour).</summary>
        public string titleMusic = "prologue_theme", titleBed = "title_night";
        /// <summary>Volume of <see cref="titleBed"/>.</summary>
        public float titleBedVolume = 0.8f;
        /// <summary>Short cue per heart regained by the regeneration veta, and its volume.</summary>
        public string regenSound = "regen_tick";
        /// <summary>Volume of <see cref="regenSound"/>.</summary>
        public float regenVolume = 0.6f;
        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static AudioMix FromJson(string json)
        {
            var m = new AudioMix();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, m);
            return m;
        }

        /// <summary>One step of the music duck: moves <paramref name="level"/> towards <see cref="duckGain"/> while
        /// <paramref name="ducked"/> (over <see cref="duckAttack"/> s) and back to 1 otherwise (over
        /// <see cref="duckRelease"/> s). Linear in gain, so the full swing takes exactly those times.</summary>
        public float DuckStep(float level, bool ducked, float dt)
        {
            float target = ducked ? Mathf.Clamp01(duckGain) : 1f;
            float span = Mathf.Max(0.0001f, 1f - Mathf.Clamp01(duckGain));
            float secs = ducked ? duckAttack : duckRelease;
            float rate = secs <= 0f ? float.MaxValue : span / secs;
            return Mathf.MoveTowards(level, target, rate * dt);
        }

        /// <summary>corruption_hum volume for the nearest live corruption at <paramref name="distance"/> m; 0 when there is
        /// none (<paramref name="distance"/> negative or infinite).</summary>
        public float CorruptionVolume(float distance)
        {
            if (distance < 0f || float.IsInfinity(distance) || float.IsNaN(distance)) return 0f;
            float k = Mathf.InverseLerp(corruptionNear, corruptionFar, distance);
            return Mathf.Lerp(corruptionNearVolume, corruptionFarVolume, k);
        }

    }
}
