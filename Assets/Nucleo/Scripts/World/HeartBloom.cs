using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// What changes in a forest room when the Heart is healed (world state CORAZON, design/zonas/bosque-hundido-m3.md
    /// BD1/BD4): flowers open, a soft warm light comes up, and what was corrupted goes dark and still. If the state was
    /// set before the room was built, everything is simply in its healed look; if it is set while the golem is in the
    /// room (B6, healing the heart), it blooms in front of it: the corruption dims first, then the flowers open one by
    /// one and the warm light rises.
    /// </summary>
    public sealed class HeartBloom : MonoBehaviour
    {
        /// <summary>The game state it watches.</summary>
        public GameState State;

        readonly List<(Transform t, Vector3 full, float delay)> grow = new();
        readonly List<(Transform t, Vector3 from, Vector3 to)> settle = new();
        readonly List<(Renderer r, Material calm)> calm = new();
        readonly List<(Material m, float from, float to)> lights = new();
        float t0 = -1f;
        bool done;

        /// <summary>Time from the heal to the start of the flowers (the corruption dims first).</summary>
        public float FlowerStart = 0.8f;
        /// <summary>How long one flower takes to open.</summary>
        public const float OpenTime = 0.9f;
        /// <summary>Seconds the music stays ducked under heart_bloom once the flowers start.</summary>
        public float BloomDuckSeconds = 3f;


        /// <summary>A flower (or anything) that grows from nothing to its current scale, <paramref name="delay"/> s
        /// after the flowers start.</summary>
        public void Grow(Transform t, float delay) => grow.Add((t, t.localScale, delay));

        /// <summary>Something that eases from its current scale to <paramref name="to"/> (a corrupted sac deflating).</summary>
        public void Settle(Transform t, Vector3 to) => settle.Add((t, t.localScale, to));

        /// <summary>A renderer that takes <paramref name="healed"/> as its material once healed.</summary>
        public void Calm(Renderer r, Material healed) => calm.Add((r, healed));

        /// <summary>An additive light (shaft material) whose _Intensity goes from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public void Light(Material m, float from, float to) => lights.Add((m, from, to));

        bool Healed => WorldLocks.RootAwake(State);

        void Start()
        {
            if (Healed) { Apply(999f); done = true; return; }
            Apply(-1f);
        }

        void Update()
        {
            if (done) return;
            if (t0 < 0f)
            {
                if (!Healed) return;
                t0 = Time.time;
                // The bloom's own cue as the flowers start, with the music ducked under it (mezcla.md section 4).
                var a = Nucleo.Audio.NucleoAudio.Current;
                if (a != null) { a.PlayAfter(FlowerStart, "heart_bloom", transform.position); a.Duck(FlowerStart + BloomDuckSeconds); }
            }
            float e = Time.time - t0;
            Apply(e);
            float last = FlowerStart + OpenTime;
            foreach (var g in grow) last = Mathf.Max(last, FlowerStart + g.delay + OpenTime);
            if (e > last) done = true;
        }

        // e < 0: the unhealed look; otherwise seconds since the heal.
        void Apply(float e)
        {
            float dim = e < 0f ? 0f : Mathf.Clamp01(e / FlowerStart);
            foreach (var s in settle) s.t.localScale = Vector3.Lerp(s.from, s.to, Smooth(dim));
            if (dim >= 0.5f) foreach (var c in calm) if (c.r != null && c.r.sharedMaterial != c.calm) c.r.sharedMaterial = c.calm;
            foreach (var l in lights)
            {
                float k = e < 0f ? 0f : Mathf.Clamp01(e / (FlowerStart + 1.6f));
                l.m.SetFloat("_Intensity", Mathf.Lerp(l.from, l.to, Smooth(k)));
            }
            foreach (var g in grow)
            {
                float k = e < 0f ? 0f : Mathf.Clamp01((e - FlowerStart - g.delay) / OpenTime);
                // a little overshoot as it opens
                float s = k <= 0f ? 0f : k >= 1f ? 1f : Smooth(k) + Mathf.Sin(k * Mathf.PI) * 0.12f;
                g.t.localScale = g.full * s;
                g.t.gameObject.SetActive(s > 0.001f);
            }
        }

        static float Smooth(float k) => k * k * (3f - 2f * k);
    }
}
