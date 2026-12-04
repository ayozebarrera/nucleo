using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'y' Anguila de las pozas (design/zonas/lagos-turquesa.md, "Enemigos de los Lagos"; docs/enemigos.md). Model:
    /// Quaternius "Piranha" (CC0, Assets/Art/CREDITS.md) stretched into an eel by tools/art/reshape_creature.py and
    /// painted dark lake stone with violet fins and eyes in enemigos.json. It lives in a burrow of lake rock built
    /// around its cell (the cell touches rock: wall, floor or roof). When the golem's body comes within
    /// <see cref="AnguilaTuning.triggerRange"/> two eyes light up in the burrow (telegraph), it darts straight out
    /// along a strip <see cref="AnguilaTuning.stripHeight"/> high, hangs stretched out (the punish window) and slides
    /// back in. Inside the burrow nothing touches it. Decisions: <see cref="EelBrain"/>. The body is pinned by the
    /// tail to the hole and stretches with the reach, so no part of it ever shows behind the burrow.
    /// </summary>
    public sealed class AnguilaEnemy : Enemy
    {
        static readonly Color[] Ripples = { NucleoPalette.Hex("17434a"), NucleoPalette.Hex("2f7f7a"), NucleoPalette.Hex("5fb3a3"), NucleoPalette.Hex("d055c9") };

        AnguilaTuning A;
        EelBrain brain;
        Vector3 hole;
        Transform eyes;
        Material eyeMat;
        float rippleT;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.anguila;
        /// <inheritdoc/>
        protected override string ModelName => "anguila";
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.z; // snout to tail
        /// <inheritdoc/>
        protected override float FacingYaw => 90f; // in profile: the strip it darts along is the whole read
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (0, 0f);
        /// <inheritdoc/>
        protected override bool Exposed => brain != null && brain.Out;
        /// <inheritdoc/>
        protected override (Vector2 size, Vector2 centre) Body =>
            brain == null ? (new Vector2(0.1f, 0.1f), Vector2.zero)
                          : (new Vector2(Mathf.Max(0.1f, brain.Reach), A.stripHeight * 0.9f), new Vector2(brain.Dir * brain.Reach * 0.5f, 0f));

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => brain != null ? brain.Cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override void Setup()
        {
            A = (AnguilaTuning)T;
            int x = Mathf.FloorToInt(Cells.center.x), y = Mathf.FloorToInt(Cells.center.y);
            hole = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.center.y, 0f));
            float h = Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 3, 3, 3));
            brain = new EelBrain(A, hole, Free(x, y, -1), Free(x, y, 1), 0.3f + 0.6f * h);
            // tail at the pose root, body centred on the strip
            var rb = BakedModel.Get(game.CreatureModel(ModelName)).RestBounds;
            modelT.localPosition = new Vector3(-rb.center.x, -rb.center.y, -rb.min.z) * modelScale;
            pose.position = hole;
            Burrow(x, y);
            anim.Play("idle", true, true, h);
            Face(brain.Dir);
            Show();
        }

        // Water (m) from the hole's cell centre to the first rock on that side, up to 8 cells.
        float Free(int x, int y, int dir)
        {
            int n = 0;
            while (n < 8 && !SolidCell(x + dir * (n + 1), y)) n++;
            return n + 0.4f;
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var entered = brain.Tick(dt, game.PlayerBounds.ClosestPoint(hole));
            float eye = 0f;
            switch (brain.Cycle.Phase)
            {
                case AttackPhase.Telegraph:
                    if (entered == AttackPhase.Telegraph)
                    {
                        Sound(T.telegraphSound, T.telegraphVolume);
                        Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
                    }
                    eye = 0.5f + 0.5f * brain.Cycle.TelegraphProgress;
                    glow = brain.Cycle.TelegraphProgress;
                    rippleT -= dt;
                    if (rippleT <= 0f)
                    {
                        rippleT = 0.25f;
                        game.Fx.Motes(new Bounds(hole, new Vector3(1.6f, 0.8f, 0.2f)), Mathf.Max(1, Mathf.RoundToInt(A.rippleRate * 0.25f)), Ripples, -1.3f, seed + (int)(Time.time * 8f), 0.5f, 0.5f);
                    }
                    break;
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active)
                    {
                        Sound(T.attackSound, T.attackVolume);
                        anim.Play("attack", true, true);
                        Debug.Log($"[Enemy] {name} dart t={Time.time:F2}");
                    }
                    anim.Speed = 2f; glow = 1f;
                    break;
                case AttackPhase.Recover:
                    anim.Play("idle", true); anim.Speed = 0.5f; // spent, stretched out
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
                default:
                    anim.Play("swim", true); anim.Speed = 1.4f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    break;
            }
            Face(brain.Dir);
            Show();
            if (eyes != null)
            {
                float s = Mathf.MoveTowards(eyes.localScale.x, eye, dt * 6f);
                eyes.localScale = Vector3.one * s;
                eyes.gameObject.SetActive(s > 0.02f);
                eyeMat.SetColor("_Emission", NucleoPalette.Hex("d055c9") * (0.6f + 0.8f * s));
            }
        }

        // The body runs from the hole to the snout: its length follows the reach. Hidden while it is inside.
        void Show()
        {
            float k = Mathf.Clamp01(brain.Reach / Mathf.Max(0.1f, Size));
            bool seen = brain.Reach > 0.3f;
            if (modelT.gameObject.activeSelf != seen) modelT.gameObject.SetActive(seen);
            yaw.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, k));
        }

        // The burrow: a mound of dark lake rock around the cell, leaning into the rock it touches, with a dark mouth
        // and the two eyes of the telegraph on the camera's side. It belongs to the room (it stays when the eel is gone).
        void Burrow(int x, int y)
        {
            var lean = Vector3.zero;
            if (SolidCell(x, y - 1)) lean = new Vector3(0f, -0.3f, 0f);
            else if (SolidCell(x, y + 1)) lean = new Vector3(0f, 0.3f, 0f);
            else if (SolidCell(x - 1, y)) lean = new Vector3(-0.3f, 0f, 0f);
            else if (SolidCell(x + 1, y)) lean = new Vector3(0.3f, 0f, 0f);
            var root = new GameObject("EelBurrow").transform;
            root.SetParent(room.transform, false);
            root.position = hole;
            var rock = kit.rockDark != null ? kit.rockDark : game.NewToon("0a1f22", "0f2b2e", "17434a", "1f5f63");
            var dark = game.NewToon("110e17", "110e17", "1c1924", "1c1924");
            dark.SetFloat("_CorruptImmune", 1f);
            Put(root, "rock_largeB", new Vector3(2.1f, 1.5f, 1.8f), lean, Quaternion.Euler(0f, 37f * (seed % 7), 0f), rock);
            Put(root, "Pebble_Round_2", new Vector3(1.6f, 1.2f, 0.5f), lean * 0.5f + new Vector3(0f, 0f, -0.75f), Quaternion.identity, rock);
            Put(root, "Pebble_Round_1", new Vector3(0.95f, 0.6f, 0.2f), new Vector3(0f, 0f, -1.0f), Quaternion.identity, dark);
            eyes = new GameObject("EelEyes").transform;
            eyes.SetParent(transform, false);
            eyes.position = hole + new Vector3(0f, 0.03f, -1.12f);
            eyeMat = game.NewToon("9c3c9e", "d055c9", "f29be6", "ffd6f7");
            eyeMat.SetFloat("_CorruptImmune", 1f);
            for (int s = -1; s <= 1; s += 2)
                Put(eyes, "Pebble_Round_1", new Vector3(0.2f, 0.13f, 0.08f), new Vector3(s * 0.2f, 0f, 0f), Quaternion.Euler(0f, 0f, -s * 14f), eyeMat);
            eyes.localScale = Vector3.zero;
        }

        // Model `name` (kit.models) under `parent`, scaled to `size` (m) and centred on `at`.
        void Put(Transform parent, string name, Vector3 size, Vector3 at, Quaternion rot, Material mat)
        {
            if (!kit.models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Enemy] no model " + name); return; }
            if (!kit.parsed.TryGetValue(name, out List<ObjLoader.Part> parts)) { parts = ObjLoader.Load(asset.text, name); kit.parsed[name] = parts; }
            if (parts.Count == 0) return;
            var b = parts[0].Mesh.bounds;
            foreach (var part in parts) b.Encapsulate(part.Mesh.bounds);
            var s = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), size.y / Mathf.Max(0.01f, b.size.y), size.z / Mathf.Max(0.01f, b.size.z));
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = at; pivot.localRotation = rot;
            foreach (var part in parts)
            {
                var go = new GameObject(part.Name);
                go.transform.SetParent(pivot, false);
                go.transform.localScale = s;
                go.transform.localPosition = -Vector3.Scale(b.center, s);
                go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var ms = new Material[part.Mesh.subMeshCount];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                mr.sharedMaterials = ms;
            }
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => brain.OnHit();
    }
}
