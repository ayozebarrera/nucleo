using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Global tuning of the camera shake, loaded from <c>Assets/Nucleo/Data/Resources/camara-sacudida.json</c>. Every
    /// shake in the game (bosses, stomps, punches, hurts, the dash) asks <c>ZoneGame.Shake(amount)</c> with its own
    /// strength; this file scales all of them at the one place they reach the camera, and caps the total offset so
    /// several jolts at once (a shake plus the dash's camera nudge) never add up to a big jump. Player feedback on the
    /// trailer (2026-12-08): the shake was far too strong, so it ships at 0.3 of the original strength.
    /// </summary>
    [Serializable]
    public sealed class CameraShakeConfig
    {
        /// <summary>Multiplier on every shake strength and on the dash's camera nudge (1 = the original strength).</summary>
        public float shakeScale = 0.3f;
        /// <summary>Largest distance (m) the shake and the nudge together may move the camera from its follow point.
        /// 0.15 m is about 3.6 low-res texels at the 15 m view (15 / 360 m per texel).</summary>
        public float maxOffset = 0.15f;
        /// <summary>How fast a shake dies out (1/s, exponential).</summary>
        public float decay = 9f;
        /// <summary>Oscillation rates of the shake on the camera's x and y (rad/s; different so it does not trace a line).</summary>
        public float freqX = 71f, freqY = 53f;

        /// <summary>Parses camara-sacudida.json; null or empty text gives the defaults.</summary>
        public static CameraShakeConfig FromJson(string json) =>
            string.IsNullOrWhiteSpace(json) ? new CameraShakeConfig() : JsonUtility.FromJson<CameraShakeConfig>(json) ?? new CameraShakeConfig();

        /// <summary>Problems in the values (empty when valid).</summary>
        public System.Collections.Generic.List<string> Validate()
        {
            var e = new System.Collections.Generic.List<string>();
            if (shakeScale < 0f || shakeScale > 1f) e.Add("shakeScale must be within 0..1");
            if (maxOffset < 0f) e.Add("maxOffset must be >= 0");
            if (decay <= 0f) e.Add("decay must be > 0");
            if (freqX <= 0f || freqY <= 0f) e.Add("freqX and freqY must be > 0");
            return e;
        }
    }

    /// <summary>The camera offset of the shake and the dash nudge (pure logic, no scene access).</summary>
    public static class CameraShake
    {
        /// <summary>Amplitude (m) of a shake of strength <paramref name="strength"/> <paramref name="elapsed"/> seconds
        /// after it started: scaled and dying out; 0 when the Options camera shake is off.</summary>
        public static float Amplitude(CameraShakeConfig cfg, float strength, float elapsed, bool enabled)
        {
            if (!enabled || cfg == null || strength <= 0f) return 0f;
            return strength * cfg.shakeScale * Mathf.Exp(-Mathf.Max(0f, elapsed) * cfg.decay);
        }

        /// <summary>Strength of the running shake after a new one of <paramref name="added"/> starts (its clock goes back
        /// to 0): the stronger of the new one and what is left of the old one. Shakes never add up, and a big shake long
        /// over does not linger: before this, the old peak was kept, so after a boss slam every footstep shook as hard.</summary>
        public static float Combine(CameraShakeConfig cfg, float current, float elapsed, float added)
        {
            float left = current > 0f && cfg != null ? current * Mathf.Exp(-Mathf.Max(0f, elapsed) * cfg.decay) : 0f;
            return Mathf.Max(left, Mathf.Max(0f, added));
        }

        /// <summary>World offset added to the camera's follow point this frame: the shake (oscillating in the camera's
        /// own plane, <paramref name="cameraRotation"/>) plus the dash's world-space <paramref name="nudge"/>, both
        /// scaled by <c>shakeScale</c>, the sum clamped to <c>maxOffset</c>. Zero when the shake option is off.</summary>
        public static Vector3 Offset(CameraShakeConfig cfg, float strength, float elapsed, Vector3 nudge, Quaternion cameraRotation, bool enabled)
        {
            if (!enabled || cfg == null) return Vector3.zero;
            float a = Amplitude(cfg, strength, elapsed, true);
            var local = new Vector3(Mathf.Sin(elapsed * cfg.freqX), Mathf.Sin(elapsed * cfg.freqY + 1f), 0f) * a;
            return Clamp(nudge * cfg.shakeScale + cameraRotation * local, cfg.maxOffset);
        }

        /// <summary>Shortens <paramref name="offset"/> to at most <paramref name="max"/> metres (direction kept).</summary>
        public static Vector3 Clamp(Vector3 offset, float max) => Vector3.ClampMagnitude(offset, Mathf.Max(0f, max));
    }
}
