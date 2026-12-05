using System.Collections.Generic;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The giant people's glyphs (design/zonas/la-grieta.md GD1/GD2): the three signs of G9's inscription, drawn the
    /// same everywhere they appear so the player connects them without a word of help: the mural of G9's shrine, the
    /// glyph doors ('L'), the friend's copied sheets and stones at his camp in G1, and the mural of G1's hideout.
    /// Each sign is a pixel bitmap in one shared alpha sheet; a sign is a flat textured quad (alpha clipped, no outline)
    /// laid on a stone face or a paper sheet, never a stack of primitives.
    /// </summary>
    public static class GlyphArt
    {
        /// <summary>How many signs the inscription has.</summary>
        public const int Count = 3;

        // 7x7 signs ('#' = ink), read as: "abrir" (a doorway), "raíz" (a trunk splitting into roots), "núcleo" (the core).
        static readonly string[][] Signs =
        {
            new[] { "#######", "#.....#", "#.....#", "#..#..#", "#..#..#", "#.....#", "##...##" },
            new[] { "...#...", "...#...", "..###..", ".#.#.#.", "#..#..#", "..#.#..", ".#...#." },
            new[] { "..###..", ".#...#.", "#..#..#", "#.###.#", "#..#..#", ".#...#.", "..###.." },
        };
        /// <summary>True where sign <paramref name="sign"/> has ink at (<paramref name="col"/>, <paramref name="row"/>
        /// from the top), 7x7: the slabs' box draws the same signs in the kit (mundo-vivo.md B.1).</summary>
        public static bool Pixel(int sign, int col, int row)
        {
            int i = ((sign % Count) + Count) % Count;
            return row >= 0 && row < 7 && col >= 0 && col < 7 && Signs[i][row][col] == '#';
        }

        const int Cell = 9; // 7 px sign + 1 px clear border on each side (no bleeding between signs)

        static Texture2D sheet, paper;

        /// <summary>The shared alpha sheet: the signs side by side, white on clear, point filtered.</summary>
        public static Texture2D Sheet
        {
            get
            {
                if (sheet != null) return sheet;
                sheet = NewTex(Cell * Count, Cell, "GlyphSheet");
                var px = new Color32[Cell * Count * Cell];
                for (int i = 0; i < Count; i++)
                    for (int r = 0; r < 7; r++)
                        for (int c = 0; c < 7; c++)
                            if (Signs[i][r][c] == '#') px[(Cell - 2 - r) * Cell * Count + i * Cell + 1 + c] = new Color32(255, 255, 255, 255);
                sheet.SetPixels32(px); sheet.Apply(false, true);
                return sheet;
            }
        }

        /// <summary>A torn sheet of paper (alpha mask, 12x15 px): ragged edges and a missing corner.</summary>
        public static Texture2D Paper => paper != null ? paper : paper = PaperOf(12, 15);

        /// <summary>A torn sheet of paper of <paramref name="w"/> x <paramref name="h"/> px (alpha mask; not cached).</summary>
        public static Texture2D PaperOf(int w, int h)
        {
            var tex = NewTex(w, h, "PaperSheet" + w + "x" + h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool edge = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                    bool torn = edge && ((x * 7 + y * 13) % 5 == 0);
                    bool corner = x + (h - 1 - y) < 3 && x < 3; // top-left corner torn away
                    if (!torn && !corner) px[y * w + x] = new Color32(255, 255, 255, 255);
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return tex;
        }

        static Texture2D NewTex(int w, int h, string name) =>
            new(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>A toon material for signs: a clone of <paramref name="template"/> recoloured, masked by the sheet.</summary>
        public static Material Ink(Material template, string shadow, string mid, string light, string high, Color emission = default)
        {
            var m = new Material(template);
            m.SetColor("_ColShadow", NucleoPalette.Hex(shadow)); m.SetColor("_ColMid", NucleoPalette.Hex(mid));
            m.SetColor("_ColLight", NucleoPalette.Hex(light)); m.SetColor("_ColHigh", NucleoPalette.Hex(high));
            m.SetTexture("_MainTex", Sheet); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cull", 0f); m.SetFloat("_NoOutline", 1f);
            m.SetFloat("_MossAmount", 0f); m.SetFloat("_Sway", 0f); m.SetFloat("_CorruptImmune", 1f);
            m.SetColor("_Emission", emission);
            return m;
        }

        /// <summary>A toon material for paper sheets (masked by <see cref="Paper"/>).</summary>
        public static Material PaperMat(Material template)
        {
            var m = Ink(template, "5a3d2b", "a6784b", "c99e68", "f2d27a");
            m.SetTexture("_MainTex", Paper);
            return m;
        }

        /// <summary>A quad of <paramref name="size"/> metres facing the camera (−z), showing sign <paramref name="sign"/>
        /// (or the whole texture when <paramref name="sign"/> is −1). Centred on its origin.</summary>
        public static Mesh Quad(int sign, Vector2 size)
        {
            float u0 = 0f, u1 = 1f;
            if (sign >= 0) { int i = ((sign % Count) + Count) % Count; u0 = (float)i / Count; u1 = (float)(i + 1) / Count; }
            float hx = size.x * 0.5f, hy = size.y * 0.5f;
            var m = new Mesh { name = "Glyph" + sign };
            m.vertices = new[] { new Vector3(-hx, -hy, 0), new Vector3(hx, -hy, 0), new Vector3(-hx, hy, 0), new Vector3(hx, hy, 0) };
            m.uv = new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u0, 1), new Vector2(u1, 1) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Adds a sign quad as a child of <paramref name="parent"/>.</summary>
        public static GameObject Put(Transform parent, string name, int sign, Vector2 size, Material mat, Vector3 local, float tiltZ = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0, 0, tiltZ);
            go.AddComponent<MeshFilter>().sharedMesh = Quad(sign, size);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A glyph mural (G9's shrine, G1's hideout): a flat, worn slab set in the back wall with the three
        /// signs carved in a row and two lines of smaller signs under them, faintly lit amber. <paramref name="width"/> m wide.</summary>
        public static Transform Mural(Transform parent, Material rock, Material inkTemplate, Vector3 local, float width, int seed)
        {
            var root = new GameObject("Mural").transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            float h = width * 0.62f;
            var slab = new GameObject("Slab");
            slab.transform.SetParent(root, false);
            slab.AddComponent<MeshFilter>().sharedMesh = Nucleo.VisualTest.ProcMesh.Rock(seed, new Vector3(width, h, 0.5f), 1, 0.05f, 0.2f);
            slab.AddComponent<MeshRenderer>().sharedMaterial = rock;
            var carved = Ink(inkTemplate, "26232c", "3f3b45", "837b75", "f2d27a", NucleoPalette.Hex("d97a3e") * 0.35f);
            float big = width * 0.24f, z = -0.27f;
            for (int i = 0; i < Count; i++)
                Put(root, "Sign", i, new Vector2(big, big), carved, new Vector3((i - 1) * big * 1.2f, h * 0.14f, z));
            var faint = Ink(inkTemplate, "1c1924", "26232c", "3f3b45", "5f5a5c");
            float small = big * 0.38f;
            int per = Mathf.Max(3, Mathf.FloorToInt(width * 0.75f / (small * 1.3f)));
            for (int line = 0; line < 2; line++)
                for (int k = 0; k < per; k++)
                    Put(root, "Line", (k * 2 + line + seed) % Count, new Vector2(small, small), faint,
                        new Vector3((k - (per - 1) * 0.5f) * small * 1.3f, -h * 0.18f - line * small * 1.35f, z));
            return root;
        }

        /// <summary>A list of every sign index, in the inscription's order (for the tests and the camp).</summary>
        public static IEnumerable<int> All() { for (int i = 0; i < Count; i++) yield return i; }
    }
}
