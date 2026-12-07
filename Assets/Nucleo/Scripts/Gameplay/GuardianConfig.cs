using System;
using UnityEngine;

// Tuning of the G11 boss, "Guardián de la grieta" (design/progresion-y-mapa.md, "El guardián de la grieta").
// Values: Assets/Nucleo/Data/guardian-grieta.json. Pure data and rules, no scene access (unit-tested).

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Every number of the G11 guardian fight. Times in seconds, distances in metres (1 cell = 1 m), x positions in
    /// room-local metres. Defaults match the shipped JSON so a missing file still gives a playable fight.
    /// </summary>
    [Serializable]
    public sealed class GuardianConfig
    {
        /// <summary>Smallest telegraph allowed for any attack, after the phase-2 speed-up (fairness rule of the combat
        /// decision, design/concepto.md: ≥ 0.6 s in phase 1, ≥ 0.5 s in phase 2).</summary>
        public const float MinTelegraph = 0.5f;
        /// <summary>Smallest base (phase 1) telegraph allowed.</summary>
        public const float MinBaseTelegraph = 0.6f;

        [Header("Health")]
        /// <summary>Health lost per punch (of 100). The fight is won by punching (no nodes, no stuns): 1.6 is 63
        /// punches, about 60–90 s for a decent player (the punch chains ~4 per second; an invulnerable pilot that never dodges needed ~15 s for 40).</summary>
        public float punchDamage = 1.82f;
        /// <summary>At 0 health he kneels; the purification plays this long after (s), as the closing moment.</summary>
        public float defeatPurifyDelay = 1.2f;
        /// <summary>Hearts every attack takes.</summary>
        public int damage = 1;

        [Header("Movement")]
        /// <summary>Arena range of the guardian's feet (room x).</summary>
        public float arenaMinX = 22f, arenaMaxX = 43.5f;
        /// <summary>Walking speed (the hero runs at 6.5).</summary>
        public float walkSpeed = 1.6f;
        /// <summary>He likes to stand this far from the hero, give or take the tolerance.</summary>
        public float keepDistance = 5.5f, keepTolerance = 1.5f;

        [Header("Rhythm")]
        /// <summary>Wait before the first attack and between attacks (the punish window after each recovery).</summary>
        public float firstAttackDelay = 2.5f, attackGap = 2.0f;

        [Header("Phase 2")]
        /// <summary>Health at or below which phase 2 starts (a roar, then faster and combined attacks).</summary>
        public float phase2Health = 50f;
        /// <summary>Length of the roar that announces phase 2 (harmless).</summary>
        public float phase2RoarTime = 1.6f;
        /// <summary>Phase 2 multiplies every telegraph by this (never below <see cref="MinTelegraph"/>).</summary>
        public float phase2TelegraphMult = 0.8f;
        /// <summary>Phase 2 multiplies the attack gaps by this, and the walk speed by <c>phase2WalkMult</c>.</summary>
        public float phase2GapMult = 0.65f, phase2WalkMult = 1.5f;
        /// <summary>Chance in phase 2 that an attack chains straight into a second one (never a third).</summary>
        public float phase2ComboChance = 0.6f;

        [Header("Slam (shockwave along the floor; jump it)")]
        public float slamWindup = 1.3f, slamRecover = 1.6f, slamRange = 9f;
        public float shockSpeed = 5.5f, shockLife = 3.5f, shockSize = 0.8f;

        [Header("Crystal rain (marked spots around the hero; walk out)")]
        public float rainWindup = 1.3f, rainRecover = 0.8f, rainSpacing = 3f, rainHeight = 9f;
        public int rainCount = 3;

        [Header("Sweep (close range, low arm swing; jump or back off)")]
        public float sweepRange = 4.5f, sweepWindup = 0.7f, sweepActive = 0.25f, sweepRecover = 1.0f;
        public float sweepReach = 4.2f, sweepHeight = 1.3f;

        [Header("Charge (shoulder-down run across the floor; get on a ledge or jump it)")]
        public float chargeWindup = 1.1f, chargeSpeed = 9f, chargeRecover = 1.4f, chargeOvershoot = 4f, chargeMinRun = 6f;
        public float chargeHurtHeight = 1.5f;

        [Header("Leap (jumps over the hero to the other side, lands on a marked spot; short waves)")]
        public float leapWindup = 0.9f, leapTime = 1.0f, leapArc = 4.5f, leapLandRadius = 2.0f, leapMinDistance = 6f, leapRecover = 1.0f;
        public float landWaveLife = 0.9f;
        /// <summary>Leap body language (look only; the windup, flight time, landing spot and damage above are the contract).
        /// leapCrouch: the last seconds of the windup he sinks into a crouch, arms back; leapDip: the quick last dip before
        /// the spring. leapRiseFrac: share of leapTime spent going up (the fall is a little faster). leapPeak: shape of
        /// each half of the arc, 2 = parabola, lower = a sharper apex and a shorter hang (<see cref="LeapHangTime"/>).
        /// leapSquash / leapSquashTime: the landing squash (fraction of height) and how long it takes to spring back.</summary>
        public float leapCrouch = 0.3f, leapDip = 0.08f, leapRiseFrac = 0.55f, leapPeak = 1.5f, leapSquash = 0.2f, leapSquashTime = 0.4f;
        /// <summary>Seconds his pose takes to blend into each new move's (no pose snaps between moves; look only).</summary>
        public float poseBlend = 0.15f;

        [Header("Cave-in (phase 2: rocks from the ceiling in a sweep across the arena, gaps between them)")]
        public float caveWindup = 1.0f, caveStagger = 0.3f, caveSpacing = 4.5f, caveWidth = 1.4f, caveRecover = 1.2f;
        public int caveCount = 5;

        [Header("Cave-in blocks (design/combate/jefes-mecanicas.md, G11: the rocks stay as temporary platforms)")]
        /// <summary>Size of the rubble block a cave-in rock leaves on the arena floor (m): the golem jumps 2.3 m, the slam
        /// wave is <see cref="shockSize"/> tall.</summary>
        public float caveBlockWidth = 1.6f, caveBlockHeight = 1.5f;
        /// <summary>Life of a block from its landing; the last <c>caveCrumbleWarn</c> it cracks (telegraph), then it
        /// crumbles in <c>caveCrumbleTime</c> (not solid any more).</summary>
        public float caveBlockLife = 6f, caveCrumbleWarn = 1.5f, caveCrumbleTime = 0.3f;
        /// <summary>No block within this distance of a door's barrier area (m).</summary>
        public float caveDoorClear = 2f;
        /// <summary>The n-th attack of the fight (1-based) is always the cave-in, unshifted (teaches the platforms; 0 = off).</summary>
        public int caveTeachAt = 2;
        /// <summary>Every cave-in is followed by a slam (the boss's pattern; counts as its combo).</summary>
        public bool caveThenSlam = true;
        /// <summary>The cave-in is in the attack pool from phase 1 (it used to be phase 2 only).</summary>
        public bool caveInPhase1 = true;

        [Header("Exposed core (after the slam he stays bent over; punches at the core do more)")]
        /// <summary>Seconds of the slam's recover the core stays open (from the impact).</summary>
        public float coreWindow = 1.6f;
        /// <summary>Damage multiplier of a punch that reaches the open core, and how close the fist must get (m).</summary>
        public float coreMult = 2f, coreRadius = 1.4f;
        /// <summary>Seconds of the recover he stays fully bent over before rising.</summary>
        public float slamBentHold = 1.0f;

        /// <summary>A telegraph scaled for the phase (phase 2 is faster), never below <see cref="MinTelegraph"/>.</summary>
        public float Telegraph(float baseTime, bool phase2) => Mathf.Max(MinTelegraph, phase2 ? baseTime * phase2TelegraphMult : baseTime);

        /// <summary>Height above the take-off floor at leap time fraction <paramref name="t"/> in [0, 1]: rises to
        /// <see cref="leapArc"/> at <see cref="leapRiseFrac"/>, back to 0 at 1 (each half shaped by <see cref="leapPeak"/>).</summary>
        public float LeapHeight(float t)
        {
            t = Mathf.Clamp01(t);
            float r = Mathf.Clamp(leapRiseFrac, 0.2f, 0.8f), u = t < r ? 1f - t / r : (t - r) / (1f - r);
            return leapArc * (1f - Mathf.Pow(u, Mathf.Max(1.05f, leapPeak)));
        }

        /// <summary>Vertical speed (m/s) of the leap at time fraction <paramref name="t"/> (positive going up).</summary>
        public float LeapVerticalSpeed(float t)
        {
            t = Mathf.Clamp01(t);
            float r = Mathf.Clamp(leapRiseFrac, 0.2f, 0.8f), p = Mathf.Max(1.05f, leapPeak), T = Mathf.Max(0.05f, leapTime);
            if (t < r) return leapArc * p * Mathf.Pow(1f - t / r, p - 1f) / (r * T);
            return -leapArc * p * Mathf.Pow((t - r) / (1f - r), p - 1f) / ((1f - r) * T);
        }

        /// <summary>Seconds the leap spends in its top tenth (above 90% of <see cref="leapArc"/>): the hang.</summary>
        public float LeapHangTime => Mathf.Pow(0.1f, 1f / Mathf.Max(1.05f, leapPeak)) * leapTime;

        /// <summary>Every telegraph of the fight (base values), for checks.</summary>
        public float[] Telegraphs => new[] { slamWindup, rainWindup, sweepWindup, chargeWindup, leapWindup, caveWindup };

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static GuardianConfig FromJson(string json)
        {
            var c = new GuardianConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }
}
