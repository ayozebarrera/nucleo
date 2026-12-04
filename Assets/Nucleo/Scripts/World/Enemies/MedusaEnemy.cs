using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'u' Medusa de luz (design/zonas/lagos-turquesa.md, "Enemigos de los Lagos"). Model: a jellyfish built from two
    /// CC0 pieces by tools/art/compose_medusa.py (Assets/Art/CREDITS.md): the cap of Quaternius' "Mushroom" as the bell
    /// and five of Quaternius' "Tentacle" trailing under it, animated in code there (the bell beats, a wave runs down
    /// each arm) and baked to the "swim" clip; painted pale crystal turquoise with violet frills in enemigos.json. The
    /// pose root is the bell's rim: the bell above it, the arms below. It drifts up and down slowly over its home
    /// (<see cref="MedusaTuning.bobPeriod"/>) and hurts on touch. Every <see cref="MedusaTuning.interval"/> it glows
    /// brighter (telegraph, ≥ 0.4 s) and releases a light pulse of <see cref="MedusaTuning.pulseRadius"/> that hurts.
    /// 1 hit. Its clock is <see cref="JellyRules"/> (a per-instance offset, so two jellies never pulse together).
    /// </summary>
    public sealed class MedusaEnemy : Enemy
    {
        static readonly Color[] PulseMotes =
            { NucleoPalette.Hex("2f6f7a"), NucleoPalette.Hex("5fb3a3"), NucleoPalette.Hex("9fc0a8"), NucleoPalette.Hex("c9fff0") };

        MedusaTuning M;
        Vector3 home;
        float clock, bobPhase;
        JellyPhase last;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.medusa;
        /// <inheritdoc/>
        protected override string ModelName => "medusa";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.x; // the bell across
        /// <inheritdoc/>
        protected override float FacingYaw => 20f; // round: any side will do; a little turn so no arm hides straight behind another
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (2, 0.2f);

        /// <summary>Phase of its light cycle (logs and captures).</summary>
        public JellyPhase Phase => M != null ? JellyRules.PhaseAt(M, clock) : JellyPhase.Calm;

        /// <inheritdoc/>
        protected override void Setup()
        {
            M = (MedusaTuning)T;
            home = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.center.y - M.bodyY, 0f));
            float h = Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 3, 3, 3));
            clock = h * M.interval * 0.5f; // never two jellies in step
            bobPhase = h * M.bobPeriod;
            anim.Play("swim", true, true, h);
            Face(1);
            pose.position = home;
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            clock += dt;
            var phase = JellyRules.PhaseAt(M, clock);
            anim.Play("swim", true);
            float scale = 1f;
            switch (phase)
            {
                case JellyPhase.Calm:
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    anim.Speed = 0.6f;
                    break;
                case JellyPhase.Glow:
                    if (last != JellyPhase.Glow) { Sound(T.telegraphSound, T.telegraphVolume); Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}"); }
                    float k = JellyRules.GlowProgress(M, clock);
                    glow = k; scale = 1f - 0.12f * k; anim.Speed = 1.6f;
                    break;
                case JellyPhase.Pulse:
                    if (last != JellyPhase.Pulse)
                    {
                        Sound(T.attackSound, T.attackVolume);
                        var c = HurtBounds.center;
                        float r = M.pulseRadius;
                        game.Fx.Motes(new Bounds(c, new Vector3(r * 2f, r * 2f, 0.2f)), 36, PulseMotes, -1.3f, seed + (int)(clock * 10f), 0.3f, 0.5f);
                        game.Fx.Play("hit-spark", c, r * 0.9f, false, -1.3f);
                        Debug.Log($"[Enemy] {name} pulse t={Time.time:F2}");
                    }
                    glow = 1f; scale = 1.18f; anim.Speed = 2f;
                    if (JellyRules.PulseReaches(HurtBounds.center, game.PlayerBounds, M.pulseRadius)) game.HurtPlayer(HurtBounds.center.x, T.damage);
                    break;
            }
            last = phase;
            if (knockT > 0f) home += (Vector3)(knock * dt);
            pose.position = home + new Vector3(0f, JellyRules.Bob(M, clock + bobPhase), 0f);
            pose.localScale = Vector3.one * scale;
        }
    }
}
