using System;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Pure rules for the dialogue voice: each line opens with ONE short non-verbal sound of the speaker (Orin: a soft
    /// heartbeat double tap, tools/audio/synth/gen_voice.py), then silence while the text types. A line ending in '?'
    /// uses the speaker's question sounds when it has any. The pitch is shifted per line, from the line's text, so
    /// consecutive lines never sound mechanically the same (developer, 2026-12-07: no invented-language babble).
    /// </summary>
    public static class DialogueVoice
    {
        /// <summary>Default largest pitch shift of a line, as a fraction (0.07 is a little over a semitone).</summary>
        public const float DefaultPitchRange = 0.07f;

        /// <summary>True when the line ends in a question mark (ignoring trailing spaces, quotes and closing marks).</summary>
        public static bool IsQuestion(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            for (int i = line.Length - 1; i >= 0; i--)
            {
                char c = line[i];
                if (char.IsWhiteSpace(c) || c == '"' || c == '\'' || c == '»' || c == ')' || c == '”') continue;
                return c == '?';
            }
            return false;
        }

        /// <summary>Clip-name prefix of the speaker's sounds: "voice_{voice}_q" for questions, else "voice_{voice}".
        /// Null when the speaker has no voice.</summary>
        public static string GroupFor(string voice, bool question) =>
            string.IsNullOrEmpty(voice) ? null : (question ? $"voice_{voice}_q" : $"voice_{voice}");

        /// <summary>Index of the sound to play among <paramref name="count"/> variants, picked with
        /// <paramref name="random01"/> in [0,1) and never <paramref name="last"/> when another exists. -1 when empty.</summary>
        public static int Pick(int count, int last, float random01)
        {
            if (count <= 0) return -1;
            if (count == 1) return 0;
            bool skip = last >= 0 && last < count;
            int n = skip ? count - 1 : count;
            int k = (int)(Math.Clamp(random01, 0f, 0.9999f) * n);
            return skip && k >= last ? k + 1 : k;
        }

        /// <summary>Pitch of the sound for <paramref name="line"/>: 1 ± <paramref name="range"/>, fixed for a given text
        /// (a stable hash, so the same line always sounds the same and different lines differ).</summary>
        public static float PitchFor(string line, float range = DefaultPitchRange)
        {
            if (string.IsNullOrEmpty(line) || range <= 0f) return 1f;
            uint h = 2166136261u;                                   // FNV-1a: stable across runs and platforms
            foreach (char c in line) { h ^= c; h *= 16777619u; }
            float u = (h % 10007u) / 10006f;                        // 0..1
            return 1f + (u * 2f - 1f) * range;
        }
    }
}
