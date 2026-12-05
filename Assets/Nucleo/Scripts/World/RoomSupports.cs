using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Visual anchoring of floating platforms: a rock block that touches no wall stands on a natural pillar set
    /// behind the play plane (no collision), so it never reads as a chunk hanging in the air with a void behind it.</summary>
    public sealed partial class RoomView
    {
        const float PillarZ = 2.7f;

        void BuildSupports()
        {
            var g = Grid;
            var seen = new HashSet<Vector2Int>();
            var verts = new List<Vector3>(); var tris = new List<int>();
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                {
                    var start = new Vector2Int(x, y);
                    if (!IsRock(g.At(x, y)) || seen.Contains(start)) continue;
                    var comp = new List<Vector2Int>(); var q = new Stack<Vector2Int>();
                    q.Push(start); seen.Add(start);
                    bool border = false;
                    while (q.Count > 0)
                    {
                        var p = q.Pop(); comp.Add(p);
                        if (p.x == 0 || p.y == 0 || p.x == g.W - 1 || p.y == g.H - 1) border = true;
                        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        {
                            var n = p + d;
                            if (n.x < 0 || n.y < 0 || n.x >= g.W || n.y >= g.H || seen.Contains(n) || !IsRock(g.At(n.x, n.y))) continue;
                            seen.Add(n); q.Push(n);
                        }
                    }
                    if (border) continue;
                    var b = RoomGrid.Bounds(comp);
                    float cx = b.center.x;
                    float ground = GroundBelow(Mathf.FloorToInt(cx), (int)b.yMin);
                    if (b.yMin - ground < 0.6f) continue;
                    if (kit.biome != null && kit.biome.supportColumns && kit.mats != null && kit.mats.TryGetValue("carved", out var carved))
                    {
                        // the stone people's column under it (Ruinas): straight, with its base and capital
                        float top = b.yMin + 0.3f, foot = ground - 0.4f;
                        Put("Supports", ProcMesh.RuinColumn(seed + comp.Count + x * 31 + y * 7, top - foot, Mathf.Clamp(b.width * 0.12f, 0.45f, 0.75f)),
                            carved, new Vector3(cx + 0.6f * ProcMesh.Hash(x, y, 3, seed), foot, PillarZ), false);
                        continue;
                    }
                    Pillar(verts, tris, cx, ground - 0.6f, b.yMin + 0.4f, Mathf.Clamp(b.width * 0.6f, 1.4f, 3f), comp.Count + x * 31 + y * 7);
                }
            if (verts.Count > 0) Put("Supports", ProcMesh.Flat(verts, tris, "Supports_" + Def.id), kit.rockDark);
        }

        // A worn rock column from y0 (buried) to y1 (under the platform): a stalagmite and a stalactite grown into one,
        // wide at both ends with a flared foot and crown, its waist and lean wandering smoothly with height (noise, not a
        // per-ring roll: the old per-ring jitter read as a zigzag of stacked rings, salas-flojas pattern 4).
        void Pillar(List<Vector3> verts, List<int> tris, float cx, float y0, float y1, float width, int k)
        {
            const int Sides = 10;
            float h = y1 - y0;
            int rings = Mathf.Max(5, Mathf.CeilToInt(h / 0.45f) + 1);
            int baseIndex = verts.Count;
            float lean = 0.5f * width * ProcMesh.Hash(k, 1, 4, seed);
            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1);
                float waist = Mathf.Pow(Mathf.Abs(2f * t - 1f), 2.2f);          // wide at both ends, a long narrow middle
                float flare = Mathf.Pow(1f - t, 8f) * 0.55f + Mathf.Pow(t, 10f) * 0.35f; // foot and crown spread out
                float slow = ProcMesh.Noise3(new Vector3(k * 0.37f, t * h * 0.35f, 5f), seed);
                float rad = width * 0.5f * (0.42f + 0.6f * waist + flare) * (1f + 0.24f * slow);
                // the axis bends in a slow S, never jumps from ring to ring
                float ox = lean * Mathf.Sin(t * Mathf.PI) + 0.2f * width * ProcMesh.Noise3(new Vector3(k * 0.53f, t * h * 0.22f, 9f), seed);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    // ridges run down the column (water-worn flutes), so the toon bands are long and vertical
                    float flute = 1f + 0.1f * ProcMesh.Noise3(new Vector3(s * 0.9f + k, t * h * 0.12f, 13f), seed);
                    verts.Add(new Vector3(cx + ox + Mathf.Cos(a) * rad * flute, y0 + h * t, PillarZ + Mathf.Sin(a) * rad * 0.8f * flute));
                }
            }
            for (int r = 0; r < rings - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a0 = baseIndex + r * Sides + s, a1 = baseIndex + r * Sides + (s + 1) % Sides;
                    int b0 = a0 + Sides, b1 = a1 + Sides;
                    tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
        }
    }
}
