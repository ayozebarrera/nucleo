using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The non-playable life of a room, built from the zone's biome following the layer contract
    /// (design/arte/capas-de-vida.md): far, mid, ceiling, play edge, near and air. Every slot reads its models,
    /// material, density and size from <see cref="BiomeDef"/>; a density of 0 leaves it empty on purpose.
    /// </summary>
    public sealed partial class RoomView
    {
        BiomeSlot Slot(string id)
        {
            // a room scene can override a slot ("near.plants@borde"): the village's streets and its edge differ
            var s = kit.biome == null ? null : (!string.IsNullOrEmpty(Def.scene) ? kit.biome.Find(id + "@" + Def.scene) : null) ?? kit.biome.Find(id);
            if (s == null) return new BiomeSlot { slot = id, density = 0f };
            if (s.skyOnly && !Def.sky) return new BiomeSlot { slot = id, density = 0f, material = s.material, minH = s.minH, maxH = s.maxH };
            return kit.look != null ? kit.look.Scaled(s, id) : s; // mundo-vivo.md: corrupt / clean stage / alive densities
        }

        Material M(string name) => !string.IsNullOrEmpty(name) && kit.mats.TryGetValue(name, out var m) ? m : kit.rock;

        // Quaternius models have bark/leaf/grass submeshes; anything leafy takes the slot's leaf material.
        // A biome can colour each material group of a model per slot: "<slot material>.<model material>" (the village
        // houses: walls, roof, lit windows), before the generic rule.
        System.Func<string, Material> MapFor(BiomeSlot s) => q =>
        {
            if (kit.mats.TryGetValue(s.material + "." + q, out var own)) return own;
            bool leafy = q.StartsWith("Leaves") || q == "Grass" || q == "Flowers";
            return leafy && !string.IsNullOrEmpty(s.leaves) ? M(s.leaves) : M(s.material);
        };

        float H01(int a, int b, int c) => Mathf.Abs(ProcMesh.Hash(a, b, c, seed));

        string Pick(BiomeSlot s, int i) => s.models.Length == 0 ? null : s.models[Mathf.Abs(i * 7 + seed) % s.models.Length];

        float Size(BiomeSlot s, float r) => Mathf.Lerp(s.minH, s.maxH, r);

        // Walkable surfaces (rock with air above, not a door, not an entity cell) and ceilings (rock with air below).
        List<Vector2Int> floors, ceilings;
        void FindSurfaces()
        {
            floors = new List<Vector2Int>(); ceilings = new List<Vector2Int>();
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                {
                    if (!IsRock(Grid.At(x, y)) || Lid(x, y)) continue;
                    char up = y + 1 < Grid.H ? Grid.At(x, y + 1) : '#';
                    char down = y > 0 ? Grid.At(x, y - 1) : '#';
                    if (y + 1 < Grid.H && !IsSolidish(up) && !char.IsDigit(up)) floors.Add(new Vector2Int(x, y));
                    if (y > 0 && !IsSolidish(down) && !char.IsDigit(down)) ceilings.Add(new Vector2Int(x, y));
                }
        }

        // The lowest walkable surface of a column (where things behind the room stand), or 0.
        float GroundAt(float fx)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(fx), 0, Grid.W - 1);
            for (int y = 0; y < Grid.H - 1; y++) if (IsRock(Grid.At(x, y)) && !IsRock(Grid.At(x, y + 1))) return y + 1f;
            return 0f;
        }

        // ------------------------------------------------------------------ rock faces
        // The room's own front faces: soil band (ground.soil), pebbles in it (ground.stones), roots (ground.roots) and the
        // moss fringe under ceilings (ceil.moss), all colours from the biome's materials (palette ramps).
        void ApplyRockFaceDetail()
        {
            var m = kit.rockFront;
            m.SetFloat("_Detail", 1f);
            void Ramp(string slot, string a, string b, string c)
            {
                var src = M(Slot(slot).material);
                m.SetColor(a, src.GetColor("_ColShadow")); m.SetColor(b, src.GetColor("_ColMid"));
                if (c != null) m.SetColor(c, src.GetColor("_ColLight"));
            }
            var so = Slot("ground.soil");
            Ramp("ground.soil", "_SoilShadow", "_SoilMid", "_SoilLight");
            m.SetVector("_SoilDepth", so.density > 0f ? new Vector4(so.minH, so.maxH, 0, 0) : Vector4.zero);
            Ramp("ground.stones", "_StoneShadow", "_StoneMid", "_StoneLight");
            m.SetFloat("_StoneAmount", Slot("ground.stones").density);
            Ramp("ground.roots", "_RootColor", "_RootLight", null);
            m.SetFloat("_RootAmount", Slot("ground.roots").density);
            var cm = Slot("ceil.moss");
            var moss = M(cm.material);
            m.SetColor("_MossShadow", moss.GetColor("_ColMid")); m.SetColor("_MossMid", moss.GetColor("_ColLight"));
            m.SetFloat("_FringeAmount", cm.density); m.SetFloat("_FringeLength", cm.maxH);
            // moss on the boulder tops (and, above 0.5, on the soil's stones) follows the biome's moss: the forest is mossier
            m.SetFloat("_MossAmount", cm.density * RockMossPerFringe);
            m.SetFloat("_DeepRock", DeepRock);
        }
        const float RockMossPerFringe = 0.55f;
        /// <summary>How much of the boulders' shading survives deep in the rock mass (NucleoToon _DeepRock): dim domes
        /// instead of a flat black fill beside shafts and over halls (salas-flojas).</summary>
        const float DeepRock = 0.38f;

        // ------------------------------------------------------------------ back floor
        // Ground behind the room (back.floor), from the play plane's back edge to the far wall, so that everything in the
        // mid and far layers stands on something: a smoothed copy of the lowest floor that rises gently into hills.
        float[] backBase;
        const float BackZ0 = 1.5f, BackZ1 = 17f, BackX0 = -20f;

        float BackBase(float x)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(x - BackX0), 0, backBase.Length - 1);
            return backBase[i];
        }

        /// <summary>Height of the back floor at room-space (x, z).</summary>
        float BackFloorAt(float x, float z)
        {
            float t = Mathf.InverseLerp(BackZ0, BackZ1, z);
            float hills = (ProcMesh.Noise3(new Vector3(x * 0.12f, z * 0.15f, 3f), seed) * 0.5f + 0.5f) * 2.2f * t;
            return BackBase(x) - 0.6f + t * 1.4f + hills;
        }

        void BuildBackFloor()
        {
            int n = Grid.W - (int)BackX0 * 2 + 1;
            backBase = new float[n];
            var raw = new float[n];
            for (int i = 0; i < n; i++) raw[i] = GroundAt(BackX0 + i) - VistaLowering(BackX0 + i); // the lookout's drop (RoomDecor)
            // lowest of the neighbourhood, then smoothed: steps of the room hide behind its own rock
            for (int i = 0; i < n; i++)
            {
                float lo = raw[i];
                for (int k = -3; k <= 3; k++) lo = Mathf.Min(lo, raw[Mathf.Clamp(i + k, 0, n - 1)]);
                backBase[i] = lo;
            }
            for (int pass = 0; pass < 2; pass++)
                for (int i = 1; i < n - 1; i++) backBase[i] = Mathf.Min(backBase[i], (backBase[i - 1] + backBase[i] + backBase[i + 1]) / 3f);

            var bf = Slot("back.floor");
            if (bf.density <= 0f) return;
            var v = new List<Vector3>(); var t = new List<int>();
            const float step = 1.5f;
            int cols = Mathf.CeilToInt((n - 1) / step) + 1;
            float[] zs = { BackZ0, 2.6f, 4f, 6f, 8.5f, 11.5f, 14.5f, BackZ1 };
            // the first row is a skirt down out of sight so there is never a gap under the room
            for (int j = -1; j < zs.Length; j++)
                for (int i = 0; i < cols; i++)
                {
                    float x = BackX0 + i * step + (j > 0 ? ProcMesh.Hash(i, j, 61, seed) * 0.4f : 0f);
                    if (j < 0) { v.Add(new Vector3(x, BackBase(x) - 8f, BackZ0)); continue; }
                    v.Add(new Vector3(x, BackFloorAt(x, zs[j]) + ProcMesh.Hash(i, j, 62, seed) * 0.25f, zs[j]));
                }
            for (int j = 0; j < zs.Length; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = j * cols + i, b = a + 1, c = a + cols, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            Put("BackFloor", ProcMesh.Flat(v, t, "BackFloor_" + Def.id), M(bf.material), default, false);
        }

        // ------------------------------------------------------------------ depth bands
        // Nothing floats (design/arte/nivel-de-estilo.md rule 4): each background band has its own ground, a low hill
        // running the width of the room at the band's depth, painted with the band's own material. Every tree, rock and
        // bush of the band stands on that hill with its base buried, so trunk and ground share one value and one hue
        // (the haze puts them at the same depth) and read as one silhouette, like the layered grounds of the reference.
        // Band 0 = Medio (mid.*), band 1 = Fondo (far.trees, back.wall).
        static readonly float[] BandZ0 = { 4.0f, 8.8f }, BandZ1 = { 7.6f, 13.2f }, BandAmp = { 1.3f, 2.6f };

        /// <summary>Top of a band's hill at room-space x (where that band's things stand).</summary>
        float BandTop(int band, float x)
        {
            float n = ProcMesh.Noise3(new Vector3(x * (band == 0 ? 0.11f : 0.07f), band * 5.3f, 21f), seed) * 0.5f + 0.5f;
            return BackFloorAt(x, BandZ1[band]) + BandAmp[band] * (0.3f + 0.7f * n) + BandRise(band, x);
        }

        // The band's ground climbing in this room's scene (BiomeDef.rises): smooth bumps, e.g. the village up its slope.
        float BandRise(int band, float x)
        {
            float r = 0f;
            if (kit.biome == null || kit.biome.rises == null || !Def.sky) return r;
            foreach (var u in kit.biome.rises)
                if (u.band == band && (string.IsNullOrEmpty(u.scene) || u.scene == Def.scene))
                { float d = (x - u.x) / Mathf.Max(0.1f, u.width); r += u.height * Mathf.Exp(-d * d * 2f); }
            return r;
        }

        /// <summary>A depth inside the band's hill top (0 = just behind the lip, 1 = the back), kept off both edges.</summary>
        float BandDepth(int band, float r) => Mathf.Lerp(BandZ0[band] + 0.5f, BandZ1[band] - 0.4f, r);

        void BuildBandGround(int band, Material m)
        {
            // a smooth curtain: from out of sight below, up the front, over a rounded lip and back across the top
            float x0 = BackX0, x1 = Grid.W - BackX0, step = 1f;
            int cols = Mathf.CeilToInt((x1 - x0) / step) + 1;
            float z0 = BandZ0[band], z1 = BandZ1[band];
            float[] dz = { 0f, 0f, 0.25f, 0.7f, z1 - z0 };
            float[] dy = { 0f, -0.45f, -0.12f, 0f, 0f };
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j < dz.Length; j++)
                for (int i = 0; i < cols; i++)
                {
                    float x = x0 + i * step, top = BandTop(band, x);
                    float y = j == 0 ? BackBase(x) - 9f : top + dy[j];
                    v.Add(new Vector3(x, y, z0 + dz[j]));
                }
            for (int j = 0; j < dz.Length - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = j * cols + i, b = a + 1, c = a + cols, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = "BandGround" + band + "_" + Def.id };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Put("BandGround" + band, mesh, m, default, false);
        }

        // ------------------------------------------------------------------ far and mid
        /// <summary>Far band columns and spires of this room: x and half width reach (m), so a mid column keeps clear of them.</summary>
        readonly List<Vector2> farColumns = new List<Vector2>();
        /// <summary>Room x clearance (m) between a mid column's and a far column's sides; covers their parallax drift.</summary>
        const float ColumnGap = 1.2f;
        /// <summary>Half width (m) a proc:column of this slot height may take, plinth included (see PutSlot "column").</summary>
        /// <summary>Half width (m) of a far spire or hanging spire against its height (its widest end, see PutSlot).</summary>
        const float SpireReachK = 0.15f;
        static float ColumnReach(float height) => Mathf.Clamp(height * 0.105f, 0.35f, 1.3f) * 1.4f;

        void BuildBackdrop()
        {
            farColumns.Clear();
            FindSurfaces();
            BuildBackFloor();
            // each band's ground, in the band's material (Medio: the back floor's; Fondo: the back wall's)
            if (Slot("back.floor").density > 0f) BuildBandGround(0, M(Slot("back.floor").material));
            if (Slot("back.wall").density > 0f || Slot("far.trees").density > 0f)
                BuildBandGround(1, M(!string.IsNullOrEmpty(Slot("back.wall").material) ? Slot("back.wall").material : Slot("far.trees").material));
            int W = Grid.W + 40, H = Grid.H + 24;
            var v = new List<Vector3>(); var t = new List<int>();
            float x0 = -20f, y0 = -12f;
            for (int j = 0; j <= H; j += 2)
                for (int i = 0; i <= W; i += 2)
                {
                    float x = x0 + i, y = y0 + j;
                    // under the sky the far wall stays behind the moon and stars (z 15): a band of it used to cross the moon
                    float fz = Def.sky ? 17.5f + ProcMesh.Noise3(new Vector3(x * 0.15f, y * 0.15f, seed), seed) * 0.8f
                                       : 16f + ProcMesh.Noise3(new Vector3(x * 0.15f, y * 0.15f, seed), seed) * 3f;
                    v.Add(new Vector3(x, y, fz));
                }
            int cols = W / 2 + 1, rows = H / 2 + 1;
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a0 = j * cols + i, b0 = a0 + 1, c0 = a0 + cols, d0 = c0 + 1;
                    t.AddRange(new[] { a0, c0, b0, b0, c0, d0 });
                }
            // smooth normals: the far wall is a calm field of soft value, not facets
            var far = new Mesh { name = "Far_" + Def.id };
            far.SetVertices(v); far.SetTriangles(t, 0); far.RecalculateNormals(); far.RecalculateBounds();
            // the far wall: the night sky in rooms open to it, else the biome's Lejos band material when it has one (one hue with the haze)
            Put("FarWall", far, Def.sky && kit.sky != null ? kit.sky : kit.mats != null && kit.mats.ContainsKey("farWall") ? kit.mats["farWall"] : kit.rockBack, default, false);
            if (Def.sky && kit.biome != null && kit.biome.sky.Length >= 4 && kit.biome.skySteps.Length >= 4) BuildSkyGradient(x0, y0, x0 + W, y0 + H);
            if (Def.sky && kit.biome != null && kit.biome.stars > 0)
            {
                // stars: tiny still motes high on the far sky
                var stars = MoteMesh(kit.biome.stars, 57, Grid.H * 0.45f, Grid.H * 0.9f);
                var sv = stars.vertices; var sc = new List<Vector4>(); stars.GetUVs(1, sc);
                for (int i = 0; i < sv.Length; i++)
                {
                    int k = i / 4;
                    var p = new Vector3(-12f + (Grid.W + 24f) * H01(k, 1, 58), Grid.H * 0.4f + Grid.H * 0.9f * H01(k, 2, 58), 15f);
                    sv[i] = p; sc[i] = new Vector4(p.x, p.y, p.z, sc[i].w);
                }
                stars.vertices = sv; stars.SetUVs(1, sc);
                stars.bounds = new Bounds(new Vector3(Grid.W / 2f, Grid.H, 15f), new Vector3(Grid.W + 40f, Grid.H * 3f, 4f));
                Put("Stars", stars, kit.drip, default, false);
            }

            // far.opening: a soft glow deep behind, slightly above the middle.
            if (Slot("far.opening").density > 0f)
            {
                float gw = Mathf.Max(13f, Grid.W * 0.42f), gh = Mathf.Max(12f, Grid.H * 0.8f);
                if (Def.sky) { gw = 11f; gh = 11f; }
                openingX = Grid.W * (0.35f + 0.3f * H01(1, 2, 3)); openingW = gw;
                float oy = Def.sky ? Grid.H * 0.92f : Grid.H * (kit.biome != null ? kit.biome.openingHeight : 0.55f); // in the open the glow is the moon, high in the sky; in a cave BiomeDef.openingHeight
                // under the sky the opening is the moon: a full disc and a soft round halo (PrologueSets.MoonMaterial)
                if (Def.sky) Put("Moon", Quad(gw, gw), MoonMaterial(), new Vector3(openingX, oy, 15f), false);
                else Put("Opening", Quad(gw, gh), kit.opening, new Vector3(openingX, oy, 15f), false);
                // the haze brightens toward the opening and background silhouettes catch a rim from it (NucleoCommon)
                var wp = transform.TransformPoint(new Vector3(openingX, oy, 15f));
                Shader.SetGlobalVector("_NucleoOpening", new Vector4(wp.x, wp.y, Mathf.Max(gw, gh) * 0.5f, 1f));
            }
            else { openingX = -100f; openingW = 0f; Shader.SetGlobalVector("_NucleoOpening", Vector4.zero); }

            // back.wall: tall mossy rock masses between the far wall and the mid layer, framing the opening
            var bw = Slot("back.wall");
            int nw = Mathf.RoundToInt(bw.density * Mathf.Max(2, Grid.W / 8));
            for (int k = 0; k < nw; k++)
            {
                float x = -4f + (Grid.W + 8f) * (k + 0.15f + 0.7f * H01(k, 1, 70)) / Mathf.Max(1, nw);
                // keep the opening clear: the masses frame it from the sides
                if (Mathf.Abs(x - openingX) < openingW * 0.45f) x = openingX + Mathf.Sign(x - openingX + 0.01f) * openingW * 0.5f;
                if (InVista(x)) continue; // the lookout's view stays open
                if (BeforeHeart(x)) continue; // N3: the giant's heart stays in view (RoomDressing.Heart.cs)
                float z = BandDepth(1, H01(k, 2, 70));
                float h = Size(bw, H01(k, 3, 70)), w = h * (1.1f + 0.6f * H01(k, 4, 70));
                // a few big chiseled planes over a smooth body: reads as rock (not a balloon) without the mosaic of
                // small facets that the old faceted masses made behind the play plane
                var rock = ProcMesh.SmoothRock(seed + k * 13, new Vector3(w, h, w * 0.7f), 0.3f, 6);
                Put("BackWall", rock, M(bw.material), new Vector3(x, BandTop(1, x) + h * 0.15f, z), false);
            }

            var shaft = Slot("back.shaft");
            if (shaft.density > 0f) BuildShaftWalls(shaft);
            if (kit.biome != null && kit.biome.waterLook != null && kit.biome.waterLook.isletFoot) BuildIsletFeet();

            var forge = Slot("mid.forge");
            if (forge.density > 0f) BuildForge(forge); // F3's kilns, anvils and crucibles, their fire and smoke (RoomView.Forge.cs)

            // far.trees: silhouettes in the haze. Auditoría 2026-12-05 row 14: evenly spread, all from a short list of
            // round crowns, they piled into flat blobs. Now they stand in clumps with clear haze between
            // (Variety.Pendants), each clump a tall one and a smaller one, and no two neighbours share a silhouette.
            var ft = Slot("far.trees");
            bool farTrees = IsTreeSlot(ft);
            var farSpots = farTrees ? Variety.Pendants(-2f, Grid.W + 2f, ft.density, FarTreeStyle, seed * 11 + 9)
                                    : EvenSpots(Mathf.RoundToInt(ft.density * Mathf.Max(3, Grid.W / 7)), k => Grid.W * (k + 0.5f) / Mathf.Max(1, Mathf.RoundToInt(ft.density * Mathf.Max(3, Grid.W / 7))) + ProcMesh.Hash(k, 1, 9, seed) * 2.5f, 9);
            var farKinds = TreeKinds(ft, farSpots.Count, false, seed * 11 + 10);
            for (int k = 0; k < farSpots.Count; k++)
            {
                var p = farSpots[k];
                float x = p.X;
                if (InVista(x) || !InSpan(ft, x) || NearLandmark(x)) continue;
                float z = BandDepth(1, H01(k, 2, 9));
                float baseY = BandTop(1, x) - 0.6f, h = Size(ft, farTrees ? Mathf.Clamp01(TreeSizeFloor + (1f - TreeSizeFloor) * p.Scale + 0.1f * (H01(k, 3, 9) - 0.5f)) : p.Scale);
                var (th, crown) = TallInTallRoom(h, baseY, 0.95f, p.Lead && !ft.keepHeight);
                string fm = farKinds[k] ?? Pick(ft, k);
                if (fm == "proc:column") farColumns.Add(new Vector2(x, ColumnReach(th)));
                else if (fm == "proc:hang" || fm == "proc:spire") farColumns.Add(new Vector2(x, th * SpireReachK));
                PutSlot(ft, fm, new Vector3(x, baseY, z), th, k * 61f, k * 31 + 900, crown);
            }

            // mid.hero (optional slot; the Grieta and the Bosque): one big old tree per room, the hero mass of the middle
            // ground, standing at the edge of the opening's glow so it frames the light instead of covering it
            var hs = Slot("mid.hero");
            var treeXs = new List<Vector2>();
            float heroX = -1000f;
            if (hs.density > 0f && hs.models.Length > 0)
            {
                float side = H01(1, 1, 171) < 0.5f ? -1f : 1f;
                float x = openingW > 0f ? openingX + side * openingW * HeroBesideOpening : Grid.W * (0.25f + 0.5f * H01(1, 2, 171));
                if (x < 4f || x > Grid.W - 4f) x = openingW > 0f ? openingX - side * openingW * HeroBesideOpening : Grid.W * 0.5f;
                x = Mathf.Clamp(x, 4f, Grid.W - 4f);
                if (!InVista(x) && !BeforeHeart(x) && InSpan(hs, x))
                {
                    float z = BandDepth(0, HeroDepth), baseY = BandTop(0, x) - 0.6f;
                    float th = Size(hs, H01(1, 3, 171)), crown = 0f; // never stretched: its crown stays in view
                    var hero = PutSlot(hs, hs.models[0], new Vector3(x, baseY, z), th, 0f, 977, crown);
                    if (hero != null) hero.name = "HeroTree"; // -nucleoHideParts HeroTree finds it in a capture
                    Debug.Log($"[Room] {Def.id} hero tree at x {x:0.0}, {th:0.0} m");
                    heroX = x;
                    treeXs.Add(new Vector2(x, z));
                }
            }

            // mid.trees: closer, with real colour, standing on the lowest ground of their column; in clumps too, never
            // the same silhouette twice running, and kept off the hero
            var mt = Slot("mid.trees");
            bool midTrees = IsTreeSlot(mt);
            int midN = Mathf.RoundToInt(mt.density * Mathf.Max(2, Grid.W / 11));
            var midSpots = midTrees ? Variety.Pendants(-1f, Grid.W + 1f, mt.density, MidTreeStyle, seed * 11 + 11)
                                    : EvenSpots(midN, k => Grid.W * (k + 0.3f + 0.4f * H01(k, 1, 11)) / Mathf.Max(1, midN), 11, 1);
            var midKinds = TreeKinds(mt, midSpots.Count, true, seed * 11 + 12);
            for (int k = 0; k < midSpots.Count; k++)
            {
                var p = midSpots[k];
                float x = p.X;
                if (InVista(x) || !InSpan(mt, x) || Mathf.Abs(x - heroX) < HeroClear) continue;
                float z = BandDepth(0, 0.15f + 0.6f * H01(k, 2, 11));
                // trunk base buried in the band's own hill, never standing on air
                float baseY = BandTop(0, x) - 0.6f;
                var (th, crown) = TallInTallRoom(Size(mt, midTrees ? Mathf.Clamp01(TreeSizeFloor + (1f - TreeSizeFloor) * p.Scale + 0.1f * (H01(k, 3, 11) - 0.5f)) : p.Scale), baseY, 0.88f, p.Lead && !mt.keepHeight);
                string mm = midKinds[k] ?? Pick(mt, k + 3);
                // a column never stands just in front of a far one: their outlines merged into one column with a step
                // in its side (F5, salas-flojas-4); it moves aside along the floor instead
                if (mm == "proc:column")
                    foreach (var fc in farColumns)
                    {
                        float need = fc.y + ColumnReach(th) + ColumnGap;
                        if (Mathf.Abs(x - fc.x) < need) { x = fc.x + (x >= fc.x ? need : -need); baseY = BandTop(0, x) - 0.6f; }
                    }
                PutSlot(mt, mm, new Vector3(x, baseY, z), th, k * 83f, k * 37 + 400, crown);
                // a drowned trunk may carry glowing algae (mid.algae, Aguas muertas)
                if (!string.IsNullOrEmpty(mm) && !mm.StartsWith("proc:")) TrunkAlgae(new Vector3(x, baseY, z), th, z, k + 900, null);
                treeXs.Add(new Vector2(x, z));
            }

            // mid.bushes: undergrowth masses on the back floor, around tree bases and scattered between
            var mbu = Slot("mid.bushes");
            // fewer, larger masses: a crowd of small clumps read as noise behind the play plane
            int n = Mathf.RoundToInt(mbu.density * Mathf.Max(3, Grid.W / 6));
            for (int k = 0; k < n; k++)
            {
                float x, z;
                if (k < treeXs.Count * 2) { var tr = treeXs[k / 2]; x = tr.x + (k % 2 == 0 ? -1f : 1f) * (0.6f + 1.2f * H01(k, 1, 14)); z = Mathf.Max(BandDepth(0, 0f), tr.y - 0.4f); }
                else { x = -3f + (Grid.W + 6f) * H01(k, 2, 14); z = BandDepth(0, H01(k, 3, 14)); }
                if (!InSpan(mbu, x)) continue;
                string bm = Pick(mbu, k); float bh = Size(mbu, H01(k, 4, 14));
                // a wide model (the Lagos' big grass clumps) reaches metres toward the play plane from its centre: pushed
                // back so its front stays in the mid band, out of the play plane's rim of light (lone white peaks in L1
                // and L12, salas-flojas-5)
                if (!bm.StartsWith("proc:")) z = Mathf.Max(z, MidBushFront + ModelHalfExtents(bm, bh, MidBushYaw(mbu, k * 37f, k * 41 + 200)).y);
                PutSlot(mbu, bm, new Vector3(x, BandTop(0, x) - 0.3f, z), bh, k * 37f, k * 41 + 200);
            }

            // mid.boulders: big mossy rocks behind the play plane.
            var mb = Slot("mid.boulders");
            n = Mathf.RoundToInt(mb.density * Mathf.Max(2, Grid.W / 9));
            for (int k = 0; k < n; k++)
            {
                float x = Grid.W * (k + H01(k, 1, 12)) / Mathf.Max(1, n);
                float z = BandDepth(0, H01(k, 2, 12)), h = Size(mb, H01(k, 3, 12));
                if (!InSpan(mb, x) || BeforeHeart(x)) continue;
                string model = Pick(mb, k);
                if (model == "lantern")
                {
                    // a street lantern stands on the back floor in front of the houses' band (never behind a house)
                    z = LampZ;
                    var foot = new Vector3(x, BackFloorAt(x, z) - 0.1f, z);
                    var lamp = PutSlot(mb, model, foot, h, k * 47f, k * 43 + 600);
                    StreetLamp(foot, h, k, lamp);
                    continue;
                }
                PutSlot(mb, model, new Vector3(x, BandTop(0, x) - h * 0.3f, z), h, k * 47f, k * 43 + 600);
            }

            // mid.falls: thin threads of water from cracks in the ceiling, down behind the room.
            var mf = Slot("mid.falls");
            // a density of 2 or more is a room scene asking for its falls (B13's spring): never left out by the roll
            n = Mathf.RoundToInt(mf.density * Mathf.Max(1, Grid.W / 20) * (mf.density >= 2f || H01(4, 4, 13) > 0.3f ? 1 : 0));
            // a scene's own falls are the room's feature, not a hint in the haze: at the biome's faint glow they fell
            // under the palette's first step and never showed (B13), so they shine brighter and a little wider
            bool sceneFalls = mf.density >= 2f;
            var fallMat = kit.waterfall;
            if (sceneFalls && n > 0) { fallMat = new Material(kit.waterfall); fallMat.SetFloat("_Intensity", SceneFallIntensity); }
            for (int k = 0; k < n; k++)
            {
                float x = Grid.W * (k + 0.25f + 0.5f * H01(k, 1, 13)) / Mathf.Max(1, n);
                // a scene's falls run just in front of the mid band (inside B13's dome the ribs' crowns hid them)
                float fz = sceneFalls ? BandZ0[0] - 0.4f : BandDepth(0, H01(k, 3, 13));
                float top = Grid.H + 1f, bottom = BandTop(0, x) - 0.3f;
                var m = new Mesh { name = "Fall" };
                float w = (0.35f + 0.3f * H01(k, 2, 13)) * (sceneFalls ? SceneFallWidth * Mathf.Max(1f, mf.minH) : 1f), len = top - bottom; // minH: a scene's stream width factor (F3's molten metal pours, not threads)
                // A ribbon, not a ruler: it leaves the crack narrow, widens as it falls and drifts sideways on the way.
                int segs = Mathf.Max(2, Mathf.CeilToInt(len / FallSegment));
                var fv = new Vector3[(segs + 1) * 2]; var fu = new Vector2[fv.Length]; var fi = new int[segs * 6];
                for (int i = 0; i <= segs; i++)
                {
                    float ft01 = i / (float)segs, d = len * ft01;
                    float half = w * 0.5f * (Mathf.Lerp(FallTopWidth, 1f, ft01) + FallWidthWobble * ProcMesh.Hash(k, i, 14, seed));
                    float cx = ProcMesh.StrandOffset(seed + 500 + k, d, FallSway).x;
                    fv[i * 2] = new Vector3(cx - half, -d, 0); fv[i * 2 + 1] = new Vector3(cx + half, -d, 0);
                    fu[i * 2] = new Vector2(0, 0.9f * ft01); fu[i * 2 + 1] = new Vector2(1, 0.9f * ft01);
                    if (i == segs) break;
                    int a = i * 2, o = i * 6;
                    fi[o] = a; fi[o + 1] = a + 1; fi[o + 2] = a + 2; fi[o + 3] = a + 1; fi[o + 4] = a + 3; fi[o + 5] = a + 2;
                }
                m.vertices = fv; m.uv = fu; m.triangles = fi;
                m.bounds = new Bounds(new Vector3(0, -len / 2, 0), new Vector3(w + 2f * FallSway, len, 1));
                Put("Fall", m, fallMat, new Vector3(x, top, fz), false);
                if (sceneFalls && HasFallGlow)
                {
                    // the pour lights the hall from its own shape (luces-emisor): the stream's ribbon grown sideways in flat
                    // steps behind it, and where it lands a crusted pool of molten metal with its light on the ground
                    float endX = x + ProcMesh.StrandOffset(seed + 500 + k, len, FallSway).x;
                    var left = new List<Vector2>(); var right = new List<Vector2>();
                    for (int i = 0; i <= segs; i++) { left.Add(fv[i * 2]); right.Add(fv[i * 2 + 1]); }
                    var pdef = EmitterLight.Def("pour");
                    var at = new Vector3(x, top, fz + 0.3f);
                    Put("FallGlow", EmitterLight.Strip(left, right, pdef, EmitterLight.Rhythm(at, pdef)), EmitterMat("pour", kit.biome.fallGlow, kit.biome.fallGlowK), at, false);
                    Molten("FallMelt", new Vector3(endX, bottom + 0.3f, fz - 0.3f), FallPoolHalfW);
                    GroundLight("FallPool", new Vector3(endX, bottom + 0.3f, fz - 0.35f), "pour", kit.biome.fallGlow, kit.biome.fallGlowK, FallPoolHalfW);
                }
            }
            BuildMist(); // air.mist: layered mist between the planes (Aguas muertas, RoomDressing.Drowned.cs)
            BuildJellies(); // mid.jellies: glowing drifters in the mid band (Aguas muertas)
            BuildHeart(); // far.heart, back.veins, air.underglow: the giant's heart (N3) and its veins (RoomDressing.Heart.cs)
        }

        /// <summary>far.trees and mid.trees clumps (cells at density 1): short and long gaps, one smaller tree beside a
        /// clump's lead at most, how far from it; the smallest share of the slot's size range a tree takes.</summary>
        static readonly Variety.PendantStyle FarTreeStyle = new() { GapShort = 4.5f, GapLong = 10f, SatMax = 1, SatReach = 2.6f, HeroEvery = 1000f };
        static readonly Variety.PendantStyle MidTreeStyle = new() { GapShort = 6f, GapLong = 13f, SatMax = 1, SatReach = 3f, HeroEvery = 1000f };
        const float TreeSizeFloor = 0.3f;
        /// <summary>mid.hero: how far from the opening's centre it stands (share of the opening's width), its depth in
        /// the mid band (0 front, 1 back) and the cells around it kept free of other mid trees.</summary>
        const float HeroBesideOpening = 0.45f, HeroDepth = 0.6f, HeroClear = 6f;
        /// <summary>The soft procedural tree kinds a slot may list (the rest are models or other shapes).</summary>
        static readonly string[] BaseTreeKinds = { "round", "tall", "lean" };

        /// <summary>
        /// The silhouette of each of <paramref name="count"/> trees of a slot that lists soft procedural trees: its own
        /// kinds plus the wild ones (ProcMesh.Trees.cs; "fallen" only in the far band, where the haze keeps it calm; "ancient" is the hero's), in an
        /// order where every kind comes round before one repeats and two neighbours never match. Null entries: the
        /// slot lists no procedural tree, its own pick stands.
        /// </summary>
        string[] TreeKinds(BiomeSlot s, int count, bool mid, int salt)
        {
            var result = new string[count];
            if (!IsTreeSlot(s)) return result;
            var pool = new List<string>();
            foreach (var m in s.models) if (!pool.Contains(m.Substring(5))) pool.Add(m.Substring(5));
            pool.AddRange(mid ? new[] { "tiers", "broken", "fork", "sparse" } : new[] { "tiers", "broken", "fork", "sparse", "fallen" });
            var seq = Variety.Sequence(count, pool.Count, salt);
            for (int i = 0; i < count; i++) result[i] = "proc:" + pool[seq[i]];
            return result;
        }

        /// <summary>A slot whose every model is a soft procedural tree (proc:round, tall, lean): its trees are composed in
        /// clumps and varied. Any other slot (houses, columns, halls, crystals, models) keeps its even spread.</summary>
        static bool IsTreeSlot(BiomeSlot s)
        {
            if (s.models == null || s.models.Length == 0) return false;
            foreach (var m in s.models)
                if (m == null || !m.StartsWith("proc:") || System.Array.IndexOf(BaseTreeKinds, m.Substring(5)) < 0) return false;
            return true;
        }

        /// <summary>The even spread every background slot had before (n places at <paramref name="xAt"/>), as spots: the
        /// size share is the old roll H01(k, 3, salt) and every other one may take a long trunk (parity 0 or 1).</summary>
        List<Variety.Pendant> EvenSpots(int n, System.Func<int, float> xAt, int salt, int parity = 0)
        {
            var list = new List<Variety.Pendant>(Mathf.Max(0, n));
            for (int k = 0; k < n; k++) list.Add(new Variety.Pendant { X = xAt(k), Scale = H01(k, 3, salt), Lead = k % 2 == parity });
            return list;
        }

        /// <summary>mid.falls ribbon: length of a segment (m), width at the crack as a factor of the full width, width
        /// wobble per segment (same factor) and sideways drift (m) of the thread on its way down.</summary>
        const float FallSegment = 0.75f, FallTopWidth = 0.35f, FallWidthWobble = 0.12f, FallSway = 0.3f;

        /// <summary>back.shaft (optional slot; the Pozo, salas-flojas-4): the walls of a deep shaft seen behind the play
        /// plane, from below the room to above it. The well used to show only the far wall through its whole height: one
        /// field of toon bands, read as dark polygons floating in the shaft and black sides. Now rock masses jut out of
        /// both sides at a few depths, leaving the middle open, with a hazier second wall further back, and some carry a
        /// cluster of the heart's glowing crystal (the slot's leaves) catching the red light that rises from below.</summary>
        void BuildShaftWalls(BiomeSlot sh)
        {
            float step = ShaftStep / sh.density;
            var glow = M(string.IsNullOrEmpty(sh.leaves) ? sh.material : sh.leaves);
            var deep = kit.mats != null && kit.mats.ContainsKey("farWall") ? kit.mats["farWall"] : kit.rockBack;
            int rows = Mathf.CeilToInt((Grid.H + 8f) / step);
            for (int r = 0; r < rows; r++)
                for (int side = 0; side < 2; side++)
                {
                    int k = r * 2 + side;
                    float y = -4f + r * step + step * 0.5f * H01(k, 1, 160);
                    float h = Size(sh, H01(k, 2, 160)), w = h * (1.2f + 0.5f * H01(k, 3, 160));
                    float reach = ShaftReach * (0.6f + 0.6f * H01(k, 4, 160)); // how far the mass juts out into the shaft
                    float x = side == 0 ? reach - w * 0.5f : Grid.W - reach + w * 0.5f;
                    float z = Mathf.Lerp(ShaftZ0, ShaftZ1, H01(k, 5, 160));
                    Put("ShaftWall", ProcMesh.SmoothRock(seed + k * 17 + 3, new Vector3(w, h, w * 0.7f), 0.3f, 6), M(sh.material), new Vector3(x, y, z), false);
                    if (H01(k, 6, 160) < ShaftGlowShare)
                        ShaftPiece(sh, k, x, y, z, w, h, side == 0 ? 1f : -1f, glow); // RoomDressing.Shaft.cs
                }
            // the second wall, further back: two masses a row at the sides and now and then one across the middle
            float deepStep = step * 1.5f;
            int deepRows = Mathf.CeilToInt((Grid.H + 8f) / deepStep);
            for (int r = 0; r < deepRows; r++)
                for (int c = 0; c < 3; c++)
                {
                    int k = 500 + r * 3 + c;
                    if (c == 1 && H01(k, 9, 161) > ShaftDeepMiddle) continue;
                    float h = Size(sh, H01(k, 2, 161)) * 1.4f, w = h * (1.3f + 0.5f * H01(k, 3, 161));
                    float x = c == 0 ? -1f + 2f * H01(k, 1, 161) : c == 2 ? Grid.W + 1f - 2f * H01(k, 1, 161) : Grid.W * (0.35f + 0.3f * H01(k, 1, 161));
                    float y = -4f + r * deepStep + deepStep * 0.6f * H01(k, 4, 161);
                    Put("ShaftDeep", ProcMesh.SmoothRock(seed + k * 19, new Vector3(w, h, w * 0.6f), 0.3f, 6), deep,
                        new Vector3(x, y, ShaftDeepZ + 2.5f * H01(k, 5, 161)), false);
                }
            // a shaft whose pieces include arches (the Ruinas' cistern, R5, salas-flojas-7) gets its middle composed: tiers
            // of the stone people's arches on ledges up the back of the shaft, so the eye finds a built place instead of
            // an empty dark centre
            if (System.Array.IndexOf(sh.models, "proc:arch") >= 0)
            {
                int t = 0;
                for (float y = 1f + 3f * H01(1, 1, 163); y < Grid.H + 2f; y += ShaftArchStep * (0.85f + 0.3f * H01(t, 2, 163)), t++)
                {
                    float x = Grid.W * 0.5f + (H01(t, 3, 163) - 0.5f) * 5f, z = ShaftDeepZ - 2.5f + 1.2f * H01(t, 4, 163);
                    float ah = ShaftArchH * (0.8f + 0.4f * H01(t, 5, 163));
                    Put("ShaftLedge", ProcMesh.SmoothRock(seed + t * 23 + 900, new Vector3(ah * 1.25f, 2.4f, 3f), 0.3f, 6), deep,
                        new Vector3(x, y - 0.9f, z + 0.4f), false);
                    PutSlot(sh, "proc:arch", new Vector3(x, y, z), ah, 0f, t * 17 + 900);
                }
            }
        }

        /// <summary>back.shaft: rows of wall masses (m apart at density 1), how far a mass juts into the shaft from its
        /// side (m), its depth range, the share of masses with crystals and their size against the mass, the second
        /// wall's depth and the chance of a mass across its middle.</summary>
        /// <summary>back.shaft with arches: height between tiers of the middle's arches (m) and an arch's height (m).</summary>
        const float ShaftArchStep = 11f, ShaftArchH = 6.5f;
        const float ShaftStep = 3.4f, ShaftReach = 3.2f, ShaftZ0 = 2.8f, ShaftZ1 = 5.5f, ShaftGlowShare = 0.4f,
            ShaftCrystalShare = 0.38f, ShaftDeepZ = 10.5f, ShaftDeepMiddle = 0.45f;

        /// <summary>Molten falls' light (BiomeDef.fallGlow): half-width (m) of the molten pool where a pour lands. The glow's
        /// steps and strength: luz-zonas.json "pour".</summary>
        const float FallPoolHalfW = 1.3f;
        bool HasFallGlow => kit.biome != null && !string.IsNullOrEmpty(kit.biome.fallGlow) && kit.biome.fallGlowK > 0f;

        /// <summary>A room scene's own falls (mid.falls density 2 or more): glow intensity and width factor.</summary>
        const float SceneFallIntensity = 0.6f, SceneFallWidth = 1.4f;

        float openingX = -100f, openingW;

        const float LampZ = 3.3f;

        /// <summary>The nearest a mid.bushes model's front may come (m behind the play plane): past every zone's rim depth.</summary>
        const float MidBushFront = 4.3f;
        /// <summary>The turn <see cref="PutSlot"/> gives a model of slot <paramref name="s"/> (its own jitter when set).</summary>
        float MidBushYaw(BiomeSlot s, float yaw, int k) => s.yawJitter >= 0f ? (H01(k, 7, 79) - 0.5f) * 2f * s.yawJitter : yaw;

        bool InSpan(BiomeSlot s, float x) => x >= s.xFrom * Grid.W - 3f && x <= s.xTo * Grid.W + 3f;

        // In rooms taller than the slot's trees, every other tree grows a long trunk so its crown (kept at the slot's
        // size) fills the upper half up into the ceiling, like the reference's canopy, instead of leaving it empty.
        (float height, float crown) TallInTallRoom(float h, float baseY, float topK, bool pick)
        {
            float reach = Grid.H * topK - baseY;
            return pick && reach > h * 1.3f ? (reach, h) : (h, 0f);
        }

        // A flat disc facing the camera (the moon).
        static Mesh Disc(float r, int n)
        {
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); }
            for (int i = 1; i <= n; i++) t.AddRange(new[] { 0, i + 1, i });
            var m = new Mesh { name = "Disc" }; m.SetVertices(v); m.SetTriangles(t, 0);
            m.normals = v.ConvertAll(_ => Vector3.back).ToArray(); m.RecalculateBounds();
            return m;
        }

        static Mesh Quad(float w, float h)
        {
            var m = new Mesh { name = "Quad" };
            m.vertices = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            return m;
        }

        // ------------------------------------------------------------------ ceiling
        /// <summary>Straight runs of ceiling (contiguous ceiling cells on one row): row, first cell, one past the last.</summary>
        List<(int y, int x0, int x1)> CeilingRuns()
        {
            var set = new HashSet<Vector2Int>(ceilings);
            var runs = new List<(int, int, int)>();
            foreach (var c in ceilings)
            {
                if (set.Contains(new Vector2Int(c.x - 1, c.y))) continue; // not the start of its run
                int x1 = c.x + 1;
                while (set.Contains(new Vector2Int(x1, c.y))) x1++;
                runs.Add((c.y, c.x, x1));
            }
            return runs;
        }

        /// <summary>Longest a stalactite may hang, as a share of the free height under its ceiling.</summary>
        const float StalactiteClearShare = 0.4f;

        void BuildCeiling()
        {
            var st = Slot("ceil.stalactites");
            var gr = Slot("ceil.grass");
            var li = Slot("ceil.lianas");
            bool soft = kit.biome != null && kit.biome.softStalactites;
            // Auditoría 2026-12-05 row 13 ("peine de colgantes"): stalactites and hanging grass rolled once per ceiling
            // cell, so they hung the same size at near-regular steps along a straight slab. Now each straight run of
            // ceiling is composed (Variety.Pendants): groups of one lead and a few small ones, bare rock between, gaps
            // that change, one hero (the longest) per screen at most.
            foreach (var (y, x0, x1) in CeilingRuns())
            {
                if (y < 2) continue;
                int rs = seed * 5 + y * 131 + x0 * 17;
                foreach (var p in Variety.Pendants(x0, x1, st.density, Variety.PendantStyle.Spikes, rs))
                {
                    int x = Mathf.Clamp(Mathf.FloorToInt(p.X), x0, x1 - 1);
                    float clear = y - GroundBelow(x, y);
                    float len = Mathf.Min(Size(st, p.Scale), Mathf.Max(0.35f, clear * StalactiteClearShare));
                    // a biome may ask for round tapering stalactites (BiomeDef.softStalactites): the faceted spikes read
                    // as rectangular bars hanging from the roof in the Aguas (M4, salas-flojas-6)
                    int sd = seed + Mathf.RoundToInt(p.X * 31f) + y;
                    float z = p.Lead ? (H01(x, y, 36) - 0.5f) * 0.8f : (H01(x * 3 + 1, y, 36) - 0.3f) * 1.6f;
                    var go = Put("Stalactite", soft ? ProcMesh.Spire(sd, len * 1.15f, (0.16f + 0.08f * len))
                            : ProcMesh.Spike(sd, len, 0.18f + 0.1f * len), M(st.material),
                        new Vector3(p.X, y + (soft ? 0.25f : 0.1f) + UndersideLift(p.X, y), z), true);
                    go.transform.localRotation = Quaternion.Euler(180f, p.X * 40f, (H01(x, y, 37) - 0.5f) * (p.Lead ? 6f : 18f));
                }
                // hanging grass (and the root fringes of the Grieta's ceilings): tufts in clumps, the lead longest
                foreach (var p in Variety.Pendants(x0, x1, gr.density, Variety.PendantStyle.Tufts, rs + 7))
                {
                    int x = Mathf.Clamp(Mathf.FloorToInt(p.X), x0, x1 - 1);
                    bool front = p.Lead ? H01(x, y, 33) < 0.45f : H01(x, y, 33) < 0.3f;
                    var g = PutModelMapped(Pick(gr, x + y), new Vector3(p.X, y + 0.05f + UndersideLift(p.X, y), front ? -1.45f : 1.3f), Size(gr, p.Scale), p.X * 23f, MapFor(gr));
                    if (g != null) g.transform.localRotation = Quaternion.Euler(180f, p.X * 23f, 0f);
                }
            }
            foreach (var c in ceilings)
            {
                int x = c.x, y = c.y;
                if (y < 2) continue;
                // lianas: long strands with leaves, mostly behind the play plane
                if (H01(x, y, 37) < 0.07f * li.density)
                {
                    float len = Mathf.Min(Size(li, H01(x, y, 38)), y - GroundBelow(x, y) - 2.5f);
                    if (len > 1f) Liana(new Vector3(x + 0.5f, y + 0.1f + UndersideLift(x + 0.5f, y), H01(x, y, 39) < 0.7f ? 1.25f : -1.5f), len, li, x * 13 + y);
                }
            }
            CeilingCrystals();
            // ceil.roots: a few huge roots coming out of the ceiling.
            var ro = Slot("ceil.roots");
            int n = Mathf.RoundToInt(ro.density * Mathf.Max(1, Grid.W / 22));
            for (int k = 0; k < n && ceilings.Count > 0; k++)
            {
                var c = ceilings[(int)(H01(k, 1, 40) * ceilings.Count) % ceilings.Count];
                if (c.y < Grid.H * 0.5f) continue;
                var g = PutModelMapped(Pick(ro, k), new Vector3(c.x + 0.5f, c.y + 1.2f, 2.4f + 1.5f * H01(k, 2, 40)), Size(ro, H01(k, 3, 40)), k * 71f, MapFor(ro));
                if (g != null) g.transform.localRotation = Quaternion.Euler(180f, k * 71f, 0f);
            }
        }

        // A shaft of a crystal's light: a quad from under the cluster toward the ground (short where the zone says so:
        // crystalRayK), widening a little on its way down, parallel to the room's other rays (RayDirection); where the zone
        // says so, shown only while its crystal is in view (crystalRayInView, NucleoLight _CrystalRayTop).
        Material crystalRayMat;

        void CrystalRay(Vector3 top, float len, float size, int k)
        {
            len = RayDirection.CrystalRayLength(len, size, RayDirection.CrystalRayK(kit.biome?.id));
            if (len < 0.5f) return;
            float w = size * (0.55f + 0.25f * H01(k, 1, 156));
            var m = new Mesh { name = "CrystalRay" };
            m.vertices = new[] { new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0), new Vector3(-w * 0.8f, -len, 0), new Vector3(w * 0.8f, -len, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            m.bounds = new Bounds(new Vector3(0, -len / 2, 0), new Vector3(w * 2 + RoomView.ShaftSwayRoom, len, 1)); // room for the sway and parallax (ShaftLife)
            if (crystalRayMat == null) { crystalRayMat = new Material(kit.shaft); crystalRayMat.SetFloat("_CrystalPulse", 1f); if (!RayDirection.CrystalRayInView(kit.biome?.id)) crystalRayMat.SetFloat("_CrystalRayTop", 1e6f); } // follows its cluster's pulse (CrystalLife)
            var go = Put("CrystalRay", m, crystalRayMat, top, false);
            go.transform.localRotation = Quaternion.Euler(0, 0, RayDirection.ShaftAngle(RayDirection.Tilt(kit.biome?.id), H01(k, 2, 156)));
        }

        float GroundBelow(int x, int y)
        {
            for (int yy = y - 1; yy >= 0; yy--) if (IsRock(Grid.At(x, yy))) return yy + 1f;
            return 0f;
        }

        void Liana(Vector3 top, float len, BiomeSlot s, int i)
        {
            var hang = Quaternion.Euler(180f, i * 40f, 0f);
            var go = Put("Liana", ProcMesh.Strand(seed + i, len, 0.045f), M(s.material), top, false);
            go.transform.localRotation = hang;
            int k = 0;
            for (float d = 0.3f; d < len - 0.2f; d += 0.5f + 0.3f * H01(i, k, 41), k++)
            {
                float side = k % 2 == 0 ? 1f : -1f;
                var bend = ProcMesh.StrandOffset(seed + i, d, ProcMesh.StrandSway);
                var drift = hang * new Vector3(bend.x, 0f, bend.y); // the leaf follows the strand's curve
                var leaf = PutModelMapped(Pick(s, k), top + new Vector3(side * 0.08f + drift.x, -d, side * 0.1f + drift.z), 0.3f + 0.15f * H01(i, k, 42), 0f, _ => M(s.leaves));
                if (leaf != null) leaf.transform.localRotation = Quaternion.Euler(0f, i * 70f + k * 50f, side * 60f);
            }
        }

        // ------------------------------------------------------------------ play edge and near
        /// <summary>Where a brazier's bowl starts, as a share of its height (its glow is the bowl's own shape grown).</summary>
        const float BrazierBowlFrom = 0.45f;

        void BuildForeground()
        {
            var pl = Slot("play.plants"); var bk = Slot("play.back"); var ac = Slot("play.accents"); var gl = Slot("play.glow"); var stn = Slot("play.stones");
            foreach (var f in floors)
            {
                int x = f.x, y = f.y;
                char above = Grid.At(x, y + 1);
                if (above == 'S' || above == 'A' || above == 'X' || Grid.At(x - 1, y + 1) == 'X' || Grid.At(x + 1, y + 1) == 'X') continue; // keep the thorn pits readable
                var top = new Vector3(x + 0.5f, y + 1f, 0f);
                float r = H01(x, y, 21);
                // Each cell rolls once; each slot owns a band of the roll scaled by its density.
                float a = 0.30f * pl.density, b = a + 0.20f * bk.density, c = b + 0.06f * ac.density, d = c + 0.035f * gl.density, e = d + 0.025f * stn.density;
                if (r < a)
                    PutModelMapped(Pick(pl, x + y), top + new Vector3(0, -0.05f, -1.5f - 0.4f * H01(x, y, 22)), Size(pl, H01(x, y, 23)), x * 53f, MapFor(pl));
                else if (r < b)
                {
                    string bm = Pick(bk, x * 7 + y); float bz = 1.2f + 0.3f * H01(x, y, 22), bh = Size(bk, H01(x, y, 23));
                    var bgo = PutModelMapped(bm, top + new Vector3(0, -0.05f, bz), bh, x * 41f, MapFor(bk));
                    // a brazier of a molten room (the forge) glows as its bowl's own shape grown in flat steps, and throws its
                    // fire's light on the ground at its foot (BiomeDef.fallGlow; luces-emisor)
                    if (bm == "lab-brazier" && HasFallGlow && bgo != null)
                    {
                        SilhouetteGlow("BrazierGlow", bgo, "brazier", kit.biome.fallGlow, kit.biome.fallGlowK, 0.25f, top.y + bh * BrazierBowlFrom);
                        GroundLight("BrazierPool", top + new Vector3(0f, -0.05f, bz - 0.4f), "brazier", kit.biome.fallGlow, kit.biome.fallGlowK);
                    }
                }
                else if (r < c)
                    PutModelMapped(Pick(ac, x), top + new Vector3(0, -0.05f, 1.0f), Size(ac, H01(x, y, 23)), x * 13f, MapFor(ac));
                else if (r < d)
                    for (int m = 0; m < 3; m++)
                        PutModelMapped(Pick(gl, x + m), top + new Vector3(m * 0.35f - 0.35f, -0.05f, m % 2 == 0 ? -1.3f : 1.3f), Size(gl, m / 2f), x * 29f + m * 90f, MapFor(gl));
                else if (r < e)
                    PutModelMapped(Pick(stn, x), top + new Vector3(0, -0.15f, -1.3f), Size(stn, H01(x, y, 23)), x * 17f, MapFor(stn));
            }

            BuildRunes();
            BuildPillarSkin(); // mossy knobs and roots on thin rock pillars (RoomView.Pillars.cs)

            // near: dark shapes well in front. The rule (NearPlacement, design/arte/capas-de-vida.md): from every camera
            // position that shows it, a silhouette stays below the floor line of every column it covers, so it never
            // hides the giant or an enemy; in front of solid rock (the room's edges) it may stand taller.
            var nb = Slot("near.big"); var np = Slot("near.plants"); var ns = Slot("near.stones");
            bool Solid(int cx, int cy) => IsRock(Grid.At(cx, cy));
            void Near(BiomeSlot s, int count, int salt, float zMin, float zMax, float sink, float rise)
            {
                for (int k = 0; k < count; k++)
                    for (int attempt = 0; attempt < 4; attempt++)
                    {
                        int q = salt + attempt * 101;
                        float x = Grid.W * (k + 0.2f + 0.6f * H01(k, 4, q)) / Mathf.Max(1, count);
                        float h = Size(s, H01(k, 7, q)), yaw = k * 47f + salt + attempt * 31f, z = -Mathf.Lerp(zMin, zMax, H01(k, 6, q));
                        string model = Pick(s, k + attempt);
                        var half = ModelHalfExtents(model, h, yaw);
                        int floorX = NearPlacement.LowestOpen(Solid, Mathf.Clamp(Mathf.FloorToInt(x), 0, Grid.W - 1), Grid.H);
                        float ground = floorX >= 0 ? floorX : Grid.H;
                        float limit = NearPlacement.TopLimit(Solid, Grid.W, Grid.H, x - half.x, x + half.x, z - half.y, z + half.y, rise);
                        float top = Mathf.Min(ground + h * (1f - sink - 0.1f * H01(k, 5, q)), limit);
                        // pushed far under its own floor it is only a blob on the soil: try elsewhere
                        if (top < ground - 1.1f) continue;
                        PutModelMapped(model, new Vector3(x, top - h, z), h, yaw, MapFor(s));
                        break;
                    }
            }
            // leaves may reach the grass lip; caps and stones stay under the line (the floor must read)
            Near(np, Mathf.RoundToInt(np.density * Mathf.Max(3, Grid.W / 9)), 50, 5f, 6.5f, 0.75f, 0.1f);
            Near(nb, Mathf.RoundToInt(nb.density * Mathf.Max(1, Grid.W / 16)), 51, 4f, 5.5f, 0.85f, -0.05f);
            Near(ns, Mathf.RoundToInt(ns.density * Mathf.Max(1, Grid.W / 14)), 52, 4.5f, 6f, 1.0f, -0.1f);
        }

        /// <summary>Places a third-party model (cached parse) standing on <paramref name="local"/>, scaled to
        /// <paramref name="height"/>; <paramref name="map"/> chooses a material per source material name.</summary>
        /// <summary>
        /// Places one item of a background slot. Model names starting with "proc:" are soft procedural shapes
        /// (proc:round, proc:tall, proc:lean trees; proc:bush; proc:boulder; proc:spire, a rock spire, proc:hang,
        /// the same hanging from above the room, proc:arch, a rock arch, proc:column, a ruined column, proc:heart, a standing
        /// glowing crystal cluster, and proc:mushroom, a giant glowing mushroom) using the slot's material (bark, rock) and
        /// leaves (canopy); anything else is a model from kit.models.
        /// </summary>
        GameObject PutSlot(BiomeSlot s, string name, Vector3 local, float height, float yaw, int k, float crown = 0f)
        {
            if (string.IsNullOrEmpty(name) || !name.StartsWith("proc:"))
            {
                // a model keeps its slot size (a tall room stretches trunks, not houses) and the slot's turn range
                if (crown > 0f) height = crown;
                if (s.yawJitter >= 0f) yaw = (H01(k, 7, 79) - 0.5f) * 2f * s.yawJitter;
                return PutModelMapped(name, local, height, yaw, MapFor(s));
            }
            string kind = name.Substring(5);
            Material leaves = M(string.IsNullOrEmpty(s.leaves) ? s.material : s.leaves);
            int sd = seed * 7 + k;
            // side view: only a small yaw so a crown keeps its broad silhouette to the camera
            float turn = (H01(k, 5, 77) - 0.5f) * 40f;
            var rot = Quaternion.Euler(0f, turn, 0f);
            GameObject go;
            switch (kind)
            {
                case "bush":
                    go = Put("SoftBush", ProcMesh.Bush(sd, height), leaves, local, false);
                    break;
                case "spire":
                case "hang":
                    // a rock spire (the Lagos' cavern): standing on the band's hill, or hanging from above the room's
                    // ceiling down into the haze (a wet stalactite of the far vault)
                    float sr = height * (0.12f + 0.06f * H01(k, 6, 78));
                    go = Put(kind == "hang" ? "SoftStalactite" : "SoftSpire", ProcMesh.Spire(sd, height, sr), M(s.material),
                        kind == "hang" ? new Vector3(local.x, Grid.H + 1.5f, local.z) : local, false);
                    if (kind == "hang") { go.transform.localRotation = Quaternion.Euler(0f, turn, 180f); return go; }
                    break;
                case "crystal":
                    // a crystal cluster of the vault (the Lagos by day, lagos-dia): hanging from above the room's ceiling
                    // into the haze, in the slot's leaves material (its glowing crystal); a little shorter than the
                    // spires so the vault reads as clusters, not a second row of stalactites
                    // arte-zonas (2026-12-05): a group of clusters, some on a rock stalk, each with its halo (RoomDressing.Vault.cs)
                    return PutVault(s, local, crown > 0f ? crown : height, k, turn); // a stretched pick keeps its own size
                case "heart":
                    // a crystal cluster of the giant's heart (the Pozo and the Núcleo, salas-flojas-3): standing on the
                    // band's hill and glowing in the slot's leaves material, the light that rises from below at the end of
                    // the descent (the hanging vault crystals of the Lagos never came down into these rooms' view)
                    go = Put("HeartCrystals", ProcMesh.CrystalCluster(sd, height), leaves, local + new Vector3(0f, -0.2f, 0f), false);
                    go.transform.localRotation = Quaternion.Euler(0f, turn, (H01(k, 8, 81) - 0.5f) * 14f);
                    return go;
                case "column":
                    // a ruined column of the stone people (Ruinas, Hornos): round, worn, broken at its own height; the
                    // slot's size range sets the break, the shaft is about a tenth as wide as the column is tall
                    float cr = Mathf.Clamp(height * (0.075f + 0.03f * H01(k, 6, 80)), 0.35f, 1.3f);
                    float ch = height * (0.6f + 0.4f * H01(k, 7, 80));
                    go = Put("RuinColumn", ProcMesh.RuinColumn(sd, ch, cr), M(s.material), local, false);
                    go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                    // the stone people's runes (Ruinas, "mid.runes"): some drums carry a sign glowing turquoise (the root
                    // sign: the doorway square and the core's ring read as interface icons up on a column)
                    var mr = Slot("mid.runes");
                    if (mr.density > 0f && H01(k, 8, 80) < 0.5f * mr.density)
                    {
                        float sz = Mathf.Clamp(cr * 1.0f, 0.4f, 0.8f);
                        GlyphArt.Put(transform, "ColumnRune", 1, new Vector2(sz, sz), RuneInk(mr),
                            local + new Vector3(0f, ch * (0.25f + 0.35f * H01(k, 9, 80)), -cr * 1.02f - 0.02f), (H01(k, 10, 80) - 0.5f) * 16f);
                    }
                    return go;
                case "mushroom":
                    return PutMushroom(s, local, height, k, turn);
                case "hall":
                    // a bay of a drowned hall of the giant (Aguas muertas, arte-zonas): RoomDressing.Drowned.cs
                    return PutHall(s, local, crown > 0f ? crown : height, k, turn);
                case "arch":
                    go = Put("SoftArch", ProcMesh.Arch(sd, height), M(s.material), local, false);
                    go.transform.localRotation = Quaternion.Euler(0f, turn * 0.3f, 0f);
                    return go;
                case "boulder":
                    float w = height * (1.1f + 0.5f * H01(k, 6, 77));
                    go = Put("SoftBoulder", ProcMesh.SmoothRock(sd, new Vector3(w, height, w * 0.8f), 0.3f, 5), M(s.material), local + Vector3.up * height * 0.35f, false);
                    break;
                default:
                    var t = ProcMesh.Tree(sd, height, kind, crown, turn);
                    go = Put("SoftTree", t.Trunk, M(s.material), local, false);
                    Put("Canopy", t.Canopy, leaves, default, false).transform.SetParent(go.transform, false);
                    break;
            }
            go.transform.localRotation = rot;
            return go;
        }

        Material runeInk;
        /// <summary>The glowing ink of the stone people's runes: the slot's material colours (its ramp) and emission.</summary>
        Material RuneInk(BiomeSlot s)
        {
            if (runeInk != null) return runeInk;
            var src = M(s.material);
            runeInk = GlyphArt.Ink(kit.glyph, "0e2a2a", "2a7a70", "5fd0c0", "c0f8f0");
            foreach (var c in new[] { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh", "_Emission" })
                if (src.HasProperty(c)) runeInk.SetColor(c, src.GetColor(c));
            if (runeInk.HasProperty("_Emission")) runeInk.SetColor("_Emission", runeInk.GetColor("_Emission") * RuneGlow);
            return runeInk;
        }

        /// <summary>The runes glow brighter than the zone's other glowing things: they are its sign (salas-flojas-2).</summary>
        const float RuneGlow = 1.5f;

        /// <summary>Spacing (cells) between two fallen rune stones along the floor, at full density.</summary>
        const float RuneStoneSpacing = 9f;

        /// <summary>"play.runes" (optional slot outside the layer contract; the Ruinas, salas-flojas-2): fallen carved
        /// blocks of the stone people lying just behind the play plane, each with one of the giants' signs cut in its
        /// face and glowing (the slot's leaves material is the ink; its emission is the glow). Spaced along the floors
        /// (never two together), decoration only.</summary>
        void BuildRunes()
        {
            var s = Slot("play.runes");
            if (s.density <= 0f || s.models.Length == 0) return;
            var ink = RuneInk(Slot("mid.runes").density > 0f ? Slot("mid.runes") : s);
            float next = 2f + 4f * H01(3, 1, 85);
            int k = 0;
            foreach (var f in floors)
            {
                if (f.x + 0.5f < next || IsSolidish(Grid.At(f.x, f.y + 1)) || Grid.At(f.x, f.y + 1) != '.') continue;
                if (!IsRock(Grid.At(f.x - 1, f.y)) || !IsRock(Grid.At(f.x + 1, f.y))) continue; // not on a ledge's lip
                next = f.x + RuneStoneSpacing / Mathf.Max(0.2f, s.density) * (0.7f + 0.6f * H01(f.x, f.y, 86));
                string model = Pick(s, k + f.x);
                float h = Size(s, H01(f.x, f.y, 87));
                float yaw = (H01(f.x, f.y, 88) - 0.5f) * 30f;
                float z = 1.0f + 0.8f * H01(f.x, f.y, 89);
                var go = PutModelMapped(model, new Vector3(f.x + 0.5f, f.y + 0.95f, z), h, yaw, MapFor(s));
                if (go == null) continue;
                var half = ModelHalfExtents(model, h, yaw);
                float sz = Mathf.Clamp(Mathf.Min(h * 0.7f, half.x * 1.3f), 0.35f, 1.0f);
                GlyphArt.Put(transform, "Rune", 1 + (k + f.y) % 2, new Vector2(sz, sz), ink, new Vector3(f.x + 0.5f, f.y + 0.95f + h * 0.45f, z - half.y - 0.03f), (H01(f.x, f.y, 90) - 0.5f) * 20f);
                k++;
            }
        }

        /// <summary>Half the extent along x (x) and z (y) of a kit model scaled to <paramref name="height"/> and turned by
        /// <paramref name="yaw"/> (zero for an unknown model).</summary>
        Vector2 ModelHalfExtents(string name, float height, float yaw)
        {
            if (string.IsNullOrEmpty(name) || !kit.models.TryGetValue(name, out TextAsset asset)) return Vector2.zero;
            if (!kit.parsed.TryGetValue(name, out var parts)) { parts = ObjLoader.Load(asset.text, name); kit.parsed[name] = parts; }
            Bounds b = parts[0].Mesh.bounds;
            foreach (var p in parts) b.Encapsulate(p.Mesh.bounds);
            float k = 0.5f * height / Mathf.Max(0.01f, b.size.y), r = yaw * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(r)), sn = Mathf.Abs(Mathf.Sin(r));
            return new Vector2(k * (c * b.size.x + sn * b.size.z), k * (sn * b.size.x + c * b.size.z));
        }

        GameObject PutModelMapped(string name, Vector3 local, float height, float yaw, System.Func<string, Material> map)
        {
            if (string.IsNullOrEmpty(name) || !kit.models.TryGetValue(name, out TextAsset asset)) return null;
            if (!kit.parsed.TryGetValue(name, out var parts)) { parts = ObjLoader.Load(asset.text, name); kit.parsed[name] = parts; }
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            Bounds b = parts[0].Mesh.bounds;
            foreach (var p in parts) b.Encapsulate(p.Mesh.bounds);
            foreach (var p in parts)
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var mats = new Material[p.Materials.Count];
                for (int k = 0; k < mats.Length; k++) mats[k] = map(p.Materials[k]);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.transform.localPosition = local;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            root.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, b.size.y));
            return root;
        }

        // ------------------------------------------------------------------ air
        void BuildAir()
        {
            // air.fireflies (more where there is light)
            int n = Mathf.RoundToInt(Slot("air.fireflies").density * (Def.light ? 120 : 70));
            if (n > 0) Put("Fireflies", MoteMesh(n, 0, 1f, Grid.H - 2f), kit.mote, default, false);

            // air.leaves: leaves (and spores) falling slowly in front and behind
            n = Mathf.RoundToInt(Slot("air.leaves").density * Grid.W * 0.9f);
            if (n > 0 && kit.leafFall != null) Put("Leaves", MoteMesh(n, 17, Grid.H * 0.5f, Grid.H * 0.5f), kit.leafFall, default, false);

            // air.fog: wide soft banks drifting along the floor
            int fogN = Mathf.RoundToInt(Slot("air.fog").density * 7);
            var fogHolder = new GameObject("Fog").AddComponent<FogDrift>();
            fogHolder.transform.SetParent(transform, false);
            for (int k = 0; k < fogN; k++)
            {
                float w = 8f + 6f * H01(k, 1, 3), h = 2.2f + 1.5f * H01(k, 2, 3);
                var go = Put("FogBank", Quad(w, h), Def.sky ? NightFog() : kit.fog, new Vector3(H01(k, 3, 3) * Grid.W, BackBase(H01(k, 3, 3) * Grid.W) + 0.6f + H01(k, 4, 3) * 1.6f, k % 2 == 0 ? 2.4f : 1.4f), false); // always behind the play plane: a bank in front washed the golem out
                go.transform.SetParent(fogHolder.transform, true);
            }
            fogHolder.Init(Grid.W);

            // air.drips: ceiling cells over a long fall
            var drips = new GameObject("Drips").AddComponent<Drips>();
            drips.transform.SetParent(transform, false);
            var sources = new List<Vector2>();
            float dd = Slot("air.drips").density;
            for (int x = 1; x < Grid.W - 1; x++)
                for (int y = Grid.H - 2; y > 4; y--)
                    if (IsRock(Grid.At(x, y + 1)) && !Lid(x, y + 1) && !IsRock(Grid.At(x, y)) && !IsRock(Grid.At(x, y - 1)) && !IsRock(Grid.At(x, y - 2)))
                    { if (ProcMesh.Hash(x, y, 5, seed) > 1f - 0.45f * dd) sources.Add(new Vector2(x + 0.5f, y + 0.9f)); break; }
            // Where a drop lands comes from this room's own grid, not from physics: colliders of the room being left (or
            // not yet synced) once made drops stop in mid-air right after a room change.
            drips.Init(sources, kit.drip, seed, (fx, fy) =>
            {
                int cx = Mathf.FloorToInt(fx);
                for (int cy = Mathf.FloorToInt(fy) - 1; cy >= 0; cy--)
                {
                    char c = Grid.At(cx, cy);
                    if (IsRock(c) || "FcDkwMLnN".IndexOf(c) >= 0) return cy + 1f;
                }
                return -2f;
            });
        }

        /// <summary>A small swarm of fireflies around <paramref name="local"/> (room space), e.g. over a hidden altar.</summary>
        public GameObject AddFireflyCluster(Vector3 local, int n, float spread)
        {
            var m = MoteMesh(n, 91, 0f, 1f);
            var v = m.vertices; var c = new List<Vector4>(); m.GetUVs(1, c);
            for (int i = 0; i < v.Length; i++)
            {
                int k = i / 4;
                var p = local + new Vector3(ProcMesh.Hash(k, 1, 92, seed) * spread, ProcMesh.Hash(k, 2, 92, seed) * spread * 0.6f, ProcMesh.Hash(k, 3, 92, seed));
                v[i] = p; c[i] = new Vector4(p.x, p.y, p.z, c[i].w);
            }
            m.vertices = v; m.SetUVs(1, c);
            return Put("Swarm", m, kit.mote, default, false);
        }

        // Camera-facing motes: four corners share a centre (uv1.xyz) and a seed (uv1.w) for the light shader.
        Mesh MoteMesh(int n, int salt, float yMin, float ySpan)
        {
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var c = new List<Vector4>(n * 4); var tri = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var p = new Vector4(H01(i, 1, salt) * Grid.W, yMin + H01(i, 2, salt) * ySpan, ProcMesh.Hash(i, 3, salt, seed) * 2.5f, H01(i, 4, salt));
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; c.Add(p); }
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4;
                tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b + 1; tri[i * 6 + 4] = b + 3; tri[i * 6 + 5] = b + 2;
            }
            var mm = new Mesh { name = "Motes" };
            mm.vertices = v; mm.uv = uv; mm.SetUVs(1, c); mm.triangles = tri;
            mm.bounds = new Bounds(new Vector3(Grid.W / 2f, Grid.H / 2f, 0), new Vector3(Grid.W + 10, Grid.H * 2 + 10, 10));
            return mm;
        }
    }
}
