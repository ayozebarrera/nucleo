using System;
using System.Collections.Generic;
using UnityEngine;

// La Sombra del núcleo, the final boss (room N2, the heart of the world): a shadow of the giant made of corruption, the
// player's own golem 2.5 times bigger, echoing his moves (punch, pisotón, embestida, lanzar). design/narrativa/final.md;
// design/concepto.md "Decisión de combate (2026-12-02, tarde)": a light, responsive fight won by punching, every attack
// telegraphed (>= EnemyCatalog.MinTelegraph), 1 heart per hit (2 for the big attacks, economia-y-mejoras.md § 13.3), a clear punish window after every attack. Three phases by
// health. Numbers: Assets/Nucleo/Data/sombra.json (docs/enemigos.md, "La Sombra del núcleo"). Pure data and rules, no
// scene access (unit-tested in ShadowLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Every gameplay number of La Sombra. Times in seconds, distances in metres, speeds in m/s. Defaults match
    /// the shipped JSON so a missing file still gives a playable fight.</summary>
    [Serializable]
    public sealed class ShadowConfig
    {
        [Header("Health and phases")]
        /// <summary>Health lost per punch (of 100).</summary>
        public float punchDamage = 1.18f;
        /// <summary>Hearts every hit takes (the small hazards; the big attacks have their own below).</summary>
        public int damage = 1;
        /// <summary>Hearts the lunging punch takes (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int punchHearts = 2;
        /// <summary>Hearts the stomp takes (his falling body and the landing, not its shockwaves) (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int stompHearts = 2;
        /// <summary>Hearts the charge takes (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int chargeHearts = 2;
        /// <summary>Health at or below which phase 2 (charge, thrown orbs) and phase 3 (the floor corrupts) start.</summary>
        public float phase2Health = 66f, phase3Health = 33f;
        /// <summary>Telegraph multipliers in phases 2 and 3 (never below the minimum).</summary>
        public float phase2TelegraphMult = 0.92f, phase3TelegraphMult = 0.85f;
        /// <summary>Gap multipliers between attacks in phases 2 and 3.</summary>
        public float phase2GapMult = 0.85f, phase3GapMult = 0.7f;
        /// <summary>The shift into a new phase: he roars and the corruption grows (no attack meanwhile).</summary>
        public float phaseShiftTime = 1.4f;
        /// <summary>After the last punch he dissolves into light; the purification plays this long after.</summary>
        public float defeatPurifyDelay = 3.2f;

        [Header("Body")]
        /// <summary>Height (m; the player's golem is 2.4) and the width of his body box.</summary>
        public float height = 6f, bodyWidth = 2.8f;

        [Header("Walk")]
        public float walkSpeed = 2.2f, keepDistance = 6f;
        /// <summary>Wait before the first attack and between attacks (after the punish window).</summary>
        public float firstAttackDelay = 1.5f, attackGap = 1.1f;

        [Header("Punch (the player's punch, mirrored: fist pulled back, then a lunge and a low hook)")]
        /// <summary>The punch is open within this distance of the hero.</summary>
        public float punchRange = 7.5f;
        public float punchTelegraph = 0.8f, punchActive = 0.22f, punchRecover = 1.0f;
        /// <summary>He lunges this far forward as he throws it; the fist's hurt box reaches this far past his front and is
        /// this wide and tall (from the floor).</summary>
        public float punchLunge = 2.4f, punchReach = 2.6f, punchWidth = 2.4f, punchHeight = 2.6f;

        [Header("Pisotón (crouches, the core flares; leaps onto the hero's spot; shockwaves both ways)")]
        public float stompTelegraph = 0.9f, stompAir = 0.75f, stompRecover = 1.05f;
        /// <summary>Height of the leap (m): he rises for most of it and drops fast, feet first, like the player's pisotón.</summary>
        public float stompApex = 3.6f;
        /// <summary>Hurt box under him as he lands (width, height).</summary>
        public float stompWidth = 3.2f, stompHeight = 2f;
        public float shockSpeed = 8.5f, shockHeight = 0.7f, shockWidth = 0.9f, shockRange = 14f;

        [Header("Embestida (phase 2+: rears back shoulder-down, then runs across the room)")]
        public float chargeMinDistance = 5f;
        public float chargeTelegraph = 1.0f, chargeSpeed = 12f, chargeOvershoot = 5f, chargeWallMargin = 1.6f;
        /// <summary>Height of his hurt box while he runs (the hero jumps over it; jump ≈ 2.3 m).</summary>
        public float chargeHurtHeight = 1.8f;
        public float chargeRecover = 1.0f, chargeCrashRecover = 1.45f;

        [Header("Lanzar (phase 2+: a dark orb grows in his raised hand; he throws corruption orbs that arc onto the hero)")]
        public float throwMinDistance = 3f;
        public float throwTelegraph = 0.9f, throwRecover = 1.0f;
        /// <summary>Orbs per throw (phase 2 / phase 3), spacing of their landing spots around the hero, flight time, and the
        /// radius that hurts.</summary>
        public int throwCount = 3, throwCountPhase3 = 4;
        public float throwSpacing = 3.2f, throwFlight = 1.1f, throwStagger = 0.12f, orbRadius = 0.6f;

        [Header("Lava columns (roadmap 0ai, jefes-mecanicas.md N2): he raises both arms, the vault glows in bands, columns drop")]
        /// <summary>First phase that uses it (0 = never).</summary>
        public int lavaPhase = 2;
        /// <summary>His pose (arms up), the warning (bands of light on the floor and the vault over each column), the
        /// fall from the vault to the floor, the columns burning, and his recovery after (s).</summary>
        public float lavaTelegraph = 0.45f, lavaWarn = 1.3f, lavaFall = 0.2f, lavaActive = 0.45f, lavaRecover = 0.9f;
        /// <summary>Width of a column (m) and of the safe gaps between them (each use draws them anew in [min, max]; the
        /// minimum fits the golem's body, 1.3 m, with room to spare).</summary>
        public float lavaColumnWidth = 3f, lavaGapMin = 2.8f, lavaGapMax = 4.8f;
        /// <summary>Hearts a column takes (the Shadow's standard hazard).</summary>
        public int lavaHearts = 1;
        /// <summary>Sounds: the warning (tools/audio/synth gen_jefes_sfx.py tell_sombra_lava) and the columns landing.</summary>
        public string lavaTellSound = "tell_sombra_lava", lavaSound = "sombra_floor";
        public float lavaTellVolume = 0.9f, lavaVolume = 0.8f;

        [Header("Corrupted floor (phase 3: kneels, fists in the floor; floor sections pulse, then spike)")]
        public float floorTelegraph = 0.7f, floorWarn = 1.2f, floorActive = 0.6f, floorRecover = 1.45f;
        /// <summary>Section width (safe sections between are as wide) and the spikes' height.</summary>
        public float sectionWidth = 4f, spikeHeight = 1.2f;

        [Header("La copia (phase 3: he copies the golem's last ability; jefes-mecanicas.md, N2)")]
        /// <summary>Phase from which he copies (0 = never).</summary>
        public int mimicPhase = 3;
        /// <summary>Attack of that phase that is the first copy (1 = the phase's intro, the corrupted floor), then one
        /// every <see cref="mimicEvery"/> attacks.</summary>
        public int mimicFirst = 2, mimicEvery = 3;
        /// <summary>The move he copies before the golem has used any combat ability (a <see cref="MimicMove"/> name).</summary>
        public string mimicDefault = "Stomp";
        /// <summary>The read that opens every copy: he straightens and the golem's amber light runs through his veins and
        /// is swallowed by the violet (s). The move's own wind-up follows.</summary>
        public float mimicRead = 0.3f;
        /// <summary>Useful punches of the opening after a copy (the usual window gives rhythm.windowHits).</summary>
        public int mimicWindowHits = 3;

        /// <summary>Copied pisotón: tuck, rise over the golem, a short hang at the top and a plumb drop; the landing spot
        /// is fixed at take-off.</summary>
        public float mimicStompTelegraph = 0.35f, mimicStompRise = 0.42f, mimicStompHang = 0.14f, mimicStompDrop = 0.16f, mimicStompApex = 6f;
        /// <summary>The tall wave each way from its landing (jumped: the golem's jump is 2.3 m).</summary>
        public float mimicWaveSpeed = 10f, mimicWaveHeight = 1.1f, mimicWaveWidth = 1.1f, mimicWaveRange = 30f;
        /// <summary>Legs sunk in the floor after the copied pisotón (the punish window, s).</summary>
        public float mimicStompExposed = 1.6f;

        /// <summary>Copied embestida (jefes-mecanicas.md N2 rule 6): a short, aimed shoulder lunge at full size. The aim
        /// follows the golem through the read and locks when the wind-up starts; a crack in the floor marks the path. The
        /// lunge's front stops <see cref="mimicChargePast"/> past where the golem stood (his feet travel between
        /// <see cref="mimicChargeMinReach"/> and <see cref="mimicChargeReach"/>). He starts at
        /// <see cref="mimicChargeStart"/> of <see cref="mimicChargeSpeed"/>, reaches it in <see cref="mimicChargeAccel"/>
        /// and brakes over the last <see cref="mimicChargeSkid"/> down to <see cref="mimicChargeSkidSpeed"/> of the
        /// speed, then stumbles; a wall within the reach stops him first (the crash).</summary>
        public float mimicChargeTelegraph = 0.5f, mimicChargeSpeed = 16f, mimicChargeAccel = 0.1f, mimicChargeStart = 0.35f;
        public float mimicChargePast = 1.1f, mimicChargeMinReach = 2f, mimicChargeReach = 6.5f, mimicChargeSkid = 1.5f, mimicChargeSkidSpeed = 0.35f;
        /// <summary>His hurt box in the lunge: his leaning body, <see cref="mimicChargeHurtWidth"/> long, centred
        /// <see cref="mimicChargeHurtAhead"/> ahead of his feet, <see cref="mimicChargeHurtHeight"/> tall (not jumped:
        /// the dodge is out of the marked line, or the clash).</summary>
        public float mimicChargeHurtHeight = 4.4f, mimicChargeHurtWidth = 3.0f, mimicChargeHurtAhead = 0.6f;
        /// <summary>Stumbled at the end of the lunge, and stuck in the wall, dazed (the punish windows, s).</summary>
        public float mimicChargeExposed = 1.8f, mimicChargeCrashExposed = 2.2f;
        /// <summary>The clash: the golem meeting the lunge head-on with its own embestida (its body within
        /// <see cref="mimicClashReach"/> of his front). He takes <see cref="mimicClashDamage"/>, is pushed back
        /// <see cref="mimicClashPush"/> and staggered <see cref="mimicClashStagger"/>; the golem takes no damage and is
        /// knocked back at (<see cref="mimicClashKnockX"/>, <see cref="mimicClashKnockY"/>) m/s.</summary>
        public float mimicClashReach = 0.8f, mimicClashDamage = 1.2f, mimicClashPush = 1.6f, mimicClashStagger = 2.0f, mimicClashKnockX = 9f, mimicClashKnockY = 5f;
        public string mimicClashSound = "sombra_crash";
        public float mimicClashVolume = 1f;

        /// <summary>Copied lanzar: he tears a crystal from his back and throws it straight at the golem's chest.</summary>
        /// <summary>A golem closer than <see cref="mimicThrowRoom"/> (feet to feet) makes him hop back up to
        /// <see cref="mimicThrowBackstep"/> during the tell, so the crystal always has a run to be met by a punch.</summary>
        public float mimicThrowRoom = 6.5f, mimicThrowBackstep = 3.5f;
        public float mimicThrowTelegraph = 0.5f, mimicThrowFollow = 0.15f, mimicStoneSpeed = 11f, mimicStoneRadius = 0.55f, mimicStoneLife = 3f;
        /// <summary>Punched back: it flies to his chest this fast and takes this much health (a punch is punchDamage).</summary>
        public float mimicReflectSpeed = 20f, mimicReflectDamage = 2.2f;
        /// <summary>The returned crystal staggers him this long (the big punish window, s).</summary>
        public float mimicStaggerTime = 2.0f;
        /// <summary>The opening after a throw that was not punched back (s).</summary>
        public float mimicThrowExposed = 1.1f;

        /// <summary>Copied purificar: fists raised, then into the floor; the corruption bursts along the floor out to
        /// <see cref="mimicPurifyReach"/> past his body each way, at <see cref="mimicPurifySpeed"/>, as tall as
        /// <see cref="mimicPurifyHeight"/>, for <see cref="mimicPurifyActive"/> once it reaches a spot.</summary>
        public float mimicPurifyTelegraph = 0.6f, mimicPurifyReach = 5f, mimicPurifySpeed = 22f, mimicPurifyHeight = 1.4f, mimicPurifyActive = 0.3f;
        /// <summary>Hearts the burst takes, and the fists stuck in the floor after it (the punish window, s).</summary>
        public int mimicPurifyHearts = 2;
        public float mimicPurifyExposed = 1.6f;

        /// <summary>The read's own sound (the golem's echo coming back), the golem's sound of the copied ability played
        /// at the read, so the ear also says which one (clip names), and the crystal punched back hitting him.</summary>
        public string mimicTellSound = "tell_sombra_copia";
        public float mimicTellVolume = 0.9f;
        public string mimicEchoStomp = "stomp_windup", mimicEchoCharge = "ram", mimicEchoThrow = "punch_swing", mimicEchoPurify = "purify_slam";
        public float mimicEchoVolume = 0.55f;
        public string mimicStaggerSound = "sombra_crash";
        public float mimicStaggerVolume = 1f;

        /// <summary>The move he copies before any combat ability (parsed <see cref="mimicDefault"/>).</summary>
        public MimicMove MimicFallback => MimicRules.Parse(mimicDefault);

        /// <summary>The punish window after a copy of <paramref name="m"/> (s).</summary>
        public float MimicExposed(MimicMove m) => m switch
        {
            MimicMove.Stomp => mimicStompExposed, MimicMove.Charge => mimicChargeExposed,
            MimicMove.Throw => mimicThrowExposed, _ => mimicPurifyExposed,
        };

        /// <summary>The wind-up of a copy of <paramref name="m"/>, after the read (s, before the phase multiplier).</summary>
        public float MimicTelegraph(MimicMove m) => m switch
        {
            MimicMove.Stomp => mimicStompTelegraph, MimicMove.Charge => mimicChargeTelegraph,
            MimicMove.Throw => mimicThrowTelegraph, _ => mimicPurifyTelegraph,
        };

        /// <summary>Seed of his choices (the same fight every run).</summary>
        public int seed = 20261205;

        [Header("The core's floor (salas-repetitivas.md P10: N2's three slabs over the pit break when he shows this phase)")]
        /// <summary>Phase whose shift breaks the slabs (0 = never). The fight after it is on two banks.</summary>
        public int floorBreakPhase = 0;
        /// <summary>Height (m) of his leap off the breaking slabs to the nearer bank during the shift.</summary>
        public float pitLeapApex = 2.6f;
        /// <summary>Hearts the core's heat takes in the open pit, and how high over the pit's bottom it burns (m).</summary>
        public int pitHearts = 1;
        public float pitHeat = 1.2f;
        /// <summary>Sound of the slabs breaking.</summary>
        public string slabsSound = "hatch_break";
        public float slabsVolume = 1f;

        [Header("Sounds (Assets/Audio/Sfx clip names and volumes; tools/audio/synth/gen_jefes_sfx.py)")]
        /// <summary>Punch telegraph.</summary>
        public string punchTellSound = "tell_sombra_punch";
        public float punchTellVolume = 0.8f;
        /// <summary>The punch.</summary>
        public string punchSound = "sombra_punch";
        public float punchVolume = 1f;
        /// <summary>Stomp telegraph.</summary>
        public string stompTellSound = "tell_sombra_stomp";
        public float stompTellVolume = 1f;
        /// <summary>It jumps for the stomp.</summary>
        public string stompJumpSound = "sombra_jump";
        public float stompJumpVolume = 0.9f;
        /// <summary>The stomp landing.</summary>
        public string stompSound = "sombra_stomp";
        public float stompVolume = 1f;
        /// <summary>Charge telegraph.</summary>
        public string chargeTellSound = "tell_sombra_charge";
        public float chargeTellVolume = 0.9f;
        /// <summary>The charge.</summary>
        public string chargeSound = "sombra_charge";
        public float chargeVolume = 1f;
        /// <summary>The charge ending in the wall.</summary>
        public string crashSound = "sombra_crash";
        public float crashVolume = 1f;
        /// <summary>Throw telegraph (gathering the orbs).</summary>
        public string throwTellSound = "tell_sombra_throw";
        public float throwTellVolume = 0.8f;
        /// <summary>The orbs thrown.</summary>
        public string throwSound = "sombra_throw";
        public float throwVolume = 1f;
        /// <summary>An orb bursting on the floor.</summary>
        public string orbSound = "sombra_orb";
        public float orbVolume = 0.6f;
        /// <summary>Corrupted floor telegraph.</summary>
        public string floorTellSound = "tell_sombra_floor";
        public float floorTellVolume = 0.9f;
        /// <summary>The floor sections marked.</summary>
        public string floorSound = "sombra_floor";
        public float floorVolume = 0.8f;
        /// <summary>A floor section bursting into spikes.</summary>
        public string spikesSound = "sombra_spikes";
        public float spikesVolume = 0.6f;
        /// <summary>Phase change.</summary>
        public string phaseSound = "sombra_phase";
        public float phaseVolume = 1f;
        /// <summary>Defeat (it undoes into light).</summary>
        public string defeatSound = "sombra_defeat";
        public float defeatVolume = 1f;
        /// <summary>Defeat: its crystals bursting off.</summary>
        public string shatterSound = "sombra_shatter";
        public float shatterVolume = 0.9f;

        /// <summary>Every base telegraph (and the floor warning), for checks.</summary>
        /// <summary>His answer to a hero glued to him: a chain of punches or too long at his feet → a short burst around
        /// his body (Gameplay/CrowdGuard.cs; Story: jefes-castigo).</summary>
        public CrowdGuardConfig crowd = new();
        /// <summary>The fight's rhythm: the phase shifts are invulnerable and each punish window gives at most a few
        /// punches (Gameplay/BossRhythm.cs; Story: jefes-ritmo).</summary>
        public BossRhythmConfig rhythm = new();

        public float[] Telegraphs => new[] { punchTelegraph, stompTelegraph, chargeTelegraph, throwTelegraph, floorTelegraph + floorWarn, lavaTelegraph + lavaWarn, crowd.telegraph,
            mimicRead + mimicStompTelegraph, mimicRead + mimicChargeTelegraph, mimicRead + mimicThrowTelegraph, mimicRead + mimicPurifyTelegraph };

        /// <summary>Telegraph multiplier of a phase (1..3).</summary>
        public float TelegraphMult(int phase) => phase >= 3 ? phase3TelegraphMult : phase == 2 ? phase2TelegraphMult : 1f;

        /// <summary>Gap multiplier of a phase (1..3).</summary>
        public float GapMult(int phase) => phase >= 3 ? phase3GapMult : phase == 2 ? phase2GapMult : 1f;

        /// <summary>The telegraph actually used in <paramref name="phase"/>, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, int phase) => Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * TelegraphMult(phase));

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static ShadowConfig FromJson(string json)
        {
            var c = new ShadowConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>Geometry of the fight (pure).</summary>
    public static class ShadowRules
    {
        /// <summary>True when a shift into <paramref name="shownPhase"/> breaks the core's slabs (P10: phase 3 by default).</summary>
        public static bool FloorBreaks(int shownPhase, int breakPhase) => breakPhase > 0 && shownPhase >= breakPhase;

        /// <summary>Feet x moved out of the pit [<paramref name="pitMin"/>, <paramref name="pitMax"/>] to the nearer bank,
        /// keeping <paramref name="half"/> (half his body) on firm floor; x already on a bank is returned as is.</summary>
        public static float OffPit(float x, float pitMin, float pitMax, float half)
        {
            float lo = pitMin - half, hi = pitMax + half;
            if (x <= lo || x >= hi) return x;
            return x - lo <= hi - x ? lo : hi;
        }

        /// <summary>A step from <paramref name="from"/> to <paramref name="to"/> that stays on the bank it started on (he
        /// does not walk into the pit; the leap, the charge and the stomp cross it).</summary>
        public static float KeepBank(float from, float to, float pitMin, float pitMax, float half)
        {
            float lo = pitMin - half, hi = pitMax + half;
            if (from <= lo + 0.001f) return Mathf.Min(to, lo);
            if (from >= hi - 0.001f) return Mathf.Max(to, hi);
            return to;
        }

        /// <summary>Phase (1..3) for <paramref name="health"/>.</summary>
        public static int PhaseFor(float health, ShadowConfig c) => health <= c.phase3Health ? 3 : health <= c.phase2Health ? 2 : 1;

        /// <summary>Where the charge ends: past the hero by <paramref name="overshoot"/>, stopped <paramref name="margin"/>
        /// from the wall.</summary>
        public static float ChargeEnd(float fromX, float heroX, float overshoot, float minX, float maxX, float margin)
        {
            int dir = heroX >= fromX ? 1 : -1;
            return Mathf.Clamp(heroX + dir * overshoot, minX + margin, maxX - margin);
        }

        /// <summary>True if a charge ending at <paramref name="endX"/> runs into the wall (it was clamped).</summary>
        public static bool ChargeCrashes(float endX, float minX, float maxX, float margin) =>
            endX <= minX + margin + 0.01f || endX >= maxX - margin - 0.01f;

        /// <summary>Landing spots of the orbs: <paramref name="count"/> centres <paramref name="spacing"/> apart, the first on
        /// the hero, the rest alternating behind and ahead of him; all kept inside the arena.</summary>
        public static float[] OrbSpots(float heroX, int count, float spacing, float minX, float maxX)
        {
            count = Mathf.Max(0, count);
            var xs = new float[count];
            for (int i = 0; i < count; i++)
            {
                int k = (i + 1) / 2, sign = i % 2 == 1 ? -1 : 1;
                xs[i] = Mathf.Clamp(heroX + sign * k * spacing, minX + 0.5f, maxX - 0.5f);
            }
            return xs;
        }

        /// <summary>The lava columns [x0, x1] over the arena [<paramref name="minX"/>, <paramref name="maxX"/>] (roadmap
        /// 0ai): columns <paramref name="colW"/> wide with gaps drawn in [<paramref name="gapMin"/>, <paramref name="gapMax"/>]
        /// between them. A gap at a wall is either none (the column touches the wall) or at least gapMin; the arena is
        /// never all covered (it needs room for one column and one gap).</summary>
        public static List<Vector2> LavaColumns(float minX, float maxX, float colW, float gapMin, float gapMax, System.Random rng)
        {
            var list = new List<Vector2>();
            colW = Mathf.Max(0.5f, colW); gapMin = Mathf.Max(0.5f, gapMin); gapMax = Mathf.Max(gapMin, gapMax);
            if (maxX - minX < colW + gapMin) return list;
            float Gap() => gapMin + (float)rng.NextDouble() * (gapMax - gapMin);
            float x = minX + (float)rng.NextDouble() * gapMax; // the first column: flush with the wall, or a real gap before it
            if (x - minX < gapMin) x = minX;
            while (x < maxX)
            {
                float end = Mathf.Min(maxX, x + colW);
                if (maxX - end < gapMin) end = maxX; // no sliver of a gap at the far wall
                list.Add(new Vector2(x, end));
                x = end + Gap();
                if (maxX - x < 0.5f * colW) break;   // too little room for another column
            }
            // never all covered: if the draw left no gap at all (a tiny arena), drop the last column
            float covered = 0f; foreach (var c in list) covered += c.y - c.x;
            if (covered >= maxX - minX - gapMin * 0.5f && list.Count > 0) list.RemoveAt(list.Count - 1);
            return list;
        }

        /// <summary>The corrupted floor sections [x0, x1] for a pattern: the arena split in sections of
        /// <paramref name="width"/>, every other one (starting with <paramref name="parity"/>) corrupts, so the safe ones are
        /// just as wide.</summary>
        public static List<Vector2> FloorSections(float minX, float maxX, float width, int parity)
        {
            var list = new List<Vector2>();
            width = Mathf.Max(0.5f, width);
            int n = Mathf.Max(1, Mathf.FloorToInt((maxX - minX) / width));
            float w = (maxX - minX) / n; // stretched to fill the arena exactly
            for (int i = 0; i < n; i++)
                if ((i & 1) == (parity & 1)) list.Add(new Vector2(minX + i * w, minX + (i + 1) * w));
            return list;
        }

        /// <summary>Parity of the floor pattern that leaves the hero standing on a corrupted section (he has to move).</summary>
        public static int ParityUnder(float heroX, float minX, float maxX, float width)
        {
            width = Mathf.Max(0.5f, width);
            int n = Mathf.Max(1, Mathf.FloorToInt((maxX - minX) / width));
            float w = (maxX - minX) / n;
            int i = Mathf.Clamp(Mathf.FloorToInt((heroX - minX) / w), 0, n - 1);
            return i & 1;
        }

        /// <summary>Position on the orb's arc from <paramref name="from"/> to the floor at <paramref name="toX"/>, k in [0,1].</summary>
        public static Vector2 OrbArc(Vector2 from, float toX, float floorY, float apex, float k)
        {
            k = Mathf.Clamp01(k);
            float x = Mathf.Lerp(from.x, toX, k);
            float y = Mathf.Lerp(from.y, floorY, k) + apex * 4f * k * (1f - k);
            return new Vector2(x, y);
        }

        /// <summary>Feet height of the pisotón's leap at k in [0,1]: up over the first 65 %, then a fast drop to 0.</summary>
        public static float LeapLift(float k, float apex)
        {
            k = Mathf.Clamp01(k);
            if (k < 0.65f) return apex * Mathf.Sin(k / 0.65f * Mathf.PI * 0.5f);
            float f = (k - 0.65f) / 0.35f;
            return apex * (1f - f * f);
        }

        /// <summary>Shockwave front <paramref name="t"/> s after leaving <paramref name="startX"/>.</summary>
        public static float WaveX(float startX, int dir, float speed, float t) => startX + dir * speed * Mathf.Max(0f, t);

        /// <summary>True if the box centred on x (bottom at <paramref name="bottom"/>, w × h) touches the hero's box.</summary>
        public static bool Touches(float x, float bottom, float w, float h, Rect hero) =>
            new Rect(x - w * 0.5f, bottom, w, h).Overlaps(hero);
    }

    /// <summary>His states.</summary>
    public enum ShadowState
    {
        Dormant, Walk, Shift,
        PunchTelegraph, Punch, PunchRecover,
        StompTelegraph, StompAir, StompRecover,
        ChargeTelegraph, Charge, ChargeRecover,
        ThrowTelegraph, ThrowRecover,
        FloorTelegraph, FloorRecover,
        /// <summary>Lava columns (roadmap 0ai): arms raised, then held while the columns warn, fall and burn.</summary>
        LavaTelegraph, LavaRecover,
        /// <summary>La copia: the read, the copied move's wind-up, the move, the opening after it, and the stagger of
        /// a crystal punched back into him.</summary>
        MimicRead, MimicTelegraph, MimicActive, MimicExposed, MimicStagger,
        Defeated
    }

    /// <summary>His attacks.</summary>
    public enum ShadowAttack { Punch, Stomp, Charge, Throw, Floor, Mimic, Lava }

    /// <summary>
    /// La Sombra's mind (no scene access). Transitions (explicit):
    /// <code>
    /// Dormant         → Walk             (Engage)
    /// Walk            → Shift            (the phase went up since he last showed it; once per phase)
    /// Shift           → Walk             (phaseShiftTime over; the first attack of the new phase is its new move)
    ///                                     (the shift into floorBreakPhase breaks N2's slabs: FloorBroke; he leaps to the
    ///                                      nearer bank and keeps to the banks after: walk and punch stop at the edge)
    /// Walk            → *Telegraph       (timer out; options by distance and phase, never the same twice in a row)
    /// PunchTelegraph  → Punch            → PunchRecover   (Punched at the lunge)
    /// StompTelegraph  → StompAir         → StompRecover   (Stomped on landing: shockwaves)
    /// ChargeTelegraph → Charge           → ChargeRecover  (reached ChargeEndX or 4 s)
    /// ThrowTelegraph  → ThrowRecover     (Thrown: the orbs leave)
    /// FloorTelegraph  → FloorRecover     (FloorMarked: sections pulse floorWarn, then spike floorActive)
    /// MimicRead       → MimicTelegraph   (phase 3, a copy turn (MimicRules.IsTurn): the move is the golem's last combat
    ///                                     ability (Track), or mimicDefault; Mimicked)
    /// MimicTelegraph  → MimicActive      (stomp: rise, hang, plumb drop, MimicStomped; charge: run past the golem,
    ///                                     MimicCrashed (into the wall or a stumble); throw: MimicThrown, the follow-through; purify: MimicPurified)
    /// MimicActive     → MimicExposed     (the opening: mimicWindowHits punches)
    /// any but Shift   → MimicStagger     (ReflectHit: his own crystal punched back into him; mimicStaggerTime)
    /// *Recover        → Shift            (the phase went up in the window: the window ends there)
    /// *Recover        → Walk             (the punch that spends the window: Recomposed; rhythm.windowHits; the window
    ///                                     runs from the recover through the walk, composed until the next telegraph)
    /// *Recover        → Walk             (recover over: the punish window)
    /// any             → Defeated         (health 0; final)
    /// </code>
    /// </summary>
    public sealed class ShadowBrain
    {
        readonly ShadowConfig c;
        readonly float minX, maxX, wallMin, wallMax;
        readonly System.Random rng;
        float nextAttack, tel, airFrom, punchFrom;
        ShadowAttack lastAttack;
        bool hasLast, firstOfPhase;
        readonly PunishWindow window;
        int floorParity;
        float pitMin = float.NaN, pitMax = float.NaN, leapFrom, leapTo;

        /// <summary>Feet x.</summary>
        public float X { get; private set; }
        /// <summary>Feet height above the floor (the pisotón's leap).</summary>
        public float Lift { get; private set; }
        /// <summary>+1 facing right, -1 left.</summary>
        public int Facing { get; private set; } = -1;
        /// <summary>Current state.</summary>
        public ShadowState State { get; private set; } = ShadowState.Dormant;
        /// <summary>Seconds in the current state.</summary>
        public float StateTime { get; private set; }
        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>Phase from health (1..3).</summary>
        public int Phase => ShadowRules.PhaseFor(Health, c);
        /// <summary>The phase he has shown (the Shift plays when <see cref="Phase"/> gets ahead of it).</summary>
        public int ShownPhase { get; private set; } = 1;
        /// <summary>Length of the current telegraph (s).</summary>
        public float TelegraphTime => tel;
        /// <summary>Progress of the current telegraph in [0, 1] (0 outside one).</summary>
        public float TelegraphProgress => IsTelegraph ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, tel)) : 0f;
        /// <summary>True while an attack is being announced.</summary>
        public bool IsTelegraph => State is ShadowState.PunchTelegraph or ShadowState.StompTelegraph or ShadowState.ChargeTelegraph
            or ShadowState.ThrowTelegraph or ShadowState.FloorTelegraph or ShadowState.LavaTelegraph or ShadowState.MimicRead or ShadowState.MimicTelegraph;
        /// <summary>True while his body hurts (the lunge, the landing, the run).</summary>
        public bool IsActive => State is ShadowState.Punch or ShadowState.StompAir or ShadowState.Charge or ShadowState.MimicActive;
        /// <summary>True in the punish window after an attack.</summary>
        public bool IsRecovering => State is ShadowState.PunchRecover or ShadowState.StompRecover or ShadowState.ChargeRecover
            or ShadowState.ThrowRecover or ShadowState.FloorRecover or ShadowState.LavaRecover or ShadowState.MimicExposed or ShadowState.MimicStagger;
        /// <summary>Length of the current recover (s).</summary>
        public float RecoverTime { get; private set; }
        /// <summary>True while he changes phase (the roar): punches clang off (rhythm.shiftBraced).</summary>
        public bool IsShifting => State == ShadowState.Shift;
        /// <summary>True while every punch clangs off (the phase transition).</summary>
        public bool Deflects => BossRhythm.Deflects(IsShifting, InOpening, window.Spent, c.rhythm);
        /// <summary>True between two attacks (recovering or walking): the punches of this stretch fill one window.</summary>
        public bool InOpening => IsRecovering || State == ShadowState.Walk;
        /// <summary>Punches landed in the current punish window.</summary>
        public int WindowHits => window.Hits;
        /// <summary>Where the pisotón lands (set when announced).</summary>
        public float StompX { get; private set; }
        /// <summary>The charge's end, and whether it ends against the wall.</summary>
        public float ChargeEndX { get; private set; }
        /// <summary>See <see cref="ChargeEndX"/>.</summary>
        public bool ChargeCrash { get; private set; }
        /// <summary>Centre of the fist's hurt box during the punch.</summary>
        public float PunchX => X + Facing * (c.bodyWidth * 0.5f + c.punchReach * 0.5f);
        /// <summary>Forces every attack to be this one (captures).</summary>
        public ShadowAttack? Forced;
        /// <summary>True when the arena has a pit under slabs (N2, <see cref="SetPit"/>).</summary>
        public bool HasPit => !float.IsNaN(pitMin);
        /// <summary>True once the slabs broke (from the shift into <see cref="ShadowConfig.floorBreakPhase"/> on): the
        /// fight is on two banks.</summary>
        public bool FloorBroken { get; private set; }
        /// <summary>The slabs break (once).</summary>
        public event Action FloorBroke;

        /// <summary>The pisotón landed at x (shockwaves leave both ways).</summary>
        public event Action<float> Stomped;
        /// <summary>The orbs leave toward these floor spots.</summary>
        public event Action<float[]> Thrown;
        /// <summary>The floor corrupts in these sections (x0, x1): they pulse for floorWarn, then spike for floorActive.</summary>
        public event Action<List<Vector2>> FloorMarked;
        /// <summary>Lava columns (x0, x1): they warn for lavaWarn, fall for lavaFall and burn for lavaActive.</summary>
        public event Action<List<Vector2>> LavaMarked;
        /// <summary>The phase went up (2 or 3): the roar.</summary>
        public event Action<int> PhaseShifted;
        /// <summary>The punch that spent a punish window: he pulls himself together and walks again.</summary>
        public event Action Recomposed;

        /// <summary>What he remembers of the golem's abilities (ZoneGame notes them; la copia reads it). Never null.</summary>
        public HeroAbilityTrack Track { get => track; set => track = value ?? new HeroAbilityTrack(); }
        HeroAbilityTrack track = new();
        /// <summary>The move of the copy under way (valid from MimicRead to MimicExposed).</summary>
        public MimicMove Mimic { get; private set; }
        /// <summary>The ability it copies (None when he copies his default because the golem used none).</summary>
        public HeroAbility MimicSource { get; private set; }
        /// <summary>Copies he made (logs, tests).</summary>
        public int MimicCount { get; private set; }
        /// <summary>Attacks begun since the phase was shown (the copy turns count them).</summary>
        public int PhaseAttacks { get; private set; }
        /// <summary>Total wind-up of the copy under way after the read (s).</summary>
        public float MimicWindup { get; private set; }
        /// <summary>Copied pisotón: where he drops (fixed at take-off; follows the golem until then).</summary>
        public float MimicStompX { get; private set; }
        /// <summary>Copied embestida: where his feet stop (a wall within the reach stops him there), where they start,
        /// and his current speed. Locked when the wind-up starts.</summary>
        public float MimicChargeEndX { get; private set; }
        /// <summary>See <see cref="MimicChargeEndX"/>.</summary>
        public float MimicChargeFromX { get; private set; }
        /// <summary>See <see cref="MimicChargeEndX"/>.</summary>
        public float MimicChargeSpeedNow { get; private set; }
        /// <summary>A copy begins (the read): the move and the ability it copies.</summary>
        public event Action<MimicMove, HeroAbility> Mimicked;
        /// <summary>The copied pisotón landed at x: one tall wave each way.</summary>
        public event Action<float> MimicStomped;
        /// <summary>The copied embestida ended at x (in the wall when <see cref="MimicChargeCrash"/>, else a stumble).</summary>
        public event Action<float> MimicCrashed;
        /// <summary>The copied lanzar: the crystal leaves toward the golem's x.</summary>
        public event Action<float> MimicThrown;
        /// <summary>The copied purificar: the fists hit the floor at x.</summary>
        public event Action<float> MimicPurified;
        /// <summary>His crystal came back into him, or the golem's embestida met his: the stagger starts.</summary>
        public event Action Staggered;
        /// <summary>True when the stagger under way comes from the clash (he is pushed back as it starts).</summary>
        public bool MimicClashed { get; private set; }
        float clashFrom, clashTo;

        /// <summary>A brain at <paramref name="x"/> in the arena [<paramref name="arenaMin"/>, <paramref name="arenaMax"/>]
        /// (inner wall faces; his feet keep half his body inside).</summary>
        public ShadowBrain(ShadowConfig config, float arenaMin, float arenaMax, float x)
        {
            c = config ?? new ShadowConfig(); rng = new System.Random(c.seed);
            window = new PunishWindow(c.rhythm);
            wallMin = arenaMin; wallMax = Mathf.Max(arenaMin, arenaMax);
            float half = c.bodyWidth * 0.5f;
            minX = wallMin + half; maxX = Mathf.Max(minX, wallMax - half);
            X = Mathf.Clamp(x, minX, maxX); nextAttack = c.firstAttackDelay;
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == ShadowState.Dormant) Enter(ShadowState.Walk); }

        /// <summary>The pit under the core's slabs, world x of its edges (N2: read from the room, Gameplay/ArenaFloor.cs).</summary>
        public void SetPit(float min, float max) { if (max > min) { pitMin = min; pitMax = max; } }

        float Half => c.bodyWidth * 0.5f;

        float Bank(float x) => FloorBroken ? Mathf.Clamp(ShadowRules.OffPit(x, pitMin, pitMax, Half), minX, maxX) : x;

        float Step(float from, float to) => FloorBroken ? ShadowRules.KeepBank(from, to, pitMin, pitMax, Half) : to;

        void BreakFloor()
        {
            if (!HasPit || FloorBroken || !ShadowRules.FloorBreaks(ShownPhase, c.floorBreakPhase)) return;
            FloorBroken = true;
            FloorBroke?.Invoke();
        }

        /// <summary>Starts the fight at <paramref name="health"/> (captures of later phases). With
        /// <paramref name="phaseShown"/> that phase counts as shown; without it the shift into it plays first.</summary>
        public void SetHealth(float health, bool phaseShown = true)
        {
            if (State == ShadowState.Defeated) return;
            Health = Mathf.Clamp(health, 0.01f, 100f);
            if (phaseShown) { ShownPhase = Phase; BreakFloor(); X = Bank(X); }
        }

        /// <summary>A punch: health goes down by <paramref name="amount"/>; returns true if that beat him.</summary>
        public bool Hit(float amount)
        {
            if (State == ShadowState.Defeated || Deflects) return false;
            bool inWindow = InOpening;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
            if (Health > 0f)
            {
                if (inWindow && Phase > ShownPhase) Shift();                  // the phase changes now, not after the window
                else if (inWindow && window.Note()) { if (IsRecovering) ToWalk(); Recomposed?.Invoke(); }
                return false;
            }
            Lift = 0f;
            Enter(ShadowState.Defeated);
            return true;
        }

        void Enter(ShadowState s) { State = s; StateTime = 0f; }

        float Tel(float b) => tel = c.Telegraph(b, Phase);

        /// <summary>The attacks open with the hero at <paramref name="heroX"/> in the current phase; never the same twice in
        /// a row when more than one is open.</summary>
        public List<ShadowAttack> Options(float heroX)
        {
            float d = Mathf.Abs(heroX - X);
            int ph = Phase;
            var o = new List<ShadowAttack>();
            if (d <= c.punchRange) o.Add(ShadowAttack.Punch);
            o.Add(ShadowAttack.Stomp);
            if (ph >= 2 && d >= c.chargeMinDistance) o.Add(ShadowAttack.Charge);
            if (ph >= 2 && d >= c.throwMinDistance) o.Add(ShadowAttack.Throw);
            if (ph >= 3) o.Add(ShadowAttack.Floor);
            if (c.lavaPhase > 0 && ph >= c.lavaPhase) o.Add(ShadowAttack.Lava);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        /// <summary>Advances the mind by <paramref name="dt"/>; <paramref name="heroX"/> is the hero's feet x.</summary>
        public void Tick(float dt, float heroX)
        {
            StateTime += dt;
            switch (State)
            {
                case ShadowState.Walk:
                {
                    if (Phase > ShownPhase) { Shift(); break; }
                    Face(heroX);
                    float d = Mathf.Abs(heroX - X);
                    if (d > c.keepDistance + 0.3f) X = Step(X, Mathf.Clamp(X + Facing * c.walkSpeed * dt, minX, maxX));
                    nextAttack -= dt;
                    if (nextAttack <= 0f) Begin(Choose(heroX), heroX);
                    break;
                }
                case ShadowState.Shift:
                    if (!Mathf.Approximately(leapFrom, leapTo))
                    {
                        // the slabs give under him: he leaps to the nearer bank in the first half of the roar
                        float k = Mathf.Clamp01(StateTime / Mathf.Max(0.05f, c.phaseShiftTime * 0.5f));
                        X = Mathf.Lerp(leapFrom, leapTo, Mathf.SmoothStep(0f, 1f, k));
                        Lift = ShadowRules.LeapLift(k, c.pitLeapApex);
                        if (k >= 1f) { X = leapTo; Lift = 0f; leapFrom = leapTo; }
                    }
                    if (StateTime >= c.phaseShiftTime) { Lift = 0f; Enter(ShadowState.Walk); nextAttack = 0.4f; }
                    break;
                case ShadowState.PunchTelegraph:
                    if (StateTime >= tel) { punchFrom = X; Enter(ShadowState.Punch); }
                    break;
                case ShadowState.Punch:
                {
                    float k = Mathf.Clamp01(StateTime / Mathf.Max(0.01f, c.punchActive));
                    X = Step(punchFrom, Mathf.Clamp(punchFrom + Facing * c.punchLunge * Mathf.Sqrt(k), minX, maxX));
                    if (StateTime >= c.punchActive) Recover(c.punchRecover, ShadowState.PunchRecover);
                    break;
                }
                case ShadowState.StompTelegraph:
                    if (StateTime >= tel) { airFrom = X; Enter(ShadowState.StompAir); }
                    break;
                case ShadowState.StompAir:
                {
                    float k = Mathf.Clamp01(StateTime / Mathf.Max(0.05f, c.stompAir));
                    X = Mathf.Lerp(airFrom, StompX, Mathf.SmoothStep(0f, 1f, k));
                    Lift = ShadowRules.LeapLift(k, c.stompApex);
                    if (StateTime >= c.stompAir)
                    {
                        X = StompX; Lift = 0f;
                        Stomped?.Invoke(X);
                        Recover(c.stompRecover, ShadowState.StompRecover);
                    }
                    break;
                }
                case ShadowState.ChargeTelegraph:
                    if (StateTime >= tel) Enter(ShadowState.Charge);
                    break;
                case ShadowState.Charge:
                {
                    float step = c.chargeSpeed * dt;
                    X = Mathf.Abs(ChargeEndX - X) <= step ? ChargeEndX : X + Facing * step;
                    if (Mathf.Approximately(X, ChargeEndX) || StateTime > 4f)
                        Recover(ChargeCrash ? c.chargeCrashRecover : c.chargeRecover, ShadowState.ChargeRecover);
                    break;
                }
                case ShadowState.ThrowTelegraph:
                    if (StateTime >= tel)
                    {
                        Thrown?.Invoke(ShadowRules.OrbSpots(heroX, Phase >= 3 ? c.throwCountPhase3 : c.throwCount, c.throwSpacing, wallMin, wallMax));
                        Recover(c.throwRecover, ShadowState.ThrowRecover);
                    }
                    break;
                case ShadowState.FloorTelegraph:
                    if (StateTime >= tel)
                    {
                        FloorMarked?.Invoke(ShadowRules.FloorSections(wallMin, wallMax, c.sectionWidth, floorParity));
                        // he stays kneeling, fists in the floor, while the floor warns and spikes, and a moment after
                        Recover(c.floorWarn + c.floorActive + c.floorRecover, ShadowState.FloorRecover);
                    }
                    break;
                case ShadowState.LavaTelegraph:
                    if (StateTime >= tel)
                    {
                        LavaMarked?.Invoke(ShadowRules.LavaColumns(wallMin, wallMax, c.lavaColumnWidth, c.lavaGapMin, c.lavaGapMax, rng));
                        Recover(c.lavaWarn + c.lavaFall + c.lavaActive + c.lavaRecover, ShadowState.LavaRecover);
                    }
                    break;
                case ShadowState.MimicRead:
                    AimMimic(heroX);
                    if (StateTime >= c.mimicRead) { tel = MimicWindup; Enter(ShadowState.MimicTelegraph); }
                    break;
                case ShadowState.MimicTelegraph:
                    if (Mimic != MimicMove.Charge) AimMimic(heroX); // the lunge's line is locked from the wind-up on
                    if (StateTime >= MimicWindup) StartMimic(heroX);
                    break;
                case ShadowState.MimicActive:
                    TickMimic(dt);
                    break;
                case ShadowState.PunchRecover:
                case ShadowState.StompRecover:
                case ShadowState.ChargeRecover:
                case ShadowState.ThrowRecover:
                case ShadowState.FloorRecover:
                case ShadowState.LavaRecover:
                case ShadowState.MimicExposed:
                case ShadowState.MimicStagger:
                    if (State == ShadowState.MimicStagger && MimicClashed)
                    {
                        // the clash throws him back along his own line, his feet ploughing the floor
                        float k = Mathf.Clamp01(StateTime / 0.3f);
                        X = Mathf.Lerp(clashFrom, clashTo, 1f - (1f - k) * (1f - k));
                    }
                    if (Phase > ShownPhase) Shift();
                    else if (StateTime >= RecoverTime) ToWalk();
                    break;
            }
        }

        void Recover(float t, ShadowState s) { RecoverTime = t; window.Open(); Enter(s); }

        // ------------------------------------------------------------------ la copia
        /// <summary>True when the copied embestida under way ends in the wall.</summary>
        public bool MimicChargeCrash { get; private set; }

        // Aimed at the golem: the lunge's front stops mimicChargePast beyond where it stands (the same short step out of
        // the line at any range), his feet travelling between the min and max reach. A wall inside it is where he crashes.
        float MimicChargeEnd(float heroX)
        {
            int dir = Mathf.Abs(heroX - X) > 0.3f ? (heroX > X ? 1 : -1) : Facing;
            float reach = Mathf.Clamp((heroX - X) * dir + c.mimicChargePast - c.mimicChargeHurtAhead - c.mimicChargeHurtWidth * 0.5f, c.mimicChargeMinReach, c.mimicChargeReach);
            float end = Mathf.Clamp(X + dir * reach, minX + 0.2f, maxX - 0.2f);
            MimicChargeCrash = end <= minX + 0.21f || end >= maxX - 0.21f;
            return Bank(end); // he lunges over the pit but never stops in it
        }

        // Until the move starts he keeps aiming: the pisotón's spot follows the golem, the run turns to the wall behind him.
        float hopFrom, hopTo;

        // Where he hops to before a copied throw (the golem too close): back by mimicThrowBackstep, stopping at the pit's
        // edge, inside the arena. Returns x when there is room already.
        float ThrowHop(float heroX)
        {
            if (Mathf.Abs(heroX - X) >= c.mimicThrowRoom) return X;
            int away = heroX >= X ? -1 : 1;
            float to = Mathf.Clamp(X + away * c.mimicThrowBackstep, minX, maxX);
            if (FloorBroken)
            {
                float lo = pitMin - Half, hi = pitMax + Half;
                if (to > lo && to < hi) to = away < 0 ? hi : lo; // the pit behind him: to its edge, never over it (the
                                                                  // golem must reach him in the stagger)
                to = Mathf.Clamp(to, minX, maxX);
            }
            return to;
        }

        void AimMimic(float heroX)
        {
            Face(heroX);
            if (Mimic == MimicMove.Stomp) MimicStompX = Bank(Mathf.Clamp(heroX, minX, maxX));
            else if (Mimic == MimicMove.Throw && State is ShadowState.MimicRead or ShadowState.MimicTelegraph && !Mathf.Approximately(hopFrom, hopTo))
            {
                // too close to throw: he hops back from the golem in the first part of the tell (over the pit if it is
                // behind him: a giant's hop), and lands before he throws
                float total = c.mimicRead + MimicWindup;
                float el = State == ShadowState.MimicRead ? StateTime : c.mimicRead + StateTime;
                float k = Mathf.Clamp01(el / Mathf.Max(0.1f, total * 0.7f));
                X = Mathf.Lerp(hopFrom, hopTo, Mathf.SmoothStep(0f, 1f, k));
                Lift = ShadowRules.LeapLift(k, 0.5f);
                if (k >= 1f) { X = hopTo; Lift = 0f; hopFrom = hopTo; }
            }
            else if (Mimic == MimicMove.Charge) { MimicChargeFromX = X; MimicChargeEndX = MimicChargeEnd(heroX); if (Mathf.Abs(MimicChargeEndX - X) > 0.1f) Facing = MimicChargeEndX > X ? 1 : -1; }
        }

        void StartMimic(float heroX)
        {
            airFrom = X;
            Enter(ShadowState.MimicActive);
            switch (Mimic)
            {
                case MimicMove.Charge: MimicChargeSpeedNow = c.mimicChargeSpeed * c.mimicChargeStart; break;
                case MimicMove.Throw: MimicThrown?.Invoke(heroX); break;
                case MimicMove.Purify: MimicPurified?.Invoke(X); break;
            }
        }

        /// <summary>Seconds the copied pisotón spends in the air (rise, hang, drop).</summary>
        public float MimicStompAir => c.mimicStompRise + c.mimicStompHang + c.mimicStompDrop;

        /// <summary>Seconds the copied purificar's burst lasts, out to its reach and the active time at the far end.</summary>
        public float MimicPurifyTime => c.mimicPurifyReach / Mathf.Max(0.1f, c.mimicPurifySpeed) + c.mimicPurifyActive;

        void TickMimic(float dt)
        {
            float t = StateTime;
            switch (Mimic)
            {
                case MimicMove.Stomp:
                {
                    // straight up over the golem (the golem's pisotón is a plumb fall), a beat at the top, then down
                    float rise = Mathf.Max(0.05f, c.mimicStompRise), hang = c.mimicStompHang, drop = Mathf.Max(0.05f, c.mimicStompDrop);
                    if (t < rise)
                    {
                        float k = t / rise;
                        X = Mathf.Lerp(airFrom, MimicStompX, Mathf.SmoothStep(0f, 1f, k));
                        Lift = c.mimicStompApex * (1f - (1f - k) * (1f - k));
                    }
                    else if (t < rise + hang) { X = MimicStompX; Lift = c.mimicStompApex + 0.15f * Mathf.Sin((t - rise) / Mathf.Max(0.01f, hang) * Mathf.PI); }
                    else
                    {
                        float f = Mathf.Clamp01((t - rise - hang) / drop);
                        X = MimicStompX; Lift = c.mimicStompApex * (1f - f * f);
                    }
                    if (t >= rise + hang + drop)
                    {
                        Lift = 0f;
                        MimicStomped?.Invoke(X);
                        Expose();
                    }
                    break;
                }
                case MimicMove.Charge:
                {
                    // the push off the back foot: full speed almost at once, then the last stretch braking, the feet
                    // skidding under a body still thrown forward
                    float a = Mathf.Clamp01(t / Mathf.Max(0.01f, c.mimicChargeAccel));
                    MimicChargeSpeedNow = Mathf.Lerp(c.mimicChargeSpeed * c.mimicChargeStart, c.mimicChargeSpeed, a * (2f - a));
                    float left = Mathf.Abs(MimicChargeEndX - X);
                    if (!MimicChargeCrash && left < c.mimicChargeSkid)
                        MimicChargeSpeedNow *= Mathf.Lerp(c.mimicChargeSkidSpeed, 1f, left / Mathf.Max(0.01f, c.mimicChargeSkid));
                    float step = MimicChargeSpeedNow * dt;
                    X = Mathf.Abs(MimicChargeEndX - X) <= step ? MimicChargeEndX : X + Facing * step;
                    if (Mathf.Approximately(X, MimicChargeEndX) || t > 5f)
                    {
                        MimicCrashed?.Invoke(X);
                        Expose();
                    }
                    break;
                }
                case MimicMove.Throw:
                    if (t >= c.mimicThrowFollow) Expose();
                    break;
                default:
                    if (t >= MimicPurifyTime) Expose();
                    break;
            }
        }

        void Expose()
        {
            RecoverTime = Mimic == MimicMove.Charge && MimicChargeCrash ? c.mimicChargeCrashExposed : c.MimicExposed(Mimic);
            window.Open(c.mimicWindowHits);
            Enter(ShadowState.MimicExposed);
        }

        /// <summary>His copied crystal, punched back by the golem, hits him: <see cref="ShadowConfig.mimicReflectDamage"/>
        /// and a stagger (<see cref="ShadowConfig.mimicStaggerTime"/>, a window of mimicWindowHits punches) that cancels
        /// whatever he was doing on the floor. Not during a phase shift or in the air. Returns true if it beat him.</summary>
        public bool ReflectHit()
        {
            if (State is ShadowState.Defeated or ShadowState.Shift or ShadowState.Dormant || Lift > 0.01f) return false;
            MimicClashed = false;
            return Stagger(c.mimicReflectDamage, c.mimicStaggerTime);
        }

        /// <summary>True while the copied embestida's lunge is under way (the clash can meet it).</summary>
        public bool CanClash => State == ShadowState.MimicActive && Mimic == MimicMove.Charge;

        /// <summary>The golem met his copied embestida head-on with its own: he takes
        /// <see cref="ShadowConfig.mimicClashDamage"/>, is thrown back <see cref="ShadowConfig.mimicClashPush"/> along his
        /// line and staggered <see cref="ShadowConfig.mimicClashStagger"/> (a window of mimicWindowHits punches). Only
        /// during the lunge (<see cref="CanClash"/>). Returns true if it beat him.</summary>
        public bool ClashHit()
        {
            if (!CanClash) return false;
            MimicClashed = true;
            clashFrom = X;
            clashTo = Bank(Mathf.Clamp(X - Facing * c.mimicClashPush, minX, maxX));
            return Stagger(c.mimicClashDamage, c.mimicClashStagger);
        }

        bool Stagger(float damage, float time)
        {
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, damage));
            if (Health <= 0f) { Enter(ShadowState.Defeated); return true; }
            if (Phase > ShownPhase) { Shift(); return false; }
            RecoverTime = time;
            window.Open(c.mimicWindowHits);
            Enter(ShadowState.MimicStagger);
            Staggered?.Invoke();
            return false;
        }

        void ToWalk()
        {
            Enter(ShadowState.Walk);
            nextAttack = c.attackGap * c.GapMult(Phase);
        }

        void Shift()
        {
            ShownPhase = Phase; firstOfPhase = true; PhaseAttacks = 0;
            window.Open();
            Enter(ShadowState.Shift);
            leapFrom = leapTo = X;
            BreakFloor();
            if (FloorBroken) leapTo = Bank(X);
            PhaseShifted?.Invoke(ShownPhase);
        }

        void Face(float heroX) { if (Mathf.Abs(heroX - X) > 0.3f) Facing = heroX >= X ? 1 : -1; }

        ShadowAttack Choose(float heroX)
        {
            if (Forced is ShadowAttack f) return f;
            PhaseAttacks++;
            var o = Options(heroX);
            if (firstOfPhase)
            {
                // the first attack of a new phase is its new move: the charge (2), the floor (3)
                firstOfPhase = false;
                var intro = ShownPhase >= 3 ? ShadowAttack.Floor : ShadowAttack.Charge;
                if (intro != ShadowAttack.Charge || Mathf.Abs(heroX - X) >= c.chargeMinDistance) return intro;
                return ShadowAttack.Throw;
            }
            // la copia: his turns in the copying phase
            if (c.mimicPhase > 0 && ShownPhase >= c.mimicPhase && MimicRules.IsTurn(PhaseAttacks, c.mimicFirst, c.mimicEvery)) return ShadowAttack.Mimic;
            return o[rng.Next(o.Count)];
        }

        void Begin(ShadowAttack a, float heroX)
        {
            lastAttack = a; hasLast = true;
            Face(heroX);
            switch (a)
            {
                case ShadowAttack.Punch:
                    Tel(c.punchTelegraph); Enter(ShadowState.PunchTelegraph);
                    break;
                case ShadowAttack.Stomp:
                    StompX = Bank(Mathf.Clamp(heroX, minX, maxX));
                    Tel(c.stompTelegraph); Enter(ShadowState.StompTelegraph);
                    break;
                case ShadowAttack.Charge:
                    ChargeEndX = ShadowRules.ChargeEnd(X, heroX, c.chargeOvershoot, wallMin, wallMax, c.chargeWallMargin + c.bodyWidth * 0.5f);
                    ChargeCrash = ShadowRules.ChargeCrashes(ChargeEndX, wallMin, wallMax, c.chargeWallMargin + c.bodyWidth * 0.5f);
                    ChargeEndX = Bank(ChargeEndX); // he runs over the pit (a stride for him) but never stops in it
                    if (Mathf.Abs(ChargeEndX - X) > 0.1f) Facing = ChargeEndX > X ? 1 : -1;
                    Tel(c.chargeTelegraph); Enter(ShadowState.ChargeTelegraph);
                    break;
                case ShadowAttack.Throw:
                    Tel(c.throwTelegraph); Enter(ShadowState.ThrowTelegraph);
                    break;
                case ShadowAttack.Floor:
                    floorParity = ShadowRules.ParityUnder(heroX, wallMin, wallMax, c.sectionWidth);
                    Tel(c.floorTelegraph); Enter(ShadowState.FloorTelegraph);
                    break;
                case ShadowAttack.Lava:
                    Tel(c.lavaTelegraph); Enter(ShadowState.LavaTelegraph);
                    break;
                case ShadowAttack.Mimic:
                {
                    Mimic = MimicRules.Choose(track, c.MimicFallback);
                    MimicSource = MimicRules.MoveFor(track.LastCombat).HasValue ? track.LastCombat : HeroAbility.None;
                    MimicCount++;
                    hopFrom = X; hopTo = Mimic == MimicMove.Throw ? ThrowHop(heroX) : X;
                    // the read is fixed; the move's wind-up is shortened by the phase like every telegraph, never below the floor
                    float total = c.Telegraph(c.mimicRead + c.MimicTelegraph(Mimic), Phase);
                    MimicWindup = Mathf.Max(0.1f, total - c.mimicRead);
                    tel = c.mimicRead;
                    AimMimic(heroX);
                    Enter(ShadowState.MimicRead);
                    Mimicked?.Invoke(Mimic, MimicSource);
                    break;
                }
            }
        }
    }
}
