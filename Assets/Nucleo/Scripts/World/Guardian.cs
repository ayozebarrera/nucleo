using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The guardian of La Grieta (G11): a corrupted stone giant like the player, twice its size, rooted in place.
    /// Three magenta nodes on its body must be purified with a charged slam (charge ≥ <see cref="NodeCharge"/>); it attacks
    /// with a ground slam (a shockwave to jump over) and a rain of crystals (marked on the floor first). Contact hurts.
    /// When the last node breaks it falls, the corruption leaves it, and the altar of FUERZA appears.
    /// </summary>
    public sealed class Guardian : MonoBehaviour
    {
        /// <summary>Charge a slam needs to break a node.</summary>
        public const float NodeCharge = 0.5f;

        ZoneGame game;
        StoneGiant body;
        readonly List<Transform> nodes = new();
        Material crystal, warn;
        float stateT, nextAttack = 2f;
        enum State { Idle, SlamTelegraph, SlamRecover, RainTelegraph, Stagger, Defeated }
        State st = State.Idle;
        float floorY, leftX, rightX;
        readonly List<GameObject> live = new();
        float scale;
        Material clean;

        /// <summary>True once beaten.</summary>
        public bool Defeated => st == State.Defeated;

        /// <summary>Builds the guardian at the spawn point (feet), facing left.</summary>
        public void Build(ZoneGame g, TextAsset golem, Material stone, Material stoneDark, Material crystalMat, Material warnMat, float floor, float roomLeft, float roomRight, Material cleanStone = null)
        {
            clean = cleanStone;
            game = g; crystal = crystalMat; warn = warnMat; floorY = floor; leftX = roomLeft; rightX = roomRight;
            body = new GameObject("GuardianBody").AddComponent<StoneGiant>();
            body.transform.SetParent(transform, false);
            scale = 4.6f / 2.7f;
            body.transform.localScale = new Vector3(-scale, scale, scale);
            var core = stone; // no warm core: the corruption has taken it
            body.Build(golem, stone, stoneDark, core);
            // Nodes: shoulder (high), back (mid), knee (low).
            Vector3[] at = { new(-0.4f, 4.0f, -0.9f), new(0.7f, 2.7f, -0.6f), new(-0.2f, 1.0f, -0.8f) };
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
                    c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(400 + i * 10 + k, 0.9f, 0.3f);
                    c.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                }
                nodes.Add(n);
            }
            body.Apply(StoneGiant.GiantPose.Idle);
        }

        /// <summary>World centre of the body, for contact damage and the camera.</summary>
        public Bounds BodyBounds => new(transform.position + new Vector3(0, 2.2f, 0), new Vector3(3.2f, 4.4f, 2f));

        /// <summary>A purifying slam landed.</summary>
        public void OnPurify(Vector3 at, float radius, float charge)
        {
            if (Defeated) return;
            // One node per slam: the nearest one inside the wave.
            int best = -1; float bestD = float.MaxValue;
            for (int j = 0; j < nodes.Count; j++) { float d = Vector3.Distance(nodes[j].position, at); if (d <= radius && d < bestD) { bestD = d; best = j; } }
            for (int i = nodes.Count - 1; i >= 0; i--)
            {
                if (i != best) continue;
                var n = nodes[i];
                if (charge < NodeCharge) { game.Say("El nodo resiste. Hace falta más carga."); continue; }
                foreach (Transform c in n) c.gameObject.AddComponent<Nucleo.Movement.Chunk>().velocity = new Vector3(Random.Range(-4f, 4f), Random.Range(3f, 7f), 0f);
                n.DetachChildren();
                Destroy(n.gameObject);
                nodes.RemoveAt(i);
                game.Shake(0.25f);
                if (nodes.Count == 0) { Fall(); return; }
                st = State.Stagger; stateT = 0f;
            }
        }

        void Fall()
        {
            st = State.Defeated; stateT = 0f;
            foreach (var g in live) if (g != null) Destroy(g);
            live.Clear();
            // The corruption leaves it: plain stone again.
            if (clean != null) foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = clean; r.sharedMaterials = ms; }
            game.OnBossDefeated();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            stateT += dt;
            var player = game.PlayerPosition;
            var p = StoneGiant.GiantPose.Idle;
            p.crouch = Mathf.Sin(Time.time * 1.3f) * 0.02f;
            switch (st)
            {
                case State.Idle:
                    nextAttack -= dt;
                    if (nextAttack <= 0f)
                    {
                        st = Mathf.Abs(player.x - transform.position.x) < 9f && Random.value < 0.6f ? State.SlamTelegraph : State.RainTelegraph;
                        stateT = 0f;
                        if (st == State.RainTelegraph) SpawnRain(player.x);
                    }
                    break;
                case State.SlamTelegraph:
                {
                    // Raise (readable), then slam: same strike as the player's, bigger.
                    float k = Mathf.Clamp01(stateT / 0.9f);
                    p = StoneGiant.StrikePose(0.7f + k * 1.3f, 2.0f);
                    if (stateT >= 0.9f + 0.15f) { SpawnShockwave(); game.Shake(0.2f); st = State.SlamRecover; stateT = 0f; }
                    break;
                }
                case State.SlamRecover:
                    p = StoneGiant.StrikePose(2.0f + stateT, 2.0f);
                    if (stateT > 1.2f) { st = State.Idle; nextAttack = 1.4f; }
                    break;
                case State.RainTelegraph:
                    p.frontHand = StoneGiant.RaisedHand; p.lean = 8f;
                    if (stateT > 1.6f) { st = State.Idle; nextAttack = 1.2f; }
                    break;
                case State.Stagger:
                    p.lean = 20f; p.crouch = -0.2f;
                    if (stateT > 1.0f) { st = State.Idle; nextAttack = 1.0f; }
                    break;
                case State.Defeated:
                {
                    float k = Mathf.Clamp01(stateT / 1.5f);
                    p.lean = Mathf.Lerp(0f, -35f, k); p.crouch = Mathf.Lerp(0f, -0.45f, k);
                    p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.IdleBackHand + new Vector2(0.5f, -0.3f);
                    break;
                }
            }
            body.Apply(p);
            if (!Defeated && game.PlayerBounds.Intersects(BodyBounds)) game.HurtPlayer(transform.position.x, 1);
        }

        void SpawnShockwave()
        {
            foreach (int dir in new[] { -1, 1 })
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<MeshRenderer>().sharedMaterial = crystal;
                go.transform.position = new Vector3(transform.position.x + dir * 2.2f, floorY + 0.45f, 0f);
                go.transform.localScale = new Vector3(0.8f, 0.9f, 2.5f);
                go.AddComponent<Hazard>().Init(game, new Vector3(dir * 9f, 0, 0), 2.5f, leftX, rightX);
                live.Add(go);
            }
        }

        void SpawnRain(float px)
        {
            foreach (float off in new[] { -2.5f, 0f, 2.5f })
            {
                float x = Mathf.Clamp(px + off, leftX + 1.5f, transform.position.x - 3f);
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(mark.GetComponent<Collider>());
                mark.GetComponent<MeshRenderer>().sharedMaterial = warn;
                mark.transform.position = new Vector3(x, floorY + 0.03f, 0f);
                mark.transform.localScale = new Vector3(1.2f, 0.06f, 2.5f);
                Destroy(mark, 0.95f);
                var spike = new GameObject("FallingCrystal");
                spike.transform.position = new Vector3(x, floorY + 9f, 0f);
                spike.transform.rotation = Quaternion.Euler(180f, 0, 0);
                spike.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(500 + (int)(x * 3), 1.8f, 0.4f);
                spike.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                spike.AddComponent<Hazard>().InitFalling(game, 0.9f, floorY + 1.8f);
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
        public void InitFalling(ZoneGame g, float wait, float stopY) { game = g; delay = wait; landY = stopY; falling = true; life = wait + 1.6f; }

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
                p.y = Mathf.Max(landY, p.y - 26f * dt);
                transform.position = p;
            }
            else transform.position += velocity * dt;
            var b = new Bounds(transform.position + (falling ? new Vector3(0, -0.9f, 0) : Vector3.zero), falling ? new Vector3(0.6f, 1.8f, 2f) : new Vector3(0.8f, 0.9f, 2f));
            if (game.PlayerBounds.Intersects(b)) game.HurtPlayer(transform.position.x, 1);
        }
    }
}
