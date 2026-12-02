using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>One material of a biome: a 4-band toon ramp from the palette, optional leaf silhouette, glow, sway.</summary>
    [Serializable]
    public sealed class BiomeMaterial
    {
        /// <summary>Name the slots use.</summary>
        public string name;
        /// <summary>Shadow, mid, light, high (hex).</summary>
        public string[] colors = Array.Empty<string>();
        /// <summary>Leaf silhouette mask: "", "leaf", "bush", "grass" or "flower".</summary>
        public string mask = "";
        /// <summary>Emission colour (hex, "" for none) and strength.</summary>
        public string emission = ""; public float emissionK;
        /// <summary>Wind sway amplitude.</summary>
        public float sway;
        /// <summary>Moss amount on top faces.</summary>
        public float moss;
        /// <summary>No outline (soft foliage).</summary>
        public bool noOutline;
        /// <summary>Rim light toward the room's opening (0 none; background silhouettes use 0.6-1).</summary>
        public float rim;
        /// <summary>Depth band ("", "mid", "back", "far"; design/arte/capas-de-vida.md): a band material takes its moss
        /// from its own ramp (a lighter top in the same hue), so no band shows another band's green.</summary>
        public string band = "";
    }

    /// <summary>One slot of the layer contract (design/arte/capas-de-vida.md): which models, which material, how many.</summary>
    [Serializable]
    public sealed class BiomeSlot
    {
        /// <summary>Slot id, e.g. "mid.trees".</summary>
        public string slot;
        /// <summary>Model names (third-party .obj.txt); empty for procedural slots.</summary>
        public string[] models = Array.Empty<string>();
        /// <summary>Main material and the one for leaves/grass parts of multi-material models ("" = same).</summary>
        public string material = "", leaves = "";
        /// <summary>Density multiplier (0 = empty on purpose).</summary>
        public float density = 1f;
        /// <summary>Height range (m).</summary>
        public float minH = 1f, maxH = 2f;
        /// <summary>Why it is the way it is (designer note).</summary>
        public string note = "";
    }

    /// <summary>A biome file (Assets/Nucleo/Data/Biomes/*.json): atmosphere, materials and every slot of the contract.</summary>
    [Serializable]
    public sealed class BiomeDef
    {
        /// <summary>Id and display name.</summary>
        public string id, name;
        /// <summary>Haze colour, opening glow colour and strength, waterfall colour, falling-leaf colour.</summary>
        public string fog = "5fb3a3", opening = "c9fff0", water = "a6eedf", leaf = "3e8c3a";
        /// <summary>Background palette (hex): everything behind the play plane snaps to it, one hue family for every
        /// depth band (design/arte/capas-de-vida.md). Empty = the full palette.</summary>
        public string[] backPalette = Array.Empty<string>();
        /// <summary>Opening glow strength.</summary>
        public float openingIntensity = 0.32f;
        /// <summary>A world state (a key) that lights every room of the biome, as if it had the light flag: shafts and
        /// spores (the forest's CORAZON, design/zonas/bosque-hundido-m3.md). Empty = none.</summary>
        public string litByKey = "";
        /// <summary>Materials.</summary>
        public BiomeMaterial[] materials = Array.Empty<BiomeMaterial>();
        /// <summary>Slots.</summary>
        public BiomeSlot[] slots = Array.Empty<BiomeSlot>();

        /// <summary>The slot with that id, or an empty one (density 0) so a missing slot is visible as nothing.</summary>
        public BiomeSlot Slot(string id)
        {
            foreach (var s in slots) if (s != null && s.slot == id) return s;
            return new BiomeSlot { slot = id, density = 0f };
        }

        /// <summary>Every slot id the contract requires (design/arte/capas-de-vida.md).</summary>
        public static readonly string[] Contract =
        {
            "far.trees", "far.opening", "far.rays", "back.wall", "back.floor",
            "mid.trees", "mid.bushes", "mid.boulders", "mid.falls",
            "ceil.stalactites", "ceil.lianas", "ceil.grass", "ceil.roots", "ceil.moss",
            "ground.soil", "ground.stones", "ground.roots",
            "play.plants", "play.back", "play.accents", "play.glow", "play.stones",
            "near.big", "near.plants", "near.stones",
            "air.fireflies", "air.leaves", "air.drips", "air.fog",
        };

        /// <summary>Contract slots this biome does not define (should be empty).</summary>
        public List<string> MissingSlots()
        {
            var missing = new List<string>();
            foreach (var c in Contract) if (Array.Find(slots, s => s != null && s.slot == c) == null) missing.Add(c);
            return missing;
        }
    }
}
