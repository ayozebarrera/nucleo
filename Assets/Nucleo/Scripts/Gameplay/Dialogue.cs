using System;
using System.Collections.Generic;

namespace Nucleo.Gameplay
{
    /// <summary>One thing a character can say, with the conditions for saying it.</summary>
    [Serializable]
    public sealed class DialogueEntry
    {
        /// <summary>Stable id; once said, the flag "dlg:{id}" is set.</summary>
        public string id;
        /// <summary>Keys the player must hold.</summary>
        public string[] needKeys = Array.Empty<string>();
        /// <summary>Keys the player must not hold.</summary>
        public string[] lackKeys = Array.Empty<string>();
        /// <summary>Said only the first time.</summary>
        public bool once;
        /// <summary>Key given when said (e.g. LEER after deciphering the inscription).</summary>
        public string giveKey;
        /// <summary>Lines, in order.</summary>
        public string[] lines = Array.Empty<string>();
    }

    /// <summary>A character's dialogue file (Assets/Nucleo/Data/Dialogue/*.json).</summary>
    [Serializable]
    public sealed class DialogueDef
    {
        /// <summary>Speaker name shown in the box.</summary>
        public string speaker;
        /// <summary>Voice set of the speaker: the clips voice_{voice}_NN (and voice_{voice}_q_NN for questions) in
        /// Assets/Audio/Voice. Empty: the speaker is silent. See <see cref="DialogueVoice"/>.</summary>
        public string voice;
        /// <summary>Voice set that answers when a conversation ends (one phrase; "giant": the golem hums). Empty: none.</summary>
        public string replyVoice;
        /// <summary>Entries in priority order: the first one whose conditions hold is said.</summary>
        public DialogueEntry[] entries = Array.Empty<DialogueEntry>();

        /// <summary>A condition: a key, or "flag:ID" for a world flag (e.g. "flag:G11:boss", the guardian beaten).</summary>
        public static bool Holds(GameState state, string cond) =>
            cond.StartsWith("flag:", StringComparison.Ordinal) ? state.Flag(cond.Substring(5)) : state.Has(cond);

        /// <summary>The entry to say now, or null. Pure: reads the state, changes nothing.</summary>
        public DialogueEntry Pick(GameState state)
        {
            foreach (var e in entries)
            {
                if (e.once && state.Flag("dlg:" + e.id)) continue;
                bool ok = true;
                foreach (var k in e.needKeys) if (!Holds(state, k)) { ok = false; break; }
                if (ok) foreach (var k in e.lackKeys) if (Holds(state, k)) { ok = false; break; }
                if (ok) return e;
            }
            return null;
        }

        /// <summary>Records that an entry was said (flag, and its key if any). Returns true if a new key was given.</summary>
        public static bool Said(DialogueEntry e, GameState state)
        {
            state.SetFlag("dlg:" + e.id);
            return !string.IsNullOrEmpty(e.giveKey) && state.Give(e.giveKey);
        }
    }
}
