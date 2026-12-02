using System;

// Eco del puño (design/sistemas/vetas.md, § 3.5 "Eco del puño, especificación"). Pure logic, no scene access.

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Chain of consecutive landed punches. Each punch that lands on an enemy or a boss adds one; with
    /// <c>1 + extra</c> in the chain that punch is a finisher (remate) and the chain starts over. The chain breaks on a
    /// miss (a punch that lands on no enemy), on taking damage, on another action (ram, charge, slam, climb; a jump does
    /// not break it) and when more than <see cref="Window"/> s pass between landed punches. With <c>extra</c> = 0
    /// (no veta) nothing is counted and no punch is a finisher.
    /// </summary>
    public sealed class PunchCombo
    {
        float since;

        /// <summary>Landed punches in the current chain (0 to <see cref="HitsToFinish"/> − 1).</summary>
        public int Count { get; private set; }
        /// <summary>Punches in a full chain, the last one being the finisher (0 = off).</summary>
        public int HitsToFinish { get; private set; }
        /// <summary>Longest gap (s) between two landed punches of a chain.</summary>
        public float Window { get; private set; }
        /// <summary>True while a veta grants a finisher.</summary>
        public bool Enabled => HitsToFinish > 1;
        /// <summary>True if the next punch, should it land, is a finisher.</summary>
        public bool NextIsFinisher => Enabled && Count + 1 >= HitsToFinish;

        /// <summary>Creates a chain with <paramref name="extra"/> punches before the finisher (vetas.json
        /// <c>punchCombo</c>) and the gap window (vetas.json <c>rules.comboWindow</c>).</summary>
        public PunchCombo(int extra = 0, float window = 0.4f) => Configure(extra, window);

        /// <summary>Changes the tuning (an altar changed the vetas). Turning it off, or a shorter chain, resets the count.</summary>
        public void Configure(int extra, float window)
        {
            int hits = extra > 0 ? extra + 1 : 0;
            if (hits != HitsToFinish) Reset();
            HitsToFinish = hits;
            Window = Math.Max(0f, window);
        }

        /// <summary>Advances the gap clock; <paramref name="otherAction"/> (ram, charge, slam, climb) breaks the chain.</summary>
        public void Tick(float dt, bool otherAction = false)
        {
            if (Count == 0) return;
            if (otherAction) { Reset(); return; }
            since += Math.Max(0f, dt);
            if (since > Window) Reset();
        }

        /// <summary>A punch landed on an enemy or a boss. Returns true when it is the finisher (the chain then restarts).</summary>
        public bool Land()
        {
            if (!Enabled) return false;
            if (since > Window) Count = 0;
            since = 0f;
            Count++;
            if (Count < HitsToFinish) return false;
            Count = 0;
            return true;
        }

        /// <summary>A punch hit no enemy, or the giant was hurt: the chain breaks.</summary>
        public void Reset() { Count = 0; since = 0f; }

        /// <summary>Hits a small enemy loses to one punch: 1, or the finisher's multiplier rounded (at least 1). Small
        /// enemies count whole hits (enemigos.json <c>hits</c>), bosses take <c>punchDamage × mult</c>.</summary>
        public static int EnemyHits(bool finisher, float finisherDamage) =>
            finisher ? Math.Max(1, (int)Math.Round(finisherDamage, MidpointRounding.AwayFromZero)) : 1;

        /// <summary>Damage multiplier of a punch: <paramref name="finisherDamage"/> on a finisher, otherwise 1.</summary>
        public static float DamageMult(bool finisher, float finisherDamage) => finisher ? Math.Max(1f, finisherDamage) : 1f;
    }
}
