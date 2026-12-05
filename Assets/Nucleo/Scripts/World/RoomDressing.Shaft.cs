using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Background pieces added in salas-flojas-6, each behind a biome datum so the zones that do not ask for them keep
    /// their look: the Sima's giant mushrooms (proc:mushroom), what grows out of a shaft's walls per zone (back.shaft
    /// models), and the foot of rock under an islet standing in water (waterLook.isletFoot).
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>proc:mushroom: a giant mushroom (<see cref="ProcMesh.Mushroom"/>). The cap and stem take the biome's
        /// "mushCap" material when it has one (a calm toon ramp), else the slot's material; the gills glow in the slot's
        /// leaves material, the stem and spots in "mushStem" and "mushSpot" when the biome has them (a pale stem: a dark
        /// one sank into the haze and the caps floated, salas-flojas-6).</summary>
        GameObject PutMushroom(BiomeSlot s, Vector3 local, float height, int k, float turn)
        {
            var body = kit.mats != null && kit.mats.TryGetValue(MushroomCapMaterial, out var cap) ? cap : M(s.material);
            var glow = M(string.IsNullOrEmpty(s.leaves) ? s.material : s.leaves);
            var spots = kit.mats != null && kit.mats.TryGetValue(MushroomSpotMaterial, out var sp) ? sp : glow;
            var stem = kit.mats != null && kit.mats.TryGetValue(MushroomStemMaterial, out var sm) ? sm : glow;
            // the gills in a mid value even in shadow (lit from above they took the ramp's darkest step: a black gap)
            var gills = kit.mats != null && kit.mats.TryGetValue(MushroomGillMaterial, out var gm) ? gm : stem;
            // on the back floor they stand at the front of the mid band: deeper in it, the band's dark ridge crossed the
            // stem under the cap and the cap read as floating over a gap (S5, salas-flojas-6)
            if (s.slot == "mid.bushes" && local.z > MushroomMaxZ) { local.z = MushroomMaxZ; local.y = BackFloorAt(local.x, local.z) - 0.3f; }
            var go = Put("GiantMushroom", ProcMesh.Mushroom(seed * 7 + k, height), body, local + Vector3.down * 0.15f, false);
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { body, stem, gills, spots };
            go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            return go;
        }

        /// <summary>Biome material of the giant mushrooms' cap and stem (proc:mushroom).</summary>
        const string MushroomCapMaterial = "mushCap";
        /// <summary>Biome materials of the giant mushrooms' stem and spots (absent = the gills' glow).</summary>
        /// <summary>Deepest a giant mushroom of the back floor stands (m behind the play plane).</summary>
        const float MushroomMaxZ = 3.4f;
        const string MushroomStemMaterial = "mushStem", MushroomGillMaterial = "mushGills";
        const string MushroomSpotMaterial = "mushSpot";

        /// <summary>back.shaft: what grows on a wall mass. With no models, a cluster of the heart's glowing crystal (the
        /// Pozo, salas-flojas-4). A "proc:" model stands on the mass (the Sima's mushrooms, the Ruinas' broken columns);
        /// any other model (the Aguas' drowned dead trees) juts sideways out of the wall into the shaft, as roots
        /// reaching for the light, in the slot's leaves material.</summary>
        void ShaftPiece(BiomeSlot sh, int k, float x, float y, float z, float w, float h, float dir, Material glow)
        {
            if (sh.models.Length == 0)
            {
                var go = Put("ShaftCrystals", ProcMesh.CrystalCluster(seed * 5 + k, h * ShaftCrystalShare), glow,
                    new Vector3(x + dir * w * 0.32f, y + h * 0.3f, z - w * 0.25f), false);
                go.transform.localRotation = Quaternion.Euler(0f, H01(k, 7, 160) * 60f, -dir * (15f + 25f * H01(k, 8, 160)));
                return;
            }
            string model = Pick(sh, k);
            if (model.StartsWith("proc:"))
            {
                // standing on the mass's top, toward the shaft
                var foot = new Vector3(x + dir * w * (0.1f + 0.15f * H01(k, 9, 162)), y + h * 0.36f, z - w * 0.2f);
                PutSlot(sh, model, foot, h * (ShaftPieceShare + 0.25f * H01(k, 10, 162)), 0f, k * 13 + 700);
                ShaftAlgae(k, foot.x, foot.y + h * 0.5f, foot.z - 0.4f);
                return;
            }
            // a drowned tree out of the wall: its trunk (the model's up) turned toward the shaft, drooping a little
            float size = h * (ShaftRootShare + 0.4f * H01(k, 11, 162));
            var root = PutModelMapped(model, new Vector3(x + dir * w * 0.3f, y + h * (0.05f + 0.25f * H01(k, 12, 162)), z - w * 0.15f),
                size, 0f, _ => glow);
            if (root != null) root.transform.localRotation = Quaternion.Euler(0f, H01(k, 13, 162) * 50f - 25f, -dir * (62f + 30f * H01(k, 14, 162)));
            ShaftAlgae(k, x + dir * w * 0.45f, y + h * 0.1f, z - w * 0.3f);
        }

        /// <summary>Glowing algae and pods on a wall mass of a flooded well (mid.algae; Aguas M0, M5, arte-zonas 2nd pass).</summary>
        void ShaftAlgae(int k, float x, float y, float z)
        {
            var al = Slot("mid.algae");
            if (al.density <= 0f || H01(k, 15, 162) > al.density) return;
            AlgaeTuft(al, new Vector3(x, y, z), k + 1700, null);
            if (H01(k, 16, 162) < 0.5f) Pods(al, new Vector3(x, y + 0.8f, z - 0.1f), k + 1800, null);
        }

        /// <summary>back.shaft pieces: height of a standing piece and of a drowned tree against its wall mass's.</summary>
        const float ShaftPieceShare = 0.55f, ShaftRootShare = 0.7f;

        /// <summary>waterLook.isletFoot (Aguas, salas-flojas-6): a block of rock standing in water, touching no edge of the
        /// room (M1's islet), drew as a mottled rock floating on the surface. A foot of rock now goes down from under it
        /// to the bottom, just behind the play plane (no collider: the giant still swims under the islet), wider at the
        /// bottom, seen through the water's shade.</summary>
        void BuildIsletFeet()
        {
            var seen = new bool[Grid.W, Grid.H];
            var stack = new Stack<Vector2Int>();
            for (int y0 = 0; y0 < Grid.H; y0++)
                for (int x0 = 0; x0 < Grid.W; x0++)
                {
                    if (seen[x0, y0] || !IsRock(Grid.At(x0, y0))) continue;
                    // one connected block of rock; an islet never touches the room's edges
                    var cells = new List<Vector2Int>();
                    bool edge = false;
                    stack.Push(new Vector2Int(x0, y0)); seen[x0, y0] = true;
                    while (stack.Count > 0)
                    {
                        var c = stack.Pop(); cells.Add(c);
                        if (c.x == 0 || c.y == 0 || c.x == Grid.W - 1 || c.y == Grid.H - 1) edge = true;
                        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        {
                            var n = c + d;
                            if (n.x < 0 || n.y < 0 || n.x >= Grid.W || n.y >= Grid.H || seen[n.x, n.y] || !IsRock(Grid.At(n.x, n.y))) continue;
                            seen[n.x, n.y] = true; stack.Push(n);
                        }
                    }
                    if (edge) continue;
                    int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue;
                    foreach (var c in cells) { minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x); minY = Mathf.Min(minY, c.y); }
                    float cx = (minX + maxX + 1) * 0.5f;
                    if (!Nucleo.Gameplay.WaterCells.IsWater(WaterChar(Mathf.FloorToInt(cx), minY - 1))) continue;
                    float bottom = GroundBelow(Mathf.FloorToInt(cx), minY);
                    float tall = minY - bottom + 1.2f, wide = (maxX - minX + 1) * IsletFootWidth;
                    var foot = ProcMesh.SmoothRock(seed + minX * 29 + minY, new Vector3(wide, tall, wide * 0.5f), 0.3f, 6);
                    Put("IsletFoot", foot, kit.rockDark != null ? kit.rockDark : kit.rock, new Vector3(cx, bottom + tall * 0.42f, IsletFootZ), false);
                }
        }

        /// <summary>waterLook.isletFoot: width of the foot against its islet's, depth (m behind the play plane).</summary>
        const float IsletFootWidth = 0.85f, IsletFootZ = 1.9f;
    }
}
