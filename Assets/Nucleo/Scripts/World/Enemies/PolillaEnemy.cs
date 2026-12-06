using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'o' Polilla de esporas (design/mapa/plan-v2.md): a corrupted spore moth (Quaternius "Wasp", CC0). It drifts in a
    /// figure around its home; when the golem comes near it telegraphs (audit row 15): it folds its wings up over its
    /// back (its own "attack" clip held), lifts a little and tilts its body toward the golem, and its spore spots light
    /// up green; then it dives in a straight line at where the golem was. Its size never changes (developer rule,
    /// 2026-12-06). After the dive it rests a moment where it stopped (the punish window)
    /// and flies back. 1 hit.
    /// <para>Attack cycle (<see cref="AttackCycle"/>): Ready (drift, watch) → Telegraph → Active (dive) → Recover (rest)
    /// → Cooldown (fly back while drifting) → Ready.</para>
    /// </summary>
    public sealed class PolillaEnemy : Enemy
    {
        PolillaTuning P;
        AttackCycle cycle;
        Vector3 home, pos, diveVel;
        float phase, tilt;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.polilla;
        /// <inheritdoc/>
        protected override string ModelName => "polilla";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.z; // the moth's wings span its z
        /// <inheritdoc/>
        protected override float FacingYaw => 80f; // nearly head-on: the wings (model z) open across the screen
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (3, 0.3f);

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => cycle != null ? cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override void Setup()
        {
            P = (PolillaTuning)T;
            home = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.center.y, 0f));
            phase = Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 3, 3, 3)) * Mathf.PI * 2f;
            pos = DriftPoint(0f);
            cycle = new AttackCycle(P.telegraph, P.diveTime, P.recover, P.cooldown, 1f + 0.5f * Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 4, 4, 4)));
            anim.Play("fly", true, true, phase / (Mathf.PI * 2f));
            pose.position = pos;
            Face(-1);
        }

        Vector3 DriftPoint(float t)
        {
            float w = Mathf.PI * 2f / Mathf.Max(0.5f, P.driftPeriod);
            return home + new Vector3(P.driftX * Mathf.Sin(w * t + phase), P.driftY * Mathf.Sin(2f * (w * t + phase)), 0f);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var entered = cycle.Tick(dt);
            Vector3 golem = Golem;
            float tiltTo = 0f;
            switch (cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                {
                    var target = DriftPoint(Time.time);
                    pos = Vector3.MoveTowards(pos, target, Mathf.Max(P.returnSpeed, 0.1f) * dt);
                    Face(golem.x >= pos.x ? 1 : -1);
                    anim.Play("fly", true); anim.Speed = 1f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    if (cycle.Phase == AttackPhase.Ready && (golem - pos).sqrMagnitude < P.triggerRange * P.triggerRange)
                    {
                        cycle.Begin(); Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                        Sound(T.telegraphSound, T.telegraphVolume);
                    }
                    break;
                }
                case AttackPhase.Telegraph:
                {
                    // it gathers itself: the wings fold up over its back (attack frames 0-2, held), it lifts and its body
                    // tilts toward the golem; its spore spots light up
                    float k = cycle.TelegraphProgress, w = EnemyTells.WindUp(k);
                    glow = k;
                    Face(golem.x >= pos.x ? 1 : -1);
                    if (anim.ClipName != "attack") anim.Play("attack", false, true);
                    anim.Speed = 0f; anim.Seek(0.2f * w);
                    pos.y += 0.5f / Mathf.Max(0.2f, P.telegraph) * dt * (1f - w * 0.5f);
                    tiltTo = EnemyTells.Tilt(25f, w);
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active)
                    {
                        var d = golem - pos; d.z = 0f;
                        diveVel = d.normalized * P.diveSpeed;
                        if (anim.ClipName != "attack") anim.Play("attack", false, true);
                        anim.Speed = 1f; // on from the folded wings: the strike
                        Sound(T.attackSound, T.attackVolume);
                    }
                    var next = pos + diveVel * dt;
                    if (SolidPoint(next + new Vector3(0f, 0.15f, 0f)) || SolidPoint(next + diveVel.normalized * 0.4f)) cycle.EndActive();
                    else pos = next;
                    glow = 1f; tiltTo = EnemyTells.Tilt(25f, 1f);
                    break;
                }
                case AttackPhase.Recover:
                    // spent: it flutters slowly where the dive ended, open to a punch
                    anim.Play("fly", true); anim.Speed = 0.5f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
            }
            if (knockT > 0f) pos += (Vector3)(knock * dt);
            // the tilt tips its front (the side it faces) down toward the golem; eased, a lean, never a turn
            tilt = Mathf.MoveTowards(tilt, tiltTo, 150f * dt);
            pose.position = pos;
            pose.localRotation = Quaternion.Euler(0f, 0f, -facing * tilt);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => cycle.Cancel();
    }
}
