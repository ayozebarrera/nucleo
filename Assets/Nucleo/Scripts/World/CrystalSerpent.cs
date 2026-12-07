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
    /// The Crystal Serpent, boss of Lagos turquesa (L8, gives FUERZA). A body built by segments animated in code: a chain
    /// of CC0 models (Assets/Art/CREDITS.md) recoloured with the game palette. Spine: Quaternius "Rock_Medium" rocks in
    /// dark lake stone; armour: Kenney "rock_tall" spires as turquoise glass crystal plates (dorsal crest and flank
    /// plates); head: a bigger Rock_Medium skull and jaw crowned with crystal spires, eyes of Quaternius pebbles glowing
    /// corruption magenta. The segments follow the head along its own trail (<see cref="SerpentChain"/>), tapering to the
    /// tail. Mind and numbers: <see cref="SerpentBrain"/>, Assets/Nucleo/Data/serpiente.json (docs/enemigos.md).
    /// <para>Only the head takes punches; a punch on the crystal plates of the body glances off with a spark (like the
    /// crab's shell). After every attack the head lies dazed on a ledge edge: the punish window. At 0 health the crystal
    /// armour shatters, the spine sinks to the lake bottom and, a moment later, the purification closes the fight.</para>
    /// </summary>
    public sealed partial class CrystalSerpent : MonoBehaviour, IPunchable, IZoneBoss, IStompableBoss
    {
        /// <summary>Depth of the body behind the hero's plane (the golem guardian stands at the same depth); behind the
        /// lake window's glass she swims deeper (<see cref="BuildPasser"/>).</summary>
        float Z = 0.35f, zBase = 0.35f;

        ZoneGame game;
        SerpentConfig cfg;
        SerpentBrain brain;
        SerpentChain chain;
        SerpentArena arena;
        Func<Vector2, bool> solidAt;
        IReadOnlyDictionary<string, TextAsset> models;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();

        Transform head, jaw;
        Transform[] segs;
        float[] segDist, segScale, segRadius;
        // the posed body (audit row 12): the travelling S over the trail, where every segment and its hit box sit
        readonly SerpentBody body = new();
        Vector3[] posed;
        Vector2 headOff, headOffVel, introFrom;
        float introT = -1f;
        int[] segFacing;
        BoxCollider headCol;
        readonly List<BoxCollider> segCols = new();
        readonly List<Transform> burstOnDefeat = new();
        readonly List<GameObject> live = new();
        Material stone, plate, crown, eye, cleanStone, cleanPlate, crackGlow;
        // L8's own mechanic (design/combate/jefes-mecanicas.md, L8): the islet that breaks in phase 2, and the knock-down
        SerpentIsletBreak isletBreak;
        IsletBreakView isletView;
        float sagV, squashT = -1f;
        int stunFacing = 1;
        Vector2 home, headPos, headVel, deathHead;
        Vector3[] deathPos;
        Quaternion headRot = Quaternion.identity;
        float flash, rippleT, defeatT = -1f, killAt = -1f, life;
        int punchFrame = -1, headFacing = 1;
        bool punchResult, engaged, hitThisAttack, corpse;
        SerpentState lastState = SerpentState.Dormant;

        /// <inheritdoc/>
        public float Health => brain != null ? brain.Health : 100f;
        /// <inheritdoc/>
        public bool Defeated => corpse || (brain != null && brain.State == SerpentState.Defeated);
        /// <inheritdoc/>
        public bool Engaged { get => engaged; set { engaged = value; if (value) brain?.Engage(); } }
        /// <inheritdoc/>
        public BossStageDef Stage => cfg?.stage ?? new BossStageDef();
        /// <summary>World y of the lake's surface (its death's fragments plunge into it).</summary>
        public float WaterSurface => arena != null ? arena.Surface : transform.position.y;
        /// <inheritdoc/>
        public float IntroRoar { get; set; } = -1f;
        /// <inheritdoc/>
        public Vector3 Focus => head != null ? new Vector3(head.position.x, head.position.y, 0f) : transform.position;
        bool introSplash;
        /// <summary>True in phase 2.</summary>
        public bool Phase2 => brain != null && brain.Phase2;
        /// <summary>Name of the current state (logs and captures).</summary>
        public string StateName => corpse ? "Corpse" : brain != null ? brain.State.ToString() : "?";

        float H => cfg.headSize;
        /// <summary>Horizontal distance at which it notices the hero, whatever the height (serpiente.json wakeDistance).</summary>
        public float WakeDistance => cfg.wakeDistance;

        /// <summary>The lowest height the camera should show during the fight (a little under the water surface).</summary>
        public float FrameFloor => arena != null ? arena.Surface - 2.4f : 0f;

        /// <summary>Builds the serpent coiled on the lake bottom at <paramref name="spawn"/> (the room's 'B').
        /// <paramref name="solid"/> tells the shards where rock is.</summary>
        public void Build(ZoneGame g, SerpentConfig config, SerpentArena a, IReadOnlyDictionary<string, TextAsset> modelSet, Vector2 spawn, Func<Vector2, bool> solid)
        {
            game = g; cfg = config ?? new SerpentConfig(); arena = a; models = modelSet; solidAt = solid;
            home = new Vector2(spawn.x, spawn.y + 0.9f);
            transform.position = new Vector3(spawn.x, arena.Surface, Z); // the wake check measures from the surface
            headPos = home;
            brain = new SerpentBrain(cfg, arena, headPos);
            brain.Spit += SpitShard;
            isletBreak = new SerpentIsletBreak(cfg, arena);
            // -nucleoBossHealth <h>: the fight starts at that health (captures of phase 2)
            if (float.TryParse(ZoneGame.QaArg("-nucleoBossHealth", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var qaHealth) && qaHealth > 0f)
                brain.StartAt(qaHealth);
            string forced = ZoneGame.QaArg("-nucleoBossAttack", "");
            if (Enum.TryParse(forced, true, out SerpentAttack fa)) brain.Forced = fa;
            float.TryParse(ZoneGame.QaArg("-nucleoBossKillAt", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out killAt);
            if (killAt <= 0f) killAt = -1f;

            MakeMaterials();

            BuildHead();
            BuildBody();
            BuildTells();
            float len = segDist[segDist.Length - 1] + 1f;
            chain = new SerpentChain(headPos, len, 0.1f, Vector2.left);
            // coiled at rest: lay the trail along a lazy S on the bottom so it does not start as a stiff rod
            for (float t = 0f; t <= 1f; t += 0.01f)
                chain.MoveHead(home + new Vector2(-len * 0.5f + len * t, Mathf.Sin(t * 9f) * 0.5f));
            headPos = chain.Head;
            body.Amp = 0.5f;
            Pose(0f);
        }

        void MakeMaterials()
        {
            // Palette: the crab's crystal shell and dark plate (enemigos.json "cangrejo"), corruption magenta for the eyes.
            stone = Mat("110e17", "1c1924", "2f6f7a", "3c7a6c", "000000", 0f);
            plate = Mat("2f6f7a", "5fb3a3", "9fc0a8", "c9fff0", "5fb3a3", 0.15f);
            crown = Mat("2f6f7a", "5fb3a3", "9fc0a8", "c9fff0", "5fb3a3", 0.2f);
            eye = Mat("9c3c9e", "d055c9", "f29be6", "ffd6f7", "d055c9", 1.1f);
            cleanStone = Mat("26232c", "3f3b45", "5f5a5c", "837b75", "000000", 0f);
            cleanPlate = Mat("17434a", "2f7f7a", "5fb3a3", "9fe0cf", "000000", 0f);
            // the cracks of the breaking islet: the lake's crystal light seen through the rock (palette of the stage)
            crackGlow = Mat("4fd0c4", "b8fff4", "d6fff8", "d6fff8", "4fd0c4", 2.4f);
        }

        Material Mat(string sh, string mid, string li, string hi, string em, float k)
        {
            var m = game.NewToon(sh, mid, li, hi);
            m.SetFloat("_CorruptImmune", 1f);
            m.SetColor("_Emission", NucleoPalette.Hex(em) * k);
            return m;
        }

        // ------------------------------------------------------------------ model
        List<ObjLoader.Part> Parts(string name)
        {
            if (meshCache.TryGetValue(name, out var p) && p.Count > 0 && p[0].Mesh != null) return p;
            if (models == null || !models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Serpent] no model " + name); return new List<ObjLoader.Part>(); }
            p = ObjLoader.Load(asset.text, name);
            meshCache[name] = p;
            return p;
        }

        /// <summary>Places model <paramref name="name"/> under <paramref name="parent"/>, scaled to <paramref name="size"/>
        /// (local axes: x lateral, y dorsal, z forward), its centre (or the middle of its base when <paramref name="byBase"/>)
        /// at <paramref name="at"/>, then turned by <paramref name="rot"/> about that point.</summary>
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

        void BuildHead()
        {
            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            float h = H;
            // skull: a long faceted rock, the snout forward (+z)
            Put(head, "Rock_Medium_3", new Vector3(0.9f * h, 0.58f * h, 1.3f * h), new Vector3(0f, 0.06f * h, 0.12f * h), Quaternion.identity, stone);
            // brow plates over the eyes and a crystal crown swept back: the corrupted crystal of the lakes
            foreach (int s in new[] { -1, 1 })
                Put(head, "rock_tallC", new Vector3(0.22f * h, 0.42f * h, 0.3f * h), new Vector3(s * 0.3f * h, 0.24f * h, 0.3f * h), Quaternion.Euler(-62f, 0f, -s * 22f), plate, true);
            string[] cm = { "rock_tallA", "rock_tallB", "rock_tallA", "rock_tallB", "rock_tallC" };
            float[] cz = { 0.05f, -0.2f, -0.42f, -0.12f, -0.55f }, cx = { 0f, 0.2f, -0.05f, -0.24f, 0.1f }, cl = { 0.7f, 0.85f, 0.75f, 0.6f, 0.5f };
            for (int i = 0; i < cm.Length; i++)
                burstOnDefeat.Add(Put(head, cm[i], new Vector3(0.3f * h, cl[i] * h, 0.42f * h), new Vector3(cx[i] * h, 0.22f * h, cz[i] * h),
                    Quaternion.Euler(-58f - 6f * i, 0f, -cx[i] * 60f), crown, true));
            // eyes: flat pebbles turned to the sides, glowing
            foreach (int s in new[] { -1, 1 })
                Put(head, "Pebble_Round_1", new Vector3(0.2f * h, 0.1f * h, 0.32f * h), new Vector3(s * 0.47f * h, 0.13f * h, 0.36f * h), Quaternion.Euler(0f, 0f, 90f), eye);
            // jaw: hinged at the back of the skull, opens downward
            jaw = new GameObject("Jaw").transform;
            jaw.SetParent(head, false);
            jaw.localPosition = new Vector3(0f, -0.14f * h, -0.3f * h);
            Put(jaw, "Rock_Medium_2", new Vector3(0.7f * h, 0.26f * h, 1.05f * h), new Vector3(0f, -0.06f * h, 0.55f * h), Quaternion.identity, stone);
            foreach (int s in new[] { -1, 1 }) // crystal fangs along the jaw
                Put(jaw, "rock_tallC", new Vector3(0.12f * h, 0.28f * h, 0.12f * h), new Vector3(s * 0.22f * h, 0.02f * h, 0.85f * h), Quaternion.Euler(10f, 0f, 0f), crown, true);
            headCol = head.gameObject.AddComponent<BoxCollider>();
            headCol.isTrigger = true;
            headCol.size = new Vector3(1.4f, 0.9f * h, 1.4f * h);
        }

        void BuildBody()
        {
            int n = Mathf.Max(2, cfg.segments);
            segs = new Transform[n]; segDist = new float[n]; segScale = new float[n]; segRadius = new float[n]; segFacing = new int[n];
            posed = new Vector3[n];
            string[] spine = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" }, tall = { "rock_tallA", "rock_tallB", "rock_tallC" };
            float d = 0.55f * H;
            for (int i = 0; i < n; i++)
            {
                float s = cfg.SegmentScale(i) * cfg.neckSize;
                segScale[i] = s;
                segRadius[i] = 0.4f * s;
                d += cfg.segmentSpacing * Mathf.Lerp(1f, s / cfg.neckSize, 0.6f);
                // no two vertebrae alike (audit row 12, "peine"): each one's own proportions, crest height and lean
                float v1 = Hash01(i, 1), v2 = Hash01(i, 2), v3 = Hash01(i, 3), v4 = Hash01(i, 4);
                segDist[i] = d;
                var t = new GameObject("Segment" + i).transform;
                t.SetParent(transform, false);
                segs[i] = t;
                Put(t, spine[(i * 7 + (int)(v1 * 3f)) % 3], new Vector3((0.78f + 0.12f * v2) * s, (0.64f + 0.14f * v3) * s, (1.08f + 0.16f * v1) * s), Vector3.zero,
                    Quaternion.Euler(-6f + 12f * v4, i * 47f % 30f - 15f, -8f + 16f * v2), stone);
                // dorsal crest: crystal plates leaning back toward the tail, of different sizes (taller near the head,
                // some doubled, a few short stubs), never a row of identical teeth
                float crest = Mathf.Lerp(0.55f, 1.25f, v1) * Mathf.Lerp(1.1f, 0.75f, i / (float)(n - 1));
                Put(t, tall[(i + (int)(v3 * 3f)) % 3], new Vector3((0.28f + 0.1f * v2) * s, crest * s, (0.5f + 0.2f * v4) * s), new Vector3((v3 - 0.5f) * 0.14f * s, 0.22f * s, (-0.15f + 0.2f * v2) * s),
                    Quaternion.Euler(-26f - 26f * v4, (v1 - 0.5f) * 24f, (v2 - 0.5f) * 18f), plate, true);
                if (v2 > 0.62f && i < n - 2) // a smaller second plate beside the first
                    Put(t, tall[(i + 1) % 3], new Vector3(0.22f * s, crest * (0.45f + 0.2f * v3) * s, 0.36f * s), new Vector3((v4 > 0.5f ? 0.16f : -0.16f) * s, 0.18f * s, -0.32f * s),
                        Quaternion.Euler(-48f, 0f, v4 > 0.5f ? -14f : 14f), plate, true);
                // flank plates, alternating: armour the camera can see
                if ((i % 2 == 0 || v3 > 0.7f) && i < n - 1)
                    foreach (int side in new[] { -1, 1 })
                        burstOnDefeat.Add(Put(t, "rock_tallC", new Vector3(0.24f * s, (0.45f + 0.3f * Hash01(i, 5 + side)) * s, 0.34f * s), new Vector3(side * 0.3f * s, 0.02f * s, 0f),
                            Quaternion.Euler(-40f - 16f * v1, 0f, -side * (54f + 16f * v4)), plate, true));
                if (i == n - 1) // the tail ends in a long crystal fin
                    Put(t, "rock_tallB", new Vector3(0.3f * s * 1.6f, 2.2f * s, 0.6f * s), new Vector3(0f, 0f, -0.2f * s), Quaternion.Euler(-100f, 0f, 0f), crown, true);
                var col = t.gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1.2f, 0.85f * s, 1.1f * s);
                segCols.Add(col);
            }
        }

        static float Hash01(int i, int salt)
        {
            uint h = (uint)(i * 73856093) ^ (uint)(salt * 19349663) ^ 0x9e3779b9u;
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return (h & 0xffffu) / 65535f;
        }

        // ------------------------------------------------------------------ posing
        static Quaternion Orient(Vector2 forward, ref int facing)
        {
            if (forward.sqrMagnitude < 1e-6f) forward = new Vector2(facing, 0f);
            forward.Normalize();
            if (Mathf.Abs(forward.x) > 0.2f) facing = forward.x >= 0f ? 1 : -1;
            // dorsal side: the normal that points up for the way it faces (it never swims belly up)
            var up = facing > 0 ? new Vector2(-forward.y, forward.x) : new Vector2(forward.y, -forward.x);
            return Quaternion.LookRotation(new Vector3(forward.x, forward.y, 0f), new Vector3(up.x, up.y, 0f));
        }

        void Pose(float dt)
        {
            if (deathPos != null && defeatT >= 0f)
            {
                for (int i = 0; i < segs.Length; i++) segs[i].position = deathPos[i];
                return;
            }
            body.Pose(chain, segDist, segRadius, corpse ? null : arena, posed);
            if (!corpse) ApplyTailCoil(posed); // the sweep's telegraph (roadmap 0t)
            var hp = head != null ? head.position : new Vector3(headPos.x, headPos.y, Z);
            for (int i = 0; i < segs.Length; i++)
            {
                var p = posed[i]; p.z += Z;
                // each vertebra faces along the posed curve (the one ahead of it to the one behind), in depth too
                var ahead = i == 0 ? hp : posed[i - 1] + Vector3.forward * Z;
                var behind = i + 1 < segs.Length ? posed[i + 1] + Vector3.forward * Z : p + (p - ahead);
                var fwd = ahead - behind;
                var r = Orient(new Vector2(fwd.x, fwd.y), ref segFacing[i]);
                if (fwd.sqrMagnitude > 1e-6f) r = Quaternion.LookRotation(fwd.normalized, r * Vector3.up);
                segs[i].position = p; segs[i].rotation = r;
            }
        }

        // How much the body bends for each state: coiled before an attack (the anticipation), stretched in the strike,
        // loose at rest; the spring overshoots on every change (the follow-through).
        float WaveTarget(SerpentState st, float k) => st switch
        {
            SerpentState.Dormant => 0.6f,
            SerpentState.Swim => 0.6f,
            SerpentState.CrossTelegraph => 0.6f + 0.35f * k, // under the water, out of sight
            SerpentState.CrossActive => 0.04f, // straight as a spear across the screen
            SerpentState.SweepTelegraph or SerpentState.SpitTelegraph => 0.45f + 0.4f * k,
            SerpentState.LungeTelegraph => 0.6f + 0.35f * k, // coils back, under the water
            SerpentState.LungeActive => 0.15f,
            SerpentState.SweepActive => 0.2f,
            SerpentState.SpitActive => 0.35f,
            SerpentState.Rest => 0.5f,
            SerpentState.Retreat => 0.55f,
            SerpentState.Knocked => 0.35f,
            SerpentState.Stunned => 0.15f,
            _ => 0.4f,
        };

        // ------------------------------------------------------------------ damage
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (Time.frameCount == punchFrame) return punchResult; // a punch overlapping several pieces counts once
            punchFrame = Time.frameCount;
            punchResult = ResolvePunch(new Bounds(new Vector3(from.x, from.y, 0f), new Vector3(1.4f, 1.8f, 4f)), punchFacing) == BossBlow.Hit; // plates: a miss
            return punchResult;
        }

        /// <summary>The Pisotón came down on her (pisoton.md § 3.5): only the head takes it (a head in the air is knocked
        /// down, as by a punch); the crystal plates of the body deflect it.</summary>
        public BossBlow OnStomped(Bounds foot, int facing)
        {
            if (Time.frameCount == punchFrame) return punchResult ? BossBlow.Hit : BossBlow.None;
            punchFrame = Time.frameCount;
            var r = ResolvePunch(new Bounds(new Vector3(foot.center.x, foot.center.y, 0f), new Vector3(foot.size.x, foot.size.y, 4f)), facing);
            punchResult = r == BossBlow.Hit;
            return r;
        }

        BossBlow ResolvePunch(Bounds box, int punchFacing)
        {
            if (Defeated || brain == null) return BossBlow.None;
            if (PunchHeadBounds.Intersects(box))
            {
                var zg = ZoneGame.Current;
                float dmg = zg != null ? zg.BossBlowDamage(cfg.punchDamage) : cfg.punchDamage;
                // from the lake the blow is weaker (roadmap 0w: the water is hers, the islets are the place to fight from)
                float wm = brain.PunchMult((Vector2)game.PlayerPosition);
                dmg *= wm;
                bool down = brain.Vulnerable;
                float before = brain.Health;
                bool beaten = brain.Hit(dmg); // x stunMult while she is down
                zg?.NotePunchLanded();
                flash = 0.12f;
                headVel += new Vector2(punchFacing * 3f, 0.5f);
                game.Fx.Play("punch-hit", HeadBounds.center, 1f, punchFacing < 0, -1.3f);
                // the weak point answers (roadmap 0m): crystal chips off the skull and a dry crack, unlike the plates' clang
                game.Fx.PlayIn("cristal", "hit-spark", HeadBounds.center + Vector3.up * 0.2f, 1.3f, punchFacing > 0, -1.35f);
                Sfx("crystal_head_hit", 0.8f);
                if (down)
                {
                    // the punish on a downed head: crystal chips fly, a heavier thud
                    flash = 0.18f;
                    game.Fx.Play("hit-spark", HeadBounds.center + Vector3.up * 0.3f, 1.4f, punchFacing > 0, -1.4f);
                    game.Shake(0.08f);
                    Sfx("crystal_fall", 0.45f);
                }
                Debug.Log($"[Serpent] punched -{before - brain.Health:F2} health={brain.Health:F2} state={brain.State}{(down ? " (down x" + cfg.stunMult + ")" : "")}{(wm < 1f ? " (from the water x" + wm + ")" : "")}");
                if (beaten) BeginDefeat();
                else if (brain.TryKnockDown(headPos)) KnockedDown(punchFacing);
                return BossBlow.Hit;
            }
            // the crystal armour of the body: the punch glances off with a spark, no damage
            Vector3 at = box.center; float best = float.MaxValue;
            foreach (var c in segCols)
            {
                var cp = c.bounds.ClosestPoint(box.center);
                float dd = (cp - box.center).sqrMagnitude;
                if (dd < best) { best = dd; at = cp; }
            }
            // the crystal armour: a miss (roadmap 0m), the plates flash cold
            plateFlash = PlateFlashTime;
            game.BlowDeflected(new Vector3(at.x, at.y, 0f), punchFacing, ZoneGame.Current != null && ZoneGame.Current.StompHitResolving);
            Debug.Log($"[Serpent] deflect (crystal plates) t={Time.time:F2}");
            return BossBlow.Deflected;
        }

        // A punch on the head in the air: she is knocked out of her leap (the brain plans the fall, the view sells it).
        void KnockedDown(int punchFacing)
        {
            flash = 0.3f;
            game.Shake(0.22f);
            game.Fx.Play("hit-spark", HeadBounds.center, 1.6f, punchFacing < 0, -1.4f);
            Sfx("crystal_fall", 0.8f);
            Sfx("deep_reject", 0.5f);
            sagV = 0f;
            Debug.Log($"[Serpent] knocked down at ({headPos.x:F1},{headPos.y:F1}) -> ({brain.KnockTo.x:F1},{brain.KnockTo.y:F1}) in {brain.KnockTime:F2}s{(brain.KnockAfloat ? " afloat" : " on a ledge")}");
        }

        // The islet chosen to break starts its warning: the room gives it up as loose pieces (nothing moves yet).
        void BeginIsletBreak()
        {
            var l = isletBreak.Islets[isletBreak.Target];
            int h = 0;
            while (h < 6 && solidAt(new Vector2(l.X0 + 0.5f, l.Top - 0.5f - h))) h++;
            var cells = new RectInt(Mathf.RoundToInt(l.X0), Mathf.RoundToInt(l.Top) - Mathf.Max(1, h), Mathf.RoundToInt(l.Width), Mathf.Max(1, h));
            var room = game.Room;
            if (room == null) return;
            var li = room.DetachIslet(cells, cfg.isletPieces, arena.Surface + 0.15f);
            var root = li.Pieces.Count > 0 ? li.Pieces[0].parent : room.transform;
            isletView = root.gameObject.AddComponent<IsletBreakView>();
            isletView.Build(game, li, arena.Surface, crackGlow, room.Kit.rock, cfg.diveSound, 900 + cells.x);
            Debug.Log($"[Serpent] islet {cells} cracks t={Time.time:F2} health={brain.Health:F1}");
        }

        void TickIslet(float dt, Vector2 feet, bool defeated)
        {
            if (isletBreak == null) return;
            bool under = brain.State == SerpentState.Swim && headPos.y < arena.Surface - 0.2f;
            if (isletBreak.Tick(dt, brain.Phase2, under, feet, defeated)) BeginIsletBreak();
            isletView?.Show(isletBreak.Phase, isletBreak.T, isletBreak.CrackK, dt);
        }

        Bounds HeadBounds => new(new Vector3(head.position.x, head.position.y, 0f), new Vector3(1.1f * H, 0.7f * H, 4f));

        // The head a punch can land on: while she crosses, it reaches crossHeadReach m further ahead (meeting her head-on
        // at full speed needs a little lead; roadmap 0ac).
        Bounds PunchHeadBounds
        {
            get
            {
                var b = HeadBounds;
                if (brain == null || brain.State != SerpentState.CrossActive || cfg.crossHeadReach <= 0f) return b;
                b.Encapsulate(b.center + new Vector3(brain.CrossDir * (b.extents.x + cfg.crossHeadReach), 0f, 0f));
                return b;
            }
        }

        // The contact box of the head: during the crossing it is crossHitScale as tall (a thin, fast body; the jump over
        // it is tuned against these, SerpentLogicTests).
        Bounds ContactHead(SerpentState st)
        {
            var b = HeadBounds;
            if (st == SerpentState.CrossActive) b.size = new Vector3(b.size.x, b.size.y * cfg.crossHitScale, b.size.z);
            return b;
        }

        // What the QA fight pilot reads (Gameplay/BossPilot.cs): the head resting within reach, and what is about to
        // hurt on the ledge the hero stands on (the pilot never leaves that ledge).
        void PilotReport(SerpentState st)
        {
            int f = Time.frameCount;
            var feet = (Vector2)game.PlayerPosition;
            bool found = false; SerpentLedge lg = default;
            foreach (var l in arena.Ledges)
                if (feet.x >= l.X0 - 0.3f && feet.x <= l.X1 + 0.3f && l.Top <= feet.y + 0.6f && (!found || l.Top > lg.Top)) { lg = l; found = true; }
            if (!found) return;
            float lo = lg.X0 + (arena.EdgeFacesWater(lg, -1) ? 0.2f : 0f), hi = lg.X1 - (arena.EdgeFacesWater(lg, 1) ? 0.2f : 0f);
            BossHazards.Target(f, headPos, 0.55f * H, st is SerpentState.Rest or SerpentState.Stunned, false, 0, lo, hi, lg.Top, st.ToString(), brain.Phase2 ? 2 : 1);
            float left = brain.IsTelegraph ? Mathf.Max(0f, brain.TelegraphTime - brain.StateTime) : 0f;
            if (st is SerpentState.CrossTelegraph or SerpentState.CrossActive)
            {
                // the line across the screen at the platform's height: jump it, drop off, dash through, or punch the head
                float y = brain.CrossTop + cfg.crossAbove, hh = 0.4f * H * cfg.crossHitScale;
                float a = Mathf.Min(brain.CrossFrom.x, brain.CrossTo.x), b = Mathf.Max(brain.CrossFrom.x, brain.CrossTo.x);
                float eta = Mathf.Abs(feet.x - brain.CrossFrom.x) / Mathf.Max(1f, cfg.crossSpeed) - (st == SerpentState.CrossActive ? brain.StateTime : 0f);
                BossHazards.Report(f, 1, new Rect(a, y - hh, b - a, 2f * hh), left + Mathf.Max(0f, eta), (segDist[segDist.Length - 1] + H) / Mathf.Max(1f, cfg.crossSpeed));
            }
            if (st is SerpentState.SweepTelegraph or SerpentState.SweepActive)
            {
                bool tel = st == SerpentState.SweepTelegraph;
                float a = Mathf.Min(brain.SweepFromX, brain.SweepToX) - 0.6f * H, b = Mathf.Max(brain.SweepFromX, brain.SweepToX) + 0.6f * H;
                BossHazards.Report(f, 2, new Rect(a, brain.SweepTop + cfg.sweepHeight - 0.35f * H, b - a, 0.7f * H),
                    tel ? left + cfg.sweepTime * 0.2f : Mathf.Max(0f, cfg.sweepTime * 0.2f - brain.StateTime), cfg.sweepTime * 0.8f);
            }
            if (st is SerpentState.SpitTelegraph or SerpentState.SpitActive)
            {
                // a fixed volley around where the golem stands when she spits (roadmap 0w): each shard's landing spot
                int n = brain.SpitCount;
                bool tel = st == SerpentState.SpitTelegraph;
                for (int i = 0; i < n; i++)
                {
                    var t = tel ? new Vector2(feet.x + (i - (n - 1) * 0.5f) * cfg.spitSpread, lg.Top) : brain.SpitTarget(i, n);
                    float eta = (tel ? left : 0f) + Mathf.Max(0f, i * cfg.spitInterval - (tel ? 0f : brain.StateTime)) + cfg.spitFlight;
                    BossHazards.Report(f, 30 + i, new Rect(t.x - cfg.shardRadius - 0.3f, lg.Top, 2f * cfg.shardRadius + 0.6f, 2.6f), eta, 0.25f);
                }
            }
        }

        void BeginDefeat()
        {
            defeatT = 0f; deathHead = headPos;
            ClearShards();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            game.Shake(0.35f);
            Sfx("boss_slam", 0.8f);
            deathPos = new Vector3[segs.Length];
            for (int i = 0; i < segs.Length; i++) deathPos[i] = segs[i].position;
        }

        /// <summary>The room is loaded after the serpent was beaten: its stone spine lies on the lake bottom, purified, with
        /// the dorsal crystals left (no collision, no glow).</summary>
        public void MakeCorpse()
        {
            corpse = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var b in burstOnDefeat) if (b != null) b.gameObject.SetActive(false);
            Purify();
            // laid along the bottom in a lazy S, the head resting on its jaw
            float len = segDist[segDist.Length - 1] + 1f;
            chain = new SerpentChain(home, len, 0.1f, Vector2.left);
            for (float t = 0f; t <= 1f; t += 0.01f) chain.MoveHead(home + new Vector2(-len * 0.55f + len * t, -0.5f + Mathf.Sin(t * 7f) * 0.25f));
            headPos = chain.Head;
            body.Amp = 0.7f; body.Phase = 1.3f;
            head.position = new Vector3(headPos.x, headPos.y - 0.1f, Z);
            head.rotation = Quaternion.LookRotation(new Vector3(1f, -0.15f, 0f), Vector3.up);
            jaw.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Pose(0f);
        }

        void Purify()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = ms[i] == stone ? cleanStone : ms[i] == eye ? cleanStone : cleanPlate;
                r.sharedMaterials = ms;
            }
        }

        void OnDestroy() => ClearShards();

        void ClearShards() { foreach (var g in live) if (g != null) Destroy(g); live.Clear(); }

        void Sfx(string name, float volume) => Nucleo.Audio.NucleoAudio.Current?.Play(name, head != null ? head.position : transform.position, volume);

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (passes != null) { UpdatePasser(Time.deltaTime); return; } // behind the lake window's glass (CrystalSerpent.Passer.cs)
            if (game == null || brain == null || corpse) return;
            float dt = Time.deltaTime;
            life += dt; flash -= dt; plateFlash -= dt; cueT -= dt;
            if (defeatT >= 0f) { UpdateDefeat(dt); return; }
            if (killAt > 0f && engaged && life >= killAt) { brain.Hit(1000f); BeginDefeat(); return; } // -nucleoBossKillAt (captures)

            var pp = game.PlayerPosition;
            var feet = new Vector2(pp.x, pp.y);
            // "hit me now" (roadmap 0m, 0ac): as the crossing head nears the golem it flashes the three turquoise steps of
            // the crystal and chimes, once per crossing
            bool air = brain.HeadCue(headPos, feet);
            if (air && !wasAirborne) { cueT = CueTime; Sfx("serpiente_head_cue", 0.85f); Debug.Log($"[Serpent] head cue t={Time.time:F2}"); }
            wasAirborne = air;
            brain.Tick(dt, headPos, feet);
            var st = brain.State;
            if (st != lastState) OnEnter(st);
            lastState = st;
            TickIslet(dt, feet, false);
            if (BossHazards.Active) PilotReport(st);

            // head
            if (st == SerpentState.Dormant && IntroRoar > 0f)
            {
                // the intro: the head bursts out of the lake towards the hero's bank and rears back over the water, in a
                // curve (up on the far side, bending over toward the hero), never a straight column
                int o = home.x >= pp.x ? 1 : -1;
                // in clear water, never under an islet
                var up = new Vector2(arena.ClearX(Mathf.Lerp(home.x, pp.x, 0.3f), 1.2f, -o), arena.Surface + 3.2f);
                var via = new Vector2(arena.ClearX(up.x + o * 2.6f, 0.8f, o), up.y + 1.0f);
                if (introT < 0f) { introT = 0f; introFrom = new Vector2(via.x + o * 0.6f, arena.Surface - 1.6f); }
                introT += dt;
                // first a dash under the water to where it surfaces (clear of the islets), then up along the curve
                float u = Mathf.Clamp01((introT - 0.15f) / 0.55f);
                var on = introT < 0.15f ? introFrom : SerpentPaths.Bezier(introFrom, via, up, u * (2f - u));
                headPos = Vector2.SmoothDamp(headPos, on, ref headVel, 0.06f, 40f, dt);
                if (!introSplash && headPos.y > arena.Surface - 0.4f) { introSplash = true; Splash(headPos.x, 2.4f); }
            }
            else if (st == SerpentState.Dormant)
            {
                var coil = home + new Vector2(Mathf.Sin(life * 0.5f) * 3.5f, Mathf.Sin(life * 1.1f) * 0.5f);
                headPos = Vector2.SmoothDamp(headPos, coil, ref headVel, 0.6f, 2.2f, dt);
            }
            else if (brain.HeadExact) { var prev = headPos; headPos = brain.HeadTarget; headVel = (headPos - prev) / Mathf.Max(dt, 1e-4f); }
            else headPos = Vector2.SmoothDamp(headPos, brain.HeadTarget, ref headVel, 0.14f, Mathf.Max(0.5f, brain.HeadSpeed), dt);
            var before = chain.Head;
            chain.MoveHead(headPos);
            // the body's S: its size springs toward the state's, its phase runs with the distance the head travels
            body.Tick(dt, WaveTarget(st, brain.TelegraphProgress), dt > 0f ? Vector2.Distance(before, headPos) / dt : 0f, st == SerpentState.Stunned ? 0.8f : 2.2f);
            // the head's follow-through: a spring that carries it past the end of a strike and settles
            headOffVel += (-160f * headOff - 16f * headOffVel) * Mathf.Min(dt, 0.05f);
            headOff += headOffVel * Mathf.Min(dt, 0.05f);
            if (st == SerpentState.Stunned)
            {
                // knocked down, nothing holds the body up: it flops onto the lip and hangs over the edge into the water
                // (or floats just under the surface), fast at first and settling
                sagV += dt;
                chain.Drape(brain.DrapePath(stunFacing), 1f - Mathf.Exp(-dt * Mathf.Lerp(16f, 6f, Mathf.Clamp01(sagV / 0.4f))));
            }
            else if (st == SerpentState.Rest && brain.StateTime > 0.1f)
            {
                // resting, the body gives in to its weight: along the ledge and over the edge into the water, or hooked
                // down from the head beside the edge (never left standing in the air)
                sagV += dt;
                chain.Drape(brain.RestPath(), 1f - Mathf.Exp(-dt * Mathf.Lerp(3f, 6f, Mathf.Clamp01(sagV / 0.5f))));
            }
            else sagV = 0f;

            // where the head looks
            chain.At(0.35f, out var along);
            Vector2 look = along;
            float k = brain.TelegraphProgress, jawOpen = 4f + Mathf.Sin(life * 2f) * 2f;
            var toHero = (feet + Vector2.up * 1.2f - headPos).normalized;
            switch (st)
            {
                case SerpentState.SweepTelegraph:
                    // hugging the edge, low, the snout across the ledge toward the golem (roadmap 0t), jaw opening
                    look = new Vector2(Mathf.Sign(brain.SweepToX - brain.SweepFromX), -0.12f + 0.05f * Mathf.Sin(life * 5f)); jawOpen = 8f + 22f * k; break;
                case SerpentState.SweepActive:
                    look = new Vector2(Mathf.Sign(brain.SweepToX - brain.SweepFromX), -0.15f); jawOpen = 32f; break;
                case SerpentState.SpitTelegraph:
                    look = Vector2.Lerp(toHero, new Vector2(toHero.x * 0.3f, 1f), 0.6f * k); jawOpen = 8f + 30f * k; break;
                case SerpentState.SpitActive:
                    look = toHero; jawOpen = 40f; break;
                case SerpentState.LungeTelegraph:
                    look = new Vector2(Mathf.Sign(brain.LungeTo.x - brain.LungeFrom.x), 0.1f); jawOpen = 8f + 26f * k; break; // eyes on the golem, jaw opening
                case SerpentState.LungeActive:
                    look = new Vector2(Mathf.Sign(brain.LungeTo.x - brain.LungeFrom.x), 0f); jawOpen = 38f; break;
                case SerpentState.Rest:
                    look = new Vector2(headFacing, -0.35f); jawOpen = 12f; break; // dazed, chin on the ledge
                case SerpentState.Knocked:
                {
                    // tumbling: the snout follows the fall and tips down as it comes
                    float kk = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.KnockTime));
                    var fallDir = brain.KnockVelocity + Vector2.down * cfg.knockGravity * brain.StateTime;
                    // the snout follows the fall, tips straight down, then swings round to how it will lie (on a lip:
                    // pointing inward, the neck over the edge)
                    int lie = brain.KnockSide != 0 ? -brain.KnockSide : headFacing;
                    var down = new Vector2(lie * 0.15f, -1f);
                    look = kk < 0.5f ? Vector2.Lerp(fallDir.normalized, down, kk * 2f) : Vector2.Lerp(down, new Vector2(lie * 0.9f, -0.45f), (kk - 0.5f) * 2f);
                    jawOpen = Mathf.Lerp(38f, 24f, kk); break;
                }
                case SerpentState.Stunned:
                {
                    // head down, jaw slack; at the end she gathers herself: the head lifts and shakes before going under
                    float r = brain.RecoverProgress;
                    look = Vector2.Lerp(new Vector2(stunFacing * 0.9f, -0.45f), new Vector2(stunFacing * 0.8f, 0.45f + Mathf.Sin(life * 38f) * 0.25f), r);
                    jawOpen = Mathf.Lerp(18f + Mathf.Sin(life * 3f) * 2f, 8f, r); break;
                }
                case SerpentState.Dormant when IntroRoar > 0f:
                    // the intro's roar: rears back, the jaw wide, shaking
                    look = Vector2.Lerp(look, new Vector2(Mathf.Sign(pp.x - headPos.x) * 0.45f, 0.9f), IntroRoar);
                    jawOpen = Mathf.Lerp(jawOpen, 40f + Mathf.Sin(life * 40f) * 3f, IntroRoar); break;
            }
            headRot = Quaternion.Slerp(headRot == Quaternion.identity ? Orient(look, ref headFacing) : headRot, Orient(look, ref headFacing), 1f - Mathf.Exp(-dt * 14f));
            head.position = new Vector3(headPos.x + headOff.x, headPos.y + headOff.y, Z);
            if (st == SerpentState.Rest)
                head.position += new Vector3(0f, Mathf.Sin(life * 3.1f) * 0.06f, 0f); // dazed, breathing: never a frozen pose
            if (st == SerpentState.Stunned)
            {
                // a dazed tremble that dies out, then the shake of the gathering
                float tr = Mathf.Exp(-brain.StateTime * 4f) * 0.06f + brain.RecoverProgress * 0.05f;
                head.position += new Vector3(Mathf.Sin(life * 47f) * tr, Mathf.Sin(life * 29f) * tr * 0.5f, 0f);
            }
            head.rotation = headRot;
            if (squashT >= 0f)
            {
                // the landing squashes the skull for a moment
                squashT += dt;
                float e = Mathf.Exp(-squashT * 14f) * Mathf.Cos(squashT * 30f);
                head.localScale = new Vector3(1f + 0.1f * e, 1f - 0.14f * e, 1f + 0.06f * e);
                if (squashT > 0.4f) { squashT = -1f; head.localScale = Vector3.one; }
            }
            jaw.localRotation = Quaternion.Euler(jawOpen, 0f, 0f);
            Pose(dt);
            Tells(st, k, dt);

            // telegraph signs: the crystal and the eyes light up; back to her own depth once the crossing is over
            if (st != SerpentState.CrossActive && Z != zBase) Z = Mathf.MoveTowards(Z, zBase, dt * 6f);
            Glow(brain.IsTelegraph ? 0.35f + 0.65f * k : brain.IsActive ? 1f : st == SerpentState.Dormant ? Mathf.Max(0f, IntroRoar) : 0f, brain.Vulnerable);

            // contact: the head while it is up; the whole body during an attack
            if (!brain.IsActive && !brain.IsTelegraph) hitThisAttack = false;
            if (!hitThisAttack && (brain.IsActive || brain.IsTelegraph))
            {
                var pb = game.PlayerBounds;
                // the crossing (roadmap 0ac): never a golem that dropped off the platform or stands on a lower ledge
                bool canTouch = st != SerpentState.CrossActive || brain.CrossCanTouch(feet);
                float hs = st == SerpentState.CrossActive ? cfg.crossHitScale : 1f;
                bool hit = canTouch && ContactHead(st).Intersects(pb);
                if (!hit && canTouch && brain.IsActive && st != SerpentState.SpitActive)
                    for (int i = 0; i < segs.Length && !hit; i++)
                    {
                        var sp = segs[i].position; // the posed body: the boxes follow the S
                        if (sp.y < arena.Surface - 0.3f || Coiled(i)) continue;
                        var hb = SerpentBody.HitBox(sp, segScale[i]);
                        hb.size = new Vector3(hb.size.x, hb.size.y * hs, hb.size.z);
                        hit = hb.Intersects(pb);
                    }
                if (hit) { hitThisAttack = true; game.HurtPlayer(headPos.x, cfg.damage); }
            }
        }

        void OnEnter(SerpentState s)
        {
            switch (s)
            {
                case SerpentState.CrossTelegraph:
                case SerpentState.SweepTelegraph:
                case SerpentState.SpitTelegraph:
                case SerpentState.LungeTelegraph:
                    Debug.Log($"[Serpent] telegraph {s} t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    Sfx(TellSound(s), cfg.tellVolume);
                    break;
                case SerpentState.CrossActive:
                {
                    // off-screen she comes in already laid along the line: head at its start, the body straight behind
                    Z = cfg.crossZ;
                    headPos = brain.CrossFrom; headVel = Vector2.zero; headOff = headOffVel = Vector2.zero;
                    float len = segDist[segDist.Length - 1] + 1f;
                    chain = new SerpentChain(headPos, len, 0.1f, new Vector2(-brain.CrossDir, 0f));
                    body.Amp = 0.05f;
                    Sfx(cfg.crossSound, cfg.crossVolume);
                    Debug.Log($"[Serpent] cross from ({brain.CrossFrom.x:F1},{brain.CrossFrom.y:F1}) to ({brain.CrossTo.x:F1}) top={brain.CrossTop:F1} in {brain.CrossTime:F2}s t={Time.time:F2}");
                    break;
                }
                case SerpentState.SweepActive:
                case SerpentState.LungeActive:
                    Sfx(cfg.sweepSound, cfg.sweepVolume);
                    break;
                case SerpentState.Rest:
                    if (lastState == SerpentState.CrossActive)
                    {
                        // gone off the far side: she comes back under the water, beside the golem's ledge, to rest at its edge
                        Z = zBase;
                        headPos = brain.CrossResume; headVel = Vector2.zero;
                        float len = segDist[segDist.Length - 1] + 1f;
                        int o = brain.CrossResume.x >= brain.RestAt.x ? 1 : -1;
                        chain = new SerpentChain(headPos, len, 0.1f, new Vector2(o, -0.08f).normalized);
                        Splash(brain.RestAt.x + o * 0.8f, 1.4f);
                    }
                    if (lastState == SerpentState.SweepActive)
                    {
                        game.Shake(0.1f); Sfx("land_heavy", 0.6f);
                        headOffVel += new Vector2(Mathf.Sign(brain.SweepToX - brain.SweepFromX) * 4.5f, 0f); // carried past the swing
                    }
                    if (lastState == SerpentState.SpitActive) headOffVel += new Vector2(Mathf.Sign(headPos.x - game.PlayerPosition.x) * 3f, 2f); // the recoil
                    break;
                case SerpentState.Retreat:
                    Splash(headPos.x, 1.4f);
                    headOffVel += new Vector2(0f, 3f); // gathers itself up before going under
                    break;
                case SerpentState.Stunned:
                    // the heavy landing: on a ledge's lip a crash of stone, on the water a great splash
                    squashT = 0f;
                    stunFacing = brain.KnockSide != 0 ? -brain.KnockSide : headFacing; // on a lip the snout lies inward
                    if (brain.KnockAfloat) { Splash(headPos.x, 2.6f, cfg.diveVolume); game.Shake(0.22f); }
                    else
                    {
                        game.Shake(0.32f);
                        Sfx("land_heavy", 1f); Sfx("boss_slam", 0.45f);
                        var lip = new Vector3(headPos.x, headPos.y - 0.35f * H, 0f);
                        game.Fx.Play("heavy-landing", lip, 1f, headFacing < 0, -1.6f);
                        game.Fx.Play("hit-spark", lip + Vector3.up * 0.2f, 1.1f, false, -1.4f);
                    }
                    Debug.Log($"[Serpent] stunned t={Time.time:F2} for {cfg.stunTime:F2}s (x{cfg.stunMult} damage)");
                    break;
            }
        }

        void Splash(float x, float scale, float volume = -1f)
        {
            // a ragged crown of drops and foam, never concentric ellipses (audit row 6)
            game.Fx.Splash(new Vector3(x, arena.Surface, 0f), scale);
            game.Fx.Splash(new Vector3(x + 0.8f, arena.Surface, 0f), scale * 0.6f);
            Sfx(cfg.diveSound, volume >= 0f ? volume : cfg.splashVolume);
        }

        void Glow(float g, bool dazed = false)
        {
            float flick = 0.75f + 0.25f * Mathf.Sin(life * 40f);
            var corrupt = NucleoPalette.Hex("d055c9");
            plate.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("5fb3a3") * 0.15f, corrupt * 0.9f * flick, g * 0.8f));
            crown.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("5fb3a3") * 0.2f, corrupt * 1.3f * flick, g));
            // knocked down: the eyes go dim and flicker (out cold), so the opening reads at a glance
            eye.SetColor("_Emission", dazed ? corrupt * (Mathf.Sin(life * 9f) > 0.3f ? 0.15f : 0.55f) : corrupt * (1.1f + 1.2f * g * flick));
            stone.SetColor("_Emission", flash > 0f ? Color.white * (flash / 0.12f) * 0.8f : Color.black);
            if (flash > 0f) crown.SetColor("_Emission", Color.white * (flash / 0.12f));
            if (cueT > 0f)
            {
                // three hard steps, dark to bright (no fade, no halo): 4fd0c4, a6eedf, e8fff8
                int i = Mathf.Clamp((int)((CueTime - cueT) / (CueTime / 3f)), 0, 2);
                var c = NucleoPalette.Hex(CueSteps[i]);
                crown.SetColor("_Emission", c * 1.8f);
                eye.SetColor("_Emission", c * 1.4f);
                stone.SetColor("_Emission", c * 0.35f);
            }
            if (plateFlash > 0f) plate.SetColor("_Emission", NucleoPalette.Hex("c9d8ff") * (plateFlash / PlateFlashTime) * 1.1f);
        }

        float plateFlash, cueT; bool wasAirborne;
        const float PlateFlashTime = 0.15f, CueTime = 0.36f;
        static readonly string[] CueSteps = { "4fd0c4", "a6eedf", "e8fff8" };

        // ------------------------------------------------------------------ shards
        void SpitShard(Vector2 target)
        {
            var mouth = (Vector2)(head.position + head.forward * 0.75f * H);
            // over the spot first, then straight down (roadmap 0w): a golem between two shards is never clipped in flight
            var v = SerpentPaths.Launch(mouth, target + Vector2.up * cfg.spitDropHeight, cfg.spitFlight * 0.6f, cfg.spitGravity);
            var go = new GameObject("SerpentShard");
            go.transform.position = new Vector3(mouth.x, mouth.y, 0f);
            Put(go.transform, "rock_tallC", new Vector3(0.32f, 0.85f, 0.32f), new Vector3(0f, -0.4f, 0f), Quaternion.identity, crown, true);
            go.AddComponent<SerpentShard>().Init(game, v, cfg.spitGravity, cfg.shardRadius, cfg.damage, arena.Surface, solidAt, target.x);
            live.Add(go);
            Sfx(cfg.spitSound, cfg.spitVolume);
            game.Fx.Play("hit-spark", new Vector3(mouth.x, mouth.y, 0f), 0.7f, false, -1.3f);
        }

        // ------------------------------------------------------------------ defeat
        void UpdateDefeat(float dt)
        {
            float t0 = defeatT; defeatT += dt;
            Glow(0f);
            var pf = game.PlayerPosition;
            TickIslet(dt, new Vector2(pf.x, pf.y), true);
            const float burstAt = 0.3f;
            if (t0 < burstAt && defeatT >= burstAt)
            {
                // the crystal armour shatters: crown and flank plates fly off, sparks run down the body
                foreach (var b in burstOnDefeat)
                {
                    if (b == null) continue;
                    b.SetParent(null, true);
                    var dir = (b.position - head.position); dir.z = 0f;
                    b.gameObject.AddComponent<SerpentDebris>().Init(new Vector3(dir.x * 0.6f + Mathf.Sin(b.position.x * 7f) * 2f, 5f + Mathf.Abs(Mathf.Cos(b.position.x * 5f)) * 4f, 0f), arena.Surface);
                    live.Add(b.gameObject);
                }
                // crystal shards and drops into the lake, not rings (audit row 6)
                for (int i = 2; i < segs.Length; i += 5) game.Fx.Burst(Stage.deathMaterial, new Vector3(segs[i].position.x, segs[i].position.y, -1.2f), 0.6f, float.NaN, arena.Surface);
                game.Fx.Burst(Stage.deathMaterial, new Vector3(head.position.x, head.position.y, -1.2f), 1.3f, float.NaN, arena.Surface);
                game.Shake(0.3f);
                Sfx("crystal_fall", 0.8f);
            }
            // the spine sinks to the bottom, the head last, each piece a little after the one before
            float bottom = home.y - 0.4f;
            for (int i = 0; i < segs.Length; i++)
            {
                float k = Mathf.Clamp01((defeatT - burstAt - (segs.Length - i) * 0.04f) / 1.4f);
                k = k * k * (3f - 2f * k);
                var p = deathPos[i];
                segs[i].position = new Vector3(p.x, Mathf.Lerp(p.y, bottom + Mathf.Sin(p.x * 0.9f) * 0.3f, k), Z);
                segs[i].rotation = Quaternion.Slerp(segs[i].rotation, Quaternion.LookRotation(Vector3.right * (segFacing[i] == 0 ? 1 : segFacing[i]), Vector3.up), k * 0.05f);
            }
            {
                float k = Mathf.Clamp01((defeatT - burstAt - 0.2f) / 1.6f);
                k = k * k * (3f - 2f * k);
                float tremble = defeatT < burstAt ? Mathf.Sin(defeatT * 90f) * 0.08f : 0f;
                head.position = new Vector3(deathHead.x + tremble, Mathf.Lerp(deathHead.y, bottom + 0.2f, k), Z);
                head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(new Vector3(headFacing, -0.5f, 0f), Vector3.up), dt * 2f);
                jaw.localRotation = Quaternion.Euler(Mathf.Lerp(30f, 14f, k), 0f, 0f);
                if (t0 < burstAt + 0.9f && defeatT >= burstAt + 0.9f) Splash(deathHead.x, 2.4f);
            }
            if (t0 < cfg.defeatPurifyDelay && defeatT >= cfg.defeatPurifyDelay)
            {
                transform.position = new Vector3(deathHead.x, arena.Surface - 1f, Z); // the purification wave starts from where it fell
                Pose(0f); // children keep their world places (deathPos), head included below
                Purify();
                game.OnBossDefeated();
            }
            if (defeatT >= cfg.defeatPurifyDelay)
            {
                // keep the sunk body where it lies after the root moved
                for (int i = 0; i < segs.Length; i++)
                {
                    float k = Mathf.Clamp01((defeatT - burstAt - (segs.Length - i) * 0.04f) / 1.4f);
                    k = k * k * (3f - 2f * k);
                    segs[i].position = new Vector3(deathPos[i].x, Mathf.Lerp(deathPos[i].y, bottom + Mathf.Sin(deathPos[i].x * 0.9f) * 0.3f, k), Z);
                }
            }
        }
    }

    /// <summary>A crystal shard spat by the serpent: a ballistic arc; it hurts on touching the hero and shatters on rock
    /// or water.</summary>
    public sealed class SerpentShard : MonoBehaviour
    {
        ZoneGame game; Vector2 v; float g, radius, surface, life = 3f, dropX = float.NaN; int damage; Func<Vector2, bool> solid;

        /// <summary>Launches the shard; once over <paramref name="dropAt"/> (if given) it stops drifting and falls straight.</summary>
        public void Init(ZoneGame zg, Vector2 velocity, float gravity, float r, int hearts, float waterSurface, Func<Vector2, bool> solidAt, float dropAt = float.NaN)
        { game = zg; v = velocity; g = gravity; radius = r; damage = hearts; surface = waterSurface; solid = solidAt; dropX = dropAt; Face(); }

        void Face() => transform.rotation = Quaternion.FromToRotation(Vector3.down, new Vector3(v.x, v.y, 0f).normalized);

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            v.y -= g * dt;
            var p = transform.position + new Vector3(v.x, v.y, 0f) * dt;
            if (!float.IsNaN(dropX) && v.x != 0f && (p.x - dropX) * Mathf.Sign(v.x) >= 0f) { p.x = dropX; v.x = 0f; }
            transform.position = p; Face();
            if (BossHazards.Active)
            {
                // where it will come down to the hero's height
                var hb = game.PlayerBounds; Vector2 q = p, vv = v; float tt = 0f;
                while (tt < 2f && (q.y > hb.min.y + 1.2f || vv.y > 0f)) { vv.y -= g * 0.02f; q += vv * 0.02f; tt += 0.02f; }
                BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(q.x - radius - 0.3f, hb.min.y, 2f * radius + 0.6f, 2.6f), Mathf.Max(0f, tt - 0.1f), 0.2f);
            }
            if (game.PlayerBounds.Intersects(new Bounds(new Vector3(p.x, p.y, 0f), new Vector3(radius * 2f, radius * 2f, 4f))))
            { game.HurtPlayer(p.x, damage); Break(true); return; }
            if (p.y < surface) { game.Fx.Splash(new Vector3(p.x, surface, 0f), 0.9f); Destroy(gameObject); return; }
            if ((solid != null && solid(new Vector2(p.x, p.y))) || life <= 0f) Break(false);
        }

        void Break(bool hitHero)
        {
            game.Fx.Play("hit-spark", new Vector3(transform.position.x, transform.position.y, 0f), hitHero ? 1f : 0.8f, false, -1.3f);
            Nucleo.Audio.NucleoAudio.Current?.Play("crystal_fall", transform.position, 0.35f);
            Destroy(gameObject);
        }
    }

    /// <summary>A piece of the shattered crystal armour: flies, spins, falls into the lake and is gone.</summary>
    public sealed class SerpentDebris : MonoBehaviour
    {
        Vector3 v, spin; float surface, life = 2.5f;

        /// <summary>Throws the piece.</summary>
        public void Init(Vector3 velocity, float waterSurface)
        {
            v = velocity; surface = waterSurface;
            spin = new Vector3(Mathf.Sin(velocity.x * 13f), Mathf.Cos(velocity.y * 7f), Mathf.Sin(velocity.y * 3f)) * 400f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt; v.y -= 20f * dt;
            transform.position += v * dt;
            transform.Rotate(spin * dt, Space.World);
            if (life <= 0f || (transform.position.y < surface - 0.5f && v.y < 0f))
            {
                ZoneGame.Current?.Fx.Splash(new Vector3(transform.position.x, surface, 0f), 0.8f);
                Destroy(gameObject);
            }
        }
    }
}
