using System;
using UnityEngine;

// The rhythm of the deep floor bosses (Story: jefes-ritmo; production/qa/jefes.md, "Ritmo de los jefes"). With the bold
// fight pilot the Centinela (R9), el Ahogado (M3) and la Sombra (N2) still fell in 25–31 s even after CrowdGuard: most of
// the damage went into their punish windows, and the Centinela gave away ~5 free punches while waking for phase 2.
// Decision (by recommendation, 2026-12-04; health NOT raised; light, fair, readable HK-style combat):
//  1. Phase transitions are invulnerable: punches clang off with a spark and the existing rebound sound.
//  2. Punish windows are a bit shorter and give at most windowHits useful punches; then the boss pulls himself together
//     (the window ends at once and he walks again). The pilot showed as many punches landing in the walk after a window
//     as in the window itself, so the window is the whole opening between two attacks (recover + walk): once spent he is
//     composed and punches clang off until his next telegraph.
//  3. Punches during his telegraphs still count (developer's decision): untouched here.
// Numbers: the "rhythm" block of each boss JSON. Pure data and rules, no scene access (unit-tested in BossRhythmTests).

namespace Nucleo.Gameplay
{
    /// <summary>Tuning of a boss's fight rhythm. Lives as the <c>rhythm</c> block of each boss JSON.</summary>
    [Serializable]
    public sealed class BossRhythmConfig
    {
        /// <summary>Useful punches per punish window; the punch that reaches it ends the window (0 = no limit).</summary>
        public int windowHits = 2;
        /// <summary>Punches during a phase transition clang off (no damage).</summary>
        public bool shiftBraced = true;
        /// <summary>The window is the whole opening between two of his attacks (his recover and the walk after it). Once
        /// it is spent he is composed: punches clang off until his next telegraph, where they count again.</summary>
        public bool guardWhenSpent = true;
    }

    /// <summary>Counts the useful punches of one punish window (pure).</summary>
    public sealed class PunishWindow
    {
        readonly BossRhythmConfig c;

        /// <summary>Punches landed in the current window.</summary>
        public int Hits { get; private set; }
        int max = -1;

        /// <summary>A counter with this tuning (null: defaults).</summary>
        public PunishWindow(BossRhythmConfig config) { c = config ?? new BossRhythmConfig(); }

        /// <summary>True once the window has given every punch it gives.</summary>
        public bool Spent => BossRhythm.WindowSpent(Hits, max >= 0 ? max : c.windowHits);

        /// <summary>A new window opens (the boss starts recovering).</summary>
        public void Open() { Hits = 0; max = -1; }

        /// <summary>A new window that gives <paramref name="hits"/> punches instead of the usual (a bigger opening, such
        /// as La Sombra exposed after a copy).</summary>
        public void Open(int hits) { Hits = 0; max = Math.Max(0, hits); }

        /// <summary>Ends the window at once, as if its last punch had landed (a stun that was its own window).</summary>
        public void Spend() => Hits = Math.Max(Hits, Math.Max(1, c.windowHits));

        /// <summary>A punch landed in the window; returns true if that punch spent it (the boss pulls himself together).</summary>
        public bool Note()
        {
            Hits++;
            return Spent;
        }
    }

    /// <summary>Rules shared by the bosses (pure).</summary>
    public static class BossRhythm
    {
        /// <summary>True if <paramref name="hits"/> punches spend a window that gives <paramref name="max"/> (0 or less:
        /// never).</summary>
        public static bool WindowSpent(int hits, int max) => max > 0 && hits >= max;

        /// <summary>True if a punch during a phase transition clangs off.</summary>
        public static bool ShiftDeflects(bool shifting, BossRhythmConfig c) => shifting && (c == null || c.shiftBraced);

        /// <summary>True if a punch clangs off: during a phase transition, or in the opening between attacks
        /// (<paramref name="inOpening"/>: recovering or walking) once its window is <paramref name="spent"/>.</summary>
        public static bool Deflects(bool shifting, bool inOpening, bool spent, BossRhythmConfig c)
        {
            c ??= new BossRhythmConfig();
            return ShiftDeflects(shifting, c) || (c.guardWhenSpent && inOpening && spent);
        }
    }
}
