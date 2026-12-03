using System;
using System.Collections.Generic;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>One look direction for a biome (Resources/variantes-lagos.json): a patch over the biome file. Empty strings,
    /// empty arrays and negative numbers keep the biome's own value; materials and slots replace the biome's entry of the
    /// same name (or are added); a light with a biome id replaces that biome's ZoneLight block.</summary>
    [Serializable]
    public sealed class LakeVariantDef
    {
        /// <summary>Variant id ("B", "C") and the biome it patches.</summary>
        public string id, biome = "lagos";
        /// <summary>One-line description (designer note).</summary>
        public string note;
        /// <summary>Haze, opening, waterfall/water and falling-leaf colours, key light colour ("" keeps).</summary>
        public string fog = "", opening = "", water = "", leaf = "", sun = "";
        /// <summary>Opening strength, grass amount, key light strength (negative keeps); rock moss (below -1 keeps).</summary>
        public float openingIntensity = -1f, grassDensity = -1f, sunIntensity = -1f, rockMoss = -2f;
        /// <summary>Palettes and ramps (empty keeps).</summary>
        public string[] backPalette = Array.Empty<string>(), rock = Array.Empty<string>(), rockFront = Array.Empty<string>(),
            rockBack = Array.Empty<string>(), moss = Array.Empty<string>(), grass = Array.Empty<string>();
        /// <summary>Ramp (shadow, mid, light, high) of the dark rock under floating platforms and banks (empty keeps).</summary>
        public string[] rockDark = Array.Empty<string>();
        /// <summary>Materials and slots that replace (by name / slot id) or extend the biome's.</summary>
        public BiomeMaterial[] materials = Array.Empty<BiomeMaterial>();
        public BiomeSlot[] slots = Array.Empty<BiomeSlot>();
        /// <summary>Zone light replacing the biome's block (ignored when its biome id is empty).</summary>
        public ZoneLightDef light;
    }

    /// <summary>The variants file.</summary>
    [Serializable]
    public sealed class LakeVariantFile
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Every variant.</summary>
        public LakeVariantDef[] variants = Array.Empty<LakeVariantDef>();
    }

    /// <summary>Dev-only look comparison of the Lagos Turquesa (A/B/C, developer 2026-12-03): <c>-nucleoArtVariant B|C</c>
    /// patches the lagos biome and its zone light from Resources/variantes-lagos.json. Without the flag (or with A)
    /// nothing changes. Removable: this file, the json and three one-line hooks in ZoneGame.</summary>
    public static class LakeArtVariant
    {
        static bool loaded;
        static LakeVariantDef active;

        /// <summary>The id given after <c>-nucleoArtVariant</c>, or "" (A).</summary>
        public static string FlagValue(string[] args)
        {
            int i = Array.IndexOf(args, "-nucleoArtVariant");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }

        /// <summary>The variant with that id in the JSON, or null.</summary>
        public static LakeVariantDef Find(string json, string id)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id)) return null;
            var file = JsonUtility.FromJson<LakeVariantFile>(json);
            if (file?.variants == null) return null;
            foreach (var v in file.variants) if (v != null && string.Equals(v.id, id, StringComparison.OrdinalIgnoreCase)) return v;
            return null;
        }

        /// <summary>The active variant (from the command line), or null for A.</summary>
        public static LakeVariantDef Active
        {
            get
            {
                if (loaded) return active;
                loaded = true;
                var id = FlagValue(Environment.GetCommandLineArgs());
                if (id == "" || id.Equals("A", StringComparison.OrdinalIgnoreCase)) return null;
                var ta = Resources.Load<TextAsset>("variantes-lagos");
                active = Find(ta != null ? ta.text : null, id);
                if (active == null) Debug.LogWarning($"[LakeArtVariant] unknown variant '{id}'");
                else Debug.Log($"[LakeArtVariant] variant {active.id} on biome {active.biome}");
                return active;
            }
        }

        /// <summary>Patches a freshly parsed biome when the active variant targets it.</summary>
        public static void Apply(BiomeDef def) => Apply(def, Active);

        /// <summary>Patches <paramref name="def"/> with <paramref name="v"/> (no-op when null or another biome).</summary>
        public static void Apply(BiomeDef def, LakeVariantDef v)
        {
            if (def == null || v == null || v.biome != def.id) return;
            if (!string.IsNullOrEmpty(v.fog)) def.fog = v.fog;
            if (!string.IsNullOrEmpty(v.opening)) def.opening = v.opening;
            if (!string.IsNullOrEmpty(v.water)) def.water = v.water;
            if (!string.IsNullOrEmpty(v.leaf)) def.leaf = v.leaf;
            if (!string.IsNullOrEmpty(v.sun)) def.sun = v.sun;
            if (v.openingIntensity >= 0f) def.openingIntensity = v.openingIntensity;
            if (v.grassDensity >= 0f) def.grassDensity = v.grassDensity;
            if (v.sunIntensity >= 0f) def.sunIntensity = v.sunIntensity;
            if (v.rockMoss >= -1f) def.rockMoss = v.rockMoss;
            if (v.backPalette is { Length: > 0 }) def.backPalette = v.backPalette;
            if (v.rock is { Length: > 0 }) def.rock = v.rock;
            if (v.rockFront is { Length: > 0 }) def.rockFront = v.rockFront;
            if (v.rockBack is { Length: > 0 }) def.rockBack = v.rockBack;
            if (v.moss is { Length: > 0 }) def.moss = v.moss;
            if (v.grass is { Length: > 0 }) def.grass = v.grass;
            if (v.materials is { Length: > 0 })
            {
                var list = new List<BiomeMaterial>(def.materials);
                foreach (var m in v.materials)
                {
                    int i = list.FindIndex(x => x != null && x.name == m.name);
                    if (i >= 0) list[i] = m; else list.Add(m);
                }
                def.materials = list.ToArray();
            }
            if (v.slots is { Length: > 0 })
            {
                var list = new List<BiomeSlot>(def.slots);
                foreach (var s in v.slots)
                {
                    int i = list.FindIndex(x => x != null && x.slot == s.slot);
                    if (i >= 0) list[i] = s; else list.Add(s);
                }
                def.slots = list.ToArray();
            }
        }

        static Color[] rockDarkOriginal;
        static readonly string[] RampProps = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh", "_MossShadow", "_MossMid", "_MossLight", "_StoneShadow", "_StoneMid", "_StoneLight" };

        /// <summary>Recolours the shared dark-rock material (platform supports) while the variant's biome is shown and puts
        /// the game's colours back for any other biome.</summary>
        public static void RockDark(Material m, string biomeId)
        {
            var v = Active;
            if (m == null || v == null || v.rockDark == null || v.rockDark.Length < 4) return;
            if (rockDarkOriginal == null)
            {
                rockDarkOriginal = new Color[RampProps.Length];
                for (int i = 0; i < RampProps.Length; i++) rockDarkOriginal[i] = m.GetColor(RampProps[i]);
            }
            // the ramp, its moss (the variant's, else the ramp's lighter steps) and its embedded stones (the ramp's own steps:
            // the default warm grey read as pink pillars under the pale crystal light)
            var mine = new[] { v.rockDark[0], v.rockDark[1], v.rockDark[2], v.rockDark[3],
                v.moss is { Length: >= 3 } ? v.moss[0] : v.rockDark[1], v.moss is { Length: >= 3 } ? v.moss[1] : v.rockDark[2],
                v.moss is { Length: >= 3 } ? v.moss[2] : v.rockDark[3], v.rockDark[0], v.rockDark[1], v.rockDark[2] };
            for (int i = 0; i < RampProps.Length; i++)
            {
                var c = rockDarkOriginal[i];
                if (biomeId == v.biome) ColorUtility.TryParseHtmlString("#" + mine[i], out c);
                m.SetColor(RampProps[i], c);
            }
        }

        /// <summary>Replaces the variant's biome light in the zone light file.</summary>
        public static void PatchLight(ZoneLightFile file)
        {
            var v = Active;
            if (file?.lights == null || v?.light == null || string.IsNullOrEmpty(v.light.biome)) return;
            int i = Array.FindIndex(file.lights, l => l != null && l.biome == v.light.biome);
            if (i >= 0) file.lights[i] = v.light;
            else { var a = new List<ZoneLightDef>(file.lights) { v.light }; file.lights = a.ToArray(); }
        }
    }
}
