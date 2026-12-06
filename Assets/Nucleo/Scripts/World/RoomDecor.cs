using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Set dressing a room asks for by name (RoomDef.decor, written by tools/design/salas_*.py save(decor=...)); no
    /// gameplay. "mural": the giant people's glyph mural in the back wall (G9's shrine, G1's hideout; la-grieta.md GD1,
    /// GD6). "vista": the lookout's view of the forest far below (G12, la-grieta.md GD4): the back of the room falls away
    /// into a deep hollow where grey mushrooms and the Heart's dim amber light wait, the first promise of the Bosque Hundido.
    /// "nido" (B5) and "flores" (B6): what the healed Heart changes (bosque-hundido-m3.md BD1/BD4, <see cref="HeartBloom"/>).
    /// </summary>
    public sealed partial class RoomView
    {
        void BuildDecor(GameState state)
        {
            if (Def.decor == null) return;
            foreach (var d in Def.decor)
            {
                var at = new Vector3(d.x + 0.5f, Grid.H - 1 - d.row + 0.5f, 0f);
                switch (d.kind)
                {
                    case "mural":
                    {
                        // a standing stone, not a slab in mid-air: where the back wall is open (fog and trees behind) the
                        // mural stands on the floor under its cell with its foot buried (nivel-de-estilo.md, rule 4)
                        const float muralWidth = 4.2f, muralHeight = muralWidth * 0.62f, buried = 0.35f;
                        float foot = GroundBelow(d.x, Grid.H - 1 - d.row);
                        GlyphArt.Mural(transform, kit.rock, kit.glyph, new Vector3(at.x, foot + muralHeight * 0.5f - buried, ZBack - 0.35f), muralWidth, seed + d.x * 7 + d.row);
                        break;
                    }
                    case "vista":
                        BuildVista(at);
                        break;
                    case "nido":
                        BuildNest(at, state);
                        break;
                    case "flores":
                        BuildHeartFlowers(at, state);
                        break;
                    case "torre":
                        BuildTowerInside();
                        break;
                    case "ventanas":
                        BuildWindows(at);
                        break;
                    case "ventana":
                        BuildLakeWindow(state); // L14, the lake window (RoomView.Window.cs)
                        break;
                    default:
                        Debug.LogWarning($"[Room] {Def.id}: unknown decor '{d.kind}'");
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ the lookout (G12)
        // The back of the lookout falls away: the back floor behind the room sinks VistaDrop m over VistaHalf m each side
        // of the decor's x (soft edges), and the generic trees and rock masses keep out of it, so from the lookout floor
        // one sees over the lip into a deep, hazy hollow: the Bosque Hundido, grey and dead, with the Heart's dim amber
        // light glowing among the mushrooms. Their stems go down out of sight behind the floor: they stand far below.
        const float VistaDrop = 10f, VistaHalf = 12f;

        /// <summary>How far the back floor sinks at room x for a "vista" decor (0 elsewhere).</summary>
        float VistaLowering(float x)
        {
            if (Def.decor == null) return 0f;
            float best = 0f;
            foreach (var d in Def.decor)
            {
                if (d.kind != "vista") continue;
                float dx = Mathf.Abs(x - (d.x + 0.5f));
                float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VistaHalf - 5f, VistaHalf, dx));
                best = Mathf.Max(best, k * VistaDrop);
            }
            return best;
        }

        bool InVista(float x) => VistaLowering(x) > VistaDrop * 0.3f;

        // The view itself, at cell centre `at` (the middle of the lookout floor): grey dead mushrooms of every size rising
        // from the sunken floor at three depths, caps just over the lip, and the Heart's amber glow low among them.
        void BuildVista(Vector3 at)
        {
            var root = new GameObject("Vista").transform;
            root.SetParent(transform, false);
            float lip = at.y - 0.5f; // the lookout floor's top
            // the Heart: a wide dim halo and a smaller warmer core, low and a little right of the centre, deep in the haze
            var halo = new Material(kit.shaft);
            // mode 2 = soft blob: as motes (mode 1) the halo was a 20 m sheet of orange dots over the grey caps
            halo.SetColor("_Color", NucleoPaletteHex("d97a3e").linear); halo.SetFloat("_Intensity", 0.5f); halo.SetFloat("_Mote", 2f);
            Put("HeartHalo", Quad(20f, 11f), halo, new Vector3(at.x + 3f, lip + 0.2f, 13.5f), false).transform.SetParent(root, true);
            var core = new Material(kit.shaft);
            core.SetColor("_Color", NucleoPaletteHex("f5b45c").linear); core.SetFloat("_Intensity", 0.55f); core.SetFloat("_Mote", 0.6f);
            Put("HeartCore", Quad(7f, 4.5f), core, new Vector3(at.x + 3.5f, lip - 0.6f, 13f), false).transform.SetParent(root, true);
            // grey, dead mushrooms (one lathe mesh each: stem and cap are one silhouette); no two alike in size, lean or turn
            var grey = new Material(kit.cracked);
            // dead grey flesh, like the dead mushrooms of the forest: no amber light in its cracks (in the haze it broke
            // into orange stipple all over the caps) and no moss (its threshold breaks into a checker pattern)
            grey.SetFloat("_CrackGlow", 0f); grey.SetFloat("_MossAmount", 0f);
            const int count = 11;
            for (int k = 0; k < count; k++)
            {
                float r = k / (float)(count - 1);
                float x = at.x - VistaHalf + 3f + r * (VistaHalf * 2f - 6f) + ProcMesh.Hash(k, 1, 33, seed) * 1.4f;
                float z = 5.5f + 6.5f * Mathf.Abs(ProcMesh.Hash(k, 2, 33, seed));
                float foot = BackFloorAt(x, z) - 0.4f;
                // the cap top lands somewhere from just under the lip to a few metres over it (the nearer, the lower)
                float top = lip - 0.8f + (z - 5.5f) * 0.35f + 3.2f * Mathf.Abs(ProcMesh.Hash(k, 3, 33, seed));
                float h = Mathf.Clamp(top - foot, 4f, 15f);
                float cap = Mathf.Min(3.4f, h * (0.24f + 0.12f * Mathf.Abs(ProcMesh.Hash(k, 4, 33, seed))));
                var m = Put("GreyMushroom", MushroomLathe(seed + k * 17, h, cap), grey, new Vector3(x, foot, z), false);
                m.transform.localRotation = Quaternion.Euler(0, k * 47f, ProcMesh.Hash(k, 6, 33, seed) * 9f);
                m.transform.SetParent(root, true);
            }
        }

        // ------------------------------------------------------------------ the Heart's bloom (B5, B6)
        // The swarm's nest on B5's mound, at cell centre `at` (the mound's top): egg sacs of violet crust of every size,
        // half sunk in the mound, with a sick violet glow. Healed: the sacs go grey and sag, the glow goes out, flowers
        // open between them and a soft warm light settles on the mound.
        void BuildNest(Vector3 at, GameState state)
        {
            var root = new GameObject("Nest").transform;
            root.SetParent(transform, false);
            var bloom = root.gameObject.AddComponent<HeartBloom>();
            bloom.State = state;
            float top = at.y - 0.5f;
            const int sacs = 9;
            for (int k = 0; k < sacs; k++)
            {
                float hx = ProcMesh.Hash(k, 1, 71, seed), hz = Mathf.Abs(ProcMesh.Hash(k, 2, 71, seed)), hs = Mathf.Abs(ProcMesh.Hash(k, 3, 71, seed));
                // round the mound top and down its shoulders, behind the play plane (the altar and the swarm stay clear)
                float x = at.x - 4f + k * 1.0f + hx * 0.4f;
                float w = 0.45f + 0.55f * hs, h = w * (1.2f + 0.6f * Mathf.Abs(ProcMesh.Hash(k, 4, 71, seed)));
                var sac = Put("NestSac", ProcMesh.Rock(seed + 300 + k * 11, new Vector3(w, h, w * 0.9f), 1, 0.12f, 0.35f), kit.crustGem,
                    new Vector3(x, GroundAt(x) + h * 0.3f, 0.5f + hz * 1.1f), false);
                sac.transform.localRotation = Quaternion.Euler(0f, k * 53f, hx * 14f);
                sac.transform.SetParent(root, true);
                bloom.Settle(sac.transform, new Vector3(1.08f, 0.62f, 1.08f));
                bloom.Calm(sac.GetComponent<Renderer>(), kit.dormant);
            }
            // the sick glow over the sacs, and the warm light that replaces it
            var sick = new Material(kit.shaft);
            sick.SetColor("_Color", NucleoPaletteHex("9c3c9e").linear); sick.SetFloat("_Mote", 1.4f);
            Put("NestGlow", Quad(9f, 5f), sick, new Vector3(at.x, top + 1.2f, 1.9f), false).transform.SetParent(root, true);
            bloom.Light(sick, 0.32f, 0f);
            var warm = new Material(kit.shaft);
            warm.SetColor("_Color", NucleoPaletteHex("f2d27a").linear); warm.SetFloat("_Mote", 1.8f);
            Put("NestWarm", Quad(10f, 6f), warm, new Vector3(at.x, top + 1.6f, 1.9f), false).transform.SetParent(root, true);
            bloom.Light(warm, 0f, 0.22f);
            Flowers(root, bloom, at.x - 4.6f, at.x + 4.6f, x => GroundAt(x), 11, 0.3f, 1.5f, 72);
        }

        // B6: flowers that open on the floor round the heart, at cell centre `at` (the heart's foot), and a soft warm light.
        void BuildHeartFlowers(Vector3 at, GameState state)
        {
            var root = new GameObject("HeartFlowers").transform;
            root.SetParent(transform, false);
            var bloom = root.gameObject.AddComponent<HeartBloom>();
            bloom.State = state; bloom.FlowerStart = 1.2f;
            float floor = at.y - 0.5f;
            var warm = new Material(kit.shaft);
            warm.SetColor("_Color", NucleoPaletteHex("f5b45c").linear); warm.SetFloat("_Mote", 2f);
            Put("HeartWarm", Quad(16f, 9f), warm, new Vector3(at.x, floor + 3.5f, 2.2f), false).transform.SetParent(root, true);
            bloom.Light(warm, 0f, 0.3f);
            Flowers(root, bloom, at.x - 7.5f, at.x + 7.5f, x => GroundAt(x), 18, -1.3f, 1.5f, 73);
        }

        // Flowers between x0 and x1 standing on ground(x), z from z0 to z1, each a different model, size and turn;
        // the nearest to the middle open first.
        void Flowers(Transform root, HeartBloom bloom, float x0, float x1, System.Func<float, float> ground, int count, float z0, float z1, int salt)
        {
            var slot = Slot("play.accents");
            if (slot.models == null || slot.models.Length == 0) return;
            float mid = (x0 + x1) * 0.5f;
            for (int k = 0; k < count; k++)
            {
                float x = Mathf.Lerp(x0, x1, (k + 0.5f + ProcMesh.Hash(k, 1, salt, seed) * 0.4f) / count);
                float z = Mathf.Lerp(z0, z1, Mathf.Abs(ProcMesh.Hash(k, 2, salt, seed)));
                float h = 0.4f + 0.45f * Mathf.Abs(ProcMesh.Hash(k, 3, salt, seed));
                var f = PutModelMapped(slot.models[(k * 7 + salt) % slot.models.Length], new Vector3(x, ground(x) - 0.05f, z), h, k * 67f + salt, MapFor(slot));
                if (f == null) continue;
                f.transform.SetParent(root, true);
                bloom.Grow(f.transform, Mathf.Abs(x - mid) / Mathf.Max(1f, x1 - mid) * 1.6f + Mathf.Abs(ProcMesh.Hash(k, 4, salt, seed)) * 0.3f);
            }
        }

        // ------------------------------------------------------------------ inside the Wind Tower (K6, K8; La Cornisa)
        // The biome slots stand on floors, so a 70 m shaft stayed bare above its foot. "torre": the tower's own masonry up
        // its whole height, behind the play plane. Against each wall one continuous carved column (one piece, no joints:
        // a stack of one column per storey read as stacked clones): it rises from the floor to a broken top, and above a
        // gap where its middle fell, its upper part still hangs from the vault, broken below. Each side breaks at its own
        // height. Arrow slits on the back wall throw slanting shafts of cold dusk light across the tower. Model and
        // material come from the room scene's "mid.trees" slot (pillar-stone, towerStone in Biomes/cornisa.json
        // "mid.trees@torre").
        const float TowerStorey = 8f, ColumnShaft = 1.05f;
        /// <summary>Radius (m) of a procedural tower column (mid.trees@torre "proc:column").</summary>
        const float TowerColumnRadius = 0.62f;

        void BuildTowerInside()
        {
            var root = new GameObject("TowerInside").transform;
            root.SetParent(transform, false);
            var stone = Slot("mid.trees");
            string model = Pick(stone, 0);
            float vault = Grid.H + 0.5f;
            for (int side = 0; side < 2; side++)
            {
                float x = (side == 0 ? 2.4f : Grid.W - 2.4f) + ProcMesh.Hash(side, 1, 93, seed) * 0.3f;
                float z = 3.4f + side * 0.5f;
                // where it broke: the left high, the right low (never level with each other), and how much fell
                float brk = Grid.H * (side == 0 ? 0.5f : 0.3f) + Grid.H * 0.1f * H01(side, 2, 94);
                float gap = 5f + 4f * H01(side, 3, 94);
                TowerColumn(root, model, stone, new Vector3(x, -0.1f, z), brk, side * 90f + 12f, false, side * 2);
                if (vault - brk - gap > 3f)
                    TowerColumn(root, model, stone, new Vector3(x, vault, z), vault - brk - gap, side * 90f + 40f, true, side * 2 + 1);
            }
            // the stumps of the inner colonnade at the foot, deeper in, each broken at its own height
            for (int k = 0; k < 2; k++)
            {
                float x = Grid.W * (0.3f + 0.4f * k) + ProcMesh.Hash(k, 1, 96, seed) * 0.8f;
                TowerColumn(root, model, stone, new Vector3(x, -0.1f, 6.2f + 0.4f * k), 4.5f + 5f * H01(k, 2, 96), k * 50f + 25f, false, 10 + k);
            }
            // arrow slits: every other storey, on alternate sides, a thin cold glow in the back wall and its shaft
            int storeys = Mathf.CeilToInt(Grid.H / TowerStorey);
            for (int s = 1; s < storeys; s += 2)
            {
                bool left = (s / 2) % 2 == 0;
                float y = s * TowerStorey + 4.2f;
                // a slit on a landing's edge read as a lamp stuck to the rock: take the other wall, or leave it out
                if (!SlitClear(left ? 5.2f : Grid.W - 5.2f, y)) left = !left;
                if (!SlitClear(left ? 5.2f : Grid.W - 5.2f, y)) continue;
                Slit(root, left ? 5.2f : Grid.W - 5.2f, y, left ? 28f : -28f, 14f);
            }
        }

        // "ventanas" (K2, the hermitage cut in the cliff): two narrow windows in the back wall either side of cell centre
        // `at`, their cold dusk shafts leaning in towards the middle of the room.
        void BuildWindows(Vector3 at)
        {
            var root = new GameObject("Windows").transform;
            root.SetParent(transform, false);
            for (int side = -1; side <= 1; side += 2)
                Slit(root, at.x + side * 5.5f, at.y, side * -24f, 9f);
        }

        /// <summary>No rock within a cell or two of a slit at room (x, y), so its glow shows on the back wall.</summary>
        bool SlitClear(float x, float y)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -2; dy <= 2; dy++)
                    if (IsRock(Grid.At(Mathf.FloorToInt(x) + dx, Mathf.FloorToInt(y) + dy))) return false;
            return true;
        }

        // One arrow slit at room (x, y): a bright core, its glow, and a long faint shaft falling from it at `lean` degrees.
        void Slit(Transform root, float x, float y, float lean, float len)
        {
            var glow = new Material(kit.shaft);
            glow.SetColor("_Color", NucleoPaletteHex("e8c49c").linear); glow.SetFloat("_Intensity", 0.6f); glow.SetFloat("_Mote", 2f);
            Put("SlitGlow", Quad(0.9f, 3.2f), glow, new Vector3(x, y, 7.5f), false).transform.SetParent(root, true);
            var core = new Material(kit.shaft);
            core.SetColor("_Color", NucleoPaletteHex("fffbe3").linear); core.SetFloat("_Intensity", 0.9f); core.SetFloat("_Mote", 4f);
            Put("Slit", Quad(0.28f, 2.2f), core, new Vector3(x, y, 7.4f), false).transform.SetParent(root, true);
            var ray = new Material(kit.shaft);
            ray.SetColor("_Color", NucleoPaletteHex("e8c49c").linear); ray.SetFloat("_Intensity", 0.12f);
            const float width = 1.1f;
            var m = new Mesh { name = "SlitRay" };
            m.vertices = new[] { new Vector3(-width / 2, 0, 0), new Vector3(width / 2, 0, 0), new Vector3(-width * 1.4f, -len, 0), new Vector3(width * 1.4f, -len, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            m.bounds = new Bounds(new Vector3(0, -len / 2, 0), new Vector3(width * 3, len, 1));
            var r = Put("SlitShaft", m, ray, new Vector3(x, y + 1f, 6.5f), false);
            r.transform.localRotation = Quaternion.Euler(0, 0, lean);
            r.transform.SetParent(root, true);
        }

        // Fractions of the column model's height (pillar-stone: plinth and base mouldings below ShaftFrom, the plain shaft
        // up to ShaftTo, the capital above).
        const float ShaftFrom = 0.44f, ShaftTo = 0.9f;

        /// <summary>One carved column of <paramref name="length"/> m in one piece: the model's base kept at its own size,
        /// its plain shaft stretched to the length (so no joint shows anywhere), its capital gone and a jagged lump of
        /// broken stone at the break. Standing on <paramref name="foot"/>, or hanging from it (base in the vault, broken
        /// end down).</summary>
        void TowerColumn(Transform root, string model, BiomeSlot slot, Vector3 foot, float length, float yaw, bool hanging, int salt)
        {
            if (model == "proc:column")
            {
                // a round worn column of the stone people (ProcMesh.RuinColumn, smooth shaft, broken top): the kit's square
                // pillar with its notched mouldings read as stacked boxes up the tower (salas-flojas-2, K6/K8)
                var rc = Put(hanging ? "TowerColumnHanging" : "TowerColumn", ProcMesh.RuinColumn(seed * 7 + salt * 13 + 5, length, TowerColumnRadius),
                    M(slot.material), foot, false);
                rc.transform.SetParent(root, true);
                rc.transform.localRotation = Quaternion.Euler(hanging ? 180f : 0f, yaw, 0f);
                return;
            }
            var mesh = ColumnMesh(model, length, out float scale, out float shaftHalf);
            if (mesh == null) return;
            var map = MapFor(slot);
            var go = new GameObject(hanging ? "TowerColumnHanging" : "TowerColumn");
            go.transform.SetParent(root, false);
            go.transform.localPosition = foot;
            go.transform.localRotation = Quaternion.Euler(hanging ? 180f : 0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            var parts = kit.parsed[model];
            var mats = new Material[mesh.subMeshCount];
            for (int k = 0; k < mats.Length; k++) mats[k] = map(k < parts[0].Materials.Count ? parts[0].Materials[k] : "");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the break: an irregular lump of the same stone, a little wider than the shaft, leaning, sunk into the end
            float w = shaftHalf * 2f * scale;
            // (an unsubdivided rock: few big facets, so the break reads sharp, not a rounded cap)
            var lump = ProcMesh.Rock(seed + 700 + salt * 13, new Vector3(w * 1.2f, w * (0.9f + 0.6f * H01(salt, 1, 95)), w * 1.1f), 0, 0.45f);
            float end = foot.y + (hanging ? -length : length);
            var l = Put("ColumnBreak", lump, mats[0], new Vector3(foot.x + (H01(salt, 2, 95) - 0.5f) * w * 0.3f, end, foot.z), false);
            l.transform.localRotation = Quaternion.Euler((H01(salt, 3, 95) - 0.5f) * 40f, salt * 67f, (H01(salt, 4, 95) - 0.5f) * 50f);
            l.transform.SetParent(root, true);
        }

        /// <summary>The slot's column model as one mesh <paramref name="length"/> m tall once scaled by
        /// <paramref name="scale"/> (set so the shaft is ColumnShaft m wide): base unchanged, shaft stretched, capital
        /// dropped. Null for a missing model.</summary>
        Mesh ColumnMesh(string model, float length, out float scale, out float shaftHalf)
        {
            scale = 1f; shaftHalf = 0f;
            if (string.IsNullOrEmpty(model) || !kit.models.TryGetValue(model, out TextAsset asset)) return null;
            if (!kit.parsed.TryGetValue(model, out var parts)) { parts = ObjLoader.Load(asset.text, model); kit.parsed[model] = parts; }
            var src = parts[0].Mesh;
            Bounds b = src.bounds;
            float L = b.size.y, y0 = ShaftFrom * L, y1 = ShaftTo * L, eps = L * 0.01f;
            var sv = src.vertices; var sn = src.normals;
            // the shaft's half width: the innermost vertex of the ring at the shaft's top (the capital's rim is wider)
            shaftHalf = float.MaxValue;
            foreach (var p in sv)
                if (Mathf.Abs(p.y - b.min.y - y1) <= eps) shaftHalf = Mathf.Min(shaftHalf, Mathf.Max(Mathf.Abs(p.x - b.center.x), Mathf.Abs(p.z - b.center.z)));
            if (shaftHalf == float.MaxValue || shaftHalf <= 0f) shaftHalf = b.extents.x * 0.6f;
            scale = ColumnShaft * 0.5f / shaftHalf;
            float k = Mathf.Max(0.05f, (length / scale - y0) / (y1 - y0));
            var v = new Vector3[sv.Length];
            for (int i = 0; i < sv.Length; i++)
            {
                float y = sv[i].y - b.min.y;
                float ny = y <= y0 ? y : y0 + (Mathf.Min(y, y1) - y0) * k;
                v[i] = new Vector3(sv[i].x - b.center.x, ny, sv[i].z - b.center.z);
            }
            var m = new Mesh { name = "Column_" + model };
            m.vertices = v;
            if (sn != null && sn.Length == sv.Length) m.normals = sn;
            m.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s); var keep = new List<int>(t.Length);
                for (int i = 0; i < t.Length; i += 3)
                {
                    // drop the capital: anything above the shaft, and the capital's underside (flat at the shaft top,
                    // wider than the shaft)
                    bool above = false, allTop = true, anyWide = false;
                    for (int c = 0; c < 3; c++)
                    {
                        var p = sv[t[i + c]]; float y = p.y - b.min.y;
                        above |= y > y1 + eps;
                        allTop &= Mathf.Abs(y - y1) <= eps;
                        anyWide |= Mathf.Max(Mathf.Abs(p.x - b.center.x), Mathf.Abs(p.z - b.center.z)) > shaftHalf + eps;
                    }
                    if (above || (allTop && anyWide)) continue;
                    keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
                }
                m.SetTriangles(keep, s);
            }
            m.RecalculateBounds();
            return m;
        }

        static Color NucleoPaletteHex(string hex) => Nucleo.Rendering.NucleoPalette.Hex(hex);

        /// <summary>A mushroom as a single revolved silhouette (stem flaring into a drooping cap), flat shaded.</summary>
        static Mesh MushroomLathe(int seed, float height, float capRadius)
        {
            // profile (radius, y) from the foot up to the cap's top
            var prof = new List<Vector2>
            {
                new(capRadius * 0.16f, 0f), new(capRadius * 0.12f, height * 0.35f), new(capRadius * 0.11f, height * 0.62f),
                new(capRadius * 0.7f, height * 0.7f), new(capRadius, height * 0.66f), new(capRadius * 0.92f, height * 0.8f),
                new(capRadius * 0.6f, height * 0.94f), new(0.01f, height),
            };
            const int sides = 9;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < prof.Count; i++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, wob = 1f + 0.08f * ProcMesh.Hash(i, s, 5, seed);
                    v.Add(new Vector3(Mathf.Cos(a) * prof[i].x * wob, prof[i].y, Mathf.Sin(a) * prof[i].x * wob));
                }
            for (int i = 0; i + 1 < prof.Count; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            return ProcMesh.Flat(v, t, "MushroomLathe");
        }
    }
}
