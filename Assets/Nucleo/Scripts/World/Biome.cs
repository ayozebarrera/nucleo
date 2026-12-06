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
        /// <summary>Hanging strands under water sway in a slow current (bajo-agua): sideways swing (m) per m below their
        /// hanging point, a wave running down them (NucleoToon _Current). 0 = still.</summary>
        public float current;
        /// <summary>Moss amount on top faces.</summary>
        public float moss;
        /// <summary>No outline (soft foliage).</summary>
        public bool noOutline;
        /// <summary>Rim light toward the room's opening (0 none; background silhouettes use 0.6-1).</summary>
        public float rim;
        /// <summary>Depth band ("", "mid", "back", "far"; design/arte/capas-de-vida.md): a band material takes its moss
        /// from its own ramp (a lighter top in the same hue), so no band shows another band's green.</summary>
        public string band = "";
        /// <summary>Iridescent edge light along the facets (NucleoToon _Iris; meshes from ProcMesh.FlatEdges, the Lagos'
        /// crystals, arte-zonas 2026-12-05): strength (0 off) and the three hues (facets turned left, toward the camera,
        /// turned right); empty keeps the shader's pink, cyan and mint.</summary>
        public float iris; public string[] irisColors = Array.Empty<string>();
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
        /// <summary>Random turn of each model (degrees either way); -1 = the legacy spread (any angle). Buildings use a
        /// few degrees so their fronts face the camera.</summary>
        public float yawJitter = -1f;
        /// <summary>Only in rooms open to the sky (RoomDef.sky): the village's houses and street clutter are not dressed
        /// inside the laboratory cell.</summary>
        public bool skyOnly;
        /// <summary>Never stretched to fill a tall room (trees may grow a tall trunk; houses keep their proportions).</summary>
        public bool keepHeight;
        /// <summary>Part of the room's width the slot may use (0-1 of the width, from the left): the village is on the
        /// left of P3 only. Default: all of it.</summary>
        public float xFrom = 0f, xTo = 1f;
        /// <summary>Raise (m) of the slot's pieces over where they would stand (air.underglow: the Pozo's ember glows show
        /// over the mid band's hill, arte-final). Default 0.</summary>
        public float lift;
    }

    /// <summary>A single building set by hand in a background band (the village's bell tower and the laboratory's tower):
    /// which model, in which room scene, where (x, depth), how tall, in which material family.</summary>
    [Serializable]
    public sealed class BiomeLandmark
    {
        /// <summary>Model name and the room scene it belongs to ("" = every room open to the sky).</summary>
        public string model, scene = "";
        /// <summary>Material family: each model group takes "&lt;material&gt;.&lt;group&gt;", else the material itself.</summary>
        public string material = "farHouse";
        /// <summary>Room-space x, depth z, height (m) and turn (degrees).</summary>
        public float x, z = 10f, height = 8f, yaw;
    }

    /// <summary>A mountain crest of the Lejos band (rooms open to the sky): a ridge line with snow over its peaks.</summary>
    [Serializable]
    public sealed class BiomeRidge
    {
        /// <summary>Body and snow materials.</summary>
        public string material, snow;
        /// <summary>Depth, lowest crest height over the room's ground, peak amplitude, noise frequency along x, height
        /// over the ground above which the crest carries snow.</summary>
        public float z = 16f, baseY = 4f, amp = 6f, freq = 0.06f, snowLine = 8f;
        /// <summary>Tree crowns along the crest (a wooded hill): crown radius in metres, 0 = a bare crest.</summary>
        public float crowns;
    }

    /// <summary>A grove of soft round-canopy trees (the cave's procedural trees) in a background band of one room scene:
    /// the valley's woods between and behind the village's houses.</summary>
    [Serializable]
    public sealed class BiomeGrove
    {
        /// <summary>Room scene ("" = every open-sky room), band (0 Medio, 1 Fondo), how many, room-width share it spans.</summary>
        public string scene = ""; public int band = 1, count = 4; public float xFrom = 0f, xTo = 1f;
        /// <summary>Tree heights (m), bark and canopy materials, procedural kinds ("round", "lean", "tall").</summary>
        public float minH = 4f, maxH = 7f; public string material = "midBark", leaves = "midLeaves";
        public string[] kinds = { "round", "lean" };
    }

    /// <summary>A rise of a background band's ground in one room scene (the village climbing its slope toward the bell
    /// tower): a smooth bump of <c>height</c> metres centred on <c>x</c>, <c>width</c> metres to each side.</summary>
    [Serializable]
    public sealed class BiomeRise
    {
        /// <summary>Room scene and band (0 Medio, 1 Fondo).</summary>
        public string scene = ""; public int band = 1;
        /// <summary>Centre, half-width and height (m).</summary>
        public float x, width = 12f, height = 3f;
    }

    /// <summary>Colours a room scene adds to the biome's background palette (arte-final, 2026-12-05: N3's heart keeps its
    /// white-yellow to crimson ramp in the far band instead of snapping to the zone's muted reds).</summary>
    [Serializable]
    public sealed class BiomeScenePalette
    {
        /// <summary>Room scene and the colours (hex) it adds.</summary>
        public string scene = ""; public string[] add = Array.Empty<string>();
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
        /// <summary>Colours some room scenes add to <see cref="backPalette"/> (empty: none).</summary>
        public BiomeScenePalette[] scenePalettes = Array.Empty<BiomeScenePalette>();
        /// <summary>The background palette of a room of <paramref name="scene"/>: the biome's plus that scene's additions.</summary>
        public string[] BackPaletteFor(string scene)
        {
            if (string.IsNullOrEmpty(scene) || scenePalettes == null) return backPalette;
            foreach (var sp in scenePalettes)
                if (sp != null && sp.scene == scene && sp.add != null && sp.add.Length > 0)
                {
                    var all = new string[backPalette.Length + sp.add.Length];
                    backPalette.CopyTo(all, 0); sp.add.CopyTo(all, backPalette.Length);
                    return all;
                }
            return backPalette;
        }
        /// <summary>Colour (hex) and strength of the light shafts (far.rays, and the rays under ceil.crystals); empty
        /// keeps the cave's warm green shafts (the Lagos by day: the crystals' pale turquoise, lagos-dia).</summary>
        public string rays = ""; public float raysIntensity = 0.07f;
        /// <summary>Opening glow strength.</summary>
        public float openingIntensity = 0.32f;
        /// <summary>Height of the far.opening glow in caves, as a share of the room's height (arte-zonas 2026-12-05: the
        /// Aguas' surface far above sits at the top). Default 0.55, slightly above the middle.</summary>
        public float openingHeight = 0.55f;
        /// <summary>Colour (hex) and strength of the stepped halo round each glowing piece of the biome (arte-zonas
        /// 2026-12-05: the Lagos' ceiling and vault crystals, the Aguas' algae); empty or 0 = no halos.</summary>
        public string halo = ""; public float haloK = 0f;
        /// <summary>Colour (hex) of the air's motes (air.fireflies); empty keeps the cave's green-yellow fireflies
        /// (arte-zonas 2026-12-05: the Aguas' slow pale motes).</summary>
        public string motes = "";
        /// <summary>How the biome's iridescent crystals live (arte-zonas 2026-12-05, the Lagos "vibrate"): pulse, shimmer,
        /// glint and hum, all stepped (Nucleo.Rendering.CrystalLifeDef). Absent or all zero: the crystals are still.</summary>
        public Nucleo.Rendering.CrystalLifeDef crystalLife = new();
        /// <summary>Molten falls (salas-flojas-4, F3 the forge): colour (hex) and strength of the stepped additive glow
        /// round a room scene's own falls (mid.falls density 2 or more) and over its braziers; empty = none. Point light
        /// on screen instead of raising the room's exposure (capped at 1.4 by RoomArtDayTests).</summary>
        public string fallGlow = ""; public float fallGlowK = 0f;
        /// <summary>Round, tapering stalactites (a smooth lathe, ProcMesh.Spire) instead of the faceted spikes, which read
        /// as rectangular bars hanging from the roof (Aguas M4, salas-flojas-6). Default: the spikes.</summary>
        public bool softStalactites;
        /// <summary>Optional 4-band ramps (shadow, mid, light, high) of the room rock, its front faces and the far wall;
        /// empty keeps the cave's (La Grieta). <c>rockMoss</c> &lt; 0 keeps the default moss.</summary>
        public string[] rock = Array.Empty<string>(), rockFront = Array.Empty<string>(), rockBack = Array.Empty<string>();
        /// <summary>Optional ramp (shadow, mid, light, high) of the dark rock under floating platforms and banks; empty keeps
        /// the game's.</summary>
        public string[] rockDark = Array.Empty<string>();
        /// <summary>Moss colours (shadow, mid, light) on the top faces of every material of the biome; empty = cave green.</summary>
        public string[] moss = Array.Empty<string>();
        /// <summary>Moss on the rock (-1 = default).</summary>
        public float rockMoss = -1f;
        /// <summary>Optional grass colours (deep, dark, mid, light, tip); empty keeps the cave's.</summary>
        public string[] grass = Array.Empty<string>();
        /// <summary>Grass amount (1 = the cave's carpet; 0.2 = tufts between cobbles).</summary>
        public float grassDensity = 1f;
        /// <summary>Key light (sun or moon) colour and strength.</summary>
        public string sun = "fff1d6"; public float sunIntensity = 1.2f;
        /// <summary>Sky of rooms open to the sky (RoomDef.sky): four colours, top to horizon, and how many stars.</summary>
        public string[] sky = Array.Empty<string>(); public int stars;
        /// <summary>How this biome's deep water moves (waves, foam, caustics, shade, rings); absent keeps the defaults.</summary>
        public Nucleo.Gameplay.WaterLook waterLook = new();
        /// <summary>Being under the water, felt (bajo-agua): bubbles, silt, caustics, specks. Off
        /// unless the biome's json turns it on.</summary>
        public Nucleo.Gameplay.UnderwaterLook underwater = new();
        /// <summary>Sky gradient (NucleoLight mode 8): room heights of the horizon|low, low|high and high|top band
        /// edges, then how ragged the edges are (m). Empty = no gradient (the far wall in the sky ramp).</summary>
        public float[] skySteps = Array.Empty<float>();
        /// <summary>The low mist, chimney smoke and moth colours of open-sky rooms; empty keeps the night village's.</summary>
        public string mist = "", smoke = "", moth = "";
        /// <summary>The night sky of open-sky rooms: moon, cloud groups and stars (NightSky; cielo, audit row 10).</summary>
        public NightSkyLook nightSky = new();
        /// <summary>How much of the screen-edge darkening the background is spared (0 = all of it, 1 = none): a wide
        /// flat sky snapped to the palette after the vignette shows its rings.</summary>
        public float backVignetteCut;
        /// <summary>Music and ambience clip names ("" = the cave's).</summary>
        public string music = "", ambience = "";
        /// <summary>A world state (a key) that lights every room of the biome, as if it had the light flag: shafts and
        /// spores (the forest's CORAZON, design/zonas/bosque-hundido-m3.md). Empty = none.</summary>
        public string litByKey = "";
        /// <summary>Materials.</summary>
        public BiomeMaterial[] materials = Array.Empty<BiomeMaterial>();
        /// <summary>Slots.</summary>
        public BiomeSlot[] slots = Array.Empty<BiomeSlot>();
        /// <summary>Hand-set buildings of the background bands (rooms open to the sky).</summary>
        public BiomeLandmark[] landmarks = Array.Empty<BiomeLandmark>();
        /// <summary>Mountain crests of the Lejos band (rooms open to the sky).</summary>
        public BiomeRidge[] ridges = Array.Empty<BiomeRidge>();
        /// <summary>Rises of the background bands' ground, per room scene.</summary>
        public BiomeRise[] rises = Array.Empty<BiomeRise>();
        /// <summary>Groves of round-canopy trees in the background bands (rooms open to the sky).</summary>
        public BiomeGrove[] groves = Array.Empty<BiomeGrove>();
        /// <summary>Leafy material for ivy on the street's house fronts and the bushes at their feet ("" = none).</summary>
        public string ivy = "";
        /// <summary>Colour (hex) of the fog banks drifting along the floor (air.fog); "" keeps the cave's pale teal. A zone
        /// of another family sets its own, or the banks read as turquoise pools on its floor (Hornos, salas-flojas).</summary>
        public string fogBank = "";
        /// <summary>Ramp (shadow, mid, light, high) of the climbing vines' strands once alive; empty keeps the cave's green.
        /// Their leaves take the biome's "fern" material: a zone's vines belong to it (burnt roots in Hornos).</summary>
        public string[] vine = Array.Empty<string>();
        /// <summary>Climbing vines' leaves: spacing and size against the cave's (1), and the strands' thickness. Small
        /// leaves at the cave's spacing, each with its rim of light, read as a column of orange speckle in the forge (F3,
        /// salas-flojas-7): Hornos has few, larger leaves on thicker burnt roots. 0 spacing = no leaves.</summary>
        public float vineLeafStep = 1f, vineLeafSize = 1f, vineWidth = 1f;
        /// <summary>Floating platforms stand on a carved column of the stone people (ProcMesh.RuinColumn, the biome's
        /// "carved" material) instead of a worn rock pillar, whose flared lit side read as a pale arc falling from the
        /// platform to the floor (R8, salas-flojas-7). Default: the rock pillar.</summary>
        public bool supportColumns;

        /// <summary>The slot with that id, or an empty one (density 0) so a missing slot is visible as nothing.</summary>
        public BiomeSlot Slot(string id) => Find(id) ?? new BiomeSlot { slot = id, density = 0f };

        /// <summary>The slot with that id, or null. A slot id may carry a room scene ("play.plants@calles"): it then
        /// replaces the plain slot in the rooms of that scene only (RoomView.Slot).</summary>
        public BiomeSlot Find(string id)
        {
            foreach (var s in slots) if (s != null && s.slot == id) return s;
            return null;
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
