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
        public float punchDamage = 2.8f;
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
        public float walkSpeed = 1.8f, keepDistance = 4.5f;
        /// <summary>Wait before the first attack and between attacks (after the punish window).</summary>
        public float firstAttackDelay = 1.4f, attackGap = 1.0f;
        /// <summary>The slam is open within this distance of the hero; the charge from this distance on.</summary>
        public float slamRange = 6.5f, chargeMinDistance = 5f;

        [Header("Slam (both fists overhead, the slag hammer glowing; down onto the floor; shockwaves both ways)")]
        public float slamTelegraph = 0.9f, slamFall = 0.18f, slamRecover = 1.4f;
        /// <summary>Where the hammer lands, ahead of his feet, and the box it hurts there (width, height).</summary>
        public float slamReach = 2.4f, slamWidth = 2.6f, slamHeight = 2.4f;
        /// <summary>Shockwaves along the floor from the impact: speed, height (jump it), width, how far they run.</summary>
        public float shockSpeed = 9f, shockHeight = 0.7f, shockWidth = 0.9f, shockRange = 16f;

        [Header("Charge (scrapes his feet, embers; runs shoulder-down across the room)")]
        public float chargeTelegraph = 1.0f, chargeSpeed = 11f, chargeOvershoot = 5f, chargeWallMargin = 1.6f;
        /// <summary>Height of his hurt box while he runs shoulder-down (the hero jumps over it; jump ≈ 2.3 m).</summary>
        public float chargeHurtHeight = 1.7f;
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
        public float shoveTelegraph = 0.8f, shoveActive = 0.22f, shoveRecover = 0.8f, shoveBlockedRecover = 1.9f;
        /// <summary>How far he lunges with the shoulder, the push box ahead of his body (width, height) and the throw it gives
        /// a golem that is not planted (m/s across, m/s up). No hearts: the crucible does the harm.</summary>
        public float shoveLunge = 1.2f, shoveReach = 2.0f, shoveHeight = 2.4f, shoveSpeed = 12f, shoveLift = 3.5f;
        /// <summary>Below this stick tilt a grounded golem counts as planted (standing his ground).</summary>
        public float plantedDeadZone = 0.2f;
        /// <summary>Sounds of the shove: telegraph, push, bounce off a planted golem.</summary>
        public string shoveTellSound = "capataz_scrape", shoveSound = "ram", shoveBlockedSound = "wall_break";
        /// <summary>Volumes of the shove sounds, in the same order.</summary>
        public float shoveTellVolume = 0.7f, shoveVolume = 0.8f, shoveBlockedVolume = 0.7f;

        [Header("Crucibles (salas-repetitivas.md P10: two basins in F6's floor fill with molten slag and empty at a fixed rhythm)")]
        /// <summary>Length of one cycle (s); of it, the last <see cref="crucibleWarn"/> + <see cref="crucibleBurn"/> s are the
        /// warning (bubbling, rising glow) and the burn. The second crucible runs <see cref="crucibleOffset"/> of a cycle
        /// later (0.5: they alternate).</summary>
        public float crucibleCycle = 7f, crucibleWarn = 1.2f, crucibleBurn = 2.6f, crucibleOffset = 0.5f;
        /// <summary>Hearts the molten slag takes, and how high over the basin's floor it burns (m).</summary>
        public int crucibleHearts = 1;
        public float crucibleHeat = 1.4f;
        /// <summary>Sounds: the bubbling (warning) and the slag pouring in (burn).</summary>
        public string crucibleWarnSound = "lava_bubble_1", crucibleBurnSound = "lava_bubble_3";
        public float crucibleWarnVolume = 0.5f, crucibleBurnVolume = 0.6f;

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
        public float[] Telegraphs => new[] { slamTelegraph, chargeTelegraph, slagWarn, shoveTelegraph, crucibleWarn, crowd.telegraph };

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

        /// <summary>True if the box centred on x (bottom at <paramref name="bottom"/>, size w × h) touches the hero's box.</summary>
        public static bool Touches(float x, float bottom, float w, float h, Rect hero) =>
            new Rect(x - w * 0.5f, bottom, w, h).Overlaps(hero);

        /// <summary>A golem standing his ground: on the floor and not walking (the stick under the dead zone). The shove
        /// does not move him (salas-repetitivas.md P10: "the golem's weight is the answer").</summary>
        public static bool Planted(bool grounded, float move, float deadZone) => grounded && Mathf.Abs(move) < deadZone;

        /// <summary>State of crucible <paramref name="index"/> (0, 1) <paramref name="t"/> s into the fight: each cycle is
        /// cold, then <c>crucibleWarn</c> s of warning, then <c>crucibleBurn</c> s burning; crucible 1 starts
        /// <c>crucibleOffset</c> of a cycle later (cold until then). Before the fight (t &lt; 0) they are cold.</summary>
        public static CrucibleState Crucible(float t, int index, ForemanConfig c)
        {
            if (t < 0f || c.crucibleCycle <= 0f) return CrucibleState.Cold;
            float local = CycleTime(t, index, c);
            float burnFrom = c.crucibleCycle - Mathf.Max(0f, c.crucibleBurn);
            float warnFrom = burnFrom - Mathf.Max(0f, c.crucibleWarn);
            return local >= burnFrom ? CrucibleState.Burning : local >= warnFrom ? CrucibleState.Warn : CrucibleState.Cold;
        }

        /// <summary>How full of molten slag crucible <paramref name="index"/> is, in [0, 1]: rises through the warning, full
        /// while it burns, empty while cold (for its look).</summary>
        public static float CrucibleFill(float t, int index, ForemanConfig c)
        {
            if (t < 0f || c.crucibleCycle <= 0f) return 0f;
            float local = CycleTime(t, index, c);
            float burnFrom = c.crucibleCycle - Mathf.Max(0f, c.crucibleBurn), warnFrom = burnFrom - Mathf.Max(0f, c.crucibleWarn);
            if (local >= burnFrom) return 1f;
            if (local >= warnFrom) return Mathf.Clamp01((local - warnFrom) / Mathf.Max(0.01f, c.crucibleWarn));
            return 0f;
        }

        // Seconds into crucible index's own cycle; it starts index × crucibleOffset of a cycle after the fight (cold until
        // then, so neither is burning when the fight begins).
        static float CycleTime(float t, int index, ForemanConfig c)
        {
            float k = t / c.crucibleCycle - index * c.crucibleOffset;
            if (k < 0f) return 0f;
            return (k - Mathf.Floor(k)) * c.crucibleCycle;
        }
    }

    /// <summary>A crucible of F6: cold (walkable), warning (bubbling, it fills) or burning (molten slag: it hurts).</summary>
    public enum CrucibleState { Cold, Warn, Burning }

    /// <summary>His states.</summary>
    public enum ForemanState { Dormant, Walk, SlamTelegraph, SlamFall, SlamRecover, ChargeTelegraph, Charge, ChargeRecover, ShoveTelegraph, Shove, ShoveRecover, Defeated }

    /// <summary>His attacks.</summary>
    public enum ForemanAttack { Slam, Charge, Shove }

    /// <summary>
    /// El Capataz's mind (no scene access): where he stands and what he does. Transitions (explicit):
    /// <code>
    /// Dormant         → Walk            (Engage)
    /// Walk            → SlamTelegraph   (timer out, hero within slamRange)   | ChargeTelegraph (timer out, hero ≥ chargeMinDistance)
    ///                                     (both open: random, never the same twice in a row)
    /// SlamTelegraph   → SlamFall        (telegraph over)   SlamFall  → SlamRecover   (fall over: Slammed, phase 2 also SlagMarked)
    /// ChargeTelegraph → Charge          (telegraph over)   Charge    → ChargeRecover (reached ChargeEndX or chargeMaxTime)
    ///                                     | ShoveTelegraph (timer out, hero within shoveRange)
    /// ShoveTelegraph  → Shove           (telegraph over)   Shove     → ShoveRecover  (shoveActive over; longer if BlockShove)
    /// SlamRecover / ChargeRecover / ShoveRecover → Walk (recover over; the punish window)
    /// any             → Defeated        (health 0; final)
    /// </code>
    /// </summary>
    public sealed class ForemanBrain
    {
        readonly ForemanConfig c;
        readonly float minX, maxX;
        readonly System.Random rng;
        float nextAttack, tel, shoveFrom;
        ForemanAttack lastAttack;
        bool hasLast;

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
        /// <summary>True in the punish window after an attack.</summary>
        public bool IsRecovering => State is ForemanState.SlamRecover or ForemanState.ChargeRecover or ForemanState.ShoveRecover;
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
        /// <summary>Forces every attack to be this one (captures).</summary>
        public ForemanAttack? Forced;

        /// <summary>The hammer hit the floor at x, facing (shockwaves leave both ways).</summary>
        public event Action<float> Slammed;
        /// <summary>Phase 2: slag will fall on these spots (marked now, falling after the warning).</summary>
        public event Action<float[]> SlagMarked;

        /// <summary>A brain standing at <paramref name="x"/> in the arena [<paramref name="arenaMin"/>, <paramref name="arenaMax"/>]
        /// (wall faces; his feet keep half his body width inside).</summary>
        public ForemanBrain(ForemanConfig config, float arenaMin, float arenaMax, float x)
        {
            c = config ?? new ForemanConfig(); rng = new System.Random(c.seed);
            float half = c.bodyWidth * 0.5f;
            minX = arenaMin + half; maxX = Mathf.Max(minX, arenaMax - half);
            X = Mathf.Clamp(x, minX, maxX); nextAttack = c.firstAttackDelay;
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == ForemanState.Dormant) Enter(ForemanState.Walk); }

        /// <summary>Starts the fight at <paramref name="health"/> (captures of phase 2).</summary>
        public void SetHealth(float health) { if (State != ForemanState.Defeated) Health = Mathf.Clamp(health, 0.01f, 100f); }

        /// <summary>A punch: health goes down by <paramref name="amount"/>; returns true if that beat him.</summary>
        public bool Hit(float amount)
        {
            if (State == ForemanState.Defeated) return false;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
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
        /// both are open.</summary>
        public List<ForemanAttack> Options(float heroX)
        {
            float d = Mathf.Abs(heroX - X);
            var o = new List<ForemanAttack>();
            if (d <= c.slamRange) o.Add(ForemanAttack.Slam);
            if (d >= c.chargeMinDistance) o.Add(ForemanAttack.Charge);
            if (d <= c.shoveRange) o.Add(ForemanAttack.Shove);
            if (o.Count == 0) o.Add(ForemanAttack.Slam);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        /// <summary>Advances the mind by <paramref name="dt"/>; <paramref name="heroX"/> is the hero's feet x.</summary>
        public void Tick(float dt, float heroX)
        {
            StateTime += dt;
            switch (State)
            {
                case ForemanState.Walk:
                {
                    Face(heroX);
                    float d = Mathf.Abs(heroX - X);
                    if (d > c.keepDistance + 0.3f) X = Mathf.Clamp(X + Facing * c.walkSpeed * dt, minX, maxX);
                    nextAttack -= dt;
                    if (nextAttack <= 0f) Begin(Choose(heroX), heroX);
                    break;
                }
                case ForemanState.SlamTelegraph:
                    if (StateTime >= tel) Enter(ForemanState.SlamFall);
                    break;
                case ForemanState.SlamFall:
                    if (StateTime >= c.slamFall)
                    {
                        Slammed?.Invoke(ImpactX);
                        if (Phase2) SlagMarked?.Invoke(ForemanRules.SlagSpots(heroX, c.slagCount, c.slagSpacing, c.slagWidth, minX - c.bodyWidth * 0.5f, maxX + c.bodyWidth * 0.5f));
                        RecoverTime = c.slamRecover;
                        Enter(ForemanState.SlamRecover);
                    }
                    break;
                case ForemanState.ChargeTelegraph:
                    if (StateTime >= tel) Enter(ForemanState.Charge);
                    break;
                case ForemanState.Charge:
                {
                    float step = c.chargeSpeed * dt;
                    X = Mathf.Abs(ChargeEndX - X) <= step ? ChargeEndX : X + Facing * step;
                    if (Mathf.Approximately(X, ChargeEndX) || StateTime > 4f)
                    {
                        RecoverTime = ChargeCrash ? c.chargeCrashRecover : c.chargeRecover;
                        Enter(ForemanState.ChargeRecover);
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

        void Face(float heroX) { if (Mathf.Abs(heroX - X) > 0.3f) Facing = heroX >= X ? 1 : -1; }

        ForemanAttack Choose(float heroX)
        {
            if (Forced is ForemanAttack f) return f;
            var o = Options(heroX);
            return o[rng.Next(o.Count)];
        }

        void Begin(ForemanAttack a, float heroX)
        {
            lastAttack = a; hasLast = true;
            Face(heroX);
            if (a == ForemanAttack.Shove)
            {
                ShoveBlocked = false;
                Tel(c.shoveTelegraph);
                Enter(ForemanState.ShoveTelegraph);
            }
            else if (a == ForemanAttack.Slam)
            {
                ImpactX = X + Facing * c.slamReach;
                Tel(c.slamTelegraph);
                Enter(ForemanState.SlamTelegraph);
            }
            else
            {
                float wallMin = minX - c.bodyWidth * 0.5f, wallMax = maxX + c.bodyWidth * 0.5f;
                ChargeEndX = ForemanRules.ChargeEnd(X, heroX, c.chargeOvershoot, wallMin, wallMax, c.chargeWallMargin);
                ChargeCrash = ForemanRules.ChargeCrashes(ChargeEndX, wallMin, wallMax, c.chargeWallMargin);
                if (Mathf.Abs(ChargeEndX - X) > 0.1f) Facing = ChargeEndX > X ? 1 : -1;
                Tel(c.chargeTelegraph);
                Enter(ForemanState.ChargeTelegraph);
            }
        }
    }
}
