using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>
    /// The limited palette of the pixel-art look (sRGB hex). Material ramps are picked from it and the composite snaps
    /// every final pixel to its nearest entry in OKLab. Grouped by use so a ramp reads as one family.
    /// </summary>
    public static class NucleoPalette
    {
        /// <summary>Sky bands, zenith to horizon, then cloud.</summary>
        public static readonly string[] Sky = { "3f8fd0", "5aa9de", "7dc0e8", "a2d4ef", "c9e8f4", "f4faf4" };
        /// <summary>Living grass, deep shadow to sunlit tip.</summary>
        public static readonly string[] Grass = { "1d4a2c", "2b6b35", "3e8c3a", "5ea83f", "8ac74b", "b7df72" };
        /// <summary>Foliage and distant blue-greens.</summary>
        public static readonly string[] Foliage = { "2a5a58", "3c7a6c", "5b9b85", "84b9a0", "aacfc0" };
        /// <summary>Water, deep to foam.</summary>
        public static readonly string[] Water = { "0e4f5c", "168089", "22a6a6", "4fd0c4", "a6eedf", "e8fff8" };
        /// <summary>Stone, dark to sunlit.</summary>
        public static readonly string[] Stone = { "26232c", "3f3b45", "5f5a5c", "837b75", "a99f8f", "cfc5ae" };
        /// <summary>Earth and soil.</summary>
        public static readonly string[] Earth = { "3a2921", "5a3d2b", "7f5738", "a6784b", "c99e68" };
        /// <summary>Cave darkness.</summary>
        public static readonly string[] Cave = { "110e17", "1c1924" };
        /// <summary>Warm light accents and flowers.</summary>
        public static readonly string[] Warm = { "f2d27a", "f5b45c", "d97a3e", "e89ab0" };
        /// <summary>Corruption: an unnatural violet-to-magenta layer over the world.</summary>
        public static readonly string[] Corrupt = { "1a0d1f", "2e1636", "4a2156", "6b2d78", "9c3c9e", "d055c9", "f29be6", "ffd6f7" };
        /// <summary>Deep corruption ('D'/'n', needs CARGA): near-black oxblood roots with a crimson glow, unmistakably
        /// not the magenta of the crust the golem can already purify (design/arte/corrupcion.md).</summary>
        public static readonly string[] DeepCorrupt = { "140a0e", "2a0d12", "4a1219", "7a1a22", "a8262c" };
        /// <summary>Mossy cave: deep green-black rock up to the lit yellow-green haze.</summary>
        public static readonly string[] MossCave = { "0b1a12", "1b2a24", "2f4438", "4f6b52", "7d9a6e", "a9c47a", "d4e3a0" };
        /// <summary>Teal haze and bioluminescence (docs/referencias/idea-grieta-final.png).</summary>
        public static readonly string[] Teal = { "0a1f22", "0f2b2e", "17434a", "1f5f63", "2f7f7a", "5fb3a3", "9fe0cf", "7ff5e1", "c8f07a" };
        /// <summary>Warm accents (flowers, sparks).</summary>
        public static readonly string[] WarmAccent = { "f2a65a", "e86f7c", "b45ad2" };
        /// <summary>Purification sparkle.</summary>
        public static readonly string[] Sparkle = { "fffbe3", "c9fff0" };

        /// <summary>Night village (the prologue, El Pueblo): moonlit indigo sky and stone, plaster and roofs under the moon.</summary>
        public static readonly string[] Night = { "0b1024", "111a33", "1a2747", "24365c", "2e4270", "3f5a8c", "6a84b8", "9fb4e8", "c9d8ff",
            "15151f", "262633", "3b3d4f", "5a5d70", "2c3348", "3f4862", "2e1a2a", "452436", "5e3040" };

        /// <summary>Every entry, in a stable order.</summary>
        public static string[] All()
        {
            var groups = new[] { Sky, Grass, Foliage, Water, Stone, Earth, Cave, Warm, Corrupt, DeepCorrupt, Sparkle, MossCave, Teal, WarmAccent, Night };
            int n = 0; foreach (var g in groups) n += g.Length;
            var all = new string[n]; int k = 0;
            foreach (var g in groups) foreach (var h in g) all[k++] = h;
            return all;
        }

        /// <summary>
        /// The biome's background palette: pixels farther than <paramref name="fromDepth"/> (view metres) snap to these
        /// (one hue family for all depth bands) unless the full palette is closer by more than <paramref name="tolerance"/>.
        /// An empty list turns it off.
        /// </summary>
        public static void PushBackPalette(string[] hex, float fromDepth, float tolerance = 0.004f, float vignetteCut = 0f)
        {
            var lab = new Vector4[32];
            var lin = new Vector4[32];
            int n = hex == null ? 0 : Mathf.Min(hex.Length, 32);
            for (int i = 0; i < n; i++)
            {
                Color c = Hex(hex[i]).linear;
                lin[i] = c;
                lab[i] = LinearToOklab(c);
            }
            Shader.SetGlobalVectorArray("_NucleoBackLab", lab);
            Shader.SetGlobalVectorArray("_NucleoBackLin", lin);
            Shader.SetGlobalInt("_NucleoBackCount", n);
            Shader.SetGlobalVector("_NucleoBackParams", new Vector4(fromDepth, tolerance, vignetteCut, 0f));
        }

        /// <summary>sRGB colour from a 6-digit hex string.</summary>
        public static Color Hex(string hex)
        {
            // cached: some callers ask every frame (an enemy's recolour, a boss's glow), and "#" + hex was garbage each time
            if (hex == null) { ColorUtility.TryParseHtmlString("#", out Color none); return none; }
            if (HexCache.TryGetValue(hex, out var cached)) return cached;
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            if (HexCache.Count < 4096) HexCache[hex] = c;
            return c;
        }
        static readonly System.Collections.Generic.Dictionary<string, Color> HexCache = new();

        /// <summary>OKLab of a linear-RGB colour (Björn Ottosson's matrices).</summary>
        public static Vector3 LinearToOklab(Color c)
        {
            float l = 0.4122214708f * c.r + 0.5363325363f * c.g + 0.0514459929f * c.b;
            float m = 0.2119034982f * c.r + 0.6806995451f * c.g + 0.1073969566f * c.b;
            float s = 0.0883024619f * c.r + 0.2817188376f * c.g + 0.6299787005f * c.b;
            l = Mathf.Pow(l, 1f / 3f); m = Mathf.Pow(m, 1f / 3f); s = Mathf.Pow(s, 1f / 3f);
            return new Vector3(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                               1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                               0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
        }

        /// <summary>Uploads the palette (OKLab + linear) and the sky bands as shader globals.</summary>
        public static void PushGlobals()
        {
            string[] all = All();
            var lab = new Vector4[96];
            var lin = new Vector4[96];
            for (int i = 0; i < all.Length && i < 96; i++)
            {
                Color c = Hex(all[i]).linear;
                lin[i] = c;
                lab[i] = LinearToOklab(c);
            }
            Shader.SetGlobalVectorArray("_NucleoPalLab", lab);
            Shader.SetGlobalVectorArray("_NucleoPalLin", lin);
            Shader.SetGlobalInt("_NucleoPalCount", Mathf.Min(all.Length, 96));
            var sky = new Vector4[6];
            for (int i = 0; i < 6; i++) sky[i] = Hex(Sky[i]).linear;
            Shader.SetGlobalVectorArray("_NucleoSky", sky);
        }
    }
}
