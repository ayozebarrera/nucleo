using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>A four-step colour ramp (shadow, mid, light, high) of a toon material, hex without '#'.</summary>
    [Serializable]
    public sealed class HumanRamp
    {
        /// <summary>Shadow, mid, light, high (hex).</summary>
        public string[] colors = Array.Empty<string>();

        /// <summary>A ramp from four hex colours.</summary>
        public static HumanRamp Of(string shadow, string mid, string light, string high) => new() { colors = new[] { shadow, mid, light, high } };
    }

    /// <summary>
    /// How a code-built human walks and stands (Assets/Nucleo/Scripts/World/HumanKit.cs). Angles in degrees, lengths in
    /// metres. The defaults are the friend's gait (World/Friend.cs), so a missing field walks like him.
    /// </summary>
    [Serializable]
    public sealed class HumanGait
    {
        /// <summary>Walking speed on a routine (m/s) and when fleeing home.</summary>
        public float walkSpeed = 2.4f, fleeSpeed = 3f;
        /// <summary>Thigh swing either side of vertical, and how far the knee folds on the swing.</summary>
        public float stride = 26f, kneeLift = 46f;
        /// <summary>Arm counter-swing and the elbow bend while walking.</summary>
        public float armSwing = 22f, elbow = 24f;
        /// <summary>Hip dip at each footfall (m) and an extra hop on each step (m; a child's bounce).</summary>
        public float bob = 0.03f, bounce = 0f;
        /// <summary>Walk cycles per metre walked x 2 (the friend's 2.4 rad per metre over pi).</summary>
        public float cadence = 2.4f;
        /// <summary>Standing lean of the spine (negative: forward) and the stoop of an old back (forward, added).</summary>
        public float lean = -2f, stoop = 0f;
        /// <summary>Breathing period (s) and weight-shift period (s) when standing.</summary>
        public float breathSeconds = 3.6f, shiftSeconds = 7.5f;

        /// <summary>The friend's gait.</summary>
        public static HumanGait Friend => new();
    }

    /// <summary>
    /// A villager's look and gait (Assets/Nucleo/Data/prologo.json, <c>villagers.profiles</c>): height and build, hair,
    /// clothes, what they carry, the palette and how they move. Built by Assets/Nucleo/Scripts/World/Villager.cs.
    /// </summary>
    [Serializable]
    public sealed class HumanProfile
    {
        /// <summary>Hair styles.</summary>
        public static readonly string[] Hairs = { "short", "bun", "cap", "hood", "bald-beard", "braids" };
        /// <summary>Clothes.</summary>
        public static readonly string[] Clothes = { "apron-skirt", "long-tunic", "vest-shirt", "shawl" };
        /// <summary>Props held in a hand (empty: none).</summary>
        public static readonly string[] Props = { "", "basket", "broom", "lantern", "bucket", "sack", "cane" };
        /// <summary>Chores done standing (empty: none).</summary>
        public static readonly string[] Chores = { "", "sweep", "shutters", "well", "laundry", "watch" };

        /// <summary>Profile id (placements refer to it).</summary>
        public string id = "";
        /// <summary>Height to the top of the head (m).</summary>
        public float height = 1.7f;
        /// <summary>Girth of torso and limbs (1: the friend's), shoulder width (1: the friend's), head size relative to
        /// the body (1: an adult's; a child's is bigger), and the leg share of the height (0.52: an adult's).</summary>
        public float build = 1f, shoulders = 1f, head = 1f, legs = 0.52f;
        /// <summary>One of <see cref="Hairs"/>, <see cref="Clothes"/>, <see cref="Props"/>.</summary>
        public string hair = "short", clothes = "vest-shirt", prop = "";
        /// <summary>Colour ramps: skin, hair (or hood/cap), the main garment, the accent (apron, vest, shawl, sash),
        /// legs (trousers or skirt) and the prop.</summary>
        public HumanRamp skin = new(), hairColor = new(), main = new(), accent = new(), lower = new(), propColor = new();
        /// <summary>How they move.</summary>
        public HumanGait gait = new();

        /// <summary>Hue ranges no villager may wear (degrees): violet/magenta is the corruption (design/arte/pueblo.md),
        /// and the friend's teal scarf is his alone.</summary>
        public static readonly Vector2 Violet = new(255f, 335f), Teal = new(165f, 200f);

        /// <summary>Problems with this profile (empty when valid).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (string.IsNullOrEmpty(id)) e.Add("profile without id");
            string me = string.IsNullOrEmpty(id) ? "?" : id;
            if (height < 0.9f || height > 2.1f) e.Add($"{me}: height {height} outside 0.9-2.1 m");
            if (build < 0.7f || build > 1.6f) e.Add($"{me}: build {build} outside 0.7-1.6");
            if (shoulders < 0.7f || shoulders > 1.5f) e.Add($"{me}: shoulders {shoulders} outside 0.7-1.5");
            if (head < 0.8f || head > 1.6f) e.Add($"{me}: head {head} outside 0.8-1.6");
            if (legs < 0.4f || legs > 0.6f) e.Add($"{me}: legs {legs} outside 0.4-0.6");
            if (Array.IndexOf(Hairs, hair) < 0) e.Add($"{me}: unknown hair '{hair}'");
            if (Array.IndexOf(Clothes, clothes) < 0) e.Add($"{me}: unknown clothes '{clothes}'");
            if (Array.IndexOf(Props, prop ?? "") < 0) e.Add($"{me}: unknown prop '{prop}'");
            if (gait == null) e.Add($"{me}: no gait");
            else
            {
                if (gait.walkSpeed <= 0f || gait.fleeSpeed <= 0f) e.Add($"{me}: speeds must be positive");
                if (gait.cadence <= 0f) e.Add($"{me}: cadence must be positive");
            }
            void Ramp(string name, HumanRamp r, bool cloth)
            {
                if (r?.colors == null || r.colors.Length != 4) { e.Add($"{me}: {name} needs 4 colours"); return; }
                foreach (var hex in r.colors)
                {
                    if (!TryHex(hex, out var c)) { e.Add($"{me}: {name} bad colour '{hex}'"); continue; }
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    float deg = h * 360f;
                    if (s > 0.18f && v > 0.12f && deg >= Violet.x && deg <= Violet.y) e.Add($"{me}: {name} '{hex}' is violet (the corruption's colour)");
                    if (cloth && s > 0.35f && v > 0.2f && deg >= Teal.x && deg <= Teal.y) e.Add($"{me}: {name} '{hex}' is the friend's teal");
                }
            }
            Ramp("skin", skin, false); Ramp("hairColor", hairColor, true); Ramp("main", main, true);
            Ramp("accent", accent, true); Ramp("lower", lower, true);
            if (!string.IsNullOrEmpty(prop)) Ramp("propColor", propColor, true);
            return e;
        }

        /// <summary>Parses "rrggbb" (or "#rrggbb").</summary>
        public static bool TryHex(string hex, out Color c)
        {
            c = Color.black;
            if (string.IsNullOrEmpty(hex)) return false;
            if (hex[0] == '#') hex = hex.Substring(1);
            if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)) return false;
            c = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
            return true;
        }
    }
}
