using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// La Sombra del núcleo, the final boss (N2): a shadow of the giant made of corruption (design/narrativa/final.md).
    /// Body: the player's own golem (<see cref="StoneGiant"/>, CC-BY "Golem" by Darwin Yamamoto, Assets/Art/CREDITS.md)
    /// 2.5 times bigger, in dark violet with magenta veins of corruption (NucleoToon _CrackGlow), magenta crystals
    /// (Kenney "rock_tallA/B/C", CC0) bursting from its back and forearms, glowing eyes and a corrupted core (Quaternius
    /// "Pebble_Round_1", CC0), dripping corruption. No Unity primitives. Mind and numbers: <see cref="ShadowBrain"/>,
    /// Assets/Nucleo/Data/sombra.json (docs/enemigos.md, "La Sombra del núcleo").
    /// <para>It echoes the player's moves: the punch (fist pulled back, then a lunge), the pisotón (crouch, leap onto the
    /// hero's marked spot, shockwaves), the embestida (phase 2) and lanzar (phase 2: dark orbs instead of light). Phase 3:
    /// it kneels with its fists in the floor and the floor corrupts in sections that pulse before they spike; it breaks
    /// apart as it fights. Defeat: it dissolves into light that flows to the core's door.</para>
    /// </summary>
    public sealed class ShadowBoss : MonoBehaviour, IPunchable, IZoneBoss
    {
        /// <summary>Depth of its feet behind the hero's plane: deep enough that its near arm passes behind the hero.</summary>
        const float Z = 2.6f;

        ZoneGame game;
        ShadowConfig cfg;
        ShadowBrain brain;
        StoneGiant body;
        Transform flip, giantModel, bodyPivot;
        BoxCollider col;
        IReadOnlyDictionary<string, TextAsset> models;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();
        readonly List<Transform> crystals = new(), burstOnDefeat = new();
        readonly List<GameObject> live = new();
        Material shade, shadeDark, crystal, eye, eyeHalo, heart, orb, mark, glow;
        static readonly Color EyeCol = new(0.82f, 0.19f, 1f); // d030ff, the corruption's magenta
        const float EyeGlow = 0.6f;
        Transform heldOrb, stompMark;
        float floorY, minX, maxX, doorX, life, flash, defeatT = -1f, killAt = -1f, fxT, dripT, shardT, hurtCd, crystalGrow = 0.75f;
        int punchFrame = -1;
        bool punchResult, engaged, hitThisAttack, corpse;
        ShadowState lastState = ShadowState.Dormant;
        StoneGiant.GiantPose shown;

        /// <inheritdoc/>
        public float Health => brain != null ? brain.Health : 100f;
        /// <inheritdoc/>
        public bool Defeated => corpse || (brain != null && brain.State == ShadowState.Defeated);
        /// <inheritdoc/>
        public BossStageDef Stage => cfg?.stage ?? new BossStageDef();
        /// <inheritdoc/>
        public float IntroRoar { get; set; } = -1f;
        /// <inheritdoc/>
        public Vector3 Focus => transform.position + Vector3.up * ((cfg?.height ?? 6f) * 0.55f);
        /// <inheritdoc/>
        public bool Engaged
        {
            get => engaged;
            set
            {
                engaged = value;
                if (!value || brain == null) return;
                brain.Engage();
                // -nucleoBossHealth <h>: start the fight at that health (captures of phases 2 and 3)
                if (float.TryParse(ZoneGame.QaArg("-nucleoBossHealth", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) && h > 0f)
                {
                    brain.SetHealth(h, false); // the shift into that phase plays first (captures of the roar)
                }
            }
        }
        /// <summary>Phase 1..3 (music: 0 in phase 1, 1 after).</summary>
        public int Phase => brain != null ? brain.ShownPhase : 1;
        /// <summary>Name of the current state (logs and captures).</summary>
        public string StateName => corpse ? "Corpse" : brain != null ? brain.State.ToString() : "?";

        static float CrystalSize(int phase) => phase >= 3 ? 1.15f : phase == 2 ? 0.98f : 0.75f;

        /// <summary>Builds it standing at <paramref name="feet"/>, facing left, in the arena [<paramref name="arenaMin"/>,
        /// <paramref name="arenaMax"/>]. <paramref name="coreDoorX"/> is the door to the core (where its light flows).</summary>
        public void Build(ZoneGame g, ShadowConfig config, TextAsset golemObj, IReadOnlyDictionary<string, TextAsset> modelSet, Vector2 feet,
            float arenaMin, float arenaMax, float coreDoorX)
        {
            game = g; cfg = config ?? new ShadowConfig(); models = modelSet;
            floorY = feet.y; minX = arenaMin; maxX = arenaMax; doorX = coreDoorX;
            brain = new ShadowBrain(cfg, arenaMin, arenaMax, feet.x);
            crowd = new CrowdGuardDriver(g, cfg.crowd, cfg.bodyWidth * 0.5f, "Shadow");
            crowd.Guard.Forced = ZoneGame.QaArg("-nucleoBossAttack", "") == "crowd";
            brain.Stomped += OnStomped;
            brain.Thrown += OnThrown;
            brain.FloorMarked += OnFloorMarked;
            brain.PhaseShifted += OnPhaseShifted;
            brain.Recomposed += () =>
            {
                // the window is spent: he shakes the blow off and walks again (Story: jefes-ritmo)
                Debug.Log($"[Shadow] recomposed t={Time.time:F2}");
                game.Fx.Play("dust-poof", new Vector3(brain.X, floorY, 0f), 1f, false, -1.1f);
            };
            if (Enum.TryParse(ZoneGame.QaArg("-nucleoBossAttack", ""), true, out ShadowAttack fa)) brain.Forced = fa;
            float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            if (killAt <= 0f) killAt = -1f;
            transform.position = new Vector3(brain.X, floorY, Z);

            // Palette: the shadow of the golem in the corruption's violet (the same ramp as every corrupted creature),
            // veins of magenta light through it; the crystals and eyes in the corruption's magenta.
            shade = Mat("0a0414", "22103a", "3e1c5e", "6a3290");
            Veins(shade, 0.7f);
            shadeDark = Mat("06020c", "160a26", "2a1440", "48225e");
            Veins(shadeDark, 0.45f);
            crystal = Mat("1a0640", "4a14a0", "7a28e0", "a858ff"); crystal.SetColor("_Emission", NucleoPalette.Hex("6a20ff") * 1.4f);
            // eyes: a saturated magenta ramp with a moderate glow. A pale, over-bright eye turns peach under the Núcleo's
            // warm light (luz-zonas.json: the composite tints highlights warm), so the colour has to carry it, not the
            // brightness; a dimmer halo stone behind each eye is the light it throws on the brow.
            eye = Mat("3a0460", "6a10a0", "9420d0", "b438f0"); eye.SetColor("_Emission", EyeCol * EyeGlow);
            eyeHalo = Mat("2a0640", "5a1080", "8a20b0", "b040d0"); eyeHalo.SetColor("_Emission", EyeCol * 0.3f);
            heart = Mat("3a0430", "a0147e", "ff3cc0", "ffb0f0"); heart.SetColor("_Emission", NucleoPalette.Hex("e02cb0") * 1.2f);
            orb = Mat("0a0412", "1e0c2e", "4a1a60", "c040b0"); orb.SetColor("_Emission", NucleoPalette.Hex("8a1c80") * 0.8f);
            mark = Mat("3a0c6a", "8a2cd0", "c060ff", "f0c0ff"); mark.SetColor("_Emission", NucleoPalette.Hex("a040ff") * 1.4f);
            glow = Mat("f5b45c", "f2d27a", "fffbe3", "ffffff"); glow.SetColor("_Emission", NucleoPalette.Hex("ffe0a0") * 3f);

            flip = new GameObject("Flip").transform; flip.SetParent(transform, false);
            body = new GameObject("ShadowBody").AddComponent<StoneGiant>();
            body.transform.SetParent(flip, false);
            float s = cfg.height / 2.7f;
            body.transform.localScale = new Vector3(-s, s, s); // faces -x with the flip at +1 (as the golem guardian)
            body.Build(golemObj, shade, shadeDark, heart);
            giantModel = body.transform.Find("Model");
            bodyPivot = giantModel != null ? giantModel.Find("Body") : null;
            Dress();
            shown = StoneGiant.GiantPose.Idle;
            body.Apply(shown);

            var c = new GameObject("Body"); c.transform.SetParent(transform, false);
            col = c.AddComponent<BoxCollider>(); col.isTrigger = true;
            SetCollider(cfg.height);
            Face(brain.Facing);
            Debug.Log($"[Shadow] built x={brain.X:F1} floor={floorY:F1} arena={minX:F1}..{maxX:F1} door={doorX:F1} crystals={crystals.Count}");
        }

        Material Mat(string s, string m, string l, string h)
        {
            var mat = game.NewToon(s, m, l, h);
            mat.SetFloat("_CorruptImmune", 1f);
            mat.SetColor("_Emission", Color.black);
            return mat;
        }

        static void Veins(Material m, float k)
        {
            m.SetFloat("_CrackGlow", k);
            m.SetColor("_CrackColor", NucleoPalette.Hex("b040ff"));
            m.SetVector("_CrackPulse", new Vector4(1.6f, 0.55f, 1.4f, 0f));
        }

        // ------------------------------------------------------------------ props riding the body
        List<ObjLoader.Part> Parts(string name)
        {
            if (meshCache.TryGetValue(name, out var p) && p.Count > 0 && p[0].Mesh != null) return p;
            if (models == null || !models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Shadow] no model " + name); return new List<ObjLoader.Part>(); }
            p = ObjLoader.Load(asset.text, name);
            meshCache[name] = p;
            return p;
        }

        /// <summary>Model <paramref name="name"/> under <paramref name="parent"/>, scaled to <paramref name="size"/> (in the
        /// parent's units), its centre (or the middle of its base when <paramref name="byBase"/>) at the pivot.</summary>
        Transform Put(Transform parent, string name, Vector3 size, Vector3 at, Quaternion rot, Material mat, bool byBase = false)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = at; pivot.localRotation = rot;
            var parts = Parts(name);
            if (parts.Count == 0) return pivot;
            var b = parts[0].Mesh.bounds;
            foreach (var part in parts) b.Encapsulate(part.Mesh.bounds);
            var sc = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), size.y / Mathf.Max(0.01f, b.size.y), size.z / Mathf.Max(0.01f, b.size.z));
            var anchor = byBase ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
            foreach (var part in parts)
            {
                var go = new GameObject(part.Name);
                go.transform.SetParent(pivot, false);
                go.transform.localScale = sc;
                go.transform.localPosition = -Vector3.Scale(anchor, sc);
                go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var ms = new Material[part.Mesh.subMeshCount];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                mr.sharedMaterials = ms;
            }
            return pivot;
        }

        // Crystals bursting from the back and shoulders (body pivot, model units: forward is -x, back +x, the camera side
        // z < 0), along the forearms, and two eyes on the brow. Golem head: part11, x -1.24..-0.73, y 0.42..1.05.
        void Dress()
        {
            if (bodyPivot == null) return;
            var hip = new Vector3(-0.05f, -0.3f, 0f);
            (Vector3 at, float tilt, float yaw, float len, string model)[] back =
            {
                (new Vector3(0.25f, 1.12f, -0.25f), -38f, 20f, 0.85f, "rock_tallA"),
                (new Vector3(0.38f, 0.85f, 0.05f), -62f, -10f, 0.7f, "rock_tallB"),
                (new Vector3(0.05f, 1.2f, 0.3f), -20f, 60f, 0.65f, "rock_tallC"),
                (new Vector3(-0.2f, 1.18f, -0.42f), -12f, -30f, 0.55f, "rock_tallB"),
                (new Vector3(0.4f, 0.5f, -0.2f), -75f, 15f, 0.5f, "rock_tallA"),
                (new Vector3(-0.45f, 1.1f, 0.45f), 5f, 80f, 0.45f, "rock_tallC"),
            };
            foreach (var (at, tilt, yawDeg, len, name) in back)
            {
                var t = Put(bodyPivot, name, new Vector3(len * 0.42f, len, len * 0.42f), at - hip, Quaternion.Euler(0f, yawDeg, tilt), crystal, true);
                crystals.Add(t); burstOnDefeat.Add(t);
            }
            foreach (var arm in new[] { "FrontFore", "BackFore" })
            {
                var fore = giantModel.Find(arm);
                if (fore == null) continue;
                for (int i = 0; i < 2; i++)
                {
                    var t = Put(fore, i == 0 ? "rock_tallC" : "rock_tallA", new Vector3(0.16f, 0.4f - 0.1f * i, 0.16f), new Vector3(0.08f, -0.25f - 0.22f * i, 0f),
                        Quaternion.Euler(0f, 0f, -70f + 15f * i), crystal, true);
                    crystals.Add(t); burstOnDefeat.Add(t);
                }
            }
            // eyes: two glowing pebbles under the brow, the camera-side one in front
            foreach (float z in new[] { -0.2f, 0.2f })
            {
                // set into the face under the brow, not on its front edge: an eye sticking out of the silhouette takes the
                // Núcleo's warm rim light (luz-zonas.json "rim") and reads peach
                Put(bodyPivot, "Pebble_Round_1", new Vector3(0.24f, 0.14f, 0.24f), new Vector3(-1.1f, 0.76f, z) - hip, Quaternion.Euler(0f, 0f, 15f), eye);
                Put(bodyPivot, "Pebble_Round_2", new Vector3(0.34f, 0.24f, 0.2f), new Vector3(-1.06f, 0.76f, z + 0.07f) - hip, Quaternion.Euler(0f, 0f, 15f), eyeHalo);
            }
            foreach (var t in crystals) t.localScale = Vector3.one * crystalGrow;
        }

        // ------------------------------------------------------------------ pose
        void Face(int dir)
        {
            flip.localScale = new Vector3(dir < 0 ? 1f : -1f, 1f, 1f);
        }

        void SetCollider(float h)
        {
            col.size = new Vector3(cfg.bodyWidth, h, 3f);
            col.transform.localPosition = new Vector3(0f, h * 0.5f, -Z); // on the hero's plane (the body is drawn behind it)
        }

        /// <summary>World point of a facing-space hand target (the front arm).</summary>
        Vector3 HandWorld(Vector2 hand) =>
            giantModel != null ? giantModel.TransformPoint(new Vector3(-hand.x, hand.y, StoneGiant.FrontShoulderZ)) : transform.position + Vector3.up * cfg.height;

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
            if (brain.Deflects) { crowd?.Clang(brain.X, floorY + cfg.height * 0.45f, punchFacing, brain.IsShifting ? "phase shift" : "composed"); return true; }
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.KnucklePunch(cfg.punchDamage) * zg.PunchDamageMult * zg.PunchFinisherMult : cfg.punchDamage;
            bool beaten = brain.Hit(dmg);
            crowd?.NoteHit();
            zg?.NotePunchLanded();
            flash = 0.12f;
            var at = new Vector3(brain.X - punchFacing * cfg.bodyWidth * 0.4f, floorY + brain.Lift + Mathf.Min(1.6f, cfg.height * 0.3f), 0f);
            game.Fx.Play("punch-hit", at, 1.1f, punchFacing < 0, -1.3f);
            Debug.Log($"[Shadow] punched -{dmg:F2} health={brain.Health:F2} state={brain.State}");
            if (beaten) BeginDefeat();
            return true;
        }

        /// <summary>The room is loaded after it was beaten: nothing is left of the shadow (its light went into the core).</summary>
        public void MakeCorpse()
        {
            corpse = true;
            OpenPit(false); // beaten before: the slabs lie broken in the pit, the core's light warm (P10)
            if (col != null) col.enabled = false;
            if (flip != null) flip.gameObject.SetActive(false);
        }

        CrowdGuardDriver crowd;

        void BeginDefeat()
        {
            defeatT = 0f;
            crowd?.Cancel();
            ClearAttacks();
            if (col != null) col.enabled = false;
            game.Shake(0.4f);
            Sfx(cfg.defeatSound, cfg.defeatVolume);
            Debug.Log($"[Shadow] defeated t={Time.time:F2}");
        }

        void OnDestroy() { if (pitRoot != null) Destroy(pitRoot); ClearAttacks(); }

        // ------------------------------------------------------------------ the core's slabs (salas-repetitivas.md P10)
        // N2's floor is the core itself: three slabs over a pit in the middle of the arena. The shift into
        // ShadowConfig.floorBreakPhase breaks them (ShadowBrain.FloorBroke): they fall in, the core's red glow shows below
        // and the rest of the fight is on two banks; the open pit burns (ShadowConfig.pitHearts).
        GameObject pitRoot;
        readonly List<(Transform t, GameObject solid, Vector3 v, float spin)> slabs = new();
        Material slabRock, coreMat;
        float pitMin = float.NaN, pitMax = float.NaN, pitHurtCd, pitFallT = -1f;

        /// <summary>The pit under the core's slabs, world x of its edges (read from the room's floor by ZoneGame). Builds the
        /// three slabs over it (solid until the floor breaks) and the core's glow at its bottom.</summary>
        public void SetPit(float x0, float x1)
        {
            if (x1 <= x0) return;
            pitMin = x0; pitMax = x1;
            brain.SetPit(x0, x1);
            brain.FloorBroke += OnFloorBroke;
            pitRoot = new GameObject("LosasDelNucleo");
            // the heart's hall rock (Biomes/nucleo.json "heartRock"), the core's red light through its cracks
            slabRock = Mat("2b0f0c", "4b1b15", "722920", "9b382b");
            slabRock.SetFloat("_CrackGlow", 0.6f);
            slabRock.SetColor("_CrackColor", NucleoPalette.Hex("ff3a1a"));
            slabRock.SetVector("_CrackPulse", new Vector4(1.4f, 0.5f, 1.2f, 0f));
            coreMat = Mat("3a0804", "a01a0c", "ff4a1a", "ffb080");
            coreMat.SetColor("_Emission", NucleoPalette.Hex("ff3a1a") * 1.4f);
            // the core showing at the bottom of the pit: glowing red stone, packed
            var glowT = new GameObject("Nucleo").transform; glowT.SetParent(pitRoot.transform, false);
            float w = x1 - x0;
            glowT.position = new Vector3((x0 + x1) * 0.5f, floorY - 2f, 0f);
            int n = Mathf.Max(3, Mathf.RoundToInt(w * 1.2f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n - 0.5f;
                Put(glowT, i % 3 == 0 ? "Pebble_Round_1" : i % 3 == 1 ? "rock_smallA" : "Pebble_Round_2", new Vector3(w / n * 1.6f, 0.35f + 0.12f * (i % 3), 1.4f),
                    new Vector3(u * w, 0f, 0.3f * (i % 2) - 0.1f), Quaternion.Euler(0f, 41f * i, 0f), coreMat, true);
            }
            int k = 0;
            foreach (var (s0, s1) in ArenaFloor.Slabs(x0, x1, 3))
            {
                var t = new GameObject("Losa").transform; t.SetParent(pitRoot.transform, false);
                t.position = new Vector3((s0 + s1) * 0.5f, floorY - 0.5f, 0f);
                var m = new GameObject("Mesh"); m.transform.SetParent(t, false);
                m.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(9100 + k, new Vector3(s1 - s0 + 0.08f, 1.05f, 2.8f), 1, 0.05f);
                m.AddComponent<MeshRenderer>().sharedMaterial = slabRock;
                var solid = new GameObject("Solid"); solid.transform.SetParent(t, false);
                solid.transform.localPosition = new Vector3(0f, 0f, 0.5f);
                solid.AddComponent<BoxCollider>().size = new Vector3(s1 - s0, 1f, 3f);
                slabs.Add((t, solid, Vector3.zero, 0f));
                k++;
            }
            Debug.Log($"[Shadow] pit {x0:F0}..{x1:F0} slabs={slabs.Count}");
        }

        void OnFloorBroke()
        {
            Debug.Log($"[Shadow] slabs break t={Time.time:F2}");
            game.Shake(0.5f);
            Nucleo.Audio.NucleoAudio.Current?.Play(cfg.slabsSound, new Vector3((pitMin + pitMax) * 0.5f, floorY, 0f), cfg.slabsVolume);
            OpenPit(true);
        }

        /// <summary>Breaks the slabs: they drop into the pit (<paramref name="animate"/>) or lie broken at its bottom.</summary>
        void OpenPit(bool animate)
        {
            for (int i = 0; i < slabs.Count; i++)
            {
                var (t, solid, _, _) = slabs[i];
                if (solid != null) Destroy(solid);
                if (animate)
                {
                    slabs[i] = (t, null, new Vector3((i - 1) * 0.6f, 1.6f + 0.5f * (i % 2), 0f), (i - 1) * 90f + 40f);
                    game.Fx.Play("wall-break", t.position + Vector3.up * 0.3f, 1.3f, i % 2 == 0, -1.2f);
                }
                else
                {
                    // broken at the bottom, tilted, half sunk in the core's glow
                    t.position = new Vector3(t.position.x, floorY - 1.75f, 0.6f);
                    t.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 24f + 8f);
                    t.localScale = new Vector3(0.8f, 0.7f, 0.8f);
                    slabs[i] = (t, null, Vector3.zero, 0f);
                }
            }
            if (animate) pitFallT = 0f;
        }

        void TickPit(float dt)
        {
            if (pitRoot == null) return;
            pitHurtCd -= dt;
            // the core pulses; warm and calm once the shadow is gone
            bool calm = corpse || defeatT >= 0f;
            var tint = calm ? NucleoPalette.Hex("ffb060") : NucleoPalette.Hex("ff3a1a");
            coreMat.SetColor("_Emission", tint * ((brain.FloorBroken || corpse ? 1.6f : 0.9f) + 0.4f * Mathf.Sin(life * 2.3f)));
            if (pitFallT >= 0f && pitFallT < 1.2f)
            {
                pitFallT += dt;
                for (int i = 0; i < slabs.Count; i++)
                {
                    var (t, solid, v, spin) = slabs[i];
                    v.y -= 30f * dt;
                    var p = t.position + v * dt;
                    float bottom = floorY - 1.75f;
                    if (p.y < bottom) { p.y = bottom; v = Vector3.zero; spin = 0f; }
                    t.position = p;
                    t.localRotation *= Quaternion.Euler(0f, 0f, spin * dt);
                    if (p.y <= bottom && t.localScale.x > 0.81f) t.localScale = new Vector3(0.8f, 0.7f, 0.8f);
                    slabs[i] = (t, solid, v, spin);
                }
            }
            if (calm || !brain.FloorBroken) return;
            // the open pit burns: thrown back up toward the nearer bank
            var heat = new Rect(pitMin, floorY - 2f, pitMax - pitMin, cfg.pitHeat);
            if (BossHazards.Active) BossHazards.Report(Time.frameCount, 30, heat, 0f, 0.2f);
            if (pitHurtCd <= 0f && heat.Overlaps(HeroRect()))
            {
                pitHurtCd = 0.5f;
                game.HurtPlayer((pitMin + pitMax) * 0.5f, cfg.pitHearts);
                game.Fx.Play("hit-spark", new Vector3(game.PlayerPosition.x, floorY - 1.6f, 0f), 1f, false, -1.3f);
            }
        }

        void ClearAttacks()
        {
            foreach (var g in live) if (g != null) Destroy(g);
            live.Clear();
            if (heldOrb != null) Destroy(heldOrb.gameObject);
            if (stompMark != null) Destroy(stompMark.gameObject);
            heldOrb = null; stompMark = null;
        }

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
            if (game == null || brain == null || body == null || corpse) return;
            float dt = Time.deltaTime;
            life += dt; flash -= dt; hurtCd -= dt;
            TickPit(dt);
            if (defeatT >= 0f) { UpdateDefeat(dt); return; }
            if (killAt > 0f && engaged && life >= killAt) { brain.Hit(1000f); BeginDefeat(); return; } // -nucleoBossKillAt (captures)

            var hero = game.PlayerPosition;
            if (!crowd.Tick(dt, brain.X, floorY + brain.Lift, (brain.State == ShadowState.Walk || brain.IsRecovering)) || brain.IsRecovering) brain.Tick(dt, hero.x); // his answer eats into a punish window, never into a walk
            var st = brain.State;
            if (st != lastState) OnEnter(st);
            lastState = st;
            if (BossHazards.Active) PilotReport(st);

            float k = brain.TelegraphProgress, g = 0f;
            float rec = brain.IsRecovering ? Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.RecoverTime)) : 0f;
            var p = StoneGiant.GiantPose.Idle;
            float breathe = Mathf.Sin(life * 1.7f);
            p.crouch = breathe * 0.02f;
            p.frontHand += new Vector2(0f, breathe * 0.03f);
            bool snappy = false;
            switch (st)
            {
                case ShadowState.Dormant when IntroRoar > 0f:
                {
                    // the intro: it uncurls from the hunch and roars, arms flung up and wide (the phase roar's pose)
                    float a = Mathf.SmoothStep(0f, 1f, IntroRoar);
                    p.lean = Mathf.Lerp(-18f, 12f, a); p.crouch = Mathf.Lerp(-0.12f, 0f, a);
                    p.frontHand = Vector2.Lerp(new Vector2(0.55f, -1.15f), new Vector2(0.9f, 1.6f), a);
                    p.backHand = Vector2.Lerp(new Vector2(0.3f, -1.2f), new Vector2(-0.4f, 1.5f), a);
                    p.squash = -0.04f * a + Mathf.Sin(life * 40f) * 0.01f * a;
                    g = a;
                    break;
                }
                case ShadowState.Dormant:
                    // waiting, hunched, the head down: the player's rest curl, half way
                    p.lean = -18f; p.crouch = -0.12f + breathe * 0.02f;
                    p.frontHand = new Vector2(0.55f, -1.15f); p.backHand = new Vector2(0.3f, -1.2f);
                    break;
                case ShadowState.Walk:
                {
                    bool moving = Mathf.Abs(hero.x - brain.X) > cfg.keepDistance + 0.3f;
                    if (moving)
                    {
                        float w = Mathf.Sin(life * 5.5f);
                        p.legSwing = w * 18f; p.lean = -12f; p.crouch = -Mathf.Abs(w) * 0.04f;
                        p.frontHand = new Vector2(0.75f - w * 0.25f, -1.0f); p.backHand = new Vector2(0.45f + w * 0.25f, -1.05f);
                    }
                    break;
                }
                case ShadowState.Shift:
                {
                    // the roar: arms flung up and wide, the corruption grows out of it
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, brain.StateTime / 0.35f));
                    p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(0.9f, 1.6f), a);
                    p.backHand = Vector2.Lerp(p.backHand, new Vector2(-0.4f, 1.5f), a);
                    p.lean = 12f * a; p.squash = -0.04f * a + Mathf.Sin(life * 40f) * 0.01f;
                    g = 1f;
                    break;
                }
                case ShadowState.PunchTelegraph:
                {
                    // the player's punch windup, held: the fist pulled back and up, leaning back
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k / 0.6f));
                    p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(-0.45f, 0.75f), a);
                    p.lean = Mathf.Lerp(-8f, 10f, a); p.legSwing = -12f * a;
                    p.frontHand += new Vector2(Mathf.Sin(life * 50f) * 0.02f * k, 0f);
                    g = 0.3f + 0.7f * k;
                    Sparks(0.2f - 0.1f * k, HandWorld(p.frontHand));
                    break;
                }
                case ShadowState.Punch:
                    // a low hook: the fist comes down and forward at the hero's height
                    p.frontHand = new Vector2(2.05f, -0.75f); p.lean = -30f; p.legSwing = 18f; p.crouch = -0.12f;
                    snappy = true; g = 1f;
                    if (ShadowRules.Touches(brain.PunchX, floorY, cfg.punchWidth, cfg.punchHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.punchHearts, cfg.damage));
                    break;
                case ShadowState.PunchRecover:
                    // over-extended, the fist on the floor: the punish window
                    p.frontHand = Vector2.Lerp(new Vector2(2.0f, -1.3f), p.frontHand, rec * rec);
                    p.lean = Mathf.Lerp(-32f, -8f, rec * rec); p.legSwing = Mathf.Lerp(18f, 0f, rec); p.crouch = Mathf.Lerp(-0.16f, 0f, rec);
                    if (brain.StateTime < 0.06f && ShadowRules.Touches(brain.PunchX, floorY, cfg.punchWidth, cfg.punchHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.punchHearts, cfg.damage));
                    break;
                case ShadowState.StompTelegraph:
                    // the pisotón's windup: crouched deep, arms wrapped, the core flaring
                    p.lean = Mathf.Lerp(-8f, -25f, k); p.crouch = -0.28f * Mathf.Sqrt(k); p.squash = 0.12f * k;
                    p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(0.15f, -0.65f), k); p.backHand = Vector2.Lerp(p.backHand, new Vector2(-0.15f, -0.7f), k);
                    p.legTuck = 10f * k;
                    g = 0.3f + 0.7f * k;
                    break;
                case ShadowState.StompAir:
                {
                    float a = brain.StateTime / Mathf.Max(0.05f, cfg.stompAir);
                    p.legTuck = a < 0.6f ? 30f : 8f; p.legSwing = 0f; p.lean = -10f;
                    p.frontHand = new Vector2(0.35f, 0.3f); p.backHand = new Vector2(0.1f, 0.25f); p.squash = a < 0.6f ? 0f : -0.1f;
                    snappy = true; g = 1f;
                    if (a > 0.8f && ShadowRules.Touches(brain.X, floorY + brain.Lift, cfg.stompWidth, cfg.stompHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.stompHearts, cfg.damage));
                    break;
                }
                case ShadowState.StompRecover:
                    // the heavy landing: squashed, hands on the floor
                    p.squash = Mathf.Lerp(0.18f, 0f, rec); p.crouch = Mathf.Lerp(-0.3f, 0f, rec);
                    p.frontHand = Vector2.Lerp(new Vector2(1.2f, -1.4f), p.frontHand, rec); p.backHand = Vector2.Lerp(new Vector2(0.8f, -1.4f), p.backHand, rec);
                    p.lean = Mathf.Lerp(-28f, -8f, rec);
                    if (brain.StateTime < 0.06f && ShadowRules.Touches(brain.X, floorY, cfg.stompWidth, cfg.stompHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.stompHearts, cfg.damage));
                    break;
                case ShadowState.ChargeTelegraph:
                    // the embestida's windup: rears back, shoulder down, feet scraping
                    p.lean = Mathf.Lerp(8f, -20f, k); p.crouch = -0.15f * k; p.legSwing = Mathf.Sin(life * 26f) * 14f * k;
                    p.frontHand = new Vector2(1.1f, 0.05f); p.backHand = new Vector2(0.9f, -0.1f);
                    g = 0.3f + 0.7f * k;
                    Scrape(0.16f - 0.08f * k);
                    break;
                case ShadowState.Charge:
                    // the player's ram pose
                    p.lean = -32f; p.crouch = -0.12f; p.legSwing = Mathf.Sin(life * 30f) * 20f;
                    p.frontHand = new Vector2(1.4f, 0.2f); p.backHand = new Vector2(1.2f, 0.0f);
                    snappy = true; g = 1f;
                    fxT -= dt;
                    if (fxT <= 0f) { fxT = 0.14f; game.Fx.Play("dust-poof", new Vector3(brain.X - brain.Facing * 1f, floorY, 0f), 1f, brain.Facing > 0, -1.1f); }
                    if (ShadowRules.Touches(brain.X + brain.Facing * 0.3f, floorY, cfg.bodyWidth, cfg.chargeHurtHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.chargeHearts, cfg.damage));
                    break;
                case ShadowState.ChargeRecover:
                    p.lean = (brain.ChargeCrash ? 10f : 5f) * (1f - rec) + Mathf.Sin(life * 7f) * 4f * (1f - rec) - 8f * rec;
                    p.frontHand = new Vector2(0.6f, -1.1f); p.backHand = new Vector2(0.3f, -1.15f);
                    fxT -= dt;
                    if (fxT <= 0f && rec < 0.8f) { fxT = 0.25f; game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(life * 9f) * 0.9f, cfg.height + 0.2f, 0f), 0.7f, Mathf.Cos(life * 9f) > 0f, -1.3f); }
                    break;
                case ShadowState.ThrowTelegraph:
                {
                    // lanzar: the front hand up and back, a dark orb growing in it
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k / 0.4f));
                    p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(-0.3f, 1.55f), a); p.lean = 10f * a;
                    p.backHand = Vector2.Lerp(p.backHand, new Vector2(1.0f, 0.2f), a);
                    g = 0.3f + 0.7f * k;
                    HoldOrb(HandWorld(p.frontHand) + Vector3.up * 0.4f, 0.3f + 0.9f * k);
                    break;
                }
                case ShadowState.ThrowRecover:
                {
                    float a = Mathf.Clamp01(brain.StateTime / 0.15f);
                    p.frontHand = Vector2.Lerp(new Vector2(1.9f, 0.4f), p.frontHand, rec * rec); p.lean = Mathf.Lerp(-22f, -8f, rec);
                    p.legSwing = 14f * (1f - rec);
                    if (a >= 1f && heldOrb != null) { Destroy(heldOrb.gameObject); heldOrb = null; }
                    break;
                }
                case ShadowState.FloorTelegraph:
                    // kneels and drives both fists into the floor (the player's purify slam, turned to corruption)
                    p.frontHand = Vector2.Lerp(new Vector2(0.2f, 1.9f), StoneGiant.SlamHand, k * k);
                    p.backHand = p.frontHand + new Vector2(-0.35f, 0f);
                    p.lean = Mathf.Lerp(6f, -30f, k * k); p.crouch = -0.3f * k * k; p.legTuck = 12f * k;
                    g = 0.3f + 0.7f * k;
                    break;
                case ShadowState.FloorRecover:
                {
                    // fists in the floor while the corruption runs out through it; then it pulls them out slowly
                    float end = cfg.floorWarn + cfg.floorActive;
                    float back = Mathf.Clamp01((brain.StateTime - end) / Mathf.Max(0.1f, brain.RecoverTime - end));
                    p.frontHand = Vector2.Lerp(StoneGiant.SlamHand, p.frontHand, back * back);
                    p.backHand = Vector2.Lerp(StoneGiant.SlamHand + new Vector2(-0.35f, 0f), p.backHand, back * back);
                    p.lean = Mathf.Lerp(-30f, -8f, back * back); p.crouch = Mathf.Lerp(-0.3f, 0f, back); p.legTuck = 12f * (1f - back);
                    p.squash = Mathf.Sin(life * 30f) * 0.008f * (1f - back);
                    g = brain.StateTime < end ? 0.7f + 0.3f * Mathf.Sin(life * 12f) : 0f;
                    break;
                }
            }
            if (crowd.Busy)
            {
                // his answer to a hero at his feet (the giant's own slam, mirrored): both fists up, the dark crystals
                // flare (the warning), then down onto the floor; a dark quake around him
                float w = crowd.Warn;
                bool warn = crowd.Guard.State == CrowdGuardState.Telegraph;
                if (warn)
                {
                    p.lean = 8f * w; p.crouch = -0.1f * w;
                    p.frontHand = Vector2.Lerp(p.frontHand, StoneGiant.RaisedHand, w); p.backHand = Vector2.Lerp(p.backHand, StoneGiant.RaisedHand + new Vector2(-0.3f, 0f), w);
                    g = 0.4f + 0.6f * w;
                }
                else
                {
                    p.frontHand = StoneGiant.SlamHand; p.backHand = StoneGiant.SlamHand + new Vector2(-0.35f, 0f);
                    p.lean = -26f; p.crouch = -0.25f; snappy = true;
                    g = crowd.Guard.State == CrowdGuardState.Burst ? 1f : 0.3f;
                }
            }
            if (!brain.IsActive && !brain.IsTelegraph && st != ShadowState.PunchRecover && st != ShadowState.StompRecover) hitThisAttack = false;
            if (brain.IsTelegraph) hitThisAttack = false;
            if (!brain.IsTelegraph && st != ShadowState.ThrowRecover && heldOrb != null) { Destroy(heldOrb.gameObject); heldOrb = null; }
            if (stompMark != null && st != ShadowState.StompTelegraph && st != ShadowState.StompAir) { Destroy(stompMark.gameObject); stompMark = null; }
            if (stompMark != null) PulseMark(stompMark, k);

            float b = 1f - Mathf.Exp(-dt * (snappy ? 30f : 12f));
            shown = Blend(shown, p, b);
            body.Apply(shown);
            Face(brain.Facing);
            SetCollider(st == ShadowState.Charge ? cfg.chargeHurtHeight + 0.6f : st == ShadowState.StompTelegraph || st == ShadowState.FloorRecover ? cfg.height * 0.75f : cfg.height);
            transform.position = new Vector3(brain.X, floorY + brain.Lift, Z);
            crystalGrow = Mathf.MoveTowards(crystalGrow, CrystalSize(brain.ShownPhase), dt * 0.6f);
            foreach (var t in crystals) if (t != null) t.localScale = Vector3.one * crystalGrow;
            Glow(g);
            Drip(dt);
            if (brain.ShownPhase >= 3) Fragment(dt);
        }

        static StoneGiant.GiantPose Blend(StoneGiant.GiantPose a, StoneGiant.GiantPose b, float t) => new()
        {
            lean = Mathf.Lerp(a.lean, b.lean, t), crouch = Mathf.Lerp(a.crouch, b.crouch, t),
            frontHand = Vector2.Lerp(a.frontHand, b.frontHand, t), backHand = Vector2.Lerp(a.backHand, b.backHand, t),
            legSwing = Mathf.Lerp(a.legSwing, b.legSwing, t), legTuck = Mathf.Lerp(a.legTuck, b.legTuck, t),
            squash = Mathf.Lerp(a.squash, b.squash, t),
        };

        void Glow(float g)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(life * 3.1f), flick = 0.8f + 0.2f * Mathf.Sin(life * 38f);
            int ph = brain.ShownPhase;
            float veins = 0.5f + 0.12f * (ph - 1) + 0.35f * g;
            shade.SetFloat("_CrackGlow", Mathf.Min(1f, veins)); shadeDark.SetFloat("_CrackGlow", Mathf.Min(1f, veins * 0.85f));
            crystal.SetColor("_Emission", NucleoPalette.Hex("6a20ff") * (1.3f + 1.4f * g * flick));
            eye.SetColor("_Emission", EyeCol * (EyeGlow + 0.3f * g * flick));
            eyeHalo.SetColor("_Emission", EyeCol * (0.3f + 0.2f * g * flick));
            heart.SetColor("_Emission", NucleoPalette.Hex("e02cb0") * (0.9f * pulse + 1.6f * g));
            mark.SetColor("_Emission", NucleoPalette.Hex("a040ff") * (1.2f + 1.2f * Mathf.Abs(Mathf.Sin(life * 9f))));
            var fl = flash > 0f ? NucleoPalette.Hex("ffd0f4") * (flash / 0.12f) * 0.7f : Color.black;
            shade.SetColor("_Emission", fl); shadeDark.SetColor("_Emission", fl * 0.7f);
        }

        // corruption drips off its arms and chest: little magenta drops that fall and splash
        void Drip(float dt)
        {
            dripT -= dt;
            if (dripT > 0f) return;
            dripT = 0.35f - 0.07f * brain.ShownPhase;
            var at = transform.position + new Vector3(Mathf.Sin(life * 13.7f) * cfg.bodyWidth * 0.45f, cfg.height * (0.35f + 0.25f * Mathf.Abs(Mathf.Sin(life * 5.3f))), -0.4f);
            var d = Put(null, "Pebble_Round_1", new Vector3(0.14f, 0.22f, 0.14f), at, Quaternion.identity, crystal).gameObject;
            d.AddComponent<ShadowDrip>().Init(game, floorY);
            live.Add(d);
            live.RemoveAll(x => x == null);
        }

        // phase 3: it breaks apart as it fights; shards of its body float off and fade
        void Fragment(float dt)
        {
            shardT -= dt;
            if (shardT > 0f) return;
            shardT = 0.45f;
            float sx = Mathf.Sin(life * 7.3f);
            var at = transform.position + new Vector3(sx * cfg.bodyWidth * 0.5f, cfg.height * (0.4f + 0.4f * Mathf.Abs(Mathf.Cos(life * 3.1f))), -0.3f);
            var go = Put(null, sx > 0f ? "Rock_Medium_2" : "Rock_Medium_3", new Vector3(0.5f, 0.4f, 0.45f), at, Quaternion.Euler(life * 90f, life * 50f, 0f), shade).gameObject;
            go.AddComponent<ShadowShard>().Init(new Vector3(sx * 1.2f, 1.6f, 0f));
            live.Add(go);
        }

        void Sparks(float every, Vector3 at)
        {
            fxT -= Time.deltaTime;
            if (fxT > 0f) return;
            fxT = Mathf.Max(0.05f, every);
            game.Fx.Play("hit-spark", new Vector3(at.x + Mathf.Sin(life * 31f) * 0.3f, at.y, 0f), 0.8f, Mathf.Sin(life * 17f) > 0f, -1.3f);
        }

        void Scrape(float every)
        {
            fxT -= Time.deltaTime;
            if (fxT > 0f) return;
            fxT = Mathf.Max(0.05f, every);
            float bx = brain.X - brain.Facing * 1.1f;
            game.Fx.Play("dust-poof", new Vector3(bx, floorY, 0f), 1f, brain.Facing > 0, -1.1f);
        }

        void HoldOrb(Vector3 at, float size)
        {
            if (heldOrb == null)
            {
                heldOrb = DarkOrb(null, 900, 1f);
            }
            heldOrb.position = new Vector3(at.x, at.y, -0.2f);
            heldOrb.localScale = Vector3.one * size;
            heldOrb.Rotate(0f, 0f, Time.deltaTime * 140f);
        }

        // The player's thrown stone (StoneShot: a ProcMesh rock) turned to corruption: a dark rock with violet crystal
        // spikes breaking out of it.
        Transform DarkOrb(Transform parent, int seed, float size)
        {
            var t = new GameObject("DarkOrb").transform;
            t.SetParent(parent, false);
            t.localScale = Vector3.one * size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed, Vector3.one, 1, 0.25f);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = orb;
            for (int i = 0; i < 5; i++)
            {
                var sp = new GameObject("Spike").transform;
                sp.SetParent(t, false);
                sp.localRotation = Quaternion.Euler(70f * i, 0f, 72f * i + 20f);
                sp.localPosition = sp.localRotation * Vector3.up * 0.25f;
                sp.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(seed * 7 + i, 0.55f, 0.16f);
                sp.gameObject.AddComponent<MeshRenderer>().sharedMaterial = crystal;
            }
            return t;
        }

        Transform Mark(float x, float width)
        {
            var m = new GameObject("ShadowMark").transform;
            m.position = new Vector3(x, floorY, -0.1f);
            int n = Mathf.Max(3, Mathf.RoundToInt(width / 0.45f));
            for (int j = 0; j < n; j++)
                Put(m, j % 2 == 0 ? "Pebble_Round_2" : "Pebble_Round_1", new Vector3(0.5f, 0.07f, 0.5f),
                    new Vector3((j - (n - 1) * 0.5f) * width / n, 0f, -0.15f + 0.1f * (j % 3)), Quaternion.Euler(0f, 47f * j, 0f), mark, true);
            return m;
        }

        static void PulseMark(Transform m, float k) =>
            m.localScale = new Vector3(0.8f + 0.2f * k, 0.5f + 0.5f * k * (0.6f + 0.4f * Mathf.Sin(Time.time * 24f)), 1f);

        void OnEnter(ShadowState s)
        {
            switch (s)
            {
                case ShadowState.PunchTelegraph:
                    Debug.Log($"[Shadow] telegraph punch t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    Sfx(cfg.punchTellSound, cfg.punchTellVolume);
                    break;
                case ShadowState.Punch:
                    Sfx(cfg.punchSound, cfg.punchVolume);
                    break;
                case ShadowState.StompTelegraph:
                    Debug.Log($"[Shadow] telegraph stomp t={Time.time:F2} tel={brain.TelegraphTime:F2} at={brain.StompX:F1}");
                    Sfx(cfg.stompTellSound, cfg.stompTellVolume);
                    stompMark = Mark(brain.StompX, cfg.stompWidth);
                    break;
                case ShadowState.StompAir:
                    Sfx(cfg.stompJumpSound, cfg.stompJumpVolume);
                    break;
                case ShadowState.ChargeTelegraph:
                    Debug.Log($"[Shadow] telegraph charge t={Time.time:F2} tel={brain.TelegraphTime:F2} end={brain.ChargeEndX:F1} crash={brain.ChargeCrash}");
                    Sfx(cfg.chargeTellSound, cfg.chargeTellVolume);
                    break;
                case ShadowState.Charge:
                    Sfx(cfg.chargeSound, cfg.chargeVolume); game.Shake(0.08f);
                    break;
                case ShadowState.ChargeRecover:
                    if (brain.ChargeCrash)
                    {
                        game.Shake(0.3f); Sfx(cfg.crashSound, cfg.crashVolume);
                        game.Fx.Play("wall-break", new Vector3(brain.X + brain.Facing * cfg.bodyWidth * 0.6f, floorY + 2.5f, 0f), 1.4f, brain.Facing < 0, -1.2f);
                    }
                    break;
                case ShadowState.ThrowTelegraph:
                    Debug.Log($"[Shadow] telegraph throw t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    Sfx(cfg.throwTellSound, cfg.throwTellVolume);
                    break;
                case ShadowState.FloorTelegraph:
                    Debug.Log($"[Shadow] telegraph floor t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    Sfx(cfg.floorTellSound, cfg.floorTellVolume);
                    break;
            }
        }

        // ------------------------------------------------------------------ attacks
        // What the QA fight pilot reads (Gameplay/BossPilot.cs): where it takes a punch and what is about to hurt.
        void PilotReport(ShadowState st)
        {
            int f = Time.frameCount;
            BossHazards.Target(f, new Vector2(brain.X, floorY + 1.2f), cfg.bodyWidth * 0.5f, brain.IsRecovering && !crowd.Busy, !crowd.Busy && !brain.Deflects, 0, minX, maxX, floorY, st.ToString(), brain.ShownPhase);
            float left = brain.IsTelegraph ? Mathf.Max(0f, brain.TelegraphTime - brain.StateTime) : 0f;
            if (st is ShadowState.PunchTelegraph or ShadowState.Punch)
            {
                float c0 = brain.PunchX, a = c0 - cfg.punchWidth * 0.5f, b = c0 + cfg.punchWidth * 0.5f;
                if (st == ShadowState.PunchTelegraph) { if (brain.Facing > 0) b += cfg.punchLunge; else a -= cfg.punchLunge; }
                BossHazards.Report(f, 1, new Rect(a, floorY, b - a, cfg.punchHeight), left, cfg.punchActive);
            }
            if (st is ShadowState.StompTelegraph or ShadowState.StompAir)
            {
                bool tel = st == ShadowState.StompTelegraph;
                BossHazards.Report(f, 2, new Rect(brain.StompX - cfg.stompWidth * 0.5f, floorY, cfg.stompWidth, cfg.stompHeight + 1f),
                    tel ? left + cfg.stompAir * 0.8f : Mathf.Max(0f, cfg.stompAir * 0.8f - brain.StateTime), 0.3f);
                float wave = tel ? left + cfg.stompAir : Mathf.Max(0f, cfg.stompAir - brain.StateTime); // the two waves that will leave the landing
                foreach (int dir in new[] { -1, 1 })
                    BossHazards.Report(f, dir > 0 ? 4 : 3, new Rect(brain.StompX + dir * cfg.stompWidth * 0.5f - cfg.shockWidth * 0.5f, floorY, cfg.shockWidth, cfg.shockHeight),
                        wave, 0.1f, dir * cfg.shockSpeed, float.NaN, true);
            }
            if (st is ShadowState.ChargeTelegraph or ShadowState.Charge)
                BossHazards.Report(f, 5, new Rect(brain.X + brain.Facing * 0.3f - cfg.bodyWidth * 0.5f, floorY, cfg.bodyWidth, cfg.chargeHurtHeight),
                    left, 0.1f, brain.Facing * cfg.chargeSpeed, brain.ChargeEndX + brain.Facing * (0.3f + cfg.bodyWidth * 0.5f));
        }

        void OnStomped(float x)
        {
            Debug.Log($"[Shadow] stomp landed x={x:F1} t={Time.time:F2}");
            game.Shake(0.3f);
            Sfx(cfg.stompSound, cfg.stompVolume);
            game.Fx.Play("heavy-landing", new Vector3(x, floorY, 0f), 2f, false, -1.1f);
            game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1.3f, false, -1.1f);
            float half = cfg.stompWidth * 0.5f;
            foreach (int dir in new[] { -1, 1 })
            {
                var go = new GameObject("ShadowWave");
                go.transform.position = new Vector3(x + dir * half, floorY, 0f);
                // a crest of corruption crystals running low along the floor
                Put(go.transform, "rock_tallC", new Vector3(cfg.shockWidth * 0.6f, cfg.shockHeight * 1.15f, 0.6f), new Vector3(dir * 0.15f, 0f, 0f), Quaternion.Euler(0f, 0f, -dir * 28f), crystal, true);
                Put(go.transform, "rock_tallA", new Vector3(cfg.shockWidth * 0.45f, cfg.shockHeight * 0.8f, 0.5f), new Vector3(-dir * 0.2f, 0f, 0.15f), Quaternion.Euler(0f, 40f, -dir * 15f), crystal, true);
                Put(go.transform, "Rock_Medium_2", new Vector3(cfg.shockWidth, cfg.shockHeight * 0.45f, 0.9f), new Vector3(-dir * 0.1f, 0f, 0.1f), Quaternion.identity, shadeDark, true);
                go.AddComponent<ForemanWave>().Init(game, dir, cfg.shockSpeed, cfg.shockRange, cfg.shockWidth, cfg.shockHeight, cfg.damage, floorY, minX + 0.4f, maxX - 0.4f);
                live.Add(go);
            }
        }

        void OnThrown(float[] xs)
        {
            Debug.Log($"[Shadow] throw {string.Join(",", Array.ConvertAll(xs, v => v.ToString("F1")))} t={Time.time:F2}");
            Sfx(cfg.throwSound, cfg.throwVolume);
            var from = heldOrb != null ? heldOrb.position : transform.position + Vector3.up * cfg.height;
            for (int i = 0; i < xs.Length; i++)
            {
                var go = new GameObject("ShadowOrb");
                go.transform.position = from;
                var ball = DarkOrb(go.transform, 910 + i, cfg.orbRadius * 1.8f);
                var m = Mark(xs[i], cfg.orbRadius * 2.2f);
                m.SetParent(go.transform, true);
                var orb = go.AddComponent<ShadowOrb>();
                orb.burstSound = cfg.orbSound; orb.burstVolume = cfg.orbVolume;
                orb.Init(game, ball, m, new Vector2(from.x, from.y), xs[i], floorY, cfg.throwFlight + i * cfg.throwStagger,
                    i * cfg.throwStagger, cfg.orbRadius, cfg.damage, 3.5f + 0.6f * i);
                live.Add(go);
            }
        }

        void OnFloorMarked(List<Vector2> sections)
        {
            Debug.Log($"[Shadow] floor {sections.Count} sections t={Time.time:F2}");
            game.Shake(0.2f); Sfx(cfg.floorSound, cfg.floorVolume);
            game.Fx.Play("boss-quake", new Vector3(brain.X, floorY, 0f), 1.4f, false, -1.1f);
            foreach (var s in sections)
            {
                var go = new GameObject("ShadowFloor");
                float w = s.y - s.x;
                go.transform.position = new Vector3((s.x + s.y) * 0.5f, floorY, 0f);
                var warn = Mark(go.transform.position.x, w * 0.92f); warn.SetParent(go.transform, true);
                var spikes = new GameObject("Spikes").transform; spikes.SetParent(go.transform, false);
                int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.6f));
                for (int j = 0; j < n; j++)
                {
                    float h = cfg.spikeHeight * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(j * 2.3f)));
                    Put(spikes, j % 3 == 0 ? "rock_tallA" : j % 3 == 1 ? "rock_tallB" : "rock_tallC", new Vector3(0.45f, h, 0.45f),
                        new Vector3((j - (n - 1) * 0.5f) * w / n, 0f, -0.2f + 0.15f * (j % 3)), Quaternion.Euler(0f, 37f * j, (j % 2 == 0 ? 8f : -10f)), crystal, true);
                }
                var sec = go.AddComponent<ShadowFloor>();
                sec.burstSound = cfg.spikesSound; sec.burstVolume = cfg.spikesVolume;
                sec.Init(game, warn, spikes, cfg.floorWarn, cfg.floorActive, w, cfg.spikeHeight, floorY, cfg.damage);
                live.Add(go);
            }
        }

        void OnPhaseShifted(int phase)
        {
            Debug.Log($"[Shadow] phase {phase} t={Time.time:F2}");
            game.Shake(0.35f);
            Sfx(cfg.phaseSound, cfg.phaseVolume);
            game.Fx.Burst(Stage.deathMaterial, new Vector3(transform.position.x, transform.position.y + cfg.height * 0.75f, -1.2f), 1.2f, floorY); // core rock and embers, not a ring (audit row 6)
        }

        // ------------------------------------------------------------------ defeat: it dissolves into light
        void UpdateDefeat(float dt)
        {
            float t0 = defeatT; defeatT += dt;
            float k = Mathf.Clamp01(defeatT / 2.4f);
            // the corruption burns off: the veins go from magenta to warm light, the body from violet to glowing
            var warm = NucleoPalette.Hex("ffd890");
            shade.SetColor("_CrackColor", Color.Lerp(NucleoPalette.Hex("e03cb4"), warm, Mathf.Clamp01(defeatT / 0.8f)));
            shade.SetFloat("_CrackGlow", 1f);
            shade.SetColor("_Emission", warm * (1.4f * k * k));
            shadeDark.SetColor("_Emission", warm * (1.0f * k * k));
            heart.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("e02cb0"), warm, k) * (1.5f + 2f * k));
            eye.SetColor("_Emission", warm * 2.5f); eyeHalo.SetColor("_Emission", warm * 1.2f);
            var p = shown;
            // it rears up and opens, like the roar, then sinks into itself
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, defeatT / 0.5f));
            p.frontHand = Vector2.Lerp(p.frontHand, new Vector2(0.8f, 1.5f), up); p.backHand = Vector2.Lerp(p.backHand, new Vector2(-0.3f, 1.4f), up);
            p.lean = 12f * up; p.legTuck = 0f; p.legSwing = 0f;
            body.Apply(p);
            float tremble = Mathf.Sin(defeatT * 80f) * 0.05f * (1f - k);
            // it shrinks from the feet up into a column of light
            float sink = Mathf.Clamp01((defeatT - 0.8f) / 1.8f);
            flip.localScale = new Vector3((brain.Facing < 0 ? 1f : -1f) * (1f - 0.6f * sink), Mathf.Max(0.02f, 1f - sink), 1f - 0.6f * sink);
            transform.position = new Vector3(brain.X + tremble, floorY, Z);
            if (t0 < 0.3f && defeatT >= 0.3f)
            {
                foreach (var b in burstOnDefeat)
                {
                    if (b == null) continue;
                    b.SetParent(null, true);
                    float sx = Mathf.Sin(b.position.x * 7f + b.position.y);
                    b.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(sx * 3.5f, 6f + Mathf.Abs(sx) * 3f, 0f), floorY);
                    live.Add(b.gameObject);
                }
                crystals.Clear();
                game.Fx.Burst(Stage.deathMaterial, new Vector3(transform.position.x, transform.position.y + cfg.height * 0.7f, -1.2f), 1.8f, floorY); // core rock and embers, not a ring (audit row 6)
                Sfx(cfg.shatterSound, cfg.shatterVolume);
            }
            // motes of light leave the body and flow to the core's door
            fxT -= dt;
            if (defeatT > 0.5f && defeatT < 3.0f && fxT <= 0f)
            {
                fxT = 0.03f;
                float h = cfg.height * (1f - sink) * (0.15f + 0.8f * Mathf.Abs(Mathf.Sin(defeatT * 11.3f)));
                var at = transform.position + new Vector3(Mathf.Sin(defeatT * 17.1f) * cfg.bodyWidth * 0.5f, h, -0.3f);
                var mote = Put(null, "Pebble_Round_1", Vector3.one * (0.3f + 0.18f * Mathf.Abs(Mathf.Sin(defeatT * 5f))), at, Quaternion.identity, glow).gameObject;
                mote.AddComponent<ShadowMote>().Init(game, new Vector3(doorX, floorY + 1.6f, -0.3f), 1.6f + 0.5f * Mathf.Abs(Mathf.Sin(defeatT * 3.7f)), 2f + 3f * Mathf.Abs(Mathf.Cos(defeatT * 2.3f)));
                live.Add(mote);
            }
            if (defeatT > 2.6f && flip.gameObject.activeSelf) flip.gameObject.SetActive(false);
            if (t0 < cfg.defeatPurifyDelay && defeatT >= cfg.defeatPurifyDelay)
            {
                Debug.Log($"[Shadow] dissolved into light t={Time.time:F2}");
                game.OnBossDefeated();
            }
        }
    }

    /// <summary>A dark orb thrown by La Sombra (lanzar, turned to corruption): its landing spot glows on the floor, it
    /// arcs there and bursts; hurts once on touching the hero.</summary>
    public sealed class ShadowOrb : MonoBehaviour
    {
        ZoneGame game; Transform ball, mark; Vector2 from; float toX, floor, flight, delay, r, apex, t, burstT = -1f; int damage; bool hit;
        /// <summary>Clip and volume of the burst (sombra.json orbSound / orbVolume).</summary>
        public string burstSound = "sombra_orb"; public float burstVolume = 0.6f;

        /// <summary>Starts the orb.</summary>
        public void Init(ZoneGame zg, Transform ballT, Transform markT, Vector2 start, float targetX, float floorY, float flightTime, float wait, float radius, int hearts, float arcApex)
        {
            game = zg; ball = ballT; mark = markT; from = start; toX = targetX; floor = floorY; flight = flightTime; delay = wait; r = radius; damage = hearts; apex = arcApex;
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            if (burstT >= 0f)
            {
                burstT += dt;
                if (burstT < 0.15f && !hit && Near(new Vector2(toX, floor + r), r * 1.6f)) { hit = true; game.HurtPlayer(toX, damage); }
                if (burstT > 0.5f) Destroy(gameObject);
                return;
            }
            float k = Mathf.Clamp01((t - delay) / Mathf.Max(0.1f, flight - delay));
            var p = ShadowRules.OrbArc(from, toX, floor + r, apex, k);
            BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(toX - r * 1.6f, floor, r * 3.2f, 2.6f), Mathf.Max(0f, flight - t - 0.15f), 0.3f);
            ball.position = new Vector3(p.x, p.y, -0.2f);
            ball.Rotate(0f, 0f, dt * 300f);
            if (mark != null) mark.localScale = new Vector3(0.8f + 0.2f * k, 0.5f + 0.5f * k * (0.6f + 0.4f * Mathf.Sin(t * 24f)), 1f);
            if (!hit && Near(p, r)) { hit = true; game.HurtPlayer(p.x, damage); }
            if (k >= 1f)
            {
                burstT = 0f;
                ball.gameObject.SetActive(false);
                if (mark != null) mark.gameObject.SetActive(false);
                game.Fx.Burst("nucleo", new Vector3(toX, floor + 0.5f, -1.2f), 0.9f, floor); // not a ring (audit row 6)
                Nucleo.Audio.NucleoAudio.Current?.Play(burstSound, new Vector3(toX, floor, 0f), burstVolume);
            }
        }

        bool Near(Vector2 c, float radius)
        {
            var b = game.PlayerBounds;
            var hero = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            return new Rect(c.x - radius, c.y - radius, radius * 2f, radius * 2f).Overlaps(hero);
        }
    }

    /// <summary>A section of the corrupted floor (phase 3): its mark pulses for the warning, then crystal spikes burst
    /// out for the active time (hurt once), then sink.</summary>
    public sealed class ShadowFloor : MonoBehaviour
    {
        ZoneGame game; Transform warn, spikes; float warnT, activeT, w, h, floor, t; int damage; bool hit, burst;
        /// <summary>Clip and volume of the spikes bursting out (sombra.json spikesSound / spikesVolume).</summary>
        public string burstSound = "sombra_spikes"; public float burstVolume = 0.6f;

        /// <summary>Starts the section.</summary>
        public void Init(ZoneGame zg, Transform warnMark, Transform spikesT, float warnTime, float activeTime, float width, float height, float floorY, int hearts)
        {
            game = zg; warn = warnMark; spikes = spikesT; warnT = warnTime; activeT = activeTime; w = width; h = height; floor = floorY; damage = hearts;
            spikes.localScale = new Vector3(1f, 0.01f, 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            if (t < warnT + activeT) BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(transform.position.x - w * 0.475f, floor, w * 0.95f, h), Mathf.Max(0f, warnT - t), activeT);
            if (t < warnT)
            {
                float k = t / Mathf.Max(0.01f, warnT);
                // pulses faster and taller as it nears
                warn.localScale = new Vector3(1f, 0.4f + 0.6f * (0.5f + 0.5f * Mathf.Sin(t * (10f + 20f * k))), 1f);
                spikes.localScale = new Vector3(1f, 0.08f + 0.12f * k * Mathf.Abs(Mathf.Sin(t * 18f)), 1f); // tips showing
                return;
            }
            if (!burst)
            {
                burst = true;
                warn.gameObject.SetActive(false);
                game.Fx.Play("wall-break", new Vector3(transform.position.x, floor + 0.4f, 0f), 0.8f, false, -1.2f);
                Nucleo.Audio.NucleoAudio.Current?.Play(burstSound, transform.position, burstVolume);
            }
            float a = t - warnT;
            float up = Mathf.Clamp01(a / 0.08f), down = Mathf.Clamp01((a - activeT) / 0.3f);
            spikes.localScale = new Vector3(1f, Mathf.Max(0.01f, up * (1f - down)), 1f);
            if (a < activeT && !hit && ShadowRules.Touches(transform.position.x, floor, w * 0.95f, h * up, Hero())) { hit = true; game.HurtPlayer(transform.position.x, damage); }
            if (a > activeT + 0.3f) Destroy(gameObject);
        }

        Rect Hero() { var b = game.PlayerBounds; return new Rect(b.min.x, b.min.y, b.size.x, b.size.y); }
    }

    /// <summary>A drop of corruption falling off La Sombra: falls and splashes.</summary>
    public sealed class ShadowDrip : MonoBehaviour
    {
        ZoneGame game; float floor, v;

        /// <summary>Starts the drop.</summary>
        public void Init(ZoneGame zg, float floorY) { game = zg; floor = floorY; }

        void Update()
        {
            v += 18f * Time.deltaTime;
            transform.position += Vector3.down * v * Time.deltaTime;
            if (transform.position.y > floor + 0.05f) return;
            game.Fx.Play("drip-splash", new Vector3(transform.position.x, floor, 0f), 0.6f, false, -1.1f);
            Destroy(gameObject);
        }
    }

    /// <summary>A shard that breaks off La Sombra in phase 3: floats up, spins and shrinks away.</summary>
    public sealed class ShadowShard : MonoBehaviour
    {
        Vector3 v; float life = 1.4f, size;

        /// <summary>Starts the shard.</summary>
        public void Init(Vector3 velocity) { v = velocity; size = 1f; }

        void Update()
        {
            float dt = Time.deltaTime; life -= dt;
            transform.position += v * dt; v *= 1f - dt * 0.8f;
            transform.Rotate(120f * dt, 200f * dt, 0f);
            size = Mathf.Clamp01(life / 1.4f);
            transform.localScale = Vector3.one * size;
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>A mote of light from the dissolving Sombra: rises, then arcs to the door of the core and fades there.</summary>
    public sealed class ShadowMote : MonoBehaviour
    {
        ZoneGame game; Vector3 from, to, size; float t, time, lift;

        /// <summary>Starts the mote toward <paramref name="target"/>.</summary>
        public void Init(ZoneGame zg, Vector3 target, float flightTime, float arc) { game = zg; from = transform.position; to = target; time = flightTime; lift = arc; size = transform.localScale; }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.1f, time)), e = k * k * (3f - 2f * k);
            var p = Vector3.Lerp(from, to, e) + Vector3.up * (lift * 4f * e * (1f - e) + Mathf.Sin(t * 9f + from.x) * 0.15f);
            transform.position = p;
            transform.localScale = size * (1f - 0.5f * k);
            if (k < 1f) return;
            game.Fx.Play("rest-glow", to, 0.6f, false, -1.1f);
            Destroy(gameObject);
        }
    }
}
