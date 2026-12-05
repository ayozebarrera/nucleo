using System;
using System.Collections.Generic;
using UnityEngine;

// El Ahogado, boss of Aguas muertas (room M3, gives LANZAR): something that drowned long ago in the giant's flooded halls
// and was taken by the corruption; it lives in the drowned pit under the arena's grate. design/concepto.md "Decisión de
// combate (2026-12-02, tarde)": a light, responsive fight won by punching, no purifying mid-fight, every attack
// telegraphed (>= EnemyCatalog.MinTelegraph), 1 heart per hit (2 for the big attacks, economia-y-mejoras.md § 13.3), a clear punish window after every attack. Numbers:
// Assets/Nucleo/Data/ahogado.json (docs/enemigos.md, "El Ahogado"). Pure data and rules, no scene access (unit-tested in
// DrownedLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Every gameplay number of El Ahogado. Times in seconds, distances in metres, speeds in m/s. Defaults match
    /// the shipped JSON so a missing file still gives a playable fight.</summary>
    [Serializable]
    public sealed class DrownedConfig
    {
        [Header("Health")]
        /// <summary>Health lost per punch (of 100).</summary>
        public float punchDamage = 2.6f;
        /// <summary>Hearts every hit takes (the small hazards; the big attacks have their own below).</summary>
        public int damage = 1;
        /// <summary>Hearts the rise takes (bursting up out of the grate under the hero) (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2; 0 = <see cref="damage"/>).</summary>
        public int riseHearts = 2;
        /// <summary>Health at or below which phase 2 starts (the pit overflows: its rise throws puddles, it spits more).</summary>
        public float phase2Health = 50f;
        /// <summary>Phase 2: telegraphs and gaps are multiplied by these (telegraphs never below the minimum).</summary>
        public float phase2TelegraphMult = 0.85f, phase2GapMult = 0.7f;
        /// <summary>Phase 2 begins with the pit overflowing: it rears up roaring this long, every punch clanging off
        /// (Story: jefes-ritmo).</summary>
        public float phaseShiftTime = 1.4f;
        /// <summary>After the last punch it sinks; the purification plays this long after.</summary>
        public float defeatPurifyDelay = 2.6f;
        /// <summary>Once beaten it settles this deep into the grate (fraction of its height) and rests there, half out of
        /// the water where its body still reads (the same depth when the room is loaded after the fight).</summary>
        public float defeatSink = 0.06f;

        [Header("Body")]
        /// <summary>Height of the model (m) and the width of its body box.</summary>
        public float height = 3.6f, bodyWidth = 2.4f;

        [Header("Wade (between attacks it drags itself toward the hero)")]
        public float walkSpeed = 1.6f, keepDistance = 4f;
        public float firstAttackDelay = 1.2f, attackGap = 1.0f;
        /// <summary>The spit opens from this distance to the hero (the rise and the sweep are always open).</summary>
        public float spitMinDistance = 4f;

        [Header("Rise (sinks into the pit, bubbles where it will come up under the hero, bursts up through the grate)")]
        public float sinkTime = 0.55f, riseTelegraph = 1.0f, riseTime = 0.22f, riseRecover = 1.3f;
        /// <summary>The box it hurts as it bursts up (width, height).</summary>
        public float riseWidth = 2.4f, riseHeight = 3.2f;

        [Header("Sweep (a drowned tentacle lashes along the floor from the far wall toward it: jump the front)")]
        public float sweepTelegraph = 1.0f, sweepSpeed = 11f, sweepHeight = 1.1f, sweepWidth = 1.0f, sweepWallMargin = 1.2f;
        /// <summary>How long the tentacles stay up behind the front, and the punish window after.</summary>
        public float sweepLinger = 0.35f, sweepRecover = 1.05f;

        [Header("Spit (the throat swells pale green; globs of drowned water in an arc; they leave slowing puddles)")]
        public float spitTelegraph = 0.9f, spitTime = 0.3f, spitRecover = 1.0f;
        public int spitCount = 2, spitCountPhase2 = 3;
        /// <summary>Distance between glob landing spots, flight time, arc height over the higher end, glob radius.</summary>
        public float spitSpacing = 3.2f, spitFlight = 0.85f, spitArc = 2.2f, globRadius = 0.45f;

        [Header("Puddles (drowned water on the floor: they slow, never hurt)")]
        /// <summary>Width, life (s, phase 2 longer), the hero's run speed inside (multiplier).</summary>
        public float puddleWidth = 2.2f, puddleTime = 4f, puddleTimePhase2 = 5.5f, puddleSlow = 0.6f;
        /// <summary>Phase 2: its rise throws a puddle this far to each side.</summary>
        public float risePuddleSpread = 3f;

        [Header("Defeat light: the drowned green clears to a calm, cleaner water light")]
        public string calmColor = "cfe8e0", calmShadow = "16262a", calmRim = "d8f0e8";
        public float calmColorK = 0.5f, calmShadowK = 0.4f, calmRimK = 0.4f, calmExposure = 1.05f, calmContrast = 1.08f, calmFade = 3f;

        /// <summary>Seed of its choices (the same fight every run).</summary>
        public int seed = 20261205;

        [Header("Sounds (Assets/Audio/Sfx clip names and volumes; tools/audio/synth/gen_jefes_sfx.py)")]
        /// <summary>It sinks back into the pit.</summary>
        public string sinkSound = "ahogado_sink";
        public float sinkVolume = 0.7f;
        /// <summary>Rise telegraph (bubbles boiling up).</summary>
        public string riseTellSound = "tell_ahogado_rise";
        public float riseTellVolume = 0.7f;
        /// <summary>It bursts out of the pit.</summary>
        public string riseSound = "ahogado_emerge";
        public float riseVolume = 0.8f;
        /// <summary>Sweep telegraph (the tentacle coils).</summary>
        public string sweepTellSound = "tell_ahogado_sweep";
        public float sweepTellVolume = 0.7f;
        /// <summary>The tentacle row sweeping.</summary>
        public string sweepSound = "ahogado_sweep";
        public float sweepVolume = 0.8f;
        /// <summary>Spit telegraph (the throat swells).</summary>
        public string spitTellSound = "tell_ahogado_spit";
        public float spitTellVolume = 0.7f;
        /// <summary>The globs leaving its throat.</summary>
        public string spitSound = "ahogado_spit";
        public float spitVolume = 0.7f;
        /// <summary>A glob landing (a puddle made).</summary>
        public string globSound = "ahogado_glob";
        public float globVolume = 0.5f;
        /// <summary>Phase 2 starting.</summary>
        public string phase2Sound = "ahogado_phase";
        public float phase2Volume = 0.8f;
        /// <summary>Defeat.</summary>
        public string defeatSound = "ahogado_defeat";
        public float defeatVolume = 0.8f;

        /// <summary>Every base telegraph, for checks.</summary>
        /// <summary>His answer to a hero glued to him: a chain of punches or too long at his feet → a short burst around
        /// his body (Gameplay/CrowdGuard.cs; Story: jefes-castigo).</summary>
        public CrowdGuardConfig crowd = new();
        /// <summary>The fight's rhythm: the overflow into phase 2 is invulnerable and each punish window gives at most
        /// a few punches (Gameplay/BossRhythm.cs; Story: jefes-ritmo).</summary>
        public BossRhythmConfig rhythm = new();
        /// <summary>M3's own mechanic: in phase 2 the arena floods in cycles and she fights from the water
        /// (Gameplay/DrownedFlood.cs; design/combate/jefes-mecanicas.md, "M3").</summary>
        public DrownedFloodConfig flood = new();

        public float[] Telegraphs => new[] { riseTelegraph, sweepTelegraph, spitTelegraph, crowd.telegraph };

        /// <summary>The telegraph actually used: phase 2 shortens it, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, bool phase2) =>
            Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * (phase2 ? phase2TelegraphMult : 1f));

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static DrownedConfig FromJson(string json)
        {
            var c = new DrownedConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>A puddle of drowned water on the floor (centre, width, seconds left).</summary>
    public struct DrownedPuddle
    {
        public float x, width, life;
        public DrownedPuddle(float x, float width, float life) { this.x = x; this.width = width; this.life = life; }
    }

    /// <summary>Geometry of the fight (pure).</summary>
    public static class DrownedRules
    {
        /// <summary>Where it rises: under the hero, kept inside the pit [<paramref name="pitMin"/>, <paramref name="pitMax"/>]
        /// with its whole body.</summary>
        public static float RiseSpot(float heroX, float pitMin, float pitMax, float bodyWidth)
        {
            float lo = pitMin + bodyWidth * 0.5f, hi = Mathf.Max(lo, pitMax - bodyWidth * 0.5f);
            return Mathf.Clamp(heroX, lo, hi);
        }

        /// <summary>The sweep starts at the wall on the hero's side (behind the hero, seen from the boss) and runs back
        /// toward the boss: returns the start x and the direction (+1 right, -1 left).</summary>
        public static (float x, int dir) SweepStart(float bossX, float heroX, float arenaMin, float arenaMax, float margin)
        {
            bool heroRight = heroX >= bossX;
            return heroRight ? (arenaMax - margin, -1) : (arenaMin + margin, 1);
        }

        /// <summary>Front of the sweep <paramref name="t"/> s after it left <paramref name="startX"/>.</summary>
        public static float SweepFront(float startX, int dir, float speed, float t) => startX + dir * speed * Mathf.Max(0f, t);

        /// <summary>True once the sweep front has reached the boss at <paramref name="bossX"/>.</summary>
        public static bool SweepDone(float front, int dir, float bossX) => dir > 0 ? front >= bossX : front <= bossX;

        /// <summary>The glob landing spots: <paramref name="count"/> spots <paramref name="spacing"/> apart centred on the hero,
        /// the row shifted (not squeezed) to stay inside the arena.</summary>
        public static float[] SpitTargets(float heroX, int count, float spacing, float minX, float maxX)
        {
            count = Mathf.Max(0, count);
            var xs = new float[count];
            if (count == 0) return xs;
            float span = (count - 1) * spacing, first = heroX - span * 0.5f;
            if (first + span > maxX) first = maxX - span;
            if (first < minX) first = minX;
            for (int i = 0; i < count; i++) xs[i] = first + i * spacing;
            return xs;
        }

        /// <summary>Position of a glob on its arc from <paramref name="from"/> to <paramref name="to"/> at
        /// <paramref name="k"/> in [0, 1]; the arc peaks <paramref name="arc"/> above the higher end.</summary>
        public static Vector2 GlobAt(Vector2 from, Vector2 to, float arc, float k)
        {
            k = Mathf.Clamp01(k);
            float top = Mathf.Max(from.y, to.y) + arc;
            // a parabola through from (k=0), to (k=1) whose vertex height is near `top`
            float baseY = Mathf.Lerp(from.y, to.y, k);
            float lift = 4f * k * (1f - k) * (top - (from.y + to.y) * 0.5f);
            return new Vector2(Mathf.Lerp(from.x, to.x, k), baseY + lift);
        }

        /// <summary>The run-speed multiplier for a hero standing (grounded) at <paramref name="x"/>: <paramref name="slow"/>
        /// inside any live puddle, else 1. In the air there is no slow (puddles are only on the floor).</summary>
        public static float SpeedScale(float x, bool grounded, IReadOnlyList<DrownedPuddle> puddles, float slow)
        {
            if (!grounded || puddles == null) return 1f;
            foreach (var p in puddles)
                if (p.life > 0f && Mathf.Abs(x - p.x) <= p.width * 0.5f) return Mathf.Clamp01(slow);
            return 1f;
        }

        /// <summary>True if the box centred on x (bottom at <paramref name="bottom"/>, size w × h) touches the hero's box.</summary>
        public static bool Touches(float x, float bottom, float w, float h, Rect hero) =>
            new Rect(x - w * 0.5f, bottom, w, h).Overlaps(hero);
    }

    /// <summary>Its states.</summary>
    public enum DrownedState { Dormant, Wade, Sink, RiseTelegraph, Rise, RiseRecover, SweepTelegraph, Sweep, SweepRecover, SpitTelegraph, Spit, SpitRecover, Overflow, Defeated }

    /// <summary>Its attacks.</summary>
    public enum DrownedAttack { Rise, Sweep, Spit }

    /// <summary>
    /// El Ahogado's mind (no scene access). Transitions (explicit):
    /// <code>
    /// Dormant        → Wade            (Engage)
    /// Wade           → Sink | SweepTelegraph | SpitTelegraph   (timer out; options by distance, random, never the same
    ///                                                           twice in a row)
    /// Sink           → RiseTelegraph   (sunk: RiseX marked under the hero)     RiseTelegraph → Rise (telegraph over)
    /// Rise           → RiseRecover     (rise over: Risen; phase 2 also two puddles)
    /// SweepTelegraph → Sweep           (telegraph over: SweepStarted)         Sweep → SweepRecover (front reached it + linger)
    /// SpitTelegraph  → Spit            (telegraph over: Spat with the targets) Spit  → SpitRecover (spit over)
    /// Wade / *Recover → Overflow       (phase 2 reached and not yet shown: PhaseShifted; in a window it ends there)
    /// Overflow       → Wade            (phaseShiftTime over; punches clang off meanwhile)
    /// *Recover       → Wade            (the punch that spends the window: Recomposed; rhythm.windowHits; the window runs
    ///                                   from the recover through the wade, composed until the next telegraph)
    /// *Recover       → Wade            (recover over; the punish window)
    /// any            → Defeated        (health 0; final)
    /// </code>
    /// Punches do nothing while it is under the grate (Sink, RiseTelegraph).
    /// <para>M3's flood (<see cref="Tide"/>, only with <see cref="FloodAllowed"/>): the overflow starts the first rumble;
    /// no attack starts while the level turns; with the water up she swims under the surface (Wade is submerged), her
    /// options are the rise (a breach anywhere under the hero, longer exposed float after it) and the spit (no puddles);
    /// the water drains only while she wades. Beaten, the water recedes for good.</para>
    /// </summary>
    public sealed class DrownedBrain
    {
        readonly DrownedConfig c;
        readonly float arenaMin, arenaMax, minX, maxX, pitMin, pitMax;
        readonly System.Random rng;
        readonly List<DrownedPuddle> puddles = new();
        float nextAttack, tel, recover;
        DrownedAttack lastAttack;
        bool hasLast, overflowed;
        readonly PunishWindow window;

        /// <summary>Feet x.</summary>
        public float X { get; private set; }
        /// <summary>+1 facing right, -1 left.</summary>
        public int Facing { get; private set; } = -1;
        /// <summary>Current state.</summary>
        public DrownedState State { get; private set; } = DrownedState.Dormant;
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
        public bool IsTelegraph => State is DrownedState.RiseTelegraph or DrownedState.SweepTelegraph or DrownedState.SpitTelegraph;
        /// <summary>True while an attack hurts by itself (the rise; the sweep and globs hurt on their own).</summary>
        public bool IsActive => State is DrownedState.Rise or DrownedState.Sweep or DrownedState.Spit;
        /// <summary>True in the punish window after an attack.</summary>
        public bool IsRecovering => State is DrownedState.RiseRecover or DrownedState.SweepRecover or DrownedState.SpitRecover;
        /// <summary>True while it is under the grate (punches pass over it).</summary>
        public bool Submerged => State is DrownedState.Sink or DrownedState.RiseTelegraph
                                 || (State == DrownedState.Wade && Tide.Phase is TidePhase.Rising or TidePhase.High);
        /// <summary>The arena's tide (M3's flood, phase 2; only with <see cref="FloodAllowed"/>).</summary>
        public DrownedTide Tide { get; }
        /// <summary>True when the hero can swim (AGUA): only then does phase 2 flood the arena. Without it the fight
        /// stays dry (the water would sink the golem and put it back on a floor that is under water).</summary>
        public bool FloodAllowed;
        /// <summary>True while the water is up: her attacks are the water ones (breach, spit from the surface).</summary>
        public bool Flooded => Tide.Flooded;
        /// <summary>Length of the current recover (s).</summary>
        public float RecoverTime => recover;
        /// <summary>True while it changes phase (the overflow): punches clang off (rhythm.shiftBraced).</summary>
        public bool IsShifting => State == DrownedState.Overflow;
        /// <summary>True while every punch clangs off (the phase transition).</summary>
        public bool Deflects => BossRhythm.Deflects(IsShifting, InOpening, window.Spent, c.rhythm);
        /// <summary>True between two attacks (recovering or wading): the punches of this stretch fill one window.</summary>
        public bool InOpening => IsRecovering || State == DrownedState.Wade;
        /// <summary>Punches landed in the current punish window.</summary>
        public int WindowHits => window.Hits;
        /// <summary>Where it will come up (set when it has sunk).</summary>
        public float RiseX { get; private set; }
        /// <summary>The sweep: where it starts and which way it runs (set when it is announced).</summary>
        public float SweepX { get; private set; }
        /// <summary>See <see cref="SweepX"/>.</summary>
        public int SweepDir { get; private set; } = 1;
        /// <summary>Front of the running sweep.</summary>
        public float SweepFrontX { get; private set; }
        /// <summary>Live puddles (they slow the hero, never hurt).</summary>
        public IReadOnlyList<DrownedPuddle> Puddles => puddles;
        /// <summary>Forces every attack to be this one (captures).</summary>
        public DrownedAttack? Forced;

        /// <summary>It burst up through the grate at x.</summary>
        public event Action<float> Risen;
        /// <summary>Phase 2 begins: the pit overflows (the roar).</summary>
        public event Action PhaseShifted;
        /// <summary>The punch that spent a punish window: it pulls itself together and wades again.</summary>
        public event Action Recomposed;
        /// <summary>The sweep starts running (start x, direction).</summary>
        public event Action<float, int> SweepStarted;
        /// <summary>It spat globs toward these spots.</summary>
        public event Action<float[]> Spat;
        /// <summary>A puddle appeared at x.</summary>
        public event Action<float> PuddleMade;
        /// <summary>The tide entered a new phase (the flood's look and sound).</summary>
        public event Action<TidePhase> TideChanged;

        /// <summary>A brain standing at <paramref name="x"/> in the arena [<paramref name="arenaMinX"/>,
        /// <paramref name="arenaMaxX"/>] (wall faces) over the pit [<paramref name="pitMinX"/>, <paramref name="pitMaxX"/>].</summary>
        public DrownedBrain(DrownedConfig config, float arenaMinX, float arenaMaxX, float pitMinX, float pitMaxX, float x)
        {
            c = config ?? new DrownedConfig(); rng = new System.Random(c.seed);
            window = new PunishWindow(c.rhythm);
            arenaMin = arenaMinX; arenaMax = Mathf.Max(arenaMinX, arenaMaxX);
            float half = c.bodyWidth * 0.5f;
            minX = arenaMin + half; maxX = Mathf.Max(minX, arenaMax - half);
            pitMin = Mathf.Clamp(Mathf.Min(pitMinX, pitMaxX), arenaMin, arenaMax); pitMax = Mathf.Clamp(Mathf.Max(pitMinX, pitMaxX), arenaMin, arenaMax);
            X = Mathf.Clamp(x, minX, maxX); nextAttack = c.firstAttackDelay;
            Tide = new DrownedTide(c.flood);
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == DrownedState.Dormant) Enter(DrownedState.Wade); }

        /// <summary>Starts the fight at <paramref name="health"/> (captures of phase 2).</summary>
        public void SetHealth(float health) { if (State != DrownedState.Defeated) Health = Mathf.Clamp(health, 0.01f, 100f); }

        /// <summary>A punch: returns false if it passed over the submerged body (no damage); <paramref name="beaten"/> is
        /// true if that punch beat it.</summary>
        public bool Hit(float amount, out bool beaten)
        {
            beaten = false;
            if (State == DrownedState.Defeated || Submerged || Deflects) return false;
            bool inWindow = InOpening;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
            if (Health > 0f)
            {
                if (inWindow && Phase2 && !overflowed) Overflow();             // the phase changes now, not after the window
                else if (inWindow && window.Note()) { if (IsRecovering) ToWade(); Recomposed?.Invoke(); }
                return true;
            }
            Enter(DrownedState.Defeated);
            puddles.Clear();
            Tide.Recede();
            beaten = true;
            return true;
        }

        /// <summary>Beats it at once (captures).</summary>
        public void Kill() { if (State != DrownedState.Defeated) { Health = 0f; puddles.Clear(); Tide.Recede(); Enter(DrownedState.Defeated); } }

        void Enter(DrownedState s) { State = s; StateTime = 0f; }

        float Tel(float b) => tel = c.Telegraph(b, Phase2);

        /// <summary>The attacks open with the hero's feet at <paramref name="heroX"/>; never the same twice in a row.</summary>
        public List<DrownedAttack> Options(float heroX)
        {
            float d = Mathf.Abs(heroX - X);
            // in deep water the tentacles under the grate would not read: she breaches and spits from the surface
            var o = Flooded ? new List<DrownedAttack> { DrownedAttack.Rise } : new List<DrownedAttack> { DrownedAttack.Rise, DrownedAttack.Sweep };
            if (d >= c.spitMinDistance) o.Add(DrownedAttack.Spit);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        /// <summary>A glob landed at x: a puddle (phase 2 lasts longer).</summary>
        public void AddPuddle(float x)
        {
            if (Tide.Phase is TidePhase.Rising or TidePhase.High) return; // a glob that lands in the flood just splashes
            float w = c.puddleWidth;
            x = Mathf.Clamp(x, arenaMin + w * 0.5f, arenaMax - w * 0.5f);
            puddles.Add(new DrownedPuddle(x, w, Phase2 ? c.puddleTimePhase2 : c.puddleTime));
            PuddleMade?.Invoke(x);
        }

        /// <summary>Advances the mind by <paramref name="dt"/>; <paramref name="heroX"/> is the hero's feet x.</summary>
        public void Tick(float dt, float heroX)
        {
            StateTime += dt;
            TickTide(dt);
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var p = puddles[i]; p.life -= dt;
                if (p.life <= 0f) puddles.RemoveAt(i); else puddles[i] = p;
            }
            switch (State)
            {
                case DrownedState.Wade:
                {
                    if (Phase2 && !overflowed) { Overflow(); break; }
                    Face(heroX);
                    // under the water she swims, faster and closer; while the level turns she only follows
                    bool swim = Tide.Phase is TidePhase.Rising or TidePhase.High;
                    float keep = swim ? c.flood.swimKeep : c.keepDistance, speed = swim ? c.flood.swimSpeed : c.walkSpeed;
                    if (Mathf.Abs(heroX - X) > keep + 0.3f) X = Mathf.Clamp(X + Facing * speed * dt, minX, maxX);
                    if (Tide.Turning) break;
                    nextAttack -= dt;
                    if (nextAttack <= 0f) Begin(Choose(heroX), heroX);
                    break;
                }
                case DrownedState.Sink:
                    if (StateTime >= c.sinkTime)
                    {
                        // in deep water she swims anywhere: the breach comes up under the hero, inside the arena
                        RiseX = Flooded ? DrownedRules.RiseSpot(heroX, arenaMin, arenaMax, c.bodyWidth) : DrownedRules.RiseSpot(heroX, pitMin, pitMax, c.bodyWidth);
                        X = Mathf.Clamp(RiseX, minX, maxX); RiseX = X; Face(heroX);
                        Tel(Flooded ? c.flood.breachTelegraph : c.riseTelegraph);
                        Enter(DrownedState.RiseTelegraph);
                    }
                    break;
                case DrownedState.RiseTelegraph:
                    if (StateTime >= tel) Enter(DrownedState.Rise);
                    break;
                case DrownedState.Rise:
                    if (StateTime >= c.riseTime)
                    {
                        Risen?.Invoke(X);
                        if (Phase2 && !Flooded) { AddPuddle(X - c.risePuddleSpread); AddPuddle(X + c.risePuddleSpread); }
                        Recover(Flooded ? c.flood.breachRecover : c.riseRecover, DrownedState.RiseRecover);
                    }
                    break;
                case DrownedState.SweepTelegraph:
                    if (StateTime >= tel)
                    {
                        SweepFrontX = SweepX;
                        SweepStarted?.Invoke(SweepX, SweepDir);
                        Enter(DrownedState.Sweep);
                    }
                    break;
                case DrownedState.Sweep:
                {
                    SweepFrontX = DrownedRules.SweepFront(SweepX, SweepDir, c.sweepSpeed, StateTime);
                    float runTime = Mathf.Abs(X - SweepX) / Mathf.Max(0.1f, c.sweepSpeed);
                    if (DrownedRules.SweepDone(SweepFrontX, SweepDir, X)) SweepFrontX = X;
                    if (StateTime >= runTime + c.sweepLinger) Recover(c.sweepRecover, DrownedState.SweepRecover);
                    break;
                }
                case DrownedState.SpitTelegraph:
                    if (StateTime >= tel)
                    {
                        Face(heroX);
                        Spat?.Invoke(DrownedRules.SpitTargets(heroX, Phase2 ? c.spitCountPhase2 : c.spitCount, c.spitSpacing,
                            arenaMin + c.puddleWidth * 0.5f, arenaMax - c.puddleWidth * 0.5f));
                        Enter(DrownedState.Spit);
                    }
                    break;
                case DrownedState.Spit:
                    if (StateTime >= c.spitTime) Recover(c.spitRecover, DrownedState.SpitRecover);
                    break;
                case DrownedState.RiseRecover:
                case DrownedState.SweepRecover:
                case DrownedState.SpitRecover:
                    if (Phase2 && !overflowed) Overflow();
                    else if (StateTime >= recover) ToWade();
                    break;
                case DrownedState.Overflow:
                    if (StateTime >= c.phaseShiftTime) { ToWade(); nextAttack = Mathf.Min(nextAttack, 0.5f); }
                    break;
            }
        }

        /// <summary>Advances only the tide (part of <see cref="Tick"/>; the view calls it alone while the mind is paused,
        /// so the level never stops halfway, and after the defeat while the water drains).</summary>
        public void TickTide(float dt)
        {
            switch (Tide.Tick(dt, State == DrownedState.Wade))
            {
                case TidePhase.Rising: puddles.Clear(); TideChanged?.Invoke(TidePhase.Rising); break; // the water washes them away
                case TidePhase.High: nextAttack = Mathf.Min(nextAttack, c.flood.firstAttack); TideChanged?.Invoke(TidePhase.High); break;
                case TidePhase p: TideChanged?.Invoke(p); break;
            }
        }

        void Recover(float t, DrownedState s) { recover = t; window.Open(); Enter(s); }

        void ToWade()
        {
            Enter(DrownedState.Wade);
            nextAttack = c.attackGap * (Phase2 ? c.phase2GapMult : 1f);
        }

        void Overflow()
        {
            overflowed = true;
            if (FloodAllowed && !Tide.Started) { Tide.Begin(); TideChanged?.Invoke(TidePhase.Warning); } // the pit overflows: the first rumble
            window.Open();
            Enter(DrownedState.Overflow);
            PhaseShifted?.Invoke();
        }

        void Face(float heroX) { if (Mathf.Abs(heroX - X) > 0.3f) Facing = heroX >= X ? 1 : -1; }

        DrownedAttack Choose(float heroX)
        {
            if (Forced is DrownedAttack f) return Flooded && f == DrownedAttack.Sweep ? DrownedAttack.Rise : f;
            var o = Options(heroX);
            return o[rng.Next(o.Count)];
        }

        void Begin(DrownedAttack a, float heroX)
        {
            lastAttack = a; hasLast = true;
            Face(heroX);
            switch (a)
            {
                case DrownedAttack.Rise:
                    Enter(DrownedState.Sink);
                    break;
                case DrownedAttack.Sweep:
                    (SweepX, SweepDir) = DrownedRules.SweepStart(X, heroX, arenaMin, arenaMax, c.sweepWallMargin);
                    Tel(c.sweepTelegraph);
                    Enter(DrownedState.SweepTelegraph);
                    break;
                default:
                    Tel(c.spitTelegraph);
                    Enter(DrownedState.SpitTelegraph);
                    break;
            }
        }
    }
}
