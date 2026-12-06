using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>
    /// Each material's own rhythm (pulsos-propios, audit row 16): the visual audit found every lamp, alga and crystal
    /// flickering with one flame formula and everything that breathes on the same <c>sin(2t)</c>. Here each family is a
    /// different function, rooted in what it is:
    /// <list type="bullet">
    /// <item><b>flame</b> (lamps, braziers, fires, kilns): a quick irregular flicker of layered noise, with gusts that
    /// gutter it and short bursts that flare it.</item>
    /// <item><b>crystal</b>: a slow stepped pulse and, rarely, a glint that travels along its edge (the travel itself is
    /// drawn by NucleoLight mode 13; <see cref="Glint"/> is when and where).</item>
    /// <item><b>current</b> (algae, jellies): light that rides the water current the strand sways in.</item>
    /// <item><b>hover</b> (a relic, the altar's orb): a slow rise, a weighted drop and a small settling at the bottom.</item>
    /// <item><b>rest</b> (the rest altar, the camp): breath in, breath out, then a pause between breaths.</item>
    /// <item><b>crawl</b> (barriers): bands of energy crawling up the barrier.</item>
    /// <item><b>heart</b> (the golem's core): a double beat, lub-dub, then quiet.</item>
    /// <item><b>throb</b> (a corruption node): an uneven sick throb in flat steps.</item>
    /// <item><b>breath</b> (lit windows, pods): a slow, uneven breath. <b>molten</b>: slow swells. <b>gust</b> (a
    /// sprout): wind that comes in gusts.</item>
    /// </list>
    /// Every instance draws its own rate within <c>period ± periodSpread</c> and its own phase from where it stands
    /// (<see cref="Instance"/>), so two of a kind never move together. Pure functions of time (tested in PulsesTests);
    /// the numbers are data (Resources/luz-zonas.json, "pulses" and "emitters"). NucleoLight's EmitterRhythm draws the
    /// same families on the GPU for the emitters' light.
    /// </summary>
    public static class Pulses
    {
        /// <summary>The rhythm families (index = NucleoLight mode 13 <c>_Rhythm.x</c> for the ones the shader draws).</summary>
        public static readonly string[] Families =
            { "steady", "flame", "crystal", "breath", "molten", "current", "hover", "rest", "crawl", "beat", "heart", "throb", "gust" };

        /// <summary>The shader's rhythm index of a family name (0 steady for an unknown one).</summary>
        public static float Kind(string rhythm)
        {
            int i = System.Array.IndexOf(Families, rhythm);
            return i < 0 ? 0f : i;
        }

        static ZoneLightFile file; static bool loaded;

        /// <summary>The pulse block of that kind from luz-zonas.json "pulses" (cached), or a default one.</summary>
        public static PulseDef Def(string kind)
        {
            if (!loaded) { file = ZoneLight.Load(); loaded = true; }
            return file?.PulseFor(kind) ?? new PulseDef { kind = kind };
        }

        /// <summary>Shape parameter <paramref name="i"/> of the def, or <paramref name="fallback"/>.</summary>
        public static float S(PulseDef d, int i, float fallback) => d?.shape != null && i < d.shape.Length ? d.shape[i] : fallback;

        /// <summary>An instance's own period (s) and phase (0-1), drawn from where it stands: the period within
        /// <c>period ± periodSpread</c>, the phase anywhere. Not just a phase offset: each one runs at its own rate.</summary>
        public static Vector2 Instance(Vector3 at, PulseDef def)
        {
            float h1 = Hash01(at, 17.31f), h2 = Hash01(at, 91.7f);
            float period = Mathf.Max(0.05f, (def?.period ?? 1f) * (1f + (def?.periodSpread ?? 0f) * (2f * h1 - 1f)));
            return new Vector2(period, h2);
        }

        static float Hash01(Vector3 p, float salt)
        {
            float x = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f + p.z * 37.719f + salt) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>The shaders' hash (NucleoShaft.hlsl ShaftHash).</summary>
        public static float Hash(float n) { float x = Mathf.Sin(n * 12.9898f) * 43758.5453f; return x - Mathf.Floor(x); }

        /// <summary>Smooth value noise in 0..1 (NucleoShaft.hlsl ShaftNoise).</summary>
        public static float Noise(float x)
        {
            float i = Mathf.Floor(x), f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(i), Hash(i + 1f), f);
        }

        static float Steps(float x, float steps) { steps = Mathf.Max(1f, steps); return Mathf.Floor(Mathf.Clamp01(x) * steps + 0.5f) / steps; }
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>The instance's time in periods.</summary>
        public static float Cycles(float time, Vector2 inst) => time / Mathf.Max(0.05f, inst.x) + inst.y;

        /// <summary>A flame's light (1 at rest): a quick flicker of two layers of noise in flat steps, a gust now and then
        /// that gutters it (shape x how often, y how deep) and short bursts that flare it (z how often, w how much).</summary>
        public static float Flame(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst), ph = inst.y;
            float n = Noise(t * 5f + ph * 31f) * 0.6f + Noise(t * 13f + ph * 17f) * 0.4f;
            float gutter = Noise(t * 0.9f + ph * 7f) > 1f - S(d, 0, 0.12f) ? 1f : 0f;
            float burst = Noise(t * 2.3f + ph * 11f + 5f) > 1f - S(d, 2, 0.1f) ? 1f : 0f;
            return 1f - d.depth * Steps(n, d.dipSteps) - S(d, 1, 0.25f) * gutter + S(d, 3, 0.12f) * burst;
        }

        /// <summary>A crystal's glint: (where along its edge, -1..1; 0 when none) and (1 while it runs, else 0). One glint
        /// every shape x periods, each lasting one period: rare, slow, travelling.</summary>
        public static Vector2 Glint(float time, Vector2 inst, PulseDef d)
        {
            float every = Mathf.Max(1f, S(d, 0, 7f));
            float c = Cycles(time, inst) % every;
            if (c < 0f) c += every;
            return c < 1f ? new Vector2(-1f + 2f * c, 1f) : Vector2.zero;
        }

        /// <summary>A crystal's light at a point <paramref name="along"/> its edge (-1..1, scaled by shape y): a slow pulse in
        /// flat steps plus the glint's band (shape z wide, shape w strong) while one runs.</summary>
        public static float Crystal(float time, Vector2 inst, PulseDef d, float along = 0f)
        {
            float t = Cycles(time, inst);
            float slow = Steps(Noise(t * 0.25f + inst.y * 5f), d.dipSteps);
            var g = Glint(time, inst, d);
            float band = g.y > 0f && Mathf.Abs(along - g.x) * Mathf.Max(0.01f, S(d, 1, 0.5f)) < S(d, 2, 0.06f) ? 1f : 0f;
            return 1f - d.depth * slow + S(d, 3, 0.5f) * band;
        }

        /// <summary>A slow, uneven breath (a lit window, a pod): 1 at rest, dipping by depth.</summary>
        public static float Breath(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst);
            float dip = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (t + 0.35f * Noise(t * 0.7f + inst.y * 9f)));
            return 1f - d.depth * Steps(dip, d.dipSteps);
        }

        /// <summary>Molten metal: slow swells of noise.</summary>
        public static float Molten(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst);
            return 1f - d.depth * Steps(Noise(t * 2f + inst.y * 23f), d.dipSteps);
        }

        /// <summary>The water current's wave at a strand hanging from <paramref name="origin"/>, <paramref name="h"/> m down
        /// it (NucleoToon ApplySway, the same wave the strand sways in): -1..1.</summary>
        public static float CurrentWave(float time, Vector3 origin, float h)
        {
            float ph = time * 0.8f + origin.x * 0.37f + origin.z * 0.53f - h * 1.4f;
            return 0.7f * Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 1.9f + 1.7f);
        }

        /// <summary>A glowing strand's light: brightest as the current pushes it, with its own slow surges (shape x: how
        /// much a surge changes the swing).</summary>
        public static float Current(float time, Vector2 inst, PulseDef d, Vector3 origin, float h)
        {
            float t = Cycles(time, inst);
            float surge = Noise(t * 0.6f + inst.y * 13f);
            float dip = (0.5f - 0.5f * CurrentWave(time, origin, h)) * Mathf.Lerp(1f - S(d, 0, 0.5f), 1f, surge);
            return 1f - d.depth * Steps(dip, d.dipSteps);
        }

        /// <summary>A hover's height in its cycle (0 bottom, 1 top, a little under 0 while it settles): a slow rise over
        /// shape x of the cycle, a weighted drop, then a damped settle at the bottom (shape y deep, shape z wiggles).</summary>
        public static float HoverLift(float u, PulseDef d)
        {
            u -= Mathf.Floor(u);
            float r = Mathf.Clamp(S(d, 0, 0.62f), 0.2f, 0.85f);
            if (u < r) return Smooth(u / r);
            float v = (u - r) / (1f - r);
            const float drop = 0.42f;
            if (v < drop) return 1f - Smooth(v / drop) * Smooth(v / drop);
            float w = (v - drop) / (1f - drop);
            return -S(d, 1, 0.12f) * Mathf.Sin(w * Mathf.PI * S(d, 2, 2f)) * (1f - w) * (1f - w);
        }

        /// <summary>A hovering thing's height offset (m): <see cref="HoverLift"/> about its middle, depth metres each way.</summary>
        public static float Hover(float time, Vector2 inst, PulseDef d) => d.depth * (2f * HoverLift(Cycles(time, inst), d) - 1f);

        /// <summary>A hovering thing's light: dimmer at the top of its float, brightest as it settles.</summary>
        public static float HoverLight(float time, Vector2 inst, PulseDef d) => 1f - d.depth * Steps(Mathf.Clamp01(HoverLift(Cycles(time, inst), d)), d.dipSteps);

        /// <summary>A resting breath (0 out .. 1 in): in over shape x of the cycle, out over shape y, then a pause; each breath
        /// its own depth (shape z: how much one breath may be shallower).</summary>
        public static float Rest(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst), u = t - Mathf.Floor(t);
            float a = Mathf.Max(0.05f, S(d, 0, 0.32f)), b = Mathf.Max(0.05f, S(d, 1, 0.4f));
            float k = u < a ? Smooth(u / a) : u < a + b ? 1f - Smooth((u - a) / b) : 0f;
            return k * (1f - S(d, 2, 0.25f) * Hash(Mathf.Floor(t) * 7.13f + inst.y * 3f));
        }

        /// <summary>A barrier's energy at height <paramref name="y"/> (m above its origin) and <paramref name="x"/>: a low
        /// flicker plus bands crawling up (shape x spacings per period, y spacing m, z band share, w band gain).</summary>
        public static float Crawl(float time, Vector2 inst, PulseDef d, float x, float y)
        {
            float t = Cycles(time, inst), sp = Mathf.Max(0.05f, S(d, 1, 0.5f));
            float yy = y + (Noise(x * 2.1f + inst.y * 9f) - 0.5f) * sp * 0.5f;
            float f = yy / sp - t * S(d, 0, 1f); f -= Mathf.Floor(f);
            return 1f - d.depth * Steps(Noise(t * 4f + inst.y * 19f), d.dipSteps) + (f < S(d, 2, 0.18f) ? S(d, 3, 0.3f) : 0f);
        }

        /// <summary>A heart (0..1): a double beat, the second weaker (shape x when, share of the cycle; y how strong; z how
        /// fast each fades), then quiet until the next.</summary>
        public static float Heart(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst), u = (t - Mathf.Floor(t)) * Mathf.Max(0.05f, inst.x);
            float second = S(d, 0, 0.22f) * inst.x, decay = S(d, 2, 7f);
            return Mathf.Clamp01(Thump(u, decay) + S(d, 1, 0.6f) * Thump(u - second, decay));
        }

        static float Thump(float t, float decay)
        {
            if (t <= 0f) return 0f;
            const float rise = 0.06f;
            return t < rise ? t / rise : Mathf.Exp(-(t - rise) * decay);
        }

        /// <summary>A sick throb (0..1): uneven swells in flat steps, a sudden spike now and then (shape x how often).</summary>
        public static float Throb(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst);
            float n = Noise(t * 1.7f + inst.y * 29f);
            float spike = Noise(t * 0.8f + inst.y * 3f + 40f) > 1f - S(d, 0, 0.15f) ? 1f : 0f;
            return Mathf.Max(Steps(n, Mathf.Max(2f, d.dipSteps)), spike);
        }

        /// <summary>Wind in gusts (-1..1): a lull, a gust that leans it, a shiver while it lasts (shape x: shiver share).</summary>
        public static float Gust(float time, Vector2 inst, PulseDef d)
        {
            float t = Cycles(time, inst);
            float lean = Noise(t + inst.y * 17f) * 2f - 1f;
            float shiver = (Noise(t * 7f + inst.y * 5f) * 2f - 1f) * S(d, 0, 0.25f) * Mathf.Abs(lean);
            return Mathf.Clamp(lean + shiver, -1f, 1f);
        }

        /// <summary>One sample of a family for <paramref name="def"/> at a fixed point (the strand 0.5 m down, the barrier's
        /// middle, the crystal's centre): what tests compare between families.</summary>
        public static float Sample(string rhythm, float time, Vector2 inst, PulseDef def) => rhythm switch
        {
            "flame" => Flame(time, inst, def),
            "crystal" => Crystal(time, inst, def),
            "breath" => Breath(time, inst, def),
            "molten" => Molten(time, inst, def),
            "current" => Current(time, inst, def, Vector3.zero, 0.5f),
            "hover" => HoverLift(Cycles(time, inst), def),
            "rest" => Rest(time, inst, def),
            "crawl" => Crawl(time, inst, def, 0f, 0.4f),
            "heart" => Heart(time, inst, def),
            "throb" => Throb(time, inst, def),
            "gust" => Gust(time, inst, def),
            _ => 1f,
        };
    }
}
