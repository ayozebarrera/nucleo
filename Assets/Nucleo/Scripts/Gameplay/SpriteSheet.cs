using System;
using System.Collections.Generic;
using System.Globalization;

namespace Nucleo.Gameplay
{
    /// <summary>One sprite of a <see cref="SpriteSheet"/>: its rows as written (top first) and its flags.</summary>
    public sealed class SpriteDef
    {
        /// <summary>Name after the <c>@</c>.</summary>
        public string name;
        /// <summary>Pixel rows, top first; one character per pixel ('.' transparent).</summary>
        public List<string> rows = new();
        /// <summary>Flags after the name (<c>outline</c>, <c>lock</c>, <c>map</c>, <c>over:base:x:y</c>).</summary>
        public List<string> flags = new();

        /// <summary>True if the sprite carries <paramref name="flag"/>.</summary>
        public bool Has(string flag) => flags.Contains(flag);
        /// <summary>Width of the widest row.</summary>
        public int Width { get { int w = 0; foreach (var r in rows) w = Math.Max(w, r.Length); return w; } }
        /// <summary>Number of rows.</summary>
        public int Height => rows.Count;
    }

    /// <summary>A sprite turned into pixels: 0xRRGGBBAA values, top row first.</summary>
    public sealed class SpritePixels
    {
        /// <summary>Size in pixels.</summary>
        public int w, h;
        /// <summary>Pixels, row-major from the top; 0 is transparent.</summary>
        public uint[] px;

        /// <summary>A transparent picture of that size.</summary>
        public SpritePixels(int w, int h) { this.w = w; this.h = h; px = new uint[w * h]; }
        /// <summary>The pixel at x, y (0 outside).</summary>
        public uint At(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0u : px[y * w + x];
    }

    /// <summary>
    /// The UI's hand-authored pixel sprites as text (Assets/Nucleo/Data/Resources/ui-sprites.txt): a palette of one
    /// character per colour and named sprites written one text row per pixel row. Pure parsing and pixel work, no Unity:
    /// <c>Nucleo.World.PixelUi</c> uploads the result. Flags: <c>outline</c> grows the sprite by 1 px with an ink rim;
    /// <c>over:base:x:y</c> draws it on a copy of another sprite; <c>lock</c> allows the carved-silhouette look
    /// (<see cref="Locked"/>); <c>map</c> marks a piece map (<see cref="PieceMap"/>), not a picture.
    /// </summary>
    public sealed class SpriteSheet
    {
        /// <summary>The ink of every outline (the kit's Ink), 0xRRGGBBAA.</summary>
        public const uint Ink = 0x0b0e0dff;
        /// <summary>Carved silhouette tones: the recess, its shadowed top-left rim and its lit bottom-right rim.</summary>
        public const uint LockFill = 0x35332dff, LockShade = 0x1c1b18ff, LockLip = 0x5a5648ff;

        readonly Dictionary<char, uint> palette = new();
        readonly Dictionary<string, SpriteDef> sprites = new();
        readonly List<string> order = new();

        /// <summary>Sprite names in file order.</summary>
        public IReadOnlyList<string> Names => order;
        /// <summary>The palette: character to 0xRRGGBBAA.</summary>
        public IReadOnlyDictionary<char, uint> Palette => palette;

        /// <summary>The sprite called <paramref name="name"/>, or null.</summary>
        public SpriteDef Find(string name) => name != null && sprites.TryGetValue(name, out var s) ? s : null;

        /// <summary>Parses the text format described in the data file's header.</summary>
        public static SpriteSheet Parse(string text)
        {
            var sheet = new SpriteSheet();
            SpriteDef cur = null;
            foreach (var raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("#", StringComparison.Ordinal)) continue;
                if (raw.StartsWith("= ", StringComparison.Ordinal))
                {
                    var p = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 3 && p[1].Length == 1 && uint.TryParse(p[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
                        sheet.palette[p[1][0]] = (rgb << 8) | 0xffu;
                    continue;
                }
                if (raw.StartsWith("@ ", StringComparison.Ordinal))
                {
                    var p = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    cur = new SpriteDef { name = p[1] };
                    for (int i = 2; i < p.Length; i++) cur.flags.Add(p[i]);
                    if (!sheet.sprites.ContainsKey(cur.name)) sheet.order.Add(cur.name);
                    sheet.sprites[cur.name] = cur;
                    continue;
                }
                string row = raw.TrimEnd();
                if (row.Length == 0) { cur = null; continue; }
                cur?.rows.Add(row);
            }
            return sheet;
        }

        /// <summary>Problems in the data: ragged rows, characters with no palette entry, bad or missing bases.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            foreach (var n in order)
            {
                var s = sprites[n];
                if (s.rows.Count == 0) { e.Add($"{n}: no rows"); continue; }
                foreach (var r in s.rows) if (r.Length != s.rows[0].Length) { e.Add($"{n}: ragged rows"); break; }
                if (s.Has("map")) continue;
                foreach (var r in s.rows)
                    foreach (char c in r) if (c != '.' && !palette.ContainsKey(c)) { e.Add($"{n}: unknown colour '{c}'"); goto next; }
                foreach (var f in s.flags)
                    if (f.StartsWith("over:", StringComparison.Ordinal))
                    {
                        var p = f.Split(':');
                        if (p.Length != 4 || Find(p[1]) == null || !int.TryParse(p[2], out _) || !int.TryParse(p[3], out _)) e.Add($"{n}: bad flag {f}");
                    }
                next:;
            }
            return e;
        }

        /// <summary>The pixels of <paramref name="name"/> with its flags applied (base, outline); null if unknown.
        /// <paramref name="swap"/> replaces palette characters before colouring (the vessel's glass).</summary>
        public SpritePixels Pixels(string name, Func<int, int, char, char> swap = null)
        {
            var s = Find(name);
            if (s == null || s.rows.Count == 0 || s.Has("map")) return null;
            var img = Raw(s, swap);
            foreach (var f in s.flags)
            {
                if (!f.StartsWith("over:", StringComparison.Ordinal)) continue;
                var p = f.Split(':');
                var b = p.Length == 4 ? Find(p[1]) : null;
                if (b == null || !int.TryParse(p[2], out int dx) || !int.TryParse(p[3], out int dy)) continue;
                var under = Raw(b, null);
                for (int y = 0; y < img.h; y++)
                    for (int x = 0; x < img.w; x++)
                    {
                        uint c = img.px[y * img.w + x];
                        if (c != 0 && x + dx >= 0 && y + dy >= 0 && x + dx < under.w && y + dy < under.h) under.px[(y + dy) * under.w + x + dx] = c;
                    }
                img = under;
            }
            return s.Has("outline") ? Outline(img) : img;
        }

        SpritePixels Raw(SpriteDef s, Func<int, int, char, char> swap)
        {
            var img = new SpritePixels(s.Width, s.Height);
            for (int y = 0; y < s.rows.Count; y++)
                for (int x = 0; x < s.rows[y].Length; x++)
                {
                    char c = s.rows[y][x];
                    if (swap != null) c = swap(x, y, c);
                    img.px[y * img.w + x] = c != '.' && palette.TryGetValue(c, out uint v) ? v : 0u;
                }
            return img;
        }

        /// <summary><paramref name="src"/> grown by 1 px on every side, with ink on every empty pixel that touches
        /// (4-neighbours) a drawn one.</summary>
        public static SpritePixels Outline(SpritePixels src)
        {
            var o = new SpritePixels(src.w + 2, src.h + 2);
            for (int y = 0; y < o.h; y++)
                for (int x = 0; x < o.w; x++)
                {
                    uint c = src.At(x - 1, y - 1);
                    if (c == 0 && (src.At(x, y - 1) != 0 || src.At(x - 2, y - 1) != 0 || src.At(x - 1, y) != 0 || src.At(x - 1, y - 2) != 0)) c = Ink;
                    o.px[y * o.w + x] = c;
                }
            return o;
        }

        /// <summary>The locked look of a picture: its ink kept, everything else a dark carved recess, shadowed under
        /// its top-left rim and lit along its bottom-right one (the light comes from the top-left, as in the frames).</summary>
        public static SpritePixels Locked(SpritePixels src)
        {
            var o = new SpritePixels(src.w, src.h);
            bool Edge(int x, int y) { uint c = src.At(x, y); return c == 0 || c == Ink; }
            for (int y = 0; y < src.h; y++)
                for (int x = 0; x < src.w; x++)
                {
                    uint c = src.At(x, y);
                    if (c == 0) continue;
                    o.px[y * o.w + x] = c == Ink ? Ink : Edge(x, y - 1) || Edge(x - 1, y) ? LockShade : Edge(x, y + 1) || Edge(x + 1, y) ? LockLip : LockFill;
                }
            return o;
        }

        /// <summary>The piece numbers of a <c>map</c> sprite, row-major from the top: '0'-'9' are 0-9, 'A'-'Z' 10-35,
        /// anything else -1 (not part of any piece).</summary>
        public int[] PieceMap(string name, out int w, out int h)
        {
            var s = Find(name);
            w = s?.Width ?? 0; h = s?.Height ?? 0;
            var m = new int[w * h];
            for (int i = 0; i < m.Length; i++) m[i] = -1;
            if (s == null) return m;
            for (int y = 0; y < s.rows.Count; y++)
                for (int x = 0; x < s.rows[y].Length; x++)
                {
                    char c = s.rows[y][x];
                    m[y * w + x] = c >= '0' && c <= '9' ? c - '0' : c >= 'A' && c <= 'Z' ? c - 'A' + 10 : -1;
                }
            return m;
        }

        /// <summary>How many pieces of a picture of <paramref name="pieces"/> pieces show with <paramref name="have"/>
        /// of <paramref name="total"/> collected: none with none, all with all, and in between at least one per
        /// collected and never all (when the picture has fewer or more pieces than there are things to collect).</summary>
        public static int PiecesShown(int have, int total, int pieces)
        {
            if (pieces <= 0 || total <= 0 || have <= 0) return 0;
            if (have >= total) return pieces;
            int n = (int)Math.Round(have * (double)pieces / total, MidpointRounding.AwayFromZero);
            return Math.Max(1, Math.Min(pieces - 1, n));
        }
    }
}
