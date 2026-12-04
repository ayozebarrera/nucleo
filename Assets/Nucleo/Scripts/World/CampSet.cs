using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The drawings the friend hangs for each memory (campamento-y-peticiones.md § 3.1 D1-D4 and § 9): tiny pixel-art
    /// pictures on the paper's own 14x20 grid, in the UI kit's palette (design/arte/ui-estilo.md: ink, amber, teal).
    /// At the game's zoom a sheet is 14x20 px (14, not 16: four sheets and the gaps between them fit the rope between
    /// the posts; at 16 they touched and read as two), so each is line art, one pixel thick, with most of the paper left
    /// bare: filled shapes read as a stain at that size. '#' charcoal, 'a' amber, 't' teal.
    /// </summary>
    public static class CampArt
    {
        /// <summary>Sheet size in pixels.</summary>
        public const int W = 14, H = 20;
        /// <summary>Metres per sheet pixel (the game's pixel: 24 to the metre).</summary>
        public const float Pixel = 1f / 24f;

        static readonly Dictionary<string, string[]> Pictures = new()
        {
            // MEMORIA_1: a city of stone seen from above, very far down, between the walls of the chasm; two lights
            ["ciudad"] = new[]
            {
                "..............",
                "..............",
                ".#..........#.",
                ".#..........#.",
                "..#........#..",
                "..#........#..",
                "...#......#...",
                "...#......#...",
                "....#....#....",
                "....#....#....",
                "..............",
                "..............",
                ".....##.......",
                ".....#a..##...",
                "..##.##..a#...",
                "..##.##.###...",
                ".###########..",
                "..............",
                "..............",
                "..............",
            },
            // MEMORIA_2 (§ 9.1): the friend as a child, asleep on the golem's stone arm; the core lit in the chest
            ["nino"] = new[]
            {
                "..............",
                "..............",
                "..######......",
                ".#......#.....",
                ".#.#..#.#.....",
                ".#......#.....",
                "..######......",
                ".#......#.....",
                "#...aa...#....",
                "#...aa...#.tt.",
                "#........#tttt",
                "#........#####",
                "#........#....",
                "#........#....",
                ".########.....",
                ".#......#.....",
                ".#......#.....",
                "..............",
                "..............",
                "..............",
            },
            // MEMORIA_3 (§ 3.1 D3, the mural of L6): his people, cores lit, drinking from the spring that rises between them
            ["manantial"] = new[]
            {
                "..............",
                "..............",
                "..............",
                ".....t..t.....",
                "......tt......",
                "##....tt....##",
                "##....tt....##",
                ".#....tt....#.",
                "#a#...tt...#a#",
                ".#.#..tt..#.#.",
                ".#..#.tt.#..#.",
                ".#....tt....#.",
                "#.#..tttt..#.#",
                "#.#.tttttt.#.#",
                "##############",
                "...#tttttt#...",
                "....######....",
                "..............",
                "..............",
                "..............",
            },
            // MEMORIA_4 (§ 3.1 D4): the last sentinel, still on guard with spear and shield, its visor lit
            ["centinela"] = new[]
            {
                "..............",
                "...........#..",
                "..........###.",
                ".....####..#..",
                ".....#tt#..#..",
                ".....####..#..",
                "......##...#..",
                ".#########.#..",
                ".#.#.#aa#.##..",
                ".#.#.#..#..#..",
                ".#.#.#..#..#..",
                ".###.####..#..",
                "..#..#..#..#..",
                ".....#..#..#..",
                ".....#..#..#..",
                "....##..##.#..",
                "..##########..",
                "..............",
                "..............",
                "..............",
            },
        };

        /// <summary>The paper's colour (the light tone of GlyphArt.PaperMat), flat.</summary>
        public const string PaperColour = "c99e68";

        static Texture2D paper;
        /// <summary>The torn sheet the pictures are drawn on (alpha mask, W x H).</summary>
        public static Texture2D Paper => paper != null ? paper : paper = GlyphArt.PaperOf(W, H);

        /// <summary>One ink of a picture: its mask and its ramp (hex) with an optional glow.</summary>
        public readonly struct Layer
        {
            /// <summary>Alpha mask.</summary>
            public readonly Texture2D Mask;
            /// <summary>Ramp colour (flat: pixel art) and emission (may be null).</summary>
            public readonly string Colour, Emission;
            /// <summary>Makes a layer.</summary>
            public Layer(Texture2D mask, string colour, string emission) { Mask = mask; Colour = colour; Emission = emission; }
        }

        // ink (charcoal), amber and teal of PixelUi
        static readonly (char ch, string colour, string emission)[] Inks = { ('#', "1c1924", null), ('a', "f5b45c", "f5b45c"), ('t', "22a6a6", null) };
        static readonly Dictionary<string, Texture2D> masks = new();

        /// <summary>True if <paramref name="art"/> is a known picture.</summary>
        public static bool Has(string art) => art != null && Pictures.ContainsKey(art);

        /// <summary>The rows of a picture, top first (for tests).</summary>
        public static string[] Rows(string art) => Pictures[art];

        /// <summary>The layers of picture <paramref name="art"/> (empty if unknown).</summary>
        public static List<Layer> Layers(string art)
        {
            var list = new List<Layer>();
            if (!Has(art)) return list;
            var rows = Pictures[art];
            foreach (var ink in Inks)
            {
                string key = art + ink.ch;
                if (!masks.TryGetValue(key, out var tex) || tex == null)
                {
                    var px = new Color32[W * H]; bool any = false;
                    for (int r = 0; r < H; r++)
                        for (int c = 0; c < W; c++)
                            if (rows[r][c] == ink.ch) { px[(H - 1 - r) * W + c] = new Color32(255, 255, 255, 255); any = true; }
                    if (!any) continue;
                    tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "CampArt_" + key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    tex.SetPixels32(px); tex.Apply(false, true);
                    masks[key] = tex;
                }
                list.Add(new Layer(tex, ink.colour, ink.emission));
            }
            return list;
        }
    }

    /// <summary>
    /// What grows around the friend in G1 (campamento-y-peticiones.md § 3): the awning with its rope and the shelf of
    /// jars, a drawing per memory, and the site of each request. Built from the camp's stage; when the friend finishes a
    /// conversation the changed things appear in front of the golem (a short pop and a small sound). Sits on the
    /// friend's transform, so positions are local to him as in Friend.cs.
    /// </summary>
    public sealed class CampSet : MonoBehaviour
    {
        RoomKit kit; GameState state; CampDirector camp; RoomView room;
        Transform root, hips; int version;
        readonly Dictionary<string, (string look, GameObject go, GameObject swarm)> slots = new();

        /// <summary>Builds the set for the current state. <paramref name="roomView"/> (may be null) hosts the fireflies.</summary>
        public void Init(RoomKit roomKit, GameState gameState, CampDirector director, RoomView roomView = null)
        {
            kit = roomKit; state = gameState; camp = director; room = roomView;
            hips = FindDeep(transform, "Hips");
            root = new GameObject("CampSet").transform;
            root.SetParent(transform, false);
            // the fire's warm pool (on the root: hidden with the set at the title)
            var lp = camp.View.light;
            if (lp != null && lp.Valid)
            {
                var pool = new GameObject("CampLight").AddComponent<Nucleo.Rendering.LightPool>();
                pool.Def = lp;
                pool.transform.SetParent(root, false);
                pool.transform.localPosition = CampView.V3(lp.at);
            }
            Refresh(false);
            version = camp.Version;
        }

        void Update()
        {
            if (camp == null) return;
            var g = ZoneGame.Current;
            bool show = g == null || !g.TitleOpen; // the title's set is the night of the prologue: none of this
            if (root.gameObject.activeSelf != show)
            {
                root.gameObject.SetActive(show);
                foreach (var s in slots.Values) if (s.swarm != null) s.swarm.SetActive(show);
                if (slots.TryGetValue("belt", out var b) && b.go != null) b.go.SetActive(show);
            }
            if (camp.Version != version) { version = camp.Version; Refresh(true); }
            Chime(g);
        }

        float chimeAt = -99f;
        // The chime sounds very softly when the golem passes close under it (mundo-vivo.md C.1, C3).
        void Chime(ZoneGame g)
        {
            if (g == null || !show(g) || !slots.TryGetValue("x:carrillon", out var c) || c.go == null) return;
            var ch = camp.View.chime;
            if (ch == null || Time.time - chimeAt < ch.cooldown) return;
            if (Mathf.Abs(g.PlayerPosition.x - c.go.transform.position.x) > ch.radius) return;
            chimeAt = Time.time;
            Nucleo.Audio.NucleoAudio.Current?.Play(ch.sound, c.go.transform.position, ch.volume);
        }

        static bool show(ZoneGame g) => !g.TitleOpen;

        void Refresh(bool animate)
        {
            var st = camp.Stage(state); var v = camp.View; var c = camp.Config;
            bool changed = Set("base", st.camp ? "base" : null, Vector3.zero, null, false);
            for (int i = 0; i < st.jars.Length && i < v.jars.Length; i++)
                changed |= Set("jar" + i, !st.camp ? null : st.jars[i] ? "jar:" + c.jars[i].fill : "jar", CampView.V3(v.jars[i].at), null, animate);
            for (int i = 0; i < st.drawings.Length && i < v.drawings.Length; i++)
                changed |= Set("drawing" + i, st.camp && st.drawings[i] ? "drawing:" + c.drawings[i].art : null, CampView.V3(v.drawings[i].at), v.drawings[i], animate);
            for (int i = 0; i < st.requests.Length && i < v.requests.Length; i++)
                changed |= Set("request" + i, Camp.SiteLook(st, c, i), CampView.V3(v.requests[i].at), null, animate);
            // what the friend lent hangs at his belt while it is not away with the golem (§ 3.1 P3': the canteen comes back)
            string belt = null;
            foreach (var r in c.requests)
                if (!string.IsNullOrEmpty(r.lent) && st.camp && !Camp.LentAway(state, r) && v.Look("belt:" + r.lent) != null) { belt = "belt:" + r.lent; break; }
            Set("belt", hips != null ? belt : null, CampView.V3(v.belt), null, false, hips);
            // mundo-vivo.md part C: what comes with the stages and the milestones, and the chalk map of the descent
            foreach (var x in c.extras)
                changed |= Set("x:" + x.id, CampGrowth.Shows(state, x) ? x.look : null, CampView.V3(x.at), null, animate);
            changed |= SetChalk(animate);
            if (changed && animate) Nucleo.Audio.NucleoAudio.Current?.Play(v.appearSound, transform.position, v.appearVolume);
            Debug.Log($"[Camp] {st}");
        }

        bool Set(string slot, string look, Vector3 at, CampAnchorDef drawing, bool animate, Transform parent = null)
        {
            slots.TryGetValue(slot, out var cur);
            if (cur.look == look) return false;
            if (cur.go != null) Destroy(cur.go);
            if (cur.swarm != null) Destroy(cur.swarm);
            GameObject go = null, swarm = null;
            if (look != null)
            {
                go = drawing != null ? Drawing(look, at, drawing) : CampKit.Build(camp.View, kit, parent != null ? parent : root, look, at);
                if (go != null && animate) go.AddComponent<CampAppear>().seconds = camp.View.appearSeconds;
                var def = camp.View.Look(look);
                if (go != null && def != null && def.fireflies > 0 && room != null)
                {
                    // the room's own fireflies (the same as round a pickup), in the room's space
                    var p = room.transform.InverseTransformPoint(go.transform.TransformPoint(CampView.V3(def.fireflyAt)));
                    swarm = room.AddFireflyCluster(p, def.fireflies, def.fireflySpread);
                    if (swarm != null && !root.gameObject.activeSelf) swarm.SetActive(false);
                }
            }
            slots[slot] = (look, go, swarm);
            return true;
        }

        // The chalk map (C.2): drawn again only when what it shows changes (a band, the core).
        bool SetChalk(bool animate)
        {
            var c = camp.Config.chalk;
            string key = null;
            if (CampGrowth.ChalkShown(state, c))
            {
                var bands = CampGrowth.ChalkBands(state, c, ZoneGame.Current != null ? ZoneGame.Current.LivingCfg : null);
                key = "chalk:" + string.Join(",", System.Array.ConvertAll(bands, b => b ?? "-")) + (CampGrowth.ChalkCore(state, c) ? ":core" : "");
            }
            slots.TryGetValue("chalk", out var cur);
            if (cur.look == key) return false;
            if (cur.go != null) Destroy(cur.go);
            GameObject go = null;
            if (key != null)
            {
                var bands = CampGrowth.ChalkBands(state, c, ZoneGame.Current != null ? ZoneGame.Current.LivingCfg : null);
                var size = new Vector2(c.width, c.height) * CampArt.Pixel;
                go = new GameObject("ChalkMap");
                go.transform.SetParent(root, false);
                go.transform.localPosition = CampView.V3(c.at);
                int n = 0;
                foreach (var (mask, colour) in ChalkMap.Draw(c.width, c.height, bands, CampGrowth.ChalkCore(state, c)))
                {
                    // flat chalk with a faint glow of its own: under the awning's shade the lit ramp would swallow it
                    var mat = GlyphArt.Ink(kit.coat, colour, colour, colour, colour, Nucleo.Rendering.NucleoPalette.Hex(colour) * 0.3f);
                    mat.SetTexture("_MainTex", mask);
                    GlyphArt.Put(go.transform, "Chalk" + n, -1, size, mat, new Vector3(size.x * 0.5f, -size.y * 0.5f, -0.005f * n++));
                }
                if (animate) go.AddComponent<CampAppear>().seconds = camp.View.appearSeconds;
            }
            slots["chalk"] = (key, go, null);
            return true;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
            return null;
        }

        // A sheet hanging from the rope by a peg: `at` is where the peg bites the rope.
        GameObject Drawing(string look, Vector3 at, CampAnchorDef d)
        {
            var size = new Vector2(CampArt.W, CampArt.H) * CampArt.Pixel; // one sheet pixel = one game pixel
            var sheet = new GameObject(look);
            sheet.transform.SetParent(root, false);
            sheet.transform.localPosition = at;
            sheet.transform.localRotation = Quaternion.Euler(0f, 0f, d.tilt);
            var centre = new Vector3(0f, -size.y * 0.5f + 0.04f, 0f);
            // flat, light paper: under the awning the lit paper ramp falls to its shadow tone and swallows the ink
            var paper = GlyphArt.Ink(kit.coat, CampArt.PaperColour, CampArt.PaperColour, CampArt.PaperColour, CampArt.PaperColour);
            paper.SetTexture("_MainTex", CampArt.Paper);
            GlyphArt.Put(sheet.transform, "Paper", -1, size, paper, centre);
            int n = 0;
            foreach (var layer in CampArt.Layers(look.Substring(look.IndexOf(':') + 1)))
            {
                var ink = GlyphArt.Ink(kit.coat, layer.Colour, layer.Colour, layer.Colour, layer.Colour,
                    layer.Emission != null ? Nucleo.Rendering.NucleoPalette.Hex(layer.Emission) * 0.35f : default);
                ink.SetTexture("_MainTex", layer.Mask);
                GlyphArt.Put(sheet.transform, "Ink" + n, -1, size, ink, centre + new Vector3(0f, 0f, -0.01f * ++n));
            }
            CampKit.Build(camp.View, kit, sheet.transform, "drawingPeg", new Vector3(0f, -0.02f, -0.04f));
            return sheet;
        }
    }
}
