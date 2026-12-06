using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'x' Escoria (Los Hornos; docs/enemigos.md, "Enemigos de Los Hornos y Las Ruinas"): a lump of forge slag with
    /// cooled shards on its back and a molten eye. Model: Quaternius "Green Spiky Blob" (Ultimate Monsters, CC0; see
    /// Assets/Art/CREDITS.md), recoloured dark slag with ember shards in enemigos.json. It creeps along its floor; when the
    /// golem comes within <see cref="EscoriaTuning.triggerRange"/> it rocks back on itself with its eye lifted toward
    /// him (its own "attack" clip held on the drawn-back frame) and its eye and shards heat to ember (telegraph, audit
    /// row 15), then hops at where he stood and leaves a patch of embers that burns for <see cref="EscoriaTuning.emberLife"/>.
    /// After landing it cools (dark, still): the punish window. 2 hits.
    /// <para>Attack cycle (<see cref="SlagBrain"/>): Ready (creep) → Telegraph (rock back) → Active (hop) → Recover (cooled)
    /// → Cooldown (creep) → Ready.</para>
    /// </summary>
    public sealed class EscoriaEnemy : Enemy
    {
        EscoriaTuning E;
        SlagBrain brain;
        float floorY, settle, lean;
        int floorRow;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.escoria;
        /// <inheritdoc/>
        protected override string ModelName => "escoria";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.x; // the lump's width (the shards stick up above)
        /// <inheritdoc/>
        protected override float FacingYaw => 130f; // the molten eye (model +z) three-quarters toward the camera and its target
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.2f);

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => brain != null ? brain.Cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override void Setup()
        {
            E = (EscoriaTuning)T;
            floorRow = Mathf.FloorToInt(Cells.yMin);
            floorY = room.transform.TransformPoint(new Vector3(0f, floorRow, 0f)).y;
            pose.position = room.transform.TransformPoint(new Vector3(Cells.center.x, floorRow, 0f));
            brain = new SlagBrain(E, Cells.center.x > room.Grid.W * 0.5f ? -1 : 1, 0.8f);
            anim.Play("walk", true, true, Mathf.Abs(ProcMesh.Hash(seed, 5, 5, 5)));
            Face(brain.Facing);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var p = pose.position;
            var g = game.PlayerBounds;
            var entered = brain.Tick(dt, new Vector2(p.x, floorY), new Vector2(g.center.x, g.min.y));
            float leanTo = 0f;
            switch (brain.Cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    if (knockT <= 0f) p.x = Creep(p.x, E.speed * dt);
                    anim.Play("walk", true); anim.Speed = 0.7f;
                    p.y = floorY;
                    break;
                case AttackPhase.Telegraph:
                {
                    if (entered == AttackPhase.Telegraph)
                    {
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                        Sound(T.telegraphSound, T.telegraphVolume);
                        anim.Play("attack", false, true); anim.Speed = 0f;
                        brain.ClampHop(ClampHop(brain.HopFrom, brain.HopTo));
                    }
                    // it rocks back on itself, eye lifted toward the golem (attack frames 0-1, held), and heats up
                    float k = brain.Cycle.TelegraphProgress, w = EnemyTells.WindUp(k);
                    glow = k; anim.Seek(0.25f * w);
                    leanTo = EnemyTells.Tilt(12f, w);
                    p.y = floorY;
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active) { Sound(T.attackSound, T.attackVolume); anim.Play("jump", false, true); anim.Speed = 1f; }
                    float k = Mathf.Clamp01(brain.Cycle.Elapsed / Mathf.Max(0.05f, E.hopTime));
                    var at = SlagRules.HopAt(brain.HopFrom, brain.HopTo, floorY, E.hopHeight, k);
                    p.x = at.x; p.y = at.y;
                    glow = 1f; leanTo = EnemyTells.Tilt(-10f, 1f - k); // thrown forward off the floor, level by the landing
                    break;
                }
                case AttackPhase.Recover:
                    if (entered == AttackPhase.Recover) Land();
                    // cooled: it rolls back off its embers (so they read), dark and still, the shards dim (the punish window)
                    {
                        float back = brain.HopTo - brain.Facing * E.recoil * Mathf.Clamp01(brain.Cycle.Elapsed / 0.2f);
                        p.x = CanStand(back) ? back : brain.HopTo; p.y = floorY;
                    }
                    glow = Mathf.MoveTowards(glow, 0f, dt * 4f);
                    anim.Play("idle", true); anim.Speed = 0.3f;
                    break;
            }
            if (knockT > 0f && brain.Creeping) p.x = Creep(p.x, knock.x * dt, true);
            Face(brain.Facing);
            settle = Mathf.MoveTowards(settle, 0f, dt * 4f);
            lean = Mathf.MoveTowards(lean, leanTo, dt * 90f);
            // its front up (rocked back) is a tilt toward its back; the landing sinks it a little into its embers
            pose.position = new Vector3(p.x, p.y, p.z);
            pose.localRotation = Quaternion.Euler(0f, 0f, lean * brain.Facing);
            yaw.localPosition = new Vector3(0f, -0.12f * settle, 0f);
        }

        void Land()
        {
            settle = 1f;
            game.Shake(0.05f);
            var at = new Vector3(brain.HopTo, floorY, 0f);
            game.Fx.Play("heavy-landing", at + new Vector3(0f, 0.2f, 0f), 0.8f);
            var go = new GameObject("Embers");
            go.transform.SetParent(room.transform, true);
            go.transform.position = at;
            go.AddComponent<EmberPatch>().Light(game, E, at, seed);
            Sound(E.landSound, E.landVolume);
            Sound(E.emberSound, E.emberVolume);
            Debug.Log($"[Enemy] {name} embers x={at.x:F1} t={Time.time:F2}");
        }

        // The hop stops short of a wall or of the end of its floor: the last x it can stand on between from and to.
        float ClampHop(float from, float to)
        {
            float dir = Mathf.Sign(to - from), best = from;
            if (dir == 0f) return from;
            for (float x = from; dir > 0 ? x <= to : x >= to; x += dir * 0.25f)
            {
                if (!CanStand(x)) break;
                best = x;
            }
            return best;
        }

        bool CanStand(float x)
        {
            float half = Mathf.Max(0.45f, T.bodyWidth * 0.5f);
            foreach (float e in new[] { x - half, x + half })
            {
                var l = room.transform.InverseTransformPoint(new Vector3(e, floorY, 0f));
                int cx = Mathf.FloorToInt(l.x);
                if (SolidCell(cx, floorRow) || SolidCell(cx, floorRow + 1) || !SolidCell(cx, floorRow - 1) || NearDoor(cx, floorRow)) return false;
            }
            return true;
        }

        // Creeps along the floor by `step` (signed when `raw`); turns round at the edges of its floor, walls and doors.
        float Creep(float x, float step, bool raw = false)
        {
            float dir = raw ? Mathf.Sign(step) : brain.Facing;
            if (dir == 0f) return x;
            float next = x + (raw ? step : brain.Facing * step);
            if (CanStand(next)) return next;
            if (!raw) brain.Turn(-brain.Facing);
            return x;
        }

        bool NearDoor(int x, int y)
        {
            for (int dy = -2; dy <= 3; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if (char.IsDigit(room.Grid.At(x + dx, y + dy))) return true;
            return false;
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => brain.OnHit();
    }

    /// <summary>The embers the escoria leaves where it lands: a few glowing slag chunks that burn the golem (1 heart, on
    /// touch) for <see cref="EscoriaTuning.emberLife"/>, dimming and sinking through their last third.</summary>
    public sealed class EmberPatch : MonoBehaviour
    {
        ZoneGame game;
        EscoriaTuning E;
        Bounds box;
        float age;
        Material mat;
        Transform[] bits;

        /// <summary>Lights the patch on the floor at <paramref name="at"/>.</summary>
        public void Light(ZoneGame g, EscoriaTuning tuning, Vector3 at, int seed)
        {
            game = g; E = tuning;
            box = SlagRules.EmberPatch(at.x, at.y, E);
            mat = g.NewToon("4a1219", "7a1a22", "a8262c", "d97a3e");
            mat.SetFloat("_CorruptImmune", 1f);
            mat.SetColor("_Emission", NucleoPalette.Hex("d97a3e") * 0.9f);
            int n = Mathf.Max(4, Mathf.RoundToInt(E.emberWidth * 4f));
            bits = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var b = new GameObject("Ember").transform;
                b.SetParent(transform, false);
                float k = (i + 0.5f) / n, r = 0.24f + 0.14f * Mathf.Abs(ProcMesh.Hash(seed, i, 7, 3));
                b.localPosition = new Vector3((k - 0.5f) * E.emberWidth, r * 0.3f, -0.35f + 0.35f * ProcMesh.Hash(seed, i, 8, 3));
                b.localRotation = Quaternion.Euler(0f, 360f * ProcMesh.Hash(seed, i, 9, 3), 0f);
                b.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed + i * 13, new Vector3(r * 1.6f, r, r * 1.3f), 1, 0.35f, 0.5f);
                b.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
                bits[i] = b;
            }
            game.Fx.Play("hit-spark", at + new Vector3(0f, 0.3f, 0f), 0.8f);
            nextSpark = 0.25f;
        }

        float nextSpark;

        void Update()
        {
            if (game == null) { Destroy(gameObject); return; }
            age += Time.deltaTime;
            if (age >= E.emberLife) { Destroy(gameObject); return; }
            float fade = Mathf.Clamp01((E.emberLife - age) / (E.emberLife * 0.33f));
            float flick = 0.85f + 0.15f * Mathf.Sin(age * 31f) * Mathf.Sin(age * 17f);
            mat.SetColor("_Emission", NucleoPalette.Hex("d97a3e") * (0.2f + 0.7f * fade * flick));
            for (int i = 0; i < bits.Length; i++) bits[i].localScale = Vector3.one * (0.4f + 0.6f * fade);
            if (age >= nextSpark && fade > 0.5f)
            {
                nextSpark = age + 0.3f;
                game.Fx.Play("hit-spark", box.center + new Vector3((Mathf.Repeat(age * 7.3f, 1f) - 0.5f) * box.size.x, 0.1f, 0f), 0.5f);
            }
            if (SlagRules.EmbersBurn(box, age, E.emberLife, game.PlayerBounds)) game.HurtPlayer(box.center.x, E.damage);
        }
    }
}
