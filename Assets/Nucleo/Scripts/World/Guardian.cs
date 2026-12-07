using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Nucleo.World
{
    /// <summary>
    /// The guardian of La Grieta (G11): a corrupted stone giant like the player, about twice its size
    /// (design/progresion-y-mapa.md, "El guardián de la grieta"; numbers in Assets/Nucleo/Data/guardian-grieta.json).
    /// Health bar (design/concepto.md, "Jefes con barra de vida" and "Decisión de combate (2026-12-02, tarde)"): the
    /// fight is won by punching — no exposed nodes, no stun phases, no purifying mid-fight. At 0 % he is defeated: he
    /// kneels and, after <c>defeatPurifyDelay</c>, the purification plays by itself as the closing moment (a cleansing
    /// wave from his body, the corruption leaves him), he stays kneeling as scenery (no collision) and the altar (his veta)
    /// appears.
    /// <para>He walks the arena floor keeping his distance. Attacks, each telegraphed (≥ 0.6 s; phase 2 ≥ 0.5 s; 1 heart):</para>
    /// <list type="bullet">
    /// <item>Slam: raises the fist, slams; a shockwave runs both ways along the floor. Answer: jump it.</item>
    /// <item>Crystal rain: raises the hand; three spots around the hero are marked, crystals fall on them. Walk out.</item>
    /// <item>Sweep (close): pulls the arm back over a floor strip, then swings it low. Jump or back off.</item>
    /// <item>Charge: rears back over a strip that shows the run, then runs shoulder-down (low hurtbox) past where the
    /// hero stood. Get on a ledge, out of the strip, or jump it.</item>
    /// <item>Leap: crouches; a mark shows where he lands (on the hero if far, over the hero to the other side if near);
    /// lands with two short waves. Leave the mark, jump the waves.</item>
    /// <item>Cave-in (phase 2): both fists up, a row of marks across the hero's side; rocks fall from the ceiling one
    /// after another with gaps between them. Stand in a gap.</item>
    /// </list>
    /// <para>Phase 2 (health ≤ phase2Health): a roar, crystals grow on his back, then shorter telegraphs and gaps, a
    /// faster walk, the cave-in, and combos (an attack chains into a second one).</para>
    /// <para>Transitions: Idle → {attack windup} → {active} → {recover} → Idle (or → the next windup, combo);
    /// Idle → Roar → Idle (once, phase 2); any → Defeated (health 0). Defeated is final.</para>
    /// </summary>
    public sealed class Guardian : MonoBehaviour, IPunchable, IZoneBoss, IStompableBoss
    {
        enum State { Idle, SlamWindup, SlamRecover, RainWindup, SweepWindup, SweepActive, SweepRecover, ChargeWindup, Charging, ChargeRecover,
                     LeapWindup, Leaping, LeapRecover, CaveWindup, CaveRecover, Roar, Defeated }

        // Body geometry (the model, not tuning): collider and hurt boxes in metres, relative to the feet.
        const float BodyHeight = 4.4f, BodyWidth = 2.6f, BodyBack = 0.2f;

        GuardianConfig cfg;
        GuardianArena arena;
        ZoneGame game;
        StoneGiant body;
        Transform flip;
        BoxCollider solid;
        readonly List<GameObject> live = new();
        readonly List<(float at, float x)> pendingRocks = new();
        Material crystal, warn, clean, stoneDark, crackMat, coreGlowMat, blockMat;
        // Rubble blocks of the cave-in (design/combate/jefes-mecanicas.md, G11): one body per GuardianArena block.
        readonly Dictionary<CaveBlock, CaveBlockView> blockViews = new();
        Transform coreGlow;
        float coreHitFlash;
        GuardianMove qaForced;
        Func<float, float, float> surfaceBelow, ceilingAbove;
        float floorY, leftX, rightX, minX, maxX;
        float stateT, nextAttack, flash, tel, walkPhase, stepAcc, chargeEndX, leapFromX, leapToX, roarGrow;
        // QA (captures): -nucleoBossKillAt <s> fells him s seconds after he wakes; -nucleoBossHealth <h> wakes him at h.
        float killAt = -1f, awakeT;
        bool qaHealthSet;
        int facing = -1, chargeDir;
        bool phase2, phase2Pending, colliderWanted = true, isCombo, hitThisAttack, crystalsGrown;
        State st = State.Idle, lastAttack = State.Idle;
        // The pose last shown and the one shown when the current state began: each move blends in from it (cfg.poseBlend).
        StoneGiant.GiantPose shown = StoneGiant.GiantPose.Idle, enterPose = StoneGiant.GiantPose.Idle;

        // Leap keys (facing space; lean < 0 is forward). Like the hero golem's own jump (GiantController), scaled up:
        // crouch with the arms swung back, a dip, push-off stretched with the arms thrown forward, a tuck at the apex,
        // reach for the ground on the way down, fists to the floor on impact.
        static readonly StoneGiant.GiantPose LeapReady = new() { lean = -12f, crouch = -0.08f, frontHand = new(0.85f, -0.9f), backHand = new(0.35f, -1.0f), legSwing = 4f };
        static readonly StoneGiant.GiantPose LeapCrouched = new() { lean = -22f, crouch = -0.45f, squash = 0.1f, frontHand = new(-0.15f, -0.95f), backHand = new(-0.4f, -0.9f), legTuck = 10f, legSwing = 6f };
        static readonly StoneGiant.GiantPose LeapDipped = new() { lean = -27f, crouch = -0.58f, squash = 0.16f, frontHand = new(-0.25f, -0.9f), backHand = new(-0.5f, -0.85f), legTuck = 14f, legSwing = 6f };
        static readonly StoneGiant.GiantPose LeapPush = new() { lean = -6f, crouch = 0.05f, squash = -0.12f, frontHand = new(1.0f, 1.0f), backHand = new(0.7f, 1.2f), legSwing = -16f };
        static readonly StoneGiant.GiantPose LeapTuck = new() { lean = -16f, crouch = 0.12f, squash = 0.03f, frontHand = new(1.1f, 0.2f), backHand = new(0.85f, 0.35f), legTuck = 48f, legSwing = 4f };
        static readonly StoneGiant.GiantPose LeapReach = new() { lean = -18f, squash = -0.08f, frontHand = new(1.35f, 0.95f), backHand = new(1.0f, 1.1f), legTuck = -4f, legSwing = 10f };
        static readonly StoneGiant.GiantPose LeapImpact = new() { lean = -24f, crouch = -0.2f, frontHand = new(1.6f, -1.2f), backHand = new(1.15f, -1.2f) };
        static readonly StoneGiant.GiantPose LeapLanded = new() { lean = -24f, crouch = -0.5f, frontHand = StoneGiant.SlamHand, backHand = new(1.15f, -1.25f), legTuck = 6f };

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
        public Vector3 Focus => BodyBounds.center + Vector3.up * 0.6f;
        /// <summary>True in the second phase (faster, combined attacks).</summary>
        public bool Phase2 => phase2;
        /// <summary>Name of the current state (logs and captures).</summary>
        public string StateName => st.ToString();

        /// <summary>Body bounds (world).</summary>
        public Bounds BodyBounds => new(transform.position + new Vector3(-facing * BodyBack, BodyHeight * 0.5f, 0f), new Vector3(BodyWidth + 0.2f, BodyHeight, 2f));

        /// <summary>
        /// Builds the guardian at its spawn point (feet), facing left. <paramref name="surface"/>(x, y) gives the top of
        /// the first solid cell at or below y in column x; <paramref name="ceiling"/>(x, y) the bottom of the first one above.
        /// </summary>
        public void Build(ZoneGame g, GuardianConfig config, TextAsset golem, Material stone, Material stoneDarkMat, Material crystalMat, Material warnMat,
            float floor, float roomLeft, float roomRight, Func<float, float, float> surface, Func<float, float, float> ceiling, Material cleanStone = null,
            IEnumerable<(float x0, float x1)> doorZones = null, Material crackGlow = null, Material coreGlowMaterial = null, Material rubble = null)
        {
            cfg = config ?? new GuardianConfig();
            arena = new GuardianArena(cfg, floor, doorZones);
            crackMat = crackGlow ?? warnMat; coreGlowMat = coreGlowMaterial ?? crystalMat; blockMat = rubble;
            qaForced = ZoneGame.QaArg("-nucleoBossAttack", "") switch
            {
                "slam" => GuardianMove.Slam, "rain" => GuardianMove.Rain, "sweep" => GuardianMove.Sweep, "charge" => GuardianMove.Charge,
                "leap" => GuardianMove.Leap, "cave" => GuardianMove.Cave, _ => GuardianMove.None,
            };
            game = g; crystal = crystalMat; warn = warnMat; stoneDark = stoneDarkMat; floorY = floor; leftX = roomLeft; rightX = roomRight; clean = cleanStone;
            surfaceBelow = surface; ceilingAbove = ceiling;
            minX = Mathf.Max(cfg.arenaMinX, leftX + 2f); maxX = Mathf.Min(cfg.arenaMaxX, rightX - 2f);
            if (maxX < minX) minX = maxX = (leftX + rightX) * 0.5f;
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, minX, maxX), floor, transform.position.z);
            nextAttack = cfg.firstAttackDelay;

            flip = new GameObject("Flip").transform;
            flip.SetParent(transform, false);
            body = new GameObject("GuardianBody").AddComponent<StoneGiant>();
            body.transform.SetParent(flip, false);
            float scale = 4.6f / 2.7f;
            body.transform.localScale = new Vector3(-scale, scale, scale);
            body.Build(golem, stone, stoneDarkMat, stone); // no warm core: the corruption has taken it
            // Body: punches land on it, but it is a trigger so the player can pass through it to dodge (kept unflipped).
            var col = new GameObject("Solid");
            col.transform.SetParent(transform, false);
            solid = col.AddComponent<BoxCollider>();
            solid.isTrigger = true;
            solid.size = new Vector3(BodyWidth, BodyHeight, 3f);
            Face(-1);
            body.Apply(StoneGiant.GiantPose.Idle);
            BuildCoreGlow();
        }

        // The open core: a cracked cluster of pale magenta crystal on the chest gem, hidden until the slam opens it.
        void BuildCoreGlow()
        {
            if (body.Core == null) return;
            coreGlow = new GameObject("OpenCore").transform;
            coreGlow.SetParent(body.Core, false);
            var gem = new GameObject("CoreGem");
            gem.transform.SetParent(coreGlow, false);
            gem.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(611, new Vector3(0.6f, 0.7f, 0.4f), 1, 0.12f);
            gem.AddComponent<MeshRenderer>().sharedMaterial = coreGlowMat;
            for (int i = 0; i < 5; i++)
            {
                var c = new GameObject("CoreShard");
                c.transform.SetParent(coreGlow, false);
                float a = i * 72f + 18f;
                c.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                c.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.2f, -0.1f);
                c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(620 + i, 0.36f + 0.1f * (i % 2), 0.09f);
                c.AddComponent<MeshRenderer>().sharedMaterial = coreGlowMat;
            }
            coreGlow.gameObject.SetActive(false);
        }

        /// <summary>World position of the core (the chest gem), where the open-core punches land.</summary>
        public Vector3 CorePosition => body != null && body.Core != null ? body.Core.position : transform.position + Vector3.up * 3f;
        /// <summary>True while the core is open (after the slam).</summary>
        public bool CoreOpen => arena != null && arena.CoreOpen(st == State.SlamRecover, stateT);
        /// <summary>The cave-in blocks on the floor (captures, pilots).</summary>
        public IReadOnlyList<CaveBlock> CaveBlocks => arena?.Blocks ?? (IReadOnlyList<CaveBlock>)Array.Empty<CaveBlock>();

        /// <summary>The room is loaded after the guardian was beaten: he kneels where he spawned, purified, without collision.</summary>
        public void MakeCorpse()
        {
            st = State.Defeated; stateT = 99f;
            Purify();
        }

        void AddCrystal(Transform parent, int seed, Quaternion rot, float length, float radius)
        {
            var c = new GameObject("Crystal");
            c.transform.SetParent(parent, false);
            c.transform.localRotation = rot;
            c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(seed, length, radius);
            c.AddComponent<MeshRenderer>().sharedMaterial = crystal;
        }

        void Face(int dir)
        {
            if (dir == 0) return;
            facing = dir;
            flip.localScale = new Vector3(dir < 0 ? 1f : -1f, 1f, 1f);
            solid.transform.localPosition = new Vector3(-facing * BodyBack, BodyHeight * 0.5f, 0.2f);
        }

        // ------------------------------------------------------------------ damage
        /// <summary>The Pisotón came down on him (pisoton.md § 3.5): a punch's rules (the open core too) with the stomp's damage.</summary>
        public BossBlow OnStomped(Bounds foot, int facing) => OnPunched(foot.center, facing) ? BossBlow.Hit : BossBlow.None;

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (Defeated) return false;
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.BossBlowDamage(cfg.punchDamage) : cfg.punchDamage; // Nudillos de magma; vetas: Nudo, Vidrio, Eco del puño (or the Pisotón's)
            // The open core (jefes-mecanicas.md, G11 rule 9): a fist that reaches it after the slam does coreMult.
            bool open = CoreOpen, atCore = arena.ReachesCore(from, CorePosition);
            dmg = arena.PunchDamage(dmg, open, atCore);
            if (open && atCore)
            {
                coreHitFlash = 0.18f;
                game.Fx.Play("hit-spark", CorePosition, 1.4f, false, -1.4f);
                Sfx("node_break", 0.5f);
            }
            Health = Mathf.Max(0f, Health - dmg);
            zg?.NotePunchLanded();
            Debug.Log($"[Guardian] punched -{dmg:F2} health={Health:F2}" + (open ? (atCore ? " core" : " core-missed") : ""));
            flash = 0.12f;
            if (Health <= 0f) { Fall(); return true; }
            if (!phase2 && !phase2Pending && Health <= cfg.phase2Health) phase2Pending = true;
            return true;
        }

        // Health 0: he drops to his knees at once (hazards gone); the purification closes the fight a moment later.
        void Fall()
        {
            ClearAttacks();
            arena.CrumbleAll();
            colliderWanted = false; solid.enabled = false;
            if (transform.position.y > floorY + 0.01f) transform.position = new Vector3(transform.position.x, floorY, transform.position.z);
            Enter(State.Defeated);
            game.Shake(0.3f);
            Sfx("boss_slam", 0.8f);
        }

        // The corpse is scenery: clean stone, no collider, nothing left that can hurt or block.
        void Purify()
        {
            colliderWanted = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (clean != null)
                foreach (var r in flip.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.sharedMaterial == crystal) { r.gameObject.SetActive(false); continue; } // phase-2 crystals go with the corruption
                    var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = clean; r.sharedMaterials = ms;
                }
        }

        // Hazards live at the scene root: when the room unloads (death, door) they must go with the boss.
        void OnDestroy() { ClearAttacks(); foreach (var v in blockViews.Values) if (v != null) Destroy(v.gameObject); blockViews.Clear(); }

        void ClearAttacks() { foreach (var g in live) if (g != null) Destroy(g); live.Clear(); pendingRocks.Clear(); }

        void Enter(State s) { st = s; stateT = 0f; enterPose = shown; }

        static StoneGiant.GiantPose Blend(StoneGiant.GiantPose a, StoneGiant.GiantPose b, float t) => new()
        {
            lean = Mathf.Lerp(a.lean, b.lean, t), crouch = Mathf.Lerp(a.crouch, b.crouch, t),
            frontHand = Vector2.Lerp(a.frontHand, b.frontHand, t), backHand = Vector2.Lerp(a.backHand, b.backHand, t),
            legSwing = Mathf.Lerp(a.legSwing, b.legSwing, t), legTuck = Mathf.Lerp(a.legTuck, b.legTuck, t),
            squash = Mathf.Lerp(a.squash, b.squash, t), turn = Mathf.Lerp(a.turn, b.turn, t),
        };

        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - a) / Mathf.Max(1e-4f, b - a)));

        void Hurt(Bounds b)
        {
            if (hitThisAttack || !game.PlayerBounds.Intersects(b)) return;
            hitThisAttack = true;
            game.HurtPlayer(transform.position.x, cfg.damage);
        }

        // ------------------------------------------------------------------ attack choice
        void ChooseAttack(Vector3 player)
        {
            float x = transform.position.x, dist = Mathf.Abs(player.x - x);
            int dir = player.x >= x ? 1 : -1;
            var options = new List<State>();
            if (dist <= cfg.sweepRange) { options.Add(State.SweepWindup); options.Add(State.SweepWindup); }
            if (dist <= cfg.slamRange) options.Add(State.SlamWindup);
            options.Add(State.RainWindup);
            float end = Mathf.Clamp(player.x + dir * cfg.chargeOvershoot, minX, maxX);
            if ((end - x) * dir >= cfg.chargeMinRun && player.y < floorY + 1.5f) options.Add(State.ChargeWindup);
            if (Mathf.Abs(LeapTarget(player) - x) >= cfg.leapMinDistance * 0.5f) options.Add(State.LeapWindup);
            if (arena.CaveInPool(phase2)) options.Add(State.CaveWindup);
            if (options.Count > 1) options.RemoveAll(o => o == lastAttack);
            isCombo = false;
            // The teaching order (cave-in early, a slam after every cave-in) and the QA flag win over the free pick.
            var forced = qaForced != GuardianMove.None ? qaForced : arena.Forced();
            Begin(forced != GuardianMove.None ? StateFor(forced) : options[Random.Range(0, options.Count)], player);
        }

        static State StateFor(GuardianMove m) => m switch
        {
            GuardianMove.Slam => State.SlamWindup, GuardianMove.Rain => State.RainWindup, GuardianMove.Sweep => State.SweepWindup,
            GuardianMove.Charge => State.ChargeWindup, GuardianMove.Leap => State.LeapWindup, _ => State.CaveWindup,
        };

        static GuardianMove MoveFor(State s) => s switch
        {
            State.SlamWindup => GuardianMove.Slam, State.RainWindup => GuardianMove.Rain, State.SweepWindup => GuardianMove.Sweep,
            State.ChargeWindup => GuardianMove.Charge, State.LeapWindup => GuardianMove.Leap, State.CaveWindup => GuardianMove.Cave, _ => GuardianMove.None,
        };

        // Far hero: land on the hero. Near hero: over the hero, to the other side.
        float LeapTarget(Vector3 player)
        {
            float x = transform.position.x, d = player.x - x;
            float t = Mathf.Abs(d) >= cfg.leapMinDistance ? player.x : player.x + (d >= 0f ? 1f : -1f) * cfg.leapMinDistance;
            return Mathf.Clamp(t, minX, maxX);
        }

        void Begin(State s, Vector3 player)
        {
            float x = transform.position.x;
            int dir = player.x >= x ? 1 : -1;
            lastAttack = s; hitThisAttack = false;
            bool teach = arena.TeachingCave || qaForced == GuardianMove.Cave;
            arena.NoteBegun(MoveFor(s));
            Face(dir);
            switch (s)
            {
                case State.SlamWindup: tel = cfg.Telegraph(cfg.slamWindup, phase2); break;
                case State.RainWindup:
                    tel = cfg.Telegraph(cfg.rainWindup, phase2);
                    Nucleo.Audio.NucleoAudio.Current?.Play("boss_rain_warning", transform.position, 0.8f);
                    SpawnRain(player.x);
                    break;
                case State.SweepWindup:
                    tel = cfg.Telegraph(cfg.sweepWindup, phase2);
                    Mark(x + dir * 1f, x + dir * (1f + cfg.sweepReach), floorY, tel + cfg.sweepActive);
                    break;
                case State.ChargeWindup:
                    tel = cfg.Telegraph(cfg.chargeWindup, phase2);
                    chargeDir = dir;
                    chargeEndX = Mathf.Clamp(player.x + dir * cfg.chargeOvershoot, minX, maxX);
                    Mark(x, chargeEndX + dir * BodyWidth * 0.5f, floorY, tel + Mathf.Abs(chargeEndX - x) / cfg.chargeSpeed);
                    break;
                case State.LeapWindup:
                    tel = cfg.Telegraph(cfg.leapWindup, phase2);
                    leapFromX = x; leapToX = LeapTarget(player);
                    Mark(leapToX - cfg.leapLandRadius, leapToX + cfg.leapLandRadius, floorY, tel + cfg.leapTime);
                    break;
                case State.CaveWindup:
                {
                    tel = cfg.Telegraph(cfg.caveWindup, phase2);
                    Nucleo.Audio.NucleoAudio.Current?.Play("boss_rain_warning", transform.position, 1f);
                    // A row across the hero's side, falling from the guardian's side outward, with a random shift.
                    float shift = teach ? 0f : Random.Range(-1f, 1f) * cfg.caveSpacing * 0.25f; // the taught one falls unshifted
                    int n = Mathf.Max(1, cfg.caveCount);
                    for (int i = 0; i < n; i++)
                    {
                        int k = dir > 0 ? i : n - 1 - i;
                        float rx = player.x + (k - (n - 1) * 0.5f) * cfg.caveSpacing + shift;
                        if (rx < leftX + 1f || rx > rightX - 1f) continue;
                        float delay = tel + i * cfg.caveStagger;
                        float sy = Landing(rx, floorY + 12f, out _);
                        Mark(rx - cfg.caveWidth * 0.5f, rx + cfg.caveWidth * 0.5f, sy, delay);
                        pendingRocks.Add((delay, rx));
                    }
                    break;
                }
            }
            Enter(s);
        }

        // An attack finished: in phase 2 it may chain into a second one (once).
        void EndAttack(State finished)
        {
            var player = game.PlayerPosition;
            if (finished == State.CaveRecover)
            {
                arena.NoteCaveEnded();
                if (arena.Forced() == GuardianMove.Slam) { isCombo = true; Begin(State.SlamWindup, player); return; }
            }
            if (phase2 && !isCombo && Random.value < cfg.phase2ComboChance)
            {
                float dist = Mathf.Abs(player.x - transform.position.x);
                State next = finished switch
                {
                    State.LeapRecover => State.SlamWindup,
                    State.SweepRecover => State.RainWindup,
                    State.ChargeRecover => State.LeapWindup,
                    State.SlamRecover => State.RainWindup,
                    State.RainWindup => dist <= cfg.sweepRange ? State.SweepWindup : State.SlamWindup,
                    _ => State.Idle,
                };
                if (next == State.LeapWindup && Mathf.Abs(LeapTarget(player) - transform.position.x) < cfg.leapMinDistance * 0.5f) next = State.SlamWindup;
                if (next != State.Idle) { isCombo = true; Begin(next, player); return; }
            }
            Enter(State.Idle);
            nextAttack = cfg.attackGap * (phase2 ? cfg.phase2GapMult : 1f);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || cfg == null) return;
            float dt = Time.deltaTime;
            stateT += dt; flash -= dt;
            if (Engaged && st != State.Defeated && Health > 0f) QaTick(dt);
            var player = game.PlayerPosition;
            var pos = transform.position;
            var p = StoneGiant.GiantPose.Idle;
            p.crouch = Mathf.Sin(Time.time * 1.3f) * 0.02f;
            float vx = 0f, k = tel > 0f ? Mathf.Clamp01(stateT / tel) : 1f;
            ReleaseRocks();

            switch (st)
            {
                case State.Idle:
                {
                    if (!Engaged)
                    {
                        // dormant: breathes in place until the hero comes close; the intro's roar rears him up, fists
                        // high (the phase-2 roar's pose), turned to the hero
                        if (IntroRoar > 0f)
                        {
                            float rk = IntroRoar;
                            Face(player.x >= pos.x ? 1 : -1);
                            p.lean = 16f * rk + Mathf.Sin(stateT * 30f) * 2f * rk;
                            p.frontHand = Vector2.Lerp(p.frontHand, StoneGiant.RaisedHand, rk);
                            p.backHand = Vector2.Lerp(p.backHand, StoneGiant.RaisedHand + new Vector2(-0.4f, -0.1f), rk);
                            p.crouch -= 0.06f * rk;
                        }
                        break;
                    }
                    if (phase2Pending) { phase2Pending = false; phase2 = true; Enter(State.Roar); game.Shake(0.3f); Sfx("boss_slam", 1f); Sfx("boss_shockwave", 0.55f); break; }
                    int side = player.x >= pos.x ? 1 : -1;
                    float want = Mathf.Clamp(player.x - side * cfg.keepDistance, minX, maxX), d = want - pos.x;
                    if (Mathf.Abs(d) > cfg.keepTolerance) vx = Mathf.Sign(d) * cfg.walkSpeed * (phase2 ? cfg.phase2WalkMult : 1f);
                    Face(side);
                    nextAttack -= dt;
                    if (nextAttack <= 0f) ChooseAttack(player);
                    break;
                }
                case State.SlamWindup:
                    p = StoneGiant.StrikePose(0.7f + k * 1.3f, 2.0f);
                    if (stateT >= tel + 0.15f)
                    {
                        SpawnShockwaves(pos.x + facing * 2.2f, pos.x - facing * 2.2f, cfg.shockLife);
                        game.Shake(0.2f); Sfx("boss_slam", 1f); Sfx("boss_shockwave", 0.55f);
                        game.Fx.Play("boss-quake", new Vector3(pos.x + facing * 2.5f, floorY, 0f), 1f);
                        Enter(State.SlamRecover);
                        Debug.Log($"[Guardian] slam, core open at x={CorePosition.x:F1} y={CorePosition.y:F1}");
                    }
                    break;
                case State.SlamRecover:
                    // bent over, fists on the floor, the core open (coreWindow); then he rises
                    p = StoneGiant.StrikePose(2.0f + arena.BentPoseTime(stateT), 2.0f);
                    if (stateT > cfg.slamRecover) EndAttack(State.SlamRecover);
                    break;
                case State.RainWindup:
                {
                    float rk = Ease(0f, 0.3f, stateT);
                    p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand, StoneGiant.RaisedHand, rk); p.lean = Mathf.Lerp(-8f, 8f, rk);
                    if (stateT > tel + cfg.rainRecover) EndAttack(State.RainWindup);
                }
                    break;
                case State.SweepWindup:
                    p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand, new Vector2(-0.9f, 0.3f), k);
                    p.lean = Mathf.Lerp(-8f, 12f, k); p.crouch = -0.2f * k; p.legSwing = -12f * k;
                    if (stateT >= tel) { Enter(State.SweepActive); Sfx("punch_swing", 1f); game.Fx.Play("dust-poof", new Vector3(pos.x + facing * 3f, floorY, 0f), 1.2f, facing < 0); }
                    break;
                case State.SweepActive:
                {
                    float a = Mathf.Clamp01(stateT / Mathf.Max(0.01f, cfg.sweepActive));
                    p.frontHand = Vector2.Lerp(new Vector2(-0.9f, 0.3f), new Vector2(2.3f, -1.3f), a);
                    p.lean = Mathf.Lerp(12f, -28f, a); p.crouch = -0.3f; p.legSwing = 14f;
                    Hurt(new Bounds(new Vector3(pos.x + facing * (1f + cfg.sweepReach * 0.5f), floorY + cfg.sweepHeight * 0.5f, 0f), new Vector3(cfg.sweepReach, cfg.sweepHeight, 2f)));
                    if (stateT >= cfg.sweepActive) Enter(State.SweepRecover);
                    break;
                }
                case State.SweepRecover:
                {
                    float r = Mathf.Clamp01(stateT / cfg.sweepRecover);
                    p.frontHand = Vector2.Lerp(new Vector2(2.3f, -1.3f), StoneGiant.IdleFrontHand, r);
                    p.lean = Mathf.Lerp(-28f, -8f, r); p.crouch = Mathf.Lerp(-0.3f, 0f, r);
                    if (stateT >= cfg.sweepRecover) EndAttack(State.SweepRecover);
                    break;
                }
                case State.ChargeWindup:
                    Face(chargeDir);
                    p.lean = Mathf.Lerp(-8f, 14f, k); p.crouch = -0.28f * k;
                    p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand, new Vector2(-0.5f, -0.6f), k);
                    p.legSwing = -16f * k;
                    if (Crossed(tel * 0.3f, dt) || Crossed(tel * 0.7f, dt)) { Sfx("step_stone", 1f); game.Fx.Play("dust-poof", new Vector3(pos.x - chargeDir * 1.2f, floorY, 0f), 1f, chargeDir > 0); }
                    if (stateT >= tel) { Enter(State.Charging); colliderWanted = false; Sfx("ram", 1f); }
                    break;
                case State.Charging:
                    Face(chargeDir);
                    vx = chargeDir * cfg.chargeSpeed;
                    walkPhase += dt * 9f;
                    p.lean = -38f; p.crouch = -0.42f; p.frontHand = new Vector2(1.6f, -0.9f); p.backHand = new Vector2(0.2f, -0.9f);
                    p.legSwing = Mathf.Sin(walkPhase) * 26f;
                    p.crouch -= Mathf.Abs(Mathf.Sin(walkPhase)) * 0.08f; // heavy strides, not a slide
                    Hurt(new Bounds(new Vector3(pos.x + chargeDir * 0.3f, floorY + cfg.chargeHurtHeight * 0.5f, 0f), new Vector3(BodyWidth, cfg.chargeHurtHeight, 2f)));
                    if ((pos.x + vx * dt - chargeEndX) * chargeDir >= 0f)
                    {
                        vx = 0f; pos.x = chargeEndX;
                        colliderWanted = true;
                        game.Shake(0.12f);
                        game.Fx.Play("dust-poof", new Vector3(pos.x + chargeDir * 1.5f, floorY, 0f), 1.3f, chargeDir < 0);
                        Sfx("land_heavy", 0.8f);
                        Enter(State.ChargeRecover);
                    }
                    break;
                case State.ChargeRecover:
                    // panting, bent over: the punish window
                    p.lean = Mathf.Lerp(-38f, -14f, Mathf.Clamp01(stateT / cfg.chargeRecover)); p.crouch = -0.25f + Mathf.Sin(stateT * 7f) * 0.03f;
                    p.frontHand = new Vector2(1.2f, -1.2f);
                    if (stateT >= cfg.chargeRecover) EndAttack(State.ChargeRecover);
                    break;
                case State.LeapWindup:
                {
                    Face(leapToX >= pos.x ? 1 : -1);
                    // Anticipation: he settles with his eyes on the mark, then in the last cfg.leapCrouch s sinks deeper
                    // and deeper with the arms swung back, and a last quick dip just before the spring.
                    float crouchT = Mathf.Min(cfg.leapCrouch, tel * 0.6f), dipT = Mathf.Min(cfg.leapDip, crouchT * 0.5f);
                    float sink = Mathf.Clamp01((stateT - (tel - crouchT)) / Mathf.Max(0.01f, crouchT - dipT));
                    p = Blend(StoneGiant.GiantPose.Idle, LeapReady, Ease(0f, tel - crouchT, stateT));
                    p = Blend(p, LeapCrouched, 1f - (1f - sink) * (1f - sink));
                    p = Blend(p, LeapDipped, Ease(tel - dipT, tel, stateT));
                    if (stateT >= tel) { Enter(State.Leaping); enterPose = LeapDipped; colliderWanted = false; Sfx("jump", 1f); game.Fx.Play("dust-poof", new Vector3(pos.x, floorY, 0f), 1.2f); }
                    break;
                }
                case State.Leaping:
                {
                    // A real arc towards the mark: quick up, a short hang (cfg.LeapHangTime), a slightly faster fall.
                    float t = Mathf.Clamp01(stateT / cfg.leapTime), r = Mathf.Clamp(cfg.leapRiseFrac, 0.2f, 0.8f);
                    pos.x = Mathf.Lerp(leapFromX, leapToX, t);
                    pos.y = floorY + cfg.LeapHeight(t);
                    // push-off (stretched, arms thrown forward) → tucked at the apex → reaching down → fists to the floor
                    p = Blend(LeapDipped, LeapPush, Ease(0f, 0.14f, t));
                    p = Blend(p, LeapTuck, Ease(0.14f, r, t));
                    p = Blend(p, LeapReach, Ease(r + 0.05f, 0.88f, t));
                    p = Blend(p, LeapImpact, Ease(0.88f, 1f, t));
                    // the body follows the arc's slope: chest up on the way up, pitched at the landing on the way down
                    float vxS = Mathf.Max(1.5f, Mathf.Abs(leapToX - leapFromX) / Mathf.Max(0.05f, cfg.leapTime));
                    p.lean += Mathf.Clamp(Mathf.Atan2(cfg.LeapVerticalSpeed(t), vxS) * Mathf.Rad2Deg * 0.25f, -14f, 14f);
                    if (t >= 1f)
                    {
                        pos.y = floorY;
                        colliderWanted = true;
                        game.Shake(0.28f);
                        game.Fx.Play("heavy-landing", new Vector3(pos.x, floorY, 0f), 1.4f);
                        game.Fx.Play("boss-quake", new Vector3(pos.x, floorY, 0f), 1f);
                        game.Fx.Play("dust-poof", new Vector3(pos.x + 1.5f, floorY, 0f), 1.3f, false);
                        game.Fx.Play("dust-poof", new Vector3(pos.x - 1.5f, floorY, 0f), 1.3f, true);
                        Sfx("land_heavy", 1f); Sfx("boss_slam", 0.6f); // mezcla.md 5.2: the layers summed to -14 LUFS and masked "hurt"
                        Hurt(new Bounds(new Vector3(pos.x, floorY + 1.2f, 0f), new Vector3(cfg.leapLandRadius * 2f, 2.4f, 2f)));
                        SpawnShockwaves(pos.x + 1.6f, pos.x - 1.6f, cfg.landWaveLife);
                        Face(player.x >= pos.x ? 1 : -1);
                        Enter(State.LeapRecover); enterPose = LeapLanded;
                    }
                    break;
                }
                case State.LeapRecover:
                {
                    // Landing: squashed flat on impact, fists on the floor, springs back with a small overshoot, then rises.
                    float r = Mathf.Clamp01(stateT / cfg.leapRecover), u = stateT / Mathf.Max(0.05f, cfg.leapSquashTime);
                    p = Blend(LeapLanded, StoneGiant.GiantPose.Idle, Ease(0.45f, 1f, r));
                    p.crouch = Mathf.Lerp(LeapLanded.crouch, 0f, Ease(0f, 1f, r));
                    float sq = u >= 1f ? 0f : (u < 0.1f ? u / 0.1f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.1f) / 0.9f)) - Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.55f) / 0.45f)) * 0.25f;
                    p.squash = cfg.leapSquash * sq;
                    if (stateT >= cfg.leapRecover) EndAttack(State.LeapRecover);
                    break;
                }
                case State.CaveWindup:
                {
                    // both fists up, then down on the floor at the end of the telegraph: the ceiling answers
                    // (raised over the first 40% of the telegraph, brought down in a quick 0.08 s smash at its end)
                    var up = p; up.frontHand = StoneGiant.RaisedHand; up.backHand = StoneGiant.RaisedHand + new Vector2(-0.3f, 0f); up.lean = 10f;
                    var down = p; down.frontHand = StoneGiant.SlamHand; down.backHand = StoneGiant.SlamHand; down.lean = -26f; down.crouch = -0.3f;
                    p = Blend(Blend(p, up, Ease(0f, tel * 0.4f, stateT)), down, Mathf.Clamp01((stateT - tel) / 0.08f));
                    if (Crossed(tel, dt)) { game.Shake(0.3f); Sfx("boss_slam", 1f); game.Fx.Play("boss-quake", new Vector3(pos.x, floorY, 0f), 1f); }
                    if (pendingRocks.Count == 0 && stateT >= tel) Enter(State.CaveRecover);
                    break;
                }
                case State.CaveRecover:
                    p.frontHand = StoneGiant.SlamHand; p.lean = -20f; p.crouch = -0.2f;
                    if (stateT >= cfg.caveRecover) EndAttack(State.CaveRecover);
                    break;
                case State.Roar:
                {
                    // phase 2: rears up, fists high, crystals burst out of his back; harmless
                    float rk = Mathf.Clamp01(stateT / cfg.phase2RoarTime);
                    p.lean = 16f + Mathf.Sin(stateT * 30f) * 2f; p.frontHand = StoneGiant.RaisedHand; p.backHand = StoneGiant.RaisedHand + new Vector2(-0.4f, -0.1f);
                    if (!crystalsGrown && rk > 0.3f) GrowPhase2Crystals();
                    roarGrow = Mathf.MoveTowards(roarGrow, 1f, dt * 2f);
                    if (Crossed(cfg.phase2RoarTime * 0.3f, dt)) { game.Shake(0.35f); game.Fx.Play("boss-quake", new Vector3(pos.x, floorY, 0f), 1.2f); }
                    if (stateT >= cfg.phase2RoarTime) { Enter(State.Idle); nextAttack = cfg.attackGap * cfg.phase2GapMult * 0.5f; }
                    break;
                }
                case State.Defeated:
                {
                    float dk = Mathf.Clamp01(stateT / 1.5f);
                    p.lean = Mathf.Lerp(0f, -35f, dk); p.crouch = Mathf.Lerp(0f, -0.45f, dk);
                    p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(0.5f, -0.3f);
                    // The closing moment: once kneeling, the corruption is cleansed out of him (wave, clean stone, altar).
                    if (Crossed(cfg.defeatPurifyDelay, dt)) { Purify(); game.OnBossDefeated(); }
                    break;
                }
            }

            // walk
            if (st == State.Idle && Mathf.Abs(vx) > 0f)
            {
                walkPhase += Mathf.Abs(vx) * dt * 1.6f;
                p.legSwing = Mathf.Sin(walkPhase) * 18f;
                p.crouch += -Mathf.Abs(Mathf.Sin(walkPhase)) * 0.04f;
                stepAcc += Mathf.Abs(vx) * dt;
                if (stepAcc > 1.4f) { stepAcc = 0f; Sfx("step_stone", 0.6f); game.Shake(0.03f); }
            }
            if (st != State.Leaping && st != State.Defeated) pos.x = Mathf.Clamp(pos.x + vx * dt, minX, maxX);
            transform.position = pos;

            // each move blends in from the pose shown when it began (no snaps); squash is already continuous
            var sp = Blend(enterPose, p, cfg.poseBlend > 0f ? Ease(0f, cfg.poseBlend, stateT) : 1f);
            sp.squash = p.squash;
            shown = sp;
            if (flash > 0f) sp.lean += 6f; // a small recoil when punched
            body.Apply(sp);
            UpdateCore(dt);
            var bb = BodyBounds;
            bool moving = (st == State.Idle && Mathf.Abs(vx) > 0f) || st == State.Charging || (st == State.Leaping && pos.y < floorY + cfg.caveBlockHeight);
            arena.Tick(dt, b => game.PlayerBounds.Intersects(BlockBounds(b)), bb.min.x, bb.max.x, moving);
            SyncBlocks(dt);
            // Solid only when wanted and not on top of the hero (after a charge or a leap he may land over him).
            if (st != State.Defeated) solid.enabled = colliderWanted && !game.PlayerBounds.Intersects(BodyBounds);
        }

        bool Crossed(float t, float dt) => stateT >= t && stateT - dt < t;

        // -nucleoBossHealth / -nucleoBossKillAt (captures; the other bosses read them in Build, he counts from his wake).
        void QaTick(float dt)
        {
            if (!qaHealthSet)
            {
                qaHealthSet = true;
                if (float.TryParse(ZoneGame.QaArg("-nucleoBossHealth", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) && h > 0f)
                    Health = Mathf.Min(Health, h);
                float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            }
            awakeT += dt;
            if (killAt > 0f && awakeT >= killAt) { Health = 0f; Fall(); }
        }

        void Sfx(string name, float volume) => Nucleo.Audio.NucleoAudio.Current?.Play(name, transform.position, volume);

        // Phase 2: a crest of magenta crystals bursts out of his back and shoulders.
        void GrowPhase2Crystals()
        {
            crystalsGrown = true;
            var crest = new GameObject("Phase2Crest").transform;
            crest.SetParent(flip, false);
            Vector3[] at = { new(0.6f, 3.6f, 0f), new(0.8f, 3.0f, 0.3f), new(0.3f, 4.2f, -0.2f), new(0.9f, 2.3f, -0.3f), new(0.1f, 4.5f, 0.3f) };
            for (int i = 0; i < at.Length; i++)
            {
                var c = new GameObject("Spire").transform;
                c.SetParent(crest, false);
                c.localPosition = at[i];
                AddCrystal(c, 600 + i, Quaternion.Euler(0f, 0f, -50f - i * 12f), 1.2f + 0.2f * (i % 2), 0.32f);
            }
            game.Fx.Burst("derrumbe", new Vector3(transform.position.x, transform.position.y + 3.5f, -1.4f), 1f, transform.position.y); // grit, not a ring (audit row 6)
        }

        // ------------------------------------------------------------------ open core and rubble blocks
        void UpdateCore(float dt)
        {
            if (coreGlow == null) return;
            bool open = CoreOpen && st != State.Defeated;
            coreHitFlash -= dt;
            coreGlow.gameObject.SetActive(open);
            if (!open) return;
            // opens with a pop, then beats (stepped, like the other pulsing cores), brighter on a hit
            float k = Mathf.Clamp01(stateT / 0.15f), beat = Mathf.Floor((Mathf.Sin(stateT * 14f) * 0.5f + 0.5f) * 3f) / 3f;
            float s = k * (1.25f + 0.2f * beat + (coreHitFlash > 0f ? 0.4f : 0f));
            coreGlow.localScale = Vector3.one * s;
            if (Crossed(0.02f, dt)) { game.Fx.Play("hit-spark", CorePosition, 1.1f, false, -1.4f); Sfx("glyph_wake", 0.4f); }
        }

        Bounds BlockBounds(CaveBlock b) => new(new Vector3(b.x, b.y + b.height * 0.5f, 0f), new Vector3(b.halfWidth * 2f, b.height, 2f));

        // A cave-in rock reached the floor: it stays as a block if it may (on the arena floor, clear of doors and of him).
        void RockLanded(GameObject rock, float x, float landY)
        {
            if (st == State.Defeated || arena == null) return;
            var bb = BodyBounds;
            if (!arena.CanSettle(x, landY, bb.min.x, bb.max.x)) return;
            var probe = new CaveBlock { x = x, y = landY, halfWidth = cfg.caveBlockWidth * 0.5f, height = cfg.caveBlockHeight };
            var b = arena.Settle(x, game.PlayerBounds.Intersects(BlockBounds(probe)));
            if (rock != null) rock.SetActive(false); // the spike becomes the block
            var v = new GameObject("CaveBlock").AddComponent<CaveBlockView>();
            v.Build(b, blockMat ?? stoneDark, crackMat, 700 + (int)(x * 7), crystal);
            blockViews[b] = v;
            game.Fx.Play("heavy-landing", new Vector3(x, landY, 0f), 1f);
        }

        void SyncBlocks(float dt)
        {
            if (blockViews.Count == 0) return;
            List<CaveBlock> gone = null;
            foreach (var kv in blockViews)
            {
                var b = kv.Key; var v = kv.Value;
                if (v == null) continue;
                bool wasSolid = v.Solid;
                v.Show(b, arena.CrackK(b), dt);
                if (b.phase == CaveBlockPhase.Crumbling && !v.Crumbled)
                {
                    v.Crumbled = true;
                    game.Fx.Play("dust-poof", new Vector3(b.x, b.y + 0.4f, 0f), 1.3f);
                    game.Fx.Play("wall-break", new Vector3(b.x, b.y + 0.7f, 0f), 0.8f);
                    Nucleo.Audio.NucleoAudio.Current?.Play("wall_break", new Vector3(b.x, b.y, 0f), 0.45f);
                }
                if (wasSolid != v.Solid) Physics.SyncTransforms();
                if (b.phase == CaveBlockPhase.Gone) (gone ??= new()).Add(b);
            }
            if (gone == null) return;
            foreach (var b in gone) { if (blockViews[b] != null) Destroy(blockViews[b].gameObject); blockViews.Remove(b); }
        }

        // ------------------------------------------------------------------ hazards
        void Mark(float x0, float x1, float y, float life)
        {
            var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(mark.GetComponent<Collider>());
            mark.name = "BossMark";
            mark.GetComponent<MeshRenderer>().sharedMaterial = warn;
            mark.transform.position = new Vector3((x0 + x1) * 0.5f, y + 0.03f, 0f);
            mark.transform.localScale = new Vector3(Mathf.Max(0.4f, Mathf.Abs(x1 - x0)), 0.12f, 2.5f);
            Destroy(mark, Mathf.Max(0.1f, life));
            live.Add(mark);
        }

        void SpawnShockwaves(float rightStart, float leftStart, float life)
        {
            float lo = Mathf.Max(leftX, minX - 3f), hi = Mathf.Min(rightX, maxX + 2.5f); // they die against the step and the wall
            foreach (var (dir, x) in new[] { (1, Mathf.Max(rightStart, leftStart)), (-1, Mathf.Min(rightStart, leftStart)) })
            {
                // a running ridge of crystal shards breaking out of the floor, leaning the way it runs (no primitives)
                var go = new GameObject("SlamWave");
                go.transform.position = new Vector3(x, floorY + cfg.shockSize * 0.5f, 0f);
                for (int k = 0; k < 4; k++)
                {
                    var sh = new GameObject("Shard");
                    sh.transform.SetParent(go.transform, false);
                    sh.transform.localPosition = new Vector3(-dir * k * 0.22f, -cfg.shockSize * 0.5f, (k - 1.5f) * 0.35f);
                    sh.transform.localRotation = Quaternion.Euler(0f, 0f, -dir * (18f + k * 10f));
                    sh.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(640 + k, cfg.shockSize * (1.3f - k * 0.2f), 0.22f);
                    sh.AddComponent<MeshRenderer>().sharedMaterial = k % 2 == 0 && crackMat != null ? crackMat : crystal; // glowing shards lead
                }
                go.AddComponent<Hazard>().Init(game, new Vector3(dir * cfg.shockSpeed, 0, 0), life, lo, hi, new Vector3(cfg.shockSize, cfg.shockSize, 2f), cfg.damage);
                live.Add(go);
            }
        }

        // Where something dropped from high above `from` comes to rest: step down out of any rock, then the first solid
        // surface below. Platforms stop falling crystals and rocks, so the hero can take cover under a ledge.
        float Landing(float x, float from, out float spawnY)
        {
            if (surfaceBelow == null) { spawnY = from; return floorY; }
            float probe = from, land = surfaceBelow(x, probe);
            while (land > probe + 0.01f && probe > floorY) { probe -= 1f; land = surfaceBelow(x, probe); }
            spawnY = ceilingAbove != null ? Mathf.Min(from, ceilingAbove(x, land + 0.1f) - 0.2f) : from;
            return land;
        }

        void SpawnRain(float px)
        {
            int n = Mathf.Max(1, cfg.rainCount);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Clamp(px + (i - (n - 1) * 0.5f) * cfg.rainSpacing, leftX + 1.5f, rightX - 1.5f);
                float under = surfaceBelow != null ? surfaceBelow(x, Mathf.Max(floorY, game.PlayerPosition.y) + 0.5f) : floorY;
                float sy = Landing(x, under + cfg.rainHeight, out float spawnY); // a ledge above the hero shields him
                Mark(x - 0.6f, x + 0.6f, sy, tel);
                var spike = new GameObject("FallingCrystal");
                spike.transform.position = new Vector3(x, spawnY, 0f);
                spike.transform.rotation = Quaternion.Euler(180f, 0, 0);
                spike.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(500 + (int)(x * 3), 1.8f, 0.4f);
                spike.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                // Each crystal shatters audibly on landing (mezcla.md 5.2: crystal_fall 0.5, at most 3 at once).
                spike.AddComponent<Hazard>().InitFalling(game, tel, sy + 1.8f, new Vector3(0.6f, 1.8f, 2f), cfg.damage, "crystal_fall", 0.5f);
                live.Add(spike);
            }
        }

        // Cave-in rocks whose delay has run out start falling from the ceiling.
        void ReleaseRocks()
        {
            for (int i = pendingRocks.Count - 1; i >= 0; i--)
            {
                if (stateT < pendingRocks[i].at && st == State.CaveWindup) continue;
                float x = pendingRocks[i].x;
                pendingRocks.RemoveAt(i);
                if (st != State.CaveWindup) continue; // interrupted (defeat): the rocks stay up
                float sy = Landing(x, floorY + 12f, out float top);
                var rock = new GameObject("FallingRock");
                rock.transform.position = new Vector3(x, top, 0f);
                rock.transform.rotation = Quaternion.Euler(180f, 0, 0);
                rock.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(700 + (int)(x * 7), 1.8f, cfg.caveWidth * 0.45f);
                rock.AddComponent<MeshRenderer>().sharedMaterial = stoneDark;
                var hz = rock.AddComponent<Hazard>();
                hz.InitFalling(game, 0f, sy + 1.8f, new Vector3(cfg.caveWidth * 0.8f, 1.8f, 2f), cfg.damage, "crystal_fall");
                hz.Landed = at => RockLanded(rock, x, sy);
                live.Add(rock);
            }
        }
    }

    /// <summary>A damaging moving object: a ground shockwave, or a crystal/rock that falls after a delay.</summary>
    public sealed class Hazard : MonoBehaviour
    {
        ZoneGame game; Vector3 velocity, size = new(0.8f, 0.8f, 2f); float life, delay, landY = float.NegativeInfinity; float minX = float.NegativeInfinity, maxX = float.PositiveInfinity;
        bool falling, landed, hit; int damage = 1; string landSound; float landVolume = 0.8f;
        /// <summary>Called once when a falling hazard lands (its position).</summary>
        public Action<Vector3> Landed;

        /// <summary>Moving hazard (hurt box 0.8 m, 1 heart).</summary>
        public void Init(ZoneGame g, Vector3 v, float lifetime, float min, float max) { game = g; velocity = v; life = lifetime; minX = min; maxX = max; }
        /// <summary>Moving hazard with its hurt box and damage.</summary>
        public void Init(ZoneGame g, Vector3 v, float lifetime, float min, float max, Vector3 hurtSize, int hearts) { Init(g, v, lifetime, min, max); size = hurtSize; damage = hearts; }
        /// <summary>Falls after <paramref name="wait"/> s and stops at <paramref name="stopY"/>.</summary>
        public void InitFalling(ZoneGame g, float wait, float stopY) { game = g; delay = wait; landY = stopY; falling = true; life = wait + 1.2f; size = new Vector3(0.6f, 1.8f, 2f); }
        /// <summary>Falling hazard with its hurt box (hanging below the pivot), damage and landing sound (and its volume).</summary>
        public void InitFalling(ZoneGame g, float wait, float stopY, Vector3 hurtSize, int hearts, string sound = null, float soundVolume = 0.8f)
        { InitFalling(g, wait, stopY); size = hurtSize; damage = hearts; landSound = sound; landVolume = soundVolume; }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f || transform.position.x < minX || transform.position.x > maxX) { Destroy(gameObject); return; }
            if (falling)
            {
                delay -= dt;
                if (delay > 0f || landed) return;
                var p = transform.position;
                p.y = Mathf.Max(landY, p.y - 24f * dt);
                transform.position = p;
                if (p.y <= landY + 0.01f)
                {
                    // landed: harmless, it only lingers to shatter
                    landed = true;
                    Landed?.Invoke(p);
                    if (landSound != null) Nucleo.Audio.NucleoAudio.Current?.Play(landSound, p, landVolume);

                    game.Fx.Play("dust-poof", new Vector3(p.x, landY - 1.8f, 0f), 0.8f);
                    return;
                }
            }
            else transform.position += velocity * dt;
            if (hit) return;
            var b = new Bounds(transform.position + (falling ? new Vector3(0, -size.y * 0.5f, 0) : Vector3.zero), size);
            if (game.PlayerBounds.Intersects(b)) { hit = true; game.HurtPlayer(transform.position.x, damage); }
        }
    }
}
