using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using Nucleo.World.Enemies;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The world reacts to the golem (design/arte/capas-de-vida.md, "El mundo reacciona al gólem"), one per room, built
    /// by <see cref="RoomView"/> and gone with it. Ambience only: no combat, no damage.
    /// <list type="bullet">
    /// <item>Plants give way: the golem's <see cref="WakeField"/> is handed to the foliage shaders every frame (16 vectors,
    /// whatever the number of plants; NucleoCommon.hlsl NucleoWakeAt).</item>
    /// <item>Weight: a hard landing or a Pisotón shakes the plants round it, scares the creatures within hearing and drops
    /// leaves, dust or grit from the ceiling above (pebbles in interiors): <see cref="LifeDebris"/>, one draw call.</item>
    /// <item>Small creatures (<see cref="Critter"/>): beetles and crabs that flee and come back, bats and birds that are
    /// startled off, moths drawn to the core. At most vida.json <c>maxCrittersPerRoom</c>.</item>
    /// </list>
    /// Rules in Nucleo.Gameplay.WorldLife (unit-tested); values in Resources/vida.json.
    /// </summary>
    public sealed class RoomLife : MonoBehaviour
    {
        /// <summary>A walkable floor run (world): top height and x range.</summary>
        public struct Floor { public float y, minX, maxX; }
        /// <summary>A wall face (world): its x, its y run, and the side the air is on (+1 right, -1 left).</summary>
        public struct Wall { public float x, minY, maxY; public int side; }

        static readonly int WakeId = Shader.PropertyToID("_NucleoWake"), GateId = Shader.PropertyToID("_NucleoWakeGate");
        readonly Vector4[] pack = new Vector4[WakeField.Count];
        readonly List<CritterView> views = new();
        readonly List<Material> owned = new();
        readonly Dictionary<string, Material> paints = new();
        ZoneGame game;
        LifeConfig cfg;
        LifeBiome biome;
        WakeField wake;
        StillWatch still;
        List<Vector2> ceilings;
        List<Rect> pools;
        List<Vector2> shores;
        List<Wall> walls;
        System.Func<Vector3, bool> isAir;
        bool sky;
        int seed, impacts;

        /// <summary>The creatures (captures and logs).</summary>
        public IEnumerable<Critter> Critters { get { foreach (var v in views) yield return v.brain; } }

        /// <summary>Spawns the room's creatures and starts the wake.</summary>
        public void Init(ZoneGame zone, LifeConfig config, LifeBiome lifeBiome, List<Floor> floors, List<Vector2> ceilingSpots, List<Rect> waterPools, List<Vector2> waterShores, List<Wall> wallFaces, Rect room, bool openSky, int roomSeed, System.Func<Vector3, bool> air)
        {
            game = zone; cfg = config; biome = lifeBiome; ceilings = ceilingSpots; sky = openSky; seed = roomSeed; isAir = air;
            pools = waterPools ?? new List<Rect>(); walls = wallFaces ?? new List<Wall>(); shores = waterShores ?? new List<Vector2>();
            wake = new WakeField(cfg.bend);
            still = new StillWatch(cfg.stillSpeed);
            allFloors = floors; roomRect = room; countWidth = room.width;
            Spawn(floors, ceilingSpots);
        }

        List<Floor> allFloors;
        Rect roomRect;
        float countWidth;
        bool gathered;

        /// <summary>QA only (<c>-nucleoLifeNear</c>, production/qa/evidence/mundo-reacciona): the room's creatures are
        /// spawned again round where the golem arrived (its floor, the ceiling above, the air ahead), so an unattended
        /// capture finds them. Never set in play.</summary>
        void GatherNear(Vector2 g)
        {
            gathered = true;
            Debug.Log($"[Life] gathered round the golem x={g.x:F1} y={g.y:F1}");
            var floors = allFloors.FindAll(f => Mathf.Abs(f.y - g.y) < 0.6f && f.maxX > g.x - 6f && f.minX < g.x + 14f);
            for (int i = 0; i < floors.Count; i++) { var f = floors[i]; f.minX = Mathf.Max(f.minX, g.x - 6f); f.maxX = Mathf.Min(f.maxX, g.x + 14f); floors[i] = f; }
            var spots = ceilings.FindAll(c => c.x > g.x + 3.5f && c.x < g.x + 14f && c.y < g.y + 10.5f); // perches out of fright range
            foreach (var v in views) v.Remove();
            views.Clear();
            var keep = ceilings; ceilings = spots;
            var keepPools = pools; pools = pools.FindAll(p => p.xMax > g.x - 6f && p.xMin < g.x + 16f && p.yMin < g.y + 6f && p.yMax > g.y - 12f);
            var keepShores = shores; shores = shores.FindAll(p => p.x > g.x - 6f && p.x < g.x + 14f && Mathf.Abs(p.y - g.y) < 6f);
            var keepWalls = walls; walls = walls.FindAll(w => w.x > g.x - 8f && w.x < g.x + 16f && w.minY < g.y + 6f && w.maxY > g.y - 1f);
            var r = roomRect; r.xMin = Mathf.Max(r.xMin, g.x - 4f); r.xMax = Mathf.Min(r.xMax, g.x + 14f);
            roomRect = r;
            Spawn(floors, spots);
            ceilings = keep; pools = keepPools; walls = keepWalls; shores = keepShores;
        }

        void Spawn(List<Floor> floors, List<Vector2> ceilingSpots)
        {
            var room = roomRect;
            if (biome == null) return;
            var counts = cfg.Counts(biome, countWidth, sky, pools.Count > 0);
            float totalRun = 0f; foreach (var f in floors) totalRun += f.maxX - f.minX;
            int k = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                var sp = cfg.Species(biome.life[i].species);
                if (sp == null || counts[i] <= 0) continue;
                var model = BakedModel.Get(game.CreatureModel(sp.model));
                if (model == null) { Debug.LogWarning($"[Life] no model '{sp.model}'"); continue; }
                for (int j = 0; j < counts[i]; j++)
                {
                    k++;
                    Critter c = null;
                    for (int attempt = 0; attempt < 6 && c == null; attempt++) c = Place(sp, floors, ceilingSpots, totalRun, room, k * 13 + attempt * 101);
                    if (c == null) continue;
                    views.Add(new CritterView(transform, this, sp, model, c, placedSide));
                }
            }
            string list = ""; foreach (var v in views) list += $" {v.brain.S.id}@{v.brain.Home.x:F1},{v.brain.Home.y:F1}";
            Debug.Log($"[Life] {views.Count} creatures:{list}");
        }

        float H(int a, int b) => Mathf.Abs(ProcMesh.Hash(a, b, 41, seed));

        bool Taken(Vector2 p, float r) { foreach (var v in views) if ((v.brain.Home - p).sqrMagnitude < r * r) return true; return false; }

        int placedSide; // wall side of the last creature placed (0 = not on a wall)

        // A home for one creature, or null if this try found no place for it.
        Critter Place(LifeSpecies sp, List<Floor> floors, List<Vector2> ceilings, float totalRun, Rect room, int salt)
        {
            placedSide = 0;
            Floor PickFloor()
            {
                float r = H(salt, 1) * totalRun;
                foreach (var f in floors) { r -= f.maxX - f.minX; if (r <= 0f) return f; }
                return floors[floors.Count - 1];
            }
            switch (sp.Motion)
            {
                case CritterMotion.Run when sp.OnWall:
                {
                    if (walls.Count == 0) return null;
                    var w = walls[Mathf.Min(walls.Count - 1, Mathf.FloorToInt(H(salt, 2) * walls.Count))];
                    float y = Mathf.Lerp(w.minY, w.maxY, 0.2f + 0.6f * H(salt, 3));
                    float x = w.x + w.side * 0.45f; // on the drawn face: the rock mesh bulges past its cell
                    if (Taken(new Vector2(x, y), 1f)) return null;
                    placedSide = w.side;
                    return new Critter(sp, new Vector2(x, y), new Rect(x, w.minY, 0f, w.maxY - w.minY), salt);
                }
                case CritterMotion.Swim:
                {
                    if (pools.Count == 0) return null;
                    var p = pools[Mathf.Min(pools.Count - 1, Mathf.FloorToInt(H(salt, 2) * pools.Count))];
                    // inside: off the banks, under the surface, above the bed
                    var inner = Rect.MinMaxRect(p.xMin + 0.5f, p.yMin + 0.35f, p.xMax - 0.5f, p.yMax - 0.6f);
                    if (inner.width < 1f || inner.height < 0.3f) return null;
                    var home = new Vector2(Mathf.Lerp(inner.xMin + sp.wander, inner.xMax - sp.wander, H(salt, 3)), Mathf.Lerp(inner.yMin, inner.yMax, 0.3f + 0.6f * H(salt, 4)));
                    home.x = Mathf.Clamp(home.x, inner.xMin, inner.xMax);
                    return new Critter(sp, home, inner, salt);
                }
                case CritterMotion.Run:
                {
                    if (floors.Count == 0) return null;
                    var f = PickFloor();
                    float x = Mathf.Lerp(f.minX + 0.4f, f.maxX - 0.4f, H(salt, 2));
                    return new Critter(sp, new Vector2(x, f.y), f.minX, f.maxX, salt);
                }
                case CritterMotion.Moth:
                {
                    if (floors.Count == 0) return null;
                    var f = PickFloor();
                    var home = new Vector2(Mathf.Lerp(f.minX + 0.5f, f.maxX - 0.5f, H(salt, 2)), f.y + 1.2f + 0.8f * H(salt, 3));
                    return isAir(home) && isAir(home + Vector2.up * sp.wander) ? new Critter(sp, home, home.x, home.x, salt) : null;
                }
                default:
                    if (sp.Circles)
                    {
                        bool cross = sp.perch == "cross";
                        if ((!sky && !cross) || floors.Count == 0) return null;
                        var f = PickFloor();
                        var home = new Vector2(Mathf.Lerp(f.minX, f.maxX, H(salt, 2)), f.y + Mathf.Lerp(sp.altitudeMin, sp.altitudeMax, H(salt, 3)));
                        if (!isAir(home)) return null;
                        if (cross) // its whole pass must be open air
                            for (int k = -4; k <= 4; k++) if (!isAir(home + new Vector2(sp.wander * k / 4f, 0f))) return null;
                        return new Critter(sp, home, home.x, home.x, salt);
                    }
                    if (sp.Stands)
                    {
                        if (floors.Count == 0) return null;
                        // on a shore if the room has water: the floor end nearest a pool's surface
                        Vector2 best = default; float bestD = float.MaxValue;
                        foreach (var f in floors)
                            foreach (var p in pools)
                            {
                                if (Mathf.Abs(f.y - p.yMax) > 1.6f) continue;
                                foreach (float x in new[] { f.minX + 0.6f, f.maxX - 0.6f })
                                {
                                    float d = x < p.xMin ? p.xMin - x : x > p.xMax ? x - p.xMax : 0f;
                                    d += H(salt, Mathf.RoundToInt(x * 7f)) * 2f; // not always the same shore
                                    if (d < bestD && d < 5f && !Taken(new Vector2(x, f.y), 1.5f)) { bestD = d; best = new Vector2(x, f.y); }
                                }
                            }
                        if (bestD == float.MaxValue && shores.Count > 0)
                        {
                            // no dry bank by the water: it wades in the shallows by a rock (legs in the water)
                            for (int k = 0; k < 4 && bestD == float.MaxValue; k++)
                            {
                                var p = shores[Mathf.Min(shores.Count - 1, Mathf.FloorToInt(H(salt, 5 + k) * shores.Count))];
                                if (!Taken(p, 1.5f) && isAir(p + Vector2.up * 1.2f)) { best = p + Vector2.down * 0.3f; bestD = 0f; }
                            }
                        }
                        if (bestD == float.MaxValue)
                        {
                            var f = PickFloor();
                            best = new Vector2(Mathf.Lerp(f.minX + 0.6f, f.maxX - 0.6f, H(salt, 2)), f.y);
                            if (Taken(best, 1.5f)) return null;
                        }
                        return new Critter(sp, best, best.x, best.x, salt);
                    }
                    if (ceilings.Count == 0) return null;
                    // a cluster: beside the last of its kind while that one's group is not full
                    if (sp.cluster > 1)
                    {
                        Critter anchor = null; int group = 0;
                        foreach (var v in views)
                            if (v.brain.S == sp) { if (anchor == null || (v.brain.Home - anchor.Home).sqrMagnitude > 1.44f) { anchor = v.brain; group = 0; } group++; }
                        if (anchor != null && group < sp.cluster)
                            for (int k = 1; k <= 4; k++)
                            {
                                float dx = (k % 2 == 1 ? 1f : -1f) * 0.32f * ((k + 1) / 2);
                                var mate = new Vector2(anchor.Home.x + dx, anchor.Home.y - 0.06f * k);
                                if (Taken(mate, 0.2f)) continue;
                                foreach (var c in ceilings)
                                    if (Mathf.Abs(c.x - mate.x) < 0.55f && Mathf.Abs(c.y - anchor.Home.y) < 0.1f)
                                        return new Critter(sp, mate, mate.x, mate.x, salt);
                            }
                    }
                    var spot = ceilings[Mathf.Min(ceilings.Count - 1, Mathf.FloorToInt(H(salt, 2) * ceilings.Count))];
                    if (Taken(spot, 1f)) return null; // not two on one perch
                    return new Critter(sp, spot, spot.x, spot.x, salt);
            }
        }

        /// <summary>Material for a creature's source material (cached per species and material, owned by the room).</summary>
        internal Material Paint(LifeSpecies sp, string source)
        {
            if (paints.TryGetValue(sp.id + "/" + source, out var cached)) return cached;
            EnemyPaint any = null, own = null;
            foreach (var e in sp.paint) { if (e.material == source) own = e; else if (e.material == "*") any = e; }
            var p = own ?? any ?? new EnemyPaint { shadow = "2a1d17", mid = "3a2921", light = "5a3d2b", high = "7f5738" };
            var m = game.NewToon(p.shadow, p.mid, p.light, p.high);
            m.SetFloat("_CorruptImmune", 1f);
            m.SetColor("_Emission", NucleoPalette.Hex(p.light) * Mathf.Max(p.emission, sp.emission));
            owned.Add(m); paints[sp.id + "/" + source] = m;
            return m;
        }

        /// <summary>The <see cref="LifeSpecies.edge"/> shell's material (back faces pushed out; cached per species, owned by
        /// the room), or null when the species has none.</summary>
        internal Material Edge(LifeSpecies sp)
        {
            if (string.IsNullOrEmpty(sp.edge)) return null;
            if (paints.TryGetValue(sp.id + "/#edge", out var cached)) return cached;
            var m = game.NewToon(sp.edge, sp.edge, sp.edge, sp.edge);
            m.SetFloat("_CorruptImmune", 1f); m.SetFloat("_Cull", 1f); m.SetFloat("_HullWidth", sp.edgeWidth);
            m.SetColor("_Emission", NucleoPalette.Hex(sp.edge) * sp.edgeGlow);
            owned.Add(m); paints[sp.id + "/#edge"] = m;
            return m;
        }

        void Update()
        {
            var giant = game != null ? game.Giant : null;
            if (giant == null || giant.Motor == null) return;
            float dt = Time.deltaTime;
            Vector2 feet = giant.transform.position;
            if (!gathered && QaNear) GatherNear(feet);
            var vel = giant.Motor.Velocity;
            wake.Step(dt, feet, vel);
            float speed = giant.Motor.Grounded ? Mathf.Abs(vel.x) : vel.magnitude; // grounded, the motor's resting vy is not motion
            still.Tick(dt, speed);
            for (int i = 0; i < pack.Length; i++) pack[i] = wake.Pack(i);
            Shader.SetGlobalVectorArray(WakeId, pack);
            var b = cfg.bend;
            Shader.SetGlobalVector(GateId, new Vector4(b.zMin, b.zMax, b.nearWeight, b.maxBend));
            var sense = new LifeSense { golem = feet + Vector2.up, core = game.GolemCore, speed = speed, stillFor = still.StillFor, inWater = giant.InWater };
            foreach (var v in views) v.Tick(dt, sense);
        }

        static readonly bool QaNear = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoLifeNear") >= 0;

        // The wake is a global: off as soon as the room goes (the next room sets its own the next frame).
        void OnDisable() => Shader.SetGlobalVector(GateId, Vector4.zero);

        void OnDestroy() { foreach (var m in owned) if (m != null) Destroy(m); }

        /// <summary>A landing at <paramref name="speed"/> m/s: hard ones (heavy, or above vida.json hardLandingSpeed)
        /// shake the room.</summary>
        public void Landing(Vector3 at, float speed, bool heavy)
        {
            if (!heavy && speed < cfg.impact.hardLandingSpeed) return;
            Impact(at, 1f);
        }

        /// <summary>A Pisotón reached the ground at <paramref name="at"/>.</summary>
        public void Stomp(Vector3 at) => Impact(at, cfg.impact.stompScale);

        void Impact(Vector3 at, float scale)
        {
            impacts++;
            wake.Impact(at, scale);
            var g = game.Giant != null ? (Vector2)game.Giant.transform.position : (Vector2)at;
            foreach (var v in views) v.brain.Hear(at, cfg.impact.hearRadius * scale, g);
            int fell = SpawnDebris(at, scale);
            Debug.Log($"[Life] impact x={at.x:F1} y={at.y:F1} scale={scale:F1} debris={fell} t={Time.timeSinceLevelLoad:F2}");
        }

        // Debris from the ceiling cells above the impact; pebbles too in interiors. Returns the motes spawned.
        int SpawnDebris(Vector3 at, float scale)
        {
            if (biome == null || game.Fx == null || game.Fx.SpriteShader == null) return 0;
            var im = cfg.impact;
            var from = new List<Vector2>();
            float half = im.debrisHalfWidth * scale;
            foreach (var c in ceilings)
                if (Mathf.Abs(c.x - at.x) <= half && c.y > at.y + 1.5f && c.y < at.y + im.ceilingReach * scale) from.Add(c);
            if (from.Count == 0) return 0;
            var d = biome.debris;
            var cols = Colors(d.colors, "8a7a5c");
            var pcols = Colors(d.pebbleColors, "4a4034");
            int motes = Mathf.RoundToInt(im.debrisCount * scale), stones = sky ? 0 : Mathf.RoundToInt(im.pebbles * scale);
            LifeDebris.Spawn(from, at.y, motes, stones, d.kind, cols, pcols, game.Fx.SpriteShader, game.Fx.Texel, seed * 31 + impacts,
                p => isAir(p));
            return motes + stones;
        }

        static Color[] Colors(string[] hex, string fallback)
        {
            if (hex == null || hex.Length == 0) return new[] { NucleoPalette.Hex(fallback) };
            var c = new Color[hex.Length];
            for (int i = 0; i < c.Length; i++) c[i] = NucleoPalette.Hex(hex[i]);
            return c;
        }

        /// <summary>One creature on screen: its baked model posed from its <see cref="Critter"/>. Hanging creatures hang
        /// upside down and sway a little; wall-runners are turned so their back faces the air; eyes may flash.</summary>
        sealed class CritterView
        {
            static readonly int EmissionId = Shader.PropertyToID("_Emission");
            public readonly Critter brain;
            readonly LifeSpecies s;
            readonly Transform pose, yaw;
            readonly BakedPlayer anim;
            readonly float baseScale, wallRoll;
            readonly Transform model;
            readonly MeshRenderer mr;
            readonly MeshFilter mf, edgeFilter;
            readonly int eyes = -1;
            readonly Color eyeLight;
            readonly MaterialPropertyBlock mpb;
            float shown = 1f, roll, blinkIn, blinkLeft, phase;
            CritterState last;

            public CritterView(Transform parent, RoomLife life, LifeSpecies species, BakedModel m, Critter c, int wallSide)
            {
                brain = c; s = species; last = c.State;
                pose = new GameObject("Critter_" + s.id).transform; pose.SetParent(parent, false);
                yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
                model = new GameObject("Model").transform; model.SetParent(yaw, false);
                var rb = m.RestBounds;
                float extent = s.measure == "x" ? rb.size.x : s.measure == "y" ? rb.size.y : rb.size.z;
                baseScale = s.size / Mathf.Max(0.001f, extent);
                model.localScale = Vector3.one * baseScale;
                mf = model.gameObject.AddComponent<MeshFilter>();
                mr = model.gameObject.AddComponent<MeshRenderer>();
                var mats = new Material[m.Materials.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = life.Paint(s, m.Materials[i]);
                    if (m.Materials[i] == "Eyes" || m.Materials[i] == "Eye") { eyes = i; eyeLight = mats[i].GetColor(EmissionId); }
                }
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                anim = new BakedPlayer(m, mf);
                var edgeMat = life.Edge(s);
                if (edgeMat != null)
                {
                    // the light edge: the same frames again as a back-face shell pushed out (Enemy's hull, always on)
                    var hull = new GameObject("Edge");
                    hull.transform.SetParent(model, false);
                    edgeFilter = hull.AddComponent<MeshFilter>();
                    var hr = hull.AddComponent<MeshRenderer>();
                    var hm = new Material[mats.Length];
                    for (int i = 0; i < hm.Length; i++) hm[i] = edgeMat;
                    hr.sharedMaterials = hm;
                    hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                // on a wall the creature's back points into the air: left-side air turns it +90 (back to -x), right -90
                wallRoll = wallSide > 0 ? -90f : wallSide < 0 ? 90f : 0f;
                roll = s.Hangs ? 180f : wallRoll;
                phase = Mathf.Abs(ProcMesh.Hash(c.Home.GetHashCode(), 1, 1, 1));
                if (s.blinkEvery > 0f && eyes >= 0) { mpb = new MaterialPropertyBlock(); blinkIn = s.blinkEvery * (0.3f + phase); }
                anim.Play(s.Hangs && !string.IsNullOrEmpty(s.perchClip) ? s.perchClip : (s.Motion == CritterMotion.Run ? s.idleClip : s.moveClip), true, true, phase);
                if (edgeFilter != null) edgeFilter.sharedMesh = mf.sharedMesh;
                Place();
            }

            public void Tick(float dt, in LifeSense sense)
            {
                brain.Tick(dt, sense);
                if (brain.State != last) { Debug.Log($"[Life] {s.id} {last}->{brain.State} x={brain.Pos.x:F1} y={brain.Pos.y:F1} t={Time.timeSinceLevelLoad:F2}"); last = brain.State; }
                bool perched = s.Motion == CritterMotion.Fly && !s.Circles && brain.State == CritterState.Idle;
                string clip = s.Motion == CritterMotion.Run
                    ? (brain.Moving ? (brain.State == CritterState.Flee && !string.IsNullOrEmpty(s.fleeClip) ? s.fleeClip : s.moveClip) : s.idleClip)
                    : perched && !string.IsNullOrEmpty(s.perchClip) ? s.perchClip
                    : s.Motion == CritterMotion.Swim && !brain.Moving ? s.idleClip : s.moveClip;
                anim.Play(clip, true);
                anim.Speed = brain.State == CritterState.Flee ? 1.8f : 1f;
                anim.Tick(dt);
                if (edgeFilter != null) edgeFilter.sharedMesh = mf.sharedMesh;
                // out of sight: shrinks into its crack (run) or away (fly); fades back in on the way home. Swimmers stay
                // in view, still, in the far corner of their pool.
                bool gone = (brain.State == CritterState.Hidden && s.Motion != CritterMotion.Swim)
                            || (s.Motion == CritterMotion.Fly && brain.State == CritterState.Flee && brain.StateTime > s.fleeTime - 0.35f);
                shown = Mathf.MoveTowards(shown, gone ? 0f : 1f, dt * 4f);
                // a hanging bat turns over once it has dropped off its perch and again in the last half metre home
                bool upside = s.Hangs && (perched || (brain.State == CritterState.Flee && brain.StateTime < Critter.DropTime)
                                          || (brain.State == CritterState.Return && (brain.Pos - brain.Home).sqrMagnitude < 0.25f));
                float wantRoll = s.Hangs ? (upside ? 180f : 0f) : wallRoll;
                roll = Mathf.MoveTowards(roll, wantRoll, 720f * dt);
                Blink(dt);
                Place();
            }

            // Eyes flash now and then (bats in the dark read as animals, not roots).
            void Blink(float dt)
            {
                if (mpb == null) return;
                if (blinkLeft > 0f)
                {
                    blinkLeft -= dt;
                    if (blinkLeft <= 0f) { mpb.Clear(); mr.SetPropertyBlock(mpb, eyes); blinkIn = s.blinkEvery * (0.5f + Mathf.Repeat(phase * 7.31f + Time.time, 1f)); }
                    return;
                }
                blinkIn -= dt;
                if (blinkIn > 0f) return;
                blinkLeft = s.blinkTime;
                mpb.SetColor(EmissionId, eyeLight * s.blinkGlow + Color.white * 0.15f);
                mr.SetPropertyBlock(mpb, eyes);
            }

            public void Remove() => Object.Destroy(pose.gameObject);

            void Place()
            {
                float r = roll;
                if (s.sway > 0f && s.Motion == CritterMotion.Fly && !s.Circles && brain.State == CritterState.Idle)
                    r += s.sway * Mathf.Sin(Time.time * (1.1f + 0.4f * phase) + phase * 6.28f); // a leaf-light sway on the perch
                var rot = Quaternion.Euler(0f, 0f, r);
                pose.SetPositionAndRotation(new Vector3(brain.Pos.x, brain.Pos.y, s.z), rot);
                pose.gameObject.SetActive(shown > 0.01f);
                model.localScale = Vector3.one * baseScale * shown;
                // upside down, left and right swap; on a wall, "forward" is up or down the wall
                int face = roll > 90f ? -brain.Facing : brain.Facing;
                if (wallRoll != 0f) face = wallRoll > 0f ? brain.Facing : -brain.Facing; // +90: local right is up
                yaw.localRotation = Quaternion.Euler(0f, face > 0 ? s.facingYaw : -s.facingYaw, 0f);
            }
        }
    }

    /// <summary>Debris shaken off the ceiling by an impact (<see cref="RoomLife"/>): pixel quads in one mesh, falling
    /// from the ceiling spots after a short rumble. Leaves flutter and sway, dust drifts down and fades, grit drops fast;
    /// pebbles fall hard, bounce once on the floor and lie a moment. Budget: at most <see cref="Max"/> quads, one draw
    /// call, a few seconds.</summary>
    public sealed class LifeDebris : MonoBehaviour
    {
        /// <summary>Upper bound on quads per impact.</summary>
        public const int Max = 80;
        struct Bit { public Vector3 p, v; public float delay, floor, phase, life; public Color c; public int size; public bool stone, bounced; }
        Bit[] bits; Mesh mesh; Material mat; float t, texel, end, gravity, drag, sway;
        Vector3[] verts; Color[] cols;

        static float H(int i, int k, int s) => Mathf.Abs(ProcMesh.Hash(i, k, 0, s));

        /// <summary>Starts the debris of one impact: <paramref name="motes"/> from the <paramref name="spots"/> (ceiling
        /// undersides, world) and <paramref name="stones"/> pebbles; <paramref name="air"/> finds each one's floor.</summary>
        public static void Spawn(List<Vector2> spots, float impactY, int motes, int stones, string kind, Color[] colors, Color[] stoneColors, Shader shader, float pixel, int seed, System.Func<Vector2, bool> air)
        {
            var go = new GameObject("Life_debris");
            go.AddComponent<LifeDebris>().Begin(spots, impactY, Mathf.Clamp(motes, 0, Max), Mathf.Clamp(stones, 0, 8), kind, colors, stoneColors, shader, pixel, seed, air);
        }

        void Begin(List<Vector2> spots, float impactY, int motes, int stones, string kind, Color[] colors, Color[] stoneColors, Shader shader, float pixel, int seed, System.Func<Vector2, bool> air)
        {
            texel = pixel;
            (gravity, drag, sway) = kind switch { "leaves" => (2.2f, 2.4f, 0.5f), "grit" => (9f, 0.2f, 0f), _ => (3.5f, 1.2f, 0.12f) };
            int n = Mathf.Min(Max, motes + stones);
            if (n == 0) { Destroy(gameObject); return; }
            bits = new Bit[n];
            float lowY = impactY, highY = impactY;
            for (int i = 0; i < n; i++)
            {
                var sp = spots[Mathf.Min(spots.Count - 1, Mathf.FloorToInt(H(i, 1, seed) * spots.Count))];
                var p = new Vector3(sp.x + (H(i, 2, seed) - 0.5f) * 0.9f, sp.y - 0.05f, -0.8f - 0.3f * H(i, 3, seed));
                // its floor: the first solid below it
                float floor = p.y;
                while (floor > impactY - 12f && air(new Vector2(p.x, floor - 0.25f))) floor -= 0.25f;
                bool stone = i >= motes;
                bits[i] = new Bit
                {
                    p = p, v = new Vector3((H(i, 4, seed) - 0.5f) * 0.4f, 0f, 0f),
                    delay = (stone ? 0.05f : 0.1f) + 0.5f * H(i, 5, seed), floor = floor, phase = H(i, 6, seed) * 6.28f,
                    life = stone ? 2.2f : kind == "leaves" ? 4.5f : 2.6f,
                    c = (stone ? stoneColors[i % stoneColors.Length] : colors[i % colors.Length]).linear,
                    size = stone ? 3 + (H(i, 7, seed) < 0.4f ? 1 : 0) : (kind == "leaves" ? 2 + (H(i, 7, seed) < 0.4f ? 1 : 0) : H(i, 7, seed) < 0.4f ? 2 : 1), stone = stone,
                };
                end = Mathf.Max(end, bits[i].delay + bits[i].life);
                lowY = Mathf.Min(lowY, floor); highY = Mathf.Max(highY, p.y);
            }
            verts = new Vector3[n * 4]; cols = new Color[n * 4];
            var uv = new Vector2[n * 4]; var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int b = i * 4, k = i * 6;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(0, 1); uv[b + 3] = new Vector2(1, 1);
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
            }
            mesh = new Mesh { name = "LifeDebris" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            float cx = 0f; foreach (var s in spots) cx += s.x; cx /= spots.Count;
            mesh.bounds = new Bounds(new Vector3(cx, (lowY + highY) * 0.5f, -0.9f), new Vector3(20f, highY - lowY + 4f, 2f));
            mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Refresh(0f);
        }

        void Refresh(float dt)
        {
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i];
                float a = t - b.delay;
                bool on = a >= 0f && a < b.life;
                if (a >= 0f && dt > 0f)
                {
                    float g = b.stone ? 9.8f : gravity;
                    b.v.y -= g * dt;
                    if (!b.stone) b.v *= 1f / (1f + drag * dt);
                    b.p += b.v * dt;
                    if (!b.stone && sway > 0f) b.p.x += Mathf.Sin(a * 3.1f + b.phase) * sway * dt * 2f;
                    if (b.p.y <= b.floor)
                    {
                        b.p.y = b.floor;
                        if (b.stone && !b.bounced) { b.v = new Vector3((b.phase - 3.1f) * 0.25f, -b.v.y * 0.3f, 0f); b.bounced = true; }
                        else b.v = Vector3.zero;
                    }
                }
                var p = b.p;
                p.x = Mathf.Round(p.x / texel) * texel; p.y = Mathf.Round(p.y / texel) * texel;
                float k = a / b.life;
                float alpha = !on ? 0f : k < 0.75f ? 1f : ((int)(a * 16f + i) % 2 == 0 ? 1f : 0.4f);
                float s = b.size * texel;
                int q = i * 4;
                verts[q] = p; verts[q + 1] = p + new Vector3(s, 0, 0); verts[q + 2] = p + new Vector3(0, s, 0); verts[q + 3] = p + new Vector3(s, s, 0);
                var c = b.c; c.a = alpha;
                cols[q] = cols[q + 1] = cols[q + 2] = cols[q + 3] = c;
            }
            mesh.vertices = verts; mesh.colors = cols;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (t >= end) { Destroy(mesh); Destroy(mat); Destroy(gameObject); return; }
            Refresh(dt);
        }
    }
}
