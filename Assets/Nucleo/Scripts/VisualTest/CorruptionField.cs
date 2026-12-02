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
        /// <summary>Width of the crisp bright front of the wave (world; ~2 low-res pixels).</summary>
        public float RimWidth = 0.09f;
        /// <summary>Length of the short dithered fade trailing behind the front (world).</summary>
        public float RimTrail = 0.5f;
        /// <summary>Strength of the rim.</summary>
        public float RimStrength = 1f;
        /// <summary>Wind: strength, speed, spatial frequency, gust.</summary>
        public Vector4 Wind = new(0.9f, 2.2f, 0.35f, 0.6f);

        readonly List<(Transform t, Vector3 scale)> crystals = new();
        readonly List<(Vector3 point, float time, float maxRadius)> strikes = new();
        readonly Vector4[] strikeData = new Vector4[8];

        /// <summary>Current wave radius (0 before the strike).</summary>
        public float WaveRadius { get; private set; }

        /// <summary>Registers a crystal that dissolves when the wave passes.</summary>
        public void AddCrystal(Transform t) => crystals.Add((t, t.localScale));

        /// <summary>Starts a purification wave from <paramref name="point"/> at timeline time <paramref name="time"/>;
        /// it eases out towards <paramref name="maxRadius"/> (default <see cref="WaveMaxRadius"/>). Waves add up (max 8).</summary>
        public void Strike(Vector3 point, float time, float maxRadius = -1f)
        {
            if (strikes.Count == strikeData.Length) strikes.RemoveAt(0);
            strikes.Add((point, time, maxRadius > 0f ? maxRadius : WaveMaxRadius));
        }

        /// <summary>Back to fully corrupted.</summary>
        public void ResetField() { strikes.Clear(); WaveRadius = 0f; Apply(0f); }

        /// <summary>True when <paramref name="p"/> lies inside any wave's final radius (what a blocker checks).</summary>
        public bool WillBePurified(Vector3 p, out float delay)
        {
            delay = 0f;
            foreach (var (point, time, maxR) in strikes)
            {
                float d = Vector3.Distance(p, point);
                if (d < maxR * 0.97f) { delay = -WaveTau * Mathf.Log(1f - d / maxR); return true; }
            }
            return false;
        }

        /// <summary>Updates globals and crystals for timeline time <paramref name="time"/>.</summary>
        public void Apply(float time)
        {
            int n = 0; float latestStart = -1f; Vector3 latest = default; float latestR = 0f;
            foreach (var (point, t0, maxR) in strikes)
            {
                if (time < t0) continue;
                float r = maxR * (1f - Mathf.Exp(-(time - t0) / WaveTau));
                strikeData[n++] = new Vector4(point.x, point.y, point.z, r);
                if (t0 >= latestStart) { latestStart = t0; latest = point; latestR = r; }
            }
            bool active = n > 0;
            WaveRadius = latestR;
            Shader.SetGlobalVector("_NucleoCorruptCenter", new Vector4(Center.x, Center.y, Center.z, Radius));
            Shader.SetGlobalVector("_NucleoCorruptShape", new Vector4(AxisScale.x, AxisScale.y, AxisScale.z, EdgeSoftness));
            Shader.SetGlobalVector("_NucleoPurify", new Vector4(latest.x, latest.y, latest.z, latestR));
            Shader.SetGlobalVectorArray("_NucleoPurifyAll", strikeData);
            Shader.SetGlobalFloat("_NucleoPurifyCount", n);
            // The ring stays at full strength while it travels and fades out over the last quarter of its radius
            // (1 - r/maxR = exp(-t/tau), so this is time-based too and follows WaveTau).
            float rim = active && latestR > 0f ? RimStrength * Mathf.Clamp01(4f * Mathf.Exp(-(time - latestStart) / Mathf.Max(0.01f, WaveTau))) : 0f;
            Shader.SetGlobalVector("_NucleoPurifyParams", new Vector4(RimWidth, rim, active ? 1 : 0, RimTrail));
            Shader.SetGlobalVector("_NucleoWind", Wind);

            foreach (var (t, scale) in crystals)
            {
                if (t == null) continue;
                // Shrinks over ~1 m of wave travel after any front passes the crystal's base.
                float k = 0f;
                for (int i = 0; i < n; i++)
                    k = Mathf.Max(k, Mathf.Clamp01((strikeData[i].w - Vector3.Distance(t.position, strikeData[i])) / 1.2f));
                t.localScale = scale * (1f - k * k);
                t.gameObject.SetActive(k < 0.999f);
            }
        }
    }
}
