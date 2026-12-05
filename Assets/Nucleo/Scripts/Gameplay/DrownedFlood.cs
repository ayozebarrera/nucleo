using System;
using UnityEngine;

// M3's own mechanic (design/combate/jefes-mecanicas.md, "M3"): in phase 2 the pit under the grate overflows and the
// arena floods. The tide comes in cycles: a rumble with water pouring in from the walls (warning), a smooth rise, a
// stretch of deep water where El Ahogado swims under the surface and only surfaces to strike (exposed), then the water
// drains through the grate and the floor is dry for a while before the next rise. Numbers in DrownedFloodConfig
// (ahogado.json "flood"). Pure rules, no scene access (DrownedFloodTests); the view is DrownedBoss.cs and
// RoomView.Flood.cs.

namespace Nucleo.Gameplay
{
    /// <summary>Every number of M3's flood. Times in seconds, distances in metres, speeds in m/s. Defaults match the
    /// shipped JSON.</summary>
    [Serializable]
    public sealed class DrownedFloodConfig
    {
        /// <summary>Depth of the raised water over the arena floor: more than the golem's body (2.3 m), so it swims; less
        /// than her height, so she can always stand up out of it.</summary>
        public float depth = 3.2f;
        /// <summary>The rumble before every rise: water pours in from the walls and wells up through the grate, the level
        /// still low (the warning, at least <see cref="EnemyCatalog.MinTelegraph"/>).</summary>
        public float warn = 1.4f;
        /// <summary>How long the level takes to rise from the floor to <see cref="depth"/> (eased in and out).</summary>
        public float rise = 2.6f;
        /// <summary>How long the water stays up before it may drain (it drains only between her attacks).</summary>
        public float hold = 11f;
        /// <summary>How long the level takes to drain back through the grate (eased in and out).</summary>
        public float drain = 2.4f;
        /// <summary>Dry stretch between a drain and the next rumble (her land attacks; it also needs her between attacks).</summary>
        public float dry = 9f;
        /// <summary>When the water is up her first attack comes no later than this.</summary>
        public float firstAttack = 0.8f;

        [Header("Swimming (between attacks she swims under the surface toward the hero; punches pass over her)")]
        /// <summary>Swim speed and the distance she keeps from the hero's x while under.</summary>
        public float swimSpeed = 3.2f, swimKeep = 1.5f;
        /// <summary>How far under the surface the top of her body swims (her back crystals break the surface).</summary>
        public float swimDepth = 0.15f;
        /// <summary>Her lean while she swims (degrees: lying along the water) and the share of her height she then spans.</summary>
        public float swimLean = 62f, swimTall = 0.42f;
        /// <summary>In deep water her answer to a golem glued to her slaps the surface: its box starts this far under it.</summary>
        public float slapBelow = 0.25f;

        [Header("Breach (the rise, in deep water: she bursts up through the surface under the hero, then floats exposed)")]
        /// <summary>Telegraph (bubbles boil and rings spread over the spot) and the exposed float after (punish).</summary>
        public float breachTelegraph = 1.1f, breachRecover = 1.9f;
        /// <summary>How high above the surface the breach hurts (m).</summary>
        public float breachAbove = 1.0f;
        /// <summary>Share of her height above the surface at the top of the breach and while she floats exposed.</summary>
        public float breachShow = 0.62f, floatShow = 0.42f;

        [Header("Look and sound (DrownedBoss.cs)")]
        /// <summary>Pours from cracks in the side walls: how many per wall, their height over the floor (m), width.</summary>
        public int pours = 2;
        public float pourHeight = 8.5f, pourWidth = 0.55f;
        /// <summary>The pours' own faint glow (emission of their pale water colour), so they read in the dark hall.</summary>
        public float pourGlow = 0.35f;
        /// <summary>The rumble's camera shake (each beat) and its beats per second.</summary>
        public float rumbleShake = 0.12f, rumbleRate = 2.5f;
        /// <summary>Clip names and volumes (Assets/Audio/Sfx).</summary>
        public string rumbleSound = "eruption_far", drainSound = "ahogado_sink";
        public float rumbleVolume = 0.8f, drainVolume = 0.7f;

        /// <summary>Every telegraph of the flood, for checks.</summary>
        public float[] Telegraphs => new[] { warn, breachTelegraph };
    }

    /// <summary>Where the tide is: Low (dry floor), Warning (rumble, pouring in), Rising, High (deep water), Draining.</summary>
    public enum TidePhase { Low, Warning, Rising, High, Draining }

    /// <summary>
    /// The tide of M3's arena (no scene access). Transitions:
    /// <code>
    /// Low (never started)  → Warning   (Begin: phase 2's overflow)
    /// Warning              → Rising    (warn over)
    /// Rising               → High      (rise over; level 1)
    /// High                 → Draining  (hold over and she is between attacks)
    /// Draining             → Low       (drain over; level 0)
    /// Low (started)        → Warning   (dry over and she is between attacks)
    /// any                  → Draining  (Recede: she is beaten; from the current level) → Low, stopped for good
    /// </code>
    /// The level eases in and out (smootherstep): no step, no constant-speed lift.
    /// </summary>
    public sealed class DrownedTide
    {
        readonly DrownedFloodConfig c;
        float drainFrom = 1f;
        bool stopped;

        /// <summary>The tide of a flood tuned by <paramref name="config"/>.</summary>
        public DrownedTide(DrownedFloodConfig config) { c = config ?? new DrownedFloodConfig(); }

        /// <summary>Current phase.</summary>
        public TidePhase Phase { get; private set; } = TidePhase.Low;
        /// <summary>Seconds in the current phase.</summary>
        public float T { get; private set; }
        /// <summary>True once the first rise has been called (phase 2).</summary>
        public bool Started { get; private set; }
        /// <summary>True after <see cref="Recede"/>: it never rises again.</summary>
        public bool Stopped => stopped;
        /// <summary>True while the water is up and her attacks are the water ones.</summary>
        public bool Flooded => Phase == TidePhase.High;
        /// <summary>True while the level is moving or about to (no attack starts then).</summary>
        public bool Turning => Phase is TidePhase.Warning or TidePhase.Rising or TidePhase.Draining;
        /// <summary>Progress of the warning in [0, 1] (0 outside it).</summary>
        public float WarnProgress => Phase == TidePhase.Warning ? Mathf.Clamp01(T / Mathf.Max(0.01f, c.warn)) : 0f;

        /// <summary>Level of the water in [0, 1] of <see cref="DrownedFloodConfig.depth"/> over the arena floor.</summary>
        public float Level => Phase switch
        {
            TidePhase.Rising => Ease(T / Mathf.Max(0.01f, c.rise)),
            TidePhase.High => 1f,
            TidePhase.Draining => drainFrom * (1f - Ease(T / Mathf.Max(0.01f, DrainTime))),
            _ => 0f,
        };

        /// <summary>The water's depth over the floor right now (m).</summary>
        public float Depth => Level * c.depth;

        /// <summary>Vertical speed of the level (m/s), for the look (pouring, surface rings).</summary>
        public float Speed => Phase switch
        {
            TidePhase.Rising => c.depth * EaseSlope(T / Mathf.Max(0.01f, c.rise)) / Mathf.Max(0.01f, c.rise),
            TidePhase.Draining => -c.depth * drainFrom * EaseSlope(T / Mathf.Max(0.01f, DrainTime)) / Mathf.Max(0.01f, DrainTime),
            _ => 0f,
        };

        float DrainTime => c.drain * Mathf.Max(0.25f, drainFrom);

        /// <summary>Smootherstep: zero speed and zero acceleration at both ends.</summary>
        public static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * k * (k * (k * 6f - 15f) + 10f); }

        static float EaseSlope(float k) { k = Mathf.Clamp01(k); return 30f * k * k * (k - 1f) * (k - 1f); }

        /// <summary>Phase 2 began (the overflow): the first rumble starts now. Ignored once started or stopped.</summary>
        public void Begin()
        {
            if (Started || stopped) return;
            Started = true;
            Enter(TidePhase.Warning);
        }

        /// <summary>She is beaten: the water drains from wherever it is and never rises again.</summary>
        public void Recede()
        {
            if (stopped) return;
            stopped = true;
            float l = Level;
            if (l <= 0f) { Enter(TidePhase.Low); return; }
            drainFrom = l;
            Enter(TidePhase.Draining);
        }

        /// <summary>Advances the tide. <paramref name="between"/>: she is between attacks (wading or swimming), the only
        /// time the water may start to drain or a new rumble may start. Returns the phase entered this step, if any.</summary>
        public TidePhase? Tick(float dt, bool between)
        {
            T += dt;
            switch (Phase)
            {
                case TidePhase.Warning:
                    if (T >= c.warn) return Enter(TidePhase.Rising);
                    break;
                case TidePhase.Rising:
                    if (T >= c.rise) return Enter(TidePhase.High);
                    break;
                case TidePhase.High:
                    if (T >= c.hold && between) { drainFrom = 1f; return Enter(TidePhase.Draining); }
                    break;
                case TidePhase.Draining:
                    if (T >= DrainTime) return Enter(TidePhase.Low);
                    break;
                case TidePhase.Low:
                    if (Started && !stopped && T >= c.dry && between) return Enter(TidePhase.Warning);
                    break;
            }
            return null;
        }

        TidePhase Enter(TidePhase p) { Phase = p; T = 0f; return p; }
    }
}
