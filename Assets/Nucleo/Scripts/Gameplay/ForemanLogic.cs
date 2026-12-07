using System;
using System.Collections.Generic;
using UnityEngine;

// El Capataz, boss of Los Hornos (room F6, gives CARGA): the corrupted foreman of the forge of the stone people, a brute
// that hammers. design/concepto.md "Decisión de combate (2026-12-02, tarde)": a light, responsive fight won by punching,
// no purifying mid-fight, every attack telegraphed (>= EnemyCatalog.MinTelegraph), 1 heart per hit (2 for the big attacks, economia-y-mejoras.md § 13.3), a clear punish window
// after every attack. Numbers: Assets/Nucleo/Data/capataz.json (docs/enemigos.md, "El Capataz"). Pure data and rules, no
// scene access (unit-tested in ForemanLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Every gameplay number of El Capataz. Times in seconds, distances in metres, speeds in m/s. Defaults match
    /// the shipped JSON so a missing file still gives a playable fight.</summary>
    [Serializable]
    public sealed class ForemanConfig
    {
        [Header("Health")]
        /// <summary>Health lost per punch (of 100).</summary>
        public float punchDamage = 1.54f;
        /// <summary>Hearts every hit takes (the small hazards; the big attacks have their own below).</summary>
        public int damage = 1;
        /// <summary>Hearts the slam takes (the hammer's impact box, not its shockwaves) (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int slamHearts = 2;
        /// <summary>Hearts the shoulder-down charge takes (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int chargeHearts = 2;
        /// <summary>Health at or below which phase 2 starts (slams bring slag down from the ceiling).</summary>
        public float phase2Health = 50f;
        /// <summary>Phase 2: telegraphs and gaps are multiplied by these (telegraphs never below the minimum).</summary>
        public float phase2TelegraphMult = 0.85f, phase2GapMult = 0.75f;
        /// <summary>After the last punch he cools and cracks; the purification plays this long after.</summary>
        public float defeatPurifyDelay = 2.4f;

        [Header("Body")]
        /// <summary>Height of the model (m) and the width of his body box.</summary>
        public float height = 4.4f, bodyWidth = 2.2f;

        [Header("Walk (between attacks he closes in, heavy)")]
        public float walkSpeed = 2.4f, keepDistance = 4.5f;
        /// <summary>Wait before the first attack and between attacks (after the punish window).</summary>
        public float firstAttackDelay = 0.9f, attackGap = 0.7f;
        /// <summary>The slam is open within this distance of the hero; the charge from this distance on.</summary>
        public float slamRange = 6.5f, chargeMinDistance = 5f;

        [Header("Slam (both fists overhead, the slag hammer glowing; down onto the floor; shockwaves both ways)")]
        public float slamTelegraph = 0.75f, slamFall = 0.18f, slamRecover = 1.4f;
        /// <summary>Where the hammer lands, ahead of his feet, and the box it hurts there (width, height).</summary>
        public float slamReach = 2.4f, slamWidth = 2.6f, slamHeight = 2.4f;
        /// <summary>Shockwaves along the floor from the impact: speed, height (jump it), width, how far they run.</summary>
        public float shockSpeed = 9f, shockHeight = 0.7f, shockWidth = 0.9f, shockRange = 16f;

        [Header("Charge (scrapes his feet, embers; runs shoulder-down across the room)")]
        public float chargeTelegraph = 0.6f, chargeSpeed = 13f, chargeOvershoot = 5f, chargeWallMargin = 1.6f;
        /// <summary>Seconds from the first step to top speed (he starts at <see cref="chargeStartSpeed"/> of it), and the
        /// last metres of the run he spends skidding to a stop (speed falls as a constant braking would).</summary>
        public float chargeAccel = 0.3f, chargeStartSpeed = 0.3f, chargeSkid = 2.6f;
        /// <summary>Phase 2: chance that a charge ends in a second one straight back (a short paw: <see cref="chargeChainTelegraph"/>).</summary>
        public float chargeChainChance = 0.6f, chargeChainTelegraph = 0.4f;
        /// <summary>Shortest run worth a charge (m); shorter, he slams or shoves instead.</summary>
        public float chargeMinRun = 2f;
        /// <summary>His hurt box while he runs bent low like a bull (clip Charge: a flat wedge about 1.55 m tall and 3.4 m
        /// long, the head and arms leading): height (m; the hero's jump is 2.3 m), length (m) and how far its centre sits
        /// ahead of his feet (m).</summary>
        public float chargeHurtHeight = 1.55f, chargeHurtWidth = 3f, chargeHurtAhead = 0.6f;
        /// <summary>Landing on his back during the run: the band under the top of the hurt box where falling feet count as
        /// landing on him (m), and the hop he throws the golem off with (m/s). No damage either way.</summary>
        public float chargeBackBand = 0.55f, chargeBackHop = 9f;
        /// <summary>Dazed after the run (longer when he hits the wall): the punish window.</summary>
        public float chargeRecover = 1.2f, chargeCrashRecover = 1.8f;

        [Header("Slag (phase 2: every slam shakes slag loose from the ceiling over marked spots)")]
        public int slagCount = 3;
        /// <summary>Distance between spots (gaps of spacing - width to stand in), width of each lump, mark time before it
        /// falls, delay between lumps, fall speed.</summary>
        public float slagSpacing = 3.4f, slagWidth = 1.3f, slagWarn = 1.0f, slagStagger = 0.22f, slagFallSpeed = 22f;

        [Header("Defeat light: the forge cools from ember to a warm glow")]
        public string coolColor = "ffc890", coolShadow = "2a1a12", coolRim = "ffd6a0";
        public float coolColorK = 0.55f, coolShadowK = 0.45f, coolRimK = 0.45f, coolExposure = 1.0f, coolContrast = 1.12f, coolFade = 3f;

        [Header("Shove (salas-repetitivas.md P10: shoulder-first push toward the crucibles; a planted golem does not budge)")]
        /// <summary>The shove is open within this distance of the hero (feet to feet).</summary>
        public float shoveRange = 3.6f;
        /// <summary>Telegraph (he rears back, shoulder low), the shoulder's push, the recover after a push and the longer
        /// stagger after bouncing off a planted golem (the punish window the weight earns).</summary>
        public float shoveTelegraph = 0.6f, shoveActive = 0.22f, shoveRecover = 0.8f, shoveBlockedRecover = 1.9f;
        /// <summary>How far he lunges with the shoulder, the push box ahead of his body (width, height) and the throw it gives
        /// a golem that is not planted (m/s across, m/s up). No hearts: the crucible does the harm.</summary>
        public float shoveLunge = 1.2f, shoveReach = 2.0f, shoveHeight = 2.4f, shoveSpeed = 12f, shoveLift = 3.5f;
        /// <summary>Below this stick tilt a grounded golem counts as planted (standing his ground).</summary>
        public float plantedDeadZone = 0.2f;
        /// <summary>Sounds of the shove: telegraph, push, bounce off a planted golem.</summary>
        public string shoveTellSound = "capataz_scrape", shoveSound = "ram", shoveBlockedSound = "wall_break";
        /// <summary>Volumes of the shove sounds, in the same order.</summary>
        public float shoveTellVolume = 0.7f, shoveVolume = 0.8f, shoveBlockedVolume = 0.7f;

        [Header("Crucibles (jefes-mecanicas.md F6): two basins in F6's floor fill with molten slag; a full one stays full until his charge runs into it")]
        /// <summary>Seconds a crucible takes to fill from empty (phase 2: <see cref="crucibleFillPhase2"/>).</summary>
        public float crucibleFill = 6f, crucibleFillPhase2 = 4f;
        /// <summary>Seconds a spent crucible stays empty before it starts to fill again (phase 2: the second value).</summary>
        public float crucibleRefill = 3f, crucibleRefillPhase2 = 1.5f;
        /// <summary>When the fight starts: crucible i starts filling <see cref="crucibleStart"/> + i × <see cref="crucibleOffset"/>
        /// s in (they never fill in step).</summary>
        public float crucibleStart = 1f, crucibleOffset = 3.5f;
        /// <summary>Hearts a FULL crucible takes from a golem inside it, and how high over the basin's floor it burns (m).</summary>
        public int crucibleHearts = 1;
        public float crucibleHeat = 1.4f;
        /// <summary>Sounds: a crucible starts to fill (bubbling); a crucible is full (the slag at the brim).</summary>
        public string crucibleWarnSound = "lava_bubble_1", crucibleBurnSound = "lava_bubble_3";
        public float crucibleWarnVolume = 0.5f, crucibleBurnVolume = 0.6f;

        [Header("Burn (jefes-mecanicas.md F6): his charge runs into a full crucible; the slag splashes up him")]
        /// <summary>Stunned in the slag this long (the big punish window), punches take <see cref="burnDamageMult"/>.</summary>
        public float burnStun = 1.5f, burnDamageMult = 2f;
        /// <summary>Climbing back out of the basin onto his floor (still open to punches, normal damage).</summary>
        public float burnClimb = 0.5f;
        /// <summary>How far past the lip his feet land in the basin (m, beyond half his body).</summary>
        public float burnInset = 0.25f;
        /// <summary>Sounds of the burn: the splash, his roar of pain.</summary>
        public string burnSound = "lava_bubble_3", burnRoarSound = "capataz_raise";
        public float burnVolume = 1f, burnRoarVolume = 0.9f;

        [Header("Up high or out of his floor (roadmap 0r): the walkway, the vines, the basins")]
        /// <summary>Hero feet this far above his floor (m) are out of reach of his floor attacks (the caller decides).</summary>
        public float highAbove = 2.5f;
        /// <summary>With the hero out of reach his only attack is the slag rain (a slam that shakes slag loose, aimed at
        /// the hero's spot; the usual slagWarn): this many lumps, this far apart.</summary>
        public int rainCount = 3;
        public float rainSpacing = 2.4f;

        [Header("The hanging crucible (roadmap 0r, option B): punch its chain from the walkway and it tips over")]
        /// <summary>Off in rooms without it.</summary>
        public bool hangEnabled = true;
        /// <summary>Its pour on the floor: centre and half width (room metres).</summary>
        public float hangX = 40f, hangHalf = 2f;
        /// <summary>The chain the golem punches: centre and size of its box (room metres; reached from the walkway).</summary>
        public float hangChainX = 36.3f, hangChainY = 10.4f, hangChainW = 1.4f, hangChainH = 2.4f;
        /// <summary>The crucible: its bottom (room metres) and its size (m).</summary>
        public float hangBottom = 11.4f, hangRadius = 1.5f, hangHeight = 2.1f;
        /// <summary>Seconds from the punch to the slag reaching the floor (it tips, then pours).</summary>
        public float hangTip = 0.45f;
        /// <summary>Missed him: the slag lies burning on the floor this long; hearts it takes from the golem.</summary>
        public float hangPuddle = 5f;
        public int hangPuddleHearts = 1;
        /// <summary>Seconds it takes to swing back and fill again (phase 2: the second value). Long on purpose.</summary>
        public float hangRefill = 14f, hangRefillPhase2 = 10f;
        /// <summary>Sounds: the chain snapping loose, the crucible tipping (creak), the slag hitting the floor.</summary>
        public string hangChainSound = "chain_drop", hangTipSound = "chain_rattle", hangPourSound = "lava_bubble_3";
        public float hangChainVolume = 0.9f, hangTipVolume = 0.8f, hangPourVolume = 1f;

        /// <summary>Seed of his choices (the same fight every run).</summary>
        public int seed = 20261204;

        [Header("Sounds (Assets/Audio/Sfx clip names and volumes; tools/audio/synth/gen_criaturas.py)")]
        /// <summary>Slam telegraph: the hammer raised (roar and creak).</summary>
        public string raiseSound = "capataz_raise";
        /// <summary>Charge telegraph: he paws the floor.</summary>
        public string scrapeSound = "capataz_scrape";
        /// <summary>The charge starting.</summary>
        public string chargeSound = "ram";
        /// <summary>The hammer hitting the floor.</summary>
        public string slamSound = "capataz_slam";
        /// <summary>The slag waves rolling out (after <see cref="shockSoundDelay"/>).</summary>
        public string shockSound = "capataz_shockwave";
        /// <summary>Phase 2: the slag rain marked (whistles from the ceiling).</summary>
        public string slagWarnSound = "capataz_slag_whistle";
        /// <summary>Each slag lump landing.</summary>
        public string slagLandSound = "escoria_land";
        /// <summary>Defeat: he cools (after <see cref="coolSoundDelay"/>).</summary>
        public string coolSound = "capataz_cool";
        /// <summary>Volumes of the sounds above, in the same order.</summary>
        public float raiseVolume = 0.8f, scrapeVolume = 0.8f, chargeVolume = 1f, slamVolume = 0.9f, shockVolume = 0.6f,
            slagWarnVolume = 0.6f, slagLandVolume = 0.6f, coolVolume = 0.8f;
        /// <summary>Delays (s) of <see cref="shockSound"/> after the slam and <see cref="coolSound"/> after the defeat hit.</summary>
        public float shockSoundDelay = 0.12f, coolSoundDelay = 0.4f;

        /// <summary>His answer to a hero glued to him: a chain of punches or too long at his feet → he stamps the floor
        /// around him (Gameplay/CrowdGuard.cs; Story: jefes-castigo).</summary>
        public CrowdGuardConfig crowd = new();

        /// <summary>Every base telegraph, for checks.</summary>
        public float[] Telegraphs => new[] { slamTelegraph, chargeTelegraph, chargeChainTelegraph, slagWarn, shoveTelegraph, crowd.telegraph };

        /// <summary>The telegraph actually used: phase 2 shortens it, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, bool phase2) =>
            Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * (phase2 ? phase2TelegraphMult : 1f));

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static ForemanConfig FromJson(string json)
        {
            var c = new ForemanConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>Geometry of the fight (pure).</summary>
    public static class ForemanRules
    {
        /// <summary>Where the charge ends: past the hero by <paramref name="overshoot"/>, stopped
        /// <paramref name="margin"/> from the wall.</summary>
        public static float ChargeEnd(float fromX, float heroX, float overshoot, float minX, float maxX, float margin)
        {
            int dir = heroX >= fromX ? 1 : -1;
            return Mathf.Clamp(heroX + dir * overshoot, minX + margin, maxX - margin);
        }

        /// <summary>True if a charge ending at <paramref name="endX"/> runs into the wall (it was clamped).</summary>
        public static bool ChargeCrashes(float endX, float minX, float maxX, float margin) =>
            endX <= minX + margin + 0.01f || endX >= maxX - margin - 0.01f;

        /// <summary>The slag spots: <paramref name="count"/> centres <paramref name="spacing"/> apart around the hero, the
        /// row shifted (not squeezed) to stay <paramref name="width"/>/2 inside the arena, so the gaps stay the same.</summary>
        public static float[] SlagSpots(float heroX, int count, float spacing, float width, float minX, float maxX)
        {
            count = Mathf.Max(0, count);
            var xs = new float[count];
            if (count == 0) return xs;
            float span = (count - 1) * spacing, lo = minX + width * 0.5f, hi = maxX - width * 0.5f;
            float first = heroX - span * 0.5f;
            if (first + span > hi) first = hi - span;
            if (first < lo) first = lo;
            for (int i = 0; i < count; i++) xs[i] = first + i * spacing;
            return xs;
        }

        /// <summary>Front of a shockwave <paramref name="t"/> s after leaving <paramref name="startX"/> toward
        /// <paramref name="dir"/>.</summary>
        public static float WaveX(float startX, int dir, float speed, float t) => startX + dir * speed * Mathf.Max(0f, t);

        /// <summary>His hurt box while he charges, his feet at (<paramref name="x"/>, <paramref name="bottom"/>) facing
        /// <paramref name="facing"/>.</summary>
        public static Rect ChargeBox(ForemanConfig c, float x, int facing, float bottom) =>
            new(x + facing * c.chargeHurtAhead - c.chargeHurtWidth * 0.5f, bottom, c.chargeHurtWidth, c.chargeHurtHeight);

        /// <summary>The golem comes down on his back during the run: falling, over the box, the feet in the band just under
        /// its top (or a hair above). Checked before the hurt, so a jump that comes down on him bounces off instead.</summary>
        public static bool LandsOnBack(Rect box, Rect hero, float heroVy, float band) =>
            heroVy < 0f && hero.xMax > box.xMin && hero.xMin < box.xMax && hero.yMin <= box.yMax + 0.1f && hero.yMin >= box.yMax - band;

        /// <summary>True if the box centred on x (bottom at <paramref name="bottom"/>, size w × h) touches the hero's box.</summary>
        public static bool Touches(float x, float bottom, float w, float h, Rect hero) =>
            new Rect(x - w * 0.5f, bottom, w, h).Overlaps(hero);

        /// <summary>A golem standing his ground: on the floor and not walking (the stick under the dead zone). The shove
        /// does not move him (salas-repetitivas.md P10: "the golem's weight is the answer").</summary>
        public static bool Planted(bool grounded, float move, float deadZone) => grounded && Mathf.Abs(move) < deadZone;
    }

    /// <summary>The hanging crucible of F6 (roadmap 0r): full (it drips over its pour), tipping (punched loose), or
    /// swinging back and refilling.</summary>
    public enum HangState { Full, Tipping, Refilling }

    /// <summary>The big crucible hanging over F6's floor (roadmap 0r, option B; pure). A punch on its chain from the
    /// walkway tips it: <see cref="ForemanConfig.hangTip"/> s later the slag reaches the floor over
    /// [<see cref="X0"/>, <see cref="X1"/>]. Then it refills for <see cref="ForemanConfig.hangRefill"/> s.</summary>
    public sealed class ForemanHanging
    {
        readonly ForemanConfig c;
        float refillTotal = 1f;

        /// <summary>Current state.</summary>
        public HangState State { get; private set; } = HangState.Full;
        /// <summary>Seconds in the tip.</summary>
        public float TipTime { get; private set; }
        /// <summary>Seconds left of the burning puddle on the floor (0: none).</summary>
        public float PuddleLeft { get; private set; }
        /// <summary>Seconds left until it can be tipped again.</summary>
        public float RefillLeft { get; private set; }
        /// <summary>Edges of its pour on the floor.</summary>
        public float X0 => c.hangX - c.hangHalf;
        /// <summary>See <see cref="X0"/>.</summary>
        public float X1 => c.hangX + c.hangHalf;
        /// <summary>How full it is, in [0, 1] (for its look).</summary>
        public float Fill => State == HangState.Full ? 1f : State == HangState.Tipping ? 1f - Mathf.Clamp01(TipTime / Mathf.Max(0.01f, c.hangTip)) : 1f - Mathf.Clamp01(RefillLeft / refillTotal);

        /// <summary>A hanging crucible with this tuning.</summary>
        public ForemanHanging(ForemanConfig config) { c = config ?? new ForemanConfig(); }

        /// <summary>The chain was punched: true if it tips (only when full).</summary>
        public bool Tip()
        {
            if (!c.hangEnabled || State != HangState.Full) return false;
            State = HangState.Tipping; TipTime = 0f;
            return true;
        }

        /// <summary>Advances it; true on the frame the slag reaches the floor.</summary>
        public bool Tick(float dt, bool phase2)
        {
            PuddleLeft = Mathf.Max(0f, PuddleLeft - dt);
            switch (State)
            {
                case HangState.Tipping:
                    TipTime += dt;
                    if (TipTime < c.hangTip) return false;
                    refillTotal = Mathf.Max(0.01f, phase2 ? c.hangRefillPhase2 : c.hangRefill);
                    RefillLeft = refillTotal;
                    State = HangState.Refilling;
                    return true;
                case HangState.Refilling:
                    RefillLeft -= dt;
                    if (RefillLeft <= 0f) { RefillLeft = 0f; State = HangState.Full; }
                    return false;
            }
            return false;
        }

        /// <summary>It missed him: the slag lies burning on the floor.</summary>
        public void Spill() => PuddleLeft = c.hangPuddle;

        /// <summary>True if a body [x0, x1] is under its pour.</summary>
        public bool Under(float x0, float x1) => x1 > X0 && x0 < X1;
    }

    /// <summary>A crucible of F6: cold (empty, walkable), filling (the slag rising; still walkable) or full (molten slag at
    /// the brim: it burns a golem inside, and burns him if his charge runs into it).</summary>
    public enum CrucibleState { Cold, Filling, Full }

    /// <summary>
    /// The crucibles of F6 (pure): each fills over <c>crucibleFill</c> s, stays full until spent (his charge ran into it),
    /// then stays empty <c>crucibleRefill</c> s and fills again. Phase 2 fills and refills faster.
    /// </summary>
    public sealed class ForemanCrucibles
    {
        readonly ForemanConfig c;
        readonly List<(float x0, float x1)> basins = new();
        float[] fill = Array.Empty<float>(), wait = Array.Empty<float>();

        /// <summary>The basins (world x of their edges, left to right) and their timers, all cold.</summary>
        public ForemanCrucibles(ForemanConfig config, IList<(float x0, float x1)> list)
        {
            c = config ?? new ForemanConfig();
            if (list != null) basins.AddRange(list);
            basins.Sort((a, b) => a.x0.CompareTo(b.x0));
            Reset();
        }

        /// <summary>Number of crucibles.</summary>
        public int Count => basins.Count;
        /// <summary>Edges of crucible i.</summary>
        public (float x0, float x1) this[int i] => basins[i];
        /// <summary>How full crucible i is, in [0, 1].</summary>
        public float Fill(int i) => fill[i];
        /// <summary>True when crucible i is full to the brim.</summary>
        public bool Full(int i) => fill[i] >= 1f;
        /// <summary>State of crucible i.</summary>
        public CrucibleState State(int i) => fill[i] >= 1f ? CrucibleState.Full : fill[i] > 0f ? CrucibleState.Filling : CrucibleState.Cold;
        /// <summary>Seconds until crucible i is full at the current rate (0 when full).</summary>
        public float UntilFull(int i, bool phase2) =>
            Mathf.Max(0f, wait[i]) + (1f - fill[i]) * Mathf.Max(0.01f, phase2 ? c.crucibleFillPhase2 : c.crucibleFill);

        /// <summary>All empty, timers back to the start of the fight (a new fight, a rematch).</summary>
        public void Reset()
        {
            fill = new float[basins.Count]; wait = new float[basins.Count];
            for (int i = 0; i < wait.Length; i++) wait[i] = c.crucibleStart + i * c.crucibleOffset;
        }

        /// <summary>Advances the timers by <paramref name="dt"/> (only while the fight lasts).</summary>
        public void Tick(float dt, bool phase2)
        {
            float rate = 1f / Mathf.Max(0.01f, phase2 ? c.crucibleFillPhase2 : c.crucibleFill);
            for (int i = 0; i < fill.Length; i++)
            {
                if (fill[i] >= 1f) continue;
                float left = dt;
                if (wait[i] > 0f) { float w = Mathf.Min(wait[i], left); wait[i] -= w; left -= w; }
                if (left > 0f) fill[i] = Mathf.Min(1f, fill[i] + left * rate);
            }
        }

        /// <summary>Crucible i splashed out: empty, it waits the refill delay before filling again.</summary>
        public void Spend(int i, bool phase2)
        {
            fill[i] = 0f;
            wait[i] = phase2 ? c.crucibleRefillPhase2 : c.crucibleRefill;
        }

        /// <summary>The first crucible whose near lip a body moving from <paramref name="fromX"/> toward
        /// <paramref name="toX"/> (feet x) meets with its front (<paramref name="halfBody"/> ahead of the feet), or -1.
        /// <paramref name="lip"/> is that edge's x.</summary>
        public int FirstAlong(float fromX, float toX, float halfBody, out float lip)
        {
            lip = 0f;
            int dir = toX >= fromX ? 1 : -1, best = -1;
            float front0 = fromX + dir * halfBody, front1 = toX + dir * halfBody, bestD = float.MaxValue;
            for (int i = 0; i < basins.Count; i++)
            {
                float near = dir > 0 ? basins[i].x0 : basins[i].x1;
                float d = (near - front0) * dir;
                if (d < -0.01f || (front1 - near) * dir < 0f || d >= bestD) continue;
                bestD = d; best = i; lip = near;
            }
            return best;
        }
    }

    /// <summary>His states.</summary>
    public enum ForemanState { Dormant, Walk, SlamTelegraph, SlamFall, SlamRecover, ChargeTelegraph, Charge, ChargeRecover, ShoveTelegraph, Shove, ShoveRecover, Burn, BurnClimb, Defeated }

    /// <summary>His attacks.</summary>
    public enum ForemanAttack { Slam, Charge, Shove, Rain }

    /// <summary>
    /// El Capataz's mind (no scene access): where he stands and what he does. Transitions (explicit):
    /// <code>
    /// Dormant         → Walk            (Engage)
    /// Walk            → SlamTelegraph   (timer out, hero within slamRange)   | ChargeTelegraph (timer out, hero ≥ chargeMinDistance)
    ///                                     | ShoveTelegraph (timer out, hero within shoveRange)
    ///                                     (several open: random, never the same twice in a row)
    /// SlamTelegraph   → SlamFall        (telegraph over)   SlamFall  → SlamRecover   (fall over: Slammed, phase 2 also SlagMarked)
    /// ChargeTelegraph → Charge          (telegraph over: accelerates, runs, skids the last chargeSkid m)
    /// Charge          → Burn            (his front reached the lip of a FULL crucible: he runs in; Burned, the crucible is spent)
    ///                 | ChargeTelegraph (phase 2, stopped on his floor, chargeChainChance: a second charge straight back)
    ///                 | ChargeRecover   (stopped: past the hero, at a crucible's lip or at the wall)
    /// Burn            → BurnClimb       (burnStun over; punches ×burnDamageMult)   BurnClimb → Walk (burnClimb over: back on his floor)
    /// ShoveTelegraph  → Shove           (telegraph over)   Shove     → ShoveRecover  (shoveActive over; longer if BlockShove)
    /// SlamRecover / ChargeRecover / ShoveRecover → Walk (recover over; the punish window)
    /// any             → Defeated        (health 0; final)
    /// </code>
    /// The crucibles (<see cref="Crucibles"/>) fill while the fight lasts; a charge plans its stop each frame, so a
    /// crucible that fills to the brim while he runs at it still catches him.
    /// </summary>
    public sealed class ForemanBrain
    {
        readonly ForemanConfig c;
        readonly float minX, maxX;
        readonly System.Random rng;
        float nextAttack, tel, shoveFrom, wallMin, wallMax, rawEnd, climbFrom, climbTo;
        ForemanAttack lastAttack;
        bool hasLast, chained, rain;

        /// <summary>Feet x.</summary>
        public float X { get; private set; }
        /// <summary>+1 facing right, -1 left.</summary>
        public int Facing { get; private set; } = -1;
        /// <summary>Current state.</summary>
        public ForemanState State { get; private set; } = ForemanState.Dormant;
        /// <summary>Seconds in the current state.</summary>
        public float StateTime { get; private set; }
        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True in phase 2.</summary>
        public bool Phase2 => Health <= c.phase2Health;
        /// <summary>Length of the current telegraph (s).</summary>
        public float TelegraphTime => tel;
        /// <summary>Progress of the current telegraph in [0, 1] (0 outside one).</summary>
        public float TelegraphProgress => IsTelegraph ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, tel)) : 0f;
        /// <summary>True while an attack is being announced.</summary>
        public bool IsTelegraph => State is ForemanState.SlamTelegraph or ForemanState.ChargeTelegraph or ForemanState.ShoveTelegraph;
        /// <summary>True while an attack hurts or pushes (the falling hammer, the run, the shoulder).</summary>
        public bool IsActive => State is ForemanState.SlamFall or ForemanState.Charge or ForemanState.Shove;
        /// <summary>True in a punish window: after an attack, and burning in a crucible (and climbing out of it).</summary>
        public bool IsRecovering => State is ForemanState.SlamRecover or ForemanState.ChargeRecover or ForemanState.ShoveRecover
            or ForemanState.Burn or ForemanState.BurnClimb;
        /// <summary>True while he burns in a crucible (stunned; punches take <see cref="ForemanConfig.burnDamageMult"/>).</summary>
        public bool IsBurning => State == ForemanState.Burn;
        /// <summary>Multiplier of a punch's damage right now.</summary>
        public float DamageMult => IsBurning ? Mathf.Max(1f, c.burnDamageMult) : 1f;
        /// <summary>True if the current shove bounced off a planted golem (set by <see cref="BlockShove"/>).</summary>
        public bool ShoveBlocked { get; private set; }
        /// <summary>Centre x of the shoulder's push box (valid during the shove).</summary>
        public float ShoveX => X + Facing * (c.bodyWidth * 0.5f + c.shoveReach * 0.5f);
        /// <summary>Length of the current recover (s).</summary>
        public float RecoverTime { get; private set; }
        /// <summary>Where the hammer lands (set when the slam is announced).</summary>
        public float ImpactX { get; private set; }
        /// <summary>The charge: where it ends, and whether it ends against the wall.</summary>
        public float ChargeEndX { get; private set; }
        /// <summary>See <see cref="ChargeEndX"/>.</summary>
        public bool ChargeCrash { get; private set; }
        /// <summary>The charge stops at the lip of a crucible that is not full (he teeters on the edge).</summary>
        public bool ChargeAtLip { get; private set; }
        /// <summary>The crucible the current charge runs into (full), or -1; during <see cref="ForemanState.Burn"/>, the one he
        /// burns in.</summary>
        public int PlungeIndex { get; private set; } = -1;
        /// <summary>Speed of the run right now (m/s; 0 outside the charge).</summary>
        public float ChargeSpeedNow { get; private set; }
        /// <summary>True in the last <see cref="ForemanConfig.chargeSkid"/> m of a run that stops on his floor (braking).</summary>
        public bool Skidding { get; private set; }
        /// <summary>True if the current charge telegraph is the second of a phase-2 chain.</summary>
        public bool Chained => chained;
        /// <summary>The crucibles (empty when the arena has none).</summary>
        public ForemanCrucibles Crucibles { get; private set; }
        /// <summary>Forces every attack to be this one (captures).</summary>
        public ForemanAttack? Forced;
        /// <summary>The big crucible hanging over the floor (roadmap 0r).</summary>
        public ForemanHanging Hanging { get; }
        /// <summary>True while he burns where he stands (the hanging crucible poured on him), not down in a basin.</summary>
        public bool BurnInPlace { get; private set; }
        /// <summary>True if the current slam is the slag rain (the hero out of his floor's reach).</summary>
        public bool Raining => rain;
        /// <summary>The hanging crucible's slag reached the floor: true if it poured on him (he burns).</summary>
        public event Action<bool> HangPoured;

        /// <summary>The hammer hit the floor at x, facing (shockwaves leave both ways).</summary>
        public event Action<float> Slammed;
        /// <summary>Phase 2: slag will fall on these spots (marked now, falling after the warning).</summary>
        public event Action<float[]> SlagMarked;
        /// <summary>His charge ran into full crucible i: it splashes over him and empties.</summary>
        public event Action<int> Burned;

        /// <summary>A brain standing at <paramref name="x"/> in the arena [<paramref name="arenaMin"/>, <paramref name="arenaMax"/>]
        /// (his floor; his feet keep half his body width inside). No crucibles until <see cref="SetCrucibles"/>.</summary>
        public ForemanBrain(ForemanConfig config, float arenaMin, float arenaMax, float x)
        {
            c = config ?? new ForemanConfig(); rng = new System.Random(c.seed);
            float half = c.bodyWidth * 0.5f;
            minX = arenaMin + half; maxX = Mathf.Max(minX, arenaMax - half);
            wallMin = arenaMin; wallMax = arenaMax;
            X = Mathf.Clamp(x, minX, maxX); nextAttack = c.firstAttackDelay;
            Crucibles = new ForemanCrucibles(c, null);
            Hanging = new ForemanHanging(c);
        }

        /// <summary>The crucibles sunk in the floor beyond his floor (world x of their edges) and the room's inner walls
        /// beyond them (his charge would run on to them).</summary>
        public void SetCrucibles(IList<(float x0, float x1)> basins, float roomMin, float roomMax)
        {
            Crucibles = new ForemanCrucibles(c, basins);
            wallMin = Mathf.Min(roomMin, wallMin); wallMax = Mathf.Max(roomMax, wallMax);
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == ForemanState.Dormant) Enter(ForemanState.Walk); }

        /// <summary>Starts the fight at <paramref name="health"/> (captures of phase 2).</summary>
        public void SetHealth(float health) { if (State != ForemanState.Defeated) Health = Mathf.Clamp(health, 0.01f, 100f); }

        /// <summary>A punch: health goes down by <paramref name="amount"/> × <see cref="DamageMult"/>; returns true if that
        /// beat him.</summary>
        public bool Hit(float amount)
        {
            if (State == ForemanState.Defeated) return false;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount) * DamageMult);
            if (Health > 0f) return false;
            Enter(ForemanState.Defeated);
            return true;
        }

        void Enter(ForemanState s) { State = s; StateTime = 0f; }

        /// <summary>The shoulder met a planted golem: he bounces off and staggers (the stagger is the longer recover). Only
        /// during the shove; once per shove.</summary>
        public bool BlockShove()
        {
            if (State != ForemanState.Shove || ShoveBlocked) return false;
            ShoveBlocked = true;
            RecoverTime = c.shoveBlockedRecover;
            Enter(ForemanState.ShoveRecover);
            return true;
        }

        float Tel(float b) => tel = c.Telegraph(b, Phase2);

        /// <summary>The attacks open with the hero's feet at <paramref name="heroX"/>; never the same twice in a row when
        /// several are open. The charge needs a run of at least <see cref="ForemanConfig.chargeMinRun"/> (or a full
        /// crucible on the way).</summary>
        public List<ForemanAttack> Options(float heroX) => Options(heroX, false);

        /// <summary>As <see cref="Options(float)"/>; with the hero <paramref name="heroOut"/> of his floor's reach (up on
        /// the walkway or the vines, down in a basin) only the slag rain reaches him (roadmap 0r: he never loops a floor
        /// attack that cannot).</summary>
        public List<ForemanAttack> Options(float heroX, bool heroOut)
        {
            if (heroOut) return new List<ForemanAttack> { ForemanAttack.Rain };
            float d = Mathf.Abs(heroX - X);
            var o = new List<ForemanAttack>();
            if (d <= c.slamRange) o.Add(ForemanAttack.Slam);
            if (d >= c.chargeMinDistance)
            {
                Plan(X, ForemanRules.ChargeEnd(X, heroX, c.chargeOvershoot, wallMin, wallMax, c.chargeWallMargin), out float end, out int plunge, out _, out _);
                if (plunge >= 0 || Mathf.Abs(end - X) >= c.chargeMinRun) o.Add(ForemanAttack.Charge);
            }
            if (d <= c.shoveRange) o.Add(ForemanAttack.Shove);
            if (o.Count == 0) o.Add(ForemanAttack.Slam);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        /// <summary>Advances the mind by <paramref name="dt"/>; <paramref name="heroX"/> is the hero's feet x.</summary>
        public void Tick(float dt, float heroX) => Tick(dt, heroX, false);

        /// <summary>As <see cref="Tick(float, float)"/>; <paramref name="heroOut"/>: the hero is out of his floor's reach.</summary>
        public void Tick(float dt, float heroX, bool heroOut)
        {
            StateTime += dt;
            if (State != ForemanState.Dormant && State != ForemanState.Defeated)
            {
                Crucibles.Tick(dt, Phase2);
                if (Hanging.Tick(dt, Phase2)) Pour();
            }
            switch (State)
            {
                case ForemanState.Walk:
                {
                    Face(heroX);
                    float d = Mathf.Abs(heroX - X);
                    if (d > c.keepDistance + 0.3f) X = Mathf.Clamp(X + Facing * c.walkSpeed * dt, minX, maxX);
                    nextAttack -= dt;
                    if (nextAttack <= 0f) Begin(Choose(heroX, heroOut), heroX);
                    break;
                }
                case ForemanState.SlamTelegraph:
                    if (StateTime >= tel) Enter(ForemanState.SlamFall);
                    break;
                case ForemanState.SlamFall:
                    if (StateTime >= c.slamFall)
                    {
                        Slammed?.Invoke(ImpactX);
                        if (rain) SlagMarked?.Invoke(ForemanRules.SlagSpots(heroX, c.rainCount, c.rainSpacing, c.slagWidth, wallMin, wallMax));
                        else if (Phase2) SlagMarked?.Invoke(ForemanRules.SlagSpots(heroX, c.slagCount, c.slagSpacing, c.slagWidth, minX - c.bodyWidth * 0.5f, maxX + c.bodyWidth * 0.5f));
                        RecoverTime = c.slamRecover;
                        Enter(ForemanState.SlamRecover);
                    }
                    break;
                case ForemanState.ChargeTelegraph:
                    if (StateTime >= tel) { ChargeSpeedNow = 0f; Enter(ForemanState.Charge); }
                    break;
                case ForemanState.Charge:
                    TickCharge(dt, heroX);
                    break;
                case ForemanState.Burn:
                    if (StateTime >= c.burnStun)
                    {
                        climbFrom = X; climbTo = Mathf.Clamp(X, minX, maxX);
                        Facing = climbTo >= climbFrom ? 1 : -1;
                        Enter(ForemanState.BurnClimb);
                    }
                    break;
                case ForemanState.BurnClimb:
                {
                    float k = Mathf.Clamp01(StateTime / Mathf.Max(0.01f, c.burnClimb));
                    X = Mathf.Lerp(climbFrom, climbTo, k * k * (3f - 2f * k));
                    if (StateTime >= c.burnClimb)
                    {
                        X = climbTo; PlungeIndex = -1; BurnInPlace = false;
                        Enter(ForemanState.Walk);
                        nextAttack = c.attackGap * (Phase2 ? c.phase2GapMult : 1f);
                    }
                    break;
                }
                case ForemanState.ShoveTelegraph:
                    if (StateTime >= tel) { shoveFrom = X; Enter(ForemanState.Shove); }
                    break;
                case ForemanState.Shove:
                {
                    float k = Mathf.Clamp01(StateTime / Mathf.Max(0.01f, c.shoveActive));
                    X = Mathf.Clamp(shoveFrom + Facing * c.shoveLunge * Mathf.Sqrt(k), minX, maxX);
                    if (StateTime >= c.shoveActive) { RecoverTime = c.shoveRecover; Enter(ForemanState.ShoveRecover); }
                    break;
                }
                case ForemanState.SlamRecover:
                case ForemanState.ChargeRecover:
                case ForemanState.ShoveRecover:
                    if (StateTime >= RecoverTime)
                    {
                        Enter(ForemanState.Walk);
                        nextAttack = c.attackGap * (Phase2 ? c.phase2GapMult : 1f);
                    }
                    break;
            }
        }

        // The run: accelerates from chargeStartSpeed of top speed over chargeAccel s; brakes over the last chargeSkid m
        // (speed ∝ √distance left, as a constant braking) unless it ends in a crucible (he runs straight in). The stop is
        // re-planned every frame until he brakes, so a crucible that fills on the way still catches him.
        void TickCharge(float dt, float heroX)
        {
            if (!Skidding) ReplanCharge();
            float top = c.chargeSpeed;
            float v = top * Mathf.Lerp(Mathf.Clamp01(c.chargeStartSpeed), 1f, Mathf.Clamp01(StateTime / Mathf.Max(0.01f, c.chargeAccel)));
            float left = Mathf.Abs(ChargeEndX - X);
            if (PlungeIndex < 0 && left <= c.chargeSkid)
            {
                Skidding = true;
                v = Mathf.Min(v, Mathf.Max(1.2f, top * Mathf.Sqrt(left / Mathf.Max(0.01f, c.chargeSkid))));
            }
            ChargeSpeedNow = v;
            float step = v * dt;
            X = Mathf.MoveTowards(X, ChargeEndX, step);
            if (!Mathf.Approximately(X, ChargeEndX) && StateTime <= 4f) return;
            ChargeSpeedNow = 0f; Skidding = false;
            if (PlungeIndex >= 0)
            {
                Crucibles.Spend(PlungeIndex, Phase2);
                RecoverTime = c.burnStun;
                Enter(ForemanState.Burn);
                Burned?.Invoke(PlungeIndex);
                return;
            }
            if (Phase2 && !chained && !ChargeCrash && rng.NextDouble() < c.chargeChainChance)
            {
                chained = true;
                BeginCharge(heroX, c.chargeChainTelegraph);
                if (Mathf.Abs(ChargeEndX - X) >= c.chargeMinRun || PlungeIndex >= 0) return;
            }
            RecoverTime = ChargeCrash ? c.chargeCrashRecover : c.chargeRecover;
            Enter(ForemanState.ChargeRecover);
        }

        // Where a run from `from` toward `wanted` stops: at `wanted` (on his floor), at the lip of the first crucible on
        // the way (not full: he stops short), or in it (full: his feet land burnInset past the lip). Pure.
        void Plan(float from, float wanted, out float end, out int plunge, out bool atLip, out bool crash)
        {
            float half = c.bodyWidth * 0.5f;
            int dir = wanted >= from ? 1 : -1;
            plunge = -1; atLip = false;
            int i = Crucibles.FirstAlong(from, wanted, half, out float lip);
            if (i >= 0 && Crucibles.Full(i)) { plunge = i; end = lip + dir * (half + c.burnInset); crash = false; return; }
            if (i >= 0) { end = lip - dir * (half + 0.1f); atLip = true; }
            else end = wanted;
            end = Mathf.Clamp(end, minX, maxX);
            crash = !atLip && ForemanRules.ChargeCrashes(wanted, wallMin, wallMax, c.chargeWallMargin) && Mathf.Abs(end - wanted) < 0.05f;
        }

        void ReplanCharge()
        {
            if (State == ForemanState.Charge && PlungeIndex >= 0) return; // committed: a full crucible stays full until he is in it
            Plan(X, rawEnd, out float end, out int plunge, out bool lip, out bool crash);
            ChargeEndX = end; PlungeIndex = plunge; ChargeAtLip = lip; ChargeCrash = crash;
        }

        void BeginCharge(float heroX, float telegraph)
        {
            Skidding = false; ChargeSpeedNow = 0f;
            rawEnd = ForemanRules.ChargeEnd(X, heroX, c.chargeOvershoot, wallMin, wallMax, c.chargeWallMargin);
            ReplanCharge();
            if (Mathf.Abs(ChargeEndX - X) > 0.01f) Facing = ChargeEndX > X ? 1 : -1;
            Tel(telegraph);
            Enter(ForemanState.ChargeTelegraph);
        }

        void Face(float heroX) { if (Mathf.Abs(heroX - X) > 0.3f) Facing = heroX >= X ? 1 : -1; }

        // The hanging crucible's slag reached the floor: on him (his body under the pour) he burns where he stands, as in a
        // basin (burnStun, punches ×burnDamageMult); otherwise it lies burning on the floor.
        void Pour()
        {
            float half = c.bodyWidth * 0.5f;
            bool onHim = State is not (ForemanState.Burn or ForemanState.BurnClimb or ForemanState.Defeated or ForemanState.Dormant)
                && Hanging.Under(X - half, X + half);
            if (onHim)
            {
                Skidding = false; ChargeSpeedNow = 0f; PlungeIndex = -1; rain = false;
                BurnInPlace = true;
                RecoverTime = c.burnStun;
                Enter(ForemanState.Burn);
            }
            else Hanging.Spill();
            HangPoured?.Invoke(onHim);
        }

        ForemanAttack Choose(float heroX, bool heroOut = false)
        {
            if (Forced is ForemanAttack f) return f;
            var o = Options(heroX, heroOut);
            return o[rng.Next(o.Count)];
        }

        void Begin(ForemanAttack a, float heroX)
        {
            lastAttack = a; hasLast = true;
            Face(heroX);
            rain = a == ForemanAttack.Rain;
            if (a == ForemanAttack.Shove)
            {
                ShoveBlocked = false;
                Tel(c.shoveTelegraph);
                Enter(ForemanState.ShoveTelegraph);
            }
            else if (a == ForemanAttack.Slam || a == ForemanAttack.Rain)
            {
                ImpactX = X + Facing * c.slamReach;
                Tel(c.slamTelegraph);
                Enter(ForemanState.SlamTelegraph);
            }
            else
            {
                chained = false;
                BeginCharge(heroX, c.chargeTelegraph);
            }
        }
    }
}
