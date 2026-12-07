using Nucleo.Gameplay;
using System.Collections.Generic;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// What <see cref="ZoneGame"/> needs from a boss (health bar, room lock/unlock). Implemented by
    /// <see cref="ForestGuardian"/>; <see cref="Guardian"/> can implement it with a one-word change so ZoneGame keeps a
    /// single boss field. <c>gameObject</c> and <c>transform</c> come from <see cref="MonoBehaviour"/>.
    /// </summary>
    public interface IZoneBoss : Nucleo.Movement.IDashBody
    {
        /// <summary>Health in [0, 100].</summary>
        float Health { get; }
        /// <summary>True once beaten.</summary>
        bool Defeated { get; }
        /// <summary>False while the boss waits, unaware of the hero; ZoneGame wakes it when the hero comes close (the
        /// fight, the gates and the health bar start then, not on entering the room).</summary>
        bool Engaged { get; set; }
        /// <summary>The boss's GameObject (destroyed when the room unloads).</summary>
        GameObject gameObject { get; }
        /// <summary>The boss's transform (feet).</summary>
        Transform transform { get; }
        /// <summary>The shared intro, title card, death beat and barriers: its JSON's <c>stage</c> block
        /// (<see cref="BossStageDef"/>, docs/enemigos.md "Entrada, muerte y barreras de los jefes").</summary>
        BossStageDef Stage { get; }
        /// <summary>The intro's roar: 0..1 how far into its roar pose (each boss uses its own raised windup or bellow);
        /// negative: no intro (its own idle). ZoneGame sets it every frame while the intro runs, before Engaged.</summary>
        float IntroRoar { get; set; }
        /// <summary>The boss's visual centre (world): the intro's camera frames it, the death burst comes out of it.</summary>
        Vector3 Focus { get; }
    }

    /// <summary>
    /// The guardian of the Bosque Hundido (B10, design/zonas/bosque-hundido.md "La jefa: Guardiana del bosque"): a huge
    /// doe made of roots, with an antler-tree, that moves across the whole arena. Numbers in
    /// Assets/Nucleo/Data/guardian-bosque.json (<see cref="ForestGuardianConfig"/>). Won by punching (design/concepto.md,
    /// "Decisión de combate (2026-12-02, tarde)"): no nodes, no stuns, no purifying mid-fight. Health thresholds only
    /// unlock attacks (66 %: spores, 33 %: ledge leap). At 0 % she lies down and, after <c>defeatPurifyDelay</c>, the
    /// purification plays by itself as the closing moment (clean bark, flowers on the antlers, altar).
    /// <para>Attacks (each telegraphed ≥ 1.1 s, each with a clear answer):</para>
    /// <list type="bullet">
    /// <item>Charge: paws the floor twice, a warning strip shows the run, then she runs low across the arena.
    /// Answer: stand on a stump (her hurtbox stays below 1.8 m) or jump it.</item>
    /// <item>Roots: rears up, the floor glows magenta along the line, then a root wave runs along the floor (slower than
    /// the hero's run). Answer: jump.</item>
    /// <item>Spores (from 66 %): shakes the antlers; slow magenta clouds sink and linger over marked spots. Answer: walk out.</item>
    /// <item>Ledge leap (from 33 %): leaps onto a ledge and makes roots erupt under the hero (marked first), then leaps
    /// down onto a marked spot. Answer: move off the marks, or bounce up on a mushroom and punch her.</item>
    /// </list>
    /// <para>State transitions:
    /// Idle → cfg.chargeWindup → Charging → cfg.chargeRecover → Idle;
    /// Idle → cfg.rootWindup → Idle; Idle → cfg.sporeWindup → cfg.sporeRecover → Idle;
    /// Idle → cfg.leapWindup → Leaping → Perched → cfg.leapWindup → Leaping → Idle;
    /// any → (health 0) Lying [via Leaping if perched] → (defeatPurifyDelay) Defeated (final).</para>
    /// Movement is by code (no physics body); a BoxCollider that follows the body makes her punchable and solid.
    /// </summary>
    public sealed class ForestGuardian : MonoBehaviour, IPunchable, IZoneBoss, IStompableBoss
    {
        // ------------------------------------------------------------------ tuning: Assets/Nucleo/Data/guardian-bosque.json
        ForestGuardianConfig cfg = new();
        const float StepProbe = 2.6f;               // she steps up onto obstacles lower than this (stumps): body geometry
        const float StepRiseSpeed = 5f, StepDropSpeed = 9f;
        const float HopMinRise = 0.35f, HopTime = 0.45f, HopArc = 0.6f;   // stepping onto a stump: a hop, not a lift

        // look
        const float BodyHeight = 2.15f;             // hind-hip pivot height (legs are 1.8 m)
        const float NeckBase = -30f, HeadBase = 15f;
        const float VisualZ = 0.3f;
        const float PoseSharpness = 8f;
        const float GaitRate = 2.2f;                // leg cycle radians per metre
        static readonly float[] GaitOffsets = { 0f, Mathf.PI, Mathf.PI, 0f }; // trot: diagonal pairs together
        static readonly float[] ProbeOffsets = { -1.4f, 1.4f };              // hind and front hooves

        // ------------------------------------------------------------------ state
        enum State { Idle, ChargeWindup, Charging, ChargeRecover, RootWindup, SporeWindup, SporeRecover, LeapWindup, Leaping, Perched, Lying, Defeated, Staggered }

        struct DoePose
        {
            public float rise, pitch, neck, head, gait, frontFold, backFold, shake, scrape;
            public static DoePose Lerp(DoePose a, DoePose b, float k) => new DoePose
            {
                rise = Mathf.Lerp(a.rise, b.rise, k), pitch = Mathf.Lerp(a.pitch, b.pitch, k), neck = Mathf.Lerp(a.neck, b.neck, k),
                head = Mathf.Lerp(a.head, b.head, k), gait = Mathf.Lerp(a.gait, b.gait, k), frontFold = Mathf.Lerp(a.frontFold, b.frontFold, k),
                backFold = Mathf.Lerp(a.backFold, b.backFold, k), shake = Mathf.Lerp(a.shake, b.shake, k), scrape = Mathf.Lerp(a.scrape, b.scrape, k),
            };
        }

        ZoneGame game;
        Material bark, barkDark, corrupt, warn, clean, bloom;
        float floorY, leftX, rightX, minX, maxX, homeX;
        Rect[] perches = new Rect[0];

        State st = State.Idle, leapNext;
        float stateT, nextAttack, flash, groundOffset, gaitPhase, dustT, fanClock, leapExtra;
        float hopT = -1f, hopFrom, hopTo;               // a hop up onto a stump (instead of rising like a lift)
        // QA (captures): -nucleoBossKillAt <s> fells her s seconds after she wakes; -nucleoBossHealth <h> wakes her at h.
        float killAt = -1f, awakeT;
        bool qaHealthSet;
        int facing = -1, phase, fans, chargeDir;
        /// <summary>Current fight phase (0 at the start; rises at each health threshold of the config).</summary>
        public int Phase => phase;
        bool colliderOn = true, sporesOut;
        float chargeEndX;
        Vector3 leapFrom, leapTo;
        State lastAttack = State.Idle;
        DoePose pose;

        Transform rig, body, neck, head, antlers;
        readonly Transform[] hips = new Transform[4], knees = new Transform[4], hooves = new Transform[4];
        MeshRenderer torso, haunch, chest, skull;
        BoxCollider solid;
        readonly List<Transform> flowers = new();
        readonly List<GameObject> live = new();
        readonly List<(float at, float x, int dir)> pendingRoots = new();
        // Arena mushrooms (design/combate/jefes-mecanicas.md, B10): rules in ForestArena, one SetaView per spot.
        ForestArena arena;
        readonly List<SetaView> setaViews = new();
        readonly List<GameObject> windupMarks = new();
        float setaCooldown;
        State qaForced = State.Idle;

        // ------------------------------------------------------------------ public API
        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True once beaten.</summary>
        public bool Defeated => st == State.Defeated;
        /// <inheritdoc/>
        public bool Engaged { get; set; }
        /// <inheritdoc/>
        public BossStageDef Stage => cfg?.stage ?? new BossStageDef();
        /// <inheritdoc/>
        public float IntroRoar { get; set; } = -1f;
        /// <inheritdoc/>
        public Vector3 Focus => BodyBounds.center + Vector3.up * 0.5f;
        /// <summary>World bounds of her body (torso, haunch, chest).</summary>
        public Bounds BodyBounds => torso != null ? RawBodyBounds() : new Bounds(transform.position + Vector3.up * 2f, new Vector3(4f, 3f, 2f));

        /// <summary>
        /// Builds the doe at its spawn point. Place the GameObject first at the feet (x, floor); z is forced to 0.
        /// </summary>
        /// <param name="g">The running zone (player position/bounds, hurt, shake, fx, boss-defeated callback).</param>
        /// <param name="barkMat">Body (root bark).</param>
        /// <param name="barkDarkMat">Legs, antlers, root strands, root-wave spikes.</param>
        /// <param name="corruptMat">Spores (magenta corruption).</param>
        /// <param name="warnMat">Floor telegraph marks.</param>
        /// <param name="cleanMat">Replaces every body material when she is purified (may be null).</param>
        /// <param name="floor">World y of the arena floor (her feet).</param>
        /// <param name="roomLeft">World x of the room's inner left wall.</param>
        /// <param name="roomRight">World x of the room's inner right wall.</param>
        /// <param name="ledges">World rects of the ledges she leaps to (top = <c>yMax</c>). Null or empty: no ledge leap.</param>
        /// <param name="bloomMat">Warm flowers that open on the antlers when she is purified (may be null).</param>
        /// <param name="config">Fight tuning (null: the defaults).</param>
        public void Build(ZoneGame g, Material barkMat, Material barkDarkMat, Material corruptMat, Material warnMat, Material cleanMat,
            float floor, float roomLeft, float roomRight, Rect[] ledges = null, Material bloomMat = null, ForestGuardianConfig config = null,
            Material setaCap = null, Material setaStem = null, Material setaSpot = null, Material soil = null)
        {
            cfg = config ?? new ForestGuardianConfig();
            arena = new ForestArena(cfg);
            qaForced = ZoneGame.QaArg("-nucleoBossAttack", "") switch
            {
                "charge" => State.ChargeWindup, "root" => State.RootWindup, "spore" => State.SporeWindup, "leap" => State.LeapWindup, _ => State.Idle,
            };
            if (setaCap != null)
                for (int i = 0; i < arena.Spots.Count; i++)
                {
                    var v = new GameObject("ArenaSeta").AddComponent<SetaView>();
                    v.Build(arena.Spots[i].x, floor, cfg.setaWidth, cfg.setaHeight, setaCap, setaStem ?? setaCap, setaSpot ?? setaCap, soil ?? barkDarkMat, 1300 + i * 31);
                    setaViews.Add(v);
                }
            nextAttack = cfg.firstAttackDelay;
            game = g; bark = barkMat; barkDark = barkDarkMat; corrupt = corruptMat; warn = warnMat; clean = cleanMat; bloom = bloomMat;
            floorY = floor; leftX = roomLeft; rightX = roomRight;
            perches = ledges ?? new Rect[0];
            minX = leftX + cfg.arenaMargin; maxX = rightX - cfg.arenaMargin;
            if (maxX < minX) minX = maxX = (leftX + rightX) * 0.5f;
            transform.position = new Vector3(transform.position.x, floor, 0f);
            homeX = Mathf.Clamp(transform.position.x, minX, maxX);
            BuildRig();
            var col = new GameObject("Solid");
            col.transform.SetParent(transform, false);
            solid = col.AddComponent<BoxCollider>();
            solid.isTrigger = true; // punches land, the player passes through
            Apply(pose);
            UpdateCollider();
        }

        /// <summary>The Pisotón came down on her (pisoton.md § 3.5): a punch's rules (from above she stumbles, B10 rule 6)
        /// with the stomp's damage.</summary>
        public BossBlow OnStomped(Bounds foot, int facing) => OnPunched(foot.center, facing) ? BossBlow.Hit : BossBlow.None;

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facingOfPuncher)
        {
            if (Defeated || st == State.Lying || game == null) return false;
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.BossBlowDamage(cfg.punchDamage) : cfg.punchDamage; // Nudillos de magma; vetas: Nudo, Vidrio, Eco del puño (or the Pisotón's)
            Health = Mathf.Max(0f, Health - dmg);
            zg?.NotePunchLanded();
            Debug.Log($"[ForestGuardian] punched -{dmg:F2} health={Health:F2}");
            flash = 0.12f;
            if (Health <= 0f) { Fall(); return true; }
            // From above after a mushroom bounce (jefes-mecanicas.md, B10 rule 6): she stumbles, the attack she was
            // preparing is lost.
            if (arena != null && arena.TryStagger(game.PlayerPosition.y, BodyBounds.center.y, Interruptible)) Stagger();
            int next = cfg.PhaseFor(Health);
            if (next > phase)
            {
                // a new phase: a shudder and a bellow, no pause in the fight
                phase = next;
                game.Shake(0.15f);
                Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", transform.position, 0.5f);
            }
            return true;
        }

        // ------------------------------------------------------------------ fight logic
        // Health 0: she goes down at once (hazards gone); the purification closes the fight a moment later.
        void Fall()
        {
            ClearAttacks();
            game.Shake(0.25f);
            if (transform.position.y > floorY + 0.5f) StartLeap(new Vector3(Mathf.Clamp(transform.position.x, minX, maxX), floorY, 0f), State.Lying, 0f);
            else Enter(State.Lying);
            colliderOn = false; // the body lies as scenery: it must not wall off the arena after the fight
        }

        // The closing moment: the corruption leaves her (clean bark, flowers), the altar appears.
        void Purify()
        {
            Enter(State.Defeated);
            if (clean != null)
                foreach (var r in rig.GetComponentsInChildren<MeshRenderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = clean;
                    r.sharedMaterials = ms;
                }
            if (bloom != null)
                foreach (var f in flowers) { f.GetComponent<MeshRenderer>().sharedMaterial = bloom; f.localScale = Vector3.one * 1.8f; }
            game.OnBossDefeated();
        }

        void Enter(State s) { st = s; stateT = 0f; sporesOut = false; }

        bool Interruptible => st is State.Idle or State.ChargeWindup or State.Charging or State.ChargeRecover or State.RootWindup or State.SporeWindup or State.SporeRecover;

        void Stagger()
        {
            if (st is State.ChargeWindup or State.Charging or State.RootWindup)
            {
                foreach (var m in windupMarks) if (m != null) Destroy(m);
                pendingRoots.Clear();
            }
            windupMarks.Clear();
            colliderOn = true;
            Enter(State.Staggered);
            game.Shake(0.22f);
            game.Fx.Play("hit-spark", BodyBounds.center + Vector3.up * 0.6f, 1.6f, false, -1.3f);
            game.Fx.Play("dust-poof", new Vector3(transform.position.x, floorY, 0f), 1.2f);
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", transform.position, 0.55f);
            Debug.Log("[ForestGuardian] staggered from above");
        }

        /// <summary>Name of the current state (logs and captures).</summary>
        public string StateName => st.ToString();

        // The arena mushrooms: sprouting (never under the hero or inside her), the bounce, the flight that may stagger.
        void TickSetas(float dt)
        {
            if (arena == null) return;
            var pb = game.PlayerBounds; var bb = BodyBounds;
            arena.Tick(dt, phase, (x0, x1) => (pb.max.x > x0 && pb.min.x < x1) || (bb.max.x > x0 && bb.min.x < x1), st == State.Lying || st == State.Defeated);
            setaCooldown -= dt;
            if (game.PlayerGrounded && setaCooldown < 0.15f) arena.NoteGrounded(); // not on the bounce's own frames
            var feet = game.PlayerPosition;
            // Coming down on her back after a bounce: a hit from above (it may stagger her) and a hop off, like the beetle.
            if (st != State.Lying && st != State.Defeated && arena.LandsOnHer(feet.x, pb.extents.x, feet.y, game.PlayerVelocity.y, bb.min.x, bb.max.x, bb.max.y))
            {
                Debug.Log($"[ForestGuardian] landed on from above x={feet.x:F1} y={feet.y:F2}");
                OnPunched(feet, facing);
                game.StompBounce(cfg.landHopSpeed);
                game.Fx.Play("dust-poof", new Vector3(feet.x, bb.max.y, 0f), 0.8f);
                Nucleo.Audio.NucleoAudio.Current?.Play("punch_hit", feet, 0.8f);
            }
            for (int i = 0; i < arena.Spots.Count; i++)
            {
                var s = arena.Spots[i];
                if (i < setaViews.Count && setaViews[i] != null) setaViews[i].Show(s.phase, arena.BulgeK(s), arena.GrowK(s), s.t);
                if (setaCooldown > 0f || !arena.Launches(s, feet.x, pb.extents.x, feet.y, floorY)) continue;
                if (!game.TryBounce()) continue;
                setaCooldown = Mathf.Max(0.3f, game.BounceCooldown);
                arena.NoteBounce();
                if (i < setaViews.Count && setaViews[i] != null) setaViews[i].Squash();
                game.Fx.Play("dust-poof", new Vector3(s.x, floorY + cfg.setaHeight, 0f), 0.5f);
                Nucleo.Audio.NucleoAudio.Current?.Play("land", new Vector3(s.x, floorY, 0f), 0.8f, 0.2f);
            }
        }

        void ChooseAttack(Vector3 player)
        {
            float x = transform.position.x;
            int dir = player.x >= x ? 1 : -1;
            var options = new List<State>();
            float end = dir > 0 ? rightX - cfg.chargeEndMargin : leftX + cfg.chargeEndMargin;
            if ((end - x) * dir >= cfg.chargeMinRun && Mathf.Abs(player.x - x) <= cfg.chargeMaxRange) options.Add(State.ChargeWindup);
            options.Add(State.RootWindup);
            if (phase >= 1) options.Add(State.SporeWindup);
            if (phase >= 2 && perches.Length > 0) options.Add(State.LeapWindup);
            bool forced = options.Contains(qaForced);
            if (options.Count > 1) options.Remove(lastAttack);
            var pick = forced ? qaForced : options[Random.Range(0, options.Count)];
            windupMarks.Clear();
            lastAttack = pick;
            facing = dir;
            switch (pick)
            {
                case State.ChargeWindup:
                    chargeDir = dir; chargeEndX = end;
                    Mark((x + end) * 0.5f, Mathf.Abs(end - x) + 3f, cfg.chargeWindup);
                    Enter(State.ChargeWindup);
                    break;
                case State.RootWindup:
                    AddRoots(x, dir);
                    Enter(State.RootWindup);
                    break;
                case State.SporeWindup:
                    Nucleo.Audio.NucleoAudio.Current?.Play("boss_rain_warning", transform.position, 0.8f);
                    Enter(State.SporeWindup);
                    break;
                case State.LeapWindup:
                {
                    // the ledge farther from the hero, so the root fan matters
                    Rect best = perches[0];
                    foreach (var r in perches) if (Mathf.Abs(r.center.x - player.x) > Mathf.Abs(best.center.x - player.x)) best = r;
                    var to = new Vector3(best.center.x - PerchSide(best) * 0.4f, best.yMax, 0f);
                    Mark(to.x, 4f, cfg.leapWindup, best.yMax);
                    PrepareLeap(to, State.Perched);
                    break;
                }
            }
        }

        void PrepareLeap(Vector3 to, State next) { leapTo = to; leapNext = next; Enter(State.LeapWindup); }

        void StartLeap(Vector3 to, State next, float arcExtra)
        {
            leapFrom = transform.position; leapTo = to; leapNext = next;
            if (Mathf.Abs(to.x - leapFrom.x) >= 0.2f) facing = to.x >= leapFrom.x ? 1 : -1;
            leapExtra = arcExtra;
            colliderOn = false;
            Enter(State.Leaping);
        }

        void Land()
        {
            colliderOn = true;
            // land with weight: she sinks on all four and springs back (the pose eases out of this)
            pose.rise = -0.45f; pose.frontFold = Mathf.Max(pose.frontFold, 0.45f); pose.backFold = Mathf.Max(pose.backFold, 0.55f); pose.pitch = -6f; pose.neck = -18f;
            game.Shake(0.18f);
            game.Fx.Play("heavy-landing", new Vector3(transform.position.x, transform.position.y, 0f));
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", transform.position, 0.9f);
            if (st == State.Leaping && leapNext != State.Lying && game.PlayerBounds.Intersects(HurtBounds(99f))) game.HurtPlayer(transform.position.x, cfg.damage);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null) return;
            float dt = Time.deltaTime;
            stateT += dt; flash -= dt;
            if (Engaged && st != State.Lying && st != State.Defeated && Health > 0f) QaTick(dt);
            Vector3 player = game.PlayerPosition;
            Vector3 pos = transform.position;
            var target = new DoePose { head = Mathf.Sin(Time.time * 1.1f) * 3f };
            float vx = 0f;
            bool onFloor = true, probe = false;
            ReleasePendingRoots();
            TickSetas(dt);

            switch (st)
            {
                case State.Idle:
                {
                    if (!Engaged)
                    {
                        // dormant: grazes in place until the hero comes close; the intro's bellow rears her up on the
                        // hind legs (the root attack's rise) with the antlers shaking, turned to the hero
                        if (IntroRoar > 0f)
                        {
                            float rk = IntroRoar;
                            facing = player.x >= pos.x ? 1 : -1;
                            target.pitch = 22f * rk; target.frontFold = 0.5f * rk; target.neck = 14f * rk; target.backFold = 0.15f * rk;
                            target.head = -12f * rk; target.shake = rk;
                        }
                        break;
                    }
                    int side = player.x >= pos.x ? 1 : -1;
                    float want = Mathf.Clamp(player.x - side * cfg.keepDistance, minX, maxX);
                    float d = want - pos.x;
                    if (Mathf.Abs(d) > cfg.keepTolerance) { vx = Mathf.Sign(d) * cfg.trotSpeed; facing = (int)Mathf.Sign(d); target.gait = 1f; }
                    else facing = side;
                    probe = true;
                    nextAttack -= dt;
                    if (nextAttack <= 0f) ChooseAttack(player);
                    break;
                }
                case State.ChargeWindup:
                {
                    facing = chargeDir;
                    // two scrapes of the front hoof, then the antlers go down
                    float s1 = Pulse(stateT, 0.1f, 0.5f), s2 = Pulse(stateT, 0.55f, 0.95f);
                    target.scrape = Mathf.Max(s1, s2);
                    if (Crossed(0.3f, dt) || Crossed(0.75f, dt)) Scrape();
                    if (stateT > 0.95f) { target.neck = -45f; target.head = -25f; target.pitch = -6f; target.rise = -0.15f; }
                    if (stateT >= cfg.chargeWindup) { colliderOn = false; Enter(State.Charging); }
                    break;
                }
                case State.Charging:
                    facing = chargeDir;
                    vx = chargeDir * cfg.chargeSpeed;
                    target.gait = 1.5f; target.neck = -45f; target.head = -25f; target.pitch = -6f; target.rise = -0.15f;
                    if ((dustT -= dt) <= 0f) { dustT = 0.2f; game.Fx.Play("dust-poof", new Vector3(pos.x - chargeDir * 1.5f, floorY, 0f), 0.5f, chargeDir > 0); }
                    if (game.PlayerBounds.Intersects(HurtBounds(cfg.chargeHurtHeight))) game.HurtPlayer(pos.x - chargeDir, cfg.damage);
                    break;
                case State.ChargeRecover:
                    target.pitch = stateT < 0.5f ? -10f : 0f; target.neck = -20f; target.head = -10f;
                    vx = chargeDir * Mathf.Max(0f, cfg.chargeSpeed * 0.3f * (1f - stateT / 0.4f));
                    if (stateT > 0.6f) facing = player.x >= pos.x ? 1 : -1;
                    if (stateT >= cfg.chargeRecover) { Enter(State.Idle); nextAttack = cfg.attackGap; }
                    break;
                case State.RootWindup:
                    if (stateT < cfg.rootWindup - 0.1f) { target.pitch = 22f; target.frontFold = 0.5f; target.neck = 10f; target.backFold = 0.15f; }
                    else { target.pitch = -4f; target.neck = -15f; }
                    if (stateT >= cfg.rootWindup + cfg.rootRecover) { Enter(State.Idle); nextAttack = cfg.attackGap; }
                    break;
                case State.SporeWindup:
                    target.shake = 1f; target.neck = -10f; target.head = -15f;
                    if (stateT >= cfg.sporeWindup && !sporesOut) { sporesOut = true; SpawnSpores(player.x); Enter(State.SporeRecover); }
                    break;
                case State.SporeRecover:
                    target.shake = Mathf.Max(0f, 1f - stateT * 2f);
                    if (stateT >= cfg.sporeRecover) { Enter(State.Idle); nextAttack = cfg.attackGap; }
                    break;
                case State.LeapWindup:
                    onFloor = pos.y <= floorY + 0.5f;
                    facing = leapTo.x >= pos.x ? 1 : -1;
                {
                    // anticipation: she sinks onto her haunches more and more, chest up, head low and eyes on the target,
                    // with a last quick dip just before the spring (a deer gathering itself, not a statue lifting)
                    float w = Mathf.Clamp01(stateT / Mathf.Max(0.01f, cfg.leapWindup));
                    float dip = Mathf.Clamp01((w - 0.8f) / 0.2f);
                    target.rise = -0.2f - 0.3f * w - 0.15f * dip; target.pitch = 4f + 10f * w; target.frontFold = 0.2f + 0.15f * w;
                    target.backFold = 0.35f + 0.45f * w + 0.2f * dip; target.neck = -6f - 14f * w; target.head = -6f * w; target.scrape = w < 0.6f ? Mathf.Abs(Mathf.Sin(stateT * 9f)) * 0.5f : 0f;
                    if (stateT >= cfg.leapWindup) StartLeap(leapTo, leapNext, 0f);
                }
                    break;
                case State.Leaping:
                {
                    onFloor = false;
                    float k = Mathf.Clamp01(stateT / cfg.leapTime);
                    float arc = (cfg.leapArc + leapExtra) * 4f * k * (1f - k);
                    if (Mathf.Abs(leapTo.y - leapFrom.y) < 0.5f && leapExtra <= 0f) arc *= 0.6f;
                    var p = Vector3.Lerp(leapFrom, leapTo, k); p.y += arc;
                    pos = p;
                    // the body follows the flight: nose up on the way up, down on the way down (from the arc's slope), so
                    // even a near-vertical leap to a ledge reads as a spring and not as a statue lifted straight up
                    float archH = (cfg.leapArc + leapExtra) * (Mathf.Abs(leapTo.y - leapFrom.y) < 0.5f && leapExtra <= 0f ? 0.6f : 1f);
                    float dy = (leapTo.y - leapFrom.y) + archH * 4f * (1f - 2f * k), dx = Mathf.Max(1.5f, Mathf.Abs(leapTo.x - leapFrom.x));
                    target.pitch = Mathf.Clamp(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg * 0.7f, -30f, 38f);
                    if (k < 0.18f)
                    {   // push-off: hind legs straighten behind her, front legs snap up under the chest, neck reaches
                        target.backFold = 0f; target.frontFold = 0.85f; target.neck = 12f; target.head = -8f; target.rise = 0.15f;
                    }
                    else if (k < 0.68f)
                    {   // flight: legs gathered, a slight stretch of the neck towards where she lands
                        target.backFold = 0.65f; target.frontFold = 0.75f; target.neck = 6f - 12f * (k - 0.18f) * 2f; target.head = -4f;
                    }
                    else
                    {   // descent: front legs reach for the ground, hind legs still tucked, head comes up to look ahead
                        target.frontFold = 0.05f; target.backFold = 0.55f; target.neck = -2f; target.head = 6f;
                    }
                    if (k >= 1f)
                    {
                        pos = leapTo; transform.position = pos;
                        Land();
                        var next = leapNext;
                        Enter(next);
                        if (next == State.Perched) { fans = 0; fanClock = 0.4f; }
                        if (next == State.Idle) nextAttack = cfg.attackGap;
                    }
                    break;
                }
                case State.Perched:
                    onFloor = false;
                    facing = player.x >= pos.x ? 1 : -1;
                    fanClock -= dt;
                    if (fanClock > cfg.eruptLife + cfg.fanGap) { target.pitch = 18f; target.frontFold = 0.4f; target.neck = 8f; }
                    if (fanClock <= 0f)
                    {
                        if (fans < cfg.fanBursts) { SpawnFan(player.x); fans++; fanClock = cfg.fanWindup + cfg.eruptLife + cfg.fanGap; }
                        else
                        {
                            var to = new Vector3(Mathf.Clamp(player.x, minX, maxX), floorY, 0f);
                            Mark(to.x, 4.5f, cfg.leapWindup);
                            PrepareLeap(to, State.Idle);
                        }
                    }
                    break;
                case State.Staggered:
                {
                    // the front legs buckle, the head drops, the antlers shake: the punish window the bounce earned
                    float sk = Mathf.Clamp01(stateT / 0.15f) * (1f - Mathf.Clamp01((stateT - cfg.staggerTime + 0.3f) / 0.3f));
                    target.rise = -0.45f * sk; target.frontFold = 0.7f * sk; target.pitch = -14f * sk; target.neck = -35f * sk; target.head = 15f * sk; target.shake = 0.6f * sk;
                    if (stateT >= cfg.staggerTime) { Enter(State.Idle); nextAttack = cfg.attackGap; }
                    break;
                }
                case State.Lying:
                    if (stateT >= cfg.defeatPurifyDelay) Purify();
                    goto case State.Defeated;
                case State.Defeated:
                    target.rise = -1.25f; target.frontFold = 1f; target.backFold = 1f; target.neck = -30f; target.head = 10f;
                    if (st == State.Defeated || stateT > 0.6f) { target.neck = -40f; target.head = 20f; }
                    break;
            }

            // move
            pos.x = Mathf.Clamp(pos.x + vx * dt, leftX + 1f, rightX - 1f);
            if (st == State.Charging && (pos.x - chargeEndX) * chargeDir >= 0f)
            {
                pos.x = chargeEndX;
                colliderOn = true;
                game.Shake(0.1f);
                game.Fx.Play("dust-poof", new Vector3(pos.x + chargeDir * 1.5f, floorY, 0f), 1f, chargeDir < 0);
                Enter(State.ChargeRecover);
            }
            if (onFloor)
            {
                float hind = 0f, front = 0f;
                if (probe) GroundHeights(pos.x, out hind, out front);
                float want = Mathf.Max(hind, front);
                if (hopT < 0f && want - groundOffset > HopMinRise)
                {   // a real step up: she hops onto it (gather, spring, tuck, land), never a straight lift
                    hopT = 0f; hopFrom = groundOffset; hopTo = want;
                }
                if (hopT >= 0f)
                {
                    hopT += dt;
                    float k = Mathf.Clamp01(hopT / HopTime);
                    float lift = HopArc + (hopTo - hopFrom) * 0.35f;
                    groundOffset = Mathf.Lerp(hopFrom, hopTo, Mathf.SmoothStep(0f, 1f, k)) + lift * 4f * k * (1f - k);
                    if (k < 0.2f) { target.backFold = 0.75f; target.frontFold = 0.3f; target.rise = -0.25f; target.pitch += 8f; }
                    else if (k < 0.75f) { target.backFold = 0.55f; target.frontFold = 0.8f; target.pitch += 16f * (1f - (k - 0.2f) / 0.55f) - 4f; target.neck = 8f; target.gait = 0f; }
                    else { target.frontFold = 0.1f; target.backFold = 0.45f; target.pitch -= 6f; target.gait = 0f; }
                    if (k >= 1f) { hopT = -1f; groundOffset = hopTo; pose.rise = -0.22f; game.Fx.Play("dust-poof", new Vector3(pos.x, floorY + hopTo, 0f), 0.6f, facing < 0); }
                }
                else
                {
                    // down a step: quick, like a drop; small bumps: follow them
                    groundOffset = Mathf.MoveTowards(groundOffset, want, (want < groundOffset ? StepDropSpeed : StepRiseSpeed) * dt);
                    // on uneven ground the body tilts with it: front hooves higher, chest up
                    if (probe) target.pitch += Mathf.Clamp(Mathf.Atan2(front - hind, ProbeOffsets[1] - ProbeOffsets[0]) * Mathf.Rad2Deg, -22f, 22f);
                }
                pos.y = floorY + groundOffset;
            }
            else { groundOffset = 0f; hopT = -1f; }
            pos.z = 0f;
            transform.position = pos;

            // pose
            if (flash > 0f) target.pitch += 5f;
            pose = DoePose.Lerp(pose, target, 1f - Mathf.Exp(-(st == State.Leaping ? PoseSharpness * 2f : PoseSharpness) * dt));
            gaitPhase += Mathf.Abs(vx) * GaitRate * dt;
            Apply(pose);

            UpdateCollider();
        }

        bool Crossed(float mark, float dt) => stateT >= mark && stateT - dt < mark;

        // -nucleoBossHealth / -nucleoBossKillAt (captures), counted from her wake.
        void QaTick(float dt)
        {
            if (!qaHealthSet)
            {
                qaHealthSet = true;
                if (float.TryParse(ZoneGame.QaArg("-nucleoBossHealth", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) && h > 0f)
                    { Health = Mathf.Min(Health, h); phase = Mathf.Max(phase, cfg.PhaseFor(Health)); }
                float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            }
            awakeT += dt;
            if (killAt > 0f && awakeT >= killAt) { Health = 0f; Fall(); }
        }
        static float Pulse(float t, float a, float b) => t < a || t > b ? 0f : Mathf.Sin((t - a) / (b - a) * Mathf.PI);

        void Scrape()
        {
            var hoof = hooves[0].position;
            game.Fx.Play("dust-poof", new Vector3(hoof.x, floorY, 0f), 0.5f, facing < 0);
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", hoof, 0.3f);
            game.Shake(0.04f);
        }

        // Height (above the floor) of whatever she would stand on: lets her hop onto stumps while trotting.
        // ground under the hind and the front hooves (relative to the floor), in world x order: hind is behind her
        void GroundHeights(float x, out float hind, out float front)
        {
            float a = ProbeAt(x + ProbeOffsets[0]), b = ProbeAt(x + ProbeOffsets[1]);
            if (facing >= 0) { hind = a; front = b; } else { hind = b; front = a; }
        }

        float ProbeAt(float x)
        {
            float best = 0f;
            var origin = new Vector3(x, floorY + StepProbe, 0f);
            foreach (var h in Physics.RaycastAll(origin, Vector3.down, StepProbe + 0.1f, 1, QueryTriggerInteraction.Ignore))
                if (h.collider != solid && !h.collider.transform.IsChildOf(transform)) best = Mathf.Max(best, h.point.y - floorY);
            return Mathf.Clamp(best, 0f, StepProbe);
        }


        // +1 if the arena (room centre) is to the right of the ledge, else -1.
        int PerchSide(Rect r) => (leftX + rightX) * 0.5f >= r.center.x ? 1 : -1;

        // ------------------------------------------------------------------ attacks
        // Hazards live at the scene root: when the room unloads (death, door) they must go with the boss.
        void OnDestroy() { ClearAttacks(); foreach (var v in setaViews) if (v != null) Destroy(v.gameObject); setaViews.Clear(); }

        void ClearAttacks()
        {
            foreach (var g in live) if (g != null) Destroy(g);
            live.Clear();
            pendingRoots.Clear();
        }

        // A flat warning strip on the floor (or at height y), removed after `seconds`.
        void Mark(float centerX, float width, float seconds, float y = float.NaN)
        {
            var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(mark.GetComponent<Collider>());
            mark.GetComponent<MeshRenderer>().sharedMaterial = warn;
            mark.transform.position = new Vector3(centerX, (float.IsNaN(y) ? floorY : y) + 0.03f, 0f);
            mark.transform.localScale = new Vector3(Mathf.Max(0.5f, width), 0.06f, 2.5f);
            Destroy(mark, seconds);
            live.Add(mark);
            windupMarks.Add(mark);
        }

        // Telegraphs a root wave from x toward dir; it is released cfg.rootWindup later.
        void AddRoots(float x, int dir)
        {
            float start = x + dir * 2.2f;
            float end = dir > 0 ? rightX - 0.5f : leftX + 0.5f;
            if ((end - start) * dir < 1f) return;
            Mark((start + end) * 0.5f, Mathf.Abs(end - start), cfg.rootWindup);
            pendingRoots.Add((Time.time + cfg.rootWindup, start, dir));
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_rain_warning", new Vector3(start, floorY, 0f), 0.5f);
        }

        void ReleasePendingRoots()
        {
            for (int i = pendingRoots.Count - 1; i >= 0; i--)
            {
                var (at, x, dir) = pendingRoots[i];
                if (Time.time < at) continue;
                pendingRoots.RemoveAt(i);
                float end = dir > 0 ? rightX - 0.5f : leftX + 0.5f;
                var go = new GameObject("RootWave");
                go.transform.position = new Vector3(x, floorY + 0.4f, 0f);
                for (int k = 0; k < 3; k++)
                {
                    var s = new GameObject("Root");
                    s.transform.SetParent(go.transform, false);
                    s.transform.localPosition = new Vector3(-dir * k * 0.35f, -0.4f, (k - 1) * 0.4f);
                    s.transform.localRotation = Quaternion.Euler(0f, 0f, -dir * (15f + k * 8f));
                    s.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(820 + k, 1.3f - k * 0.2f, 0.22f);
                    s.AddComponent<MeshRenderer>().sharedMaterial = barkDark;
                }
                go.AddComponent<Hazard>().Init(game, new Vector3(dir * cfg.rootSpeed, 0f, 0f), Mathf.Abs(end - x) / cfg.rootSpeed, leftX, rightX);
                live.Add(go);
                game.Shake(0.12f);
                game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1f);
                Nucleo.Audio.NucleoAudio.Current?.Play("boss_shockwave", new Vector3(x, floorY, 0f), 0.8f);
            }
        }

        void SpawnSpores(float px)
        {
            float fall = (cfg.sporeStartHeight - cfg.sporeHoverHeight) / cfg.sporeFallSpeed;
            for (int i = 0; i < cfg.sporeCount; i++)
            {
                float x = Mathf.Clamp(px + (i - (cfg.sporeCount - 1) * 0.5f) * cfg.sporeSpacing, leftX + 1f, rightX - 1f);
                var go = new GameObject("Spores");
                go.transform.position = new Vector3(x, floorY + cfg.sporeStartHeight, 0f);
                var vis = new GameObject("Cloud").transform;
                vis.SetParent(go.transform, false);
                for (int k = 0; k < 4; k++)
                {
                    var c = new GameObject("Puff");
                    c.transform.SetParent(vis, false);
                    c.transform.localPosition = new Vector3(ProcMesh.Hash(i, k, 0, 31) * 0.5f, ProcMesh.Hash(i, k, 1, 31) * 0.4f, ProcMesh.Hash(i, k, 2, 31) * 0.3f);
                    c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(840 + i * 4 + k, Vector3.one * (0.6f + 0.15f * k), 1, 0.3f);
                    c.AddComponent<MeshRenderer>().sharedMaterial = corrupt;
                }
                go.AddComponent<DoeHazard>().Init(game, new Vector3(cfg.sporeRadius, cfg.sporeRadius, 1f), cfg.sporeArm, fall + cfg.sporeLinger,
                    new Vector3(0f, -cfg.sporeFallSpeed, 0f), floorY + cfg.sporeHoverHeight, vis, false);
                live.Add(go);
                Mark(x, cfg.sporeRadius * 2f, fall + cfg.sporeLinger);
            }
            Nucleo.Audio.NucleoAudio.Current?.Play("crystal_fall", transform.position + Vector3.up * 4f, 0.5f);
        }

        // From a ledge: roots erupt under the hero and to both sides, marked first.
        void SpawnFan(float px)
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = Mathf.Clamp(px + i * cfg.fanSpacing, leftX + 1f, rightX - 1f);
                Mark(x, 1.4f, cfg.fanWindup);
                var go = new GameObject("RootEruption");
                go.transform.position = new Vector3(x, floorY + 0.8f, 0f);
                var vis = new GameObject("Roots").transform;
                vis.SetParent(go.transform, false);
                vis.localPosition = new Vector3(0f, -0.8f, 0f);
                for (int k = 0; k < 3; k++)
                {
                    var s = new GameObject("Root");
                    s.transform.SetParent(vis, false);
                    s.transform.localPosition = new Vector3((k - 1) * 0.3f, 0f, (k - 1) * 0.3f);
                    s.transform.localRotation = Quaternion.Euler(0f, 0f, (k - 1) * 14f);
                    s.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(860 + k, 1.7f - Mathf.Abs(k - 1) * 0.4f, 0.24f);
                    s.AddComponent<MeshRenderer>().sharedMaterial = barkDark;
                }
                go.AddComponent<DoeHazard>().Init(game, new Vector3(0.6f, 0.8f, 1f), cfg.fanWindup, cfg.fanWindup + cfg.eruptLife, Vector3.zero, float.NegativeInfinity, vis, true);
                live.Add(go);
            }
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_rain_warning", new Vector3(px, floorY, 0f), 0.6f);
        }

        // ------------------------------------------------------------------ body
        Bounds RawBodyBounds()
        {
            var b = torso.bounds;
            b.Encapsulate(haunch.bounds);
            b.Encapsulate(chest.bounds);
            return b;
        }

        // Body + head, cut to `height` above her feet (the charge passes under a hero on a stump).
        Bounds HurtBounds(float height)
        {
            var b = RawBodyBounds();
            b.Encapsulate(skull.bounds);
            float bottom = transform.position.y, top = Mathf.Min(b.max.y, bottom + height);
            var min = new Vector3(b.min.x, bottom, -1f);
            var max = new Vector3(b.max.x, Mathf.Max(bottom + 0.1f, top), 1f);
            var r = new Bounds(); r.SetMinMax(min, max);
            return r;
        }

        void UpdateCollider()
        {
            solid.enabled = colliderOn;
            var b = RawBodyBounds();
            solid.transform.position = new Vector3(b.center.x, b.center.y, 0f);
            solid.size = new Vector3(b.size.x * 0.9f, b.size.y * 0.9f, 3f);
        }

        void Apply(DoePose p)
        {
            rig.localScale = new Vector3(facing, 1f, 1f);
            float bob = Mathf.Abs(Mathf.Sin(gaitPhase * 2f)) * 0.08f * Mathf.Clamp01(p.gait);
            rig.localPosition = new Vector3(0f, p.rise + bob, VisualZ);
            body.localRotation = Quaternion.Euler(0f, 0f, p.pitch);
            neck.localRotation = Quaternion.Euler(0f, 0f, NeckBase + p.neck);
            head.localRotation = Quaternion.Euler(0f, 0f, HeadBase + p.head);
            antlers.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 30f) * p.shake * 8f, 0f, Mathf.Sin(Time.time * 23f) * p.shake * 10f);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float ph = gaitPhase + GaitOffsets[i];
                float swing = Mathf.Sin(ph) * 30f * p.gait;
                float bend = Mathf.Max(0f, Mathf.Sin(ph + 1f)) * 40f * p.gait;
                float fold = front ? p.frontFold : p.backFold;
                float hip = swing + fold * (front ? 10f : 70f);
                float knee = (front ? -bend : bend) + fold * (front ? -95f : -150f);
                if (!front) hip -= p.pitch * 0.8f;          // hind legs stay under her when she rears
                if (i == 0) { hip -= p.scrape * 35f; knee -= p.scrape * 30f; }
                hips[i].localRotation = Quaternion.Euler(0f, 0f, hip);
                knees[i].localRotation = Quaternion.Euler(0f, 0f, knee);
            }
        }

        Transform Bone(string name, Transform parent, Vector3 localPos, float rotZ = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            return t;
        }

        static MeshRenderer Part(Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3 euler = default)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }

        // Doe modelled facing +x with feet at y = 0; the rig is mirrored in x to face left.
        void BuildRig()
        {
            rig = Bone("DoeRig", transform, new Vector3(0f, 0f, VisualZ));
            body = Bone("Body", rig, new Vector3(-1.3f, BodyHeight, 0f));                 // pivot at the hind hips
            torso = Part(body, ProcMesh.Rock(901, new Vector3(3.4f, 1.35f, 1.3f), 1, 0.2f), bark, new Vector3(1.3f, 0.1f, 0f));
            haunch = Part(body, ProcMesh.Rock(902, new Vector3(1.5f, 1.5f, 1.4f), 1, 0.22f), bark, new Vector3(0.2f, 0.15f, 0f));
            chest = Part(body, ProcMesh.Rock(903, new Vector3(1.6f, 1.7f, 1.4f), 1, 0.22f), bark, new Vector3(2.5f, 0.05f, 0f));
            for (int k = 0; k < 5; k++)                                                    // root strands along the flank
                Part(body, ProcMesh.Spike(910 + k, 1.7f, 0.13f), barkDark,
                    new Vector3(0.1f + k * 0.65f, 0.25f + ProcMesh.Hash(k, 0, 0, 9) * 0.25f, -0.62f), new Vector3(0f, 0f, -78f - k * 4f));
            for (int k = 0; k < 3; k++)                                                    // ridge of the back
                Part(body, ProcMesh.Spike(915 + k, 0.8f, 0.16f), barkDark, new Vector3(0.4f + k * 0.9f, 0.65f, 0f), new Vector3(0f, 0f, 55f));

            neck = Bone("Neck", body, new Vector3(2.9f, 0.5f, 0f), NeckBase);
            Part(neck, ProcMesh.Rock(904, new Vector3(0.65f, 1.6f, 0.6f), 1, 0.2f), bark, new Vector3(0f, 0.7f, 0f));
            head = Bone("Head", neck, new Vector3(0f, 1.4f, 0f), HeadBase);
            skull = Part(head, ProcMesh.Rock(905, new Vector3(1.15f, 0.6f, 0.55f), 1, 0.18f), bark, new Vector3(0.4f, 0f, 0f));
            Part(head, ProcMesh.Rock(906, new Vector3(0.5f, 0.35f, 0.4f), 1, 0.18f), barkDark, new Vector3(0.95f, -0.1f, 0f));
            foreach (float z in new[] { -0.22f, 0.22f })
                Part(head, ProcMesh.Spike(907 + (z > 0 ? 1 : 0), 0.45f, 0.1f), barkDark, new Vector3(-0.05f, 0.2f, z), new Vector3(z * 80f, 0f, 60f));

            // antler-tree: two beams leaning back, tines forking up, dim flowers at the tips
            antlers = Bone("Antlers", head, new Vector3(0.15f, 0.25f, 0f));
            int seed = 0;
            foreach (float z in new[] { -0.25f, 0.25f })
            {
                var beamRot = Quaternion.Euler(z * 40f, 0f, 22f);
                Part(antlers, ProcMesh.Spike(920 + seed++, 2.0f, 0.13f), barkDark, new Vector3(0f, 0f, z), beamRot.eulerAngles);
                for (int j = 0; j < 3; j++)
                {
                    var at = new Vector3(0f, 0f, z) + beamRot * new Vector3(0f, 0.55f + j * 0.5f, 0f);
                    float tilt = -30f + j * 18f;
                    Part(antlers, ProcMesh.Spike(930 + seed++, 0.9f - j * 0.15f, 0.08f), barkDark, at, new Vector3(z * 30f, 0f, tilt));
                    var tip = at + Quaternion.Euler(z * 30f, 0f, tilt) * new Vector3(0f, 0.9f - j * 0.15f, 0f);
                    flowers.Add(Part(antlers, ProcMesh.Rock(950 + seed, Vector3.one * 0.18f, 0, 0.2f), barkDark, tip).transform);
                }
            }

            // legs: hip → thigh → knee → shin → hoof. 0 front-near, 1 front-far, 2 back-near, 3 back-far (near = -z, camera side)
            Vector3[] hipAt = { new(2.5f, -0.35f, -0.35f), new(2.5f, -0.35f, 0.35f), new(0.15f, -0.35f, -0.35f), new(0.15f, -0.35f, 0.35f) };
            for (int i = 0; i < 4; i++)
            {
                hips[i] = Bone("Hip" + i, body, hipAt[i]);
                Part(hips[i], ProcMesh.Rock(960 + i, new Vector3(0.45f, 1.0f, 0.45f), 1, 0.18f), i < 2 ? bark : barkDark, new Vector3(0f, -0.45f, 0f));
                knees[i] = Bone("Knee" + i, hips[i], new Vector3(0f, -0.9f, 0f));
                Part(knees[i], ProcMesh.Rock(970 + i, new Vector3(0.28f, 0.95f, 0.28f), 1, 0.15f), barkDark, new Vector3(0f, -0.42f, 0f));
                hooves[i] = Bone("Hoof" + i, knees[i], new Vector3(0f, -0.85f, 0f));
                Part(hooves[i], ProcMesh.Rock(980 + i, new Vector3(0.36f, 0.22f, 0.4f), 1, 0.12f), barkDark, new Vector3(0.05f, 0f, 0f));
            }

        }

    }

    /// <summary>
    /// A damaging zone with an arming delay: spores that sink and linger, or roots that pop out of the floor after their
    /// warning. Hurts the hero (1) while armed and overlapping. <c>visual</c> is optional.
    /// </summary>
    public sealed class DoeHazard : MonoBehaviour
    {
        ZoneGame game; Vector3 half, velocity; float t, armAt, life, stopY; Transform visual; bool popUp;

        /// <summary>
        /// Sets it up. <paramref name="halfExtents"/>: hurtbox half size around the transform; <paramref name="arm"/>: seconds
        /// before it hurts; <paramref name="lifetime"/>: total seconds; <paramref name="v"/>: drift (stops falling at
        /// <paramref name="stop"/>); <paramref name="pop"/>: the visual is hidden until armed, then springs up.
        /// </summary>
        public void Init(ZoneGame g, Vector3 halfExtents, float arm, float lifetime, Vector3 v, float stop, Transform vis, bool pop)
        {
            game = g; half = halfExtents; armAt = arm; life = lifetime; velocity = v; stopY = stop; visual = vis; popUp = pop;
            if (visual != null && popUp) visual.localScale = new Vector3(1f, 0.001f, 1f);
        }

        void Update()
        {
            if (game == null) return;
            float dt = Time.deltaTime;
            t += dt;
            if (t >= life) { Destroy(gameObject); return; }
            var p = transform.position + velocity * dt;
            if (velocity.y < 0f && p.y < stopY) p.y = stopY;
            transform.position = p;
            if (visual != null)
            {
                if (popUp)
                {
                    float k = t < armAt ? 0.001f : Mathf.Clamp01((t - armAt) / 0.12f) * Mathf.Clamp01((life - t) / 0.2f);
                    visual.localScale = new Vector3(1f, Mathf.Max(0.001f, k), 1f);
                }
                else
                {
                    visual.localScale = Vector3.one * Mathf.Clamp01((life - t) / 0.5f) * (1f + Mathf.Sin(t * 3f) * 0.06f);
                    visual.Rotate(0f, 40f * dt, 0f);
                }
            }
            if (t >= armAt && game.PlayerBounds.Intersects(new Bounds(p, half * 2f))) game.HurtPlayer(p.x, 1);
        }
    }
}
