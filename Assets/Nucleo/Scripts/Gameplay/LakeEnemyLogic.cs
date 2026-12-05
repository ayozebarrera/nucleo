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
        /// <summary>A jelly in the water floats just under its surface (bajo-agua): metres left between the top of the
        /// bell and the surface at the top of its bob (the bell grazes it, never breaks it).</summary>
        public float graze = 0.08f;
    }

    /// <summary>Anguila de las pozas ('y'; the own enemy of Aguas muertas, also in the Lagos): hidden in a hole under the
    /// water; when the golem comes near, two eyes light up in the hole (telegraph), it darts out straight along a strip one
    /// metre high, hangs stretched out a moment (the punish window) and slides back in. In its hole nothing touches it.</summary>
    [Serializable]
    public sealed class AnguilaTuning : EnemyTuning
    {
        /// <summary>It telegraphs when the golem's body comes closer than this to its hole (m).</summary>
        public float triggerRange = 4f;
        /// <summary>The eyes in the hole (the telegraph, 0.6 s by the spec).</summary>
        public float telegraph = 0.6f;
        /// <summary>How far it darts out of the hole (m; less when rock is nearer) and how long the dart takes.</summary>
        public float lungeLength = 4f, lungeTime = 0.28f;
        /// <summary>Height of the strip it darts along (m): the golem always fits over or under it.</summary>
        public float stripHeight = 1f;
        /// <summary>Stretched out and spent after the dart (the punish window, 0.8 s by the spec).</summary>
        public float extended = 0.8f;
        /// <summary>Speed it slides back into its hole (m/s), and the wait in the hole before it can strike again.</summary>
        public float retreatSpeed = 3.5f, cooldown = 1.2f;
        /// <summary>How far its snout shows out of the hole while it lurks (m): the eyes the player reads.</summary>
        public float lurkOut = 0.35f;
        /// <summary>Ripples: motes around the hole during the telegraph, per second.</summary>
        public float rippleRate = 14f;
    }

    /// <summary>Phases of the jellyfish's light cycle.</summary>
    public enum JellyPhase { Calm, Glow, Pulse }

    /// <summary>The jellyfish's clock: drift and light cycle as pure functions of time.</summary>
    public static class JellyRules
    {
        /// <summary>Vertical drift offset (m) at time <paramref name="t"/>: a sine of half-height <c>bobY</c> and period <c>bobPeriod</c>.</summary>
        public static float Bob(MedusaTuning m, float t) =>
            m.bobY * Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, m.bobPeriod));

        /// <summary>Home height (world y of the bell's rim) of a jelly in the water so that, at the top of its bob, the bell
        /// (<paramref name="bellTop"/> m above the rim) stays <c>graze</c> under the surface at <paramref name="surfaceY"/>:
        /// never higher than <paramref name="homeY"/> (a jelly placed deep stays deep), never out of the water.</summary>
        public static float UnderSurface(MedusaTuning m, float homeY, float surfaceY, float bellTop) =>
            Mathf.Min(homeY, surfaceY - Mathf.Max(0f, m.graze) - Mathf.Max(0f, bellTop) - Mathf.Abs(m.bobY));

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

    /// <summary>The eel's rules as pure functions.</summary>
    public static class EelRules
    {
        /// <summary>The telegraph actually used (never under <see cref="EnemyCatalog.MinTelegraph"/>).</summary>
        public static float Telegraph(AnguilaTuning t) => Mathf.Max(EnemyCatalog.MinTelegraph, t.telegraph);

        /// <summary>True when the nearest point of the golem's body <paramref name="golem"/> is closer to the hole than
        /// <c>triggerRange</c>.</summary>
        public static bool Triggers(AnguilaTuning t, Vector2 hole, Vector2 golem) =>
            (golem - hole).sqrMagnitude < t.triggerRange * t.triggerRange;

        /// <summary>Side it darts to (+1 right, −1 left). A hole in a wall only opens one way: with less than a metre of
        /// water on one side it goes to the other; with water on both (a hole in the floor or the roof) toward the golem.</summary>
        public static int Direction(float freeLeft, float freeRight, float golemDx)
        {
            bool left = freeLeft >= 1f, right = freeRight >= 1f;
            if (left != right) return right ? 1 : -1;
            return golemDx >= 0f ? 1 : -1;
        }

        /// <summary>How far the dart goes: the tuning's length, cut short by the water there is on that side.</summary>
        public static float Length(AnguilaTuning t, float free) => Mathf.Max(0f, Mathf.Min(t.lungeLength, free));

        /// <summary>Reach (m out of the hole) at <paramref name="k"/> (0..1) of the dart: fast out, easing at the end.</summary>
        public static float Dart(float length, float k)
        {
            k = Mathf.Clamp01(k);
            return length * (1f - (1f - k) * (1f - k));
        }
    }

    /// <summary>
    /// The eel's decisions and how far it is out of its hole. An <see cref="AttackCycle"/>: Ready (hidden) → Telegraph
    /// (eyes in the hole; the side is fixed here) → Active (the dart) → Recover (stretched out, spent) → Cooldown (slides
    /// back, then waits inside) → Ready. It is only <see cref="Out"/> (touchable, hittable) from the dart until it is back
    /// in. A hit during the dart cuts it short (it slides back); it only strikes again from inside its hole.
    /// </summary>
    public sealed class EelBrain
    {
        readonly AnguilaTuning t;
        readonly float freeLeft, freeRight;
        float length;

        /// <summary>The attack rhythm.</summary>
        public AttackCycle Cycle { get; }
        /// <summary>The mouth of its hole.</summary>
        public Vector2 Hole { get; }
        /// <summary>Side it darts to (+1 right, −1 left).</summary>
        public int Dir { get; private set; }
        /// <summary>How far its snout is out of the hole (m), 0 when hidden.</summary>
        public float Reach { get; private set; }
        /// <summary>Its snout.</summary>
        public Vector2 Head => Hole + new Vector2(Dir * Reach, 0f);
        /// <summary>True while it is out of the hole: it hurts on touch and can be hit.</summary>
        public bool Out => Reach > 0.05f;
        /// <summary>Length of the current (or last) dart.</summary>
        public float Length => length;

        /// <summary>Creates the brain in its hole with the water there is on each side of it (m) and an optional first wait.</summary>
        public EelBrain(AnguilaTuning tuning, Vector2 hole, float freeLeft, float freeRight, float startDelay = 0f)
        {
            t = tuning; Hole = hole; this.freeLeft = freeLeft; this.freeRight = freeRight;
            Dir = EelRules.Direction(freeLeft, freeRight, 1f);
            Cycle = new AttackCycle(EelRules.Telegraph(t), Mathf.Max(0.05f, t.lungeTime), t.extended, t.cooldown, startDelay);
        }

        /// <summary>Advances time with the nearest point of the golem's body <paramref name="golem"/>. Returns the phase
        /// entered this tick (or null).</summary>
        public AttackPhase? Tick(float dt, Vector2 golem)
        {
            var entered = Cycle.Tick(dt);
            switch (Cycle.Phase)
            {
                case AttackPhase.Ready:
                    if (Reach > 0f) { Retreat(dt); break; }
                    if (EelRules.Triggers(t, Hole, golem))
                    {
                        Dir = EelRules.Direction(freeLeft, freeRight, golem.x - Hole.x);
                        length = EelRules.Length(t, Dir > 0 ? freeRight : freeLeft);
                        Cycle.Begin();
                        return AttackPhase.Telegraph;
                    }
                    break;
                case AttackPhase.Telegraph:
                    Reach = 0f;
                    break;
                case AttackPhase.Active:
                    Reach = EelRules.Dart(length, Cycle.Elapsed / Mathf.Max(0.05f, t.lungeTime));
                    break;
                case AttackPhase.Recover:
                    break; // stretched out where the dart ended
                case AttackPhase.Cooldown:
                    Retreat(dt);
                    break;
            }
            return entered;
        }

        void Retreat(float dt) => Reach = Mathf.MoveTowards(Reach, 0f, Mathf.Max(0.1f, t.retreatSpeed) * dt);

        /// <summary>A hit that did not defeat it: a dart in progress is cut short and it slides back.</summary>
        public void OnHit() { Cycle.Cancel(); }
    }
}
