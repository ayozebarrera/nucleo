using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>
    /// The golem curled into a stone, shared by everything that curls him: the rest at an altar, the scene holds, the
    /// stomp's tuck, the death collapse and the respawn. <see cref="Apply"/> blends any pose towards the one curled pose
    /// (golem-anim.json <c>curl</c>); <see cref="Uncurler"/> is the one unfolding motion out of it (the stone opens, a
    /// hand pushes off the ground, he rises with a breath and shakes himself off). Batch 3 polishes the rest with these
    /// same pieces (going in, the resting loop, coming out): production/qa/evidence/golem-anim/plan.md.
    /// </summary>
    public static class GolemCurl
    {
        /// <summary>Curls <paramref name="p"/> into the stone by <paramref name="k"/> (0 = as given, 1 = fully curled).
        /// The curled pose is absolute: knees in, arms wrapped, head down, untwisted.</summary>
        public static void Apply(ref StoneGiant.GiantPose p, float k, CurlTuning t)
        {
            if (k <= 0f) return;
            t ??= new CurlTuning();
            p.lean = Mathf.Lerp(p.lean, t.lean, k); p.crouch = Mathf.Lerp(p.crouch, t.crouch, k); p.legSwing = Mathf.Lerp(p.legSwing, 0f, k);
            p.frontHand = Vector2.Lerp(p.frontHand, t.frontHand, k);
            p.backHand = Vector2.Lerp(p.backHand, t.backHand, k);
            p.headPitch = Mathf.Lerp(p.headPitch, t.headPitch, k); p.twist = Mathf.Lerp(p.twist, 0f, k); p.hipX = Mathf.Lerp(p.hipX, 0f, k);
        }

        /// <summary>
        /// The unfolding out of the stone: drives the curl amount from 1 to 0 over <see cref="CurlTuning.open"/> and plays
        /// the uncurl clip on top (kneel, rise, shake off). Moving hurries it (<see cref="CurlTuning.fast"/>), so control
        /// never waits on it. Also gives the core's light coming back.
        /// </summary>
        public sealed class Uncurler
        {
            readonly GolemAnimConfig c;
            readonly PoseData clipPose = new();
            float t = -1f;

            /// <summary>An unfolding over <paramref name="config"/>'s curl block.</summary>
            public Uncurler(GolemAnimConfig config) => c = config ?? new GolemAnimConfig();
            /// <summary>Playing.</summary>
            public bool Playing => t >= 0f;
            /// <summary>Curl amount this frame (1 = still a stone).</summary>
            public float Curl { get; private set; }
            /// <summary>Core light factor (cold stone 0.15, a flare, back to 1).</summary>
            public float Core { get; private set; } = 1f;
            /// <summary>Starts curled.</summary>
            public void Start(float coreFrom = 0.15f) { t = 0f; Curl = 1f; Core = core0 = coreFrom; }
            float core0 = 0.15f;
            /// <summary>Stops at once (a teleport, a death).</summary>
            public void Stop() { t = -1f; Curl = 0f; Core = 1f; }

            /// <summary>Advances and adds the uncurl clip to <paramref name="p"/>; read <see cref="Curl"/> after.</summary>
            public void Step(float dt, bool moving, ref StoneGiant.GiantPose p)
            {
                if (t < 0f) { Curl = 0f; Core = 1f; return; }
                var T = c.curl;
                t += dt * (moving ? T.fast : 1f);
                var clip = c.Clip(T.uncurl);
                float len = clip != null ? clip.Length : T.open;
                if (clip != null) { GolemCombat.SampleClip(c, clip, Mathf.Min(t, len), clipPose); clipPose.AddTo(ref p, 1f); }
                Curl = 1f - Mathf.SmoothStep(0f, 1f, t / T.open);
                float u = Mathf.Clamp01(t / T.open);
                Core = u < 0.7f ? Mathf.Lerp(core0, 1.5f, u / 0.7f) : Mathf.Lerp(1.5f, 1f, Mathf.Clamp01((t - 0.7f * T.open) / 0.3f));
                if (t >= Mathf.Max(len, T.open + 0.3f)) Stop();
            }
        }
    }
}
