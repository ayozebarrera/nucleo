using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One moment of the root trip: how deep the golem is in the rock (0 standing on the altar .. 1 under it,
    /// hidden), how far the healthy roots have grown round it (0 in the cracks .. 1 fully out) and the black fade (0..1).</summary>
    public readonly struct RootPose
    {
        /// <summary>Golem depth, 0..1 of its sink depth.</summary>
        public readonly float depth;
        /// <summary>Roots grown, 0..1.</summary>
        public readonly float reach;
        /// <summary>Black over the screen, 0..1.</summary>
        public readonly float fade;

        /// <summary>Builds a pose.</summary>
        public RootPose(float depth, float reach, float fade) { this.depth = depth; this.reach = reach; this.fade = fade; }
    }

    /// <summary>
    /// The timing of the root trip (design/sistemas/red-raices.md): pure curves of time so the game only poses what they
    /// say. Sinking: the roots grow out of the cracks round the curled golem, it sinks into the rock, the roots follow it
    /// down and the screen goes black, the fade starting at 80 % of the sink. Emerging: the fade clears while the roots
    /// grow out of the destination altar, the golem rises out of the rock and the roots go back into the cracks.
    /// </summary>
    public static class RootTravelAnim
    {
        /// <summary>Fraction of the sink at which the fade to black starts.</summary>
        public const float FadeStart = 0.8f;

        static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
        static float Span(float u, float a, float b) => Ease((u - a) / (b - a));

        /// <summary>Length of the sink, fade included (s).</summary>
        public static float SinkLength(RootNetworkDef d) =>
            Mathf.Max(Sink(d), Sink(d) * FadeStart + Fade(d?.fadeOut ?? 0f));

        /// <summary>The sink at <paramref name="t"/> s.</summary>
        public static RootPose SinkAt(RootNetworkDef d, float t)
        {
            float u = t / Sink(d);
            float reach = Span(u, 0f, 0.35f) * (1f - Span(u, 0.7f, 1f));
            float depth = Span(u, 0.25f, 0.9f);
            float fade = Mathf.Clamp01((t - Sink(d) * FadeStart) / Fade(d?.fadeOut ?? 0f));
            return new RootPose(depth, reach, fade);
        }

        /// <summary>Length of the rise, fade included (s).</summary>
        public static float EmergeLength(RootNetworkDef d) => Mathf.Max(Emerge(d), Fade(d?.fadeIn ?? 0f));

        /// <summary>The rise at <paramref name="t"/> s (the golem already at the destination altar, under the rock).</summary>
        public static RootPose EmergeAt(RootNetworkDef d, float t)
        {
            float u = t / Emerge(d);
            float reach = Span(u, 0.05f, 0.4f) * (1f - Span(u, 0.75f, 1f));
            float depth = 1f - Span(u, 0.3f, 0.85f);
            float fade = 1f - Mathf.Clamp01(t / Fade(d?.fadeIn ?? 0f));
            return new RootPose(depth, reach, fade);
        }

        static float Sink(RootNetworkDef d) => Mathf.Max(0.05f, d?.sinkSeconds ?? 0f);
        static float Emerge(RootNetworkDef d) => Mathf.Max(0.05f, d?.emergeSeconds ?? 0f);
        static float Fade(float s) => Mathf.Max(0.05f, s);
    }
}
