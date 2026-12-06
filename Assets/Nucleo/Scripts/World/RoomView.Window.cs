using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using Nucleo.World.Enemies;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The lake window (decor "ventana", room L14; design/mapa/salas-repetitivas.md § 3 N4): the chamber's back wall is
    /// dressed stone in courses (the giant people built it), with a window of thick glass in a frame of big cut blocks
    /// (sill, lintel, quoined jambs) split by two stone mullions, iron glazing bars across the panes, a crack starred on
    /// one of them. Through it, the lake: its bed, a rock mass and a crystal cluster, light falling from the surface far
    /// above. The world state picks what swims there (<see cref="LakeWindowRules"/>): the Crystal Serpent passing now and
    /// then at her real size (<see cref="CrystalSerpent.BuildPasser"/>) while she lives; afterwards clearer water and fish
    /// (vida.json species). The water's light plays on the floor and the walls in front of the window (the caustics of
    /// <see cref="BuildUnderwater"/>). Numbers: Resources/ventana-lago.json. All colours are the Lagos biome's.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>Depth of the back wall's face (the frame stands a little in front of it, the glass inside it).</summary>
        const float WinWallZ = 2.35f, WinGlassZ = 2.75f, WinFrameMargin = 1.0f;

        /// <summary>The lake window's opening in room space, or null when the room has none.</summary>
        public Rect? LakeWindowRect
        {
            get
            {
                if (Def?.decor == null || Grid == null) return null;
                foreach (var d in Def.decor)
                {
                    if (d.kind != "ventana") continue;
                    float w = d.w > 0 ? d.w : 12f, h = d.h > 0 ? d.h : 6f;
                    var c = new Vector2(d.x + 0.5f, Grid.H - 1 - d.row + 0.5f);
                    return new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
                }
                return null;
            }
        }

        CrystalSerpent windowSerpent;
        WindowFishView windowFish;

        /// <summary>What the golem may glance at through the window: the Serpent's head while she passes (true) and the
        /// fish (false), in world space.</summary>
        public void WindowInterests(List<(Vector2 at, bool serpent)> into)
        {
            if (windowSerpent != null && windowSerpent.Passes != null && windowSerpent.Passes.Active) into.Add((windowSerpent.Focus, true));
            if (windowFish != null) foreach (var p in windowFish.Positions) into.Add((p, false));
        }

        /// <summary>What the window shows (null without a window).</summary>
        public LakeWindowScene? WindowScene { get; private set; }

        // The water's light through the window: the chamber's air up to the window's top counts as water under a surface
        // just over it, for the caustics only (the shaders' water map; nothing in play reads it), so the light of the lake
        // plays on the floor, the inner walls and the golem.
        float WindowLightSurface(int x, int y)
        {
            var r = LakeWindowRect;
            if (r == null) return NoWater;
            var w = r.Value;
            char c = Grid.At(x, y);
            if (y > w.yMax + 1f || IsSolidish(c) || char.IsDigit(c)) return NoWater;
            return w.yMax + 1.5f;
        }

        Material WinToon(string a, string b, string c, string d)
        {
            var g = ZoneGame.Current;
            var m = g != null ? g.NewToon(a, b, c, d) : new Material(kit.rock);
            m.SetFloat("_CorruptImmune", 1f);
            return m;
        }

        void BuildLakeWindow(GameState state)
        {
            var r = LakeWindowRect;
            if (r == null) return;
            var win = r.Value;
            var cfg = LakeWindowConfig.FromJson(Resources.Load<TextAsset>("ventana-lago")?.text);
            // -nucleoWindowFirstPass s: the Serpent's first pass that many seconds after the room opens (captures)
            if (float.TryParse(ZoneGame.QaArg("-nucleoWindowFirstPass", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var fp) && fp >= 0f)
                cfg.firstPass = fp;
            var scene = LakeWindowRules.SceneFor(cfg, state != null ? state.Flag : null);
            WindowScene = scene;
            bool clean = scene == LakeWindowScene.Fish;
            var root = new GameObject("LakeWindow").transform;
            root.SetParent(transform, false);
            GameObject P(string name, Mesh mesh, Material m, Vector3 at)
            {
                var go = Put(name, mesh, m, at, false);
                go.transform.SetParent(root, true);
                return go;
            }

            // ---- the back wall: courses of dressed stone (three of the biome's rock ramps), dark mortar behind
            var stones = new[] { WinToon("10263a", "1c3c54", "2c566a", "3e7084"), WinToon("121a24", "1f2e3a", "34485a", "5a7684"), WinToon("194458", "1f5466", "27687a", "34808c") };
            var hole = new Rect(win.xMin - WinFrameMargin * 0.6f, win.yMin - WinFrameMargin * 0.6f, win.width + WinFrameMargin * 1.2f, win.height + WinFrameMargin * 1.2f);
            bool WallAt(float x, float y) => !hole.Contains(new Vector2(x, y));
            var wall = P("WindowWall", Masonry(WallAt, -6, -3, Grid.W + 6, Grid.H + 3, WinWallZ, 0.85f, 414, stones.Length), stones[0], default);
            wall.GetComponent<MeshRenderer>().sharedMaterials = stones;
            var mortar = WinToon("060f1c", "091726", "0c2032", "102a3e");
            float mz = WinWallZ + 0.3f, L = -6f, R = Grid.W + 6f, B = -3f, T = Grid.H + 3f;
            void Mortar(float x0, float y0, float x1, float y1) => P("WindowMortar", Quad(x1 - x0, y1 - y0), mortar, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, mz));
            Mortar(L, B, win.xMin, T); Mortar(win.xMax, B, R, T); Mortar(win.xMin, B, win.xMax, win.yMin); Mortar(win.xMin, win.yMax, win.xMax, T);

            // ---- the frame: big cut blocks, none alike (a built window, not a drawn rectangle)
            var frame = WinToon("203c54", "30546c", "4a7484", "70a0a8");
            var dark = WinToon("121a24", "1f2e3a", "34485a", "5a7684");
            float fz = WinWallZ - 0.45f; // the blocks end before 2.6 m (past it the composite snaps to the background palette)
            // the sill: three blocks, the middle one longest, the ends standing out a little
            float[] sill = { 0.26f, 0.48f, 0.26f };
            float sx = win.xMin - 1.1f, sw = win.width + 2.2f;
            for (int i = 0; i < sill.Length; i++)
            {
                float bw = sw * sill[i];
                float bh = 0.7f + 0.12f * H01(i, 1, 141), bd = 1.05f + 0.15f * H01(i, 2, 141);
                var b = P("WindowSill", Box(bw - 0.06f, bh, bd), frame, new Vector3(sx + bw * 0.5f, win.yMin - bh * 0.5f + 0.02f, fz - (i == 1 ? 0.1f : 0f)));
                b.transform.localRotation = Quaternion.Euler(0f, 0f, (H01(i, 3, 141) - 0.5f) * 1.2f);
                sx += bw;
            }
            // the lintel: a long block over the opening between two shorter ones, a little deeper (it carries the wall)
            float[] lin = { 0.22f, 0.56f, 0.22f };
            float lx = win.xMin - 1.3f, lw = win.width + 2.6f;
            for (int i = 0; i < lin.Length; i++)
            {
                float bw = lw * lin[i];
                float bh = i == 1 ? 1.25f : 0.95f + 0.15f * H01(i, 1, 142);
                var b = P("WindowLintel", Box(bw - 0.06f, bh, 1.2f), i == 1 ? frame : dark, new Vector3(lx + bw * 0.5f, win.yMax + bh * 0.5f - 0.02f, fz - 0.05f));
                b.transform.localRotation = Quaternion.Euler(0f, 0f, (H01(i, 3, 142) - 0.5f) * 0.8f);
                lx += bw;
            }
            // the jambs: quoins, long and short blocks in turn up each side
            for (int side = -1; side <= 1; side += 2)
            {
                float y = win.yMin, x = side < 0 ? win.xMin : win.xMax;
                for (int k = 0; y < win.yMax - 0.05f; k++)
                {
                    float bh = Mathf.Min(win.yMax - y, 1.2f + 0.7f * H01(k, side + 2, 143));
                    float bw = (k % 2 == 0 ? 1.25f : 0.85f) + 0.1f * H01(k, side + 5, 143);
                    P("WindowJamb", Box(bw, bh - 0.05f, 1.15f), k % 2 == 0 ? frame : dark, new Vector3(x + side * (bw * 0.5f - 0.05f), y + bh * 0.5f, fz - 0.05f));
                    y += bh;
                }
            }
            // two stone mullions, each with a plinth and a cap block, split the glass into three panes
            var panes = new List<Rect>();
            float mullion = 0.62f, paneW = (win.width - 2f * mullion) / 3f;
            for (int i = 0; i < 3; i++) panes.Add(new Rect(win.xMin + i * (paneW + mullion), win.yMin, paneW, win.height));
            for (int i = 1; i <= 2; i++)
            {
                float x = win.xMin + i * paneW + (i - 0.5f) * mullion;
                P("WindowMullion", Box(mullion, win.height, 0.7f), frame, new Vector3(x, win.center.y, WinGlassZ - 0.55f));
                P("WindowMullionFoot", Box(mullion + 0.3f, 0.45f, 0.9f), dark, new Vector3(x, win.yMin + 0.22f, WinGlassZ - 0.65f));
                P("WindowMullionCap", Box(mullion + 0.36f, 0.5f, 0.9f), dark, new Vector3(x, win.yMax - 0.25f, WinGlassZ - 0.65f));
            }
            // iron glazing bars across each pane, at a different height in each (forged, not ruled)
            var iron = WinToon("110e17", "1c1924", "26232c", "3f3b45");
            for (int i = 0; i < panes.Count; i++)
            {
                var p = panes[i];
                float y = p.yMin + p.height * (0.38f + 0.12f * H01(i, 1, 144));
                var bar = P("WindowBar", Box(p.width + 0.1f, 0.12f, 0.12f), iron, new Vector3(p.center.x, y, WinGlassZ - 0.3f));
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, (H01(i, 2, 144) - 0.5f) * 1.5f);
            }

            // ---- the lake outside
            float bed(float x, float z) => win.yMin - 1.2f + (z - 3f) * 0.32f + 0.5f * ProcMesh.Noise3(new Vector3(x * 0.35f, z * 0.35f, 7f), seed + 7);
            var floorMat = clean ? WinToon("194458", "27687a", "4c9ea2", "7cc4bc") : WinToon("091726", "0c2032", "14364a", "1f5466");
            P("LakeBed", ProcMesh.TerrainTop(bed, win.xMin - 8f, win.xMax + 8f, 3.0f, 14f, 0.9f), floorMat, Vector3.zero);
            // the back of the lake: deep water, darker while the Serpent lives
            var deep = clean ? WinToon("1f5466", "27687a", "34808c", "4c9ea2") : WinToon("040812", "060f1c", "091726", "0c2032");
            P("LakeDeep", Quad(win.width + 30f, win.height + 22f), deep, new Vector3(win.center.x, win.center.y + 2f, 14f));
            // one rock mass on the left with weed at its foot, one crystal cluster on the right: a composed view
            var rockMat = WinToon("10263a", "1c3c54", "2c566a", "3e7084");
            float rx = win.xMin + win.width * 0.16f, rz = 7.5f;
            var mass = P("LakeRock", ProcMesh.SmoothRock(seed + 31, new Vector3(5.5f, 5.2f, 3.6f), 0.3f, 6), rockMat, new Vector3(rx, bed(rx, rz) + 1.2f, rz));
            mass.transform.localRotation = Quaternion.Euler(0f, 23f, -4f);
            P("LakeRockLow", ProcMesh.SmoothRock(seed + 32, new Vector3(2.6f, 1.7f, 2f), 0.35f, 4), rockMat, new Vector3(rx + 3.1f, bed(rx + 3.1f, 6f) + 0.4f, 6f));
            float cx = win.xMax - win.width * 0.2f, cz = 8.5f;
            P("LakeCrystal", ProcMesh.CrystalCluster(seed + 33, 3.4f, 3), M("crystal"), new Vector3(cx, bed(cx, cz) - 0.2f, cz))
                .transform.localRotation = Quaternion.Euler(0f, 40f, 6f);
            var weed = M("algae");
            for (int k = 0; k < 7; k++)
            {
                float x = k < 4 ? rx + 1.6f + k * 0.55f + H01(k, 1, 145) * 0.3f : cx - 2.2f + (k - 4) * 0.6f + H01(k, 1, 145) * 0.3f;
                float z = (k < 4 ? 5.2f : 6.6f) + H01(k, 2, 145) * 0.8f;
                float len = 1.2f + 1.6f * H01(k, 3, 145);
                var s = P("LakeWeed", ProcMesh.Strand(seed + 50 + k, len, 0.09f, 0.35f), weed, new Vector3(x, bed(x, z) - 0.1f, z));
                s.transform.localRotation = Quaternion.Euler(0f, k * 53f, (H01(k, 4, 145) - 0.5f) * 14f);
            }
            // light from the lake's surface far above, at the zone's tilt (clearer once the Serpent is gone)
            float tilt = RayDirection.Tilt(kit.biome?.id);
            for (int k = 0; k < 3; k++)
            {
                var sm = new Material(kit.shaft);
                sm.SetColor("_Color", NucleoPalette.Hex(kit.biome != null && !string.IsNullOrEmpty(kit.biome.rays) ? kit.biome.rays : "c4f2ff").linear);
                sm.SetFloat("_Intensity", (clean ? 0.26f : 0.06f) * (0.7f + 0.6f * H01(k, 1, 146)));
                float x = win.xMin + win.width * (0.2f + 0.3f * k) + (H01(k, 2, 146) - 0.5f) * 1.5f;
                var sh = P("LakeRay", WinShaft(1.2f + 1.4f * H01(k, 3, 146), win.height + 10f), sm, new Vector3(x, win.yMax + 5f, 5.5f + 3f * H01(k, 4, 146)));
                sh.transform.localRotation = Quaternion.Euler(0f, 0f, RayDirection.ShaftAngle(tilt, H01(k, 5, 146)));
            }

            // ---- the glass: thick and tinted (a multiply layer over the whole opening), a dull sheen, one starred crack
            var tint = kit.waterfall != null ? new Material(kit.waterfall) : new Material(kit.shaft);
            tint.SetFloat("_Mote", 12f);
            var glassColor = NucleoPalette.Hex(clean ? "7cc4bc" : "1f5466");
            tint.SetColor("_Color", Color.Lerp(Color.white, glassColor, clean ? 0.22f : 0.55f));
            tint.SetFloat("_Intensity", 1f);
            tint.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.DstColor);
            tint.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            tint.renderQueue = 3005;
            P("WindowGlass", Quad(win.width + 0.1f, win.height + 0.1f), tint, new Vector3(win.center.x, win.center.y, WinGlassZ));
            var sheen = new Material(kit.shaft);
            sheen.SetColor("_Color", NucleoPalette.Hex("d4f8f2").linear); sheen.SetFloat("_Intensity", 0.07f); sheen.SetFloat("_ShaftStill", 1f);
            foreach (var (pane, k) in new[] { (panes[0], 0), (panes[1], 1) })
            {
                var g = P("WindowSheen", WinShaft(0.35f + 0.5f * k, pane.height * 1.1f), sheen, new Vector3(pane.xMin + pane.width * (0.3f + 0.25f * k), pane.yMax, WinGlassZ - 0.05f));
                g.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            }
            var crack = new Material(kit.shaft);
            crack.SetColor("_Color", NucleoPalette.Hex("a4e0d8").linear); crack.SetFloat("_Intensity", 0.35f); crack.SetFloat("_Mote", 2f);
            var cp = panes[2];
            P("WindowCrack", CrackMesh(new Vector2(cp.xMin + cp.width * 0.62f, cp.yMin + cp.height * 0.64f), Mathf.Min(cp.width, cp.height) * 0.42f, seed + 9), crack, new Vector3(0f, 0f, WinGlassZ - 0.06f));

            // ---- what swims there
            var game = ZoneGame.Current;
            if (game == null) return;
            if (!clean)
            {
                var s = new GameObject("WindowSerpent").AddComponent<CrystalSerpent>();
                s.transform.SetParent(root, false);
                s.BuildPasser(game, game.SerpentTuning, kit.models, cfg, win, transform, seed);
                windowSerpent = s;
            }
            else
            {
                var f = new GameObject("WindowFish").AddComponent<WindowFishView>();
                f.transform.SetParent(root, false);
                f.Build(game, cfg, win, transform);
                windowFish = f;
            }
            Debug.Log($"[Window] {Def.id} {scene} window x {win.xMin:F1}-{win.xMax:F1} y {win.yMin:F1}-{win.yMax:F1}");
        }

        // A light shaft quad hanging from its origin (uv.y 0 at the source).
        static Mesh WinShaft(float w, float len)
        {
            var m = new Mesh { name = "WindowShaft" };
            m.vertices = new[] { new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0), new Vector3(-w * 0.8f, -len, 0), new Vector3(w * 0.8f, -len, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        // A star crack in the glass: five jagged arms from a point of impact, thin, each forking once; flat (every uv at
        // the quad's centre, so the light shader draws it as an even line).
        static Mesh CrackMesh(Vector2 at, float reach, int salt)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const float W = 0.05f;
            void Line(Vector2 a, Vector2 b)
            {
                var d = (b - a).normalized; var n = new Vector2(-d.y, d.x) * W * 0.5f;
                int i = v.Count;
                v.Add(a - n); v.Add(a + n); v.Add(b - n); v.Add(b + n);
                t.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            for (int arm = 0; arm < 5; arm++)
            {
                float ang = arm * 72f + (ProcMesh.Hash(arm, 1, salt, 3) * 30f);
                float len = reach * (0.5f + 0.5f * Mathf.Abs(ProcMesh.Hash(arm, 2, salt, 3)));
                var p = at;
                int steps = 4;
                for (int s = 0; s < steps; s++)
                {
                    float a = (ang + ProcMesh.Hash(arm, 10 + s, salt, 3) * 28f) * Mathf.Deg2Rad;
                    var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (len / steps);
                    Line(p, q);
                    if (s == 1)
                    {
                        float fa = a + (ProcMesh.Hash(arm, 20, salt, 3) > 0f ? 0.7f : -0.7f);
                        Line(q, q + new Vector2(Mathf.Cos(fa), Mathf.Sin(fa)) * len * 0.3f);
                    }
                    p = q;
                }
            }
            var m = new Mesh { name = "WindowCrack" };
            m.SetVertices(v);
            var uv = new List<Vector2>(); for (int i = 0; i < v.Count; i++) uv.Add(new Vector2(0.5f, 0.5f));
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>The fish of the clean lake behind the window (<see cref="WindowFish"/>): vida.json swimmers, their own
    /// baked models and swim clips, painted with their species' colours.</summary>
    public sealed class WindowFishView : MonoBehaviour
    {
        LakeWindowConfig cfg;
        Rect window;
        Transform room;
        readonly List<(Transform pose, Transform yaw, BakedPlayer anim, LifeSpecies sp)> fish = new();
        readonly List<Material> owned = new();
        float t;
        readonly List<Vector2> positions = new();

        /// <summary>Where each fish is now (world).</summary>
        public IReadOnlyList<Vector2> Positions => positions;

        /// <summary>Builds the school behind <paramref name="win"/> (room space of <paramref name="roomSpace"/>).</summary>
        public void Build(ZoneGame game, LakeWindowConfig c, Rect win, Transform roomSpace)
        {
            cfg = c; window = win; room = roomSpace;
            var life = game.LifeCfg;
            if (life == null || c.fishSpecies == null || c.fishSpecies.Length == 0) return;
            for (int i = 0; i < c.fishCount; i++)
            {
                var sp = life.Species(c.fishSpecies[i % c.fishSpecies.Length]);
                if (sp == null) continue;
                var model = BakedModel.Get(game.CreatureModel(sp.model));
                if (model == null) { Debug.LogWarning($"[Window] no model '{sp.model}'"); continue; }
                var pose = new GameObject("Fish_" + sp.id).transform; pose.SetParent(transform, false);
                var yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
                var mt = new GameObject("Model").transform; mt.SetParent(yaw, false);
                var rb = model.RestBounds;
                float extent = sp.measure == "x" ? rb.size.x : sp.measure == "y" ? rb.size.y : rb.size.z;
                mt.localScale = Vector3.one * (sp.size / Mathf.Max(0.001f, extent));
                var mf = mt.gameObject.AddComponent<MeshFilter>();
                var mr = mt.gameObject.AddComponent<MeshRenderer>();
                var mats = new Material[model.Materials.Length];
                for (int k = 0; k < mats.Length; k++) mats[k] = Paint(game, sp, model.Materials[k]);
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var anim = new BakedPlayer(model, mf);
                anim.Play(sp.moveClip, true, true, Mathf.Repeat(i * 0.37f, 1f));
                fish.Add((pose, yaw, anim, sp));
            }
            Place(0f);
            Debug.Log($"[Window] {fish.Count} fish behind the glass");
        }

        Material Paint(ZoneGame game, LifeSpecies sp, string source)
        {
            EnemyPaint any = null, own = null;
            foreach (var e in sp.paint) { if (e.material == source) own = e; else if (e.material == "*") any = e; }
            var p = own ?? any ?? new EnemyPaint { shadow = "2a1d17", mid = "3a2921", light = "5a3d2b", high = "7f5738" };
            var m = game.NewToon(p.shadow, p.mid, p.light, p.high);
            m.SetFloat("_CorruptImmune", 1f);
            m.SetColor("_Emission", NucleoPalette.Hex(p.light) * Mathf.Max(p.emission, sp.emission));
            owned.Add(m);
            return m;
        }

        void Place(float dt)
        {
            positions.Clear();
            for (int i = 0; i < fish.Count; i++)
            {
                var (pose, yaw, anim, sp) = fish[i];
                var f = WindowFish.At(cfg, window, i, t);
                pose.position = room != null ? room.TransformPoint(f.Pos) : f.Pos;
                positions.Add(pose.position);
                yaw.localRotation = Quaternion.Euler(0f, f.Facing > 0 ? sp.facingYaw : -sp.facingYaw, 0f);
                if (dt > 0f) anim.Tick(dt);
            }
        }

        void Update() { t += Time.deltaTime; Place(Time.deltaTime); }

        void OnDestroy() { foreach (var m in owned) if (m != null) Destroy(m); }
    }
}
