using System;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// One key pose of Orin (Resources/orin-anim.json), added over his built-in posture (standing, seated, crouched): body
    /// lean (positive: back), hip height (m), the camera-side ("near") and far arm (upper arm swing and elbow bend, degrees;
    /// 84 up is the arm straight forward), head pitch (positive: up) and yaw, the body's turn away from his facing (degrees;
    /// -122 shows his back) and the eyes (0 open .. 1 closed).
    /// </summary>
    [Serializable]
    public sealed class OrinPose
    {
        public float lean, hip, nearUp, nearElbow, farUp, farElbow, headPitch, headYaw, yaw, eyes;

        /// <summary>a + (b - a) * k into <paramref name="into"/>.</summary>
        public static void Lerp(OrinPose a, OrinPose b, float k, OrinPose into)
        {
            into.lean = Mathf.LerpUnclamped(a.lean, b.lean, k); into.hip = Mathf.LerpUnclamped(a.hip, b.hip, k);
            into.nearUp = Mathf.LerpUnclamped(a.nearUp, b.nearUp, k); into.nearElbow = Mathf.LerpUnclamped(a.nearElbow, b.nearElbow, k);
            into.farUp = Mathf.LerpUnclamped(a.farUp, b.farUp, k); into.farElbow = Mathf.LerpUnclamped(a.farElbow, b.farElbow, k);
            into.headPitch = Mathf.LerpUnclamped(a.headPitch, b.headPitch, k); into.headYaw = Mathf.LerpUnclamped(a.headYaw, b.headYaw, k);
            into.yaw = Mathf.LerpUnclamped(a.yaw, b.yaw, k); into.eyes = Mathf.LerpUnclamped(a.eyes, b.eyes, k);
        }

        /// <summary>A copy.</summary>
        public OrinPose Clone() { var p = new OrinPose(); Lerp(this, this, 0f, p); return p; }
    }

    /// <summary>A named key pose of Orin.</summary>
    [Serializable]
    public sealed class OrinKeyPose
    {
        public string name = "";
        public OrinPose pose = new();
    }

    /// <summary>Resources/orin-anim.json: Orin's key poses and clips for the ending's vignettes (final.md, 2026-12-07).
    /// Clips use the golem's format (<see cref="AnimClip"/>: keys at times, a pose name each, "@" the pose showing when the
    /// clip started, "" his own posture, with the golem's easings).</summary>
    [Serializable]
    public sealed class OrinAnimConfig
    {
        public OrinKeyPose[] poses = Array.Empty<OrinKeyPose>();
        public AnimClip[] clips = Array.Empty<AnimClip>();

        /// <summary>Parses the JSON (null or empty: nothing).</summary>
        public static OrinAnimConfig FromJson(string json)
        {
            var c = new OrinAnimConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }

        /// <summary>The pose named <paramref name="name"/> (null if none).</summary>
        public OrinPose Pose(string name)
        {
            foreach (var p in poses) if (p != null && p.name == name) return p.pose;
            return null;
        }

        /// <summary>The clip named <paramref name="name"/> (null if none).</summary>
        public AnimClip Clip(string name)
        {
            foreach (var c in clips) if (c != null && c.name == name) return c;
            return null;
        }

        /// <summary>Problems (empty when fine): clips naming poses that do not exist, keys out of order, unknown easings.</summary>
        public System.Collections.Generic.List<string> Validate()
        {
            var bad = new System.Collections.Generic.List<string>();
            foreach (var c in clips)
            {
                if (c == null || c.keys == null || c.keys.Length < 2) { bad.Add($"clip {c?.name}: needs 2 keys or more"); continue; }
                for (int i = 0; i < c.keys.Length; i++)
                {
                    var k = c.keys[i];
                    if (k.pose != "" && k.pose != "@" && Pose(k.pose) == null) bad.Add($"clip {c.name}: no pose {k.pose}");
                    if (i > 0 && k.t < c.keys[i - 1].t) bad.Add($"clip {c.name}: key {i} before the previous one");
                    if (!Ease.Known(k.ease)) bad.Add($"clip {c.name}: easing {k.ease}");
                }
            }
            return bad;
        }
    }

    /// <summary>
    /// Plays Orin's clips (pure maths, no scene: OrinAnimTests). <see cref="Play"/> starts a clip from the pose showing;
    /// held, it stays on its last key until the next clip; otherwise it ends at its last key and lets go.
    /// </summary>
    public sealed class OrinAnim
    {
        readonly OrinAnimConfig cfg;
        readonly OrinPose from = new(), a = new(), b = new();
        static readonly OrinPose Zero = new();
        AnimClip clip; float t; bool hold;

        /// <summary>The pose now (offsets over his posture).</summary>
        public OrinPose Current { get; } = new();
        /// <summary>The clip playing (null when none).</summary>
        public string Playing => clip?.name;

        /// <summary>A player over <paramref name="config"/>.</summary>
        public OrinAnim(OrinAnimConfig config) { cfg = config ?? new OrinAnimConfig(); }

        /// <summary>Starts <paramref name="name"/> from the pose showing; <paramref name="holdEnd"/> keeps its last key.
        /// False if there is no such clip.</summary>
        public bool Play(string name, bool holdEnd)
        {
            var c = cfg.Clip(name);
            if (c == null) return false;
            OrinPose.Lerp(Current, Current, 0f, from);
            clip = c; t = 0f; hold = holdEnd;
            Sample();
            return true;
        }

        /// <summary>Back to his own posture at once.</summary>
        public void Stop() { clip = null; OrinPose.Lerp(Zero, Zero, 0f, Current); }

        /// <summary>Advances <paramref name="dt"/> seconds.</summary>
        public void Step(float dt)
        {
            if (clip == null) return;
            t += Mathf.Max(0f, dt);
            if (t >= clip.Length && !hold) { var end = Key(clip.keys[clip.keys.Length - 1].pose); OrinPose.Lerp(end, end, 0f, Current); clip = null; return; }
            Sample();
        }

        OrinPose Key(string name) => name == "@" ? from : string.IsNullOrEmpty(name) ? Zero : cfg.Pose(name) ?? Zero;

        void Sample()
        {
            var keys = clip.keys;
            float time = Mathf.Min(t, clip.Length);
            int i = 1;
            while (i < keys.Length - 1 && time > keys[i].t) i++;
            var ka = keys[i - 1]; var kb = keys[i];
            float u = Ease.Apply(kb.ease, Mathf.Clamp01((time - ka.t) / Mathf.Max(1e-4f, kb.t - ka.t)));
            OrinPose.Lerp(Key(ka.pose), Key(kb.pose), u, Current);
        }
    }
}
