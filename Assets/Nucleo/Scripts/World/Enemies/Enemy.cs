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
    /// <item>Defeat: a burst of corruption motes and a few motes of light, the body shrinks into them and is gone.
    /// Not persistent: the room builds it again the next time it is entered.</item>
    /// </list>
    /// </summary>
    public abstract class Enemy : RoomEntity, IPunchable
    {
        /// <summary>Corruption motes of the defeat burst.</summary>
        public static readonly Color[] CorruptMotes =
            { NucleoPalette.Hex("2e1636"), NucleoPalette.Hex("4a2156"), NucleoPalette.Hex("6b2d78"), NucleoPalette.Hex("9c3c9e"), NucleoPalette.Hex("d055c9") };

        /// <summary>The running zone.</summary>
        protected ZoneGame game;
        /// <summary>Shared tuning of this kind.</summary>
        protected EnemyTuning T;
        /// <summary>Hits left.</summary>
        protected EnemyHealth health;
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
        readonly List<Material> mats = new();
        readonly List<(Material m, Color e)> glowMats = new();
        readonly List<(Transform t, int v)> growths = new();
        float flashT, defeatT = -1f;
        Vector3 defeatScale;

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
        /// <summary>Longest extent of the rest pose, in metres.</summary>
        protected abstract float Size { get; }
        /// <summary>Palette (shadow, mid, light, high) and emission for a source material name; <c>corrupt</c> parts glow
        /// in telegraphs.</summary>
        protected abstract (string s, string m, string l, string h, float emission, bool corrupt) Paint(string sourceMaterial);
        /// <summary>Crystal growths on the back: how many and how long (m).</summary>
        protected virtual (int count, float length) Growths => (3, 0.28f);
        /// <summary>Hurt box size (m) and its centre relative to the pose root (pose space).</summary>
        protected abstract (Vector2 size, Vector2 centre) Body { get; }
        /// <summary>Sets up the behaviour once the model exists.</summary>
        protected abstract void Setup();
        /// <summary>One frame of behaviour while alive.</summary>
        protected abstract void Think(float dt);
        /// <summary>Reaction to a hit that did not defeat it (<paramref name="from"/> = where the hit came from).</summary>
        protected virtual void OnHit(Vector3 from) { }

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
            model = BakedModel.Get(game.CreatureModel(ModelName));
            if (model == null) { Debug.LogWarning($"[Enemy] no model '{ModelName}'"); gameObject.SetActive(false); return; }
            var rb = model.RestBounds;
            modelScale = Size / Mathf.Max(0.01f, Mathf.Max(rb.size.x, rb.size.z));
            modelT.localScale = Vector3.one * modelScale;
            var mf = modelT.gameObject.AddComponent<MeshFilter>();
            var mr = modelT.gameObject.AddComponent<MeshRenderer>();
            var shared = new Material[model.Materials.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                var p = Paint(model.Materials[i]);
                var m = game.NewToon(p.s, p.m, p.l, p.h);
                m.SetFloat("_CorruptImmune", 1f);
                var e = NucleoPalette.Hex(p.l) * p.emission;
                m.SetColor("_Emission", e);
                if (p.corrupt) glowMats.Add((m, NucleoPalette.Hex(p.h)));
                mats.Add(m); shared[i] = m;
            }
            mr.sharedMaterials = shared;
            anim = new BakedPlayer(model, mf);
            AddGrowths();
            var hb = new GameObject("Hurtbox");
            hb.transform.SetParent(transform, false);
            hurt = hb.AddComponent<BoxCollider>();
            hurt.isTrigger = true;
            Setup();
            UpdateHurtBox();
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
            var mat = game.NewToon("2e1636", "6b2d78", "9c3c9e", "f29be6");
            mat.SetFloat("_CorruptImmune", 1f); mat.SetColor("_Emission", NucleoPalette.Hex("9c3c9e") * 0.45f);
            glowMats.Add((mat, NucleoPalette.Hex("f29be6"))); mats.Add(mat);
            for (int i = 0; i < count; i++)
            {
                float k = (i + 0.5f + 0.3f * ProcMesh.Hash(seed, i, 1, 31)) / count;
                int v = cand[Mathf.Clamp(Mathf.FloorToInt(k * cand.Count), 0, cand.Count - 1)];
                var go = new GameObject("Crystal");
                go.transform.SetParent(modelT, false);
                float len = length * (0.6f + 0.6f * Mathf.Abs(ProcMesh.Hash(seed, i, 2, 31)));
                go.transform.localScale = Vector3.one / modelScale;
                go.transform.localRotation = Quaternion.Euler(25f * ProcMesh.Hash(seed, i, 3, 31), 60f * i, 30f * ProcMesh.Hash(seed, i, 4, 31));
                go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(seed + i, len, len * 0.28f);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                growths.Add((go.transform, v));
            }
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (game == null || anim == null) return;
            float dt = Time.deltaTime;
            if (defeatT >= 0f) { DefeatTick(dt); return; }
            health.Tick(dt);
            if (knockT > 0f) knockT -= dt;
            Think(dt);
            anim.Tick(dt);
            foreach (var (t, v) in growths) t.localPosition = anim.Vertex(v);
            flashT -= dt;
            float f = flashT > 0f ? 1f : 0f;
            foreach (var m in mats) if (f > 0f) m.SetColor("_Emission", Color.white * 0.45f);
            if (f <= 0f) Recolour();
            UpdateHurtBox();
            // contact hurts with a smaller box than the one punches find: generous to hit, forgiving to touch
            var touch = HurtBounds; touch.extents = Vector3.Scale(touch.extents, new Vector3(ContactScale, ContactScale, 1f));
            if (touch.Intersects(game.PlayerBounds)) game.HurtPlayer(HurtBounds.center.x, T.damage);
        }

        void Recolour()
        {
            foreach (var m in mats) if (!IsGlow(m)) m.SetColor("_Emission", Color.black);
            foreach (var (m, e) in glowMats) m.SetColor("_Emission", e * (0.25f + 0.9f * glow));
        }

        bool IsGlow(Material m) { foreach (var g in glowMats) if (g.m == m) return true; return false; }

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
            yaw.localRotation = Quaternion.Euler(0f, facing > 0 ? 110f : -110f, 0f);
        }

        // ------------------------------------------------------------------ damage
        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int punchFacing) => TakeHit(from - new Vector3(punchFacing, 0f, 0f), 1);

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame g, Vector3 at, float radius, float charge)
        {
            if (Alive && Vector3.Distance(HurtBounds.ClosestPoint(at), at) <= radius) TakeHit(at, T.slamHits);
        }

        bool TakeHit(Vector3 from, int amount)
        {
            if (!Alive || !health.Hit(amount)) return false;
            flashT = T.hitFlash;
            float dir = Mathf.Sign(HurtBounds.center.x - from.x); if (dir == 0f) dir = 1f;
            knock = new Vector2(dir * T.knockbackSpeed, 0f); knockT = T.knockbackTime;
            Debug.Log($"[Enemy] {name} hit, {health.Hits} left");
            if (health.Defeated) Defeat(); else OnHit(from);
            return true;
        }

        void Defeat()
        {
            defeatT = 0f;
            hurt.enabled = false;
            defeatScale = modelT.localScale;
            var b = HurtBounds;
            game.Fx.Motes(b, 26, CorruptMotes, -1.3f, seed + (int)(Time.time * 10f), 0.6f, 1.1f);
            game.Fx.Motes(b, 8, CrustEntity.CleanseMotes, -1.25f, seed + 7, 1f, 1.4f);
            game.Fx.Play("hit-spark", b.center, 0.7f, false, -1.3f);
            Sound(T.defeatSound, T.defeatVolume);
            if (anim.Has("death")) anim.Play("death", false, true);
            Debug.Log($"[Enemy] {name} defeated");
        }

        void DefeatTick(float dt)
        {
            defeatT += dt;
            anim.Tick(dt);
            foreach (var (t, v) in growths) t.localPosition = anim.Vertex(v);
            float k = Mathf.Clamp01(defeatT / Mathf.Max(0.05f, T.defeatSeconds));
            // it hardens dark, then shrinks into the motes
            foreach (var m in mats) m.SetColor("_Emission", NucleoPalette.Hex("d055c9") * (0.6f * (1f - k)));
            modelT.localScale = defeatScale * (1f - k * k);
            if (k >= 1f) gameObject.SetActive(false); // stays in the room's list; the room is rebuilt on re-entry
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
