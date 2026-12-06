using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'W' Draco de cornisa (docs/enemigos.md, "Enemigo de La Cornisa"). Model: Quaternius "Dragon" (CC0,
    /// Assets/Art/CREDITS.md), painted cliff stone with corrupt violet wings and eyes in enemigos.json. It rides the
    /// wind at the height of its cell and follows the golem from above; once over it, it rears up in the air (its own
    /// "attack2" clip held on the wings raised and swept back, the head pulled up, a short hitch upward) and its eyes
    /// light up (telegraph, audit row 15), then strikes nose-down and stoops straight down. It hits the ledge and lies there stunned (the punish window), then beats
    /// its way back up. Decisions: <see cref="DracoBrain"/>. 2 hits.
    /// </summary>
    public sealed class DracoEnemy : Enemy
    {
        DracoTuning D;
        DracoBrain brain;
        float angle, bobPhase, lift;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.draco;
        /// <inheritdoc/>
        protected override string ModelName => "draco";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.z; // snout to tail
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.2f);

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => brain != null ? brain.Cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override void Setup()
        {
            D = (DracoTuning)T;
            var home = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.center.y, 0f));
            float h = Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 3, 3, 3));
            brain = new DracoBrain(D, home, (seed & 1) == 0 ? 1 : -1, 0.5f + 0.9f * h);
            bobPhase = h * D.bobPeriod;
            anim.Play("fly", true, true, h);
            Place(0f);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            float half = D.bodyHeight * 0.5f;
            var entered = brain.Tick(dt, Golem, p => SolidPoint(p + new Vector2(0f, -half)));
            float bob = 0f, want = 0f, turn = 360f;
            switch (brain.Cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                    if (anim.ClipName != "fly") anim.Play("fly", true, true);
                    anim.Speed = brain.AtHeight ? 1f : 1.5f;
                    if (brain.AtHeight) bob = D.bobY * Mathf.Sin((Time.time + bobPhase) * Mathf.PI * 2f / Mathf.Max(0.1f, D.bobPeriod));
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    break;
                case AttackPhase.Telegraph:
                {
                    if (entered == AttackPhase.Telegraph)
                    {
                        Sound(T.telegraphSound, T.telegraphVolume);
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                    }
                    // it rears: wings up and back, head up, a hitch upward before the stoop (attack2 frames 0-3)
                    float k = brain.Cycle.TelegraphProgress, w = EnemyTells.WindUp(k);
                    if (entered == AttackPhase.Telegraph) anim.Play("attack2", false, true);
                    anim.Speed = 0f; anim.Seek(0.15f * w);
                    glow = k; want = EnemyTells.Tilt(-18f, w); turn = 360f;
                    bob = 0.3f * w;
                    break;
                }
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active)
                    {
                        Sound(T.attackSound, T.attackVolume);
                        Debug.Log($"[Enemy] {name} stoop t={Time.time:F2}");
                    }
                    // the strike: the same clip on to the head thrust down (frames 3-6), then held through the stoop
                    if (anim.ClipName != "attack2") anim.Play("attack2", false, true);
                    anim.Speed = 0f; anim.Seek(0.15f + 0.15f * Mathf.Clamp01(brain.Cycle.Elapsed / 0.2f));
                    glow = 1f; want = 85f; turn = 900f;
                    break;
                case AttackPhase.Recover:
                    if (entered == AttackPhase.Recover)
                    {
                        if (brain.Grounded)
                        {
                            anim.Play("death", false, true); // flat on the ledge, stunned
                            game.Shake(0.05f);
                            game.Fx.Play("dust-poof", new Vector3(brain.Position.x, brain.Position.y - half, 0f));
                        }
                        else anim.Play("fly", true, true);
                        Debug.Log($"[Enemy] {name} stunned grounded={brain.Grounded} t={Time.time:F2}");
                    }
                    anim.Speed = brain.Grounded ? 1.6f : 0.5f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f); turn = 900f;
                    break;
            }
            angle = Mathf.MoveTowards(angle, want, turn * dt);
            lift = Mathf.MoveTowards(lift, bob, 3f * dt); // the drift and the hitch blend, never a jump
            if (knockT > 0f) brain.Push(knock * dt);
            Place(lift);
        }

        // Pose root = its feet; the body centre is the brain's position. `angle` tips its nose down (toward where it looks).
        void Place(float bob)
        {
            var rot = Quaternion.Euler(0f, 0f, -brain.Facing * angle);
            var c = new Vector3(brain.Position.x, brain.Position.y + bob, transform.position.z);
            pose.SetPositionAndRotation(c - rot * new Vector3(0f, D.bodyY, 0f), rot);
            Face(brain.Facing);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => brain.OnHit();
    }
}
