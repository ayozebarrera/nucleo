using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>What being under the water feels like (bajo-agua, 2026-12-05; developer: in M6 "only the colour changes"):
    /// a biome's "underwater" block (Biomes/*.json). Bubbles instead of dust when the golem steps, lands, hits or is hit
    /// under water, and a few now and then from his body; slow silt clouds where things hit the floor; caustics from the
    /// surface on the floor, the rock and the golem, fading in flat steps with depth; drifting specks in the water; algae
    /// swaying in a slow current; a slight wobble of the golem's outline. Colours are hex values of the biome's palette
    /// (the composite snaps everything to it). Off (<see cref="on"/> false) in biomes that do not ask for it.</summary>
    [Serializable]
    public sealed class UnderwaterLook
    {
        /// <summary>The whole block is used (false: the water looks as before).</summary>
        public bool on;

        /// <summary>Bubble colours (palette hex), from the rim's dark to the glint.</summary>
        public string[] bubbleColors = Array.Empty<string>();
        /// <summary>Bubble rising speed (m/s) and its spread (share, ±).</summary>
        public float bubbleRise = 0.9f, bubbleRiseSpread = 0.4f;
        /// <summary>Sideways wobble of a rising bubble: swing (m) and rate (cycles per s).</summary>
        public float bubbleWobble = 0.06f, bubbleWobbleHz = 1.6f;
        /// <summary>Longest a bubble lives (s) if it never reaches a surface (rock above it).</summary>
        public float bubbleLife = 4f;
        /// <summary>Most bubbles alive at once (the pool; older ones are replaced).</summary>
        public int bubbleMax = 90;
        /// <summary>Bubbles per footstep (min, max) and the share of footsteps that release any.</summary>
        public int stepBubblesMin = 1, stepBubblesMax = 2;
        public float stepShare = 0.5f;
        /// <summary>Bubbles per m/s of landing speed, and the most one landing releases.</summary>
        public float landBubblesPerSpeed = 0.7f;
        public int landBubblesMax = 9;
        /// <summary>Bubbles when a punch connects, when the golem is hurt, and per unit of a dust puff's scale (any other
        /// dust under water: rams, wall jumps, enemies falling).</summary>
        public int hitBubbles = 4, hurtBubbles = 6, dustBubbles = 5;
        /// <summary>Now and then a few bubbles leave the golem's body: seconds between (min, max) and how many (min, max).</summary>
        public float idleEveryMin = 2.2f, idleEveryMax = 5.5f;
        public int idleBubblesMin = 1, idleBubblesMax = 3;

        /// <summary>Silt colours (palette hex, dark): the mud stirred off the floor.</summary>
        public string[] siltColors = Array.Empty<string>();
        /// <summary>Landing speed (m/s) from which a landing stirs silt; clumps per landing at that speed and per m/s more;
        /// the most per landing.</summary>
        public float siltLandSpeed = 2.5f, siltPerSpeed = 1.2f;
        public int siltBase = 5, siltMax = 16;
        /// <summary>Share of footsteps that stir a little silt, and how many clumps.</summary>
        public float siltStepShare = 0.3f;
        public int siltStepClumps = 2;
        /// <summary>Clumps when a dust puff of scale 1 would show under water (scaled by the puff).</summary>
        public int siltDust = 6;
        /// <summary>Silt drift: outward speed (m/s), slow rise (m/s), drag (1/s) and how long it lingers (s).</summary>
        public float siltSpread = 1.1f, siltRise = 0.12f, siltDrag = 1.6f, siltLife = 2.8f;

        /// <summary>Specks drifting in the water: per water cell, the most per room, colours, rise (m/s) and sideways
        /// sway (m).</summary>
        public float motesPerCell = 0.03f;
        public int motesMax = 70;
        public string[] moteColors = Array.Empty<string>();
        public float moteRise = 0.07f, moteSway = 0.18f;

        /// <summary>Caustics thrown on everything under the water (NucleoToon): how much a band lifts the lit amount (a
        /// face steps up its own toon ramp, so the colours stay the material's; 0 off), bands per m, speed and the depth
        /// under the surface where they have faded out (m), in three flat steps; a palette colour for other shaders.</summary>
        public float causticGlow = 0.12f, causticScale = 0.55f, causticSpeed = 0.5f, causticDepth = 4f;
        public string causticColor = "";

        /// <summary>Hanging algae and strands sway in a slow current (m of sideways swing per m of length, 0 off).</summary>
        public float current = 0.08f;

        /// <summary>The golem's outline wobbles under water: swing in game pixels (0 off), wave length along his height
        /// (m) and speed (rad/s); entering or leaving the water a stronger swing for a moment (pixels, s).</summary>
        public float wobblePixels = 1f, wobbleLength = 1.4f, wobbleSpeed = 2.2f;
        public float splashWobblePixels = 2f, splashWobbleTime = 0.45f;

        /// <summary>The Aguas' drifting jellies of the mid band (RoomView.BuildJellies): metres kept between the top of
        /// their bob and the water surface (they read as under it).</summary>
        public float driftJellyMargin = 0.7f;

        /// <summary>Problems in the values (empty when valid).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (!on) return e;
            if (bubbleColors.Length == 0) e.Add("bubbleColors needs palette colours");
            if (siltColors.Length == 0) e.Add("siltColors needs palette colours");
            if (bubbleRise <= 0f || bubbleLife <= 0f) e.Add("bubbles need rise and life > 0");
            if (bubbleMax < 8 || bubbleMax > 200) e.Add("bubbleMax must be in [8,200]");
            if (stepBubblesMin < 0 || stepBubblesMax < stepBubblesMin) e.Add("stepBubbles min <= max, >= 0");
            if (idleEveryMin <= 0f || idleEveryMax < idleEveryMin) e.Add("idleEvery min <= max, > 0");
            if (idleBubblesMin < 0 || idleBubblesMax < idleBubblesMin) e.Add("idleBubbles min <= max, >= 0");
            if (siltLife <= 0f || siltMax <= 0) e.Add("silt needs life and max > 0");
            if (motesPerCell < 0f || motesMax < 0 || motesMax > 200) e.Add("motes: perCell >= 0, max in [0,200]");
            if (causticGlow < 0f || causticScale <= 0f || causticDepth <= 0f) e.Add("caustics need glow >= 0, scale and depth > 0");
            if (wobblePixels < 0f || wobblePixels > 3f || splashWobblePixels < 0f || splashWobblePixels > 4f)
                e.Add("the golem's wobble stays within a few pixels (0-3, splash 0-4)");
            if (wobbleLength <= 0.1f) e.Add("wobbleLength must be > 0.1 m");
            return e;
        }
    }

    /// <summary>What disturbs the water around the golem.</summary>
    public enum WaterKick { Step, Land, Hit, Hurt, Dust }

    /// <summary>Pure rules of the underwater look (bajo-agua): the caustics' depth fade, how many bubbles and silt
    /// clumps each event releases (none out of the water), the golem's wobble, where a jelly may float.</summary>
    public static class UnderwaterRules
    {
        /// <summary>Strength (0-1) of the light from the surface at <paramref name="depth"/> metres under it, fading out
        /// at <paramref name="fadeDepth"/> in three flat steps (1, 0.6, 0.3, then 0): the same steps as the shaders
        /// (NucleoCommon NucleoDepthFade), never a smooth gradient. Out of the water (negative depth): 0.</summary>
        public static float DepthFade(float depth, float fadeDepth)
        {
            if (depth < 0f) return 0f;
            float f = 1f - depth / Mathf.Max(0.1f, fadeDepth);
            return f > 0.66f ? 1f : f > 0.33f ? 0.6f : f > 0f ? 0.3f : 0f;
        }

        /// <summary>True when <paramref name="y"/> is under a surface at <paramref name="surfaceY"/> (null: no water).</summary>
        public static bool Under(float y, float? surfaceY) => surfaceY.HasValue && y < surfaceY.Value;

        /// <summary>Bubbles released by <paramref name="kick"/> (strength: landing speed m/s for a landing, the puff's
        /// scale for dust, unused otherwise), <paramref name="roll"/> a 0-1 draw for the footstep's chances. Zero when
        /// the point is not under water or the look is off.</summary>
        public static int Bubbles(UnderwaterLook u, WaterKick kick, float strength, float roll, bool underwater)
        {
            if (u == null || !u.on || !underwater) return 0;
            switch (kick)
            {
                case WaterKick.Step:
                    if (roll >= u.stepShare) return 0;
                    return u.stepBubblesMin + Mathf.FloorToInt(roll / Mathf.Max(1e-4f, u.stepShare) * (u.stepBubblesMax - u.stepBubblesMin + 0.999f));
                case WaterKick.Land: return Mathf.Clamp(Mathf.RoundToInt(strength * u.landBubblesPerSpeed), 1, Mathf.Max(1, u.landBubblesMax));
                case WaterKick.Hit: return u.hitBubbles;
                case WaterKick.Hurt: return u.hurtBubbles;
                case WaterKick.Dust: return Mathf.Max(1, Mathf.RoundToInt(u.dustBubbles * Mathf.Clamp(strength, 0.2f, 2f)));
            }
            return 0;
        }

        /// <summary>Silt clumps stirred off the floor by <paramref name="kick"/> (strength as in <see cref="Bubbles"/>);
        /// hits and hurts stir none (they happen in the water, not on the floor). Zero out of the water.</summary>
        public static int Silt(UnderwaterLook u, WaterKick kick, float strength, float roll, bool underwater)
        {
            if (u == null || !u.on || !underwater) return 0;
            switch (kick)
            {
                case WaterKick.Step: return roll < u.siltStepShare ? u.siltStepClumps : 0;
                case WaterKick.Land:
                    if (strength < u.siltLandSpeed) return 0;
                    return Mathf.Min(u.siltMax, u.siltBase + Mathf.RoundToInt((strength - u.siltLandSpeed) * u.siltPerSpeed));
                case WaterKick.Dust: return Mathf.Min(u.siltMax, Mathf.Max(1, Mathf.RoundToInt(u.siltDust * Mathf.Clamp(strength, 0.2f, 2f))));
            }
            return 0;
        }

        /// <summary>Sideways offset (m) of the golem's outline at height <paramref name="y"/> and time
        /// <paramref name="t"/>, snapped to whole pixels of <paramref name="texel"/> m, never past
        /// <paramref name="pixels"/>: the same formula as NucleoToon's ApplyWaterWobble.</summary>
        public static float Wobble(float y, float t, float pixels, float length, float speed, float texel)
        {
            if (pixels <= 0f || texel <= 0f) return 0f;
            float k = 2f * Mathf.PI / Mathf.Max(0.1f, length);
            float raw = pixels * texel * Mathf.Sin(y * k + t * speed);
            return Mathf.Round(raw / texel) * texel;
        }

        /// <summary>Swing of the golem's wobble (pixels) <paramref name="sinceSplash"/> seconds after he broke the
        /// surface: the stronger swing at first, easing down to the steady one; 0 out of the water.</summary>
        public static float WobblePixels(UnderwaterLook u, bool inWater, float sinceSplash)
        {
            if (u == null || !u.on || !inWater) return 0f;
            if (sinceSplash >= 0f && sinceSplash < u.splashWobbleTime)
                return Mathf.Lerp(u.splashWobblePixels, u.wobblePixels, sinceSplash / Mathf.Max(0.01f, u.splashWobbleTime));
            return u.wobblePixels;
        }

        /// <summary>Highest centre a drifting jelly of the mid band may have so that the top of its bob
        /// (<paramref name="bob"/> m up, the bell <paramref name="halfSize"/> m above its centre) stays
        /// <paramref name="margin"/> m under the lowest open surface of the room (<paramref name="surfaceY"/>).</summary>
        public static float DriftJellyCeiling(float surfaceY, float halfSize, float bob, float margin) =>
            surfaceY - margin - halfSize - bob;
    }

    /// <summary>When the golem lets a few bubbles go by himself under water: after an uneven wait in [min, max] (from a
    /// seeded hash, so captures repeat), a small burst. Out of the water it waits again from the start.</summary>
    public sealed class BubbleClock
    {
        float wait = -1f, t; int n;

        /// <summary>Steps the clock; returns how many bubbles to release now (usually 0).</summary>
        public int Step(UnderwaterLook u, bool underwater, float dt)
        {
            if (u == null || !u.on || !underwater) { wait = -1f; t = 0f; return 0; }
            if (wait < 0f) { wait = Next(u); t = 0f; }
            t += dt;
            if (t < wait) return 0;
            int count = u.idleBubblesMin + Mathf.FloorToInt(Roll(n, 7) * (u.idleBubblesMax - u.idleBubblesMin + 0.999f));
            wait = Next(u); t = 0f;
            return count;
        }

        float Next(UnderwaterLook u) { n++; return Mathf.Lerp(u.idleEveryMin, u.idleEveryMax, Roll(n, 3)); }

        static float Roll(int i, int salt) => Mathf.Abs(Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f) % 1f;
    }
}
