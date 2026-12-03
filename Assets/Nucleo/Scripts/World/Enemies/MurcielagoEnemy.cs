using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 's' Murciélago de raíz, La Sima's own enemy (docs/enemigos.md, "Enemigo de La Sima"). Model: Quaternius "Bat"
    /// (CC0, Assets/Art/CREDITS.md), recoloured in enemigos.json: bark body, corrupted membranes. It hangs upside down
    /// from the ceiling among the dead roots (the "hang" pose: a wings-down flight frame, turned over). When the golem
    /// passes below it wakes (telegraph ≥ 0.4 s: it shivers, opens its wings, eyes and membranes light up), drops and
    /// turns upright into a U-shaped swoop through where the golem was (<see cref="Swoop"/>), flutters a moment where the
    /// arc ended (the punish window) and flies back to hang. 1 hit, 1 heart on contact.
    /// <para>Decisions and timing: <see cref="BatBrain"/> (Gameplay/SimaEnemyLogic.cs, unit-tested).</para>
    /// </summary>
    public sealed class MurcielagoEnemy : Enemy
    {
        MurcielagoTuning M;
        BatBrain brain;
        float angle = 180f; // pose roll: 180 = hanging upside down, 0 = upright in flight
        float sway;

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
            float scale = 1f, shiver = 0f;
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
                    // it wakes: a shiver, the wings open and beat, eyes and membranes light up, it swells a little
                    if (entered == AttackPhase.Telegraph)
                    {
                        Sound(T.telegraphSound, T.telegraphVolume);
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                    }
                    float k = brain.Cycle.TelegraphProgress;
                    anim.Play("fly", true); anim.Speed = 0.4f + 1.4f * k;
                    glow = k; scale = 1f + 0.1f * k;
                    shiver = 0.05f * Mathf.Sin(Time.time * 70f);
                    angle = 180f;
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active)
                    {
                        Sound(T.attackSound, T.attackVolume);
                        Debug.Log($"[Enemy] {name} swoop t={Time.time:F2}");
                    }
                    // drops and turns upright in the first third of the arc
                    float p = brain.SwoopProgress;
                    angle = 180f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.3f)));
                    anim.Play("fly", true); anim.Speed = 2f;
                    glow = 1f;
                    break;
                }
                case AttackPhase.Recover:
                    // spent: slow wingbeats where the swoop ended, open to a punch
                    anim.Play("fly", true); anim.Speed = 0.55f;
                    angle = Mathf.MoveTowards(angle, 0f, 540f * dt);
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
            }
            if (knockT > 0f) brain.Push(knock * dt);
            Place(shiver);
            pose.localScale = Vector3.one * scale;
        }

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
        void Place(float shiver)
        {
            float roll = angle + (brain.Hanging && brain.Cycle.Phase != AttackPhase.Telegraph ? 4f * Mathf.Sin(Time.time * 1.3f + sway) : 0f);
            var rot = Quaternion.Euler(0f, 0f, roll);
            var c = new Vector3(brain.Position.x + shiver, brain.Position.y, transform.position.z);
            pose.SetPositionAndRotation(c - rot * new Vector3(0f, M.bodyY, 0f), rot);
            // upside down the screen's left and right swap: it still looks toward the golem
            Face(angle > 90f ? -brain.Facing : brain.Facing);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => brain.OnHit();
    }
}
