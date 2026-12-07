using System;
using System.Collections.Generic;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// One pose of the Guardiana (B10): body, neck, head, antlers and the four hooves. Hooves are targets in her model
    /// space (facing +x, feet at y 0) as offsets from where each hoof stands at rest: x forward, y lift above the
    /// ground; the legs reach them by two-bone IK (<see cref="DoeAnim.LegIK"/>), so a hoof on the ground stays planted
    /// while the body moves over it. Angles in degrees, distances in metres. Legs: 0 front-near, 1 front-far,
    /// 2 back-near, 3 back-far.
    /// </summary>
    [Serializable]
    public struct DoePose
    {
        /// <summary>Body height offset (negative: crouched), body pitch (positive: chest up), body shift forward.</summary>
        public float rise, pitch, bodyX;
        /// <summary>Neck and head angles over their rest angles (positive: up / back), antler tilt (positive: back),
        /// antler shake (0..1).</summary>
        public float neck, head, antler, shake;
        /// <summary>Hoof offsets (x forward, y lift) of legs 0..3.</summary>
        public float f0x, f0y, f1x, f1y, f2x, f2y, f3x, f3y;

        /// <summary>Hoof offset of leg <paramref name="i"/> (0..3).</summary>
        public Vector2 Foot(int i) => i switch { 0 => new(f0x, f0y), 1 => new(f1x, f1y), 2 => new(f2x, f2y), _ => new(f3x, f3y) };

        /// <summary>Sets the hoof offset of leg <paramref name="i"/>.</summary>
        public void SetFoot(int i, Vector2 v)
        {
            switch (i) { case 0: f0x = v.x; f0y = v.y; break; case 1: f1x = v.x; f1y = v.y; break; case 2: f2x = v.x; f2y = v.y; break; default: f3x = v.x; f3y = v.y; break; }
        }

        /// <summary>a + (b - a) * k for every field.</summary>
        public static DoePose Lerp(in DoePose a, in DoePose b, float k) => Add(a, Sub(b, a), k);

        /// <summary>a + b * w for every field (additive layers: a flinch, a landing).</summary>
        public static DoePose Add(in DoePose a, in DoePose b, float w) => new()
        {
            rise = a.rise + b.rise * w, pitch = a.pitch + b.pitch * w, bodyX = a.bodyX + b.bodyX * w,
            neck = a.neck + b.neck * w, head = a.head + b.head * w, antler = a.antler + b.antler * w, shake = a.shake + b.shake * w,
            f0x = a.f0x + b.f0x * w, f0y = a.f0y + b.f0y * w, f1x = a.f1x + b.f1x * w, f1y = a.f1y + b.f1y * w,
            f2x = a.f2x + b.f2x * w, f2y = a.f2y + b.f2y * w, f3x = a.f3x + b.f3x * w, f3y = a.f3y + b.f3y * w,
        };

        static DoePose Sub(in DoePose a, in DoePose b) => Add(a, b, -1f);
    }

    /// <summary>A named key pose in Resources/guardiana-anim.json.</summary>
    [Serializable]
    public sealed class DoeKeyPose
    {
        public string name = "";
        public DoePose pose;
    }

    /// <summary>Resources/guardiana-anim.json: the Guardiana's key poses and clips (roadmap 0ad).</summary>
    [Serializable]
    public sealed class DoeAnimConfig
    {
        public DoeKeyPose[] poses = Array.Empty<DoeKeyPose>();
        public AnimClip[] clips = Array.Empty<AnimClip>();

        /// <summary>Parses the JSON (null or empty: no poses, no clips).</summary>
        public static DoeAnimConfig FromJson(string json)
        {
            var c = new DoeAnimConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>
    /// The Guardiana's key-posed animation (roadmap 0ad): named poses and clips keyed on the brain's own clocks
    /// (anticipation, action, follow-through), a trot and a gallop with hooves planted on the ground, and the two-bone
    /// leg IK. Pure data and maths: no scene access (EditMode tests, DoeAnimTests).
    /// </summary>
    public sealed class DoeAnim
    {
        readonly Dictionary<string, DoePose> poses = new();
        readonly Dictionary<string, AnimClip> clips = new();
        readonly DoeAnimConfig data;

        /// <summary>Thigh and shin lengths (m, hip to knee, knee to hoof bone).</summary>
        public const float Thigh = 0.9f, Shin = 0.85f;

        /// <summary>Wraps <paramref name="cfg"/> (null: empty).</summary>
        public DoeAnim(DoeAnimConfig cfg)
        {
            data = cfg ?? new DoeAnimConfig();
            foreach (var p in data.poses) if (p != null && !string.IsNullOrEmpty(p.name)) poses[p.name] = p.pose;
            foreach (var c in data.clips) if (c != null && !string.IsNullOrEmpty(c.name)) clips[c.name] = c;
        }

        /// <summary>Loads Resources/guardiana-anim.json.</summary>
        public static DoeAnim Load() => new(DoeAnimConfig.FromJson(Resources.Load<TextAsset>("guardiana-anim")?.text));

        /// <summary>True if the pose exists.</summary>
        public bool HasPose(string name) => name != null && poses.ContainsKey(name);

        /// <summary>The pose <paramref name="name"/> (all zero, the rest stance, when unknown).</summary>
        public DoePose Pose(string name) => name != null && poses.TryGetValue(name, out var p) ? p : default;

        /// <summary>The clip <paramref name="name"/>, or null.</summary>
        public AnimClip Clip(string name) => name != null && clips.TryGetValue(name, out var c) ? c : null;

        /// <summary>All clips (tests).</summary>
        public IReadOnlyList<AnimClip> Clips => data.clips;

        /// <summary>Clip <paramref name="clip"/> at <paramref name="t"/> (clamped to its first and last key; each key
        /// eased in from the one before it). Unknown clip: the rest stance.</summary>
        public DoePose Sample(string clip, float t)
        {
            var k = Clip(clip);
            if (k == null || k.keys.Length == 0) return default;
            var keys = k.keys;
            if (keys.Length == 1 || t <= keys[0].t) return Pose(keys[0].pose);
            int i = 1;
            while (i < keys.Length - 1 && t > keys[i].t) i++;
            var a = keys[i - 1]; var b = keys[i];
            float u = Ease.Apply(b.ease, (t - a.t) / Mathf.Max(1e-4f, b.t - a.t));
            return DoePose.Lerp(Pose(a.pose), Pose(b.pose), u);
        }

        /// <summary>Problems in the data: clips with fewer than two keys, keys out of order, unknown poses or eases.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            foreach (var c in data.clips)
            {
                if (c.keys.Length < 2) e.Add($"clip {c.name}: needs two keys");
                for (int i = 0; i < c.keys.Length; i++)
                {
                    var key = c.keys[i];
                    if (!HasPose(key.pose)) e.Add($"clip {c.name}: unknown pose {key.pose}");
                    if (i > 0 && key.t <= c.keys[i - 1].t) e.Add($"clip {c.name}: key {i} not after the previous one");
                    if (!Ease.Known(key.ease)) e.Add($"clip {c.name}: unknown ease {key.ease}");
                }
            }
            return e;
        }

        /// <summary>
        /// A hoof in a gait cycle, relative to its rest spot under the body: in stance (the first <paramref name="duty"/>
        /// of the cycle) it slides back by exactly the distance the body covers, so on the ground it stays put; in swing it
        /// lifts in an arc and reaches forward to its next footfall. <paramref name="phase"/> in cycles, advanced by
        /// distance / <paramref name="stride"/>.
        /// </summary>
        public static Vector2 GaitFoot(float phase, float duty, float stride, float lift)
        {
            float c = phase - Mathf.Floor(phase);
            duty = Mathf.Clamp(duty, 0.05f, 0.95f);
            float reach = duty * stride * 0.5f;
            if (c < duty) return new Vector2(reach - 2f * reach * (c / duty), 0f);
            float u = (c - duty) / (1f - duty);
            float s = u * u * (3f - 2f * u);
            return new Vector2(-reach + 2f * reach * s, lift * Mathf.Sin(u * Mathf.PI));
        }

        /// <summary>
        /// Two-bone leg IK in model space: angles (degrees, 0 = straight down, positive = swung forward) of the thigh and
        /// of the shin relative to it, so the hoof bone reaches <paramref name="foot"/> from <paramref name="hip"/>.
        /// <paramref name="jointForward"/>: the knee points forward (front legs) or back (the hind hock). Out of reach:
        /// the leg straightens towards it.
        /// </summary>
        public static void LegIK(Vector2 hip, Vector2 foot, bool jointForward, out float thighDeg, out float kneeDeg)
        {
            var d = foot - hip;
            float len = Mathf.Clamp(d.magnitude, 0.1f, Thigh + Shin - 1e-3f);
            float phi = Mathf.Atan2(d.x, -d.y);
            float a = Mathf.Acos(Mathf.Clamp((Thigh * Thigh + len * len - Shin * Shin) / (2f * Thigh * len), -1f, 1f));
            float bend = Mathf.PI - Mathf.Acos(Mathf.Clamp((Thigh * Thigh + Shin * Shin - len * len) / (2f * Thigh * Shin), -1f, 1f));
            thighDeg = (jointForward ? phi + a : phi - a) * Mathf.Rad2Deg;
            kneeDeg = (jointForward ? -bend : bend) * Mathf.Rad2Deg;
        }

        /// <summary>Where the hoof bone ends for the given angles (forward kinematics of <see cref="LegIK"/>).</summary>
        public static Vector2 LegFK(Vector2 hip, float thighDeg, float kneeDeg)
        {
            float a = thighDeg * Mathf.Deg2Rad, b = (thighDeg + kneeDeg) * Mathf.Deg2Rad;
            return hip + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Thigh + new Vector2(Mathf.Sin(b), -Mathf.Cos(b)) * Shin;
        }

        /// <summary>A short 0..1..0 envelope: rises over <paramref name="rise"/> s, falls over the rest of
        /// <paramref name="length"/> (a flinch, a landing). Zero outside [0, length].</summary>
        public static float Pulse(float t, float rise, float length) => ShadowAnim.Pulse(t, rise, length);
    }

    /// <summary>A damped spring on one value (secondary motion: the head and the antlers follow through and settle).</summary>
    public struct Spring1
    {
        /// <summary>Value and velocity.</summary>
        public float x, v;

        /// <summary>Steps toward <paramref name="target"/> at <paramref name="hz"/> with damping ratio
        /// <paramref name="zeta"/> (below 1 overshoots). Semi-implicit Euler, sub-stepped for stability.</summary>
        public float Step(float target, float hz, float zeta, float dt)
        {
            float w = 2f * Mathf.PI * hz;
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f));
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                v += (w * w * (target - x) - 2f * zeta * w * v) * h;
                x += v * h;
            }
            return x;
        }
    }
}
