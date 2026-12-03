using System;
using UnityEngine;

// Lake enemies of Lagos Turquesa (design/zonas/lagos-turquesa.md, "Enemigos de los Lagos: de uno en uno").
// Values: Assets/Nucleo/Data/enemigos.json (schema in docs/enemigos.md). Pure data and rules, no scene access (unit-tested).

namespace Nucleo.Gameplay
{
    /// <summary>Cangrejo de cristal ('z'): walks sideways between two edges (also on the lake bottom); when the golem is
    /// near it raises its claws (telegraph) and pinches ahead; its crystal shell is on top, so landing on it does nothing;
    /// it can only be hit from the front while it recovers from the pinch.</summary>
    [Serializable]
    public sealed class CangrejoTuning : EnemyTuning
    {
        /// <summary>Sideways walking speed (m/s).</summary>
        public float speed = 0.9f;
        /// <summary>It telegraphs when the golem's feet are closer than this in x and within <see cref="triggerHeight"/> in y.</summary>
        public float triggerRange = 3f, triggerHeight = 2f;
        /// <summary>Claws up (the telegraph, ≥ 0.5 s by the spec) and the pinch itself.</summary>
        public float telegraph = 0.5f, pinch = 0.25f;
        /// <summary>Reach of the pinch ahead of the body's edge, and its height above the feet (m).</summary>
        public float pinchReach = 1.3f, pinchHeight = 1.4f;
        /// <summary>Recovery after the pinch (the only time it can be hit, from the front) and the wait before the next telegraph.</summary>
        public float recover = 0.6f, cooldown = 1.0f;
        /// <summary>Landing on its shell: how far below the top the feet may be, and the bounce (no damage).</summary>
        public float stompMargin = 0.45f, stompBounce = 9f;
        /// <summary>Sound of a punch that bounces off the shell.</summary>
        public string deflectSound = "deep_reject";
        /// <summary>Volume of <see cref="deflectSound"/>.</summary>
        public float deflectVolume = 0.35f;
    }

    /// <summary>Medusa de luz ('u'): drifts up and down slowly; hurts on touch; every <see cref="interval"/> it glows
    /// brighter (telegraph) and releases a light pulse of <see cref="pulseRadius"/>.</summary>
    [Serializable]
    public sealed class MedusaTuning : EnemyTuning
    {
        /// <summary>Vertical drift: half-height (m) and period (s).</summary>
        public float bobY = 0.7f, bobPeriod = 3f;
        /// <summary>Full pulse cycle (s): calm, then the brighter glow, then the pulse.</summary>
        public float interval = 4f;
        /// <summary>The brighter glow before the pulse (telegraph) and how long the pulse hurts.</summary>
        public float telegraph = 0.6f, pulse = 0.3f;
        /// <summary>Radius of the light pulse around the body's centre (m).</summary>
        public float pulseRadius = 2f;
    }

    /// <summary>Phases of the jellyfish's light cycle.</summary>
    public enum JellyPhase { Calm, Glow, Pulse }

    /// <summary>The jellyfish's clock: drift and light cycle as pure functions of time.</summary>
    public static class JellyRules
    {
        /// <summary>Vertical drift offset (m) at time <paramref name="t"/>: a sine of half-height <c>bobY</c> and period <c>bobPeriod</c>.</summary>
        public static float Bob(MedusaTuning m, float t) =>
            m.bobY * Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, m.bobPeriod));

        /// <summary>The telegraph actually used (never under <see cref="EnemyCatalog.MinTelegraph"/>).</summary>
        public static float Telegraph(MedusaTuning m) => Mathf.Max(EnemyCatalog.MinTelegraph, m.telegraph);

        /// <summary>Phase at time <paramref name="t"/> (s, already offset per instance): calm for the start of each
        /// <c>interval</c>, then the glow, then the pulse at its end.</summary>
        public static JellyPhase PhaseAt(MedusaTuning m, float t)
        {
            float period = Mathf.Max(m.interval, Telegraph(m) + m.pulse + 0.1f);
            float k = Mathf.Repeat(t, period);
            if (k >= period - m.pulse) return JellyPhase.Pulse;
            if (k >= period - m.pulse - Telegraph(m)) return JellyPhase.Glow;
            return JellyPhase.Calm;
        }

        /// <summary>0..1 through the glow (0 outside it).</summary>
        public static float GlowProgress(MedusaTuning m, float t)
        {
            if (PhaseAt(m, t) != JellyPhase.Glow) return 0f;
            float period = Mathf.Max(m.interval, Telegraph(m) + m.pulse + 0.1f);
            float start = period - m.pulse - Telegraph(m);
            return Mathf.Clamp01((Mathf.Repeat(t, period) - start) / Telegraph(m));
        }

        /// <summary>True when the pulse around <paramref name="centre"/> reaches the golem's body.</summary>
        public static bool PulseReaches(Vector3 centre, Bounds golem, float radius)
        {
            var p = golem.ClosestPoint(new Vector3(centre.x, centre.y, golem.center.z));
            return new Vector2(p.x - centre.x, p.y - centre.y).sqrMagnitude <= radius * radius;
        }
    }

    /// <summary>The crab's decisions: an <see cref="AttackCycle"/> (Ready → Telegraph claws up → Active pinch → Recover →
    /// Cooldown) plus where it faces and when a hit lands.</summary>
    public sealed class CrabBrain
    {
        readonly CangrejoTuning t;

        /// <summary>The attack rhythm.</summary>
        public AttackCycle Cycle { get; }
        /// <summary>Side its claws point (+1 right, −1 left): the walk direction on patrol, the golem's side once it telegraphs.</summary>
        public int Facing { get; private set; }
        /// <summary>True while it walks (Ready or Cooldown).</summary>
        public bool Patrolling => Cycle.Phase == AttackPhase.Ready || Cycle.Phase == AttackPhase.Cooldown;

        /// <summary>Creates the brain with the tuning, the first walk direction and an optional first wait.</summary>
        public CrabBrain(CangrejoTuning tuning, int facing, float startDelay = 0f)
        {
            t = tuning;
            Facing = facing >= 0 ? 1 : -1;
            Cycle = new AttackCycle(Mathf.Max(0.5f, t.telegraph), t.pinch, t.recover, t.cooldown, startDelay);
        }

        /// <summary>Turns its walk round (an edge or a wall). Ignored outside the patrol.</summary>
        public void Turn(int dir) { if (Patrolling && dir != 0) Facing = dir > 0 ? 1 : -1; }

        /// <summary>True when the golem's feet <paramref name="golem"/> are close enough to the crab's feet <paramref name="crab"/>.</summary>
        public bool Triggers(Vector2 crab, Vector2 golem) =>
            Mathf.Abs(golem.x - crab.x) < t.triggerRange && Mathf.Abs(golem.y - crab.y) < t.triggerHeight;

        /// <summary>Advances time; from Ready it starts the claws-up telegraph toward the golem when it triggers. Returns
        /// the phase entered this tick (or null).</summary>
        public AttackPhase? Tick(float dt, Vector2 crab, Vector2 golem)
        {
            var entered = Cycle.Tick(dt);
            if (Cycle.Phase == AttackPhase.Ready && Triggers(crab, golem))
            {
                Facing = golem.x >= crab.x ? 1 : -1;
                Cycle.Begin();
                return AttackPhase.Telegraph;
            }
            return entered;
        }

        /// <summary>True when a punch from <paramref name="fromX"/> lands on the crab at <paramref name="crabX"/>: only
        /// during Recover and only from the side its claws face. From above (a landing) never lands: the shell is on top.</summary>
        public bool Takes(float crabX, float fromX, bool fromAbove) => CrabRules.Takes(Cycle.Phase, Facing, crabX, fromX, fromAbove);

        /// <summary>Called when a hit landed: the cycle continues (it finishes recovering), nothing else changes.</summary>
        public void OnHit() { }
    }

    /// <summary>The crab's rules as pure functions.</summary>
    public static class CrabRules
    {
        /// <summary>See <see cref="CrabBrain.Takes"/>. A punch from exactly its centre counts as front.</summary>
        public static bool Takes(AttackPhase phase, int facing, float crabX, float fromX, bool fromAbove)
        {
            if (fromAbove || phase != AttackPhase.Recover) return false;
            float side = fromX - crabX;
            return side == 0f || Math.Sign(side) == Math.Sign(facing);
        }

        /// <summary>Hits a landing or a Pisotón deals to the crab: none (the crystal shell is on top).</summary>
        public static int StompHits(int hits) => 0;

        /// <summary>True when the pinch of a crab (body box <paramref name="body"/>, claws toward <paramref name="facing"/>)
        /// reaches the golem's body.</summary>
        public static bool PinchReaches(Bounds body, int facing, Bounds golem, float reach, float height)
        {
            float x0 = facing > 0 ? body.center.x : body.center.x - body.extents.x - reach;
            float x1 = facing > 0 ? body.center.x + body.extents.x + reach : body.center.x;
            float y0 = body.min.y, y1 = body.min.y + height;
            return golem.max.x > x0 && golem.min.x < x1 && golem.max.y > y0 && golem.min.y < y1;
        }
    }
}
