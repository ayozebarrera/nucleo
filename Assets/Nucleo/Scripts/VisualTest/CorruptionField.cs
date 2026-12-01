using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// A grey corruption zone (ellipsoid) and the purification wave that sweeps it from a strike point.
    /// Pushes the shader globals read by NucleoCommon.hlsl and shrinks the corruption crystals as the wave reaches them.
    /// Also owns the wind globals, since corruption stills the wind.
    /// </summary>
    public sealed class CorruptionField : MonoBehaviour
    {
        /// <summary>Zone centre (world).</summary>
        public Vector3 Center = new(7.5f, 0f, 2f);
        /// <summary>Zone radius after axis scaling.</summary>
        public float Radius = 10.8f;
        /// <summary>Per-axis scale applied before measuring distance (smaller = zone stretches further on that axis).</summary>
        public Vector3 AxisScale = new(1f, 0.7f, 0.6f);
        /// <summary>Width of the soft (dithered) border.</summary>
        public float EdgeSoftness = 1.4f;
        /// <summary>Wave radius reached asymptotically.</summary>
        public float WaveMaxRadius = 32f;
        /// <summary>Time constant of the wave's ease-out (s).</summary>
        public float WaveTau = 2.8f;
        /// <summary>Width of the bright rim on the wave front.</summary>
        public float RimWidth = 0.9f;
        /// <summary>Strength of the rim.</summary>
        public float RimStrength = 0.75f;
        /// <summary>Wind: strength, speed, spatial frequency, gust.</summary>
        public Vector4 Wind = new(0.9f, 2.2f, 0.35f, 0.6f);

        readonly List<(Transform t, Vector3 scale)> crystals = new();
        Vector3 strike;
        float strikeTime = -1f;

        /// <summary>Current wave radius (0 before the strike).</summary>
        public float WaveRadius { get; private set; }

        /// <summary>Registers a crystal that dissolves when the wave passes.</summary>
        public void AddCrystal(Transform t) => crystals.Add((t, t.localScale));

        /// <summary>Starts the purification wave from <paramref name="point"/> at timeline time <paramref name="time"/>.</summary>
        public void Strike(Vector3 point, float time) { strike = point; strikeTime = time; }

        /// <summary>Back to fully corrupted.</summary>
        public void ResetField() { strikeTime = -1f; WaveRadius = 0f; Apply(0f); }

        /// <summary>Updates globals and crystals for timeline time <paramref name="time"/>.</summary>
        public void Apply(float time)
        {
            bool active = strikeTime >= 0f && time >= strikeTime;
            WaveRadius = active ? WaveMaxRadius * (1f - Mathf.Exp(-(time - strikeTime) / WaveTau)) : 0f;
            Shader.SetGlobalVector("_NucleoCorruptCenter", new Vector4(Center.x, Center.y, Center.z, Radius));
            Shader.SetGlobalVector("_NucleoCorruptShape", new Vector4(AxisScale.x, AxisScale.y, AxisScale.z, EdgeSoftness));
            Shader.SetGlobalVector("_NucleoPurify", new Vector4(strike.x, strike.y, strike.z, WaveRadius));
            float rim = active ? RimStrength * Mathf.Clamp01(1.2f - (time - strikeTime) / 6f) : 0f;
            Shader.SetGlobalVector("_NucleoPurifyParams", new Vector4(RimWidth, rim, active ? 1 : 0, 0));
            Shader.SetGlobalVector("_NucleoWind", Wind);

            foreach (var (t, scale) in crystals)
            {
                if (t == null) continue;
                float d = Vector3.Distance(t.position, strike);
                // Shrinks over ~1 m of wave travel after the front passes the crystal's base.
                float k = active ? Mathf.Clamp01((WaveRadius - d) / 1.2f) : 0f;
                t.localScale = scale * (1f - k * k);
                t.gameObject.SetActive(k < 0.999f);
            }
        }
    }
}
