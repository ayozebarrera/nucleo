using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Materials and models shared by every room of a zone.</summary>
    public sealed class RoomKit
    {
        /// <summary>Materials.</summary>
        public Material coat, skin, scarf;
        /// <summary>Rock and world materials.</summary>
        public Material rock, rockFront, rockBack, sky, moon, rockDark, moss, plants, cap, stem, crust, deep, reinforced, cracked, water, glyph, altar, save, thorn, dark;
        /// <summary>Later locks and breakable walls: the murky pool's surface sheen and the dead roots/sludge at its banks,
        /// the glowing amber seams of a cracked wall and the ancient bands of a reinforced one.</summary>
        public Material waterSheen, deadRoot, crackSeam, band, crackedWall;
        /// <summary>Murk floating on clean water (L4): the murky pool's teal one step lighter, so it reads as water.</summary>
        public Material waterMurk;
        /// <summary>Grass, light and spores.</summary>
        public Material grass, shaft, shaftDim, mote, fog, drip;
        /// <summary>Vegetation and depth materials.</summary>
        public Material crustGem, root, rootDeep, rootKnot, rootMass, rootDeepKnot, rootBark, mushroomCap, soil, fern, bushLeaves, hangingGrass, flowers, glowMushroom, treeSil, opening;
        /// <summary>Bosque Hundido M3 locks: dormant roots (grey bark, dim amber veins), the same roots awake (warm, lit),
        /// and the root plug (dark brown wood: not the crust's lilac, it is not purified where it is seen).</summary>
        public Material dormant, dormantVein, awake, plugWood;
        /// <summary>Third-party models by name.</summary>
        public Dictionary<string, TextAsset> models = new();
        /// <summary>Parsed models, cached (parsing an OBJ per instance is slow).</summary>
        public Dictionary<string, List<ObjLoader.Part>> parsed = new();
        /// <summary>The zone's biome and its materials by name.</summary>
        public BiomeDef biome; public Dictionary<string, Material> mats = new();
        /// <summary>Falling leaves, waterfalls.</summary>
        public Material leafFall, waterfall;
        /// <summary>Deep water tuning and look (agua.json).</summary>
        public Nucleo.Gameplay.AguaConfig agua;
        /// <summary>The room's life state for the next build (design/narrativa/mundo-vivo.md): slot densities and fauna; null = as the biome says.</summary>
        public RoomLook look;
    }

    /// <summary>
    /// Builds one room from its <see cref="RoomDef"/>: rock geometry with colliders, back wall, grass, foreground
    /// silhouettes, light, and the gameplay objects of each cell type (see tools/design/salas_grieta.py legend).
    /// Room space: x right, y up, origin at the room's bottom-left; the play plane is z = 0.
    /// </summary>
    public sealed partial class RoomView : MonoBehaviour
    {
        /// <summary>The room's definition.</summary>
        public RoomDef Def { get; private set; }
        /// <summary>Its parsed grid.</summary>
        public RoomGrid Grid { get; private set; }
        /// <summary>Gameplay objects, for the zone to query.</summary>
        public readonly List<RoomEntity> Entities = new();
        /// <summary>Where the corruption of this room is centred (and how big), or radius 0.</summary>
        public Vector3 CorruptCenter; public float CorruptRadius;

        const float ZFront = -1.6f, ZBack = 1.6f;
        RoomKit kit;
        int seed;

        static bool IsRock(char c) => c == '#';

        // Rock inside the room, and outside it everywhere except where a door's tunnel continues. A vine on the edge is
        // a door too (the zone scripts paint vines over the door cells of a shaft): before, the rock past it drew a
        // grassy block in the middle of the vines, the "platform" seen under G12's vines.
        bool RockAt(int x, int y)
        {
            var g = Grid;
            static bool Open(char c) => char.IsDigit(c) || c == 'v';
            if (x >= 0 && y >= 0 && x < g.W && y < g.H) return IsRock(g.At(x, y)) && !Lid(x, y);
            // under the open sky the world beyond a side edge is rock only where the edge cell is: above a village
            // wall it is air (the old rule raised a dark rock column over the wall, read as a cut trunk)
            if (x < 0 && y >= 0 && y < g.H) return Def.sky ? IsRock(g.At(0, y)) : !Open(g.At(0, y));
            if (x >= g.W && y >= 0 && y < g.H) return Def.sky ? IsRock(g.At(g.W - 1, y)) : !Open(g.At(g.W - 1, y));
            if (y >= g.H && x >= 0 && x < g.W) return !Def.sky && !Open(g.At(x, g.H - 1));
            if (y >= g.H) return !Def.sky;
            if (y < 0 && x >= 0 && x < g.W) return !Open(g.At(x, 0));
            return true;
        }
        /// <summary>The lid of a room open to the sky: a top-row rock cell over air. It keeps its collider (the room's
        /// roof) but is not drawn, so no slab of rock crosses the open sky (K1, K3, K5; salas-flojas).</summary>
        bool Lid(int x, int y) => Def.sky && y == Grid.H - 1 && IsRock(Grid.At(x, y)) && !IsRock(Grid.At(x, y - 1));

        static bool IsSolidish(char c) => c == '#' || c == 'E' || c == 'c' || c == 'D' || c == 'F' || c == 'k' || c == 'w' || c == 'M' || c == 'L' || c == 'Q' || c == 'n' || c == 'r' || c == 't' || c == 'p';

        /// <summary>The zone's shared materials and models.</summary>
        public RoomKit Kit => kit;

        /// <summary>Builds the room under this object.</summary>
        public void Build(RoomDef def, RoomKit k, GameState state)
        {
            Def = def; kit = k; Grid = new RoomGrid(def.grid);
            seed = def.id.GetHashCode() & 0x7fff;
            slabShape = null; isletRound = null;
            BuildRock();
            BuildSupports();
            if (IsLab) BuildLab(); // the prologue's laboratory: an interior, not the cave's layers (PrologueSets.cs)
            else
            {
                BuildBackdrop();
                BuildSkyline(); // mountains and the village's landmarks (PrologueSets.cs), rooms open to the sky only
                BuildGrass();
                BuildCeiling();
                BuildForeground();
                if (Slot("far.rays").density > 0f && openingW > 0f) BuildLight(def.light || (!string.IsNullOrEmpty(k.biome?.litByKey) && state.Has(k.biome.litByKey)));
                BuildAir();
                BuildChimneySmoke();
                BuildCrackMist(); // the cave breathing out of the crack's mouth (PrologueSets.cs)
                HouseIvy(); // ivy and bushes on the village's street fronts (PrologueSets.cs)
                EdgeTrees(); // the rock over the side doors of the village behind the crown of an edge tree (PrologueSets.cs)
                TownLife(); // laundry, well, cat, charms, chalk, poster, the crack's barrier (TownLife.cs)
            }
            BuildEntities(state);
            BuildDecor(state);
            BuildRoomLight(); // a dark room's own light pool (RoomView.Lights.cs, Resources/luz-salas.json)
            if (!IsLab) BuildLife(); // creatures, bending plants, impact debris (RoomView.Life.cs, Resources/vida.json)
            HideParts();
        }

        /// <summary>QA only: <c>-nucleoHideParts A,B</c> hides the room's direct children with those names, to find which
        /// layer draws a shape seen in a capture (salas-flojas-4). Never set in play.</summary>
        void HideParts()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-nucleoHideParts");
            if (i < 0 || i + 1 >= args.Length) return;
            var names = args[i + 1].Split(',');
            // a name ending in '*' is a prefix; the room's children and every scene root (and their children) are matched,
            // and the names seen are logged, so a shape drawn outside the room's own layers can be found too
            bool Match(string n) { foreach (var p in names) if (p.EndsWith("*") ? n.StartsWith(p.TrimEnd('*')) : n == p) return true; return false; }
            var seen = new System.Text.StringBuilder();
            foreach (Transform c in transform) { seen.Append(c.name).Append(','); if (Match(c.name)) c.gameObject.SetActive(false); }
            seen.Append(" | roots: ");
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                seen.Append(root.name).Append('[');
                if (root != gameObject && Match(root.name) && !transform.IsChildOf(root.transform)) root.SetActive(false);
                foreach (Transform c in root.transform)
                {
                    if (c == transform) continue;
                    seen.Append(c.name).Append(',');
                    if (Match(c.name) && !transform.IsChildOf(c)) c.gameObject.SetActive(false);
                }
                seen.Append("] ");
            }
            Debug.Log("[HideParts] " + seen);
        }

        // ------------------------------------------------------------------ rock
        Vector3 Corner(int cx, int cy, float z, int layer)
        {
            // Shared corners keep the surface watertight; the noise makes it rock instead of bricks.
            float nx = ProcMesh.Hash(cx, cy, layer, seed) * 0.22f;
            float ny = ProcMesh.Hash(cx, cy, layer + 7, seed) * 0.12f;
            float nz = ProcMesh.Hash(cx, cy, layer + 13, seed) * 0.35f;
            var round = CornerRounding(cx, cy) + SideBulge(cx, cy) + IsletRounding(cx, cy);
            var slab = SlabShape(cx, cy, layer); // a floating slab's own outline (RoomSupports.cs): never its walkable top
            return new Vector3(cx + nx + round.x + slab.x, cy + ny + round.y + slab.y, z + nz + slab.z);
        }

        Dictionary<Vector2Int, Vector2> isletRound;

        // waterLook.isletRound (L7, salas-flojas-7): the outline corners of an islet (a block of rock touching no edge of
        // the room, with water under or beside it) near a corner of its bounds are pulled in onto a quarter circle, wide
        // at the bottom and small at the top, so it reads as a worn rock instead of a box. Corners only move inward.
        Vector2 IsletRounding(int cx, int cy)
        {
            if (isletRound == null)
            {
                isletRound = new Dictionary<Vector2Int, Vector2>();
                float rb = kit.biome != null ? kit.biome.waterLook.isletRound : 0f;
                if (rb > 0f) FindIsletCorners(rb);
            }
            return isletRound.Count > 0 && isletRound.TryGetValue(new Vector2Int(cx, cy), out var o) ? o : Vector2.zero;
        }

        void FindIsletCorners(float rb)
        {
            var g = Grid;
            var seen = new bool[g.W, g.H];
            var stack = new Stack<Vector2Int>();
            for (int y0 = 0; y0 < g.H; y0++)
                for (int x0 = 0; x0 < g.W; x0++)
                {
                    if (seen[x0, y0] || !IsRock(g.At(x0, y0))) continue;
                    var cells = new HashSet<Vector2Int>(); bool edge = false, wet = false;
                    stack.Push(new Vector2Int(x0, y0)); seen[x0, y0] = true;
                    while (stack.Count > 0)
                    {
                        var c = stack.Pop(); cells.Add(c);
                        if (c.x == 0 || c.y == 0 || c.x == g.W - 1 || c.y == g.H - 1) edge = true;
                        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        {
                            var n = c + d;
                            if (n.x < 0 || n.y < 0 || n.x >= g.W || n.y >= g.H) continue;
                            if (Nucleo.Gameplay.WaterCells.IsWater(WaterChar(n.x, n.y))) wet = true;
                            if (seen[n.x, n.y] || !IsRock(g.At(n.x, n.y))) continue;
                            seen[n.x, n.y] = true; stack.Push(n);
                        }
                    }
                    if (edge || !wet) continue;
                    int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
                    foreach (var c in cells) { minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x + 1); minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y + 1); }
                    float half = Mathf.Min(maxX - minX, maxY - minY) * 0.5f;
                    float rLow = Mathf.Min(rb, half), rTop = Mathf.Min(Mathf.Max(0.6f, rb / 3f), half);
                    for (int cy = minY; cy <= maxY; cy++)
                        for (int cx = minX; cx <= maxX; cx++)
                        {
                            int n = 0;
                            for (int dx = -1; dx <= 0; dx++) for (int dy = -1; dy <= 0; dy++) if (cells.Contains(new Vector2Int(cx + dx, cy + dy))) n++;
                            if (n == 0 || n == 4) continue; // only the outline moves
                            bool low = cy < (minY + maxY) * 0.5f;
                            float r = low ? rLow : rTop;
                            float ccx = cx < (minX + maxX) * 0.5f ? minX + r : maxX - r, ccy = low ? minY + r : maxY - r;
                            var d = new Vector2(cx - ccx, cy - ccy);
                            // in the corner's quadrant only, and only pulled in
                            if ((cx < (minX + maxX) * 0.5f ? d.x >= 0f : d.x <= 0f) || (low ? d.y >= 0f : d.y <= 0f) || d.magnitude <= r) continue;
                            isletRound[new Vector2Int(cx, cy)] = d.normalized * r - d;
                        }
                }
        }

        /// <summary>How far (m) a straight rock side swells and sinks along its length, and an underside along its own.</summary>
        const float WallBulge = 0.3f, UndersideBulge = 0.14f;
        /// <summary>How far (m) a roof's underside rises into its rock in the hollows between its hanging groups.</summary>
        const float RoofHollow = 0.55f;

        // A wall or an underside running straight for several cells wanders in and out slowly (smooth noise along it), so
        // a block or a shaft's side reads as worn rock, not a ruled edge (L7's blocks, M0's walls; salas-flojas). Walkable
        // tops never move: the floor must stay where the golem's feet are.
        Vector2 SideBulge(int cx, int cy)
        {
            bool a = RockAt(cx - 1, cy - 1), b = RockAt(cx, cy - 1), c = RockAt(cx - 1, cy), d = RockAt(cx, cy);
            if (a == c && b == d && a != b) // a vertical side: rock on one side, air on the other, above and below
                return new Vector2(WallBulge * ProcMesh.Noise3(new Vector3(cx * 0.21f, cy * 0.33f, 17f), seed), 0f);
            if (a == b && c == d && c && !a) // an underside: rock above, air below
            {
                float bulge = UndersideBulge * ProcMesh.Noise3(new Vector3(cx * 0.37f, cy * 0.21f, 23f), seed);
                // a roof (thick rock above) is not one straight slab (auditoría 2026-12-05, row 13): it rises in slow
                // hollows between its hanging groups. Only upwards, into the rock: nothing comes down into the play space.
                if (RockAt(cx - 1, cy + 1) && RockAt(cx, cy + 1) && RockAt(cx - 1, cy + 2) && RockAt(cx, cy + 2))
                    bulge += RoofHollow * Mathf.Max(0f, ProcMesh.Noise3(new Vector3(cx * 0.16f, cy * 0.1f, 29f), seed));
                return new Vector2(0f, bulge);
            }
            return Vector2.zero;
        }

        /// <summary>How far the drawn underside of the ceiling cell row <paramref name="y"/> sits above its grid line at
        /// room x <paramref name="x"/> (the bulge and the roof's hollows, never the colliders): hanging things root there.</summary>
        float UndersideLift(float x, int y)
        {
            int ix = Mathf.FloorToInt(x);
            float t = x - ix;
            float Lift(int cx) => Mathf.Max(0f, SideBulge(cx, y).y) + SlabShape(cx, y, 0).y; // a slab's lopsided underside too
            return Mathf.Lerp(Lift(ix), Lift(ix + 1), t);
        }

        // Rounded silhouettes where the rock meets the air: an outer corner (one rock cell of the four around it) is
        // pulled into the rock, an inner corner (three) is pushed into the air, so ledges and overhangs read as worn
        // rock instead of grid steps. Same offset for every ring, so the mesh stays watertight; colliders are unchanged.
        const float OuterRound = 0.32f, InnerRound = 0.22f;
        Vector2 CornerRounding(int cx, int cy)
        {
            bool a = RockAt(cx - 1, cy - 1), b = RockAt(cx, cy - 1), c = RockAt(cx - 1, cy), d = RockAt(cx, cy);
            int n = (a ? 1 : 0) + (b ? 1 : 0) + (c ? 1 : 0) + (d ? 1 : 0);
            if (n != 1 && n != 3) return Vector2.zero;
            // direction from the corner toward the odd cell out (the lone rock, or the lone air)
            bool odd = n == 1;
            float dx = (a == odd || c == odd) ? -1f : 1f;
            float dy = (a == odd || b == odd) ? -1f : 1f;
            float k = (n == 1 ? OuterRound : InnerRound) * (0.8f + 0.4f * Mathf.Abs(ProcMesh.Hash(cx, cy, 91, seed)));
            return new Vector2(dx, dy) * k;
        }

        /// <summary>Rock at most this wide (cells, air at both sides) is a pillar: its face is shaded from its sides too.</summary>
        const int PillarMaxWidth = 12;
        /// <summary>Added to the side distance (m) so the ceiling moss fringe (longest about 0.92 m) never runs down a side.</summary>
        const float PillarSideUnder = 1f;
        /// <summary>How much of the distance to a pillar's side counts (under 1: even a pillar's middle keeps its boulders).</summary>
        const float PillarSideK = 0.5f;
        /// <summary>Same as <see cref="PillarSideUnder"/> for a wide wall's side: its boulders start a little off the edge.</summary>
        const float WallSideUnder = 0.9f;
        /// <summary>How fast a wide wall's boulders sink into the dark away from its side (metres of shading per cell): under
        /// 1 the mass beside a shaft keeps its shape further in, so a narrow shaft has walls with volume instead of a
        /// lit edge and black beyond (M0, M5, H2, salas-flojas-2).</summary>
        const float WallSideK = 0.35f;
        /// <summary>Cells the camera sees across and up at the play plane (rounded up): how far the rock must reach.</summary>
        const int ViewCellsW = 32, ViewCellsH = 18;

        void BuildRock()
        {
            var g = Grid;
            var verts = new List<Vector3>(); var tris = new List<int>();
            var fverts = new List<Vector3>(); var ftris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            // Front faces carry, per vertex, how deep below the walkable top and how high above the underside they
            // are (metres); the toon shader's rock-face detail paints the soil band, slabs and moss fringe from it.
            var fuv = new List<Vector2>();
            const int Far = 30;
            int RockAbove(int x, int y) { int d = 0; while (d < Far && RockAt(x, y + 1 + d)) d++; return d; }
            int RockBelow(int x, int y) { int d = 0; while (d < Far && RockAt(x, y - 1 - d)) d++; return d; }
            int RockSide(int x, int y, int dir) { int d = 0; while (d < Far && RockAt(x + dir * (1 + d), y)) d++; return d; }
            void Front(int x, int y, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = fverts.Count; fverts.Add(a); fverts.Add(b); fverts.Add(c); fverts.Add(d);
                ftris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                float up = RockAbove(x, y), down = RockBelow(x, y);
                // A pillar or hanging block with air at both sides (not a room's border wall): its mass is shaded by the
                // distance to its sides too, so it shows its boulders near them instead of reading as a flat black void
                // (L5's block, arte-salas-dia). Kept a little over the longest moss fringe, which only hangs under ceilings.
                float sl, sr;
                int l = RockSide(x, y, -1), r = RockSide(x, y, 1);
                if (l + r + 1 <= PillarMaxWidth) { sl = Mathf.Min(l, r + 1f) * PillarSideK + PillarSideUnder; sr = Mathf.Min(l + 1f, r) * PillarSideK + PillarSideUnder; }
                else
                {
                    // A wall (a shaft's side, the mass beside a narrow room): its face near the air shows its boulders too,
                    // instead of a flat black band from the very edge (M0, M5, salas-flojas).
                    sl = Mathf.Min(l, r + 1f) * WallSideK + WallSideUnder; sr = Mathf.Min(l + 1f, r) * WallSideK + WallSideUnder;
                }
                // a, d are the bottom corners; b, c the top ones (a, b on the left, c, d on the right)
                fuv.Add(new Vector2(up + 1f, Mathf.Min(down, sl))); fuv.Add(new Vector2(up, Mathf.Min(down + 1f, sl)));
                fuv.Add(new Vector2(up, Mathf.Min(down + 1f, sr))); fuv.Add(new Vector2(up + 1f, Mathf.Min(down, sr)));
            }
            // The rock reaches past the room as far as the camera can see around a narrow or low room: the mass beside
            // a shaft (M0, M5) and over a low hall is rock with shape, never the void behind it (salas-flojas).
            int mx = Mathf.Max(6, (ViewCellsW - g.W) / 2 + 6), my = Mathf.Max(2, (ViewCellsH - g.H) / 2 + 4);
            for (int y = -my; y < g.H + my; y++)
                for (int x = -mx; x < g.W + mx; x++)
                {
                    bool solid = RockAt(x, y);
                    if (!solid) continue;
                    bool Air(int ax, int ay) => !RockAt(ax, ay);
                    // front face: soil band, slabs and moss fringe, painted by the shader from the face's uv
                    Front(x, y, Corner(x, y, ZFront, 0), Corner(x, y + 1, ZFront, 0), Corner(x + 1, y + 1, ZFront, 0), Corner(x + 1, y, ZFront, 0));
                    // side faces towards air (front ring -> middle ring -> back ring)
                    void Side(int ax, int ay, int x0, int y0, int x1, int y1)
                    {
                        if (!Air(ax, ay)) return;
                        Vector3 f0 = Corner(x0, y0, ZFront, 0), f1 = Corner(x1, y1, ZFront, 0);
                        Vector3 m0 = Corner(x0, y0, 0f, 1), m1 = Corner(x1, y1, 0f, 1);
                        Vector3 b0 = Corner(x0, y0, ZBack, 2), b1 = Corner(x1, y1, ZBack, 2);
                        Quad(f1, f0, m0, m1); Quad(m1, m0, b0, b1);
                    }
                    Side(x, y + 1, x, y + 1, x + 1, y + 1);       // top: winding chosen so normals face the air
                    Side(x, y - 1, x + 1, y, x, y);               // bottom
                    Side(x - 1, y, x, y, x, y + 1);               // left
                    Side(x + 1, y, x + 1, y + 1, x + 1, y);       // right
                }
            Put("Rock", ProcMesh.Flat(verts, tris, "Rock_" + Def.id), kit.rock);
            ApplyRockFaceDetail();
            Put("RockFront", ProcMesh.Flat(fverts, ftris, "RockFront_" + Def.id, fuv), kit.rockFront);

            // Walls beyond the room edges (outside doors the zone handles exits before anything is hit).
            foreach (var r in SolidRuns(g)) AddBox(transform, new Vector2(r.x, r.y), new Vector2(r.xMax, r.yMax));
        }

        /// <summary>The room's rock colliders, from its grid alone: one box per horizontal run of rock, rows merged
        /// vertically when identical. Nothing drawn (rounding, bulges, slab outlines, pillars) changes them.</summary>
        public static List<RectInt> SolidRuns(RoomGrid g)
        {
            var runs = new List<RectInt>();
            for (int y = 0; y < g.H; y++)
            {
                int x = 0;
                while (x < g.W)
                {
                    if (!IsRock(g.At(x, y))) { x++; continue; }
                    int x0 = x; while (x < g.W && IsRock(g.At(x, y))) x++;
                    var r = new RectInt(x0, y, x - x0, 1);
                    int prev = runs.FindIndex(p => p.x == r.x && p.width == r.width && p.yMax == r.y);
                    if (prev >= 0) { var p = runs[prev]; p.height += 1; runs[prev] = p; } else runs.Add(r);
                }
            }
            return runs;
        }

        static void AddBox(Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Col");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, 0.5f);
            go.AddComponent<BoxCollider>().size = new Vector3(max.x - min.x, max.y - min.y, 3f);
        }

        GameObject Put(string name, Mesh mesh, Material m, Vector3 local = default, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ grass
        void BuildGrass()
        {
            var roots = new List<Vector3>(); var heights = new List<float>(); var flowers = new List<Color>();
            int i = 0;
            for (int y = 0; y < Grid.H - 1; y++)
                for (int x = 0; x < Grid.W; x++)
                {
                    if (!IsRock(Grid.At(x, y)) || IsSolidish(Grid.At(x, y + 1))) continue;
                    if (char.IsDigit(Grid.At(x, y + 1)) || Grid.At(x, y + 1) == 'X') continue; // no grass hiding the thorns
                    // a ledge end is rounded off (CornerRounding): no blades over the air past the curve
                    float x0 = RockAt(x - 1, y) ? 0f : OuterRound * 0.8f, x1 = RockAt(x + 1, y) ? 1f : 1f - OuterRound * 0.8f;
                    for (int k = 0; k < 70; k++)
                    {
                        i++;
                        float px = x + Mathf.Lerp(x0, x1, Mathf.Abs(ProcMesh.Hash(i, 1, x, seed)));
                        float pz = Mathf.Lerp(ZFront + 0.15f, ZBack - 0.1f, Mathf.Abs(ProcMesh.Hash(i, 2, y, seed)));
                        float patch = ProcMesh.Noise3(new Vector3(px * 0.7f, y, pz), 31) * 0.5f + 0.5f;
                        if (patch < 0.25f) continue;
                        if (kit.biome != null && kit.biome.grassDensity < 1f && Mathf.Abs(ProcMesh.Hash(i, 9, y, seed)) > kit.biome.grassDensity) continue;
                        roots.Add(new Vector3(px, y + 1.02f, pz));
                        heights.Add((0.08f + 0.24f * patch) * (0.7f + 0.3f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, seed))));
                        flowers.Add(new Color(0, 0, 0, 0));
                    }
                }
            if (roots.Count > 0) Put("Grass", ProcMesh.Grass(roots, heights, flowers, seed), kit.grass, default, false);
        }

        // ------------------------------------------------------------------ light
        // far.rays: soft shafts falling from the opening, set between the mid trees and the far trees (z 7-11) so the
        // mid layer cuts them; rooms with the light flag get four brighter ones, the rest two faint ones. All parallel at
        // the zone's tilt (RayDirection), like the composite's stripes and the crystals' rays.
        /// <summary>Extra width (m) of a shaft quad's bounds: its foot slides and sways in the shader (ShaftLife), so
        /// it is not culled at the screen's edge while part of it still shows.</summary>
        public const float ShaftSwayRoom = 12f;

        void BuildLight(bool lit)
        {
            int count = lit ? 4 : 2;
            var mat = lit ? kit.shaft : (kit.shaftDim != null ? kit.shaftDim : kit.shaft);
            // one direction per room (luces-emisor): every shaft parallel at the zone's tilt, of different widths
            float tilt = RayDirection.Tilt(kit.biome?.id);
            for (int k = 0; k < count; k++)
            {
                float u = count == 1 ? 0f : k / (count - 1f) - 0.5f;
                float width = 1.4f + 2.6f * H01(k, 1, 88), len = Grid.H + 6f;
                float x = openingX + u * openingW * 0.55f + (H01(k, 2, 88) - 0.5f) * 2f + 3f;
                float z = 7f + 4f * H01(k, 3, 88);
                var m = new Mesh { name = "Ray" };
                m.vertices = new[] { new Vector3(-width / 2, 0, 0), new Vector3(width / 2, 0, 0), new Vector3(-width * 0.9f, -len, 0), new Vector3(width * 0.9f, -len, 0) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                m.bounds = new Bounds(new Vector3(0, -len / 2, 0), new Vector3(width * 2 + ShaftSwayRoom, len, 1)); // room for the sway and parallax (ShaftLife)
                var go = Put("LightShaft", m, mat, new Vector3(x, Grid.H + 2f, z), false);
                go.transform.localRotation = Quaternion.Euler(0, 0, RayDirection.ShaftAngle(tilt, H01(k, 4, 88)));
            }
        }

        // ------------------------------------------------------------------ gameplay objects
        void BuildEntities(GameState state)
        {
            var g = Grid;
            float bestCorrupt = 0f;
            veinCandidates.Clear();
            void ConsiderCorruption(Rect r, float extra)
            {
                float rad = Mathf.Max(r.width, r.height) * 0.5f + extra;
                if (rad > bestCorrupt) { bestCorrupt = rad; CorruptCenter = new Vector3(r.center.x, r.center.y, 0.5f); CorruptRadius = rad; }
            }
            // alive rooms bring back half their enemies (mundo-vivo.md, decision 3 of 2026-12-05; LivingWorld.EnemyReturns)
            var lifeCfg = ZoneGame.Current != null ? ZoneGame.Current.LivingCfg : null;
            var lifeState = kit.look != null ? kit.look.Look.State : RoomLifeState.Clean;
            int enemyIndex = 0, enemiesSkipped = 0;
            foreach (char ch in "cDFkwMKNSXBAmLQneobqgjzuyWsxdrtafCRpE")
                foreach (var cells in g.Groups(ch))
                {
                    // the expedition (-nucleoSinEnemigos, ZoneGame.Expedicion.cs): a reachability run, not a fight
                    if (ZoneGame.Current != null && ZoneGame.Current.SinEnemigos && ZoneGame.EnemyChars.IndexOf(ch) >= 0) continue;
                    if (lifeCfg != null && LivingWorld.CountsForRespawn(ch, lifeCfg))
                    {
                        bool back = LivingWorld.EnemyReturns(lifeState, ch, enemyIndex++, lifeCfg);
                        if (!back) { enemiesSkipped++; continue; }
                    }
                    var r = RoomGrid.Bounds(cells);
                    var first = cells[0];
                    string id = $"{Def.id}:{ch}:{first.x},{first.y}";
                    var go = new GameObject(ch + "_" + first.x + "_" + first.y);
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(r.center.x, r.center.y, 0f);
                    RoomEntity e = ch switch
                    {
                        'c' => go.AddComponent<CrustEntity>(),
                        'D' => go.AddComponent<CrustEntity>(),
                        'F' => go.AddComponent<BreakEntity>(),
                        'k' => go.AddComponent<BreakEntity>(),
                        'w' => go.AddComponent<WaterEntity>(),
                        'M' => go.AddComponent<MechanismEntity>(),
                        'p' => go.AddComponent<DryRootEntity>(),
                        'K' => go.AddComponent<AltarEntity>(),
                        'N' => go.AddComponent<NodeEntity>(),
                        'S' => go.AddComponent<SaveEntity>(),
                        'X' => go.AddComponent<ThornEntity>(),
                        'A' => go.AddComponent<FriendEntity>(),
                        'm' => go.AddComponent<MushroomEntity>(),
                        'L' => go.AddComponent<AncientDoorEntity>(),
                        'Q' => go.AddComponent<AncientDoorEntity>(),
                        'n' => go.AddComponent<CrustEntity>(),
                        'e' => go.AddComponent<Nucleo.World.Enemies.LarvaEnemy>(),
                        'o' => go.AddComponent<Nucleo.World.Enemies.PolillaEnemy>(),
                        'b' => go.AddComponent<Nucleo.World.Enemies.BroteEnemy>(),
                        'q' => go.AddComponent<Nucleo.World.Enemies.EscarabajoEnemy>(),
                        'g' => go.AddComponent<Nucleo.World.Enemies.RaizEnemy>(),
                        'j' => go.AddComponent<Nucleo.World.Enemies.EnjambreEnemy>(),
                        'z' => go.AddComponent<Nucleo.World.Enemies.CangrejoEnemy>(),
                        'u' => go.AddComponent<Nucleo.World.Enemies.MedusaEnemy>(),
                        'y' => go.AddComponent<Nucleo.World.Enemies.AnguilaEnemy>(),
                        'W' => go.AddComponent<Nucleo.World.Enemies.DracoEnemy>(),
                        's' => go.AddComponent<Nucleo.World.Enemies.MurcielagoEnemy>(),
                        'x' => go.AddComponent<Nucleo.World.Enemies.EscoriaEnemy>(),
                        'd' => go.AddComponent<Nucleo.World.Enemies.CentinelaEnemy>(),
                        'r' => go.AddComponent<DormantRootEntity>(),
                        't' => go.AddComponent<PlugEntity>(),
                        'a' => go.AddComponent<SourceKnotEntity>(),
                        'f' => go.AddComponent<SourceKnotEntity>(),
                        'R' => go.AddComponent<CellBarsEntity>(),
                        'E' => go.AddComponent<BarrierEntity>(),
                        _ => go.AddComponent<BossSpawnEntity>(),
                    };
                    e.Init(this, kit, id, ch, r, state);
                    Entities.Add(e);
                    if (ch == 'c' || ch == 'D' || ch == 'N' || ch == 'X' || ch == 'w' || ch == 'n') ConsiderCorruption(r, ch == 'N' ? 4f : 2.5f);
                    if (ch == 'B' && !state.Flag(Def.id + ":boss")) ConsiderCorruption(new Rect(r.center.x - 4, 0, 8, g.H), 4f);
                    // where the corruption's veins grow from: what is still corrupt, and the boss while unbeaten
                    if (CorruptVeinGrowth.GrowsVeins(ch, ch == 'B' ? state.Flag(Def.id + ":boss") : !e.gameObject.activeSelf || state.Flag(id)))
                        veinCandidates.Add(new VeinOrigin(new Vector2(r.center.x, r.yMin), VeinPriority(ch))); // its foot: where it meets the rock
                }
            if (enemiesSkipped > 0) Debug.Log($"[Vivo] {Def.id} alive: {enemiesSkipped} of {enemyIndex} enemies stay away");
            BuildCorruptVeins(); // venas-corrupcion: from what is still corrupt (RoomView.Veins.cs, Resources/venas-corrupcion.json)
            BuildWater();
            // small pickups (the friend's requests): data cells, not grid characters
            foreach (var p in Def.pickups ?? System.Array.Empty<PickupDef>())
            {
                var cell = new Rect(p.x, g.H - 1 - p.row, 1f, 1f);
                var go = new GameObject("pickup_" + p.key);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(cell.center.x, cell.center.y, 0f);
                var e = go.AddComponent<PickupEntity>();
                e.Def = p;
                e.Init(this, kit, $"{Def.id}:pk:{p.key}", '\0', cell, state);
                Entities.Add(e);
            }
            // traces of history (mundo-vivo.md part B): data cells too; what each one is comes from rastros.json
            var trails = ZoneGame.Current != null ? ZoneGame.Current.TrailsCfg : null;
            foreach (var p in Def.rastros ?? System.Array.Empty<TrailPlaceDef>())
            {
                var td = trails?.Find(p.id);
                if (td == null) { Debug.LogWarning($"[Room] {Def.id}: trace {p.id} not in rastros.json"); continue; }
                var cell = new Rect(p.x, g.H - 1 - p.row, 1f, 1f);
                var go = new GameObject("rastro_" + p.id);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(cell.center.x, cell.center.y, 0f);
                var e = go.AddComponent<TrailEntity>();
                e.Def = td; e.Cfg = trails;
                e.Init(this, kit, $"{Def.id}:rastro:{p.id}", '\0', cell, state);
                Entities.Add(e);
            }
            BuildVines(state.Has("LIANAS"));
        }

        /// <summary>Depth (room z) of the plane the vine strands hang in; the climbing golem holds them there.</summary>
        public const float VineZ = 1.3f;
        const float VineLeafBack = 0.8f, VineLeafFlat = 0.2f;

        static readonly bool BareVines = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoBareVines") >= 0;

        /// <summary>Vine strips on the back of 'v' cells: dry and grey until LIANAS, green after.</summary>
        public void BuildVines(bool alive)
        {
            var old = transform.Find("Vines");
            if (old != null) Destroy(old.gameObject);
            var holder = new GameObject("Vines").transform;
            holder.SetParent(transform, false);
            var mat = alive ? kit.plants : kit.cracked;
            Transform leafLayer = null;
            foreach (var col in Grid.Groups('v'))
            {
                var r = RoomGrid.Bounds(col);
                // Two strands per cell, close together each side of the cell centre (a twisted pair, not four rulers).
                int strands = Mathf.RoundToInt(r.width) * 2;
                for (int n = 0; n < strands; n++)
                {
                    float x = r.xMin + n / 2 + 0.5f + (n % 2 == 0 ? -1f : 1f) * ProcMesh.StrandPairGap;
                    // A vine never ends in mid-air (Nucleo.Gameplay.VineSpan): the strand (visual only, the climbable
                    // cells stay the 'v' ones) hangs from rock or leaves through a door, running on behind cells that
                    // can disappear (a crust, a mechanism); it rests on the ground within reach, or ends in a tip.
                    int ix = Mathf.FloorToInt(x), lo = int.MaxValue, hi = int.MinValue;
                    foreach (var c in col) if (c.x == ix) { lo = Mathf.Min(lo, c.y); hi = Mathf.Max(hi, c.y); }
                    if (lo > hi) continue;
                    var span = VineSpan.Of(Grid, ix, lo, hi + 1);
                    r.yMin = span.Bottom; r.yMax = span.Top;
                    bool tip = span.BottomEnd == VineEnd.Tip;
                    var go = new GameObject("Vine");
                    go.transform.SetParent(holder, false);
                    go.transform.localPosition = new Vector3(x, r.yMax, VineZ);
                    var hang = Quaternion.Euler(180f, x * 40f, 0f);
                    go.transform.localRotation = hang;
                    go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Strand(seed + (int)(x * 10), r.height + (tip ? 0f : 0.3f), (alive ? 0.06f : 0.05f) * VineWidthK, ProcMesh.StrandSwayClimbable, tip ? VineTipLength : 0f);
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    // QA (-nucleoBareVines): strands without leaves, to read the climbing golem's arms (golem-escalada)
                    if (!alive || BareVines) continue;
                    System.Func<string, Material> FoliageMap = _ => M("fern");
                    // Leaves along the strand, alternating sides; denser near the top where it hangs from. They hang in a thin
                    // layer just behind the strands (VineLeafBack, flattened to VineLeafFlat of their depth): the leaf
                    // models are wide and rolled, and at full depth they reached 0.8 m in front of the strands, over the
                    // climbing golem's back and arms. Flattened, the whole layer stays behind the deepest point of the
                    // climbing body, so the golem always reads in front of the foliage (golem-escalada).
                    if (leafLayer == null)
                    {
                        leafLayer = new GameObject("VineLeaves").transform;
                        leafLayer.SetParent(holder, false);
                        leafLayer.localPosition = new Vector3(0f, 0f, VineZ + VineLeafBack);
                        leafLayer.localScale = new Vector3(1f, 1f, VineLeafFlat);
                    }
                    int i = 0;
                    float leafStep = kit.biome != null ? kit.biome.vineLeafStep : 1f, leafSize = kit.biome != null ? kit.biome.vineLeafSize : 1f;
                    if (leafStep > 0f)
                    for (float y = r.yMax - 0.3f - 0.4f * (leafStep - 1f) * (n % 2); y > r.yMin + 0.2f; y -= (0.45f + 0.25f * Mathf.Abs(ProcMesh.Hash((int)(x * 10), (int)(y * 10), 5, seed))) * leafStep, i++)
                    {
                        float side = (i % 2 == 0 ? 1f : -1f);
                        var bend = ProcMesh.StrandOffset(seed + (int)(x * 10), r.yMax - y, ProcMesh.StrandSwayClimbable);
                        var drift = hang * new Vector3(bend.x, 0f, bend.y); // the leaf follows the strand's curve
                        var leaf = PutModelMapped(i % 3 == 0 ? "Clover_1" : "Plant_7", new Vector3(x + side * 0.08f + drift.x, y, side * 0.1f + drift.z), (0.32f + 0.12f * Mathf.Abs(ProcMesh.Hash(i, (int)(x * 10), 6, seed))) * leafSize, 0f, FoliageMap);
                        if (leaf == null) continue;
                        leaf.transform.SetParent(leafLayer, false); // same local position and size, in the thin layer
                        leaf.transform.localRotation = Quaternion.Euler(0f, x * 70f + i * 50f, side * 60f);
                    }
                    // A free end finishes in a small tuft of leaves, as a growing tip does.
                    if (!tip) continue;
                    for (int k = 0; k < VineTipLeaves; k++)
                    {
                        float side = k % 2 == 0 ? 1f : -1f, y = r.yMin + 0.12f + 0.16f * k;
                        var bend = ProcMesh.StrandOffset(seed + (int)(x * 10), r.yMax - y, ProcMesh.StrandSwayClimbable);
                        var drift = hang * new Vector3(bend.x, 0f, bend.y);
                        var leaf = PutModelMapped(k == 1 ? "Clover_1" : "Plant_7", new Vector3(x + side * 0.06f + drift.x, y, 1.3f + side * 0.08f + drift.z), 0.26f + 0.05f * k, 0f, FoliageMap);
                        if (leaf == null) continue;
                        leaf.transform.SetParent(holder, true);
                        leaf.transform.localRotation = Quaternion.Euler(0f, x * 70f + k * 120f, side * 70f);
                    }
                }
            }
        }

        /// <summary>A climbable vine's free end (<see cref="VineEnd.Tip"/>): metres over which the strand thins to its
        /// point, and the leaves of the tuft there (alive vines only).</summary>
        const float VineTipLength = 0.35f;
        /// <summary>The biome's strand thickness against the cave's (BiomeDef.vineWidth).</summary>
        float VineWidthK => kit.biome != null && kit.biome.vineWidth > 0f ? kit.biome.vineWidth : 1f;
        const int VineTipLeaves = 3;

        /// <summary>True if the world-space box touches a 'v' cell of this room.</summary>
        public bool TouchesVine(Bounds world)
        {
            Vector3 min = transform.InverseTransformPoint(world.min), max = transform.InverseTransformPoint(world.max);
            for (int y = Mathf.FloorToInt(min.y); y <= Mathf.FloorToInt(max.y - 0.01f); y++)
                for (int x = Mathf.FloorToInt(min.x); x <= Mathf.FloorToInt(max.x - 0.01f); x++)
                    if (Grid.At(x, y) == 'v') return true;
            return false;
        }

        /// <summary>World x of the centre of the vine column the box touches, or null.</summary>
        public float? VineCenterX(Bounds world)
        {
            foreach (var col in Grid.Groups('v'))
            {
                var r = RoomGrid.Bounds(col);
                var wmin = transform.TransformPoint(new Vector3(r.xMin, r.yMin, 0f));
                var wmax = transform.TransformPoint(new Vector3(r.xMax, r.yMax, 0f));
                if (world.max.x > wmin.x && world.min.x < wmax.x && world.max.y > wmin.y && world.min.y < wmax.y)
                    return (wmin.x + wmax.x) * 0.5f;
            }
            return null;
        }

        /// <summary>World width of the vine column the box touches (one cell per strand pair), or null.</summary>
        public float? VineWidth(Bounds world)
        {
            foreach (var col in Grid.Groups('v'))
            {
                var r = RoomGrid.Bounds(col);
                var wmin = transform.TransformPoint(new Vector3(r.xMin, r.yMin, 0f));
                var wmax = transform.TransformPoint(new Vector3(r.xMax, r.yMax, 0f));
                if (world.max.x > wmin.x && world.min.x < wmax.x && world.max.y > wmin.y && world.min.y < wmax.y)
                    return wmax.x - wmin.x;
            }
            return null;
        }

        /// <summary>Adds a solid box collider over a rect of cells (used by gate entities).</summary>
        public static GameObject SolidBox(Transform parent, Rect cells)
        {
            var go = new GameObject("Solid");
            go.transform.SetParent(parent, true);
            go.transform.position = parent.parent.TransformPoint(new Vector3(cells.center.x, cells.center.y, 0.5f));
            go.AddComponent<BoxCollider>().size = new Vector3(cells.width, cells.height, 3f);
            return go;
        }
    }
}
