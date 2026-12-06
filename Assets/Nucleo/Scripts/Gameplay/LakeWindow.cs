using System;
using UnityEngine;

// The lake window (room L14, design/mapa/salas-repetitivas.md § 3 N4): a dry chamber beside the bottom of the lake with
// a window of thick glass. What is seen through it follows the world state: before the Crystal Serpent (L8) is beaten
// she passes behind the glass now and then, at her real size, her body following her head in an S; after, the water is
// clean and fish swim there. Numbers: Assets/Nucleo/Data/Resources/ventana-lago.json. Pure rules, no scene access
// (unit-tested in Assets/Tests/EditMode/LakeWindowTests.cs); the view is Assets/Nucleo/Scripts/World/RoomView.Window.cs.

namespace Nucleo.Gameplay
{
    /// <summary>Every number of the lake window. Times in seconds, distances in metres (room space; z behind the play
    /// plane), speeds in m/s. Defaults match the shipped JSON.</summary>
    [Serializable]
    public sealed class LakeWindowConfig
    {
        /// <summary>World flag that switches the view: the Serpent's boss room beaten.</summary>
        public string bossFlag = "L8:boss";

        [Header("The Serpent's passes (before)")]
        /// <summary>Wait from entering the room to the first pass, and between the end of one pass and the next.</summary>
        public float firstPass = 2.5f, gapMin = 8f, gapMax = 13f;
        /// <summary>Speed of her head along the pass (her own swim speed is 4.5; behind the glass she cruises).</summary>
        public float passSpeed = 3.6f;
        /// <summary>Depth of her body behind the play plane (the glass is at about 2.6).</summary>
        public float passDepth = 4.8f;
        /// <summary>The head starts and ends this far outside the window, so she comes in from behind the wall.</summary>
        public float lead = 2.5f;
        /// <summary>Her head's path rises and falls this much (m), once every this many metres (the body's own S rides on it).</summary>
        public float meander = 0.7f, meanderLength = 13f;
        /// <summary>Each pass runs this far under the window's middle (m; her crest rises over her spine, so the spine
        /// runs a little low), give or take <see cref="heightJitter"/>.</summary>
        public float passDrop = 0.9f, heightJitter = 0.35f;
        /// <summary>Size of the body's S behind the glass (SerpentBody.Amp target, m).</summary>
        public float bodyWave = 0.6f;

        [Header("The fish (after)")]
        /// <summary>How many fish, and the species they are drawn from in turn (vida.json "species").</summary>
        public int fishCount = 14;
        public string[] fishSpecies = { "pez", "pez-luz" };
        /// <summary>Depths the fish swim at (behind the glass).</summary>
        public float fishDepthMin = 3.2f, fishDepthMax = 6.5f;
        /// <summary>Their cruising speeds.</summary>
        public float fishSpeedMin = 0.7f, fishSpeedMax = 1.4f;
        /// <summary>They turn this far beyond the window's sides (out of sight, behind the wall).</summary>
        public float fishMargin = 3f;
        /// <summary>Their gentle rise and fall (m) while they swim.</summary>
        public float fishBob = 0.18f;
        /// <summary>They keep this far inside the window's top and bottom (m).</summary>
        public float fishInset = 0.5f;

        /// <summary>Reads the config from JSON (missing fields keep their defaults).</summary>
        public static LakeWindowConfig FromJson(string json)
        {
            var c = new LakeWindowConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>What the window shows.</summary>
    public enum LakeWindowScene
    {
        /// <summary>The Serpent is alive: dark water, and she passes behind the glass now and then.</summary>
        Serpent,
        /// <summary>The Serpent is beaten: clean water with fish.</summary>
        Fish,
    }

    /// <summary>Which scene the window shows for the world state.</summary>
    public static class LakeWindowRules
    {
        /// <summary>The scene once the Serpent is (or is not yet) beaten.</summary>
        public static LakeWindowScene SceneFor(bool serpentBeaten) => serpentBeaten ? LakeWindowScene.Fish : LakeWindowScene.Serpent;

        /// <summary>The scene for the world flags (<paramref name="flag"/> answers whether a flag is set).</summary>
        public static LakeWindowScene SceneFor(LakeWindowConfig cfg, Func<string, bool> flag)
            => SceneFor(flag != null && flag((cfg ?? new LakeWindowConfig()).bossFlag));
    }

    /// <summary>
    /// When the Serpent passes the window and where her head is: a wait, then a pass from one side to the other (her
    /// head from <see cref="LakeWindowConfig.lead"/> m outside the window to as far past the other side as her body is
    /// long, so her tail leaves the window too), then another wait; the passes alternate sides. Her head's path rises
    /// and falls gently; the body's S is the view's (SerpentBody).
    /// </summary>
    public sealed class SerpentPasses
    {
        readonly LakeWindowConfig c;
        readonly Rect window;
        readonly float bodyLength;
        uint rng;
        float baseY, phase;

        /// <summary>True while a pass is on.</summary>
        public bool Active { get; private set; }
        /// <summary>+1 when the current (or next) pass goes right, -1 left.</summary>
        public int Direction { get; private set; }
        /// <summary>Passes started so far.</summary>
        public int Count { get; private set; }
        /// <summary>Seconds left before the next pass (0 during one).</summary>
        public float Wait { get; private set; }
        /// <summary>Metres the head has travelled in the current pass.</summary>
        public float Travelled { get; private set; }
        /// <summary>Metres of one pass.</summary>
        public float Length => window.width + 2f * c.lead + bodyLength;
        /// <summary>The window (room space) the passes cross.</summary>
        public Rect Window => window;

        /// <summary>Passes across <paramref name="windowRect"/> of a body <paramref name="body"/> m long behind the head.</summary>
        public SerpentPasses(LakeWindowConfig cfg, Rect windowRect, float body, int seed)
        {
            c = cfg ?? new LakeWindowConfig();
            window = windowRect; bodyLength = Mathf.Max(0f, body);
            rng = (uint)seed * 2654435761u + 0x9e3779b9u;
            Direction = (seed & 1) == 0 ? 1 : -1;
            Wait = Mathf.Max(0f, c.firstPass);
            PlanPass();
        }

        float Next01()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return (rng & 0xffffffu) / 16777215f;
        }

        void PlanPass()
        {
            baseY = window.center.y - c.passDrop + (Next01() * 2f - 1f) * c.heightJitter;
            phase = Next01() * Mathf.PI * 2f;
        }

        /// <summary>Advances the clock; true while a pass is on.</summary>
        public bool Tick(float dt)
        {
            if (dt <= 0f) return Active;
            if (!Active)
            {
                Wait -= dt;
                if (Wait > 0f) return false;
                Active = true; Count++; Travelled = -Wait * c.passSpeed; Wait = 0f;
                return true;
            }
            Travelled += c.passSpeed * dt;
            if (Travelled < Length) return true;
            Active = false; Travelled = 0f;
            Wait = Mathf.Lerp(c.gapMin, c.gapMax, Next01());
            Direction = -Direction;
            PlanPass();
            return false;
        }

        /// <summary>Where the head is, <paramref name="s"/> m into the current pass (negative: before it, on the same
        /// line, to lay the body out behind the head).</summary>
        public Vector2 HeadAt(float s)
        {
            float x0 = Direction > 0 ? window.xMin - c.lead : window.xMax + c.lead;
            float x = x0 + Direction * s;
            float y = baseY + c.meander * Mathf.Sin(2f * Mathf.PI * s / Mathf.Max(1f, c.meanderLength) + phase);
            return new Vector2(x, y);
        }

        /// <summary>Where the head is now.</summary>
        public Vector2 Head => HeadAt(Travelled);
    }

    /// <summary>One fish behind the glass: where it is and which way it faces.</summary>
    public struct WindowFishPose
    {
        /// <summary>Room-space position (z behind the play plane).</summary>
        public Vector3 Pos;
        /// <summary>+1 swimming right, -1 left.</summary>
        public int Facing;
    }

    /// <summary>The fish of the clean lake: each its own depth, height and speed, swimming back and forth along the window
    /// and turning out of sight beyond its sides, rising and falling a little. A pure function of time, so it never
    /// drifts out of the water.</summary>
    public static class WindowFish
    {
        static float H(int i, int k) { uint h = (uint)(i * 73856093) ^ (uint)(k * 19349663) ^ 0x5bd1e995u; h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; return (h & 0xffffu) / 65535f; }

        /// <summary>Fish <paramref name="i"/> at time <paramref name="t"/> behind <paramref name="window"/>.</summary>
        public static WindowFishPose At(LakeWindowConfig c, Rect window, int i, float t)
        {
            c ??= new LakeWindowConfig();
            float a = window.xMin - c.fishMargin, b = window.xMax + c.fishMargin, span = Mathf.Max(1f, b - a);
            float speed = Mathf.Lerp(c.fishSpeedMin, c.fishSpeedMax, H(i, 1));
            float lo = window.yMin + c.fishInset + c.fishBob, hi = window.yMax - c.fishInset - c.fishBob;
            float y = Mathf.Lerp(lo, Mathf.Max(lo, hi), H(i, 2));
            float z = Mathf.Lerp(c.fishDepthMin, c.fishDepthMax, H(i, 3));
            // back and forth: u in [0, 2), the first half going right
            float u = Mathf.Repeat(H(i, 4) * 2f + t * speed / span, 2f);
            bool right = u < 1f;
            float x = right ? Mathf.Lerp(a, b, u) : Mathf.Lerp(b, a, u - 1f);
            y += c.fishBob * Mathf.Sin(t * (0.9f + 0.6f * H(i, 5)) + H(i, 6) * 6.283f);
            return new WindowFishPose { Pos = new Vector3(x, y, z), Facing = right ? 1 : -1 };
        }
    }
}
