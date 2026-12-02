using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'b' Brote espinoso (design/mapa/plan-v2.md): a rooted, corrupted cactus-sprout (Quaternius "Cactoro", CC0). While
    /// the golem is in range it telegraphs (the pod swells and its thorns glow, ≥ 0.4 s) and spits a seed in an arc at
    /// where the golem stands, every few seconds. 3 hits, or walk between shots. Rooted: a punch only bends it back.
    /// <para>Attack cycle: Ready → Telegraph → Active (spit) → Recover → Cooldown (interval) → Ready.</para>
    /// </summary>
    public sealed class BroteEnemy : Enemy
    {
        BroteTuning B;
        AttackCycle cycle;
        float lean;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.brote;
        /// <inheritdoc/>
        protected override string ModelName => "brote";
        /// <inheritdoc/>
        protected override float Size => 1.3f;
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (4, 0.3f);
        /// <inheritdoc/>
        protected override (Vector2 size, Vector2 centre) Body => (new Vector2(0.9f, 1.25f), new Vector2(0f, 0.62f));

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => cycle != null ? cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override (string s, string m, string l, string h, float emission, bool corrupt) Paint(string src) => src switch
        {
            // living base: a sick dark green plant; its flower/secondary parts turned into magenta crystal that glows
            "Cactoro_Main" => ("1c2620", "2e3d30", "46573f", "65734f", 0f, false),
            "Cactoro_Secondary" => ("2e1636", "4a2156", "6b2d78", "9c3c9e", 0.15f, true),
            "Cactoro_Red" => ("6b2d78", "9c3c9e", "d055c9", "f29be6", 0.3f, true),
            "Eye_White" => ("9c3c9e", "d055c9", "f29be6", "ffd6f7", 0.6f, true),
            _ => ("0e0a12", "1c1924", "2e1636", "4a2156", 0f, false),
        };

        /// <inheritdoc/>
        protected override void Setup()
        {
            B = (BroteTuning)T;
            // rooted on the floor under its cell
            pose.position = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.yMin, 0f));
            cycle = new AttackCycle(B.telegraph, B.spit, B.recover, B.interval, B.firstDelay);
            anim.Play("idle", true, true, Mathf.Abs(ProcMesh.Hash(seed, 5, 5, 5)));
            Face(-1);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var entered = cycle.Tick(dt);
            var golem = game.PlayerPosition;
            bool inRange = Mathf.Abs(golem.x - pose.position.x) < B.range && Mathf.Abs(golem.y - pose.position.y) < 6f;
            float swell = 1f;
            switch (cycle.Phase)
            {
                case AttackPhase.Ready:
                    Face(golem.x >= pose.position.x ? 1 : -1);
                    if (inRange) { cycle.Begin(); Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}"); Sound(T.telegraphSound, T.telegraphVolume); }
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    break;
                case AttackPhase.Telegraph:
                {
                    float k = cycle.TelegraphProgress;
                    swell = 1f + 0.16f * k + 0.03f * Mathf.Sin(Time.time * 50f) * k;
                    glow = k;
                    Face(golem.x >= pose.position.x ? 1 : -1);
                    break;
                }
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active) Spit(golem);
                    glow = 1f;
                    break;
                default:
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2.5f);
                    if (anim.Finished || anim.ClipName == "idle") anim.Play("idle", true);
                    break;
            }
            if (cycle.Phase != AttackPhase.Telegraph && anim.Finished) anim.Play("idle", true);
            // a punch bends it back; it springs up again
            lean = Mathf.MoveTowards(lean, 0f, dt * 90f);
            pose.localRotation = Quaternion.Euler(0f, 0f, lean);
            pose.localScale = new Vector3(1f / Mathf.Sqrt(swell), swell, 1f / Mathf.Sqrt(swell));
        }

        void Spit(Vector3 golem)
        {
            anim.Play("attack", false, true);
            Sound(T.attackSound, T.attackVolume);
            var mouth = pose.position + new Vector3(facing * 0.35f, 0.95f, 0f);
            var target = golem + new Vector3(0f, 0.9f, 0f);
            var v = Ballistics.Launch(mouth, target, B.seedFlight, B.seedGravity);
            var go = new GameObject("Seed");
            go.transform.SetParent(room.transform, true);
            go.AddComponent<Seed>().Launch(game, B, mouth, v, seed, this);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from)
        {
            lean = (HurtBounds.center.x >= from.x ? -1f : 1f) * 22f;
            if (anim.Has("hit") && cycle.Phase != AttackPhase.Telegraph) anim.Play("hit", false, true);
        }

        /// <summary>True when cell under the world point is solid (for the seeds).</summary>
        internal bool Blocks(Vector3 p) => SolidPoint(p);
    }

    /// <summary>The brote's seed: flies in an arc, hurts on contact (1 heart), pops on rock; a punch knocks it out of the air.</summary>
    public sealed class Seed : MonoBehaviour, IPunchable
    {
        ZoneGame game; BroteTuning B; BroteEnemy owner;
        Vector2 from, vel; float t;
        Transform spin;

        /// <summary>Starts the flight.</summary>
        public void Launch(ZoneGame g, BroteTuning tuning, Vector3 start, Vector2 velocity, int seed, BroteEnemy brote)
        {
            game = g; B = tuning; owner = brote; from = start; vel = velocity;
            transform.position = start;
            spin = new GameObject("Pod").transform; spin.SetParent(transform, false);
            var m = g.NewToon("2e1636", "6b2d78", "9c3c9e", "f29be6");
            m.SetFloat("_CorruptImmune", 1f); m.SetColor("_Emission", NucleoPaletteGlow);
            float r = B.seedRadius * 2f;
            spin.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed + (int)(Time.time * 60f), new Vector3(r, r * 0.8f, r), 1, 0.3f);
            spin.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = B.seedRadius;
        }

        static Color NucleoPaletteGlow => Nucleo.Rendering.NucleoPalette.Hex("d055c9") * 0.5f;

        void Update()
        {
            if (game == null) return;
            t += Time.deltaTime;
            var p = Ballistics.At(from, vel, B.seedGravity, t);
            transform.position = new Vector3(p.x, p.y, 0f);
            spin.localRotation = Quaternion.Euler(0f, 0f, -t * 540f * Mathf.Sign(vel.x));
            var b = new Bounds(transform.position, Vector3.one * B.seedRadius * 2f);
            if (b.Intersects(game.PlayerBounds)) { game.HurtPlayer(p.x, B.damage); Pop(); return; }
            if (t > B.seedLife || (owner != null && owner.Blocks(transform.position)) || owner == null) Pop();
        }

        /// <inheritdoc/>
        public bool OnPunched(Vector3 at, int facing) { Pop(); return true; }

        void Pop()
        {
            game.Fx.Play("dust-poof", transform.position, 0.35f, false, -1.2f);
            game.Fx.Motes(new Bounds(transform.position, Vector3.one * 0.5f), 5, Enemy.CorruptMotes, -1.25f, (int)(t * 1000f), 0.5f, 0.6f);
            Destroy(gameObject);
        }
    }
}
