using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// One door of a boss arena sealed by the corruption, Hollow Knight arena-gate style (docs/enemigos.md, "Entrada,
    /// muerte y barreras de los jefes"): a solid wall that fills the whole doorway on the play plane. It has a dark
    /// slab of corrupted rock, dense Kenney <c>rock_tall</c> bars (CC0) in the same dark violet, and violet crystals
    /// jutting out. A glowing corruption core pulses in three flat steps, a bright rim lights the edge facing the
    /// arena, and a stepped violet light spills on the floor in front of it (NucleoLight mode 7).
    /// A side door grows up out of its floor. A shaft (a door in the floor or the ceiling) closes with a lattice that
    /// grows out of both walls and meets in the middle, its rim and spill on the arena's side.
    /// It shuts in <c>barrierRise</c> s (slam, dust, a small shake) and sinks in <c>barrierSink</c> s. Both ways it
    /// SLIDES (audit row 6): each part travels along its own axis out of / into the rock (<see cref="BarrierSlide"/>),
    /// cut where it enters the rock by the toon shader's clip plane (<c>_ClipPlane</c>, on per-part material copies), its
    /// scale always 1; while it sinks its foot throws grit and dust of stone (fx-materiales.json <c>barrier</c>).
    /// Whether it is shut is decided by <see cref="ArenaBarrierRules"/>; this only shows it and owns the collider (on
    /// only while shut).
    /// </summary>
    public sealed class ArenaBarrier : MonoBehaviour
    {
        // each part: its place (look space), how far it travels to hide (look space), the rock line it hides behind
        // (point and inward normal, look space), its start delay and its own materials (for its clip plane)
        sealed class Part { public Transform t; public Vector3 home, travel, planeP, planeN; public float delay; public readonly List<Material> mats = new(); }
        readonly List<Part> parts = new();
        float debrisT; int debrisN;
        readonly List<(GameObject go, Material m, float full)> glows = new();
        readonly List<GameObject> shown = new();
        Material core;
        Color coreColor;
        BoxCollider solid;
        ZoneGame game;
        Rect area;
        char side;
        float rise = 0.35f, sink = 0.35f, k, target, clock;
        bool slammed = true;
        // The look is built on the play plane and drawn just in front of the rooms' rock front faces (RoomView ZFront
        // -1.6), so the doorway's jambs and the floor's lip never hide it: each frame it is scaled about the camera
        // (same rays, so it covers exactly the doorway on screen, a little nearer). The collider stays on the plane.
        const float Front = -5f;
        Transform look;

        /// <summary>The barrier's cells (room space): the door and one cell inwards.</summary>
        public Rect Area => area;
        /// <summary>True while it blocks (shut or rising).</summary>
        public bool Shut => target > 0f;

        /// <summary>The rect a barrier fills for door <paramref name="digit"/>: the door's cells and one cell inwards (a
        /// shaft: the door's row and two rows inwards, up to the room's floor). A side door behind a breakable wall
        /// ('k' cracked, 'F' reinforced) gets its barrier on the arena's side of that wall, as tall as the wall, so it
        /// is seen.</summary>
        public static Rect AreaFor(RoomGrid g, char digit, out char side)
        {
            var r = RoomGrid.Bounds(g.Cells(c => c == digit));
            side = g.DoorSide(digit);
            if (side == 'L') r.xMax += 1;
            if (side == 'R') r.xMin -= 1;
            if (side == 'B') r.yMax += 2;
            if (side == 'T') r.yMin -= 1;
            if (side == 'L' || side == 'R')
            {
                int dir = side == 'L' ? 1 : -1;
                int x0 = side == 'L' ? (int)r.xMax : (int)r.xMin - 1;
                int last = int.MinValue, top = (int)r.yMax;
                for (int i = 0; i < 5; i++)
                {
                    int x = x0 + dir * i;
                    bool wall = false;
                    for (int y = (int)r.yMin; y < (int)r.yMax; y++) { char c = g.At(x, y); if (c == 'k' || c == 'F') wall = true; }
                    if (!wall) continue;
                    last = x;
                    int y2 = (int)r.yMax;
                    while (g.At(x, y2) == 'k' || g.At(x, y2) == 'F') y2++;
                    top = Mathf.Max(top, y2);
                }
                if (last != int.MinValue)
                {
                    float inner = side == 'L' ? last + 1 : last;
                    r = side == 'L' ? new Rect(inner, r.yMin, 2f, top - r.yMin) : new Rect(inner - 2f, r.yMin, 2f, top - r.yMin);
                }
            }
            return r;
        }

        /// <summary>Builds the barrier for <paramref name="r"/> (room space) on edge <paramref name="doorSide"/>, open.</summary>
        public void Build(ZoneGame g, RoomView room, RoomKit kit, Rect r, char doorSide, int seed, BossStageDef stage)
        {
            game = g; area = r; side = doorSide;
            rise = Mathf.Max(0.05f, stage?.barrierRise ?? 0.35f); sink = Mathf.Max(0.05f, stage?.barrierSink ?? 0.35f);
            transform.SetParent(room.transform, false);
            transform.localPosition = Vector3.zero;
            var col = new GameObject("Solid");
            col.transform.SetParent(transform, false);
            col.transform.localPosition = new Vector3(r.center.x, r.center.y, 0.5f);
            solid = col.AddComponent<BoxCollider>();
            solid.size = new Vector3(r.width, r.height, 3f);
            solid.enabled = false;
            look = new GameObject("Look").transform;
            look.SetParent(transform, false);

            // the corruption's own materials (immune to the room's corruption grade, which would grey them)
            var slab = Toon(g, "0a0510", "160b1c", "2a1433", "4a2156", "1a0d1f", 0.35f);
            var barMat = Toon(g, "120914", "24112b", "3d1f48", "6b2d78", "2e1636", 0.3f);
            var gem = Toon(g, "4a2156", "9c3c9e", "d055c9", "ffd6f7", "9c3c9e", 0.9f);
            var rim = Toon(g, "d055c9", "f29be6", "ffd6f7", "ffffff", "f29be6", 1.6f);
            core = Toon(g, "9c3c9e", "d055c9", "ffd6f7", "ffffff", "d055c9", 1.2f);
            coreColor = NucleoPalette.Hex("d055c9");
            string[] tall = { "rock_tallA", "rock_tallB", "rock_tallC" };

            if (side == 'L' || side == 'R')
            {
                float dirIn = side == 'L' ? 1f : -1f, w = r.width + 0.5f, h = r.height + 0.35f, inner = (side == 'L' ? r.xMax : r.xMin) + dirIn * 0.5f;
                float cx = r.center.x + dirIn * 0.25f;
                var grow = Group("Grow", new Vector3(cx, r.yMin - 0.1f, 0f));
                Piece(grow, "Slab", ProcMesh.Rock(seed, new Vector3(w * 1.08f, h, 0.9f), 1, 0.1f), slab, new Vector3(0f, h * 0.5f, 0.3f), 0f);
                int n = Mathf.Max(5, Mathf.CeilToInt(w / 0.4f) + 1);
                for (int i = 0; i < n; i++)
                {
                    float x = -w * 0.5f + w * (i + 0.5f) / n;
                    float bh = h * (1.02f + 0.1f * ProcMesh.Hash(i, 1, seed, 7));
                    var bar = Model(room, grow, tall[(seed + i) % 3], new Vector3(x, 0f, i % 2 == 0 ? -0.2f : 0.1f), bh, 30f * i + seed * 17f, barMat);
                    if (bar == null) continue;
                    // crystals jutting out of the bars toward the camera and the arena
                    Piece(grow, "Crystal", ProcMesh.Spike(seed * 7 + i, 0.7f + 0.3f * Mathf.Abs(ProcMesh.Hash(i, 2, seed, 9)), 0.16f), gem,
                        new Vector3(x, h * (0.25f + 0.5f * Mathf.Abs(ProcMesh.Hash(i, 3, seed, 11))), -0.7f), dirIn * (-35f - 20f * Mathf.Abs(ProcMesh.Hash(i, 4, seed, 13))));
                }
                // the rim: a bright seam with spikes along the edge facing the arena
                Piece(grow, "Rim", ProcMesh.Rock(seed + 9, new Vector3(0.18f, h * 0.96f, 0.3f), 1, 0.12f), rim, new Vector3(dirIn * (w * 0.5f - 0.05f), h * 0.48f, -0.6f), 0f);
                for (int i = 0; i < 3; i++)
                    Piece(grow, "RimSpike", ProcMesh.Spike(seed * 13 + i, 0.55f, 0.12f), rim, new Vector3(dirIn * (w * 0.5f - 0.02f), h * (0.2f + 0.3f * i), -0.62f), dirIn * -70f);
                float over = game?.Fx?.Materials.barrier.overTravel ?? 0.3f;
                var floorLine = new Vector3(cx, r.yMin, 0f);
                AddPart(grow, new Vector3(0f, h * 1.12f + over, 0f), floorLine, Vector3.up, 0f);
                // the core: a crystal cluster at the wall's heart, pulsing
                var heart = Group("Core", new Vector3(cx, r.yMin + h * 0.38f, -0.85f));
                Piece(heart, "Cluster", ProcMesh.CrystalCluster(seed * 3 + 5, 1.15f, 4), core, Vector3.zero, 0f);
                AddPart(heart, new Vector3(0f, h * 0.38f + 0.9f + over, 0f), floorLine, Vector3.up, 0.35f);
                Glow("CoreGlow", Points(heart), -0.75f, "d055c9", 0.7f, kit);
                Glow("RimGlow", Points(grow, "Rim"), -0.66f, "9c3c9e", 0.9f, kit); // the seam only: its spikes made a slab
                Spill(new Vector3(inner + dirIn * 1.2f, r.yMin, -1.2f), SpillHalfW, "4a2156", 0.8f, kit);
            }
            else
            {
                // a shaft: a lattice across it at the arena's edge (the floor's lip for a pit, the ceiling's for a
                // door above), two halves growing out of the walls and meeting in the middle
                float w = r.width, th = Mathf.Min(r.height, 1.7f), face = side == 'B' ? 1f : -1f;
                float cy = side == 'B' ? r.yMax - th * 0.5f : r.yMin + th * 0.5f;
                for (int s = 0; s < 2; s++)
                {
                    float dir = s == 0 ? 1f : -1f, half = w * 0.5f + 0.15f;
                    var grow = Group("Half", new Vector3(s == 0 ? r.xMin - 0.1f : r.xMax + 0.1f, cy, 0f));
                    Piece(grow, "Slab", ProcMesh.Rock(seed + s, new Vector3(half * 1.1f, th, 0.9f), 1, 0.1f), slab, new Vector3(dir * half * 0.5f, 0f, 0.3f), 0f);
                    for (int row = 0; row < 3; row++)
                    {
                        var bar = Model(room, grow, tall[(seed + row + s) % 3], new Vector3(0f, (row - 1) * th * 0.32f, row == 1 ? -0.25f : 0.05f), half * 1.05f, 40f * row + 70f * s, barMat);
                        if (bar != null) bar.localRotation = Quaternion.Euler(0f, 0f, -90f * dir) * bar.localRotation;
                    }
                    // crossing crystals: the lattice's diagonals
                    for (int i = 0; i < 3; i++)
                        Piece(grow, "Crystal", ProcMesh.Spike(seed * 11 + s * 5 + i, th * 0.95f, 0.15f), gem,
                            new Vector3(dir * half * (0.2f + 0.3f * i), -th * 0.45f, -0.7f), (i % 2 == 0 ? 35f : -35f));
                    Piece(grow, "Rim", ProcMesh.Rock(seed + 9 + s, new Vector3(half * 1.05f, 0.18f, 0.3f), 1, 0.12f), rim, new Vector3(dir * half * 0.5f, face * (th * 0.5f - 0.04f), -0.6f), 0f);
                    for (int i = 0; i < 2; i++)
                        Piece(grow, "RimSpike", ProcMesh.Spike(seed * 13 + s * 3 + i, 0.5f, 0.12f), rim, new Vector3(dir * half * (0.3f + 0.4f * i), face * th * 0.5f, -0.62f), face > 0 ? dir * -20f : 180f + dir * 20f);
                    float over = game?.Fx?.Materials.barrier.overTravel ?? 0.3f;
                    var wall = new Vector3(s == 0 ? r.xMin : r.xMax, cy, 0f);
                    AddPart(grow, new Vector3(dir * (half * 1.15f + over), 0f, 0f), wall, new Vector3(dir, 0f, 0f), 0.04f * s);
                }
                var heart = Group("Core", new Vector3(r.center.x, cy, -0.85f));
                Piece(heart, "Cluster", ProcMesh.CrystalCluster(seed * 3 + 5, Mathf.Min(1.1f, th * 0.9f), 4), core, new Vector3(0f, -face * th * 0.35f, 0f), face > 0 ? 0f : 180f);
                AddPart(heart, new Vector3(w * 0.5f + 1f + (game?.Fx?.Materials.barrier.overTravel ?? 0.3f), 0f, 0f), new Vector3(r.xMin, cy, 0f), Vector3.right, 0.4f);
                Glow("CoreGlow", Points(heart), -0.75f, "d055c9", 0.7f, kit);
                var rims = new List<Vector2>();
                foreach (var part in parts) if (part.t != null && part.t.name == "Half") rims.AddRange(Points(part.t, "Rim"));
                Glow("RimGlow", rims, -0.66f, "9c3c9e", 0.9f, kit);
                if (side == 'B') Spill(new Vector3(r.center.x, r.yMax, -1.2f), w * 0.5f + SpillHalfW, "4a2156", 0.8f, kit);
            }
            Apply();
            SetVisible(false);
        }

        static Material Toon(ZoneGame g, string a, string b, string c, string d, string emission, float e)
        {
            var m = g.NewToon(a, b, c, d);
            m.SetColor("_Emission", NucleoPalette.Hex(emission) * e);
            m.SetFloat("_CorruptImmune", 1f);
            return m;
        }

        Transform Group(string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(look, false);
            t.localPosition = at;
            shown.Add(t.gameObject);
            return t;
        }

        // A sliding part: its renderers get their own copies of the materials, so each part has its own rock line.
        void AddPart(Transform t, Vector3 travel, Vector3 planeP, Vector3 planeN, float delay)
        {
            var part = new Part { t = t, home = t.localPosition, travel = travel, planeP = planeP, planeN = planeN.normalized, delay = delay };
            var copies = new Dictionary<Material, Material>();
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    if (!copies.TryGetValue(ms[i], out var c)) { c = new Material(ms[i]); copies[ms[i]] = c; part.mats.Add(c); if (ms[i] == core) cores.Add(c); }
                    ms[i] = c;
                }
                r.sharedMaterials = ms;
            }
            parts.Add(part);
        }

        readonly List<Material> cores = new();

        // Each part's rock line in the world (the look moves with the camera every frame).
        void UpdateClip()
        {
            if (look == null) return;
            foreach (var p in parts)
            {
                var n = look.TransformDirection(p.planeN).normalized;
                var at = look.TransformPoint(p.planeP);
                var plane = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, at));
                foreach (var m in p.mats) m.SetVector("_ClipPlane", plane);
            }
        }

        static GameObject Piece(Transform parent, string name, Mesh mesh, Material m, Vector3 local, float tilt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // a Kenney model under parent at local (parent-space), its base there, height in metres
        Transform Model(RoomView room, Transform parent, string model, Vector3 local, float height, float yaw, Material m)
        {
            var go = room.PutNamedModel(model, Vector3.zero, height, yaw, m);
            if (go == null) return null;
            go.name = "Bar";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // the model is scaled uniformly to its height: a tall doorway would make its bars as wide as boulders,
            // so past ~3.6 m they only get taller, not wider
            var sc = go.transform.localScale;
            float thin = Mathf.Min(1f, 3.6f / Mathf.Max(0.1f, height));
            go.transform.localScale = new Vector3(sc.x * thin, sc.y, sc.z * thin);
            return go.transform;
        }

        /// <summary>Half-width (m) of the light a wall barrier throws on the floor at its foot (beyond the wall's own).</summary>
        const float SpillHalfW = 1.6f;

        /// <summary>The front points (x, y in the barrier's look space) of the meshes under <paramref name="t"/>, only those
        /// named <paramref name="names"/> if any are given.</summary>
        List<Vector2> Points(Transform t, params string[] names)
        {
            var pts = new List<Vector2>();
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                if (names.Length > 0 && System.Array.IndexOf(names, mf.name) < 0) continue;
                pts.AddRange(EmitterLight.FrontPoints(mf.sharedMesh, look.worldToLocalMatrix * mf.transform.localToWorldMatrix));
            }
            return pts;
        }

        // the light of a piece (luces-emisor): its own outline grown in the barrier's flat steps at depth z, additive
        // (NucleoLight mode 13), faded in with the barrier; never a disc
        void Glow(string name, List<Vector2> pts, float z, string hex, float intensity, RoomKit kit)
        {
            if (kit.fog == null || pts.Count < 3) return;
            var def = EmitterLight.Def("barrier");
            var outline = EmitterLight.Silhouette(pts, out var c);
            var at = new Vector3(c.x, c.y, z);
            Add(name, EmitterLight.Glow(EmitterLight.Around(outline, c), Vector2.zero, def, EmitterLight.Rhythm(at, def)), at, hex, intensity * def.intensity, def, kit);
        }

        // the barrier's light on the floor at its foot: a low ragged band, not an ellipse
        void Spill(Vector3 foot, float halfW, string hex, float intensity, RoomKit kit)
        {
            if (kit.fog == null) return;
            var def = EmitterLight.Def("barrier");
            Add("Spill", EmitterLight.Pool(halfW, def.poolHeight, def, EmitterLight.Rhythm(foot, def), 77), foot, hex, intensity * def.intensity, def, kit);
        }

        void Add(string name, Mesh mesh, Vector3 at, string hex, float intensity, Nucleo.Rendering.EmitterLightDef def, RoomKit kit)
        {
            var m = EmitterLight.Material(kit.fog, hex, def);
            m.SetFloat("_Intensity", 0f);
            var go = new GameObject(name);
            go.transform.SetParent(look, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glows.Add((go, m, intensity));
            shown.Add(go);
        }

        void SetVisible(bool on) { foreach (var go in shown) if (go != null) go.SetActive(on); }

        /// <summary>Shuts (true) or opens it. Shutting: the collider at once (the rules keep the hero out of a shutting
        /// doorway), the wall slams up. Opening: the collider off at once, the wall sinks.</summary>
        public void Set(bool shut, bool instant = false)
        {
            float to = shut ? 1f : 0f;
            if (Mathf.Approximately(to, target) && !instant) return;
            target = to;
            if (solid != null) solid.enabled = shut;
            if (instant) { k = to; SetVisible(to > 0f); Apply(); return; }
            var at = transform.TransformPoint(new Vector3(area.center.x, side == 'L' || side == 'R' ? area.yMin : area.center.y, -1f));
            if (shut)
            {
                SetVisible(true);
                slammed = false;
                Nucleo.Audio.NucleoAudio.Current?.Play("barrier_slam", at, 0.9f);
                game?.Fx.Play("dust-poof", at, 1.4f, side == 'R', -1.1f);
            }
            else
            {
                Nucleo.Audio.NucleoAudio.Current?.Play("barrier_open", at, 0.8f);
                game?.Fx.Play("dust-poof", at, 1.2f, side == 'L', -1.1f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            float prev = k;
            k = Mathf.MoveTowards(k, target, dt / (target > k ? rise : sink));
            if (k > 0f || prev > 0f) Apply();
            if (!slammed && k >= 1f)
            {
                slammed = true;
                var at = transform.TransformPoint(new Vector3(area.center.x, area.center.y, -1f));
                game?.Shake(0.22f);
                game?.Fx.Play("hit-spark", at, 1.4f, side == 'L', -1.3f);
            }
            if (target <= 0f && k > 0f && k < 1f && (debrisT -= dt) <= 0f) { debrisT = game?.Fx?.Materials.barrier.debrisEvery ?? 0.06f; Debris(); }
            if (k <= 0f && target <= 0f && prev > 0f) SetVisible(false);
        }

        // Grit and dust thrown from where the wall slides into the rock (its foot, or the walls of a shaft).
        void Debris()
        {
            if (game == null || look == null) return;
            var fx = game.Fx;
            var m = fx.Materials.Material(fx.Materials.barrier.material) ?? fx.Zone;
            if (m == null) return;
            int i = debrisN++;
            float h = Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(i, 1, 0, 57));
            bool wall = side == 'L' || side == 'R';
            var local = wall ? new Vector3(Mathf.Lerp(area.xMin, area.xMax, h), area.yMin, 0f)
                             : new Vector3(i % 2 == 0 ? area.xMin : area.xMax, Mathf.Lerp(area.yMin, area.yMax, h), 0f);
            var at = look.TransformPoint(local);
            float ratio = look.lossyScale.x;
            fx.Bits(m.dustBits, at + new Vector3(0f, 0f, -0.15f), new Vector2(0.12f, 0.02f) * ratio, 0.7f, 0.8f * ratio, wall ? (h < 0.5f ? -1f : 1f) : (i % 2 == 0 ? 1f : -1f),
                wall ? at.y : float.NaN, float.NaN, fx.Texel * ratio);
            if (i % 3 == 0) fx.Play("dust-poof", at, 0.6f * ratio, h < 0.5f, at.z - 0.12f, 1.6f, 10);
        }

        void LateUpdate()
        {
            if (look == null || !(k > 0f || target > 0f)) return;
            var cam = game != null ? game.WorldCamera : null;
            var o = transform.position;
            if (cam == null || cam.orthographic) { look.position = o + new Vector3(0f, 0f, Front); look.localScale = Vector3.one; UpdateClip(); return; }
            var c = cam.transform.position;
            float d0 = o.z - c.z;
            if (d0 <= 0.5f) return;
            float ratio = Mathf.Clamp((o.z + Front - c.z) / d0, 0.1f, 1f);
            look.position = c + (o - c) * ratio;
            look.localScale = Vector3.one * ratio;
            UpdateClip();
        }

        // the core's pulse (pulsos-propios, luz-zonas.json "barrierCore"): an uneven throb in flat steps with a spike now
        // and then, at this barrier's own rate
        float Pulse { get { var d = Nucleo.Rendering.Pulses.Def("barrierCore"); return Nucleo.Rendering.Pulses.Throb(clock, Nucleo.Rendering.Pulses.Instance(transform.position, d), d); } }

        void Apply()
        {
            foreach (var p in parts)
            {
                if (p.t == null) continue;
                // shutting: slides out of the rock, eased out with an overshoot (the slam); opening: slides back into
                // it, gathering speed. Position only: the scale stays 1.
                float e = BarrierSlide.Ease(k, p.delay, target > 0f);
                p.t.localPosition = p.home + BarrierSlide.Offset(e, p.travel);
                p.t.localScale = Vector3.one;
            }
            UpdateClip();
            float pulse = Pulse;
            foreach (var c in cores) c.SetColor("_Emission", coreColor * (0.7f + 0.9f * pulse));
            foreach (var gl in glows)
                gl.m.SetFloat("_Intensity", gl.full * k * k * (gl.go.name == "CoreGlow" ? 0.6f + 0.4f * pulse : 1f));
        }
    }
}
