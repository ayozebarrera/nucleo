using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Tuning of LANZAR, the thrown stone, loaded from <c>Assets/Nucleo/Data/Resources/lanzar.json</c>. The golem throws
    /// a small glowing stone toward the aim; where it strikes a high corruption node ('n', design/mapa/puzzle-del-mundo.md
    /// "Nodo alto") it purifies it, so nodes on ceilings are cleansed from the floor. No number lives in code.
    /// </summary>
    [Serializable]
    public sealed class LanzarConfig
    {
        /// <summary>Launch speed (m/s).</summary>
        public float speed = 24f;
        /// <summary>Distance flown before the stone crumbles in the air (m).</summary>
        public float range = 14f;
        /// <summary>Downward pull on the stone (m/s²); 0 = a straight line.</summary>
        public float gravity = 0f;
        /// <summary>Seconds between throws.</summary>
        public float cooldown = 0.35f;
        /// <summary>Radius of the stone for its collision test (m).</summary>
        public float radius = 0.15f;
        /// <summary>Longest stretch of flight between two collision samples (m); keeps fast stones from tunnelling.</summary>
        public float step = 0.1f;
        /// <summary>Seconds from the press to the stone leaving the fist (roadmap 0g): the throw move's short wind-up, in
        /// which the golem tears the stone off his body. The stone leaves from the front fist's bone at this moment, which
        /// must match the release key of the golem-anim.json throw clips. Kept tiny (the response speed is the rule).</summary>
        public float release = 0.06f;
        /// <summary>Kinds of grid cell the stone purifies when it strikes them ("n" = high node).</summary>
        public string cleanses = "n";
        /// <summary>Look: visual size of the stone (m) and how many glowing motes it sheds per second of flight.</summary>
        public float size = 0.5f, trailRate = 60f;

        /// <summary>Parses lanzar.json; null or empty text gives the defaults.</summary>
        public static LanzarConfig FromJson(string json) =>
            string.IsNullOrWhiteSpace(json) ? new LanzarConfig() : JsonUtility.FromJson<LanzarConfig>(json) ?? new LanzarConfig();

        /// <summary>True when a stone striking a cell of this kind purifies it.</summary>
        public bool Cleanses(char kind) => !string.IsNullOrEmpty(cleanses) && cleanses.IndexOf(kind) >= 0;

        /// <summary>Problems in the values (empty when valid).</summary>
        public System.Collections.Generic.List<string> Validate()
        {
            var e = new System.Collections.Generic.List<string>();
            if (speed <= 0f) e.Add("speed must be > 0");
            if (range <= 0f) e.Add("range must be > 0");
            if (gravity < 0f) e.Add("gravity must be >= 0");
            if (cooldown < 0f) e.Add("cooldown must be >= 0");
            if (radius <= 0f) e.Add("radius must be > 0");
            if (step <= 0f) e.Add("step must be > 0");
            if (release < 0f || release > 0.1f) e.Add("release must be within 0..0.1 s (no slow throws)");
            if (release > cooldown) e.Add("release must not exceed the cooldown");
            return e;
        }
    }

    /// <summary>When the golem may throw, and where the stone goes (pure logic, no scene access).</summary>
    public sealed class StoneThrower
    {
        readonly LanzarConfig c;
        float cooldownT;

        /// <summary>Creates a thrower with the given tuning.</summary>
        public StoneThrower(LanzarConfig config) { c = config ?? throw new ArgumentNullException(nameof(config)); }

        /// <summary>Advances the cooldown by <paramref name="dt"/> and returns true when a throw happens this step: the
        /// button was pressed, <paramref name="canThrow"/> (the power is held and the golem's action allows it) and the
        /// cooldown has run out.</summary>
        public bool Step(bool pressed, bool canThrow, float dt)
        {
            cooldownT -= dt;
            if (!pressed || !canThrow || cooldownT > 0f) return false;
            cooldownT = c.cooldown;
            return true;
        }

        /// <summary>True for the golem's actions that leave a hand free to throw (free, the end of a punch).</summary>
        public static bool ActionAllows(GiantAction a) => a == GiantAction.Free || a == GiantAction.PunchRecover;

        /// <summary>The aim (unit vector): up held throws straight up, up and a side diagonally, anything else straight
        /// ahead where the golem faces.</summary>
        public static Vector2 Aim(float move, float vertical, int facing)
        {
            bool up = vertical > 0.5f, side = Mathf.Abs(move) > 0.2f;
            if (up && side) return new Vector2(Mathf.Sign(move), 1f).normalized;
            if (up) return Vector2.up;
            return new Vector2(facing >= 0 ? 1f : -1f, 0f);
        }
    }

    /// <summary>One stone in flight (pure logic): integrates its path in small samples and stops at the first sample the
    /// caller reports as blocked, or when it has flown its range.</summary>
    public sealed class ThrownStone
    {
        readonly LanzarConfig c;

        /// <summary>Current position (m), and on a hit the point where it struck.</summary>
        public Vector2 Position { get; private set; }
        /// <summary>Current velocity (m/s).</summary>
        public Vector2 Velocity { get; private set; }
        /// <summary>Distance flown so far (m).</summary>
        public float Travelled { get; private set; }
        /// <summary>False once it struck something or ran out of range.</summary>
        public bool Alive { get; private set; } = true;
        /// <summary>True when it ended against something (not out of range).</summary>
        public bool Hit { get; private set; }

        /// <summary>Launches a stone from <paramref name="origin"/> toward <paramref name="aim"/> (normalised here).</summary>
        public ThrownStone(LanzarConfig config, Vector2 origin, Vector2 aim)
        {
            c = config ?? throw new ArgumentNullException(nameof(config));
            Position = origin;
            Velocity = (aim.sqrMagnitude > 1e-6f ? aim.normalized : Vector2.right) * c.speed;
        }

        /// <summary>Flies <paramref name="dt"/> seconds. <paramref name="blocked"/> answers whether a point is inside
        /// something solid. Returns true on the step it strikes (then <see cref="Position"/> is the first blocked sample).</summary>
        public bool Advance(float dt, Func<Vector2, bool> blocked)
        {
            if (!Alive) return false;
            Vector2 v1 = Velocity + Vector2.down * (c.gravity * dt);
            Vector2 delta = (Velocity + v1) * 0.5f * dt;
            float len = delta.magnitude;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / c.step));
            Vector2 start = Position;
            for (int i = 1; i <= n; i++)
            {
                float k = (float)i / n;
                Vector2 p = start + delta * k;
                float flown = Travelled + len * k;
                if (flown > c.range + 1e-4f) { Position = p; Travelled = c.range; Alive = false; return false; }
                if (blocked != null && blocked(p)) { Position = p; Travelled = flown; Alive = false; Hit = true; return true; }
            }
            Position = start + delta; Velocity = v1; Travelled += len;
            if (Travelled >= c.range - 1e-4f) Alive = false;
            return false;
        }
    }
}
