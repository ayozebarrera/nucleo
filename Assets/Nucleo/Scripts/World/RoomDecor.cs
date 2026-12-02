using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Set dressing a room asks for by name (RoomDef.decor, written by tools/design/salas_*.py save(decor=...)); no
    /// gameplay. "mural": the giant people's glyph mural in the back wall (G9's shrine, G1's hideout; la-grieta.md GD1,
    /// GD6). "vista": the lookout's view of the forest far below (G12, la-grieta.md GD4): grey mushrooms and the Heart's
    /// dim amber light deep under the drop, the first promise of the Bosque Hundido.
    /// </summary>
    public sealed partial class RoomView
    {
        void BuildDecor()
        {
            if (Def.decor == null) return;
            foreach (var d in Def.decor)
            {
                var at = new Vector3(d.x + 0.5f, Grid.H - 1 - d.row + 0.5f, 0f);
                switch (d.kind)
                {
                    case "mural":
                        GlyphArt.Mural(transform, kit.rock, kit.glyph, new Vector3(at.x, at.y, ZBack - 0.35f), 4.2f, seed + d.x * 7 + d.row);
                        break;
                    case "vista":
                        BuildVista(at);
                        break;
                    default:
                        Debug.LogWarning($"[Room] {Def.id}: unknown decor '{d.kind}'");
                        break;
                }
            }
        }

        // The forest far below the drop at cell centre `at` (the bottom of the shaft): the shaft's back wall opens onto a
        // deep hollow; down there, grey mushroom silhouettes in the haze and the Heart's dim, slow amber glow.
        void BuildVista(Vector3 at)
        {
            var root = new GameObject("Vista").transform;
            root.SetParent(transform, false);
            // the glow of the Heart, far and low, a little to the side (it is not the way down, it is what waits there)
            var glow = new Material(kit.shaft);
            glow.SetColor("_Color", NucleoPaletteHex("d97a3e").linear); glow.SetFloat("_Intensity", 0.22f); glow.SetFloat("_Mote", 1.5f);
            var g = Put("HeartGlow", Quad(16f, 10f), glow, new Vector3(at.x + 6f, at.y - 3.5f, 14.5f), false);
            g.transform.SetParent(root, true);
            // grey, dead mushrooms (one lathe mesh each: stem and cap are one silhouette), standing on the far floor
            var grey = kit.cracked;
            for (int k = 0; k < 7; k++)
            {
                float x = at.x - 4f + k * 3.1f + ProcMesh.Hash(k, 1, 33, seed) * 1.2f;
                float z = 9.5f + 3.5f * Mathf.Abs(ProcMesh.Hash(k, 2, 33, seed));
                float h = 2.2f + 2.4f * Mathf.Abs(ProcMesh.Hash(k, 3, 33, seed));
                var m = Put("GreyMushroom", MushroomLathe(seed + k * 17, h, h * (0.45f + 0.15f * ProcMesh.Hash(k, 4, 33, seed))), grey,
                    new Vector3(x, at.y - 6.5f + ProcMesh.Hash(k, 5, 33, seed) * 0.8f, z), false);
                m.transform.localRotation = Quaternion.Euler(0, k * 47f, ProcMesh.Hash(k, 6, 33, seed) * 8f);
                m.transform.SetParent(root, true);
            }
        }

        static Color NucleoPaletteHex(string hex) => Nucleo.Rendering.NucleoPalette.Hex(hex);

        /// <summary>A mushroom as a single revolved silhouette (stem flaring into a drooping cap), flat shaded.</summary>
        static Mesh MushroomLathe(int seed, float height, float capRadius)
        {
            // profile (radius, y) from the foot up to the cap's top
            var prof = new List<Vector2>
            {
                new(capRadius * 0.16f, 0f), new(capRadius * 0.12f, height * 0.35f), new(capRadius * 0.11f, height * 0.62f),
                new(capRadius * 0.7f, height * 0.7f), new(capRadius, height * 0.66f), new(capRadius * 0.92f, height * 0.8f),
                new(capRadius * 0.6f, height * 0.94f), new(0.01f, height),
            };
            const int sides = 9;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < prof.Count; i++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, wob = 1f + 0.08f * ProcMesh.Hash(i, s, 5, seed);
                    v.Add(new Vector3(Mathf.Cos(a) * prof[i].x * wob, prof[i].y, Mathf.Sin(a) * prof[i].x * wob));
                }
            for (int i = 0; i + 1 < prof.Count; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            return ProcMesh.Flat(v, t, "MushroomLathe");
        }
    }
}
