using System;
using UnityEngine;

// La Cornisa's own enemy (docs/enemigos.md, "Enemigo de La Cornisa"; rooms in tools/design/salas_cornisa.py).
// Values: Assets/Nucleo/Data/enemigos.json. Pure data and rules, no scene access (unit-tested).

namespace Nucleo.Gameplay
{
    /// <summary>Draco de cornisa ('W'): a small cliff wyvern that rides the wind high over the ledge. It follows the golem
    /// from above; once over it, it folds its wings (telegraph) and stoops straight down like a falcon. It hits the ledge
    /// and lies there stunned (the punish window), then beats its way back up. Stepping aside during the telegraph is
    /// enough: the stoop does not turn.</summary>
    [Serializable]
    public sealed class DracoTuning : EnemyTuning
    {
        /// <summary>It sees the golem closer than this in x, and at most <see cref="sightDepth"/> below it (never above).</summary>
        public float sightRange = 9f, sightDepth = 9f;
        /// <summary>Speed it follows the golem's x from above (m/s; slower than the golem runs) and how far from its home
        /// it goes (m).</summary>
        public float followSpeed = 3.2f, leash = 8f;
        /// <summary>It starts the telegraph when it is this close to straight over the golem (m in x).</summary>
        public float alignRange = 0.8f;
        /// <summary>Wings folded, eyes lit (the telegraph).</summary>
        public float telegraph = 0.65f;
        /// <summary>The stoop: speed straight down (m/s) and the longest drop (m) when there is no ledge under it.</summary>
        public float stoopSpeed = 16f, maxDrop = 10f;
        /// <summary>Stunned where it landed (the punish window).</summary>
        public float recover = 1.2f;
        /// <summary>Speed it climbs back to its height (m/s), and the wait before it can stoop again.</summary>
        public float riseSpeed = 4f, cooldown = 1.4f;
        /// <summary>The wind: half-height (m) and period (s) of its bob while it rides it (looks only).</summary>
        public float bobY = 0.35f, bobPeriod = 2.4f;
    }

    /// <summary>The cliff wyvern's rules as pure functions.</summary>
    public static class DracoRules
    {
        /// <summary>The telegraph actually used (never under <see cref="EnemyCatalog.MinTelegraph"/>).</summary>
        public static float Telegraph(DracoTuning t) => Mathf.Max(EnemyCatalog.MinTelegraph, t.telegraph);

        /// <summary>True when it sees the golem's body centre <paramref name="golem"/> from <paramref name="self"/>:
        /// within <c>sightRange</c> in x, below it and no deeper than <c>sightDepth</c>.</summary>
        public static bool Sees(DracoTuning t, Vector2 self, Vector2 golem)
        {
            float below = self.y - golem.y;
            return Mathf.Abs(golem.x - self.x) < t.sightRange && below > 0f && below <= t.sightDepth;
        }

        /// <summary>The x it flies toward: the golem's while it sees it (never further than <c>leash</c> from its home),
        /// else its home's.</summary>
        public static float TargetX(DracoTuning t, float homeX, float golemX, bool sees) =>
            sees ? Mathf.Clamp(golemX, homeX - t.leash, homeX + t.leash) : homeX;

        /// <summary>True when it is over the golem closely enough to stoop.</summary>
        public static bool Aligned(DracoTuning t, float selfX, float golemX) => Mathf.Abs(golemX - selfX) <= t.alignRange;

        /// <summary>Longest time a stoop can last (s).</summary>
        public static float StoopTime(DracoTuning t) => Mathf.Max(0.05f, t.maxDrop / Mathf.Max(0.1f, t.stoopSpeed));
    }

    /// <summary>
    /// The cliff wyvern's decisions and position (body centre). An <see cref="AttackCycle"/>: Ready (rides the wind at its
    /// height, following the golem's x) → Telegraph (wings folded over the golem; it stays where it is) → Active (the
    /// stoop, straight down until rock or <c>maxDrop</c>) → Recover (stunned where it stopped) → Cooldown (climbs back) →
    /// Ready. It only stoops from its height. A hit that does not defeat it drops a telegraph or a stoop.
    /// </summary>
    public sealed class DracoBrain
    {
        readonly DracoTuning t;

        /// <summary>The attack rhythm.</summary>
        public AttackCycle Cycle { get; }
        /// <summary>Where it rides the wind (body centre): its height, and the middle of its leash.</summary>
        public Vector2 Home { get; }
        /// <summary>Body centre now.</summary>
        public Vector2 Position { get; private set; }
        /// <summary>Side it looks at (+1 right, −1 left).</summary>
        public int Facing { get; private set; }
        /// <summary>True when the last stoop ended on rock (it lies on the ledge), false when it ran out in the air.</summary>
        public bool Grounded { get; private set; }
        /// <summary>True while it is at its riding height.</summary>
        public bool AtHeight => Mathf.Abs(Position.y - Home.y) < 0.02f;

        /// <summary>Creates the brain at <paramref name="home"/>, looking toward <paramref name="facing"/>, with an optional
        /// first wait (two in a room never stoop in step).</summary>
        public DracoBrain(DracoTuning tuning, Vector2 home, int facing, float startDelay = 0f)
        {
            t = tuning; Home = home; Position = home;
            Facing = facing >= 0 ? 1 : -1;
            Cycle = new AttackCycle(DracoRules.Telegraph(t), DracoRules.StoopTime(t), t.recover, t.cooldown, startDelay);
        }

        /// <summary>Advances time with the golem's body centre <paramref name="golem"/>. <paramref name="solid"/> (optional)
        /// tells whether a point is inside rock: the stoop stops on it and its flight never enters it. Returns the phase
        /// entered this tick (or null).</summary>
        public AttackPhase? Tick(float dt, Vector2 golem, Func<Vector2, bool> solid = null)
        {
            var entered = Cycle.Tick(dt);
            switch (Cycle.Phase)
            {
                case AttackPhase.Ready:
                    Ride(dt, golem, solid);
                    if (AtHeight && DracoRules.Sees(t, Position, golem) && DracoRules.Aligned(t, Position.x, golem.x))
                    {
                        Cycle.Begin();
                        return AttackPhase.Telegraph;
                    }
                    break;
                case AttackPhase.Telegraph:
                    break; // it holds still over where the golem was: the stoop does not turn
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active) Grounded = false;
                    var next = Position + new Vector2(0f, -t.stoopSpeed * dt);
                    if (solid != null && solid(next)) { Grounded = true; Cycle.EndActive(); return AttackPhase.Recover; }
                    Position = next;
                    break;
                }
                case AttackPhase.Recover:
                    break; // stunned where the stoop ended
                case AttackPhase.Cooldown:
                    Ride(dt, golem, solid);
                    break;
            }
            return entered;
        }

        // Climbs back to its height first; at its height it follows the golem's x (or drifts home).
        void Ride(float dt, Vector2 golem, Func<Vector2, bool> solid)
        {
            var p = Position;
            if (!AtHeight)
            {
                p.y = Mathf.MoveTowards(p.y, Home.y, Mathf.Max(0.1f, t.riseSpeed) * dt);
                if (Mathf.Abs(p.y - Home.y) < 0.02f) p.y = Home.y;
            }
            else
            {
                bool sees = DracoRules.Sees(t, p, golem);
                float want = DracoRules.TargetX(t, Home.x, golem.x, sees);
                float x = Mathf.MoveTowards(p.x, want, Mathf.Max(0f, t.followSpeed) * dt);
                if (solid == null || !solid(new Vector2(x, p.y))) p.x = x;
                if (sees && Mathf.Abs(golem.x - p.x) > 0.05f) Facing = golem.x > p.x ? 1 : -1;
            }
            Position = p;
        }

        /// <summary>Pushes the body (knockback) sideways; never while it holds its telegraph.</summary>
        public void Push(Vector2 delta) { if (Cycle.Phase != AttackPhase.Telegraph) Position += new Vector2(delta.x, 0f); }

        /// <summary>A hit that did not defeat it: a telegraph or a stoop is dropped and it climbs back.</summary>
        public void OnHit() { Cycle.Cancel(); }
    }
}
