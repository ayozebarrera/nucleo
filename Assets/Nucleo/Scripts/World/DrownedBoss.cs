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
    /// El Ahogado, boss of Aguas muertas (M3, gives LANZAR): something that drowned long ago in the giant's flooded halls
    /// and was taken by the corruption; it lives in the drowned pit under the arena's grate. Model: Quaternius "Frog"
    /// (CC0, Assets/Art/CREDITS.md) baked to vertex frames (Assets/Art/Models/Creatures/ahogado.bytes), bloated and
    /// recoloured waterlogged grey-green with pale glowing eyes, corrupt violet crystals breaking out of its back and
    /// weed hanging off its arms; its sweep is Quaternius "Tentacle" (CC0, tentaculo.bytes) whipping up through the grate.
    /// Mind and numbers: <see cref="DrownedBrain"/>, Assets/Nucleo/Data/ahogado.json (docs/enemigos.md, "El Ahogado").
    /// <para>Rise: it sinks through the grate; bubbles and splashes boil up where it will come up, under the hero
    /// (telegraph) → it bursts up, arms high (move away); then it hangs over the grate, head down, gasping (punish).
    /// Sweep: it slaps the grate; bubbles and a tentacle tip at the far wall (telegraph) → tentacles whip up in a row from
    /// the wall back to it (jump the front); it stays bent over (punish). Spit: its throat swells with pale green light
    /// (telegraph) → globs of drowned water arc onto the hero; each leaves a puddle that slows the run, never hurts.
    /// Phase 2: telegraphs and gaps shorter, three globs, every rise throws two puddles. Defeat: it sinks back through the
    /// grate, the crystals burst, the drowned green light clears to calm water.</para>
    /// </summary>
    public sealed class DrownedBoss : MonoBehaviour, IPunchable, IZoneBoss
    {
        /// <summary>Depth of the body behind the hero's plane (as the golem guardian).</summary>
        const float Z = 0.3f;
        /// <summary>Yaw of its front (model +z) toward the way it faces, turned three-quarters to the camera.</summary>
        const float FacingYaw = 140f;

        ZoneGame game;
        DrownedConfig cfg;
        DrownedBrain brain;
        BakedModel model, tentacleModel;
        BakedPlayer anim;
        Transform pose, yaw, modelT, throat;
        BoxCollider col;
        IReadOnlyDictionary<string, TextAsset> models;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();
        readonly List<(Transform t, int v, int from, Quaternion twist)> pins = new();
        readonly List<Transform> burstOnDefeat = new();
        readonly List<GameObject> live = new();
        readonly List<Transform> puddleViews = new();
        readonly List<Material> mats = new();
        Material skin, belly, head, eyes, pupils, crystal, weed, water, glob, tentacle, clean, cleanBelly;
        float modelScale, floorY, minX, maxX, pitMin, pitMax, life, flash, defeatT = -1f, killAt = -1f, lean, yawDeg, fxT, sink, hurtCd;
        int punchFrame = -1, mouthV = -1;
        bool punchResult, engaged, hitThisAttack, corpse;
        DrownedState lastState = DrownedState.Dormant;
        ZoneLightDef calmLight;
        Transform tellTip;
        BakedPlayer tellAnim;
        // M3's flood (design/combate/jefes-mecanicas.md "M3"): the room's raised water, her height off the floor while
        // she swims or floats (m), the pours from the walls, the last tide phase seen and the rumble's beat
        RoomView floodRoom;
        float lift, rumbleT, pourT;
        TidePhase lastTide = TidePhase.Low;
        readonly List<(Transform t, Mesh m, float x, float top, int seed)> pours = new();
        Material pourMat;

        /// <inheritdoc/>
        public float Health => brain != null ? brain.Health : 100f;
        /// <inheritdoc/>
        public bool Defeated => corpse || (brain != null && brain.State == DrownedState.Defeated);
        /// <inheritdoc/>
        public BossStageDef Stage => cfg?.stage ?? new BossStageDef();
        /// <inheritdoc/>
        public float IntroRoar { get; set; } = -1f;
        /// <inheritdoc/>
        public Vector3 Focus => transform.position + Vector3.up * ((cfg?.height ?? 3.6f) * 0.6f);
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

        /// <summary>Builds it crouched on the grate, feet at <paramref name="feet"/>, facing left. The arena runs from
        /// <paramref name="arenaMin"/> to <paramref name="arenaMax"/> (inner wall faces), the drowned pit under the grate
        /// from <paramref name="pitLo"/> to <paramref name="pitHi"/>.</summary>
        public void Build(ZoneGame g, DrownedConfig config, TextAsset baked, TextAsset tentacleBaked, IReadOnlyDictionary<string, TextAsset> modelSet,
            Vector2 feet, float arenaMin, float arenaMax, float pitLo, float pitHi, ZoneLightDef baseLight)
        {
            game = g; cfg = config ?? new DrownedConfig(); models = modelSet;
            floorY = feet.y; minX = arenaMin; maxX = arenaMax; pitMin = pitLo; pitMax = pitHi;
            brain = new DrownedBrain(cfg, arenaMin, arenaMax, pitLo, pitHi, feet.x);
            crowd = new CrowdGuardDriver(g, cfg.crowd, cfg.bodyWidth * 0.5f, "Drowned");
            crowd.Guard.Forced = ZoneGame.QaArg("-nucleoBossAttack", "") == "crowd";
            brain.Risen += OnRisen;
            brain.SweepStarted += OnSweep;
            brain.Spat += OnSpat;
            brain.PuddleMade += x => Splash(x, 0.9f);
            brain.PhaseShifted += OnOverflow;
            brain.Recomposed += () =>
            {
                // the window is spent: it shakes the blow off and wades again (Story: jefes-ritmo)
                Debug.Log($"[Drowned] recomposed t={Time.time:F2}");
                Splash(brain.X, 0.9f);
            };
            if (Enum.TryParse(ZoneGame.QaArg("-nucleoBossAttack", ""), true, out DrownedAttack fa)) brain.Forced = fa;
            // phase 2 floods the arena only for a golem that swims (AGUA is owned before M3 in a real game; a QA run
            // without it keeps the dry fight)
            brain.FloodAllowed = g.State != null && g.State.Has("AGUA") && g.Room != null;
            if (brain.FloodAllowed) { floodRoom = g.Room; floodRoom.SetFlood(arenaMin, arenaMax, floorY); }
            brain.TideChanged += OnTide;
            float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            if (killAt <= 0f) killAt = -1f;
            calmLight = CalmLight(baseLight);
            transform.position = new Vector3(brain.X, floorY, Z);

            // Palette: waterlogged grey-green flesh (Biomes/aguas.json "boulder"/"stalactite"), a paler bloated belly,
            // pale drowned-green glowing eyes, corruption violet crystals (the same as every corrupted creature).
            skin = Mat("1e2a24", "3e5246", "667c68", "93a88e");
            head = Mat("223028", "465c4e", "70886e", "9cb294");
            belly = Mat("3a4640", "66766a", "94a28c", "c0ccb0");
            eyes = Mat("2a4a3a", "8fc8a8", "c8f0d4", "f0fff4"); eyes.SetColor("_Emission", NucleoPalette.Hex("b8f0cc") * 0.9f);
            pupils = Mat("060a08", "0c1410", "16201a", "22302a");
            crystal = Mat("1a0d1f", "4a2156", "9c3c9e", "f29be6"); crystal.SetColor("_Emission", NucleoPalette.Hex("9c3c9e") * 0.45f);
            weed = Mat("10241a", "1e3c2a", "30583c", "4a7a52");
            water = Mat("1e3a3c", "3d6a66", "6fa894", "b8e8cc"); water.SetColor("_Emission", NucleoPalette.Hex("6fc8a0") * 0.45f);
            glob = Mat("1e3a34", "4a8a78", "9fe0c0", "e0fff0"); glob.SetColor("_Emission", NucleoPalette.Hex("8fe0b8") * 0.8f);
            tentacle = Mat("2a1e30", "54405e", "866a8c", "b89cbc"); tentacle.SetColor("_Emission", NucleoPalette.Hex("6b2d78") * 0.35f);
            // purified: the drowned grey-green washed clean, with deeper shadows so the resting body reads over the pale water
            clean = Mat("182420", "3a5446", "6a8c72", "a4c09c");
            cleanBelly = Mat("2e3a32", "5e7262", "92a88a", "c8d6b4");

            pose = new GameObject("Pose").transform; pose.SetParent(transform, false);
            yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
            modelT = new GameObject("Model").transform; modelT.SetParent(yaw, false);
            tentacleModel = BakedModel.Get(tentacleBaked);
            model = BakedModel.Get(baked);
            if (model == null) { Debug.LogWarning("[Drowned] no model ahogado"); return; }
            modelScale = cfg.height / Mathf.Max(0.01f, model.RestBounds.size.y);
            modelT.localScale = Vector3.one * modelScale;
            var mf = modelT.gameObject.AddComponent<MeshFilter>();
            var mr = modelT.gameObject.AddComponent<MeshRenderer>();
            var shared = new Material[model.Materials.Length];
            for (int i = 0; i < shared.Length; i++)
                shared[i] = model.Materials[i] switch
                {
                    "Head" => head, "Arms" => skin, "Frog_Secondary" => belly, "Eye_Black" => eyes, "Eye_White" => pupils, _ => skin
                };
            mr.sharedMaterials = shared;
            anim = new BakedPlayer(model, mf);
            anim.Play("Idle", true);
            AddPins();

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

        ZoneLightDef CalmLight(ZoneLightDef b)
        {
            if (b == null) return null;
            var l = JsonUtility.FromJson<ZoneLightDef>(JsonUtility.ToJson(b));
            l.color = cfg.calmColor; l.colorK = cfg.calmColorK; l.shadow = cfg.calmShadow; l.shadowK = cfg.calmShadowK;
            l.rim = cfg.calmRim; l.rimK = cfg.calmRimK; l.exposure = cfg.calmExposure; l.contrast = cfg.calmContrast;
            return l;
        }

        // ------------------------------------------------------------------ props riding the body
        List<ObjLoader.Part> Parts(string name)
        {
            if (meshCache.TryGetValue(name, out var p) && p.Count > 0 && p[0].Mesh != null) return p;
            if (models == null || !models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Drowned] no model " + name); return new List<ObjLoader.Part>(); }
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
            int armsSub = Array.IndexOf(model.Materials, "Arms"), bodySub = Array.IndexOf(model.Materials, "Frog_Main"), headSub = Array.IndexOf(model.Materials, "Head");
            var b = model.RestBounds;
            // the mouth: the front-most head vertex near the middle, a bit under the eyes (where the throat glows)
            if (headSub >= 0)
            {
                float hy0 = float.MaxValue, hy1 = float.MinValue;
                foreach (int v in mesh.GetTriangles(headSub)) { hy0 = Mathf.Min(hy0, rest[v].y); hy1 = Mathf.Max(hy1, rest[v].y); }
                foreach (int v in mesh.GetTriangles(headSub))
                {
                    var p = rest[v];
                    if (Mathf.Abs(p.x) > (b.size.x) * 0.08f || p.y > Mathf.Lerp(hy0, hy1, 0.45f)) continue;
                    if (mouthV < 0 || p.z > rest[mouthV].z) mouthV = v;
                }
                if (mouthV >= 0)
                {
                    throat = Pin(mouthV, -1, Quaternion.identity);
                    var orb = new GameObject("Orb").transform; orb.SetParent(throat, false); orb.localPosition = new Vector3(0f, 0.45f, 0f);
                    orb.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(7000, new Vector3(0.7f, 0.65f, 0.65f), 2, 0.06f);
                    orb.gameObject.AddComponent<MeshRenderer>().sharedMaterial = glob;
                    orb.gameObject.SetActive(false);
                }
            }
            // corrupt violet crystals breaking out of its back and shoulders (along the surface normal)
            var cand = new List<int>();
            float top = b.max.y - b.size.y * 0.45f;
            foreach (int sub in new[] { bodySub, headSub })
                if (sub >= 0) foreach (int v in mesh.GetTriangles(sub)) if (rest[v].y >= top && rest[v].z < -b.size.z * 0.02f) cand.Add(v);
            cand.Sort((a, c) => rest[a].x.CompareTo(rest[c].x));
            if (cand.Count > 0)
            {
                float[] at = { 0.1f, 0.32f, 0.5f, 0.7f, 0.9f }, len = { 0.7f, 1.0f, 0.55f, 0.95f, 0.65f };
                for (int i = 0; i < at.Length; i++)
                {
                    int v = cand[Mathf.Clamp(Mathf.FloorToInt(at[i] * cand.Count), 0, cand.Count - 1)];
                    var t = Pin(v, -1, Quaternion.Euler(-30f + 14f * (i % 3), 50f * i, (i % 2 == 0 ? 16f : -20f)));
                    var go = new GameObject("Crystal");
                    go.transform.SetParent(t, false);
                    go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(5100 + i, len[i], len[i] * 0.3f);
                    go.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                    burstOnDefeat.Add(t);
                }
            }
            // drowned weed hanging off its jaw: the lowest head vertices at the corners of the mouth, left and right
            if (headSub >= 0)
            {
                int lowR = -1, lowL = -1;
                foreach (int v in mesh.GetTriangles(headSub))
                {
                    var p = rest[v];
                    if (Mathf.Abs(p.x) < b.size.x * 0.05f) continue;
                    if (p.x > 0f) { if (lowR < 0 || p.y - p.z * 0.3f < rest[lowR].y - rest[lowR].z * 0.3f) lowR = v; }
                    else if (lowL < 0 || p.y - p.z * 0.3f < rest[lowL].y - rest[lowL].z * 0.3f) lowL = v;
                }
                int k = 0;
                foreach (int v in new[] { lowR, lowL })
                {
                    if (v < 0) continue;
                    var t = Pin(v, -1, Quaternion.identity);
                    t.name = "WeedPin";
                    for (int j = 0; j < 3; j++)
                    {
                        var go = new GameObject("Weed");
                        go.transform.SetParent(t, false);
                        go.transform.localPosition = new Vector3((j - 1) * 0.1f, 0f, 0.04f * j);
                        go.transform.localRotation = Quaternion.Euler(180f + (j - 1) * 10f, 40f * j, 0f);
                        go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Strand(6100 + k * 3 + j, 0.45f + 0.25f * ((j + k) % 3), 0.05f);
                        go.AddComponent<MeshRenderer>().sharedMaterial = weed;
                    }
                    k++;
                }
                Debug.Log($"[Drowned] weed at {(lowR >= 0 ? rest[lowR] : Vector3.zero)} {(lowL >= 0 ? rest[lowL] : Vector3.zero)} bounds={b}");
            }
            Debug.Log($"[Drowned] pins mouth={mouthV} crystals={burstOnDefeat.Count} scale={modelScale:F2} feet={transform.position} pit={pitMin:F0}..{pitMax:F0}");
        }

        void PlacePins()
        {
            foreach (var (t, v, from, twist) in pins)
            {
                if (t == null || t.parent != modelT) continue;
                t.localPosition = anim.Vertex(v);
                var dir = from >= 0 ? anim.Vertex(v) - anim.Vertex(from) : anim.Normal(v);
                if (dir.sqrMagnitude < 1e-6f) dir = Vector3.up;
                // weed hangs down whatever the pose (its pin keeps world-down)
                t.localRotation = t.name == "WeedPin"
                    ? Quaternion.Inverse(modelT.rotation) * Quaternion.Euler(Mathf.Sin(life * 1.7f + v) * 8f, 0f, Mathf.Sin(life * 1.3f + v) * 10f)
                    : Quaternion.FromToRotation(Vector3.up, dir.normalized) * twist;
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
            transform.position = new Vector3(brain.X, floorY - sink * cfg.height + lift, Z);
            pose.localRotation = Quaternion.Euler(0f, 0f, -lean * brain.Facing);
            PlacePins();
        }

        // ------------------------------------------------------------------ damage
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (Time.frameCount == punchFrame) return punchResult;
            punchFrame = Time.frameCount;
            punchResult = ResolvePunch(punchFacing);
            return punchResult;
        }

        bool ResolvePunch(int punchFacing)
        {
            if (Defeated || brain == null) return false;
            if (crowd != null && crowd.Deflect(brain.X, floorY + cfg.height * 0.45f, punchFacing)) return true;
            if (brain.Deflects) { crowd?.Clang(brain.X, floorY + lift + cfg.height * 0.45f * (1f - sink), punchFacing, brain.IsShifting ? "phase shift" : "composed"); return true; }
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.KnucklePunch(cfg.punchDamage) * zg.PunchDamageMult * zg.PunchFinisherMult : cfg.punchDamage;
            if (!brain.Hit(dmg, out bool beaten)) return false; // under the grate: the punch passes over it
            crowd?.NoteHit();
            zg?.NotePunchLanded();
            flash = 0.12f;
            var at = new Vector3(brain.X - punchFacing * cfg.bodyWidth * 0.4f, floorY + lift + cfg.height * 0.45f * (1f - sink), 0f);
            game.Fx.Play("punch-hit", at, 1.1f, punchFacing < 0, -1.3f);
            Debug.Log($"[Drowned] punched -{dmg:F2} health={brain.Health:F2} state={brain.State}");
            if (beaten) BeginDefeat();
            return true;
        }

        /// <summary>The room is loaded after it was beaten: it rests half sunk in the grate, purified, no collision; the
        /// water light stays calm.</summary>
        public void MakeCorpse()
        {
            corpse = true;
            if (col != null) col.enabled = false;
            foreach (var b in burstOnDefeat) if (b != null) b.gameObject.SetActive(false);
            if (anim != null) { anim.Play("Death", false, true); anim.Seek(1f); sink = cfg.defeatSink; Place(); }
            Purify();
            ZoneLight.SetOverride(calmLight, 1f);
        }

        CrowdGuardDriver crowd;

        void BeginDefeat()
        {
            defeatT = 0f;
            crowd?.Cancel();
            ClearAttacks();
            if (col != null) col.enabled = false;
            game.Shake(0.3f);
            Sfx(cfg.defeatSound, cfg.defeatVolume);
            anim.Play("Hit", false, true);
        }

        void Purify()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = ms[i] == belly ? cleanBelly : ms[i] == eyes || ms[i] == pupils ? pupils : clean;
                r.sharedMaterials = ms;
            }
        }

        void OnDestroy()
        {
            ClearAttacks();
            ClearPours();
            if (floodRoom != null) floodRoom.ClearFlood(); // a reload or a rematch starts with the water low
            game?.SetPlayerSpeedScale(1f);
            if (!corpse && defeatT < 0f) ZoneLight.SetOverride(null, 0f);
        }

        void ClearAttacks()
        {
            foreach (var g in live) if (g != null) Destroy(g);
            live.Clear();
            if (tellTip != null) Destroy(tellTip.gameObject);
            tellTip = null; tellAnim = null;
        }

        void Sfx(string name, float volume) => Nucleo.Audio.NucleoAudio.Current?.Play(name, transform.position, volume);

        Rect HeroRect()
        {
            var b = game.PlayerBounds;
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        // What the QA fight pilot reads (Gameplay/BossPilot.cs): where it takes a punch and what is about to hurt.
        void PilotReport(DrownedState st)
        {
            int f = Time.frameCount;
            BossHazards.Target(f, new Vector2(brain.X, floorY + lift + 1.2f), cfg.bodyWidth * 0.5f, brain.IsRecovering && !crowd.Busy, !brain.Submerged && !crowd.Busy && !brain.Deflects, 0, minX, maxX, floorY, st.ToString(), brain.Phase2 ? 2 : 1);
            float left = brain.IsTelegraph ? Mathf.Max(0f, brain.TelegraphTime - brain.StateTime) : 0f;
            if (st is DrownedState.RiseTelegraph or DrownedState.Rise)
                BossHazards.Report(f, 1, new Rect(brain.RiseX - cfg.riseWidth * 0.5f, floorY, cfg.riseWidth, RiseReach), left, cfg.riseTime + 0.1f);
            if (st == DrownedState.SweepTelegraph)
                BossHazards.Report(f, 2, new Rect(Mathf.Min(brain.SweepX, brain.SweepX - brain.SweepDir * cfg.sweepWidth), floorY, cfg.sweepWidth, cfg.sweepHeight),
                    left, 0.1f, brain.SweepDir * cfg.sweepSpeed, brain.X);
        }

        /// <summary>One hit per attack; <paramref name="hearts"/> from the attack's own number (§ 13.3).</summary>
        void Hurt(int hearts)
        {
            if (hitThisAttack) return;
            hitThisAttack = true;
            game.HurtPlayer(brain.X, hearts);
        }

        /// <summary>A splash of drowned water (and a few bubbles) at x on the floor.</summary>
        void Splash(float x, float size)
        {
            float y = WaterTop;
            game.Fx.Play("drip-splash", new Vector3(x, y, 0f), 1.2f * size, x > brain.X, -1.1f);
            game.Fx.Play("drip-splash", new Vector3(x + 0.5f * size, y, 0f), 0.8f * size, x < brain.X, -1.1f);
            Ring(new Vector3(x, y, 0f), Mathf.Clamp01(0.2f + 0.3f * size));
        }

        float ringAt = -1f;
        /// <summary>A ring on the flood's surface at x (strength 0-1). Weak rings are spaced out (stacked, the shader's
        /// rings add up to a flat white disc); a strong one (a breach) always shows.</summary>
        void Ring(Vector3 at, float strength)
        {
            if (floodRoom == null || FloodDepth < 0.3f) return;
            if (strength < 0.7f && life - ringAt < 0.14f) return;
            ringAt = life;
            floodRoom.Ripple(new Vector3(at.x, WaterTop, 0f), strength);
        }

        /// <summary>The flood's depth over the floor now (m; 0 without a flood).</summary>
        float FloodDepth => floodRoom != null && brain != null ? brain.Tide.Depth : 0f;
        /// <summary>Where splashes and bubbles break: the flood's surface, or the floor when it is dry.</summary>
        float WaterTop => floorY + FloodDepth;
        /// <summary>Height over the floor the rise hurts to: its own height, or through the flood and a little over it.</summary>
        float RiseReach => brain != null && brain.Flooded ? cfg.flood.depth + cfg.flood.breachAbove : cfg.riseHeight;
        /// <summary>Her lift off the floor while swimming under the surface (follows the level), and while floating up
        /// out of it after a breach or to spit.</summary>
        float SwimLift => brain.Tide.Level * (cfg.flood.depth - cfg.flood.swimDepth - cfg.height * cfg.flood.swimTall);
        float FloatLift => cfg.flood.depth - cfg.height * (1f - cfg.flood.floatShow);
        float BreachLift => cfg.flood.depth - cfg.height * (1f - cfg.flood.breachShow);

        /// <summary>A bubble from the pit rising through the grate at x.</summary>
        void Bubble(float x, float size)
        {
            var go = new GameObject("Bubble");
            go.transform.position = new Vector3(x, (FloodDepth > 0.3f ? WaterTop - 0.35f : floorY) + 0.05f, -0.6f);
            Put(go.transform, "Pebble_Round_1", Vector3.one * size, Vector3.zero, Quaternion.Euler(0f, x * 50f, 0f), glob);
            go.AddComponent<DrownedBubble>().Init(0.5f + 0.4f * size, 0.45f + size * 0.4f);
            live.Add(go);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || brain == null || anim == null || corpse) return;
            float dt = Time.deltaTime;
            life += dt; flash -= dt; hurtCd -= dt;
            if (defeatT >= 0f) { UpdateDefeat(dt); return; }
            if (killAt > 0f && engaged && life >= killAt) { brain.Kill(); BeginDefeat(); return; } // -nucleoBossKillAt (captures)

            var hero = game.PlayerPosition;
            // his answer slaps the water: in the flood, at the surface where the swimming golem is
            if (!crowd.Tick(dt, brain.X, brain.Flooded ? WaterTop - cfg.flood.slapBelow : floorY, (brain.State == DrownedState.Wade || brain.IsRecovering)) || brain.IsRecovering) brain.Tick(dt, hero.x); // his answer eats into a punish window, never into a walk
            else brain.TickTide(dt); // the water never stops halfway while he answers
            var st = brain.State;
            if (st != lastState) OnEnter(st);
            lastState = st;
            if (BossHazards.Active) PilotReport(st);
            UpdateFlood(dt);

            float k = brain.TelegraphProgress, targetLean = 0f, glow = 0f, targetSink = 0f, targetLift = 0f;
            bool flood = brain.Flooded;
            float rec = brain.IsRecovering ? Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.RecoverTime)) : 0f;
            switch (st)
            {
                case DrownedState.Dormant when IntroRoar > 0f:
                {
                    // the intro: it straightens out of its hunch and lifts its arms high (the sweep's windup), the throat
                    // and crystals glowing, water pouring off it
                    float rk = IntroRoar;
                    anim.Play("Slam", false); anim.Seek(0.4f * Mathf.Sqrt(rk)); anim.Speed = 0f;
                    targetLean = Mathf.Lerp(10f, -8f, rk); glow = rk;
                    Drip(0.15f);
                    break;
                }
                case DrownedState.Dormant:
                    anim.Play("Idle", true); anim.Speed = 0.5f;
                    targetLean = 10f; // hunched, still
                    Drip(0.9f);
                    break;
                case DrownedState.Wade when brain.Submerged:
                {
                    // under the raised water she swims low toward the hero, only her back crystals breaking the surface;
                    // a wake of rings and bubbles follows her (punches pass over her)
                    // lying along the water like a swimming frog, head forward and down, the crystals up toward the surface
                    anim.Play("Walk", true); anim.Speed = 1.1f;
                    targetLean = Mathf.Lerp(8f, cfg.flood.swimLean, brain.Tide.Level); targetLift = SwimLift;
                    Wake(dt);
                    break;
                }
                case DrownedState.Wade when brain.Tide.Phase == TidePhase.Warning:
                {
                    // the rumble before a rise: she rears up and calls the water, the drowned glow swelling
                    float a = brain.Tide.WarnProgress;
                    anim.Play("Idle", true); anim.Speed = 0.35f;
                    targetLean = -14f * Mathf.Sin(Mathf.Min(1f, a * 1.3f) * Mathf.PI * 0.5f); glow = 0.5f + 0.5f * a;
                    break;
                }
                case DrownedState.Wade:
                {
                    bool moving = Mathf.Abs(hero.x - brain.X) > cfg.keepDistance + 0.3f;
                    anim.Play(moving ? "Walk" : "Idle", true); anim.Speed = moving ? 0.8f : 0.7f;
                    targetLean = 8f; targetLift = SwimLift; // while the water drains she stands back up with it
                    Drip(0.5f);
                    break;
                }
                case DrownedState.Sink:
                {
                    // crouches and lets itself down through the grate, water boiling around it
                    anim.Play("Duck", false); anim.Speed = 1.4f;
                    float s = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.sinkTime));
                    targetSink = s * s * 1.05f; sink = targetSink;
                    fxT -= dt;
                    if (fxT <= 0f) { fxT = 0.12f; Splash(brain.X + Mathf.Sin(life * 13f) * 0.8f, 0.8f); }
                    break;
                }
                case DrownedState.RiseTelegraph:
                    // under the grate: bubbles boil up over the spot, faster and wider as it comes; the splash grows
                    sink = 1.05f;
                    fxT -= dt;
                    if (fxT <= 0f)
                    {
                        fxT = Mathf.Lerp(0.14f, 0.05f, k);
                        float spread = cfg.riseWidth * (0.25f + 0.25f * k);
                        Bubble(brain.RiseX + Mathf.Sin(life * 23f) * spread, 0.2f + 0.2f * k + 0.1f * Mathf.Abs(Mathf.Sin(life * 7f)));
                        if (k > (FloodDepth > 0.3f ? 0.6f : 0.35f) && Mathf.Sin(life * 31f) > 0.3f) Splash(brain.RiseX + Mathf.Sin(life * 11f) * spread, (0.6f + 0.6f * k) * (FloodDepth > 0.3f ? 0.7f : 1f));
                        // in the flood the surface over the spot heaves: rings spread from it, faster as she comes
                        if (FloodDepth > 0.3f && Mathf.Sin(life * 17f) > 0.1f) Ring(new Vector3(brain.RiseX + Mathf.Sin(life * 5f) * spread * 0.5f, WaterTop, 0f), 0.35f + 0.6f * k);
                    }
                    break;
                case DrownedState.Rise:
                {
                    // bursts up, arms high
                    float r = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.riseTime));
                    sink = 1.05f * (1f - r) * (1f - r);
                    // in the flood she bursts up through the water and out of it (the breach), past where she will float
                    if (flood) lift = BreachLift * r * (2f - r);
                    anim.Play("Jump", false); anim.Speed = 1.2f;
                    targetLean = -10f; glow = 1f;
                    if (DrownedRules.Touches(brain.X, floorY, cfg.riseWidth, RiseReach, HeroRect())) Hurt(BossDamage.Hearts(cfg.riseHearts, cfg.damage));
                    break;
                }
                case DrownedState.RiseRecover:
                    // hangs over the grate, head down, gasping: the punish window
                    anim.Play("Idle", true); anim.Speed = 1.6f;
                    targetLean = 26f * (1f - rec * rec);
                    // in the flood: she floats there half out of the water, bobbing, gasping (exposed: the punish window)
                    if (flood) { targetLift = FloatLift + Mathf.Sin(life * 2.4f) * 0.08f; if (Mathf.Repeat(life, 0.6f) < dt) Ring(new Vector3(brain.X, WaterTop, 0f), 0.35f); }
                    if (brain.StateTime < 0.08f && DrownedRules.Touches(brain.X, floorY, cfg.riseWidth, RiseReach, HeroRect())) Hurt(BossDamage.Hearts(cfg.riseHearts, cfg.damage));
                    Drip(0.15f);
                    break;
                case DrownedState.SweepTelegraph:
                    // lifts its arms to slap the grate; at the far wall the water boils and a tentacle tip pokes up
                    anim.Seek(0.4f * Mathf.Sqrt(k)); anim.Speed = 0f;
                    targetLean = -6f * k; glow = 0.3f + 0.7f * k;
                    UpdateTell(k);
                    break;
                case DrownedState.Sweep:
                    anim.Seek(Mathf.Min(1f, 0.4f + brain.StateTime * 3f)); anim.Speed = 0f;
                    targetLean = 22f; glow = 1f;
                    break;
                case DrownedState.SweepRecover:
                    anim.Play("Idle", true); anim.Speed = 1.4f;
                    targetLean = 22f * (1f - rec);
                    Drip(0.2f);
                    break;
                case DrownedState.SpitTelegraph:
                {
                    // the throat swells with pale green light; it rears back
                    anim.Seek(0.35f * k); anim.Speed = 0f;
                    targetLean = -14f * k; glow = 0.4f + 0.6f * k;
                    if (flood) targetLift = FloatLift; // in the flood she rears up out of the water to spit
                    if (throat != null && throat.childCount > 0)
                    {
                        var orb = throat.GetChild(0);
                        orb.gameObject.SetActive(true);
                        orb.localScale = Vector3.one * (0.5f + 1.1f * k + 0.1f * Mathf.Sin(life * 30f));
                    }
                    fxT -= dt;
                    if (fxT <= 0f && throat != null) { fxT = 0.18f; game.Fx.Play("drip-splash", new Vector3(throat.position.x, throat.position.y - 0.4f, 0f), 0.5f, false, -1.1f); }
                    break;
                }
                case DrownedState.Spit:
                    anim.Seek(0.35f + 0.5f * Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, cfg.spitTime))); anim.Speed = 0f;
                    targetLean = 10f; glow = 0.6f;
                    if (flood) targetLift = FloatLift;
                    if (throat != null && throat.childCount > 0) throat.GetChild(0).gameObject.SetActive(false);
                    break;
                case DrownedState.SpitRecover:
                    anim.Play("Idle", true); anim.Speed = 1.2f;
                    targetLean = 14f * (1f - rec);
                    if (flood) targetLift = FloatLift + Mathf.Sin(life * 2.4f) * 0.08f;
                    break;
                case DrownedState.Overflow:
                {
                    // phase 2: the pit overflows. It rears up roaring, the drowned glow full, water boiling up all
                    // around it; punches clang off its body (Story: jefes-ritmo)
                    float a = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.1f, cfg.phaseShiftTime));
                    anim.Play("Idle", true); anim.Speed = 0.3f;
                    targetLean = -16f * Mathf.Sin(a * Mathf.PI); glow = 1f;
                    fxT -= dt;
                    if (fxT <= 0f)
                    {
                        // at its flanks, never over the body (the clang and the pose must read)
                        fxT = 0.16f;
                        float side = Mathf.Sin(life * 17f) >= 0f ? 1f : -1f;
                        Splash(brain.X + side * cfg.bodyWidth * (0.75f + 0.25f * Mathf.Abs(Mathf.Sin(life * 9f))), 0.7f);
                        Bubble(brain.X - side * cfg.bodyWidth * 0.8f, 0.25f);
                    }
                    break;
                }
            }
            if (st is not DrownedState.Sink and not DrownedState.RiseTelegraph and not DrownedState.Rise) sink = Mathf.MoveTowards(sink, 0f, dt * 3f);
            // her height off the floor eases toward where the water puts her (never a jump; the breach sets it itself)
            if (!(flood && st == DrownedState.Rise)) lift = Mathf.MoveTowards(lift, crowd.Busy ? lift : targetLift, dt * (st == DrownedState.Wade ? 2.6f : 3.5f));
            if (crowd.Busy)
            {
                // his answer to a hero at his feet: he rears up dripping, the drowned glow swells in him (the warning),
                // then slaps the water down all around him
                float w = crowd.Warn;
                bool warn = crowd.Guard.State == CrowdGuardState.Telegraph;
                anim.Play("Idle", true); anim.Speed = 0.3f;
                targetLean = warn ? -10f * w : crowd.Guard.State == CrowdGuardState.Burst ? 18f : 8f;
                glow = warn ? 0.4f + 0.6f * w : crowd.Guard.State == CrowdGuardState.Burst ? 1f : 0.2f;
                if (warn) Drip(0.12f);
            }
            if (brain.IsTelegraph || st == DrownedState.Wade) hitThisAttack = false;
            col.enabled = !brain.Submerged;
            lean = Mathf.MoveTowards(lean, targetLean, dt * (st == DrownedState.Rise ? 240f : 90f));
            Face(brain.Facing);
            anim.Tick(dt);
            Place();
            Glow(glow);
            UpdatePuddles();
            ZoneLight.SetOverride(null, 0f);
        }

        void Drip(float every)
        {
            fxT -= Time.deltaTime;
            if (fxT > 0f) return;
            fxT = every * (0.7f + 0.6f * Mathf.Abs(Mathf.Sin(life * 3.1f)));
            float x = brain.X + Mathf.Sin(life * 5.3f) * cfg.bodyWidth * 0.4f;
            game.Fx.Play("drip-splash", new Vector3(x, WaterTop, 0f), 0.55f, Mathf.Sin(life * 2f) > 0f, -1.1f);
        }

        void Glow(float g)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(life * 3f);
            eyes.SetColor("_Emission", NucleoPalette.Hex("b8f0cc") * (0.8f + 0.9f * g) * pulse);
            crystal.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("9c3c9e") * (Phase2 ? 0.8f : 0.45f), NucleoPalette.Hex("d055c9") * 1.3f, g));
            glob.SetColor("_Emission", NucleoPalette.Hex("8fe0b8") * (0.8f + 0.6f * g));
            var fl = flash > 0f ? Color.white * (flash / 0.12f) * 0.6f : Color.black;
            foreach (var m in new[] { skin, head, belly }) m.SetColor("_Emission", fl);
        }

        // the sweep's warning: a tentacle tip pokes up through the grate at the far wall, writhing higher
        void UpdateTell(float k)
        {
            if (tellTip == null && tentacleModel != null)
            {
                tellTip = NewTentacle(brain.SweepX, out tellAnim);
                tellAnim.Play("Idle", true);
            }
            if (tellTip != null)
            {
                tellTip.localScale = Vector3.one * TentacleScale() * (0.5f + 0.5f * k);
                tellAnim.Tick(Time.deltaTime * (1f + 2f * k));
            }
            fxT -= Time.deltaTime;
            if (fxT <= 0f)
            {
                fxT = Mathf.Lerp(0.16f, 0.07f, k);
                Bubble(brain.SweepX + Mathf.Sin(life * 19f) * 0.9f, 0.2f + 0.15f * k);
                if (Mathf.Sin(life * 29f) > 0.2f) Splash(brain.SweepX + brain.SweepDir * Mathf.Abs(Mathf.Sin(life * 7f)) * 2.5f * k, 0.5f + 0.4f * k);
            }
        }

        float TentacleScale() => tentacleModel == null ? 1f : 1.7f / Mathf.Max(0.01f, tentacleModel.RestBounds.size.y);

        Transform NewTentacle(float x, out BakedPlayer player)
        {
            var go = new GameObject("Tentacle");
            go.transform.position = new Vector3(x, floorY, -0.1f);
            go.transform.localScale = Vector3.one * TentacleScale();
            var mf = go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = tentacle;
            player = new BakedPlayer(tentacleModel, mf);
            player.Play("Idle", true);
            live.Add(go);
            return go.transform;
        }

        void OnEnter(DrownedState s)
        {
            switch (s)
            {
                case DrownedState.Sink:
                    Debug.Log($"[Drowned] sink t={Time.time:F2}");
                    Sfx(cfg.sinkSound, cfg.sinkVolume);
                    break;
                case DrownedState.RiseTelegraph:
                    Debug.Log($"[Drowned] telegraph rise t={Time.time:F2} tel={brain.TelegraphTime:F2} at={brain.RiseX:F1}");
                    Sfx(cfg.riseTellSound, cfg.riseTellVolume);
                    break;
                case DrownedState.SweepTelegraph:
                    Debug.Log($"[Drowned] telegraph sweep t={Time.time:F2} tel={brain.TelegraphTime:F2} from={brain.SweepX:F1} dir={brain.SweepDir}");
                    anim.Play("Slam", false, true); anim.Speed = 0f;
                    Sfx(cfg.sweepTellSound, cfg.sweepTellVolume);
                    break;
                case DrownedState.Sweep:
                    if (tellTip != null) { live.Remove(tellTip.gameObject); Destroy(tellTip.gameObject); tellTip = null; tellAnim = null; }
                    break;
                case DrownedState.SpitTelegraph:
                    Debug.Log($"[Drowned] telegraph spit t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    anim.Play("Spit", false, true); anim.Speed = 0f;
                    Sfx(cfg.spitTellSound, cfg.spitTellVolume);
                    break;
                case DrownedState.RiseRecover:
                case DrownedState.SweepRecover:
                case DrownedState.SpitRecover:
                    Debug.Log($"[Drowned] recover (punish) {s} t={Time.time:F2}");
                    break;
            }
        }

        // ------------------------------------------------------------------ the flood (M3's own mechanic)
        float wakeT, boilT;

        /// <summary>The tide turned: its sound and log. Phases: TidePhase (Gameplay/DrownedFlood.cs).</summary>
        void OnTide(TidePhase p)
        {
            Debug.Log($"[Drowned] tide {p} t={Time.time:F2} depth={brain.Tide.Depth:F2}");
            switch (p)
            {
                case TidePhase.Warning:
                    Sfx(cfg.flood.rumbleSound, cfg.flood.rumbleVolume);
                    rumbleT = 0f;
                    break;
                case TidePhase.Draining:
                    Sfx(cfg.flood.drainSound, cfg.flood.drainVolume);
                    break;
            }
        }

        /// <summary>The flood's look each frame: the room's water at the tide's level, the rumble, the pours from the
        /// walls, rings while the level moves and the boil of the draining grate.</summary>
        void UpdateFlood(float dt)
        {
            if (floodRoom == null || brain == null) return;
            var tide = brain.Tide; var fc = cfg.flood;
            floodRoom.SetFloodDepth(tide.Depth);
            float top = WaterTop;
            if (tide.Phase != lastTide)
            {
                if (tide.Phase == TidePhase.Warning) StartPours();
                lastTide = tide.Phase;
            }
            if (tide.Phase == TidePhase.Warning)
            {
                // the rumble: the hall shakes in beats and the drowned pit boils up through the grate
                rumbleT -= dt;
                if (rumbleT <= 0f) { rumbleT = 1f / Mathf.Max(0.1f, fc.rumbleRate); game.Shake(fc.rumbleShake * (0.6f + 0.4f * tide.WarnProgress)); }
                boilT -= dt;
                if (boilT <= 0f)
                {
                    boilT = Mathf.Lerp(0.14f, 0.06f, tide.WarnProgress);
                    float bx = Mathf.Lerp(pitMin + 0.5f, pitMax - 0.5f, Mathf.Repeat(life * 7.31f, 1f));
                    Bubble(bx, 0.2f + 0.15f * tide.WarnProgress);
                    if (Mathf.Sin(life * 23f) > 0.2f) game.Fx.Play("drip-splash", new Vector3(bx, floorY, 0f), 0.5f + 0.5f * tide.WarnProgress, bx > brain.X, -1.1f);
                }
            }
            else if (Mathf.Abs(tide.Speed) > 0.15f && tide.Depth > 0.3f)
            {
                // the level moving: rings run across the surface, more where the pours land (rising) or over the grate
                // (draining, the water going down through it with a slow boil)
                boilT -= dt;
                if (boilT <= 0f)
                {
                    boilT = 0.11f;
                    float u = Mathf.Repeat(life * 5.17f + 0.3f, 1f);
                    float rx = tide.Phase == TidePhase.Draining ? Mathf.Lerp(pitMin, pitMax, u) : Mathf.Lerp(minX + 1f, maxX - 1f, u);
                    Ring(new Vector3(rx, top, 0f), 0.25f + 0.2f * Mathf.Abs(Mathf.Sin(life * 3f)));
                    if (tide.Phase == TidePhase.Draining && Mathf.Sin(life * 13f) > 0.4f) Bubble(rx, 0.2f);
                }
            }
            UpdatePours(dt, top);
        }

        /// <summary>How hard the walls pour now (0-1): building up through the rumble, full while rising, dying away
        /// once the water is up.</summary>
        float PourAmount()
        {
            var tide = brain.Tide;
            return tide.Phase switch
            {
                TidePhase.Warning => DrownedTide.Ease(tide.WarnProgress * 1.2f),
                TidePhase.Rising => 1f,
                TidePhase.High => Mathf.Clamp01(1f - tide.T / 1.6f),
                _ => 0f,
            };
        }

        void StartPours()
        {
            ClearPours();
            if (pourMat == null)
            {
                // a toon stream of pale hall water with a faint glow of its own (the additive light of the hall's falls is
                // drained by the corruption of the arena: it did not show), immune to the corruption tint like her body
                pourMat = Mat("1c3442", "3d6c7c", "7cb2c0", "d2f0f2");
                pourMat.SetColor("_Emission", NucleoPalette.Hex("7cb2c0") * cfg.flood.pourGlow);
            }
            var fc = cfg.flood;
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < Mathf.Max(0, fc.pours); i++)
                {
                    // from cracks in the side walls, one high and one lower, each a little in from the wall face
                    float x = side == 0 ? minX + 0.25f + i * 1.3f : maxX - 0.25f - i * 1.3f;
                    float top = floorY + fc.pourHeight - i * 1.7f - side * 0.6f;
                    var go = new GameObject("FloodPour");
                    var m = new Mesh { name = "FloodPour" }; m.MarkDynamic();
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = pourMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    pours.Add((go.transform, m, x, top, side * 10 + i));
                    // the crack bursts: grit and a spray where the water breaks out of the rock
                    game.Fx.Play("dust-poof", new Vector3(x, top, 0f), 0.7f, side == 1, -1.1f);
                }
        }

        void ClearPours()
        {
            foreach (var p in pours) if (p.t != null) Destroy(p.t.gameObject);
            pours.Clear();
        }

        // Each pour is a ribbon of falling water (the waterfall light, as the hall's own falls): it jets out of the crack
        // sideways, curves down, sways a little and widens as it falls, and ends on the water (or the floor), with spray.
        void UpdatePours(float dt, float waterTop)
        {
            if (pours.Count == 0) return;
            float f = PourAmount();
            if (f <= 0f && brain.Tide.Phase is not (TidePhase.Warning or TidePhase.Rising)) { ClearPours(); return; }
            pourT -= dt;
            bool spray = pourT <= 0f;
            if (spray) pourT = 0.13f;
            const int Segs = 14, Sides = 6;
            foreach (var (t, m, x, top, sd) in pours)
            {
                int dir = x < (minX + maxX) * 0.5f ? 1 : -1;
                float len = Mathf.Max(0.2f, top - waterTop);
                var v = new Vector3[(Segs + 1) * Sides]; var tri = new int[Segs * Sides * 6];
                float w = cfg.flood.pourWidth * Mathf.Max(0.02f, f);
                Vector3 end = Vector3.zero;
                for (int i = 0; i <= Segs; i++)
                {
                    float k = i / (float)Segs, d = len * k;
                    // jet: out of the wall fast, then falling (x grows like the square root of the drop), plus a slow sway
                    float cx = x + dir * (0.25f + 0.55f * Mathf.Sqrt(k) * Mathf.Min(1f, len / 4f)) * (0.4f + 0.6f * f)
                               + Mathf.Sin(life * 2.1f + sd + d * 0.7f) * 0.06f * k;
                    // a rounded stream (the toon ramp breaks it into a lit edge and a darker core), thin at the crack,
                    // widening and pulsing as it falls
                    float rad = w * 0.5f * Mathf.Lerp(0.45f, 1.15f, k) * (1f + 0.14f * Mathf.Sin(life * 9f - i * 1.7f + sd));
                    for (int j = 0; j < Sides; j++)
                    {
                        float a = j / (float)Sides * Mathf.PI * 2f;
                        v[i * Sides + j] = new Vector3(cx + Mathf.Cos(a) * rad, top - d, 0.2f + Mathf.Sin(a) * rad * 0.7f);
                    }
                    if (i == Segs) { end = new Vector3(cx, top - d, 0f); break; }
                    for (int j = 0; j < Sides; j++)
                    {
                        int a0 = i * Sides + j, b0 = i * Sides + (j + 1) % Sides, c0 = a0 + Sides, d0 = b0 + Sides, o = (i * Sides + j) * 6;
                        tri[o] = a0; tri[o + 1] = c0; tri[o + 2] = b0; tri[o + 3] = b0; tri[o + 4] = c0; tri[o + 5] = d0;
                    }
                }
                m.Clear(); m.vertices = v; m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds();
                if (spray && f > 0.1f && Mathf.Sin(life * 31f + sd) > -0.3f)
                {
                    game.Fx.Play("drip-splash", end, 0.6f + 0.5f * f, dir < 0, -1.1f);
                    if (FloodDepth > 0.3f) Ring(end, 0.3f + 0.4f * f);
                }
            }
        }

        // Her wake while she swims under the surface: rings ahead and over her back, a few bubbles behind.
        void Wake(float dt)
        {
            wakeT -= dt;
            if (wakeT > 0f || FloodDepth < 0.3f) return;
            wakeT = 0.22f;
            Ring(new Vector3(brain.X + brain.Facing * cfg.bodyWidth * 0.5f, WaterTop, 0f), 0.3f);
            if (Mathf.Sin(life * 11f) > 0.3f) Bubble(brain.X - brain.Facing * cfg.bodyWidth * 0.4f, 0.18f);
        }

        // ------------------------------------------------------------------ attacks
        void OnOverflow()
        {
            Debug.Log($"[Drowned] overflow (phase 2) t={Time.time:F2}");
            Sfx(cfg.phase2Sound, cfg.phase2Volume);
            game.Shake(0.3f);
            Splash(brain.X - cfg.bodyWidth, 1.2f); Splash(brain.X + cfg.bodyWidth, 1.2f);
        }

        void OnRisen(float x)
        {
            Debug.Log($"[Drowned] risen x={x:F1} t={Time.time:F2}");
            game.Shake(0.22f);
            Sfx(cfg.riseSound, cfg.riseVolume);
            // the breach: a smaller spray (the white of stacked splashes on the dark water read as a disc) and one big
            // ring, no floor dust
            bool deep = FloodDepth > 0.3f;
            Splash(x - 0.8f, deep ? 0.9f : 1.5f); Splash(x + 0.8f, deep ? 0.9f : 1.5f);
            if (deep) Ring(new Vector3(x, WaterTop, 0f), 0.9f);
            else game.Fx.Play("heavy-landing", new Vector3(x, floorY, 0f), 1.4f, false, -1.1f);
            for (int i = 0; i < 6; i++) Bubble(x + (i - 2.5f) * 0.5f, 0.3f);
        }

        void OnSweep(float x, int dir)
        {
            Debug.Log($"[Drowned] sweep from={x:F1} dir={dir} t={Time.time:F2}");
            game.Shake(0.12f);
            Sfx(cfg.sweepSound, cfg.sweepVolume);
            var go = new GameObject("DrownedSweep");
            go.transform.position = new Vector3(x, floorY, 0f);
            go.AddComponent<DrownedSweep>().Init(game, this, x, dir, brain.X, cfg);
            live.Add(go);
        }

        /// <summary>A tentacle for the sweep row (scaled to its full height; the row animates it).</summary>
        internal Transform SweepTentacle(float x, out BakedPlayer player)
        {
            player = null;
            if (tentacleModel == null) return null;
            var t = NewTentacle(x, out player);
            player.Play("Idle", true, true, Mathf.Repeat(x * 0.37f, 1f));
            return t;
        }

        internal float SweepTentacleScale => TentacleScale();

        internal void SweepSplash(float x) => game.Fx.Play("drip-splash", new Vector3(x, floorY, 0f), 0.7f, x > brain.X, -1.1f);

        void OnSpat(float[] xs)
        {
            Debug.Log($"[Drowned] spit {string.Join(",", Array.ConvertAll(xs, v => v.ToString("F1")))} t={Time.time:F2}");
            Sfx(cfg.spitSound, cfg.spitVolume);
            var from = throat != null ? (Vector2)throat.position : new Vector2(brain.X, floorY + cfg.height * 0.7f);
            for (int i = 0; i < xs.Length; i++)
            {
                var go = new GameObject("Glob");
                go.transform.position = new Vector3(from.x, from.y, 0f);
                // a round, wobbling drop of drowned water (a smooth boulder mesh in the glob colour)
                var body = new GameObject("Drop").transform; body.SetParent(go.transform, false);
                body.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(7100 + i, new Vector3(0.9f, 0.8f, 0.85f), 2, 0.06f);
                body.gameObject.AddComponent<MeshRenderer>().sharedMaterial = glob;
                float flight = cfg.spitFlight * (1f + 0.12f * i);
                go.AddComponent<DrownedGlob>().Init(game, this, body, from, new Vector2(xs[i], WaterTop), cfg.spitArc, flight, cfg.globRadius, cfg.damage);
                live.Add(go);
            }
        }

        /// <summary>A glob landed: splash and a puddle.</summary>
        /// <summary>The tuning (the globs read their landing sound from it).</summary>
        internal DrownedConfig Cfg => cfg;

        internal void GlobLanded(float x)
        {
            if (brain == null || brain.State == DrownedState.Defeated) return;
            brain.AddPuddle(x);
        }

        // puddles: flattened stones of drowned water on the floor, shrinking as they dry; they slow the hero's run
        void UpdatePuddles()
        {
            var ps = brain.Puddles;
            while (puddleViews.Count < ps.Count)
            {
                var root = new GameObject("Puddle").transform;
                Put(root, "Pebble_Round_2", new Vector3(1f, 1f, 1f), Vector3.zero, Quaternion.identity, water, true);
                live.Add(root.gameObject);
                puddleViews.Add(root);
            }
            for (int i = 0; i < puddleViews.Count; i++)
            {
                var v = puddleViews[i];
                if (v == null) continue;
                bool on = i < ps.Count;
                v.gameObject.SetActive(on);
                if (!on) continue;
                var p = ps[i];
                float dry = Mathf.Clamp01(p.life / 0.8f);
                v.position = new Vector3(p.x, floorY - 0.06f, -0.5f);
                v.localScale = new Vector3(p.width * (0.6f + 0.4f * dry), 0.22f * dry + 0.02f, 1.4f);
            }
            var hero = game.PlayerPosition;
            game.SetPlayerSpeedScale(DrownedRules.SpeedScale(hero.x, game.PlayerGrounded, ps, cfg.puddleSlow));
            if (ps.Count > 0)
            {
                // a puddle now and then drips and bubbles (they read as water, not stone)
                hurtCd -= 0f;
                if (Mathf.Repeat(life, 0.7f) < Time.deltaTime) { var p = ps[(int)(life * 3f) % ps.Count]; game.Fx.Play("drip-splash", new Vector3(p.x + Mathf.Sin(life * 9f) * p.width * 0.3f, floorY, 0f), 0.45f, false, -1.1f); }
            }
        }

        // ------------------------------------------------------------------ defeat
        void UpdateDefeat(float dt)
        {
            float t0 = defeatT; defeatT += dt;
            Glow(0f);
            game.SetPlayerSpeedScale(1f);
            foreach (var v in puddleViews) if (v != null) v.localScale = Vector3.Scale(v.localScale, new Vector3(1f, 1f, Mathf.Max(0f, 1f - dt * 2f)));
            const float fallAt = 0.35f;
            if (t0 < fallAt && defeatT >= fallAt) { anim.Play("Death", false, true); anim.Speed = 0.7f; }
            anim.Tick(dt);
            lean = Mathf.MoveTowards(lean, 0f, dt * 60f);
            // it settles into the grate, slowly, with a last boil of bubbles, and rests there in sight (not under the water)
            sink = Mathf.Clamp01((defeatT - 1.1f) / 1.4f) * cfg.defeatSink;
            float tremble = defeatT < fallAt ? Mathf.Sin(defeatT * 90f) * 0.06f : 0f;
            brain.TickTide(dt); UpdateFlood(dt); // beaten, the water drains away through the grate (and never rises again)
            lift = Mathf.MoveTowards(lift, 0f, dt * 1.5f);
            transform.position = new Vector3(brain.X + tremble, floorY - sink * cfg.height + lift, Z);
            pose.localRotation = Quaternion.identity;
            PlacePins();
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
                game.Fx.Play("node-break", transform.position + Vector3.up * cfg.height * 0.7f, 1.3f, false, -1.2f);
                Sfx("crystal_fall", 0.8f);
            }
            fxT -= dt;
            if (defeatT > 1f && defeatT < 2.6f && fxT <= 0f)
            {
                fxT = 0.09f;
                Bubble(brain.X + Mathf.Sin(life * 17f) * cfg.bodyWidth * 0.6f, 0.25f);
                if (Mathf.Sin(life * 23f) > 0.5f) Splash(brain.X + Mathf.Sin(life * 7f) * 1.2f, 1f);
            }
            // the drowned green clears to calm water
            float lk = Mathf.Clamp01(defeatT / Mathf.Max(0.1f, cfg.calmFade));
            ZoneLight.SetOverride(calmLight, lk * lk * (3f - 2f * lk));
            if (t0 < cfg.defeatPurifyDelay && defeatT >= cfg.defeatPurifyDelay)
            {
                Purify();
                game.OnBossDefeated();
            }
        }
    }

    /// <summary>The Drowned One's sweep: a row of tentacles whipping up through the grate, from the wall back to it. The
    /// front hurts once on touching the hero (jump it); each tentacle lashes, lingers and sinks.</summary>
    public sealed class DrownedSweep : MonoBehaviour
    {
        ZoneGame game; DrownedBoss boss; DrownedConfig c;
        float start, end, t, nextAt, floor; int dir; bool hit, done;
        readonly List<(Transform tr, BakedPlayer p, float born)> row = new();
        const float Step = 1.5f;

        /// <summary>Starts the sweep at <paramref name="x"/> toward <paramref name="direction"/>, ending at the boss.</summary>
        public void Init(ZoneGame zg, DrownedBoss b, float x, int direction, float bossX, DrownedConfig cfg)
        {
            game = zg; boss = b; c = cfg; start = x; dir = direction; end = bossX; floor = transform.position.y; nextAt = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            float front = DrownedRules.SweepFront(start, dir, c.sweepSpeed, t);
            if (DrownedRules.SweepDone(front, dir, end)) { front = end; done = true; }
            while (!done && Mathf.Abs(front - start) >= nextAt)
            {
                float x = start + dir * nextAt;
                var tr = boss.SweepTentacle(x, out var p);
                if (tr != null)
                {
                    row.Add((tr, p, t));
                }
                boss.SweepSplash(x);
                nextAt += Step;
            }
            for (int i = row.Count - 1; i >= 0; i--)
            {
                var (tr, p, born) = row[i];
                if (tr == null) { row.RemoveAt(i); continue; }
                float age = t - born;
                float up = Mathf.Clamp01(age / 0.1f), down = Mathf.Clamp01((age - c.sweepLinger - 0.15f) / 0.25f);
                // it whips up out of the grate leaning hard along the run, lashes upright, then flops and sinks
                float lash = Mathf.Clamp01((age - 0.1f) / 0.25f);
                tr.rotation = Quaternion.Euler(0f, dir > 0 ? 0f : 180f, -Mathf.Lerp(70f, 28f, lash) - 40f * down);
                float sc = boss.SweepTentacleScale * Mathf.Max(0.01f, up * (1f - down));
                tr.localScale = new Vector3(sc * 1.7f, sc, sc * 1.7f);
                tr.position = new Vector3(tr.position.x, floor - 0.3f * (1f - up) - 0.8f * down, tr.position.z);
                p?.Tick(dt);
                if (down >= 1f) { Destroy(tr.gameObject); row.RemoveAt(i); }
            }
            if (!done) BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(Mathf.Min(front, front - dir * c.sweepWidth), floor, c.sweepWidth, c.sweepHeight), 0f, 0.1f, dir * c.sweepSpeed, end, true);
            if (!hit && !done && DrownedRules.Touches(front - dir * c.sweepWidth * 0.5f, floor, c.sweepWidth, c.sweepHeight, Hero()))
            {
                hit = true; game.HurtPlayer(front - dir, c.damage);
            }
            if (done && row.Count == 0) Destroy(gameObject);
        }

        void OnDestroy() { foreach (var (tr, _, _) in row) if (tr != null) Destroy(tr.gameObject); }

        Rect Hero() { var b = game.PlayerBounds; return new Rect(b.min.x, b.min.y, b.size.x, b.size.y); }
    }

    /// <summary>A glob of drowned water: arcs from the mouth onto its spot, hurts once on touching the hero on the way,
    /// splashes and leaves a puddle.</summary>
    public sealed class DrownedGlob : MonoBehaviour
    {
        ZoneGame game; DrownedBoss boss; Transform body; Vector2 from, to; float arc, flight, r, t; int damage; bool hit;

        /// <summary>Throws the glob.</summary>
        public void Init(ZoneGame zg, DrownedBoss b, Transform bodyT, Vector2 a, Vector2 target, float arcHeight, float time, float radius, int hearts)
        { game = zg; boss = b; body = bodyT; from = a; to = target; arc = arcHeight; flight = time; r = radius; damage = hearts; }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            float k = t / Mathf.Max(0.05f, flight);
            var p = DrownedRules.GlobAt(from, to + new Vector2(0f, r), arc, k);
            transform.position = new Vector3(p.x, p.y, 0f);
                        if (body != null) body.localScale = new Vector3(1f + 0.12f * Mathf.Sin(t * 25f), 1f - 0.12f * Mathf.Sin(t * 25f), 1f);
            BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(to.x - r - 0.2f, to.y, 2f * r + 0.4f, 2.6f), Mathf.Max(0f, flight - t - 0.15f), 0.2f);
            if (!hit && DrownedRules.Touches(p.x, p.y - r, r * 2f, r * 2f, Hero())) { hit = true; game.HurtPlayer(p.x, damage); }
            if (k >= 1f)
            {
                game.Fx.Play("drip-splash", new Vector3(to.x, to.y, 0f), 1.1f, false, -1.1f);
                game.Fx.Play("drip-splash", new Vector3(to.x + 0.4f, to.y, 0f), 0.8f, true, -1.1f);
                Nucleo.Audio.NucleoAudio.Current?.Play(boss.Cfg.globSound, new Vector3(to.x, to.y, 0f), boss.Cfg.globVolume);
                boss.GlobLanded(to.x);
                Destroy(gameObject);
            }
        }

        Rect Hero() { var b = game.PlayerBounds; return new Rect(b.min.x, b.min.y, b.size.x, b.size.y); }
    }

    /// <summary>A bubble from the drowned pit: rises a little, wobbles and pops.</summary>
    public sealed class DrownedBubble : MonoBehaviour
    {
        float life, rise, t;

        /// <summary>Lives <paramref name="seconds"/> and rises <paramref name="height"/> m.</summary>
        public void Init(float seconds, float height) { life = seconds; rise = height; }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / Mathf.Max(0.05f, life);
            transform.position += new Vector3(Mathf.Sin(t * 14f) * 0.004f, rise / Mathf.Max(0.05f, life) * Time.deltaTime, 0f);
            transform.localScale = Vector3.one * (k < 0.85f ? 0.6f + 0.5f * k : Mathf.Max(0.01f, (1f - k) * 6f));
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
