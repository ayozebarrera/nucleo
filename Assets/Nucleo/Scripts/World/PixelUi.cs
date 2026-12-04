using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Pixel-art IMGUI kit shared by the HUD and the menus. Everything is drawn on the game's own 640x360 grid:
    /// <see cref="Begin"/> scales the GUI matrix by the same integer factor the pixel camera upscales with, so one UI
    /// pixel is exactly one game pixel. Frames (chiselled stone with amber cracks), icons (stone hearts with an amber
    /// core, crystals, arrows) and a proportional 5x7 bitmap font with the Spanish letters are generated in code at
    /// first use (point filtered, no mipmaps); no image files.
    /// </summary>
    public static partial class PixelUi
    {
        /// <summary>Height of the game's low-res grid; the UI scale is the screen height over this, rounded.</summary>
        public const int LowHeight = 360;
        /// <summary>Line advance of the font at scale 1, in game pixels (7 cap rows, 2 descender rows, 2 for accents).</summary>
        public const int LineHeight = 11;

        /// <summary>Kinds of stone frame.</summary>
        public enum Frame
        {
            /// <summary>Large panel: thick bevel, groove, corner gems, glowing cracks.</summary>
            Panel,
            /// <summary>Button / slot slab, dormant cracks.</summary>
            Slab,
            /// <summary>Selected slab: amber groove, lit cracks.</summary>
            SlabLit,
            /// <summary>Small HUD plaque, no cracks.</summary>
            Plaque,
            /// <summary>Item tile (inventory, workshop): a dark carved recess for an icon, no cracks.</summary>
            Tile,
            /// <summary>The chosen item tile: amber groove, a warmer recess.</summary>
            TileLit,
        }

        // ------------------------------------------------------------------ palette
        /// <summary>Warm bone white for body text.</summary>
        public static readonly Color Bone = Hex("ece3cc");
        /// <summary>Dimmed text.</summary>
        public static readonly Color Dim = Hex("8f8a78");
        /// <summary>The amber of the giant's cracks.</summary>
        public static readonly Color Amber = Hex("f5b45c");
        /// <summary>Pale amber highlight.</summary>
        public static readonly Color AmberLight = Hex("f2d27a");
        /// <summary>Deep amber.</summary>
        public static readonly Color AmberDeep = Hex("d97a3e");
        /// <summary>Warning red.</summary>
        public static readonly Color Danger = Hex("e86f7c");
        /// <summary>Teal used for "on" states.</summary>
        public static readonly Color Teal = Hex("4fd0c4");
        /// <summary>Near-black outline.</summary>
        public static readonly Color Ink = Hex("0b0e0d");

        static readonly Color Shadow = new(0.03f, 0.04f, 0.04f, 0.85f);

        /// <summary>Parses an "rrggbb" colour.</summary>
        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        // ------------------------------------------------------------------ grid
        /// <summary>Integer upscale of the game grid on this screen (same rule as the pixel camera).</summary>
        public static int Scale => Mathf.Max(1, Mathf.RoundToInt(Screen.height / (float)LowHeight));
        /// <summary>Screen width in game pixels.</summary>
        public static float Width => Screen.width / (float)Scale;
        /// <summary>Screen height in game pixels.</summary>
        public static float Height => Screen.height / (float)Scale;

        static readonly Stack<Matrix4x4> matrices = new();

        /// <summary>Starts drawing in game pixels (scales the GUI matrix). Pair with <see cref="End"/>.</summary>
        public static void Begin()
        {
            matrices.Push(GUI.matrix);
            int s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        }

        /// <summary>Restores the GUI matrix and colour.</summary>
        public static void End()
        {
            GUI.matrix = matrices.Count > 0 ? matrices.Pop() : Matrix4x4.identity;
            GUI.color = Color.white;
        }

        /// <summary>Fills a rectangle with a flat colour.</summary>
        public static void Fill(Rect r, Color c)
        {
            Tint(c);
            GUI.DrawTexture(Snap(r), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static Rect Snap(Rect r) => new(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));

        // ------------------------------------------------------------------ frames
        static readonly Dictionary<long, Art> frames = new();

        /// <summary>Draws a stone frame filling <paramref name="r"/> (game pixels). <paramref name="seed"/> varies the cracks.</summary>
        public static void DrawFrame(Rect r, Frame style, int seed = 0, float alpha = 1f)
        {
            r = Snap(r);
            int w = Mathf.Max(8, (int)r.width), h = Mathf.Max(8, (int)r.height);
            long key = ((long)w << 40) | ((long)h << 24) | ((long)(int)style << 16) | (uint)(seed & 0xffff);
            if (!frames.TryGetValue(key, out var tex) || tex == null) frames[key] = tex = MakeFrame(w, h, style, seed);
            tex.Draw(new Rect(r.x, r.y, w, h), alpha);
        }

        static uint Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        static float Rand(int x, int y, int s) => (Hash(x, y, s) & 0xffff) / 65535f;

        static Texture2D NewTex(int w, int h)
        {
            return new Texture2D(w, h, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, UnityEngine.Experimental.Rendering.TextureCreationFlags.None) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        }

        // Pixels are authored top-down; textures are bottom-up. Colours are authored in sRGB. Measured in the built player
        // (2026-12-02): a GUI.color tint gets one extra linear->sRGB encode (#f5b45c came out #fbdba2), so tints go
        // through Out() first (Tint).
        static void Put(Color[] px, int w, int h, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[(h - 1 - y) * w + x] = c;
        }

        /// <summary>The colour to hand IMGUI so that <paramref name="c"/> (sRGB) is what appears on screen.</summary>
        public static Color Out(Color c) { var l = c.linear; l.a = c.a; return l; }

        /// <summary>Alpha every drawing is multiplied by (1: as drawn). The HUD fades in with it after the cinema bars.</summary>
        public static float Fade = 1f;

        static void Tint(Color c) { var o = Out(c); o.a *= Fade; GUI.color = o; }

        static Color Get(Color[] px, int w, int h, int x, int y) => px[(h - 1 - y) * w + x];

        // A picture kept as one white mask per colour, each drawn tinted. Measured in the built player: IMGUI shows a
        // texture's colours with an extra sRGB encode whatever its format or data, while white masks tinted through
        // GUI.color come out exact (the font proves it), so every picture goes through the tint path.
        sealed class Art
        {
            public int W, H;
            public readonly List<(Texture2D mask, Color c)> Layers = new();

            public void Draw(Rect r, float alpha = 1f, float brightness = 1f)
            {
                foreach (var (mask, c) in Layers)
                {
                    Tint(new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a * alpha));
                    GUI.DrawTexture(r, mask);
                }
                GUI.color = Color.white;
            }

            // The <paramref name="w"/> x H part that starts <paramref name="from"/> pixels in, drawn at x, y.
            public void DrawPart(float x, float y, int from, int w, float alpha = 1f, float brightness = 1f)
            {
                from = Mathf.Clamp(from, 0, W); w = Mathf.Clamp(w, 0, W - from);
                if (w <= 0) return;
                var r = new Rect(Mathf.Round(x), Mathf.Round(y), w, H);
                var uv = new Rect(from / (float)W, 0f, w / (float)W, 1f);
                foreach (var (mask, c) in Layers)
                {
                    Tint(new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a * alpha));
                    GUI.DrawTextureWithTexCoords(r, mask, uv);
                }
                GUI.color = Color.white;
            }
        }

        static Art Upload(Color[] px, int w, int h)
        {
            var art = new Art { W = w, H = h };
            var groups = new Dictionary<Color32, Color32[]>();
            for (int i = 0; i < px.Length; i++)
            {
                Color32 k = px[i];
                if (k.a == 0) continue;
                k.a = 255;
                if (!groups.TryGetValue(k, out var m)) groups[k] = m = new Color32[px.Length];
                m[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(px[i].a * 255f));
            }
            foreach (var kv in groups)
            {
                var tex = NewTex(w, h);
                tex.SetPixels32(kv.Value);
                tex.Apply(false, true);
                art.Layers.Add((tex, kv.Key));
            }
            return art;
        }

        static Art MakeFrame(int w, int h, Frame style, int seed)
        {
            bool panel = style == Frame.Panel, lit = style == Frame.SlabLit || style == Frame.TileLit, tile = style == Frame.Tile || style == Frame.TileLit;
            int chamfer = panel ? 3 : 2;
            int bevel = panel ? 2 : 1;          // stone band width inside the outline
            int groove = panel || lit ? 1 : 0;   // dark (or amber) line between bevel and fill
            int inner = 1 + bevel + groove;      // first fill row

            Color light = Hex("9a9480"), mid = Hex("6e6a5a"), dark = Hex("45423a"), darker = Hex("2f2d28");
            Color fillA = Hex("16201d"), fillB = Hex("1a2622"), fillC = Hex("121a17"), speck = Hex("24332d");
            if (lit) { fillA = Hex("1d2a25"); fillB = Hex("213029"); fillC = Hex("18231f"); }
            if (tile) { fillA = Hex(lit ? "2a2118" : "141a18"); fillB = Hex(lit ? "2e241a" : "161d1a"); fillC = Hex(lit ? "251d15" : "111615"); speck = fillB; }
            Color grooveC = lit ? AmberDeep : Hex("0d1210");

            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int dl = x, dr = w - 1 - x, dt = y, db = h - 1 - y;
                int dx = Mathf.Min(dl, dr), dy = Mathf.Min(dt, db);
                if (dx + dy < chamfer) { Put(px, w, h, x, y, Color.clear); continue; }
                int d = Mathf.Min(dx, Mathf.Min(dy, dx + dy - chamfer));
                Color c;
                if (d == 0) c = Ink;
                else if (d <= bevel)
                {
                    // Lit from the top-left: top and left faces light, bottom and right in shadow, mixed corners mid.
                    int m = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(dt, db));
                    int tone; // 1 light, 0 mid, -1 dark
                    if (d == dx + dy - chamfer && d < Mathf.Min(dx, dy))
                        tone = dt <= db && dl <= dr ? 1 : db < dt && dr < dl ? -1 : 0;
                    else if ((dt == m && dr == m) || (db == m && dl == m)) tone = 0;
                    else tone = dt == m || dl == m ? 1 : -1;
                    bool topLeft = tone > 0;
                    c = tone > 0 ? (d == 1 ? light : mid) : tone < 0 ? (d == 1 ? darker : dark) : mid;
                    float n = Rand(x, y, seed + 7);
                    if (n < 0.12f) c = Color.Lerp(c, darker, 0.45f);        // pits in the stone
                    else if (n > 0.93f) c = Color.Lerp(c, light, 0.35f);    // grains
                    if (lit && topLeft) c = Color.Lerp(c, AmberLight, 0.18f);
                }
                else if (d <= bevel + groove) c = grooveC;
                else
                {
                    float n = Rand(x / 2, y, seed + 11);
                    c = n < 0.33f ? fillA : n < 0.66f ? fillB : fillC;
                    if (Rand(x, y, seed + 13) > 0.985f) c = speck;
                    if (d == inner) c = Color.Lerp(c, Ink, 0.45f); // inner shadow under the bevel
                }
                Put(px, w, h, x, y, c);
            }

            // Amber cracks: short random walks that start in the bevel and bite into the fill.
            if (style != Frame.Plaque && !tile)
            {
                Color core = panel || lit ? Amber : Hex("7a4a2a"), edge = panel || lit ? AmberDeep : Hex("4a3020");
                int cracks = panel ? 2 + (w + h) / 140 : 1 + (w > 120 ? 1 : 0);
                for (int k = 0; k < cracks; k++)
                {
                    uint hsh = Hash(k, w * 31 + h, seed + 101);
                    int side = (int)(hsh % 4);
                    int along = (int)((hsh >> 4) % 1000);
                    int x, y, sx, sy;
                    float t = 0.15f + along / 1000f * 0.7f;
                    switch (side)
                    {
                        case 0: x = (int)(w * t); y = 1; sx = 0; sy = 1; break;
                        case 1: x = (int)(w * t); y = h - 2; sx = 0; sy = -1; break;
                        case 2: x = 1; y = (int)(h * t); sx = 1; sy = 0; break;
                        default: x = w - 2; y = (int)(h * t); sx = -1; sy = 0; break;
                    }
                    int len = inner + 2 + (int)((hsh >> 14) % (uint)(panel ? 7 : 4));
                    for (int s = 0; s < len; s++)
                    {
                        if (x < 1 || y < 1 || x > w - 2 || y > h - 2) break;
                        Put(px, w, h, x, y, s == len - 1 ? edge : core);
                        // Glow: darken-warm the fill around the crack.
                        if (s >= inner - 1)
                        {
                            foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                            {
                                int nx = x + ox, ny = y + oy;
                                if (nx < inner || ny < inner || nx > w - 1 - inner || ny > h - 1 - inner) continue;
                                var cur = Get(px, w, h, nx, ny);
                                if (cur == core) continue;
                                Put(px, w, h, nx, ny, Color.Lerp(cur, edge, 0.35f));
                            }
                        }
                        uint step = Hash(s, k, seed + 202 + w);
                        int wob = (int)(step % 3) - 1; // -1, 0, 1 sideways
                        if (sx == 0) x += wob; else y += wob;
                        x += sx; y += sy;
                    }
                }
            }

            // Corner gems on big panels: small amber crystals set in the bevel.
            if (panel)
            {
                foreach (var (cx, cy) in new[] { (3, 3), (w - 4, 3), (3, h - 4), (w - 4, h - 4) })
                {
                    Put(px, w, h, cx, cy - 1, AmberDeep); Put(px, w, h, cx - 1, cy, AmberDeep);
                    Put(px, w, h, cx + 1, cy, AmberDeep); Put(px, w, h, cx, cy + 1, Hex("8a4a26"));
                    Put(px, w, h, cx, cy, AmberLight);
                }
            }

            return Upload(px, w, h);
        }

        // ------------------------------------------------------------------ sprites
        // Legend: o outline, s stone light, t stone, d stone dark, h pale amber, a amber, r deep amber, k empty core,
        // c crack in an empty core, w glint, m magenta.
        static readonly string[] HeartRows =
        {
            "..ooo...ooo..",
            ".ossso.ottdo.",
            "oshhasotaardo",
            "oshwaaaaarrdo",
            "osaaaaaaarrdo",
            ".otaaaaarrdo.",
            "..otaaarrdo..",
            "...otarrdo...",
            "....otrdo....",
            ".....odo.....",
            "......o......",
        };

        static readonly string[] CrystalRows =
        {
            "...o...",
            "..owo..",
            ".ohaao.",
            "ohaaaro",
            ".oarro.",
            "..oro..",
            "...o...",
        };

        // A drop of amber (design/sistemas/economia-y-mejoras.md § 2): hardened sap, round and heavy at the bottom,
        // pointed at the top: reads apart from the cut crystal (prompts, fragments) and the core gem.
        static readonly string[] AmberDropRows =
        {
            "...o...",
            "..oho..",
            ".ohwao.",
            ".ohaao.",
            "ohaaaro",
            "ohaaaro",
            "oaaarro",
            ".orrro.",
            "..ooo..",
        };

        static readonly string[] ArrowDownRows =
        {
            "ooooooo",
            "ohaaaro",
            ".oaaro.",
            "..oro..",
            "...o...",
        };

        // The crack across an empty heart's core.
        static readonly HashSet<(int, int)> EmptyCrack = new() { (8, 2), (7, 3), (6, 4), (6, 5), (5, 6), (6, 7) };

        static Art heartFull, heartEmpty, crystal, crystalDim, arrowDown;

        static Art Sprite(string[] rows, bool empty = false, bool dim = false)
        {
            int h = rows.Length, w = rows[0].Length;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[y][x];
                if (empty && "hawr".IndexOf(ch) >= 0)
                    ch = EmptyCrack.Contains((x, y)) ? 'c' : 'k';
                Color c = ch switch
                {
                    'o' => Ink,
                    's' => Hex("a39d88"),
                    't' => Hex("6e6a5a"),
                    'd' => Hex("3d3a33"),
                    'h' => AmberLight,
                    'a' => Amber,
                    'r' => AmberDeep,
                    'w' => Hex("fffbe3"),
                    'k' => Hex("241c18"),
                    'c' => Hex("4a3020"),
                    _ => Color.clear,
                };
                if (dim && c.a > 0f && ch != 'o') c = Color.Lerp(c, Hex("3d3a33"), 0.6f);
                Put(px, w, h, x, y, c);
            }
            return Upload(px, w, h);
        }

        static void DrawSprite(Art t, float x, float y, float alpha = 1f)
        {
            t.Draw(new Rect(Mathf.Round(x), Mathf.Round(y), t.W, t.H), alpha);
        }

        /// <summary>Size of a heart in game pixels.</summary>
        public static Vector2Int HeartSize => new(HeartRows[0].Length, HeartRows.Length);
        /// <summary>Size of a crystal in game pixels.</summary>
        public const int CrystalSize = 7;

        /// <summary>Size of the core gem (recogerse.md § 3.9) in game pixels.</summary>
        public const int GemW = 9, GemH = 11;
        static readonly string[] GemShape =
        {
            "....o....",
            "...oxo...",
            "..oxxxo..",
            ".oxxxxxo.",
            "oxxxxxxxo",
            "oxxxxxxxo",
            "oxxxxxxxo",
            ".oxxxxxo.",
            "..oxxxo..",
            "...oxo...",
            "....o....",
        };
        static readonly Dictionary<int, Art> gems = new();

        static string[] GemRows(int level, bool full, bool beat)
        {
            var rows = new string[GemH];
            for (int y = 0; y < GemH; y++)
            {
                var sb = new System.Text.StringBuilder();
                for (int x = 0; x < GemW; x++)
                {
                    char ch = GemShape[y][x];
                    if (ch == 'o') { sb.Append(beat ? 'r' : 'o'); continue; }
                    if (ch != 'x') { sb.Append('.'); continue; }
                    bool edgeR = GemShape[y][x + 1] == 'o', edgeL = GemShape[y][x - 1] == 'o';
                    int rank = GemH - 2 - y; // 0 = bottom interior row … 8 = top
                    if (rank >= level) sb.Append(edgeL ? 't' : 'd');
                    else if (full) sb.Append(y == 3 && x == 3 ? 'w' : edgeR ? 'a' : 'h');
                    else sb.Append(edgeR ? 'r' : rank == level - 1 ? 'h' : 'a');
                }
                rows[y] = sb.ToString();
            }
            return rows;
        }

        /// <summary>The core gem: an Ink-outlined crystal whose stone interior fills bottom-up in Amber with
        /// <paramref name="fill"/> (9 visible levels); AmberLight when <paramref name="full"/>, the outline lit on the
        /// <paramref name="beat"/>; greyed when <paramref name="dim"/> (denied).</summary>
        public static void CoreGem(float x, float y, float fill, bool full, bool beat, bool dim)
        {
            int level = full ? GemH - 2 : Mathf.Clamp(Mathf.FloorToInt(fill * (GemH - 2) + 1e-3f), 0, GemH - 3);
            int key = level | (full ? 16 : 0) | (beat ? 32 : 0) | (dim ? 64 : 0);
            if (!gems.TryGetValue(key, out var art)) gems[key] = art = Sprite(GemRows(level, full, beat && !dim), dim: dim);
            DrawSprite(art, x, y);
        }

        /// <summary>A stone heart, amber-cored when <paramref name="full"/>, dark and cracked when empty.</summary>
        public static void Heart(float x, float y, bool full, float brightness = 1f)
        {
            heartFull ??= Sprite(HeartRows);
            heartEmpty ??= Sprite(HeartRows, empty: true);
            var t = full ? heartFull : heartEmpty;
            t.Draw(new Rect(Mathf.Round(x), Mathf.Round(y), t.W, t.H), 1f, brightness);
        }

        static Art heartFlash, glint;
        static readonly string[] GlintRows = { "..w..", "..w..", "wwwww", "..w..", "..w.." };

        /// <summary>A heart caught in a flash (just lost, just regained): its core pale, almost white.</summary>
        public static void HeartFlash(float x, float y)
        {
            heartFlash ??= Sprite(Swap(HeartRows, "ahr", "wwh"));
            DrawSprite(heartFlash, x, y);
        }

        /// <summary>A 5x5 pale star (the glint of a heart filling again), centred two pixels in from x, y.</summary>
        public static void Glint(float x, float y, float alpha = 1f)
        {
            glint ??= Sprite(GlintRows);
            DrawSprite(glint, x - 2, y - 2, alpha);
        }

        static readonly Dictionary<int, Art> heartParts = new();

        /// <summary>A heart being formed by heart stones (design/sistemas/piedras-de-corazon.md § 8): the stone shell
        /// around an Ink hollow (darker than a lost heart, no cracks), filled with solid amber from the bottom up to
        /// <paramref name="filled"/> of <paramref name="of"/> parts under a 1 px pale surface line.</summary>
        public static void HeartPart(float x, float y, int filled, int of)
        {
            of = Mathf.Max(1, of); filled = Mathf.Clamp(filled, 0, of);
            int key = of * 16 + filled;
            if (!heartParts.TryGetValue(key, out var art))
            {
                // The amber sits in rows 2..8 of the heart (7 rows, the low ones narrow). A part never lights fewer than
                // 3 rows (fewer is a speck at the tip) nor all 7 (that is a whole heart), and each count is its own level.
                const int top = 2, bottom = 8, all = bottom - top + 1;
                int lit = filled == 0 ? 0 : filled == of ? all
                    : Mathf.Min(Mathf.Clamp(Mathf.CeilToInt(all * filled / (float)of) + 1, 3, all - 1), all - (of - filled));
                int cut = bottom + 1 - Mathf.Max(lit, filled == 0 ? 0 : 1);
                var rows = new string[HeartRows.Length];
                for (int r = 0; r < rows.Length; r++)
                {
                    if (filled == of) { rows[r] = HeartRows[r]; continue; }
                    var cs = HeartRows[r].ToCharArray();
                    for (int k = 0; k < cs.Length; k++)
                    {
                        if ("hawr".IndexOf(cs[k]) < 0) continue;
                        cs[k] = r < cut ? 'o' : r == cut ? 'w' : cs[k] == 'r' ? 'r' : 'a';
                    }
                    rows[r] = new string(cs);
                }
                heartParts[key] = art = Sprite(rows);
            }
            DrawSprite(art, x, y);
        }

        /// <summary>A 7x7 amber crystal (cursor, prompts, fragments). <paramref name="dim"/> greys it.</summary>
        public static void Crystal(float x, float y, bool dim = false, float alpha = 1f)
        {
            crystal ??= Sprite(CrystalRows);
            crystalDim ??= Sprite(CrystalRows, dim: true);
            DrawSprite(dim ? crystalDim : crystal, x, y, alpha);
        }

        /// <summary>Size of the amber drop (the currency's mark) in game pixels.</summary>
        public static Vector2Int AmberDropSize => new(AmberDropRows[0].Length, AmberDropRows.Length);

        /// <summary>A 7x9 drop of amber, the currency's mark (HUD counter); <paramref name="dim"/> greys it.</summary>
        public static void AmberDrop(float x, float y, bool dim = false, float alpha = 1f)
        {
            amberDrop ??= Sprite(AmberDropRows);
            amberDropDim ??= Sprite(AmberDropRows, dim: true);
            DrawSprite(dim ? amberDropDim : amberDrop, x, y, alpha);
        }

        static Art amberDrop, amberDropDim;

        // A hollow 7x7 lozenge with a 2 px wall: reads as an opening, unlike the solid crystal (altars) and the square
        // blocker swatches.
        static readonly string[] PassageRows = { "...#...", "..###..", ".##.##.", "##...##", ".##.##.", "..###..", "...#..." };

        /// <summary>Width and height of the map's passage mark in game pixels, without its 1 px ink outline.</summary>
        public const int PassageSize = 7;

        /// <summary>The map's passage mark, centred on (<paramref name="cx"/>, <paramref name="cy"/>): a hollow 7x7
        /// lozenge in <paramref name="c"/> with a 1 px ink outline and an ink centre (both ends of a shortcut the map
        /// cannot draw joined).</summary>
        public static void Passage(float cx, float cy, Color c)
        {
            int half = PassageSize / 2;
            float mx = Mathf.Round(cx), my = Mathf.Round(cy), x = mx - half, y = my - half;
            // Ink backing: the same lozenge one pixel larger, so no corner covers what is beside the mark.
            for (int dy = -half - 1; dy <= half + 1; dy++)
            {
                int w = half + 1 - Mathf.Abs(dy);
                Fill(new Rect(mx - w, my + dy, 2 * w + 1, 1), Ink);
            }
            for (int r = 0; r < PassageRows.Length; r++)
                for (int k = 0; k < PassageRows[r].Length; k++)
                    if (PassageRows[r][k] == '#') Fill(new Rect(x + k, y + r, 1, 1), c);
        }

        // The six map-marker glyphs (economia-y-mejoras.md § 6), 7x7 like the passage mark: star, question, danger, chest,
        // door, eye. Bold 1-2 px strokes so they read at the real zoom; the ink backing is added when drawn.
        static readonly string[][] MarkerRows =
        {
            new[] { "...#...", "..###..", "#######", ".#####.", "..###..", ".##.##.", "##...##" },
            new[] { "..###..", ".##.##.", "....##.", "...##..", "...#...", ".......", "...#..." },
            new[] { "..###..", "..###..", "..###..", "...#...", "...#...", ".......", "..###.." },
            new[] { ".......", ".#####.", "#.....#", "#######", "#..#..#", "#.....#", "#######" },
            new[] { "..###..", ".#...#.", "#.....#", "#.....#", "#...#.#", "#.....#", "#.....#" },
            new[] { ".......", "..###..", ".#...#.", "#..#..#", ".#...#.", "..###..", "......." },
        };

        /// <summary>Width and height of a map-marker glyph in game pixels, without its 1 px ink outline.</summary>
        public const int MarkerSize = 7;

        /// <summary>Colour of marker glyph <paramref name="glyph"/>: AmberLight, the danger glyph in Danger.</summary>
        public static Color MarkerColor(int glyph) => glyph == 2 ? Danger : AmberLight;

        /// <summary>Map-marker glyph <paramref name="glyph"/> (0..5) centred on (<paramref name="cx"/>, <paramref name="cy"/>)
        /// in its colour, on a 1 px ink outline; <paramref name="alpha"/> fades it (the cursor's preview).</summary>
        public static void MarkerGlyph(int glyph, float cx, float cy, float alpha = 1f)
        {
            var rows = MarkerRows[((glyph % MarkerRows.Length) + MarkerRows.Length) % MarkerRows.Length];
            float x = Mathf.Round(cx) - MarkerSize / 2, y = Mathf.Round(cy) - MarkerSize / 2;
            var ink = new Color(Ink.r, Ink.g, Ink.b, alpha);
            var c = MarkerColor(glyph); c.a = alpha;
            for (int r = 0; r < MarkerSize; r++)
                for (int k = 0; k < MarkerSize; k++)
                    if (rows[r][k] == '#') Fill(new Rect(x + k - 1, y + r - 1, 3, 3), ink);
            for (int r = 0; r < MarkerSize; r++)
                for (int k = 0; k < MarkerSize; k++)
                    if (rows[r][k] == '#') Fill(new Rect(x + k, y + r, 1, 1), c);
        }

        /// <summary>The map cursor: four AmberLight corner brackets with ink rims around (<paramref name="cx"/>,
        /// <paramref name="cy"/>), 13 px across, breathing one pixel.</summary>
        public static void MapCursor(float cx, float cy)
        {
            float mx = Mathf.Round(cx), my = Mathf.Round(cy);
            int o = 6 + (Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f ? 1 : 0);
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            {
                float px = mx + sx * o, py = my + sy * o;
                // An L of 3 px each way pointing inwards, ink behind.
                var h = new Rect(sx < 0 ? px : px - 2, py, 3, 1);
                var v = new Rect(px, sy < 0 ? py : py - 2, 1, 3);
                Fill(new Rect(h.x - 1, h.y - 1, h.width + 2, h.height + 2), Ink);
                Fill(new Rect(v.x - 1, v.y - 1, v.width + 2, v.height + 2), Ink);
                Fill(h, AmberLight); Fill(v, AmberLight);
            }
        }

        /// <summary>Balanced wrap: the same number of lines as <see cref="Wrap"/> at <paramref name="maxWidth"/>, but
        /// at the narrowest width that still needs no more lines, so the lines come out of even length and no word is
        /// left alone on the last line (credits).</summary>
        public static List<string> WrapBalanced(string s, int maxWidth, int scale = 1)
        {
            var lines = Wrap(s, maxWidth, scale);
            if (lines.Count < 2) return lines;
            int lo = 1, hi = maxWidth;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Wrap(s, mid, scale).Count <= lines.Count && Fits(s, mid, scale)) hi = mid; else lo = mid + 1;
            }
            return Wrap(s, lo, scale);
        }

        // Every word fits within the width on its own.
        static bool Fits(string s, int w, int scale)
        {
            foreach (string word in s.Split(' ', '\n')) if (Measure(word, scale) > w) return false;
            return true;
        }

        /// <summary>The selection cursor: a crystal that bobs sideways, its right tip at <paramref name="x"/>.</summary>
        public static void Cursor(float x, float centerY)
        {
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 6f) * 0.9f);
            Crystal(x - CrystalSize + bob, Mathf.Round(centerY - CrystalSize / 2f));
        }

        /// <summary>A small down arrow (the dialogue's "continue").</summary>
        public static void ArrowDown(float x, float y)
        {
            arrowDown ??= Sprite(ArrowDownRows);
            DrawSprite(arrowDown, x, y);
        }

        /// <summary>A small up arrow (more above in a scrolled list), the same size as <see cref="ArrowDown"/>.</summary>
        public static void ArrowUp(float x, float y)
        {
            if (arrowUp == null)
            {
                var rows = (string[])ArrowDownRows.Clone();
                System.Array.Reverse(rows);
                arrowUp = Sprite(rows);
            }
            DrawSprite(arrowUp, x, y);
        }

        // A crack slot: a gem set in the stone. Filled glows amber; empty is a dark socket with a hairline crack.
        static readonly string[] SlotFullRows =
        {
            "...ooo...",
            "..ohhao..",
            ".ohwhaao.",
            "ohhaaaaro",
            "ohaaaaaro",
            "oaaaaarro",
            ".oaarrro.",
            "..orrro..",
            "...ooo...",
        };

        static readonly string[] SlotEmptyRows =
        {
            "...ooo...",
            "..odddo..",
            ".odkkkdo.",
            "odkkkckdo",
            "odkkckkdo",
            "odkkkckdo",
            ".odkckdo.",
            "..odddo..",
            "...ooo...",
        };

        static readonly string[] PipRows =
        {
            "..o..",
            ".oho.",
            "ohaao",
            ".oro.",
            "..o..",
        };

        static Art arrowUp, slotFull, slotEmpty, slotFlash, pipLit, pipDim;

        /// <summary>Size of a crack slot gem in game pixels.</summary>
        public const int SlotSize = 9;
        /// <summary>Size of a cost pip in game pixels.</summary>
        public const int PipSize = 5;

        /// <summary>Look of a crack slot.</summary>
        public enum SlotLook
        {
            /// <summary>Holds a veta: amber gem.</summary>
            Filled,
            /// <summary>Free: dark socket.</summary>
            Empty,
            /// <summary>Free and flashing (something did not fit): pale glint.</summary>
            Flash,
        }

        /// <summary>A 9x9 crack slot (the altar's "Grietas"; the progress page's core fragments).</summary>
        public static void Slot(float x, float y, SlotLook look)
        {
            slotFull ??= Sprite(SlotFullRows);
            slotEmpty ??= Sprite(SlotEmptyRows);
            slotFlash ??= Sprite(Swap(SlotFullRows, "ahr", "whh"));
            DrawSprite(look == SlotLook.Filled ? slotFull : look == SlotLook.Flash ? slotFlash : slotEmpty, x, y);
        }

        /// <summary>A 5x5 gem pip (a veta's cost). <paramref name="lit"/> amber, otherwise greyed stone.</summary>
        public static void Pip(float x, float y, bool lit)
        {
            pipLit ??= Sprite(PipRows);
            pipDim ??= Sprite(PipRows, dim: true);
            DrawSprite(lit ? pipLit : pipDim, x, y);
        }

        static string[] Swap(string[] rows, string from, string to)
        {
            var r = new string[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var cs = rows[i].ToCharArray();
                for (int k = 0; k < cs.Length; k++) { int j = from.IndexOf(cs[k]); if (j >= 0) cs[k] = to[j]; }
                r[i] = new string(cs);
            }
            return r;
        }

        /// <summary>
        /// Draws a white mask texture (point filtered) tinted with a kit colour, on the pixel grid. For pictures built
        /// at runtime from game data (the map's room shapes); the tint goes through <see cref="Out"/>.
        /// </summary>
        public static void Mask(Rect r, Texture2D mask, Color c)
        {
            Tint(c);
            GUI.DrawTexture(Snap(r), mask);
            GUI.color = Color.white;
        }

        /// <summary>A rectangle outline <paramref name="t"/> game pixels thick.</summary>
        public static void Outline(Rect r, Color c, int t = 1)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y + t, t, r.height - 2 * t), c);
            Fill(new Rect(r.xMax - t, r.y + t, t, r.height - 2 * t), c);
        }

        /// <summary>
        /// The panel heading: <paramref name="title"/> in amber at scale 2 centred on the panel, a carved line under it
        /// and a crystal in the middle (the composition of every panel, rule 6 of design/arte/ui-estilo.md).
        /// Returns the y just under the line.
        /// </summary>
        public static float PanelHeading(Rect panel, string title)
        {
            if (!string.IsNullOrEmpty(title)) TextCentered(panel.x + panel.width / 2f, panel.y + 10, title, Amber, 2);
            CarvedLine(panel.x + 24, panel.y + 36, panel.width - 48);
            Crystal(panel.x + panel.width / 2f - 3, panel.y + 33);
            return panel.y + 42;
        }

        /// <summary>A horizontal carved line: an ink groove with a dark stone lip under it.</summary>
        public static void CarvedLine(float x, float y, float w)
        {
            Fill(new Rect(x, y, w, 1), Ink);
            Fill(new Rect(x, y + 1, w, 1), Hex("3d3a33"));
        }

        // ------------------------------------------------------------------ font
        sealed class Glyph { public int W; public bool[,] Px; public Rect Uv; }

        static Dictionary<char, Glyph> glyphs;
        static Texture2D atlas;

        // Rows 0..6 are the cap height (row 6 is the baseline row), 7..8 the descender. Rows are separated by '/'.
        static readonly (char c, string rows)[] Source =
        {
            ('A', ".###./#...#/#...#/#####/#...#/#...#/#...#"),
            ('B', "####./#...#/#...#/####./#...#/#...#/####."),
            ('C', ".###./#...#/#..../#..../#..../#...#/.###."),
            ('D', "####./#...#/#...#/#...#/#...#/#...#/####."),
            ('E', "#####/#..../#..../####./#..../#..../#####"),
            ('F', "#####/#..../#..../####./#..../#..../#...."),
            ('G', ".###./#...#/#..../#.###/#...#/#...#/.####"),
            ('H', "#...#/#...#/#...#/#####/#...#/#...#/#...#"),
            ('I', "###/.#./.#./.#./.#./.#./###"),
            ('J', "..##/...#/...#/...#/#..#/#..#/.##."),
            ('K', "#...#/#..#./#.#../##.../#.#../#..#./#...#"),
            ('L', "#..../#..../#..../#..../#..../#..../#####"),
            ('M', "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#"),
            ('N', "#...#/##..#/##..#/#.#.#/#..##/#..##/#...#"),
            ('O', ".###./#...#/#...#/#...#/#...#/#...#/.###."),
            ('P', "####./#...#/#...#/####./#..../#..../#...."),
            ('Q', ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#"),
            ('R', "####./#...#/#...#/####./#.#../#..#./#...#"),
            ('S', ".####/#..../#..../.###./....#/....#/####."),
            ('T', "#####/..#../..#../..#../..#../..#../..#.."),
            ('U', "#...#/#...#/#...#/#...#/#...#/#...#/.###."),
            ('V', "#...#/#...#/#...#/#...#/#...#/.#.#./..#.."),
            ('W', "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#"),
            ('X', "#...#/#...#/.#.#./..#../.#.#./#...#/#...#"),
            ('Y', "#...#/#...#/.#.#./..#../..#../..#../..#.."),
            ('Z', "#####/....#/...#./..#../.#.../#..../#####"),
            ('a', "..../..../.##./...#/.###/#..#/.###"),
            ('b', "#.../#.../###./#..#/#..#/#..#/###."),
            ('c', "..../..../.###/#.../#.../#.../.###"),
            ('d', "...#/...#/.###/#..#/#..#/#..#/.###"),
            ('e', "..../..../.##./#..#/####/#.../.###"),
            ('f', ".##/#../###/#../#../#../#.."),
            ('g', "..../..../.###/#..#/#..#/#..#/.###/...#/.##."),
            ('h', "#.../#.../###./#..#/#..#/#..#/#..#"),
            ('i', "#/./#/#/#/#/#"),
            ('j', "..#/.../..#/..#/..#/..#/..#/..#/##."),
            ('k', "#.../#.../#..#/#.#./##../#.#./#..#"),
            ('l', "#./#./#./#./#./#./.#"),
            ('m', "...../...../##.#./#.#.#/#.#.#/#.#.#/#.#.#"),
            ('n', "..../..../###./#..#/#..#/#..#/#..#"),
            ('o', "..../..../.##./#..#/#..#/#..#/.##."),
            ('p', "..../..../###./#..#/#..#/#..#/###./#.../#..."),
            ('q', "..../..../.###/#..#/#..#/#..#/.###/...#/...#"),
            ('r', "..../..../#.##/##../#.../#.../#..."),
            ('s', "..../..../.###/#.../.##./...#/###."),
            ('t', ".#./.#./###/.#./.#./.#./..#"),
            ('u', "..../..../#..#/#..#/#..#/#..#/.###"),
            ('v', "...../...../#...#/#...#/#...#/.#.#./..#.."),
            ('w', "...../...../#...#/#...#/#.#.#/#.#.#/.#.#."),
            ('x', "..../..../#..#/#..#/.##./#..#/#..#"),
            ('y', "..../..../#..#/#..#/#..#/#..#/.###/...#/.##."),
            ('z', "..../..../####/...#/.##./#.../####"),
            ('0', ".###./#...#/#..##/#.#.#/##..#/#...#/.###."),
            ('1', ".#./##./.#./.#./.#./.#./###"),
            ('2', ".###./#...#/....#/...#./..#../.#.../#####"),
            ('3', "####./....#/....#/.###./....#/....#/####."),
            ('4', "...#./..##./.#.#./#..#./#####/...#./...#."),
            ('5', "#####/#..../####./....#/....#/#...#/.###."),
            ('6', ".###./#..../#..../####./#...#/#...#/.###."),
            ('7', "#####/....#/...#./..#../.#.../.#.../.#..."),
            ('8', ".###./#...#/#...#/.###./#...#/#...#/.###."),
            ('9', ".###./#...#/#...#/.####/....#/....#/.###."),
            (' ', ".../.../.../.../.../.../..."),
            ('.', "././././././#"),
            (',', "../../../../../../.#/#."),
            (':', "./././#/././#"),
            (';', "../../../.#/../../.#/#."),
            ('!', "#/#/#/#/#/./#"),
            ('¡', "./././#/./#/#/#/#"),
            ('?', ".###./#...#/....#/...#./..#../...../..#.."),
            ('¿', "...../...../..#../...../..#../.#.../#..../#...#/.###."),
            ('-', ".../.../.../###/.../.../..."),
            ('–', "..../..../..../####/..../..../...."),
            ('—', "....../....../....../######/....../....../......"),
            ('_', "...../...../...../...../...../...../#####"),
            ('·', "./././#/././."),
            ('…', "...../...../...../...../...../...../#.#.#"),
            ('(', ".#/#./#./#./#./#./.#"),
            (')', "#./.#/.#/.#/.#/.#/#."),
            ('/', "....#/...#./...#./..#../.#.../.#.../#...."),
            ('\'', "#/#/././././."),
            ('"', "#.#/#.#/.../.../.../.../..."),
            ('%', "##..#/##..#/...#./..#../.#.../#..##/#..##"),
            ('+', ".../.../.#./###/.#./.../..."),
            ('=', ".../.../###/.../###/.../..."),
            ('›', ".../#../.#./..#/.#./#../..."),
            ('<', "..../...#/..#./.#../..#./...#/...."),
            ('>', "..../#.../.#../..#./.#../#.../...."),
            ('→', "...../..#../...#./#####/...#./..#../....."),
            ('←', "...../..#../.#.../#####/.#.../..#../....."),
            ('↑', "..#../.###./#.#.#/..#../..#../..#../..#.."),
            ('↓', "..#../..#../..#../..#../#.#.#/.###./..#.."),
            ('×', ".../.../#.#/.#./#.#/.../..."),
            ('*', ".../#.#/.#./#.#/.../.../..."),
        };

        static void BuildFont()
        {
            glyphs = new Dictionary<char, Glyph>();
            foreach (var (c, rows) in Source) glyphs[c] = Parse(rows);
            // Accented letters: the base glyph plus a mark in the rows above it.
            Accent('á', 'a', Acute); Accent('é', 'e', Acute); Accent('ó', 'o', Acute); Accent('ú', 'u', Acute);
            Accent('Á', 'A', Acute); Accent('É', 'E', Acute); Accent('Í', 'I', Acute); Accent('Ó', 'O', Acute); Accent('Ú', 'U', Acute);
            Accent('ñ', 'n', Tilde); Accent('Ñ', 'N', Tilde); Accent('ü', 'u', Dots); Accent('ö', 'o', Dots); Accent('Ü', 'U', Dots);
            glyphs['í'] = Shift(Parse(".#/#./../#./#./#./#./#."), -1); // í: the dot becomes the accent
            ApplyFontFile(); // -nucleoFont A|B|C: an alternative font over these (PixelUi.Fonts.cs)

            // Atlas: one row, a column of padding between glyphs.
            int aw = 1;
            foreach (var g in glyphs.Values) aw += g.W + 1;
            int ah = LineHeight + 2;
            var px = new Color[aw * ah];
            int ax = 1;
            foreach (var g in glyphs.Values)
            {
                for (int y = 0; y < LineHeight; y++)
                for (int x = 0; x < g.W; x++)
                    if (g.Px[x, y]) Put(px, aw, ah, ax + x, y + 1, Color.white);
                // UVs are bottom-up.
                g.Uv = new Rect(ax / (float)aw, (ah - 1 - LineHeight) / (float)ah, g.W / (float)aw, LineHeight / (float)ah);
                ax += g.W + 1;
            }
            atlas = Upload(px, aw, ah).Layers[0].mask; // white glyphs: a single mask
        }

        // Cell rows: 0..1 room for accents on capitals, 2..8 cap height, 9..10 descender.
        const int Top = 2;

        static Glyph Parse(string rows)
        {
            string[] r = rows.Split('/');
            int w = 0;
            foreach (var s in r) w = Mathf.Max(w, s.Length);
            var g = new Glyph { W = w, Px = new bool[w, LineHeight] };
            for (int y = 0; y < r.Length && y + Top < LineHeight; y++)
                for (int x = 0; x < r[y].Length; x++)
                    g.Px[x, y + Top] = r[y][x] == '#';
            return g;
        }

        static Glyph Shift(Glyph g, int dy)
        {
            var n = new Glyph { W = g.W, Px = new bool[g.W, LineHeight] };
            for (int y = 0; y < LineHeight; y++)
                for (int x = 0; x < g.W; x++)
                    if (g.Px[x, y] && y + dy >= 0 && y + dy < LineHeight) n.Px[x, y + dy] = true;
            return n;
        }

        delegate void Mark(Glyph g, int baseRow);
        static void Acute(Glyph g, int row) { int c = g.W / 2; Set(g, c + 1, row); Set(g, c, row + 1); }
        static void Tilde(Glyph g, int row)
        {
            for (int x = 0; x < g.W; x++)
            {
                if (x % 2 == 1) Set(g, x, row);
                else if (x < g.W - 1) Set(g, x, row + 1);
            }
        }
        static void Dots(Glyph g, int row) { Set(g, 0, row + 1); Set(g, g.W - 1, row + 1); }
        static void Set(Glyph g, int x, int y) { if (x >= 0 && x < g.W && y >= 0 && y < LineHeight) g.Px[x, y] = true; }

        static void Accent(char c, char b, Mark mark)
        {
            var src = glyphs[b];
            var g = new Glyph { W = src.W, Px = (bool[,])src.Px.Clone() };
            bool upper = char.IsUpper(b);
            mark(g, upper ? 0 : Top - 1); // capitals: rows 0..1; lowercase: rows 1..2 (the x-height starts at row 4)
            glyphs[c] = g;
        }

        static Glyph G(char c)
        {
            if (glyphs == null) BuildFont();
            return glyphs.TryGetValue(c, out var g) ? g : glyphs['?'];
        }

        /// <summary>True when the font has a glyph for <paramref name="c"/> (otherwise it draws '?').</summary>
        public static bool HasGlyph(char c)
        {
            if (glyphs == null) BuildFont();
            return glyphs.ContainsKey(c);
        }

        /// <summary>Width of <paramref name="s"/> in game pixels at <paramref name="scale"/>.</summary>
        public static int Measure(string s, int scale = 1)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int w = 0;
            foreach (char c in s) w += G(c).W + 1;
            return (w - 1) * scale;
        }

        /// <summary>Draws <paramref name="s"/> with its top-left (accent rows included) at x, y.</summary>
        public static void Text(float x, float y, string s, Color c, int scale = 1, bool shadow = true, int maxChars = int.MaxValue)
        {
            if (string.IsNullOrEmpty(s)) return;
            x = Mathf.Round(x); y = Mathf.Round(y);
            if (shadow) DrawRun(x + scale, y + scale, s, new Color(Shadow.r, Shadow.g, Shadow.b, Shadow.a * c.a), scale, maxChars);
            DrawRun(x, y, s, c, scale, maxChars);
        }

        static void DrawRun(float x, float y, string s, Color c, int scale, int maxChars)
        {
            Tint(c);
            int n = 0;
            foreach (char ch in s)
            {
                if (n++ >= maxChars) break;
                var g = G(ch);
                if (ch != ' ') GUI.DrawTextureWithTexCoords(new Rect(x, y, g.W * scale, LineHeight * scale), atlas, g.Uv);
                x += (g.W + 1) * scale;
            }
            GUI.color = Color.white;
        }

        /// <summary>Draws <paramref name="s"/> centred on <paramref name="cx"/>.</summary>
        public static void TextCentered(float cx, float y, string s, Color c, int scale = 1, bool shadow = true)
            => Text(Mathf.Round(cx - Measure(s, scale) / 2f), y, s, c, scale, shadow);

        /// <summary>Draws <paramref name="s"/> ending at <paramref name="right"/>.</summary>
        public static void TextRight(float right, float y, string s, Color c, int scale = 1, bool shadow = true)
            => Text(right - Measure(s, scale), y, s, c, scale, shadow);

        /// <summary>Splits <paramref name="s"/> into lines no wider than <paramref name="maxWidth"/> game pixels.</summary>
        public static List<string> Wrap(string s, int maxWidth, int scale = 1)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(s)) return lines;
            foreach (string para in s.Split('\n'))
            {
                string cur = "";
                foreach (string word in para.Split(' '))
                {
                    string next = cur.Length == 0 ? word : cur + " " + word;
                    if (cur.Length > 0 && Measure(next, scale) > maxWidth) { lines.Add(cur); cur = word; }
                    else cur = next;
                }
                lines.Add(cur);
            }
            return lines;
        }

        /// <summary>
        /// Draws word-wrapped text; only the first <paramref name="maxChars"/> characters show (the typewriter), but the
        /// wrap is computed on the whole text so words never jump lines while they appear. Returns the height used.
        /// </summary>
        public static float TextWrapped(Rect r, string s, Color c, int scale = 1, int maxChars = int.MaxValue, bool center = false, int lineGap = 1)
        {
            var lines = Wrap(s, (int)r.width, scale);
            float y = r.y;
            int left = maxChars;
            foreach (var line in lines)
            {
                if (left <= 0) break;
                float x = center ? r.x + Mathf.Round((r.width - Measure(line, scale)) / 2f) : r.x;
                Text(x, y, line, c, scale, true, left);
                left -= line.Length + 1; // the space (or newline) the wrap consumed
                y += (LineHeight + lineGap) * scale;
            }
            return lines.Count * (LineHeight + lineGap) * scale;
        }

        // ------------------------------------------------------------------ baked titles
        static readonly Dictionary<string, Art> titles = new();

        /// <summary>
        /// Draws a big title: the letters at scale 1 with an amber gradient, a stone-dark outline and a crack of light,
        /// baked once into a texture and drawn at <paramref name="scale"/>, centred on <paramref name="cx"/>.
        /// </summary>
        public static void Title(float cx, float y, string s, int scale, float brightness = 1f)
        {
            if (!titles.TryGetValue(s, out var tex) || tex == null) titles[s] = tex = BakeTitle(s);
            float w = tex.W * scale, h = tex.H * scale;
            tex.Draw(new Rect(Mathf.Round(cx - w / 2f), Mathf.Round(y), w, h), 1f, brightness);
        }

        static readonly Dictionary<string, (Art stone, Art core)> carved = new();
        const int CarveRes = 5; // the carved title is baked at 5 texels per font pixel: a bevel, the stone face and a 1-texel core seam

        /// <summary>Size in game pixels of <see cref="CarvedTitle"/> for <paramref name="s"/> at <paramref name="scale"/>.</summary>
        public static Vector2Int CarvedTitleSize(string s, int scale)
        {
            var a = Carved(s).stone;
            return new Vector2Int(a.W * scale, a.H * scale);
        }

        /// <summary>
        /// The game's name carved in stone: each letter a bevelled block of the golem's stone (lit top-left, shadowed
        /// bottom-right, chisel marks), outlined in ink with a drop shadow, and a seam of amber core light running
        /// through the middle of its strokes. <paramref name="core"/> (0..1) is how bright the core burns, for a slow
        /// pulse like the resting golem's. Baked once at <c>CarveRes</c> texels per font pixel and drawn at the integer
        /// <paramref name="scale"/>, centred on <paramref name="cx"/>; <paramref name="alpha"/> fades all of it.
        /// </summary>
        public static void CarvedTitle(float cx, float y, string s, int scale, float core, float alpha = 1f)
        {
            var (stone, coreArt) = Carved(s);
            float w = stone.W * scale, h = stone.H * scale;
            var r = new Rect(Mathf.Round(cx - w / 2f), Mathf.Round(y), w, h);
            stone.Draw(r, alpha);
            coreArt.Draw(r, alpha * Mathf.Lerp(0.65f, 1f, core), Mathf.Lerp(0.85f, 1.12f, core));
        }

        static (Art stone, Art core) Carved(string s)
        {
            if (carved.TryGetValue(s, out var a) && a.stone != null) return a;
            const int R = CarveRes, M = 4; // margin for the bolding, outline and shadow
            int fw = Measure(s), fh = LineHeight;
            int tw = fw * R + 2 * M, th = fh * R + 2 * M;
            var on = new bool[tw, th];
            int x0 = 0;
            foreach (char ch in s)
            {
                var g = G(ch);
                for (int gy = 0; gy < LineHeight; gy++)
                    for (int gx = 0; gx < g.W; gx++)
                        if (g.Px[gx, gy])
                            for (int sy = 0; sy < R; sy++)
                                for (int sx = 0; sx < R; sx++) on[M + (x0 + gx) * R + sx, M + gy * R + sy] = true;
                x0 += g.W + 1;
            }
            // Bold by one texel all round: 7-texel strokes, a bevel, three texels of stone and a 1-texel core in the middle.
            var bold = new bool[tw, th];
            for (int y = 1; y < th - 1; y++)
                for (int x = 1; x < tw - 1; x++)
                    for (int oy = -1; oy <= 1 && !bold[x, y]; oy++)
                        for (int ox = -1; ox <= 1; ox++) if (on[x + ox, y + oy]) { bold[x, y] = true; break; }
            on = bold;
            bool On(int x, int y) => x >= 0 && y >= 0 && x < tw && y < th && on[x, y];
            // Chebyshev distance to the nearest empty texel (1 = the rim of a stroke).
            var dist = new int[tw, th];
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    if (!on[x, y]) continue;
                    int d = 1;
                    while (d < 5)
                    {
                        bool full = true;
                        for (int oy = -d; oy <= d && full; oy++)
                            for (int ox = -d; ox <= d && full; ox++) if (!On(x + ox, y + oy)) full = false;
                        if (!full) break;
                        d++;
                    }
                    dist[x, y] = d;
                }
            int capTopTex = M + capTop * R, capBottom = M + LineHeight * R;
            var stonePx = new Color[tw * th]; var corePx = new Color[tw * th];
            Color hi = Hex("cfc5ae"), light = Hex("a99f8f"), mid = Hex("837b75"), low = Hex("5f5a5c"), dark = Hex("3f3b45"), shadow = Hex("110e17");
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    Color c = Color.clear;
                    if (on[x, y])
                    {
                        float v = Mathf.InverseLerp(capTopTex, capBottom, y); // 0 at the cap top, 1 at the baseline
                        int d = dist[x, y];
                        if (d >= 4)
                        {
                            // The core seam: amber, hotter at the top, deeper at the foot (the title's old gradient).
                            Color k = v < 0.25f ? AmberLight : v < 0.7f ? Amber : AmberDeep;
                            if (Rand(x / 3, y / 3, 77) < 0.15f) k = AmberDeep; // embers along the seam
                            Put(corePx, tw, th, x, y, k);
                            c = dark; // under the core: the groove (shows when the core dims)
                        }
                        else if (d == 1)
                        {
                            if (!On(x, y - 1)) c = hi;            // top bevel catches the light
                            else if (!On(x, y + 1)) c = dark;     // bottom bevel in shadow
                            else if (!On(x - 1, y)) c = light;    // left face
                            else c = low;                         // right face
                        }
                        else
                        {
                            c = v < 0.35f ? light : v < 0.75f ? mid : low;
                            // chisel marks: a few dark nicks so the face reads as cut stone, not plastic
                            if (Rand(x, y, 91) < 0.07f) c = v < 0.5f ? mid : dark;
                            // the seam's lips: one texel of shadow beside the core
                            if (d == 3 && (On(x + 1, y) && dist[x + 1, y] >= 4 || On(x, y + 1) && dist[x, y + 1] >= 4)) c = low;
                        }
                    }
                    else
                    {
                        bool edge = false;
                        for (int oy = -1; oy <= 1 && !edge; oy++)
                            for (int ox = -1; ox <= 1 && !edge; ox++) if (On(x + ox, y + oy)) edge = true;
                        if (edge) c = Ink;
                        else if (On(x - 2, y - 2) || On(x - 1, y - 2) || On(x - 2, y - 1)) c = new Color(shadow.r, shadow.g, shadow.b, 0.8f);
                    }
                    Put(stonePx, tw, th, x, y, c);
                }
            a = (Upload(stonePx, tw, th), Upload(corePx, tw, th));
            carved[s] = a;
            return a;
        }

        static Art BakeTitle(string s)
        {
            int tw = Measure(s) + 4, th = LineHeight + 3;
            var on = new bool[tw, th];
            int x0 = 2;
            foreach (char ch in s)
            {
                var g = G(ch);
                for (int y = 0; y < LineHeight; y++)
                    for (int x = 0; x < g.W; x++)
                        if (g.Px[x, y]) on[x0 + x, y + 1] = true;
                x0 += g.W + 1;
            }
            Color[] grad = { Hex("fff1c4"), AmberLight, AmberLight, Amber, Amber, Amber, AmberDeep, AmberDeep, Hex("a8552a") };
            var px = new Color[tw * th];
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                Color c = Color.clear;
                if (on[x, y])
                {
                    int row = y - 1 - capTop; // 0 at the cap top
                    c = row < 0 ? AmberLight : grad[Mathf.Clamp(row, 0, grad.Length - 1)];
                }
                else
                {
                    bool edge = false, below = false;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx >= 0 && ny >= 0 && nx < tw && ny < th && on[nx, ny]) edge = true;
                        }
                    if (y > 0 && x > 0 && on[x - 1, y - 1]) below = true;
                    if (edge) c = Ink;
                    else if (below) c = Hex("3a2418");
                }
                Put(px, tw, th, x, y, c);
            }
            return Upload(px, tw, th);
        }
    }
}
