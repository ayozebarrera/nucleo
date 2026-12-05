using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The friend's chalk map of the descent on the rock behind his awning (design/narrativa/mundo-vivo.md C.2): pixel
    /// art on the game's own pixel (24 to the metre), one pixel wide strokes like the drawings on the rope. A vertical
    /// crack with the chasm's mouth at the top; one band per cured zone, top to bottom in the order of the descent, each
    /// a short stroke with a small mark in its chalk colour; the core as an amber ring at the foot.
    /// </summary>
    public static class ChalkMap
    {
        /// <summary>The white chalk of the line (bone, from the UI kit's light tones).</summary>
        public const string Line = "f2e8d0";
        /// <summary>The core's amber.</summary>
        public const string Core = "f5b45c";
        /// <summary>Rows before the first band (the mouth) and rows per band.</summary>
        public const int Top = 6, Band = 6;

        /// <summary>The map as one alpha mask per chalk colour: <paramref name="bands"/> holds, per band, its colour or
        /// null (that zone not cured yet).</summary>
        public static List<(Texture2D mask, string colour)> Draw(int w, int h, string[] bands, bool core)
        {
            var inks = new Dictionary<string, Color32[]>();
            void Px(string colour, int x, int row)
            {
                if (x < 0 || x >= w || row < 0 || row >= h) return;
                if (!inks.TryGetValue(colour, out var px)) inks[colour] = px = new Color32[w * h];
                px[(h - 1 - row) * w + x] = new Color32(255, 255, 255, 255);
            }
            int mid = w / 2;
            // the mouth: a V opening up
            for (int i = 0; i <= 4; i++) { Px(Line, mid - 4 + i, i); Px(Line, mid + 4 - i, i); }
            // the crack, a little jagged
            int bottom = Mathf.Min(h - 6, Top + Band * Mathf.Max(1, bands?.Length ?? 0));
            for (int row = 4; row <= bottom; row++) Px(Line, mid + ((row / 5) % 3 == 1 ? 1 : 0), row);
            if (bands != null)
                for (int b = 0; b < bands.Length; b++)
                {
                    if (string.IsNullOrEmpty(bands[b])) continue;
                    int row = Top + b * Band + Band / 2;
                    for (int x = mid - 6; x <= mid + 6; x++) if (x != mid) Px(bands[b], x, row + ((x + b) % 5 == 0 ? -1 : 0));
                    // its mark on the left: a small diamond
                    int gx = 2;
                    Px(bands[b], gx + 1, row - 1); Px(bands[b], gx, row); Px(bands[b], gx + 2, row); Px(bands[b], gx + 1, row + 1);
                }
            if (core)
            {
                int cy = bottom + 3;
                foreach (var (dx, dy) in new[] { (-1, -2), (0, -2), (1, -2), (-2, -1), (2, -1), (-2, 0), (2, 0), (-2, 1), (2, 1), (-1, 2), (0, 2), (1, 2) })
                    Px(Core, mid + dx, cy + dy);
                Px(Core, mid, cy);
            }
            var list = new List<(Texture2D, string)>();
            foreach (var kv in inks)
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Chalk_" + kv.Key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(kv.Value); tex.Apply(false, true);
                list.Add((tex, kv.Key));
            }
            return list;
        }
    }
}
