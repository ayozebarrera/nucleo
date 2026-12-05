using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Aguas muertas reworked (arte-zonas, 2026-12-05; developer: "no encaja con el resto del juego", it read as flat blue
    /// with a few dead trees). Its motif now is the drowned halls of the giant: half-sunken colonnades and broken arches
    /// of the stone people in the mid and far bands (proc:hall), layered mist between the planes (air.mist), pale-blue
    /// glowing algae hanging from the arches and from the drowned trunks (mid.algae) with a stepped halo of the biome's
    /// glow, slow pale motes, and the faint glow of the surface far above (BiomeDef.openingHeight) that rims silhouettes.
    /// Every piece is behind a slot or biome datum: zones that do not ask for them keep their look.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>proc:hall: share of its height a hall is sunk below its band's ground, the arch's span and the
        /// columns' height (shares of the hall's height), the columns' radius (share, min, max), share of broken halls.</summary>
        const float HallSink0 = 0.12f, HallSink1 = 0.3f, HallSpan0 = 0.42f, HallSpan1 = 0.6f, HallColumnH = 0.62f;
        const float HallColumnR = 0.065f, HallColumnRMin = 0.3f, HallColumnRMax = 1.1f, HallBroken = 0.4f;
        /// <summary>proc:hall: the arch rib's thickness against the columns' radius.</summary>
        const float HallRibK = 1.2f;

        /// <summary>proc:hall: a bay of a drowned hall of the giant, two worn columns of the stone people and the stone
        /// arch between them (<see cref="ProcMesh.ArchRib"/>), sunk into the band's ground (the water); some broken, one
        /// column snapped lower and the arch reaching only part of the way over from the other. The slot's material; algae
        /// hang from the arch (mid.algae).</summary>
        GameObject PutHall(BiomeSlot s, Vector3 local, float height, int k, float turn)
        {
            var mat = M(s.material);
            int sd = seed * 11 + k;
            float sink = height * Mathf.Lerp(HallSink0, HallSink1, H01(k, 1, 180));
            float span = height * Mathf.Lerp(HallSpan0, HallSpan1, H01(k, 2, 180));
            float r = Mathf.Clamp(height * HallColumnR, HallColumnRMin, HallColumnRMax);
            float colH = height * HallColumnH * (0.92f + 0.16f * H01(k, 3, 180));
            float baseY = local.y - sink;
            bool broken = H01(k, 4, 180) < HallBroken;
            bool leftStands = H01(k, 5, 180) < 0.5f;
            float xl = local.x - span * 0.5f, xr = local.x + span * 0.5f;
            var holder = new GameObject("DrownedHall");
            holder.transform.SetParent(transform, false);
            void Column(float x, float h, int i)
            {
                var c = Put("HallColumn", ProcMesh.RuinColumn(sd + i * 17, h, r), mat, new Vector3(x, baseY, local.z + (i == 0 ? -0.15f : 0.15f)), false);
                c.transform.localRotation = Quaternion.Euler(0f, turn + i * 37f, 0f);
                c.transform.SetParent(holder.transform, true);
            }
            float brokenH = colH * (0.4f + 0.3f * H01(k, 6, 180));
            Column(xl, broken && !leftStands ? brokenH : colH, 0);
            Column(xr, broken && leftStands ? brokenH : colH, 1);
            float th = r * HallRibK;
            float reach = broken ? 0.4f + 0.25f * H01(k, 7, 180) : 1f;
            var rib = Put("HallArch", ProcMesh.ArchRib(sd, span, th, reach), mat, Vector3.zero, false);
            float springY = baseY + colH - th * 0.3f;
            if (!broken || leftStands) rib.transform.localPosition = new Vector3(xl, springY, local.z);
            else { rib.transform.localPosition = new Vector3(xr, springY, local.z); rib.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            rib.transform.SetParent(holder.transform, true);
            // algae hanging from the arch: at the crown of a whole one, near the stump of a broken one, and off a column top
            var al = Slot("mid.algae");
            // in the far band a halo round a tuft under an arch read as an eye in the dark (M3): only the strands glow there
            bool far = s.slot.StartsWith("far.");
            if (al.density > 0f)
            {
                if (!broken)
                {
                    // off the crown, on one shoulder of the arch: a tuft under the crown read as an eye in the arch (M3)
                    float u = H01(k, 8, 180) < 0.5f ? 0.22f : 0.78f, ang = Mathf.PI * (1f - u);
                    AlgaeTuft(al, new Vector3(xl + span * 0.5f * (1f + Mathf.Cos(ang)), springY + span * 0.5f * 1.08f * Mathf.Sin(ang) - th * 0.4f, local.z - th * 0.5f), k, holder.transform, !far);
                }
                else
                {
                    float sx = leftStands ? xl + span * 0.5f * (1f - Mathf.Cos(Mathf.PI * reach * 0.8f)) : xr - span * 0.5f * (1f - Mathf.Cos(Mathf.PI * reach * 0.8f));
                    AlgaeTuft(al, new Vector3(sx, springY + span * 0.5f * Mathf.Sin(Mathf.PI * reach * 0.8f) - th * 0.4f, local.z - th * 0.5f), k, holder.transform, !far);
                }
                if (H01(k, 9, 180) < al.density * 0.6f)
                {
                    float cx = H01(k, 10, 180) < 0.5f ? xl : xr;
                    AlgaeTuft(al, new Vector3(cx + r * 0.9f, baseY + colH * (0.55f + 0.3f * H01(k, 11, 180)), local.z - r), k + 50, holder.transform, !far);
                }
            }
            return holder;
        }

        /// <summary>mid.algae: strands in a tuft (min, extra), their thickness, and the halo's size against the tuft's length.</summary>
        const int AlgaeStrandsMin = 3, AlgaeStrandsExtra = 3;
        const float AlgaeStrandR = 0.035f, AlgaeHaloSpan = 1.3f;

        /// <summary>A tuft of pale glowing algae hanging from <paramref name="at"/> (room space): a few strands of the
        /// slot's material (its emission is the glow), a stepped halo of the biome's glow round them. Lengths from the
        /// slot's size range.</summary>
        void AlgaeTuft(BiomeSlot al, Vector3 at, int k, Transform parent, bool halo = true)
        {
            var mat = M(al.material);
            float len = Size(al, H01(k, 1, 185));
            int n = AlgaeStrandsMin + Mathf.FloorToInt(H01(k, 2, 185) * (AlgaeStrandsExtra + 0.99f));
            for (int i = 0; i < n; i++)
            {
                float l = len * (0.45f + 0.55f * H01(k, 10 + i, 185));
                var p = at + new Vector3((i - (n - 1) * 0.5f) * 0.14f + (H01(k, 20 + i, 185) - 0.5f) * 0.1f, 0f, (H01(k, 30 + i, 185) - 0.5f) * 0.2f);
                var go = Put("Algae", ProcMesh.Strand(seed + k * 7 + i, l, AlgaeStrandR, 0.12f, Mathf.Min(0.4f, l * 0.4f)), mat, p, false);
                go.transform.localRotation = Quaternion.Euler(180f, i * 50f, 0f);
                if (parent != null) go.transform.SetParent(parent, true);
            }
            if (halo && HasHalo)
            {
                var h = Put("AlgaeHalo", Quad(len * AlgaeHaloSpan, len * AlgaeHaloSpan), HaloMat(1f), at + new Vector3(0f, -len * 0.45f, 0.3f), false);
                if (parent != null) h.transform.SetParent(parent, true);
            }
        }

        /// <summary>Algae on a drowned trunk (mid.trees, water.snags): a tuft or two hanging from a branch, on some trunks.</summary>
        void TrunkAlgae(Vector3 foot, float height, float z, int k, Transform parent)
        {
            var al = Slot("mid.algae");
            if (al.density <= 0f || H01(k, 1, 186) > al.density) return;
            int n = 1 + (H01(k, 2, 186) < 0.4f ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float y = foot.y + height * (0.45f + 0.35f * H01(k, 3 + i, 186));
                float dx = (H01(k, 5 + i, 186) - 0.5f) * height * 0.25f;
                AlgaeTuft(al, new Vector3(foot.x + dx, y, z - 0.25f), k * 3 + i + 700, parent);
            }
        }

        /// <summary>air.mist: layers (m behind the play plane) of wide flat mist between the planes, their height
        /// above the band's ground (base and spread, m) and their strength against the fog banks'.</summary>
        static readonly float[] MistZ = { 3.4f, 8.3f, 13.8f };
        const float MistY0 = 0.4f, MistY1 = 3.2f, MistK = 3f;
        Material mistMat;

        /// <summary>air.mist (optional slot; Aguas muertas): mist in layers between the planes, so each plane of the
        /// drowned halls stands out of the one behind it (the column bases sink into it). Wide soft banks of the biome's
        /// fog colour drifting slowly, behind the play plane only. Count per layer from the density; size from the slot
        /// (minH-maxH: the banks' height; their width is about four times it).</summary>
        void BuildMist()
        {
            var ms = Slot("air.mist");
            if (ms.density <= 0f) return;
            if (mistMat == null) { mistMat = new Material(kit.fog); mistMat.SetFloat("_Intensity", kit.fog.GetFloat("_Intensity") * MistK); }
            var holder = new GameObject("Mist").AddComponent<FogDrift>();
            holder.transform.SetParent(transform, false);
            for (int layer = 0; layer < MistZ.Length; layer++)
            {
                int n = Mathf.RoundToInt(ms.density * (Grid.W + 20f) / 14f);
                for (int i = 0; i < n; i++)
                {
                    float x = -10f + (Grid.W + 20f) * (i + 0.2f + 0.6f * H01(i, layer, 190)) / Mathf.Max(1, n);
                    float h = Size(ms, H01(i, layer + 3, 190)), w = h * (3.2f + 1.6f * H01(i, layer + 6, 190));
                    float ground = layer == 0 ? BackFloorAt(x, MistZ[layer]) : BandTop(layer - 1, x);
                    float y = ground + MistY0 + MistY1 * H01(i, layer + 9, 190);
                    var go = Put("MistBank", Quad(w, h), mistMat, new Vector3(x, y, MistZ[layer] + 0.4f * H01(i, layer + 12, 190)), false);
                    go.transform.SetParent(holder.transform, true);
                }
            }
            holder.Init(Grid.W);
        }
    }
}
