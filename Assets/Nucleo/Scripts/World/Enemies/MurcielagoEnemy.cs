using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 's' Murciélago de raíz, La Sima's own enemy (docs/enemigos.md, "Enemigo de La Sima"). Model: Quaternius "Bat"
    /// (CC0, Assets/Art/CREDITS.md), recoloured in enemigos.json: bark body, corrupted membranes. It hangs upside down
    /// from the ceiling among the dead roots (the "hang" pose: a wings-down flight frame, turned over). When the golem
    /// passes below it wakes (telegraph, audit row 15): its wings open and sweep back against its body (its own "fly"
    /// clip held on the swept-back frame), it draws up toward its perch with its head turned to the golem and its eyes
    /// light up. Then it lets go and dives head first with its wings tucked, its body following the U of its swoop
    /// (<see cref="Swoop"/>) at a limited turn rate, never flipped over in place (developer rule, 2026-12-06); the wings
    /// open to beat out of the bottom of the arc. It flutters a moment where the arc ended (the punish window) and flies
    /// back to hang. 1 hit, 1 heart on contact.
    /// <para>Decisions and timing: <see cref="BatBrain"/> (Gameplay/SimaEnemyLogic.cs, unit-tested).</para>
    /// </summary>
    public sealed class MurcielagoEnemy : Enemy
    {
        MurcielagoTuning M;
        BatBrain brain;
        float angle = 180f; // pose roll: 180 = hanging upside down, 0 = upright in flight
        float sway, yawDeg = 999f, draw;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.murcielago;
        /// <inheritdoc/>
        protected override string ModelName => "murcielago";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.y; // ears to feet
        /// <inheritdoc/>
        protected override float FacingYaw => 160f; // head-on (the model looks down +z): wings open across the screen
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.16f);

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => brain != null ? brain.Cycle.Phase : AttackPhase.Ready;
        /// <summary>True while it hangs from the ceiling (captures).</summary>
        public bool Hanging => brain == null || brain.Hanging;

        /// <inheritdoc/>
        protected override void Setup()
        {
            M = (MurcielagoTuning)T;
            // the perch: the ceiling straight above its cell; it hangs by the feet, the body below
            int x = Mathf.FloorToInt(Cells.center.x), y = Mathf.FloorToInt(Cells.yMin);
            int top = y;
            while (top < y + 32 && !SolidCell(x, top + 1)) top++;
            float ceiling = top + 1f;
            float drop = Mathf.Clamp(M.hangDrop, 0f, Mathf.Max(0f, ceiling - Cells.yMin - 0.5f));
            var perch = room.transform.TransformPoint(new Vector3(Cells.center.x, ceiling - drop - M.bodyY, 0f));
            HangingRoot(new Vector3(Cells.center.x, ceiling, 0.12f), drop);
            float h = Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 3, 3, 3));
            brain = new BatBrain(M, perch, (seed & 1) == 0 ? 1 : -1, 0.4f + 0.8f * h);
            sway = h * Mathf.PI * 2f;
            anim.Play("hang", true, true);
            Place(0f);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            Vector3 golem = Golem;
            var entered = brain.Tick(dt, golem, p => SolidPoint(p) || SolidPoint(p + new Vector2(0f, -0.45f)));
            float drawTo = 0f;
            switch (brain.Cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                    if (brain.Hanging)
                    {
                        anim.Play("hang", true); anim.Speed = 1f;
                        angle = Mathf.MoveTowards(angle, 180f, 540f * dt);
                    }
                    else
                    {
                        // flying home; it turns over in the last metre before the perch
                        anim.Play("fly", true); anim.Speed = 1f;
                        float d = Vector2.Distance(brain.Position, brain.Perch);
                        angle = 180f * (1f - Mathf.Clamp01((d - 0.1f) / 1.2f));
                    }
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    break;
                case AttackPhase.Telegraph:
                {
                    // it wakes: the wings open and sweep back against the body (fly frames 4-7, held), it draws up toward
                    // the perch and turns its head to the golem; the eyes light up
                    if (entered == AttackPhase.Telegraph)
                    {
                        Sound(T.telegraphSound, T.telegraphVolume);
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                    }
                    float k = brain.Cycle.TelegraphProgress, w = EnemyTells.WindUp(k);
                    anim.Play("fly", true); anim.Speed = 0f; anim.Seek(SpreadPhase + (TuckPhase - SpreadPhase) * w);
                    glow = k; drawTo = 0.18f * w;
                    // hanging, its head is down: a lean of the head toward the golem
                    float side = Mathf.Sign(golem.x - brain.Position.x);
                    angle = 180f + EnemyTells.Tilt(20f, w) * side;
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active)
                    {
                        Sound(T.attackSound, T.attackVolume);
                        Debug.Log($"[Enemy] {name} swoop t={Time.time:F2}");
                    }
                    // tuck and dive: head first, the body following the arc (never turned over in place); wings tucked
                    // down the first half, then they open and beat up out of the bottom
                    float p = brain.SwoopProgress;
                    var path = brain.Path;
                    var heading = path.At(Mathf.Min(1f, p + 0.04f)) - path.At(Mathf.Max(0f, p - 0.04f));
                    angle = EnemyTells.Turn(angle, EnemyTells.HeadingRoll(heading, angle), dt);
                    anim.Play("fly", true);
                    if (p < 0.45f) { anim.Speed = 0f; anim.Seek(TuckPhase); }
                    else anim.Speed = 2f;
                    glow = 1f;
                    break;
                }
                case AttackPhase.Recover:
                    // spent: slow wingbeats where the swoop ended, open to a punch
                    anim.Play("fly", true); anim.Speed = 0.55f;
                    angle = EnemyTells.Turn(angle, 0f, dt);
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
            }
            if (knockT > 0f) brain.Push(knock * dt);
            draw = Mathf.MoveTowards(draw, drawTo, dt * 1.5f);
            Place(dt);
        }

        /// <summary>"fly" clip phases: wings spread wide (frame 4 of 15) and swept back against the body (frame 7).</summary>
        const float SpreadPhase = 4f / 15f, TuckPhase = 7.2f / 15f;

        // Its dead root: a thin dark strand from the ceiling down to where its feet grip (stays when it flies off; part
        // of the room, so it is rebuilt with it).
        void HangingRoot(Vector3 local, float drop)
        {
            if (drop <= 0.05f) return;
            var mat = game.NewToon("2a1d17", "3a2921", "5a3d2b", "7f5738");
            var go = new GameObject("BatRoot");
            go.transform.SetParent(room.transform, false);
            go.transform.localPosition = local + new Vector3(0f, 0.3f, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 180f + 4f * Nucleo.VisualTest.ProcMesh.Hash(seed, 5, 5, 5));
            go.AddComponent<MeshFilter>().sharedMesh = Nucleo.VisualTest.ProcMesh.Spike(seed + 7, drop + 0.3f, 0.07f);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Pose root = its feet: hanging, the body is below them; upright, above. The body centre is the brain's position.
        void Place(float dt)
        {
            float roll = angle + (brain.Hanging && brain.Cycle.Phase != AttackPhase.Telegraph ? 4f * Mathf.Sin(Time.time * 1.3f + sway) : 0f);
            var rot = Quaternion.Euler(0f, 0f, roll);
            var c = new Vector3(brain.Position.x, brain.Position.y + draw, transform.position.z);
            pose.SetPositionAndRotation(c - rot * new Vector3(0f, M.bodyY, 0f), rot);
            // upside down the screen's left and right swap: it still looks toward the golem. The model is nearly head-on,
            // so the swap is a small turn, eased (never a snap)
            int look = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f ? -brain.Facing : brain.Facing;
            Face(look);
            float want = look > 0 ? FacingYaw : -FacingYaw;
            yawDeg = yawDeg > 900f || dt <= 0f ? want : Mathf.MoveTowardsAngle(yawDeg, want, 240f * dt);
            yaw.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => brain.OnHit();
    }
}
