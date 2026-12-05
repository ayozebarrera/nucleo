using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The hand-set rooms of the prologue (El Pueblo). P1, "celda", is an interior: the laboratory where the giant
    /// wakes. Instead of the cave's layers it gets dressed masonry (the room's rock faced with stone courses, a back wall
    /// with a window to the night), shelves, work tables with sample jars and instruments, chains on the wall and warm
    /// lamps. Props: Kenney Graveyard Kit and Furniture Pack (CC0, Assets/Art/Models/KenneyLab), colours from the
    /// biome's "lab.*" materials (Assets/Nucleo/Data/Biomes/pueblo.json).
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>True for an interior room of the prologue (no sky, no backdrop layers).</summary>
        bool IsLab => Def.scene == "celda";

        // Depths of the lab: the back wall (masonry) and the furniture standing against it, behind the play plane.
        const float LabWallZ = 2.3f, LabShelfZ = 1.95f, LabTableZ = 1.35f;

        float R01(int a, int b, int c) => Mathf.Abs(ProcMesh.Hash(a, b, c, seed));

        void BuildLab()
        {
            FindSurfaces();
            openingX = -100f; openingW = 0f;
            Shader.SetGlobalVector("_NucleoOpening", Vector4.zero);
            // the room's own rock reads as built stone: dark floor slabs on top, the front faced with courses
            var floorMat = M("labFloor"); var mortar = M("labMortar");
            var rockGo = transform.Find("Rock"); if (rockGo != null) rockGo.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
            var frontGo = transform.Find("RockFront"); if (frontGo != null) frontGo.GetComponent<MeshRenderer>().sharedMaterial = mortar;
            var stones = new[] { M("labStoneA"), M("labStoneB"), M("labStoneC") };
            Put("Masonry", Masonry((x, y) => RockAt(Mathf.FloorToInt(x), Mathf.FloorToInt(y)), -6, -2, Grid.W + 6, Grid.H + 2, -2.05f, 0.7f, 101, stones.Length), stones[0], default, false)
                .GetComponent<MeshRenderer>().sharedMaterials = stones;

            // the back wall: lighter courses (lamp-lit), a window to the night above the work table
            var win = new Rect(18.2f, 5.9f, 2.0f, 2.7f);
            // a small high barred skylight over the chained giant (x 3.5): the cell's moonbeam falls from it (PrologueStory)
            var sky = new Rect(4.0f, 7.0f, 1.2f, 1.1f);
            var back = new[] { M("labWallA"), M("labWallB"), M("labWallC") };
            bool WallAt(float x, float y) => !win.Contains(new Vector2(x, y)) && !sky.Contains(new Vector2(x, y));
            Put("BackWall", Masonry(WallAt, -6, -2, Grid.W + 6, Grid.H + 2, LabWallZ, 0.45f, 202, back.Length), back[0], default, false)
                .GetComponent<MeshRenderer>().sharedMaterials = back;
            // mortar behind the courses, open where the window is
            float mz = LabWallZ + 0.25f, L = -6f, Rr = Grid.W + 6f, B = -2f, T = Grid.H + 2f;
            void Mortar(float x0, float y0, float x1, float y1) =>
                Put("BackMortar", Quad(x1 - x0, y1 - y0), M("labMortar"), new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, mz), false);
            Mortar(L, B, sky.xMin, T); Mortar(sky.xMax, B, win.xMin, T); Mortar(sky.xMin, B, sky.xMax, sky.yMin); Mortar(sky.xMin, sky.yMax, sky.xMax, T);
            Mortar(win.xMax, B, Rr, T); Mortar(win.xMin, B, win.xMax, win.yMin); Mortar(win.xMin, win.yMax, win.xMax, T);
            BuildLabWindow(win);
            BuildLabWindow(sky, true);

            var map = LabMap();
            float floor = 2f, dais = 4f;
            // cell (x 1-10): wall rings with chains hanging from them, straw on the floor
            WallChain(new Vector3(5.6f, floor + 3.3f, LabWallZ - 0.12f), 1.9f, 1);
            WallChain(new Vector3(8.4f, floor + 2.6f, LabWallZ - 0.12f), 1.3f, 2);
            Prop("lab-bowl", new Vector3(7.2f, floor, 1.5f), 0.18f, 30f, map);
            // lab floor (x 12-20): tall shelf, the work table with jars and instruments, a lamp on the wall
            Prop("lab-shelf", new Vector3(13.6f, floor, LabShelfZ), 3.0f, 180f, map, out var shelf);
            ShelfLoad(shelf, new Vector3(13.6f, floor, LabShelfZ), 3.0f, 1.5f, 11);
            var top = Prop("lab-bench", new Vector3(17.1f, floor, LabTableZ), 1.0f, 180f, map);
            float tt = floor + 1.0f;
            Prop("lab-jar-round", new Vector3(16.5f, tt, LabTableZ + 0.1f), 0.5f, 10f, map);
            Prop("lab-jar-square", new Vector3(16.9f, tt, LabTableZ - 0.1f), 0.36f, 40f, map);
            Prop("lab-flask", new Vector3(17.5f, tt, LabTableZ + 0.05f), 0.34f, 0f, map);
            var candles = Prop("lab-candles", new Vector3(17.9f, tt, LabTableZ + 0.15f), 0.26f, 70f, map);
            Lamp(new Vector3(12.9f, floor + 4.6f, LabWallZ - 0.25f), 0);
            // the dais (x 21-34): a long table, a low shelf by the door, another lamp, a brazier
            Prop("lab-table-cross", new Vector3(24.6f, dais, LabTableZ), 1.05f, 180f, map);
            float t2 = dais + 1.05f;
            Prop("lab-jar-round", new Vector3(23.7f, t2, LabTableZ), 0.42f, 80f, map);
            Prop("lab-books", new Vector3(24.4f, t2, LabTableZ + 0.1f), 0.22f, 15f, map);
            Prop("lab-bowl", new Vector3(25.2f, t2, LabTableZ - 0.05f), 0.16f, 0f, map);
            Prop("lab-jar-square", new Vector3(25.7f, t2, LabTableZ + 0.1f), 0.5f, 5f, map);
            Prop("lab-candle", new Vector3(26.05f, t2, LabTableZ - 0.1f), 0.28f, 0f, map);
            Prop("lab-shelf-low", new Vector3(31.6f, dais, LabShelfZ), 1.4f, 180f, map, out var low);
            ShelfLoad(low, new Vector3(31.6f, dais, LabShelfZ), 1.4f, 1.9f, 23);
            var brazier = Prop("lab-brazier", new Vector3(21.9f, dais, 1.2f), 0.32f, 0f, map);
            Lamp(new Vector3(28.4f, dais + 3.6f, LabWallZ - 0.25f), 1);
            // the brazier's and the candles' light: their own shapes grown in flat steps behind them, and on the floor
            // and the table under them (luces-emisor: no discs)
            SilhouetteGlow("LampGlow", brazier, "brazier", LampColor, LabFireK, 0.3f);
            GroundLight("LampPool", new Vector3(21.9f, dais, 0.9f), "brazier", LampColor, LabFireK, 0.5f);
            SilhouetteGlow("LampGlow", candles, "flame", LampColor, LabFireK, 0.3f);
        }

        // ------------------------------------------------------------------ the village at night (P2, P3)

        static Material moonMat, smokeMat, nightFogMat, mothMat, skyMat;

        static Color HexC(string hex) => Nucleo.Rendering.NucleoPalette.Hex(hex);
        string BiomeOr(string v, string fallback) => !string.IsNullOrEmpty(v) ? v : fallback;

        /// <summary>The dusk sky of open-sky rooms (NucleoLight mode 8): four flat bands by room height, ragged edges,
        /// drawn opaque just in front of the far wall so the ridges, moon and stars stand over it.</summary>
        void BuildSkyGradient(float x0, float y0, float x1, float y1)
        {
            var b = kit.biome;
            if (skyMat == null) { skyMat = new Material(kit.fog); skyMat.SetFloat("_Mote", 8f); skyMat.SetFloat("_SrcBlend", 1f); skyMat.SetFloat("_DstBlend", 0f); skyMat.renderQueue = 2990; }
            skyMat.SetColor("_SkyTop", HexC(b.sky[0])); skyMat.SetColor("_SkyHigh", HexC(b.sky[1]));
            skyMat.SetColor("_SkyLow", HexC(b.sky[2])); skyMat.SetColor("_SkyHorizon", HexC(b.sky[3]));
            skyMat.SetVector("_SkySteps", new Vector4(b.skySteps[0], b.skySteps[1], b.skySteps[2], b.skySteps[3]));
            const float z = 16.6f; // in front of the far wall (17.5 ± 0.8), behind the ridges (15.5-16.3)
            var m = new Mesh { name = "Sky_" + Def.id };
            m.vertices = new[] { new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z) };
            m.uv = new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x0, y1), new Vector2(x1, y1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            Put("SkyGradient", m, skyMat, default, false);
        }

        // Tuning of the village lights (design/arte/pueblo.md, section 5; luces-emisor): a street lantern's head glows as
        // its own shape grown in flat steps and throws a low band of light on the ground at its foot, never a cone or a
        // disc (the guards' cones must stay the clearest light of the street). Steps and rhythm: luz-zonas.json "lamp".
        /// <summary>Where a lantern's head starts, as a share of its height (its glow is the shape above it).</summary>
        const float LampHeadFrom = 0.72f;
        const int LampMoths = 3;
        const string LampColor = "f5b45c";

        /// <summary>Low mist of the night village: the haze's cold blue, not the cave's green.</summary>
        Material NightFog()
        {
            if (nightFogMat == null) nightFogMat = new Material(kit.fog);
            nightFogMat.SetColor("_Color", HexC(BiomeOr(kit.biome?.mist, "3f5a8c")).linear); nightFogMat.SetFloat("_Intensity", 0.08f);
            return nightFogMat;
        }

        /// <summary>The light of a street lantern standing at <paramref name="foot"/> (<paramref name="h"/> tall): its head's
        /// own shape grown in flat warm steps just behind it (the lit edge on what stands behind), flickering on its own
        /// period, a low band of light on the ground at its foot and a few moths circling the flame.</summary>
        void StreetLamp(Vector3 foot, float h, int k, GameObject lamp)
        {
            var head = foot + Vector3.up * (h * 0.86f);
            if (lamp != null) SilhouetteGlow("LampHalo", lamp, "lamp", LampColor, 1f, 0.3f, foot.y + h * LampHeadFrom);
            GroundLight("LampPool", foot + new Vector3(0f, 0.1f, -0.25f), "lamp", LampColor, 1f);
            if (mothMat == null)
            {
                mothMat = new Material(kit.mote);
                mothMat.SetColor("_Color", HexC(BiomeOr(kit.biome?.moth, "c9d8ff")).linear); mothMat.SetFloat("_Intensity", 0.9f);
                mothMat.SetFloat("_MoteSize", 0.06f); mothMat.SetFloat("_Drift", 0.32f);
            }
            var m = MoteMesh(LampMoths, 140 + k, 0f, 1f);
            var v = m.vertices; var c = new List<Vector4>(); m.GetUVs(1, c);
            for (int i = 0; i < v.Length; i++)
            {
                int q = i / 4;
                var p = head + new Vector3(ProcMesh.Hash(q, k, 141, seed) * 0.3f, ProcMesh.Hash(q, k, 142, seed) * 0.25f, -0.2f);
                v[i] = p; c[i] = new Vector4(p.x, p.y, p.z, c[i].w);
            }
            m.vertices = v; m.SetUVs(1, c);
            Put("Moths", m, mothMat, default, false);
        }

        /// <summary>The lab's turquoise window light; half-height (m, at the tower's 6.8 m) of its glowing storey; the bell's
        /// lantern against a street lamp.</summary>
        const string LabGlowColor = "5fb3a3";
        const float LabStorey = 0.9f, BellLanternK = 0.75f;

        /// <summary>A round light in three flat steps that flickers (NucleoLight mode 7), additive. Kept only for the
        /// Pozo's and the Núcleo's light from below (PutUnderglow); every emitter, the Aguas' algae, pods and jellies
        /// included, glows from its shape (RoomView.Emitters.cs, EmitterLight).</summary>
        Material StepGlow(float intensity, string hex = "f5b45c")
        {
            var m = new Material(kit.fog);
            m.SetColor("_Color", Nucleo.Rendering.NucleoPalette.Hex(hex).linear); m.SetFloat("_Intensity", intensity); m.SetFloat("_Mote", 7f);
            return m;
        }

        /// <summary>The moon of open-sky rooms (NucleoLight mode 6): disc in the biome's opening colour, halo in two
        /// flat steps.</summary>
        Material MoonMaterial()
        {
            if (moonMat == null)
            {
                // drawn over the sky (alpha, not added): the sky's own toon steps used to show through the halo as a
                // grey and teal band across the moon
                moonMat = new Material(kit.opening); moonMat.SetFloat("_Mote", 6f);
                moonMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                moonMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            var halo = kit.biome != null && kit.biome.moonHalo.Length >= 2 ? kit.biome.moonHalo : new[] { "3f5a8c", "2e4270" };
            moonMat.SetColor("_HaloInner", HexC(halo[0])); // colour properties are converted to linear by Unity
            moonMat.SetColor("_HaloOuter", HexC(halo[1]));
            moonMat.SetColor("_Color", Nucleo.Rendering.NucleoPalette.Hex(kit.biome != null ? kit.biome.opening : "c9d8ff").linear);
            moonMat.SetFloat("_Intensity", 1f);
            return moonMat;
        }

        /// <summary>Smoke wisps from the chimneys of the village's houses: each house model notes its chimney mouth
        /// ("# chimney x y z", tools/art/cc0_town.py); a few puffs rise from it, drifting and fading.</summary>
        void BuildChimneySmoke()
        {
            if (!Def.sky) return;
            if (smokeMat == null)
            {
                smokeMat = new Material(kit.fog);
                // thin wisps leaning downwind (design/arte/pueblo.md, section 6): half the old puff size
                smokeMat.SetFloat("_Mote", 5f); smokeMat.SetFloat("_MoteSize", 0.45f); smokeMat.SetFloat("_Drift", 2.6f);
            }
            smokeMat.SetColor("_Color", HexC(BiomeOr(kit.biome?.smoke, "6a84b8")).linear); smokeMat.SetFloat("_Intensity", 0.16f);
            var mouths = new List<Vector3>();
            for (int c = 0; c < transform.childCount; c++)
            {
                var root = transform.GetChild(c);
                if (!root.name.StartsWith("house-") || root.childCount == 0 || !kit.models.TryGetValue(root.name, out var asset)) continue;
                int at = asset.text.IndexOf("# chimney ", System.StringComparison.Ordinal);
                if (at < 0) continue;
                var parts = asset.text.Substring(at + 10, asset.text.IndexOf('\n', at) - at - 10).Split(' ');
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                // the loader flips z (OBJ is right-handed)
                var p = new Vector3(float.Parse(parts[0], ci), float.Parse(parts[1], ci), -float.Parse(parts[2], ci)) + root.GetChild(0).localPosition;
                var local = transform.InverseTransformPoint(root.TransformPoint(p));
                if (R01(c, 5, 71) < 0.75f) mouths.Add(local); // not every hearth is lit
            }
            if (mouths.Count == 0) return;
            Put("ChimneySmoke", PuffMesh(mouths, 7, 72, "Smoke"), smokeMat, default, false);
        }

        /// <summary>Slow puffs for NucleoLight mode 5 (smoke): <paramref name="puffs"/> camera-facing quads per source,
        /// all four corners at the source with their centre in uv1.xyz and a staggered life phase in uv1.w; the shader
        /// lifts, leans and fades each one.</summary>
        Mesh PuffMesh(List<Vector3> sources, int puffs, int salt, string name)
        {
            var v = new Vector3[sources.Count * puffs * 4]; var uv = new Vector2[v.Length]; var cen = new List<Vector4>(v.Length); var tri = new int[sources.Count * puffs * 6];
            for (int m = 0; m < sources.Count; m++)
                for (int k = 0; k < puffs; k++)
                {
                    int i = m * puffs + k;
                    var c4 = new Vector4(sources[m].x, sources[m].y, sources[m].z, (k + R01(m, k, salt) * 0.5f) / puffs);
                    for (int q = 0; q < 4; q++) { v[i * 4 + q] = sources[m]; cen.Add(c4); }
                    uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                    int b = i * 4;
                    tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b + 1; tri[i * 6 + 4] = b + 3; tri[i * 6 + 5] = b + 2;
                }
            var mesh = new Mesh { name = name };
            mesh.vertices = v; mesh.uv = uv; mesh.SetUVs(1, cen); mesh.triangles = tri;
            mesh.bounds = new Bounds(new Vector3(Grid.W / 2f, Grid.H, 8f), new Vector3(Grid.W + 20f, Grid.H * 2f + 10f, 20f));
            return mesh;
        }

        static Material crackMistMat;

        /// <summary>The cave breathing out of the crack's mouth (design/arte/pueblo.md, P3): slow turquoise puffs (the
        /// colour of La Grieta) rise from the exit cells at the bottom of the room ('9') and lean downwind over the lip.</summary>
        void BuildCrackMist()
        {
            if (!Def.sky) return;
            var mouth = new List<int>();
            for (int x = 0; x < Grid.W; x++) if (Grid.At(x, 0) == '9') mouth.Add(x);
            if (mouth.Count == 0) return;
            if (crackMistMat == null)
            {
                crackMistMat = new Material(kit.fog);
                crackMistMat.SetFloat("_Mote", 5f); crackMistMat.SetFloat("_MoteSize", CrackMistSize); crackMistMat.SetFloat("_Drift", CrackMistDrift);
            }
            crackMistMat.SetColor("_Color", HexC(CrackMistColor).linear); crackMistMat.SetFloat("_Intensity", CrackMistIntensity);
            // sources spread across the mouth and its depth, low in the shaft so the puffs come out over the lip
            var src = new List<Vector3>();
            float x0 = mouth[0], x1 = mouth[mouth.Count - 1] + 1f;
            for (int k = 0; k < CrackMistSources; k++)
                src.Add(new Vector3(Mathf.Lerp(x0 + 0.4f, x1 - 0.9f, (k + 0.5f * R01(k, 1, 73)) / CrackMistSources), 2.4f + 0.9f * R01(k, 2, 73), -0.4f + 1.6f * R01(k, 3, 73)));
            Put("CrackMist", PuffMesh(src, CrackMistPuffs, 74, "CrackMist"), crackMistMat, default, false);
        }

        const string CrackMistColor = "5fb3a3";
        const float CrackMistSize = 1.1f, CrackMistDrift = 3.5f, CrackMistIntensity = 0.15f;
        const int CrackMistSources = 7, CrackMistPuffs = 6;

        /// <summary>The rock over a side door of an open-sky village room (a column at the room's edge, which read as a
        /// cut dark trunk) becomes the village's edge tree: the soft tree of the forest rooms (ProcMesh.Tree) in the
        /// village's bark and leaves, its trunk standing behind the play plane at the door and its crown in front of
        /// the column, sized to cover it. The crag of stacked CC0 rocks that stood here read as a pile of black discs
        /// with no trunk. The room's rock stops casting shadows: the column's fell on the rise behind the door as a
        /// flat blue-green slab at the giant's back. The level grid is untouched.</summary>
        void EdgeTrees()
        {
            if (!Def.sky || kit.biome == null) return;
            if (!kit.mats.ContainsKey("midBark") || !kit.mats.ContainsKey("midLeaves")) return;
            foreach (int side in new[] { 0, Grid.W - 1 })
            {
                int doorTop = -1, doorBot = -1;
                for (int y = 0; y < Grid.H; y++) if (char.IsDigit(Grid.At(side, y))) { doorTop = y; if (doorBot < 0) doorBot = y; }
                if (doorTop < 0 || !IsSolidish(Grid.At(side, doorTop + 1))) continue;
                int top = doorTop + 1;
                while (top < Grid.H && IsSolidish(Grid.At(side, top))) top++;
                float from = doorTop + 1, dir = side == 0 ? 1f : -1f;
                var t = ProcMesh.Tree(seed * 7 + side + 901, top - doorBot + EdgeTreeRise, "round", 0f, 0f, false);
                // the trunk: behind the giant, from the ground of the door up into the crown; bare of its two branches,
                // which reached for the lobes of a crown this tree no longer has (the crown below is rescaled to cover the
                // column) and stuck out past it as a loose stick (K1, recorrido-dia)
                Put("EdgeTrunk", t.Trunk, M("midBark"), new Vector3(side + 0.5f + dir * EdgeTrunkInset, doorBot - 0.15f, EdgeTrunkZ), false);
                // the crown: in front of the column, scaled to cover it from just under its foot to over its top
                Bounds cb = t.Canopy.bounds;
                float k = (top - from + EdgeCrownUnder + EdgeCrownOver) / Mathf.Max(0.01f, cb.size.y);
                float kx = Mathf.Min(k, EdgeCrownWidth / Mathf.Max(0.01f, cb.size.x));
                var crown = Put("EdgeCrown", t.Canopy, M("midLeaves"), default, false);
                crown.transform.localScale = new Vector3(kx, k, k);
                crown.transform.localPosition = new Vector3(side + 0.5f + dir * EdgeCrownInset - cb.center.x * kx, from - EdgeCrownUnder - cb.min.y * k, EdgeCrownZ - cb.center.z * k);
                // whatever holds the column (the room's rock) casts no shadow
                Vector3 mid = transform.TransformPoint(new Vector3(side + 0.5f, (from + top) * 0.5f, 0f));
                foreach (var r in GetComponentsInChildren<MeshRenderer>())
                {
                    Bounds rb = r.bounds;
                    if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off || Mathf.Abs(rb.center.z - mid.z) > 6f) continue;
                    if (mid.x >= rb.min.x && mid.x <= rb.max.x && mid.y >= rb.min.y && mid.y <= rb.max.y) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
        // the edge tree: height over the column's top, the trunk's and the crown's distance into the room from the edge
        // cell and their depth, how far the crown hangs under the column's foot and rises over its top, its width
        const float EdgeTreeRise = 0.5f, EdgeTrunkInset = 0.25f, EdgeTrunkZ = 0.9f;
        const float EdgeCrownInset = 0.4f, EdgeCrownZ = -2f, EdgeCrownUnder = 0.7f, EdgeCrownOver = 0.8f, EdgeCrownWidth = 4.2f;

        // ------------------------------------------------------------------ skyline (design/arte/pueblo.md, block B)

        IEnumerable<BiomeLandmark> Landmarks()
        {
            if (kit.biome?.landmarks == null || !Def.sky) yield break;
            foreach (var l in kit.biome.landmarks) if (string.IsNullOrEmpty(l.scene) || l.scene == Def.scene) yield return l;
        }

        /// <summary>True near a hand-set landmark: the generic far houses keep off it.</summary>
        bool NearLandmark(float x)
        {
            foreach (var l in Landmarks()) if (Mathf.Abs(x - l.x) < 1.2f + l.height * 0.22f) return true;
            return false;
        }

        /// <summary>Rooms open to the sky: the Lejos mountain crests with snow, and the landmarks of the Fondo band (the
        /// bell tower with its bell and lantern, the laboratory's tower with its pulley and chain).</summary>
        void BuildSkyline()
        {
            if (!Def.sky || kit.biome == null) return;
            if (kit.biome.ridges != null)
                for (int r = 0; r < kit.biome.ridges.Length; r++) Ridge(kit.biome.ridges[r], r);
            if (kit.biome.groves != null)
                for (int g = 0; g < kit.biome.groves.Length; g++) Grove(kit.biome.groves[g], g);
            foreach (var l in Landmarks())
            {
                var map = (System.Func<string, Material>)(q => kit.mats.TryGetValue(l.material + "." + q, out var m) ? m : M(l.material));
                var at = new Vector3(l.x, BandTop(1, l.x) - 0.5f, l.z);
                var go = PutModelMapped(l.model, at, l.height, l.yaw, map);
                if (go == null) continue;
                if (NotePoint(go, l.model, "bell", out var bell))
                {
                    // sized by the tower's height, not the model's units (kits differ in scale)
                    float k = l.height / 7.2f;
                    var bellGo = Put("Bell", Lathe(new[] { new Vector2(0.04f, 0f), new Vector2(0.1f, -0.06f), new Vector2(0.14f, -0.3f), new Vector2(0.24f, -0.46f), new Vector2(0.001f, -0.46f) }, 10, k),
                        M("lab.lab_brass"), bell, false);
                    // the lantern by the bell lights the bell: its shape grown in the lamp's steps, behind it
                    SilhouetteGlow("BellLantern", bellGo, "lamp", LampColor, BellLanternK, 0.25f);
                }
                if (NotePoint(go, l.model, "lab", out var labWin))
                {
                    // the lab's window storey glows turquoise, the village's only turquoise light, read from afar: the
                    // storey's own outline grown in flat steps (luces-emisor), not a disc
                    float k = l.height / 6.8f;
                    var storey = EmitterLight.FrontPoints(go, transform).FindAll(q => Mathf.Abs(q.y - labWin.y) < LabStorey * k);
                    SilhouetteGlow("LabGlow", storey, labWin.z - 0.4f, "window", LabGlowColor, 1f);
                }
                if (NotePoint(go, l.model, "pulley", out var pulley))
                {
                    // the hoist: an iron arm out of the top storey and a chain hanging from it
                    var iron = M("lab.lab_iron"); float k = l.height / 7.6f;
                    var arm = Put("PulleyArm", PrologueArt.Bar(0.9f * k, 0.04f * k, 77, flat: true), iron, pulley, false);
                    arm.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                    int n = 9;
                    for (int i = 0; i < n; i++)
                    {
                        var link = Put("PulleyLink", PrologueArt.Link(0.16f * k, 0.025f * k), iron, pulley + new Vector3(0.85f * k, -0.12f * k * (i + 1), 0f), false);
                        link.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 90f);
                    }
                }
            }
        }

        // A point noted in a model file ("# <tag> x y z", tools/art/cc0_town.py), in room space.
        bool NotePoint(GameObject root, string model, string tag, out Vector3 local)
        {
            local = default;
            if (!kit.models.TryGetValue(model, out var asset) || root.transform.childCount == 0) return false;
            int at = asset.text.IndexOf("# " + tag + " ", System.StringComparison.Ordinal);
            if (at < 0) return false;
            int from = at + tag.Length + 3;
            var parts = asset.text.Substring(from, asset.text.IndexOf('\n', at) - from).Split(' ');
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            // the loader flips z (OBJ is right-handed)
            var p = new Vector3(float.Parse(parts[0], ci), float.Parse(parts[1], ci), -float.Parse(parts[2], ci)) + root.transform.GetChild(0).localPosition;
            local = transform.InverseTransformPoint(root.transform.TransformPoint(p));
            return true;
        }

        // A turned shape (the bell): profile (radius, y) from the top down, n sides, scaled by k.
        static Mesh Lathe(Vector2[] profile, int n, float k)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j < profile.Length - 1; j++)
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    Vector3 P(Vector2 q, float a) => new Vector3(Mathf.Cos(a) * q.x, q.y, Mathf.Sin(a) * q.x) * k;
                    int b = v.Count;
                    v.Add(P(profile[j], a0)); v.Add(P(profile[j], a1)); v.Add(P(profile[j + 1], a1)); v.Add(P(profile[j + 1], a0));
                    t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                }
            return ProcMesh.Flat(v, t, "Bell");
        }

        // One mountain crest: a body from below the room up to a ridged noise line, and a snow cap over its peaks.
        // The valley's woods: soft round-canopy trees (the cave's) standing on a background band's ground.
        void Grove(BiomeGrove g, int salt)
        {
            if (!string.IsNullOrEmpty(g.scene) && g.scene != Def.scene) return;
            var slot = new BiomeSlot { slot = "grove", material = g.material, leaves = g.leaves, yawJitter = -1f, density = 1f };
            for (int k = 0; k < g.count; k++)
            {
                float x = Grid.W * Mathf.Lerp(g.xFrom, g.xTo, (k + 0.2f + 0.6f * R01(k, salt, 91)) / g.count);
                if (NearLandmark(x)) x += 2.5f;
                float z = BandDepth(g.band, 0.2f + 0.7f * R01(k, salt, 92));
                float h = Mathf.Lerp(g.minH, g.maxH, R01(k, salt, 93));
                string kind = g.kinds.Length > 0 ? g.kinds[k % g.kinds.Length] : "round";
                PutSlot(slot, "proc:" + kind, new Vector3(x, BandTop(g.band, x) - 0.6f, z), h, 0f, 700 + salt * 31 + k);
            }
        }

        /// <summary>A leafy bush at the foot of each street house (the Medio band). The vines under the eaves
        /// are the Medieval Village MegaKit's vines placed on the house models (tools/art/cc0_town.py).</summary>
        void HouseIvy()
        {
            if (!Def.sky || kit.biome == null || string.IsNullOrEmpty(kit.biome.ivy)) return;
            var ivy = M(kit.biome.ivy);
            var houses = new List<Transform>();
            for (int c = 0; c < transform.childCount; c++)
            {
                var t = transform.GetChild(c);
                if (!t.name.StartsWith("house-")) continue;
                if (t.localPosition.z < BandZ1[0] + 0.5f) houses.Add(t);
            }
            for (int h = 0; h < houses.Count; h++)
            {
                Bounds b = default; bool any = false;
                foreach (var r in houses[h].GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (!any) continue;
                var lo = transform.InverseTransformPoint(b.min); var hi = transform.InverseTransformPoint(b.max);
                float x0 = Mathf.Min(lo.x, hi.x), x1 = Mathf.Max(lo.x, hi.x), y0 = Mathf.Min(lo.y, hi.y), y1 = Mathf.Max(lo.y, hi.y), zf = Mathf.Min(lo.z, hi.z);
                bool left = R01(h, 1, 95) < 0.5f;
                // a bush at the foot of the front, the other side
                var foot = Put("IvyFoot", ProcMesh.Bush(seed * 13 + h, 0.9f + 0.4f * R01(h, 3, 95)), ivy, new Vector3(left ? x1 - 0.5f : x0 + 0.5f, y0 + 0.05f, zf - 0.2f), false);
                foot.transform.localScale = new Vector3(1f, 1f, 0.6f);
            }
        }

        void Ridge(BiomeRidge r, int salt)
        {
            float x0 = BackX0 - 10f, x1 = Grid.W - BackX0 + 10f, step = r.crowns > 0f ? 0.25f : 0.8f;
            int cols = Mathf.CeilToInt((x1 - x0) / step) + 1;
            var body = new List<Vector3>(); var snow = new List<Vector3>();
            for (int i = 0; i < cols; i++)
            {
                float x = x0 + i * step;
                float n1 = 1f - Mathf.Abs(ProcMesh.Noise3(new Vector3(x * r.freq, salt * 3.1f, 41f), seed));
                float n2 = 1f - Mathf.Abs(ProcMesh.Noise3(new Vector3(x * r.freq * 2.7f, salt * 1.7f, 43f), seed));
                float ground = BackBase(Mathf.Clamp(x, BackX0, Grid.W - BackX0));
                float top = ground + r.baseY + r.amp * Mathf.Pow(0.7f * n1 + 0.3f * n2, 1.6f);
                if (r.crowns > 0f)
                {
                    // a wooded crest: round crowns of uneven size side by side (the forest of the valley)
                    float cell = x / (r.crowns * 1.6f) + salt * 0.37f; int ci = Mathf.FloorToInt(cell);
                    float u = (cell - ci) * 2f - 1f, size = 0.6f + 0.6f * R01(ci, salt, 83);
                    top += r.crowns * size * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                }
                body.Add(new Vector3(x, ground - 12f, r.z)); body.Add(new Vector3(x, top, r.z));
                float line = ground + r.snowLine;
                float cap = top > line ? Mathf.Max(line, top - (top - line) * (0.55f + 0.3f * n2) - 0.15f) : top;
                snow.Add(new Vector3(x, cap, r.z - 0.06f)); snow.Add(new Vector3(x, top, r.z - 0.06f));
            }
            Mesh Strip(List<Vector3> v, string name)
            {
                var t = new List<int>();
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = i * 2, b = a + 2, c = a + 1, d = a + 3;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
                var m = new Mesh { name = name + "_" + Def.id };
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
            Put("Ridge" + salt, Strip(body, "Ridge"), M(r.material), default, false);
            if (!string.IsNullOrEmpty(r.snow)) Put("RidgeSnow" + salt, Strip(snow, "RidgeSnow"), M(r.snow), default, false);
        }

        // Material per group of a lab model: the biome's "lab.<group>", else dark wood.
        System.Func<string, Material> LabMap() => q => kit.mats.TryGetValue("lab." + q, out var m) ? m : M("lab.lab_wood");

        GameObject Prop(string name, Vector3 at, float height, float yaw, System.Func<string, Material> map) =>
            PutModelMapped(name, at, height, yaw, map);

        GameObject Prop(string name, Vector3 at, float height, float yaw, System.Func<string, Material> map, out GameObject go)
        { go = PutModelMapped(name, at, height, yaw, map); return go; }

        // Jars, books and flasks on a shelf's boards, each one different; the boards are found from the model's own
        // horizontal faces (tops of planks facing up).
        void ShelfLoad(GameObject shelf, Vector3 foot, float height, float width, int salt)
        {
            if (shelf == null) return;
            var boards = new List<float>();
            foreach (var mf in shelf.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh; var v = mesh.vertices; var n = mesh.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    if (n.Length != v.Length || n[i].y < 0.95f) continue;
                    float y = mf.transform.TransformPoint(v[i]).y - transform.position.y;
                    if (y < foot.y + 0.1f) continue;
                    bool known = false; foreach (var b in boards) if (Mathf.Abs(b - y) < 0.08f) known = true;
                    if (!known) boards.Add(y);
                }
            }
            boards.Sort();
            var map = LabMap();
            string[] items = { "lab-jar-round", "lab-books", "lab-jar-square", "lab-flask", "lab-books", "lab-jar-round", "lab-candle", "lab-bowl" };
            float[] sizes = { 0.36f, 0.22f, 0.3f, 0.26f, 0.2f, 0.28f, 0.22f, 0.12f };
            for (int b = 0; b < boards.Count; b++)
            {
                float gap = b + 1 < boards.Count ? boards[b + 1] - boards[b] : 0.6f;
                if (gap < 0.25f) continue;
                int count = 2 + (int)(R01(b, salt, 1) * 2.5f);
                for (int k = 0; k < count; k++)
                {
                    int pick = (int)(R01(b, k, salt) * items.Length) % items.Length;
                    float h = Mathf.Min(sizes[pick] * (0.8f + 0.45f * R01(k, b, salt + 1)), gap * 0.8f);
                    float x = foot.x - width * 0.38f + width * 0.76f * (k + 0.2f + 0.6f * R01(k, b, salt + 2)) / count;
                    Prop(items[pick], new Vector3(x, boards[b], foot.z - 0.05f), h, R01(k, b, salt + 3) * 90f - 45f, map);
                }
            }
        }

        // A wall lamp: an iron bracket and the candle lantern hanging from it, with warm light on the wall around it.
        void Lamp(Vector3 at, int k)
        {
            var iron = M("lab.lab_iron");
            var arm = Put("LampArm", PrologueArt.Bar(0.5f, 0.03f, 40 + k, flat: true), iron, at + new Vector3(0f, 0.05f, 0.2f), false);
            arm.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var lantern = PutModelMapped("lab-lantern", at + new Vector3(0f, -0.52f, -0.28f), 0.5f, 20f + k * 35f, LabMap());
            // its light on the wall: the lantern's own shape grown in the lamp's steps (luces-emisor), on the wall behind it
            SilhouetteGlow("LampGlow", lantern, "lamp", LampColor, WallLampK, 0.45f);
        }

        /// <summary>A wall lamp's light against a street lantern's; the lab's brazier and candles against their kinds'.</summary>
        const float WallLampK = 0.7f, LabFireK = 0.6f;

        // A ring set in the wall and a chain hanging from it, its last links lying on the floor.
        void WallChain(Vector3 ring, float len, int k)
        {
            var iron = M("lab.lab_iron");
            var r = Put("WallRing", PrologueArt.Link(0.26f, 0.035f), iron, ring, false);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            int n = Mathf.CeilToInt(len / 0.16f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                var p = ring + new Vector3(Mathf.Sin(t * 2.2f + k) * 0.08f * t, -0.1f - t * len, -0.05f - 0.25f * t * t);
                var link = Put("WallLink", PrologueArt.Link(0.2f, 0.028f), iron, p, false);
                link.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 90f + (R01(i, k, 5) - 0.5f) * 14f);
            }
        }

        // The window: a deep stone reveal, a sill, three forged bars and the night sky with the moon beyond.
        void BuildLabWindow(Rect w, bool skylight = false)
        {
            var reveal = M("labStoneB");
            Put("Sill", Box(w.width + 0.4f, 0.16f, 0.5f), reveal, new Vector3(w.center.x, w.yMin - 0.08f, LabWallZ - 0.1f), false);
            Put("Lintel", Box(w.width + 0.3f, 0.22f, 0.45f), reveal, new Vector3(w.center.x, w.yMax + 0.11f, LabWallZ - 0.05f), false);
            var iron = M("lab.lab_iron");
            for (int i = 0; i < 3; i++)
            {
                var bar = Put("WinBar", PrologueArt.Bar(w.height + 0.2f, 0.035f, 60 + i), iron,
                    new Vector3(w.xMin + w.width * (i + 1) / 4f, w.yMin - 0.1f, LabWallZ + 0.05f), false);
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, (R01(i, 3, 61) - 0.5f) * 3f);
            }
            Put(skylight ? "Skylight" : "NightSky", Quad(w.width + 1.2f, w.height + 1.2f), M("labNight"), new Vector3(w.center.x, w.center.y, LabWallZ + 1.2f), false);
            if (skylight)
            {
                // the moon's glow just past the skylight's edge (the beam itself is the story's, night shots only)
                if (kit.moon != null) Put("SkyMoon", Disc(0.22f, 16), kit.moon, new Vector3(w.center.x + 0.25f, w.yMax - 0.35f, LabWallZ + 1.1f), false);
                return;
            }
            if (kit.moon != null) Put("WinMoon", Disc(0.3f, 16), kit.moon, new Vector3(w.center.x + 0.4f, w.yMax - 0.6f, LabWallZ + 1.1f), false);
            for (int i = 0; i < 7; i++)
                Put("WinStar", Quad(0.06f, 0.06f), kit.drip, new Vector3(w.xMin + w.width * R01(i, 1, 63), w.yMin + 0.5f + (w.height - 0.6f) * R01(i, 2, 63), LabWallZ + 1.15f), false);
            // cold moonlight falling through the window onto the floor
            var shaft = new Material(kit.shaft);
            shaft.SetColor("_Color", Nucleo.Rendering.NucleoPalette.Hex("9fb4e8").linear); shaft.SetFloat("_Intensity", 0.1f);
            var s = Put("MoonShaft", ShaftQuad(w.width * 0.9f, w.center.y - 2f + 0.4f), shaft, new Vector3(w.center.x, w.center.y, LabWallZ - 0.3f), false);
            s.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        }

        // A light shaft quad hanging down from its origin (uv.y 0 at the source).
        static Mesh ShaftQuad(float w, float len)
        {
            var m = new Mesh { name = "Shaft" };
            m.vertices = new[] { new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0), new Vector3(-w * 0.8f, -len, 0), new Vector3(w * 0.8f, -len, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        static Mesh Box(float w, float h, float d)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            BevelBlock(v, t, new Vector3(-w / 2, -h / 2, -d / 2), new Vector3(w / 2, h / 2, d / 2), 0.03f);
            return ProcMesh.Flat(v, t, "Box");
        }

        // A bevelled block: front face inset by the bevel, four slanted edges, back left open (it is set into a wall).
        static void BevelBlock(List<Vector3> v, List<int> t, Vector3 min, Vector3 max, float bev)
        {
            float zf = min.z, zb = max.z;
            Vector3 a = new(min.x, min.y, zf + bev), b = new(min.x, max.y, zf + bev), c = new(max.x, max.y, zf + bev), d = new(max.x, min.y, zf + bev);
            Vector3 fa = new(min.x + bev, min.y + bev, zf), fb = new(min.x + bev, max.y - bev, zf), fc = new(max.x - bev, max.y - bev, zf), fd = new(max.x - bev, min.y + bev, zf);
            Vector3 ba = new(min.x, min.y, zb), bb = new(min.x, max.y, zb), bc = new(max.x, max.y, zb), bd = new(max.x, min.y, zb);
            void Q(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { int i = v.Count; v.Add(p); v.Add(q); v.Add(r); v.Add(s); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            Q(fa, fb, fc, fd);                       // front
            Q(a, b, fb, fa); Q(fd, fc, c, d);        // left, right bevels
            Q(fb, b, c, fc); Q(a, fa, fd, d);        // top, bottom bevels
            Q(ba, bb, b, a); Q(d, c, bc, bd);        // sides back to the wall
            Q(b, bb, bc, c); Q(ba, a, d, bd);
        }

        /// <summary>Masonry: share of blocks that take two courses (a big stone among the courses; salas-flojas-3).</summary>
        const float BigStoneShare = 0.16f;

        /// <summary>
        /// Stone courses over every cell where <paramref name="solid"/> holds, from (x0, y0) to (x1, y1), front face at
        /// <paramref name="z"/>: rows of clearly irregular height, blocks of varied width set a little in or out, some big stones taking two
        /// rows, each one its own
        /// of <paramref name="variants"/> materials (submeshes), so no two neighbours repeat.
        /// </summary>
        Mesh Masonry(System.Func<float, float, bool> solid, int x0, int y0, int x1, int y1, float z, float course, int salt, int variants)
        {
            var verts = new List<Vector3>(); var subs = new List<int>[variants];
            for (int i = 0; i < variants; i++) subs[i] = new List<int>();
            var tmpV = new List<Vector3>(); var tmpT = new List<int>();
            // the courses first (their heights), so a big stone can span two of them
            var rowY = new List<float>(); var rowH = new List<float>();
            for (float yy = y0; yy < y1; )
            {
                // courses of clearly different height (0.6-1.35 of the course; salas-flojas-3: at 0.75-1.25 the lab's walls
                // read as a regular brick grid)
                float hh = course * (0.6f + 0.75f * R01(rowY.Count, salt, 1));
                rowY.Add(yy); rowH.Add(hh); yy += hh;
            }
            // x spans of the course above already taken by a big stone of this one
            var taken = new List<Vector2>(); var takenNext = new List<Vector2>();
            for (int row = 0; row < rowY.Count; row++)
            {
                float y = rowY[row], h = rowH[row];
                float x = x0 - R01(row, salt, 2) * 0.6f; int col = 0;
                while (x < x1)
                {
                    // skip the part of this course a big stone from below already fills
                    bool skipped = false;
                    foreach (var t in taken) if (x >= t.x - 0.01f && x < t.y) { x = t.y; skipped = true; break; }
                    if (skipped) continue;
                    float w = course * (1.0f + 1.9f * R01(col, row, salt));
                    float xa = x, xb = x + w;
                    // never run into a big stone further along the course
                    foreach (var t in taken) if (t.x > xa && t.x < xb) xb = t.x;
                    // a big stone: now and then a block takes this course and the next (ashlar set among the courses)
                    bool big = row + 1 < rowY.Count && xb - xa > course * 1.1f && R01(col, row, salt + 9) < BigStoneShare;
                    float bh = big ? h + rowH[row + 1] : h;
                    // only where the whole block is solid: sample its corners and middle
                    float cy = y + bh * 0.5f;
                    bool ok = solid(xa + 0.05f, cy) && solid(xb - 0.05f, cy) && solid((xa + xb) * 0.5f, y + 0.05f) && solid((xa + xb) * 0.5f, y + bh - 0.05f);
                    if (!ok && big) { big = false; bh = h; cy = y + h * 0.5f; ok = solid(xa + 0.05f, cy) && solid(xb - 0.05f, cy) && solid((xa + xb) * 0.5f, y + 0.05f) && solid((xa + xb) * 0.5f, y + h - 0.05f); }
                    if (!ok && xb - xa > course * 1.2f)
                    {
                        // try a half block before giving up (edges of openings)
                        xb = x + (xb - xa) * 0.5f;
                        ok = solid(xa + 0.05f, cy) && solid(xb - 0.05f, cy) && solid((xa + xb) * 0.5f, y + 0.05f) && solid((xa + xb) * 0.5f, y + h - 0.05f);
                    }
                    if (xb <= xa + 0.05f) { x = xa + 0.05f; continue; }
                    if (ok)
                    {
                        const float gap = 0.035f;
                        float jz = (R01(col, row, salt + 3) - 0.5f) * 0.06f;
                        float sag = (R01(col, row, salt + 4) - 0.5f) * 0.04f;
                        tmpV.Clear(); tmpT.Clear();
                        BevelBlock(tmpV, tmpT, new Vector3(xa + gap, y + gap + sag, z + jz), new Vector3(xb - gap, y + bh - gap + sag, z + 0.3f), 0.04f + 0.03f * R01(col, row, salt + 5));
                        int sub = (int)(R01(col, row, salt + 6) * variants) % variants;
                        int b = verts.Count;
                        // tilt the face a hair so the toon light gives each block its own value
                        var tilt = Quaternion.Euler((R01(col, row, salt + 7) - 0.5f) * 6f, (R01(col, row, salt + 8) - 0.5f) * 8f, 0f);
                        var c = new Vector3((xa + xb) * 0.5f, y + bh * 0.5f, z);
                        foreach (var p in tmpV) verts.Add(c + tilt * (p - c));
                        foreach (var i in tmpT) subs[sub].Add(b + i);
                        if (big) takenNext.Add(new Vector2(xa, xb));
                    }
                    x = xb; col++;
                }
                taken = takenNext; takenNext = new List<Vector2>();
            }
            // flat shading: every triangle its own vertices
            var fv = new List<Vector3>(); var ft = new List<int>[variants];
            for (int s = 0; s < variants; s++)
            {
                ft[s] = new List<int>();
                foreach (var i in subs[s]) { ft[s].Add(fv.Count); fv.Add(verts[i]); }
            }
            var mesh = new Mesh { name = "Masonry_" + Def.id, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(fv); mesh.subMeshCount = variants;
            for (int s = 0; s < variants; s++) mesh.SetTriangles(ft[s], s);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
