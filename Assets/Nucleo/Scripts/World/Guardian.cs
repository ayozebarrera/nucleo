using System.Collections.Generic;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The guardian of La Grieta (G11): a corrupted stone giant like the player, about twice its size, rooted in place.
    /// Health bar (design/concepto.md, "Jefes con barra de vida"): punches take health; at 66 % and 33 % it is stunned and
    /// one of its magenta nodes is exposed — it can't be hurt again until that node is purified with a charged slam. At 0 %
    /// the last node is exposed; purifying it ends the fight, the corruption leaves the guardian and the FUERZA altar appears.
    /// Attacks (deliberately slow for a heavy hero): a ground slam with a shockwave to jump over, and a rain of crystals
    /// marked on the floor first.
    /// </summary>
    public sealed class Guardian : MonoBehaviour, IPunchable, IZoneBoss
    {
        /// <summary>Charge a slam needs to break an exposed node.</summary>
        public const float NodeCharge = 0.4f;
        /// <summary>Health lost per punch (of 100).</summary>
        public const float PunchDamage = 9f;
        /// <summary>Health thresholds that stun the guardian and expose a node.</summary>
        static readonly float[] Thresholds = { 66f, 33f, 0f };

        ZoneGame game;
        StoneGiant body;
        readonly List<Transform> nodes = new();
        Material crystal, warn, clean;
        float stateT, nextAttack = 2.5f, flash;
        enum State { Idle, SlamTelegraph, SlamRecover, RainTelegraph, Stunned, Defeated }
        State st = State.Idle;
        float floorY, leftX, rightX;
        readonly List<GameObject> live = new();
        int phase;                 // how many thresholds have been reached
        bool exposed;              // a node is exposed and health is locked until it is purified

        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True once beaten.</summary>
        public bool Defeated => st == State.Defeated;
        /// <summary>True while a node is exposed (the HUD shows it).</summary>
        public bool Exposed => exposed;

        /// <summary>Builds the guardian at the spawn point (feet), facing left.</summary>
        public void Build(ZoneGame g, TextAsset golem, Material stone, Material stoneDark, Material crystalMat, Material warnMat, float floor, float roomLeft, float roomRight, Material cleanStone = null)
        {
            game = g; crystal = crystalMat; warn = warnMat; floorY = floor; leftX = roomLeft; rightX = roomRight; clean = cleanStone;
            body = new GameObject("GuardianBody").AddComponent<StoneGiant>();
            body.transform.SetParent(transform, false);
            float scale = 4.6f / 2.7f;
            body.transform.localScale = new Vector3(-scale, scale, scale);
            body.Build(golem, stone, stoneDark, stone); // no warm core: the corruption has taken it
            // Solid body: punches land on it and the player can't walk through.
            var col = new GameObject("Solid");
            col.transform.SetParent(transform, false);
            col.transform.localPosition = new Vector3(0.2f, 2.2f, 0.2f);
            col.AddComponent<BoxCollider>().size = new Vector3(2.6f, 4.4f, 3f);
            // Nodes: knee (low), back (mid), shoulder (high) — exposed in that order.
            Vector3[] at = { new(-0.6f, 1.2f, -1.0f), new(-0.9f, 2.8f, -0.9f), new(-0.7f, 4.1f, -0.9f) };
            for (int i = 0; i < at.Length; i++)
            {
                var n = new GameObject("Node" + i).transform;
                n.SetParent(transform, false);
                n.localPosition = at[i];
                for (int k = 0; k < 5; k++)
                {
                    var c = new GameObject("Crystal");
                    c.transform.SetParent(n, false);
                    c.transform.localRotation = Quaternion.Euler(k * 30f - 60f, k * 72f, k * 20f - 40f);
                    c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(400 + i * 10 + k, 0.8f, 0.28f);
                    c.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                }
                n.localScale = Vector3.one * 0.6f; // dormant nodes are small; the exposed one grows
                nodes.Add(n);
            }
            body.Apply(StoneGiant.GiantPose.Idle);
        }

        /// <summary>Body bounds (world).</summary>
        public Bounds BodyBounds => new(transform.position + new Vector3(0.2f, 2.2f, 0f), new Vector3(2.8f, 4.4f, 2f));

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing)
        {
            if (Defeated) return false;
            if (exposed) { flash = 0.05f; return true; } // the blow glances off: no words
            Health = Mathf.Max(0f, Health - PunchDamage * (ZoneGame.Current != null ? ZoneGame.Current.PunchDamageMult : 1f));
            flash = 0.12f;
            if (phase < Thresholds.Length && Health <= Thresholds[phase])
            {
                Health = Thresholds[phase];
                exposed = true;
                st = State.Stunned; stateT = 0f;
                ClearAttacks();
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
            if (charge < NodeCharge) { flash = 0.1f; game.Shake(0.05f); return; }
            game.Fx.Play("node-break", n.position, 1f, false, -1.4f);
            Nucleo.Audio.NucleoAudio.Current?.Play("node_break", n.position);
            foreach (Transform c in n) c.gameObject.AddComponent<Chunk>().velocity = new Vector3(Random.Range(-4f, 4f), Random.Range(3f, 7f), 0f);
            n.DetachChildren();
            Destroy(n.gameObject);
            game.Shake(0.25f);
            exposed = false;
            phase++;
            if (phase >= Thresholds.Length) Fall();
            else { st = State.Idle; nextAttack = 2.0f; }
        }

        void Fall()
        {
            st = State.Defeated; stateT = 0f;
            ClearAttacks();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false; // the corpse is scenery: it must not block
            if (clean != null) foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = clean; r.sharedMaterials = ms; }
            game.OnBossDefeated();
        }

        void ClearAttacks() { foreach (var g in live) if (g != null) Destroy(g); live.Clear(); }

        void Update()
        {
            float dt = Time.deltaTime;
            stateT += dt; flash -= dt;
            var player = game.PlayerPosition;
            var p = StoneGiant.GiantPose.Idle;
            p.crouch = Mathf.Sin(Time.time * 1.3f) * 0.02f;
            switch (st)
            {
                case State.Idle:
                    nextAttack -= dt;
                    if (nextAttack <= 0f)
                    {
                        st = Mathf.Abs(player.x - transform.position.x) < 9f && Random.value < 0.55f ? State.SlamTelegraph : State.RainTelegraph;
                        stateT = 0f;
                        if (st == State.RainTelegraph) SpawnRain(player.x);
                    }
                    break;
                case State.SlamTelegraph:
                {
                    float k = Mathf.Clamp01(stateT / 1.3f);                 // long, readable wind-up
                    p = StoneGiant.StrikePose(0.7f + k * 1.3f, 2.0f);
                    if (stateT >= 1.3f + 0.15f) { SpawnShockwave(); game.Shake(0.2f); Nucleo.Audio.NucleoAudio.Current?.Play("boss_slam", transform.position, 1f); Nucleo.Audio.NucleoAudio.Current?.Play("boss_shockwave", transform.position, 0.8f); game.Fx.Play("boss-quake", new Vector3(transform.position.x - 2.5f, floorY, 0f), 1f); st = State.SlamRecover; stateT = 0f; }
                    break;
                }
                case State.SlamRecover:
                    p = StoneGiant.StrikePose(2.0f + stateT, 2.0f);
                    if (stateT > 1.4f) { st = State.Idle; nextAttack = exposed ? 3.0f : 2.2f; }
                    break;
                case State.RainTelegraph:
                    p.frontHand = StoneGiant.RaisedHand; p.lean = 8f;
                    if (stateT > 2.0f) { st = State.Idle; nextAttack = exposed ? 3.0f : 2.0f; }
                    break;
                case State.Stunned:
                    // Kneels, the node pulses; after a while it fights on (still exposed until purified).
                    p.lean = -24f; p.crouch = -0.35f; p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(0.4f, -0.3f);
                    if (stateT > 4.5f) { st = State.Idle; nextAttack = 1.5f; }
                    break;
                case State.Defeated:
                {
                    float k = Mathf.Clamp01(stateT / 1.5f);
                    p.lean = Mathf.Lerp(0f, -35f, k); p.crouch = Mathf.Lerp(0f, -0.45f, k);
                    p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(0.5f, -0.3f);
                    break;
                }
            }
            if (flash > 0f) p.lean += 6f; // a small recoil when punched
            body.Apply(p);
            // The exposed node grows and pulses.
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null)
                {
                    bool open = exposed && i == phase;
                    float target = open ? 1.25f + Mathf.Sin(Time.time * 6f) * 0.12f : 0.6f;
                    nodes[i].localScale = Vector3.one * Mathf.MoveTowards(nodes[i].localScale.x, target, dt * 3f);
                }
        }

        void SpawnShockwave()
        {
            foreach (int dir in new[] { -1, 1 })
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<MeshRenderer>().sharedMaterial = crystal;
                go.transform.position = new Vector3(transform.position.x + dir * 2.2f, floorY + 0.4f, 0f);
                go.transform.localScale = new Vector3(0.8f, 0.8f, 2.5f);
                go.AddComponent<Hazard>().Init(game, new Vector3(dir * 6.5f, 0, 0), 3.5f, leftX, rightX);
                live.Add(go);
            }
        }

        void SpawnRain(float px)
        {
            foreach (float off in new[] { -3f, 0f, 3f })
            {
                float x = Mathf.Clamp(px + off, leftX + 1.5f, transform.position.x - 3f);
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(mark.GetComponent<Collider>());
                mark.GetComponent<MeshRenderer>().sharedMaterial = warn;
                mark.transform.position = new Vector3(x, floorY + 0.03f, 0f);
                mark.transform.localScale = new Vector3(1.2f, 0.06f, 2.5f);
                Destroy(mark, 1.3f);
                var spike = new GameObject("FallingCrystal");
                spike.transform.position = new Vector3(x, floorY + 9f, 0f);
                spike.transform.rotation = Quaternion.Euler(180f, 0, 0);
                spike.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(500 + (int)(x * 3), 1.8f, 0.4f);
                spike.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                spike.AddComponent<Hazard>().InitFalling(game, 1.3f, floorY + 1.8f);
                live.Add(spike);
            }
        }
    }

    /// <summary>A damaging moving object: a ground shockwave, or a crystal that falls after a delay.</summary>
    public sealed class Hazard : MonoBehaviour
    {
        ZoneGame game; Vector3 velocity; float life, delay, landY = float.NegativeInfinity; float minX = float.NegativeInfinity, maxX = float.PositiveInfinity;
        bool falling;

        /// <summary>Moving hazard.</summary>
        public void Init(ZoneGame g, Vector3 v, float lifetime, float min, float max) { game = g; velocity = v; life = lifetime; minX = min; maxX = max; }
        /// <summary>Falls after <paramref name="wait"/> s and stops at <paramref name="stopY"/>.</summary>
        public void InitFalling(ZoneGame g, float wait, float stopY) { game = g; delay = wait; landY = stopY; falling = true; life = wait + 1.2f; }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f || transform.position.x < minX || transform.position.x > maxX) { Destroy(gameObject); return; }
            if (falling)
            {
                delay -= dt;
                if (delay > 0f) return;
                var p = transform.position;
                p.y = Mathf.Max(landY, p.y - 24f * dt);
                transform.position = p;
                if (p.y <= landY + 0.01f) return; // landed: harmless, it only lingers to shatter
            }
            else transform.position += velocity * dt;
            var b = new Bounds(transform.position + (falling ? new Vector3(0, -0.9f, 0) : Vector3.zero), falling ? new Vector3(0.6f, 1.8f, 2f) : new Vector3(0.8f, 0.8f, 2f));
            if (game.PlayerBounds.Intersects(b)) game.HurtPlayer(transform.position.x, 1);
        }
    }
}
