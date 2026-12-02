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
        public Material rock, rockFront, rockBack, rockDark, moss, plants, cap, stem, crust, deep, reinforced, cracked, water, glyph, altar, save, thorn, dark;
        /// <summary>Grass, light and spores.</summary>
        public Material grass, shaft, mote, fog, drip;
        /// <summary>Third-party models by name.</summary>
        public Dictionary<string, TextAsset> models = new();
    }

    /// <summary>
    /// Builds one room from its <see cref="RoomDef"/>: rock geometry with colliders, back wall, grass, foreground
    /// silhouettes, light, and the gameplay objects of each cell type (see tools/design/salas_grieta.py legend).
    /// Room space: x right, y up, origin at the room's bottom-left; the play plane is z = 0.
    /// </summary>
    public sealed class RoomView : MonoBehaviour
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

        // Rock inside the room, and outside it everywhere except where a door's tunnel continues.
        bool RockAt(int x, int y)
        {
            var g = Grid;
            if (x >= 0 && y >= 0 && x < g.W && y < g.H) return IsRock(g.At(x, y));
            if (x < 0 && y >= 0 && y < g.H) return !char.IsDigit(g.At(0, y));
            if (x >= g.W && y >= 0 && y < g.H) return !char.IsDigit(g.At(g.W - 1, y));
            if (y >= g.H && x >= 0 && x < g.W) return !char.IsDigit(g.At(x, g.H - 1));
            if (y < 0 && x >= 0 && x < g.W) return !char.IsDigit(g.At(x, 0));
            return true;
        }
        static bool IsSolidish(char c) => c == '#' || c == 'c' || c == 'D' || c == 'F' || c == 'k' || c == 'w' || c == 'M';

        /// <summary>Builds the room under this object.</summary>
        public void Build(RoomDef def, RoomKit k, GameState state)
        {
            Def = def; kit = k; Grid = new RoomGrid(def.grid);
            seed = def.id.GetHashCode() & 0x7fff;
            BuildRock();
            BuildBackdrop();
            BuildGrass();
            BuildForeground();
            if (def.light) BuildLight();
            BuildParticles();
            BuildEntities(state);
        }

        // ------------------------------------------------------------------ rock
        Vector3 Corner(int cx, int cy, float z, int layer)
        {
            // Shared corners keep the surface watertight; the noise makes it rock instead of bricks.
            float nx = ProcMesh.Hash(cx, cy, layer, seed) * 0.22f;
            float ny = ProcMesh.Hash(cx, cy, layer + 7, seed) * 0.12f;
            float nz = ProcMesh.Hash(cx, cy, layer + 13, seed) * 0.35f;
            return new Vector3(cx + nx, cy + ny, z + nz);
        }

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
            void Front(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = fverts.Count; fverts.Add(a); fverts.Add(b); fverts.Add(c); fverts.Add(d);
                ftris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            for (int y = -2; y < g.H + 2; y++)
                for (int x = -6; x < g.W + 6; x++)
                {
                    bool solid = RockAt(x, y);
                    if (!solid) continue;
                    bool Air(int ax, int ay) => !RockAt(ax, ay);
                    // front face: the dark frame (its own, nearly flat material)
                    Front(Corner(x, y, ZFront, 0), Corner(x, y + 1, ZFront, 0), Corner(x + 1, y + 1, ZFront, 0), Corner(x + 1, y, ZFront, 0));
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
            Put("RockFront", ProcMesh.Flat(fverts, ftris, "RockFront_" + Def.id), kit.rockFront);

            // Colliders: one box per horizontal run of rock (good enough; rows merge vertically when identical).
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
            // Walls beyond the room edges (outside doors the zone handles exits before anything is hit).
            foreach (var r in runs) AddBox(transform, new Vector2(r.x, r.y), new Vector2(r.xMax, r.yMax));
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

        // ------------------------------------------------------------------ backdrop
        void BuildBackdrop()
        {
            // A rocky back wall: a displaced grid a little behind the play plane, then hazy boulders further back.
            int W = Grid.W + 30, H = Grid.H + 20;
            var v = new List<Vector3>(); var t = new List<int>();
            float x0 = -15f, y0 = -10f;
            for (int j = 0; j <= H; j++)
                for (int i = 0; i <= W; i++)
                {
                    float x = x0 + i, y = y0 + j;
                    float n = ProcMesh.Noise3(new Vector3(x * 0.35f, y * 0.35f, seed), seed) * 1.4f + ProcMesh.Noise3(new Vector3(x * 1.1f, y * 1.1f, 3), seed + 1) * 0.4f;
                    v.Add(new Vector3(x, y, 4.5f + n));
                }
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int a = j * (W + 1) + i, b = a + 1, c = a + W + 1, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            Put("BackWall", ProcMesh.Flat(v, t, "Back_" + Def.id), kit.rockBack, default, false);
            // Hazy columns far behind, floor to ceiling (nothing floats).
            for (int k = 0; k < 6; k++)
            {
                float x = -4f + (Grid.W + 8f) * (k + 0.5f) / 6f + ProcMesh.Hash(k, 1, 0, seed) * 2f;
                float w = 2.5f + 2f * Mathf.Abs(ProcMesh.Hash(k, 2, 0, seed));
                Put("BackColumn", ProcMesh.Rock(seed + k, new Vector3(w, Grid.H + 14f, w), 1, 0.12f, 0f), kit.rockBack,
                    new Vector3(x, Grid.H * 0.5f, 9f + 4f * Mathf.Abs(ProcMesh.Hash(k, 3, 0, seed))), false);
            }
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
                    if (char.IsDigit(Grid.At(x, y + 1))) continue;
                    for (int k = 0; k < 70; k++)
                    {
                        i++;
                        float px = x + Mathf.Abs(ProcMesh.Hash(i, 1, x, seed));
                        float pz = Mathf.Lerp(ZFront + 0.15f, ZBack - 0.1f, Mathf.Abs(ProcMesh.Hash(i, 2, y, seed)));
                        float patch = ProcMesh.Noise3(new Vector3(px * 0.7f, y, pz), 31) * 0.5f + 0.5f;
                        if (patch < 0.25f) continue;
                        roots.Add(new Vector3(px, y + 1.02f, pz));
                        heights.Add((0.08f + 0.24f * patch) * (0.7f + 0.3f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, seed))));
                        flowers.Add(new Color(0, 0, 0, 0));
                    }
                }
            if (roots.Count > 0) Put("Grass", ProcMesh.Grass(roots, heights, flowers, seed), kit.grass, default, false);
        }

        // ------------------------------------------------------------------ foreground silhouettes
        void BuildForeground()
        {
            string[] props = { "mushroom_tanTall", "mushroom_redTall", "plant_flatTall", "mushroom_tanGroup", "plant_flatTall" };
            for (int k = 0; k < 5; k++)
            {
                float x = Grid.W * (k + 0.3f + 0.4f * Mathf.Abs(ProcMesh.Hash(k, 4, 0, seed))) / 5f;
                PutModel(props[(k + seed) % props.Length], new Vector3(x, -0.4f, -5.2f - Mathf.Abs(ProcMesh.Hash(k, 5, 0, seed)) * 1.5f), 2.5f + 2.5f * Mathf.Abs(ProcMesh.Hash(k, 6, 0, seed)), k * 47f);
            }
            for (int k = 0; k < 6; k++)
            {
                float x = Grid.W * (k + 0.5f) / 6f + ProcMesh.Hash(k, 7, 0, seed) * 2f;
                float len = 2.5f + 3f * Mathf.Abs(ProcMesh.Hash(k, 8, 0, seed));
                var vine = Put("VineNear", ProcMesh.Spike(seed + k, len, 0.14f), kit.plants, new Vector3(x, Grid.H + 0.5f, -4.8f), false);
                vine.transform.localRotation = Quaternion.Euler(180f, k * 30f, 0f);
            }
        }

        GameObject PutModel(string name, Vector3 local, float height, float yaw)
        {
            if (!kit.models.TryGetValue(name, out TextAsset asset)) return null;
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            var parts = ObjLoader.Load(asset.text, name);
            Bounds b = parts[0].Mesh.bounds;
            foreach (var p in parts) b.Encapsulate(p.Mesh.bounds);
            foreach (var p in parts)
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var mats = new Material[p.Materials.Count];
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = p.Materials[i] switch { "colorTan" or "colorRed" => kit.cap, "_defaultMat" => kit.stem, _ => kit.plants };
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
            root.transform.localPosition = local;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            root.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, b.size.y));
            return root;
        }

        // ------------------------------------------------------------------ light
        void BuildLight()
        {
            float cx = Grid.W * 0.45f;
            for (int k = 0; k < 3; k++)
            {
                float width = 3.5f + 2.5f * k, len = Grid.H + 4f;
                var m = new Mesh { name = "Ray" };
                m.vertices = new[] { new Vector3(-width / 2, 0, 0), new Vector3(width / 2, 0, 0), new Vector3(-width * 0.9f, -len, 0), new Vector3(width * 0.9f, -len, 0) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                m.bounds = new Bounds(new Vector3(0, -len / 2, 0), new Vector3(width * 2, len, 1));
                var go = Put("LightShaft", m, kit.shaft, new Vector3(cx + k * 1.3f, Grid.H + 1f, 2.2f + k), false);
                go.transform.localRotation = Quaternion.Euler(0, 0, -14f - k * 3f);
            }
        }

        // ------------------------------------------------------------------ particles
        void BuildParticles()
        {
            // Fireflies everywhere (more where there is light), soft fog banks near the floor, drips from the ceiling.
            int n = Def.light ? 120 : 70;
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var c = new List<Vector4>(n * 4); var tri = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var p = new Vector4(Mathf.Abs(ProcMesh.Hash(i, 1, 0, seed)) * Grid.W, 1f + Mathf.Abs(ProcMesh.Hash(i, 2, 0, seed)) * (Grid.H - 2f), ProcMesh.Hash(i, 3, 0, seed) * 2.5f, Mathf.Abs(ProcMesh.Hash(i, 4, 0, seed)));
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; c.Add(p); }
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4;
                tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b + 1; tri[i * 6 + 4] = b + 3; tri[i * 6 + 5] = b + 2;
            }
            var mm = new Mesh { name = "Fireflies" };
            mm.vertices = v; mm.uv = uv; mm.SetUVs(1, c); mm.triangles = tri;
            mm.bounds = new Bounds(new Vector3(Grid.W / 2f, Grid.H / 2f, 0), new Vector3(Grid.W + 10, Grid.H + 10, 10));
            Put("Fireflies", mm, kit.mote, default, false);

            // Fog banks: wide soft blobs drifting slowly along the floor (behind and in front of the play plane).
            var fogHolder = new GameObject("Fog").AddComponent<FogDrift>();
            fogHolder.transform.SetParent(transform, false);
            for (int k = 0; k < 7; k++)
            {
                var m = new Mesh { name = "FogBank" };
                float w = 8f + 6f * Mathf.Abs(ProcMesh.Hash(k, 1, 3, seed)), h = 2.2f + 1.5f * Mathf.Abs(ProcMesh.Hash(k, 2, 3, seed));
                m.vertices = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                var go = Put("FogBank", m, kit.fog, new Vector3(Mathf.Abs(ProcMesh.Hash(k, 3, 3, seed)) * Grid.W, 1.2f + Mathf.Abs(ProcMesh.Hash(k, 4, 3, seed)) * 3f, k % 2 == 0 ? 2.4f : -1.2f), false);
                go.transform.SetParent(fogHolder.transform, true);
            }
            fogHolder.Init(Grid.W);

            // Drips: ceiling cells over a long fall.
            var drips = new GameObject("Drips").AddComponent<Drips>();
            drips.transform.SetParent(transform, false);
            var sources = new List<Vector2>();
            for (int x = 1; x < Grid.W - 1; x++)
                for (int y = Grid.H - 2; y > 4; y--)
                    if (IsRock(Grid.At(x, y + 1)) && !IsRock(Grid.At(x, y)) && !IsRock(Grid.At(x, y - 1)) && !IsRock(Grid.At(x, y - 2)))
                    { if (ProcMesh.Hash(x, y, 5, seed) > 0.55f) sources.Add(new Vector2(x + 0.5f, y + 0.9f)); break; }
            drips.Init(sources, kit.drip, seed);
        }

        // ------------------------------------------------------------------ gameplay objects
        void BuildEntities(GameState state)
        {
            var g = Grid;
            float bestCorrupt = 0f;
            void ConsiderCorruption(Rect r, float extra)
            {
                float rad = Mathf.Max(r.width, r.height) * 0.5f + extra;
                if (rad > bestCorrupt) { bestCorrupt = rad; CorruptCenter = new Vector3(r.center.x, r.center.y, 0.5f); CorruptRadius = rad; }
            }
            foreach (char ch in "cDFkwMKNSXBA")
                foreach (var cells in g.Groups(ch))
                {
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
                        'K' => go.AddComponent<AltarEntity>(),
                        'N' => go.AddComponent<NodeEntity>(),
                        'S' => go.AddComponent<SaveEntity>(),
                        'X' => go.AddComponent<ThornEntity>(),
                        'A' => go.AddComponent<FriendEntity>(),
                        _ => go.AddComponent<BossSpawnEntity>(),
                    };
                    e.Init(this, kit, id, ch, r, state);
                    Entities.Add(e);
                    if (ch == 'c' || ch == 'D' || ch == 'N' || ch == 'X' || ch == 'w') ConsiderCorruption(r, ch == 'N' ? 4f : 2.5f);
                    if (ch == 'B' && !state.Flag(Def.id + ":boss")) ConsiderCorruption(new Rect(r.center.x - 4, 0, 8, g.H), 4f);
                }
            BuildVines(state.Has("LIANAS"));
        }

        /// <summary>Vine strips on the back of 'v' cells: dry and grey until LIANAS, green after.</summary>
        public void BuildVines(bool alive)
        {
            var old = transform.Find("Vines");
            if (old != null) Destroy(old.gameObject);
            var holder = new GameObject("Vines").transform;
            holder.SetParent(transform, false);
            var mat = alive ? kit.plants : kit.cracked;
            foreach (var col in Grid.Groups('v'))
            {
                var r = RoomGrid.Bounds(col);
                for (float x = r.xMin + 0.25f; x < r.xMax; x += 0.5f)
                {
                    var go = new GameObject("Vine");
                    go.transform.SetParent(holder, false);
                    go.transform.localPosition = new Vector3(x, r.yMax, 1.3f);
                    go.transform.localRotation = Quaternion.Euler(180f, x * 40f, 0f);
                    go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(seed + (int)(x * 10), r.height + 0.3f, alive ? 0.13f : 0.08f);
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                }
            }
        }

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
