using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The Lagos' ceiling of light (arte-zonas, 2026-12-05; design/arte/luz-zonas.md "Lagos: de día bajo tierra"): the
    /// developer asked for many crystals accumulated on the roof, each with its own light, and the shafts coming out of
    /// them. The roof carries groups of clusters (a big one and two to four smaller ones round it, with rhythm along the
    /// roof, not one evenly spaced row), each cluster with a stepped halo of the biome's glow (<see cref="BiomeDef.halo"/>)
    /// and the big one of each group with its shaft of light falling to the ground. The far and mid bands' vault
    /// (proc:crystal) is the same: groups hanging from the vault, some on a long rock stalk so the light comes down into
    /// view in tall rooms.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>ceil.crystals: cells between groups (at density 1), share of the free height a cluster may take, depth
        /// range (m behind the play plane) and how far behind its cluster the shaft of light falls.</summary>
        const float CrystalSpacing = 7f, CrystalSpacingPlain = 9f, CrystalClearShare = 0.42f, CrystalZ0 = 0.9f, CrystalZ1 = 2.2f, CrystalRayBehind = 0.4f;
        /// <summary>ceil.crystals groups: smaller clusters round the big one (min, extra), their size against it, how far
        /// to the side they hang (cells per metre of the big one) and the halo's size against a cluster's length.</summary>
        const int CrystalSatMin = 2, CrystalSatExtra = 3;
        const float CrystalSatSize0 = 0.35f, CrystalSatSize1 = 0.7f, CrystalSatReach = 0.55f, CrystalHaloSpan = 1.9f;
        /// <summary>Halo strength of a group's smaller clusters and of a vault group in the far bands, against BiomeDef.haloK.</summary>
        const float CrystalSatHaloK = 0.7f, VaultHaloK = 0.26f, VaultHaloSpan = 0.85f;
        /// <summary>proc:crystal (the far and mid vault): cluster size against the slot's height, share of the groups on a
        /// rock stalk, the stalk's reach down the room (share of its height, min and max) and share of groups with a shaft.</summary>
        /// <summary>proc:crystal: highest a group hangs above its band's ground (m); higher, it comes down on a stalk.</summary>
        const float VaultReach = 15f;
        /// <summary>proc:crystal: a stalk's foot radius against its length, and the biome material of the stalks.</summary>
        const float VaultStalkR = 0.12f;
        const string VaultStalkMaterial = "vaultStalk";
        const float VaultCrystalShare = 0.38f, VaultStalkShare = 0.3f, VaultDrop0 = 0.08f, VaultDrop1 = 0.25f, VaultRayShare = 0.5f;

        /// <summary>Short stubby crystals at the foot of each Lagos cluster (the developer's reference, arte-zonas).</summary>
        const int CrystalStubs = 3;
        /// <summary>The grouped, glowing vault is the biomes with a halo (the Lagos); others (the Núcleo's red crystals) keep
        /// one plain cluster every CrystalSpacingPlain cells, as before arte-zonas.</summary>
        int Stubs => HasHalo ? CrystalStubs : 0;

        readonly Dictionary<int, Material> haloMats = new Dictionary<int, Material>();

        bool HasHalo => kit.biome != null && !string.IsNullOrEmpty(kit.biome.halo) && kit.biome.haloK > 0f;

        /// <summary>The biome's stepped glow (NucleoLight mode 7: three flat rings) at a share of its strength.</summary>
        Material HaloMat(float k)
        {
            int key = Mathf.RoundToInt(k * 100f);
            if (!haloMats.TryGetValue(key, out var m) || m == null) { haloMats[key] = m = StepGlow(kit.biome.haloK * k, kit.biome.halo); m.SetFloat("_CrystalPulse", 1f); } // breathes with its cluster (CrystalLife)
            return m;
        }

        /// <summary>A stepped halo of size <paramref name="size"/> centred at <paramref name="at"/> (room space).</summary>
        void Halo(Vector3 at, float size, float k)
        {
            if (!HasHalo || size <= 0.1f) return;
            Put("CrystalHalo", Quad(size, size), HaloMat(k), at, false);
        }

        /// <summary>ceil.crystals (optional slot; the Lagos by day): groups of glowing crystal clusters hanging from the
        /// room's roof (only the roof, never under a platform), just behind the play plane so the golem passes in front.
        /// Decoration only: no colliders.</summary>
        void CeilingCrystals()
        {
            var cs = Slot("ceil.crystals");
            if (cs.density <= 0f || ceilings.Count == 0) return;
            // the roof: ceiling cells with only rock above them (not the underside of a platform)
            var roof = new List<Vector2Int>();
            var roofAt = new Dictionary<int, int>();
            foreach (var c in ceilings)
            {
                bool top = true;
                for (int yy = c.y + 1; yy < Grid.H && top; yy++) top = IsRock(Grid.At(c.x, yy));
                if (!top || c.x <= 0 || c.x >= Grid.W - 1) continue;
                roof.Add(c);
                if (!roofAt.TryGetValue(c.x, out int y0) || c.y < y0) roofAt[c.x] = c.y;
            }
            roof.Sort((a, b) => a.x.CompareTo(b.x));
            var mat = M(cs.material);
            bool vault = HasHalo;
            float gap = (vault ? CrystalSpacing : CrystalSpacingPlain) / cs.density, next = 1f + gap * 0.4f * H01(1, 2, 150);
            int k = 0;
            foreach (var c in roof)
            {
                if (c.x < next) continue;
                float clear = c.y - GroundBelow(c.x, c.y);
                float len = Mathf.Min(Size(cs, H01(c.x, c.y, 151)), clear * CrystalClearShare);
                if (len < cs.minH * 0.6f) continue;
                float z = CrystalZ0 + (CrystalZ1 - CrystalZ0) * H01(c.x, c.y, 152);
                var top = new Vector3(c.x + 0.5f, c.y + 0.35f, z);
                RoofCluster(mat, top, len, seed * 13 + c.x * 7 + c.y, c.x, c.y, 1f);
                if (kit.shaft != null && clear > len + 1.5f) CrystalRay(top + new Vector3(0f, -len * 0.7f, CrystalRayBehind), clear - len * 0.7f, len, k);
                // the smaller ones round it, on the roof cells beside it, at their own depth
                int n = vault ? CrystalSatMin + Mathf.FloorToInt(H01(c.x, c.y, 157) * (CrystalSatExtra + 0.99f)) : 0;
                for (int i = 0; i < n; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    int sx = Mathf.RoundToInt(c.x + side * (1 + i / 2) * Mathf.Max(1f, len * CrystalSatReach) * (0.7f + 0.5f * H01(c.x, i, 158)));
                    if (!roofAt.TryGetValue(sx, out int sy)) continue;
                    float sclear = sy - GroundBelow(sx, sy);
                    float sl = Mathf.Min(len * Mathf.Lerp(CrystalSatSize0, CrystalSatSize1, H01(sx, i, 159)), sclear * CrystalClearShare);
                    if (sl < 0.5f) continue;
                    float sz = Mathf.Clamp(z + (H01(sx, i, 160) - 0.5f) * 1.2f, CrystalZ0 * 0.8f, CrystalZ1 + 0.4f);
                    RoofCluster(mat, new Vector3(sx + 0.5f + (H01(sx, i, 161) - 0.5f) * 0.6f, sy + 0.35f, sz), sl, seed * 13 + sx * 7 + sy + i * 101, sx, sy + i, CrystalSatHaloK);
                }
                next = c.x + gap * (0.8f + 0.5f * H01(c.x, c.y, 155));
                k++;
            }
        }

        void RoofCluster(Material mat, Vector3 top, float len, int sd, int hx, int hy, float haloK)
        {
            var go = Put("CeilingCrystals", ProcMesh.CrystalCluster(sd, len, Stubs), mat, top, false);
            go.transform.localRotation = Quaternion.Euler(180f, (H01(hx, hy, 153) - 0.5f) * 50f, (H01(hx, hy, 154) - 0.5f) * 16f);
            Halo(top + new Vector3(0f, -len * 0.45f, 0.3f), len * CrystalHaloSpan, haloK);
        }

        /// <summary>proc:crystal: a group of the vault's glowing clusters at x, hanging from above the room's ceiling into
        /// the haze in the slot's leaves material (its glowing crystal); about half on a rock stalk in the slot's material
        /// that brings them down into view in tall rooms. Each cluster has its halo, and most groups a shaft below.</summary>
        GameObject PutVault(BiomeSlot s, Vector3 local, float height, int k, float turn)
        {
            Material leaves = M(string.IsNullOrEmpty(s.leaves) ? s.material : s.leaves);
            int sd = seed * 7 + k;
            float vaultY = Grid.H + 1.5f, size = height * VaultCrystalShare * (0.8f + 0.3f * H01(k, 20, 170));
            float drop = 0f;
            // in a tall room the vault is out of sight from the floor. Groups hung on long stalks from it read as floating
            // (the stalk's thick end is off screen, its needle tip sinks into the haze: L8, developer 2026-12-05), so in
            // the far band they grow instead on rock spires that rise from the band's ground, whole and anchored in view
            float reach = local.y + VaultReach * (0.75f + 0.25f * H01(k, 25, 170));
            if (s.slot.StartsWith("far.") && vaultY - reach > 2f) return PutCrystalSpire(s, local, size, k, turn, leaves, sd);
            if (H01(k, 21, 170) < VaultStalkShare) drop = Grid.H * Mathf.Lerp(VaultDrop0, VaultDrop1, H01(k, 22, 170));
            // never down to the band's ground: the cluster and its shaft need room
            drop = Mathf.Min(drop, vaultY - (local.y + size + 3f));
            if (drop < 1.5f) drop = 0f;
            GameObject root = null;
            float tipY = vaultY;
            if (drop > 0f)
            {
                // a dark wet rock stem (biome material "vaultStalk" when it has one): in the slot's pale spire colour it sank
                // into the haze and the clusters read as floating in mid-air (L8, arte-zonas 2nd pass)
                float r = Mathf.Clamp(drop * VaultStalkR, 1.1f, 2.2f);
                var stalkMat = kit.mats != null && kit.mats.TryGetValue(VaultStalkMaterial, out var vs) ? vs : M(s.material);
                // it runs on into the cluster, so where the crystals hang it is still a stem and not its needle tip
                root = Put("VaultStalk", ProcMesh.Spire(sd, drop + 1.5f + size * 0.9f, r), stalkMat, new Vector3(local.x, vaultY, local.z), false);
                root.transform.localRotation = Quaternion.Euler(0f, turn, 180f);
                tipY = vaultY - drop - 0.6f;
            }
            var main = Put("VaultCrystals", ProcMesh.CrystalCluster(sd, size, Stubs), leaves, new Vector3(local.x, tipY + 0.3f, local.z), false);
            main.transform.localRotation = Quaternion.Euler(0f, turn, 180f);
            Halo(new Vector3(local.x, tipY - size * 0.45f, local.z + 0.4f), size * VaultHaloSpan, VaultHaloK);
            if (drop <= 0f) root = main;
            // the smaller ones: round the stalk's tip, or along the vault beside the big one
            int n = 3 + Mathf.FloorToInt(H01(k, 23, 170) * 2.99f);
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float sl = size * Mathf.Lerp(CrystalSatSize0, CrystalSatSize1, H01(k, 24 + i, 170));
                // on a stalk they cling round its tip (spread wide they floated beside it); on the vault they spread along it
                float dx = drop > 0f ? side * size * (0.12f + 0.12f * H01(k, 30 + i, 170)) : side * size * (0.3f + 0.35f * H01(k, 30 + i, 170)) * (1 + i / 2);
                float y = drop > 0f ? tipY + size * (0.1f + 0.25f * H01(k, 36 + i, 170)) : vaultY;
                var p = new Vector3(local.x + dx, y, local.z + (H01(k, 40 + i, 170) - 0.5f) * 1.2f);
                var sat = Put("VaultCrystals", ProcMesh.CrystalCluster(sd * 3 + i + 1, sl, Stubs), leaves, p, false);
                sat.transform.localRotation = Quaternion.Euler(0f, turn + i * 40f, 180f + side * (drop > 0f ? 30f : 8f) * H01(k, 44 + i, 170));
                // on a stalk the main cluster's halo is the group's one: a halo each made a pale disc (L8)
                if (drop <= 0f) Halo(p + new Vector3(0f, -sl * 0.5f, 0.4f), sl * VaultHaloSpan, VaultHaloK * CrystalSatHaloK);
            }
            // a shaft of its light down to the band's ground
            if (kit.shaft != null && H01(k, 50, 170) < VaultRayShare)
            {
                float from = tipY - size * 0.7f, to = local.y;
                if (from - to > 3f) CrystalRay(new Vector3(local.x, from, local.z + 0.5f), from - to, size, k + 300);
            }
            return root;
        }

        /// <summary>proc:crystal in a tall room's far band: a dark wet rock spire from the band's ground, crowned by the
        /// group's glowing clusters pointing up (one halo, no shaft: its light is its own glow).</summary>
        GameObject PutCrystalSpire(BiomeSlot s, Vector3 local, float size, int k, float turn, Material leaves, int sd)
        {
            var stalkMat = kit.mats != null && kit.mats.TryGetValue(VaultStalkMaterial, out var vs) ? vs : M(s.material);
            float h = VaultReach * (0.45f + 0.3f * H01(k, 60, 170));
            float r = Mathf.Clamp(h * VaultStalkR * 1.4f, 1.2f, 2.4f);
            var root = Put("CrystalSpire", ProcMesh.Spire(sd, h, r), stalkMat, new Vector3(local.x, local.y, local.z), false);
            root.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            // the crown sits a little below the needle, so the crystals grow out of the rock and hide its tip
            float topY = local.y + h * 0.86f;
            var main = Put("VaultCrystals", ProcMesh.CrystalCluster(sd, size, Stubs), leaves, new Vector3(local.x, topY, local.z), false);
            main.transform.localRotation = Quaternion.Euler(0f, turn, (H01(k, 61, 170) - 0.5f) * 14f);
            Halo(new Vector3(local.x, topY + size * 0.45f, local.z + 0.4f), size * VaultHaloSpan, VaultHaloK);
            int n = 3 + Mathf.FloorToInt(H01(k, 23, 170) * 2.99f);
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float sl = size * Mathf.Lerp(CrystalSatSize0, CrystalSatSize1, H01(k, 24 + i, 170));
                // round the crown and a little down the spire's flanks, leaning outwards
                float dx = side * size * (0.12f + 0.14f * H01(k, 30 + i, 170));
                float y = topY - size * (0.05f + 0.35f * H01(k, 36 + i, 170)) * (1 + i / 2);
                var p = new Vector3(local.x + dx, y, local.z + (H01(k, 40 + i, 170) - 0.5f) * 1.2f);
                var sat = Put("VaultCrystals", ProcMesh.CrystalCluster(sd * 3 + i + 1, sl, Stubs), leaves, p, false);
                sat.transform.localRotation = Quaternion.Euler(0f, turn + i * 40f, -side * (20f + 25f * H01(k, 44 + i, 170)));
            }
            return root;
        }
    }
}
