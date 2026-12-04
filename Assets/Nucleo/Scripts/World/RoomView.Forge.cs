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
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>Kiln radius against its height; anvil and crucible heights against the slot's size.</summary>
        const float KilnRadiusK = 0.15f, AnvilK = 0.3f, CrucibleK = 0.26f;
        /// <summary>The glow behind the forge pieces: spacing (m), size (m), depth behind the mid band's back (m),
        /// how high its centre sits over the band's hill (m) and its strength against the biome's fallGlowK.</summary>
        const float ForgeGlowStep = 8f, ForgeGlowW = 15f, ForgeGlowH = 9f, ForgeGlowBack = 0.9f, ForgeGlowRise = 0.6f, ForgeGlowK = 1.1f;
        /// <summary>Kiln mouth and crucible fire strength against the biome's fallGlowK.</summary>
        const float MouthK = 2.4f, MouthHaloK = 0.8f, CrucibleFireK = 2.0f;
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
                        // the firing mouth low on its front, and its light round it
                        Put("KilnHalo", Quad(r * 4.2f, r * 3.2f), FallGlowMat(MouthHaloK), new Vector3(x, baseY + 0.24f * h, z - r * 1.3f), false);
                        Put("KilnMouth", Quad(r * 1.1f, r * 0.8f), FallGlowMat(MouthK), new Vector3(x, baseY + 0.2f * h, z - r * 1.25f), false);
                        chimneys.Add(new Vector3(x, baseY + top, z));
                        break;
                    }
                    case "proc:anvil":
                        Put("ForgeAnvil", Anvil(sd, h * AnvilK), stone, new Vector3(x, baseY + 0.3f, z), false)
                            .transform.localRotation = Quaternion.Euler(0f, H01(k, 4, 170) < 0.5f ? 0f : 180f, 0f);
                        break;
                    case "proc:crucible":
                    {
                        float ch = h * CrucibleK, cr = ch * 0.62f;
                        Put("ForgeCrucible", Crucible(cr, ch), stone, new Vector3(x, baseY + 0.3f, z), false);
                        // the molten metal at its lip and the light it throws up
                        Put("CrucibleFire", Quad(cr * 2.2f, cr * 0.5f), FallGlowMat(CrucibleFireK), new Vector3(x, baseY + 0.3f + ch, z - cr * 0.3f), false);
                        Put("CrucibleHalo", Quad(cr * 5f, cr * 3.6f), FallGlowMat(MouthHaloK), new Vector3(x, baseY + 0.3f + ch, z + 0.2f), false);
                        break;
                    }
                }
            }

            // the fire behind them, glowing up from below the band's hill: their outlines read dark against it
            float gz = BandZ1[0] + ForgeGlowBack;
            for (float x = -4f + ForgeGlowStep * 0.5f * H01(1, 1, 171); x < Grid.W + 4f; x += ForgeGlowStep * (0.8f + 0.4f * H01((int)x, 2, 171)))
                Put("ForgeGlow", Quad(ForgeGlowW, ForgeGlowH), FallGlowMat(ForgeGlowK), new Vector3(x, BandTop(0, x) + ForgeGlowRise, gz), false);

            // layered smoke: dark puffs rising from the chimneys, and drifting bands at three depths that dim the haze
            if (chimneys.Count > 0) Put("ForgeSmoke", PuffMesh(chimneys, SmokePuffs, 173, "ForgeSmoke"), SmokeMat(5f, SmokeDark, SmokeSize, SmokeRise), default, false);
            var band = SmokeMat(2f, SmokeBandDark, 1f, 0f);
            for (int b = 0; b < SmokeBandY.Length; b++)
                for (float x = -6f + SmokeBandStep * H01(b, 1, 174); x < Grid.W + 6f; x += SmokeBandStep * (0.75f + 0.5f * H01(b, (int)x, 175)))
                    Put("SmokeBand", Quad(SmokeBandW * (0.8f + 0.4f * H01(b, (int)x, 176)), SmokeBandH), band,
                        new Vector3(x, Grid.H * SmokeBandY[b] + 1.6f * (H01(b, (int)x, 177) - 0.5f), SmokeBandZ[b]), false);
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
