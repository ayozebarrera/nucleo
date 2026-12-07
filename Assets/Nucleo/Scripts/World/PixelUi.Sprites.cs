using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // The kit's data sprites (Assets/Nucleo/Data/Resources/ui-sprites.txt, parsed by SpriteSheet): the item icons, the
    // life HUD's vessel and arm, the boss bar's caps and the memory tablet that assembles piece by piece.
    public static partial class PixelUi
    {
        static SpriteSheet sheet;
        static readonly Dictionary<string, Art> icons = new(), lockedIcons = new();

        /// <summary>The sprite data (loaded once from Resources).</summary>
        public static SpriteSheet Sheet => sheet ??= SpriteSheet.Parse(Resources.Load<TextAsset>("ui-sprites")?.text);

        static Art FromPixels(SpritePixels p)
        {
            var px = new Color[p.w * p.h];
            for (int y = 0; y < p.h; y++)
                for (int x = 0; x < p.w; x++)
                {
                    uint v = p.px[y * p.w + x];
                    if (v != 0) Put(px, p.w, p.h, x, y, new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v));
                }
            return Upload(px, p.w, p.h);
        }

        static Art IconArt(string name, bool locked)
        {
            var cache = locked ? lockedIcons : icons; // two tables: no "name|locked" key built on every draw
            if (cache.TryGetValue(name, out var art)) return art;
            var p = Sheet.Pixels(name);
            if (p != null && locked) p = SpriteSheet.Locked(p);
            return cache[name] = p == null ? null : FromPixels(p);
        }

        /// <summary>True if the sprite data has a picture called <paramref name="name"/>.</summary>
        public static bool HasIcon(string name) => IconArt(name, false) != null;

        /// <summary>Size in game pixels of the sprite <paramref name="name"/> (zero if unknown).</summary>
        public static Vector2Int IconSize(string name)
        {
            var a = IconArt(name, false);
            return a == null ? Vector2Int.zero : new Vector2Int(a.W, a.H);
        }

        /// <summary>Draws the sprite <paramref name="name"/> with its top-left at x, y; <paramref name="locked"/>
        /// shows it as a dark carved silhouette (something not found yet).</summary>
        public static void Icon(string name, float x, float y, bool locked = false, float alpha = 1f, float brightness = 1f)
        {
            var a = IconArt(name, locked);
            if (a != null) a.Draw(new Rect(Mathf.Round(x), Mathf.Round(y), a.W, a.H), alpha, brightness);
        }

        /// <summary>Draws the sprite <paramref name="name"/> centred on (<paramref name="cx"/>, <paramref name="cy"/>)
        /// at an integer <paramref name="scale"/>: 2 only where one item is shown off on its own (the chosen item's
        /// picture, a workshop tile), like the kit's scale-2 titles.</summary>
        public static void IconScaled(string name, float cx, float cy, int scale, bool locked = false, float brightness = 1f)
        {
            var a = IconArt(name, locked);
            if (a == null) return;
            float w = a.W * scale, h = a.H * scale;
            a.Draw(new Rect(Mathf.Round(cx - w / 2f), Mathf.Round(cy - h / 2f), w, h), 1f, brightness);
        }

        /// <summary>Draws only the left <paramref name="w"/> pixels of the sprite <paramref name="name"/> (a stretch
        /// that repeats, cut to length).</summary>
        public static void IconPart(string name, float x, float y, int w)
        {
            var a = IconArt(name, false);
            if (a != null) a.DrawPart(x, y, 0, w);
        }

        /// <summary>Draws the sprite <paramref name="name"/> centred on (<paramref name="cx"/>, <paramref name="cy"/>).</summary>
        public static void IconCentered(string name, float cx, float cy, bool locked = false, float alpha = 1f, float brightness = 1f)
        {
            var s = IconSize(name);
            Icon(name, Mathf.Round(cx - s.x / 2f), Mathf.Round(cy - s.y / 2f), locked, alpha, brightness);
        }

        // ------------------------------------------------------------------ the core vessel (life HUD)
        static readonly Dictionary<int, Art> vessels = new();
        static int vesselTop = -1, vesselRows;

        /// <summary>Size of the core vessel in game pixels.</summary>
        public static Vector2Int VesselSize => IconSize("hud_vessel");

        /// <summary>The golem's core as a round vessel in a mossy stone ring (the life HUD's big piece; recogerse.md
        /// § 3.9): its glass fills bottom-up with the core's light (<paramref name="fill"/> 0..1), pale and whole when
        /// <paramref name="full"/>, its inner rim lit on the <paramref name="beat"/>, greyed when <paramref name="dim"/>.</summary>
        public static void Vessel(float x, float y, float fill, bool full, bool beat, bool dim)
        {
            var def = Sheet.Find("hud_vessel");
            if (def == null) return;
            if (vesselTop < 0)
            {
                vesselTop = int.MaxValue; int bottom = -1;
                for (int r = 0; r < def.rows.Count; r++) if (def.rows[r].IndexOf('q') >= 0) { vesselTop = Mathf.Min(vesselTop, r); bottom = r; }
                vesselRows = bottom - vesselTop + 1;
            }
            int level = full ? vesselRows : Mathf.Clamp(Mathf.FloorToInt(fill * vesselRows + 1e-3f), 0, vesselRows - 1);
            int key = level | (full ? 64 : 0) | (beat && !dim ? 128 : 0);
            if (!vessels.TryGetValue(key, out var art))
            {
                int surface = vesselTop + vesselRows - level; // first lit row
                char Swap(int px, int py, char c)
                {
                    string row = def.rows[py];
                    if (c == 'o' && beat && !dim) return Glass(def, px, py) ? 'r' : c;
                    if (c != 'q') return c;
                    int first = row.IndexOf('q'), last = row.LastIndexOf('q');
                    if (py < surface)
                    {
                        // Empty glass: dark, with a dull reflection on its upper left.
                        return (py == vesselTop + 2 && px >= first + 1 && px <= first + 3) || (py == vesselTop + 3 && px == first + 1) ? 'K' : 'q';
                    }
                    if (full)
                    {
                        if ((py == vesselTop + 3 || py == vesselTop + 4) && px >= first + 2 && px <= first + 4) return 'w';
                        return px >= last - 1 ? 'a' : py >= vesselTop + vesselRows - 3 ? 'a' : 'h';
                    }
                    if (py == surface) return 'h';
                    if (px >= last - 1 || py >= vesselTop + vesselRows - 2) return 'r';
                    return px <= first + 1 && py > surface + 1 ? 'h' : 'a';
                }
                vessels[key] = art = FromPixels(Sheet.Pixels("hud_vessel", Swap));
            }
            art.Draw(new Rect(Mathf.Round(x), Mathf.Round(y), art.W, art.H), 1f, dim ? 0.55f : 1f);
        }

        // An ink pixel of the vessel that touches the glass (its inner rim).
        static bool Glass(SpriteDef def, int x, int y)
        {
            foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + ox, ny = y + oy;
                if (ny >= 0 && ny < def.rows.Count && nx >= 0 && nx < def.rows[ny].Length && def.rows[ny][nx] == 'q') return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ the memory tablet
        static readonly Dictionary<int, Art> tablets = new();
        static int tabletPieces = -1;

        /// <summary>Number of pieces the memory tablet breaks into.</summary>
        public static int TabletPieces
        {
            get
            {
                if (tabletPieces >= 0) return tabletPieces;
                int max = -1;
                foreach (int v in Sheet.PieceMap("tablet_map", out _, out _)) max = Mathf.Max(max, v);
                return tabletPieces = max + 1;
            }
        }

        /// <summary>Size of the memory tablet in game pixels.</summary>
        public static Vector2Int TabletSize => IconSize("tablet");

        /// <summary>The memory tablet with its first <paramref name="pieces"/> pieces in place: the rest is the dark
        /// carved bed they fit into (the esquirlas de memoria assemble it one by one).</summary>
        public static void Tablet(float x, float y, int pieces, float alpha = 1f)
        {
            pieces = Mathf.Clamp(pieces, 0, TabletPieces);
            if (!tablets.TryGetValue(pieces, out var art))
            {
                var p = Sheet.Pixels("tablet");
                if (p == null) return;
                var map = Sheet.PieceMap("tablet_map", out int mw, out int mh);
                var bed = SpriteSheet.Locked(p);
                for (int py = 0; py < p.h && py < mh; py++)
                    for (int px = 0; px < p.w && px < mw; px++)
                    {
                        int piece = map[py * mw + px];
                        if (piece >= pieces) p.px[py * p.w + px] = bed.px[py * p.w + px] == SpriteSheet.Ink && piece >= 0 ? SpriteSheet.LockShade : bed.px[py * p.w + px];
                    }
                tablets[pieces] = art = FromPixels(p);
            }
            art.Draw(new Rect(Mathf.Round(x), Mathf.Round(y), art.W, art.H), alpha);
        }

        // ------------------------------------------------------------------ outlined text and pips
        static readonly (int, int)[] Ring = { (-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1), (1, 2), (0, 2), (2, 1) };

        /// <summary>Text with a 1 px ink rim all round and a drop shadow, for words that sit straight on the world
        /// with no plaque behind (the life HUD's amber count, a boss's name).</summary>
        public static void TextOutlined(float x, float y, string s, Color c, int scale = 1, float alpha = 1f)
        {
            if (string.IsNullOrEmpty(s)) return;
            x = Mathf.Round(x); y = Mathf.Round(y);
            var ink = new Color(Ink.r, Ink.g, Ink.b, alpha);
            foreach (var (ox, oy) in Ring) DrawRun(x + ox * scale, y + oy * scale, s, ink, scale, int.MaxValue);
            c.a *= alpha;
            DrawRun(x, y, s, c, scale, int.MaxValue);
        }

        /// <summary><see cref="TextOutlined"/> centred on <paramref name="cx"/>.</summary>
        public static void TextOutlinedCentered(float cx, float y, string s, Color c, int scale = 1, float alpha = 1f)
            => TextOutlined(Mathf.Round(cx - Measure(s, scale) / 2f), y, s, c, scale, alpha);

        /// <summary>The cursor round a chosen tile: four AmberLight corner brackets with ink rims hugging
        /// <paramref name="r"/>, breathing one pixel (the map cursor's shape, sized to the tile).</summary>
        public static void TileCursor(Rect r)
        {
            int o = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f ? 2 : 3;
            LiveBegin(); // it breathes on the real clock: drawn every frame over a cached layer
            float x0 = Mathf.Round(r.x) - o, y0 = Mathf.Round(r.y) - o, x1 = Mathf.Round(r.xMax) + o - 1, y1 = Mathf.Round(r.yMax) + o - 1;
            for (int ci = 0; ci < 4; ci++)
            {
                int sx = (ci & 1) == 0 ? 1 : -1, sy = ci < 2 ? 1 : -1; // corners: top-left, top-right, bottom-left, bottom-right
                float px = sx > 0 ? x0 : x1, py = sy > 0 ? y0 : y1;
                var h = new Rect(sx > 0 ? px : px - 4, py, 5, 1);
                var v = new Rect(px, sy > 0 ? py : py - 4, 1, 5);
                Fill(new Rect(h.x - 1, h.y - 1, h.width + 2, h.height + 2), Ink);
                Fill(new Rect(v.x - 1, v.y - 1, v.width + 2, v.height + 2), Ink);
                Fill(h, AmberLight); Fill(v, AmberLight);
            }
            LiveEnd();
        }

        /// <summary>A stone tile for one item of a grid (inventory, workshop): a carved recess with a bevelled rim,
        /// lit amber when <paramref name="chosen"/>. The icon goes on top, centred.</summary>
        public static void Tile(Rect r, bool chosen, int seed = 0)
        {
            DrawFrame(r, chosen ? Frame.TileLit : Frame.Tile, seed);
        }

        // ------------------------------------------------------------------ the map's stone bed
        static readonly Dictionary<long, Art> wells = new();

        /// <summary>The bed the map is carved on: a sunken slab of dark stone (shadow under its top and left rim,
        /// light on its bottom and right one), mottled, with a few hairline cracks and a stud in each corner. Dark
        /// enough for the muted rooms and the zone colours to read on it as before.</summary>
        public static void Well(Rect r, int seed = 0)
        {
            r = Snap(r);
            int w = Mathf.Max(8, (int)r.width), h = Mathf.Max(8, (int)r.height);
            long key = ((long)w << 32) | ((long)h << 8) | (uint)(seed & 0xff);
            if (!wells.TryGetValue(key, out var art))
            {
                Color a = Hex("0e1312"), b = Hex("111716"), c = Hex("0b0f0e"), band = Hex("141b19"), pit = Hex("080b0a"), grain = Hex("1b2421");
                Color lipDark = Hex("2a2925"), lipLight = Hex("6e6a5a"), lipMid = Hex("45423a");
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
                        Color col;
                        if (d == 0) col = Ink;
                        else if (d == 1) col = (y == 1 || x == 1) && !(y == h - 2 || x == w - 2) ? lipDark : (y == h - 2 || x == w - 2) && !(y == 1 || x == 1) ? lipLight : lipMid;
                        else
                        {
                            float n = Rand(x / 2, y, seed + 11);
                            col = n < 0.33f ? a : n < 0.66f ? b : c;
                            // Broad veins of slightly paler stone, a few pits and grains.
                            if (Rand((x + y / 3) / 7, (y + x / 5) / 4, seed + 5) > 0.8f) col = Color.Lerp(col, band, 0.45f);
                            if (d == 6 && Rand(x / 9, y / 9, seed + 2) > 0.25f) col = Color.Lerp(col, grain, 0.55f); // an engraved line, worn in places
                            float g = Rand(x, y, seed + 13);
                            if (g > 0.992f) col = grain; else if (g < 0.01f) col = pit;
                            if (d <= 3 && (y <= 3 || x <= 3)) col = Color.Lerp(col, Ink, d == 2 ? 0.6f : 0.3f); // the rim's shadow
                        }
                        Put(px, w, h, x, y, col);
                    }
                // Hairline cracks: short walks from the rim inwards.
                for (int k = 0; k < 3 + (w + h) / 200; k++)
                {
                    uint hsh = Hash(k, w * 13 + h, seed + 301);
                    int side = (int)(hsh % 4); float t = 0.1f + ((hsh >> 4) % 1000) / 1000f * 0.8f;
                    int x = side == 2 ? 2 : side == 3 ? w - 3 : (int)(w * t), y = side == 0 ? 2 : side == 1 ? h - 3 : (int)(h * t);
                    int sx = side == 2 ? 1 : side == 3 ? -1 : 0, sy = side == 0 ? 1 : side == 1 ? -1 : 0;
                    int len = 10 + (int)((hsh >> 14) % 22);
                    for (int s = 0; s < len; s++)
                    {
                        if (x < 2 || y < 2 || x > w - 3 || y > h - 3) break;
                        Put(px, w, h, x, y, pit);
                        if (s % 3 == 0) Put(px, w, h, x + 1, y + 1, grain);
                        int wob = (int)(Hash(s, k, seed + 55) % 3) - 1;
                        if (sx == 0) x += wob; else y += wob;
                        x += sx; y += sy;
                    }
                }
                foreach (var (cx, cy) in new[] { (4, 4), (w - 5, 4), (4, h - 5), (w - 5, h - 5) })
                {
                    Put(px, w, h, cx, cy - 1, lipLight); Put(px, w, h, cx - 1, cy, lipLight); Put(px, w, h, cx, cy, lipMid);
                    Put(px, w, h, cx + 1, cy, lipDark); Put(px, w, h, cx, cy + 1, lipDark);
                }
                wells[key] = art = Upload(px, w, h);
            }
            art.Draw(new Rect(r.x, r.y, w, h));
        }

        // ------------------------------------------------------------------ the boss bar
        /// <summary>Height of the boss bar's stone frame, and where its channel (the fill) starts and how tall it is.</summary>
        public const int BossBarH = 16, BossChannelY = 4, BossChannelH = 8;
        /// <summary>Width of each end cap of the boss bar.</summary>
        public const int BossCapW = 10;
        /// <summary>Most cracks the corruption crystal of the boss bar shows.</summary>
        public const int BossCracks = 6;

        static readonly Dictionary<int, Art> bossRails = new(), bossFills = new();

        // The rails between the caps: a lintel of light stone over the channel and a sill in shadow under it, pitted,
        // with moss on the lintel; the channel itself is the dark bed of the crystal.
        static Art BossRail(int w, int seed)
        {
            int key = w * 8 + seed;
            if (bossRails.TryGetValue(key, out var art)) return art;
            Color light = Hex("a39d88"), mid = Hex("6e6a5a"), dark = Hex("3d3a33"), darker = Hex("2a2925");
            Color moss = Hex("5f9a4e"), mossLight = Hex("9cc46a"), mossDark = Hex("2f5d3a"), bed = Hex("1c0f22"), bedB = Hex("2a1430");
            var px = new Color[w * BossBarH];
            for (int x = 0; x < w; x++)
            {
                float n = Rand(x, 3, seed + 31), n2 = Rand(x, 5, seed + 31);
                bool tuft = Rand(x / 5, 1, seed + 77) < 0.3f; // moss comes in tufts a few pixels wide
                Put(px, w, BossBarH, x, 0, Ink);
                Put(px, w, BossBarH, x, 1, tuft ? (n < 0.4f ? mossLight : moss) : n < 0.14f ? mid : light);
                Put(px, w, BossBarH, x, 2, tuft && n2 < 0.6f ? mossDark : n2 < 0.12f ? dark : mid);
                Put(px, w, BossBarH, x, 3, Ink);
                for (int y = BossChannelY; y < BossChannelY + BossChannelH; y++)
                    Put(px, w, BossBarH, x, y, y == BossChannelY ? Ink : Rand(x / 3, y, seed + 9) < 0.2f ? bedB : bed);
                Put(px, w, BossBarH, x, BossChannelY + BossChannelH, Ink);
                Put(px, w, BossBarH, x, BossBarH - 3, n < 0.1f ? darker : dark);
                Put(px, w, BossBarH, x, BossBarH - 2, n2 < 0.15f ? dark : darker);
                Put(px, w, BossBarH, x, BossBarH - 1, Ink);
            }
            return bossRails[key] = Upload(px, w, BossBarH);
        }

        // The corruption crystal that fills the channel: violet, a pale top edge, a deep foot, slanted facets; the more
        // cracks, the more dark fractures run through it.
        static Art BossFill(int w, int cracks)
        {
            int key = w * 16 + cracks;
            if (bossFills.TryGetValue(key, out var art)) return art;
            Color pale = Hex("f0a0e8"), body = Hex("d055c9"), deep = Hex("7a2c82"), fracture = Hex("2a1430"), facet = Hex("e27fdc");
            int h = BossChannelH - 1; // the channel's first row stays ink (the lintel's shadow)
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = y == 0 ? pale : y >= h - 1 ? deep : body;
                    int s = ((x + y * 2) % 23 + 23) % 23;
                    if (y > 0 && y < h - 1) { if (s == 0) c = pale; else if (s == 1 || s == 2) c = facet; else if (s == 12) c = deep; }
                    Put(px, w, h, x, y, c);
                }
            // Fractures: zigzags from top to bottom at fixed places, the same ones every time (they do not jump about).
            for (int k = 0; k < cracks; k++)
            {
                int x = (int)(w * (0.12f + 0.76f * ((k * 5 + 2) % BossCracks) / (BossCracks - 1f)));
                for (int y = 0; y < h; y++)
                {
                    Put(px, w, h, x, y, fracture);
                    if (y == 1 || y == 4) Put(px, w, h, x + (k % 2 == 0 ? 1 : -1), y, fracture);
                    x += (Hash(k, y, 5) % 3 == 0 ? 0 : (k + y) % 2 == 0 ? 1 : -1);
                }
            }
            return bossFills[key] = Upload(px, w, h);
        }

        /// <summary>The boss bar's carved frame at x, y, <paramref name="w"/> wide (caps included): mossy stone caps
        /// at both ends, a lintel and a sill, the dark bed of the crystal between them. <paramref name="part"/> draws
        /// only its left (-1) or right (+1) half, for the break on defeat.</summary>
        public static void BossFrame(float x, float y, int w, int part = 0, float alpha = 1f)
        {
            x = Mathf.Round(x); y = Mathf.Round(y);
            int inner = w - 2 * BossCapW, half = inner / 2;
            var rail = BossRail(inner, 0);
            if (part <= 0)
            {
                rail.DrawPart(x + BossCapW, y, 0, part < 0 ? half : inner, alpha);
                Icon("boss_cap_l", x, y - 1, false, alpha);
            }
            if (part > 0) rail.DrawPart(x + BossCapW + half, y, half, inner - half, alpha);
            if (part >= 0) Icon("boss_cap_r", x + w - BossCapW - 1, y - 1, false, alpha);
        }

        /// <summary>The crystal of the boss bar: <paramref name="fillW"/> pixels of the <paramref name="w"/> wide
        /// channel that starts at x, y (the frame's own x + cap, y), with <paramref name="cracks"/> fractures and a
        /// broken leading edge. <paramref name="brightness"/> above 1 is the hit flash.</summary>
        public static void BossCrystal(float x, float y, int w, int fillW, int cracks, float brightness = 1f, float alpha = 1f)
        {
            if (fillW <= 0) return;
            x = Mathf.Round(x); y = Mathf.Round(y) + BossChannelY + 1;
            var fill = BossFill(w, Mathf.Clamp(cracks, 0, BossCracks));
            fill.DrawPart(x, y, 0, Mathf.Min(fillW, w), alpha, brightness);
            if (fillW >= w || fillW < 3) return;
            // The broken edge: bites out of the end and a pale chip of light on it.
            var bed = Hex("1c0f22"); bed.a = alpha;
            var chip = Hex("fffbe3"); chip.a = alpha;
            Fill(new Rect(x + fillW - 1, y, 1, 1), bed);
            Fill(new Rect(x + fillW - 2, y + 4, 2, 1), bed);
            Fill(new Rect(x + fillW - 1, y + 5, 1, 2), bed);
            Fill(new Rect(x + fillW - 1, y + 1, 1, 3), chip);
        }

        /// <summary>A phase mark of the boss bar centred on <paramref name="cx"/>: a stone peg across the channel with
        /// an amber stud on the lintel; <paramref name="spent"/> (the phase already reached) leaves it dark.</summary>
        public static void BossNotch(float cx, float y, bool spent, float alpha = 1f)
        {
            cx = Mathf.Round(cx); y = Mathf.Round(y);
            Color C(string hex) { var c = Hex(hex); c.a = alpha; return c; }
            Fill(new Rect(cx - 2, y + 2, 5, BossBarH - 3), C("0b0e0d"));
            Fill(new Rect(cx - 1, y + 3, 3, BossBarH - 5), C(spent ? "3d3a33" : "6e6a5a"));
            Fill(new Rect(cx - 1, y + 3, 1, BossBarH - 5), C(spent ? "6e6a5a" : "a39d88"));
            Fill(new Rect(cx + 1, y + 3, 1, BossBarH - 5), C("2a2925"));
            // The stud: a small lozenge standing on the lintel.
            Fill(new Rect(cx - 1, y - 2, 3, 3), C("0b0e0d")); Fill(new Rect(cx - 2, y - 1, 5, 1), C("0b0e0d")); Fill(new Rect(cx, y - 3, 1, 5), C("0b0e0d"));
            Fill(new Rect(cx - 1, y - 1, 3, 1), spent ? C("4a3020") : C("f5b45c")); Fill(new Rect(cx, y - 2, 1, 3), spent ? C("4a3020") : C("f5b45c"));
            if (!spent) Fill(new Rect(cx, y - 1, 1, 1), C("fffbe3"));
        }
    }
}
