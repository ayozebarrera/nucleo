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
        /// <summary>World flag set when said (e.g. "orin:presentado" after the friend gives his name). Empty: none.</summary>
        public string setFlag;
        /// <summary>A "camp" entry (memories, jars, new requests; campamento-y-peticiones.md § 5 rule 6): at most
        /// <see cref="DialogueDef.maxPacedPerVisit"/> of these are said per visit; the rest wait for the next one.</summary>
        public bool paced;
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
        /// <summary>Most <see cref="DialogueEntry.paced"/> entries said in one visit to the speaker's room (0: no limit).</summary>
        public int maxPacedPerVisit;

        /// <summary>True if a paced entry must wait: the visit already had its share.</summary>
        public bool PaceFull(int pacedThisVisit) => maxPacedPerVisit > 0 && pacedThisVisit >= maxPacedPerVisit;

        /// <summary>A condition: a key, or "flag:ID" for a world flag (e.g. "flag:G11:boss", the guardian beaten).</summary>
        public static bool Holds(GameState state, string cond) =>
            cond.StartsWith("flag:", StringComparison.Ordinal) ? state.Flag(cond.Substring(5)) : state.Has(cond);

        /// <summary>The entry to say now, or null. Pure: reads the state, changes nothing.
        /// <paramref name="pacedThisVisit"/>: paced entries already said in this visit (the caller counts them and
        /// starts again at 0 on each arrival); once the visit is full, paced entries are passed over.</summary>
        public DialogueEntry Pick(GameState state, int pacedThisVisit = 0)
        {
            bool full = PaceFull(pacedThisVisit);
            foreach (var e in entries)
            {
                if (e.once && state.Flag("dlg:" + e.id)) continue;
                if (e.paced && full) continue;
                bool ok = true;
                foreach (var k in e.needKeys) if (!Holds(state, k)) { ok = false; break; }
                if (ok) foreach (var k in e.lackKeys) if (Holds(state, k)) { ok = false; break; }
                if (ok) return e;
            }
            return null;
        }

        /// <summary>True if the speaker has something new to say now: <see cref="Pick"/> would return a
        /// <see cref="DialogueEntry.once"/> entry (never said). The friend waves when it is so (§ 5 rule 3).</summary>
        public bool HasNews(GameState state, int pacedThisVisit = 0)
        {
            var e = Pick(state, pacedThisVisit);
            return e != null && e.once;
        }

        /// <summary>Records that an entry was said (flag, and its key if any). Returns true if a new key was given.</summary>
        public static bool Said(DialogueEntry e, GameState state)
        {
            state.SetFlag("dlg:" + e.id);
            if (!string.IsNullOrEmpty(e.setFlag)) state.SetFlag(e.setFlag);
            return !string.IsNullOrEmpty(e.giveKey) && state.Give(e.giveKey);
        }
    }

    /// <summary>
    /// The friend's name (design/narrativa/campamento-y-peticiones.md, "Orin y Musgo"): until he introduces himself at
    /// the camp his lines carry no name; from then on, "Orin". He does it on a return to G1 after his first words
    /// ("hola"): <see cref="OnRoomEntered"/> marks that return and the entry "presentacion" of amigo.json sets
    /// <see cref="IntroducedFlag"/> when said. Both flags are saved with the rest of the world flags.
    /// </summary>
    public static class Orin
    {
        /// <summary>Set once the friend has given his name (the entry "presentacion" of amigo.json).</summary>
        public const string IntroducedFlag = "orin:presentado";
        /// <summary>Set when the golem comes back to G1 after the friend's first words: the introduction can come.</summary>
        public const string BackFlag = "orin:volvio";
        /// <summary>The camp room, where the friend stays.</summary>
        public const string CampRoom = "G1";
        /// <summary>Id of the introduction entry and of the friend's first words.</summary>
        public const string IntroEntry = "presentacion", FirstEntry = "hola";

        /// <summary>True once the friend has said his name.</summary>
        public static bool Introduced(GameState state) => state != null && state.Flag(IntroducedFlag);

        /// <summary>The name over the friend's lines: <paramref name="name"/> once introduced, else empty (no label).</summary>
        public static string Label(GameState state, string name) => Introduced(state) ? name ?? "" : "";

        /// <summary>World flag of the last guardian (N2) beaten: the ending is near.</summary>
        public const string EndNearFlag = "N2:boss";

        /// <summary>The golem entered <paramref name="roomId"/> in play: entering G1 after a visit in which the friend
        /// already said "hola" is a return. Once N2's guardian has fallen any entry to G1 counts as a return, so the
        /// introduction is always available before the last words ("fin_cerca" needs <see cref="IntroducedFlag"/>):
        /// the endings call the golem "Musgo" (propuesta de textos 2026-12-07, decision F4a).</summary>
        public static void OnRoomEntered(GameState state, string roomId)
        {
            if (state != null && roomId == CampRoom && (state.Flag("dlg:" + FirstEntry) || state.Flag(EndNearFlag)))
                state.SetFlag(BackFlag);
        }
    }
}
