using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'o' Polilla de esporas (design/mapa/plan-v2.md): a corrupted spore moth (Quaternius "Wasp", CC0). It drifts in a
    /// figure around its home; when the golem comes near it telegraphs (shrinks and its spots glow, ≥ 0.4 s), then dives
    /// in a straight line at where the golem was. After the dive it rests a moment where it stopped (the punish window)
    /// and flies back. 1 hit.
    /// <para>Attack cycle (<see cref="AttackCycle"/>): Ready (drift, watch) → Telegraph → Active (dive) → Recover (rest)
    /// → Cooldown (fly back while drifting) → Ready.</para>
    /// </summary>
    public sealed class PolillaEnemy : Enemy
    {
        PolillaTuning P;
        AttackCycle cycle;
        Vector3 home, pos, diveVel;
        float phase;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.polilla;
        /// <inheritdoc/>
        protected override string ModelName => "polilla";
        /// <inheritdoc/>
        protected override float Size => 2.0f; // wingspan (m) at rest, wings half open
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.z; // the moth's wings span its z
        /// <inheritdoc/>
        protected override float FacingYaw => 80f; // nearly head-on: the wings (model z) open across the screen
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (3, 0.3f);

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => cycle != null ? cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override (string s, string m, string l, string h, float emission, bool corrupt) Paint(string src) => src switch
        {
            // living base: a furry dark-brown moth with broad tawny wings (warm against the cave's teal); its stripes
            // are the corruption: dark violet bands whose spore spots pulse magenta
            "Black" => ("1c1924", "3a2921", "5a3d2b", "7f5738", 0f, false),
            "Orange" => ("5a3d2b", "7f5738", "a6784b", "c99e68", 0f, false),
            "Yellow" => ("1a0d1f", "2e1636", "4a2156", "9c3c9e", 0.3f, true),
            "LightBlue" => ("5a3d2b", "a6784b", "c99e68", "f2d27a", 0f, false),
            _ => ("2e1636", "4a2156", "6b2d78", "9c3c9e", 0f, false),
        };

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
            float scale = 1f;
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
                    // it gathers itself: shrinks, hovers in place (a small tremble) and its spore spots light up
                    float k = cycle.TelegraphProgress;
                    scale = 1f - 0.22f * k;
                    glow = k;
                    Face(golem.x >= pos.x ? 1 : -1);
                    anim.Speed = 1.8f;
                    pose.position = pos + new Vector3(0.04f * Mathf.Sin(Time.time * 70f), 0f, 0f);
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active)
                    {
                        var d = golem - pos; d.z = 0f;
                        diveVel = d.normalized * P.diveSpeed;
                        anim.Play("attack", false, true);
                        Sound(T.attackSound, T.attackVolume);
                    }
                    var next = pos + diveVel * dt;
                    if (SolidPoint(next + new Vector3(0f, 0.15f, 0f)) || SolidPoint(next + diveVel.normalized * 0.4f)) cycle.EndActive();
                    else pos = next;
                    glow = 1f;
                    break;
                }
                case AttackPhase.Recover:
                    // spent: it flutters slowly where the dive ended, open to a punch
                    anim.Play("fly", true); anim.Speed = 0.5f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
            }
            if (knockT > 0f) pos += (Vector3)(knock * dt);
            if (cycle.Phase != AttackPhase.Telegraph) pose.position = pos;
            pose.localScale = Vector3.one * scale;
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => cycle.Cancel();
    }
}
