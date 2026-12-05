using System;
using System.Collections.Generic;
using UnityEngine;

// El Último Centinela, boss of Las Ruinas del gigante (room R9, gives MEMORIA_4): the last guardian construct of the
// giant's temple, a tall stone warden with a rune lens and a rune shield; the big ancient elder of the centinela 'd'.
// design/concepto.md "Decisión de combate (2026-12-02, tarde)": a light, responsive fight won by punching, every attack
// telegraphed (>= EnemyCatalog.MinTelegraph), 1 heart per hit (2 for the big attacks, economia-y-mejoras.md § 13.3), a clear punish window after every attack. Numbers:
// Assets/Nucleo/Data/centinela-jefe.json (docs/enemigos.md, "El Último Centinela"). Pure data and rules, no scene access
// (unit-tested in WardenLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Every gameplay number of El Último Centinela. Times in seconds, distances in metres, speeds in m/s.
    /// Defaults match the shipped JSON so a missing file still gives a playable fight.</summary>
    [Serializable]
    public sealed class WardenConfig
    {
        [Header("Health")]
        /// <summary>Health lost per punch that lands (of 100).</summary>
        public float punchDamage = 3f;
        /// <summary>Hearts every hit takes (the small hazards; the big attacks have their own below).</summary>
        public int damage = 1;
        /// <summary>Hearts the shield bash takes (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int bashHearts = 2;
        /// <summary>Hearts the leap takes (his body coming down and the landing) (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int leapHearts = 2;
        /// <summary>Health at or below which phase 2 starts (he wakes the rune pillars).</summary>
        public float phase2Health = 50f;
        /// <summary>Phase 2: telegraphs and gaps are multiplied by these (telegraphs never below the minimum).</summary>
        public float phase2TelegraphMult = 0.85f, phase2GapMult = 0.75f;
        /// <summary>After the last punch his runes go out one by one and he kneels; the purification plays this long after.</summary>
        public float defeatPurifyDelay = 3f;

        [Header("Body")]
        /// <summary>Height of the model (m) and the width of his body box.</summary>
        public float height = 4.4f, bodyWidth = 1.9f;

        [Header("Walk and the rune shield")]
        public float walkSpeed = 1.5f, keepDistance = 5f;
        /// <summary>Wait before the first attack and between attacks (after the punish window).</summary>
        public float firstAttackDelay = 1.5f, attackGap = 1.1f;
        /// <summary>While he walks he turns to the hero only after this long behind him (the window to punch his back).</summary>
        public float turnDelay = 0.6f;
        /// <summary>A punch from higher than this below his top counts as from above (lands through the shield).</summary>
        public float aboveMargin = 0.4f;

        [Header("Rune beam (the lens charges, a faint line shows the path; low: jump it, high: stay on the floor)")]
        public float beamTelegraph = 1.0f, beamTime = 0.45f, beamRecover = 1.05f;
        /// <summary>Bottom and thickness of the low beam (over the floor) and of the high beam (over a standing hero,
        /// 2.3 m: it catches a jump).</summary>
        public float beamLowBottom = 0.15f, beamHighBottom = 2.55f, beamThickness = 0.85f;
        /// <summary>The beam starts this far ahead of his feet (the lens) and runs to the wall.</summary>
        public float beamStart = 0.9f;
        /// <summary>The beam is open from this distance to the hero on.</summary>
        public float beamMinDistance = 3f;

        [Header("Shield bash (close: the rune gauntlet drawn back, then a lunge)")]
        public float bashTelegraph = 0.8f, bashTime = 0.22f, bashRecover = 1.0f;
        public float bashRange = 4.5f, bashReach = 2.2f, bashWidth = 2.4f, bashHeight = 2.8f, bashLunge = 1.2f;

        [Header("Leap (crouches, a rune circle marks where he lands; he lands with his back to where he came from)")]
        public float leapTelegraph = 1.0f, leapTime = 0.75f, leapHeight = 4f, leapRecover = 1.05f;
        public float leapMinDistance = 6f, leapLandWidth = 3f, leapLandHeight = 1.6f, leapWallMargin = 1.5f;

        [Header("Rune pillars (phase 2: he wakes stone pillars that pulse in sequence)")]
        public int pillarCount = 4;
        /// <summary>Time he spends waking them (shielded, no attacks), and how far from the walls the outer pillars stand.</summary>
        public float awakenTime = 1.6f, pillarMargin = 3.5f;
        /// <summary>Wait after the pillars rise before the first sequence, time between sequences, delay between one pillar
        /// and the next, warning of each pillar, how long its pulse hurts, and the box it hurts (width × height).</summary>
        public float pillarFirstDelay = 1.2f, pillarCycle = 6.5f, pillarStagger = 0.7f, pillarWarn = 0.9f, pillarPulseTime = 0.3f;
        public float pillarPulseWidth = 2.6f, pillarPulseHeight = 3.2f;

        [Header("Defeat: the runes go out one by one, he kneels and turns to a statue")]
        public float runeOutStep = 0.35f;

        /// <summary>Seed of his choices (the same fight every run).</summary>
        public int seed = 20261205;

        [Header("Sounds (Assets/Audio/Sfx clip names and volumes; tools/audio/synth/gen_jefes_sfx.py)")]
        /// <summary>A punch on the rune shield (front, or from below).</summary>
        public string shieldSound = "ultimo_shield";
        public float shieldVolume = 0.45f;
        /// <summary>Low beam telegraph (the lens charging, darker).</summary>
        public string beamLowTellSound = "tell_ultimo_beam_low";
        public float beamLowTellVolume = 0.8f;
        /// <summary>High beam telegraph (an octave up, brighter).</summary>
        public string beamHighTellSound = "tell_ultimo_beam_high";
        public float beamHighTellVolume = 0.8f;
        /// <summary>The beam firing.</summary>
        public string beamSound = "ultimo_beam";
        public float beamVolume = 0.8f;
        /// <summary>Shield bash telegraph.</summary>
        public string bashTellSound = "tell_ultimo_bash";
        public float bashTellVolume = 0.8f;
        /// <summary>The shield bash.</summary>
        public string bashSound = "ultimo_bash";
        public float bashVolume = 0.9f;
        /// <summary>Leap telegraph (servo whine).</summary>
        public string leapTellSound = "tell_ultimo_leap";
        public float leapTellVolume = 0.8f;
        /// <summary>The leap landing.</summary>
        public string landSound = "ultimo_land";
        public float landVolume = 1f;
        /// <summary>Phase 2: every rune lights.</summary>
        public string awakenSound = "ultimo_awaken";
        public float awakenVolume = 0.9f;
        /// <summary>Phase 2: the rune pillars rise.</summary>
        public string pillarsRiseSound = "ultimo_pillars_rise";
        public float pillarsRiseVolume = 0.8f;
        /// <summary>One pillar warning.</summary>
        public string pillarWarnSound = "ultimo_pillar_warn";
        public float pillarWarnVolume = 0.6f;
        /// <summary>One pillar pulsing.</summary>
        public string pillarPulseSound = "ultimo_pillar_pulse";
        public float pillarPulseVolume = 0.6f;
        /// <summary>Defeat: the rune power drains.</summary>
        public string defeatSound = "ultimo_defeat";
        public float defeatVolume = 0.8f;
        /// <summary>Defeat: one rune going out.</summary>
        public string runeOutSound = "ultimo_rune_out";
        public float runeOutVolume = 0.5f;
        /// <summary>Defeat: he kneels into a statue.</summary>
        public string kneelSound = "ultimo_kneel";
        public float kneelVolume = 0.8f;

        /// <summary>Every base telegraph, for checks.</summary>
        /// <summary>His answer to a hero glued to him: a chain of punches or too long at his feet → a short burst around
        /// his body (Gameplay/CrowdGuard.cs; Story: jefes-castigo).</summary>
        public CrowdGuardConfig crowd = new();
        /// <summary>The fight's rhythm: the waking of the pillars is invulnerable and each punish window gives at most
        /// a few punches (Gameplay/BossRhythm.cs; Story: jefes-ritmo).</summary>
        public BossRhythmConfig rhythm = new();

        public float[] Telegraphs => new[] { beamTelegraph, bashTelegraph, leapTelegraph, pillarWarn, crowd.telegraph };

        /// <summary>The telegraph actually used: phase 2 shortens it, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, bool phase2) =>
            Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * (phase2 ? phase2TelegraphMult : 1f));

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static WardenConfig FromJson(string json)
        {
            var c = new WardenConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>Geometry of the fight (pure).</summary>
    public static class WardenRules
    {
        /// <summary>The rune shield: a punch lands if he is open (recovering, waking pillars does not count), if it comes
        /// from behind (the hero punches the way he faces) or from above.</summary>
        public static bool Takes(int facing, int punchFacing, bool open, bool fromAbove) => open || fromAbove || punchFacing == facing;

        /// <summary>The pillars: <paramref name="count"/> spread evenly between the walls, <paramref name="margin"/> in.</summary>
        public static float[] PillarXs(float minX, float maxX, int count, float margin)
        {
            count = Mathf.Max(0, count);
            var xs = new float[count];
            float lo = minX + margin, hi = Mathf.Max(lo, maxX - margin);
            for (int i = 0; i < count; i++) xs[i] = count == 1 ? (lo + hi) * 0.5f : Mathf.Lerp(lo, hi, i / (count - 1f));
            return xs;
        }

        /// <summary>Where the leap lands: on the hero, kept <paramref name="margin"/> + half his body from the walls.</summary>
        public static float LeapTarget(float heroX, float minX, float maxX, float halfBody, float margin) =>
            Mathf.Clamp(heroX, minX + halfBody + margin, Mathf.Max(minX + halfBody + margin, maxX - halfBody - margin));

        /// <summary>Height of the leap arc <paramref name="k"/> ∈ [0, 1] of the way, peak <paramref name="height"/>.</summary>
        public static float LeapArc(float k, float height) => 4f * height * Mathf.Clamp01(k) * (1f - Mathf.Clamp01(k));

        /// <summary>The beam's box: from <paramref name="x0"/> toward <paramref name="dir"/> to the wall at
        /// <paramref name="wallX"/>, bottom <paramref name="bottom"/> over the floor, <paramref name="thickness"/> tall.</summary>
        public static Rect BeamRect(float x0, int dir, float wallX, float floorY, float bottom, float thickness)
        {
            float a = x0, b = wallX;
            if (dir < 0) { a = wallX; b = x0; }
            return new Rect(a, floorY + bottom, Mathf.Max(0f, b - a), thickness);
        }

        /// <summary>True if the box centred on x (bottom at <paramref name="bottom"/>, size w × h) touches the hero's box.</summary>
        public static bool Touches(float x, float bottom, float w, float h, Rect hero) =>
            new Rect(x - w * 0.5f, bottom, w, h).Overlaps(hero);
    }

    /// <summary>His states.</summary>
    public enum WardenState
    {
        Dormant, Walk, BeamTelegraph, Beam, BeamRecover, BashTelegraph, Bash, BashRecover,
        LeapTelegraph, Leap, LeapRecover, Awaken, Defeated
    }

    /// <summary>His attacks (the two beams are separate so a capture can force either).</summary>
    public enum WardenAttack { BeamLow, BeamHigh, Bash, Leap }

    /// <summary>
    /// El Último Centinela's mind (no scene access). Transitions (explicit):
    /// <code>
    /// Dormant        → Walk           (Engage)
    /// Walk           → Awaken         (phase 2 reached and pillars not yet awake; PillarsRise)
    /// Walk           → BeamTelegraph  (timer out; hero ≥ beamMinDistance)   | BashTelegraph (hero ≤ bashRange)
    ///                                 | LeapTelegraph (hero ≥ leapMinDistance)  (random among the open ones, never the
    ///                                   same twice in a row)
    /// BeamTelegraph  → Beam → BeamRecover      BashTelegraph → Bash → BashRecover      LeapTelegraph → Leap → LeapRecover (Landed)
    /// *Recover       → Awaken         (phase 2 reached in the window: the window ends there)
    /// *Recover       → Walk           (the punch that spends the window: Recomposed; rhythm.windowHits; the window runs
    ///                                   from the recover through the walk, composed until the next telegraph)
    /// *Recover / Awaken → Walk        (time over; the punish windows are the three recovers)
    /// any            → Defeated       (health 0; final)
    /// </code>
    /// Phase 2 pillars run beside the states: after <c>pillarFirstDelay</c> and then every <c>pillarCycle</c>, each pillar
    /// in turn warns (PillarWarn) and pulses (PillarPulse) <c>pillarStagger</c> after the previous one; the order alternates.
    /// </summary>
    public sealed class WardenBrain
    {
        readonly WardenConfig c;
        readonly float minX, maxX, wallMin, wallMax;
        readonly System.Random rng;
        float nextAttack, tel, behindT, pillarT;
        readonly PunishWindow window;
        WardenAttack lastAttack;
        bool hasLast, pillarsReverse;
        readonly List<(float at, int i, bool pulse)> pillarQueue = new();

        /// <summary>Feet x.</summary>
        public float X { get; private set; }
        /// <summary>Feet height over the floor (the leap).</summary>
        public float Y { get; private set; }
        /// <summary>+1 facing right, -1 left.</summary>
        public int Facing { get; private set; } = -1;
        /// <summary>Current state.</summary>
        public WardenState State { get; private set; } = WardenState.Dormant;
        /// <summary>Seconds in the current state.</summary>
        public float StateTime { get; private set; }
        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True in phase 2.</summary>
        public bool Phase2 => Health <= c.phase2Health;
        /// <summary>True once the pillars are awake.</summary>
        public bool PillarsAwake { get; private set; }
        /// <summary>The pillars' x (empty until they wake).</summary>
        public float[] PillarXs { get; private set; } = Array.Empty<float>();
        /// <summary>Length of the current telegraph (s).</summary>
        public float TelegraphTime => tel;
        /// <summary>Progress of the current telegraph in [0, 1] (0 outside one).</summary>
        public float TelegraphProgress => IsTelegraph ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, tel)) : 0f;
        /// <summary>True while an attack is being announced.</summary>
        public bool IsTelegraph => State is WardenState.BeamTelegraph or WardenState.BashTelegraph or WardenState.LeapTelegraph;
        /// <summary>True while an attack hurts.</summary>
        public bool IsActive => State is WardenState.Beam or WardenState.Bash or WardenState.Leap;
        /// <summary>True in a punish window (the shield is down: every punch lands).</summary>
        public bool IsRecovering => State is WardenState.BeamRecover or WardenState.BashRecover or WardenState.LeapRecover;
        /// <summary>True while he changes phase (waking the pillars): punches clang off (rhythm.shiftBraced).</summary>
        public bool IsShifting => State == WardenState.Awaken;
        /// <summary>Punches landed in the current punish window.</summary>
        public int WindowHits => window.Hits;
        /// <summary>Length of the current recover (s).</summary>
        public float RecoverTime { get; private set; }
        /// <summary>The beam of the current attack is the high one.</summary>
        public bool BeamHigh { get; private set; }
        /// <summary>Where the leap started and where it lands.</summary>
        public float LeapFromX { get; private set; }
        /// <summary>See <see cref="LeapFromX"/>.</summary>
        public float LeapToX { get; private set; }
        /// <summary>Forces every attack to be this one (captures).</summary>
        public WardenAttack? Forced;

        /// <summary>Phase 2 begins: the pillars rise at these x.</summary>
        public event Action<float[]> PillarsRise;
        /// <summary>Pillar i starts its warning.</summary>
        public event Action<int> PillarWarn;
        /// <summary>Pillar i pulses (hurts for pillarPulseTime).</summary>
        public event Action<int> PillarPulse;
        /// <summary>The leap landed at x.</summary>
        public event Action<float> Landed;
        /// <summary>The punch that spent a punish window: he pulls himself together and walks again.</summary>
        public event Action Recomposed;

        /// <summary>A brain standing at <paramref name="x"/> in the arena [<paramref name="arenaMin"/>, <paramref name="arenaMax"/>]
        /// (wall faces or the edges of his floor; his feet keep half his body width inside).</summary>
        public WardenBrain(WardenConfig config, float arenaMin, float arenaMax, float x)
        {
            c = config ?? new WardenConfig(); rng = new System.Random(c.seed);
            window = new PunishWindow(c.rhythm);
            wallMin = arenaMin; wallMax = Mathf.Max(arenaMin, arenaMax);
            float half = c.bodyWidth * 0.5f;
            minX = arenaMin + half; maxX = Mathf.Max(minX, arenaMax - half);
            X = Mathf.Clamp(x, minX, maxX); nextAttack = c.firstAttackDelay;
            wallMinBeam = wallMin; wallMaxBeam = wallMax;
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == WardenState.Dormant) Enter(WardenState.Walk); }

        /// <summary>Starts the fight at <paramref name="health"/> (captures of phase 2).</summary>
        public void SetHealth(float health) { if (State != WardenState.Defeated) Health = Mathf.Clamp(health, 0.01f, 100f); }

        /// <summary>True if a punch thrown facing <paramref name="punchFacing"/> lands (the shield blocks the front);
        /// <paramref name="fromAbove"/> when the hero's fist is over his top.</summary>
        public bool Takes(int punchFacing, bool fromAbove) =>
            State != WardenState.Defeated && !Deflects && WardenRules.Takes(Facing, punchFacing, IsRecovering, fromAbove);

        /// <summary>True while every punch clangs off (the phase transition).</summary>
        public bool Deflects => BossRhythm.Deflects(IsShifting, InOpening, window.Spent, c.rhythm);
        /// <summary>True between two attacks (recovering or walking): the punches of this stretch fill one window.</summary>
        public bool InOpening => IsRecovering || State == WardenState.Walk;

        /// <summary>A punch that landed: health goes down by <paramref name="amount"/>; returns true if that beat him.</summary>
        public bool Hit(float amount)
        {
            if (State == WardenState.Defeated || Deflects) return false;
            bool inWindow = InOpening;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
            if (Health > 0f)
            {
                if (inWindow && Phase2 && !PillarsAwake) Awaken();           // the phase changes now, not after the window
                else if (inWindow && window.Note()) { if (IsRecovering) ToWalk(); Recomposed?.Invoke(); }
                return false;
            }
            Y = 0f;
            Enter(WardenState.Defeated);
            pillarQueue.Clear();
            return true;
        }

        void Enter(WardenState s) { State = s; StateTime = 0f; }

        float Tel(float b) => tel = c.Telegraph(b, Phase2);

        /// <summary>The attacks open with the hero's feet at <paramref name="heroX"/>; never the same twice in a row when
        /// more than one is open.</summary>
        public List<WardenAttack> Options(float heroX)
        {
            float d = Mathf.Abs(heroX - X);
            var o = new List<WardenAttack>();
            if (d <= c.bashRange) o.Add(WardenAttack.Bash);
            if (d >= c.beamMinDistance) { o.Add(WardenAttack.BeamLow); o.Add(WardenAttack.BeamHigh); }
            if (d >= c.leapMinDistance) o.Add(WardenAttack.Leap);
            if (o.Count == 0) o.Add(WardenAttack.Bash);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        /// <summary>Advances the mind by <paramref name="dt"/>; <paramref name="heroX"/> is the hero's feet x.</summary>
        public void Tick(float dt, float heroX)
        {
            StateTime += dt;
            if (State is WardenState.Dormant or WardenState.Defeated) return;
            TickPillars(dt);
            switch (State)
            {
                case WardenState.Walk:
                {
                    if (Phase2 && !PillarsAwake) { Awaken(); break; }
                    // slow to turn: the hero behind him has turnDelay to punch his back
                    int want = heroX >= X ? 1 : -1;
                    if (Mathf.Abs(heroX - X) > 0.3f && want != Facing) { behindT += dt; if (behindT >= c.turnDelay) { Facing = want; behindT = 0f; } }
                    else behindT = 0f;
                    float d = Mathf.Abs(heroX - X);
                    if (want == Facing && d > c.keepDistance + 0.3f) X = Mathf.Clamp(X + Facing * c.walkSpeed * dt, minX, maxX);
                    nextAttack -= dt;
                    if (nextAttack <= 0f) Begin(Choose(heroX), heroX);
                    break;
                }
                case WardenState.Awaken:
                    if (StateTime >= c.awakenTime) ToWalk();
                    break;
                case WardenState.BeamTelegraph: if (StateTime >= tel) Enter(WardenState.Beam); break;
                case WardenState.Beam: if (StateTime >= c.beamTime) Recover(WardenState.BeamRecover, c.beamRecover); break;
                case WardenState.BashTelegraph: if (StateTime >= tel) Enter(WardenState.Bash); break;
                case WardenState.Bash:
                {
                    float k0 = Mathf.Clamp01((StateTime - dt) / Mathf.Max(0.01f, c.bashTime)), k1 = Mathf.Clamp01(StateTime / Mathf.Max(0.01f, c.bashTime));
                    X = Mathf.Clamp(X + Facing * c.bashLunge * (k1 - k0), minX, maxX);
                    if (StateTime >= c.bashTime) Recover(WardenState.BashRecover, c.bashRecover);
                    break;
                }
                case WardenState.LeapTelegraph: if (StateTime >= tel) Enter(WardenState.Leap); break;
                case WardenState.Leap:
                {
                    float k = Mathf.Clamp01(StateTime / Mathf.Max(0.01f, c.leapTime));
                    X = Mathf.Lerp(LeapFromX, LeapToX, k);
                    Y = WardenRules.LeapArc(k, c.leapHeight);
                    if (k >= 1f) { Y = 0f; Landed?.Invoke(X); Recover(WardenState.LeapRecover, c.leapRecover); }
                    break;
                }
                case WardenState.BeamRecover:
                case WardenState.BashRecover:
                case WardenState.LeapRecover:
                    if (Phase2 && !PillarsAwake) Awaken();
                    else if (StateTime >= RecoverTime) ToWalk();
                    break;
            }
        }

        void Recover(WardenState s, float time) { RecoverTime = time; window.Open(); Enter(s); }

        void ToWalk()
        {
            Enter(WardenState.Walk);
            nextAttack = c.attackGap * (Phase2 ? c.phase2GapMult : 1f);
        }

        void Awaken()
        {
            PillarsAwake = true;
            window.Open();
            PillarXs = WardenRules.PillarXs(wallMin, wallMax, c.pillarCount, c.pillarMargin);
            pillarT = -(c.awakenTime + c.pillarFirstDelay);
            Enter(WardenState.Awaken);
            PillarsRise?.Invoke(PillarXs);
        }

        // The pillar sequences: queued one cycle at a time.
        void TickPillars(float dt)
        {
            if (!PillarsAwake || PillarXs.Length == 0) return;
            pillarT += dt;
            if (pillarT >= 0f && pillarQueue.Count == 0)
            {
                float warn = c.Telegraph(c.pillarWarn, true);
                for (int k = 0; k < PillarXs.Length; k++)
                {
                    int i = pillarsReverse ? PillarXs.Length - 1 - k : k;
                    pillarQueue.Add((k * c.pillarStagger, i, false));        // seconds from now
                    pillarQueue.Add((k * c.pillarStagger + warn, i, true));
                }
                pillarsReverse = !pillarsReverse;
                pillarT -= Mathf.Max(c.pillarCycle, (PillarXs.Length - 1) * c.pillarStagger + warn + c.pillarPulseTime + 0.5f);
            }
            for (int q = 0; q < pillarQueue.Count; q++)
            {
                var e = pillarQueue[q];
                float left = e.at - dt; // count down
                pillarQueue[q] = (left, e.i, e.pulse);
                if (left > 0f) continue;
                if (e.pulse) PillarPulse?.Invoke(e.i); else PillarWarn?.Invoke(e.i);
                pillarQueue.RemoveAt(q); q--;
            }
        }

        WardenAttack Choose(float heroX)
        {
            if (Forced is WardenAttack f) return f;
            var o = Options(heroX);
            return o[rng.Next(o.Count)];
        }

        void Begin(WardenAttack a, float heroX)
        {
            lastAttack = a; hasLast = true;
            if (Mathf.Abs(heroX - X) > 0.3f) Facing = heroX >= X ? 1 : -1;
            behindT = 0f;
            switch (a)
            {
                case WardenAttack.BeamLow:
                case WardenAttack.BeamHigh:
                    BeamHigh = a == WardenAttack.BeamHigh;
                    Tel(c.beamTelegraph); Enter(WardenState.BeamTelegraph);
                    break;
                case WardenAttack.Bash:
                    Tel(c.bashTelegraph); Enter(WardenState.BashTelegraph);
                    break;
                default:
                    LeapFromX = X;
                    LeapToX = WardenRules.LeapTarget(heroX, wallMin, wallMax, c.bodyWidth * 0.5f, c.leapWallMargin);
                    if (Mathf.Abs(LeapToX - X) > 0.1f) Facing = LeapToX > X ? 1 : -1;
                    Tel(c.leapTelegraph); Enter(WardenState.LeapTelegraph);
                    break;
            }
        }

        /// <summary>The beam's box in room metres (floor at <paramref name="floorY"/>).</summary>
        public Rect BeamRect(float floorY) => WardenRules.BeamRect(X + Facing * c.beamStart, Facing, Facing > 0 ? wallMaxBeam : wallMinBeam,
            floorY, BeamHigh ? c.beamHighBottom : c.beamLowBottom, c.beamThickness);

        float wallMinBeam, wallMaxBeam;

        /// <summary>Sets the walls the beam runs to (the room's, beyond his floor; defaults to the arena).</summary>
        public void SetBeamWalls(float lo, float hi) { wallMinBeam = lo; wallMaxBeam = hi; }
    }
}
