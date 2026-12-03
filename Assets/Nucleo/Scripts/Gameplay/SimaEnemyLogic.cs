using System;
using UnityEngine;

// La Sima's own enemy (docs/enemigos.md, "Enemigo de La Sima"; zone: tools/design/salas_sima.py).
// Values: Assets/Nucleo/Data/enemigos.json (schema in docs/enemigos.md). Pure data and rules, no scene access (unit-tested).

namespace Nucleo.Gameplay
{
    /// <summary>Murciélago de raíz ('s'): hangs upside down from the ceiling among the dead roots; when the golem passes
    /// below it wakes (telegraph: wings open, eyes light up), swoops in a U-shaped arc through where the golem was, rests a
    /// moment fluttering where the arc ended (the punish window) and flies back to hang again.</summary>
    [Serializable]
    public sealed class MurcielagoTuning : EnemyTuning
    {
        /// <summary>How far below the ceiling it hangs (m), from its own dead root: low enough to be in view at the game's
        /// zoom (a bat right against the ceiling sits at the very top edge of the frame).</summary>
        public float hangDrop = 1.6f;
        /// <summary>It wakes when the golem's body is closer than this in x to its perch...</summary>
        public float triggerRange = 3f;
        /// <summary>...and below the perch by no more than this (m).</summary>
        public float triggerDepth = 14f;
        /// <summary>The wake (telegraph, ≥ 0.4 s) and the swoop's duration.</summary>
        public float telegraph = 0.6f, swoopTime = 1.2f;
        /// <summary>Half-width of the arc (perch to its lowest point, in x): the distance to the golem, kept between these
        /// (a golem right under it still gets a real swoop; a far one is not chased across the room).</summary>
        public float swoopMinHalf = 2.5f, swoopMaxHalf = 5f;
        /// <summary>The arc ends this far below the perch's height (m), on the other side.</summary>
        public float endDrop = 1.5f;
        /// <summary>Flutter after the swoop (punishable), flight speed back to the perch, wait hanging before it can wake again.</summary>
        public float recover = 1.0f, returnSpeed = 3.5f, cooldown = 1.6f;
    }

    /// <summary>The swoop's path: a quadratic arc from the perch through the lowest point (where the golem was) to the end.</summary>
    public readonly struct Swoop
    {
        /// <summary>Start (the perch), control point and end of the arc (body centre, room or world space).</summary>
        public readonly Vector2 From, Control, To;
        /// <summary>The lowest point the arc passes through at its middle.</summary>
        public readonly Vector2 Bottom;
        /// <summary>+1 swooping right, −1 left.</summary>
        public readonly int Dir;

        /// <summary>Creates the arc.</summary>
        public Swoop(Vector2 from, Vector2 bottom, Vector2 to, int dir)
        {
            From = from; Bottom = bottom; To = to; Dir = dir;
            Control = 2f * bottom - 0.5f * (from + to); // so that the curve passes through Bottom at t = 0.5
        }

        /// <summary>Point at <paramref name="t"/> (0..1).</summary>
        public Vector2 At(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return u * u * From + 2f * u * t * Control + t * t * To;
        }
    }

    /// <summary>The root bat's rules as pure functions.</summary>
    public static class BatRules
    {
        /// <summary>True when the golem's body centre <paramref name="golem"/> is under the perch <paramref name="perch"/>:
        /// within <c>triggerRange</c> in x and below it by at most <c>triggerDepth</c>.</summary>
        public static bool Triggers(MurcielagoTuning t, Vector2 perch, Vector2 golem)
        {
            float below = perch.y - golem.y;
            return Mathf.Abs(golem.x - perch.x) < t.triggerRange && below > 0f && below <= t.triggerDepth;
        }

        /// <summary>The arc from <paramref name="perch"/> through the golem's height toward its side
        /// (<paramref name="facing"/> when the golem is exactly below), half-width clamped to the tuning.</summary>
        public static Swoop Plan(MurcielagoTuning t, Vector2 perch, Vector2 golem, int facing)
        {
            float dx = golem.x - perch.x;
            int dir = dx > 0.01f ? 1 : dx < -0.01f ? -1 : (facing >= 0 ? 1 : -1);
            float half = Mathf.Clamp(Mathf.Abs(dx), t.swoopMinHalf, Mathf.Max(t.swoopMinHalf, t.swoopMaxHalf));
            var bottom = new Vector2(perch.x + dir * half, Mathf.Min(golem.y, perch.y - 0.5f));
            var end = new Vector2(perch.x + dir * 2f * half, perch.y - Mathf.Max(0f, t.endDrop));
            return new Swoop(perch, bottom, end, dir);
        }

        /// <summary>The telegraph actually used (never under <see cref="EnemyCatalog.MinTelegraph"/>).</summary>
        public static float Telegraph(MurcielagoTuning t) => Mathf.Max(EnemyCatalog.MinTelegraph, t.telegraph);
    }

    /// <summary>
    /// The root bat's decisions and position (body centre). An <see cref="AttackCycle"/>: Ready (hanging) → Telegraph
    /// (wake) → Active (swoop along <see cref="Swoop"/>) → Recover (flutter where it ended) → Cooldown (fly back to the
    /// perch) → Ready. It only wakes while hanging at its perch; a swoop that meets rock ends early (straight to Recover);
    /// a hit cancels a wake or a swoop (it flies back).
    /// </summary>
    public sealed class BatBrain
    {
        readonly MurcielagoTuning t;

        /// <summary>The attack rhythm.</summary>
        public AttackCycle Cycle { get; }
        /// <summary>Where it hangs (body centre).</summary>
        public Vector2 Perch { get; }
        /// <summary>Body centre now.</summary>
        public Vector2 Position { get; private set; }
        /// <summary>The current (or last) swoop.</summary>
        public Swoop Path { get; private set; }
        /// <summary>Side it looks at (+1 right, −1 left).</summary>
        public int Facing { get; private set; }
        /// <summary>True while it hangs at its perch (asleep, or waking).</summary>
        public bool Hanging => Cycle.Phase == AttackPhase.Telegraph || (AtPerch && (Cycle.Phase == AttackPhase.Ready || Cycle.Phase == AttackPhase.Cooldown));
        /// <summary>0..1 through the swoop (0 outside it).</summary>
        public float SwoopProgress => Cycle.Phase == AttackPhase.Active ? Mathf.Clamp01(Cycle.Elapsed / Mathf.Max(0.01f, t.swoopTime)) : 0f;

        bool AtPerch => (Position - Perch).sqrMagnitude < 1e-4f;

        /// <summary>Creates the brain hanging at <paramref name="perch"/>, looking toward <paramref name="facing"/>, with an
        /// optional first wait (several bats in a room never wake in step).</summary>
        public BatBrain(MurcielagoTuning tuning, Vector2 perch, int facing, float startDelay = 0f)
        {
            t = tuning; Perch = perch; Position = perch;
            Facing = facing >= 0 ? 1 : -1;
            Cycle = new AttackCycle(BatRules.Telegraph(t), Mathf.Max(0.05f, t.swoopTime), t.recover, t.cooldown, startDelay);
        }

        /// <summary>Advances time with the golem's body centre <paramref name="golem"/>. <paramref name="solid"/> (optional)
        /// tells whether a point is inside rock: the swoop stops before it. Returns the phase entered this tick (or null).</summary>
        public AttackPhase? Tick(float dt, Vector2 golem, Func<Vector2, bool> solid = null)
        {
            var entered = Cycle.Tick(dt);
            switch (Cycle.Phase)
            {
                case AttackPhase.Ready:
                    if (!AtPerch) { Return(dt); break; }
                    if (BatRules.Triggers(t, Perch, golem))
                    {
                        Facing = golem.x >= Perch.x ? 1 : -1;
                        Cycle.Begin();
                        return AttackPhase.Telegraph;
                    }
                    break;
                case AttackPhase.Telegraph:
                    Position = Perch;
                    Facing = golem.x >= Perch.x ? 1 : golem.x < Perch.x ? -1 : Facing;
                    break;
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active) { Path = BatRules.Plan(t, Perch, golem, Facing); Facing = Path.Dir; }
                    var next = Path.At(SwoopProgress);
                    if (solid != null && solid(next)) { Cycle.EndActive(); return AttackPhase.Recover; }
                    Position = next;
                    break;
                case AttackPhase.Recover:
                    break; // fluttering where the swoop ended
                case AttackPhase.Cooldown:
                    Return(dt);
                    break;
            }
            return entered;
        }

        void Return(float dt)
        {
            Position = Vector2.MoveTowards(Position, Perch, Mathf.Max(0.1f, t.returnSpeed) * dt);
            if (Mathf.Abs(Perch.x - Position.x) > 0.05f) Facing = Perch.x > Position.x ? 1 : -1;
            if (AtPerch) Position = Perch;
        }

        /// <summary>Pushes the body (knockback), anywhere but at the perch while hanging.</summary>
        public void Push(Vector2 delta) { if (!Hanging) Position += delta; }

        /// <summary>A hit that did not defeat it: a wake or a swoop is dropped and it flies back to its perch.</summary>
        public void OnHit() { Cycle.Cancel(); }
    }
}
