using System;
using UnityEngine;

// Tuning of the B10 boss, "Guardiana del bosque" (design/zonas/bosque-hundido.md, "La jefa: Guardiana del bosque";
// design/concepto.md, "Decisión de combate (2026-12-02, tarde)"). Values: Assets/Nucleo/Data/guardian-bosque.json.
// Pure data and rules, no scene access (unit-tested).

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Every gameplay number of the forest guardian (the doe). Times in seconds, distances in metres. Defaults match the
    /// shipped JSON so a missing file still gives a playable fight. Won by punching: no nodes, no stuns.
    /// </summary>
    [Serializable]
    public sealed class ForestGuardianConfig
    {
        /// <summary>Smallest telegraph allowed for any attack (fairness rule of the combat decision).</summary>
        public const float MinTelegraph = 0.6f;

        [Header("Health")]
        /// <summary>Health lost per punch (of 100).</summary>
        public float punchDamage = 1.67f;
        /// <summary>Health at or below which each new phase starts (descending): phase 1 adds spores, phase 2 the ledge leap.</summary>
        public float[] phaseThresholds = { 66f, 33f };
        /// <summary>Hearts every hit takes.</summary>
        public int damage = 1;
        /// <summary>At 0 health she lies down; the purification plays this long after (s), as the closing moment.</summary>
        public float defeatPurifyDelay = 1.2f;

        [Header("Movement")]
        /// <summary>Trot speed (the hero runs at 6.5).</summary>
        public float trotSpeed = 5f;
        /// <summary>She likes to stand this far from the hero, give or take the tolerance.</summary>
        public float keepDistance = 6f, keepTolerance = 1.5f;
        /// <summary>Trot range: [left + margin, right - margin] (clear of the 2 m root steps under the ledges).</summary>
        public float arenaMargin = 19f;

        [Header("Rhythm")]
        /// <summary>Wait before the first attack and between attacks (the punish window after each recovery).</summary>
        public float firstAttackDelay = 1f, attackGap = 0.6f;
        /// <summary>Each gap adds a random 0..jitter (s): a variable rhythm, never a metronome.</summary>
        public float attackGapJitter = 0.35f;
        /// <summary>From this phase on (0-based) the charge runs straight into a root wave toward the hero (a chain).</summary>
        public int chainFromPhase = 1;

        [Header("Charge (low gallop across the arena; dash through her or bounce over on a mushroom)")]
        public float chargeWindup = 0.75f, chargeSpeed = 14f, chargeEndMargin = 18.5f, chargeHurtHeight = 1.8f, chargeRecover = 0.9f;
        public float chargeMaxRange = 16f, chargeMinRun = 4f;

        [Header("Roots (a root wave along the floor; jump it)")]
        public float rootWindup = 0.7f, rootSpeed = 6f, rootRecover = 0.55f;

        [Header("Spores (phase 1+: clouds sink and linger on marked spots; walk out)")]
        public int sporeCount = 3;
        public float sporeWindup = 0.7f, sporeSpacing = 4f, sporeStartHeight = 5.5f, sporeFallSpeed = 2.2f, sporeHoverHeight = 1.2f;
        public float sporeLinger = 2.5f, sporeRadius = 0.8f, sporeArm = 0.5f, sporeRecover = 0.35f;

        [Header("Ledge leap and root fan (phase 2)")]
        public float leapWindup = 0.6f, leapTime = 0.7f, leapArc = 3.5f;
        public int fanBursts = 2;
        public float fanWindup = 0.75f, fanSpacing = 3f, eruptLife = 0.6f, fanGap = 0.35f;

        [Header("Arena mushrooms (design/combate/jefes-mecanicas.md, B10: setas sprout from phase 1 on)")]
        /// <summary>First phase (0-based: 1 = below the first threshold) in which the mushrooms sprout.</summary>
        public int setaFromPhase = 1;
        /// <summary>Room x of each mushroom (fixed spots on the arena floor, between the stumps).</summary>
        public float[] setaSpots = { 19.5f, 29.5f, 39.5f };
        /// <summary>Cap width and cap-top height above the floor (m), like the 'm' mushrooms.</summary>
        public float setaWidth = 3.0f, setaHeight = 1.7f;
        /// <summary>Telegraph (ground bulge, spores), delay between spots, growth time, wilting at the end (s).</summary>
        public float setaWarn = 1.2f, setaStagger = 0.35f, setaGrow = 0.35f, setaWilt = 0.8f;
        /// <summary>Extra margin each side: a spot is free when neither the hero nor the doe is within it (m).</summary>
        public float setaClear = 0.4f;
        /// <summary>A punch from above after a mushroom bounce staggers her this long (s), at most once every cooldown.</summary>
        public float staggerTime = 1.0f, staggerCooldown = 5f;
        /// <summary>"From above": the golem's feet at most this far below her body's centre (m).</summary>
        public float staggerAboveMargin = 1.2f;
        /// <summary>Falling onto her back after a bounce counts as a hit from above: feet within this band under her top (m),
        /// and the golem hops off at <c>landHopSpeed</c> (m/s), like off the beetle.</summary>
        public float landBand = 0.9f, landHopSpeed = 9f;

        /// <summary>Every telegraph of the fight, for checks.</summary>
        public float[] Telegraphs => new[] { chargeWindup, rootWindup, sporeWindup, leapWindup, fanWindup };

        /// <summary>Phase for a health value: 0, then +1 at each threshold reached.</summary>
        public int PhaseFor(float health)
        {
            int p = 0;
            foreach (var t in phaseThresholds) if (health <= t) p++;
            return p;
        }

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static ForestGuardianConfig FromJson(string json)
        {
            var c = new ForestGuardianConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }
}
