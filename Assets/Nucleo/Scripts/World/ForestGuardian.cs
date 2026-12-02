using System.Collections.Generic;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// What <see cref="ZoneGame"/> needs from a boss (health bar, purify hook, room lock/unlock). Implemented by
    /// <see cref="ForestGuardian"/>; <see cref="Guardian"/> can implement it with a one-word change so ZoneGame keeps a
    /// single boss field. <c>gameObject</c> and <c>transform</c> come from <see cref="MonoBehaviour"/>.
    /// </summary>
    public interface IZoneBoss
    {
        /// <summary>Health in [0, 100].</summary>
        float Health { get; }
        /// <summary>True while a node is exposed (the HUD shows it).</summary>
        bool Exposed { get; }
        /// <summary>True once beaten.</summary>
        bool Defeated { get; }
        /// <summary>False while the boss waits, unaware of the hero; ZoneGame wakes it when the hero comes close (the
        /// fight, the gates and the health bar start then, not on entering the room).</summary>
        bool Engaged { get; set; }
        /// <summary>A purifying slam landed at <paramref name="at"/>.</summary>
        void OnPurify(Vector3 at, float radius, float charge);
        /// <summary>The boss's GameObject (destroyed when the room unloads).</summary>
        GameObject gameObject { get; }
        /// <summary>The boss's transform (feet).</summary>
        Transform transform { get; }
    }

    /// <summary>
    /// The guardian of the Bosque Hundido (B10, design/zonas/bosque-hundido.md "La jefa: Guardiana del bosque"): a huge
    /// doe made of roots, with an antler-tree, that moves across the whole arena. Same rules as <see cref="Guardian"/>:
    /// punches take health; at 66 % and 33 % she is stunned and a magenta node is exposed — no more damage until it is
    /// purified with a charged slam (≥ <see cref="NodeCharge"/>); at 0 % the last node; purifying it ends the fight.
    /// <para>Attacks (each telegraphed ≥ 1.1 s, each with a clear answer for a slow, heavy hero):</para>
    /// <list type="bullet">
    /// <item>Charge: paws the floor twice, a warning strip shows the run, then she runs low across the arena.
    /// Answer: stand on a stump (her hurtbox stays below 1.8 m) or jump it.</item>
    /// <item>Roots: rears up, the floor glows magenta along the line, then a root wave runs along the floor. Answer: jump.</item>
    /// <item>Spores (from phase 2): shakes the antlers; slow magenta clouds sink and linger over marked spots. Answer: walk out.</item>
    /// <item>Ledge leap (phase 3): leaps onto a ledge and makes roots erupt under the hero (marked first), then leaps
    /// down onto a marked spot. Answer: move off the marks, or bounce up on a mushroom and punch her.</item>
    /// </list>
    /// <para>Stuns: 66 % kneels in the centre (chest node, ground level). 33 % hooks her antlers by a ledge with the head
    /// lowered toward the ledge top: the forehead node is out of reach from the floor and only a slam from the ledge
    /// (reached by bouncing on the mushroom) within <see cref="HighNodeReach"/> breaks it. 0 % lies down (back node).</para>
    /// <para>State transitions:
    /// Idle → ChargeWindup → Charging → ChargeRecover → Idle;
    /// Idle → RootWindup → Idle; Idle → SporeWindup → SporeRecover → Idle;
    /// Idle → LeapWindup → Leaping → Perched → LeapWindup → Leaping → Idle;
    /// any fighting state → (threshold reached) Stagger [via Leaping if perched] → Kneel | Hooked | Lying;
    /// Kneel → (time out or node purified) Idle; Hooked → (node purified) Leaping → Idle; Lying → (node purified) Defeated.</para>
    /// Movement is by code (no physics body); a BoxCollider that follows the body makes her punchable and solid.
    /// </summary>
    public sealed class ForestGuardian : MonoBehaviour, IPunchable, IZoneBoss
    {
        // ------------------------------------------------------------------ tuning (to move to data later)
        /// <summary>Charge a slam needs to break an exposed node.</summary>
        public const float NodeCharge = 0.4f;
        /// <summary>Health lost per punch (of 100).</summary>
        public const float PunchDamage = 9f;
        /// <summary>Max distance (m, in the play plane) from the slam's impact point to the forehead node while she is
        /// hooked by the ledge. Small on purpose: only a slam on the ledge reaches it.</summary>
        public const float HighNodeReach = 2.5f;
        /// <summary>Health thresholds that stun her and expose a node (chest, forehead, back).</summary>
        static readonly float[] Thresholds = { 66f, 33f, 0f };
        const float NodeReachSlack = 0.5f;           // low nodes: same rule as Guardian (radius + slack)
        const int ContactDamage = 1;

        // movement
        const float TrotSpeed = 3.2f;               // slower than the hero (5.2)
        const float StaggerSpeed = 6f;              // stumbling to her stun spot (harmless)
        const float KeepDistance = 6f;              // she likes to stand this far from the hero
        const float KeepTolerance = 1.5f;
        const float ArenaMargin = 14f;              // trot range: [left + margin, right - margin] (clear of ledges/mushrooms)
        const float StepProbe = 2.6f;               // she steps up onto obstacles lower than this (stumps)
        const float StepRiseSpeed = 5f;

        // attack rhythm
        const float FirstAttackDelay = 2.5f;
        const float AttackGap = 2.2f;
        const float AttackGapExposed = 3.0f;

        // charge
        const float ChargeWindup = 1.4f;            // two scrapes, then the head goes down
        const float ChargeSpeed = 11f;
        const float ChargeEndMargin = 16.5f;        // she stops this far from the room edge (before the mushrooms)
        const float ChargeHurtHeight = 1.8f;        // below a 2 m stump top
        const float ChargeRecover = 1.3f;           // skid + panting: the punish window
        const float ChargeMaxRange = 16f;
        const float ChargeMinRun = 4f;

        // roots
        const float RootWindup = 1.2f;
        const float RootSpeed = 6.5f;
        const float RootRecover = 1.0f;

        // spores
        const int SporeCount = 3;
        const float SporeWindup = 1.2f;
        const float SporeSpacing = 4f;
        const float SporeStartHeight = 5.5f;
        const float SporeFallSpeed = 1.4f;
        const float SporeHoverHeight = 1.2f;
        const float SporeLinger = 2.5f;
        const float SporeRadius = 0.8f;
        const float SporeArm = 0.5f;
        const float SporeRecover = 0.8f;

        // ledge leap and root fan
        const float LeapWindup = 1.2f;
        const float LeapTime = 0.9f;
        const float LeapArc = 3.5f;
        const int FanBursts = 2;
        const float FanWindup = 1.2f;
        const float FanSpacing = 3f;
        const float EruptLife = 0.6f;
        const float FanGap = 0.8f;

        // stuns
        const float KneelTime = 4.5f;
        const float HookNodeOffsetX = 1.6f;         // forehead this far out from the ledge's inner edge…
        const float HookNodeLift = 0.6f;            // …and this far above its top
        const float HookMoveSpeed = 6f;
        const float HookAttackGap = 3.4f;

        // look
        const float BodyHeight = 2.15f;             // hind-hip pivot height (legs are 1.8 m)
        const float NeckBase = -30f, HeadBase = 15f;
        const float VisualZ = 0.3f;
        const float PoseSharpness = 8f;
        const float GaitRate = 2.2f;                // leg cycle radians per metre
        static readonly float[] GaitOffsets = { 0f, Mathf.PI, Mathf.PI, 0f }; // trot: diagonal pairs together
        static readonly float[] ProbeOffsets = { -1.4f, 1.4f };              // hind and front hooves

        // ------------------------------------------------------------------ state
        enum State { Idle, ChargeWindup, Charging, ChargeRecover, RootWindup, SporeWindup, SporeRecover, LeapWindup, Leaping, Perched, Stagger, Kneel, Hooked, Lying, Defeated }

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
        float stateT, nextAttack = FirstAttackDelay, flash, groundOffset, gaitPhase, dustT, hookAtk, fanClock, leapExtra;
        int facing = -1, phase, fans, chargeDir;
        bool exposed, colliderOn = true, hookFallback, sporesOut;
        float chargeEndX, staggerX;
        Vector3 leapFrom, leapTo;
        Vector2 hookTarget;
        State lastAttack = State.Idle;
        DoePose pose;

        Transform rig, body, neck, head, antlers;
        readonly Transform[] hips = new Transform[4], knees = new Transform[4], hooves = new Transform[4];
        MeshRenderer torso, haunch, chest, skull;
        BoxCollider solid;
        readonly List<Transform> nodes = new();
        readonly List<Transform> flowers = new();
        readonly List<GameObject> live = new();
        readonly List<(float at, float x, int dir)> pendingRoots = new();

        // ------------------------------------------------------------------ public API
        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True once beaten.</summary>
        public bool Defeated => st == State.Defeated;
        /// <inheritdoc/>
        public bool Engaged { get; set; }
        /// <summary>True while a node is exposed (the HUD shows it).</summary>
        public bool Exposed => exposed;
        /// <summary>World bounds of her body (torso, haunch, chest).</summary>
        public Bounds BodyBounds => torso != null ? RawBodyBounds() : new Bounds(transform.position + Vector3.up * 2f, new Vector3(4f, 3f, 2f));

        /// <summary>
        /// Builds the doe at its spawn point. Place the GameObject first at the feet (x, floor); z is forced to 0.
        /// </summary>
        /// <param name="g">The running zone (player position/bounds, hurt, shake, fx, boss-defeated callback).</param>
        /// <param name="barkMat">Body (root bark).</param>
        /// <param name="barkDarkMat">Legs, antlers, root strands, root-wave spikes.</param>
        /// <param name="corruptMat">Nodes and spores (magenta corruption).</param>
        /// <param name="warnMat">Floor telegraph marks.</param>
        /// <param name="cleanMat">Replaces every body material when she is purified (may be null).</param>
        /// <param name="floor">World y of the arena floor (her feet).</param>
        /// <param name="roomLeft">World x of the room's inner left wall.</param>
        /// <param name="roomRight">World x of the room's inner right wall.</param>
        /// <param name="ledges">World rects of the ledges she leaps to and hooks beside (top = <c>yMax</c>). Null or
        /// empty: no ledge leap, and the 33 % stun falls back to a kneel with the head down.</param>
        /// <param name="bloomMat">Warm flowers that open on the antlers when she is purified (may be null).</param>
        public void Build(ZoneGame g, Material barkMat, Material barkDarkMat, Material corruptMat, Material warnMat, Material cleanMat,
            float floor, float roomLeft, float roomRight, Rect[] ledges = null, Material bloomMat = null)
        {
            game = g; bark = barkMat; barkDark = barkDarkMat; corrupt = corruptMat; warn = warnMat; clean = cleanMat; bloom = bloomMat;
            floorY = floor; leftX = roomLeft; rightX = roomRight;
            perches = ledges ?? new Rect[0];
            minX = leftX + ArenaMargin; maxX = rightX - ArenaMargin;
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

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facingOfPuncher)
        {
            if (Defeated || game == null) return false;
            if (exposed) { flash = 0.05f; return true; } // the blow glances off
            Health = Mathf.Max(0f, Health - PunchDamage * (ZoneGame.Current != null ? ZoneGame.Current.PunchDamageMult : 1f));
            flash = 0.12f;
            if (phase < Thresholds.Length && Health <= Thresholds[phase])
            {
                Health = Thresholds[phase];
                BeginStun();
            }
            return true;
        }

        /// <summary>A purifying slam landed (same contract as <see cref="Guardian.OnPurify"/>).</summary>
        public void OnPurify(Vector3 at, float radius, float charge)
        {
            if (Defeated || !exposed || game == null) return;
            var n = nodes[phase];
            Vector2 d = (Vector2)(n.position - at);
            bool high = phase == 1 && !hookFallback; // the forehead node: only from the ledge, even before she hooks
            float reach = high ? Mathf.Min(HighNodeReach, radius + NodeReachSlack) : radius + NodeReachSlack;
            if (d.magnitude > reach) return;
            if (charge < NodeCharge)
            {
                flash = 0.1f; game.Shake(0.05f);
                Nucleo.Audio.NucleoAudio.Current?.Play("resist", n.position, 0.7f);
                return;
            }
            game.Fx.Play("node-break", n.position, 1f, false, -1.4f);
            Nucleo.Audio.NucleoAudio.Current?.Play("node_break", n.position);
            foreach (Transform c in n) c.gameObject.AddComponent<Chunk>().velocity = new Vector3(Random.Range(-4f, 4f), Random.Range(3f, 7f), 0f);
            n.DetachChildren();
            Destroy(n.gameObject);
            game.Shake(0.25f);
            exposed = false;
            phase++;
            if (phase >= Thresholds.Length) { Fall(); return; }
            if (st == State.Leaping && leapNext == State.Stagger) leapNext = State.Idle;
            if (st == State.Hooked)
                StartLeap(new Vector3(Mathf.Clamp(transform.position.x, minX, maxX), floorY, 0f), State.Idle, 0.5f);
            else if (st == State.Kneel || st == State.Stagger) Enter(State.Idle);
            nextAttack = 2.0f;
        }

        // ------------------------------------------------------------------ fight logic
        void BeginStun()
        {
            exposed = true;
            ClearAttacks();
            game.Shake(0.15f);
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", transform.position, 0.5f);
            colliderOn = true;
            hookFallback = false;
            float x = transform.position.x;
            switch (phase)
            {
                case 0: staggerX = homeX; break;
                case 1:
                    if (perches.Length == 0) { hookFallback = true; staggerX = homeX; break; }
                    var r = NearestPerch(x);
                    int side = PerchSide(r);
                    float edge = side > 0 ? r.xMax : r.xMin;
                    hookTarget = new Vector2(edge + side * HookNodeOffsetX, r.yMax + HookNodeLift);
                    staggerX = Mathf.Clamp(hookTarget.x + side * 2.1f, leftX + 2f, rightX - 2f);
                    break;
                default: staggerX = Mathf.Clamp(x, minX, maxX); break;
            }
            if (transform.position.y > floorY + 0.5f) StartLeap(new Vector3(Mathf.Clamp(x, minX, maxX), floorY, 0f), State.Stagger, 0f);
            else Enter(State.Stagger);
        }

        void EnterStun()
        {
            if (!exposed) { Enter(State.Idle); return; } // purified on the way
            if (phase == 0 || (phase == 1 && hookFallback)) Enter(State.Kneel);
            else if (phase == 1) { Enter(State.Hooked); facing = -PerchSide(NearestPerch(hookTarget.x)); hookAtk = HookAttackGap; }
            else Enter(State.Lying);
            game.Shake(0.2f);
            game.Fx.Play("heavy-landing", new Vector3(transform.position.x, floorY, 0f));
        }

        void Fall()
        {
            Enter(State.Defeated);
            ClearAttacks();
            colliderOn = false; // the body lies as scenery: it must not wall off the arena after the fight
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

        void ChooseAttack(Vector3 player)
        {
            float x = transform.position.x;
            int dir = player.x >= x ? 1 : -1;
            var options = new List<State>();
            float end = dir > 0 ? rightX - ChargeEndMargin : leftX + ChargeEndMargin;
            if ((end - x) * dir >= ChargeMinRun && Mathf.Abs(player.x - x) <= ChargeMaxRange) options.Add(State.ChargeWindup);
            options.Add(State.RootWindup);
            if (phase >= 1) options.Add(State.SporeWindup);
            if (phase >= 2 && perches.Length > 0) options.Add(State.LeapWindup);
            if (options.Count > 1) options.Remove(lastAttack);
            var pick = options[Random.Range(0, options.Count)];
            lastAttack = pick;
            facing = dir;
            switch (pick)
            {
                case State.ChargeWindup:
                    chargeDir = dir; chargeEndX = end;
                    Mark((x + end) * 0.5f, Mathf.Abs(end - x) + 3f, ChargeWindup);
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
                    Mark(to.x, 4f, LeapWindup, best.yMax);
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
            game.Shake(0.18f);
            game.Fx.Play("heavy-landing", new Vector3(transform.position.x, transform.position.y, 0f));
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", transform.position, 0.9f);
            if (!exposed && game.PlayerBounds.Intersects(HurtBounds(99f))) game.HurtPlayer(transform.position.x, ContactDamage);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null) return;
            float dt = Time.deltaTime;
            stateT += dt; flash -= dt;
            Vector3 player = game.PlayerPosition;
            Vector3 pos = transform.position;
            var target = new DoePose { head = Mathf.Sin(Time.time * 1.1f) * 3f };
            float vx = 0f;
            bool onFloor = true, probe = false;
            ReleasePendingRoots();

            switch (st)
            {
                case State.Idle:
                {
                    if (!Engaged) break; // dormant: grazes in place until the hero comes close
                    int side = player.x >= pos.x ? 1 : -1;
                    float want = Mathf.Clamp(player.x - side * KeepDistance, minX, maxX);
                    float d = want - pos.x;
                    if (Mathf.Abs(d) > KeepTolerance) { vx = Mathf.Sign(d) * TrotSpeed; facing = (int)Mathf.Sign(d); target.gait = 1f; }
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
                    if (stateT >= ChargeWindup) { colliderOn = false; Enter(State.Charging); }
                    break;
                }
                case State.Charging:
                    facing = chargeDir;
                    vx = chargeDir * ChargeSpeed;
                    target.gait = 1.5f; target.neck = -45f; target.head = -25f; target.pitch = -6f; target.rise = -0.15f;
                    if ((dustT -= dt) <= 0f) { dustT = 0.2f; game.Fx.Play("dust-poof", new Vector3(pos.x - chargeDir * 1.5f, floorY, 0f), 0.5f, chargeDir > 0); }
                    if (game.PlayerBounds.Intersects(HurtBounds(ChargeHurtHeight))) game.HurtPlayer(pos.x - chargeDir, ContactDamage);
                    break;
                case State.ChargeRecover:
                    target.pitch = stateT < 0.5f ? -10f : 0f; target.neck = -20f; target.head = -10f;
                    vx = chargeDir * Mathf.Max(0f, ChargeSpeed * 0.3f * (1f - stateT / 0.4f));
                    if (stateT > 0.6f) facing = player.x >= pos.x ? 1 : -1;
                    if (stateT >= ChargeRecover) { Enter(State.Idle); nextAttack = exposed ? AttackGapExposed : AttackGap; }
                    break;
                case State.RootWindup:
                    if (stateT < RootWindup - 0.1f) { target.pitch = 22f; target.frontFold = 0.5f; target.neck = 10f; target.backFold = 0.15f; }
                    else { target.pitch = -4f; target.neck = -15f; }
                    if (stateT >= RootWindup + RootRecover) { Enter(State.Idle); nextAttack = exposed ? AttackGapExposed : AttackGap; }
                    break;
                case State.SporeWindup:
                    target.shake = 1f; target.neck = -10f; target.head = -15f;
                    if (stateT >= SporeWindup && !sporesOut) { sporesOut = true; SpawnSpores(player.x); Enter(State.SporeRecover); }
                    break;
                case State.SporeRecover:
                    target.shake = Mathf.Max(0f, 1f - stateT * 2f);
                    if (stateT >= SporeRecover) { Enter(State.Idle); nextAttack = exposed ? AttackGapExposed : AttackGap; }
                    break;
                case State.LeapWindup:
                    onFloor = pos.y <= floorY + 0.5f;
                    facing = leapTo.x >= pos.x ? 1 : -1;
                    target.rise = -0.35f; target.pitch = 6f; target.frontFold = 0.25f; target.backFold = 0.35f; target.neck = -10f;
                    if (stateT >= LeapWindup) StartLeap(leapTo, leapNext, 0f);
                    break;
                case State.Leaping:
                {
                    onFloor = false;
                    float k = Mathf.Clamp01(stateT / LeapTime);
                    float arc = (LeapArc + leapExtra) * 4f * k * (1f - k);
                    if (Mathf.Abs(leapTo.y - leapFrom.y) < 0.5f && leapExtra <= 0f) arc *= 0.6f;
                    var p = Vector3.Lerp(leapFrom, leapTo, k); p.y += arc;
                    pos = p;
                    target.pitch = k < 0.5f ? 15f : -10f; target.frontFold = 0.5f; target.backFold = 0.5f; target.neck = -5f;
                    if (k >= 1f)
                    {
                        pos = leapTo; transform.position = pos;
                        Land();
                        var next = leapNext;
                        Enter(next);
                        if (next == State.Perched) { fans = 0; fanClock = 0.4f; }
                        if (next == State.Idle) nextAttack = exposed ? AttackGapExposed : AttackGap;
                    }
                    break;
                }
                case State.Perched:
                    onFloor = false;
                    facing = player.x >= pos.x ? 1 : -1;
                    fanClock -= dt;
                    if (fanClock > EruptLife + FanGap) { target.pitch = 18f; target.frontFold = 0.4f; target.neck = 8f; }
                    if (fanClock <= 0f)
                    {
                        if (fans < FanBursts) { SpawnFan(player.x); fans++; fanClock = FanWindup + EruptLife + FanGap; }
                        else
                        {
                            var to = new Vector3(Mathf.Clamp(player.x, minX, maxX), floorY, 0f);
                            Mark(to.x, 4.5f, LeapWindup);
                            PrepareLeap(to, State.Idle);
                        }
                    }
                    break;
                case State.Stagger:
                {
                    float d = staggerX - pos.x;
                    if (Mathf.Abs(d) > 0.15f) { vx = Mathf.Sign(d) * StaggerSpeed; facing = (int)Mathf.Sign(d); target.gait = 1f; }
                    target.neck = -25f; target.head = -15f;
                    if (Mathf.Abs(d) <= 0.15f || Mathf.Abs(d) < Mathf.Abs(vx) * dt) { pos.x = staggerX; vx = 0f; EnterStun(); }
                    break;
                }
                case State.Kneel:
                    target.rise = -0.35f; target.pitch = -14f; target.frontFold = 1f; target.backFold = 0.25f; target.neck = -20f;
                    target.head = hookFallback ? -45f : -10f;
                    if (stateT >= KneelTime) { Enter(State.Idle); nextAttack = 1.5f; }
                    break;
                case State.Hooked:
                    onFloor = false;
                    target.pitch = 50f; target.neck = -50f; target.head = 5f; target.frontFold = 0.6f; target.backFold = 0.3f;
                    target.shake = 0.3f; // struggling
                    hookAtk -= dt;
                    if (hookAtk <= 0f && stateT > 1.5f && player.y < floorY + 0.5f)
                    {
                        hookAtk = HookAttackGap;
                        AddRoots(pos.x, player.x >= pos.x ? 1 : -1);
                    }
                    break;
                case State.Lying:
                case State.Defeated:
                    target.rise = -1.25f; target.frontFold = 1f; target.backFold = 1f; target.neck = -30f; target.head = 10f;
                    if (st == State.Defeated) { target.neck = -40f; target.head = 20f; }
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
                float want = probe ? GroundOffset(pos.x) : 0f;
                groundOffset = Mathf.MoveTowards(groundOffset, want, StepRiseSpeed * dt);
                pos.y = floorY + groundOffset;
            }
            else groundOffset = 0f;
            pos.z = 0f;
            transform.position = pos;

            // pose
            if (flash > 0f) target.pitch += 5f;
            pose = DoePose.Lerp(pose, target, 1f - Mathf.Exp(-PoseSharpness * dt));
            gaitPhase += Mathf.Abs(vx) * GaitRate * dt;
            Apply(pose);

            // hooked: slide the whole body so the forehead sits at the hook point (feet never below the floor)
            if (st == State.Hooked)
            {
                Vector3 err = (Vector3)hookTarget - nodes[1].position; err.z = 0f;
                var want = transform.position + err;
                want.y = Mathf.Max(floorY, want.y);
                want.x = Mathf.Clamp(want.x, leftX + 1f, rightX - 1f);
                transform.position = Vector3.MoveTowards(transform.position, want, HookMoveSpeed * dt);
            }

            UpdateCollider();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null)
                {
                    bool open = exposed && i == phase;
                    float to = open ? 1.25f + Mathf.Sin(Time.time * 6f) * 0.12f : 0.6f;
                    nodes[i].localScale = Vector3.one * Mathf.MoveTowards(nodes[i].localScale.x, to, dt * 3f);
                }
        }

        bool Crossed(float mark, float dt) => stateT >= mark && stateT - dt < mark;
        static float Pulse(float t, float a, float b) => t < a || t > b ? 0f : Mathf.Sin((t - a) / (b - a) * Mathf.PI);

        void Scrape()
        {
            var hoof = hooves[0].position;
            game.Fx.Play("dust-poof", new Vector3(hoof.x, floorY, 0f), 0.5f, facing < 0);
            Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", hoof, 0.3f);
            game.Shake(0.04f);
        }

        // Height (above the floor) of whatever she would stand on at x: lets her step onto stumps while trotting.
        float GroundOffset(float x)
        {
            float best = 0f;
            foreach (float off in ProbeOffsets)
            {
                var origin = new Vector3(x + off, floorY + StepProbe, 0f);
                foreach (var h in Physics.RaycastAll(origin, Vector3.down, StepProbe + 0.1f, 1, QueryTriggerInteraction.Ignore))
                    if (h.collider != solid && !h.collider.transform.IsChildOf(transform)) best = Mathf.Max(best, h.point.y - floorY);
            }
            return Mathf.Clamp(best, 0f, StepProbe);
        }

        Rect NearestPerch(float x)
        {
            Rect best = perches[0];
            foreach (var r in perches) if (Mathf.Abs(r.center.x - x) < Mathf.Abs(best.center.x - x)) best = r;
            return best;
        }

        // +1 if the arena (room centre) is to the right of the ledge, else -1.
        int PerchSide(Rect r) => (leftX + rightX) * 0.5f >= r.center.x ? 1 : -1;

        // ------------------------------------------------------------------ attacks
        // Hazards live at the scene root: when the room unloads (death, door) they must go with the boss.
        void OnDestroy() => ClearAttacks();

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
        }

        // Telegraphs a root wave from x toward dir; it is released RootWindup later.
        void AddRoots(float x, int dir)
        {
            float start = x + dir * 2.2f;
            float end = dir > 0 ? rightX - 0.5f : leftX + 0.5f;
            if ((end - start) * dir < 1f) return;
            Mark((start + end) * 0.5f, Mathf.Abs(end - start), RootWindup);
            pendingRoots.Add((Time.time + RootWindup, start, dir));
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
                go.AddComponent<Hazard>().Init(game, new Vector3(dir * RootSpeed, 0f, 0f), Mathf.Abs(end - x) / RootSpeed, leftX, rightX);
                live.Add(go);
                game.Shake(0.12f);
                game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1f);
                Nucleo.Audio.NucleoAudio.Current?.Play("boss_shockwave", new Vector3(x, floorY, 0f), 0.8f);
            }
        }

        void SpawnSpores(float px)
        {
            float fall = (SporeStartHeight - SporeHoverHeight) / SporeFallSpeed;
            for (int i = 0; i < SporeCount; i++)
            {
                float x = Mathf.Clamp(px + (i - (SporeCount - 1) * 0.5f) * SporeSpacing, leftX + 1f, rightX - 1f);
                var go = new GameObject("Spores");
                go.transform.position = new Vector3(x, floorY + SporeStartHeight, 0f);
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
                go.AddComponent<DoeHazard>().Init(game, new Vector3(SporeRadius, SporeRadius, 1f), SporeArm, fall + SporeLinger,
                    new Vector3(0f, -SporeFallSpeed, 0f), floorY + SporeHoverHeight, vis, false);
                live.Add(go);
                Mark(x, SporeRadius * 2f, fall + SporeLinger);
            }
            Nucleo.Audio.NucleoAudio.Current?.Play("crystal_fall", transform.position + Vector3.up * 4f, 0.5f);
        }

        // From a ledge: roots erupt under the hero and to both sides, marked first.
        void SpawnFan(float px)
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = Mathf.Clamp(px + i * FanSpacing, leftX + 1f, rightX - 1f);
                Mark(x, 1.4f, FanWindup);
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
                go.AddComponent<DoeHazard>().Init(game, new Vector3(0.6f, 0.8f, 1f), FanWindup, FanWindup + EruptLife, Vector3.zero, float.NegativeInfinity, vis, true);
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

            // nodes: chest (66 %), forehead (33 %), back (0 %) — exposed in that order
            AddNode(body, new Vector3(3.25f, -0.1f, -0.55f), 0);
            AddNode(head, new Vector3(0.35f, 0.33f, -0.3f), 1);
            AddNode(body, new Vector3(1.1f, 0.8f, -0.35f), 2);
        }

        void AddNode(Transform parent, Vector3 at, int i)
        {
            var n = new GameObject("Node" + i).transform;
            n.SetParent(parent, false);
            n.localPosition = at;
            for (int k = 0; k < 5; k++)
            {
                var c = new GameObject("Crystal");
                c.transform.SetParent(n, false);
                c.transform.localRotation = Quaternion.Euler(k * 30f - 60f, k * 72f, k * 20f - 40f);
                c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(880 + i * 10 + k, 0.8f, 0.28f);
                c.AddComponent<MeshRenderer>().sharedMaterial = corrupt;
            }
            n.localScale = Vector3.one * 0.6f;
            nodes.Add(n);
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
