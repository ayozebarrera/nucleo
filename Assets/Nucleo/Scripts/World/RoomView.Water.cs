using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Deep water of a room (design/zonas/lagos-turquesa.md, LD11 letters): clean water '~', gentle current
    /// '{', strong currents '^' '&lt;' '&gt;', and murky water 'w' once AGUA purified it (LD3). Water cells are not
    /// solid; the giant asks <see cref="WaterAt"/> each step. The look is a translucent turquoise glow with a bright
    /// surface line and drifting streaks on the currents (agua.json look values, biome water colour).</summary>
    public sealed partial class RoomView
    {
        readonly HashSet<Vector2Int> openedWater = new();
        GameObject waterGo;
        // the water that clears (mundo-vivo.md A.2): its materials and their clear values, and how clear it is now
        readonly List<(Material m, Color color, Vector4 caustic)> waterLayers = new();
        Material waterShadeMat; Color waterShadeTint; float waterShadeK;
        LivingWaterDef waterClears; float waterClarity = 1f;

        /// <summary>How clear the deep water is (0 murky, 1 clear; mundo-vivo.md A.2). Only where mundo-vivo.json's
        /// water.where lists the room or its zone; elsewhere setting it does nothing.</summary>
        public float WaterClarity
        {
            get => waterClarity;
            set { waterClarity = Mathf.Clamp01(value); ApplyWaterClarity(); }
        }

        /// <summary>The murky/clear data of this room (set before the build), or null: the water never changes.</summary>
        public void SetWaterClears(LivingWaterDef def, float clarity) { waterClears = def; waterClarity = Mathf.Clamp01(clarity); }

        void ApplyWaterClarity()
        {
            if (waterClears == null) return;
            float k = waterClarity;
            var mud = ColorUtility.TryParseHtmlString("#" + waterClears.murkyTint, out var mc) ? mc : new Color(0.3f, 0.35f, 0.23f);
            float caustic = Mathf.Lerp(waterClears.murkyCaustics, waterClears.clearCaustics, k);
            float mudK = waterClears.murkyTintK * (1f - k);
            foreach (var (m, color, cv) in waterLayers)
            {
                if (m == null) continue;
                var c = Color.Lerp(color, mud, mudK); c.a = color.a;
                m.SetColor("_Color", c);
                m.SetVector("_WaterCaustic", new Vector4(cv.x * caustic, cv.y, cv.z, cv.w));
            }
            if (waterShadeMat != null)
            {
                float sk = Mathf.Clamp01(waterShadeK * Mathf.Lerp(waterClears.murkyShade, waterClears.clearShade, k));
                waterShadeMat.SetColor("_Color", Color.Lerp(Color.white, Color.Lerp(waterShadeTint, mud, mudK) * 0.8f, sk));
            }
        }

        /// <summary>Opens murky water cells: from now on they are clean deep water (LD3).</summary>
        public void OpenWater(Rect cells)
        {
            for (int y = (int)cells.yMin; y < (int)cells.yMax; y++)
                for (int x = (int)cells.xMin; x < (int)cells.xMax; x++) openedWater.Add(new Vector2Int(x, y));
            if (Grid != null) BuildWater();
        }

        char WaterChar(int x, int y)
        {
            char c = Grid.At(x, y);
            // only while the water is drawn (waterLook.throughDoors): a side door next to water is water to the eye
            if (drawingThroughDoors && char.IsDigit(c) && (x == 0 || x == Grid.W - 1))
            {
                char inner = Grid.At(x == 0 ? 1 : Grid.W - 2, y);
                if (WaterCells.IsWater(inner == 'w' && openedWater.Contains(new Vector2Int(x == 0 ? 1 : Grid.W - 2, y)) ? '~' : inner)) return '~';
            }
            if (WaterCells.IsSwimmer(c)) return WaterCells.Filled(Grid.At, x, y); // a jelly, eel or crab in the lake
            return c == 'w' && openedWater.Contains(new Vector2Int(x, y)) ? '~' : c;
        }

        /// <summary>Set only while <see cref="BuildWater"/> runs for a biome with waterLook.throughDoors.</summary>
        bool drawingThroughDoors;

        /// <summary>Push of the current at a world point (zero in still water), or null when the point is not water.</summary>
        public Vector2? WaterAt(Vector3 world)
        {
            if (Grid == null) return null;
            var l = transform.InverseTransformPoint(world);
            int x = Mathf.FloorToInt(l.x), y = Mathf.FloorToInt(l.y);
            char c = WaterChar(x, y);
            if (!WaterCells.IsWater(c)) return null;
            var a = kit?.agua;
            if (a == null) return Vector2.zero;
            return WaterCells.Current(c, a, c == '{' ? GentleAt(x, y, a) : Vector2.zero);
        }

        Vector2 GentleAt(int x, int y, AguaConfig a)
        {
            foreach (var f in a.gentleFlows)
            {
                if (f.room != Def.id || string.IsNullOrEmpty(f.door)) continue;
                var cells = Grid.Cells(ch => ch == f.door[0]);
                if (cells.Count == 0) continue;
                var sum = Vector2.zero;
                foreach (var d in cells) sum += new Vector2(d.x + 0.5f, d.y + 0.5f);
                return WaterCells.GentleDir(new Vector2(x + 0.5f, y + 0.5f), sum / cells.Count, f.sign);
            }
            return Vector2.zero;
        }

        // Height of the surface line's rest above the top water cell's floor (the line is drawn around it, see mode 9).
        const float SurfaceRest = 0.94f, BandBelow = 0.19f, BandAbove = 0.21f;
        /// <summary>Shade uv.y of a cell that is all water (far under any surface line: the shader never cuts it).</summary>
        const float ShadeFull = -50f;

        /// <summary>World y of the surface line's rest over the water at (or just under) <paramref name="world"/>, or null
        /// when there is no open surface there (no water, or water closed by rock).</summary>
        public float? SurfaceAt(Vector3 world)
        {
            if (Grid == null) return null;
            var l = transform.InverseTransformPoint(world);
            int x = Mathf.FloorToInt(l.x);
            int? row = WaterCells.SurfaceRow(WaterChar, IsSolidish, x, Mathf.FloorToInt(l.y), 3);
            if (row == null) return null;
            return transform.TransformPoint(new Vector3(l.x, row.Value + SurfaceRest, 0f)).y;
        }

        /// <summary>Spreads a ring on the surface over <paramref name="world"/> (strength 0-1). No-op without a surface there.</summary>
        public void Ripple(Vector3 world, float strength)
        {
            if (ripples == null || !(SurfaceAt(world) is float sy)) return;
            var l = transform.InverseTransformPoint(new Vector3(world.x, sy, world.z));
            ripples.Spawn(new Vector2(l.x, l.y), strength);
        }

        WaterRipples ripples;

        void BuildWater()
        {
            if (waterGo != null) Destroy(waterGo);
            ripples = null;
            var a = kit?.agua ?? new AguaConfig();
            var look = kit?.biome?.waterLook ?? new WaterLook();
            drawingThroughDoors = look.throughDoors;
            try { BuildWaterMeshes(a, look); }
            finally { drawingThroughDoors = false; }
            BuildUnderwater(); // the caustics' map (bajo-agua)
        }

        void BuildWaterMeshes(AguaConfig a, WaterLook look)
        {
            var body = new List<Vector3>(); var bodyT = new List<int>(); var bodyUv = new List<Vector2>();
            var shade = new List<Vector3>(); var shadeT = new List<int>(); var shadeUv = new List<Vector2>();
            var top = new List<Vector3>(); var topT = new List<int>(); var topUv = new List<Vector2>();
            var streaks = new List<(Vector3 at, Vector2 dir, float speed)>();
            var shallow = new List<Vector3>(); var shallowT = new List<int>(); var shallowUv = new List<Vector2>();
            var surface = new List<Vector2Int>();
            const float Z = AguaConfig.OverlayZ;
            // a narrow shaft of water cut in the rock (G10's well down from G2) is drawn deeper and with less glow, or it
            // read as a straight column of light from top to bottom (waterLook.channelShade, salas-flojas-4)
            var chBody = new List<Vector3>(); var chBodyT = new List<int>(); var chBodyUv = new List<Vector2>();
            var chShade = new List<Vector3>(); var chShadeT = new List<int>(); var chShadeUv = new List<Vector2>();
            var chBack = new List<Vector3>(); var chBackT = new List<int>();
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                {
                    char c = WaterChar(x, y);
                    if (!WaterCells.IsWater(c)) continue;
                    // depth of this cell under its column's surface (rest line), for the caustics' fade
                    int topRow = y;
                    while (WaterCells.IsWater(WaterChar(x, topRow + 1)) && topRow < Grid.H) topRow++;
                    float rest = topRow + SurfaceRest;
                    bool open = !WaterCells.IsWater(WaterChar(x, y + 1)) && !IsSolidish(Grid.At(x, y + 1));
                    // the top cell under an open surface leaves its upper part to the surface band (which draws the
                    // volume under the undulating line itself); the shade stops under the lowest trough
                    float bodyTop = open ? y + SurfaceRest - BandBelow : y + 1f;
                    if (look.channelShade > 0f && !open && InRockChannel(x, y))
                    {
                        QuadUv(chBody, chBodyT, chBodyUv, x, y, 1f, 1f, Z, 0f, rest - y, rest - y - 1f);
                        QuadUv(chShade, chShadeT, chShadeUv, x, y, 1f, 1f, Z + 0.01f, 0f, ShadeFull, ShadeFull);
                        // the well's back: rock just behind the water, so the cave's light shafts (drawn by the composite
                        // on whatever is far behind) no longer fall through it as a straight column of light
                        int bi = chBack.Count;
                        for (int q = 0; q < 4; q++)
                        {
                            int cx = x + (q == 1 || q == 2 ? 1 : 0), cy = y + (q >= 2 ? 1 : 0);
                            chBack.Add(new Vector3(cx + ProcMesh.Hash(cx, cy, 71, seed) * 0.2f, cy + ProcMesh.Hash(cx, cy, 72, seed) * 0.2f,
                                ChannelBackZ + ProcMesh.Hash(cx, cy, 73, seed) * 0.45f));
                        }
                        chBackT.AddRange(new[] { bi, bi + 3, bi + 1, bi + 1, bi + 3, bi + 2 });
                        continue;
                    }
                    // uv.x 1: water closed by rock above (no sheet of light under a surface there, bajo-agua)
                    float closed = IsSolidish(Grid.At(x, topRow + 1)) ? 1f : 0f;
                    QuadUv(body, bodyT, bodyUv, x, y, 1f, bodyTop - y, Z, closed, rest - y, rest - bodyTop);
                    // under an open surface the shade reaches up to the band's top and the shader cuts it along the
                    // undulating line (uv.y = height above the rest line); elsewhere uv.y = ShadeFull, never cut. A flat
                    // top under the trough drew a ruled line from wall to wall where the dark began (salas-flojas-2).
                    float shadeTop = open ? y + SurfaceRest + BandAbove : y + 1f;
                    if (open) QuadUv(shade, shadeT, shadeUv, x, y, 1f, shadeTop - y, Z + 0.01f, 0f, y - rest, shadeTop - rest);
                    else QuadUv(shade, shadeT, shadeUv, x, y, 1f, shadeTop - y, Z + 0.01f, 0f, ShadeFull, ShadeFull);
                    if (open)
                    {
                        surface.Add(new Vector2Int(x, y));
                        // the band: uv.x = distance to the shore (m) at each corner, uv.y = height above the rest line
                        int x0 = x, x1 = x;
                        while (IsOpenSurface(x0 - 1, y)) x0--;
                        while (IsOpenSurface(x1 + 1, y)) x1++;
                        float dl = Mathf.Min(x - x0, x1 + 1 - x), dr = Mathf.Min(x + 1 - x0, x1 - x);
                        int i = top.Count;
                        float yb = y + SurfaceRest - BandBelow, yt = y + SurfaceRest + BandAbove;
                        top.Add(new Vector3(x, yb, Z - 0.05f)); top.Add(new Vector3(x + 1, yb, Z - 0.05f));
                        top.Add(new Vector3(x + 1, yt, Z - 0.05f)); top.Add(new Vector3(x, yt, Z - 0.05f));
                        topUv.Add(new Vector2(dl, -BandBelow)); topUv.Add(new Vector2(dr, -BandBelow));
                        topUv.Add(new Vector2(dr, BandAbove)); topUv.Add(new Vector2(dl, BandAbove));
                        topT.Add(i); topT.Add(i + 2); topT.Add(i + 1); topT.Add(i); topT.Add(i + 3); topT.Add(i + 2);
                        // the lit band under the surface, never reaching past the water into the rock below
                        float depth = WaterCells.IsWater(WaterChar(x, y - 1)) ? a.shallowDepth : Mathf.Min(a.shallowDepth, 0.88f);
                        // two overlapping steps (half the glow each): brighter just under the line, fading below it
                        // the band's lower edge wanders (light reaching deeper in some places), never a ruled line
                        if (a.shallowGlow * look.shallow > 0f)
                        {
                            float k0 = ShallowReach(x, y), k1 = ShallowReach(x + 1, y);
                            Slant(shallow, shallowT, shallowUv, x, y + 0.88f - depth * k0, y + 0.88f - depth * k1, y + 0.78f, Z - 0.02f);
                            Slant(shallow, shallowT, shallowUv, x, y + 0.88f - depth * 0.45f * k0, y + 0.88f - depth * 0.45f * k1, y + 0.78f, Z - 0.02f);
                        }
                    }
                    if (WaterCells.IsCurrent(c) && ((x + y) & 1) == 0)
                    {
                        var push = WaterCells.Current(c, a, c == '{' ? GentleAt(x, y, a) : Vector2.zero);
                        if (push != Vector2.zero) streaks.Add((new Vector3(x + 0.5f, y + 0.5f, Z - 0.1f), push.normalized, push.magnitude * a.streakSpeedK));
                    }
                }
            if (body.Count == 0 && chBody.Count == 0) return;
            // the water's edges follow the rock's own worn outline (not the grid's straight cell sides): a shore, not a box
            foreach (var list in new[] { body, shade, top, shallow, chBody, chShade })
                for (int i = 0; i < list.Count; i++) list[i] = ShoreWarp(list[i]);
            waterGo = new GameObject("DeepWater");
            waterLayers.Clear(); waterShadeMat = null;
            waterGo.transform.SetParent(transform, false);
            var tint = kit.biome != null && ColorUtility.TryParseHtmlString("#" + kit.biome.water, out var bc) ? bc : new Color(0.4f, 0.9f, 0.85f);
            if (look.shade > 0f)
            {
                // what is under the water takes its colour: a multiply layer drawn before the glow
                var sm0 = Water(tint, 12f, 1f, a, look);
                sm0.SetColor("_Color", Color.Lerp(Color.white, tint * 0.8f, look.shade));
                sm0.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.DstColor);
                sm0.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                sm0.renderQueue = 3005;
                Part("Shade", ProcMesh.Flat(shade, shadeT, "WaterShade", shadeUv), sm0);
                waterShadeMat = sm0; waterShadeTint = tint; waterShadeK = look.shade;
            }
            if (chBody.Count > 0)
            {
                Part("ChannelBack", ProcMesh.Flat(chBack, chBackT, "WaterChannelBack"), kit.rockDark != null ? kit.rockDark : kit.rock);
                var cs = Water(tint, 12f, 1f, a, look);
                cs.SetColor("_Color", Color.Lerp(Color.white, tint * 0.8f, look.channelShade));
                cs.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.DstColor);
                cs.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                cs.renderQueue = ChannelShadeQueue; // after the light shafts (Transparent+10): the well's shaft of light dims in it
                Part("ChannelShade", ProcMesh.Flat(chShade, chShadeT, "WaterChannelShade", chShadeUv), cs);
                Part("ChannelBody", ProcMesh.Flat(chBody, chBodyT, "WaterChannel", chBodyUv), Water(tint, 10f, a.bodyGlow * ChannelGlow, a, look));
            }
            if (body.Count > 0) Part("Body", ProcMesh.Flat(body, bodyT, "DeepWater", bodyUv), Layer(Water(tint, 10f, a.bodyGlow, a, look)));
            if (top.Count > 0) Part("Surface", ProcMesh.Flat(top, topT, "WaterSurface", topUv), Layer(Water(tint, 9f, a.surfaceGlow, a, look)));
            ApplyWaterClarity();
            if (shallow.Count > 0) Part("Shallow", ProcMesh.Flat(shallow, shallowT, "WaterShallow", shallowUv), Pulled(Glow(tint, a.shallowGlow * look.shallow * 0.5f), a));
            if (top.Count > 0 && look.rippleGlow > 0f)
            {
                var rgo = Part("Ripples", new Mesh { name = "WaterRipples" }, Water(tint, 11f, 1f, a, look));
                ripples = rgo.AddComponent<WaterRipples>();
                ripples.Init(rgo.GetComponent<MeshFilter>(), Z - 0.07f);
            }
            BuildSurfaceLife(surface, a, tint);
            if (streaks.Count == 0) return;
            var sm = Pulled(Glow(tint, a.streakGlow), a);
            var drift = waterGo.AddComponent<WaterStreaks>();
            foreach (var s in streaks)
            {
                var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
                bool vertical = Mathf.Abs(s.dir.y) > 0.5f;
                if (look.streakBubbles) BubbleTrail(v, t, uv, s.dir, s.at, a.streakLength);
                else
                {
                    float w = vertical ? 0.07f : a.streakLength, h = vertical ? a.streakLength : 0.07f;
                    Quad(v, t, uv, -w / 2f, -h / 2f, w, h, 0f);
                }
                var go = Part("Streak", ProcMesh.Flat(v, t, "Streak", uv), sm);
                go.transform.localPosition = s.at;
                drift.Add(go.transform, s.at, s.dir, s.speed);
            }
        }

        // A current's trail of bubbles (waterLook.streakBubbles): three to six of uneven size, the biggest leading, at
        // uneven gaps and drifting a little sideways, over about the streak's length; never one straight dash.
        void BubbleTrail(List<Vector3> v, List<int> t, List<Vector2> uv, Vector2 dir, Vector3 at, float length)
        {
            var side = new Vector2(-dir.y, dir.x);
            int sx = Mathf.FloorToInt(at.x * 3.1f), sy = Mathf.FloorToInt(at.y * 2.7f);
            int n = 3 + (int)(Mathf.Abs(ProcMesh.Hash(sx, sy, 81, seed)) * 3.99f);
            float along = length * (0.35f + 0.3f * Mathf.Abs(ProcMesh.Hash(sx, sy, 82, seed)));
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float size = BubbleSize * (1f - 0.55f * k) * (0.7f + 0.6f * Mathf.Abs(ProcMesh.Hash(sx + i, sy, 83, seed)));
                var p = -dir * along * k * (0.8f + 0.4f * Mathf.Abs(ProcMesh.Hash(sx, sy + i, 84, seed)))
                        + side * BubbleDrift * ProcMesh.Hash(sx + i, sy + i, 85, seed);
                Quad(v, t, uv, p.x - size / 2f, p.y - size / 2f, size, size, 0f);
            }
        }

        /// <summary>waterLook.streakBubbles: size of the leading bubble (m) and the trail's sideways drift (m).</summary>
        const float BubbleSize = 0.13f, BubbleDrift = 0.12f;

        // the row's run of water through (x, y) ends against rock on both sides (a channel cut in the rock, not a falling
        // column of water in the air, whose look stays as it was)
        bool InRockChannel(int x, int y)
        {
            int x0 = x, x1 = x;
            while (x0 > 0 && WaterCells.IsWater(WaterChar(x0 - 1, y))) x0--;
            while (x1 < Grid.W - 1 && WaterCells.IsWater(WaterChar(x1 + 1, y))) x1++;
            if (x1 - x0 + 1 > ChannelMaxWidth || !IsSolidish(Grid.At(x0 - 1, y)) || !IsSolidish(Grid.At(x1 + 1, y))) return false;
            for (int k = 1; k <= 3; k++) if (!WaterCells.IsWater(WaterChar(x, y - k))) return false;
            return true;
        }

        /// <summary>A water channel (waterLook.channelShade): widest run (cells) and its glow against the body's.</summary>
        const int ChannelMaxWidth = 6;
        const float ChannelGlow = 0.35f;
        /// <summary>Render queue of a channel's shade: after the shafts of light (NucleoLight, Transparent+10).</summary>
        const int ChannelShadeQueue = 3012;
        /// <summary>Depth (m behind the play plane) of a channel's back wall of rock.</summary>
        const float ChannelBackZ = 1.8f;

        /// <summary>Sideways wobble (m) of a water edge that meets air instead of rock (a falling column's sides).</summary>
        const float AirEdgeWobble = 0.14f;

        // Moves a vertex of the water's cell quads onto the rock's front outline where the cell edge meets rock (the
        // same noisy, rounded corners as BuildRock), so the water ends where the rock visibly begins; a side meeting
        // air wobbles a little. Vertices off the cell edges (glints, the band's inner points) stay where they are.
        Vector3 ShoreWarp(Vector3 v)
        {
            int ix = Mathf.RoundToInt(v.x);
            if (Mathf.Abs(v.x - ix) > 1e-4f) return v;
            int iy = Mathf.FloorToInt(v.y + 1e-4f);
            float fy = v.y - iy;
            bool onRow = fy < 1e-4f;
            bool RockRow(int r) => RockAt(ix - 1, r) || RockAt(ix, r);
            if (onRow && (RockRow(iy) || RockRow(iy - 1)))
            {
                var c = Corner(ix, iy, ZFront, 0);
                return new Vector3(c.x, c.y, v.z);
            }
            if (!onRow && RockRow(iy))
            {
                float x0 = Corner(ix, iy, ZFront, 0).x, x1 = Corner(ix, iy + 1, ZFront, 0).x;
                return new Vector3(Mathf.Lerp(x0, x1, fy), v.y, v.z);
            }
            // water beside air (a column falling through a hall): a slow wobble instead of a ruled line
            bool wl = WaterCells.IsWater(WaterChar(ix - 1, iy)), wr = WaterCells.IsWater(WaterChar(ix, iy));
            if (wl == wr) return v;
            float w0 = ProcMesh.Hash(ix, iy, 71, seed), w1 = ProcMesh.Hash(ix, iy + 1, 71, seed);
            return new Vector3(v.x + Mathf.Lerp(w0, w1, fy) * AirEdgeWobble, v.y, v.z);
        }

        bool IsOpenSurface(int x, int y) => WaterCells.IsWater(WaterChar(x, y)) && !WaterCells.IsWater(WaterChar(x, y + 1)) && !IsSolidish(Grid.At(x, y + 1));

        // A water layer of the light shader (modes 9-12) with this biome's look, pulled toward the camera.
        Material Water(Color c, float mode, float intensity, AguaConfig a, WaterLook w)
        {
            var m = new Material(kit.waterfall);
            m.SetFloat("_Mote", mode);
            m.SetColor("_Color", c);
            m.SetFloat("_Intensity", intensity);
            m.SetVector("_WaterWave", new Vector4(w.waveAmp, w.waveLength, w.waveSpeed, w.lineWidth));
            m.SetVector("_WaterLife", new Vector4(a.bodyGlow, w.foamShare, w.foamSpeed, w.shoreFoam));
            m.SetVector("_WaterCaustic", new Vector4(w.causticGlow, w.causticScale, w.causticSpeed, w.causticDepth));
            m.SetVector("_WaterRing", new Vector4(w.rippleGlow, w.rippleSpeed, w.rippleLife, w.lineBreak));
            m.SetColor("_WaterFoam", Color.Lerp(c, Color.white, 0.7f));
            m.SetVector("_WaterSheet", new Vector4(w.sheetGlow, w.sheetDepth, w.sheetSpeed, 0f));
            return Pulled(m, a);
        }

        // a water layer whose colour and caustics follow the clarity
        Material Layer(Material m)
        {
            waterLayers.Add((m, m.GetColor("_Color"), m.GetVector("_WaterCaustic")));
            return m;
        }

        static Material Pulled(Material m, AguaConfig a) { m.SetFloat("_Pull", a.overlayPull); return m; }

        // A quad whose uv.y runs from uvBottom to uvTop (bottom - top edges); uv.x = u.
        static void QuadUv(List<Vector3> v, List<int> t, List<Vector2> uv, float x, float y, float w, float h, float z, float u, float uvBottom, float uvTop)
        {
            int i = v.Count;
            v.Add(new Vector3(x, y, z)); v.Add(new Vector3(x + w, y, z)); v.Add(new Vector3(x + w, y + h, z)); v.Add(new Vector3(x, y + h, z));
            uv.Add(new Vector2(u, uvBottom)); uv.Add(new Vector2(u, uvBottom)); uv.Add(new Vector2(u, uvTop)); uv.Add(new Vector2(u, uvTop));
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }

        // Glints drifting on the surface (agua.json) and the biome's floating pads ("water.lilies", a slot outside the
        // layer contract: only the Lagos define it). Children of the water, so opening murky water rebuilds them too.
        void BuildSurfaceLife(List<Vector2Int> surface, AguaConfig a, Color tint)
        {
            if (a.glintGlow > 0f)
            {
                var gm = Pulled(Glow(Color.Lerp(tint, Color.white, 0.45f), a.glintGlow), a);
                var drift = waterGo.AddComponent<WaterStreaks>();
                foreach (var c in surface)
                {
                    if (H01(c.x, c.y, 61) >= a.glintShare) continue;
                    var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
                    float w = 0.25f + 0.35f * H01(c.x, c.y, 62);
                    Quad(v, t, uv, -w / 2f, -0.03f, w, 0.06f, 0f);
                    var at = new Vector3(c.x + 0.5f, c.y + 0.62f - 0.3f * H01(c.x, c.y, 63), AguaConfig.OverlayZ - 0.08f);
                    var go = Part("Glint", ProcMesh.Flat(v, t, "Glint", uv), gm);
                    go.transform.localPosition = at;
                    drift.Add(go.transform, at, new Vector2(H01(c.x, c.y, 64) < 0.5f ? -1f : 1f, 0f), a.glintSpeed);
                }
            }
            BuildSurfaceBreaks(surface, tint);
            var lil = Slot("water.lilies");
            if (lil.density <= 0f) return;
            var mat = M(lil.material);
            foreach (var c in surface)
            {
                if (H01(c.x, c.y, 65) >= 0.18f * lil.density) continue;
                // a flat round pad lying on the surface, just behind the play plane so the golem swims in front of it
                float w = Size(lil, H01(c.x, c.y, 66));
                var pad = ProcMesh.SmoothRock(seed + c.x * 17 + c.y, new Vector3(w, 0.09f, w * 0.75f), 0.5f, 0);
                var go = Part("Lily", pad, mat);
                go.transform.localPosition = new Vector3(c.x + H01(c.x, c.y, 67), c.y + 0.97f, 0.35f + 0.8f * H01(c.x, c.y, 68));
            }
        }

        /// <summary>Gap (m) kept between a snag's top and the rock above the surface.</summary>
        const float SnagHeadroom = 0.35f;

        /// <summary>What breaks a wide surface so it never reads as one ruled band from wall to wall (salas-flojas-2,
        /// optional slots outside the layer contract, only Aguas muertas defines them): "water.snags", drowned trunks,
        /// reed tufts and stones standing in the water just behind the play plane (the overlay, pulled toward the camera,
        /// darkens what is under the surface, so each one pierces the line), each with its broken reflection under it
        /// (short pale dashes, shorter with depth: the pixel-art reflection); and "water.banks", low mud banks rising a
        /// little out of the water further back (minH-maxH is their width), with reeds on them. Decoration only, no
        /// colliders; rebuilt with the water.</summary>
        void BuildSurfaceBreaks(List<Vector2Int> surface, Color tint)
        {
            var sn = Slot("water.snags"); var bk = Slot("water.banks");
            if (sn.density <= 0f && bk.density <= 0f) return;
            var open = new HashSet<Vector2Int>(surface);
            var reflect = Pulled(Glow(Color.Lerp(tint, Color.white, 0.35f), 0.16f), kit.agua ?? new AguaConfig());
            var rippling = waterGo.AddComponent<WaterStreaks>();
            int k = 0;
            foreach (var c in surface)
            {
                // runs of open surface, from their left end: each run is dressed once along its length
                if (open.Contains(new Vector2Int(c.x - 1, c.y))) continue;
                int x1 = c.x;
                while (open.Contains(new Vector2Int(x1 + 1, c.y))) x1++;
                int len = x1 - c.x + 1;
                if (len < 5) continue;
                float rest = c.y + SurfaceRest;
                // snags: spaced along the run (never two side by side), clear of the shore foam at both ends
                if (sn.density > 0f && sn.models.Length > 0)
                {
                    float step = Mathf.Lerp(9f, 5f, Mathf.Clamp01(sn.density - 0.5f));
                    for (float x = c.x + 1.5f + 2.5f * H01(c.x, c.y, 81); x < x1 - 0.5f; x += step * (0.7f + 0.6f * H01(k, c.y, 82)), k++)
                    {
                        if (H01(k, c.y, 83) > Mathf.Min(1f, sn.density)) continue;
                        int cx = Mathf.FloorToInt(x);
                        int air = 0;
                        while (c.y + 1 + air < Grid.H && !IsSolidish(Grid.At(cx, c.y + 1 + air)) && air < 12) air++;
                        float room = air - (1f - SurfaceRest) - SnagHeadroom;
                        string model = Pick(sn, k + c.y);
                        float h = Size(sn, H01(k, c.y, 84));
                        // how much stands above the water: a trunk shows its top half, a tuft or stone a little more
                        float show = Mathf.Min(h * (0.45f + 0.25f * H01(k, c.y, 85)), room);
                        if (show < 0.4f) continue;
                        float z = 0.45f + 1.6f * H01(k, c.y, 86);
                        var go = PutModelMapped(model, new Vector3(x, rest + show - h, z), h, (H01(k, c.y, 87) - 0.5f) * 80f, MapFor(sn));
                        if (go == null) continue;
                        go.transform.SetParent(waterGo.transform, true);
                        float w = Mathf.Clamp(ModelHalfExtents(model, h, 0f).x * 1.2f, 0.35f, 1.6f);
                        Reflection(x, rest, w, show, reflect, rippling, k);
                        TrunkAlgae(new Vector3(x, rest + show - h, z), h, z, k + 1300, waterGo.transform); // glowing algae (mid.algae)
                    }
                }
                // banks: a low mound of mud breaking the line further back, one or two per wide run
                if (bk.density > 0f && len >= 10)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt(bk.density * len / 22f));
                    for (int b = 0; b < n; b++, k++)
                    {
                        float w = Size(bk, H01(k, c.y, 88));
                        if (len < w + 3f) break;
                        float x = Mathf.Lerp(c.x + w * 0.5f + 1f, x1 + 1f - w * 0.5f - 1f, (b + 0.2f + 0.6f * H01(k, c.y, 89)) / n);
                        float rise = 0.18f + 0.3f * H01(k, c.y, 90), depth = w * (0.35f + 0.2f * H01(k, c.y, 91));
                        float zb = 2.2f + 2.2f * H01(k, c.y, 92);
                        var mound = Part("Bank", ProcMesh.SmoothRock(seed + k * 13 + c.y, new Vector3(w, rise * 2.6f, depth), 0.5f, 0), M(bk.material));
                        mound.transform.localPosition = new Vector3(x, rest + rise - rise * 2.6f * 0.5f, zb);
                        Reflection(x, rest, w * 0.4f, rise * 3f, reflect, rippling, k + 500);
                        // reeds on the bank's crest
                        string reed = Pick(bk, k);
                        int tufts = 2 + Mathf.FloorToInt(3f * H01(k, c.y, 93));
                        for (int t = 0; t < tufts; t++)
                        {
                            float rx = x + (H01(k, t, 94) - 0.5f) * w * 0.6f;
                            var g = PutModelMapped(reed, new Vector3(rx, rest + rise * 0.6f, zb - depth * 0.2f), 0.7f + 0.8f * H01(k, t, 95), H01(k, t, 96) * 180f, MapFor(bk));
                            if (g != null) g.transform.SetParent(waterGo.transform, true);
                        }
                    }
                }
            }
        }

        // A thing's broken reflection under the surface: 2-4 short pale dashes, narrower and fainter deeper down, drifting
        // a little side to side (the pixel-art reflection of a still pool, not a mirror image).
        void Reflection(float x, float rest, float halfW, float height, Material m, WaterStreaks drift, int k)
        {
            int rows = Mathf.Clamp(Mathf.RoundToInt(height * 2.2f), 2, 4);
            for (int r = 0; r < rows; r++)
            {
                float y = rest - 0.16f - r * 0.2f;
                float w = halfW * 2f * (1f - 0.22f * r) * (0.6f + 0.4f * H01(k, r, 97));
                if (w < 0.15f) break;
                var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
                Quad(v, t, uv, -w / 2f, -0.03f, w, 0.06f, 0f);
                var go = Part("Reflection", ProcMesh.Flat(v, t, "Reflection", uv), r == 0 ? m : FaintReflect(m, r));
                var at = new Vector3(x + (H01(k, r, 98) - 0.5f) * halfW * 0.5f, y, AguaConfig.OverlayZ - 0.09f);
                go.transform.localPosition = at;
                drift.Add(go.transform, at, new Vector2(H01(k, r, 99) < 0.5f ? -1f : 1f, 0f) * 0.12f, 0.08f);
            }
        }

        readonly Dictionary<(Material, int), Material> faint = new();
        Material FaintReflect(Material m, int r)
        {
            if (faint.TryGetValue((m, r), out var f)) return f;
            f = new Material(m);
            f.SetFloat("_Intensity", m.GetFloat("_Intensity") * (r == 1 ? 0.65f : 0.4f));
            faint[(m, r)] = f;
            return f;
        }

        GameObject Part(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(waterGo.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // The waterfall's light material (additive light shader), as a flat turquoise glow.
        Material Glow(Color c, float intensity)
        {
            var m = new Material(kit.waterfall);
            m.SetFloat("_Mote", 2f); // soft fog mode with every uv at the centre: a flat, even glow
            m.SetColor("_Color", c);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        /// <summary>Share (0.3-1) of the lit band's depth that reaches down at cell edge x of a surface row.</summary>
        float ShallowReach(int x, int y) => 0.65f + 0.35f * ProcMesh.Noise3(new Vector3(x * 0.45f, y * 0.3f, 31f), seed);

        // A one-cell-wide quad from x to x+1 whose bottom edge runs from yb0 to yb1, top at yt (flat glow uvs).
        static void Slant(List<Vector3> v, List<int> t, List<Vector2> uv, float x, float yb0, float yb1, float yt, float z)
        {
            int i = v.Count;
            v.Add(new Vector3(x, Mathf.Min(yb0, yt), z)); v.Add(new Vector3(x + 1, Mathf.Min(yb1, yt), z)); v.Add(new Vector3(x + 1, yt, z)); v.Add(new Vector3(x, yt, z));
            for (int k = 0; k < 4; k++) uv.Add(new Vector2(0.5f, 0.5f));
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }

        static void Quad(List<Vector3> v, List<int> t, List<Vector2> uv, float x, float y, float w, float h, float z)
        {
            int i = v.Count;
            v.Add(new Vector3(x, y, z)); v.Add(new Vector3(x + w, y, z)); v.Add(new Vector3(x + w, y + h, z)); v.Add(new Vector3(x, y + h, z));
            for (int k = 0; k < 4; k++) uv.Add(new Vector2(0.5f, 0.5f));
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }
    }

    /// <summary>Drifts the current streaks along their push inside their cell, looping.</summary>
    public sealed class WaterStreaks : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 at, Vector2 dir, float speed, float phase)> items = new();

        /// <summary>Adds a streak at <paramref name="at"/> drifting along <paramref name="dir"/>.</summary>
        public void Add(Transform t, Vector3 at, Vector2 dir, float speed) => items.Add((t, at, dir, speed, (at.x * 0.37f + at.y * 0.61f) % 1f));

        void Update()
        {
            float now = Time.time;
            foreach (var s in items)
            {
                float k = Mathf.Repeat(now * s.speed + s.phase, 1f) - 0.5f;
                s.t.localPosition = s.at + (Vector3)(s.dir * k);
            }
        }
    }

    /// <summary>Rings on the surface (light shader mode 11): a ring buffer of quads in one mesh; each carries its birth
    /// time and strength, the shader grows and fades it, so the mesh only changes when a ring is spawned.</summary>
    public sealed class WaterRipples : MonoBehaviour
    {
        const int Max = 12;
        const float HalfW = 1.8f, HalfH = 0.4f;
        MeshFilter mf; Mesh mesh; float z; int next;
        readonly Vector3[] v = new Vector3[Max * 4];
        readonly Vector2[] uv = new Vector2[Max * 4];
        readonly List<Vector4> born = new(new Vector4[Max * 4]);

        /// <summary>Sets the mesh up (all rings dead).</summary>
        public void Init(MeshFilter filter, float depth)
        {
            mf = filter; z = depth;
            mesh = new Mesh { name = "WaterRipples" };
            mesh.MarkDynamic();
            var t = new int[Max * 6];
            for (int k = 0; k < Max; k++)
            {
                born[k * 4] = born[k * 4 + 1] = born[k * 4 + 2] = born[k * 4 + 3] = new Vector4(-100f, 0f, 0f, 0f);
                int i = k * 4, j = k * 6;
                t[j] = i; t[j + 1] = i + 2; t[j + 2] = i + 1; t[j + 3] = i; t[j + 4] = i + 3; t[j + 5] = i + 2;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.SetUVs(1, born); mesh.triangles = t;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
            mf.sharedMesh = mesh;
        }

        /// <summary>A ring centred at room-local <paramref name="at"/> (on the surface's rest line), strength 0-1.</summary>
        public void Spawn(Vector2 at, float strength)
        {
            if (mesh == null) return;
            int i = next * 4; next = (next + 1) % Max;
            v[i] = new Vector3(at.x - HalfW, at.y - HalfH, z); v[i + 1] = new Vector3(at.x + HalfW, at.y - HalfH, z);
            v[i + 2] = new Vector3(at.x + HalfW, at.y + HalfH, z); v[i + 3] = new Vector3(at.x - HalfW, at.y + HalfH, z);
            uv[i] = new Vector2(-HalfW, -HalfH); uv[i + 1] = new Vector2(HalfW, -HalfH); uv[i + 2] = new Vector2(HalfW, HalfH); uv[i + 3] = new Vector2(-HalfW, HalfH);
            var b = new Vector4(Time.timeSinceLevelLoad, Mathf.Clamp01(strength), 0f, 0f);
            for (int k = 0; k < 4; k++) born[i + k] = b;
            mesh.vertices = v; mesh.uv = uv; mesh.SetUVs(1, born);
        }
    }
}
