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
    /// apart as it fights. Defeat: a last roar at full height, then the body bursts in the shared lilac explosion and its light flows to
    /// the core's door (never a scale). Poses: <see cref="ShadowAnim"/>, Resources/sombra-anim.json.</para>
    /// </summary>
    public sealed class ShadowBoss : MonoBehaviour, IPunchable, IZoneBoss, IStompableBoss, IBossBurstBody
    {
        /// <summary>Depth of its feet behind the hero's plane: deep enough that its near arm passes behind the hero.</summary>
        const float Z = 2.6f;
        /// <summary>Depth of the core's slabs (from 1.4 m in front of the hero's plane): past <see cref="Z"/> plus a foot.</summary>
        const float SlabDepth = Z + 1.4f + 0.9f;

        ZoneGame game;
        ShadowConfig cfg;
        ShadowBrain brain;
        StoneGiant body;
        Transform flip, giantModel, bodyPivot;
        // the copied embestida: the crack in the floor that marks the lunge's path and where it ends
        Transform chargeLine;
        readonly List<(Transform t, float d)> linePieces = new();
        BoxCollider col;
        IReadOnlyDictionary<string, TextAsset> models;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();
        readonly List<Transform> crystals = new(), burstOnDefeat = new();
        readonly List<GameObject> live = new();
        Material shade, shadeDark, crystal, eye, eyeHalo, heart, orb, mark, glow, crack, seam;
        static readonly Color EyeCol = new(0.82f, 0.19f, 1f); // d030ff, the corruption's magenta
        const float EyeGlow = 0.6f;
        Transform heldOrb, stompMark, heldStone;
        float mimicPrevX;
        float mimicAmber; // la copia: how much of the golem's amber runs through his veins (the read)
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
        /// <summary>What the golem used (ZoneGame's record): la copia reads it (jefes-mecanicas.md N2).</summary>
        public HeroAbilityTrack Track { set { if (brain != null) brain.Track = value; } }
        /// <summary>The mind (QA logs).</summary>
        public ShadowBrain Brain => brain;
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
            brain.LavaMarked += OnLavaMarked;
            brain.PhaseShifted += OnPhaseShifted;
            brain.Mimicked += OnMimicked;
            brain.MimicStomped += OnMimicStomped;
            brain.MimicCrashed += OnMimicCrashed;
            brain.MimicThrown += OnMimicThrown;
            brain.MimicPurified += OnMimicPurified;
            brain.Staggered += OnStaggered;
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
            // the lunge's crack: a saturated violet ramp (a pale or over-bright one turns pink under the Núcleo's warm
            // light, like the eyes) and the seam of light inside it, the corruption's own glow, deeper and stronger
            // (the corruption's violet pushed toward blue, so that after the warm grade it lands on violet, not pink)
            // and kept deep: a bright one is washed warm too
            crack = Mat("0c0630", "24127a", "3a20b8", "5236e0"); crack.SetColor("_Emission", NucleoPalette.Hex("3a1cff") * 0.8f);
            seam = Mat("1a0c60", "3a20c0", "5a3cf0", "7458ff"); seam.SetColor("_Emission", NucleoPalette.Hex("5030ff") * 1.3f);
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
            anim = ShadowAnim.Load();
            prevX = brain.X; prevFacing = brain.Facing;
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
            if (brain.Deflects) { crowd?.Clang(brain.X, floorY + cfg.height * 0.45f, punchFacing, brain.IsShifting ? "phase shift" : "composed"); return BossBlow.Deflected; }
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.BossBlowDamage(cfg.punchDamage) : cfg.punchDamage;
            bool beaten = brain.Hit(dmg);
            crowd?.NoteHit();
            zg?.NotePunchLanded();
            flash = 0.12f;
            flinchAt = life; flinchSide = punchFacing == -brain.Facing ? 1 : -1; // from the front he is knocked back
            var at = new Vector3(brain.X - punchFacing * cfg.bodyWidth * 0.4f, floorY + brain.Lift + Mathf.Min(1.6f, cfg.height * 0.3f), 0f);
            game.Fx.Play("punch-hit", at, 1.1f, punchFacing < 0, -1.3f);
            Debug.Log($"[Shadow] {(zg != null && zg.StompHitResolving ? "stomped" : "punched")} -{dmg:F2} health={brain.Health:F2} state={brain.State}");
            if (beaten) BeginDefeat();
            return BossBlow.Hit;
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
                // deep enough to reach under the Shadow's feet (Z, behind the hero's plane): with the old 2.8 m it stood
                // on nothing over the pit and looked afloat from the start (roadmap 0o.1)
                m.transform.localPosition = new Vector3(0f, 0f, SlabDepth * 0.5f - 1.4f);
                m.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(9100 + k, new Vector3(s1 - s0 + 0.08f, 1.05f, SlabDepth), 1, 0.05f);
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
            if (heldStone != null) Destroy(heldStone.gameObject);
            heldOrb = null; stompMark = null; heldStone = null;
            ClearChargeLine();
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
            bool mimicOpen = brain.State is ShadowState.MimicExposed or ShadowState.MimicStagger; // la copia's opening is the player's
            if (!crowd.Tick(dt, brain.X, floorY + brain.Lift, (brain.State == ShadowState.Walk || brain.IsRecovering) && !mimicOpen) || brain.IsRecovering) brain.Tick(dt, hero.x); // his answer eats into a punish window, never into a walk
            var st = brain.State;
            if (st != lastState) OnEnter(st);
            lastState = st;
            if (BossHazards.Active) PilotReport(st);

            float k = brain.TelegraphProgress, g = 0f;
            float rec = brain.IsRecovering ? Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.RecoverTime)) : 0f;
            // roadmap 0ai: key poses (Resources/sombra-anim.json, the golem's own format) on the brain's clocks: every move
            // is anticipation, action and follow-through; the idle life, the feet and the tremble go on top
            var p = StoneGiant.GiantPose.Idle;
            float calm = 0f, shake = 0f;
            bool snappy = false, stepFeet = false;
            switch (st)
            {
                case ShadowState.Dormant when IntroRoar > 0f:
                    // the intro: it coils down, then uncurls into the roar, arms flung up and wide, head back
                    anim.Play(ref p, "sIntro", IntroRoar);
                    g = Mathf.SmoothStep(0f, 1f, IntroRoar);
                    if (IntroRoar > 0.42f) shake = 0.03f * (1f - IntroRoar);
                    break;
                case ShadowState.Dormant:
                    // waiting, hunched, the head down: the player's rest curl, half way
                    anim.Add(ref p, "sHunch"); calm = 1f;
                    break;
                case ShadowState.Walk:
                    // stalking: shoulders forward, head low; real steps (the golem's foot planner) carry him
                    anim.Add(ref p, "sStalk"); calm = 1f; stepFeet = true;
                    break;
                case ShadowState.Shift:
                {
                    // the roar: a coil, then arms flung up and wide while the corruption grows out of him
                    float u = brain.StateTime / Mathf.Max(0.1f, cfg.phaseShiftTime);
                    anim.Play(ref p, "sShift", u);
                    g = 1f; if (u > 0.2f && u < 0.8f) shake = 0.035f;
                    break;
                }
                case ShadowState.PunchTelegraph:
                    // coil, then the fist cocked back high, the weight on the back foot; it shudders on the last beat
                    anim.Play(ref p, "sPunchTell", k);
                    g = 0.3f + 0.7f * k; shake = Tremble(k, 0.75f, 0.025f);
                    Sparks(0.2f - 0.1f * k, HandWorld(p.frontHand));
                    break;
                case ShadowState.Punch:
                    // the hook at the hero's height: hips and shoulder through, a step in
                    anim.Play(ref p, "sPunchHit", brain.StateTime / Mathf.Max(0.05f, cfg.punchActive));
                    snappy = true; g = 1f;
                    if (ShadowRules.Touches(brain.PunchX, floorY, cfg.punchWidth, cfg.punchHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.punchHearts, cfg.damage));
                    break;
                case ShadowState.PunchRecover:
                    // carried through into the floor (the punish window), then pulled back
                    anim.Play(ref p, "sPunchRecover", rec);
                    if (rec > 0.1f && rec < 0.55f) p.crouch += Mathf.Sin(life * 9f) * 0.012f; // heaving
                    if (brain.StateTime < 0.06f && ShadowRules.Touches(brain.PunchX, floorY, cfg.punchWidth, cfg.punchHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.punchHearts, cfg.damage));
                    break;
                case ShadowState.StompTelegraph:
                    // the jump's load: dip, arms swung back, eyes on the marked spot
                    anim.Play(ref p, "sStompTell", k);
                    g = 0.3f + 0.7f * k; shake = Tremble(k, 0.7f, 0.025f);
                    break;
                case ShadowState.StompAir:
                {
                    // launch (arms thrown up), knees tucked at the top, then plumb, feet first
                    float a = brain.StateTime / Mathf.Max(0.05f, cfg.stompAir);
                    anim.Play(ref p, "sStompAir", a);
                    snappy = true; g = 1f;
                    if (a > 0.8f && ShadowRules.Touches(brain.X, floorY + brain.Lift, cfg.stompWidth, cfg.stompHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.stompHearts, cfg.damage));
                    break;
                }
                case ShadowState.StompRecover:
                    // the heavy landing: hips dropped onto bent knees, hands to the floor, then the push up
                    anim.Play(ref p, "sStompRecover", rec);
                    if (brain.StateTime < 0.06f && ShadowRules.Touches(brain.X, floorY, cfg.stompWidth, cfg.stompHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.stompHearts, cfg.damage));
                    break;
                case ShadowState.ChargeTelegraph:
                {
                    // rears up, then digs in: shoulder down, head forward, the back foot pawing the floor
                    anim.Play(ref p, "sChargeTell", k);
                    float dig = Mathf.Clamp01((k - 0.45f) / 0.3f), paw = Mathf.Sin(life * 22f);
                    p.nearFoot += new Vector2(paw * 0.14f * dig, Mathf.Max(0f, paw) * 0.1f * dig);
                    g = 0.3f + 0.7f * k; shake = Tremble(k, 0.7f, 0.02f);
                    Scrape(0.16f - 0.08f * k);
                    break;
                }
                case ShadowState.Charge:
                    // the golem's ram, at a run: strides from the foot planner under a driving shoulder
                    anim.Add(ref p, "sChargeRun"); stepFeet = true;
                    snappy = true; g = 1f;
                    fxT -= dt;
                    if (fxT <= 0f) { fxT = 0.14f; game.Fx.Play("dust-poof", new Vector3(brain.X - brain.Facing * 1f, floorY, 0f), 1f, brain.Facing > 0, -1.1f); }
                    if (ShadowRules.Touches(brain.X + brain.Facing * 0.3f, floorY, cfg.bodyWidth, cfg.chargeHurtHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.chargeHearts, cfg.damage));
                    break;
                case ShadowState.ChargeRecover:
                    // a skid on a planted front foot, or the wall: thrown back off it, slumped and swaying
                    anim.Play(ref p, brain.ChargeCrash ? "sChargeCrash" : "sChargeSkid", rec);
                    if (brain.ChargeCrash) { float sw = Mathf.Sin(life * 5f) * (1f - rec); p.lean += 4f * sw; p.headYaw += 8f * sw; }
                    fxT -= dt;
                    if (brain.ChargeCrash && fxT <= 0f && rec < 0.8f) { fxT = 0.25f; game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(life * 9f) * 0.9f, cfg.height + 0.2f, 0f), 0.7f, Mathf.Cos(life * 9f) > 0f, -1.3f); }
                    break;
                case ShadowState.ThrowTelegraph:
                    // lanzar: the arm reaches overhead and cocks back, the other aims; a dark orb grows in the hand
                    anim.Play(ref p, "sThrowTell", k);
                    g = 0.3f + 0.7f * k; shake = Tremble(k, 0.8f, 0.02f);
                    HoldOrb(HandWorld(p.frontHand) + Vector3.up * 0.4f, 0.3f + 0.9f * k);
                    break;
                case ShadowState.ThrowRecover:
                {
                    // the release: hips and shoulder through, a step in, the arm whipping down across
                    anim.Play(ref p, "sThrowRecover", rec);
                    if (brain.StateTime >= 0.15f && heldOrb != null) { Destroy(heldOrb.gameObject); heldOrb = null; }
                    break;
                }
                case ShadowState.LavaTelegraph:
                    // roadmap 0ai: coils over his fists, then throws both arms up at the vault, head back (it answers with lava)
                    anim.Play(ref p, "sLavaTell", k);
                    g = 0.3f + 0.7f * k;
                    break;
                case ShadowState.LavaRecover:
                {
                    // arms held up while the columns warn and fall (straining, shaking), then swung down
                    float end = cfg.lavaWarn + cfg.lavaFall + cfg.lavaActive;
                    float back = Mathf.Clamp01((brain.StateTime - end) / Mathf.Max(0.1f, brain.RecoverTime - end));
                    anim.Play(ref p, "sLavaBack", back);
                    if (back <= 0f) { float q = Mathf.Sin(life * 31f) * 0.02f; p.frontShoulder.y += q; p.backShoulder.y -= q; shake = 0.012f; }
                    g = 1f - back;
                    break;
                }
                case ShadowState.FloorTelegraph:
                    // both fists up over his head, on his toes, then down into the floor on the last beat
                    anim.Play(ref p, "sFloorTell", k);
                    g = 0.3f + 0.7f * k; if (k > 0.45f && k < 0.8f) shake = 0.02f;
                    break;
                case ShadowState.FloorRecover:
                {
                    // fists in the floor while the corruption runs out through it, heaving; then it pulls them out
                    float end = cfg.floorWarn + cfg.floorActive;
                    float back = Mathf.Clamp01((brain.StateTime - end) / Mathf.Max(0.1f, brain.RecoverTime - end));
                    anim.Play(ref p, "sFloorBack", back);
                    if (back <= 0f) p.crouch += Mathf.Sin(life * 14f) * 0.015f;
                    g = brain.StateTime < end ? 0.7f + 0.3f * Mathf.Sin(life * 12f) : 0f;
                    break;
                }
            }
            if (st is ShadowState.MimicRead or ShadowState.MimicTelegraph or ShadowState.MimicActive or ShadowState.MimicExposed or ShadowState.MimicStagger)
                MimicPose(st, ref p, ref g, ref snappy, ref shake, ref stepFeet, dt, rec);
            else mimicAmber = Mathf.MoveTowards(mimicAmber, 0f, dt * 4f);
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
            if (!brain.IsActive && !brain.IsTelegraph && st != ShadowState.PunchRecover && st != ShadowState.StompRecover && st != ShadowState.MimicExposed) hitThisAttack = false;
            if (brain.IsTelegraph) hitThisAttack = false;
            if (!brain.IsTelegraph && st != ShadowState.ThrowRecover && heldOrb != null) { Destroy(heldOrb.gameObject); heldOrb = null; }
            bool mimicStomp = brain.Mimic == MimicMove.Stomp && st is ShadowState.MimicRead or ShadowState.MimicTelegraph or ShadowState.MimicActive;
            if (stompMark != null && st != ShadowState.StompTelegraph && st != ShadowState.StompAir && !mimicStomp) { Destroy(stompMark.gameObject); stompMark = null; }
            if (mimicStomp && stompMark != null) stompMark.position = new Vector3(brain.MimicStompX, floorY, -0.1f);
            if (heldStone != null && !(brain.Mimic == MimicMove.Throw && st is ShadowState.MimicRead or ShadowState.MimicTelegraph)) { Destroy(heldStone.gameObject); heldStone = null; }
            if (stompMark != null) PulseMark(stompMark, k);
            if (chargeLine != null && !(brain.Mimic == MimicMove.Charge && st is ShadowState.MimicTelegraph or ShadowState.MimicActive)) ClearChargeLine();

            Layers(ref p, st, hero, calm, stepFeet, dt);
            // clean transitions: each new state crossfades from the pose on screen (short for the tells and the hits, so
            // nothing is late), then a light spring takes the last edge off
            if (st != xState) { xState = st; xFrom = shown; xT = 0f; xDur = XFade(st); }
            if (xT < xDur) { p = StoneGiant.GiantPose.Lerp(xFrom, p, Ease.Apply("out", xT / xDur)); xT += dt; }
            float b = 1f - Mathf.Exp(-dt * (snappy ? 70f : 32f));
            shown = StoneGiant.GiantPose.Lerp(shown, p, b);
            body.Apply(shown);
            Face(brain.Facing);
            bool low = st == ShadowState.StompTelegraph || st == ShadowState.FloorRecover
                || (st is ShadowState.MimicTelegraph or ShadowState.MimicExposed && brain.Mimic is MimicMove.Stomp or MimicMove.Purify);
            SetCollider(st == ShadowState.Charge ? cfg.chargeHurtHeight + 0.6f : st == ShadowState.MimicActive && brain.Mimic == MimicMove.Charge ? cfg.mimicChargeHurtHeight : low ? cfg.height * 0.75f : cfg.height);
            // a shudder on the last beat of a tell is the whole body moving (translation only, never a scale)
            transform.position = new Vector3(brain.X + Mathf.Sin(life * 83f) * shake, floorY + brain.Lift, Z);
            crystalGrow = Mathf.MoveTowards(crystalGrow, CrystalSize(brain.ShownPhase), dt * 0.6f);
            foreach (var t in crystals) if (t != null) t.localScale = Vector3.one * crystalGrow;
            Glow(g);
            Drip(dt);
            if (brain.ShownPhase >= 3) Fragment(dt);
        }

        // ------------------------------------------------------------------ animation layers (roadmap 0ai)
        ShadowAnim anim;
        readonly FootPlanner feet = new();
        StoneGiant.GiantPose xFrom;
        ShadowState xState = ShadowState.Dormant;
        float xT, xDur, prevX, moveW, turnT = -1f, flinchAt = -10f, burstT = -1f;
        int prevFacing, flinchSide = 1;

        /// <summary>Crossfade into a state (s): quick into the tells and the blows, slower back into the walk.</summary>
        static float XFade(ShadowState s) => s switch
        {
            ShadowState.Punch or ShadowState.StompAir or ShadowState.Charge or ShadowState.MimicActive => 0.04f,
            ShadowState.PunchRecover or ShadowState.StompRecover or ShadowState.ChargeRecover or ShadowState.ThrowRecover
                or ShadowState.FloorRecover or ShadowState.LavaRecover or ShadowState.MimicExposed or ShadowState.MimicStagger => 0.06f,
            ShadowState.Walk or ShadowState.Dormant => 0.2f,
            _ => 0.09f,
        };

        /// <summary>The shudder of a tell's last beat: 0 until <paramref name="from"/>, growing to <paramref name="amp"/>
        /// metres at its end.</summary>
        static float Tremble(float k, float from, float amp) => k <= from ? 0f : amp * (k - from) / Mathf.Max(0.01f, 1f - from);

        // On top of the key pose: real steps (the golem's foot planner: planted feet, no sliding), the stride's bob,
        // arm swing and hip twist, breath and gaze when calm, a flinch when a blow lands, and the turnaround.
        void Layers(ref StoneGiant.GiantPose p, ShadowState st, Vector3 hero, float calm, bool stepFeet, float dt)
        {
            var L = GiantController.AnimConfig.loco;
            float s = Mathf.Max(0.1f, cfg.height / 2.7f);
            float vx = dt > 0f ? (brain.X - prevX) / dt : 0f; prevX = brain.X;
            if (brain.Facing != prevFacing)
            {
                if (prevFacing != 0) { feet.Mirror(); turnT = 0f; }
                prevFacing = brain.Facing;
            }
            bool grounded = brain.Lift < 0.02f;
            float vf = stepFeet ? vx * brain.Facing / s : 0f;
            if (grounded)
            {
                feet.Step(dt, vf, L);
                moveW = Mathf.MoveTowards(moveW, stepFeet && Mathf.Abs(vf) > L.moveThreshold ? 1f : 0f, dt * 6f);
                float r = feet.RunBlend, ph = feet.Phase, m = moveW;
                float bob = Mathf.Lerp(L.bobWalk, L.bobRun, r) * m * (0.5f + 0.5f * Mathf.Cos(4f * Mathf.PI * (ph - 0.08f)));
                p.crouch -= bob * 1.4f; // heavier than the golem: the hips sink on every plant
                p.headPitch += bob * L.headBob;
                float arm = Mathf.Lerp(L.armWalk, L.armRun, r) * m * (st == ShadowState.Walk ? 1f : 0.35f), a = Mathf.Cos(2f * Mathf.PI * (ph - L.armLag));
                p.frontHand += new Vector2(-arm * a, 0.3f * arm * Mathf.Max(0f, -a));
                p.backHand += new Vector2(arm * a, 0.3f * arm * Mathf.Max(0f, a));
                p.twist += L.twist * 1.3f * m * -a;
                p.nearFoot += feet.Offset2(0); p.farFoot += feet.Offset2(1);
                p.nearToe += feet.feet[0].toe; p.farToe += feet.feet[1].toe;
                if (feet.TouchedDown != 0 && m > 0.3f)
                {
                    // each footfall kicks up dust under the foot that landed
                    int i = (feet.TouchedDown & 1) != 0 ? 0 : 1;
                    float fx = brain.X + brain.Facing * feet.feet[i].x * s;
                    game.Fx.Play("dust-poof", new Vector3(fx, floorY, 0f), st == ShadowState.Walk ? 0.7f : 1f, brain.Facing < 0, -1.1f);
                }
            }
            else feet.Land(feet.restX[0], feet.restX[1]);
            // breath (shoulders, hips and head) and the gaze on the golem, when nothing else is going on
            if (calm > 0f)
            {
                float br = Mathf.Sin(life * 1.6f);
                p.frontShoulder.y += 0.035f * br * calm; p.backShoulder.y += 0.035f * br * calm;
                p.crouch += 0.018f * br * calm; p.headPitch -= 2.5f * br * calm;
                p.frontHand.y += 0.03f * br * calm; p.backHand.y += 0.03f * br * calm;
            }
            if (calm > 0f || brain.IsTelegraph)
            {
                float dy = hero.y + 1f - (floorY + cfg.height * 0.8f), dx = Mathf.Max(1f, Mathf.Abs(hero.x - brain.X));
                float look = Mathf.Clamp(-Mathf.Atan2(dy, dx) * Mathf.Rad2Deg * 0.45f, -8f, 14f);
                p.headPitch += look * (calm > 0f ? calm : 0.5f);
            }
            // a blow that lands: a short flinch on top of what he is doing (never during a tell: the tell stays readable)
            float fl = ShadowAnim.Pulse(life - flinchAt, 0.05f, 0.32f);
            if (fl > 0f && !brain.IsTelegraph && !brain.IsActive) anim.Add(ref p, "sFlinch", fl * 0.9f * flinchSide);
            // the turnaround: the mirror flips at once, the chest swings in from the camera side
            if (turnT >= 0f)
            {
                turnT += dt;
                float u = turnT / 0.16f;
                if (u >= 1f) turnT = -1f; else p.turn -= 55f * (1f - Ease.Apply("out", u));
            }
        }

        /// <summary>The copied embestida's hurt box: his leaning body, ahead of his feet.</summary>
        Rect LungeBox() => LungeBoxAt(brain.X);
        Rect LungeBoxAt(float x) => new(x + brain.Facing * cfg.mimicChargeHurtAhead - cfg.mimicChargeHurtWidth * 0.5f, floorY, cfg.mimicChargeHurtWidth, cfg.mimicChargeHurtHeight);
        /// <summary>Where the lunge's front stops (the end of the crack in the floor).</summary>
        float LungeFrontEnd => brain.MimicChargeEndX + brain.Facing * (cfg.mimicChargeHurtAhead + cfg.mimicChargeHurtWidth * 0.5f);

        // The crack that runs along the floor from his feet to where the lunge's front stops: violet slivers of the
        // corrupted floor, and a ridge of small crystals across its end (the "not past here"). It runs out from his feet
        // in the first part of the wind-up and pulses until he has passed.
        void ChargeLine(float k)
        {
            float from = brain.MimicChargeFromX + brain.Facing * 1.0f, to = LungeFrontEnd;
            float len = Mathf.Abs(to - from);
            if (chargeLine == null)
            {
                chargeLine = new GameObject("ShadowLungeLine").transform;
                chargeLine.position = new Vector3(from, floorY, -0.1f);
                linePieces.Clear();
                int n = Mathf.Max(4, Mathf.RoundToInt(len / 0.42f));
                for (int j = 0; j < n; j++)
                {
                    float d = (j + 0.5f) * len / n;
                    // slivers of violet crystal breaking up through the floor on both lips of the crack, jagged
                    var t = Put(chargeLine, j % 3 == 0 ? "rock_tallA" : j % 3 == 1 ? "rock_tallC" : "rock_tallB", new Vector3(0.42f, 0.3f + 0.14f * Mathf.Abs(Mathf.Sin(j * 1.9f)), 0.42f),
                        new Vector3(brain.Facing * d, 0f, (j % 2 == 0 ? -0.55f : -0.1f) + 0.08f * Mathf.Sin(j * 2.3f)), Quaternion.Euler(0f, 37f * j, brain.Facing * (6f + 8f * Mathf.Sin(j * 1.3f))), crack, true);
                    linePieces.Add((t, d));
                    // the seam: the crack's own light, a thin glowing split in the floor between the lips
                    t = Put(chargeLine, "Pebble_Round_2", new Vector3(len / n + 0.1f, 0.1f, 0.12f),
                        new Vector3(brain.Facing * d, 0f, -0.7f), Quaternion.Euler(0f, 4f * Mathf.Sin(j * 2.9f), 0f), seam, true);
                    linePieces.Add((t, d));
                }
                for (int j = 0; j < 3; j++)
                {
                    // the end: three short crystals across the line, leaning back toward him
                    var t = Put(chargeLine, j == 1 ? "rock_tallA" : "rock_tallC", new Vector3(0.42f, j == 1 ? 1.1f : 0.8f, 0.42f),
                        new Vector3(brain.Facing * len, 0f, -0.6f + 0.28f * j), Quaternion.Euler(0f, 37f * j, brain.Facing * 16f), crack, true);
                    linePieces.Add((t, len));
                }
            }
            float run = Mathf.Clamp01(k / 0.22f) * len; // it splits open fast, in the first beat of the wind-up
            float pulse = 0.75f + 0.25f * Mathf.Sin(life * 22f);
            float passed = (brain.X - brain.MimicChargeFromX) * brain.Facing + 1.0f; // under him already
            foreach (var (t, d) in linePieces)
            {
                if (t == null) continue;
                bool on = d <= run + 0.01f && (brain.State != ShadowState.MimicActive || d >= passed - 1.5f || d >= len - 0.01f);
                t.localScale = on ? new Vector3(1f, pulse, 1f) : Vector3.zero;
            }
        }

        void ClearChargeLine()
        {
            if (chargeLine != null) Destroy(chargeLine.gameObject);
            chargeLine = null; linePieces.Clear();
        }

        // The clash (rule 6): the golem's own embestida meeting his head-on during the lunge.
        bool TryClash(Rect box)
        {
            var giant = game.Giant;
            if (giant == null || giant.Motor.Action != GiantAction.Ram || giant.Motor.Facing != -brain.Facing) return false;
            var hero = HeroRect();
            float heroNear = brain.Facing > 0 ? hero.xMin : hero.xMax, front = brain.Facing > 0 ? box.xMax : box.xMin;
            float gap = (heroNear - front) * brain.Facing; // > 0: still ahead of his front
            if (gap > cfg.mimicClashReach) return false;
            if ((hero.center.x - brain.X) * brain.Facing < -cfg.bodyWidth * 0.5f) return false; // behind his back
            float at = front + brain.Facing * Mathf.Max(0f, gap) * 0.5f;
            Debug.Log($"[Shadow] clash at x={at:F1} gap={gap:F2} t={Time.time:F2}");
            bool beaten = brain.ClashHit();
            hitThisAttack = true;
            giant.Motor.Knockback(new Vector2(brain.Facing * cfg.mimicClashKnockX, cfg.mimicClashKnockY));
            game.HitStop(0.12f);
            game.Shake(0.5f);
            Sfx(cfg.mimicClashSound, cfg.mimicClashVolume);
            Sfx("ram", 0.8f);
            var c = new Vector3(at, floorY + 1.6f, 0f);
            game.Fx.Play("wall-break", c, 1.3f, brain.Facing < 0, -1.2f);
            game.Fx.Play("hit-spark", c + Vector3.up * 0.4f, 1.6f, false, -1.3f);
            game.Fx.Play("dust-poof", new Vector3(at, floorY, 0f), 1.4f, brain.Facing > 0, -1.1f);
            flash = 0.12f;
            ClearChargeLine();
            if (beaten) BeginDefeat();
            return true;
        }

        // ------------------------------------------------------------------ la copia (jefes-mecanicas.md N2)
        // His body copies the golem's own poses for the copied move (GiantController: the pisotón's curl, the ram, the
        // purifying slam), bigger and heavier: anticipation before each move, follow-through after it, never a held
        // frozen pose (every pose keeps moving with its own clock).
        void MimicPose(ShadowState st, ref StoneGiant.GiantPose p, ref float g, ref bool snappy, ref float shake, ref bool stepFeet, float dt, float rec)
        {
            float t = brain.StateTime;
            var m = brain.Mimic;
            float vx = dt > 0f ? (brain.X - mimicPrevX) / dt : 0f; mimicPrevX = brain.X;

            float target = st == ShadowState.MimicRead ? 1f : st == ShadowState.MimicTelegraph ? 1f - Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.05f, brain.MimicWindup)) : 0f;
            mimicAmber = Mathf.MoveTowards(mimicAmber, target, dt * (target > mimicAmber ? 12f : 4f));
            var rest = StoneGiant.GiantPose.Idle;
            switch (st)
            {
                case ShadowState.MimicRead:
                {
                    // the read: he straightens up to his full height, head up, arms opening, and the golem's light runs
                    // through his veins; a shiver as it goes in
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.05f, cfg.mimicRead)));
                    p = rest; anim.Add(ref p, "sMimicRead", a);
                    shake = 0.015f * a;
                    g = 0.5f + 0.5f * a;
                    break;
                }
                case ShadowState.MimicTelegraph:
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.05f, brain.MimicWindup)), e = Mathf.SmoothStep(0f, 1f, k);
                    g = 0.4f + 0.6f * k;
                    p = rest;
                    switch (m)
                    {
                        case MimicMove.Stomp:
                            // the golem's pisotón wind-up: curling into the stone, arms wrapped, sinking on his knees
                            anim.Add(ref p, "sMimicRead", 1f - e); anim.Add(ref p, "sCurl", e);
                            shake = Tremble(k, 0.6f, 0.02f);
                            break;
                        case MimicMove.Charge:
                        {
                            // the golem's embestida, his way: rears back, then digs in, the back foot pawing the floor,
                            // the whole body coiled and shaking. The crack runs out along his line.
                            anim.Play(ref p, "sChargeTell", Mathf.Max(k, 0.05f));
                            float dig = Mathf.Clamp01((k - 0.45f) / 0.3f), paw = Mathf.Sin(life * 24f);
                            p.nearFoot += new Vector2(paw * 0.14f * dig, Mathf.Max(0f, paw) * 0.1f * dig);
                            shake = Tremble(k, 0.6f, 0.025f);
                            Scrape(dig > 0.2f ? 0.11f : 0.3f);
                            ChargeLine(k);
                            break;
                        }
                        case MimicMove.Throw:
                        {
                            // he reaches over his shoulder, tears a crystal off his back and draws it back to throw
                            anim.Play(ref p, "sThrowTell", k);
                            if (k > 0.25f) HoldStone(HandWorld(p.frontHand) + Vector3.up * 0.3f, 0.4f + 0.6f * Mathf.Clamp01((k - 0.25f) / 0.75f));
                            break;
                        }
                        default:
                            // the golem's purifying slam, raised: both fists up, the light in his cracks gathering, rising
                            // on his toes at the end (the last beat before the fall)
                            anim.Add(ref p, "sMimicRead", 1f - e); anim.Add(ref p, "sSlamRaise", e);
                            shake = Tremble(k, 0.6f, 0.025f);
                            break;
                    }
                    break;
                }
                case ShadowState.MimicActive:
                    snappy = true; g = 1f;
                    p = rest;
                    switch (m)
                    {
                        case MimicMove.Stomp:
                        {
                            float rise = cfg.mimicStompRise, hang = cfg.mimicStompHang;
                            if (t < rise)
                            {
                                // the push off the floor stretches him (arms thrown up), then the knees come up
                                float a = t / Mathf.Max(0.05f, rise);
                                anim.Add(ref p, "sStompLaunch", 1f - Mathf.SmoothStep(0f, 1f, a)); anim.Add(ref p, "sCurlBall", Mathf.SmoothStep(0f, 1f, a));
                            }
                            else if (t < rise + hang)
                                anim.Add(ref p, "sCurlBall"); // balled up at the top, the stone the golem curls into
                            else
                            {
                                // plumb, feet first: the legs shoot down, the arms fly up behind the fall
                                anim.Add(ref p, "sStompDrop");
                                if (ShadowRules.Touches(brain.X, floorY + brain.Lift, cfg.stompWidth, cfg.stompHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.stompHearts, cfg.damage));
                            }
                            break;
                        }
                        case MimicMove.Charge:
                        {
                            // the golem's ram pose, bigger and deeper, real strides; over the last stretch the front foot
                            // plants and skids while the body is still thrown forward
                            float skid = Mathf.Clamp01(1f - Mathf.Abs(brain.MimicChargeEndX - brain.X) / Mathf.Max(0.1f, cfg.mimicChargeSkid));
                            if (brain.MimicChargeCrash) skid = 0f;
                            anim.Add(ref p, "sChargeRun", 1f - skid); anim.Add(ref p, "sChargeSkid", skid);
                            p.lean -= 8f * (1f - skid);
                            stepFeet = skid < 0.5f;
                            fxT -= dt;
                            if (fxT <= 0f) { fxT = skid > 0f ? 0.05f : 0.09f; game.Fx.Play("dust-poof", new Vector3(brain.X - brain.Facing * (skid > 0f ? -0.6f : 1.0f), floorY, 0f), skid > 0f ? 1.1f : 0.8f, brain.Facing > 0, -1.1f); }
                            ChargeLine(1f);
                            var box = LungeBox();
                            if (!hitThisAttack && !TryClash(box) && box.Overlaps(HeroRect())) Hurt(BossDamage.Hearts(cfg.chargeHearts, cfg.damage));
                            break;
                        }
                        case MimicMove.Throw:
                            // the whip: arm forward and down to a low release, the body following it
                            anim.Add(ref p, "sThrowRelease"); p.frontHand += new Vector2(0.3f, -1.2f);
                            break;
                        default:
                            // fists into the floor
                            anim.Add(ref p, "sSlamHit");
                            break;
                    }
                    break;
                case ShadowState.MimicExposed:
                {
                    // the opening: stuck in what he copied, then pulling himself out (the follow-through, eased)
                    float back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((rec - 0.6f) / 0.4f));
                    float heave = Mathf.Sin(life * 3f);
                    var q = rest;
                    switch (m)
                    {
                        case MimicMove.Stomp:
                        {
                            // legs sunk in the floor: the landing's full weight, hands on the floor, heaving
                            anim.Add(ref q, "sStompImpact"); q.crouch += 0.02f * heave; q.lean += 3f * heave;
                            if (t < 0.06f && ShadowRules.Touches(brain.X, floorY, cfg.stompWidth, cfg.stompHeight, HeroRect())) Hurt(BossDamage.Hearts(cfg.stompHearts, cfg.damage));
                            break;
                        }
                        case MimicMove.Charge when !brain.MimicChargeCrash:
                        {
                            // the run carries him on: he pitches forward onto his hands and knees and slides, then pushes up
                            float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.25f));
                            anim.Add(ref q, "sChargeRun", 1f - fall); anim.Add(ref q, "sSprawl", fall); q.lean += 2f * heave;
                            break;
                        }
                        case MimicMove.Charge:
                        {
                            // shoulder first into the wall: thrown back off it, then slumped and swaying, dazed
                            anim.Play(ref q, "sChargeCrash", Mathf.Min(0.8f, t / Mathf.Max(0.3f, brain.RecoverTime)));
                            float sw = Mathf.Sin(life * 5f) * (1f - back); q.lean += 5f * sw; q.headYaw += 10f * sw;
                            fxT -= dt;
                            if (fxT <= 0f && back < 0.5f) { fxT = 0.22f; game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(life * 9f) * 0.9f, cfg.height + 0.2f, 0f), 0.7f, Mathf.Cos(life * 9f) > 0f, -1.3f); }
                            break;
                        }
                        case MimicMove.Throw:
                            // the throw carries him forward onto his front foot; he rocks back
                            anim.Play(ref q, "sThrowRecover", Mathf.Lerp(0.1f, 0.6f, Mathf.Clamp01(t / 0.5f))); q.lean += 2f * Mathf.Sin(life * 4f);
                            break;
                        default:
                            // fists stuck in the floor while the corruption runs out of them; they come out with a heave
                            anim.Add(ref q, "sSlamHit"); q.crouch += 0.015f * heave;
                            break;
                    }
                    var up = rest; anim.Add(ref up, "sStalk");
                    p = StoneGiant.GiantPose.Lerp(q, up, back);
                    g = 0.25f * (1f - back);
                    break;
                }
                case ShadowState.MimicStagger:
                {
                    // his own crystal back into his chest: knocked back, then folded over it, trembling; he straightens
                    float back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((rec - 0.75f) / 0.25f));
                    var q = rest;
                    anim.Play(ref q, "sStagger", Mathf.Clamp01(t / 0.9f));
                    var up = rest; anim.Add(ref up, "sStalk");
                    p = StoneGiant.GiantPose.Lerp(q, up, back);
                    shake = t > 0.3f ? 0.015f * (1f - back) : 0f;
                    g = 0.2f * (1f - back);
                    fxT -= dt;
                    if (fxT <= 0f && back < 0.5f && t > 0.35f) { fxT = 0.4f; game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(life * 11f) * 0.7f, cfg.height * 0.55f, 0f), 0.55f, Mathf.Cos(life * 7f) > 0f, -1.3f); }
                    break;
                }
            }
            if (st is ShadowState.MimicRead or ShadowState.MimicTelegraph && Mathf.Abs(vx) > 1f) stepFeet = true; // hopping back to make room: real steps
        }

        // The crystal torn off his back, held up in his hand during the copied lanzar's wind-up.
        void HoldStone(Vector3 at, float size)
        {
            if (heldStone == null) heldStone = Crystal(null, 1f);
            heldStone.position = new Vector3(at.x, at.y, -0.2f);
            heldStone.localScale = Vector3.one * size;
            heldStone.localRotation = Quaternion.Euler(0f, 0f, 30f + Mathf.Sin(life * 20f) * 6f);
        }

        // One of his back crystals, loose: a violet crystal with a dark stone foot.
        Transform Crystal(Transform parent, float size)
        {
            var t = new GameObject("MimicCrystal").transform;
            t.SetParent(parent, false);
            t.localScale = Vector3.one * size;
            Put(t, "rock_tallB", new Vector3(0.5f, 1.15f, 0.5f), Vector3.zero, Quaternion.identity, crystal);
            Put(t, "Rock_Medium_2", new Vector3(0.55f, 0.35f, 0.5f), new Vector3(0f, -0.5f, 0f), Quaternion.identity, shadeDark);
            return t;
        }

        // What the QA fight pilot reads during a copy.
        void MimicReport(int f, ShadowState st)
        {
            float left = st == ShadowState.MimicRead ? Mathf.Max(0f, cfg.mimicRead - brain.StateTime) + brain.MimicWindup
                : st == ShadowState.MimicTelegraph ? Mathf.Max(0f, brain.MimicWindup - brain.StateTime) : 0f;
            switch (brain.Mimic)
            {
                case MimicMove.Stomp:
                {
                    float air = brain.MimicStompAir, until = st == ShadowState.MimicActive ? Mathf.Max(0f, air - brain.StateTime) : left + air;
                    BossHazards.Report(f, 40, new Rect(brain.MimicStompX - cfg.stompWidth * 0.5f, floorY, cfg.stompWidth, cfg.stompHeight + 1f), Mathf.Max(0f, until - 0.2f), 0.3f);
                    foreach (int dir in new[] { -1, 1 })
                        BossHazards.Report(f, dir > 0 ? 42 : 41, new Rect(brain.MimicStompX + dir * cfg.stompWidth * 0.5f - cfg.mimicWaveWidth * 0.5f, floorY, cfg.mimicWaveWidth, cfg.mimicWaveHeight),
                            until, 0.1f, dir * cfg.mimicWaveSpeed, float.NaN, true);
                    break;
                }
                case MimicMove.Charge:
                {
                    // the marked line to where the lunge's front stops: leave it (or meet him in it). It is reported from
                    // a little behind his back, so the pilot backs out past the end instead of walking under him
                    float rear = brain.X - brain.Facing * (cfg.bodyWidth * 0.5f + 2.5f), end = LungeFrontEnd;
                    if (st == ShadowState.MimicRead) end = game.PlayerPosition.x + brain.Facing * cfg.mimicChargePast; // still aiming: at the golem
                    BossHazards.Report(f, 43, new Rect(Mathf.Min(rear, end), floorY, Mathf.Abs(end - rear), cfg.mimicChargeHurtHeight), left, st == ShadowState.MimicActive ? 0.3f : 0.6f);
                    if (st != ShadowState.MimicRead) BossHazards.Clash(f, brain.MimicCount, brain.Facing > 0 ? LungeBox().xMax : LungeBox().xMin, brain.Facing, st == ShadowState.MimicActive, left);
                    break;
                }
                case MimicMove.Purify:
                {
                    float r = cfg.bodyWidth * 0.5f + cfg.mimicPurifyReach;
                    if (st != ShadowState.MimicActive || brain.StateTime < brain.MimicPurifyTime)
                        BossHazards.Report(f, 44, new Rect(brain.X - r, floorY, 2f * r, cfg.mimicPurifyHeight), left, cfg.mimicPurifyActive + 0.2f);
                    break;
                }
            }
        }

        void OnMimicked(MimicMove m, HeroAbility from)
        {
            Debug.Log($"[Shadow] mimic {m} from={from} t={Time.time:F2} read={cfg.mimicRead:F2} windup={brain.MimicWindup:F2} n={brain.MimicCount}");
            Sfx(cfg.mimicTellSound, cfg.mimicTellVolume);
            // the golem's own sound of that ability, coming back out of him
            string echo = m switch { MimicMove.Stomp => cfg.mimicEchoStomp, MimicMove.Charge => cfg.mimicEchoCharge, MimicMove.Throw => cfg.mimicEchoThrow, _ => cfg.mimicEchoPurify };
            Sfx(echo, cfg.mimicEchoVolume);
            game.Shake(0.06f);
            if (m == MimicMove.Stomp)
            {
                if (stompMark != null) Destroy(stompMark.gameObject);
                stompMark = Mark(brain.MimicStompX, cfg.stompWidth);
            }
        }

        void OnMimicStomped(float x)
        {
            Debug.Log($"[Shadow] mimic stomp landed x={x:F1} t={Time.time:F2}");
            game.Shake(0.45f);
            Sfx(cfg.stompSound, cfg.stompVolume);
            game.Fx.Play("heavy-landing", new Vector3(x, floorY, 0f), 2.4f, false, -1.1f);
            game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1.6f, false, -1.1f);
            Waves(x, cfg.mimicWaveWidth, cfg.mimicWaveHeight, cfg.mimicWaveSpeed, cfg.mimicWaveRange);
        }

        void OnMimicCrashed(float x)
        {
            if (!brain.MimicChargeCrash)
            {
                // no brakes: he trips over his own run and ploughs into the floor
                Debug.Log($"[Shadow] mimic charge stumbled x={x:F1} t={Time.time:F2}");
                game.Shake(0.3f); Sfx(cfg.stompSound, cfg.stompVolume * 0.7f);
                game.Fx.Play("heavy-landing", new Vector3(x + brain.Facing * 1.2f, floorY, 0f), 1.8f, brain.Facing < 0, -1.1f);
                return;
            }
            Debug.Log($"[Shadow] mimic charge hit the wall x={x:F1} t={Time.time:F2}");
            game.Shake(0.45f); Sfx(cfg.crashSound, cfg.crashVolume);
            var at = new Vector3(x + brain.Facing * cfg.bodyWidth * 0.6f, floorY + 2.5f, 0f);
            game.Fx.Play("wall-break", at, 1.6f, brain.Facing < 0, -1.2f);
            game.Fx.Play("wall-break", at + Vector3.up * 1.5f, 1.2f, brain.Facing > 0, -1.2f);
        }

        void OnMimicThrown(float heroX)
        {
            // it leaves his hand low at the end of the whip (a side-arm throw), so it flies nearly flat at the golem's
            // chest (never a drop from overhead that the punch cannot meet)
            var from = HandWorld(new Vector2(2.0f, -0.55f));
            from.z = 0f;
            var hero = game.PlayerBounds.center;
            // with no room to hop back (a wall or the pit behind him) he lets go early: the crystal always has a run of
            // at least ~2.5 m to be met by a punch
            float side = Mathf.Sign(heroX - brain.X);
            if (side != 0f && (heroX - from.x) * side < 2.5f) from.x = heroX - side * 2.5f;
            if ((from.x - brain.X) * side < 0f) from.x = brain.X;
            var to = new Vector2(heroX, hero.y);
            Debug.Log($"[Shadow] mimic throw from=({from.x:F1},{from.y:F1}) to=({to.x:F1},{to.y:F1}) t={Time.time:F2}");
            Sfx(cfg.throwSound, cfg.throwVolume);
            var go = new GameObject("MimicStone");
            go.transform.position = from;
            var c = Crystal(go.transform, 0.9f);
            var stone = go.AddComponent<ShadowMimicStone>();
            stone.Init(game, this, c, from, to, cfg, floorY, minX - 1f, maxX + 1f, glow);
            live.Add(go);
        }

        /// <summary>His copied crystal came back into him (punched back by the golem): the stagger.</summary>
        public void StoneReturned(Vector3 at)
        {
            if (Defeated || brain == null) return;
            // one clean beat: the crystal breaks on his chest in a few shards and his body flashes briefly (kept small:
            // at point-blank the punch's own spark is still on screen)
            game.Fx.Play("wall-break", at, 0.75f, brain.Facing < 0, -1.2f);
            flash = 0.08f;
            bool beaten = brain.ReflectHit();
            Debug.Log($"[Shadow] crystal returned health={brain.Health:F2} state={brain.State} t={Time.time:F2}");
            if (beaten) BeginDefeat();
        }

        /// <summary>Where the crystal punched back flies to (his chest, on the hero's plane).</summary>
        public Vector3 Chest => new(brain != null ? brain.X : transform.position.x, floorY + (brain != null ? brain.Lift : 0f) + cfg.height * 0.55f, 0f);

        void OnMimicPurified(float x)
        {
            Debug.Log($"[Shadow] mimic purify x={x:F1} t={Time.time:F2}");
            game.Shake(0.35f); Sfx(cfg.floorSound, cfg.floorVolume);
            game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1.6f, false, -1.1f);
            float half = cfg.bodyWidth * 0.5f;
            foreach (int dir in new[] { -1, 1 })
            {
                var go = new GameObject("MimicPurify");
                go.transform.position = new Vector3(x + dir * half, floorY, 0f);
                int n = Mathf.Max(4, Mathf.RoundToInt(cfg.mimicPurifyReach / 0.55f));
                var spikes = new List<Transform>();
                for (int j = 0; j < n; j++)
                {
                    float d = (j + 0.5f) * cfg.mimicPurifyReach / n;
                    // taller near him, lower at the far end; leaning away from him, the crystals of the corrupted floor
                    float h = cfg.mimicPurifyHeight * Mathf.Lerp(1f, 0.6f, d / cfg.mimicPurifyReach) * (0.85f + 0.15f * Mathf.Abs(Mathf.Sin(j * 2.1f)));
                    var sp = Put(go.transform, j % 3 == 0 ? "rock_tallA" : j % 3 == 1 ? "rock_tallC" : "rock_tallB", new Vector3(0.5f, h, 0.5f),
                        new Vector3(dir * d, 0f, -0.25f + 0.2f * (j % 3)), Quaternion.Euler(0f, 31f * j, -dir * (10f + 6f * (j % 2))), crystal, true);
                    sp.localScale = new Vector3(1f, 0.01f, 1f);
                    spikes.Add(sp);
                }
                var burst = go.AddComponent<ShadowPurifyBurst>();
                burst.Init(game, dir, spikes, cfg.mimicPurifyReach, cfg.mimicPurifySpeed, cfg.mimicPurifyHeight, cfg.mimicPurifyActive, floorY, cfg.mimicPurifyHearts, cfg.spikesSound, cfg.spikesVolume);
                live.Add(go);
            }
        }

        void OnStaggered()
        {
            Debug.Log($"[Shadow] staggered t={Time.time:F2} for={brain.RecoverTime:F2} clash={brain.MimicClashed}");
            game.Shake(0.35f);
            Sfx(cfg.mimicStaggerSound, cfg.mimicStaggerVolume);
            crowd?.Cancel();
        }

        void Glow(float g)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(life * 3.1f), flick = 0.8f + 0.2f * Mathf.Sin(life * 38f);
            int ph = brain.ShownPhase;
            float veins = 0.5f + 0.12f * (ph - 1) + 0.35f * g + 0.4f * mimicAmber;
            // la copia: the golem's amber light runs through his veins at the read and the violet swallows it
            var crack = Color.Lerp(NucleoPalette.Hex("b040ff"), NucleoPalette.Hex("f5b45c"), mimicAmber);
            shade.SetColor("_CrackColor", crack); shadeDark.SetColor("_CrackColor", crack);
            shade.SetFloat("_CrackGlow", Mathf.Min(1f, veins)); shadeDark.SetFloat("_CrackGlow", Mathf.Min(1f, veins * 0.85f));
            crystal.SetColor("_Emission", NucleoPalette.Hex("6a20ff") * (1.3f + 1.4f * g * flick));
            eye.SetColor("_Emission", Color.Lerp(EyeCol, NucleoPalette.Hex("f5b45c"), mimicAmber * 0.7f) * (EyeGlow + 0.3f * g * flick + 0.5f * mimicAmber));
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
                case ShadowState.LavaTelegraph:
                    Debug.Log($"[Shadow] telegraph lava t={Time.time:F2} tel={brain.TelegraphTime:F2}");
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
            if (st is ShadowState.MimicRead or ShadowState.MimicTelegraph or ShadowState.MimicActive) MimicReport(f, st);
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
            Waves(x, cfg.shockWidth, cfg.shockHeight, cfg.shockSpeed, cfg.shockRange);
        }

        // One wave each way from a landing at x: a crest of corruption crystals running low along the floor.
        void Waves(float x, float w, float h, float speed, float range)
        {
            float half = cfg.stompWidth * 0.5f;
            foreach (int dir in new[] { -1, 1 })
            {
                var go = new GameObject("ShadowWave");
                go.transform.position = new Vector3(x + dir * half, floorY, 0f);
                Put(go.transform, "rock_tallC", new Vector3(w * 0.6f, h * 1.15f, 0.6f), new Vector3(dir * 0.15f, 0f, 0f), Quaternion.Euler(0f, 0f, -dir * 28f), crystal, true);
                Put(go.transform, "rock_tallA", new Vector3(w * 0.45f, h * 0.8f, 0.5f), new Vector3(-dir * 0.2f, 0f, 0.15f), Quaternion.Euler(0f, 40f, -dir * 15f), crystal, true);
                Put(go.transform, "Rock_Medium_2", new Vector3(w, h * 0.45f, 0.9f), new Vector3(-dir * 0.1f, 0f, 0.1f), Quaternion.identity, shadeDark, true);
                go.AddComponent<ForemanWave>().Init(game, dir, speed, range, w, h, cfg.damage, floorY, minX + 0.4f, maxX - 0.4f);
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

        // Roadmap 0ai/0ak: lava columns from the vault. The warning is the serpent crossing's language turned upright: one thin
        // broken line per column, a lightning strike's afterimage, palette steps only (ember, orange, pale gold), no halos.
        void OnLavaMarked(List<Vector2> cols)
        {
            Debug.Log($"[Shadow] lava {cols.Count} columns {string.Join(" ", cols.ConvertAll(c => $"{c.x:F1}-{c.y:F1}"))} t={Time.time:F2}");
            Sfx(cfg.lavaTellSound, cfg.lavaTellVolume);
            if (lavaMats == null)
            {
                lavaMats = new Material[LavaSteps.Length];
                for (int i = 0; i < LavaSteps.Length; i++)
                {
                    var m = game.NewToon(LavaSteps[i], LavaSteps[i], LavaSteps[Mathf.Min(LavaSteps.Length - 1, i + 1)], "ffe6b0");
                    m.SetFloat("_CorruptImmune", 1f);
                    // roadmap 0ak: lower than before so the three steps stay apart in the pour (it washed out to one pale gold)
                    m.SetColor("_Emission", NucleoPalette.Hex(LavaSteps[i]) * (0.5f + 0.3f * i));
                    lavaMats[i] = m;
                }
            }
            for (int i = 0; i < cols.Count; i++)
            {
                var c = cols[i];
                float cx = (c.x + c.y) * 0.5f;
                float top = floorY + 14f;
                if (Physics.Raycast(new Vector3(cx, floorY + cfg.height + 1f, 0f), Vector3.up, out var hit, 30f)) top = hit.point.y; // from over his head: the vault, not him
                var go = new GameObject("ShadowLava");
                go.transform.position = new Vector3(cx, floorY, 0f);
                var lava = go.AddComponent<ShadowLava>();
                lava.landSound = cfg.lavaSound; lava.landVolume = cfg.lavaVolume * (i == 0 ? 1f : 0.35f);
                lava.Init(game, lavaMats, c.y - c.x, floorY, top, cfg.lavaWarn, cfg.lavaFall, cfg.lavaActive, cfg.lavaHearts, i * 7 + (int)(Time.time * 10f));
                live.Add(go);
            }
        }
        static readonly string[] LavaSteps = { "c84a14", "ff7a24", "ffd08a" };
        Material[] lavaMats;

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
            // the corruption grows out of him: violet crystal shards burst off his back and shoulders in an irregular
            // spray and fall (no ring), with a puff of rock dust
            var top = transform.position + Vector3.up * cfg.height * 0.7f;
            top.z = -0.3f;
            for (int i = 0; i < 9; i++)
            {
                float a = 0.35f + 2.45f * ((i * 0.618f) % 1f), sp = 4.5f + 3.5f * Mathf.Abs(Mathf.Sin(i * 2.7f));
                var at = top + new Vector3(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.5f, 0f);
                var shard = Put(null, i % 3 == 0 ? "rock_tallA" : i % 3 == 1 ? "rock_tallC" : "rock_tallB",
                    new Vector3(0.22f, 0.55f + 0.25f * (i % 2), 0.22f) * (0.8f + 0.1f * phase), at, Quaternion.Euler(0f, 37f * i, a * Mathf.Rad2Deg - 90f), crystal, true);
                shard.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp + 2f, 0f), floorY);
                live.Add(shard.gameObject);
            }
            game.Fx.Play("wall-break", top, 1.1f, false, -1.2f);
        }

        // ------------------------------------------------------------------ defeat: the last roar, then it bursts
        // Roadmap 0ai (developer: "cuando muere... se encoge, por dios"): never a scale. Knocked back by the blow, it rears
        // to its full height in a last roar (arms flung wide, head back, on its toes) while the corruption in its veins
        // burns to warm light and it shudders; then the body bursts in the shared lilac explosion (BossBurst, on the
        // death beat's burst frame: ZoneGame calls OnBodyBurst) and its light flows to the core's door.
        void UpdateDefeat(float dt)
        {
            float t0 = defeatT; defeatT += dt;
            var warm = NucleoPalette.Hex("ffd890");
            float k = Mathf.Clamp01(defeatT / 0.6f);
            shade.SetColor("_CrackColor", Color.Lerp(NucleoPalette.Hex("e03cb4"), warm, k));
            shade.SetFloat("_CrackGlow", 1f); shadeDark.SetColor("_CrackColor", Color.Lerp(NucleoPalette.Hex("e03cb4"), warm, k)); shadeDark.SetFloat("_CrackGlow", 1f);
            // the body stays its own dark stone: only the veins and cracks turn to warm light (no tint of the whole body)
            shade.SetColor("_Emission", Color.black); shadeDark.SetColor("_Emission", Color.black);
            heart.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("e02cb0"), warm, k) * (1.5f + 2f * k));
            eye.SetColor("_Emission", warm * 2.5f); eyeHalo.SetColor("_Emission", warm * 1.2f);
            if (burstT < 0f)
            {
                var p = StoneGiant.GiantPose.Idle;
                anim.Play(ref p, "sDeath", defeatT);
                shown = StoneGiant.GiantPose.Lerp(shown, p, 1f - Mathf.Exp(-dt * 40f));
                body.Apply(shown);
                Face(brain.Facing);
                // the shudder grows until it bursts (translation only)
                float shudder = 0.02f + 0.05f * Mathf.Clamp01(defeatT / 0.6f);
                transform.position = new Vector3(brain.X + Mathf.Sin(defeatT * 83f) * shudder, floorY, Z);
                // light leaking out of the cracks as it strains
                fxT -= dt;
                if (defeatT > 0.15f && fxT <= 0f)
                {
                    fxT = 0.07f;
                    game.Fx.Play("hit-spark", transform.position + new Vector3(Mathf.Sin(defeatT * 23f) * cfg.bodyWidth * 0.4f, cfg.height * (0.4f + 0.45f * Mathf.Abs(Mathf.Sin(defeatT * 13f))), 0f), 0.6f, Mathf.Sin(defeatT * 7f) > 0f, -1.3f);
                }
                if (defeatT > 1.2f) BodyBurst(true); // no death beat reached us (a QA kill): burst on our own
            }
            else
            {
                // motes of light leave where the body was and flow to the core's door
                fxT -= dt;
                float since = defeatT - burstT;
                if (since < 1.8f && fxT <= 0f)
                {
                    fxT = 0.035f;
                    float h = cfg.height * (0.15f + 0.8f * Mathf.Abs(Mathf.Sin(defeatT * 11.3f)));
                    var at = transform.position + new Vector3(Mathf.Sin(defeatT * 17.1f) * cfg.bodyWidth * 0.5f, h, -0.3f);
                    var mote = Put(null, "Pebble_Round_1", Vector3.one * (0.3f + 0.18f * Mathf.Abs(Mathf.Sin(defeatT * 5f))), at, Quaternion.identity, glow).gameObject;
                    mote.AddComponent<ShadowMote>().Init(game, new Vector3(doorX, floorY + 1.6f, -0.3f), 1.6f + 0.5f * Mathf.Abs(Mathf.Sin(defeatT * 3.7f)), 2f + 3f * Mathf.Abs(Mathf.Cos(defeatT * 2.3f)));
                    live.Add(mote);
                }
            }
            if (t0 < cfg.defeatPurifyDelay && defeatT >= cfg.defeatPurifyDelay)
            {
                Debug.Log($"[Shadow] dissolved into light t={Time.time:F2}");
                game.OnBossDefeated();
            }
        }

        /// <inheritdoc/>
        public void OnBodyBurst() => BodyBurst(false);

        // The body comes apart at full size: its crystals fly off as debris, the rest is gone in the lilac burst.
        void BodyBurst(bool spawnBurst)
        {
            if (burstT >= 0f || defeatT < 0f) return;
            burstT = defeatT;
            if (spawnBurst) BossBurst.Spawn(game, Focus, Stage, gameObject, floorY);
            foreach (var b in burstOnDefeat)
            {
                if (b == null) continue;
                b.SetParent(null, true);
                float sx = Mathf.Sin(b.position.x * 7f + b.position.y);
                b.gameObject.AddComponent<ForemanDebris>().Init(new Vector3(sx * 4f, 6f + Mathf.Abs(sx) * 3.5f, 0f), floorY);
                live.Add(b.gameObject);
            }
            crystals.Clear();
            flip.gameObject.SetActive(false);
            game.Shake(0.3f);
            Sfx(cfg.shatterSound, cfg.shatterVolume);
            Debug.Log($"[Shadow] body burst t={Time.time:F2} defeatT={defeatT:F2}");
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

    /// <summary>A lava column of N2 (roadmap 0ai; look reworked in 0ak). The warning is the afterimage of a lightning
    /// strike over each column: one thin broken line from the floor to the top of the view (the vault is often above the
    /// camera), 1-2 low-res pixels wide, with faint hairlines beside it; it strikes bright for a few frames, settles to
    /// ember, then crackles faster and hotter (orange, then pale gold flickering in whole frames) until the drop. The
    /// column then pours from the vault: ragged strips of uneven width, each falling with its own lag and a drip ahead of
    /// it, banded in the three palette steps and scrolling downward (the flow); it splashes and spatters at the floor,
    /// pools there while it burns, then the pour's tail falls, the strips break up and an ember line lingers on the floor.
    /// Everything is texel-snapped, palette steps only (c84a14, ff7a24, ffd08a), hard changes, no halos. One mesh per
    /// column, one submesh per palette step (three draws). Gameplay (hazard report, hit, timing) is unchanged.</summary>
    public sealed class ShadowLava : MonoBehaviour
    {
        ZoneGame game; Material[] mats; float w, floor, top, warnT, fallT, activeT, t, tx; int damage, seed; bool hit, landed;
        Mesh mesh;
        readonly List<Vector3> vs = new List<Vector3>(256), ns = new List<Vector3>(256);
        readonly List<int>[] tris = { new List<int>(256), new List<int>(256), new List<int>(256) };
        float[] stripX; // strip edges, left to right (local x)
        const float Thin = 0.25f, Glow = 0.45f, ZLine = -0.35f, ZCol = -0.3f, ZDrop = -0.4f;
        const int MaxDrops = 40;
        readonly Vector2[] dp = new Vector2[MaxDrops], dv = new Vector2[MaxDrops];
        readonly float[] dl = new float[MaxDrops], dl0 = new float[MaxDrops];
        int dropN, dropSeq; float spatT;
        /// <summary>Clip and volume of the column landing.</summary>
        public string landSound = "sombra_floor"; public float landVolume = 0.8f;

        static float H(int i, int k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f, 1f);

        /// <summary>Starts the column.</summary>
        public void Init(ZoneGame zg, Material[] steps, float width, float floorY, float vaultY, float warnTime, float fallTime, float activeTime, int hearts, int seedN)
        {
            game = zg; mats = steps; w = width; floor = floorY; top = vaultY; warnT = warnTime; fallT = fallTime; activeT = activeTime; damage = hearts; seed = seedN;
            tx = zg.Fx != null && zg.Fx.Texel > 0.001f ? zg.Fx.Texel : 0.042f;
            mesh = new Mesh { name = "ShadowLava" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            // the strips of the pour: uneven widths (2 to 5 low-res pixels), so it never reads as a ruled block
            var xs = new List<float> { -w * 0.5f };
            for (int i = 0; xs[xs.Count - 1] < w * 0.5f - tx * 1.5f && i < 64; i++) xs.Add(Mathf.Min(w * 0.5f, xs[xs.Count - 1] + (2 + Mathf.Floor(H(seed + i, 8) * 4f)) * tx));
            xs[xs.Count - 1] = w * 0.5f;
            stripX = xs.ToArray();
        }

        float SnapX(float lx) { float cx = transform.position.x; return Mathf.Round((cx + lx) / tx) * tx - cx; }
        float SnapY(float ly) => Mathf.Round((floor + ly) / tx) * tx - floor;

        // A texel-snapped rectangle in the column's local space (x from its centre, y from the floor), in palette step s.
        void Q(float x0, float y0, float x1, float y1, float z, int s)
        {
            // both edges snap on their own (neighbouring strips share an edge: no one-pixel slits, which outline black)
            float a = SnapX(x0), b = Mathf.Max(a + tx, SnapX(x1));
            float c = SnapY(y0), d = SnapY(y1);
            if (d - c < tx * 0.5f) return;
            int v = vs.Count;
            vs.Add(new Vector3(a, c, z)); vs.Add(new Vector3(b, c, z)); vs.Add(new Vector3(b, d, z)); vs.Add(new Vector3(a, d, z));
            for (int i = 0; i < 4; i++) ns.Add(Vector3.back);
            var l = tris[Mathf.Clamp(s, 0, 2)];
            l.Add(v); l.Add(v + 2); l.Add(v + 1); l.Add(v); l.Add(v + 3); l.Add(v + 2); // both faces
            l.Add(v); l.Add(v + 1); l.Add(v + 2); l.Add(v); l.Add(v + 2); l.Add(v + 3);
        }

        // Top of what the camera sees at the play plane, from the floor (the vault is often above the screen).
        float ViewTop(float h)
        {
            var cam = game != null ? game.WorldCamera : null;
            if (cam == null) return Mathf.Min(h, 10.5f);
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 1f, 0f));
            float y = Mathf.Abs(ray.direction.z) > 1e-4f ? ray.GetPoint(-ray.origin.z / ray.direction.z).y : ray.origin.y;
            return Mathf.Clamp(y - floor + tx * 2f, 1f, h);
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            float h = top - floor;
            if (t < warnT + fallT + activeT) BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(transform.position.x - w * 0.5f, floor, w, h), Mathf.Max(0f, warnT + fallT - t), activeT);
            vs.Clear(); ns.Clear(); foreach (var l in tris) l.Clear();
            bool done = false;
            if (t < warnT) Warn(t / Mathf.Max(0.01f, warnT), h);
            else
            {
                float a = t - warnT;
                float fall = Mathf.Clamp01(a / Mathf.Max(0.01f, fallT));
                float thin = Mathf.Clamp01((a - fallT - activeT) / Thin);
                float len2 = h * fall;
                if (!landed && fall >= 1f)
                {
                    landed = true;
                    game.Shake(0.15f);
                    game.Fx.Play("heavy-landing", new Vector3(transform.position.x, floor, 0f), 0.9f, false, -1.1f);
                    Nucleo.Audio.NucleoAudio.Current?.Play(landSound, transform.position, landVolume);
                    Spatter(14, 1f);
                }
                if (!hit && a < fallT + activeT && thin <= 0f)
                {
                    var b = game.PlayerBounds;
                    float x0 = transform.position.x - w * 0.5f, x1 = transform.position.x + w * 0.5f;
                    if (b.max.x > x0 + 0.1f && b.min.x < x1 - 0.1f && b.max.y > top - len2) { hit = true; game.HurtPlayer(transform.position.x, damage); }
                }
                if (landed && thin < 0.6f) { spatT -= dt; if (spatT <= 0f) { spatT = 0.06f; Spatter(2, 0.6f); } }
                // the pour starts above the screen when the vault is high: the lines hold, hottest, until it shows
                if (fall < 1f && h * (1f - fall) > ViewTop(h) - tx) Warn(1f, h);
                Column(a, fall, thin, h);
                done = thin >= 1f && a >= fallT + activeT + Thin + Glow && dropN == 0;
            }
            Drops(dt);
            mesh.Clear();
            mesh.SetVertices(vs); mesh.SetNormals(ns);
            mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(tris[i], i, false);
            mesh.bounds = new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w + 6f, h + 2f, 2f));
            if (done) Destroy(gameObject);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        // The warning: a lightning strike's afterimage per column, floor to the top of the view.
        void Warn(float k, float h)
        {
            float vis = ViewTop(h);
            int step = k < 0.45f ? 0 : k < 0.8f ? 1 : 2;
            float strike = 0.08f + 0.12f * H(seed, 22); // when this column's line strikes (they do not all strike at once)
            float age = k * warnT - strike * warnT;
            if (age < 0f) return;
            bool flash = age < 0.07f; // the strike itself: a few frames of the brightest step, whole line
            // the crackle quickens toward the drop: the broken pieces re-roll 9 times a second at first, 28 at the end
            int ep = (int)(t * Mathf.Lerp(9f, 28f, k * k));
            int s = flash ? 2 : step;
            if (s == 2 && !flash && ((int)(t * 24f) + seed) % 3 == 0) s = 1; // the hot end flickers in whole frames
            float cx = (H(seed, 23) - 0.5f) * w * 0.2f;
            int core = s >= 1 || flash ? 2 : 1;
            float lit = flash ? 1f : 0.5f + 0.45f * k;
            Bolt(cx, core, s, lit, ep, vis, 0, k > 0.6f ? 2 : 1);
            // the hairlines: one texel, the dimmest step, sparse, a little apart on either side
            if (!flash && k > 0.15f)
            {
                int side = H(seed, 24) < 0.5f ? -1 : 1;
                Bolt(cx + side * (core + 2) * tx, 1, 0, 0.25f + 0.3f * k, ep, vis * (0.55f + 0.4f * k), 1, 1);
                if (k > 0.5f) Bolt(cx - side * (core + 3) * tx, 1, Mathf.Max(0, s - 1), 0.2f + 0.25f * k, ep + 7, vis * 0.8f, 2, 1);
            }
            // roadmap 0ak (developer, 2026-12-07: "que ocupe el mismo ancho, pero no ensanches el rayo"): the column's two
            // edges, each its own thin broken line (one texel, a step fainter than the core), set just inside the
            // footprint so that, with their kinks, they never stray past the hitbox's width; they strike a beat after
            // the core, so the core still reads first
            if (age > 0.05f)
            {
                int es = flash ? 1 : Mathf.Max(0, s - 1);
                float elit = 0.35f + 0.4f * k, evis = vis * Mathf.Clamp01(0.35f + (age - 0.05f) * 4f);
                Bolt(-w * 0.5f + tx, 1, es, elit, ep + 3, evis, 3, 1);
                Bolt(w * 0.5f - 2f * tx, 1, es, elit, ep + 5, evis, 4, 1);
            }
            // a hair of ember on the floor where the column will land: its exact width, broken in the middle but always
            // closed at both ends (the edges meet the floor)
            if (k > 0.25f)
            {
                int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.45f));
                for (int i = 0; i < n; i++)
                {
                    if (i > 0 && i < n - 1 && H(seed * 3 + i, ep % 61) < 0.35f) continue;
                    float u0 = i / (float)n - 0.5f, u1 = (i + 0.6f + 0.4f * H(seed + i, 25)) / n - 0.5f;
                    if (i == n - 1) u1 = 0.5f;
                    Q(u0 * w, 0f, u1 * w, tx, ZLine, Mathf.Max(0, s - 1));
                }
            }
        }

        // One broken vertical line of pieces with small kinks (whole texels), joined by one-texel steps at the kinks.
        void Bolt(float x, int width, int s, float lit, int ep, float vis, int line, int kinkMax)
        {
            float y = 0f; int prevKink = 0; bool prevOn = false;
            for (int j = 0; j < 80 && y < vis; j++)
            {
                int id = seed * 97 + line * 1009 + j;
                float len = 0.25f + 1.0f * H(id, 31) * H(id, 32);
                float y1 = Mathf.Min(vis, y + len);
                // the shape stays (it is the afterimage), the light in it crackles
                int kink = Mathf.RoundToInt((H(id, 33) - 0.5f) * 2f * kinkMax);
                if (kinkMax > 1 && H(id, ep % 89 + 40) < 0.2f) kink += H(id, 34) < 0.5f ? -1 : 1;
                bool on = H(id, 35) < lit + 0.15f && H(id, ep % 97 + 140) > 0.12f + 0.1f * (1f - lit);
                if (on)
                {
                    float gap = H(id, 36) < 0.3f ? tx : 0f; // a pixel of dark between some pieces
                    Q(x + kink * tx, y + gap, x + (kink + width) * tx, y1, ZLine - 0.01f * line, s);
                    if (prevOn && kink != prevKink && gap == 0f) Q(x + Mathf.Min(kink, prevKink) * tx, y, x + (Mathf.Max(kink, prevKink) + width) * tx, y + tx, ZLine - 0.01f * line, s);
                }
                prevOn = on; prevKink = kink; y = y1;
            }
        }

        // The pour: banded strips scrolling down, ragged at the sides and at the front, a pool, then the break-up.
        void Column(float a, float fall, float thin, float h)
        {
            float vis = ViewTop(h) + 0.3f;
            float cut = h * (1f - thin * thin); // the pour's tail falls when it ends
            float topDraw = Mathf.Min(cut, vis);
            float scroll = a * 9f;
            int n = stripX.Length - 1;
            if (thin < 1f)
            {
                for (int i = 0; i < n; i++)
                {
                    if (thin > 0f && H(seed * 5 + i, 11) < thin * 1.3f - 0.15f) continue; // the strips drop out as it thins
                    float x0 = stripX[i], x1 = stripX[i + 1], uc = (x0 + x1) * 0.5f / (w * 0.5f), e = Mathf.Abs(uc);
                    // thinning: each strip narrows to a one-pixel thread (no holes inside a strip: small holes outline black)
                    if (thin > 0f) { float sh = Mathf.Floor(((x1 - x0) / tx - 1f) * thin) * tx; x0 += Mathf.Floor(sh / tx * 0.5f) * tx; x1 = Mathf.Max(x0 + tx, x1 - sh * 0.5f); }
                    float lag = 0.3f * H(seed * 5 + i, 9);
                    float f = fall >= 1f ? 1f : Mathf.Clamp01(fall * (1f + lag) - lag);
                    float front = h - h * f;
                    if (front >= topDraw) continue;
                    // a drop ahead of the falling front
                    if (f < 1f && f > 0f && H(seed * 5 + i, 12) < 0.5f)
                    {
                        float dl = (2f + Mathf.Floor(H(seed * 5 + i, 13) * 4f)) * tx, gap = (1f + Mathf.Floor(H(seed * 5 + i, 14) * 3f)) * tx;
                        float dx = Mathf.Floor((x1 - x0) / tx * 0.5f) * tx;
                        Q(x0 + dx, front - gap - dl, x0 + dx + tx, front - gap, ZCol, 1);
                    }
                    float lc = 0.35f + 0.8f * H(seed * 5 + i, 15); // band length of this strip
                    int j0 = Mathf.FloorToInt((front + scroll) / lc), j1 = Mathf.FloorToInt((topDraw + scroll) / lc);
                    for (int j = j0; j <= j1; j++)
                    {
                        float y0 = Mathf.Max(front, j * lc - scroll), y1 = Mathf.Min(topDraw, (j + 1) * lc - scroll);
                        if (y1 <= y0) continue;
                        int id = seed * 131 + i * 37 + j;
                        float hc = H(id, 17);
                        // ember at the sides, orange through the body, pale gold only in a few hot threads down the middle
                        int s = e > 0.6f ? (hc < 0.8f ? 0 : 1) : e > 0.22f ? (hc < 0.25f ? 0 : hc < 0.9f ? 1 : 2) : (hc < 0.5f ? 1 : 2);
                        if (thin > 0.5f) s = Mathf.Max(0, s - 1);
                        float a0 = x0, a1 = x1;
                        // the outer strips are ragged: each band eaten in by 0-2 pixels on the outside
                        if (i == 0) a0 += Mathf.Floor(H(id, 18) * 4f) * tx;
                        if (i == n - 1) a1 -= Mathf.Floor(H(id, 18) * 4f) * tx;
                        Q(a0, y0, a1, y1, ZCol, s);
                    }
                }
            }
            if (!landed) return;
            // the pool at its foot while it burns: low, uneven, bubbling (heights re-rolled 14 times a second)
            float p = a - fallT, end = activeT + Thin;
            int ep = (int)(t * 14f);
            if (p < end)
            {
                float spread = Mathf.Min(1f, p / 0.1f) * 0.25f * (1f - thin);
                int m = Mathf.Max(4, Mathf.RoundToInt((w + 2f * spread) / 0.3f));
                for (int i = 0; i < m; i++)
                {
                    float u0 = -w * 0.5f - spread + (w + 2f * spread) * i / m, u1 = -w * 0.5f - spread + (w + 2f * spread) * (i + 1) / m;
                    float e = Mathf.Abs((u0 + u1) * 0.5f) / (w * 0.5f + spread);
                    float hh = (1f + Mathf.Floor(H(seed * 7 + i, ep % 53) * 3f) + (e < 0.6f ? 1f : 0f)) * tx * (1f - 0.6f * thin);
                    Q(u0, 0f, u1, Mathf.Max(tx, hh), ZCol - 0.02f, e > 0.85f ? 0 : e > 0.5f ? 1 : (H(seed + i, ep % 41) < 0.5f ? 2 : 1));
                }
            }
            else
            {
                // the afterglow: an ember line on the floor that breaks up and goes out
                float gk = Mathf.Clamp01((p - end) / Glow);
                int m = Mathf.Max(4, Mathf.RoundToInt(w / 0.3f));
                for (int i = 0; i < m; i++)
                {
                    if (H(seed * 11 + i, 26) < gk * 1.1f || H(seed * 11 + i, ep % 47) < 0.15f) continue;
                    float u0 = -w * 0.5f + w * i / m, u1 = u0 + w / m * (0.5f + 0.5f * H(seed + i, 27));
                    Q(u0, 0f, u1, gk < 0.3f && H(seed + i, 28) < 0.5f ? 2f * tx : tx, ZCol - 0.02f, gk < 0.35f ? 1 : 0);
                }
            }
        }

        // Spatter thrown off the foot of the column: small ballistic drops, out to both sides.
        void Spatter(int count, float power)
        {
            for (int c = 0; c < count && dropN < MaxDrops; c++, dropSeq++)
            {
                int id = seed * 211 + dropSeq;
                int side = H(id, 41) < 0.5f ? -1 : 1;
                dp[dropN] = new Vector2(side * w * (0.2f + 0.3f * H(id, 42)), tx);
                dv[dropN] = new Vector2(side * (1.2f + 3.6f * H(id, 43)) * power, (3f + 5f * H(id, 44)) * power);
                dl[dropN] = dl0[dropN] = 0.3f + 0.3f * H(id, 45);
                dropN++;
            }
        }

        void Drops(float dt)
        {
            for (int i = dropN - 1; i >= 0; i--)
            {
                dl[i] -= dt; dv[i].y -= 26f * dt; dp[i] += dv[i] * dt;
                if (dl[i] <= 0f || dp[i].y < 0f) { dropN--; dp[i] = dp[dropN]; dv[i] = dv[dropN]; dl[i] = dl[dropN]; dl0[i] = dl0[dropN]; continue; }
                float k = dl[i] / dl0[i];
                bool tall = Mathf.Abs(dv[i].y) > Mathf.Abs(dv[i].x);
                Q(dp[i].x, dp[i].y, dp[i].x + (tall ? 1 : 2) * tx, dp[i].y + (tall ? 2 : 1) * tx, ZDrop, k > 0.6f ? 2 : k > 0.3f ? 1 : 0);
            }
        }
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

    /// <summary>La copia's crystal (the golem's lanzar, copied: jefes-mecanicas.md N2): torn off La Sombra's back and
    /// thrown straight at the golem's chest. It hurts once on touching him; a punch sends it back, filled with the golem's
    /// light, straight into the shadow's chest, which staggers him (<see cref="ShadowBoss.StoneReturned"/>).</summary>
    public sealed class ShadowMimicStone : MonoBehaviour, IPunchable
    {
        ZoneGame game; ShadowBoss boss; Transform look; Vector2 v; ShadowConfig c;
        float floor, lo, hi, t, fxT; bool back, done; Material light;
        static readonly Color[] Violet = { NucleoPalette.Hex("f0c0ff"), NucleoPalette.Hex("c060ff"), NucleoPalette.Hex("8a2cd0") };
        static readonly Color[] Amber = { NucleoPalette.Hex("fffbe3"), NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("f5b45c") };

        /// <summary>True once punched back.</summary>
        public bool Returned => back;

        /// <summary>Starts it at <paramref name="from"/> flying straight at <paramref name="to"/>.</summary>
        public void Init(ZoneGame zg, ShadowBoss owner, Transform lookT, Vector2 from, Vector2 to, ShadowConfig config, float floorY, float minX, float maxX, Material glowMat)
        {
            game = zg; boss = owner; look = lookT; c = config; floor = floorY; lo = minX; hi = maxX; light = glowMat;
            var d = to - from;
            v = (d.sqrMagnitude > 0.01f ? d.normalized : Vector2.left) * c.mimicStoneSpeed;
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = c.mimicStoneRadius * 1.4f; // a little generous: the punch is the counter
            Aim();
        }

        void Aim()
        {
            float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            look.localRotation = Quaternion.Euler(0f, 0f, a - 90f); // the crystal's tip leads
        }

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing)
        {
            if (back || done) return false;
            back = true;
            // the golem's punch fills it with his light: it turns amber and goes straight back
            foreach (var r in look.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = light; r.sharedMaterials = ms; }
            game.Fx.Play("hit-spark", transform.position, 0.8f, facing < 0, -1.3f);
            game.Shake(0.12f);
            Debug.Log($"[Shadow] crystal punched back t={Time.time:F2}");
            return true;
        }

        void Update()
        {
            if (done) return;
            float dt = Time.deltaTime; t += dt;
            var p = (Vector2)transform.position;
            if (back)
            {
                var to = (Vector2)boss.Chest;
                var d = to - p;
                v = d.normalized * c.mimicReflectSpeed;
                if (d.magnitude <= Mathf.Max(0.6f, c.mimicReflectSpeed * dt * 1.5f)) { boss.StoneReturned(new Vector3(to.x, to.y, 0f)); End(false); return; }
            }
            else
            {
                BossHazards.Parry(Time.frameCount, p);
                var b = game.PlayerBounds;
                var hero = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
                var me = new Rect(p.x - c.mimicStoneRadius, p.y - c.mimicStoneRadius, c.mimicStoneRadius * 2f, c.mimicStoneRadius * 2f);
                if (me.Overlaps(hero)) { game.HurtPlayer(p.x - Mathf.Sign(v.x), BossDamage.Hearts(0, c.damage)); End(true); return; }
                if (p.y <= floor + 0.1f || p.x <= lo || p.x >= hi || t > c.mimicStoneLife) { End(true); return; }
            }
            p += v * dt;
            transform.position = new Vector3(p.x, p.y, 0f);
            Aim();
            look.Rotate(0f, 600f * dt, 0f, Space.Self);
            fxT -= dt;
            if (fxT <= 0f) { fxT = 0.05f; game.Fx.Motes(new Bounds(transform.position, Vector3.one * 0.5f), 2, back ? Amber : Violet, -1.2f, Time.frameCount, 0.2f, 0.4f); }
        }

        void End(bool shatter)
        {
            done = true;
            if (shatter)
            {
                game.Fx.Play("hit-spark", transform.position, 1.1f, false, -1.3f); // shards, no ring
                Nucleo.Audio.NucleoAudio.Current?.Play(c.orbSound, transform.position, c.orbVolume);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>La copia's purificar (the golem's purifying slam, turned to corruption): crystal spikes burst out of the
    /// floor one after another from La Sombra's fists outward, stand for a moment and sink. Hurts once.</summary>
    public sealed class ShadowPurifyBurst : MonoBehaviour
    {
        ZoneGame game; List<Transform> spikes; int dir, damage; float reach, speed, h, active, floor, t; bool hit; string sound; float volume; int nextSound;

        /// <summary>Starts the burst toward <paramref name="direction"/>.</summary>
        public void Init(ZoneGame zg, int direction, List<Transform> spikeTs, float reachM, float speedMs, float height, float activeTime, float floorY, int hearts, string burstSound, float burstVolume)
        {
            game = zg; dir = direction; spikes = spikeTs; reach = reachM; speed = Mathf.Max(0.1f, speedMs); h = height; active = activeTime; floor = floorY; damage = hearts;
            sound = burstSound; volume = burstVolume;
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            float front = t * speed, x0 = transform.position.x;
            bool any = false;
            for (int i = 0; i < spikes.Count; i++)
            {
                var s = spikes[i];
                if (s == null) continue;
                float d = Mathf.Abs(s.localPosition.x), at = d / speed, a = t - at;
                float up = Mathf.Clamp01(a / 0.07f), down = Mathf.Clamp01((a - active) / 0.25f);
                float k = a < 0f ? 0.01f : Mathf.Max(0.01f, up * (1f - down));
                s.localScale = new Vector3(1f, k, 1f);
                if (a >= 0f && a < active) any = true;
                if (a >= 0f && i >= nextSound && i % 3 == 0)
                {
                    nextSound = i + 1;
                    Nucleo.Audio.NucleoAudio.Current?.Play(sound, s.position, volume * 0.6f);
                    game.Fx.Play("dust-poof", new Vector3(s.position.x, floor, 0f), 0.6f, dir < 0, -1.1f);
                }
            }
            // what hurts: from his body out to the front, while the spikes there stand
            float near = Mathf.Max(0f, front - active * speed), far = Mathf.Min(reach, front);
            if (any && far > near)
            {
                float a0 = x0 + dir * near, a1 = x0 + dir * far;
                var area = new Rect(Mathf.Min(a0, a1), floor, Mathf.Abs(a1 - a0), h);
                BossHazards.Report(Time.frameCount, GetHashCode(), area, 0f, active);
                var b = game.PlayerBounds;
                if (!hit && area.Overlaps(new Rect(b.min.x, b.min.y, b.size.x, b.size.y))) { hit = true; game.HurtPlayer(x0, damage); }
            }
            if (t > reach / speed + active + 0.3f) Destroy(gameObject);
        }
    }
}
