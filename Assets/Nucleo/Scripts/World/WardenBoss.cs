using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using Nucleo.World.Enemies;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// El Último Centinela, boss of Las Ruinas del gigante (R9, gives MEMORIA_4): the last guardian construct of the
    /// giant's temple, a tall pale-stone warden with a turquoise rune lens and a rune shield; the ancient elder of the
    /// centinela 'd'. Model: Quaternius "Animated Robot" (CC0, Assets/Art/CREDITS.md) baked to vertex frames
    /// (Assets/Art/Models/Creatures/centinela_jefe.bytes), painted as carved pale stone whose runes glow turquoise
    /// (NucleoToon _CrackGlow), corrupt violet crystals on the back, a stone tower shield (Kenney "stone_largeA") on the
    /// left forearm. Mind and numbers: <see cref="WardenBrain"/>, Assets/Nucleo/Data/centinela-jefe.json
    /// (docs/enemigos.md, "El Último Centinela").
    /// <para>The shield blocks punches from the front (a spark and a deep reject, like the 'd'); his back, a punch from
    /// above and every recover take them. Rune beam: the lens charges and a faint line shows its height (low: jump it;
    /// high: stay on the floor) → the beam runs to the wall; the lens overheats (punish). Bash: the gauntlet drawn back,
    /// the runes on it lit → a lunge with the shield (punish after). Leap: he crouches and a rune circle marks where he
    /// lands → he lands with his back to the hero (punish). Phase 2: he wakes four rune pillars that pulse one after the
    /// other. Defeat: the runes go out one by one, he kneels and is a statue.</para>
    /// </summary>
    public sealed class WardenBoss : MonoBehaviour, IPunchable, IZoneBoss
    {
        const float Z = 0.3f;
        /// <summary>Yaw of his front (model +z) toward the way he faces, turned three-quarters to the camera.</summary>
        const float FacingYaw = 140f;
        static readonly Color RuneCol = new(0.31f, 0.82f, 0.77f); // 4fd0c4 (the centinela's dome)

        ZoneGame game;
        WardenConfig cfg;
        WardenBrain brain;
        BakedModel model;
        BakedPlayer anim;
        Transform pose, yaw, modelT, beamT, lineT, circleT, shieldPin, shieldT;
        BoxCollider col;
        IReadOnlyDictionary<string, TextAsset> models;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();
        readonly List<(Transform t, int v, int from, Quaternion twist)> pins = new();
        readonly List<Transform> burstOnDefeat = new();
        readonly List<GameObject> live = new();
        readonly List<Material> mats = new();
        readonly List<Pillar> pillars = new();
        Material stone, helm, arms, legs, joints, lens, mask, shieldMat, crystal, rune, warn, statue, statueDark;
        Material[] runeOrder;
        float modelScale, floorY, minX, maxX, wallLo, wallHi, life, flash, defeatT = -1f, killAt = -1f, lean, yawDeg, fxT, hurtCd, sink;
        int punchFrame = -1;
        bool punchResult, engaged, hitThisAttack, corpse;
        WardenState lastState = WardenState.Dormant;

        sealed class Pillar
        {
            public Transform t; public Material m; public float x, rise, warnT = -1f, pulseT = -1f; public Transform burst; public bool hit;
        }

        /// <inheritdoc/>
        public float Health => brain != null ? brain.Health : 100f;
        /// <inheritdoc/>
        public bool Defeated => corpse || (brain != null && brain.State == WardenState.Defeated);
        /// <inheritdoc/>
        public BossStageDef Stage => cfg?.stage ?? new BossStageDef();
        /// <inheritdoc/>
        public float IntroRoar { get; set; } = -1f;
        /// <inheritdoc/>
        public Vector3 Focus => transform.position + Vector3.up * ((cfg?.height ?? 4.4f) * 0.6f);
        /// <inheritdoc/>
        public bool Engaged
        {
            get => engaged;
            set
            {
                engaged = value;
                if (!value || brain == null) return;
                brain.Engage();
                if (float.TryParse(ZoneGame.QaArg("-nucleoBossHealth", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) && h > 0f)
                    brain.SetHealth(h);
            }
        }
        /// <summary>True in phase 2.</summary>
        public bool Phase2 => brain != null && brain.Phase2;
        /// <summary>Name of the current state (logs and captures).</summary>
        public string StateName => corpse ? "Corpse" : brain != null ? brain.State.ToString() : "?";

        /// <summary>Builds him standing in the temple, feet at <paramref name="feet"/>, facing left. He walks on
        /// [<paramref name="arenaMin"/>, <paramref name="arenaMax"/>] (the floor under him); his beam runs to the room's
        /// walls <paramref name="wallMin"/>, <paramref name="wallMax"/>.</summary>
        public void Build(ZoneGame g, WardenConfig config, TextAsset baked, IReadOnlyDictionary<string, TextAsset> modelSet, Vector2 feet,
            float arenaMin, float arenaMax, float wallMin, float wallMax)
        {
            game = g; cfg = config ?? new WardenConfig(); models = modelSet;
            floorY = feet.y; minX = arenaMin; maxX = arenaMax; wallLo = wallMin; wallHi = wallMax;
            brain = new WardenBrain(cfg, arenaMin, arenaMax, feet.x);
            crowd = new CrowdGuardDriver(g, cfg.crowd, cfg.bodyWidth * 0.5f, "Warden");
            crowd.Guard.Forced = ZoneGame.QaArg("-nucleoBossAttack", "") == "crowd";
            brain.SetBeamWalls(wallMin, wallMax);
            brain.PillarsRise += OnPillarsRise;
            brain.PillarWarn += i => { if (i < pillars.Count) { pillars[i].warnT = 0f; Sfx(cfg.pillarWarnSound, cfg.pillarWarnVolume); } };
            brain.PillarPulse += OnPillarPulse;
            brain.Landed += OnLanded;
            brain.Recomposed += () => Recomposed("Warden");
            if (Enum.TryParse(ZoneGame.QaArg("-nucleoBossAttack", ""), true, out WardenAttack fa)) brain.Forced = fa;
            float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            if (killAt <= 0f) killAt = -1f;
            transform.position = new Vector3(brain.X, floorY, Z);

            // Palette: the centinela's pale carved stone (enemigos.json "centinela"), a touch warmer and older; its
            // turquoise rune light (the dome); corruption violet crystals (as every corrupted creature, Enemy.cs).
            stone = Carved("5f5a5c", "8a847a", "b0a893", "d6ccb2", 0.55f);
            helm = Carved("55525a", "7e786f", "a39b88", "cbc1a8", 0.5f);
            arms = Carved("57535a", "817b71", "a89f8b", "d0c6ad", 0.6f);
            legs = Carved("3f3b45", "5f5a5c", "837b75", "a99f8f", 0.45f);
            joints = Mat("26232c", "3f3b45", "5f5a5c", "837b75");
            shieldMat = Carved("4f4b52", "77716a", "9d9581", "c4baa0", 0.75f);
            // the eye: one rune-eye carved into a stone brow (the model's goggles are re-cut as dark carved stone, so
            // nothing reads as a robot visor); the eye is the one turquoise light on the face
            lens = Mat("168089", "22a6a6", "4fd0c4", "a6eedf"); lens.SetColor("_Emission", RuneCol * 0.8f);
            mask = Carved("2a2730", "45414a", "655f62", "8a8278", 0.7f);
            rune = Mat("168089", "22a6a6", "4fd0c4", "a6eedf"); rune.SetColor("_Emission", RuneCol * 1.4f);
            // the beam's warning: the corruption's magenta (as the Sombra's marks), never the temple's turquoise, so it
            // cannot be read as the floor's lit edge
            warn = Mat("4a0a5a", "a01cb0", "e030d8", "ff80f0"); warn.SetColor("_Emission", NucleoPalette.Hex("e030d8") * 0.9f);
            crystal = Mat("1a0d1f", "4a2156", "9c3c9e", "f29be6"); crystal.SetColor("_Emission", NucleoPalette.Hex("9c3c9e") * 0.45f);
            statue = Mat("4a4648", "6e6964", "938b7c", "b4ab98");
            statueDark = Mat("2a272e", "403c44", "5a5558", "77716b");
            runeOrder = new[] { lens, mask, helm, arms, shieldMat, stone, legs };

            pose = new GameObject("Pose").transform; pose.SetParent(transform, false);
            yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
            modelT = new GameObject("Model").transform; modelT.SetParent(yaw, false);
            model = BakedModel.Get(baked);
            if (model == null) { Debug.LogWarning("[Warden] no model centinela_jefe"); return; }
            modelScale = cfg.height / Mathf.Max(0.01f, model.RestBounds.size.y);
            modelT.localScale = Vector3.one * modelScale;
            modelT.localPosition = new Vector3(0f, -model.RestBounds.min.y * modelScale, 0f); // feet on the floor
            var mf = modelT.gameObject.AddComponent<MeshFilter>();
            var mr = modelT.gameObject.AddComponent<MeshRenderer>();
            var shared = new Material[model.Materials.Length];
            for (int i = 0; i < shared.Length; i++)
                shared[i] = model.Materials[i] switch { "Head" => helm, "Black" => mask, "ArmL" or "ArmR" => arms, "Legs" => legs, "Grey" => joints, _ => stone };
            mr.sharedMaterials = shared;
            anim = new BakedPlayer(model, mf);
            anim.Play("Idle", true);
            AddPins();
            BuildTells();

            var c = new GameObject("Body");
            c.transform.SetParent(transform, false);
            col = c.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(cfg.bodyWidth, cfg.height, 3f);
            col.transform.localPosition = new Vector3(0f, cfg.height * 0.5f, 0f);
            Face(brain.Facing, true);
            Place();
        }

        Material Mat(string s, string m, string l, string h)
        {
            var mat = game.NewToon(s, m, l, h);
            mat.SetFloat("_CorruptImmune", 1f);
            mat.SetColor("_Emission", Color.black);
            mats.Add(mat);
            return mat;
        }

        // Pale carved stone whose rune lines glow turquoise (the resting giant's _CrackGlow, cold).
        Material Carved(string s, string m, string l, string h, float runes)
        {
            var mat = Mat(s, m, l, h);
            mat.SetFloat("_CrackGlow", runes);
            mat.SetColor("_CrackColor", RuneCol);
            mat.SetVector("_CrackPulse", new Vector4(1.4f, 0.35f, 0.9f, 0f));
            return mat;
        }

        // ------------------------------------------------------------------ props riding the body
        List<ObjLoader.Part> Parts(string name)
        {
            if (meshCache.TryGetValue(name, out var p) && p.Count > 0 && p[0].Mesh != null) return p;
            if (models == null || !models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Warden] no model " + name); return new List<ObjLoader.Part>(); }
            p = ObjLoader.Load(asset.text, name);
            meshCache[name] = p;
            return p;
        }

        Transform Put(Transform parent, string name, Vector3 size, Vector3 at, Quaternion rot, Material mat, bool byBase = false)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = at; pivot.localRotation = rot;
            var parts = Parts(name);
            if (parts.Count == 0) return pivot;
            var b = parts[0].Mesh.bounds;
            foreach (var part in parts) b.Encapsulate(part.Mesh.bounds);
            var s = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), size.y / Mathf.Max(0.01f, b.size.y), size.z / Mathf.Max(0.01f, b.size.z));
            var anchor = byBase ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
            foreach (var part in parts)
            {
                var go = new GameObject(part.Name);
                go.transform.SetParent(pivot, false);
                go.transform.localScale = s;
                go.transform.localPosition = -Vector3.Scale(anchor, s);
                go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var ms = new Material[part.Mesh.subMeshCount];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                mr.sharedMaterials = ms;
            }
            return pivot;
        }

        Transform Pin(int v, int from, Quaternion twist)
        {
            var t = new GameObject("Pin").transform;
            t.SetParent(modelT, false);
            t.localScale = Vector3.one / modelScale;
            pins.Add((t, v, from, twist));
            return t;
        }

        void AddPins()
        {
            var rest = model.Clips["Idle"].positions[0];
            var mesh = model.Clips["Idle"].meshes[0];
            int Sub(string n) => Array.IndexOf(model.Materials, n);
            (int low, int high) Ends(int sub)
            {
                int lo = -1, hi = -1;
                if (sub >= 0) foreach (int v in mesh.GetTriangles(sub)) { if (lo < 0 || rest[v].y < rest[lo].y) lo = v; if (hi < 0 || rest[v].y > rest[hi].y) hi = v; }
                return (lo, hi);
            }
            // The tower shield: a slab of temple stone strapped to the left forearm, a rune carved on its face.
            var (handL, shL) = Ends(Sub("ArmR")); // the arm nearer the camera as he faces left (toward the hero, as he waits)
            if (handL >= 0)
            {
                // the shield is held upright, its face to the camera, turned a little toward the hero (PlacePins)
                shieldPin = Pin(handL, shL, Quaternion.identity);
                shieldT = new GameObject("Shield").transform; shieldT.SetParent(shieldPin, false);
                Put(shieldT, "stone_largeA", new Vector3(1.5f, 0.32f, 2.4f), Vector3.zero, Quaternion.Euler(90f, 0f, 0f), shieldMat);
                Put(shieldT, "rock_tallC", new Vector3(0.24f, 1.0f, 0.24f), new Vector3(0f, -0.05f, -0.2f), Quaternion.identity, rune);
                Put(shieldT, "Pebble_Round_1", new Vector3(0.36f, 0.36f, 0.16f), new Vector3(0f, 0.6f, -0.2f), Quaternion.identity, rune);
            }
            // The right gauntlet: a crust of stone over the knuckles.
            var (handR, shR) = Ends(Sub("ArmL"));
            if (handR >= 0) Put(Pin(handR, shR, Quaternion.identity), "Rock_Medium_2", new Vector3(0.7f, 0.55f, 0.65f), new Vector3(0f, 0.1f, 0f), Quaternion.Euler(-10f, 60f, 0f), arms);
            // A crest of carved stone on the helm (an old temple warden's).
            var (_, top) = Ends(Sub("Head"));
            if (top >= 0) Put(Pin(top, -1, Quaternion.identity), "rock_tallB", new Vector3(0.35f, 0.9f, 0.9f), Vector3.zero, Quaternion.Euler(0f, 90f, 0f), helm, true);
            // The eye: an almond of rune light set in the stone brow, a dark slit across it (a carved eye, not a lens).
            int black = Sub("Black");
            if (black >= 0)
            {
                var tri = mesh.GetTriangles(black);
                var c = Vector3.zero;
                foreach (int v in tri) c += rest[v];
                c /= Mathf.Max(1, tri.Length);
                int eyeV = -1; float best = float.MinValue;
                foreach (int v in tri)
                {
                    float score = rest[v].z - 0.6f * Mathf.Abs(rest[v].x - c.x) - 0.6f * Mathf.Abs(rest[v].y - c.y); // the front, the middle
                    if (score > best) { best = score; eyeV = v; }
                }
                if (eyeV >= 0)
                {
                    var eye = Pin(eyeV, -1, Quaternion.identity);
                    Put(eye, "Pebble_Round_1", new Vector3(0.64f, 0.2f, 0.42f), new Vector3(0f, 0.06f, 0f), Quaternion.identity, lens);
                    Put(eye, "rock_tallC", new Vector3(0.09f, 0.1f, 0.36f), new Vector3(0f, 0.14f, 0f), Quaternion.identity, joints);
                }
            }
            // corrupt violet crystals breaking out of the back and shoulders
            var cand = new List<int>();
            float y0 = model.RestBounds.max.y - model.RestBounds.size.y * 0.55f;
            foreach (int sub in new[] { Sub("Main") })
                if (sub >= 0) foreach (int v in mesh.GetTriangles(sub)) if (rest[v].y >= y0 && rest[v].z < 0f) cand.Add(v);
            cand.Sort((a, b) => rest[a].x.CompareTo(rest[b].x));
            if (cand.Count > 0)
            {
                float[] at = { 0.12f, 0.4f, 0.62f, 0.88f }, len = { 0.8f, 1.1f, 0.6f, 0.9f };
                for (int i = 0; i < at.Length; i++)
                {
                    int v = cand[Mathf.Clamp(Mathf.FloorToInt(at[i] * cand.Count), 0, cand.Count - 1)];
                    var t = Pin(v, -1, Quaternion.Euler(-30f + 14f * (i % 3), 50f * i, i % 2 == 0 ? 18f : -22f));
                    var go = new GameObject("Crystal");
                    go.transform.SetParent(t, false);
                    go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(4200 + i, len[i], len[i] * 0.3f);
                    go.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                    burstOnDefeat.Add(t);
                }
            }
            Debug.Log($"[Warden] pins handL={handL} handR={handR} crystals={burstOnDefeat.Count} scale={modelScale:F2} feet={transform.position} bounds={modelT.GetComponent<MeshRenderer>().bounds}");
        }

        void PlacePins()
        {
            foreach (var (t, v, from, twist) in pins)
            {
                if (t == null || t.parent != modelT) continue;
                t.localPosition = anim.Vertex(v);
                var dir = from >= 0 ? anim.Vertex(v) - anim.Vertex(from) : anim.Normal(v);
                if (dir.sqrMagnitude < 1e-6f) dir = Vector3.up;
                t.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized) * twist;
            }
            if (shieldT != null && shieldT.parent == shieldPin && brain != null)
            {
                int f = brain.Facing;
                shieldT.rotation = Quaternion.Euler(0f, -f * 25f, -f * lean * 0.5f);
                shieldT.position = shieldPin.position + new Vector3(f * 0.25f, 1.05f, -0.55f);
            }
        }

        // ------------------------------------------------------------------ tells: the beam, its faint line, the circle
        void BuildTells()
        {
            beamT = new GameObject("RuneBeam").transform;
            var go = beamT.gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = BeamMesh(4301, 1f, 0.5f);
            go.AddComponent<MeshRenderer>().sharedMaterial = rune;
            go.SetActive(false);
            lineT = new GameObject("RuneLine").transform;
            // the warning: a row of standing magenta rune shards as tall as the beam, at its height, lit one after another from the lens to the
            // wall (as the Sombra's and the Capataz's marks: glowing stones that pulse), never a thin turquoise line
            for (int i = 0; i < WarnStones; i++)
                Put(lineT, "rock_tallC", new Vector3(0.3f, cfg.beamThickness * 0.9f, 0.3f), new Vector3((i + 0.5f) * WarnStep, 0f, 0f),
                    Quaternion.Euler(0f, 47f * i, i % 2 == 0 ? 12f : -12f), warn);
            lineT.gameObject.SetActive(false);
            // the landing circle: a ring of rune stones on the floor
            circleT = new GameObject("RuneCircle").transform;
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Put(circleT, i % 2 == 0 ? "Pebble_Round_1" : "Pebble_Round_2", new Vector3(0.5f, 0.18f, 0.45f),
                    new Vector3(Mathf.Cos(a) * cfg.leapLandWidth * 0.5f, 0f, Mathf.Sin(a) * 0.9f), Quaternion.Euler(0f, 40f * i, 0f), rune, true);
            }
            // rune shards standing up at the circle's edges and middle, so the mark reads over the floor's lip
            foreach (float sx in new[] { -0.5f, 0f, 0.5f })
                Put(circleT, "rock_tallC", new Vector3(0.22f, sx == 0f ? 0.5f : 0.8f, 0.22f), new Vector3(sx * cfg.leapLandWidth, 0f, -0.9f), Quaternion.Euler(0f, 0f, -sx * 30f), rune, true);
            circleT.gameObject.SetActive(false);
            live.Add(beamT.gameObject); live.Add(lineT.gameObject); live.Add(circleT.gameObject);
        }

        /// <summary>A rune beam along +x, length 1 (scaled), radius r, its section wavering along the length.</summary>
        static Mesh BeamMesh(int seed, float length, float r)
        {
            var verts = new List<Vector3>(); var tris = new List<int>();
            const int sides = 6, segs = 24;
            var rnd = new System.Random(seed);
            for (int s = 0; s <= segs; s++)
            {
                float x = s / (float)segs * length, rr = r * (s == 0 ? 0.55f : 0.8f + 0.35f * (float)rnd.NextDouble());
                for (int k = 0; k < sides; k++)
                {
                    float a = (k + (s % 2) * 0.5f) / sides * Mathf.PI * 2f;
                    verts.Add(new Vector3(x, Mathf.Sin(a) * rr, Mathf.Cos(a) * rr));
                }
            }
            for (int s = 0; s < segs; s++)
                for (int k = 0; k < sides; k++)
                {
                    int a = s * sides + k, b = s * sides + (k + 1) % sides, c = a + sides, d = b + sides;
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); // both faces
                }
            return ProcMesh.Flat(verts, tris, "RuneBeam");
        }

        const int WarnStones = 40;
        const float WarnStep = 1.1f;

        // The warning row: placed as the beam, its stones lit outward over the first third of the telegraph, then pulsing
        // faster as it comes (the same beat as the Sombra's marks).
        void PlaceWarn(float k)
        {
            var r = brain.BeamRect(floorY);
            float x0 = brain.Facing > 0 ? r.xMin : r.xMax;
            lineT.position = new Vector3(x0, r.center.y, -1.2f);
            lineT.rotation = Quaternion.Euler(0f, brain.Facing > 0 ? 0f : 180f, 0f);
            lineT.localScale = Vector3.one;
            float shown = r.width * Mathf.Clamp01(k * 3f);
            for (int i = 0; i < lineT.childCount && i < WarnStones; i++)
            {
                var s = lineT.GetChild(i);
                float x = (i + 0.5f) * WarnStep;
                bool on = x <= shown;
                s.gameObject.SetActive(on);
                if (on) s.localScale = Vector3.one * (0.75f + 0.25f * k + 0.2f * Mathf.Sin(life * (10f + 18f * k) - i * 0.7f));
            }
        }

        void PlaceBeam(Transform t, float thickness, float k)
        {
            var r = brain.BeamRect(floorY);
            float x0 = brain.Facing > 0 ? r.xMin : r.xMax, len = r.width;
            t.position = new Vector3(x0, r.center.y, -1.2f); // in front of the floor's lip, or the low beam hides behind it
            t.rotation = Quaternion.Euler(0f, brain.Facing > 0 ? 0f : 180f, 0f);
            t.localScale = new Vector3(len * k, thickness * 2f, thickness * 2f);
        }

        // ------------------------------------------------------------------ pose
        void Face(int dir, bool snap = false)
        {
            float want = dir * FacingYaw;
            yawDeg = snap ? want : Mathf.MoveTowards(yawDeg, want, Time.deltaTime * 300f);
            yaw.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        void Place()
        {
            transform.position = new Vector3(brain.X, floorY + brain.Y - sink, Z);
            pose.localRotation = Quaternion.Euler(0f, 0f, -lean * brain.Facing);
            PlacePins();
        }

        // ------------------------------------------------------------------ damage
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (Time.frameCount == punchFrame) return punchResult;
            punchFrame = Time.frameCount;
            punchResult = ResolvePunch(from, punchFacing);
            return punchResult;
        }

        bool ResolvePunch(Vector3 from, int punchFacing)
        {
            if (Defeated || brain == null) return false;
            if (crowd != null && crowd.Deflect(brain.X, floorY + cfg.height * 0.45f, punchFacing)) return true;
            if (brain.Deflects) { crowd?.Clang(brain.X, floorY + cfg.height * 0.45f, punchFacing, brain.IsShifting ? "phase shift" : "composed"); shieldFlash = 0.15f; return true; }
            bool above = game.PlayerBounds.min.y > floorY + brain.Y + cfg.height - cfg.aboveMargin;
            if (!brain.Takes(punchFacing, above))
            {
                // the rune shield: a spark and a deep reject (like the 'd')
                var at = new Vector3(brain.X + brain.Facing * cfg.bodyWidth * 0.55f, Mathf.Clamp(from.y, floorY + 0.6f, floorY + 2.4f), 0f);
                game.Fx.Play("hit-spark", at, 1.1f, punchFacing < 0, -1.3f);
                Sfx(cfg.shieldSound, cfg.shieldVolume);
                game.Shake(0.05f);
                shieldFlash = 0.15f;
                Debug.Log($"[Warden] deflect (front) state={brain.State}");
                return true;
            }
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.KnucklePunch(cfg.punchDamage) * zg.PunchDamageMult * zg.PunchFinisherMult : cfg.punchDamage;
            bool beaten = brain.Hit(dmg);
            crowd?.NoteHit();
            zg?.NotePunchLanded();
            flash = 0.12f;
            var hitAt = new Vector3(brain.X - punchFacing * cfg.bodyWidth * 0.4f, floorY + cfg.height * 0.45f, 0f);
            game.Fx.Play("punch-hit", hitAt, 1.1f, punchFacing < 0, -1.3f);
            Debug.Log($"[Warden] punched -{dmg:F2} health={brain.Health:F2} state={brain.State}");
            if (beaten) BeginDefeat();
            return true;
        }

        float shieldFlash;
        CrowdGuardDriver crowd;

        /// <summary>The punch that spent a punish window: he shakes the blow off and walks again (Story: jefes-ritmo).</summary>
        void Recomposed(string tag)
        {
            Debug.Log($"[{tag}] recomposed t={Time.time:F2}");
            game.Fx.Play("dust-poof", new Vector3(brain.X, floorY, 0f), 1f, false, -1.1f);
        }

        /// <summary>The room is loaded after he was beaten: he kneels where he fell, a purified statue, no collision.</summary>
        public void MakeCorpse()
        {
            corpse = true;
            if (col != null) col.enabled = false;
            foreach (var b in burstOnDefeat) if (b != null) b.gameObject.SetActive(false);
            if (anim != null) { anim.Play("Sit", false, true); anim.Seek(1f); lean = 10f; Place(); }
            Statue();
        }

        void BeginDefeat()
        {
            defeatT = 0f;
            crowd?.Cancel();
            ClearAttacks();
            if (col != null) col.enabled = false;
            game.Shake(0.3f);
            Sfx(cfg.defeatSound, cfg.defeatVolume);
            anim.Play("Idle", true); anim.Speed = 0f;
        }

        void Statue()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = ms[i] == joints || ms[i] == legs || ms[i] == lens || ms[i] == mask ? statueDark : statue;
                r.sharedMaterials = ms;
            }
            foreach (var m in new[] { statue, statueDark })
            {
                m.SetFloat("_CrackGlow", 0.4f); m.SetColor("_CrackColor", NucleoPalette.Hex("3a3630")); m.SetVector("_CrackPulse", Vector4.zero);
            }
        }

        void OnDestroy() => ClearAttacks();

        void ClearAttacks()
        {
            foreach (var g in live) if (g != null) Destroy(g);
            live.Clear();
            pillars.Clear();
            beamT = lineT = circleT = null;
        }

        void Sfx(string name, float volume) => Nucleo.Audio.NucleoAudio.Current?.Play(name, transform.position, volume);

        Rect HeroRect()
        {
            var b = game.PlayerBounds;
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        /// <summary>One hit per attack; <paramref name="hearts"/> from the attack's own number (§ 13.3).</summary>
        void Hurt(float fromX, int hearts)
        {
            if (hitThisAttack) return;
            hitThisAttack = true;
            game.HurtPlayer(fromX, hearts);
        }

        // What the QA fight pilot reads (Gameplay/BossPilot.cs): where he takes a punch and what is about to hurt.
        void PilotReport(WardenState st)
        {
            int f = Time.frameCount;
            BossHazards.Target(f, new Vector2(brain.X, floorY + 1.2f), cfg.bodyWidth * 0.5f, brain.IsRecovering && !crowd.Busy, !crowd.Busy && !brain.Deflects, -brain.Facing, minX, maxX, floorY, st.ToString(), brain.Phase2 ? 2 : 1);
            float left = brain.IsTelegraph ? Mathf.Max(0f, brain.TelegraphTime - brain.StateTime) : 0f;
            if (st is WardenState.BeamTelegraph or WardenState.Beam)
                BossHazards.Report(f, 1, brain.BeamRect(floorY), left, st == WardenState.Beam ? Mathf.Max(0.05f, cfg.beamTime - brain.StateTime) : cfg.beamTime);
            if (st is WardenState.BashTelegraph or WardenState.Bash)
            {
                float c0 = brain.X + brain.Facing * cfg.bashReach * 0.6f, a = c0 - cfg.bashWidth * 0.5f, b = c0 + cfg.bashWidth * 0.5f;
                if (st == WardenState.BashTelegraph) { if (brain.Facing > 0) b += cfg.bashLunge; else a -= cfg.bashLunge; }
                BossHazards.Report(f, 2, new Rect(a, floorY, b - a, cfg.bashHeight), left, cfg.bashTime);
            }
            if (st is WardenState.LeapTelegraph or WardenState.Leap)
            {
                bool tel = st == WardenState.LeapTelegraph;
                float w = Mathf.Max(cfg.leapLandWidth, cfg.bodyWidth);
                BossHazards.Report(f, 3, new Rect(brain.LeapToX - w * 0.5f, floorY, w, cfg.height),
                    tel ? left + cfg.leapTime * 0.55f : Mathf.Max(0f, cfg.leapTime * 0.55f - brain.StateTime), 0.3f);
            }
            for (int i = 0; i < pillars.Count; i++)
            {
                var p = pillars[i];
                if (p.warnT < 0f && p.pulseT < 0f) continue;
                BossHazards.Report(f, 10 + i, new Rect(p.x - cfg.pillarPulseWidth * 0.5f, floorY, cfg.pillarPulseWidth, cfg.pillarPulseHeight),
                    p.pulseT >= 0f ? 0f : Mathf.Max(0f, cfg.Telegraph(cfg.pillarWarn, true) - p.warnT), cfg.pillarPulseTime);
            }
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || brain == null || anim == null || corpse) return;
            float dt = Time.deltaTime;
            life += dt; flash -= dt; hurtCd -= dt; shieldFlash -= dt;
            if (defeatT >= 0f) { UpdateDefeat(dt); return; }
            if (killAt > 0f && engaged && life >= killAt) { brain.Hit(1000f); BeginDefeat(); return; } // -nucleoBossKillAt (captures)

            var hero = game.PlayerPosition;
            if (!crowd.Tick(dt, brain.X, floorY, (brain.State == WardenState.Walk || brain.IsRecovering)) || brain.IsRecovering) brain.Tick(dt, hero.x); // his answer eats into a punish window, never into a walk
            var st = brain.State;
            if (st != lastState) OnEnter(st);
            lastState = st;
            if (BossHazards.Active) PilotReport(st);

            float k = brain.TelegraphProgress, targetLean = 0f, glow = 0f, lensGlow = 0f;
            float rec = brain.IsRecovering ? Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.RecoverTime)) : 0f;
            bool showLine = false, showBeam = false, showCircle = false;
            sink = 0f;
            switch (st)
            {
                case WardenState.Dormant when IntroRoar > 0f:
                {
                    // the intro: he wakes, the shield gauntlet drawn back (the bash's windup), every rune and the lens ablaze
                    float rk = IntroRoar;
                    anim.Play("Punch", false); anim.Seek(0.35f * Mathf.Sqrt(rk)); anim.Speed = 0f;
                    glow = rk; lensGlow = rk; targetLean = -7f * rk;
                    Sparks(0.12f, LensPos());
                    break;
                }
                case WardenState.Dormant:
                    anim.Play("Idle", true); anim.Speed = 0.5f;
                    break;
                case WardenState.Walk:
                {
                    bool moving = Mathf.Abs(hero.x - brain.X) > cfg.keepDistance + 0.3f && (hero.x > brain.X) == (brain.Facing > 0);
                    anim.Play(moving ? "Walk" : "Idle", true); anim.Speed = moving ? 0.8f : 0.8f;
                    break;
                }
                case WardenState.Awaken:
                {
                    // he plants his fist and the lens blazes: the pillars rise
                    float a = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.1f, cfg.awakenTime));
                    anim.Play("Sit", false); anim.Seek(Mathf.Sin(a * Mathf.PI) * 0.8f); anim.Speed = 0f;
                    glow = 1f; lensGlow = 1f; targetLean = 10f * Mathf.Sin(a * Mathf.PI);
                    Sparks(0.1f, LensPos());
                    break;
                }
                case WardenState.BeamTelegraph:
                    anim.Play("Idle", true); anim.Speed = 0.3f;
                    lensGlow = 0.3f + 0.7f * k; glow = 0.4f * k; targetLean = brain.BeamHigh ? -4f * k : 8f * k;
                    showLine = true;
                    Sparks(0.2f - 0.12f * k, LensPos());
                    break;
                case WardenState.Beam:
                    lensGlow = 1.3f; glow = 0.8f; targetLean = brain.BeamHigh ? -4f : 8f;
                    showBeam = true;
                    if (brain.BeamRect(floorY).Overlaps(HeroRect())) Hurt(brain.X, cfg.damage);
                    break;
                case WardenState.BeamRecover:
                    // the lens overheats: it flickers and smokes; the shield arm hangs (open)
                    anim.Play("Idle", true); anim.Speed = 0.3f;
                    lensGlow = Mathf.Lerp(0.15f, 0.4f, rec) * (0.6f + 0.4f * Mathf.Sin(life * 40f)); targetLean = 6f * (1f - rec);
                    fxT -= dt;
                    if (fxT <= 0f && rec < 0.8f) { fxT = 0.22f; game.Fx.Play("dust-poof", LensPos() + Vector3.up * 0.3f, 0.6f, false, -1.1f); }
                    break;
                case WardenState.BashTelegraph:
                    anim.Play("Punch", false, brain.StateTime < 0.02f); anim.Seek(0.35f * Mathf.Sqrt(k)); anim.Speed = 0f;
                    glow = 0.3f + 0.7f * k; lensGlow = 0.5f + 0.5f * k; targetLean = -6f * k;
                    Sparks(0.2f - 0.1f * k, transform.position + new Vector3(-brain.Facing * 0.6f, cfg.height * 0.5f, 0f));
                    break;
                case WardenState.Bash:
                    anim.Seek(0.35f + 0.35f * Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.bashTime)));
                    glow = 1f; lensGlow = 1f; targetLean = 14f;
                    if (WardenRules.Touches(brain.X + brain.Facing * cfg.bashReach * 0.6f, floorY, cfg.bashWidth, cfg.bashHeight, HeroRect())) Hurt(brain.X, BossDamage.Hearts(cfg.bashHearts, cfg.damage));
                    break;
                case WardenState.BashRecover:
                    anim.Seek(0.7f + 0.3f * rec);
                    targetLean = 14f * (1f - rec);
                    break;
                case WardenState.LeapTelegraph:
                    anim.Play("Sit", false); anim.Seek(Mathf.Sqrt(k)); anim.Speed = 0f;
                    glow = 0.3f + 0.7f * k; lensGlow = 0.6f + 0.4f * k; targetLean = 6f * k;
                    showCircle = true;
                    break;
                case WardenState.Leap:
                {
                    float lk = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.leapTime));
                    anim.Play("Sit", false); anim.Seek(1f - Mathf.Sin(lk * Mathf.PI)); anim.Speed = 0f;
                    glow = 1f; lensGlow = 1f; targetLean = 18f * (1f - lk) - 6f;
                    showCircle = true;
                    if (lk > 0.55f && WardenRules.Touches(brain.X, floorY + brain.Y, cfg.bodyWidth, cfg.height, HeroRect())) Hurt(brain.X, BossDamage.Hearts(cfg.leapHearts, cfg.damage));
                    break;
                }
                case WardenState.LeapRecover:
                    // landed heavy, crouched, his back to where he leapt from
                    anim.Play("Sit", false); anim.Seek(1f - rec); anim.Speed = 0f;
                    targetLean = 8f * (1f - rec);
                    if (brain.StateTime < 0.1f && WardenRules.Touches(brain.X, floorY, cfg.leapLandWidth, cfg.leapLandHeight, HeroRect())) Hurt(brain.X, BossDamage.Hearts(cfg.leapHearts, cfg.damage));
                    break;
            }
            if (crowd.Busy)
            {
                // his answer to a hero at his feet: he crouches, every rune and the lens flare turquoise (the warning),
                // then drives his fists down; a rune burst runs along the floor around him
                float w = crowd.Warn;
                bool warn = crowd.Guard.State == CrowdGuardState.Telegraph;
                anim.Play("Idle", true); anim.Speed = 0.2f;
                targetLean = warn ? -8f * w : crowd.Guard.State == CrowdGuardState.Burst ? 12f : 4f;
                glow = warn ? 0.4f + 0.6f * w : crowd.Guard.State == CrowdGuardState.Burst ? 1f : 0.3f;
                lensGlow = warn ? 0.6f + 0.6f * w : 1f;
            }
            if (brain.IsTelegraph || st == WardenState.Walk) hitThisAttack = false;
            lean = Mathf.MoveTowards(lean, targetLean, dt * (brain.IsActive ? 200f : 80f));
            Face(brain.Facing);
            anim.Tick(dt);
            Place();
            Glow(glow, lensGlow);
            UpdateTells(showLine, showBeam, showCircle, k);
            UpdatePillars(dt);
        }

        Vector3 LensPos() => transform.position + new Vector3(brain.Facing * 0.5f, cfg.height * 0.86f, -0.2f);

        void Sparks(float every, Vector3 at)
        {
            fxT -= Time.deltaTime;
            if (fxT > 0f) return;
            fxT = Mathf.Max(0.05f, every);
            game.Fx.Play("hit-spark", new Vector3(at.x + Mathf.Sin(life * 31f) * 0.3f, at.y + Mathf.Cos(life * 23f) * 0.2f, 0f), 0.7f, Mathf.Sin(life * 17f) > 0f, -1.3f);
        }

        void UpdateTells(bool line, bool beam, bool circle, float k)
        {
            if (lineT != null)
            {
                lineT.gameObject.SetActive(line);
                if (line) PlaceWarn(k);
            }
            if (beamT != null)
            {
                beamT.gameObject.SetActive(beam);
                if (beam) PlaceBeam(beamT, cfg.beamThickness * 0.5f * (0.85f + 0.15f * Mathf.Sin(life * 50f)), Mathf.Clamp01(brain.StateTime / 0.08f));
            }
            if (circleT != null)
            {
                circleT.gameObject.SetActive(circle);
                if (circle)
                {
                    circleT.position = new Vector3(brain.LeapToX, floorY + 0.02f, -0.3f);
                    circleT.localScale = Vector3.one * (0.7f + 0.3f * k + 0.05f * Mathf.Sin(life * 20f));
                    
                }
            }
        }

        void Glow(float g, float lensK)
        {
            float flick = 0.85f + 0.15f * Mathf.Sin(life * 31f);
            lens.SetColor("_Emission", RuneCol * (0.9f + 1.4f * lensK * flick));
            rune.SetColor("_Emission", RuneCol * (1.2f + 0.8f * g * flick));
            crystal.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("9c3c9e") * 0.45f, NucleoPalette.Hex("d055c9") * 1.2f * flick, g));
            stone.SetFloat("_CrackGlow", 0.55f + 0.35f * g); arms.SetFloat("_CrackGlow", 0.6f + 0.4f * g); helm.SetFloat("_CrackGlow", 0.5f + 0.3f * g);
            shieldMat.SetFloat("_CrackGlow", 0.75f + (shieldFlash > 0f ? 0.6f : 0f));
            var fl = flash > 0f ? Color.white * (flash / 0.12f) * 0.6f : Color.black;
            foreach (var m in new[] { stone, helm, arms, legs }) m.SetColor("_Emission", fl);
            shieldMat.SetColor("_Emission", shieldFlash > 0f ? RuneCol * 0.6f : Color.black);
        }

        void OnEnter(WardenState s)
        {
            switch (s)
            {
                case WardenState.BeamTelegraph:
                    Debug.Log($"[Warden] telegraph beam {(brain.BeamHigh ? "high" : "low")} t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    if (brain.BeamHigh) Sfx(cfg.beamHighTellSound, cfg.beamHighTellVolume); else Sfx(cfg.beamLowTellSound, cfg.beamLowTellVolume);
                    break;
                case WardenState.Beam:
                    Debug.Log($"[Warden] beam t={Time.time:F2}");
                    Sfx(cfg.beamSound, cfg.beamVolume); game.Shake(0.1f);
                    break;
                case WardenState.BashTelegraph:
                    Debug.Log($"[Warden] telegraph bash t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    Sfx(cfg.bashTellSound, cfg.bashTellVolume);
                    break;
                case WardenState.Bash:
                    Sfx(cfg.bashSound, cfg.bashVolume); game.Shake(0.1f);
                    break;
                case WardenState.LeapTelegraph:
                    Debug.Log($"[Warden] telegraph leap t={Time.time:F2} tel={brain.TelegraphTime:F2} to={brain.LeapToX:F1}");
                    Sfx(cfg.leapTellSound, cfg.leapTellVolume);
                    break;
                case WardenState.Awaken:
                    Debug.Log($"[Warden] awaken (phase 2) t={Time.time:F2}");
                    Sfx(cfg.awakenSound, cfg.awakenVolume); game.Shake(0.2f);
                    break;
                case WardenState.BeamRecover:
                case WardenState.BashRecover:
                case WardenState.LeapRecover:
                    Debug.Log($"[Warden] recover (punish) {s} t={Time.time:F2}");
                    break;
            }
        }

        void OnLanded(float x)
        {
            Debug.Log($"[Warden] landed x={x:F1} t={Time.time:F2}");
            game.Shake(0.3f);
            Sfx(cfg.landSound, cfg.landVolume);
            game.Fx.Play("heavy-landing", new Vector3(x, floorY, 0f), 1.6f, false, -1.1f);
            game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1.1f, false, -1.1f);
        }

        // ------------------------------------------------------------------ phase 2: rune pillars
        void OnPillarsRise(float[] xs)
        {
            Debug.Log($"[Warden] pillars rise {string.Join(",", Array.ConvertAll(xs, v => v.ToString("F1")))}");
            Sfx(cfg.pillarsRiseSound, cfg.pillarsRiseVolume);
            for (int i = 0; i < xs.Length; i++)
            {
                var m = Carved("4f4b52", "77716a", "9d9581", "c4baa0", 0.7f);
                var root = new GameObject("RunePillar").transform;
                root.position = new Vector3(xs[i], floorY, 1.1f);
                Put(root, "pillar-stone", new Vector3(1.05f, 3.4f, 1.05f), Vector3.zero, Quaternion.Euler(0f, 20f * i, 0f), m, true);
                Put(root, "Rock_Medium_1", new Vector3(1.5f, 0.6f, 1.4f), Vector3.zero, Quaternion.Euler(0f, 33f * i, 0f), m, true);
                var cap = Put(root, "rock_tallC", new Vector3(0.4f, 0.8f, 0.4f), new Vector3(0f, 3.35f, 0f), Quaternion.identity, rune, true);
                var burst = new GameObject("Pulse").transform; burst.SetParent(root, false);
                burst.gameObject.AddComponent<MeshFilter>().sharedMesh = BeamMesh(4400 + i, 1f, 0.5f);
                burst.gameObject.AddComponent<MeshRenderer>().sharedMaterial = rune;
                burst.localRotation = Quaternion.Euler(0f, 0f, 90f);
                burst.gameObject.SetActive(false);
                pillars.Add(new Pillar { t = root, m = m, x = xs[i], burst = burst });
                live.Add(root.gameObject);
                game.Fx.Play("dust-poof", new Vector3(xs[i], floorY, 0f), 1.2f, false, -1.1f);
                _ = cap;
            }
        }

        void OnPillarPulse(int i)
        {
            if (i >= pillars.Count) return;
            var p = pillars[i];
            p.pulseT = 0f; p.warnT = -1f; p.hit = false;
            Sfx(cfg.pillarPulseSound, cfg.pillarPulseVolume); game.Shake(0.08f);
            game.Fx.Play("boss-quake", new Vector3(p.x, floorY, 0f), 1f, false, -1.1f);
        }

        void UpdatePillars(float dt)
        {
            foreach (var p in pillars)
            {
                if (p.t == null) continue;
                p.rise = Mathf.MoveTowards(p.rise, 1f, dt / Mathf.Max(0.1f, cfg.awakenTime));
                float e = 1f - (1f - p.rise) * (1f - p.rise);
                p.t.localScale = new Vector3(1f, Mathf.Max(0.02f, e), 1f);
                float glow = 0.7f;
                if (p.warnT >= 0f)
                {
                    p.warnT += dt;
                    float k = Mathf.Clamp01(p.warnT / Mathf.Max(0.1f, cfg.Telegraph(cfg.pillarWarn, true)));
                    glow = 0.8f + 1.2f * k;
                    p.m.SetColor("_Emission", RuneCol * (0.15f + 0.5f * k) * (0.8f + 0.2f * Mathf.Sin(life * 40f)));
                    if (Mathf.Repeat(p.warnT, 0.18f) < dt) game.Fx.Play("hit-spark", new Vector3(p.x + Mathf.Sin(life * 21f) * 0.4f, floorY + 3.4f * k, 0f), 0.6f, false, -1.3f);
                }
                if (p.pulseT >= 0f)
                {
                    p.pulseT += dt;
                    float k = Mathf.Clamp01(p.pulseT / Mathf.Max(0.05f, cfg.pillarPulseTime));
                    p.burst.gameObject.SetActive(k < 1f);
                    p.burst.localScale = new Vector3(cfg.pillarPulseHeight, cfg.pillarPulseWidth * (1f - 0.6f * k), cfg.pillarPulseWidth * 0.5f * (1f - 0.6f * k));
                    glow = 2f * (1f - k);
                    if (k < 1f && !p.hit && WardenRules.Touches(p.x, floorY, cfg.pillarPulseWidth, cfg.pillarPulseHeight, HeroRect())) { p.hit = true; game.HurtPlayer(p.x, cfg.damage); }
                    if (k >= 1f) { p.pulseT = -1f; p.m.SetColor("_Emission", Color.black); }
                }
                p.m.SetFloat("_CrackGlow", glow);
            }
        }

        // ------------------------------------------------------------------ defeat
        void UpdateDefeat(float dt)
        {
            float t0 = defeatT; defeatT += dt;
            UpdateTells(false, false, false, 0f);
            // the runes go out one by one: lens, helm, arms, shield, body, legs (and the pillars with them)
            for (int i = 0; i < runeOrder.Length; i++)
            {
                float at = 0.2f + i * cfg.runeOutStep;
                if (t0 < at && defeatT >= at)
                {
                    var m = runeOrder[i];
                    m.SetFloat("_CrackGlow", 0.25f); m.SetColor("_CrackColor", NucleoPalette.Hex("2a3a3a")); m.SetColor("_Emission", Color.black);
                    m.SetVector("_CrackPulse", Vector4.zero);
                    var at3 = transform.position + Vector3.up * cfg.height * (0.9f - i * 0.15f);
                    game.Fx.Play("hit-spark", new Vector3(at3.x, at3.y, 0f), 0.8f, i % 2 == 0, -1.3f);
                    Sfx(cfg.runeOutSound, cfg.runeOutVolume);
                    if (i < pillars.Count && pillars[i].m != null) { pillars[i].m.SetFloat("_CrackGlow", 0.2f); pillars[i].m.SetColor("_CrackColor", NucleoPalette.Hex("2a3a3a")); }
                }
            }
            if (t0 < 0.25f && defeatT >= 0.25f)
            {
                rune.SetColor("_Emission", Color.black);
                foreach (var b in burstOnDefeat)
                {
                    if (b == null) continue;
                    b.SetParent(null, true);
                    float sx = Mathf.Sin(b.position.x * 7f);
                    b.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(sx * 3f, 5f + Mathf.Abs(sx) * 3f, 0f), floorY);
                    live.Add(b.gameObject);
                }
                game.Fx.Burst(Stage.deathMaterial, new Vector3(transform.position.x, transform.position.y + cfg.height * 0.75f, -1.2f), 1.3f, floorY); // its stone, not a ring (audit row 6)
                Sfx("crystal_fall", 0.8f);
            }
            // he kneels: slow, heavy, bowing
            float kneel = Mathf.Clamp01((defeatT - 0.4f) / 1.4f);
            anim.Play("Sit", false); anim.Speed = 0f; anim.Seek(kneel * kneel * (3f - 2f * kneel));
            anim.Tick(dt);
            lean = Mathf.Lerp(0f, 10f, kneel);
            float tremble = defeatT < 0.4f ? Mathf.Sin(defeatT * 90f) * 0.05f : 0f;
            transform.position = new Vector3(brain.X + tremble, floorY, Z);
            pose.localRotation = Quaternion.Euler(0f, 0f, -lean * brain.Facing);
            Face(brain.Facing);
            PlacePins();
            if (t0 < 1.8f && defeatT >= 1.8f) { game.Shake(0.2f); Sfx(cfg.kneelSound, cfg.kneelVolume); game.Fx.Play("heavy-landing", new Vector3(brain.X, floorY, 0f), 1.4f, false, -1.1f); }
            // and turns to a statue
            if (t0 < cfg.defeatPurifyDelay && defeatT >= cfg.defeatPurifyDelay)
            {
                Statue();
                game.OnBossDefeated();
            }
        }
    }
}
