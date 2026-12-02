using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'q' Escarabajo acorazado (design/zonas/bosque-hundido-m3.md, B2/B3/B9: "por detrás o desde arriba"): a corrupted
    /// beetle (Quaternius "Spider", CC0, rebuilt as a six-legged beetle with a domed wing case, see Assets/Art/CREDITS.md).
    /// It patrols its floor and turns at walls, edges and near doors. Its head and thorax are a plate of hardened
    /// corruption: a punch from the side it faces bounces off with a spark (<see cref="BeetleRules.Deflects"/>). From
    /// behind, or landing on its back (the golem hops off), it takes the hit and turns round. When it sees the golem
    /// ahead it rears and its plate glows (telegraph ≥ 0.4 s), then charges straight ahead; after the charge it is dazed a
    /// moment: the window to get behind it. 2 hits.
    /// <para>Attack cycle: Ready (patrol, look ahead) → Telegraph (rear) → Active (charge) → Recover (dazed) → Cooldown
    /// (patrol) → Ready.</para>
    /// </summary>
    public sealed class EscarabajoEnemy : Enemy
    {
        EscarabajoTuning E;
        AttackCycle cycle;
        float floorY, rear, wobble;
        int floorRow;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.escarabajo;
        /// <inheritdoc/>
        protected override string ModelName => "escarabajo";
        /// <inheritdoc/>
        protected override float Size => 2.4f; // head to the end of the wing case, legs included (m)
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.z;
        /// <inheritdoc/>
        protected override float FacingYaw => 108f; // side on, turned a little to show the dome
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.26f);
        /// <inheritdoc/>
        protected override float StompBounce => E != null ? E.stompBounce : 0f;
        /// <inheritdoc/>
        protected override float StompMargin => E != null ? E.stompMargin : 0.4f;

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => cycle != null ? cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override (string s, string m, string l, string h, float emission, bool corrupt) Paint(string src) => src switch
        {
            // living base: a copper wing case (warm against the forest's greens) on dark chitin legs; the corruption is
            // the armour itself, a plate of dark violet crystal over its head and thorax, and its magenta eyes
            "Shell" => ("3a2921", "7f5738", "b8813f", "e8c070", 0f, false),
            "Material" => ("110e17", "1c1924", "3a2921", "5a3d2b", 0f, false),
            "Plate" => ("1a0d1f", "2e1636", "4a2156", "9c3c9e", 0.3f, true),
            _ => ("6b2d78", "9c3c9e", "d055c9", "f29be6", 0.6f, true), // eyes
        };

        /// <inheritdoc/>
        protected override void Setup()
        {
            E = (EscarabajoTuning)T;
            floorRow = Mathf.FloorToInt(Cells.yMin);
            floorY = room.transform.TransformPoint(new Vector3(0f, floorRow, 0f)).y;
            pose.position = room.transform.TransformPoint(new Vector3(Cells.center.x, floorRow, 0f));
            cycle = new AttackCycle(E.telegraph, E.chargeTime, E.recover, E.cooldown, 1f);
            anim.Play("walk", true, true, Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 5, 5, 5)));
            Face(Cells.center.x > room.Grid.W * 0.5f ? -1 : 1); // toward the middle of the room
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var entered = cycle.Tick(dt);
            var golem = game.PlayerPosition;
            var p = pose.position;
            float targetRear = 0f;
            switch (cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    if (knockT <= 0f) p.x = Walk(p.x, E.speed * dt);
                    anim.Play("walk", true); anim.Speed = 1f;
                    if (cycle.Phase == AttackPhase.Ready && BeetleRules.Sees(new Vector2(p.x, floorY), facing, golem, E.sightRange, E.sightHeight))
                    {
                        cycle.Begin(); Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                        Sound(T.telegraphSound, T.telegraphVolume);
                        anim.Play("idle", true, true); anim.Speed = 2f;
                    }
                    break;
                case AttackPhase.Telegraph:
                {
                    // it rears: front up, a tremble, the plate lights up and the outline flickers
                    float k = cycle.TelegraphProgress;
                    glow = k; targetRear = 14f * k;
                    wobble = 0.03f * Mathf.Sin(Time.time * 60f) * k;
                    break;
                }
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active) { Sound(T.attackSound, T.attackVolume); anim.Play("walk", true); }
                    anim.Speed = 3f; glow = 1f; targetRear = -4f;
                    float before = p.x;
                    p.x = Walk(p.x, E.chargeSpeed * dt, false);
                    if (Mathf.Abs(p.x - before) < 1e-4f) { cycle.EndActive(); game.Shake(0.08f); } // hit a wall or an edge
                    break;
                case AttackPhase.Recover:
                    // dazed: still, slow legs, the plate dimming
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    anim.Play("idle", true); anim.Speed = 0.5f;
                    wobble = 0.02f * Mathf.Sin(Time.time * 9f);
                    break;
            }
            if (knockT > 0f) p.x = Walk(p.x, knock.x * dt, false, true);
            rear = Mathf.MoveTowards(rear, targetRear, dt * 80f);
            if (cycle.Phase != AttackPhase.Telegraph && cycle.Phase != AttackPhase.Recover) wobble = 0f;
            pose.position = new Vector3(p.x + wobble, floorY, p.z);
            pose.localRotation = Quaternion.Euler(0f, 0f, rear * facing);
        }

        // Moves along the floor by `step` (signed when `raw`, else along its facing). It never walks off its floor, into
        // a wall or near a door: on patrol it turns round there; charging it just stops (the caller ends the charge).
        float Walk(float x, float step, bool turn = true, bool raw = false)
        {
            float dir = raw ? Mathf.Sign(step) : facing;
            if (dir == 0f) return x;
            float next = x + (raw ? step : facing * step);
            var l = room.transform.InverseTransformPoint(new Vector3(next + dir * Mathf.Max(0.45f, T.bodyWidth * 0.5f), floorY, 0f));
            int cx = Mathf.FloorToInt(l.x);
            bool blocked = SolidCell(cx, floorRow) || SolidCell(cx, floorRow + 1) || !SolidCell(cx, floorRow - 1) || NearDoor(cx, floorRow);
            if (!blocked) return next;
            if (turn && !raw) Face(-facing);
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
        protected override bool Deflects(Vector3 from) =>
            BeetleRules.Deflects(facing, HurtBounds.center.x, from.x, from.y > HurtBounds.max.y + 0.5f);

        /// <inheritdoc/>
        protected override void OnDeflect(Vector3 from)
        {
            var b = HurtBounds;
            var at = new Vector3(b.center.x + facing * b.extents.x * 0.8f, b.center.y + 0.15f, 0f);
            game.Fx.Play("hit-spark", at, 0.9f, false, -1.3f);
            Sound(E.deflectSound, E.deflectVolume);
            game.Shake(0.05f);
            Debug.Log($"[Enemy] {name} deflect t={Time.time:F2}");
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from)
        {
            cycle.Cancel();
            // a hit from behind turns it to face the golem: the next hit has to find its back again (a landing does not)
            if (from.y <= HurtBounds.max.y + 0.5f) Face(from.x >= HurtBounds.center.x ? 1 : -1);
            knockT = 0f;
        }
    }
}
