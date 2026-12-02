using System;
using System.Collections.Generic;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Pure rules for the dialogue voice (Hollow Knight style): each line gets ONE short spoken phrase when it starts,
    /// then silence while the text types. The phrase length follows the line length (capped), and a line ending in '?'
    /// uses the speaker's question phrases (rising pitch) when it has any.
    /// </summary>
    public static class DialogueVoice
    {
        /// <summary>Shortest phrase wanted, seconds.</summary>
        public const float MinSeconds = 0.4f;
        /// <summary>Longest phrase wanted, seconds.</summary>
        public const float MaxSeconds = 1.2f;
        /// <summary>Phrase seconds at zero characters (before clamping).</summary>
        public const float BaseSeconds = 0.3f;
        /// <summary>Extra phrase seconds per character of the line.</summary>
        public const float SecondsPerChar = 0.009f;
        /// <summary>Phrases this close (seconds) to the best length are all candidates, so lines of similar length vary.</summary>
        public const float Tolerance = 0.15f;

        /// <summary>The phrase length wanted for <paramref name="line"/>: grows with its length, clamped to
        /// [<see cref="MinSeconds"/>, <see cref="MaxSeconds"/>].</summary>
        public static float TargetSeconds(string line)
        {
            int n = string.IsNullOrEmpty(line) ? 0 : line.Trim().Length;
            float s = BaseSeconds + SecondsPerChar * n;
            return s < MinSeconds ? MinSeconds : (s > MaxSeconds ? MaxSeconds : s);
        }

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

        /// <summary>Clip-name prefix of the speaker's phrases: "voice_{voice}_q" for questions, else "voice_{voice}".
        /// Null when the speaker has no voice.</summary>
        public static string GroupFor(string voice, bool question) =>
            string.IsNullOrEmpty(voice) ? null : (question ? $"voice_{voice}_q" : $"voice_{voice}");

        /// <summary>Index of the phrase to play among clips of <paramref name="lengths"/> seconds: the candidates are
        /// those within <see cref="Tolerance"/> of the closest length to <paramref name="target"/>; one is picked with
        /// <paramref name="random01"/> in [0,1), avoiding <paramref name="last"/> when another candidate exists.
        /// Returns -1 for an empty list.</summary>
        public static int Pick(IReadOnlyList<float> lengths, float target, int last, float random01)
        {
            if (lengths == null || lengths.Count == 0) return -1;
            float best = float.MaxValue;
            for (int i = 0; i < lengths.Count; i++) best = Math.Min(best, Math.Abs(lengths[i] - target));
            var cand = new List<int>();
            for (int i = 0; i < lengths.Count; i++)
                if (Math.Abs(lengths[i] - target) <= best + Tolerance && i != last) cand.Add(i);
            if (cand.Count == 0)
                for (int i = 0; i < lengths.Count; i++)
                    if (Math.Abs(lengths[i] - target) <= best + Tolerance) cand.Add(i);
            int k = (int)(Math.Clamp(random01, 0f, 0.9999f) * cand.Count);
            return cand[k];
        }
    }
}
