namespace Nucleo.Gameplay
{
    /// <summary>
    /// The pad's stick as the golem's walk intent (1.0.x patch, "con mando se cae de las cornisas"): a stick at rest
    /// drifts a little, and a light tilt back toward a ledge was too weak to hold the golem against <see cref="EdgeSlip"/>
    /// while a key always held him. Below the dead zone the stick is no input at all; past it the tilt is rescaled to
    /// 0..1, so the keyboard's -1 / 0 / +1 come out unchanged and the stick still walks slowly when barely tilted.
    /// Pure, so it is unit-tested.
    /// </summary>
    public static class StickInput
    {
        /// <summary><paramref name="v"/> (-1..1) with the radial dead zone <paramref name="deadzone"/> (0..&lt;1) removed
        /// and the rest rescaled: 0 inside the dead zone, ±1 at full tilt.</summary>
        public static float Shape(float v, float deadzone)
        {
            if (deadzone <= 0f) return v < -1f ? -1f : v > 1f ? 1f : v;
            if (deadzone >= 1f) return 0f;
            float a = v < 0f ? -v : v;
            if (a <= deadzone) return 0f;
            float t = (a - deadzone) / (1f - deadzone);
            if (t > 1f) t = 1f;
            return v < 0f ? -t : t;
        }
    }
}
