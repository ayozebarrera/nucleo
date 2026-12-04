using System;
using UnityEngine;

// Enemies of Los Hornos and Las Ruinas (docs/enemigos.md, "Enemigos de Los Hornos y Las Ruinas").
// Values: Assets/Nucleo/Data/enemigos.json. Pure data and rules, no scene access (unit-tested in
// Assets/Tests/EditMode/ZoneEnemyLogicTests.cs).

namespace Nucleo.Gameplay
{
    /// <summary>Escoria ('x', Los Hornos): a lump of forge slag that creeps along its floor; when the golem is near it
    /// swells and glows (telegraph), then hops at him and, where it lands, leaves a patch of embers that burns for a
    /// moment. After the hop it cools (dark, the punish window).</summary>
    [Serializable]
    public sealed class EscoriaTuning : EnemyTuning
    {
        /// <summary>Creeping speed along its floor (m/s).</summary>
        public float speed = 0.6f;
        /// <summary>It telegraphs when the golem's feet are closer than this in x and within <see cref="triggerHeight"/> in y.</summary>
        public float triggerRange = 5f, triggerHeight = 2.5f;
        /// <summary>The swell before the hop (≥ <see cref="EnemyCatalog.MinTelegraph"/>).</summary>
        public float telegraph = 0.7f;
        /// <summary>The hop: flight time (s), peak height (m) and the longest distance it covers (m).</summary>
        public float hopTime = 0.5f, hopHeight = 1.6f, hopMax = 4f;
        /// <summary>Cooled after landing (the punish window) and the wait before the next telegraph.</summary>
        public float recover = 0.9f, cooldown = 1.2f;
        /// <summary>The ember patch it leaves where it lands: width (m), height (m) and how long it burns (s).</summary>
        public float emberWidth = 1.6f, emberHeight = 0.5f, emberLife = 1.6f;
        /// <summary>After landing it rolls back this far (m) off its embers, so they show (and the golem sees the gap).</summary>
        public float recoil = 1.2f;
        /// <summary>Sound of the landing (wet slag splat and sizzle) and its volume.</summary>
        public string landSound = "escoria_land";
        /// <summary>Volume of <see cref="landSound"/>.</summary>
        public float landVolume = 0.5f;
        /// <summary>Sound of the ember patch starting to burn (soft crackle) and its volume.</summary>
        public string emberSound = "escoria_embers";
        /// <summary>Volume of <see cref="emberSound"/>.</summary>
        public float emberVolume = 0.5f;
    }

    /// <summary>Centinela ('d', Las Ruinas): a stone guardian of the colonnades. It walks its stretch with its stone
    /// front toward its walk; when it sees the golem it turns to face him (slowly: the turn is the opening) and keeps
    /// him in front. Punches from the front bounce off; from behind, from above, or while it recovers from its kick they
    /// land. In front and close it raises a leg (telegraph) and kicks forward.</summary>
    [Serializable]
    public sealed class CentinelaTuning : EnemyTuning
    {
        /// <summary>Walking speed (m/s).</summary>
        public float speed = 0.7f;
        /// <summary>It notices the golem closer than this in x and within <see cref="sightHeight"/> in y.</summary>
        public float sightRange = 7f, sightHeight = 2.5f;
        /// <summary>How long turning round takes (s): it is open from both sides meanwhile.</summary>
        public float turnTime = 0.7f;
        /// <summary>Sound when it starts turning round (stone pivot grinding) and its volume.</summary>
        public string turnSound = "centinela_turn";
        /// <summary>Volume of <see cref="turnSound"/>.</summary>
        public float turnVolume = 0.5f;
        /// <summary>It kicks when the golem is in front and closer than this (m, from its centre).</summary>
        public float attackRange = 2.4f;
        /// <summary>The raised leg (telegraph, ≥ 0.4 s) and the kick.</summary>
        public float telegraph = 0.6f, kick = 0.3f;
        /// <summary>Reach of the kick ahead of the body's edge and its height above the feet (m).</summary>
        public float kickReach = 1.2f, kickHeight = 1.6f;
        /// <summary>After the kick (open from both sides) and the wait before the next telegraph.</summary>
        public float recover = 0.8f, cooldown = 1.0f;
        /// <summary>Landing on its head: how far below the top the feet may be, and the bounce (it counts as a hit).</summary>
        public float stompMargin = 0.45f, stompBounce = 9f;
        /// <summary>Sound of a punch that bounces off its front.</summary>
        public string deflectSound = "deep_reject";
        /// <summary>Volume of <see cref="deflectSound"/>.</summary>
        public float deflectVolume = 0.35f;
    }

    /// <summary>The slag's decisions: an <see cref="AttackCycle"/> (Ready creep → Telegraph swell → Active hop → Recover
    /// cooled → Cooldown) plus where the hop goes.</summary>
    public sealed class SlagBrain
    {
        readonly EscoriaTuning t;

        /// <summary>The attack rhythm.</summary>
        public AttackCycle Cycle { get; }
        /// <summary>Its creeping direction, and the hop's side once it telegraphs (+1 right, −1 left).</summary>
        public int Facing { get; private set; }
        /// <summary>x where the hop started and where it lands (set when the telegraph begins).</summary>
        public float HopFrom { get; private set; }
        /// <summary>See <see cref="HopFrom"/>.</summary>
        public float HopTo { get; private set; }
        /// <summary>True while it creeps (Ready or Cooldown).</summary>
        public bool Creeping => Cycle.Phase == AttackPhase.Ready || Cycle.Phase == AttackPhase.Cooldown;

        /// <summary>Creates the brain with the tuning, the first creeping direction and an optional first wait.</summary>
        public SlagBrain(EscoriaTuning tuning, int facing, float startDelay = 0f)
        {
            t = tuning;
            Facing = facing >= 0 ? 1 : -1;
            Cycle = new AttackCycle(t.telegraph, t.hopTime, t.recover, t.cooldown, startDelay);
        }

        /// <summary>Turns its creep round (an edge or a wall). Ignored outside the creep.</summary>
        public void Turn(int dir) { if (Creeping && dir != 0) Facing = dir > 0 ? 1 : -1; }

        /// <summary>True when the golem's feet are close enough to the slag's feet.</summary>
        public bool Triggers(Vector2 slag, Vector2 golem) =>
            Mathf.Abs(golem.x - slag.x) < t.triggerRange && Mathf.Abs(golem.y - slag.y) < t.triggerHeight;

        /// <summary>Advances time; from Ready it starts the swell toward the golem when it triggers (the landing x is
        /// fixed then: where the golem stood, at most <c>hopMax</c> away). Returns the phase entered this tick (or null).</summary>
        public AttackPhase? Tick(float dt, Vector2 slag, Vector2 golem)
        {
            var entered = Cycle.Tick(dt);
            if (Cycle.Phase == AttackPhase.Ready && Triggers(slag, golem))
            {
                Facing = golem.x >= slag.x ? 1 : -1;
                HopFrom = slag.x;
                HopTo = SlagRules.HopTarget(slag.x, golem.x, t.hopMax);
                Cycle.Begin();
                return AttackPhase.Telegraph;
            }
            return entered;
        }

        /// <summary>Shortens the hop (a wall or the floor's edge before <see cref="HopTo"/>).</summary>
        public void ClampHop(float x) => HopTo = x;

        /// <summary>A hit: a swell in progress is dropped (the hop never comes); a hop in the air carries on.</summary>
        public void OnHit() { if (Cycle.Phase == AttackPhase.Telegraph) Cycle.Cancel(); }
    }

    /// <summary>The slag's rules as pure functions.</summary>
    public static class SlagRules
    {
        /// <summary>Landing x of a hop from <paramref name="from"/> toward <paramref name="golem"/>, at most <paramref name="max"/> away.</summary>
        public static float HopTarget(float from, float golem, float max) => from + Mathf.Clamp(golem - from, -max, max);

        /// <summary>Position of the hop at <paramref name="k"/> (0..1): straight in x, a parabola of <paramref name="height"/> in y above <paramref name="floorY"/>.</summary>
        public static Vector2 HopAt(float from, float to, float floorY, float height, float k)
        {
            k = Mathf.Clamp01(k);
            return new Vector2(Mathf.Lerp(from, to, k), floorY + 4f * height * k * (1f - k));
        }

        /// <summary>The ember patch left at <paramref name="x"/> on the floor at <paramref name="floorY"/>.</summary>
        public static Bounds EmberPatch(float x, float floorY, EscoriaTuning t) =>
            new Bounds(new Vector3(x, floorY + t.emberHeight * 0.5f, 0f), new Vector3(t.emberWidth, t.emberHeight, 1f));

        /// <summary>True when an ember patch <paramref name="age"/> seconds old still burns and touches the golem.</summary>
        public static bool EmbersBurn(Bounds patch, float age, float life, Bounds golem) =>
            age >= 0f && age < life && golem.max.x > patch.min.x && golem.min.x < patch.max.x && golem.min.y < patch.max.y && golem.max.y > patch.min.y;
    }

    /// <summary>Phases of the sentinel's guard beside its attack cycle.</summary>
    public enum GuardState { Patrol, Watch, Turning }

    /// <summary>The sentinel's decisions: where its stone front faces, the slow turn, and its kick
    /// (<see cref="AttackCycle"/>: Ready → Telegraph leg up → Active kick → Recover → Cooldown).</summary>
    public sealed class SentinelBrain
    {
        readonly CentinelaTuning t;
        float turnT;
        int turnTo;

        /// <summary>The kick rhythm.</summary>
        public AttackCycle Cycle { get; }
        /// <summary>Side its stone front faces (+1 right, −1 left).</summary>
        public int Facing { get; private set; }
        /// <summary>Patrol (walks its stretch), Watch (the golem is seen and in front) or Turning (open from both sides).</summary>
        public GuardState State { get; private set; } = GuardState.Patrol;
        /// <summary>0..1 through a turn (0 when not turning).</summary>
        public float TurnProgress => State == GuardState.Turning ? Mathf.Clamp01(turnT / Mathf.Max(0.01f, t.turnTime)) : 0f;
        /// <summary>True while it walks: patrolling, or advancing on a golem it watches who is still out of kick range
        /// (never while attacking or turning).</summary>
        public bool Walking => (State == GuardState.Patrol || (State == GuardState.Watch && far)) &&
                               (Cycle.Phase == AttackPhase.Ready || Cycle.Phase == AttackPhase.Cooldown);
        bool far;

        /// <summary>Creates the brain with the tuning, the first facing and an optional first wait.</summary>
        public SentinelBrain(CentinelaTuning tuning, int facing, float startDelay = 0f)
        {
            t = tuning;
            Facing = facing >= 0 ? 1 : -1;
            Cycle = new AttackCycle(t.telegraph, t.kick, t.recover, t.cooldown, startDelay);
        }

        /// <summary>Turns its walk round at an edge (instant: nobody to guard against). Ignored unless it is walking.</summary>
        public void TurnWalk(int dir) { if (Walking && State == GuardState.Patrol && dir != 0) Facing = dir > 0 ? 1 : -1; }

        /// <summary>True when the golem's feet are within sight of the sentinel's feet.</summary>
        public bool Sees(Vector2 self, Vector2 golem) =>
            Mathf.Abs(golem.x - self.x) < t.sightRange && Mathf.Abs(golem.y - self.y) < t.sightHeight;

        /// <summary>Advances time. Seen golem behind it → it starts the slow turn (only between attacks); in front and
        /// within <c>attackRange</c> → the telegraph. Returns the attack phase entered this tick (or null).</summary>
        public AttackPhase? Tick(float dt, Vector2 self, Vector2 golem)
        {
            var entered = Cycle.Tick(dt);
            bool busy = Cycle.Phase == AttackPhase.Telegraph || Cycle.Phase == AttackPhase.Active || Cycle.Phase == AttackPhase.Recover;
            if (State == GuardState.Turning)
            {
                turnT += dt;
                if (turnT >= t.turnTime) { Facing = turnTo; State = GuardState.Watch; turnT = 0f; }
                return entered;
            }
            if (!Sees(self, golem)) { if (!busy) State = GuardState.Patrol; far = true; return entered; }
            int side = golem.x >= self.x ? 1 : -1;
            far = Mathf.Abs(golem.x - self.x) >= t.attackRange;
            if (busy) return entered;
            if (side != Facing) { State = GuardState.Turning; turnTo = side; turnT = 0f; return entered; }
            State = GuardState.Watch;
            if (Cycle.Phase == AttackPhase.Ready && Mathf.Abs(golem.x - self.x) < t.attackRange)
            {
                Cycle.Begin();
                return AttackPhase.Telegraph;
            }
            return entered;
        }

        /// <summary>True when a punch from <paramref name="fromX"/> lands (see <see cref="SentinelRules.Takes"/>).</summary>
        public bool Takes(float selfX, float fromX, bool fromAbove) =>
            SentinelRules.Takes(Cycle.Phase, State, Facing, selfX, fromX, fromAbove);

        /// <summary>A hit that landed: a telegraph in progress is dropped (the kick never comes).</summary>
        public void OnHit() { if (Cycle.Phase == AttackPhase.Telegraph) Cycle.Cancel(); }
    }

    /// <summary>The sentinel's rules as pure functions.</summary>
    public static class SentinelRules
    {
        /// <summary>A punch lands from above (its head), while it turns or recovers, or from behind (the side its
        /// front does not face). From the front it bounces off; a punch from exactly its centre counts as front.</summary>
        public static bool Takes(AttackPhase phase, GuardState state, int facing, float selfX, float fromX, bool fromAbove)
        {
            if (fromAbove || state == GuardState.Turning || phase == AttackPhase.Recover) return true;
            float side = fromX - selfX;
            return side != 0f && Math.Sign(side) != Math.Sign(facing);
        }

        /// <summary>True when the kick of a sentinel (body box <paramref name="body"/>, front toward <paramref name="facing"/>)
        /// reaches the golem's body.</summary>
        public static bool KickReaches(Bounds body, int facing, Bounds golem, float reach, float height) =>
            CrabRules.PinchReaches(body, facing, golem, reach, height);
    }
}
