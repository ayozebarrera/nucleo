using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>A world object the giant's punch can break.</summary>
    public interface IPunchable
    {
        /// <summary>Called on the punch's hit frame; returns true if it reacted (for hitstop).</summary>
        bool OnPunched(Vector3 from, int facing);
    }

    /// <summary>A world object the giant's ram (embestida) can break.</summary>
    public interface IRammable
    {
        /// <summary>Called when the ram hits it; returns true if it broke (the ram carries on).</summary>
        bool OnRammed(int facing);
    }

    /// <summary>A body the embestida dashes through (an enemy, a boss): the dash never ends inside one.</summary>
    public interface IDashBody { }

    /// <summary>
    /// Runs the <see cref="GiantMotor"/> against the level (box sweeps in the x/y play plane), poses the
    /// <see cref="StoneGiant"/> procedurally from the motor state (walk cycle, jump, punch, charge, slam, landing) and
    /// reports world events. Implements design/prototipos/movimiento.md.
    /// </summary>
    public sealed class GiantController : MonoBehaviour
    {
        /// <summary>Collision box size (m): about the giant's body, not its arms.</summary>
        public Vector2 BodySize = new(1.3f, 2.3f);
        const float Skin = 0.02f;

        /// <summary>Clock handed to the input source (the scene's timeline); defaults to the controller's own time.</summary>
        public Func<float> Clock;

        /// <summary>The motor (exposed for the HUD).</summary>
        public GiantMotor Motor { get; private set; }
        /// <summary>Raised on a landing with the landing speed (m/s) and whether it was heavy.</summary>
        public event Action<float, bool> Landed;
        /// <summary>Raised when the purifying slam lands: world point, radius, charge.</summary>
        public event Action<Vector3, float, float> Purified;
        /// <summary>Raised when the punch connects with something.</summary>
        public event Action<Vector3> PunchConnected;
        /// <summary>Raised after every punch's hit frame, once all targets reacted: world point and whether anything did.</summary>
        public event Action<Vector3, bool> PunchResolved;
        /// <summary>Raised when a ram (the embestida dash) starts, when it breaks something and when it ends.</summary>
        public event Action RamStarted, RamBroke, RamEnded;
        /// <summary>Raised once per dash when it meets something breakable without FUERZA (only the ESQUIVE): the contact
        /// point, for a dull thud and a small spark that tell the player it needs more strength (roadmap 0ab).</summary>
        public event Action<Vector3> RamBumped;
        bool bumpedThisDash;
        /// <summary>The embestida's invulnerability (the dash plus its grace, <see cref="GiantMotor.Dodging"/>): hits,
        /// shoves and contact are ignored (ZoneGame.HurtPlayer).</summary>
        public bool Dodging => Motor != null && Motor.Dodging;
        /// <summary>The pose last drawn and the visible body's transform (the dash's after-images copy them).</summary>
        public StoneGiant.GiantPose DrawnPose { get; private set; }
        /// <summary>The visible body (StoneGiant), null before <see cref="Init"/>.</summary>
        public Transform Visual => giant != null ? giant.transform : null;
        /// <summary>Raw motor events of each step (jump, landing, punch frame...), for sound.</summary>
        public event Action<GiantEvents> Stepped;
        /// <summary>Pisotón (pisoton.md § 3.4): called every frame of the plumb fall with the foot box under the body; the
        /// world resolves the contact table (bounce, break, launch) through the motor.</summary>
        public Action<Bounds> StompFoot;
        /// <summary>LANZAR: raised on the frame the throw button is pressed in free play (after locks, rest and
        /// Recogerse are applied), with the aim (unit vector). The world decides whether a stone flies.</summary>
        public event Action<Vector2> ThrowPressed;
        /// <summary>Raised on a wall jump (TREPAR), for sound and dust.</summary>
        public event Action WallJumped;
        /// <summary>Raised on damage with the remaining invulnerability (s).</summary>
        public event Action<int> Hurt;
        /// <summary>Raised on every enemy hit that reaches the body, true if it hurts (false while invulnerable);
        /// stops Recogerse either way (design/sistemas/recogerse.md § 3.5).</summary>
        public event Action<bool> Struck;
        /// <summary>Recogerse: curling or gathering (no movement, no attacks).</summary>
        public bool Gathering;
        /// <summary>Coraza de basalto (economia-y-mejoras.md § 11.3): asked on a hit while gathering; true = the golem
        /// stands its ground (no knockback), so the hit does not break Recogerse.</summary>
        public System.Func<bool> SteadyHit;
        /// <summary>Recogerse: how far into the rest pose (0–1; below 0 = not recogiéndose).</summary>
        public float GatherCurl = -1f;
        /// <summary>Recogerse: crack glow while the light leaves the chest for the body (0–1).</summary>
        public float GatherGlow;

        /// <summary>Asks the world whether a body box (world bounds) touches a climbable vine.</summary>
        public Func<Bounds, bool> VineQuery;
        /// <summary>World x of the centre of the vine the body box touches (null: none). Climbing hands grip there.</summary>
        public Func<Bounds, float?> VineCenterQuery;
        /// <summary>World width of the vine column the body box touches (null: none): on a two-cell vine each hand takes
        /// its own strand pair.</summary>
        public Func<Bounds, float?> VineWidthQuery;
        /// <summary>World z of the plane the climbable vines hang in (NaN: unknown). While climbing, the visible body is
        /// moved towards it so the hands close on the strands instead of holding the air in front of them.</summary>
        public float VinePlaneZ = float.NaN;
        /// <summary>This frame's input (for world interactions such as resting).</summary>
        public GiantInput LastInput { get; private set; }
        /// <summary>While true the giant ignores input (dialogue).</summary>
        public bool InputLocked;
        /// <summary>Held still while the map is open (its cursor uses the move keys); kept apart from
        /// <see cref="InputLocked"/> so closing the map never undoes another screen's lock.</summary>
        public bool MapHeld;
        /// <summary>True while curled up resting; any movement wakes it.</summary>
        public bool Resting { get; private set; }
        /// <summary>Materials that glow through the cracks while resting.</summary>
        public Material[] GlowMaterials;
        float restT, glow;
        /// <summary>The told prologue drives the giant through this source while it plays (input lock ignored); null:
        /// the player's input.</summary>
        public IGiantInputSource ScriptInput;
        /// <summary>Scene pose: how far curled up (0 standing .. 1 curled); negative: the rest decides (PrologueStory).</summary>
        public float SceneCurl = -1f;
        /// <summary>Scene glow through the cracks (0..1, the larger of this and the rest glow).</summary>
        public float SceneGlow;
        /// <summary>How far (m) the visible body is sunk into the rock below its feet (the root network trip); the body
        /// itself, its collisions and the camera stay where they are.</summary>
        public float SinkDepth;

        /// <summary>Curls up into a stone and rests until the player moves.</summary>
        public void Rest() { Resting = true; restT = 0f; Motor.Velocity = Vector2.zero; }
        /// <summary>Rests at a seat the body was just moved onto from world x <paramref name="fromX"/>: the picture walks the
        /// last steps onto it, sits down and curls (RestLayer).</summary>
        public void Rest(float fromX) { restFrom = fromX - transform.position.x; Rest(); }
        float restFrom;
        /// <summary>Plays a power's move (golem-anim.json powers) that the world starts, e.g. a mushroom's launch.</summary>
        public void PlayMove(string clip) => moves?.Play(clip);

        /// <summary>Plays the throw move for <paramref name="aim"/> (golem-anim.json powers.throwAhead/throwUp): a short
        /// wind-up tearing the stone off the body, the release at lanzar.json "release", and the follow-through.</summary>
        public void PlayThrow(Vector2 aim) => moves?.Play(aim.y > 0.5f ? AnimConfig.powers.throwUp : AnimConfig.powers.throwAhead);
        /// <summary>World point of the throwing fist this frame (the stone rides it until the release).</summary>
        public Vector3 ThrowHand => giant != null ? giant.FrontHandPoint : transform.position + Vector3.up * 1.9f;
        /// <summary>World point on the chest the stone is torn from.</summary>
        public Vector3 ThrowChest => giant != null ? giant.ChestPoint : transform.position + Vector3.up * 1.6f;

        /// <summary>A vignette's pose (the ending, final.md 2026-12-07): plays the golem-anim.json clip <paramref name="clip"/>
        /// and holds it at <paramref name="holdAt"/> s until <see cref="ScenePoseEnd"/> (e.g. "sceneBow": the head bowed).</summary>
        public void ScenePose(string clip, float holdAt) { sceneHold = true; moves?.Play(clip, holdAt); }

        /// <summary>Lets a held vignette pose play out to its end.</summary>
        public void ScenePoseEnd() { sceneHold = false; }
        bool sceneHold;
        /// <summary>Ends a rest at once (the title's resting golem when a game starts).</summary>
        public void Wake() { Resting = false; restT = 0f; }

        /// <summary>Invulnerability after a hit (s).</summary>
        public float Invulnerable { get; private set; }
        /// <summary>Body bounds in world space.</summary>
        public Bounds BodyBounds => new(Center, new Vector3(BodySize.x, BodySize.y, 1f));

        IGiantInputSource input;
        StoneGiant giant;
        LayerMask solid;
        float walkPhase, clock, lastCharge;
        float visualScale;
        GiantMotorConfig config;
        StoneGiant.GiantPose shown; bool hasPose;
        // Animation state: the locomotion layers (GolemAnimator), takeoff bookkeeping, climb cycle.
        GolemAnimator anim;
        GolemCombat combat;
        Vector3 drawnAt; int shudder = 1;
        float launchY; bool anticipate, animJumped, animLanded;
        float climbMove, climbW, climbSag;
        // Hand-over-hand grips (index 0 = front/near hand, 1 = back/far hand): a holding hand keeps a world height on the
        // vine; a reaching hand travels in body space from where it let go (model y) to its next grip.
        readonly float[] gripWorldY = new float[2], reachT = new float[2], reachFrom = new float[2], reachTo = new float[2];
        readonly bool[] reaching = new bool[2];
        bool climbInit;
        float wallW; // TREPAR: how far the visible body has stepped off the wall it slides down (0..1)
        Vector2 climbShift; // visible body moved towards the vine while climbing (model units: lateral, depth)
        GolemLife life; readonly List<Interest> interests = new();
        /// <summary>Fills the points of interest near the golem (ZoneGame: critters, Orin, enemies, corruption,
        /// collectables, rest spots, doors).</summary>
        public Action<Vector2, List<Interest>> GatherInterests;
        /// <summary>Where Orin's head is while a conversation with him is open (null = not talking).</summary>
        public Vector2? TalkTarget;
        /// <summary>Health share (0..1) for the tired look; the room id for the zone's idle glances.</summary>
        public float Health01 = 1f;
        public string RoomId = "";
        /// <summary>Orin says a line: a small answering gesture (Musgo does not speak).</summary>
        public void Gesture() => life?.Gesture();
        /// <summary>A big boss roar nearby: a short flinch.</summary>
        public void Flinch() => life?.Flinch();
        /// <summary>The life layer (gaze, gestures, tiredness, water, ledges) for checks.</summary>
        public GolemLife Life => life;
        MovePlayer moves; RestLayer rest; ClimbFeet climbFeet; readonly LagSpring sway = new();
        float wallDustT, lastVx, hangBeat, swayTarget, climbLook;
        const float HangSide = 1f; // which way a higher near hand pulls the body (screen-lateral sign)
        Vector3 visualBase;

        /// <summary>Raised when a hand takes a new grip on a vine while climbing (for sound).</summary>
        public event Action ClimbGrip;
        const float PoseSharpness = 25f, PunchSharpness = 90f, TurnSharpness = 14f;
        // Deep water (design/zonas/lagos-turquesa.md § "El poder del Agua"): last firm floor, sink without AGUA, swim with it.
        readonly FirmFloor floor = new();
        Vector3 arrival;
        Swimmer swimmer; WaterSink sink; AguaConfig agua;
        Color coreBase; bool coreBaseSet;

        /// <summary>Water at a world point: the current's push (m/s, zero in still water), or null when not water.</summary>
        public Func<Vector3, Vector2?> WaterQuery;
        /// <summary>True when the giant has AGUA (swims instead of sinking).</summary>
        public Func<bool> HasAgua;
        /// <summary>True when the giant has LANZAR: without it the throw button does nothing at all (roadmap 0a).</summary>
        public Func<bool> HasLanzar;
        /// <summary>CARGA owned: a full charge reaches the deep level (roadmap 0l).</summary>
        public Func<bool> HasCarga;
        /// <summary>The purify charge's level this frame (None unless charging).</summary>
        public ChargeLevel ChargeLevelNow { get; private set; }
        /// <summary>A charge just reached a level (the caller plays its tone).</summary>
        public event Action<ChargeLevel> ChargeLevelReached;
        /// <summary>Multiplier on the core's light while charging (the zone's chest-bar writer applies it too).</summary>
        public float CoreBoost { get; private set; } = 1f;
        float chargeCueT, chargePauseT, veinGlow; ChargeLevel cueLevel; Color? veinColor;

        // Roadmap 0l/0s: the charge's levels. The plain charge looks as it did before 0l (arms up and its sound: no "ready"
        // flash, no tremble, no core ramp). With CARGA, after chargeDeepTime of holding, the deep level: the veins flash
        // into the core's deepest amber with a heavy double beat, the core flashes, the low tone plays, and only from then
        // on the whole stone trembles.
        void ChargeCues(float dt)
        {
            var PW = AnimConfig.powers;
            bool charging = Motor.Action == GiantAction.Charging;
            var lvl = charging ? PurifyCharge.Level(Motor.Charge, Motor.ChargeHeld, HasCarga != null && HasCarga(), config.chargeReady, config.chargeDeepTime) : ChargeLevel.None;
            if (charging && lvl > ChargeLevelNow)
            {
                if (lvl == ChargeLevel.Deep) { cueLevel = lvl; chargeCueT = PW.chargeCueTime; chargePauseT = 0f; } // the tremble starts here
                ChargeLevelReached?.Invoke(lvl);
            }
            ChargeLevelNow = lvl;
            chargeCueT -= dt; chargePauseT -= dt;
            float cue = chargeCueT > 0f ? Mathf.Ceil(chargeCueT / Mathf.Max(1e-3f, PW.chargeCueTime) * 3f) / 3f : 0f; // 1, 2/3, 1/3
            float beat = Mathf.Repeat(clock * PW.chargeDeepBeat, 1f), dbl = beat < 0.12f || (beat > 0.24f && beat < 0.36f) ? 1f : 0.55f;
            float hold = lvl == ChargeLevel.Deep ? PW.chargeVeinDeep * dbl : 0f;
            veinGlow = Mathf.Max(hold, cue * PW.chargeVeinFlash);
            Color? col = lvl == ChargeLevel.Deep ? NucleoPalette.Hex(PW.chargeDeepColor) : null;
            if (col != veinColor && GlowMaterials != null)
            {
                veinColor = col;
                foreach (var m in GlowMaterials) m.SetColor("_CrackColor", col ?? NucleoPalette.Hex(GolemLook.CrackLight));
            }
            CoreBoost = charging && lvl == ChargeLevel.Deep ? 1f + PW.chargeCore + PW.chargeCoreFlash * cue + 0.4f * (dbl - 0.55f) : 1f;
        }
        /// <summary>The core's material, dimmed while the cold water sinks the giant (LD1).</summary>
        public Material CoreMaterial;
        /// <summary>True while the body's centre is in deep water or a current.</summary>
        public bool InWater { get; private set; }
        /// <summary>True while sinking without AGUA (input ignored).</summary>
        public bool Sinking => sink != null && sink.Active;
        /// <summary>Raised when the water puts the giant back on firm floor (no damage).</summary>
        public event Action WaterReturned;
        /// <summary>Raised when the giant disturbs the surface (agua-viva): at the body's centre, true for a splash
        /// (breaking through, in or out) or false for a ring while swimming at the surface, and a strength 0-1.</summary>
        public event Action<Vector3, bool, float> WaterDisturbed;
        readonly WaterWake wake = new();

        /// <summary>Sets the water tuning (agua.json).</summary>
        public void SetAgua(AguaConfig config) { agua = config; swimmer = new Swimmer(config); sink = new WaterSink(config); wake.Configure(config); }

        /// <summary>A new room or a placement: forgets the firm floor and returns here until a new one is stood on.</summary>
        public void ResetWater(Vector3 feet) { floor.Clear(); arrival = feet; swimmer?.Reset(); wake.Reset(); }

        /// <summary>Falling below this height (m) respawns the giant on the last safe ground.</summary>
        public float KillY = -2.5f;
        /// <summary>Raised when the giant falls out and is put back on safe ground.</summary>
        public event Action Respawned;

        /// <summary>Puts the giant at <paramref name="position"/> at rest.</summary>
        public void Teleport(Vector3 position)
        {
            transform.position = position;
            Motor.Velocity = Vector2.zero;
            anim?.Reset(Motor.Facing);
            combat?.Reset(); moves?.Stop(); rest?.Stop(); life?.Reset();
        }

        /// <summary>The combat animation layer (for QA and tests).</summary>
        public GolemCombat Combat => combat;
        /// <summary>Dying: the body collapses into a stone and takes no input (ZoneGame's death, until the respawn).</summary>
        public bool Dying => combat != null && combat.Dying;
        /// <summary>Seconds the death collapse plays before the game fades out (golem-anim.json combat.deathHold).</summary>
        public float DeathHold => AnimConfig.combat.deathHold;
        /// <summary>Death: collapses with the weight of stone and curls into a rock; input is ignored until the respawn.</summary>
        public void BeginDeath() { combat?.Die(); Motor.Velocity = new Vector2(0f, Mathf.Min(0f, Motor.Velocity.y)); }
        /// <summary>Respawn: starts curled as a stone and unfolds (moving hurries it; it never holds control).</summary>
        public void BeginRespawn() { combat?.Respawn(); Invulnerable = 0f; }

        /// <summary>Swaps the motor tuning (vetas), keeping abilities; the giant is at rest when this is called.</summary>
        public void Reconfigure(GiantMotorConfig c)
        {
            var abilities = Motor.Abilities;
            Motor = new GiantMotor(c) { Abilities = abilities };
            config = c;
        }

        /// <summary>Wires the controller. <paramref name="giantVisual"/> is a child built at <paramref name="visualScale"/>.</summary>
        public void Init(GiantMotorConfig config, IGiantInputSource source, StoneGiant giantVisual, float scale, LayerMask solidMask)
        {
            Motor = new GiantMotor(config);
            this.config = config;
            input = source; giant = giantVisual; solid = solidMask; visualScale = scale;
            anim = new GolemAnimator(AnimConfig);
            anim.Reset(Motor.Facing);
            combat = new GolemCombat(AnimConfig);
            moves = new MovePlayer(AnimConfig); life = new GolemLife(AnimConfig); rest = new RestLayer(AnimConfig); climbFeet = new ClimbFeet(AnimConfig.climb);
        }

        static GolemAnimConfig animConfig;
        /// <summary>The golem's animation data (Resources/golem-anim.json), loaded once.</summary>
        public static GolemAnimConfig AnimConfig => animConfig ??= GolemAnimConfig.FromJson(Resources.Load<TextAsset>("golem-anim")?.text);
        /// <summary>The animation layer (for QA and tests).</summary>
        public GolemAnimator Animator => anim;
        /// <summary>Raised when the animation asks for a puff of dust at the feet (a landing, a braking plant): world
        /// point and strength 0..1. The world plays it in the zone's material.</summary>
        public event Action<Vector3, float> Dust;

        void Update()
        {
            if (Motor == null) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            clock += dt;
            bool wasInHitstop = Motor.Hitstop > 0f;
            Invulnerable -= dt;
            Motor.TouchingVine = VineQuery != null && VineQuery(BodyBounds);
            Vector2? water = agua != null && WaterQuery != null ? WaterQuery(Center) : null;
            InWater = water.HasValue;
            Motor.InDeepWater = InWater;
            Motor.WallDir = WallTouch();
            Motor.InsideBody = Motor.Action == GiantAction.Ram && InsideBody();
            var inp = (ScriptInput ?? input).Read(Clock != null ? Clock() : clock);
            LastInput = inp;
            if ((InputLocked || MapHeld) && ScriptInput == null) inp = default;
            // The pad's stick: drift is no input and a light tilt is a real one (StickInput; keys give -1/0/1 unchanged).
            if (ScriptInput == null) inp.move = StickInput.Shape(inp.move, config.stickDeadzone);
            if (Resting)
            {
                restT += dt;
                bool wake = restT > 0.8f && (Mathf.Abs(inp.move) > 0.3f || inp.jumpPressed || inp.punchPressed || inp.vertical < -0.5f);
                if (wake) Resting = false;
                inp = default;
            }
            if (Sinking || Dying) inp = default;
            if (Gathering) { inp.move = 0f; inp.jumpPressed = inp.jumpHeld = inp.punchPressed = inp.ramPressed = inp.chargeHeld = inp.throwPressed = false; }
            glow = Mathf.MoveTowards(glow, Resting ? 1f : 0f, dt * (Resting ? 1.2f : 2.5f));
            // the cracks breathe with the stone while resting (RestLayer)
            ChargeCues(dt);
            if (GlowMaterials != null) foreach (var m in GlowMaterials) m.SetFloat("_CrackGlow", Mathf.Max(Mathf.Max(Mathf.Max(glow * (rest != null ? rest.Glow : 1f), SceneGlow), GatherGlow), veinGlow));
            bool groundedBefore = Motor.Grounded; var actionBefore = Motor.Action;
            float vyBefore = Motor.Velocity.y; // the swimmer rises from it (Agua.cs Swimmer.Step)
            bool mushroomLaunch = Motor.ConsumeBounce(); // only a real mushroom launches under water (roadmap 0af)
            var ev = Motor.Step(inp, IsGrounded(), dt);
            if (ev.HasFlag(GiantEvents.Jumped))
            {
                // A standing takeoff gets the crouch; coyote jumps and jumps off a vine only get the launch.
                animJumped = true; launchY = transform.position.y;
                anticipate = groundedBefore && actionBefore != GiantAction.Climbing;
            }
            if (ev.HasFlag(GiantEvents.Landed) && actionBefore != GiantAction.Climbing) animLanded = true;
            // A punch starts: the combat layer picks the strike (combo, air) on the motor's own timing.
            if (Motor.Action == GiantAction.PunchWindup && actionBefore != GiantAction.PunchWindup)
                { combat.StartStrike(Motor.Grounded, config.punchWindup, config.punchActive); life.Strike(); }
            // The powers' moves (golem-anim.json powers), each on the motor's own event frame.
            var PW = AnimConfig.powers;
            if (Motor.Action == GiantAction.Charging && actionBefore != GiantAction.Charging) moves.Play(PW.charge, PW.chargeHold);
            if (ev.HasFlag(GiantEvents.StompStarted)) moves.Play(PW.stomp, PW.stompHold);
            if (ev.HasFlag(GiantEvents.StompLanded)) moves.Play(PW.stompLand);
            if (ev.HasFlag(GiantEvents.RamStarted)) moves.Play(PW.ram, PW.ramHold);
            if (ev.HasFlag(GiantEvents.Purify)) moves.Play(PW.slam);
            if (ev.HasFlag(GiantEvents.WallJumped)) moves.Play(PW.wallPush); // the zone's dust: ZoneGame's WallJumped
            moves.Hold = sceneHold || Motor.Action is GiantAction.Charging or GiantAction.Ram or GiantAction.StompWindup or GiantAction.StompFall;
            Vector2 push = Vector2.zero;
            if (Sinking)
            {
                Motor.Velocity = sink.Velocity;
                if (sink.Tick(dt)) { Teleport(floor.ReturnPoint(arrival) + Vector3.up * 0.05f); swimmer.Reset(); WaterReturned?.Invoke(); }
            }
            else if (InWater && HasAgua != null && HasAgua())
            {
                bool atSurface = WaterQuery(transform.position + new Vector3(0f, BodySize.y - 0.2f, 0f)) == null;
                Motor.Velocity = swimmer.Step(Motor.Velocity, inp.move, inp.jumpHeld, inp.jumpPressed, atSurface,
                    ev.HasFlag(GiantEvents.Jumped), config.maxSpeed, config.Gravity, config.JumpSpeed, dt, vyBefore, mushroomLaunch);
                push = water.Value;
            }
            else if (InWater) { sink.Begin(); Motor.Velocity = sink.Velocity; }
            // roadmap 0af: bobbing at the surface the centre leaves the water between strokes; a jump then still jumps out
            else if (swimmer != null && swimmer.JumpFromSurface(inp.jumpPressed, HasAgua != null && HasAgua() && WaterQuery != null &&
                     WaterQuery(transform.position + new Vector3(0f, 0.05f, 0f)).HasValue, Motor.Velocity.y, dt))
                Motor.Velocity = new Vector2(Motor.Velocity.x, config.JumpSpeed);
            // LD5: a submerged mushroom's launch lasts until the feet leave the water (the body's centre is already out)
            else if (swimmer != null && swimmer.Launch > 0f && Motor.Velocity.y > 0f && WaterQuery != null && WaterQuery(transform.position + new Vector3(0f, 0.05f, 0f)).HasValue)
                Motor.Velocity = new Vector2(Motor.Velocity.x, swimmer.Launch);
            else swimmer?.Reset();
            if (!wasInHitstop || Motor.Hitstop <= 0f) { MoveBody(Motor.Velocity * dt); if (push != Vector2.zero) MoveBody(push * dt); }
            // Roadmap 0h: no standing in the air on the corner of the body box past a ledge's drawn (rounded) lip.
            if (Motor.Grounded && !InWater && !Sinking && !Resting && !Dying && Motor.Action != GiantAction.Climbing && Motor.Hitstop <= 0f)
            {
                float slip = EdgeSlip.Step(EdgeSlip.Side(FeetOnGround, transform.position.x, config.edgeSlipInset, BodySize.x * 0.5f - Skin),
                    inp.move, config.edgeSlipSpeed, dt);
                if (slip != 0f) MoveBody(new Vector2(slip, 0f));
            }

            // Safe ground: grounded with both sides of the body over ground (not hanging off an edge), out of water.
            floor.Observe(Motor.Grounded, OverGround(-BodySize.x * 0.5f) && OverGround(BodySize.x * 0.5f), InWater, transform.position);
            if (transform.position.y < KillY && floor.Point.HasValue) { Teleport(floor.Point.Value + Vector3.up * 0.05f); combat.Respawn(); Respawned?.Invoke(); }

            if (Motor.Action == GiantAction.StompFall && StompFoot != null)
            {
                float d = config.stompFootDepth;
                StompFoot(new Bounds(transform.position + new Vector3(0f, -d * 0.5f + 0.05f, 0f), new Vector3(config.stompFootWidth, d, 1f)));
            }
            if (ev.HasFlag(GiantEvents.WallJumped)) WallJumped?.Invoke();
            // LANZAR: only with the power; the world decides whether the throw happens (cooldown, action) and then calls
            // PlayThrow, so a refused press shows no gesture either (roadmap 0a).
            if (inp.throwPressed && HasLanzar != null && HasLanzar() && !Sinking && !Resting)
                ThrowPressed?.Invoke(StoneThrower.Aim(inp.move, inp.vertical, Motor.Facing));
            if (ev.HasFlag(GiantEvents.Landed)) Landed?.Invoke(Motor.LastLandingSpeed, ev.HasFlag(GiantEvents.HeavyLanded));
            if (ev != GiantEvents.None) Stepped?.Invoke(ev);
            if (ev.HasFlag(GiantEvents.PunchHitFrame)) { combat.HitFrame(); DoPunch(); }
            if (ev.HasFlag(GiantEvents.RamStarted)) { bumpedThisDash = false; RamStarted?.Invoke(); }
            if (ev.HasFlag(GiantEvents.RamEnded)) RamEnded?.Invoke();
            if (ev.HasFlag(GiantEvents.Purify))
            {
                lastCharge = Motor.Charge;
                Purified?.Invoke(giant.ImpactPoint, Motor.PurifyRadius, Motor.Charge);
            }
            // Hitstop freezes the picture too (the hit frame itself is drawn first), with a shudder of the body.
            if (wasInHitstop && Motor.Hitstop > 0f) Shudder(); else Animate(dt);
            if (agua != null && WaterQuery != null)
            {
                // the torso is at the surface when the water reaches the chest but not the top of the head
                bool torso = InWater && WaterQuery(Center + Vector3.up * (BodySize.y * 0.4f)) == null;
                var hit = wake.Step(InWater, torso, Motor.Velocity, dt);
                if (hit.HasValue) WaterDisturbed?.Invoke(Center, hit.Value.splash, hit.Value.strength);
            }
        }

        // LD1: the cold water puts the core out while sinking.
        void DimCore(float k)
        {
            if (CoreMaterial == null || !CoreMaterial.HasProperty("_Emission")) return;
            if (!coreBaseSet) { coreBase = CoreMaterial.GetColor("_Emission"); coreBaseSet = true; }
            var c = coreBase * k * (anim != null ? anim.CoreGlow : 1f); c.a = coreBase.a; // breath and effort pulse the core
            CoreMaterial.SetColor("_Emission", c);
        }

        Vector3 Center => transform.position + new Vector3(0, BodySize.y * 0.5f, 0);
        Vector3 Half => new(BodySize.x * 0.5f - Skin, BodySize.y * 0.5f - Skin, 1.0f);

        /// <summary>Damage from a source at world x: knockback away from it, brief invulnerability.</summary>
        public bool TakeHit(float fromX, int amount)
        {
            Struck?.Invoke(Invulnerable <= 0f);
            if (Invulnerable > 0f) return false;
            Invulnerable = config.hurtInvulnerable;
            float dir = Mathf.Sign(transform.position.x - fromX); if (dir == 0) dir = -Motor.Facing;
            if (!(Gathering && SteadyHit != null && SteadyHit())) Motor.Knockback(new Vector2(dir * config.hurtKnockbackX, config.hurtKnockbackY));
            combat?.Hurt(dir == -Motor.Facing); // thrown back by a hit from the front, forward by one from behind
            Hurt?.Invoke(amount);
            return true;
        }

        // Bodies the giant can hit but walk through (bosses) are triggers: movement ignores them, punches find them.
        const QueryTriggerInteraction Ig = QueryTriggerInteraction.Ignore;

        bool IsGrounded() =>
            Motor.Velocity.y <= 0.01f && Physics.BoxCast(Center, Half, Vector3.down, out _, Quaternion.identity, 2f * Skin + 0.03f, solid, Ig);

        // TREPAR: a solid wall touching the body's side (+1 right, -1 left, 0 none). The probe box is a little shorter
        // than the body so the floor and the ceiling at a corner do not count as a wall.
        int WallTouch()
        {
            if ((Motor.Abilities & GiantAbilities.WallJump) == 0 || Motor.Grounded) return 0;
            var half = new Vector3(Half.x, Half.y - 0.25f, Half.z);
            const float probe = Skin + 0.05f;
            if (Physics.BoxCast(Center, half, Vector3.right, out _, Quaternion.identity, probe, solid, Ig)) return 1;
            if (Physics.BoxCast(Center, half, Vector3.left, out _, Quaternion.identity, probe, solid, Ig)) return -1;
            return 0;
        }

        readonly Collider[] bodyHits = new Collider[16];
        // The embestida passes through enemies and bosses (their bodies are triggers the movement ignores, the punch
        // finds); this tells the motor the body overlaps one, so the dash does not end inside it.
        bool InsideBody()
        {
            int n = Physics.OverlapBoxNonAlloc(Center, Half, bodyHits, Quaternion.identity, solid, QueryTriggerInteraction.Collide);
            for (int k = 0; k < n; k++)
                if (bodyHits[k] != null && bodyHits[k].isTrigger && bodyHits[k].GetComponentInParent<IDashBody>() != null) return true;
            return false;
        }

        // Ground (or a step's rock) under world x at the feet, for EdgeSlip: a probe that starts inside rock counts.
        bool FeetOnGround(float x)
        {
            var at = new Vector3(x, transform.position.y, transform.position.z);
            return Physics.Raycast(at + new Vector3(0f, 0.3f, 0f), Vector3.down, 0.5f, solid, Ig) ||
                   Physics.CheckSphere(at + new Vector3(0f, 0.15f, 0f), 0.05f, solid, Ig);
        }

        bool OverGround(float dx) =>
            Physics.Raycast(transform.position + new Vector3(dx, 0.3f, 0f), Vector3.down, 0.5f, solid, Ig);

        void MoveBody(Vector2 d)
        {
            Vector3 pos = transform.position;
            bool blockedX = false, blockedY = false;
            if (Mathf.Abs(d.x) > 1e-6f)
            {
                var dir = new Vector3(Mathf.Sign(d.x), 0, 0);
                if (Motor.Action == GiantAction.Ram && Physics.BoxCast(Center, Half, dir, out RaycastHit rh, Quaternion.identity, Mathf.Abs(d.x) + Skin + 0.1f, solid, Ig) &&
                    rh.collider.GetComponentInParent<IRammable>() is IRammable r)
                {
                    // ESQUIVE alone dashes but never breaks (roadmap 0ab): it stops at the wall with a thud; FUERZA breaks it.
                    if (Motor.CanBreak) { if (r.OnRammed(Motor.Facing)) { RamBroke?.Invoke(); Physics.SyncTransforms(); } }
                    else if (!bumpedThisDash) { bumpedThisDash = true; RamBumped?.Invoke(rh.point); }
                }
                if (Physics.BoxCast(Center, Half, dir, out RaycastHit hit, Quaternion.identity, Mathf.Abs(d.x) + Skin, solid, Ig))
                { d.x = Mathf.Sign(d.x) * Mathf.Max(0f, hit.distance - Skin); blockedX = true; }
                pos.x += d.x;
                transform.position = pos;
            }
            if (Mathf.Abs(d.y) > 1e-6f)
            {
                var dir = new Vector3(0, Mathf.Sign(d.y), 0);
                if (Physics.BoxCast(Center, Half, dir, out RaycastHit hit, Quaternion.identity, Mathf.Abs(d.y) + Skin, solid, Ig))
                { d.y = Mathf.Sign(d.y) * Mathf.Max(0f, hit.distance - Skin); blockedY = true; }
                pos.y += d.y;
                transform.position = pos;
            }
            if (blockedX || blockedY) Motor.Block(blockedX, blockedY && d.y >= 0f);
        }

        void DoPunch()
        {
            Vector3 p = giant.PunchPoint;
            var hits = Physics.OverlapBox(p, new Vector3(0.7f, 0.9f, 1.5f), Quaternion.identity, solid, QueryTriggerInteraction.Collide);
            bool any = false;
            foreach (var h in hits)
                if (h.GetComponentInParent<IPunchable>() is IPunchable target && target.OnPunched(p, Motor.Facing)) any = true;
            if (any) { Motor.RegisterHit(combat != null && combat.Heavy ? AnimConfig.combat.heavyHitstop : 0f); PunchConnected?.Invoke(p); }
            PunchResolved?.Invoke(p, any);
        }

        // ---------- procedural animation ----------
        void Animate(float dt)
        {
            var A = config.anim ?? new GiantAnimConfig();
            // The locomotion layers (GolemAnimator, Resources/golem-anim.json): idle, walk/run over planted feet, start,
            // stop and turn, takeoff, air, landing and follow-through. Actions, climbing and rests are layered on top.
            bool striking = Motor.Action is GiantAction.PunchWindup or GiantAction.PunchActive or GiantAction.PunchRecover;
            // free: the locomotion layers run (feet planted at the real speed): also under a strike, a ram and while
            // getting up from a rest (moving hurries the uncurl; the legs walk at once).
            bool free = (Motor.Action == GiantAction.Free || striking || Motor.Action == GiantAction.Ram) && !Dying && !Resting && SceneCurl < 0f && GatherCurl <= 0f && !Motor.Stomping;
            // The dash is one held pose (the ram move, golem-anim.json powers): the locomotion sees no run (its cycle at
            // dash speed would whirl the legs), so the feet stay under the body where the move puts them.
            bool dashing = Motor.Action == GiantAction.Ram;
            var ai = new GolemAnimInput
            {
                dt = dt, vx = dashing ? 0f : Motor.Velocity.x, vy = dashing ? 0f : Motor.Velocity.y, maxSpeed = config.maxSpeed, jumpSpeed = config.JumpSpeed,
                scale = Mathf.Max(0.1f, visualScale), facing = Motor.Facing, grounded = Motor.Grounded, free = free, acting = striking || dashing,
                jumped = animJumped, anticipate = anticipate, landed = animLanded, landSpeed = Motor.LastLandingSpeed,
                heavyLookSpeed = A.heavyLookSpeed, rise = Mathf.Max(0f, transform.position.y - launchY),
                crouchTime = A.jumpCrouchTime, releaseTime = A.jumpReleaseTime,
            };
            animJumped = animLanded = false;
            var p = anim.Step(ai);
            float holdY = anim.HoldY; bool snappy = anim.Snappy;
            // Combat on top: the strike (taking the arms off the locomotion swing), the hurt flinch, death and respawn.
            combat.Step(dt, Mathf.Abs(LastInput.move) > 0.3f || LastInput.jumpPressed, ref p);
            moves.Step(dt, ref p);
            // The golem living in the world (GolemLife, golem-anim.json life): gaze, gestures, tiredness, water, ledges.
            {
                bool still = Motor.Grounded && Mathf.Abs(Motor.Velocity.x) < 0.2f;
                float fx = Motor.Facing * BodySize.x;
                bool ledge = still && free && Motor.Action == GiantAction.Free && !OverGround(fx * 0.45f) && OverGround(-fx * 0.3f);
                interests.Clear();
                Vector2 head = transform.position + Vector3.up * (BodySize.y - 0.25f);
                GatherInterests?.Invoke(head, interests);
                var li = new LifeInput
                {
                    dt = dt, head = head, facing = Motor.Facing,
                    speed01 = Mathf.Abs(Motor.Velocity.x) / Mathf.Max(0.1f, config.maxSpeed),
                    grounded = Motor.Grounded, free = free && Motor.Action == GiantAction.Free && !rest.Waking,
                    acting = striking || moves.Playing != null || combat.Curl > 0f,
                    inWater = InWater, waterWalk = InWater && Motor.Grounded, health01 = Health01, ledge = ledge,
                    talking = TalkTarget.HasValue, talkTo = TalkTarget ?? Vector2.zero,
                    moving = Mathf.Abs(LastInput.move) > 0.3f || LastInput.jumpPressed || LastInput.punchPressed, room = RoomId,
                };
                life.Step(li, interests, ref p);
            }
            float dust = Mathf.Max(anim.Dust, combat.Dust);
            if (dust > 0f) Dust?.Invoke(transform.position, dust);
            // Facing: mirror the whole visual in x (the near arm stays on the camera side). The picture's facing lags the
            // motor's for the first half of a turnaround (the swing round); the hitboxes use the motor's at once.
            giant.transform.localScale = new Vector3(anim.VisualFacing * visualScale, visualScale, visualScale);

            // TREPAR: sliding down a wall, back to it: the back hand claws the rock behind at the wall's face (the body
            // box edge: touching, never sunk in), its elbow bent forward and down, away from the rock; the front hand
            // out for balance; knees up against the wall.
            if (Motor.WallSliding && Motor.Action == GiantAction.Free)
            {
                float wall = -(BodySize.x * 0.5f + A.wallSlideOffset) / Mathf.Max(0.1f, visualScale);
                // the clawing hand judders as it scrapes down (faster slide, harder); the far foot braces flat on the rock,
                // the near knee comes up ready to kick; the head looks down the drop.
                float scrape = Mathf.Clamp01(-Motor.Velocity.y / Mathf.Max(0.1f, config.wallSlideSpeed));
                float jud = (Mathf.PerlinNoise(clock * 18f, 3.1f) - 0.5f) * 0.12f * scrape;
                p.backHand = new Vector2(wall + 0.04f, 0.85f + jud); p.frontHand = new Vector2(0.7f, 0.3f - jud * 0.5f);
                p.elbowPole = new Vector3(0.3f, -1f, -0.4f); p.backElbowPole = new Vector3(0.7f, -1f, 0.35f);
                p.lean = 4f; p.legTuck = 14f; p.legSwing = 0f; p.headPitch += 8f; p.crouch = -0.06f;
                p.farFoot = new Vector2(wall * 0.5f + 0.25f, 0.3f); p.farToe = -25f; // sole against the wall
                p.nearFoot = new Vector2(0.12f, 0.42f); p.nearToe = 10f;
            }
            wallW = Mathf.MoveTowards(wallW, Motor.WallSliding && Motor.Action == GiantAction.Free ? 1f : 0f, dt * 10f);
            float at = Motor.ActionTime;
            switch (Motor.Action)
            {
                // PunchWindup / PunchActive / PunchRecover: the combat layer (GolemCombat, golem-anim.json combat).
                // Charging, Slam, Ram: the powers' moves (MovePlayer, golem-anim.json powers).
                case GiantAction.Climbing:
                    p = ClimbPose(A, dt);
                    break;
                // HeavyLanding: drawn by the animator's landing (it outlasts the control lock).
            }
            if (Motor.Action != GiantAction.Climbing) { climbMove = 0f; climbInit = false; }
            climbW = Mathf.MoveTowards(climbW, Motor.Action == GiantAction.Climbing ? 1f : 0f, dt * 8f);
            // Pisotón (pisoton.md § 3.9): the stomp move (tuck, dive feet first, impact) is a pose, never a scale.
            if (Motor.Stomping || dashing) snappy = true; // the whole fall (and the whole dash) lasts a few frames
            // The throw's wind-up and release last 60 ms (roadmap 0g): the usual blend would smooth them away.
            if (moves.Playing != null && (moves.Playing == AnimConfig.powers.throwAhead || moves.Playing == AnimConfig.powers.throwUp)) snappy = true;
            if (SceneCurl >= 0f || (GatherCurl > 0f && !Resting))
            {
                // A scene holds the curl (a seat half way: sitting up), or the core gathering.
                float k = SceneCurl >= 0f ? Mathf.SmoothStep(0f, 1f, SceneCurl) : Mathf.SmoothStep(0f, 1f, GatherCurl);
                CurlInto(ref p, k);
                rest.Stop();
            }
            else
            {
                // Resting at an altar: walk onto the seat, sit, curl into the shared stone, breathe; get up with the shared
                // unfolding (RestLayer, golem-anim.json rest).
                if (Resting && !rest.Resting) { rest.Begin(restFrom); restFrom = 0f; }
                else if (!Resting && rest.Resting) rest.End();
                rest.Step(dt, Mathf.Abs(LastInput.move) > 0.3f || LastInput.jumpPressed, ref p);
                if (rest.Curl > 0f) { CurlInto(ref p, rest.Curl); rest.AfterCurl(ref p); }
                snappy |= rest.Waking && Mathf.Abs(Motor.Velocity.x) > 0.5f;
            }
            if (combat.Curl > 0f) { CurlInto(ref p, combat.Curl); snappy |= combat.Dying && combat.Curl < 1f; }
            // Critically damped blend towards the wanted pose: no snaps between states, still fast (~40 ms).
            bool punching = Motor.Action == GiantAction.PunchWindup || Motor.Action == GiantAction.PunchActive;
            float b = 1f - Mathf.Exp(-dt * (punching || snappy ? PunchSharpness : PoseSharpness));
            if (!hasPose) { shown = p; hasPose = true; visualBase = giant.transform.localPosition; }
            shown.lean = Mathf.Lerp(shown.lean, p.lean, b);
            shown.crouch = Mathf.Lerp(shown.crouch, p.crouch, b);
            shown.legSwing = Mathf.Lerp(shown.legSwing, p.legSwing, b);
            shown.legTuck = Mathf.Lerp(shown.legTuck, p.legTuck, b);
            shown.frontHand = Vector2.Lerp(shown.frontHand, p.frontHand, b);
            shown.backHand = Vector2.Lerp(shown.backHand, p.backHand, b);
            shown.frontHandZ = Mathf.Lerp(shown.frontHandZ, p.frontHandZ, b);
            shown.backHandZ = Mathf.Lerp(shown.backHandZ, p.backHandZ, b);
            shown.elbowPole = Vector3.Lerp(shown.elbowPole, p.elbowPole, b);
            shown.backElbowPole = Vector3.Lerp(shown.backElbowPole, p.backElbowPole, b);
            shown.shrug = Mathf.Lerp(shown.shrug, p.shrug, b);
            shown.turn = Mathf.Lerp(shown.turn, p.turn, 1f - Mathf.Exp(-dt * TurnSharpness)); // the heavy body turns a bit slower
            shown.squash = p.squash; // weight curves are already continuous; smoothing would eat the fast crouch
            shown.hipX = Mathf.Lerp(shown.hipX, p.hipX, b);
            shown.twist = Mathf.Lerp(shown.twist, p.twist, b);
            shown.headPitch = Mathf.Lerp(shown.headPitch, p.headPitch, b);
            shown.headYaw = Mathf.Lerp(shown.headYaw, p.headYaw, b);
            shown.frontShoulder = Vector2.Lerp(shown.frontShoulder, p.frontShoulder, b);
            shown.backShoulder = Vector2.Lerp(shown.backShoulder, p.backShoulder, b);
            // Planted feet come straight from the planter: smoothing them would drag them along the ground.
            bool feetDirect = anim.FeetPlanted && free && !Motor.WallSliding && combat.Curl <= 0f;
            float fb = feetDirect ? 1f : b;
            shown.nearFoot = Vector2.Lerp(shown.nearFoot, p.nearFoot, fb);
            shown.farFoot = Vector2.Lerp(shown.farFoot, p.farFoot, fb);
            shown.nearToe = Mathf.Lerp(shown.nearToe, p.nearToe, fb);
            shown.farToe = Mathf.Lerp(shown.farToe, p.farToe, fb);
            float ls = Mathf.Max(1e-4f, transform.lossyScale.y), fs = Motor.Facing == 0 ? 1f : Motor.Facing;
            float vs = Mathf.Max(0.1f, visualScale) / ls;
            // On a vine the visible body steps in towards the vine plane (and centres its shoulders on it); collisions stay.
            float tw = Mathf.SmoothStep(0f, 1f, climbW);
            // Sliding down a wall the hunched back would sink into the rock: the visible body stands off it a little.
            float wallOff = A.wallSlideOffset * fs * Mathf.SmoothStep(0f, 1f, wallW) / ls;
            giant.transform.localPosition = drawnAt = visualBase + new Vector3(climbShift.x * vs * fs * tw + wallOff + rest.SlideOffset / ls, (holdY - SinkDepth) / ls, climbShift.y * vs * tw);
            // Concentrating: the whole stone trembles harder as the charge fills, hard left/right (reads at the pixel scale;
            // it used to be on the hands before the pose blend, which smoothed a 22 Hz shake away), and holds still for a
            // beat when a level is reached (roadmap 0l).
            if (Motor.Action == GiantAction.Charging && ChargeLevelNow == ChargeLevel.Deep && chargePauseT <= 0f) // roadmap 0s: only the deep level
            {
                var PW = AnimConfig.powers;
                float tr = (Mathf.Repeat(clock * PW.chargeTrembleRate, 1f) < 0.5f ? 1f : -1f) * PW.chargeTremble / ls;
                giant.transform.localPosition = drawnAt + new Vector3(tr, 0f, 0f);
            }
            var drawn = shown;
            drawn.turn -= anim.TurnYaw; // the turnaround swing (already eased, not smoothed again)
            giant.Apply(drawn); DrawnPose = drawn;
            giant.StepMoss(dt);
            DimCore((sink != null ? sink.Glow : 1f) * combat.Core * rest.Glow * CoreBoost);
            // Sliding down a wall: the clawing hand scrapes up the zone's dust.
            if (Motor.WallSliding && -Motor.Velocity.y > AnimConfig.powers.wallDustSpeed)
            {
                wallDustT -= dt;
                if (wallDustT <= 0f) { wallDustT = AnimConfig.powers.wallDustEvery; Dust?.Invoke(transform.position + new Vector3(Motor.WallDir * BodySize.x * 0.5f, BodySize.y * 0.6f, 0f), 0.05f); }
            }
            else wallDustT = 0f;
            // Invulnerable after a hit: the body blinks (hard on/off, reads at the pixel scale).
            bool visible = Invulnerable <= 0f || Dying || Mathf.Repeat(Invulnerable * A.hurtBlinkRate, 1f) < 0.5f;
            if (visible != shownVisible)
            {
                shownVisible = visible;
                renderers ??= giant.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers) if (r != null) r.enabled = visible;
            }
        }
        Renderer[] renderers; bool shownVisible = true;

        // Frozen in hitstop: the pose holds and the body shudders in place (translation only), harder on a heavy strike.
        void Shudder()
        {
            if (giant == null || !hasPose) return;
            var T = AnimConfig.combat;
            float amp = (combat != null && combat.Heavy ? T.heavyShake : T.hitShake) / Mathf.Max(1e-4f, transform.lossyScale.x);
            shudder = -shudder;
            giant.transform.localPosition = drawnAt + new Vector3(amp * shudder, 0f, 0f);
        }

        // Curled into a stone by k (0 as given .. 1 fully curled): the shared curl (GolemCurl, golem-anim.json curl).
        static void CurlInto(ref StoneGiant.GiantPose p, float k) => GolemCurl.Apply(ref p, k, AnimConfig.curl);

        static StoneGiant.GiantPose Blend(StoneGiant.GiantPose a, StoneGiant.GiantPose b, float t) => StoneGiant.GiantPose.Lerp(a, b, t);

        /// <summary>
        /// Hand-over-hand climb, hugging the vine (design/arte/golem-escalada.md): the body turns its back to the camera
        /// towards the vine plane and steps in to it, shoulders centred on the vine. Each hand holds a fixed height on
        /// the vine while the body rises past it (it slides down in body space exactly as fast as the body climbs) and
        /// lets go at about the head to reach above the other hand, off the vine and back on; climbing down mirrors
        /// it. Grips are kept in world space, so stopping leaves both hands where they hold and the heavy body hangs and
        /// breathes under them. Elbows bend down and out to their own side, away from the vine; a shoulder rises with
        /// its hand.
        /// </summary>
        StoneGiant.GiantPose ClimbPose(GiantAnimConfig A, float dt)
        {
            Vector2 v = Motor.Velocity;
            climbMove = Mathf.MoveTowards(climbMove, v.sqrMagnitude > 0.09f ? 1f : 0f, dt * 5f);
            float s = Mathf.Max(0.1f, visualScale), facing = Motor.Facing == 0 ? 1f : Motor.Facing;
            float turn = A.climbTurn, tr = turn * Mathf.Deg2Rad;
            float top = A.climbGripTop, low = Mathf.Min(A.climbGripLow, top - 0.3f), range = top - low;

            // The body's own reference (without this frame's visual shift): feet at model y = -1.5.
            Vector3 root = transform.TransformPoint(visualBase);
            float ToModelY(float worldY) => (worldY - root.y) / s - 1.5f;
            float ToWorldY(float modelY) => root.y + (modelY + 1.5f) * s;

            // Where the vine is, in the giant's own pre-turn x, and where its plane is in depth.
            float vine = 0f;
            if (VineCenterQuery != null && VineCenterQuery(BodyBounds) is float vx)
                vine = Mathf.Clamp((vx - root.x) / (facing * s), -0.8f, 0.8f);
            // Shoulders centred on the vine: their mid point is the shoulders' forward x (about 0.4 with the lean) turned
            // by the yaw.
            float mid = 0.4f * Mathf.Cos(tr);
            // The weight swings sideways under the hands (a pendulum kicked by each grip and by sideways starts) and sways
            // a little hanging still; the hands stay on the vine, so the body swings under them.
            var CT = AnimConfig.climb;
            float dvx = (v.x - lastVx) / s; lastVx = v.x;
            sway.Kick(-dvx * CT.swayMove);
            // the body hangs under the higher hand: a change of hand moves where it hangs and it swings over to it
            float target = CT.swayGrip * hangBeat;
            sway.x -= target - swayTarget; swayTarget = target;
            sway.Step(dt, CT.swayFreq, CT.swayDamping, CT.swayMax);
            float idleSway = Mathf.Sin(clock * 0.9f) * CT.swayIdle * (1f - climbMove);
            climbShift.x = Mathf.Clamp(vine - mid, -0.35f, 0.35f) + swayTarget + sway.x + idleSway;
            // In depth the hunched body is deep once turned (head and chest about climbChestDepth ahead of the root): it
            // steps in only as far as keeps its chest in front of the strands, and the fists close on the strands' front
            // (no further than climbHandDepth, the arms' comfortable reach).
            float plane = float.IsNaN(VinePlaneZ) ? float.NaN : (VinePlaneZ - root.z) / s;
            climbShift.y = float.IsNaN(plane) ? 0f : Mathf.Clamp(plane - A.climbChestDepth - 0.1f, 0f, 1f);
            float tw = Mathf.SmoothStep(0f, 1f, climbW);
            float vineL = vine - climbShift.x * tw; // the vine relative to the shifted body
            float vineD = float.IsNaN(plane) ? A.climbHandDepth : Mathf.Min(A.climbHandDepth, plane - climbShift.y * tw - 0.12f);

            if (!climbInit)
            {
                // Takes the vine: the near hand high, the far one lower, both already holding.
                climbInit = true;
                climbFeet.Reset(); sway.x = 0f; sway.v = 0f; sway.Kick(CT.swayMove * 2f * facing); hangBeat = swayTarget = 0f; climbSag = 1f; lastVx = v.x; // the grab: the weight drops and swings
                gripWorldY[0] = ToWorldY(top - 0.1f); gripWorldY[1] = ToWorldY(top - 0.55f * range);
                reaching[0] = reaching[1] = false;
            }

            float speed = Mathf.Abs(v.y) / s; // model units per second along the vine
            float reachTime = Mathf.Lerp(A.climbReachSlow, A.climbReachFast, Mathf.Clamp01(speed / (config.climbSpeed / s)));
            float[] rel = new float[2];
            for (int h = 0; h < 2; h++)
            {
                if (reaching[h])
                {
                    reachT[h] += dt / Mathf.Max(0.05f, reachTime);
                    if (reachT[h] >= 1f)
                    {
                        reaching[h] = false; gripWorldY[h] = ToWorldY(reachTo[h]);
                        climbSag = 1f; ClimbGrip?.Invoke(); // the weight drops onto the new grip
                    }
                }
                rel[h] = reaching[h] ? 0f : ToModelY(gripWorldY[h]);
            }
            // Let go of the hand that runs out of arm (only one hand travels at a time; the other always holds).
            if (!reaching[0] && !reaching[1])
            {
                if (v.y > 0.05f)
                {
                    int lo = rel[0] <= rel[1] ? 0 : 1;
                    if (rel[lo] < low) { reaching[lo] = true; reachT[lo] = 0f; reachFrom[lo] = rel[lo]; reachTo[lo] = top; }
                }
                else if (v.y < -0.05f)
                {
                    int hi = rel[0] >= rel[1] ? 0 : 1;
                    if (rel[hi] > top) { reaching[hi] = true; reachT[hi] = 0f; reachFrom[hi] = rel[hi]; reachTo[hi] = low + 0.3f * range; }
                }
                else if (climbMove < 0.05f)
                {
                    // Still on the vine: a hand left low (after a climb down) takes a new grip above the head, so the body
                    // hangs from both arms raised, never from a hand at the shoulder.
                    int lo = rel[0] <= rel[1] ? 0 : 1;
                    if (rel[lo] < A.climbHangLow) { reaching[lo] = true; reachT[lo] = 0f; reachFrom[lo] = rel[lo]; reachTo[lo] = top - (lo == 0 ? 0f : 0.2f); }
                }
            }
            climbSag = Mathf.MoveTowards(climbSag, 0f, dt / 0.22f);

            var p = StoneGiant.GiantPose.Idle;
            p.turn = turn; p.shrug = A.climbShrug;
            // Elbows down and out to each arm's own side, a little back towards the camera (never into the vine):
            // screen-lateral/depth directions turned into the body's facing space.
            p.elbowPole = StoneGiant.TurnedHand(turn, 0.55f, -1f, -0.5f);
            p.backElbowPole = StoneGiant.TurnedHand(turn, -0.55f, -1f, -0.5f);
            // One strand pair per cell: on a wide vine each hand holds its own pair (the outer cell centres, at most 0.5 m
            // out), on a single pair both hands hold it, just apart.
            float vineWidth = VineWidthQuery != null && VineWidthQuery(BodyBounds) is float vw ? vw : 1f;
            float spread = Mathf.Max(A.climbHandSpread, Mathf.Min(0.5f, (vineWidth - 1f) * 0.5f)) / s;
            float[] y = new float[2];
            for (int h = 0; h < 2; h++)
            {
                float side = h == 0 ? 1f : -1f, lat = vineL + side * spread, d = vineD - 0.04f;
                if (reaching[h])
                {
                    // Off the vine towards the camera and a little out, then on again above (or below) the other hand.
                    float e = Mathf.SmoothStep(0f, 1f, reachT[h]), arc = Mathf.Sin(Mathf.PI * e);
                    y[h] = Mathf.Lerp(reachFrom[h], reachTo[h], e);
                    d -= A.climbReachOff * arc; lat += side * 0.1f * arc;
                }
                else y[h] = Mathf.Clamp(rel[h], low - 0.3f, top + 0.15f); // past that the grip slides (never a locked arm)
                SetHand(ref p, h == 0, turn, lat, y[h], d);
            }

            float breath = Mathf.Sin(clock * A.hangBreathRate) * (1f - climbMove);
            // The weight hangs from the hands: lower when both are high, pulled in when one is low; a drop on each grip.
            float hang = Mathf.InverseLerp(low, top, Mathf.Max(y[0], y[1]));
            p.crouch = -0.04f - 0.06f * hang - A.climbGripSag * climbSag * climbSag + breath * A.hangBreath;
            p.lean = -7f - 3f * (1f - hang) + breath * 1.2f;
            // Knees a little bent towards the vine; the leg opposite the higher hand steps up (a ladder's contralateral beat).
            // Feet find holds on the vine (ClimbFeet): a holding foot stays put while the body climbs past it, the straight
            // leg steps up, one foot at a time; hanging still, one foot lets go and dangles.
            climbFeet.Step(dt, v.y * dt / s);
            p.legSwing = 0f; p.legTuck = 4f;
            p.nearFoot = climbFeet.Offset(0); p.farFoot = climbFeet.Offset(1);
            p.nearToe = climbFeet.Stepping[0] ? 20f : -8f; p.farToe = climbFeet.Stepping[1] ? 20f : -8f;
            p.crouch -= 0.6f * sway.x * sway.x; // the pendulum rises at the ends of its swing
            hangBeat = Mathf.Clamp((y[0] - y[1]) / range, -1f, 1f) * HangSide;
            // he looks up at the hand that is reaching for the next grip (the head leads the climb)
            float look = reaching[0] ? 1f : reaching[1] ? -1f : 0f;
            climbLook = Mathf.MoveTowards(climbLook, look, dt * 6f);
            p.headYaw += 14f * climbLook * HangSide; p.headPitch -= 10f * Mathf.Abs(climbLook);
            return p;
        }

        /// <summary>Puts a hand at a screen-lateral offset <paramref name="lateral"/> (giant-local x, before the turn),
        /// height <paramref name="y"/> and depth <paramref name="depth"/> towards the vine plane.</summary>
        static void SetHand(ref StoneGiant.GiantPose p, bool front, float turn, float lateral, float y, float depth)
        {
            Vector3 hnd = StoneGiant.TurnedHand(turn, lateral, y, depth);
            float shoulderZ = front ? StoneGiant.FrontShoulderZ : -StoneGiant.FrontShoulderZ;
            if (front) { p.frontHand = new Vector2(hnd.x, hnd.y); p.frontHandZ = hnd.z - shoulderZ; }
            else { p.backHand = new Vector2(hnd.x, hnd.y); p.backHandZ = hnd.z - shoulderZ; }
        }
    }
}
