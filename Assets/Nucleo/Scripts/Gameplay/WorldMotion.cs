using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    // "El mundo se mueve solo" (design/arte/capas-de-vida.md): ambient events with no damage and no effect on play,
    // per biome, all values in Resources/mundo.json. Pure rules here (timers, envelopes, depth, seeded randomness);
    // the view is Nucleo.World.WorldMotion.

    /// <summary>One zone's depth (0 the surface, 1 the Núcleo), by the zone letter of its rooms (G1 -> "G").</summary>
    [Serializable]
    public sealed class MotionZone
    {
        /// <summary>Zone letter.</summary>
        public string zone = "";
        /// <summary>Depth 0-1.</summary>
        public float depth;
    }

    /// <summary>What every event shares: where it happens, how often, its sound.</summary>
    [Serializable]
    public class MotionEventDef
    {
        /// <summary>Biome ids where it happens ("*" every biome).</summary>
        public string[] biomes = Array.Empty<string>();
        /// <summary>True: only in rooms that are not open to the sky (caves).</summary>
        public bool cavesOnly;
        /// <summary>Seconds between two events: min, max (uniform, seeded).</summary>
        public float[] every = { 10f, 20f };
        /// <summary>Seconds before the first one after entering a room: min, max.</summary>
        public float[] first = { 3f, 8f };
        /// <summary>One-shot clip (a name or a variant prefix) and its volume.</summary>
        public string sound = "";
        /// <summary>Volume of the sound.</summary>
        public float volume = 1f;

        /// <summary>True if this event happens in <paramref name="biome"/> (a room open to the sky only if not cavesOnly).</summary>
        public bool In(string biome, bool sky)
        {
            if (cavesOnly && sky) return false;
            foreach (var b in biomes) if (b == "*" || b == biome) return true;
            return false;
        }
    }

    /// <summary>Cornisa: a gust leans every plant one way, carries leaves and motes across, pushes the fog.</summary>
    [Serializable]
    public sealed class WindDef : MotionEventDef
    {
        /// <summary>Envelope (s): rise, hold, fall.</summary>
        public float attack = 0.8f, hold = 2.2f, release = 1.8f;
        /// <summary>Lean at full gust (m of tip offset per m of plant height) and flutter share (0-1) on top of it.</summary>
        public float lean = 0.3f, flutter = 0.25f;
        /// <summary>Speed (m/s) of the gust's front across the room: the upwind plants lean first.</summary>
        public float frontSpeed = 16f;
        /// <summary>Extra fog drift (m/s) at full gust.</summary>
        public float fogPush = 5f;
        /// <summary>Leaves and motes carried across the view per gust; their speed (m/s) min, max.</summary>
        public int leaves = 22, motes = 30;
        /// <summary>Speed of what the gust carries.</summary>
        public float[] carrySpeed = { 7f, 12f };
        /// <summary>Leaf and mote colours (hex).</summary>
        public string[] leafColors = Array.Empty<string>(), moteColors = Array.Empty<string>();
    }

    /// <summary>Hornos: small eruptions in the background (a jet of sparks, a glow rising up the molten falls, the room
    /// lit a little) and the falls bubbling.</summary>
    [Serializable]
    public sealed class EruptionDef : MotionEventDef
    {
        /// <summary>Envelope (s).</summary>
        public float attack = 0.25f, hold = 0.8f, release = 2.2f;
        /// <summary>Sparks per eruption, their launch speed (m/s) min, max, spread (m/s sideways), gravity.</summary>
        public int sparks = 46;
        /// <summary>Launch speed.</summary>
        public float[] sparkSpeed = { 5f, 9f };
        /// <summary>Sideways spread and gravity of the sparks.</summary>
        public float spread = 1.6f, gravity = 7f;
        /// <summary>Glow climbing the fall: how high (m) and its strength; the room's glow strength; how much the
        /// fall's own halos brighten (x their intensity) at the peak.</summary>
        public float rise = 4f, glow = 0.55f, roomGlow = 0.07f, haloBoost = 1.2f;
        /// <summary>Spark and glow colours (hex).</summary>
        public string[] sparkColors = Array.Empty<string>();
        /// <summary>Colour of the rising glow.</summary>
        public string glowColor = "ff7a24";
        /// <summary>Bubbling in the falls' pools: seconds between pops (min, max), bits per pop, their speed.</summary>
        public float[] bubbleEvery = { 0.6f, 1.6f };
        /// <summary>Bits per bubble pop.</summary>
        public int bubbleBits = 5;
        /// <summary>Launch speed of the bubble bits.</summary>
        public float bubbleSpeed = 2.2f;
        /// <summary>Bubble sound, its volume and the share of pops that sound.</summary>
        public string bubbleSound = "";
        /// <summary>Bubble volume.</summary>
        public float bubbleVolume = 0.5f, bubbleSoundShare = 0.4f;
    }

    /// <summary>Lagos: the water's surface breathes (visual only: the line and its glints, never the collision).</summary>
    [Serializable]
    public sealed class BreathDef : MotionEventDef
    {
        /// <summary>Period (s) and amplitude (m) of the slow rise and fall; a second, shorter swell on top (share).</summary>
        public float period = 7f, amplitude = 0.06f, swell = 0.3f;
        /// <summary>Extra caustic glints at the top of the breath (x their strength).</summary>
        public float glints = 0.6f;
    }

    /// <summary>Caves: stones and dust falling far off in the background.</summary>
    [Serializable]
    public sealed class RockfallDef : MotionEventDef
    {
        /// <summary>Pebbles and dust bits per fall.</summary>
        public int pebbles = 6, dust = 16;
        /// <summary>Depth behind the play plane (m) min, max.</summary>
        public float[] z = { 3f, 5.5f };
        /// <summary>Pebble and dust colours (hex).</summary>
        public string[] pebbleColors = Array.Empty<string>(), dustColors = Array.Empty<string>();
    }

    /// <summary>The Núcleo's heartbeat: a red-amber pulse in crystals and veins, a faint shake, a deep thump; fainter
    /// the higher the zone.</summary>
    [Serializable]
    public sealed class HeartbeatDef : MotionEventDef
    {
        /// <summary>Depth where it begins to be felt and the curve of the rise to depth 1 (1 linear).</summary>
        public float start = 0.6f, curve = 1f;
        /// <summary>Second beat ("lub-dub"): its delay (s) and strength against the first.</summary>
        public float second = 0.32f, secondK = 0.6f;
        /// <summary>How fast a beat's glow dies (1/s).</summary>
        public float decay = 5f;
        /// <summary>Emission boost at full beat (x the material's own) and the tint it pulls to.</summary>
        public float glow = 1.4f;
        /// <summary>Pulse tint (hex).</summary>
        public string color = "ff5a2a";
        /// <summary>Red light the whole room takes at full beat (a big stepped glow behind the play plane; 0 off).</summary>
        public float roomGlow = 0.1f;
        /// <summary>Camera shake at full intensity (0 off; the Options' camera shake also turns it off).</summary>
        public float shake = 0.05f;
        /// <summary>Intensity under which there is no shake.</summary>
        public float shakeFrom = 0.5f;
        /// <summary>Volume at the faintest (the sound goes from this to <c>volume</c>).</summary>
        public float minVolume = 0.25f;
        /// <summary>Rooms where the heart itself is (arte-final 2026-12-05: N3): the beat is at its strongest there,
        /// more often (<c>peakEvery</c>, s; empty keeps <c>every</c>), with more glow (x <c>peakGlow</c>) and more red
        /// light on the room (x <c>peakRoomGlow</c>).</summary>
        public string[] peakRooms = Array.Empty<string>();
        /// <summary>Seconds between beats in a peak room (min, max).</summary>
        public float[] peakEvery = Array.Empty<float>();
        /// <summary>Glow and room-light factors in a peak room.</summary>
        public float peakGlow = 1f, peakRoomGlow = 1f;
        /// <summary>True if <paramref name="room"/> is a peak room.</summary>
        public bool IsPeak(string room) => !string.IsNullOrEmpty(room) && Array.IndexOf(peakRooms ?? Array.Empty<string>(), room) >= 0;
    }

    /// <summary>mundo.json.</summary>
    [Serializable]
    public sealed class MotionConfig
    {
        /// <summary>Depth of each zone.</summary>
        public MotionZone[] zones = Array.Empty<MotionZone>();
        /// <summary>The events.</summary>
        public WindDef wind = new();
        /// <summary>Eruptions.</summary>
        public EruptionDef eruption = new();
        /// <summary>Water breath.</summary>
        public BreathDef breath = new();
        /// <summary>Rock falls.</summary>
        public RockfallDef rockfall = new();
        /// <summary>Heartbeat.</summary>
        public HeartbeatDef heartbeat = new();

        /// <summary>Parses mundo.json (defaults when empty).</summary>
        public static MotionConfig FromJson(string json)
        {
            var c = new MotionConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }

        /// <summary>Depth of the zone whose room id is <paramref name="roomId"/> (its letter), 0 if unknown.</summary>
        public float DepthOf(string roomId)
        {
            if (string.IsNullOrEmpty(roomId)) return 0f;
            string z = roomId.Substring(0, 1);
            foreach (var m in zones) if (m.zone == z) return Mathf.Clamp01(m.depth);
            return 0f;
        }

        /// <summary>Problems in the data (empty if none).</summary>
        public System.Collections.Generic.List<string> Validate()
        {
            var e = new System.Collections.Generic.List<string>();
            foreach (var (n, d) in new (string, MotionEventDef)[] { ("wind", wind), ("eruption", eruption), ("breath", breath), ("rockfall", rockfall), ("heartbeat", heartbeat) })
            {
                if (d.every == null || d.every.Length < 2 || d.every[0] <= 0f || d.every[1] < d.every[0]) e.Add($"{n}.every must be [min>0, max>=min]");
                if (d.first == null || d.first.Length < 2 || d.first[0] < 0f || d.first[1] < d.first[0]) e.Add($"{n}.first must be [min>=0, max>=min]");
            }
            if (heartbeat.start >= 1f) e.Add("heartbeat.start must be below 1");
            if (breath.period <= 0f) e.Add("breath.period must be positive");
            return e;
        }
    }

    /// <summary>A small deterministic random source (xorshift32): the same seed gives the same events every run.</summary>
    public sealed class MotionRng
    {
        uint s;

        /// <summary>Seeded; seed 0 is moved off zero (xorshift never leaves it).</summary>
        public MotionRng(int seed) { s = (uint)seed ^ 0x9E3779B9u; if (s == 0) s = 1; }

        /// <summary>Next value in [0, 1).</summary>
        public float Next()
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s >> 8) / 16777216f;
        }

        /// <summary>Uniform in [a, b].</summary>
        public float Range(float a, float b) => a + (b - a) * Next();

        /// <summary>Uniform in the range of a two-value array, or <paramref name="fallback"/>.</summary>
        public float Range(float[] ab, float fallback) => ab != null && ab.Length > 1 ? Range(ab[0], ab[1]) : fallback;

        /// <summary>A stable seed from a text (room id): FNV-1a.</summary>
        public static int Seed(string text, int salt = 0)
        {
            uint h = 2166136261u ^ (uint)salt;
            foreach (char c in text ?? "") { h ^= c; h *= 16777619u; }
            return (int)h;
        }
    }

    /// <summary>When the next event happens: a countdown drawn from <c>first</c>, then from <c>every</c>.</summary>
    public sealed class EventClock
    {
        readonly MotionRng rng;
        readonly float[] every;
        float left;

        /// <summary>Seconds left to the next event.</summary>
        public float Left => left;

        /// <summary>A clock for one event in one room.</summary>
        public EventClock(MotionEventDef def, MotionRng random)
        {
            rng = random; every = def.every;
            left = rng.Range(def.first, 5f);
        }

        /// <summary>Advances <paramref name="dt"/> s; true once when the event is due (the next one is then drawn).</summary>
        public bool Tick(float dt)
        {
            left -= dt;
            if (left > 0f) return false;
            left += Mathf.Max(0.05f, rng.Range(every, 10f));
            if (left <= 0f) left = rng.Range(every, 10f); // a long frame never fires twice in a row
            return true;
        }

        /// <summary>QA: the next event in <paramref name="seconds"/>.</summary>
        public void Force(float seconds) => left = seconds;
    }

    /// <summary>The shapes of the events in time.</summary>
    public static class MotionCurves
    {
        /// <summary>Rise (smooth), hold, fall (smooth): 0 before 0 and after attack+hold+release, 1 in the hold.</summary>
        public static float Envelope(float t, float attack, float hold, float release)
        {
            if (t <= 0f) return 0f;
            if (t < attack) return Smooth(t / Mathf.Max(0.0001f, attack));
            t -= attack;
            if (t <= hold) return 1f;
            t -= hold;
            if (t >= release) return 0f;
            return 1f - Smooth(t / Mathf.Max(0.0001f, release));
        }

        /// <summary>Total length of an envelope.</summary>
        public static float Length(float attack, float hold, float release) => attack + hold + release;

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>A heartbeat "lub-dub" <paramref name="t"/> s after it starts: a sharp rise then an exponential
        /// fall, and a second, weaker beat <paramref name="second"/> s later. 0 before; peaks near 1.</summary>
        public static float Beat(float t, float second, float secondK, float decay)
        {
            return Thump(t, decay) + secondK * Thump(t - second, decay);
        }

        static float Thump(float t, float decay)
        {
            if (t <= 0f) return 0f;
            const float rise = 0.06f;
            if (t < rise) return t / rise;
            return Mathf.Exp(-(t - rise) * decay);
        }

        /// <summary>How strongly the heartbeat is felt at <paramref name="depth"/>: 0 at or above <paramref name="start"/>,
        /// 1 at depth 1, rising as ((d - start) / (1 - start))^curve.</summary>
        public static float DepthIntensity(float depth, float start, float curve)
        {
            if (depth <= start || start >= 1f) return 0f;
            float k = Mathf.Clamp01((depth - start) / (1f - start));
            return Mathf.Pow(k, Mathf.Max(0.05f, curve));
        }

        /// <summary>The water's breath (m above its rest) at time <paramref name="t"/>: a slow sine of
        /// <paramref name="period"/> s plus a shorter swell (share <paramref name="swell"/>), never beyond ±amplitude.</summary>
        public static float Breath(float t, float period, float amplitude, float swell)
        {
            float w = 2f * Mathf.PI / Mathf.Max(0.1f, period);
            float s = Mathf.Clamp01(swell);
            return amplitude * ((1f - s) * Mathf.Sin(w * t) + s * Mathf.Sin(w * 2.7f * t + 1.1f));
        }

        /// <summary>A gust front's x (world) <paramref name="t"/> s after it starts at <paramref name="fromX"/>, moving
        /// in direction <paramref name="dir"/> (+1 right, -1 left) at <paramref name="speed"/> m/s.</summary>
        public static float Front(float fromX, int dir, float speed, float t) => fromX + dir * speed * Mathf.Max(0f, t);

        /// <summary>Lean (m per m of height, signed) of a plant at <paramref name="x"/> under a gust: full once the
        /// front has passed it by <paramref name="ramp"/> m, none ahead of the front. Same as NucleoGustAt.</summary>
        public static float LeanAt(float x, float front, int dir, float lean, float ramp = 4f)
            => lean * dir * Mathf.Clamp01(dir * (front - x) / Mathf.Max(0.01f, ramp));
    }
}
