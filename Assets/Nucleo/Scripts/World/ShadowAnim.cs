using System.Collections.Generic;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// La Sombra's key-posed animation (roadmap 0ai): named key poses and clips in Resources/sombra-anim.json, in the
    /// playable golem's own format (<see cref="GolemAnimConfig"/>: offsets on the standing pose with the torso twist,
    /// head, shoulders, feet and toes), falling back to the golem's poses (golem-anim.json) for a name it does not
    /// define. Every attack is anticipation, action and follow-through keyed onto the brain's own clocks, so gameplay
    /// timings never move. Pure data and maths: no scene access (EditMode tests).
    /// </summary>
    public sealed class ShadowAnim
    {
        readonly GolemAnimConfig own, golem;
        readonly PoseData scratch = new();

        /// <summary>The Sombra's data with the golem's as fallback (either may be null: no poses).</summary>
        public ShadowAnim(GolemAnimConfig sombra, GolemAnimConfig golemFallback)
        {
            own = sombra ?? GolemAnimConfig.FromJson(null);
            golem = golemFallback ?? GolemAnimConfig.FromJson(null);
        }

        /// <summary>Loads Resources/sombra-anim.json and Resources/golem-anim.json.</summary>
        public static ShadowAnim Load() => new(
            GolemAnimConfig.FromJson(Resources.Load<TextAsset>("sombra-anim")?.text),
            GolemAnimConfig.FromJson(Resources.Load<TextAsset>("golem-anim")?.text));

        /// <summary>True if <paramref name="name"/> is a pose of the Sombra or of the golem.</summary>
        public bool HasPose(string name) => own.HasPose(name) || golem.HasPose(name);

        /// <summary>The pose <paramref name="name"/> (the Sombra's first, then the golem's; the rest when unknown).</summary>
        public PoseData Pose(string name) => own.HasPose(name) ? own.Pose(name) : golem.Pose(name);

        /// <summary>The clip <paramref name="name"/> of the Sombra, or null.</summary>
        public AnimClip Clip(string name) => own.Clip(name);

        /// <summary>All the Sombra's clips (tests).</summary>
        public IReadOnlyList<AnimClip> Clips => own.clips;

        /// <summary>Adds pose <paramref name="name"/> times <paramref name="w"/>.</summary>
        public void Add(ref StoneGiant.GiantPose p, string name, float w = 1f) => Pose(name).AddTo(ref p, w);

        /// <summary>Adds clip <paramref name="clip"/> sampled at <paramref name="t"/> (its own clock) times
        /// <paramref name="w"/>. An unknown clip adds nothing.</summary>
        public void Play(ref StoneGiant.GiantPose p, string clip, float t, float w = 1f)
        {
            var k = Clip(clip);
            if (k == null || k.keys.Length == 0) return;
            Sample(k, t, scratch);
            scratch.AddTo(ref p, w);
        }

        /// <summary>Samples <paramref name="k"/> at <paramref name="t"/> into <paramref name="into"/> (clamped to its
        /// first and last key; each key eased in from the one before it).</summary>
        public void Sample(AnimClip k, float t, PoseData into)
        {
            var keys = k.keys;
            if (keys.Length == 1 || t <= keys[0].t) { PoseData.Lerp(Pose(keys[0].pose), Pose(keys[0].pose), 0f, into); return; }
            int i = 1;
            while (i < keys.Length - 1 && t > keys[i].t) i++;
            var a = keys[i - 1]; var b = keys[i];
            float u = Ease.Apply(b.ease, (t - a.t) / Mathf.Max(1e-4f, b.t - a.t));
            PoseData.Lerp(Pose(a.pose), Pose(b.pose), u, into);
        }

        /// <summary>Problems in the data: clips with fewer than two keys, keys out of order, unknown poses or eases.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            foreach (var c in own.clips)
            {
                if (c.keys.Length < 2) e.Add($"clip {c.name}: needs two keys");
                for (int i = 0; i < c.keys.Length; i++)
                {
                    var key = c.keys[i];
                    if (!string.IsNullOrEmpty(key.pose) && !HasPose(key.pose)) e.Add($"clip {c.name}: unknown pose {key.pose}");
                    if (i > 0 && key.t <= c.keys[i - 1].t) e.Add($"clip {c.name}: key {i} not after the previous one");
                    if (!Ease.Known(key.ease)) e.Add($"clip {c.name}: unknown ease {key.ease}");
                }
            }
            return e;
        }

        /// <summary>A short 0..1..0 envelope: rises over <paramref name="rise"/> seconds, falls over the rest of
        /// <paramref name="length"/> (a flinch, a hit's shudder). Zero outside [0, length].</summary>
        public static float Pulse(float t, float rise, float length)
        {
            if (t < 0f || t >= length) return 0f;
            if (t < rise) return Ease.Apply("out", t / Mathf.Max(1e-4f, rise));
            return 1f - Ease.Apply("inOut", (t - rise) / Mathf.Max(1e-4f, length - rise));
        }
    }
}
