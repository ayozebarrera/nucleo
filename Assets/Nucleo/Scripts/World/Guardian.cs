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
    /// Health bar (design/concepto.md, "Jefes con barra de vida"): punches take health; at each node threshold (66 %, 33 %)
    /// it kneels and one of its magenta nodes is exposed — no more damage until that node is purified with a charged slam.
    /// At 0 % the last node is exposed; purifying it ends the fight, the corruption leaves the guardian and it stays
    /// kneeling as scenery (no collision), and the FUERZA altar appears.
    /// <para>He walks the arena floor keeping his distance. Attacks, each telegraphed (≥ 0.4 s, 1 heart):</para>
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
    /// Idle → Roar → Idle (once, phase 2); any → Stunned (threshold) → Idle (time out or node purified);
    /// Stunned → Defeated (last node purified). Defeated is final.</para>
    /// </summary>
    public sealed class Guardian : MonoBehaviour, IPunchable, IZoneBoss
    {
        enum State { Idle, SlamWindup, SlamRecover, RainWindup, SweepWindup, SweepActive, SweepRecover, ChargeWindup, Charging, ChargeRecover,
                     LeapWindup, Leaping, LeapRecover, CaveWindup, CaveRecover, Roar, Stunned, Defeated }

        // Body geometry (the model, not tuning): collider and hurt boxes in metres, relative to the feet.
        const float BodyHeight = 4.4f, BodyWidth = 2.6f, BodyBack = 0.2f;

        GuardianConfig cfg;
        ZoneGame game;
        StoneGiant body;
        Transform flip;
        BoxCollider solid;
        readonly List<Transform> nodes = new();
        readonly List<GameObject> live = new();
        readonly List<(float at, float x)> pendingRocks = new();
        Material crystal, warn, clean, stoneDark;
        Func<float, float, float> surfaceBelow, ceilingAbove;
        float floorY, leftX, rightX, minX, maxX;
        float stateT, nextAttack, flash, tel, walkPhase, stepAcc, chargeEndX, leapFromX, leapToX, roarGrow;
        int facing = -1, chargeDir, phase;
        bool exposed, phase2, phase2Pending, colliderWanted = true, isCombo, hitThisAttack, crystalsGrown;
        State st = State.Idle, lastAttack = State.Idle;

        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True once beaten.</summary>
        public bool Defeated => st == State.Defeated;
        /// <inheritdoc/>
        public bool Engaged { get; set; }
        /// <summary>True while a node is exposed (the HUD shows it).</summary>
        public bool Exposed => exposed;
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
            float floor, float roomLeft, float roomRight, Func<float, float, float> surface, Func<float, float, float> ceiling, Material cleanStone = null)
        {
            cfg = config ?? new GuardianConfig();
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
            // Nodes: knee (low), back (mid), shoulder (high) — exposed in that order.
            Vector3[] at = { new(-0.6f, 1.2f, -1.0f), new(-0.9f, 2.8f, -0.9f), new(-0.7f, 4.1f, -0.9f) };
            for (int i = 0; i < at.Length; i++)
            {
                var n = new GameObject("Node" + i).transform;
                n.SetParent(flip, false);
                n.localPosition = at[i];
                for (int k = 0; k < 5; k++) AddCrystal(n, 400 + i * 10 + k, Quaternion.Euler(k * 30f - 60f, k * 72f, k * 20f - 40f), 0.8f, 0.28f);
                n.localScale = Vector3.one * 0.6f; // dormant nodes are small; the exposed one grows
                nodes.Add(n);
            }
            Face(-1);
            body.Apply(StoneGiant.GiantPose.Idle);
        }

        /// <summary>The room is loaded after the guardian was beaten: he kneels where he spawned, purified, without collision.</summary>
        public void MakeCorpse()
        {
            st = State.Defeated; stateT = 99f; exposed = false;
            foreach (var n in nodes) if (n != null) Destroy(n.gameObject);
            nodes.Clear();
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
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (Defeated) return false;
            if (exposed) { flash = 0.05f; return true; } // the blow glances off: no words
            Health = Mathf.Max(0f, Health - cfg.punchDamage * (ZoneGame.Current != null ? ZoneGame.Current.PunchDamageMult : 1f));
            flash = 0.12f;
            if (!phase2 && !phase2Pending && Health <= cfg.phase2Health) phase2Pending = true;
            var th = cfg.nodeThresholds;
            if (phase < th.Length && Health <= th[phase])
            {
                Health = th[phase];
                exposed = true;
                ClearAttacks();
                colliderWanted = true;
                if (transform.position.y > floorY + 0.01f) transform.position = new Vector3(transform.position.x, floorY, transform.position.z);
                Enter(State.Stunned);
                game.Shake(0.15f);
            }
            return true;
        }

        /// <summary>A purifying slam landed.</summary>
        public void OnPurify(Vector3 at, float radius, float charge)
        {
            if (Defeated || !exposed) return;
            var n = nodes[phase];
            if (Vector3.Distance(n.position, at) > radius + 0.5f) return;
            if (charge < cfg.nodeCharge) { flash = 0.1f; game.Shake(0.05f); Nucleo.Audio.NucleoAudio.Current?.Play("resist", n.position, 0.7f); return; }
            game.Fx.Play("node-break", n.position, 1f, false, -1.4f);
            Nucleo.Audio.NucleoAudio.Current?.Play("node_break", n.position);
            foreach (Transform c in n) c.gameObject.AddComponent<Chunk>().velocity = new Vector3(Random.Range(-4f, 4f), Random.Range(3f, 7f), 0f);
            n.DetachChildren();
            Destroy(n.gameObject);
            game.Shake(0.25f);
            exposed = false;
            phase++;
            if (phase >= cfg.nodeThresholds.Length) Fall();
            else { Enter(State.Idle); nextAttack = cfg.attackGap; }
        }

        void Fall()
        {
            Enter(State.Defeated);
            ClearAttacks();
            Purify();
            game.OnBossDefeated();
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
        void OnDestroy() => ClearAttacks();

        void ClearAttacks() { foreach (var g in live) if (g != null) Destroy(g); live.Clear(); pendingRocks.Clear(); }

        void Enter(State s) { st = s; stateT = 0f; }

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
            if (phase2) options.Add(State.CaveWindup);
            if (options.Count > 1) options.RemoveAll(o => o == lastAttack);
            isCombo = false;
            Begin(options[Random.Range(0, options.Count)], player);
        }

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
                    float shift = Random.Range(-1f, 1f) * cfg.caveSpacing * 0.25f;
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
            if (phase2 && !isCombo && !exposed && Random.value < cfg.phase2ComboChance)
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
            nextAttack = exposed ? cfg.attackGapExposed : cfg.attackGap * (phase2 ? cfg.phase2GapMult : 1f);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || cfg == null) return;
            float dt = Time.deltaTime;
            stateT += dt; flash -= dt;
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
                    if (!Engaged) break; // dormant: breathes in place until the hero comes close
                    if (phase2Pending && !exposed) { phase2Pending = false; phase2 = true; Enter(State.Roar); game.Shake(0.3f); Sfx("boss_slam", 1f); Sfx("boss_shockwave", 0.7f); break; }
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
                        game.Shake(0.2f); Sfx("boss_slam", 1f); Sfx("boss_shockwave", 0.8f);
                        game.Fx.Play("boss-quake", new Vector3(pos.x + facing * 2.5f, floorY, 0f), 1f);
                        Enter(State.SlamRecover);
                    }
                    break;
                case State.SlamRecover:
                    p = StoneGiant.StrikePose(2.0f + stateT, 2.0f);
                    if (stateT > cfg.slamRecover) EndAttack(State.SlamRecover);
                    break;
                case State.RainWindup:
                    p.frontHand = StoneGiant.RaisedHand; p.lean = 8f;
                    if (stateT > tel + cfg.rainRecover) EndAttack(State.RainWindup);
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
                    Face(leapToX >= pos.x ? 1 : -1);
                    p.crouch = -0.45f * k; p.lean = Mathf.Lerp(-8f, -18f, k);
                    p.frontHand = Vector2.Lerp(StoneGiant.IdleFrontHand, new Vector2(0.9f, -1.3f), k); p.backHand = Vector2.Lerp(StoneGiant.IdleBackHand, new Vector2(0.5f, -1.3f), k);
                    if (stateT >= tel) { Enter(State.Leaping); colliderWanted = false; Sfx("jump", 1f); game.Fx.Play("dust-poof", new Vector3(pos.x, floorY, 0f), 1.2f); }
                    break;
                case State.Leaping:
                {
                    float t = Mathf.Clamp01(stateT / cfg.leapTime);
                    pos.x = Mathf.Lerp(leapFromX, leapToX, t);
                    pos.y = floorY + 4f * cfg.leapArc * t * (1f - t);
                    p.frontHand = StoneGiant.RaisedHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(-0.2f, 0.8f); p.crouch = 0.1f; p.legSwing = -10f;
                    if (t >= 1f)
                    {
                        pos.y = floorY;
                        colliderWanted = true;
                        game.Shake(0.28f);
                        game.Fx.Play("heavy-landing", new Vector3(pos.x, floorY, 0f), 1.4f);
                        game.Fx.Play("boss-quake", new Vector3(pos.x, floorY, 0f), 1f);
                        Sfx("land_heavy", 1f); Sfx("boss_slam", 0.9f);
                        Hurt(new Bounds(new Vector3(pos.x, floorY + 1.2f, 0f), new Vector3(cfg.leapLandRadius * 2f, 2.4f, 2f)));
                        SpawnShockwaves(pos.x + 1.6f, pos.x - 1.6f, cfg.landWaveLife);
                        Face(player.x >= pos.x ? 1 : -1);
                        Enter(State.LeapRecover);
                    }
                    break;
                }
                case State.LeapRecover:
                    p.crouch = Mathf.Lerp(-0.4f, 0f, Mathf.Clamp01(stateT / cfg.leapRecover)); p.frontHand = StoneGiant.SlamHand; p.lean = -20f;
                    if (stateT >= cfg.leapRecover) EndAttack(State.LeapRecover);
                    break;
                case State.CaveWindup:
                    // both fists up, then down on the floor at the end of the telegraph: the ceiling answers
                    p.frontHand = k < 1f ? StoneGiant.RaisedHand : StoneGiant.SlamHand; p.backHand = k < 1f ? StoneGiant.RaisedHand + new Vector2(-0.3f, 0f) : StoneGiant.SlamHand;
                    p.lean = k < 1f ? 10f : -26f; p.crouch = k < 1f ? 0f : -0.3f;
                    if (Crossed(tel, dt)) { game.Shake(0.3f); Sfx("boss_slam", 1f); game.Fx.Play("boss-quake", new Vector3(pos.x, floorY, 0f), 1f); }
                    if (pendingRocks.Count == 0 && stateT >= tel) Enter(State.CaveRecover);
                    break;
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
                case State.Stunned:
                    // Kneels, the node pulses; after a while it fights on (still exposed until purified).
                    p.lean = -24f; p.crouch = -0.35f; p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(0.4f, -0.3f);
                    if (stateT > cfg.stunTime) { Enter(State.Idle); nextAttack = 1.5f; }
                    break;
                case State.Defeated:
                {
                    float dk = Mathf.Clamp01(stateT / 1.5f);
                    p.lean = Mathf.Lerp(0f, -35f, dk); p.crouch = Mathf.Lerp(0f, -0.45f, dk);
                    p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(0.5f, -0.3f);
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

            if (flash > 0f) p.lean += 6f; // a small recoil when punched
            body.Apply(p);
            // Solid only when wanted and not on top of the hero (after a charge or a leap he may land over him).
            if (st != State.Defeated) solid.enabled = colliderWanted && !game.PlayerBounds.Intersects(BodyBounds);
            // The exposed node grows and pulses.
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null)
                {
                    bool open = exposed && i == phase;
                    float target = open ? 1.25f + Mathf.Sin(Time.time * 6f) * 0.12f : 0.6f;
                    nodes[i].localScale = Vector3.one * Mathf.MoveTowards(nodes[i].localScale.x, target, dt * 3f);
                }
        }

        bool Crossed(float t, float dt) => stateT >= t && stateT - dt < t;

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
            game.Fx.Play("node-break", transform.position + Vector3.up * 3.5f, 1f, false, -1.4f);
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
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<MeshRenderer>().sharedMaterial = crystal;
                go.transform.position = new Vector3(x, floorY + cfg.shockSize * 0.5f, 0f);
                go.transform.localScale = new Vector3(cfg.shockSize, cfg.shockSize, 2.5f);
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
                spike.AddComponent<Hazard>().InitFalling(game, tel, sy + 1.8f, new Vector3(0.6f, 1.8f, 2f), cfg.damage);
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
                if (st != State.CaveWindup) continue; // interrupted (stun): the rocks stay up
                float sy = Landing(x, floorY + 12f, out float top);
                var rock = new GameObject("FallingRock");
                rock.transform.position = new Vector3(x, top, 0f);
                rock.transform.rotation = Quaternion.Euler(180f, 0, 0);
                rock.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(700 + (int)(x * 7), 1.8f, cfg.caveWidth * 0.45f);
                rock.AddComponent<MeshRenderer>().sharedMaterial = stoneDark;
                rock.AddComponent<Hazard>().InitFalling(game, 0f, sy + 1.8f, new Vector3(cfg.caveWidth * 0.8f, 1.8f, 2f), cfg.damage, "crystal_fall");
                live.Add(rock);
            }
        }
    }

    /// <summary>A damaging moving object: a ground shockwave, or a crystal/rock that falls after a delay.</summary>
    public sealed class Hazard : MonoBehaviour
    {
        ZoneGame game; Vector3 velocity, size = new(0.8f, 0.8f, 2f); float life, delay, landY = float.NegativeInfinity; float minX = float.NegativeInfinity, maxX = float.PositiveInfinity;
        bool falling, landed, hit; int damage = 1; string landSound;

        /// <summary>Moving hazard (hurt box 0.8 m, 1 heart).</summary>
        public void Init(ZoneGame g, Vector3 v, float lifetime, float min, float max) { game = g; velocity = v; life = lifetime; minX = min; maxX = max; }
        /// <summary>Moving hazard with its hurt box and damage.</summary>
        public void Init(ZoneGame g, Vector3 v, float lifetime, float min, float max, Vector3 hurtSize, int hearts) { Init(g, v, lifetime, min, max); size = hurtSize; damage = hearts; }
        /// <summary>Falls after <paramref name="wait"/> s and stops at <paramref name="stopY"/>.</summary>
        public void InitFalling(ZoneGame g, float wait, float stopY) { game = g; delay = wait; landY = stopY; falling = true; life = wait + 1.2f; size = new Vector3(0.6f, 1.8f, 2f); }
        /// <summary>Falling hazard with its hurt box (hanging below the pivot), damage and landing sound.</summary>
        public void InitFalling(ZoneGame g, float wait, float stopY, Vector3 hurtSize, int hearts, string sound = null)
        { InitFalling(g, wait, stopY); size = hurtSize; damage = hearts; landSound = sound; }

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
                    if (landSound != null) Nucleo.Audio.NucleoAudio.Current?.Play(landSound, p, 0.8f);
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
