using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>How a biome's iridescent crystals live (biome json "crystalLife"; design/arte/luz-zonas.md "Cristales
    /// que vibran"). Drawn in the shaders (NucleoCommon.hlsl Crystal*: NucleoToon's _Iris crystals, NucleoLight's halos
    /// and crystal shafts with _CrystalPulse 1), from the globals pushed here; nothing moves a transform. Every value
    /// 0 = that part off; all 0 (or no block) = still crystals. Stepped throughout: never a smooth fade.</summary>
    [Serializable]
    public sealed class CrystalLifeDef
    {
        /// <summary>Glow pulse of a cluster, its halo and its shaft: +- this share (0.2 = +-20 %) in <see cref="pulseLevels"/>
        /// flat levels each way, on a period drawn per cluster between <see cref="periodMin"/> and <see cref="periodMax"/> (s).</summary>
        public float pulse, periodMin = 3f, periodMax = 6f, pulseLevels = 2f;
        /// <summary>Edge shimmer: every <see cref="shimmerStep"/> seconds the pink-cyan-mint edge ramp slides one whole hue
        /// step, back and forth up to <see cref="shimmerSteps"/> steps (per cluster, out of step).</summary>
        public float shimmerStep, shimmerSteps = 1f;
        /// <summary>Glint: a hard bright band (<see cref="glintBand"/> m, 1-2 low-res px) running up one family of a
        /// cluster's edges at <see cref="glintSpeed"/> m/s over <see cref="glintTravel"/> m, every
        /// <see cref="glintEveryMin"/>-<see cref="glintEveryMax"/> s per cluster. <see cref="glint"/>: its strength.</summary>
        public float glint, glintEveryMin = 4f, glintEveryMax = 8f, glintSpeed = 5f, glintBand = 0.08f, glintTravel = 3f;
        /// <summary>Hum: the edges' light flickers +- this share, stepped, <see cref="humRate"/> times a second.</summary>
        public float hum, humRate = 9f;
        /// <summary>Share of its cluster's pulse a crystal's shaft follows (0 = its own ShaftLife breath only).</summary>
        public float rayFollow;

        /// <summary>True when any part is on.</summary>
        public bool Any => pulse > 0f || shimmerStep > 0f || glint > 0f || hum > 0f;
    }

    /// <summary>Pushes a biome's <see cref="CrystalLifeDef"/> to the shaders' globals.</summary>
    public static class CrystalLife
    {
        /// <summary>Pushes <paramref name="d"/>; null, all zero or <paramref name="reduceMotion"/> (the player asked for
        /// less motion: the camera shake option off) draw the crystals still.</summary>
        public static void Push(CrystalLifeDef d, bool reduceMotion)
        {
            bool alive = d != null && d.Any && !reduceMotion;
            if (!alive) { Shader.SetGlobalVector("_NucleoCrystalLife", Vector4.zero); return; }
            Shader.SetGlobalVector("_NucleoCrystalLife", new Vector4(Mathf.Clamp01(d.pulse), Mathf.Max(0.5f, Mathf.Min(d.periodMin, d.periodMax)),
                Mathf.Max(0.5f, Mathf.Max(d.periodMin, d.periodMax)), 1f));
            Shader.SetGlobalVector("_NucleoCrystalGlint", new Vector4(Mathf.Max(0f, d.glint), Mathf.Max(0.5f, Mathf.Min(d.glintEveryMin, d.glintEveryMax)),
                Mathf.Max(0.5f, Mathf.Max(d.glintEveryMin, d.glintEveryMax)), Mathf.Max(0.5f, d.glintSpeed)));
            Shader.SetGlobalVector("_NucleoCrystalHue", new Vector4(Mathf.Max(0f, d.shimmerStep), Mathf.Max(0f, d.shimmerSteps), Mathf.Max(1f, d.pulseLevels), Mathf.Clamp01(d.rayFollow)));
            Shader.SetGlobalVector("_NucleoCrystalHum", new Vector4(Mathf.Clamp01(d.hum), Mathf.Max(1f, d.humRate), Mathf.Max(0.02f, d.glintBand), Mathf.Max(0.3f, d.glintTravel)));
        }
    }
}
