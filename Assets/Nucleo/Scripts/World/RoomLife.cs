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
        System.Func<Vector3, bool> isAir;
        bool sky;
        int seed, impacts;

        /// <summary>The creatures (captures and logs).</summary>
        public IEnumerable<Critter> Critters { get { foreach (var v in views) yield return v.brain; } }

        /// <summary>Spawns the room's creatures and starts the wake.</summary>
        public void Init(ZoneGame zone, LifeConfig config, LifeBiome lifeBiome, List<Floor> floors, List<Vector2> ceilingSpots, Rect room, bool openSky, int roomSeed, System.Func<Vector3, bool> air)
        {
            game = zone; cfg = config; biome = lifeBiome; ceilings = ceilingSpots; sky = openSky; seed = roomSeed; isAir = air;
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
            var floors = allFloors.FindAll(f => Mathf.Abs(f.y - g.y) < 0.6f && f.maxX > g.x - 6f && f.minX < g.x + 14f);
            for (int i = 0; i < floors.Count; i++) { var f = floors[i]; f.minX = Mathf.Max(f.minX, g.x - 6f); f.maxX = Mathf.Min(f.maxX, g.x + 14f); floors[i] = f; }
            var spots = ceilings.FindAll(c => c.x > g.x - 3f && c.x < g.x + 12f && c.y < g.y + 9f);
            foreach (var v in views) v.Remove();
            views.Clear();
            var keep = ceilings; ceilings = spots;
            var r = roomRect; r.xMin = Mathf.Max(r.xMin, g.x - 4f); r.xMax = Mathf.Min(r.xMax, g.x + 14f);
            roomRect = r;
            Spawn(floors, spots);
            ceilings = keep;
        }

        void Spawn(List<Floor> floors, List<Vector2> ceilingSpots)
        {
            var room = roomRect;
            if (biome == null) return;
            var counts = cfg.Counts(biome, countWidth, sky);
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
                    views.Add(new CritterView(transform, this, sp, model, c));
                }
            }
            string list = ""; foreach (var v in views) list += $" {v.brain.S.id}@{v.brain.Home.x:F1},{v.brain.Home.y:F1}";
            Debug.Log($"[Life] {views.Count} creatures:{list}");
        }

        float H(int a, int b) => Mathf.Abs(ProcMesh.Hash(a, b, 41, seed));

        // A home for one creature, or null if this try found no place for it.
        Critter Place(LifeSpecies sp, List<Floor> floors, List<Vector2> ceilings, float totalRun, Rect room, int salt)
        {
            Floor PickFloor()
            {
                float r = H(salt, 1) * totalRun;
                foreach (var f in floors) { r -= f.maxX - f.minX; if (r <= 0f) return f; }
                return floors[floors.Count - 1];
            }
            switch (sp.Motion)
            {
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
                        if (!sky || floors.Count == 0) return null;
                        var f = PickFloor();
                        var home = new Vector2(Mathf.Lerp(f.minX, f.maxX, H(salt, 2)), f.y + Mathf.Lerp(sp.altitudeMin, sp.altitudeMax, H(salt, 3)));
                        return isAir(home) ? new Critter(sp, home, home.x, home.x, salt) : null;
                    }
                    if (ceilings.Count == 0) return null;
                    var spot = ceilings[Mathf.Min(ceilings.Count - 1, Mathf.FloorToInt(H(salt, 2) * ceilings.Count))];
                    foreach (var v in views) if ((v.brain.Home - spot).sqrMagnitude < 1f) return null; // not two on one perch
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
            var sense = new LifeSense { golem = feet + Vector2.up, core = game.GolemCore, speed = speed, stillFor = still.StillFor };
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

        /// <summary>One creature on screen: its baked model posed from its <see cref="Critter"/>.</summary>
        sealed class CritterView
        {
            public readonly Critter brain;
            readonly LifeSpecies s;
            readonly Transform pose, yaw;
            readonly BakedPlayer anim;
            readonly float baseScale;
            readonly Transform model;
            float shown = 1f, roll;
            CritterState last;

            public CritterView(Transform parent, RoomLife life, LifeSpecies species, BakedModel m, Critter c)
            {
                brain = c; s = species; last = c.State;
                pose = new GameObject("Critter_" + s.id).transform; pose.SetParent(parent, false);
                yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
                model = new GameObject("Model").transform; model.SetParent(yaw, false);
                var rb = m.RestBounds;
                float extent = s.measure == "x" ? rb.size.x : s.measure == "y" ? rb.size.y : rb.size.z;
                baseScale = s.size / Mathf.Max(0.001f, extent);
                model.localScale = Vector3.one * baseScale;
                var mf = model.gameObject.AddComponent<MeshFilter>();
                var mr = model.gameObject.AddComponent<MeshRenderer>();
                var mats = new Material[m.Materials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = life.Paint(s, m.Materials[i]);
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                anim = new BakedPlayer(m, mf);
                bool hang = s.Motion == CritterMotion.Fly && !s.Circles;
                roll = hang ? 180f : 0f;
                anim.Play(hang && !string.IsNullOrEmpty(s.perchClip) ? s.perchClip : (s.Motion == CritterMotion.Run ? s.idleClip : s.moveClip), true, true, Mathf.Abs(ProcMesh.Hash(c.Home.GetHashCode(), 1, 1, 1)));
                Place();
            }

            public void Tick(float dt, in LifeSense sense)
            {
                brain.Tick(dt, sense);
                if (brain.State != last) { Debug.Log($"[Life] {s.id} {last}->{brain.State} x={brain.Pos.x:F1} y={brain.Pos.y:F1} t={Time.timeSinceLevelLoad:F2}"); last = brain.State; }
                bool perched = s.Motion == CritterMotion.Fly && !s.Circles && brain.State == CritterState.Idle;
                string clip = s.Motion == CritterMotion.Run
                    ? (brain.Moving ? (brain.State == CritterState.Flee && !string.IsNullOrEmpty(s.fleeClip) ? s.fleeClip : s.moveClip) : s.idleClip)
                    : perched && !string.IsNullOrEmpty(s.perchClip) ? s.perchClip : s.moveClip;
                anim.Play(clip, true);
                anim.Speed = brain.State == CritterState.Flee ? 1.8f : 1f;
                anim.Tick(dt);
                // out of sight: shrinks into its crack (run) or away (fly); fades back in on the way home
                bool gone = brain.State == CritterState.Hidden || (s.Motion == CritterMotion.Fly && brain.State == CritterState.Flee && brain.StateTime > s.fleeTime - 0.35f);
                shown = Mathf.MoveTowards(shown, gone ? 0f : 1f, dt * 4f);
                // a hanging bat turns over as it drops off its perch and again in the last half metre home
                float wantRoll = perched || (s.Motion == CritterMotion.Fly && !s.Circles && brain.State == CritterState.Return && (brain.Pos - brain.Home).sqrMagnitude < 0.25f) ? 180f : 0f;
                roll = Mathf.MoveTowards(roll, wantRoll, 720f * dt);
                Place();
            }

            public void Remove() => Object.Destroy(pose.gameObject);

            void Place()
            {
                var rot = Quaternion.Euler(0f, 0f, roll);
                pose.SetPositionAndRotation(new Vector3(brain.Pos.x, brain.Pos.y, s.z), rot);
                pose.gameObject.SetActive(shown > 0.01f);
                model.localScale = Vector3.one * baseScale * shown;
                int face = roll > 90f ? -brain.Facing : brain.Facing; // upside down, left and right swap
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
