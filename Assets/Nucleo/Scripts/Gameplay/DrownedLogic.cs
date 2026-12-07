using System;
using System.Collections.Generic;
using UnityEngine;

// El Ahogado, boss of Aguas muertas (room M3, gives LANZAR): something that drowned long ago in the giant's flooded halls
// and was taken by the corruption, now a huge waterlogged frog. design/combate/jefes-mecanicas.md "M3 — El Ahogado: la
// rana" and design/concepto.md "Decisión de combate (2026-12-02, tarde)": a light, fast fight won by punching, every
// attack telegraphed (>= EnemyCatalog.MinTelegraph), 1 heart per hit (2 for the stomp, economia-y-mejoras.md
// § 13.3), a punish window after every attack. Her own mechanic: she slips on her own spit (bait the stomp onto a puddle).
// Numbers: Assets/Nucleo/Data/ahogado.json. Pure data and rules, no scene access (unit-tested in DrownedLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Every gameplay number of El Ahogado. Times in seconds, distances in metres, speeds in m/s. Defaults match
    /// the shipped JSON so a missing file still gives a playable fight.</summary>
    [Serializable]
    public sealed class DrownedConfig
    {
        [Header("Health")]
        /// <summary>Health lost per punch (of 100).</summary>
        public float punchDamage = 1.67f;
        /// <summary>Hearts every hit takes (a glob, a stomp shockwave, her landing on the hero); the stomp has its own below.</summary>
        public int damage = 1;
        /// <summary>Hearts the stomp's body takes (economia-y-mejoras.md § 13.3: big attacks of the deep bosses take 2;
        /// 0 = <see cref="damage"/>).</summary>
        public int stompHearts = 2;
        /// <summary>Health at or below which phase 2 starts (faster, longer hop chains, a fan of three globs).</summary>
        public float phase2Health = 50f;
        /// <summary>Phase 2: telegraphs and the crouches, landings and pauses between moves are multiplied by these
        /// (telegraphs never below the minimum).</summary>
        public float phase2TelegraphMult = 0.85f, phase2GapMult = 0.7f;
        /// <summary>Phase 2 begins with a croaking roar this long, every punch clanging off (Story: jefes-ritmo).</summary>
        public float phaseShiftTime = 1.4f;
        /// <summary>After the last punch she falls; the purification plays this long after.</summary>
        public float defeatPurifyDelay = 2.6f;
        /// <summary>Once beaten she settles this deep into the grate (fraction of her height) and rests there.</summary>
        public float defeatSink = 0.06f;

        [Header("Body")]
        /// <summary>Height of the model (m) and the width of her body box.</summary>
        public float height = 3.6f, bodyWidth = 2.4f;

        [Header("Pace (SPEED: short pauses, a varied rhythm)")]
        /// <summary>First move after the fight starts.</summary>
        public float firstAttackDelay = 0.5f;
        /// <summary>The poised beat between a recover and the next move: seeded in [min, max].</summary>
        public float poiseMin = 0.12f, poiseMax = 0.4f;
        /// <summary>Chance she attacks straight from the poise, without hopping first.</summary>
        public float skipMoveChance = 0.25f;
        /// <summary>Downward acceleration of every jump (m/s²): the air time follows from the apex.</summary>
        public float gravity = 38f;
        /// <summary>Hops and leaps never land closer than this to the hero (feet to feet); she likes this band.</summary>
        public float keepFromHero = 2.6f, preferMin = 4f, preferMax = 8f;

        [Header("Hops (quick chains, never a metronome)")]
        /// <summary>Hops in a chain: seeded in [min, max] (phase 2: up to the phase 2 max).</summary>
        public int hopCountMin = 2, hopCountMax = 3, hopCountMaxPhase2 = 4;
        /// <summary>Each hop: distance, apex (feet above the floor), crouch and landing times, all seeded in [min, max].</summary>
        public float hopDistMin = 2f, hopDistMax = 4.2f, hopHeightMin = 0.8f, hopHeightMax = 1.9f;
        public float hopCrouchMin = 0.08f, hopCrouchMax = 0.18f, hopLandMin = 0.06f, hopLandMax = 0.16f;
        /// <summary>Close to the hero she sometimes hops right over him (this chance) with this apex.</summary>
        public float hopOverChance = 0.35f, hopOverHeight = 3.1f;

        [Header("Leap (a big arc across the arena when the hero is far)")]
        public float leapMinDistance = 10f, leapHeight = 4.6f, leapCrouch = 0.22f, leapLand = 0.24f;
        /// <summary>Chance the leap lands past the hero instead of in front of him.</summary>
        public float leapPastChance = 0.4f;

        [Header("Stomp (high leap, landing feet first on the hero; a shadow marks the spot; the impact throws two waves: jump them)")]
        public float stompTelegraph = 0.5f, stompHeight = 6.5f;
        /// <summary>Fraction of the air time the spot follows the hero; then it locks.</summary>
        public float stompTrack = 0.55f;
        /// <summary>The body slam box at the impact (width, height), and the punish window after.</summary>
        public float stompWidth = 3.2f, stompSlamHeight = 2.2f, stompRecover = 1.05f;
        /// <summary>The two shockwaves along the floor (speed, height, width, run).</summary>
        public float waveSpeed = 11f, waveHeight = 0.6f, waveWidth = 0.9f, waveRange = 11f;

        [Header("Spit (the throat swells; globs arc onto the hero and leave puddles)")]
        public float spitTelegraph = 0.5f, spitTime = 0.25f, spitRecover = 0.8f;
        public int spitCount = 2, spitCountPhase2 = 3;
        /// <summary>The spit wants this much room to the hero. Roadmap 0q (2026-12-07): it no longer gates the choice (she
        /// spat only 1–2 times a fight); with the hero closer, the chain ends in a quick hop back away from him first.</summary>
        public float spitMinDistance = 4f;
        /// <summary>Distance between glob landing spots, flight time, arc height over the higher end, glob radius.</summary>
        public float spitSpacing = 3.2f, spitFlight = 0.7f, spitArc = 2.2f, globRadius = 0.45f;

        [Header("Puddles (her spit on the floor: they slow the hero's run; she slips on them)")]
        /// <summary>Width, life (s, phase 2 longer), the hero's run speed inside (multiplier).</summary>
        public float puddleWidth = 2.4f, puddleTime = 7f, puddleTimePhase2 = 9f, puddleSlow = 0.6f;

        [Header("Slip (she lands from a leap or a stomp on her own puddle: on her back, exposed)")]
        /// <summary>How long she lies exposed, the damage multiplier meanwhile, and how many punches it takes before she
        /// scrambles up (her own window, more generous than the rhythm's).</summary>
        public float slipTime = 1.6f, slipDamageMult = 2f;
        public int slipHits = 4;
        /// <summary>Her landing slips if her feet x is within a puddle's half width plus this.</summary>
        public float slipReach = 0.5f;

        [Header("Defeat light: the drowned green clears to a calm, cleaner water light")]
        public string calmColor = "cfe8e0", calmShadow = "16262a", calmRim = "d8f0e8";
        public float calmColorK = 0.5f, calmShadowK = 0.4f, calmRimK = 0.4f, calmExposure = 1.05f, calmContrast = 1.08f, calmFade = 3f;

        /// <summary>Seed of her choices (the same fight every run).</summary>
        public int seed = 20261205;

        [Header("Sounds (Assets/Audio/Sfx clip names and volumes; tools/audio/synth/gen_jefes_sfx.py)")]
        /// <summary>A hop's spring.</summary>
        public string hopSound = "ahogado_hop";
        public float hopVolume = 0.6f;
        /// <summary>A hop or leap landing.</summary>
        public string landSound = "ahogado_land";
        public float landVolume = 0.7f;
        /// <summary>The leap's take-off (water thrown up).</summary>
        public string leapSound = "ahogado_emerge";
        public float leapVolume = 0.6f;
        /// <summary>Stomp telegraph (the croak swelling as she crouches).</summary>
        public string stompTellSound = "tell_ahogado_stomp";
        public float stompTellVolume = 0.7f;
        /// <summary>The stomp's impact.</summary>
        public string stompSound = "ahogado_stomp";
        public float stompVolume = 0.9f;
        /// <summary>The slip on her own puddle.</summary>
        public string slipSound = "ahogado_slip";
        public float slipVolume = 0.8f;
        /// <summary>She scrambles back up from the slip (a wet gulp).</summary>
        public string riseSound = "ahogado_sink";
        public float riseVolume = 0.5f;
        /// <summary>Spit telegraph (the throat swells).</summary>
        public string spitTellSound = "tell_ahogado_spit";
        public float spitTellVolume = 0.7f;
        /// <summary>The globs leaving her throat.</summary>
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

        /// <summary>Her answer to a hero glued to her: a chain of punches or too long at her feet → a short burst around
        /// her body (Gameplay/CrowdGuard.cs; Story: jefes-castigo).</summary>
        public CrowdGuardConfig crowd = new();
        /// <summary>The fight's rhythm: the phase shift is invulnerable and each punish window gives at most a few punches
        /// (Gameplay/BossRhythm.cs; Story: jefes-ritmo). The slip has its own count (<see cref="slipHits"/>).</summary>
        public BossRhythmConfig rhythm = new();

        /// <summary>Every base telegraph, for checks.</summary>
        public float[] Telegraphs => new[] { stompTelegraph, spitTelegraph, crowd.telegraph };

        /// <summary>The telegraph actually used: phase 2 shortens it, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, bool phase2) =>
            Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * (phase2 ? phase2TelegraphMult : 1f));

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>).</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static DrownedConfig FromJson(string json)
        {
            var c = new DrownedConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>A puddle of her spit on the floor (centre, width, seconds left).</summary>
    public struct DrownedPuddle
    {
        public float x, width, life;
        public DrownedPuddle(float x, float width, float life) { this.x = x; this.width = width; this.life = life; }
    }

    /// <summary>Geometry of the fight (pure).</summary>
    public static class DrownedRules
    {
        /// <summary>Air time of a jump whose apex is <paramref name="apex"/> m over the take-off (s).</summary>
        public static float AirTime(float apex, float gravity) => 2f * Mathf.Sqrt(2f * Mathf.Max(0.01f, apex) / Mathf.Max(0.1f, gravity));

        /// <summary>Height over the floor at <paramref name="k"/> in [0, 1] of a jump with that apex (a parabola).</summary>
        public static float JumpHeight(float apex, float k) { k = Mathf.Clamp01(k); return 4f * apex * k * (1f - k); }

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
            float baseY = Mathf.Lerp(from.y, to.y, k);
            float lift = 4f * k * (1f - k) * (top - (from.y + to.y) * 0.5f);
            return new Vector2(Mathf.Lerp(from.x, to.x, k), baseY + lift);
        }

        /// <summary>The run-speed multiplier for a hero standing (grounded) at <paramref name="x"/>: <paramref name="slow"/>
        /// inside any live puddle, else 1. In the air there is no slow.</summary>
        public static float SpeedScale(float x, bool grounded, IReadOnlyList<DrownedPuddle> puddles, float slow)
        {
            if (!grounded || puddles == null) return 1f;
            foreach (var p in puddles)
                if (p.life > 0f && Mathf.Abs(x - p.x) <= p.width * 0.5f) return Mathf.Clamp01(slow);
            return 1f;
        }

        /// <summary>Index of the live puddle her landing at <paramref name="x"/> slips on (within half its width plus
        /// <paramref name="reach"/>), the nearest one; -1 if none.</summary>
        public static int SlipOn(float x, IReadOnlyList<DrownedPuddle> puddles, float reach)
        {
            int best = -1; float bd = float.MaxValue;
            if (puddles == null) return -1;
            for (int i = 0; i < puddles.Count; i++)
            {
                var p = puddles[i];
                float d = Mathf.Abs(x - p.x);
                if (p.life > 0f && d <= p.width * 0.5f + reach && d < bd) { best = i; bd = d; }
            }
            return best;
        }

        /// <summary>True if the box centred on x (bottom at <paramref name="bottom"/>, size w × h) touches the hero's box.</summary>
        public static bool Touches(float x, float bottom, float w, float h, Rect hero) =>
            new Rect(x - w * 0.5f, bottom, w, h).Overlaps(hero);
    }

    /// <summary>Her states. Hop and Leap are moves (crouch → air → land, see <see cref="DrownedJumpPhase"/>); the attacks
    /// follow a move.</summary>
    public enum DrownedState { Dormant, Wade, Hop, Leap, StompTelegraph, StompAir, StompRecover, Slipped, SpitTelegraph, Spit, SpitRecover, Overflow, Defeated }

    /// <summary>Her attacks.</summary>
    public enum DrownedAttack { Stomp, Spit }

    /// <summary>The part of a jump she is in (hops, leaps and the stomp).</summary>
    public enum DrownedJumpPhase { None, Crouch, Air, Land }

    /// <summary>
    /// El Ahogado's mind (no scene access). Transitions (explicit):
    /// <code>
    /// Dormant        → Wade            (Engage)
    /// Wade           → Hop | Leap      (poise over: a chain of 2–3 hops, phase 2 up to 4; a leap when the hero is far)
    ///                → StompTelegraph | SpitTelegraph   (sometimes straight from the poise)
    /// Hop            → Hop             (next hop of the chain)  → the attack (chain over)
    /// Leap           → Slipped         (landed on a puddle)     → the attack (landed dry)
    /// StompTelegraph  → StompAir         (crouch over: the spot follows the hero, then locks)
    /// StompAir        → Slipped         (landed on a puddle: Stomped(x, true), the puddle used up, no waves)
    ///                → StompRecover     (landed dry: Stomped(x, false), two shockwaves)
    /// SpitTelegraph  → Spit → SpitRecover (Spat with the targets; globs become puddles)
    /// Wade / *Recover / Slipped → Overflow (phase 2 reached and not yet shown: PhaseShifted)
    /// Overflow       → Wade            (phaseShiftTime over; punches clang off meanwhile)
    /// *Recover       → Wade            (recover over, or the punch that spends the window: Recomposed)
    /// Slipped        → Wade            (slipTime over, or slipHits punches: Recomposed); punches do slipDamageMult
    /// any            → Defeated        (health 0; final)
    /// </code>
    /// Attacks never repeat back to back; hop counts, distances, apexes, crouches, landings and pauses are seeded.
    /// </summary>
    public sealed class DrownedBrain
    {
        readonly DrownedConfig c;
        readonly float arenaMin, arenaMax, minX, maxX;
        readonly System.Random rng;
        readonly List<DrownedPuddle> puddles = new();
        readonly PunishWindow window, slipWindow;
        float nextAttack, tel, recover, phaseLen;
        DrownedAttack lastAttack, pending;
        bool hasLast, overflowed, stompLocked;
        int cycle;

        /// <summary>Feet x.</summary>
        public float X { get; private set; }
        /// <summary>Feet height above the floor (in a jump).</summary>
        public float Height { get; private set; }
        /// <summary>Velocity in m/s (x, y) in a jump's air; zero on the ground.</summary>
        public Vector2 Velocity { get; private set; }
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
        public bool IsTelegraph => State is DrownedState.StompTelegraph or DrownedState.SpitTelegraph;
        /// <summary>True while an attack is under way (the stomp in the air, the spit).</summary>
        public bool IsActive => State is DrownedState.StompAir or DrownedState.Spit;
        /// <summary>True in the punish window after an attack.</summary>
        public bool IsRecovering => State is DrownedState.StompRecover or DrownedState.SpitRecover;
        /// <summary>True while she lies slipped on her back (exposed, punches do <see cref="DamageMult"/>).</summary>
        public bool IsSlipped => State == DrownedState.Slipped;
        /// <summary>True in a move (hop or leap).</summary>
        public bool IsMoving => State is DrownedState.Hop or DrownedState.Leap;
        /// <summary>Damage multiplier of a punch now.</summary>
        public float DamageMult => IsSlipped ? c.slipDamageMult : 1f;
        /// <summary>Length of the current recover (s).</summary>
        public float RecoverTime => recover;
        /// <summary>True while she changes phase: punches clang off (rhythm.shiftBraced).</summary>
        public bool IsShifting => State == DrownedState.Overflow;
        PunishWindow Win => IsSlipped ? slipWindow : window;
        /// <summary>True while every punch clangs off (the phase shift, or a spent window).</summary>
        public bool Deflects => BossRhythm.Deflects(IsShifting, InOpening, Win.Spent, c.rhythm);
        /// <summary>True between two attacks (recovering, slipped or poised): the punches of this stretch fill one window.</summary>
        public bool InOpening => IsRecovering || IsSlipped || State == DrownedState.Wade;
        /// <summary>Punches landed in the current window.</summary>
        public int WindowHits => Win.Hits;

        /// <summary>The jump she is in: its phase, progress in [0, 1] of that phase, take-off and landing x, apex.</summary>
        public DrownedJumpPhase JumpPhase { get; private set; }
        /// <summary>See <see cref="JumpPhase"/>.</summary>
        public float JumpK => Mathf.Clamp01(phaseT / Mathf.Max(0.01f, phaseLen));
        /// <summary>See <see cref="JumpPhase"/>.</summary>
        public float JumpFrom { get; private set; }
        /// <summary>See <see cref="JumpPhase"/>.</summary>
        public float JumpTo { get; private set; }
        /// <summary>See <see cref="JumpPhase"/>.</summary>
        public float JumpApex { get; private set; }
        /// <summary>Air time of the current jump (s).</summary>
        public float JumpAir { get; private set; }
        /// <summary>Crouch and landing times of the current jump (s).</summary>
        public float JumpCrouch { get; private set; }
        /// <summary>See <see cref="JumpCrouch"/>.</summary>
        public float JumpLand { get; private set; }
        float phaseT;
        /// <summary>Hops in the current chain, and which one this is (1-based).</summary>
        public int ChainLength { get; private set; }
        /// <summary>See <see cref="ChainLength"/>.</summary>
        public int HopIndex { get; private set; }
        /// <summary>Where the stomp will land (follows the hero until <see cref="StompLocked"/>).</summary>
        public float StompTargetX { get; private set; }
        /// <summary>True once the stomp's spot stops following the hero.</summary>
        public bool StompLocked => stompLocked;

        /// <summary>Live puddles (they slow the hero; she slips on them).</summary>
        public IReadOnlyList<DrownedPuddle> Puddles => puddles;
        /// <summary>Forces every attack to be this one (captures).</summary>
        public DrownedAttack? Forced;
        /// <summary>Forces the attacks to cycle through these (captures; wins over <see cref="Forced"/>).</summary>
        public DrownedAttack[] ForcedCycle;

        /// <summary>A jump starts (take-off x, landing x, big: leap or stomp).</summary>
        public event Action<float, float, bool> TookOff;
        /// <summary>A hop or leap landed dry at x (big: the leap).</summary>
        public event Action<float, bool> Landed;
        /// <summary>The stomp landed at x; true if it slipped on a puddle.</summary>
        public event Action<float, bool> Stomped;
        /// <summary>She slipped at x (the puddle there is used up).</summary>
        public event Action<float> Slipped;
        /// <summary>Phase 2 begins (the roar).</summary>
        public event Action PhaseShifted;
        /// <summary>The punch that spent a window (or the last of the slip): she pulls herself together.</summary>
        public event Action Recomposed;
        /// <summary>She spat globs toward these spots.</summary>
        public event Action<float[]> Spat;
        /// <summary>A puddle appeared at x.</summary>
        public event Action<float> PuddleMade;
        /// <summary>A puddle at x was used up by her slip.</summary>
        public event Action<float> PuddleUsed;

        /// <summary>A brain standing at <paramref name="x"/> in the arena [<paramref name="arenaMinX"/>,
        /// <paramref name="arenaMaxX"/>] (wall faces). The pit bounds are kept for the call site; the frog fights on the
        /// whole floor.</summary>
        public DrownedBrain(DrownedConfig config, float arenaMinX, float arenaMaxX, float pitMinX, float pitMaxX, float x)
        {
            c = config ?? new DrownedConfig(); rng = new System.Random(c.seed);
            window = new PunishWindow(c.rhythm);
            slipWindow = new PunishWindow(new BossRhythmConfig { windowHits = c.slipHits, shiftBraced = c.rhythm.shiftBraced, guardWhenSpent = c.rhythm.guardWhenSpent });
            arenaMin = arenaMinX; arenaMax = Mathf.Max(arenaMinX, arenaMaxX);
            float half = c.bodyWidth * 0.5f;
            minX = arenaMin + half; maxX = Mathf.Max(minX, arenaMax - half);
            X = Mathf.Clamp(x, minX, maxX); nextAttack = c.firstAttackDelay;
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == DrownedState.Dormant) Enter(DrownedState.Wade); }

        /// <summary>Starts the fight at <paramref name="health"/> (captures of phase 2).</summary>
        public void SetHealth(float health) { if (State != DrownedState.Defeated) Health = Mathf.Clamp(health, 0.01f, 100f); }

        /// <summary>A punch of <paramref name="amount"/> (times <see cref="DamageMult"/>): returns false if it clanged off;
        /// <paramref name="beaten"/> is true if that punch beat her.</summary>
        public bool Hit(float amount, out bool beaten)
        {
            beaten = false;
            if (State == DrownedState.Defeated || Deflects) return false;
            bool inWindow = InOpening;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount) * DamageMult);
            if (Health > 0f)
            {
                if (inWindow && Phase2 && !overflowed) Overflow();             // the phase changes now, not after the window
                else if (inWindow && Win.Note()) { if (IsRecovering || IsSlipped) ToWade(); Recomposed?.Invoke(); }
                return true;
            }
            Defeat();
            beaten = true;
            return true;
        }

        /// <summary>Beats her at once (captures).</summary>
        public void Kill() { if (State != DrownedState.Defeated) { Health = 0f; Defeat(); } }

        void Defeat()
        {
            Height = 0f; Velocity = Vector2.zero; JumpPhase = DrownedJumpPhase.None;
            puddles.Clear();
            Enter(DrownedState.Defeated);
        }

        void Enter(DrownedState s) { State = s; StateTime = 0f; }

        float Tel(float b) => tel = c.Telegraph(b, Phase2);
        float Gap => Phase2 ? c.phase2GapMult : 1f;
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        bool Chance(float p) => rng.NextDouble() < p;

        /// <summary>The attacks open with the hero's feet at <paramref name="heroX"/>; never the same twice in a row.</summary>
        public List<DrownedAttack> Options(float heroX)
        {
            float d = Mathf.Abs(heroX - X);
            var o = new List<DrownedAttack> { DrownedAttack.Stomp };
            o.Add(DrownedAttack.Spit); // roadmap 0q: always open; close in, she hops back first (NextHop)
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        /// <summary>A glob landed at x: a puddle (phase 2 lasts longer).</summary>
        public void AddPuddle(float x)
        {
            float w = c.puddleWidth;
            x = Mathf.Clamp(x, arenaMin + w * 0.5f, arenaMax - w * 0.5f);
            puddles.Add(new DrownedPuddle(x, w, Phase2 ? c.puddleTimePhase2 : c.puddleTime));
            PuddleMade?.Invoke(x);
        }

        /// <summary>Advances the mind by <paramref name="dt"/>; <paramref name="heroX"/> is the hero's feet x.</summary>
        public void Tick(float dt, float heroX)
        {
            StateTime += dt;
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var p = puddles[i]; p.life -= dt;
                if (p.life <= 0f) puddles.RemoveAt(i); else puddles[i] = p;
            }
            switch (State)
            {
                case DrownedState.Wade:
                    if (Phase2 && !overflowed) { Overflow(); break; }
                    Face(heroX);
                    nextAttack -= dt;
                    if (nextAttack <= 0f) StartCycle(heroX);
                    break;
                case DrownedState.Hop:
                case DrownedState.Leap:
                    if (StepJump(dt)) Landing(heroX);
                    break;
                case DrownedState.StompTelegraph:
                    StompTargetX = Mathf.Clamp(heroX, minX, maxX);
                    Face(heroX);
                    if (StateTime >= tel)
                    {
                        Enter(DrownedState.StompAir);
                        BeginJump(X, StompTargetX, c.stompHeight, 0f, 0f);
                        JumpPhase = DrownedJumpPhase.Air; phaseT = 0f; phaseLen = JumpAir;
                        TookOff?.Invoke(X, StompTargetX, true);
                    }
                    break;
                case DrownedState.StompAir:
                {
                    if (!stompLocked)
                    {
                        StompTargetX = Mathf.Clamp(heroX, minX, maxX);
                        if (phaseT >= c.stompTrack * JumpAir) stompLocked = true;
                    }
                    JumpTo = StompTargetX;
                    phaseT += dt;
                    float k = Mathf.Clamp01(phaseT / Mathf.Max(0.01f, JumpAir));
                    float px = X;
                    X = Mathf.Lerp(JumpFrom, JumpTo, k);
                    Height = DrownedRules.JumpHeight(JumpApex, k);
                    Velocity = new Vector2((X - px) / Mathf.Max(1e-4f, dt), 4f * JumpApex * (1f - 2f * k) / Mathf.Max(0.01f, JumpAir));
                    if (k >= 1f)
                    {
                        X = JumpTo; Height = 0f; Velocity = Vector2.zero; JumpPhase = DrownedJumpPhase.None;
                        int pi = DrownedRules.SlipOn(X, puddles, c.slipReach);
                        Stomped?.Invoke(X, pi >= 0);
                        if (pi >= 0) Slip(pi);
                        else { JumpPhase = DrownedJumpPhase.Land; phaseT = 0f; phaseLen = 0.2f; Recover(c.stompRecover, DrownedState.StompRecover); }
                    }
                    break;
                }
                case DrownedState.SpitTelegraph:
                    Face(heroX);
                    if (StateTime >= tel)
                    {
                        Spat?.Invoke(DrownedRules.SpitTargets(heroX, Phase2 ? c.spitCountPhase2 : c.spitCount, c.spitSpacing,
                            arenaMin + c.puddleWidth * 0.5f, arenaMax - c.puddleWidth * 0.5f));
                        Enter(DrownedState.Spit);
                    }
                    break;
                case DrownedState.Spit:
                    if (StateTime >= c.spitTime) Recover(c.spitRecover, DrownedState.SpitRecover);
                    break;
                case DrownedState.StompRecover:
                case DrownedState.SpitRecover:
                    if (JumpPhase == DrownedJumpPhase.Land) { phaseT += dt; if (phaseT >= phaseLen) JumpPhase = DrownedJumpPhase.None; }
                    if (Phase2 && !overflowed) Overflow();
                    else if (StateTime >= recover) ToWade();
                    break;
                case DrownedState.Slipped:
                    if (Phase2 && !overflowed) Overflow();
                    else if (StateTime >= c.slipTime) ToWade();
                    break;
                case DrownedState.Overflow:
                    if (StateTime >= c.phaseShiftTime) { ToWade(); nextAttack = Mathf.Min(nextAttack, 0.3f); }
                    break;
            }
        }

        void Recover(float t, DrownedState s) { recover = t; window.Open(); Enter(s); }

        void ToWade()
        {
            JumpPhase = DrownedJumpPhase.None; Height = 0f; Velocity = Vector2.zero;
            Enter(DrownedState.Wade);
            nextAttack = Range(c.poiseMin, c.poiseMax) * Gap;
        }

        void Overflow()
        {
            overflowed = true;
            JumpPhase = DrownedJumpPhase.None; Height = 0f; Velocity = Vector2.zero;
            window.Open();
            Enter(DrownedState.Overflow);
            PhaseShifted?.Invoke();
        }

        void Face(float heroX) { if (Mathf.Abs(heroX - X) > 0.3f) Facing = heroX >= X ? 1 : -1; }

        DrownedAttack Choose(float heroX)
        {
            if (ForcedCycle != null && ForcedCycle.Length > 0) return ForcedCycle[cycle % ForcedCycle.Length];
            if (Forced is DrownedAttack f) return f;
            var o = Options(heroX);
            return o[rng.Next(o.Count)];
        }

        // ------------------------------------------------------------------ the cycle: a move, then an attack
        void StartCycle(float heroX)
        {
            pending = Choose(heroX);
            cycle++;
            float d = Mathf.Abs(heroX - X);
            if (d >= c.leapMinDistance) { StartLeap(heroX); return; }
            bool spitBack = pending == DrownedAttack.Spit && d < c.spitMinDistance;
            if (Chance(c.skipMoveChance) && d >= c.preferMin * 0.75f && !spitBack) { Attack(heroX); return; }
            if (spitBack && Chance(c.skipMoveChance)) { ChainLength = 1; HopIndex = 0; NextHop(heroX); return; } // straight into the hop back
            ChainLength = rng.Next(c.hopCountMin, (Phase2 ? Mathf.Max(c.hopCountMax, c.hopCountMaxPhase2) : c.hopCountMax) + 1);
            HopIndex = 0;
            NextHop(heroX);
        }

        void StartLeap(float heroX)
        {
            int toward = heroX >= X ? 1 : -1;
            float past = heroX + toward * (c.keepFromHero + Range(0.5f, 2f));
            float to = Chance(c.leapPastChance) && past > minX && past < maxX ? past : heroX - toward * c.keepFromHero * Range(1f, 1.4f);
            to = Mathf.Clamp(to, minX, maxX);
            Enter(DrownedState.Leap);
            BeginJump(X, to, c.leapHeight, c.leapCrouch * Gap, c.leapLand * Gap);
            ChainLength = 0; HopIndex = 0;
        }

        void NextHop(float heroX)
        {
            HopIndex++;
            int toward = heroX >= X ? 1 : -1;
            float d = Mathf.Abs(heroX - X), dist = Range(c.hopDistMin, c.hopDistMax), apex = Range(c.hopHeightMin, c.hopHeightMax), to;
            if (d > c.preferMax) to = X + toward * Mathf.Min(dist, d - c.keepFromHero);
            else if (d < c.preferMin)
            {
                float over = heroX + toward * (c.keepFromHero + Range(0.3f, 1.2f));
                if (Chance(c.hopOverChance) && over > minX && over < maxX) { to = over; apex = c.hopOverHeight; }
                else to = X - toward * dist;                                   // back off
            }
            else to = X + (Chance(0.5f) ? 1 : -1) * dist * 0.6f;               // strafe in her band
            // roadmap 0q: the last hop before a spit takes her back out to spitting room (over him if a wall is behind her)
            if (HopIndex >= ChainLength && pending == DrownedAttack.Spit && d < c.spitMinDistance + 1f)
            {
                float back = X - toward * Mathf.Max(dist, c.spitMinDistance + 1f - d);
                float over = heroX + toward * (c.spitMinDistance + Range(0.5f, 1.5f));
                if (back > minX && back < maxX) { to = back; apex = Mathf.Min(apex, c.hopHeightMin + 0.4f); }
                else if (over > minX && over < maxX) { to = over; apex = c.hopOverHeight; }
            }
            to = Mathf.Clamp(to, minX, maxX);
            if (Mathf.Abs(to - X) < 0.8f) to = Mathf.Clamp(X + (X - to >= 0f ? 1 : -1) * dist, minX, maxX); // a wall: the other way
            // never onto the hero (unless hopping right over him)
            if (apex < c.hopOverHeight && Mathf.Abs(to - heroX) < c.keepFromHero) to = Mathf.Clamp(heroX - toward * c.keepFromHero, minX, maxX);
            // she steps around her own puddles on a hop (only the big landings catch her)
            int pi = DrownedRules.SlipOn(to, puddles, c.slipReach);
            if (pi >= 0)
            {
                var p = puddles[pi];
                float edge = p.width * 0.5f + c.slipReach + 0.2f;
                to = Mathf.Clamp(p.x + (X <= p.x ? -edge : edge), minX, maxX);
            }
            Enter(DrownedState.Hop);
            BeginJump(X, to, apex, Range(c.hopCrouchMin, c.hopCrouchMax) * Gap, Range(c.hopLandMin, c.hopLandMax) * Gap);
        }

        void BeginJump(float from, float to, float apex, float crouch, float land)
        {
            JumpFrom = from; JumpTo = to; JumpApex = apex; JumpAir = DrownedRules.AirTime(apex, c.gravity);
            JumpCrouch = crouch; JumpLand = land;
            JumpPhase = DrownedJumpPhase.Crouch; phaseT = 0f; phaseLen = crouch;
            stompLocked = false;
            if (Mathf.Abs(to - from) > 0.2f) Facing = to >= from ? 1 : -1;
        }

        /// <summary>Advances a hop or leap; true when its landing is over.</summary>
        bool StepJump(float dt)
        {
            phaseT += dt;
            switch (JumpPhase)
            {
                case DrownedJumpPhase.Crouch:
                    if (phaseT >= phaseLen)
                    {
                        JumpPhase = DrownedJumpPhase.Air; phaseT -= phaseLen; phaseLen = JumpAir;
                        TookOff?.Invoke(JumpFrom, JumpTo, State == DrownedState.Leap);
                    }
                    return false;
                case DrownedJumpPhase.Air:
                {
                    float k = Mathf.Clamp01(phaseT / Mathf.Max(0.01f, JumpAir));
                    X = Mathf.Lerp(JumpFrom, JumpTo, k);
                    Height = DrownedRules.JumpHeight(JumpApex, k);
                    Velocity = new Vector2((JumpTo - JumpFrom) / Mathf.Max(0.01f, JumpAir), 4f * JumpApex * (1f - 2f * k) / Mathf.Max(0.01f, JumpAir));
                    if (k >= 1f)
                    {
                        X = JumpTo; Height = 0f; Velocity = Vector2.zero;
                        if (State == DrownedState.Leap)
                        {
                            int pi = DrownedRules.SlipOn(X, puddles, c.slipReach);
                            if (pi >= 0) { Slip(pi); return false; }
                        }
                        Landed?.Invoke(X, State == DrownedState.Leap);
                        JumpPhase = DrownedJumpPhase.Land; phaseT = 0f; phaseLen = JumpLand;
                    }
                    return false;
                }
                case DrownedJumpPhase.Land:
                    return phaseT >= phaseLen;
            }
            return true;
        }

        void Landing(float heroX)
        {
            JumpPhase = DrownedJumpPhase.None;
            if (State == DrownedState.Hop && HopIndex < ChainLength) { NextHop(heroX); return; }
            Attack(heroX);
        }

        void Attack(float heroX)
        {
            var a = pending;
            lastAttack = a; hasLast = true;
            Face(heroX);
            if (a == DrownedAttack.Stomp)
            {
                Tel(c.stompTelegraph);
                StompTargetX = Mathf.Clamp(heroX, minX, maxX); stompLocked = false;
                JumpPhase = DrownedJumpPhase.Crouch; phaseT = 0f; phaseLen = tel;
                Enter(DrownedState.StompTelegraph);
            }
            else
            {
                Tel(c.spitTelegraph);
                Enter(DrownedState.SpitTelegraph);
            }
        }

        void Slip(int puddle)
        {
            float px = puddles[puddle].x;
            puddles.RemoveAt(puddle);
            PuddleUsed?.Invoke(px);
            JumpPhase = DrownedJumpPhase.None; Height = 0f; Velocity = Vector2.zero;
            slipWindow.Open();
            Enter(DrownedState.Slipped);
            Slipped?.Invoke(X);
        }
    }
}
