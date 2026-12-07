using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The forge's own back (F3, salas-flojas-5): the stone people's workshop read from its shapes, not from a flat brown
    /// haze. The optional slot <c>mid.forge</c> (a room scene, <c>mid.forge@fragua</c> in Biomes/hornos.json) stands
    /// bottle kilns with their chimneys, giant anvils and crucibles on the mid band; behind them the fire glows up from
    /// below the band's hill (so their outlines are cut dark against it), each kiln mouth and crucible burns, and
    /// layered smoke (darkening puffs from the chimneys and drifting bands at three depths) breaks the haze into layers.
    /// Decoration only: no colliders. Colours: the biome's <c>fallGlow</c>; the slot's material for the stone.
    /// The light follows the molten shapes (luces-emisor; the audit's "diana"): a kiln's mouth is an arch of fire with its
    /// own outline grown on the kiln's face and a spill on the ground; a crucible's lip holds a crusted surface of molten
    /// metal with heat shimmering up from it; the fire behind rises along the hill's own ridge. No discs, no rings.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>Kiln radius against its height; anvil and crucible heights against the slot's size.</summary>
        const float KilnRadiusK = 0.15f, AnvilK = 0.3f, CrucibleK = 0.26f;
        /// <summary>The glow behind the forge pieces: depth behind the mid band's back (m), how far under the ridge it starts
        /// (m) and the ridge's sampling step (m). Its rise above the ridge and strength: luz-zonas.json "forge".</summary>
        const float ForgeGlowBack = 0.9f, ForgeGlowUnder = 1.5f, ForgeGlowStep = 1.2f;
        /// <summary>A kiln's mouth (against the kiln's radius): half-width and height of its arch, its sill over the
        /// kiln's foot (share of its height).</summary>
        const float MouthHalfW = 0.5f, MouthH = 0.85f, MouthSill = 0.13f;
        /// <summary>The arch of a kiln's mouth (units of its half-width; x right, y up from the sill): a little pointed, never
        /// a semicircle. Counter-clockwise from the sill's left end.</summary>
        static readonly Vector2[] MouthArch = { new(-1f, 0f), new(1f, 0f), new(1f, 0.5f), new(0.8f, 0.8f), new(0.42f, 0.98f), new(0f, 1.06f), new(-0.42f, 0.98f), new(-0.8f, 0.8f), new(-1f, 0.5f) };
        /// <summary>Molten metal seen from the side at a lip or a landing: a flat six-sided lens (units of its half-width and
        /// half-height), counter-clockwise; its crust is the lens grown, its hot heart the lens shrunk.</summary>
        static readonly Vector2[] MoltenLens = { new(-1f, 0f), new(-0.62f, -0.55f), new(0.58f, -0.5f), new(1f, 0f), new(0.66f, 0.55f), new(-0.55f, 0.5f) };
        /// <summary>A lens's half-height against its half-width; the crust's growth and the hot heart's size (shares).</summary>
        const float LensFlat = 0.16f, CrustGrow = 0.22f, HotShare = 0.5f;
        /// <summary>Heat over a crucible: strands, how high (against the crucible's radius) and their width (m).</summary>
        const int HeatStrands = 4;
        const float HeatRise = 2.6f, HeatWidth = 0.09f;
        /// <summary>Chimney smoke: puffs per chimney, puff size (m), rise (m), how much a puff darkens what is behind it.</summary>
        const int SmokePuffs = 9;
        /// <summary>How far under the room's top a kiln chimney ends (m; up to 3 m lower at random).</summary>
        const float ChimneyUnder = 4.5f;
        const float SmokeSize = 2.6f, SmokeRise = 9f, SmokeDark = 0.6f;
        /// <summary>Smoke bands: share of the room's height of each of the three layers, their depth (m), size (m) and
        /// darkening.</summary>
        static readonly float[] SmokeBandY = { 0.5f, 0.68f, 0.86f }, SmokeBandZ = { 7.6f, 10.5f, 13.5f };
        const float SmokeBandW = 17f, SmokeBandH = 4.2f, SmokeBandStep = 11f, SmokeBandDark = 0.75f;

        void BuildForge(BiomeSlot fs)
        {
            if (fs.models.Length == 0 || !HasFallGlow) return;
            var stone = M(fs.material);
            var chimneys = new List<Vector3>();
            int n = Mathf.Max(1, Mathf.RoundToInt(fs.density * Grid.W / 10f));
            for (int k = 0; k < n; k++)
            {
                float x = Grid.W * (k + 0.25f + 0.5f * H01(k, 1, 170)) / n;
                if (!InSpan(fs, x)) continue;
                float z = BandDepth(0, 0.25f * H01(k, 2, 170)); // the front of the band: out of the thickest haze
                float baseY = BandTop(0, x) - 0.5f, h = Size(fs, H01(k, 3, 170));
                int sd = seed * 11 + k * 7;
                switch (Pick(fs, k))
                {
                    case "proc:kiln":
                    {
                        float r = h * KilnRadiusK;
                        // the chimney climbs to just under the vault, so it stands in the hall's upper half too
                        float top = Mathf.Max(h, Grid.H - ChimneyUnder - 3f * H01(k, 5, 170) - baseY);
                        var go = Put("ForgeKiln", Kiln(r, h, top), stone, new Vector3(x, baseY, z), false);
                        go.transform.localRotation = Quaternion.Euler(0f, 12f * H01(k, 4, 170), 0f);
                        // the firing mouth low on its front: an arch of fire, its outline grown on the kiln's face, its spill
                        // on the ground in front
                        KilnMouth(new Vector3(x, baseY + MouthSill * h, z - r * 1.25f), r * MouthHalfW, r * MouthH, new Vector3(x, baseY + 0.5f, z - r * 1.4f));
                        chimneys.Add(new Vector3(x, baseY + top, z));
                        break;
                    }
                    case "proc:anvil":
                        Put("ForgeAnvil", Anvil(sd, h * AnvilK), stone, new Vector3(x, baseY + 0.3f, z), false)
                            .transform.localRotation = Quaternion.Euler(0f, H01(k, 4, 170) < 0.5f ? 0f : 180f, 0f);
                        break;
                    case "proc:crucible" when Def != null && Def.boss && Def.id == "F6":
                        break; // roadmap 0r: F6's big crucible hangs in front, over the floor, and can be tipped (ForemanBoss)
                    case "proc:crucible":
                    {
                        float ch = h * CrucibleK, cr = ch * 0.62f;
                        var crucible = Put("ForgeCrucible", Crucible(cr, ch), stone, new Vector3(x, baseY + 0.3f, z), false);
                        // the molten metal at its lip, crusted at the edge; its light on the crucible's own outline and the
                        // heat shimmering up from the mouth
                        var lip = new Vector3(x, baseY + 0.3f + ch, z - cr * 0.3f);
                        Molten("CrucibleMelt", lip, cr * 0.95f);
                        SilhouetteGlow("CrucibleGlow", crucible, "crucible", kit.biome.fallGlow, kit.biome.fallGlowK, 0.3f, baseY + 0.3f + ch * 0.45f);
                        Heat(lip + new Vector3(0f, 0.05f, 0.1f), cr * 0.7f, cr * HeatRise);
                        break;
                    }
                }
            }

            // the fire behind them, glowing up from below the band's hill along its own ridge: their outlines read dark
            // against it (the light is on the rock, not discs in the air)
            float gz = BandZ1[0] + ForgeGlowBack;
            var ridge = new List<Vector2>();
            for (float x = -6f; x < Grid.W + 6f + ForgeGlowStep; x += ForgeGlowStep) ridge.Add(new Vector2(x, BandTop(0, x)));
            var fdef = EmitterLight.Def("forge");
            Put("ForgeGlow", EmitterLight.Ridge(ridge, ForgeGlowUnder, fdef, EmitterLight.Rhythm(new Vector3(0f, 0f, gz), fdef), seed + 171),
                EmitterMat("forge", kit.biome.fallGlow, kit.biome.fallGlowK), new Vector3(0f, 0f, gz), false);

            // layered smoke: dark puffs rising from the chimneys, and drifting bands at three depths that dim the haze
            if (chimneys.Count > 0) Put("ForgeSmoke", PuffMesh(chimneys, SmokePuffs, 173, "ForgeSmoke"), SmokeMat(5f, SmokeDark, SmokeSize, SmokeRise), default, false);
            var band = SmokeMat(2f, SmokeBandDark, 1f, 0f);
            for (int b = 0; b < SmokeBandY.Length; b++)
                for (float x = -6f + SmokeBandStep * H01(b, 1, 174); x < Grid.W + 6f; x += SmokeBandStep * (0.75f + 0.5f * H01(b, (int)x, 175)))
                    Put("SmokeBand", Quad(SmokeBandW * (0.8f + 0.4f * H01(b, (int)x, 176)), SmokeBandH), band,
                        new Vector3(x, Grid.H * SmokeBandY[b] + 1.6f * (H01(b, (int)x, 177) - 0.5f), SmokeBandZ[b]), false);
        }

        /// <summary>A kiln's mouth: the arch at <paramref name="sill"/> (its sill's middle), <paramref name="halfW"/> wide each
        /// side and <paramref name="h"/> high, in the molten colours (the fire bed hottest), its outline grown on the kiln's
        /// face in the "kiln" steps, and the fire's light on the ground at <paramref name="spill"/>.</summary>
        void KilnMouth(Vector3 sill, float halfW, float h, Vector3 spill)
        {
            var def = EmitterLight.Def("kiln");
            var arch = new Vector2[MouthArch.Length];
            for (int i = 0; i < arch.Length; i++) arch[i] = new Vector2(MouthArch[i].x * halfW, MouthArch[i].y * h);
            var c = new Vector2(0f, h * 0.45f);
            var rhythm = EmitterLight.Rhythm(sill, def);
            string[] col = MoltenColors();
            Put("KilnMouth", EmitterLight.Flat(arch, c, rhythm), EmitterMat("kiln", col[1], 1f, true), sill, false);
            // the fire bed: the arch's lower part, hottest
            var bed = new Vector2[arch.Length];
            for (int i = 0; i < bed.Length; i++) bed[i] = new Vector2(arch[i].x * 0.7f, arch[i].y * 0.42f);
            Put("KilnFire", EmitterLight.Flat(bed, new Vector2(0f, h * 0.2f), rhythm), EmitterMat("kiln", col[0], 1f, true), sill + new Vector3(0f, 0f, -0.02f), false);
            Put("KilnGlow", EmitterLight.Glow(arch, c, def, rhythm), EmitterMat("kiln", kit.biome.fallGlow, kit.biome.fallGlowK), sill + new Vector3(0f, 0f, 0.05f), false);
            GroundLight("KilnSpill", spill, "kiln", kit.biome.fallGlow, kit.biome.fallGlowK, halfW * 2f);
        }

        /// <summary>Molten metal seen from the side at <paramref name="at"/>, <paramref name="halfW"/> m each side: a flat
        /// lens in the surface colour, its crust round it a step darker and a hot streak in its heart (exact palette colours,
        /// opaque).</summary>
        void Molten(string name, Vector3 at, float halfW)
        {
            var def = EmitterLight.Def("molten");
            var lens = new Vector2[MoltenLens.Length];
            for (int i = 0; i < lens.Length; i++) lens[i] = new Vector2(MoltenLens[i].x * halfW, MoltenLens[i].y * halfW * LensFlat);
            var rhythm = EmitterLight.Rhythm(at, def);
            string[] col = MoltenColors();
            var crust = Nucleo.VisualTest.ProcMesh.Dilate(lens, halfW * LensFlat * CrustGrow * 2f);
            Put(name + "Crust", EmitterLight.Flat(crust, Vector2.zero, rhythm), EmitterMat("molten", col[2], 1f, true), at + new Vector3(0f, 0f, 0.02f), false);
            Put(name, EmitterLight.Flat(lens, Vector2.zero, rhythm), EmitterMat("molten", col[1], 1f, true), at, false);
            var hot = new Vector2[lens.Length];
            for (int i = 0; i < hot.Length; i++) hot[i] = new Vector2(lens[i].x * HotShare + halfW * 0.12f, lens[i].y * HotShare);
            Put(name + "Hot", EmitterLight.Flat(hot, new Vector2(halfW * 0.12f, 0f), rhythm), EmitterMat("molten", col[0], 1f, true), at + new Vector3(0f, 0f, -0.02f), false);
        }

        /// <summary>Heat shimmering up from a mouth at <paramref name="at"/>: faint strands swaying in a wave that runs up.</summary>
        void Heat(Vector3 at, float halfW, float h)
        {
            var def = EmitterLight.Def("heat");
            Put("ForgeHeat", EmitterLight.Shimmer(halfW, h, HeatStrands, HeatWidth, EmitterLight.Rhythm(at, def), 1f, seed + Mathf.RoundToInt(at.x * 13f)),
                EmitterMat("heat", kit.biome.fallGlow, kit.biome.fallGlowK), at, false);
        }

        /// <summary>The molten colours (hottest, surface, crust) of luz-zonas.json "molten", or the forge's palette ramp.</summary>
        string[] MoltenColors()
        {
            var c = EmitterLight.Def("molten").colors;
            return c != null && c.Length >= 3 ? c : new[] { "ffd08a", "f0963a", "7a3814" };
        }

        /// <summary>A darkening smoke material (NucleoLight mode <paramref name="mode"/>: 5 rising puffs, 2 a soft bank):
        /// multiplied over what is behind (one minus its colour), so smoke dims the glow instead of adding light.</summary>
        Material SmokeMat(float mode, float dark, float size, float rise)
        {
            var m = new Material(kit.fog);
            m.SetFloat("_Mote", mode); m.SetFloat("_MoteSize", size); m.SetFloat("_Drift", rise);
            m.SetColor("_Color", new Color(dark, dark, dark, 1f)); m.SetFloat("_Intensity", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcColor);
            return m;
        }

        /// <summary>A bottle kiln: a wide belly on a plinth, a shoulder pulled in to a neck and a chimney up to
        /// <paramref name="top"/> (m over its foot) with an iron band halfway and a lip.</summary>
        static Mesh Kiln(float r, float h, float top) => HumanKit.Loft(7, 10f,
            new Vector4(0f, r * 1.25f, r * 1.25f, 0f), new Vector4(h * 0.07f, r * 1.25f, r * 1.25f, 0f),
            new Vector4(h * 0.08f, r * 1.08f, r * 1.08f, 0f), new Vector4(h * 0.3f, r * 1.2f, r * 1.2f, 0f),
            new Vector4(h * 0.48f, r * 1.0f, r * 1.0f, 0f), new Vector4(h * 0.6f, r * 0.55f, r * 0.55f, 0f),
            new Vector4(h * 0.66f, r * 0.5f, r * 0.5f, 0f), new Vector4(Mathf.Lerp(h * 0.66f, top, 0.45f), r * 0.45f, r * 0.45f, 0f),
            new Vector4(Mathf.Lerp(h * 0.66f, top, 0.45f), r * 0.58f, r * 0.58f, 0f), new Vector4(Mathf.Lerp(h * 0.66f, top, 0.45f) + 0.5f, r * 0.58f, r * 0.58f, 0f),
            new Vector4(Mathf.Lerp(h * 0.66f, top, 0.45f) + 0.5f, r * 0.45f, r * 0.45f, 0f), new Vector4(top - 0.7f, r * 0.42f, r * 0.42f, 0f),
            new Vector4(top - 0.7f, r * 0.56f, r * 0.56f, 0f), new Vector4(top, r * 0.56f, r * 0.56f, 0f));

        /// <summary>A crucible: a cup wider at its lip, on a short foot.</summary>
        static Mesh Crucible(float r, float h) => HumanKit.Loft(8, 0f,
            new Vector4(0f, r * 0.45f, r * 0.45f, 0f), new Vector4(h * 0.12f, r * 0.5f, r * 0.5f, 0f),
            new Vector4(h * 0.2f, r * 0.78f, r * 0.78f, 0f), new Vector4(h * 0.9f, r * 1.0f, r * 1.0f, 0f),
            new Vector4(h, r * 1.08f, r * 1.08f, 0f));

        /// <summary>A giant's anvil seen from the side: a stepped foot, a narrow waist, the face and its horn; three
        /// convex outlines extruded in depth.</summary>
        static Mesh Anvil(int sd, float h)
        {
            float w = h * 1.6f, d = h * 0.55f, j = 0.04f * h * ProcMesh.Hash(sd, 1, 2, 3);
            var parts = new[]
            {
                new[] { new Vector2(-0.42f, 0f), new Vector2(0.42f, 0f), new Vector2(0.3f, 0.22f), new Vector2(-0.3f, 0.22f) },
                new[] { new Vector2(-0.2f, 0.2f), new Vector2(0.2f, 0.2f), new Vector2(0.24f, 0.62f), new Vector2(-0.26f, 0.62f) },
                new[] { new Vector2(-0.5f, 0.6f), new Vector2(0.28f, 0.6f), new Vector2(0.62f, 0.86f), new Vector2(0.5f, 1f), new Vector2(-0.52f, 1f), new Vector2(-0.56f, 0.8f) },
            };
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var p in parts)
            {
                int c = p.Length;
                Vector3 P(int i, float z) => new Vector3(p[i].x * w, p[i].y * h + (i % 2 == 0 ? j : -j), z);
                // front and back caps (fans), then the sides: flat faces, own vertices so the toon ramp keeps them flat
                foreach (float z in new[] { -d * 0.5f, d * 0.5f })
                {
                    int b = v.Count;
                    for (int i = 0; i < c; i++) v.Add(P(i, z));
                    for (int i = 1; i + 1 < c; i++)
                        if (z < 0f) t.AddRange(new[] { b, b + i + 1, b + i }); else t.AddRange(new[] { b, b + i, b + i + 1 });
                }
                for (int i = 0; i < c; i++)
                {
                    int n2 = (i + 1) % c, b = v.Count;
                    v.Add(P(i, -d * 0.5f)); v.Add(P(n2, -d * 0.5f)); v.Add(P(n2, d * 0.5f)); v.Add(P(i, d * 0.5f));
                    t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                }
            }
            return ProcMesh.Flat(v, t, "Anvil");
        }
    }
}
