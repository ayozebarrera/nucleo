using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'z' Cangrejo de cristal (design/zonas/lagos-turquesa.md, "Enemigos de los Lagos": "lo contrario del escarabajo").
    /// Model: Quaternius "Crab Enemy" (CC0, Assets/Art/CREDITS.md), flattened and widened into a real crab and split
    /// by region into shell, claws and legs (tools/art/reshape_creature.py --carve) so enemigos.json paints the dome as
    /// turquoise crystal, with violet corruption on its horns. It walks sideways between two edges, on shores, ledges
    /// and the lake bottom alike (face to the camera, legs stepping left and right). When the
    /// golem comes within <see cref="CangrejoTuning.triggerRange"/> it turns toward it and raises its claws (telegraph,
    /// ≥ 0.5 s), then pinches ahead. Its crystal shell is on top: landing on it (or a Pisotón) only bounces the golem off
    /// with a spark, and punches bounce too, except from the front while it recovers from the pinch. 3 hits.
    /// <para>Attack cycle (<see cref="CrabBrain"/>): Ready (walk) → Telegraph (claws up) → Active (pinch) → Recover
    /// (open: the punish window) → Cooldown (walk) → Ready.</para>
    /// </summary>
    public sealed class CangrejoEnemy : Enemy
    {
        CangrejoTuning C;
        CrabBrain brain;
        float floorY, rear, lunge, yawDeg;
        int floorRow;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.cangrejo;
        /// <inheritdoc/>
        protected override string ModelName => "cangrejo";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.x; // claw to claw
        /// <inheritdoc/>
        protected override float FacingYaw => 125f; // three quarters toward the golem while it attacks: both claws stay in view
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.22f);
        /// <inheritdoc/>
        protected override float StompBounce => C != null ? C.stompBounce : 0f;
        /// <inheritdoc/>
        protected override float StompMargin => C != null ? C.stompMargin : 0.4f;
        /// <inheritdoc/>
        protected override int StompHits(int hits) => CrabRules.StompHits(hits);

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => brain != null ? brain.Cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override void Setup()
        {
            C = (CangrejoTuning)T;
            floorRow = Mathf.FloorToInt(Cells.yMin);
            floorY = room.transform.TransformPoint(new Vector3(0f, floorRow, 0f)).y;
            pose.position = room.transform.TransformPoint(new Vector3(Cells.center.x, floorRow, 0f));
            brain = new CrabBrain(C, Cells.center.x > room.Grid.W * 0.5f ? -1 : 1, 0.6f);
            anim.Play("walk", true, true, Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 5, 5, 5)));
            Face(brain.Facing);
            yawDeg = 180f;
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var p = pose.position;
            var g = game.PlayerBounds;
            var entered = brain.Tick(dt, new Vector2(p.x, floorY), new Vector2(g.center.x, g.min.y));
            float targetRear = 0f, targetLunge = 0f;
            bool sideOn = !brain.Patrolling;
            switch (brain.Cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    if (knockT <= 0f) p.x = Walk(p.x, C.speed * dt);
                    anim.Play("walk", true); anim.Speed = 1.3f;
                    break;
                case AttackPhase.Telegraph:
                {
                    if (entered == AttackPhase.Telegraph)
                    {
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                        Sound(T.telegraphSound, T.telegraphVolume);
                        anim.Play("idle", true, true); anim.Speed = 2f;
                    }
                    // claws up: the front rises, a tremble, the corrupt spots and the outline light up
                    float k = brain.Cycle.TelegraphProgress;
                    glow = k; targetRear = 22f * k;
                    break;
                }
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active) { Sound(T.attackSound, T.attackVolume); anim.Play("attack", false, true); game.Shake(0.04f); }
                    anim.Speed = 2f; glow = 1f; targetRear = -8f; targetLunge = 0.35f;
                    if (CrabRules.PinchReaches(HurtBounds, brain.Facing, g, C.pinchReach, C.pinchHeight)) game.HurtPlayer(HurtBounds.center.x, T.damage);
                    break;
                case AttackPhase.Recover:
                    // claws down and open: the punish window from the front
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    anim.Play("idle", true); anim.Speed = 0.5f;
                    targetLunge = 0.2f;
                    break;
            }
            if (knockT > 0f) p.x = Walk(p.x, knock.x * dt, true);
            Face(brain.Facing);
            rear = Mathf.MoveTowards(rear, targetRear, dt * 120f);
            lunge = Mathf.MoveTowards(lunge, targetLunge, dt * 4f);
            // face to the camera while it walks sideways; turned toward the golem (claws first) while it attacks
            float wantYaw = sideOn ? brain.Facing * FacingYaw : 180f - 14f * brain.Facing;
            yawDeg = Mathf.MoveTowardsAngle(yawDeg, wantYaw, dt * 900f);
            yaw.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            float shake = brain.Cycle.Phase == AttackPhase.Telegraph ? 0.03f * Mathf.Sin(Time.time * 60f) : 0f;
            pose.position = new Vector3(p.x, floorY, p.z);
            yaw.localPosition = new Vector3(brain.Facing * lunge + shake, 0f, 0f);
            pose.localRotation = Quaternion.Euler(0f, 0f, rear * brain.Facing);
        }

        // Moves along the floor by `step` (signed when `raw`, else along its facing). It never walks off its floor, into
        // a wall or near a door: it turns round there (the two edges of its walk).
        float Walk(float x, float step, bool raw = false)
        {
            float dir = raw ? Mathf.Sign(step) : brain.Facing;
            if (dir == 0f) return x;
            float next = x + (raw ? step : brain.Facing * step);
            var l = room.transform.InverseTransformPoint(new Vector3(next + dir * Mathf.Max(0.45f, T.bodyWidth * 0.5f), floorY, 0f));
            int cx = Mathf.FloorToInt(l.x);
            bool blocked = SolidCell(cx, floorRow) || SolidCell(cx, floorRow + 1) || !SolidCell(cx, floorRow - 1) || NearDoor(cx, floorRow);
            if (!blocked) return next;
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
        protected override bool Deflects(Vector3 from) =>
            !brain.Takes(HurtBounds.center.x, from.x, from.y > HurtBounds.max.y + 0.5f);

        /// <inheritdoc/>
        protected override void OnDeflect(Vector3 from)
        {
            var b = HurtBounds;
            bool above = from.y > b.max.y + 0.5f;
            var at = above ? new Vector3(b.center.x, b.max.y, 0f) : new Vector3(Mathf.Clamp(from.x, b.min.x, b.max.x), b.center.y + 0.15f, 0f);
            game.Fx.Play("hit-spark", at, 0.9f, false, -1.3f);
            Sound(C.deflectSound, C.deflectVolume);
            game.Shake(0.05f);
            Debug.Log($"[Enemy] {name} deflect ({(above ? "shell" : "claws")}) t={Time.time:F2}");
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) { brain.OnHit(); knockT = 0f; }
    }
}
