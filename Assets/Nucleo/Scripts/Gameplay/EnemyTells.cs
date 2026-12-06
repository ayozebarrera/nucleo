using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Shared shapes of the small enemies' attack tells (production/qa/evidence/auditoria/auditoria.md, row 15). Every
    /// species announces its attack with its own anticipation pose, taken from its model's own clips (the beetle rears
    /// and scrapes, the bat sweeps its wings back, the moth folds its wings and lifts, the crab raises its claws...), and
    /// with its own tell light (<see cref="EnemyPaint.tell"/>). What they share is only the timing, defined here:
    /// <list type="bullet">
    /// <item>Short and readable (docs/preferencias-desarrollador.md, "Ritmo del juego"): at most <see cref="MaxTelegraph"/>.</item>
    /// <item>The pose is reached early (<see cref="WindUp"/>) and held, so it reads before the attack starts.</item>
    /// <item>The light is one brightening (<see cref="Light"/>), never a strobe.</item>
    /// <item>Never a shrink and never a spin (developer rule, 2026-12-06): poses tilt at most <see cref="MaxTilt"/>,
    /// and a body that follows its flight (the bat's swoop) turns at most <see cref="MaxTurnRate"/>.</item>
    /// </list>
    /// </summary>
    public static class EnemyTells
    {
        /// <summary>Longest tell of a small enemy (s).</summary>
        public const float MaxTelegraph = 0.6f;
        /// <summary>Part of the tell (0..1) by which the anticipation pose is complete.</summary>
        public const float WindUpBy = 0.6f;
        /// <summary>Largest tilt of a tell pose (degrees): a lean, never a turn over.</summary>
        public const float MaxTilt = 30f;
        /// <summary>Fastest a body may turn while it follows its flight (degrees per second).</summary>
        public const float MaxTurnRate = 420f;

        /// <summary>The tell light at <paramref name="k"/> (0..1 through the tell): one smooth brightening from 0 to 1,
        /// never going down while the tell lasts.</summary>
        public static float Light(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        /// <summary>How far into its anticipation pose a species is at <paramref name="k"/> (0..1 through the tell):
        /// eased in, complete at <see cref="WindUpBy"/> and held there until the attack.</summary>
        public static float WindUp(float k)
        {
            float x = Mathf.Clamp01(k / WindUpBy);
            return x * x * (3f - 2f * x);
        }

        /// <summary>A tilt of <paramref name="degrees"/> at wind-up <paramref name="w"/>, clamped to <see cref="MaxTilt"/>.</summary>
        public static float Tilt(float degrees, float w) =>
            Mathf.Clamp(degrees, -MaxTilt, MaxTilt) * Mathf.Clamp01(w);

        /// <summary>Roll (degrees about the view axis; 0 = upright, 180 = head down) of a body whose head leads along
        /// <paramref name="direction"/>; <paramref name="fallback"/> when it does not move.</summary>
        public static float HeadingRoll(Vector2 direction, float fallback)
        {
            if (direction.sqrMagnitude < 1e-8f) return fallback;
            return Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
        }

        /// <summary>Turns <paramref name="current"/> toward <paramref name="target"/> (degrees, the short way) by at most
        /// <see cref="MaxTurnRate"/> times <paramref name="dt"/>.</summary>
        public static float Turn(float current, float target, float dt) =>
            Mathf.MoveTowardsAngle(current, target, MaxTurnRate * Mathf.Max(0f, dt));
    }
}
