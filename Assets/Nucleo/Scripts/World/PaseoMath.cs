using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The "life of the world" pan (press, tools/press/mundo-vivo.sh; <c>-nucleoPaseo</c>): the camera crosses a room
    /// from its left edge to its right edge at a constant speed, clamped like the game's camera (never past the room),
    /// with a gentle ease at both ends so it neither jerks into motion nor stops dead.
    /// </summary>
    public static class PaseoMath
    {
        /// <summary>
        /// Camera x (room metres) at <paramref name="t"/> seconds of a pan lasting <paramref name="seconds"/> across a room
        /// <paramref name="roomW"/> wide, the view being <paramref name="halfW"/> half-wide. <paramref name="ease"/> is the
        /// fraction of the pan spent speeding up (and the same slowing down), 0..0.5; between them the speed is constant.
        /// A room no wider than the view gives its centre; before 0 the left edge, after <paramref name="seconds"/> the right.
        /// </summary>
        public static float X(float t, float seconds, float roomW, float halfW, float ease = 0.12f)
        {
            if (roomW <= halfW * 2f) return roomW * 0.5f;
            float a = halfW, b = roomW - halfW;
            return Mathf.Lerp(a, b, Progress(seconds <= 0f ? 1f : t / seconds, ease));
        }

        /// <summary>Eased progress 0..1 of <paramref name="u"/> (0..1, clamped): quadratic ramps of length
        /// <paramref name="ease"/> at both ends joined by a straight line of the same slope (continuous speed).</summary>
        public static float Progress(float u, float ease)
        {
            u = Mathf.Clamp01(u);
            float e = Mathf.Clamp(ease, 0f, 0.5f);
            if (e <= 0f) return u;
            float v = 1f / (1f - e);          // the constant speed (in progress per unit u) that makes the total 1
            if (u < e) return 0.5f * v / e * u * u;
            if (u > 1f - e) { float w = 1f - u; return 1f - 0.5f * v / e * w * w; }
            return 0.5f * v * e + v * (u - e);
        }
    }
}
