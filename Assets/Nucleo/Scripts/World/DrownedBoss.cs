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
    /// and was taken by the corruption, now a huge waterlogged frog. Model: Quaternius "Frog" (CC0, Assets/Art/CREDITS.md)
    /// baked to vertex frames (Assets/Art/Models/Creatures/ahogado.bytes) with its own clips plus the frog clips keyframed
    /// on the same rig (tools/art/blender/frog_clips.py: Crouch, Launch, Tuck, Flop, Slip, Swell, Spew), bloated and
    /// recoloured waterlogged grey-green with pale glowing eyes, corrupt violet crystals on her back, weed at her jaw.
    /// Mind and numbers: <see cref="DrownedBrain"/>, Assets/Nucleo/Data/ahogado.json (design/combate/jefes-mecanicas.md,
    /// "M3 — El Ahogado: la rana").
    /// <para>She hops in quick seeded chains (crouch, spring, a parabola with the body pitched along it and stretched,
    /// the landing squashed with a jiggle and a splash), leaps across the arena when the hero is far, belly-flops onto him
    /// (a shadow on the floor follows him, then locks; the impact throws two waves along the floor: jump them) and spits
    /// globs that leave puddles (they slow the run). Landing a leap or a flop on her own puddle she slips: feet out, on
    /// her back kicking, exposed, punches doing double damage. Phase 2: faster, longer chains, a fan of three globs.
    /// Defeat: she falls, the crystals burst, the drowned green light clears to calm water.</para>
    /// </summary>
    public sealed class DrownedBoss : MonoBehaviour, IPunchable, IZoneBoss
    {
        /// <summary>Depth of the body behind the hero's plane (as the golem guardian).</summary>
        const float Z = 0.3f;
        /// <summary>Yaw of her front (model +z) toward the way she faces, turned three-quarters to the camera.</summary>
        const float FacingYaw = 140f;
        /// <summary>Depth of what lies on the floor (puddles, shadows, the flop's spot): toward the camera, on the floor's
        /// front lip, so the side view sees them.</summary>
        const float StainZ = -1f;

        ZoneGame game;
        DrownedConfig cfg;
        DrownedBrain brain;
        BakedModel model;
        BakedPlayer anim;
        Transform pose, yaw, modelT, throat, shadow, marker, markerRim;
        BoxCollider col;
        IReadOnlyDictionary<string, TextAsset> models;
        static readonly Dictionary<string, List<ObjLoader.Part>> meshCache = new();
        readonly List<(Transform t, int v, int from, Quaternion twist)> pins = new();
        readonly List<Transform> burstOnDefeat = new();
        readonly List<GameObject> live = new();
        readonly List<Transform> puddleViews = new();
        readonly List<Material> mats = new();
        Material skin, belly, head, eyes, pupils, crystal, weed, water, glob, puddleDeep, puddleMid, puddleShine, shade, clean, cleanBelly;
        float modelScale, floorY, minX, maxX, life, flash, defeatT = -1f, killAt = -1f, lean, yawDeg, fxT, sink, jigT = 9f, jigA, skid, upT, pivot;
        int punchFrame = -1, mouthV = -1;
        bool punchResult, engaged, corpse;
        DrownedState lastState = DrownedState.Dormant;
        ZoneLightDef calmLight;

        /// <inheritdoc/>
        public float Health => brain != null ? brain.Health : 100f;
        /// <inheritdoc/>
        public bool Defeated => corpse || (brain != null && brain.State == DrownedState.Defeated);
        /// <inheritdoc/>
        public BossStageDef Stage => cfg?.stage ?? new BossStageDef();
        /// <inheritdoc/>
        public float IntroRoar { get; set; } = -1f;
        /// <inheritdoc/>
        public Vector3 Focus => new Vector3(transform.position.x, floorY + (cfg?.height ?? 3.6f) * 0.6f, transform.position.z);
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

        /// <summary>Builds her crouched on the grate, feet at <paramref name="feet"/>, facing left. The arena runs from
        /// <paramref name="arenaMin"/> to <paramref name="arenaMax"/> (inner wall faces); the grate bounds
        /// <paramref name="pitLo"/>..<paramref name="pitHi"/> and <paramref name="tentacleBaked"/> are no longer used (the
        /// frog fights on the whole floor; the tentacle sweep is gone).</summary>
        public void Build(ZoneGame g, DrownedConfig config, TextAsset baked, TextAsset tentacleBaked, IReadOnlyDictionary<string, TextAsset> modelSet,
            Vector2 feet, float arenaMin, float arenaMax, float pitLo, float pitHi, ZoneLightDef baseLight)
        {
            game = g; cfg = config ?? new DrownedConfig(); models = modelSet;
            floorY = feet.y; minX = arenaMin; maxX = arenaMax;
            brain = new DrownedBrain(cfg, arenaMin, arenaMax, pitLo, pitHi, feet.x);
            crowd = new CrowdGuardDriver(g, cfg.crowd, cfg.bodyWidth * 0.5f, "Drowned");
            string forced = ZoneGame.QaArg("-nucleoBossAttack", "");
            crowd.Guard.Forced = forced == "crowd";
            // -nucleoBossAttack flop | spit | spit,flop (captures: one attack, or a cycle of them)
            var cyc = new List<DrownedAttack>();
            foreach (var part in forced.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (Enum.TryParse(part.Trim(), true, out DrownedAttack a)) cyc.Add(a);
            if (cyc.Count == 1) brain.Forced = cyc[0]; else if (cyc.Count > 1) brain.ForcedCycle = cyc.ToArray();
            brain.TookOff += OnTookOff;
            brain.Landed += OnLanded;
            brain.Flopped += OnFlopped;
            brain.Slipped += OnSlipped;
            brain.Spat += OnSpat;
            brain.PuddleMade += x => Splash(x, 0.9f);
            brain.PuddleUsed += x => Splash(x, 0.7f);
            brain.PhaseShifted += OnOverflow;
            brain.Recomposed += () =>
            {
                // the window is spent: she shakes the blow off (Story: jefes-ritmo)
                Debug.Log($"[Drowned] recomposed t={Time.time:F2}");
                Splash(brain.X, 0.9f);
            };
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
            water = Mat("1e3a3c", "3d6a66", "6fa894", "b8e8cc");
            glob = Mat("1e3a34", "4a8a78", "9fe0c0", "e0fff0"); glob.SetColor("_Emission", NucleoPalette.Hex("8fe0b8") * 0.35f);
            // her spit on the floor: flat, in the drowned palette, three toon steps from the deep edge to a wet shine; no
            // emission (no glow halo), so it reads as liquid lying on the stone
            puddleDeep = Mat("10201e", "1d3632", "2c4c46", "3e625a");
            puddleMid = Mat("1c3632", "33584f", "4f7c70", "6f9c8c");
            puddleShine = Mat("4f7c70", "7fae9c", "a8d4c0", "d4f0e0");
            // the shadow of a jump and the flop's spot: a dark stain on the floor
            shade = Mat("05090a", "0a1214", "101a1c", "16221f");
            // purified: the drowned grey-green washed clean, with deeper shadows so the resting body reads over the pale water
            clean = Mat("182420", "3a5446", "6a8c72", "a4c09c");
            cleanBelly = Mat("2e3a32", "5e7262", "92a88a", "c8d6b4");

            pose = new GameObject("Pose").transform; pose.SetParent(transform, false);
            yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
            modelT = new GameObject("Model").transform; modelT.SetParent(yaw, false);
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
            foreach (var clip in new[] { "Crouch", "Launch", "Tuck", "Flop", "Slip", "Swell", "Spew" })
                if (!anim.Has(clip)) Debug.LogWarning("[Drowned] the model lacks the clip " + clip + " (tools/art/blender/frog_clips.py)");
            AddPins();

            shadow = Stain("JumpShadow", shade);
            marker = Stain("FlopMark", shade);
            markerRim = Stain("FlopRim", puddleMid);

            var c = new GameObject("Body");
            c.transform.SetParent(transform, false);
            col = c.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(cfg.bodyWidth, cfg.height, 3f);
            col.transform.localPosition = new Vector3(0f, cfg.height * 0.5f, 0f);
            Face(brain.Facing, true);
            Place();
        }

        /// <summary>A flat stain on the floor (shadows, the flop's spot), hidden until used.</summary>
        Transform Stain(string name, Material m)
        {
            var root = new GameObject(name).transform;
            Put(root, "Pebble_Round_2", Vector3.one, Vector3.zero, Quaternion.identity, m, true);
            root.gameObject.SetActive(false);
            live.Add(root.gameObject);
            return root;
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
            Debug.Log($"[Drowned] pins mouth={mouthV} crystals={burstOnDefeat.Count} scale={modelScale:F2} feet={transform.position}");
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
            yawDeg = snap ? want : Mathf.MoveTowards(yawDeg, want, Time.deltaTime * 900f);
            yaw.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        /// <summary>Feet on the floor plus the jump; the body pitches about its middle in the air (<see cref="pivot"/>),
        /// about its feet on the ground.</summary>
        void Place()
        {
            // tipped toward lying (the belly-flop), her middle comes down so the body rests on the floor, not over it
            float drop = Mathf.Max(0f, pivot - cfg.height * 0.3f) * Mathf.Abs(Mathf.Sin(lean * Mathf.Deg2Rad));
            transform.position = new Vector3(brain.X + skid, floorY + brain.Height - sink * cfg.height - drop, Z);
            pose.localPosition = new Vector3(0f, pivot, 0f);
            yaw.localPosition = new Vector3(0f, -pivot, 0f);
            pose.localRotation = Quaternion.Euler(0f, 0f, -lean * brain.Facing);
            PlacePins();
        }

        /// <summary>Holds <paramref name="clip"/> at <paramref name="phase"/> (the brain's clock drives the pose).</summary>
        void Show(string clip, float phase)
        {
            anim.Play(clip, false);
            anim.Speed = 0f;
            anim.Seek(Mathf.Clamp01(phase));
        }

        void Loop(string clip, float speed)
        {
            anim.Play(clip, true);
            anim.Speed = speed;
        }

        static float Smooth(float a, float b, float k) { k = Mathf.Clamp01((k - a) / Mathf.Max(1e-4f, b - a)); return k * k * (3f - 2f * k); }

        /// <summary>Starts the landing jiggle (the belly and body wobbling after an impact).</summary>
        void Jiggle(float amount) { jigT = 0f; jigA = amount; }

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
            float hitY = floorY + brain.Height + cfg.height * (brain.IsSlipped ? 0.25f : 0.45f);
            if (crowd != null && crowd.Deflect(brain.X, hitY, punchFacing)) return true;
            if (brain.Deflects) { crowd?.Clang(brain.X, hitY, punchFacing, brain.IsShifting ? "phase shift" : "composed"); return true; }
            var zg = ZoneGame.Current;
            float dmg = zg != null ? zg.KnucklePunch(cfg.punchDamage) * zg.PunchDamageMult * zg.PunchFinisherMult : cfg.punchDamage;
            bool doubled = brain.IsSlipped;
            if (!brain.Hit(dmg, out bool beaten)) return false;
            crowd?.NoteHit();
            zg?.NotePunchLanded();
            flash = 0.12f;
            Jiggle(doubled ? 0.12f : 0.06f);
            var at = new Vector3(brain.X + skid - punchFacing * cfg.bodyWidth * 0.4f, hitY, 0f);
            game.Fx.Play("punch-hit", at, doubled ? 1.5f : 1.1f, punchFacing < 0, -1.3f);
            if (doubled) game.Fx.Play("hit-spark", at + Vector3.up * 0.3f, 1.2f, punchFacing > 0, -1.3f);
            Debug.Log($"[Drowned] punched -{dmg * (doubled ? cfg.slipDamageMult : 1f):F2}{(doubled ? " (x2 slipped)" : "")} health={brain.Health:F2} state={brain.State}");
            if (beaten) BeginDefeat();
            return true;
        }

        /// <summary>The room is loaded after she was beaten: she rests in the grate, purified, no collision; the water
        /// light stays calm.</summary>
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
            anim.Play("Hit", false, true); anim.Speed = 1f;
            skid = 0f; pivot = 0f;
            if (shadow != null) shadow.gameObject.SetActive(false);
            if (marker != null) { marker.gameObject.SetActive(false); markerRim.gameObject.SetActive(false); }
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
            game?.SetPlayerSpeedScale(1f);
            if (!corpse && defeatT < 0f) ZoneLight.SetOverride(null, 0f);
        }

        void ClearAttacks()
        {
            foreach (var g in live)
                if (g != null && g.transform != shadow && g.transform != marker && g.transform != markerRim && !puddleViews.Contains(g.transform)) Destroy(g);
            live.RemoveAll(g => g == null);
        }

        void Sfx(string name, float volume) => Nucleo.Audio.NucleoAudio.Current?.Play(name, transform.position, volume);

        Rect HeroRect()
        {
            var b = game.PlayerBounds;
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        // What the QA fight pilot reads (Gameplay/BossPilot.cs): where she takes a punch and what is about to hurt.
        void PilotReport(DrownedState st)
        {
            int f = Time.frameCount;
            bool open = (brain.IsRecovering || brain.IsSlipped) && !crowd.Busy;
            BossHazards.Target(f, new Vector2(brain.X + skid, floorY + brain.Height + 1.2f), cfg.bodyWidth * 0.5f, open, !crowd.Busy && !brain.Deflects, 0, minX, maxX, floorY, st.ToString(), brain.Phase2 ? 2 : 1);
            if (st is DrownedState.FlopTelegraph or DrownedState.FlopAir)
            {
                float eta = st == DrownedState.FlopTelegraph ? Mathf.Max(0f, brain.TelegraphTime - brain.StateTime) + DrownedRules.AirTime(cfg.flopHeight, cfg.gravity)
                    : Mathf.Max(0f, brain.JumpAir * (1f - brain.JumpK));
                BossHazards.Report(f, 1, new Rect(brain.FlopTargetX - cfg.flopWidth * 0.5f, floorY, cfg.flopWidth, cfg.flopSlamHeight), eta, 0.15f);
            }
            if (brain.IsMoving && brain.JumpPhase is DrownedJumpPhase.Crouch or DrownedJumpPhase.Air)
            {
                float eta = brain.JumpPhase == DrownedJumpPhase.Crouch ? brain.JumpCrouch * (1f - brain.JumpK) + brain.JumpAir : brain.JumpAir * (1f - brain.JumpK);
                BossHazards.Report(f, 3, new Rect(brain.JumpTo - cfg.bodyWidth * 0.4f, floorY, cfg.bodyWidth * 0.8f, cfg.height * 0.6f), eta, 0.1f);
            }
        }

        /// <summary>A splash of her water (and a few drops) at x on the floor.</summary>
        void Splash(float x, float size)
        {
            game.Fx.Play("drip-splash", new Vector3(x, floorY, 0f), 1.2f * size, x > brain.X, -1.1f);
            game.Fx.Play("drip-splash", new Vector3(x + 0.5f * size, floorY, 0f), 0.8f * size, x < brain.X, -1.1f);
        }

        /// <summary>A bubble rising off her at x.</summary>
        void Bubble(float x, float size)
        {
            var go = new GameObject("Bubble");
            go.transform.position = new Vector3(x, floorY + 0.05f, -0.6f);
            Put(go.transform, "Pebble_Round_1", Vector3.one * size, Vector3.zero, Quaternion.Euler(0f, x * 50f, 0f), glob);
            go.AddComponent<DrownedBubble>().Init(0.5f + 0.4f * size, 0.45f + size * 0.4f);
            live.Add(go);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || brain == null || anim == null || corpse) return;
            float dt = Time.deltaTime;
            life += dt; flash -= dt; jigT += dt; upT -= dt;
            if (defeatT >= 0f) { UpdateDefeat(dt); return; }
            if (killAt > 0f && engaged && life >= killAt) { brain.Kill(); BeginDefeat(); return; } // -nucleoBossKillAt (captures)

            var hero = game.PlayerPosition;
            // her answer to a hero glued to her eats into a punish window or the poise, never into a jump
            if (!crowd.Tick(dt, brain.X, floorY, brain.State == DrownedState.Wade || brain.IsRecovering) || brain.IsRecovering) brain.Tick(dt, hero.x);
            var st = brain.State;
            if (st != lastState) OnEnter(st, lastState);
            lastState = st;
            if (BossHazards.Active) PilotReport(st);

            float k = brain.TelegraphProgress, targetLean = 0f, glow = 0f, sy = 1f, targetPivot = 0f, targetSkid = 0f;
            float rec = brain.IsRecovering ? Mathf.Clamp01(brain.StateTime / Mathf.Max(0.05f, brain.RecoverTime)) : 0f;
            bool lying = false, leanSnap = false;
            switch (st)
            {
                case DrownedState.Dormant when IntroRoar > 0f:
                    // the intro: she rears up and swells her throat in a long croak, the crystals and eyes glowing
                    Show("Swell", Mathf.Sqrt(IntroRoar));
                    targetLean = Mathf.Lerp(8f, -6f, IntroRoar); glow = IntroRoar;
                    Drip(0.15f);
                    break;
                case DrownedState.Dormant:
                    Loop("Idle", 0.5f);
                    targetLean = 8f;
                    Drip(0.9f);
                    break;
                case DrownedState.Wade:
                    if (upT > 0f) { Show("Slip", Mathf.Lerp(1f, 0.78f, upT / 0.3f)); break; } // finishing scrambling up
                    // the poised beat: low and ready, breathing fast (never long: the SPEED rule)
                    Loop("Idle", 1.6f);
                    targetLean = 6f;
                    sy = 1f - 0.03f * Mathf.Abs(Mathf.Sin(life * 9f));
                    Drip(0.5f);
                    break;
                case DrownedState.Hop:
                case DrownedState.Leap:
                    JumpPose(st == DrownedState.Leap, ref targetLean, ref sy, ref targetPivot);
                    leanSnap = brain.JumpPhase == DrownedJumpPhase.Air;
                    break;
                case DrownedState.FlopTelegraph:
                {
                    // the crouch deepens, trembling, the throat puffing; the spot appears under the hero
                    Show("Crouch", 0.35f + 0.65f * k);
                    sy = 1f - 0.1f * k;
                    targetLean = 4f + 6f * k;
                    glow = 0.3f + 0.5f * k;
                    skidT = Mathf.Sin(life * 70f) * 0.04f * k;
                    break;
                }
                case DrownedState.FlopAir:
                {
                    float a = brain.JumpK;
                    if (a < 0.14f) Show("Launch", a / 0.14f);
                    else Show("Flop", (a - 0.14f) / 0.86f);
                    float v = brain.Velocity.y / Mathf.Max(0.1f, 4f * cfg.flopHeight / Mathf.Max(0.05f, brain.JumpAir));
                    sy = 1f + 0.12f * Mathf.Abs(v);
                    // nose up on the way up; she tips belly-down as she comes down on the spot
                    targetLean = Mathf.Lerp(-18f, 80f, Smooth(0.35f, 0.95f, a));
                    targetPivot = cfg.height * 0.42f;
                    leanSnap = true; glow = 0.6f;
                    break;
                }
                case DrownedState.FlopRecover:
                {
                    // belly-down on the stone, splayed and winded, then she pushes up into a crouch (the punish window)
                    lying = rec < 0.55f;
                    if (lying) { Show("Flop", 1f); targetLean = 80f; targetPivot = cfg.height * 0.42f; }
                    else { Show("Crouch", 1f - Smooth(0.55f, 1f, rec)); targetLean = 80f * (1f - Smooth(0.55f, 0.8f, rec)); targetPivot = cfg.height * 0.42f * (1f - Smooth(0.55f, 0.8f, rec)); }
                    sy = 1f - 0.22f * Mathf.Clamp01(1f - brain.StateTime / 0.18f);
                    leanSnap = brain.StateTime < 0.05f;
                    Drip(0.2f);
                    break;
                }
                case DrownedState.Slipped:
                {
                    // feet shot out from under her, on her back legs kicking, then rocking back up (frog_clips.py "Slip")
                    float s = brain.StateTime / Mathf.Max(0.1f, cfg.slipTime);
                    Show("Slip", s);
                    lying = s > 0.12f && s < 0.85f;
                    targetSkid = brain.Facing * 0.7f * Smooth(0f, 0.25f, s);
                    glow = 0f;
                    break;
                }
                case DrownedState.SpitTelegraph:
                {
                    // the throat swells with pale green light; she rears back
                    Show("Swell", k);
                    targetLean = -6f * k; glow = 0.4f + 0.6f * k;
                    if (throat != null && throat.childCount > 0)
                    {
                        var orb = throat.GetChild(0);
                        orb.gameObject.SetActive(true);
                        orb.localScale = Vector3.one * (0.5f + 1.1f * k + 0.1f * Mathf.Sin(life * 30f));
                    }
                    break;
                }
                case DrownedState.Spit:
                    Show("Spew", 0.55f * brain.StateTime / Mathf.Max(0.05f, cfg.spitTime));
                    targetLean = 10f; glow = 0.6f;
                    if (throat != null && throat.childCount > 0) throat.GetChild(0).gameObject.SetActive(false);
                    break;
                case DrownedState.SpitRecover:
                    if (brain.StateTime < 0.3f) Show("Spew", 0.55f + 0.45f * brain.StateTime / 0.3f);
                    else Loop("Idle", 1.2f);
                    targetLean = 10f * (1f - rec);
                    break;
                case DrownedState.Overflow:
                {
                    // phase 2: she rears up croaking, the throat pumping, the drowned glow full; punches clang off
                    float a = Mathf.Clamp01(brain.StateTime / Mathf.Max(0.1f, cfg.phaseShiftTime));
                    Show("Swell", 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(a * Mathf.PI * 3f)));
                    targetLean = -12f * Mathf.Sin(a * Mathf.PI); glow = 1f;
                    fxT -= dt;
                    if (fxT <= 0f)
                    {
                        fxT = 0.16f;
                        float side = Mathf.Sin(life * 17f) >= 0f ? 1f : -1f;
                        Splash(brain.X + side * cfg.bodyWidth * (0.75f + 0.25f * Mathf.Abs(Mathf.Sin(life * 9f))), 0.7f);
                        Bubble(brain.X - side * cfg.bodyWidth * 0.8f, 0.25f);
                    }
                    break;
                }
            }
            if (crowd.Busy)
            {
                // her answer to a hero at her feet: she puffs up (the warning), then slaps the water down around her
                float w = crowd.Warn;
                bool warn = crowd.Guard.State == CrowdGuardState.Telegraph;
                Show("Swell", warn ? w : 0.2f);
                targetLean = warn ? -8f * w : crowd.Guard.State == CrowdGuardState.Burst ? 18f : 6f;
                glow = warn ? 0.4f + 0.6f * w : crowd.Guard.State == CrowdGuardState.Burst ? 1f : 0.2f;
                if (warn) Drip(0.12f);
            }
            // the belly jiggle after an impact (a damped wobble of the whole body's height against its width)
            float jig = jigA * Mathf.Exp(-jigT * 7f) * Mathf.Sin(jigT * 34f);
            sy += jig;
            float sxz = 1f / Mathf.Sqrt(Mathf.Max(0.3f, sy));
            modelT.localScale = new Vector3(sxz, sy, sxz) * modelScale;
            col.size = new Vector3(cfg.bodyWidth * (lying ? 1.3f : 1f), cfg.height * (lying ? 0.5f : 1f), 3f);
            col.transform.localPosition = new Vector3(0f, col.size.y * 0.5f, 0f);
            lean = leanSnap ? targetLean : Mathf.MoveTowards(lean, targetLean, dt * 320f);
            pivot = leanSnap ? targetPivot : Mathf.MoveTowards(pivot, targetPivot, dt * 12f);
            skid = Mathf.MoveTowards(skid, targetSkid + skidT, dt * 6f); skidT = 0f;
            Face(brain.Facing);
            anim.Tick(dt);
            Place();
            Glow(glow);
            UpdateStains(st);
            UpdatePuddles();
            ZoneLight.SetOverride(null, 0f);
        }

        float skidT;

        /// <summary>The hop or leap: crouch (deepening), spring (stretched, legs firing), the arc (pitched along its
        /// slope, legs tucked), the landing (squashed, the jiggle).</summary>
        void JumpPose(bool big, ref float targetLean, ref float sy, ref float targetPivot)
        {
            float a = brain.JumpK;
            switch (brain.JumpPhase)
            {
                case DrownedJumpPhase.Crouch:
                    Show("Crouch", (big ? 1f : 0.6f) * Mathf.Sqrt(a));
                    sy = 1f - (big ? 0.08f : 0.05f) * a;
                    targetLean = big ? 8f * a : 4f * a;
                    break;
                case DrownedJumpPhase.Air:
                {
                    if (a < 0.16f) Show("Launch", a / 0.16f);
                    else Show("Tuck", Mathf.Min(1f, (a - 0.16f) / 0.6f));
                    float vmax = 4f * brain.JumpApex / Mathf.Max(0.05f, brain.JumpAir);
                    float v = brain.Velocity.y / Mathf.Max(0.1f, vmax);
                    sy = 1f + (big ? 0.14f : 0.1f) * Mathf.Abs(v) * (v > 0f ? 1f : 0.7f);
                    // the body follows the arc: nose up as she rises, nose down as she drops
                    float slope = Mathf.Atan2(brain.Velocity.y, Mathf.Abs(brain.Velocity.x) + 3f) * Mathf.Rad2Deg;
                    targetLean = -slope * (big ? 0.55f : 0.45f);
                    targetPivot = cfg.height * 0.42f;
                    break;
                }
                case DrownedJumpPhase.Land:
                    Show("Land", 0.45f + 0.55f * a);
                    float hit = (1f - a) * (1f - a);
                    sy = 1f - (big ? 0.24f : 0.16f) * hit;
                    targetLean = (big ? 10f : 6f) * (1f - a);
                    break;
            }
        }

        // the shadow under her in a jump; the flop's spot on the floor (it follows the hero, then locks and darkens)
        void UpdateStains(DrownedState st)
        {
            bool air = brain.Height > 0.05f;
            shadow.gameObject.SetActive(air && st != DrownedState.FlopAir);
            if (air)
            {
                float h = Mathf.Clamp01(brain.Height / 5f);
                shadow.position = new Vector3(brain.X, floorY, StainZ);
                shadow.localScale = new Vector3(cfg.bodyWidth * (1f - 0.45f * h), 0.16f, 1.2f * (1f - 0.45f * h));
            }
            bool flop = st is DrownedState.FlopTelegraph or DrownedState.FlopAir;
            marker.gameObject.SetActive(flop);
            markerRim.gameObject.SetActive(flop && brain.FlopLocked);
            if (flop)
            {
                float g = st == DrownedState.FlopTelegraph ? 0.35f * brain.TelegraphProgress : 0.35f + 0.65f * brain.JumpK;
                float w = cfg.flopWidth * (0.55f + 0.45f * g);
                float pulse = brain.FlopLocked ? 1f + 0.05f * Mathf.Sin(life * 40f) : 1f;
                marker.position = new Vector3(brain.FlopTargetX, floorY, StainZ);
                marker.localScale = new Vector3(w * pulse, 0.24f, 1.5f * (0.55f + 0.45f * g));
                markerRim.position = marker.position + new Vector3(0f, -0.02f, 0.05f);
                markerRim.localScale = new Vector3(w * pulse + 0.45f, 0.2f, marker.localScale.z + 0.3f);
            }
        }

        void Drip(float every)
        {
            fxT -= Time.deltaTime;
            if (fxT > 0f) return;
            fxT = every * (0.7f + 0.6f * Mathf.Abs(Mathf.Sin(life * 3.1f)));
            float x = brain.X + Mathf.Sin(life * 5.3f) * cfg.bodyWidth * 0.4f;
            game.Fx.Play("drip-splash", new Vector3(x, floorY, 0f), 0.55f, Mathf.Sin(life * 2f) > 0f, -1.1f);
        }

        void Glow(float g)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(life * 3f);
            float dazed = brain.IsSlipped ? 0.35f : 1f;
            eyes.SetColor("_Emission", NucleoPalette.Hex("b8f0cc") * (0.8f + 0.9f * g) * pulse * dazed);
            crystal.SetColor("_Emission", Color.Lerp(NucleoPalette.Hex("9c3c9e") * (Phase2 ? 0.8f : 0.45f), NucleoPalette.Hex("d055c9") * 1.3f, g));
            glob.SetColor("_Emission", NucleoPalette.Hex("8fe0b8") * (0.3f + 0.4f * g));
            var fl = flash > 0f ? Color.white * (flash / 0.12f) * 0.6f : Color.black;
            foreach (var m in new[] { skin, head, belly }) m.SetColor("_Emission", fl);
        }

        void OnEnter(DrownedState s, DrownedState from)
        {
            switch (s)
            {
                case DrownedState.Wade:
                    if (from == DrownedState.Slipped) upT = 0.3f;
                    break;
                case DrownedState.FlopTelegraph:
                    Debug.Log($"[Drowned] telegraph flop t={Time.time:F2} tel={brain.TelegraphTime:F2} at={brain.FlopTargetX:F1}");
                    Sfx(cfg.flopTellSound, cfg.flopTellVolume);
                    break;
                case DrownedState.SpitTelegraph:
                    Debug.Log($"[Drowned] telegraph spit t={Time.time:F2} tel={brain.TelegraphTime:F2}");
                    Sfx(cfg.spitTellSound, cfg.spitTellVolume);
                    break;
                case DrownedState.FlopRecover:
                case DrownedState.SpitRecover:
                    Debug.Log($"[Drowned] recover (punish) {s} t={Time.time:F2}");
                    break;
            }
        }

        // ------------------------------------------------------------------ events
        void OnTookOff(float from, float to, bool big)
        {
            Debug.Log($"[Drowned] {(brain.State == DrownedState.FlopAir ? "flop" : big ? "leap" : "hop")} {from:F1}->{to:F1} apex={brain.JumpApex:F1} air={brain.JumpAir:F2} t={Time.time:F2}");
            if (big) Sfx(cfg.leapSound, cfg.leapVolume); else Sfx(cfg.hopSound, cfg.hopVolume);
            game.Fx.Play("dust-poof", new Vector3(from, floorY, 0f), big ? 1.1f : 0.7f, to < from, -1.1f);
            if (big) Splash(from, 0.9f);
        }

        void OnLanded(float x, bool big)
        {
            Sfx(cfg.landSound, cfg.landVolume * (big ? 1.2f : 0.8f));
            Jiggle(big ? 0.1f : 0.06f);
            game.Fx.Play(big ? "heavy-landing" : "dust-poof", new Vector3(x, floorY, 0f), big ? 1.2f : 0.8f, false, -1.1f);
            Splash(x, big ? 1f : 0.6f);
            if (big) game.Shake(0.1f);
            // landing on the hero (he walked under her): a heart
            if (DrownedRules.Touches(x, floorY, cfg.bodyWidth * 0.8f, cfg.height * 0.6f, HeroRect())) game.HurtPlayer(x, cfg.damage);
        }

        void OnFlopped(float x, bool slipped)
        {
            Debug.Log($"[Drowned] flop lands x={x:F1} slipped={slipped} t={Time.time:F2}");
            game.Shake(slipped ? 0.18f : 0.3f);
            Sfx(cfg.flopSound, cfg.flopVolume);
            Jiggle(0.16f);
            game.Fx.Play("heavy-landing", new Vector3(x, floorY, 0f), 1.6f, false, -1.1f);
            Splash(x - 1f, 1.4f); Splash(x + 1f, 1.4f);
            if (DrownedRules.Touches(x, floorY, cfg.flopWidth, cfg.flopSlamHeight, HeroRect())) game.HurtPlayer(x, BossDamage.Hearts(cfg.flopHearts, cfg.damage));
            if (slipped) return; // the puddle takes the blow: no waves
            game.Fx.Play("boss-quake", new Vector3(x, floorY, 0f), 1.1f, false, -1.1f);
            float half = cfg.flopWidth * 0.5f;
            foreach (int dir in new[] { -1, 1 })
            {
                var go = new GameObject("FlopWave");
                go.transform.position = new Vector3(x + dir * half, floorY, 0f);
                // a crest of drowned water running low along the floor
                Put(go.transform, "Pebble_Round_2", new Vector3(cfg.waveWidth, cfg.waveHeight * 1.2f, 0.9f), new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 0f, -dir * 22f), puddleMid, true);
                Put(go.transform, "Pebble_Round_2", new Vector3(cfg.waveWidth * 0.55f, cfg.waveHeight * 0.75f, 0.7f), new Vector3(dir * 0.18f, cfg.waveHeight * 0.35f, -0.1f), Quaternion.Euler(0f, 0f, -dir * 30f), puddleShine, true);
                go.AddComponent<DrownedWave>().Init(game, dir, cfg.waveSpeed, cfg.waveRange, cfg.waveWidth, cfg.waveHeight, cfg.damage, floorY, minX + 0.4f, maxX - 0.4f);
                live.Add(go);
            }
        }

        void OnSlipped(float x)
        {
            Debug.Log($"[Drowned] slipped x={x:F1} t={Time.time:F2} (exposed {cfg.slipTime:F1}s, x{cfg.slipDamageMult:F0})");
            Sfx(cfg.slipSound, cfg.slipVolume);
            Jiggle(0.14f);
            game.Shake(0.12f);
            game.Fx.Play("hit-spark", new Vector3(x, floorY + 0.6f, 0f), 0.9f, false, -1.3f);
        }

        void OnOverflow()
        {
            Debug.Log($"[Drowned] phase 2 t={Time.time:F2}");
            Sfx(cfg.phase2Sound, cfg.phase2Volume);
            game.Shake(0.3f);
            Splash(brain.X - cfg.bodyWidth, 1.2f); Splash(brain.X + cfg.bodyWidth, 1.2f);
        }

        void OnSpat(float[] xs)
        {
            Debug.Log($"[Drowned] spit {string.Join(",", Array.ConvertAll(xs, v => v.ToString("F1")))} t={Time.time:F2}");
            Sfx(cfg.spitSound, cfg.spitVolume);
            var from = throat != null ? (Vector2)throat.position : new Vector2(brain.X, floorY + cfg.height * 0.7f);
            for (int i = 0; i < xs.Length; i++)
            {
                var go = new GameObject("Glob");
                go.transform.position = new Vector3(from.x, from.y, 0f);
                var body = new GameObject("Drop").transform; body.SetParent(go.transform, false);
                body.gameObject.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(7100 + i, new Vector3(0.9f, 0.8f, 0.85f), 2, 0.06f);
                body.gameObject.AddComponent<MeshRenderer>().sharedMaterial = glob;
                float flight = cfg.spitFlight * (1f + 0.12f * i);
                go.AddComponent<DrownedGlob>().Init(game, this, body, from, new Vector2(xs[i], floorY), cfg.spitArc, flight, cfg.globRadius, cfg.damage);
                live.Add(go);
            }
        }

        /// <summary>The tuning (the globs read their landing sound from it).</summary>
        internal DrownedConfig Cfg => cfg;

        /// <summary>A glob landed: a puddle.</summary>
        internal void GlobLanded(float x)
        {
            if (brain == null || brain.State == DrownedState.Defeated) return;
            brain.AddPuddle(x);
        }

        // puddles: her spit lying flat on the floor in three toon steps (deep edge, wet middle, a shine), shrinking as
        // they dry; they slow the hero's run and she slips on them
        void UpdatePuddles()
        {
            var ps = brain.Puddles;
            while (puddleViews.Count < ps.Count)
            {
                var root = new GameObject("Puddle").transform;
                Put(root, "Pebble_Round_2", Vector3.one, Vector3.zero, Quaternion.identity, puddleDeep, true);
                Put(root, "Pebble_Round_2", new Vector3(0.74f, 1.2f, 0.7f), new Vector3(0.04f, 0f, 0.05f), Quaternion.Euler(0f, 12f, 0f), puddleMid, true);
                Put(root, "Pebble_Round_2", new Vector3(0.26f, 1.45f, 0.22f), new Vector3(-0.16f, 0f, 0.18f), Quaternion.Euler(0f, -20f, 0f), puddleShine, true);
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
                float dry = Mathf.Clamp01(p.life / 1f), grow = 1f - Mathf.Pow(1f - Mathf.Clamp01((Puddles0(p) - p.life) / 0.25f), 3f);
                float w = p.width * (0.55f + 0.45f * dry) * (0.4f + 0.6f * grow);
                v.position = new Vector3(p.x, floorY, StainZ);
                v.localScale = new Vector3(w, 0.22f, 1.5f * (0.6f + 0.4f * dry));
            }
            var hero = game.PlayerPosition;
            game.SetPlayerSpeedScale(DrownedRules.SpeedScale(hero.x, game.PlayerGrounded, ps, cfg.puddleSlow));
        }

        float Puddles0(DrownedPuddle p) => p.life > cfg.puddleTime ? cfg.puddleTimePhase2 : Phase2 ? cfg.puddleTimePhase2 : cfg.puddleTime;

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
            // she settles into the grate, slowly, with a last boil of bubbles, and rests there in sight (not under the water)
            sink = Mathf.Clamp01((defeatT - 1.1f) / 1.4f) * cfg.defeatSink;
            float tremble = defeatT < fallAt ? Mathf.Sin(defeatT * 90f) * 0.06f : 0f;
            transform.position = new Vector3(brain.X + tremble, floorY - sink * cfg.height, Z);
            pose.localRotation = Quaternion.identity; pose.localPosition = Vector3.zero; yaw.localPosition = Vector3.zero;
            modelT.localScale = Vector3.one * modelScale;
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

    /// <summary>A wave of drowned water thrown along the floor by the belly-flop: runs low and hurts once on touching the
    /// hero (jump it); gone at the end of its run or at the walls.</summary>
    public sealed class DrownedWave : MonoBehaviour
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
            float k = Mathf.Clamp01(run / Mathf.Max(0.1f, range));
            transform.localScale = new Vector3(1f, 1f - 0.4f * k, 1f); // it wanes as it runs
            fxT -= dt;
            if (fxT <= 0f) { fxT = 0.1f; game.Fx.Play("drip-splash", new Vector3(p.x - dir * 0.2f, floor, 0f), 0.75f, dir < 0, -1.1f); }
            BossHazards.Report(Time.frameCount, GetHashCode(), new Rect(p.x - w * 0.5f, floor, w, h), 0f, 0.1f, dir * speed, float.NaN, true);
            if (!hit && DrownedRules.Touches(p.x, floor, w, h * transform.localScale.y, Hero())) { hit = true; game.HurtPlayer(p.x - dir, damage); }
            if (run >= range || p.x <= lo || p.x >= hi) Destroy(gameObject);
        }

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

    /// <summary>A bubble rising off her: rises a little, wobbles and pops.</summary>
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
