using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'd' Centinela (Las Ruinas; docs/enemigos.md, "Enemigos de Los Hornos y Las Ruinas"): a stone guardian of the
    /// colonnades, a squat walker with a turquoise rune lens. Model: Quaternius "Mech" (Animated Mech Pack, CC0; see
    /// Assets/Art/CREDITS.md) without its pilot's head, split into body, legs, feet and lens and recoloured pale stone in
    /// enemigos.json. It walks its floor with its front toward its walk; once it sees the golem it keeps him in front,
    /// and turning round is slow (<see cref="CentinelaTuning.turnTime"/>: open from both sides). Punches from the front
    /// bounce off with a spark; from behind, from above (landing on it) or while it recovers from its kick they land.
    /// Close and in front it leans back and draws a leg back (its own "attack" clip held) and its rune lens brightens
    /// turquoise (telegraph, audit row 15), then kicks forward. Its slow turn is a heavy swing, without a tremble. 3 hits.
    /// <para>Kick cycle (<see cref="SentinelBrain"/>): Ready → Telegraph (leg up) → Active (kick) → Recover (open) →
    /// Cooldown → Ready.</para>
    /// </summary>
    public sealed class CentinelaEnemy : Enemy
    {
        CentinelaTuning C;
        SentinelBrain brain;
        float floorY, lean, lunge, yawDeg;
        bool wasTurning;
        int floorRow;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.centinela;
        /// <inheritdoc/>
        protected override string ModelName => "centinela";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.y; // its height
        /// <inheritdoc/>
        protected override float FacingYaw => 120f; // its front (model +z) toward the golem, three-quarters to the camera
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.24f);
        /// <inheritdoc/>
        protected override float StompBounce => C != null ? C.stompBounce : 0f;
        /// <inheritdoc/>
        protected override float StompMargin => C != null ? C.stompMargin : 0.4f;

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => brain != null ? brain.Cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override void Setup()
        {
            C = (CentinelaTuning)T;
            floorRow = Mathf.FloorToInt(Cells.yMin);
            floorY = room.transform.TransformPoint(new Vector3(0f, floorRow, 0f)).y;
            pose.position = room.transform.TransformPoint(new Vector3(Cells.center.x, floorRow, 0f));
            brain = new SentinelBrain(C, Cells.center.x > room.Grid.W * 0.5f ? -1 : 1, 0.6f);
            anim.Play("walk", true, true, Mathf.Abs(ProcMesh.Hash(seed, 5, 5, 5)));
            yawDeg = brain.Facing * FacingYaw;
            Face(brain.Facing);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var p = pose.position;
            var g = game.PlayerBounds;
            var entered = brain.Tick(dt, new Vector2(p.x, floorY), new Vector2(g.center.x, g.min.y));
            bool turning = brain.State == GuardState.Turning;
            if (turning && !wasTurning) Sound(C.turnSound, C.turnVolume);
            wasTurning = turning;
            float targetLean = 0f, targetLunge = 0f;
            switch (brain.Cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    if (brain.Walking)
                    {
                        if (knockT <= 0f) p.x = Walk(p.x, C.speed * dt);
                        anim.Play("walk", true); anim.Speed = 0.8f;
                    }
                    else { anim.Play("idle", true); anim.Speed = brain.State == GuardState.Turning ? 1.6f : 1f; }
                    break;
                case AttackPhase.Telegraph:
                {
                    if (entered == AttackPhase.Telegraph)
                    {
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                        Sound(T.telegraphSound, T.telegraphVolume);
                        anim.Play("attack", false, true); anim.Speed = 0f; // held on the leg drawn back
                    }
                    float k = brain.Cycle.TelegraphProgress, w = EnemyTells.WindUp(k);
                    glow = k; targetLean = EnemyTells.Tilt(-12f, w);
                    anim.Seek(0.35f * w);
                    break;
                }
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active) { Sound(T.attackSound, T.attackVolume); game.Shake(0.05f); }
                    anim.Seek(0.35f + 0.4f * Mathf.Clamp01(brain.Cycle.Elapsed / Mathf.Max(0.05f, C.kick)));
                    glow = 1f; targetLean = 8f; targetLunge = 0.35f;
                    if (SentinelRules.KickReaches(HurtBounds, brain.Facing, g, C.kickReach, C.kickHeight)) game.HurtPlayer(HurtBounds.center.x, T.damage);
                    break;
                case AttackPhase.Recover:
                    // the leg comes down slowly, the lens dims: open from both sides
                    anim.Seek(0.75f + 0.25f * Mathf.Clamp01(brain.Cycle.Elapsed / Mathf.Max(0.05f, C.recover)));
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    targetLunge = 0.15f;
                    break;
            }
            if (knockT > 0f) p.x = Walk(p.x, knock.x * dt, true);
            lean = Mathf.MoveTowards(lean, targetLean, dt * 90f);
            lunge = Mathf.MoveTowards(lunge, targetLunge, dt * 4f);
            // the turn is slow and visible: it swings through facing the camera
            float wantYaw = brain.State == GuardState.Turning
                ? Mathf.Lerp(brain.Facing * FacingYaw, -brain.Facing * FacingYaw, brain.TurnProgress)
                : brain.Facing * FacingYaw;
            yawDeg = Mathf.MoveTowards(yawDeg, wantYaw, dt * 600f);
            yaw.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            // the slow turn: its weight dips once through the swing (stone grinding round), no tremble
            float dip = brain.State == GuardState.Turning ? -0.06f * Mathf.Sin(Mathf.PI * brain.TurnProgress) : 0f;
            pose.position = new Vector3(p.x, floorY, p.z);
            yaw.localPosition = new Vector3(brain.Facing * lunge, dip, 0f);
            pose.localRotation = Quaternion.Euler(0f, 0f, -lean * brain.Facing);
        }

        // Walks along the floor by `step` (signed when `raw`); turns round at the edges of its floor, walls and doors.
        float Walk(float x, float step, bool raw = false)
        {
            float dir = raw ? Mathf.Sign(step) : brain.Facing;
            if (dir == 0f) return x;
            float next = x + (raw ? step : brain.Facing * step);
            var l = room.transform.InverseTransformPoint(new Vector3(next + dir * Mathf.Max(0.45f, T.bodyWidth * 0.5f), floorY, 0f));
            int cx = Mathf.FloorToInt(l.x);
            bool blocked = SolidCell(cx, floorRow) || SolidCell(cx, floorRow + 1) || !SolidCell(cx, floorRow - 1) || NearDoor(cx, floorRow);
            if (!blocked) return next;
            if (!raw) brain.TurnWalk(-brain.Facing);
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
            !brain.Takes(HurtBounds.center.x, from.x, from.y > HurtBounds.max.y + 0.3f);

        /// <inheritdoc/>
        protected override void OnDeflect(Vector3 from)
        {
            var b = HurtBounds;
            var at = new Vector3(Mathf.Clamp(from.x, b.min.x, b.max.x), b.center.y + 0.2f, 0f);
            game.Fx.Play("hit-spark", at, 0.9f, false, -1.3f);
            Sound(C.deflectSound, C.deflectVolume);
            game.Shake(0.04f);
            Debug.Log($"[Enemy] {name} deflect (front) t={Time.time:F2}");
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) { brain.OnHit(); knockT = 0f; }
    }
}
