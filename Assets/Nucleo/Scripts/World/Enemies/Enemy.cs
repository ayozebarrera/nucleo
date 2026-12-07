using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// Base of the small enemies (design/mapa/plan-v2.md, "Enemigos"; design/concepto.md, "Decisiones sobre el plan v2"):
    /// a CC0 animated creature (<see cref="BakedModel"/>) recoloured with the corruption palette, with crystal growths
    /// riding on its back. Shared rules, numbers in Assets/Nucleo/Data/enemigos.json (<see cref="EnemyCatalog"/>):
    /// <list type="bullet">
    /// <item>Its body is a trigger (the golem walks through it, like the bosses) that hurts on contact (1 heart, through
    /// <see cref="ZoneGame.HurtPlayer"/> and its invulnerability window).</item>
    /// <item>Punches (<see cref="IPunchable"/>, GiantController.DoPunch) and purifying slams that reach it take hits; each
    /// hit flashes it and knocks it back.</item>
    /// <item>Attacks are telegraphed (≥ 0.4 s, <see cref="AttackCycle"/>).</item>
    /// <item>Defeat (audit row 7, fx-materiales.json "enemyDeath", ≤ 0.5 s): a short hit-stop (the golem freezes, the
    /// body holds as a white flash), a stagger away from the blow with a puff of corruption motes, a collapse with weight
    /// toward the floor, then the body breaks into a few pieces of itself and its zone's material (grit, ash, leaves,
    /// shards) and is gone. Never shrunk: its size does not change.
    /// Not persistent: the room builds it again the next time it is entered.</item>
    /// </list>
    /// Readability (production/qa/evidence/enemigos-legibles): the living creature keeps its own colour, the corruption is
    /// dark violet crystals and spots whose glow pulses. One treatment with the golem and the friend
    /// (design/arte/auditoria-salas.md, "Enemigos"): no ink outline at rest, only the composite's soft depth edge that
    /// everything gets; the outline hull (NucleoToon <c>_HullWidth</c>) is a signal, drawn in magenta only while an
    /// attack is telegraphed. Size, colours and outline come from enemigos.json (<c>size</c>, <c>paint</c>, <c>look</c>).
    /// Cost per enemy: 1 draw call per source material + 1 per growth (crystal/thorn); + 1 hull draw call per material
    /// only during a telegraph.
    /// </summary>
    public abstract class Enemy : RoomEntity, IPunchable, IDashBody
    {
        /// <summary>Corruption motes of the defeat burst.</summary>
        public static readonly Color[] CorruptMotes =
            { NucleoPalette.Hex("2e1636"), NucleoPalette.Hex("4a2156"), NucleoPalette.Hex("6b2d78"), NucleoPalette.Hex("9c3c9e"), NucleoPalette.Hex("d055c9") };
        /// <summary>Hit-stop on defeat (s): the golem freezes and the body holds white this long before it bursts.</summary>
        const float DefeatHold = 0.09f;
        /// <summary>Pulse of the corrupted spots (rad/s).</summary>
        const float PulseSpeed = 2.6f;

        /// <summary>The running zone.</summary>
        protected ZoneGame game;
        /// <summary>Shared tuning of this kind.</summary>
        protected EnemyTuning T;
        /// <summary>Hits left.</summary>
        protected EnemyHealth health;
        float punchCarry; // fractional punch damage carried to the next punch (damage vetas)
        /// <summary>Animation player.</summary>
        protected BakedPlayer anim;
        /// <summary>Pose root (position and surface tilt), its facing child and the scaled model under it.</summary>
        protected Transform pose, yaw, modelT;
        /// <summary>Model units → metres.</summary>
        protected float modelScale = 1f;
        /// <summary>Facing (+1 right, −1 left).</summary>
        protected int facing = 1;
        /// <summary>Per-instance seed (varies growths, colours and phases).</summary>
        protected int seed;
        /// <summary>Knockback velocity (m/s) and time left.</summary>
        protected Vector2 knock; protected float knockT;
        /// <summary>Glow of the corrupted parts, 0..1 (telegraphs).</summary>
        protected float glow;

        BakedModel model;
        BoxCollider hurt;
        MeshFilter hullFilter;
        MeshRenderer hullRenderer;
        EnemyLook look;
        Material hullMat, livingMat, crystalMat;
        readonly List<Material> mats = new();
        readonly List<(Material m, Color e)> glowMats = new();
        readonly List<(Material m, Color peak, Color rest)> tellMats = new();
        readonly List<(Transform t, int v, Quaternion twist)> growths = new();
        float flashT, defeatT = -1f, holdT, pulsePhase;
        bool burst, broken;
        Vector3 defeatScale, defeatPos, defeatWorld;
        Quaternion defeatRot;
        float hitAway = 1f;
        Renderer[] bodyRenderers;

        /// <summary>True until defeated.</summary>
        public bool Alive => defeatT < 0f && health != null && !health.Defeated;
        /// <summary>The contact box is the hit box scaled by this (both sides).</summary>
        const float ContactScale = 0.7f;

        /// <summary>World box of the body that can be hit (contact uses it scaled by ContactScale).</summary>
        public Bounds HurtBounds { get; private set; }

        // ------------------------------------------------------------------ what each enemy says about itself
        /// <summary>This kind's tuning.</summary>
        protected abstract EnemyTuning Tuning(EnemyCatalog c);
        /// <summary>Model asset name ("larva", "polilla", "brote").</summary>
        protected abstract string ModelName { get; }
        /// <summary>Extent of the rest pose that <see cref="Measure"/> picks, in metres (enemigos.json <c>size</c>).</summary>
        protected float Size => T.size;
        /// <summary>Palette (shadow, mid, light, high) and emission for a source material name, from enemigos.json
        /// <c>paint</c> (the entry named like the material, else the one named "*"); <c>corrupt</c> parts pulse slowly,
        /// the <c>tell</c> part lights up when the species announces an attack.</summary>
        protected (string s, string m, string l, string h, float emission, bool corrupt, bool tell) Paint(string sourceMaterial)
        {
            EnemyPaint any = null;
            foreach (var e in T.paint)
            {
                if (e.material == sourceMaterial) return (e.shadow, e.mid, e.light, e.high, e.emission, e.corrupt, e.tell);
                if (e.material == "*") any = e;
            }
            if (any != null) return (any.shadow, any.mid, any.light, any.high, any.emission, any.corrupt, any.tell);
            Debug.LogWarning($"[Enemy] {name}: no paint for '{sourceMaterial}' in enemigos.json");
            return ("1c1924", "2e1636", "4a2156", "6b2d78", 0f, false, false);
        }
        /// <summary>Corruption crystal growths on the back: how many and how long (m).</summary>
        protected virtual (int count, float length) Growths => (3, 0.28f);
        /// <summary>Living thorns all over the parts painted from <c>material</c> (the brote's spines): how many, how long
        /// (m) and their ramp (shadow, mid, light, high).</summary>
        protected virtual (int count, float length, string material, string[] ramp) Thorns => (0, 0f, null, null);
        /// <summary>Hurt box size (m) and its centre relative to the pose root (pose space): enemigos.json
        /// <c>bodyWidth</c>, <c>bodyHeight</c>, <c>bodyY</c>, matched to the visual size.</summary>
        protected virtual (Vector2 size, Vector2 centre) Body => (new Vector2(T.bodyWidth, T.bodyHeight), new Vector2(0f, T.bodyY));
        /// <summary>Yaw (degrees) when facing right: 90 = the model's +x toward the camera... see each enemy.</summary>
        protected virtual float FacingYaw => 110f;
        /// <summary>Model extent (model units) that <see cref="Size"/> sets in metres; default the longest horizontal one.</summary>
        protected virtual float Measure(Bounds rest) => Mathf.Max(rest.size.x, rest.size.z);
        /// <summary>Sets up the behaviour once the model exists.</summary>
        protected abstract void Setup();
        /// <summary>One frame of behaviour while alive.</summary>
        protected abstract void Think(float dt);
        /// <summary>Reaction to a hit that did not defeat it (<paramref name="from"/> = where the hit came from).</summary>
        protected virtual void OnHit(Vector3 from) { }
        /// <summary>False while it cannot be hit nor touched (the lurking root under the floor).</summary>
        protected virtual bool Exposed => true;
        /// <summary>True when a punch from <paramref name="from"/> bounces off (the beetle's front armour).</summary>
        protected virtual bool Deflects(Vector3 from) => false;
        /// <summary>Reaction to a deflected punch (spark, sound).</summary>
        protected virtual void OnDeflect(Vector3 from) { }
        /// <summary>Bounce speed (m/s) when the golem lands on it, 0 = it cannot be landed on (contact hurts as usual).</summary>
        protected virtual float StompBounce => 0f;
        /// <summary>Hits a landing or a Pisotón of <paramref name="hits"/> deals (the crab's shell on top: none; the
        /// golem still bounces off and <see cref="OnDeflect"/> plays).</summary>
        protected virtual int StompHits(int hits) => hits;
        /// <summary>How far below the top of the body the golem's feet may be and still count as a landing.</summary>
        protected virtual float StompMargin => 0.4f;
        /// <summary>Enemies without a baked model (<see cref="ModelName"/> null) build their own body: a mesh (kept
        /// up to date by the enemy; the outline hull follows it) and its materials (made with <see cref="BodyMaterial"/>).</summary>
        protected virtual (Mesh mesh, Material[] materials) BuildBody() => (null, null);

        // ------------------------------------------------------------------ build
        /// <inheritdoc/>
        protected override void Build()
        {
            game = ZoneGame.Current;
            if (game == null) { gameObject.SetActive(false); return; }
            seed = Id.GetHashCode() & 0x7fffff;
            T = Tuning(game.Enemies);
            health = new EnemyHealth(T.hits, T.hitCooldown);
            pose = new GameObject("Pose").transform; pose.SetParent(transform, false);
            yaw = new GameObject("Facing").transform; yaw.SetParent(pose, false);
            modelT = new GameObject("Model").transform; modelT.SetParent(yaw, false);
            pulsePhase = Mathf.Abs(ProcMesh.Hash(seed, 6, 6, 6)) * Mathf.PI * 2f;
            Material[] shared;
            var mf = modelT.gameObject.AddComponent<MeshFilter>();
            var mr = modelT.gameObject.AddComponent<MeshRenderer>();
            if (ModelName == null)
            {
                (bodyMesh, shared) = BuildBody();
                if (bodyMesh == null) { gameObject.SetActive(false); return; }
                mf.sharedMesh = bodyMesh;
            }
            else
            {
                model = BakedModel.Get(game.CreatureModel(ModelName));
                if (model == null) { Debug.LogWarning($"[Enemy] no model '{ModelName}'"); gameObject.SetActive(false); return; }
                var rb = model.RestBounds;
                modelScale = Size / Mathf.Max(0.01f, Measure(rb));
                modelT.localScale = Vector3.one * modelScale;
                shared = new Material[model.Materials.Length];
                for (int i = 0; i < shared.Length; i++)
                {
                    var p = Paint(model.Materials[i]);
                    shared[i] = BodyMaterial(p.s, p.m, p.l, p.h, p.emission, p.corrupt, p.tell);
                }
                anim = new BakedPlayer(model, mf);
            }
            mr.sharedMaterials = shared;
            // outline hull: the same frames drawn again as a back-face shell pushed out. Off at rest (the golem and the
            // friend have no ink line either); shown in the telegraph colour while an attack is announced (enemigos.json "look")
            look = game.Enemies.look;
            hullMat = game.NewToon(look.outlineShadow, look.outlineShadow, look.outlineColor, look.outlineColor);
            hullMat.SetFloat("_CorruptImmune", 1f); hullMat.SetFloat("_Cull", 1f); hullMat.SetFloat("_HullWidth", look.outlineRest);
            hullMat.SetColor("_Emission", Color.black);
            var hull = new GameObject("Hull");
            hull.transform.SetParent(modelT, false);
            hullFilter = hull.AddComponent<MeshFilter>();
            var hr = hullRenderer = hull.AddComponent<MeshRenderer>();
            hr.enabled = look.outlineRest > 0f;
            var hm = new Material[shared.Length];
            for (int i = 0; i < hm.Length; i++) hm[i] = hullMat;
            hr.sharedMaterials = hm;
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (model != null) { AddGrowths(); AddThorns(); }
            var hb = new GameObject("Hurtbox");
            hb.transform.SetParent(transform, false);
            hurt = hb.AddComponent<BoxCollider>();
            hurt.isTrigger = true;
            Setup();
            UpdateHurtBox();
        }

        /// <summary>A body material (ramp shadow, mid, light, high as hex): <paramref name="corrupt"/> parts pulse slowly;
        /// the <paramref name="tell"/> part (eyes, lens, lantern...) is the species' own tell light, brightening in its
        /// <paramref name="h"/> colour while an attack is announced; the first living one colours the chunks of the
        /// defeat burst.</summary>
        protected Material BodyMaterial(string s, string m, string l, string h, float emission, bool corrupt, bool tell = false)
        {
            var mat = game.NewToon(s, m, l, h);
            mat.SetFloat("_CorruptImmune", 1f);
            mat.SetColor("_Emission", NucleoPalette.Hex(l) * emission);
            if (tell) tellMats.Add((mat, NucleoPalette.Hex(h), NucleoPalette.Hex(l) * emission));
            else if (corrupt) glowMats.Add((mat, NucleoPalette.Hex(h)));
            if (corrupt) { if (crystalMat == null) crystalMat = mat; }
            else if (livingMat == null) livingMat = mat;
            mats.Add(mat);
            return mat;
        }

        // Crystals on the highest vertices of the rest pose (spread along the body), each a different size and tilt.
        void AddGrowths()
        {
            var (count, length) = Growths;
            if (count <= 0) return;
            var clip = model.Clips.Values.GetEnumerator(); clip.MoveNext();
            var rest = clip.Current.positions[0];
            var rb = model.RestBounds;
            float top = rb.max.y - rb.size.y * 0.3f;
            var cand = new List<int>();
            for (int v = 0; v < rest.Length; v += 3) if (rest[v].y >= top) cand.Add(v);
            if (cand.Count == 0) return;
            cand.Sort((a, b) => rest[a].z.CompareTo(rest[b].z)); // along the body
            // dark violet crystal with a magenta heart: reads as corruption, not as a pink tint
            var mat = crystalMat = game.NewToon("1a0d1f", "4a2156", "9c3c9e", "f29be6");
            mat.SetFloat("_CorruptImmune", 1f); mat.SetColor("_Emission", NucleoPalette.Hex("9c3c9e") * 0.45f);
            glowMats.Add((mat, NucleoPalette.Hex("d055c9"))); mats.Add(mat);
            for (int i = 0; i < count; i++)
            {
                float k = (i + 0.5f + 0.3f * ProcMesh.Hash(seed, i, 1, 31)) / count;
                int v = cand[Mathf.Clamp(Mathf.FloorToInt(k * cand.Count), 0, cand.Count - 1)];
                float len = length * (0.6f + 0.6f * Mathf.Abs(ProcMesh.Hash(seed, i, 2, 31)));
                // each one leans its own way off the normal (never a row of clones)
                var twist = Quaternion.Euler(28f * ProcMesh.Hash(seed, i, 3, 31), 60f * i, 28f * ProcMesh.Hash(seed, i, 4, 31));
                Grow("Crystal", ProcMesh.Spike(seed + i, len, len * 0.3f), mat, v, twist);
            }
        }

        void Grow(string name, Mesh mesh, Material mat, int v, Quaternion twist)
        {
            var go = new GameObject(name);
            go.transform.SetParent(modelT, false);
            go.transform.localScale = Vector3.one / modelScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            growths.Add((go.transform, v, twist));
        }

        // Living spines spread over one material's surface, sticking out along its normals.
        void AddThorns()
        {
            var (count, length, material, ramp) = Thorns;
            if (count <= 0 || material == null) return;
            var clip = model.Clips.Values.GetEnumerator(); clip.MoveNext();
            var rest = clip.Current.positions[0];
            var cand = new List<int>();
            var mesh = clip.Current.meshes[0];
            for (int s = 0; s < model.Materials.Length; s++)
                if (model.Materials[s] == material) foreach (int v in mesh.GetTriangles(s)) cand.Add(v);
            if (cand.Count == 0) return;
            cand.Sort((a, b) => rest[a].y.CompareTo(rest[b].y));
            var mat = game.NewToon(ramp[0], ramp[1], ramp[2], ramp[3]);
            mat.SetFloat("_CorruptImmune", 1f); mats.Add(mat);
            for (int i = 0; i < count; i++)
            {
                // spread by height, jittered, so they cover the body from foot to crown
                float k = Mathf.Clamp01((i + 0.5f + 0.8f * ProcMesh.Hash(seed, i, 7, 37)) / count);
                int v = cand[Mathf.Clamp(Mathf.FloorToInt(k * cand.Count), 0, cand.Count - 1)];
                float len = length * (0.55f + 0.7f * Mathf.Abs(ProcMesh.Hash(seed, i, 8, 37)));
                var twist = Quaternion.Euler(20f * ProcMesh.Hash(seed, i, 9, 37), 47f * i, 20f * ProcMesh.Hash(seed, i, 10, 37));
                Grow("Thorn", ProcMesh.Spike(seed + 100 + i, len, len * 0.16f), mat, v, twist);
            }
        }

        void PlaceGrowths()
        {
            foreach (var (t, v, twist) in growths)
            {
                t.localPosition = anim.Vertex(v);
                t.localRotation = Quaternion.FromToRotation(Vector3.up, anim.Normal(v)) * twist;
            }
            hullFilter.sharedMesh = anim != null ? anim.Mesh : bodyMesh;
        }

        Mesh bodyMesh;

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || (anim == null && bodyMesh == null)) return;
            float dt = Time.deltaTime;
            if (squashT > 0f && SquashTick(dt)) return; // squashed and defeated: the defeat waits for the squash
            if (defeatT >= 0f) { DefeatTick(dt); return; }
            health.Tick(dt);
            if (knockT > 0f) knockT -= dt;
            Think(dt);
            anim?.Tick(dt);
            PlaceGrowths();
            flashT -= dt;
            if (flashT > 0f) Flash(squashT > 0f ? squashFlash : 0.9f); else Recolour();
            UpdateHurtBox();
            hurt.enabled = Exposed;
            if (!Exposed) return;
            // landing on top of it (the beetle): a hit from above and a bounce instead of a hurt
            if (StompBounce > 0f && !game.Stomping && BeetleRules.IsStomp(HurtBounds, game.PlayerBounds, game.PlayerVelocity.y, StompMargin))
            {
                game.StompBounce(StompBounce);
                var top = new Vector3(HurtBounds.center.x, HurtBounds.max.y + 1f, 0f);
                if (StompHits(1) > 0) TakeHit(top, StompHits(1)); else OnDeflect(top);
                return;
            }
            // contact hurts with a smaller box than the one punches find: generous to hit, forgiving to touch
            var touch = HurtBounds; touch.extents = Vector3.Scale(touch.extents, new Vector3(ContactScale, ContactScale, 1f));
            if (touch.Intersects(game.PlayerBounds)) game.HurtPlayer(HurtBounds.center.x, T.damage);
        }

        /// <summary>The Pisotón's foot (pisoton.md § 3.4 row 2): true if it lands on this exposed enemy, which takes
        /// <paramref name="hits"/> hits from above (the beetle's shell never stops a hit from above).</summary>
        public bool TryStomp(Bounds foot, int hits)
        {
            if (!isActiveAndEnabled || !Exposed || !HurtBounds.Intersects(foot)) return false;
            var top = new Vector3(HurtBounds.center.x, HurtBounds.max.y + 1f, 0f);
            if (StompHits(hits) <= 0) { OnDeflect(top); return true; } // the crab's shell: the foot lands, no damage
            TakeHit(top, StompHits(hits), 0f, true); // lands even right after a punch
            return true;
        }

        float squashT, squashFlash = 0.9f; Vector2 squashScale; Vector3 squashBase;

        /// <summary>Feedback of the Pisotón (pisoton.md § 3.9): the model is squashed to <paramref name="scale"/>
        /// (x = width, y = height, see StompRules.SquashScale) for <paramref name="seconds"/>, then goes back; if the
        /// stomp defeated it, its normal defeat (white hold, burst) starts when the squash ends. While squashed the hit
        /// flash is only <paramref name="flash"/> (0-1), so the squash reads instead of a white blob.</summary>
        public void StompSquash(Vector2 scale, float seconds, float flash)
        {
            if (modelT == null || seconds <= 0f) return;
            if (squashT <= 0f) squashBase = defeatT >= 0f ? defeatScale : modelT.localScale;
            squashT = seconds; squashScale = scale; squashFlash = flash;
            modelT.localScale = Vector3.Scale(squashBase, new Vector3(scale.x, scale.y, scale.x));
            Flash(flash); // TakeHit/Defeat already lit it full white this frame
            Debug.Log($"[Enemy] {name} squashed to {scale.y:F2} for {seconds:F2} s");
        }

        // True while a defeated enemy is still squashed (its defeat is held back).
        bool SquashTick(float dt)
        {
            squashT -= dt;
            if (squashT > 0f) return defeatT >= 0f;
            modelT.localScale = squashBase;
            return false;
        }

        // Living parts unlit; corrupted spots pulse slowly. A telegraph is the species' own tell light (audit row 15):
        // its tell part (eyes, lens, lantern, claws...) brightens once in its own colour and holds through the attack;
        // the corruption only warms a little. No blink, no shared strobe.
        void Recolour()
        {
            foreach (var m in mats) if (!IsGlow(m)) m.SetColor("_Emission", Color.black);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed + pulsePhase);
            float light = EnemyTells.Light(glow);
            foreach (var (m, e) in glowMats) m.SetColor("_Emission", e * (0.2f + 0.5f * pulse * pulse + 0.3f * light));
            foreach (var (m, peak, rest) in tellMats) m.SetColor("_Emission", rest + peak * (look.tellEmission * light));
            SetHull(glow > 0.02f ? look.outlineTelegraph : look.outlineRest);
            hullMat.SetColor("_Emission", NucleoPalette.Hex(look.outlineColor) * (0.5f * light));
        }

        // A white flash of the whole body and its outline (hits, and the hit-stop before the defeat burst).
        void Flash(float k)
        {
            foreach (var m in mats) m.SetColor("_Emission", Color.white * k);
            hullMat.SetColor("_Emission", NucleoPalette.Hex(look.hitColor) * k);
        }

        // The hull is only drawn when it has a width: at 0 its back faces would paint thin parts (wings) dark.
        void SetHull(float width)
        {
            hullRenderer.enabled = width > 0f;
            hullMat.SetFloat("_HullWidth", width);
        }

        bool IsGlow(Material m)
        {
            foreach (var g in glowMats) if (g.m == m) return true;
            foreach (var t in tellMats) if (t.m == m) return true;
            return false;
        }

        void UpdateHurtBox()
        {
            var (size, centre) = Body;
            Vector3 c = pose.TransformPoint(new Vector3(centre.x, centre.y, 0f));
            // the box turns with the surface (walls, ceilings): swap the sides when the pose is sideways
            float a = Mathf.Abs(Mathf.DeltaAngle(0f, pose.eulerAngles.z));
            Vector2 s = a > 45f && a < 135f ? new Vector2(size.y, size.x) : size;
            HurtBounds = new Bounds(new Vector3(c.x, c.y, 0f), new Vector3(s.x, s.y, 2f));
            hurt.transform.position = HurtBounds.center;
            hurt.size = new Vector3(s.x, s.y, 3f);
        }

        /// <summary>Turns the model to face <paramref name="dir"/> (a little towards the camera so it reads at pixel scale).</summary>
        protected void Face(int dir)
        {
            if (dir == 0) return;
            facing = dir > 0 ? 1 : -1;
            yaw.localRotation = Quaternion.Euler(0f, facing > 0 ? FacingYaw : -FacingYaw, 0f);
        }

        // ------------------------------------------------------------------ damage
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing)
        {
            if (!Alive || !Exposed) return false;
            var origin = from - new Vector3(punchFacing, 0f, 0f);
            if (Deflects(origin)) { OnDeflect(origin); return true; } // a deflected punch does not land: the chain breaks
            // Damage vetas (Nudo de raíz, Corazón de vidrio) and Eco del puño's finisher: the punch's damage in "hits" is
            // fractional (e.g. ×1.5); the remainder carries over to this enemy's next punch, so a 3-hit enemy falls in 2.
            punchCarry += game.PunchEnemyDamage;
            int hits = Mathf.Max(1, Mathf.FloorToInt(punchCarry + 1e-4f));
            punchCarry = Mathf.Max(0f, punchCarry - hits);
            if (!TakeHit(origin, hits, game.FinisherKnockback)) return false;
            game.NotePunchLanded();
            return true;
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame g, Vector3 at, float radius, float charge)
        {
            if (Alive && Exposed && Vector3.Distance(HurtBounds.ClosestPoint(at), at) <= radius) TakeHit(at, T.slamHits);
        }

        // extraKnock: the finisher's push (m/s), added only to enemies that can be pushed (knockbackSpeed > 0; rooted ones stay).
        // ignoreCooldown: the Pisotón, which always lands (a stomp inside the post-hit window used to bounce without damage).
        bool TakeHit(Vector3 from, int amount, float extraKnock = 0f, bool ignoreCooldown = false)
        {
            if (!Alive || !health.Hit(amount, ignoreCooldown)) return false;
            flashT = T.hitFlash;
            float dir = Mathf.Sign(HurtBounds.center.x - from.x); if (dir == 0f) dir = 1f;
            hitAway = dir;
            float speed = T.knockbackSpeed > 0f ? T.knockbackSpeed + extraKnock : 0f;
            knock = new Vector2(dir * speed, 0f); knockT = T.knockbackTime;
            Debug.Log($"[Enemy] {name} hit, {health.Hits} left");
            if (health.Defeated) Defeat(); else OnHit(from);
            return true;
        }

        void Defeat()
        {
            defeatT = 0f; holdT = DefeatHold; burst = false; broken = false;
            hurt.enabled = false;
            defeatScale = modelT.localScale;
            defeatPos = pose.localPosition; defeatRot = pose.localRotation; defeatWorld = pose.position;
            bodyRenderers = GetComponentsInChildren<Renderer>();
            game.HitStop(DefeatHold);
            game.OnEnemyDefeated(T.coreGain, HurtBounds.center); // purified: its light flies to the chest (recogerse.md § 3.1)
            game.Shake(0.16f);
            Flash(1.2f);
            Debug.Log($"[Enemy] {name} defeated");
        }

        EnemyDeathDef DeathDef => game.Fx.Materials.enemyDeath;

        // After the hit-stop, the stagger starts: the corruption leaves it in motes, a spark of the zone's material.
        void Burst()
        {
            burst = true;
            var b = HurtBounds;
            int s = seed + (int)(Time.time * 10f);
            game.Fx.Motes(new Bounds(b.center, b.size * 1.2f), 24, CorruptMotes, -1.3f, s, 0.9f, 0.9f);
            game.Fx.Motes(b, 10, CrustEntity.CleanseMotes, -1.25f, seed + 7, 1.2f, 1.2f);
            game.Fx.Play("hit-spark", b.center, 1.5f, hitAway < 0f, -1.3f);
            Sound(T.defeatSound, T.defeatVolume);
            if (anim != null && anim.Has("death")) anim.Play("death", false, true);
        }

        // End of the collapse: the body breaks into a few pieces of itself and of the zone's material, and is hidden.
        void Break()
        {
            broken = true;
            var b = HurtBounds;
            b.center += pose.position - defeatWorld; // where the collapsed body lies now
            int s = seed + (int)(Time.time * 10f);
            float floor = Physics.Raycast(b.center, Vector3.down, out var hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : b.min.y;
            var d = DeathDef;
            float size = Mathf.Max(b.size.x, b.size.y);
            int pieces = Mathf.Clamp(Mathf.RoundToInt(d.piecesMin + (d.piecesMax - d.piecesMin) * Mathf.Clamp01((size - 0.5f) / 1.5f)), d.piecesMin, d.piecesMax);
            EnemyShards.Spawn(room.transform, b, crystalMat, livingMat, s, size, pieces, floor, d.pieces, hitAway);
            var zone = game.Fx.Zone;
            if (zone != null) game.Fx.Bits(zone.dustBits, new Vector3(b.center.x, b.min.y + 0.15f, -1.25f), new Vector2(b.extents.x * 0.6f, 0.1f), 1.3f, 1f, hitAway, floor);
            game.Fx.Play("dust-poof", new Vector3(b.center.x, Mathf.Max(floor, b.min.y - 0.3f), 0f), 0.7f, hitAway < 0f, -1.2f, 1.6f);
            if (bodyRenderers != null) foreach (var r in bodyRenderers) if (r != null) r.enabled = false;
        }

        void DefeatTick(float dt)
        {
            if (holdT > 0f) { holdT -= dt; Flash(1.2f); return; } // hit-stop: frozen white
            if (!burst) Burst();
            defeatT += dt;
            anim?.Tick(dt);
            PlaceGrowths();
            var d = DeathDef;
            // stagger back, collapse with weight, break: offset and tilt only, the size never changes
            var (x, drop, tilt, body) = EnemyDeathBeat.Pose(d, 0f, defeatT, hitAway, HurtBounds.size.y);
            pose.localPosition = defeatPos + new Vector3(x, -drop, 0f);
            pose.localRotation = Quaternion.Euler(0f, 0f, -tilt) * defeatRot;
            modelT.localScale = defeatScale;
            float k = Mathf.Clamp01(defeatT / Mathf.Max(0.05f, d.stagger + d.collapse));
            // it hardens dark as the corruption leaves it
            foreach (var m in mats) m.SetColor("_Emission", NucleoPalette.Hex("d055c9") * (0.6f * (1f - k)));
            SetHull(look.outlineRest); hullMat.SetColor("_Emission", Color.black);
            if (!body && !broken) Break();
            if (EnemyDeathBeat.Phase(d, 0f, defeatT) == EnemyDeathPhase.Gone)
                gameObject.SetActive(false); // stays in the room's list; the room is rebuilt on re-entry
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Plays a sound hook (empty name = silent).</summary>
        protected void Sound(string clip, float volume)
        {
            if (!string.IsNullOrEmpty(clip)) Nucleo.Audio.NucleoAudio.Current?.Play(clip, pose.position, volume);
        }

        /// <summary>True if cell (x, y) of the room blocks: rock, or a blocker that is still there (crust not purified...).</summary>
        protected bool SolidCell(int x, int y)
        {
            char c = room.Grid.At(x, y);
            if (c == '#') return true;
            if ("FcDkwMLn".IndexOf(c) < 0) return false;
            var p = room.transform.TransformPoint(new Vector3(x + 0.5f, y + 0.5f, 0f));
            return Physics.CheckBox(p, new Vector3(0.3f, 0.3f, 0.5f), Quaternion.identity, 1, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True if the world point is inside something solid.</summary>
        protected bool SolidPoint(Vector3 world)
        {
            var l = room.transform.InverseTransformPoint(world);
            return SolidCell(Mathf.FloorToInt(l.x), Mathf.FloorToInt(l.y));
        }

        /// <summary>The golem's body centre (world).</summary>
        protected Vector3 Golem => game.PlayerBounds.center;
    }
}
