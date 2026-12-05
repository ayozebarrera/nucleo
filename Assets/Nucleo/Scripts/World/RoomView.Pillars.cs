using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The skin of a thin rock pillar (G10's channel, salas-flojas-5). The optional slot <c>play.pillars</c>
    /// (<c>play.pillars@anegada</c> in Biomes/grieta.json) dresses every rock run one or two cells wide with air at both
    /// sides: mossy knobs of rock that bulge out of its face and break its straight sides, cushions of moss on them and
    /// roots crawling down. Only the drawing changes: the cells and their colliders stay as they are, and a knob juts at
    /// most <see cref="PillarJut"/> past its cell.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>Knob spacing along the pillar (m, at density 1), how far a knob may jut past the cell edge (m), the
        /// shortest run dressed (cells), the share of knobs with a moss cushion and the roots per pillar (density 1).</summary>
        const float PillarKnobStep = 0.7f, PillarJut = 0.3f, PillarMossShare = 0.7f, PillarRoots = 2.5f;
        const int PillarMinRun = 3;

        void BuildPillarSkin()
        {
            var ps = Slot("play.pillars");
            if (ps.density <= 0f) return;
            var rockMat = string.IsNullOrEmpty(ps.material) ? kit.rockFront : M(ps.material);
            var mossMat = M(ps.leaves);
            var rootMat = kit.mats.ContainsKey("root") ? kit.mats["root"] : kit.rock;
            for (int x = 1; x < Grid.W - 1; x++)
            {
                int y = 0;
                while (y < Grid.H)
                {
                    int w = PillarWidth(x, y);
                    if (w == 0) { y++; continue; }
                    int y0 = y;
                    while (y < Grid.H && PillarWidth(x, y) == w) y++;
                    if (y - y0 >= PillarMinRun) DressPillar(ps, x + w * 0.5f, w, y0, y, rockMat, mossMat, rootMat);
                }
            }
            BuildChannelEdges(ps, rockMat, mossMat);
        }

        /// <summary>Channel edges: knob spacing (m), how far a knob reaches over the water (m) and its depth range in front
        /// of the water's overlay (m).</summary>
        const float ChannelKnobStep = 0.42f, ChannelKnobReach = 0.75f, ChannelKnobZ0 = -0.95f, ChannelKnobZ1 = -1.4f;

        // The sides of a water channel cut in the rock (G10, waterLook.channelShade): the lit water ended in two straight
        // vertical lines down the pillars' inner faces and read as a pale rectangle behind the golem (salas-flojas-7).
        // Mossy knobs now overlap the line in front of the water, at uneven heights and reaches, so each side is ragged.
        void BuildChannelEdges(BiomeSlot ps, Material rockMat, Material mossMat)
        {
            var look = kit.biome != null ? kit.biome.waterLook : null;
            if (look == null || look.channelShade <= 0f) return;
            for (int x = 0; x < Grid.W; x++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int y = 0;
                    while (y < Grid.H)
                    {
                        bool Edge(int yy) => WaterCells.IsWater(WaterChar(x, yy)) && InRockChannel(x, yy) && IsSolidish(Grid.At(x + side, yy));
                        if (!Edge(y)) { y++; continue; }
                        int y0 = y;
                        while (y < Grid.H && Edge(y)) y++;
                        float ex = side < 0 ? x : x + 1; // the rock's face along this run
                        int salt = x * 37 + side * 11 + y0 * 131, k = 0;
                        for (float yy = y0 - 0.3f + 0.3f * H01(salt, 1, 194); yy < y + 0.2f; yy += ChannelKnobStep * (0.6f + 0.8f * H01(salt, k, 195)), k++)
                        {
                            float kw = 0.7f + 0.7f * H01(salt, k, 196), kh = 0.7f + 0.6f * H01(salt, k, 197);
                            float reach = 0.08f + ChannelKnobReach * H01(salt, k, 198);
                            var at = new Vector3(ex - side * (reach - kw * 0.5f), yy, Mathf.Lerp(ChannelKnobZ0, ChannelKnobZ1, H01(salt, k, 199)));
                            var knob = Put("ChannelKnob", ProcMesh.SmoothRock(seed + salt * 5 + k * 19, new Vector3(kw, kh, kw * 0.7f), 0.35f, 5), rockMat, at, false);
                            knob.transform.localRotation = Quaternion.Euler(0f, 0f, side * (6f + 18f * H01(salt, k, 200)));
                            if (H01(salt, k, 201) < PillarMossShare * 0.6f)
                                Put("ChannelMoss", ProcMesh.Bush(seed + salt + k * 7, 0.4f + 0.25f * H01(salt, k, 202)), mossMat,
                                    at + new Vector3(-side * 0.08f, kh * 0.4f, -0.12f), false);
                        }
                    }
                }
        }

        /// <summary>Width (1 or 2) of a pillar whose left edge is cell (x, y): rock with air at both sides; 0 otherwise.</summary>
        int PillarWidth(int x, int y)
        {
            if (!IsRock(Grid.At(x, y)) || IsRock(Grid.At(x - 1, y)) || x - 1 < 0) return 0;
            if (!IsRock(Grid.At(x + 1, y)) && x + 1 < Grid.W) return 1;
            if (IsRock(Grid.At(x + 1, y)) && x + 2 < Grid.W && !IsRock(Grid.At(x + 2, y))) return 2;
            return 0;
        }

        void DressPillar(BiomeSlot ps, float cx, int w, int y0, int y1, Material rockMat, Material mossMat, Material rootMat)
        {
            int salt = Mathf.RoundToInt(cx * 10f) + y0 * 131;
            float step = PillarKnobStep / ps.density;
            int k = 0;
            for (float y = y0 - 0.2f + 0.4f * H01(salt, 1, 180); y < y1 - 0.3f; y += step * (0.7f + 0.6f * H01(salt, k, 181)), k++)
            {
                float side = (k + salt) % 2 == 0 ? -1f : 1f;
                float kw = w * 0.55f + 0.35f + 0.35f * H01(salt, k, 182), kh = 0.55f + 0.6f * H01(salt, k, 183);
                // the knob's outer edge from 0.12 m inside the cell to PillarJut past it: the side reads ragged
                float edge = w * 0.5f - 0.12f + (PillarJut + 0.12f) * H01(salt, k, 184);
                float x = cx + side * (edge - kw * 0.5f);
                // on the face (just in front of the rock's front) or on its side further back: both break the outline
                bool face = H01(salt, k, 185) < 0.6f;
                float z = face ? -1.55f + 0.2f * H01(salt, k, 186) : -0.6f + 1.6f * H01(salt, k, 186);
                var knob = Put("PillarKnob", ProcMesh.SmoothRock(seed + salt * 3 + k * 17, new Vector3(kw, kh, kw * 0.8f), 0.35f, 5), rockMat,
                    new Vector3(x, y, z), false);
                knob.transform.localRotation = Quaternion.Euler(0f, 0f, side * (8f + 14f * H01(salt, k, 187)));
                if (face && H01(salt, k, 188) < PillarMossShare)
                    Put("PillarMoss", ProcMesh.Bush(seed + salt + k * 5, 0.45f + 0.3f * H01(salt, k, 189)), mossMat,
                        new Vector3(x + side * 0.1f, y + kh * 0.78f, z - 0.15f), false);
            }
            // roots out of the rock high up, crawling down its face
            int roots = Mathf.Max(1, Mathf.RoundToInt(PillarRoots * ps.density * (y1 - y0) / 8f));
            for (int r = 0; r < roots; r++)
            {
                float top = y1 - 0.2f - (y1 - y0) * 0.35f * H01(salt, r, 190);
                float len = Mathf.Min(top - y0 + 0.4f, Size(ps, H01(salt, r, 191)));
                float rx = cx + (H01(salt, r, 192) - 0.5f) * w * 0.9f;
                var go = Put("PillarRoot", ProcMesh.Strand(seed + salt + r * 13, len, 0.1f + 0.06f * H01(salt, r, 193), 0.35f, 0.4f), rootMat,
                    new Vector3(rx, top, -1.75f), false);
                go.transform.localRotation = Quaternion.Euler(180f, r * 50f, 0f);
            }
        }
    }
}
