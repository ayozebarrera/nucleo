using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// A village guard's patrol in the prologue (design/concepto.md, "Decisiones sobre la visión": sigilo sencillo).
    /// Pure state machine, no Unity objects: it walks between two turn points, stops and looks at each end, turns round,
    /// and freezes when it raises the alarm.
    /// <para>Transition table:</para>
    /// <list type="table">
    /// <item><term>Walk</term><description>reached the end it walks to -> Look</description></item>
    /// <item><term>Look</term><description>pauseSeconds elapsed -> Turn</description></item>
    /// <item><term>Turn</term><description>turnSeconds elapsed -> Walk (facing flipped)</description></item>
    /// <item><term>any</term><description><see cref="RaiseAlarm"/> -> Alarm (terminal; the room is reloaded)</description></item>
    /// </list>
    /// A patrol whose two ends are the same point is a sentry: Look and Turn only.
    /// </summary>
    public sealed class GuardPatrol
    {
        /// <summary>Patrol states.</summary>
        public enum State { Walk, Look, Turn, Alarm }

        /// <summary>Patrol ends (room metres) and speed/pauses.</summary>
        public readonly float MinX, MaxX;
        readonly PrologueConfig.GuardTuning tuning;
        float timer;
        /// <summary>Slack for summed frame times (0.05 s x 40 is a hair under 2 s in floats).</summary>
        const float TimeEpsilon = 1e-4f;

        /// <summary>Where the guard stands (feet x).</summary>
        public float X { get; private set; }
        /// <summary>+1 facing right, -1 facing left.</summary>
        public float Facing { get; private set; }
        /// <summary>Current state.</summary>
        public State Current { get; private set; } = State.Walk;
        /// <summary>0..1 through a turn (for the animation).</summary>
        public float TurnProgress => Current == State.Turn ? Mathf.Clamp01(timer / Mathf.Max(0.01f, tuning.turnSeconds)) : 0f;

        /// <summary>Creates a patrol between <paramref name="minX"/> and <paramref name="maxX"/>, starting at
        /// <paramref name="startX"/> facing <paramref name="facing"/>.</summary>
        public GuardPatrol(float minX, float maxX, float startX, float facing, PrologueConfig.GuardTuning t)
        {
            MinX = Mathf.Min(minX, maxX); MaxX = Mathf.Max(minX, maxX); tuning = t ?? new PrologueConfig.GuardTuning();
            X = Mathf.Clamp(startX, MinX, MaxX); Facing = facing >= 0f ? 1f : -1f;
            if (MaxX - MinX < 0.05f) Current = State.Look;
        }

        /// <summary>Advances the patrol by <paramref name="dt"/> seconds.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            switch (Current)
            {
                case State.Walk:
                    float target = Facing > 0f ? MaxX : MinX;
                    X = Mathf.MoveTowards(X, target, tuning.walkSpeed * dt);
                    if (Mathf.Abs(X - target) < 1e-4f) { Current = State.Look; timer = 0f; }
                    break;
                case State.Look:
                    timer += dt;
                    if (timer >= tuning.pauseSeconds - TimeEpsilon) { Current = State.Turn; timer = 0f; }
                    break;
                case State.Turn:
                    timer += dt;
                    if (timer >= tuning.turnSeconds - TimeEpsilon)
                    {
                        Facing = -Facing; timer = 0f;
                        Current = MaxX - MinX < 0.05f ? State.Look : State.Walk;
                    }
                    break;
            }
        }

        /// <summary>Stops the patrol: the guard has seen the giant.</summary>
        public void RaiseAlarm() => Current = State.Alarm;
    }

    /// <summary>What a guard's lantern light covers: a cone in the side view (pure geometry).</summary>
    public static class GuardSight
    {
        /// <summary>Direction (radians, 0 = right) of the cone's axis for a guard facing <paramref name="facing"/> whose
        /// light is aimed <paramref name="pitchDeg"/> degrees down from the horizontal.</summary>
        public static float AxisAngle(float facing, float pitchDeg) => facing >= 0f ? -pitchDeg * Mathf.Deg2Rad : Mathf.PI + pitchDeg * Mathf.Deg2Rad;

        /// <summary>True if <paramref name="target"/> is inside the cone (eye, facing, pitch, range, half angle) and the
        /// segment from the eye to it is not blocked (<paramref name="blocked"/> may be null).</summary>
        public static bool Sees(Vector2 eye, float facing, float pitchDeg, float range, float halfAngleDeg, Vector2 target,
            Func<Vector2, Vector2, bool> blocked = null)
        {
            Vector2 d = target - eye;
            float dist = d.magnitude;
            if (dist > range) return false;
            if (dist > 1e-4f)
            {
                float a = Mathf.Atan2(d.y, d.x), axis = AxisAngle(facing, pitchDeg);
                float diff = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, axis * Mathf.Rad2Deg));
                if (diff > halfAngleDeg) return false;
            }
            return blocked == null || !blocked(eye, target);
        }

        /// <summary>Pitch (degrees down) that aims the cone's axis at a point <paramref name="aimHeight"/> over the ground
        /// <paramref name="ahead"/> metres in front: a guard on a wall looks down at the street.</summary>
        public static float PitchTowards(float eyeY, float groundY, float aimHeight, float ahead) =>
            Mathf.Atan2(eyeY - (groundY + aimHeight), Mathf.Max(0.1f, ahead)) * Mathf.Rad2Deg;
    }

    /// <summary>Hiding behind a cart (pure): the giant is covered while his centre is well inside the cart's ends.</summary>
    public static class CartCover
    {
        /// <summary>True if a body centred at <paramref name="x"/> is hidden by a cart centred at <paramref name="cartX"/>.</summary>
        public static bool Hides(float x, float cartX, float cartWidth, float margin) => Mathf.Abs(x - cartX) <= cartWidth * 0.5f - margin;
    }
}
