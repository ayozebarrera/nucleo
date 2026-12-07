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
    /// El Capataz, boss of Los Hornos (F6, gives CARGA): the corrupted foreman of the forge of the stone people, a brute
    /// that hammers. Model: Quaternius "Giant" (CC0, Assets/Art/CREDITS.md) baked to vertex frames
    /// (Assets/Art/Models/Creatures/capataz.bytes), recoloured dark basalt with ember cracks that glow (NucleoToon
    /// _CrackGlow), corrupt violet crystals on his shoulders and a slag hammer-fist (Kenney "rock_largeB") pinned to his
    /// right fist. Mind and numbers: <see cref="ForemanBrain"/>, Assets/Nucleo/Data/capataz.json (docs/enemigos.md,
    /// "El Capataz").
    /// <para>Slam: fists up, the slag glows (telegraph) → down ahead of him, two slag shockwaves run along the floor
    /// (jump them); he stays bent over, fists in the floor (punish). Charge: scrapes his feet, embers fly (telegraph) →
    /// runs shoulder-down across the room (jump over his back); dazed after, longer if he hit the wall (punish). Phase 2:
    /// every slam shakes slag loose: glowing marks and falling dust over spots around the hero, then the lumps fall.
    /// Defeat: he cools (the cracks go dark) and cracks, the crystals burst, the forge light dims to a warm glow.</para>
    /// </summary>
    public sealed class ForemanBoss : MonoBehaviour, IPunchable, IZoneBoss, IStompableBoss
    {
        /// <summary>Depth of the body behind the hero's plane (as the golem guardian).</summary>
        const float Z = 0.3f;
        /// <summary>Yaw of his front (model +z) toward the way he faces, turned three-quarters to the camera.</summary>
        const float FacingYaw = 145f;

        ZoneGame game;
        ForemanConfig cfg;
        ForemanBrain brain;
        BakedModel model;
        BakedPlayer anim;
        Transform pose, yaw, modelT;
        BoxCollider col;
        IReadOnlyDictionary<string, TextAsset> models;
        Func<float, float, float> ceilingAbove;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();
        readonly List<(Transform t, int v, int from, Quaternion twist)> pins = new();
        readonly List<Transform> burstOnDefeat = new();
        readonly List<GameObject> live = new();
        readonly List<Material> mats = new();
        Material basalt, head, arms, legs, slag, crystal, clean, cleanSlag, ember;
        float modelScale, floorY, minX, maxX, life, flash, defeatT = -1f, killAt = -1f, lean, yawDeg, fxT, lightK, hurtCd;
        int punchFrame = -1;
        bool punchResult, engaged, hitThisAttack, corpse, shoveDone;
        ForemanState lastState = ForemanState.Dormant;
        // The crucibles of F6 (jefes-mecanicas.md F6): the basins in the floor and their molten slag; the fill lives in
        // the brain (ForemanCrucibles), the look here.
        readonly List<(float x0, float x1)> crucibles = new();
        readonly List<CrucibleLook> crucibleLook = new();
        CrucibleState[] crucibleState = Array.Empty<CrucibleState>();
        GameObject crucibleRoot;
        float crucibleHurtCd, crucibleFxT, feetY, smokeT;
        /// <summary>Depth of F6's basins below the floor (one cell); width of the basin's floor as a share of its mouth (the
        /// room draws the pit as a dip); height of the molten surface seen from the side (m).</summary>
        const float BasinDepth = 1f, BasinFloorK = 0.55f, SurfaceH = 0.32f;
        /// <summary>The molten surface's lens (RoomView.Forge's shape: flat, slightly ragged), unit half-width and height.</summary>
        static readonly Vector2[] SurfaceLens = { new(-1f, 0f), new(-0.7f, -0.42f), new(0.62f, -0.4f), new(1f, 0f), new(0.68f, 0.5f), new(-0.6f, 0.45f) };

        // One crucible's molten slag, seen from the side: the body of slag (surface colour) from the basin's bottom to its
        // level, a hot skin along the top, its light grown from that shape behind it, and the heat shimmering above.
        sealed class CrucibleLook
        {
            public Transform body, skin, glow, heat; public Material bodyMat, skinMat, glowMat, heatMat; public float shown, halfW;
            public Mesh bodyMesh; public Vector3[] bodyV;
        }
        ZoneLightDef coolLight;

        /// <inheritdoc/>
        public float Health => brain != null ? brain.Health : 100f;
        /// <inheritdoc/>
        public bool Defeated => corpse || (brain != null && brain.State == ForemanState.Defeated);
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
                // -nucleoBossHealth <h>: start the fight at that health (captures of phase 2)
                if (float.TryParse(ZoneGame.QaArg("-nucleoBossHealth", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) && h > 0f)
                    brain.SetHealth(h);
            }
        }
        /// <summary>True in phase 2.</summary>
        public bool Phase2 => brain != null && brain.Phase2;
        /// <summary>Name of the current state (logs and captures).</summary>
        public string StateName => corpse ? "Corpse" : brain != null ? brain.State.ToString() : "?";

        /// <summary>Builds him standing at the forge, feet at <paramref name="feet"/>, facing left. The arena runs from
        /// <paramref name="arenaMin"/> to <paramref name="arenaMax"/> (inner wall faces); <paramref name="ceiling"/>(x, y)
        /// gives the bottom of the first solid cell above y (where the slag hangs).</summary>
        public void Build(ZoneGame g, ForemanConfig config, TextAsset baked, IReadOnlyDictionary<string, TextAsset> modelSet, Vector2 feet,
            float arenaMin, float arenaMax, Func<float, float, float> ceiling, ZoneLightDef baseLight)
        {
            game = g; cfg = config ?? new ForemanConfig(); models = modelSet; ceilingAbove = ceiling;
            floorY = feet.y; minX = arenaMin; maxX = arenaMax;
            brain = new ForemanBrain(cfg, arenaMin, arenaMax, feet.x);
            brain.Slammed += OnSlammed;
            brain.SlagMarked += OnSlagMarked;
            brain.Burned += OnBurned;
            brain.HangPoured += OnHangPoured;
            feetY = feet.y;
            crowd = new CrowdGuardDriver(g, cfg.crowd, cfg.bodyWidth * 0.5f, "Foreman");
            crowd.Guard.Forced = ZoneGame.QaArg("-nucleoBossAttack", "") == "crowd";
            if (Enum.TryParse(ZoneGame.QaArg("-nucleoBossAttack", ""), true, out ForemanAttack fa)) brain.Forced = fa;
            float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            if (killAt <= 0f) killAt = -1f;
            coolLight = CoolLight(baseLight);
            transform.position = new Vector3(brain.X, floorY, Z);

            // Palette: the forge's basalt (Biomes/hornos.json "nearStone"/"carved"), ember light through the cracks,
            // corruption violet crystals (the same as every corrupted creature, Enemy.cs).
            basalt = Basalt("120c0c", "261a18", "3e2c26", "5e463a", 0.45f);
            head = Basalt("140e0e", "2a1e1a", "44322a", "66503f", 0.6f);
            arms = Basalt("160e0c", "2c1c18", "48322a", "6a4e3e", 0.55f);
            legs = Basalt("100a0a", "221816", "3a2a24", "56402f", 0.5f);
            slag = Basalt("140a08", "2a140c", "4a2212", "6e3418", 1f);
            slag.SetColor("_Emission", NucleoPalette.Hex("c84a14") * 0.25f);
            crystal = Mat("1a0d1f", "4a2156", "9c3c9e", "f29be6"); crystal.SetColor("_Emission", NucleoPalette.Hex("9c3c9e") * 0.45f);
            ember = Mat("3a1408", "c84a14", "ff8a2a", "ffd08a"); ember.SetColor("_Emission", NucleoPalette.Hex("ff7a24") * 1.2f);
            clean = Mat("2a201c", "42322a", "5e4a3c", "7e6650");
            cleanSlag = Mat("1e1614", "2e221e", "42302a", "5a443a");

            pose = new GameObject("Pose").transform; pose.SetParent(transform, false);
            yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
            modelT = new GameObject("Model").transform; modelT.SetParent(yaw, false);
            model = BakedModel.Get(baked);
            if (model == null) { Debug.LogWarning("[Foreman] no model capataz"); return; }
            modelScale = cfg.height / Mathf.Max(0.01f, model.RestBounds.size.y);
            modelT.localScale = Vector3.one * modelScale;
            var mf = modelT.gameObject.AddComponent<MeshFilter>();
            var mr = modelT.gameObject.AddComponent<MeshRenderer>();
            var shared = new Material[model.Materials.Length];
            for (int i = 0; i < shared.Length; i++)
                shared[i] = model.Materials[i] switch { "Head" => head, "Arms" => arms, "Legs" => legs, _ => basalt };
            mr.sharedMaterials = shared;
            anim = new BakedPlayer(model, mf);
            anim.Play("Idle", true);
            AddPins();

            var c = new GameObject("Body");
            c.transform.SetParent(transform, false);
            col = c.AddComponent<BoxCollider>();
            col.isTrigger = true;
            SetCollider(cfg.height);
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

        // Dark basalt with the forge's ember light leaking through thin cracks (the resting giant's _CrackGlow, hotter).
        Material Basalt(string s, string m, string l, string h, float crack)
        {
            var mat = Mat(s, m, l, h);
            mat.SetFloat("_CrackGlow", crack);
            mat.SetColor("_CrackColor", NucleoPalette.Hex("ff7a24"));
            mat.SetVector("_CrackPulse", new Vector4(2.2f, 0.45f, 1.6f, 0f));
            return mat;
        }

        ZoneLightDef CoolLight(ZoneLightDef b)
        {
            if (b == null) return null;
            var l = JsonUtility.FromJson<ZoneLightDef>(JsonUtility.ToJson(b));
            l.color = cfg.coolColor; l.colorK = cfg.coolColorK; l.shadow = cfg.coolShadow; l.shadowK = cfg.coolShadowK;
            l.rim = cfg.coolRim; l.rimK = cfg.coolRimK; l.exposure = cfg.coolExposure; l.contrast = cfg.coolContrast;
            return l;
        }

        // ------------------------------------------------------------------ props riding the body
        List<ObjLoader.Part> Parts(string name)
        {
            if (meshCache.TryGetValue(name, out var p) && p.Count > 0 && p[0].Mesh != null) return p;
            if (models == null || !models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Foreman] no model " + name); return new List<ObjLoader.Part>(); }
            p = ObjLoader.Load(asset.text, name);
            meshCache[name] = p;
            return p;
        }

        /// <summary>Model <paramref name="name"/> under <paramref name="parent"/>, scaled to <paramref name="size"/> (m), its
        /// centre (or the middle of its base when <paramref name="byBase"/>) at the pivot.</summary>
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

        // A pin rides vertex v of the baked body; when `from` >= 0 it points along from → v (the forearm), else along v's normal.
        Transform Pin(int v, int from, Quaternion twist)
        {
            var t = new GameObject("Pin").transform;
            t.SetParent(modelT, false);
            t.localScale = Vector3.one / modelScale; // children are sized in metres
            pins.Add((t, v, from, twist));
            return t;
        }

        void AddPins()
        {
            var clip = model.Clips["Idle"];
            var rest = clip.positions[0];
            var mesh = clip.meshes[0];
            int armsSub = Array.IndexOf(model.Materials, "Arms"), bodySub = Array.FindIndex(model.Materials, m => m.StartsWith("Atlas"));
            // the two arms: the lowest vertex (the fist) and the highest (the shoulder) on each side of the body
            int fistR = -1, fistL = -1, shR = -1, shL = -1;
            if (armsSub >= 0)
                foreach (int v in mesh.GetTriangles(armsSub))
                {
                    var p = rest[v];
                    if (p.x > 0f) { if (fistR < 0 || p.y < rest[fistR].y) fistR = v; if (shR < 0 || p.y > rest[shR].y) shR = v; }
                    else { if (fistL < 0 || p.y < rest[fistL].y) fistL = v; if (shL < 0 || p.y > rest[shL].y) shL = v; }
                }
            // The slag hammer-fist: a lump of forge slag, cracked and glowing, around his right fist (the one nearer the
            // camera when he faces left, as he waits); a smaller crust of slag on the left knuckles.
            if (fistR >= 0)
            {
                var h = Pin(fistR, shR, Quaternion.identity);
                Put(h, "rock_largeB", new Vector3(1.25f, 1.05f, 1.15f), new Vector3(0f, 0.2f, 0f), Quaternion.Euler(8f, 30f, 12f), slag);
                Put(h, "rock_tallC", new Vector3(0.35f, 0.7f, 0.35f), new Vector3(0.25f, -0.1f, 0.3f), Quaternion.Euler(150f, 0f, 20f), ember, true);
            }
            if (fistL >= 0)
            {
                var h = Pin(fistL, shL, Quaternion.identity);
                Put(h, "Rock_Medium_2", new Vector3(0.75f, 0.6f, 0.7f), new Vector3(0f, 0.15f, 0f), Quaternion.Euler(-10f, 70f, 0f), slag);
            }
            // two molten eyes under the brow: the front-most head vertices left and right of the middle
            int headSub = Array.IndexOf(model.Materials, "Head");
            if (headSub >= 0)
            {
                int eyeL = -1, eyeR = -1;
                float hy0 = float.MaxValue, hy1 = float.MinValue;
                foreach (int v in mesh.GetTriangles(headSub)) { hy0 = Mathf.Min(hy0, rest[v].y); hy1 = Mathf.Max(hy1, rest[v].y); }
                float eyeY = Mathf.Lerp(hy0, hy1, 0.55f);
                foreach (int v in mesh.GetTriangles(headSub))
                {
                    var p = rest[v];
                    if (Mathf.Abs(p.y - eyeY) > (hy1 - hy0) * 0.2f || Mathf.Abs(p.x) < 0.05f) continue;
                    if (p.x > 0f) { if (eyeR < 0 || p.z > rest[eyeR].z) eyeR = v; }
                    else if (eyeL < 0 || p.z > rest[eyeL].z) eyeL = v;
                }
                foreach (int v in new[] { eyeL, eyeR })
                    if (v >= 0) Put(Pin(v, -1, Quaternion.identity), "Pebble_Round_1", new Vector3(0.26f, 0.14f, 0.2f), Vector3.zero, Quaternion.Euler(90f, 0f, 0f), ember);
            }
            // corrupt violet crystals breaking out of the shoulders and the back (along the surface normal, each its own way)
            var cand = new List<int>();
            float top = model.RestBounds.max.y - model.RestBounds.size.y * 0.32f;
            foreach (int sub in new[] { bodySub, armsSub })
                if (sub >= 0) foreach (int v in mesh.GetTriangles(sub)) if (rest[v].y >= top && rest[v].z < 0.2f) cand.Add(v);
            cand.Sort((a, b) => rest[a].x.CompareTo(rest[b].x));
            if (cand.Count > 0)
            {
                float[] at = { 0.08f, 0.3f, 0.5f, 0.68f, 0.9f }, len = { 0.9f, 0.6f, 1.15f, 0.7f, 0.85f };
                for (int i = 0; i < at.Length; i++)
                {
                    int v = cand[Mathf.Clamp(Mathf.FloorToInt(at[i] * cand.Count), 0, cand.Count - 1)];
                    var t = Pin(v, -1, Quaternion.Euler(-35f + 14f * (i % 3), 50f * i, (i % 2 == 0 ? 18f : -22f)));
                    var go = new GameObject("Crystal");
                    go.transform.SetParent(t, false);
                    go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(4100 + i, len[i], len[i] * 0.3f);
                    go.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                    burstOnDefeat.Add(t);
                }
            }
            Debug.Log($"[Foreman] pins fistR={fistR} fistL={fistL} crystals={burstOnDefeat.Count} scale={modelScale:F2} feet={transform.position} bounds={modelT.GetComponent<MeshRenderer>().bounds}");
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
        }

        // ------------------------------------------------------------------ pose
        void Face(int dir, bool snap = false)
        {
            float want = dir * FacingYaw;
            yawDeg = snap ? want : Mathf.MoveTowards(yawDeg, want, Time.deltaTime * 420f);
            yaw.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        void Place()
        {
            transform.position = new Vector3(brain.X, feetY, Z);
            pose.localRotation = Quaternion.Euler(0f, 0f, -lean * brain.Facing);
            PlacePins();
        }

        void SetCollider(float h)
        {
            col.size = new Vector3(cfg.bodyWidth, h, 3f);
            col.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
        }

        // ------------------------------------------------------------------ damage
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (Time.frameCount == punchFrame) return punchResult;
            punchFrame = Time.frameCount;
            punchResult = ResolvePunch(punchFacing) == BossBlow.Hit; // a deflect is a miss: no hitstop (roadmap 0m)
            return punchResult;
        }

        /// <summary>The Pisotón came down on him (pisoton.md § 3.5): the same rules as a punch, the stomp's damage.</summary>
        public BossBlow OnStomped(Bounds foot, int facing)
        {
            if (Time.frameCount == punchFrame) return punchResult ? BossBlow.Hit : BossBlow.None;
            punchFrame = Time.frameCount;
            var r = ResolvePunch(facing);
            punchResult = r == BossBlow.Hit;
            return r;
        }

        BossBlow ResolvePunch(int punchFacing)
        {
            if (Defeated || brain == null) return BossBlow.None;
            if (crowd != null && crowd.Deflect(brain.X, floorY + cfg.height * 0.45f, punchFacing)) return BossBlow.Deflected;
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.BossBlowDamage(cfg.punchDamage) : cfg.punchDamage;
            float mult = brain.DamageMult;
            bool beaten = brain.Hit(dmg);
            if (mult > 1f) dmg *= mult;
            crowd?.NoteHit();
            zg?.NotePunchLanded();
            flash = 0.12f;
            var at = new Vector3(brain.X - punchFacing * cfg.bodyWidth * 0.4f, floorY + cfg.height * 0.45f, 0f);
            game.Fx.Play("punch-hit", at, brain.IsBurning ? 1.5f : 1.1f, punchFacing < 0, -1.3f);
            if (brain.IsBurning) game.Fx.Play("hit-spark", at, 1.2f, punchFacing > 0, -1.3f); // the crust cracks: double damage
            Debug.Log($"[Foreman] {(zg != null && zg.StompHitResolving ? "stomped" : "punched")} -{dmg:F2} x{mult:F0} health={brain.Health:F2} state={brain.State}");
            if (beaten) BeginDefeat();
            return BossBlow.Hit;
        }

        /// <summary>The room is loaded after he was beaten: he lies where he fell, cold and purified, no collision; the
        /// forge keeps its warm, quieter light.</summary>
        public void MakeCorpse()
        {
            corpse = true;
            if (col != null) col.enabled = false;
            foreach (var b in burstOnDefeat) if (b != null) b.gameObject.SetActive(false);
            if (anim != null) { anim.Play("Death", false, true); anim.Seek(1f); Place(); }
            Cool(1f); Purify();
            ZoneLight.SetOverride(coolLight, 1f);
        }

        void BeginDefeat()
        {
            defeatT = 0f;
            crowd?.Cancel();
            ClearAttacks();
            if (col != null) col.enabled = false;
            game.Shake(0.35f);
            Sfx("boss_slam", 0.8f);
            Nucleo.Audio.NucleoAudio.Current?.PlayAfter(cfg.coolSoundDelay, cfg.coolSound, transform.position, cfg.coolVolume);
            anim.Play("Hit", false, true);
        }

        void Purify()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = ms[i] == slag || ms[i] == ember ? cleanSlag : clean;
                r.sharedMaterials = ms;
            }
            foreach (var m in new[] { clean, cleanSlag }) { m.SetFloat("_CrackGlow", 0.35f); m.SetColor("_CrackColor", NucleoPalette.Hex("3a2a22")); m.SetVector("_CrackPulse", Vector4.zero); }
        }

        // 0 = hot (ember cracks), 1 = cold (the cracks go dark: only the fissures are left)
        void Cool(float k)
        {
            foreach (var m in new[] { basalt, head, arms, legs, slag })
            {
                m.SetColor("_CrackColor", Color.Lerp(NucleoPalette.Hex("ff7a24"), NucleoPalette.Hex("2a1410"), k));
                m.SetVector("_CrackPulse", new Vector4(2.2f, 0.45f * (1f - k), 1.6f, 0f));
            }
            slag.SetColor("_Emission", NucleoPalette.Hex("c84a14") * 0.25f * (1f - k));
            ember.SetColor("_Emission", NucleoPalette.Hex("ff7a24") * 1.2f * (1f - k));
        }

        void OnDestroy() { if (crucibleRoot != null) Destroy(crucibleRoot); if (hangRoot != null) Destroy(hangRoot); ClearAttacks(); if (!corpse && defeatT < 0f) ZoneLight.SetOverride(null, 0f); }

        void ClearAttacks() { foreach (var g in live) if (g != null) Destroy(g); live.Clear(); }

        void Sfx(string name, float volume) => Nucleo.Audio.NucleoAudio.Current?.Play(name, transform.position, volume);

        Rect HeroRect()
        {
            var b = game.PlayerBounds;
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        /// <summary>One hit per attack; <paramref name="hearts"/> from the attack's own number (§ 13.3).</summary>
        void Hurt(int hearts)
        {
            if (hitThisAttack) return;
            hitThisAttack = true;
            game.HurtPlayer(brain.X, hearts);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || brain == null || anim == null || corpse) return;
            float dt = Time.deltaTime;
            life += dt; flash -= dt; hurtCd -= dt;
            TickCrucibles(dt);
            TickHanging(dt);
            if (defeatT >= 0f) { UpdateDefeat(dt); return; }
            if (killAt > 0f && engaged && life >= killAt) { brain.Hit(1000f); BeginDefeat(); return; } // -nucleoBossKillAt (captures)

            var hero = game.PlayerPosition;
            // roadmap 0r: the golem up on the walkway or the vines, or down in a basin, for a moment: only the slag rain
            // reaches him there (a jump on the floor does not count)
            outT = hero.y > floorY + cfg.highAbove || hero.y < floorY - 0.4f ? outT + dt : 0f;
            bool heroOut = outT >= 0.35f;
            if (!crowd.Tick(dt, brain.X, floorY, (brain.State == ForemanState.Walk || brain.IsRecovering) && !brain.IsBurning && brain.State != ForemanState.BurnClimb) || brain.IsRecovering) brain.Tick(dt, hero.x, heroOut); // his answer eats into a punish window, never into a walk
            var st = brain.State;
            if (st != lastState) OnEnter(st);
            lastState = st;
            if (BossHazards.Active) PilotReport(st);

            float k = brain.TelegraphProgress, targetLean = 0f, glow = 0f;
            float rec = brain.IsRecovering ? Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.RecoverTime)) : 0f;
            switch (st)
            {
                case ForemanState.Dormant when IntroRoar > 0f:
                {
                    // the intro's roar: the slam's windup held high, the cracks blazing, sparks off the slag hammer
                    float rk = IntroRoar;
                    anim.Play("Slam", false); anim.Seek(0.55f * Mathf.Sqrt(rk)); anim.Speed = 0f;
                    targetLean = -10f * rk + Mathf.Sin(life * 34f) * 1.5f * rk; glow = rk;
                    Embers(0.12f, 1);
                    break;
                }
                case ForemanState.Dormant:
                    anim.Play("Idle", true); anim.Speed = 0.7f;
                    break;
                case ForemanState.Walk:
                {
                    bool moving = Mathf.Abs(hero.x - brain.X) > cfg.keepDistance + 0.3f;
                    anim.Play(moving ? "Walk" : "Idle", true); anim.Speed = moving ? 1.1f : 1f;
                    break;
                }
                case ForemanState.SlamTelegraph:
                    anim.Seek(0.55f * Mathf.Sqrt(k)); anim.Speed = 0f;
                    targetLean = -8f * k; glow = 0.3f + 0.7f * k;
                    Embers(0.22f - 0.12f * k, 1);
                    break;
                case ForemanState.SlamFall:
                    anim.Seek(0.55f + 0.27f * Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.slamFall)));
                    targetLean = 12f; glow = 1f;
                    if (brain.StateTime > cfg.slamFall * 0.55f && ForemanRules.Touches(brain.ImpactX, floorY, cfg.slamWidth, cfg.slamHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.slamHearts, cfg.damage));
                    break;
                case ForemanState.SlamRecover:
                    // bent over, the fists in the floor; he straightens slowly at the end
                    anim.Seek(0.82f + 0.17f * rec * rec);
                    targetLean = 12f * (1f - rec); glow = Mathf.Lerp(0.8f, 0f, rec);
                    if (brain.StateTime < 0.08f && ForemanRules.Touches(brain.ImpactX, floorY, cfg.slamWidth, cfg.slamHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.slamHearts, cfg.damage));
                    break;
                case ForemanState.ChargeTelegraph:
                    // drops low like a bull (clip Lower: legs splayed, torso flat, head thrust forward, about 1.55 m tall)
                    // and paws the floor in that pose (PawLow), the cracks heating; embers and dust kicked behind. The
                    // chained second charge drops and paws faster.
                    if (anim.ClipName == "Lower" && anim.Finished) anim.Play("PawLow", true);
                    if (anim.ClipName == "PawLow") anim.Speed = brain.Chained ? 1.6f : 1.15f;
                    glow = 0.3f + 0.7f * k;
                    Embers(0.12f - 0.06f * k, -1);
                    break;
                case ForemanState.Charge:
                {
                    float v = brain.ChargeSpeedNow / Mathf.Max(0.1f, cfg.chargeSpeed);
                    if (brain.Skidding)
                    {
                        // brakes: leans back on braced heels (clip Skid), sparks and dust off his feet
                        if (anim.ClipName != "Skid") { anim.Play("Skid", false, true); anim.Speed = 1f; Sfx("land_heavy", 0.45f); }
                        targetLean = -4f; glow = 0.8f;
                        fxT -= dt;
                        if (fxT <= 0f)
                        {
                            fxT = 0.1f;
                            game.Fx.Play("dust-poof", new Vector3(brain.X + brain.Facing * 1.2f, floorY, 0f), 0.6f, brain.Facing < 0, -1.1f);
                            game.Fx.Play("hit-spark", new Vector3(brain.X + brain.Facing * 0.7f, floorY + 0.15f, 0f), 0.6f, brain.Facing < 0, -1.3f);
                        }
                    }
                    else
                    {
                        // runs bent low (clip Charge), the gallop quickening with his speed; no lean: the pose is the lean
                        anim.Play("Charge", true); anim.Speed = 0.8f + 0.9f * v;
                        targetLean = 1.5f * v; glow = 1f;
                        fxT -= dt;
                        if (fxT <= 0f) { fxT = 0.3f; game.Fx.Play("dust-poof", new Vector3(brain.X - brain.Facing * 1.6f, floorY, 0f), 0.55f, brain.Facing > 0, -1.1f); }
                    }
                    var box = ForemanRules.ChargeBox(cfg, brain.X, brain.Facing, feetY);
                    if (!hitThisAttack && ForemanRules.LandsOnBack(box, HeroRect(), game.PlayerVelocity.y, cfg.chargeBackBand))
                    {
                        // came down on his back: the golem is thrown off with a hop, no harm either way (the run is spent)
                        hitThisAttack = true;
                        Debug.Log($"[Foreman] landed on his back t={Time.time:F2} x={game.PlayerPosition.x:F1}");
                        game.StompBounce(cfg.chargeBackHop);
                        game.Fx.Play("dust-poof", new Vector3(game.PlayerPosition.x, box.yMax, 0f), 0.7f);
                        Sfx("land_heavy", 0.5f);
                    }
                    else if (box.Overlaps(HeroRect())) Hurt(BossDamage.Hearts(cfg.chargeHearts, cfg.damage));
                    break;
                }
                case ForemanState.Burn:
                {
                    // the slag splashed up him: recoils, hunches, slaps at his legs, stamping (clip Burn, stretched over
                    // the stun); white-hot cracks, smoke and embers rising off him
                    float bk = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.burnStun));
                    anim.Play("Burn", false); anim.Speed = 1.5f / Mathf.Max(0.3f, cfg.burnStun);
                    targetLean = Mathf.Sin(life * 9f) * 3f * (1f - bk); glow = 0.7f - 0.3f * bk;
                    smokeT -= dt;
                    if (smokeT <= 0f)
                    {
                        smokeT = 0.3f;
                        float sx = brain.X + Mathf.Sin(life * 13f) * cfg.bodyWidth * 0.35f;
                        game.Fx.Play("dust-poof", new Vector3(sx, feetY + cfg.height * (0.85f + 0.15f * Mathf.Abs(Mathf.Sin(life * 7f))), 0f), 0.4f, Mathf.Sin(life * 5f) > 0f, -1.1f);
                        if (Mathf.Sin(life * 23f) > 0f) game.Fx.Play("hit-spark", new Vector3(brain.X - Mathf.Sin(life * 11f) * cfg.bodyWidth * 0.45f, feetY + 0.4f + 0.9f * Mathf.Abs(Mathf.Sin(life * 17f)), 0f), 0.7f, Mathf.Cos(life * 9f) > 0f, -1.3f);
                    }
                    break;
                }
                case ForemanState.BurnClimb:
                    // hauls himself back up onto his floor (the walk, fast), still smoking
                    anim.Play("Walk", true); anim.Speed = 1.8f;
                    targetLean = 10f; glow = 0.4f;
                    smokeT -= dt;
                    if (smokeT <= 0f) { smokeT = 0.4f; game.Fx.Play("dust-poof", new Vector3(brain.X, feetY + cfg.height * 0.9f, 0f), 0.35f, false, -1.1f); }
                    break;
                case ForemanState.ShoveTelegraph:
                    // digs his feet in, shoulder down, rearing back (salas-repetitivas.md P10)
                    anim.Play("Walk", true); anim.Speed = 1.8f;
                    targetLean = -12f * k; glow = 0.2f + 0.6f * k;
                    Embers(0.2f - 0.1f * k, -1);
                    break;
                case ForemanState.Shove:
                    anim.Play("Run", true); anim.Speed = 1.4f;
                    targetLean = 30f; glow = 0.9f;
                    ShoveContact();
                    break;
                case ForemanState.ShoveRecover:
                    // after a push he straightens; bounced off a planted golem he reels back, dazed (the punish window)
                    anim.Play("Idle", true); anim.Speed = 0.5f;
                    if (brain.ShoveBlocked)
                    {
                        targetLean = -16f * (1f - rec) + Mathf.Sin(life * 8f) * 4f * (1f - rec);
                        fxT -= dt;
                        if (fxT <= 0f && rec < 0.8f) { fxT = 0.25f; game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(life * 9f) * 0.7f, cfg.height + 0.2f, 0f), 0.6f, Mathf.Cos(life * 9f) > 0f, -1.3f); }
                    }
                    else targetLean = 14f * (1f - rec);
                    break;
                case ForemanState.ChargeRecover:
                    // the skid settles (clip Skid to its end), then dazed: rocks back and sways; at a crucible's lip he
                    // teeters over the edge; a crash into the wall stuns him longer
                    if (anim.ClipName != "Skid" || anim.Finished) { anim.Play("Idle", true); anim.Speed = 0.5f; }
                    targetLean = (brain.ChargeCrash ? -10f : brain.ChargeAtLip ? 6f * Mathf.Sin(life * 10f) : -5f) * (1f - rec) + Mathf.Sin(life * 7f) * 3f * (1f - rec);
                    fxT -= dt; // dazed: sparks circle over his head
                    if (fxT <= 0f && rec < 0.8f) { fxT = 0.25f; game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(life * 9f) * 0.7f, cfg.height + 0.2f, 0f), 0.6f, Mathf.Cos(life * 9f) > 0f, -1.3f); }
                    break;
            }
            if (crowd.Busy)
            {
                // his answer to a hero at his feet: he rears back, the cracks flare and he scrapes embers (the warning),
                // then stamps; the floor quakes around him
                float w = crowd.Warn;
                anim.Play("Idle", true); anim.Speed = 0.2f;
                bool warn = crowd.Guard.State == CrowdGuardState.Telegraph;
                targetLean = warn ? -12f * w : crowd.Guard.State == CrowdGuardState.Burst ? 10f : 4f;
                glow = warn ? 0.4f + 0.6f * w : crowd.Guard.State == CrowdGuardState.Burst ? 1f : 0.3f;
                if (warn) Embers(0.12f, -1);
            }
            if (!brain.IsActive && !brain.IsTelegraph && st != ForemanState.SlamRecover) hitThisAttack = false;
            if (brain.IsTelegraph) hitThisAttack = false;
            feetY = FeetY(st);
            lean = Mathf.MoveTowards(lean, targetLean, dt * (st is ForemanState.SlamFall or ForemanState.Burn ? 240f : 90f));
            Face(brain.Facing);
            SetCollider(st == ForemanState.Charge || st == ForemanState.ChargeTelegraph && anim.ClipName == "PawLow" ? cfg.chargeHurtHeight : cfg.height);
            anim.Tick(dt);
            Place();
            Glow(glow);
            ZoneLight.SetOverride(null, 0f);
        }

        CrowdGuardDriver crowd;

        // His feet: on the floor, down in the basin while he burns, sinking as the charge carries him over a full
        // crucible's lip, and back up with a heave as he climbs out.
        float FeetY(ForemanState st)
        {
            float half = cfg.bodyWidth * 0.5f;
            if (brain.BurnInPlace && st is ForemanState.Burn or ForemanState.BurnClimb) return floorY; // the hanging crucible: burns where he stands
            if (st == ForemanState.Burn) return floorY - BasinDepth;
            if (st == ForemanState.BurnClimb)
            {
                float k = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.burnClimb));
                return floorY - BasinDepth * (1f - k * k * (3f - 2f * k)) + Mathf.Sin(Mathf.PI * k) * 0.45f;
            }
            if (st == ForemanState.Charge && brain.PlungeIndex >= 0 && brain.PlungeIndex < crucibles.Count)
            {
                var (x0, x1) = crucibles[brain.PlungeIndex];
                float lip = brain.Facing > 0 ? x0 : x1;
                float over = Mathf.Clamp01(((brain.X - lip) * brain.Facing + half) / Mathf.Max(0.1f, half + cfg.burnInset));
                return floorY - BasinDepth * over * over;
            }
            return floorY;
        }

        void Embers(float every, int where)
        {
            fxT -= Time.deltaTime;
            if (fxT > 0f) return;
            fxT = Mathf.Max(0.05f, every);
            if (where > 0)
            {
                // sparks off the raised slag hammer
                var t = pins.Count > 0 && pins[0].t != null ? pins[0].t.position : transform.position + Vector3.up * cfg.height;
                game.Fx.Play("hit-spark", new Vector3(t.x + Mathf.Sin(life * 31f) * 0.3f, t.y, 0f), 0.8f, Mathf.Sin(life * 17f) > 0f, -1.3f);
            }
            else
            {
                // the feet scrape: dust and embers kicked back
                float bx = brain.X - brain.Facing * 0.9f;
                game.Fx.Play("dust-poof", new Vector3(bx, floorY, 0f), 0.9f, brain.Facing > 0, -1.1f);
                game.Fx.Play("hit-spark", new Vector3(bx + Mathf.Sin(life * 23f) * 0.3f, floorY + 0.3f, 0f), 0.7f, brain.Facing < 0, -1.3f);
            }
        }

        void Glow(float g)
        {
            float flick = 0.8f + 0.2f * Mathf.Sin(life * 38f);
            slag.SetColor("_Emission", NucleoPalette.Hex("ff6a1a") * (0.25f + 1.3f * g * flick));
            ember.SetColor("_Emission", NucleoPalette.Hex("ffb060") * (1.2f + 1.5f * g * flick));
            crystal.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("9c3c9e") * 0.45f, NucleoPalette.Hex("d055c9") * 1.3f * flick, g));
            basalt.SetFloat("_CrackGlow", 0.45f + 0.3f * g); arms.SetFloat("_CrackGlow", 0.55f + 0.4f * g); head.SetFloat("_CrackGlow", 0.6f + 0.3f * g);
            // a punch lands: an ember flash, not a white wash (the basalt keeps its colour)
            var fl = flash > 0f ? NucleoPalette.Hex("ff8a3a") * (flash / 0.12f) * 0.35f : Color.black;
            foreach (var m in new[] { basalt, head, arms, legs }) m.SetColor("_Emission", fl);
        }

        void OnEnter(ForemanState s)
        {
            switch (s)
            {
                case ForemanState.SlamTelegraph:
                    Debug.Log($"[Foreman] telegraph slam t={Time.time:F2} tel={brain.TelegraphTime:F2} impact={brain.ImpactX:F1}");
                    anim.Play("Slam", false, true); anim.Speed = 0f;
                    Sfx(cfg.raiseSound, cfg.raiseVolume);
                    break;
                case ForemanState.ChargeTelegraph:
                    Debug.Log($"[Foreman] telegraph charge t={Time.time:F2} tel={brain.TelegraphTime:F2} end={brain.ChargeEndX:F1} crash={brain.ChargeCrash} plunge={brain.PlungeIndex} lip={brain.ChargeAtLip} chained={brain.Chained}");
                    anim.Play("Lower", false, true); anim.Speed = brain.Chained ? 1.6f : 1f;
                    Sfx(cfg.scrapeSound, cfg.scrapeVolume);
                    break;
                case ForemanState.Charge:
                    Debug.Log($"[Foreman] charge t={Time.time:F2}");
                    Sfx(cfg.chargeSound, cfg.chargeVolume); game.Shake(0.08f);
                    break;
                case ForemanState.ChargeRecover:
                    Debug.Log($"[Foreman] dazed t={Time.time:F2} x={brain.X:F1} crash={brain.ChargeCrash} lip={brain.ChargeAtLip}");
                    if (brain.ChargeCrash)
                    {
                        game.Shake(0.3f); Sfx("land_heavy", 1f);
                        game.Fx.Play("wall-break", new Vector3(brain.X + brain.Facing * cfg.bodyWidth * 0.6f, floorY + 2f, 0f), 1.3f, brain.Facing < 0, -1.2f);
                    }
                    break;
                case ForemanState.SlamRecover:
                    Debug.Log($"[Foreman] recover (punish) t={Time.time:F2}");
                    break;
                case ForemanState.BurnClimb:
                    Debug.Log($"[Foreman] climbs out t={Time.time:F2} health={brain.Health:F1}");
                    Sfx("land_heavy", 0.6f);
                    break;
                case ForemanState.ShoveTelegraph:
                    shoveDone = false;
                    Debug.Log($"[Foreman] telegraph shove t={Time.time:F2} tel={brain.TelegraphTime:F2} x={brain.X:F1} facing={brain.Facing}");
                    Sfx(cfg.shoveTellSound, cfg.shoveTellVolume);
                    break;
                case ForemanState.Shove:
                    Sfx(cfg.shoveSound, cfg.shoveVolume);
                    break;
                case ForemanState.ShoveRecover:
                    Debug.Log($"[Foreman] shove over t={Time.time:F2} blocked={brain.ShoveBlocked}");
                    break;
            }
        }

        // ------------------------------------------------------------------ shove (salas-repetitivas.md P10)
        // The shoulder meets the golem once per shove: a planted golem (on the floor, not walking) does not budge and he
        // bounces off it, dazed; otherwise the golem is thrown away from him, toward the crucibles. No hearts.
        void ShoveContact()
        {
            if (shoveDone || !ForemanRules.Touches(brain.ShoveX, floorY, cfg.shoveReach, cfg.shoveHeight, HeroRect())) return;
            if (game.Giant != null && game.Giant.Dodging) return; // dashed through (embestida i-frames): not shoved
            shoveDone = true;
            var giant = game.Giant;
            if (giant == null) return;
            bool planted = ForemanRules.Planted(giant.Motor.Grounded, giant.LastInput.move, cfg.plantedDeadZone);
            var at = new Vector3(brain.ShoveX - brain.Facing * cfg.shoveReach * 0.4f, floorY + 1.4f, 0f);
            if (planted && brain.BlockShove())
            {
                Debug.Log($"[Foreman] shove blocked (planted) t={Time.time:F2} hero={game.PlayerPosition.x:F1}");
                game.Shake(0.22f);
                Sfx(cfg.shoveBlockedSound, cfg.shoveBlockedVolume);
                game.Fx.Play("hit-spark", at, 1.3f, brain.Facing < 0, -1.3f);
                game.Fx.Play("dust-poof", new Vector3(game.PlayerPosition.x, floorY, 0f), 1f, brain.Facing > 0, -1.1f);
                return;
            }
            Debug.Log($"[Foreman] shove pushed t={Time.time:F2} hero={game.PlayerPosition.x:F1} dir={brain.Facing}");
            giant.Motor.Knockback(new Vector2(brain.Facing * cfg.shoveSpeed, cfg.shoveLift));
            game.Shake(0.12f);
            game.Fx.Play("dust-poof", at, 1.1f, brain.Facing > 0, -1.1f);
        }

        // ------------------------------------------------------------------ crucibles (jefes-mecanicas.md F6)
        /// <summary>The two basins sunk in F6's floor (world x of their edges, read from the room: Gameplay/ArenaFloor.cs)
        /// and the room's inner walls (<paramref name="roomMin"/>, <paramref name="roomMax"/>). They fill with molten slag
        /// while the fight lasts; a full one stays full until his charge runs into it (the brain's ForemanCrucibles).</summary>
        public void SetCrucibles(IList<(float x0, float x1)> basins, float roomMin, float roomMax)
        {
            crucibles.Clear(); crucibleLook.Clear();
            if (crucibleRoot != null) Destroy(crucibleRoot);
            if (basins == null || basins.Count == 0) return;
            var sorted = new List<(float x0, float x1)>(basins);
            sorted.Sort((a, b) => a.x0.CompareTo(b.x0));
            brain?.SetCrucibles(sorted, roomMin, roomMax);
            if (ZoneGame.QaArg("-nucleoCruciblesFull", "") == "1") brain?.Crucibles?.Tick(1000f, false); // captures: the bait from the first charge
            crucibleRoot = new GameObject("Crisoles");
            var lightSh = Shader.Find("Nucleo/Light");
            string[] col = EmitterLight.Def("molten").colors;
            if (col == null || col.Length < 3) col = new[] { "ffd08a", "f0963a", "7a3814" };
            foreach (var b in sorted)
            {
                crucibles.Add(b);
                float w = b.x1 - b.x0, cx = (b.x0 + b.x1) * 0.5f;
                var root = new GameObject("Crisol").transform; root.SetParent(crucibleRoot.transform, false);
                root.position = new Vector3(cx, floorY - BasinDepth, 0f);
                // the cold crust at the bottom: dark slag lumps the width of the basin
                int n = Mathf.Max(2, Mathf.RoundToInt(w / 1.4f));
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n - 0.5f;
                    Put(root, i % 2 == 0 ? "rock_smallA" : "rock_largeA", new Vector3(w / n * 1.25f, 0.32f + 0.08f * (i % 3), 1.6f),
                        new Vector3(u * w, 0f, 0.2f * (i % 2)), Quaternion.Euler(0f, 31f * i, 0f), cleanSlag, true);
                }
                var look = new CrucibleLook();
                if (lightSh != null)
                {
                    var lightBase = new Material(lightSh);
                    float half = w * 0.5f - 0.05f;
                    var at = new Vector3(cx, floorY - BasinDepth, -0.3f);
                    var mdef = EmitterLight.Def("molten");
                    var rhythm = EmitterLight.Rhythm(at, mdef);
                    // the slag below its surface, seen through the basin's mouth: the crust colour, a trapezoid from the
                    // basin's narrower floor up to the level (vertices moved every frame as it rises)
                    look.halfW = half;
                    var body = new[] { new Vector2(-half * BasinFloorK, 0f), new Vector2(half * BasinFloorK, 0f), new Vector2(half, 1f), new Vector2(-half, 1f) };
                    look.bodyMat = EmitterLight.Material(lightBase, col[2], mdef, true);
                    look.bodyMesh = EmitterLight.Flat(body, new Vector2(0f, 0.5f), rhythm);
                    look.bodyMesh.MarkDynamic();
                    look.bodyV = look.bodyMesh.vertices;
                    look.body = Shape(root, "Molten", look.bodyMesh, look.bodyMat, new Vector3(0f, 0f, -0.25f));
                    // its surface: the forge's molten lens (RoomView.Molten: crust round it, the surface, a hot streak in
                    // its heart), the basin's width at that level
                    look.skin = new GameObject("MoltenSurface").transform; look.skin.SetParent(root, false);
                    var lens = new Vector2[SurfaceLens.Length];
                    for (int i = 0; i < lens.Length; i++) lens[i] = new Vector2(SurfaceLens[i].x * half, SurfaceLens[i].y * SurfaceH);
                    var crust = Nucleo.VisualTest.ProcMesh.Dilate(lens, 0.07f);
                    look.skinMat = EmitterLight.Material(lightBase, col[0], mdef, true);
                    Shape(look.skin, "Crust", EmitterLight.Flat(crust, Vector2.zero, rhythm), EmitterLight.Material(lightBase, col[2], mdef, true), new Vector3(0f, 0f, 0.02f));
                    Shape(look.skin, "Surface", EmitterLight.Flat(lens, Vector2.zero, rhythm), EmitterLight.Material(lightBase, col[1], mdef, true), Vector3.zero);
                    var hot = new Vector2[lens.Length];
                    for (int i = 0; i < hot.Length; i++) hot[i] = new Vector2(lens[i].x * 0.55f + half * 0.1f, lens[i].y * 0.5f);
                    Shape(look.skin, "Hot", EmitterLight.Flat(hot, new Vector2(half * 0.1f, 0f), rhythm), look.skinMat, new Vector3(0f, 0f, -0.02f));
                    // its light: the surface's own outline grown in the "crucible" steps, behind it, so the basin's walls
                    // and the lip glow (no round halo)
                    var cdef = EmitterLight.Def("crucible");
                    look.glowMat = EmitterLight.Material(lightBase, "ff7a24", cdef);
                    look.glow = Shape(look.skin, "MoltenGlow", EmitterLight.Glow(lens, Vector2.zero, cdef, EmitterLight.Rhythm(at, cdef), 1.6f), look.glowMat, new Vector3(0f, 0f, 0.4f));
                    // and the heat shimmering up off it when it is near full
                    var hdef = EmitterLight.Def("heat");
                    look.heatMat = EmitterLight.Material(lightBase, "ff7a24", hdef);
                    look.heat = Shape(root, "MoltenHeat", EmitterLight.Shimmer(half * 0.8f, 2.4f, 4, 0.1f, EmitterLight.Rhythm(at, hdef), 1f, Mathf.RoundToInt(cx * 13f)), look.heatMat, new Vector3(0f, 1f, -0.1f));
                }
                crucibleLook.Add(look);
            }
            crucibleState = new CrucibleState[crucibles.Count];
            Show(0f);
            Debug.Log($"[Foreman] crucibles {string.Join(" ", crucibles.ConvertAll(c => $"{c.x0:F0}..{c.x1:F0}"))} room {roomMin:F0}..{roomMax:F0}");
        }

        static Transform Shape(Transform parent, string name, Mesh mesh, Material mat, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void Show(float dt)
        {
            for (int i = 0; i < crucibleLook.Count; i++) ShowCrucible(i, 0f, CrucibleState.Cold, dt);
        }

        // The look of crucible i at fill f: the slag rises (a quick drain when it empties), dull and crusted while it
        // fills, bright at the brim when full; its light and the shimmer grow with the level.
        void ShowCrucible(int i, float fill, CrucibleState st, float dt)
        {
            var l = crucibleLook[i];
            l.shown = fill < l.shown ? Mathf.MoveTowards(l.shown, fill, dt * 2.5f) : fill;
            float f = l.shown, lvl = 0.04f + (BasinDepth - 0.08f) * f;
            bool on = f > 0.01f;
            if (l.body == null) return;
            l.body.gameObject.SetActive(on); l.skin.gameObject.SetActive(on); l.glow.gameObject.SetActive(on); l.heat.gameObject.SetActive(f > 0.45f);
            // the body: from the basin's floor to the level, as wide as the dip at that height
            float wAt = l.halfW * Mathf.Lerp(BasinFloorK, 1f, lvl / BasinDepth);
            l.bodyV[1] = new Vector3(-l.halfW * BasinFloorK, 0f, 0f); l.bodyV[2] = new Vector3(l.halfW * BasinFloorK, 0f, 0f);
            l.bodyV[3] = new Vector3(wAt, lvl, 0f); l.bodyV[4] = new Vector3(-wAt, lvl, 0f); l.bodyV[0] = new Vector3(0f, lvl * 0.5f, 0f);
            l.bodyMesh.vertices = l.bodyV; l.bodyMesh.RecalculateBounds();
            l.body.localScale = Vector3.one;
            l.skin.localPosition = new Vector3(0f, lvl, -0.32f);
            l.skin.localScale = new Vector3(wAt / Mathf.Max(0.01f, l.halfW), 1f, 1f);
            l.heat.localPosition = new Vector3(0f, lvl + 0.05f, -0.1f);
            bool full = st == CrucibleState.Full;
            float pulse = full ? 0.85f + 0.15f * Mathf.Sin(life * 6f + i) : 1f;
            // filling: the slag dull and dark at first (crust colour mixed in), hot at the brim
            l.bodyMat.SetFloat("_Intensity", Mathf.Lerp(0.6f, 1f, f));
            l.skinMat.SetFloat("_Intensity", (full ? 1f : 0.4f + 0.5f * f) * pulse);
            l.glowMat.SetFloat("_Intensity", (full ? 0.9f : 0.1f + 0.4f * f * f) * pulse);
            l.heatMat.SetFloat("_Intensity", Mathf.Clamp01((f - 0.45f) / 0.55f) * (full ? 0.45f : 0.25f));
        }

        void TickCrucibles(float dt)
        {
            if (crucibles.Count == 0 || brain == null) return;
            bool live = engaged && defeatT < 0f && !corpse;
            var set = brain.Crucibles;
            crucibleHurtCd -= dt; crucibleFxT -= dt;
            var hero = HeroRect();
            float mid = (minX + maxX) * 0.5f;
            int f = Time.frameCount;
            for (int i = 0; i < crucibles.Count && i < set.Count; i++)
            {
                var (x0, x1) = crucibles[i];
                var st = live ? set.State(i) : CrucibleState.Cold;
                float fill = live ? set.Fill(i) : 0f;
                ShowCrucible(i, fill, st, dt);
                var at = new Vector3((x0 + x1) * 0.5f, floorY, 0f);
                if (st != crucibleState[i])
                {
                    if (st == CrucibleState.Filling) Nucleo.Audio.NucleoAudio.Current?.Play(cfg.crucibleWarnSound, at, cfg.crucibleWarnVolume);
                    if (st == CrucibleState.Full)
                    {
                        Nucleo.Audio.NucleoAudio.Current?.Play(cfg.crucibleBurnSound, at, cfg.crucibleBurnVolume);
                        game.Fx.Play("hit-spark", new Vector3(at.x, floorY + 0.1f, 0f), 1.2f, false, -1.3f);
                    }
                    Debug.Log($"[Foreman] crucible {i} {st} t={Time.time:F2}");
                    crucibleState[i] = st;
                }
                // bubbles: sparks popping off the surface, more and higher as it fills; at the brim, over the lip
                if (st != CrucibleState.Cold && crucibleFxT <= 0f)
                {
                    float lvl = floorY - BasinDepth + 0.04f + (BasinDepth - 0.08f) * fill;
                    game.Fx.Play("hit-spark", new Vector3(Mathf.Lerp(x0 + 0.5f, x1 - 0.5f, 0.5f + 0.5f * Mathf.Sin(life * 3.7f + i * 2f)), lvl + 0.1f, 0f), 0.45f + 0.45f * fill, Mathf.Sin(life * 11f) > 0f, -1.3f);
                }
                var burn = new Rect(x0, floorY - BasinDepth, x1 - x0, cfg.crucibleHeat);
                if (live && BossHazards.Active)
                {
                    float until = st == CrucibleState.Full ? 0f : set.UntilFull(i, brain.Phase2);
                    if (until < 5f) BossHazards.Report(f, 20 + i, burn, until, 99f);
                }
                if (st == CrucibleState.Full && crucibleHurtCd <= 0f && burn.Overlaps(hero))
                {
                    crucibleHurtCd = 0.5f;
                    float heroX = game.PlayerPosition.x;
                    // thrown out toward the middle of the forge
                    game.HurtPlayer(heroX < mid ? heroX - 1f : heroX + 1f, cfg.crucibleHearts);
                    game.Fx.Play("hit-spark", new Vector3(heroX, floorY, 0f), 1f, false, -1.3f);
                }
            }
            if (crucibleFxT <= 0f) crucibleFxT = 0.14f;
        }

        // His charge ran into full crucible i: the slag surges up and splashes over him (burning droplets thrown up and
        // out), the basin drains; he roars, smoking (the Burn state is the stun).
        void OnBurned(int i)
        {
            if (i < 0 || i >= crucibles.Count) return;
            var (x0, x1) = crucibles[i];
            Debug.Log($"[Foreman] burned in crucible {i} t={Time.time:F2} x={brain.X:F1} health={brain.Health:F1}");
            game.Shake(0.35f);
            Sfx(cfg.burnSound, cfg.burnVolume);
            Nucleo.Audio.NucleoAudio.Current?.PlayAfter(0.12f, cfg.burnRoarSound, transform.position, cfg.burnRoarVolume);
            anim.Play("Burn", false, true);
            var at = new Vector3(brain.X, floorY, 0f);
            // kept small so the moment reads (him in the slag), not the effects over him
            game.Fx.Play("heavy-landing", at, 0.8f, false, -1.1f);
            for (int k = 0; k < 2; k++)
                game.Fx.Play("hit-spark", at + new Vector3((k - 0.5f) * 1.2f, 0.5f, 0f), 0.8f, k % 2 == 0, -1.3f);
            // the splash: a few molten droplets thrown up around him and out over the lip
            for (int k = 0; k < 7; k++)
            {
                float u = (k + 0.5f) / 7f, sx = Mathf.Sin(k * 2.399f);
                var d = Put(null, k % 2 == 0 ? "Pebble_Round_2" : "Pebble_Round_1", Vector3.one * (0.09f + 0.06f * Mathf.Abs(sx)), Vector3.zero, Quaternion.identity, ember);
                d.position = new Vector3(Mathf.Lerp(Mathf.Max(x0, brain.X - 1.4f), Mathf.Min(x1, brain.X + 1.4f), u), floorY - 0.2f, -0.2f);
                d.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(sx * 4.5f - brain.Facing * 1.5f, 7f + 5f * Mathf.Abs(Mathf.Cos(k * 1.7f)), 0f), floorY - BasinDepth);
                live.Add(d.gameObject);
            }
        }

        // What the QA fight pilot reads (Gameplay/BossPilot.cs): where he takes a punch and what is about to hurt.
        void PilotReport(ForemanState st)
        {
            int f = Time.frameCount;
            BossHazards.Target(f, new Vector2(brain.X, floorY + 1.2f), cfg.bodyWidth * 0.5f, brain.IsRecovering && !crowd.Busy, !crowd.Busy, 0, minX, maxX, floorY, st.ToString(), brain.Phase2 ? 2 : 1);
            float left = brain.IsTelegraph ? Mathf.Max(0f, brain.TelegraphTime - brain.StateTime) : 0f;
            if (st is ForemanState.SlamTelegraph or ForemanState.SlamFall)
            {
                bool tel = st == ForemanState.SlamTelegraph;
                BossHazards.Report(f, 1, new Rect(brain.ImpactX - cfg.slamWidth * 0.5f, floorY, cfg.slamWidth, cfg.slamHeight),
                    tel ? left + cfg.slamFall * 0.55f : Mathf.Max(0f, cfg.slamFall * 0.55f - brain.StateTime), 0.2f);
                float wave = tel ? left + cfg.slamFall : Mathf.Max(0f, cfg.slamFall - brain.StateTime); // the two waves that will leave the impact
                foreach (int dir in new[] { -1, 1 })
                    BossHazards.Report(f, dir > 0 ? 3 : 2, new Rect(brain.ImpactX + dir * cfg.slamWidth * 0.5f - cfg.shockWidth * 0.5f, floorY, cfg.shockWidth, cfg.shockHeight),
                        wave, 0.1f, dir * cfg.shockSpeed, float.NaN, true);
            }
            if (st is ForemanState.ChargeTelegraph or ForemanState.Charge)
                BossHazards.Report(f, 4, ForemanRules.ChargeBox(cfg, brain.X, brain.Facing, floorY),
                    left, 0.1f, brain.Facing * cfg.chargeSpeed, brain.ChargeEndX + brain.Facing * (cfg.chargeHurtAhead + cfg.chargeHurtWidth * 0.5f));
        }

        // ------------------------------------------------------------------ the hanging crucible (roadmap 0r, option B)
        Func<float, float, float> surfaceBelow;
        GameObject hangRoot;
        Transform hangCup, hangMolten, hangStream, hangPuddle, hangShadow, hangClasp;
        Material hangMoltenMat, hangStreamMat, hangPuddleMat, hangClaspMat;
        float hangDripT, hangStreamT, hangHurtCd, outT;

        /// <summary>The room's floor finder (top of the first solid cell at or below (x, y)): where the slag lands. Builds
        /// the big crucible hanging over the floor, its chain tied to the walkway (roadmap 0r).</summary>
        public void SetRoom(Func<float, float, float> surface)
        {
            surfaceBelow = surface;
            if (hangRoot != null) Destroy(hangRoot);
            if (!cfg.hangEnabled || model == null) return;
            hangRoot = new GameObject("CrisolColgado");
            float r = cfg.hangRadius, h = cfg.hangHeight, top = cfg.hangBottom + h;
            float ceil = ceilingAbove != null ? ceilingAbove(cfg.hangX, top + 0.5f) : top + 6f;
            var iron = Basalt("100a0a", "221816", "3a2a24", "56402f", 0.35f);
            var links = Mat("120c0c", "261a18", "3e2c26", "5e463a");
            var lightSh = Shader.Find("Nucleo/Light");
            string[] col = EmitterLight.Def("molten").colors;
            if (col == null || col.Length < 3) col = new[] { "ffd08a", "f0963a", "7a3814" };
            var mdef = EmitterLight.Def("molten");
            var lightBase = lightSh != null ? new Material(lightSh) : null;
            // the trunnions at two thirds of its height: it hangs from them and tips over them
            var pivot = new GameObject("Trunnion").transform; pivot.SetParent(hangRoot.transform, false);
            pivot.position = new Vector3(cfg.hangX, cfg.hangBottom + h * 0.62f, 0.4f);
            hangCup = new GameObject("Cup").transform; hangCup.SetParent(pivot, false);
            var cup = new GameObject("Body"); cup.transform.SetParent(hangCup, false);
            cup.transform.localPosition = new Vector3(0f, -h * 0.62f, 0f);
            cup.AddComponent<MeshFilter>().sharedMesh = HumanKit.Loft(9, 10f,
                new Vector4(0f, r * 0.55f, r * 0.55f, 0f), new Vector4(h * 0.15f, r * 0.8f, r * 0.8f, 0f),
                new Vector4(h * 0.85f, r * 1f, r * 1f, 0f), new Vector4(h, r * 1.1f, r * 1.1f, 0f), new Vector4(h * 1.04f, r * 1.02f, r * 1.02f, 0f));
            cup.AddComponent<MeshRenderer>().sharedMaterial = iron;
            // the molten slag at its lip (the forge's molten lens, as the basins)
            if (lightBase != null)
            {
                var lens = new Vector2[SurfaceLens.Length];
                for (int i = 0; i < lens.Length; i++) lens[i] = new Vector2(SurfaceLens[i].x * r, SurfaceLens[i].y * SurfaceH);
                var at = new Vector3(cfg.hangX, top, 0f);
                var rh = EmitterLight.Rhythm(at, mdef);
                hangMolten = new GameObject("Molten").transform; hangMolten.SetParent(hangCup, false);
                hangMolten.localPosition = new Vector3(0f, h * 0.4f, -0.2f);
                hangMoltenMat = EmitterLight.Material(lightBase, col[1], mdef, true);
                Shape(hangMolten, "Crust", EmitterLight.Flat(Nucleo.VisualTest.ProcMesh.Dilate(lens, 0.07f), Vector2.zero, rh), EmitterLight.Material(lightBase, col[2], mdef, true), new Vector3(0f, 0f, 0.02f));
                Shape(hangMolten, "Surface", EmitterLight.Flat(lens, Vector2.zero, rh), hangMoltenMat, Vector3.zero);
                // the pour: a molten tongue from its lip to the floor (shown while it pours)
                hangStream = new GameObject("Pour").transform; hangStream.SetParent(hangRoot.transform, false);
                float sx = cfg.hangX + r * 0.6f, sy = top - 0.3f;
                var tongue = new[] { new Vector2(-0.35f, 0f), new Vector2(0.4f, 0f), new Vector2(cfg.hangHalf * 0.55f, -(sy - floorY)), new Vector2(-cfg.hangHalf * 0.75f, -(sy - floorY)) };
                hangStreamMat = EmitterLight.Material(lightBase, col[0], mdef, true);
                Shape(hangStream, "Tongue", EmitterLight.Flat(tongue, new Vector2(0f, -(sy - floorY) * 0.5f), rh), hangStreamMat, Vector3.zero);
                hangStream.position = new Vector3(sx - r * 0.6f, sy, -0.5f);
                hangStream.gameObject.SetActive(false);
                // the burning puddle it leaves when it misses him
                var pl = new Vector2[SurfaceLens.Length];
                for (int i = 0; i < pl.Length; i++) pl[i] = new Vector2(SurfaceLens[i].x * cfg.hangHalf, SurfaceLens[i].y * 0.5f + 0.12f);
                hangPuddle = new GameObject("Puddle").transform; hangPuddle.SetParent(hangRoot.transform, false);
                hangPuddle.position = new Vector3(cfg.hangX, floorY + 0.06f, -0.6f);
                hangPuddleMat = EmitterLight.Material(lightBase, col[0], mdef, true);
                Shape(hangPuddle, "Crust", EmitterLight.Flat(Nucleo.VisualTest.ProcMesh.Dilate(pl, 0.08f), Vector2.zero, rh), EmitterLight.Material(lightBase, col[2], mdef, true), new Vector3(0f, 0f, 0.02f));
                Shape(hangPuddle, "Surface", EmitterLight.Flat(pl, Vector2.zero, rh), hangPuddleMat, Vector3.zero);
                hangPuddle.gameObject.SetActive(false);
            }
            // its shadow on the floor: where the slag will fall (a dark ragged lens, not a halo)
            var sh = new Vector2[SurfaceLens.Length];
            for (int i = 0; i < sh.Length; i++) sh[i] = new Vector2(SurfaceLens[i].x * cfg.hangHalf, SurfaceLens[i].y * 0.34f);
            hangShadow = Shape(hangRoot.transform, "DropShadow", EmitterLight.Flat(sh, Vector2.zero, Vector2.zero), Mat("0a0606", "120c0c", "120c0c", "1a1210"), Vector3.zero);
            hangShadow.position = new Vector3(cfg.hangX, floorY + 0.05f, -0.55f);
            // the chains: from the vault to a yoke, the yoke to both trunnions; the tie from its lip down to the clasp on
            // the walkway's end (the one to punch)
            float yokeY = top + 1.1f;
            Chain(new Vector3(cfg.hangX, ceil, 0.4f), new Vector3(cfg.hangX, yokeY, 0.4f), links, 1);
            var yoke = Put(hangRoot.transform, "rock_smallA", new Vector3(r * 2.5f, 0.22f, 0.3f), new Vector3(cfg.hangX, yokeY, 0.4f), Quaternion.identity, iron);
            foreach (int sd in new[] { -1, 1 })
                Chain(new Vector3(cfg.hangX + sd * r * 1.15f, yokeY, 0.4f), new Vector3(cfg.hangX + sd * r * 1.15f, pivot.position.y, 0.4f), links, 2 + sd);
            var clasp = new Vector3(cfg.hangChainX, cfg.hangChainY, 0f);
            Chain(new Vector3(cfg.hangX - r * 1.05f, top - 0.1f, 0.1f), clasp, links, 7);
            hangClaspMat = Mat("3a1408", "c84a14", "ff8a2a", "ffd08a");
            hangClasp = Put(hangRoot.transform, "Rock_Medium_2", new Vector3(0.5f, 0.6f, 0.4f), clasp, Quaternion.Euler(0f, 20f, 0f), hangClaspMat);
            // what the golem's punch finds
            var hit = new GameObject("HangChain");
            hit.transform.SetParent(hangRoot.transform, false);
            hit.transform.position = new Vector3(cfg.hangChainX, cfg.hangChainY, 0f);
            var box = hit.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(cfg.hangChainW, cfg.hangChainH, 3f);
            hit.AddComponent<ForemanChain>().boss = this;
            Debug.Log($"[Foreman] hanging crucible x={cfg.hangX:F1} pour {cfg.hangX - cfg.hangHalf:F1}..{cfg.hangX + cfg.hangHalf:F1} chain ({cfg.hangChainX:F1},{cfg.hangChainY:F1}) ceiling={ceil:F1}");
        }

        // A hanging chain of dark iron links from a to b (each link a quarter turn from the last).
        void Chain(Vector3 a, Vector3 b, Material mat, int seed)
        {
            float len = Vector3.Distance(a, b), step = 0.3f;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / step));
            var dir = (b - a).normalized;
            var rot = Quaternion.FromToRotation(Vector3.up, dir);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Link");
                go.transform.SetParent(hangRoot.transform, false);
                go.transform.position = Vector3.Lerp(a, b, (i + 0.5f) / n);
                go.transform.rotation = rot * Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(9100 + seed * 31 + i % 3, new Vector3(0.2f, 0.36f, 0.08f));
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        /// <summary>The golem's punch found the hanging crucible's chain: it tips if it is full (true: the punch landed).</summary>
        public bool ChainPunched()
        {
            if (!engaged || Defeated || brain == null || hangRoot == null) return false;
            var at = new Vector3(cfg.hangChainX, cfg.hangChainY, 0f);
            if (!brain.Hanging.Tip())
            {
                game.Fx.Play("hit-spark", at, 0.6f, false, -1.3f);
                return false;
            }
            Debug.Log($"[Foreman] hanging crucible tipped t={Time.time:F2} foreman x={brain.X:F1} under={brain.Hanging.Under(brain.X - cfg.bodyWidth * 0.5f, brain.X + cfg.bodyWidth * 0.5f)}");
            Nucleo.Audio.NucleoAudio.Current?.Play(cfg.hangChainSound, at, cfg.hangChainVolume);
            Nucleo.Audio.NucleoAudio.Current?.PlayAfter(0.08f, cfg.hangTipSound, new Vector3(cfg.hangX, cfg.hangBottom, 0f), cfg.hangTipVolume);
            game.Fx.Play("hit-spark", at, 1.2f, false, -1.3f);
            game.Shake(0.1f);
            return true;
        }

        void TickHanging(float dt)
        {
            if (hangRoot == null || brain == null) return;
            var hg = brain.Hanging;
            bool live = engaged && defeatT < 0f && !corpse;
            float fill = live ? hg.Fill : 1f;
            // it tips over its trunnions toward the pour, then swings back slowly as it refills
            float angle = 0f;
            if (hg.State == HangState.Tipping) { float k = Mathf.Clamp01(hg.TipTime / Mathf.Max(0.01f, cfg.hangTip)); angle = -95f * k * k * (3f - 2f * k); }
            else if (hg.State == HangState.Refilling) angle = -95f * (1f - Mathf.Clamp01(fill / 0.15f));
            hangCup.localRotation = Quaternion.Euler(0f, 0f, angle);
            float lvl = Mathf.Clamp01((fill - 0.2f) / 0.8f);
            if (hangMolten != null)
            {
                hangMolten.gameObject.SetActive(lvl > 0.02f && hg.State != HangState.Tipping);
                hangMolten.localScale = new Vector3(Mathf.Lerp(0.7f, 1f, lvl), 1f, 1f);
                hangMoltenMat.SetFloat("_Intensity", (0.5f + 0.5f * lvl) * (0.85f + 0.15f * Mathf.Sin(life * 6f)));
            }
            // the clasp glows hot while it can be tipped (punch here), dull while it refills
            bool ready = live && hg.State == HangState.Full;
            hangClaspMat.SetColor("_Emission", NucleoPalette.Hex("ff7a24") * (ready ? 0.7f + 0.4f * Mathf.Sin(life * 5f) : 0.08f));
            // the warning: its shadow on the floor darkens and the slag drips onto it while full, a stream when it pours
            hangShadow.gameObject.SetActive(fill > 0.5f || hg.State == HangState.Tipping);
            hangStreamT -= dt;
            if (hangStream != null) hangStream.gameObject.SetActive(hangStreamT > 0f || (hg.State == HangState.Tipping && hg.TipTime > cfg.hangTip * 0.6f));
            hangDripT -= dt;
            if (live && (ready || hg.State == HangState.Tipping) && hangDripT <= 0f)
            {
                hangDripT = hg.State == HangState.Tipping ? 0.06f : 0.5f;
                float dx = cfg.hangX + Mathf.Sin(life * 7.3f) * cfg.hangHalf * 0.6f;
                var d = Put(null, "Pebble_Round_1", Vector3.one * 0.14f, Vector3.zero, Quaternion.identity, ember);
                d.position = new Vector3(dx, cfg.hangBottom, -0.3f);
                d.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(0f, -3f, 0f), floorY);
                live2.Add(d.gameObject);
            }
            live2.RemoveAll(g => g == null);
            // the puddle burns the golem's feet
            bool puddle = live && hg.PuddleLeft > 0f;
            if (hangPuddle != null)
            {
                hangPuddle.gameObject.SetActive(puddle);
                if (puddle)
                {
                    hangPuddleMat.SetFloat("_Intensity", Mathf.Clamp01(hg.PuddleLeft) * (0.85f + 0.15f * Mathf.Sin(life * 9f)));
                    if (hangDripT <= 0f) // it bubbles: sparks popping off it the whole time it burns
                    {
                        hangDripT = 0.12f;
                        game.Fx.Play("hit-spark", new Vector3(cfg.hangX + Mathf.Sin(life * 5.1f) * cfg.hangHalf * 0.8f, floorY + 0.35f, 0f), 0.7f, Mathf.Sin(life * 13f) > 0f, -1.3f);
                    }
                }
            }
            hangHurtCd -= dt;
            var rect = new Rect(hg.X0, floorY - 0.1f, hg.X1 - hg.X0, 0.7f);
            if (puddle && BossHazards.Active) BossHazards.Report(Time.frameCount, 30, rect, 0f, 99f);
            if (live && hg.State == HangState.Tipping && BossHazards.Active)
                BossHazards.Report(Time.frameCount, 31, new Rect(hg.X0, floorY, hg.X1 - hg.X0, 3f), Mathf.Max(0f, cfg.hangTip - hg.TipTime), 0.3f);
            if (puddle && hangHurtCd <= 0f && rect.Overlaps(HeroRect()))
            {
                hangHurtCd = 0.5f;
                float hx = game.PlayerPosition.x;
                game.HurtPlayer(hx < cfg.hangX ? hx + 1f : hx - 1f, cfg.hangPuddleHearts);
            }
        }
        readonly List<GameObject> live2 = new();

        // The hanging crucible's slag reached the floor: on him he burns where he stands (the basin's burn: the splash, his
        // roar, the stun, ×2 punches); otherwise it splashes and lies burning on the floor.
        void OnHangPoured(bool onHim)
        {
            hangStreamT = 0.35f;
            var at = new Vector3(cfg.hangX, floorY, 0f);
            Nucleo.Audio.NucleoAudio.Current?.Play(cfg.hangPourSound, at, cfg.hangPourVolume);
            game.Shake(onHim ? 0.35f : 0.2f);
            game.Fx.Play("heavy-landing", at, 1f, false, -1.1f);
            for (int k = 0; k < 3; k++) game.Fx.Play("hit-spark", at + new Vector3((k - 1) * cfg.hangHalf * 0.6f, 0.3f, 0f), 0.9f, k % 2 == 0, -1.3f);
            Debug.Log($"[Foreman] hanging crucible poured onHim={onHim} x={brain.X:F1} t={Time.time:F2} health={brain.Health:F1}");
            if (!onHim) return;
            Sfx(cfg.burnSound, cfg.burnVolume);
            Nucleo.Audio.NucleoAudio.Current?.PlayAfter(0.12f, cfg.burnRoarSound, transform.position, cfg.burnRoarVolume);
            anim.Play("Burn", false, true);
            for (int k = 0; k < 7; k++)
            {
                float u = (k + 0.5f) / 7f, sx = Mathf.Sin(k * 2.399f);
                var d = Put(null, k % 2 == 0 ? "Pebble_Round_2" : "Pebble_Round_1", Vector3.one * (0.09f + 0.06f * Mathf.Abs(sx)), Vector3.zero, Quaternion.identity, ember);
                d.position = new Vector3(Mathf.Lerp(brain.X - 1.4f, brain.X + 1.4f, u), floorY + cfg.height * 0.9f, -0.2f);
                d.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(sx * 4.5f, 3f + 3f * Mathf.Abs(Mathf.Cos(k * 1.7f)), 0f), floorY);
                live.Add(d.gameObject);
            }
        }

        // ------------------------------------------------------------------ slam: impact and shockwaves
        void OnSlammed(float x)
        {
            Debug.Log($"[Foreman] slam impact x={x:F1} t={Time.time:F2}");
            game.Shake(0.25f);
            Sfx(cfg.slamSound, cfg.slamVolume);
            Nucleo.Audio.NucleoAudio.Current?.PlayAfter(cfg.shockSoundDelay, cfg.shockSound, transform.position, cfg.shockVolume);
            game.Fx.Play("heavy-landing", new Vector3(x, floorY, 0f), 1.6f, false, -1.1f);
            game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1.2f, false, -1.1f);
            float half = cfg.slamWidth * 0.5f;
            foreach (int dir in new[] { -1, 1 })
            {
                var go = new GameObject("SlagWave");
                go.transform.position = new Vector3(x + dir * half, floorY, 0f);
                // a crest of molten slag running low along the floor
                Put(go.transform, "rock_tallC", new Vector3(cfg.shockWidth * 0.7f, cfg.shockHeight * 1.1f, 0.6f), new Vector3(dir * 0.15f, 0f, 0f), Quaternion.Euler(0f, 0f, -dir * 28f), ember, true);
                Put(go.transform, "rock_smallA", new Vector3(cfg.shockWidth, cfg.shockHeight * 0.6f, 0.9f), new Vector3(-dir * 0.2f, 0f, 0.1f), Quaternion.Euler(0f, 40f, 0f), slag, true);
                Put(go.transform, "Pebble_Round_2", new Vector3(0.4f, 0.25f, 0.4f), new Vector3(dir * 0.45f, 0f, -0.1f), Quaternion.identity, ember, true);
                go.AddComponent<ForemanWave>().Init(game, dir, cfg.shockSpeed, cfg.shockRange, cfg.shockWidth, cfg.shockHeight, cfg.damage, floorY, minX + 0.4f, maxX - 0.4f);
                live.Add(go);
            }
        }

        // ------------------------------------------------------------------ phase 2: slag from the ceiling
        void OnSlagMarked(float[] xs)
        {
            Debug.Log($"[Foreman] slag marked {string.Join(",", Array.ConvertAll(xs, v => v.ToString("F1")))} t={Time.time:F2}");
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i];
                // roadmap 0r: the lump lands on what is under it at the golem's height (the walkway, a basin, the floor)
                float land = surfaceBelow != null ? surfaceBelow(x, Mathf.Max(floorY + 0.5f, game.PlayerPosition.y + 0.5f)) : floorY;
                float ceil = ceilingAbove != null ? ceilingAbove(x, land + 1f) : land + 12f;
                var go = new GameObject("SlagDrop");
                go.transform.position = new Vector3(x, land, 0f);
                // the mark: glowing slag drips on the floor where it will land
                var mark = new GameObject("Mark").transform; mark.SetParent(go.transform, false);
                for (int j = 0; j < 5; j++) // a splash of molten drips the width of the lump
                    Put(mark, j % 2 == 0 ? "Pebble_Round_2" : "Pebble_Round_1", new Vector3(0.5f - 0.06f * j, 0.16f, 0.42f), new Vector3((j - 2) * cfg.slagWidth * 0.22f, 0f, -0.15f + 0.08f * j), Quaternion.Euler(0f, 47f * j, 0f), ember, true);
                var lump = Put(go.transform, "rock_largeA", new Vector3(cfg.slagWidth, cfg.slagWidth * 0.9f, cfg.slagWidth), Vector3.zero, Quaternion.Euler(0f, 37f * i, 180f), slag);
                var drop = go.AddComponent<ForemanSlag>();
                drop.landSound = cfg.slagLandSound; drop.landVolume = cfg.slagLandVolume;
                drop.Init(game, lump, mark, cfg.slagWarn + i * cfg.slagStagger, ceil - 0.2f, land, cfg.slagFallSpeed, cfg.slagWidth, cfg.damage);
                live.Add(go);
            }
            Sfx(cfg.slagWarnSound, cfg.slagWarnVolume);
        }

        // ------------------------------------------------------------------ defeat
        void UpdateDefeat(float dt)
        {
            float t0 = defeatT; defeatT += dt;
            Glow(0f);
            const float fallAt = 0.35f;
            if (t0 < fallAt && defeatT >= fallAt) { anim.Play("Death", false, true); anim.Speed = 0.7f; }
            anim.Tick(dt);
            lean = Mathf.MoveTowards(lean, 0f, dt * 60f);
            float tremble = defeatT < fallAt ? Mathf.Sin(defeatT * 90f) * 0.06f : 0f;
            transform.position = new Vector3(brain.X + tremble, feetY, Z);
            pose.localRotation = Quaternion.identity;
            PlacePins();
            // he cools: the ember cracks fade to dark fissures over ~1.6 s
            float cool = Mathf.Clamp01((defeatT - 0.2f) / 1.6f);
            Cool(cool);
            foreach (var m in new[] { basalt, head, arms, legs, slag }) m.SetFloat("_CrackGlow", Mathf.Lerp(0.9f, 0.55f, cool));
            // and cracks: bursts along the body, the crystals fly off
            if (t0 < 0.3f && defeatT >= 0.3f)
            {
                foreach (var b in burstOnDefeat)
                {
                    if (b == null) continue;
                    b.SetParent(null, true);
                    float sx = Mathf.Sin(b.position.x * 7f);
                    b.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(sx * 3f, 5f + Mathf.Abs(sx) * 3f, 0f), floorY);
                    live.Add(b.gameObject);
                }
                game.Fx.Burst(Stage.deathMaterial, new Vector3(transform.position.x, transform.position.y + cfg.height * 0.8f, -1.2f), 1.4f, floorY); // slag and embers, not a ring (audit row 6)
                Sfx("crystal_fall", 0.8f);
            }
            foreach (float at in new[] { 0.7f, 1.1f, 1.5f })
                if (t0 < at && defeatT >= at)
                {
                    float h = cfg.height * (at == 0.7f ? 0.55f : at == 1.1f ? 0.3f : 0.15f);
                    game.Fx.Play("wall-break", transform.position + new Vector3(-brain.Facing * (at - 1f), h, 0f), 1f, at > 1f, -1.2f);
                    game.Shake(0.12f); Sfx("land_heavy", 0.5f);
                }
            // the forge light dims from ember to a warm glow
            lightK = Mathf.Clamp01(defeatT / Mathf.Max(0.1f, cfg.coolFade));
            ZoneLight.SetOverride(coolLight, lightK * lightK * (3f - 2f * lightK));
            if (t0 < cfg.defeatPurifyDelay && defeatT >= cfg.defeatPurifyDelay)
            {
                Purify();
                game.OnBossDefeated();
            }
        }
    }

    /// <summary>The chain of F6's hanging crucible (roadmap 0r): a punch on it tips the crucible.</summary>
    public sealed class ForemanChain : MonoBehaviour, IPunchable
    {
        /// <summary>The Foreman whose crucible it holds.</summary>
        public ForemanBoss boss;

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing) => boss != null && boss.ChainPunched();
    }

    /// <summary>A slag shockwave from the Foreman's slam: runs low along the floor and hurts once on touching the hero
    /// (jump it); gone at the end of its run or at the walls.</summary>
    public sealed class ForemanWave : MonoBehaviour
    {
        ZoneGame game; int dir, damage; float speed, range, w, h, floor, lo, hi, run, fxT; bool hit;

        /// <summary>Starts the wave.</summary>
        public void Init(ZoneGame zg, int direction, float v, float maxRun, float width, float height, int hearts, float floorY, float minX, float maxX)
        { game = zg; dir = direction; speed = v; range = maxRun; w = width; h = height; damage = hearts; floor = floorY; lo = minX; hi = maxX; }

        void Update()
        {
            float dt = Time.deltaTime, step = speed * dt;
            run += step;
            var p = transform.position; p.x += dir * step; transform.position = p;
            transform.localScale = Vector3.one * (1f - 0.35f * Mathf.Clamp01(run / Mathf.Max(0.1f, range))); // it wanes as it runs
            fxT -= dt;
            if (fxT <= 0f) { fxT = 0.16f; game.Fx.Play("dust-poof", new Vector3(p.x - dir * 0.3f, floor, 0f), 0.55f, dir < 0, -1.1f); }
            BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(p.x - w * 0.5f, floor, w, h), 0f, 0.1f, dir * speed, float.NaN, true);
            if (!hit && ForemanRules.Touches(p.x, floor, w * transform.localScale.x, h, Hero())) { hit = true; game.HurtPlayer(p.x - dir, damage); }
            if (run >= range || p.x <= lo || p.x >= hi) Destroy(gameObject);
        }

        Rect Hero() { var b = game.PlayerBounds; return new Rect(b.min.x, b.min.y, b.size.x, b.size.y); }
    }

    /// <summary>A lump of slag shaken loose by the slam (phase 2): its mark glows and dust falls for the warning, then it
    /// drops from the ceiling, hurts once on touching the hero and shatters on the floor.</summary>
    public sealed class ForemanSlag : MonoBehaviour
    {
        ZoneGame game; Transform lump, mark; float wait, top, floor, speed, w, t, fxT, landedT = -1f, y; int damage; bool hit;

        /// <summary>Sound of the lump landing and its volume (<see cref="ForemanConfig.slagLandSound"/>).</summary>
        public string landSound = "escoria_land";
        /// <summary>Volume of <see cref="landSound"/>.</summary>
        public float landVolume = 0.6f;

        /// <summary>Hangs the lump at <paramref name="ceiling"/>; it falls after <paramref name="warn"/> s.</summary>
        public void Init(ZoneGame zg, Transform lumpT, Transform markT, float warn, float ceiling, float floorY, float fallSpeed, float width, int hearts)
        {
            game = zg; lump = lumpT; mark = markT; wait = warn; top = ceiling; floor = floorY; speed = fallSpeed; w = width; damage = hearts;
            y = top - width * 0.5f;
            lump.localPosition = new Vector3(0f, y - floor, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            var p = transform.position;
            if (landedT >= 0f)
            {
                landedT += dt;
                lump.localScale = Vector3.one * Mathf.Max(0.01f, 1f - landedT / 0.5f);
                if (landedT >= 0.5f) Destroy(gameObject);
                return;
            }
            BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(p.x - w * 0.5f, floor, w, 3f), Mathf.Max(0f, wait - t) + Mathf.Max(0f, (y - floor - 2.6f) / speed), 0.3f);
            if (t < wait)
            {
                // the warning: the mark pulses, dust trickles down from the spot in the ceiling, the lump trembles
                float k = t / Mathf.Max(0.01f, wait);
                mark.localScale = Vector3.one * (0.6f + 0.6f * k + 0.15f * Mathf.Sin(t * 30f));
                lump.localPosition = new Vector3(Mathf.Sin(t * 60f) * 0.05f * k, y - floor, 0f);
                fxT -= dt;
                if (fxT <= 0f)
                {
                    fxT = Mathf.Lerp(0.3f, 0.12f, k);
                    game.Fx.Play("dust-poof", new Vector3(p.x + Mathf.Sin(t * 13f) * 0.3f, Mathf.Min(top - 0.6f, floor + 7f), 0f), 0.7f, false, -1.1f);
                    game.Fx.Play("hit-spark", new Vector3(p.x + Mathf.Sin(t * 29f) * 0.5f, floor + 0.15f, 0f), 0.6f, t % 0.4f < 0.2f, -1.3f);
                }
                return;
            }
            y -= speed * dt;
            float bottom = y - w * 0.45f;
            if (bottom <= floor) { y = floor + w * 0.45f; Land(p.x); }
            lump.localPosition = new Vector3(0f, y - floor, 0f);
            if (!hit && ForemanRules.Touches(p.x, Mathf.Max(floor, bottom), w * 0.85f, w * 0.9f, Hero())) { hit = true; game.HurtPlayer(p.x, damage); }
        }

        void Land(float x)
        {
            landedT = 0f;
            if (mark != null) mark.gameObject.SetActive(false);
            game.Fx.Play("heavy-landing", new Vector3(x, floor, 0f), 1f, false, -1.1f);
            game.Fx.Play("hit-spark", new Vector3(x, floor + 0.4f, 0f), 1f, false, -1.3f);
            if (!string.IsNullOrEmpty(landSound)) Nucleo.Audio.NucleoAudio.Current?.Play(landSound, new Vector3(x, floor, 0f), landVolume);
            game.Shake(0.06f);
        }

        Rect Hero() { var b = game.PlayerBounds; return new Rect(b.min.x, b.min.y, b.size.x, b.size.y); }
    }

    /// <summary>A crystal or slag piece knocked off the defeated Foreman: flies, spins, lands and is gone.</summary>
    public sealed class ForemanDebris : MonoBehaviour
    {
        Vector3 v, spin; float floor, life = 2.2f;

        /// <summary>Throws the piece.</summary>
        public void Init(Vector3 velocity, float floorY)
        {
            v = velocity; floor = floorY;
            spin = new Vector3(Mathf.Sin(velocity.x * 13f), Mathf.Cos(velocity.y * 7f), Mathf.Sin(velocity.y * 3f)) * 400f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt; v.y -= 20f * dt;
            transform.position += v * dt;
            transform.Rotate(spin * dt, Space.World);
            if (transform.position.y < floor + 0.1f && v.y < 0f)
            {
                ZoneGame.Current?.Fx.Play("dust-poof", new Vector3(transform.position.x, floor, 0f), 0.6f, false, -1.1f);
                Destroy(gameObject);
                return;
            }
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
