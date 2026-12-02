using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Nucleo.World
{
    /// <summary>Shared helpers of the prologue's objects: third-party models (OBJ) recoloured from the biome.</summary>
    static class PrologueArt
    {
        /// <summary>A model of the kit, its bottom centred on the parent's origin, <paramref name="height"/> m tall (or its
        /// own size × <paramref name="scale"/> when height is 0).</summary>
        public static GameObject Model(RoomKit kit, string name, Transform parent, Func<string, Material> map, float height, Vector3 scale = default)
        {
            if (kit == null || !kit.models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Prologue] no model " + name); return null; }
            if (!kit.parsed.TryGetValue(name, out var parts)) { parts = ObjLoader.Load(asset.text, name); kit.parsed[name] = parts; }
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Bounds b = parts[0].Mesh.bounds;
            foreach (var p in parts) b.Encapsulate(p.Mesh.bounds);
            foreach (var p in parts)
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var mats = new Material[p.Materials.Count];
                for (int k = 0; k < mats.Length; k++) mats[k] = map(p.Materials[k]);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.transform.localScale = height > 0f ? Vector3.one * (height / Mathf.Max(0.01f, b.size.y)) : (scale == default ? Vector3.one : scale);
            return root;
        }

        /// <summary>The biome's prop colours for the Kenney town groups ("prop.town_wood"...), or <paramref name="fallback"/>.</summary>
        public static Func<string, Material> PropMap(RoomKit kit, Material fallback) => q =>
            kit != null && kit.mats.TryGetValue("prop." + q, out var m) ? m : fallback;

        /// <summary>A forged bar from its foot (origin) up <paramref name="len"/> m: a six-sided prism whose rings wander a
        /// little (hammered, not turned), or a flat strap (<paramref name="flat"/>).</summary>
        public static Mesh Bar(float len, float radius, int seed, bool flat = false)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int S = 6; int rings = Mathf.Max(2, Mathf.CeilToInt(len / 0.5f) + 1);
            for (int j = 0; j < rings; j++)
            {
                float y = len * j / (rings - 1f);
                float ox = (ProcMesh.Hash(j, seed, 1, 31) - 0.5f) * radius * 0.6f, oz = (ProcMesh.Hash(j, seed, 2, 31) - 0.5f) * radius * 0.6f;
                float rr = radius * (0.85f + 0.3f * ProcMesh.Hash(j, seed, 3, 31));
                for (int i = 0; i < S; i++)
                {
                    float a = i * Mathf.PI * 2f / S + seed * 0.4f;
                    v.Add(new Vector3(ox + Mathf.Cos(a) * rr * (flat ? 1.6f : 1f), y, oz + Mathf.Sin(a) * rr * (flat ? 0.45f : 1f)));
                }
            }
            for (int j = 0; j < rings - 1; j++)
                for (int i = 0; i < S; i++)
                {
                    int a0 = j * S + i, a1 = j * S + (i + 1) % S, b0 = a0 + S, b1 = a1 + S;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            return ProcMesh.Flat(v, t, "Bar");
        }

        /// <summary>A flat-shaded ring (one chain link) in the XY plane, <paramref name="len"/> long.</summary>
        public static Mesh Link(float len, float thick)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int N = 10, M = 4;
            float rx = len * 0.5f - thick, ry = len * 0.32f - thick;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                {
                    float a = i * Mathf.PI * 2f / N, c = j * Mathf.PI * 2f / M;
                    var centre = new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, 0f);
                    var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(centre + dir * Mathf.Cos(c) * thick + Vector3.forward * Mathf.Sin(c) * thick);
                }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                {
                    int a0 = i * M + j, a1 = i * M + (j + 1) % M, b0 = ((i + 1) % N) * M + j, b1 = ((i + 1) % N) * M + (j + 1) % M;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            return ProcMesh.Flat(v, t, "ChainLink");
        }
    }

    /// <summary>
    /// 'G': a village guard in the told prologue (design/narrativa/prologo-escena.md). Quaternius' Knight (CC0) with its
    /// own walk and idle clips and a lantern. No patrol, no cone, no catching: the story moves him
    /// (<see cref="WalkTo"/>, <see cref="Face"/>, <see cref="RaiseLantern"/>), he follows the street's floor.
    /// </summary>
    public sealed class GuardEntity : RoomEntity
    {
        PrologueConfig.GuardTuning tune;
        Transform body, model, lantern;
        Material lanternGlow;
        float x, floorY, facing = -1f, targetX = float.NaN, speed, yaw = -120f, animT, walkW, stepAcc, lift, liftWant, glowK = 1f;
        PlayableGraph graph; AnimationMixerPlayable mixer; AnimationClipPlayable idle, walk;

        /// <summary>Where he stands (room x), which way he faces (+1 right) and his floor (room y).</summary>
        public float X => x;
        /// <inheritdoc cref="X"/>
        public float Facing => facing;
        /// <inheritdoc cref="X"/>
        public float FloorY => floorY;
        /// <summary>True while walking to a point.</summary>
        public bool Walking => !float.IsNaN(targetX);

        /// <summary>Walks to room x <paramref name="to"/> at <paramref name="metresPerSecond"/> (≤ 0: his walking speed);
        /// backs off (keeps facing) when <paramref name="backwards"/>.</summary>
        public void WalkTo(float to, float metresPerSecond = 0f, bool backwards = false)
        {
            targetX = to; speed = metresPerSecond > 0f ? metresPerSecond : tune.walkSpeed; back = backwards;
            if (!backwards && Mathf.Abs(to - x) > 0.01f) facing = Mathf.Sign(to - x);
        }
        bool back;

        /// <summary>Turns to face +1 (right) or -1 (left).</summary>
        public void Face(float dir) { if (dir != 0f) facing = Mathf.Sign(dir); }

        /// <summary>Lantern up (0..1: hip to over the head) and its glow (0..1).</summary>
        public void RaiseLantern(float k, float glow = 1f) { liftWant = Mathf.Clamp01(k); glowK = Mathf.Clamp01(glow); }

        /// <summary>A shout (the alert clip).</summary>
        public void Shout(float volume = -1f) =>
            Nucleo.Audio.NucleoAudio.Current?.Play(tune.alertSound, transform.parent.TransformPoint(new Vector3(x, floorY + 1.6f, 0f)), volume >= 0f ? volume : tune.alertVolume);

        /// <inheritdoc/>
        protected override void Build()
        {
            var game = ZoneGame.Current;
            tune = game != null ? game.Prologue.guard : new PrologueConfig.GuardTuning();
            x = Cells.center.x; floorY = Cells.yMin;
            body = new GameObject("Guard").transform;
            body.SetParent(room.transform, false);
            BuildModel(game);
            // the lantern: a small brass box with a warm halo, held at the hip in front of him
            lantern = new GameObject("Lantern").transform;
            lantern.SetParent(body, false);
            var brass = game != null ? game.MakeToon("3a2921", "7f5738", "d97a3e", "f5b45c") : kit.coat;
            var flame = game != null ? game.MakeToon("f5b45c", "f2d27a", "fffbe3", "fffbe3") : kit.coat;
            flame.SetFloat("_CorruptImmune", 1f);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(lantern, false); box.transform.localScale = new Vector3(0.16f, 0.22f, 0.16f);
            box.GetComponent<MeshRenderer>().sharedMaterial = flame;
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(lantern, false); cap.transform.localPosition = new Vector3(0f, 0.14f, 0f); cap.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
            cap.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = brass;
            lanternGlow = new Material(kit.shaft);
            lanternGlow.SetColor("_Color", NucleoPalette.Hex("f5b45c").linear); lanternGlow.SetFloat("_Mote", 2f); lanternGlow.SetFloat("_Intensity", 0.4f);
            var halo = new GameObject("Halo");
            halo.transform.SetParent(lantern, false); halo.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            halo.AddComponent<MeshFilter>().sharedMesh = HaloQuad(1.6f);
            halo.AddComponent<MeshRenderer>().sharedMaterial = lanternGlow;
            liftWant = lift = 0.25f;
            Place(0f);
        }

        static Mesh HaloQuad(float size)
        {
            float h = size * 0.5f;
            var m = new Mesh { name = "LanternHalo" };
            m.vertices = new[] { new Vector3(-h, -h, 0), new Vector3(h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0) };
            m.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        void BuildModel(ZoneGame game)
        {
            var prefab = game != null ? game.GuardModel : null;
            if (prefab == null) { Debug.LogWarning("[Prologue] no guard model"); return; }
            var inst = Instantiate(prefab, body);
            model = inst.transform;
            inst.name = "Knight";
            // recolour: steel plates, dark leather boots, skin; anything else the dark red tabard of the watch
            var steel = game.MakeToon("1a1b27", "2a2c3b", "3d4052", "5a5d70");
            var leather = game.MakeToon("110e17", "1f171e", "2e2128", "3f2e30");
            // the head and hands of the pack read as a pale orange dome at dusk: the watch wear a full helm and gauntlets
            var skin = game.MakeToon("1c1d22", "3a3c44", "62646c", "8e9098");
            var cloth = game.MakeToon("1c1220", "2e1a2a", "452436", "5e3040");
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    mats[i] = n.Contains("armor") ? steel : n.Contains("boot") ? leather : n.Contains("skin") ? skin : cloth;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true;
            }
            // height: the rest pose's bounds
            Bounds b = default; bool any = false;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            float h = any ? b.size.y : 1f;
            model.localScale *= tune.height / Mathf.Max(0.01f, h);
            model.localPosition = Vector3.zero;
            // the helmet of the pack (Helmet1) on the head bone
            var head = FindBone(model, "head");
            if (head != null)
            {
                // sized and set in world terms (the bone's own scale and axes are the rig's business): 0.36 m tall on a
                // 1.8 m guard, upright like the body, its rim a little below the skull's base so it sits over the head
                float L = Mathf.Max(0.0001f, head.lossyScale.y), k = tune.height / 1.8f;
                var helm = game.MakeToon("0b0b12", "15151f", "262633", "3b3d4f"); // darker than the plates: a pale helmet read as a bald dome
                var helmet = PrologueArt.Model(room.Kit, "knight-helmet", head, q => q == "DarkGrey" ? leather : helm, 0.34f * k / L);
                if (helmet != null)
                {
                    helmet.transform.rotation = model.rotation;
                    helmet.transform.position = head.position + Vector3.down * 0.03f * k; // the rim at the skull base: lower and the bare skull showed above it
                }
            }
            var clips = game.GuardClips ?? new AnimationClip[0];
            AnimationClip idleClip = null, walkClip = null;
            foreach (var c in clips)
            {
                if (c == null) continue;
                if (c.name.EndsWith("|Idle") || c.name == "Idle") idleClip = c;
                if (c.name.EndsWith("|Walking") || c.name == "Walking") walkClip = c;
            }
            var anim = inst.GetComponentInChildren<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (idleClip == null || walkClip == null) { Debug.LogWarning($"[Prologue] guard clips missing ({clips.Length})"); return; }
            graph = PlayableGraph.Create("Guard");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            idle = AnimationClipPlayable.Create(graph, idleClip);
            walk = AnimationClipPlayable.Create(graph, walkClip);
            idle.SetApplyFootIK(false); walk.SetApplyFootIK(false);
            graph.Connect(idle, 0, mixer, 0); graph.Connect(walk, 0, mixer, 1);
            var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        static Transform FindBone(Transform root, string part)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLowerInvariant().Contains(part)) return t;
            return null;
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        float FloorAt(float px, float fromY)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(px);
            for (int cy = Mathf.FloorToInt(fromY + 2.6f); cy >= 0; cy--)
                if (cy < g.H && g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#') return cy + 1f;
            return fromY;
        }

        void Update()
        {
            var game = ZoneGame.Current;
            float dt = game != null && game.Busy ? 0f : Time.deltaTime;
            bool moving = false;
            if (!float.IsNaN(targetX))
            {
                float was = x;
                x = Mathf.MoveTowards(x, targetX, speed * dt);
                moving = dt > 0f;
                stepAcc += Mathf.Abs(x - was);
                if (stepAcc >= tune.stepEvery) { stepAcc = 0f; Nucleo.Audio.NucleoAudio.Current?.Play(tune.stepSound, room.transform.TransformPoint(new Vector3(x, floorY, 0f)), tune.stepVolume, 0.08f); }
                if (Mathf.Abs(x - targetX) < 1e-3f) targetX = float.NaN;
            }
            float f = FloorAt(x, floorY);
            floorY = Mathf.MoveTowards(floorY, f, dt * 8f);
            Place(dt);
            Animate(dt, moving);
        }

        void Place(float dt)
        {
            if (body == null) return;
            body.localPosition = new Vector3(x, floorY, 0.25f);
            float want = facing > 0f ? 120f : -120f; // 3/4 to the camera
            yaw = dt <= 0f ? want : Mathf.MoveTowardsAngle(yaw, want, dt * 400f);
            body.localRotation = Quaternion.Euler(0f, yaw, 0f);
            lift = dt <= 0f ? liftWant : Mathf.MoveTowards(lift, liftWant, dt * 1.6f);
            if (lantern != null)
            {
                float k = tune.height / 1.8f;
                lantern.localPosition = new Vector3(0.18f * k, Mathf.Lerp(0.8f, 2.0f, lift) * k + Mathf.Sin(Time.time * 2.3f) * 0.02f, 0.42f * k);
                lantern.localRotation = Quaternion.Euler(0f, -yaw, 0f);
                lanternGlow.SetFloat("_Intensity", 0.4f * glowK * (1f + 0.05f * Mathf.Sin(Time.time * 9f)));
            }
        }

        void Animate(float dt, bool moving)
        {
            if (!graph.IsValid()) return;
            walkW = Mathf.MoveTowards(walkW, moving ? 1f : 0f, dt * 4f);
            mixer.SetInputWeight(0, 1f - walkW); mixer.SetInputWeight(1, walkW);
            animT += dt;
            // the clips do not loop by import: wrap their time by hand (walk paced to his speed; backwards when backing off)
            var ic = idle.GetAnimationClip(); var wc = walk.GetAnimationClip();
            idle.SetTime(animT % Mathf.Max(0.05f, ic.length));
            float wt = (animT * Mathf.Max(0.5f, (speed > 0f ? speed : tune.walkSpeed) / 1.3f)) % Mathf.Max(0.05f, wc.length);
            walk.SetTime(back ? wc.length - wt : wt);
            graph.Evaluate(0f);
        }
    }

    /// <summary>'R': the iron bars of the giant's cell (P1). Solid until the friend unlocks them; then they slide up.
    /// Kenney's pole fence modules (CC0), each one turned and set a little differently.</summary>
    public sealed class CellBarsEntity : RoomEntity
    {
        GameObject solid; Transform bars; float openT = -1f;
        /// <summary>Flag set when the cell is open.</summary>
        public const string OpenFlag = "P1:celda";

        /// <inheritdoc/>
        protected override void Build()
        {
            bars = new GameObject("Bars").transform;
            bars.SetParent(transform, false);
            var iron = ZoneGame.Current != null ? ZoneGame.Current.MakeToon("110e17", "1c1924", "3f3b45", "5f5a5c") : kit.dark;
            // a gate of forged bars seen a little from the side: seven uprights staggered across the cell's depth, each
            // its own thickness, lean and kink, held by two crooked straps; ends buried in the floor and the vault
            float h = Cells.height + 0.6f, bottom = -Cells.height * 0.5f - 0.3f;
            const int n = 7;
            var tops = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), r1 = ProcMesh.Hash(i, 3, 7, 11), r2 = ProcMesh.Hash(i, 5, 2, 13);
                float x = Mathf.Lerp(-0.38f, 0.38f, u) + (r1 - 0.5f) * 0.08f, z = Mathf.Lerp(-0.75f, 0.75f, u);
                var go = new GameObject("Bar");
                go.transform.SetParent(bars, false);
                go.transform.localPosition = new Vector3(x, bottom, z);
                go.transform.localRotation = Quaternion.Euler((r2 - 0.5f) * 3f, r1 * 90f, (r1 - 0.5f) * 2.5f);
                go.AddComponent<MeshFilter>().sharedMesh = PrologueArt.Bar(h, 0.045f + 0.02f * r2, i);
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
                tops.Add(new Vector3(x, 0f, z));
            }
            for (int k = 0; k < 2; k++)
            {
                float y = k == 0 ? -Cells.height * 0.5f + 1.1f : Cells.height * 0.5f - 1.4f + ProcMesh.Hash(k, 1, 1, 5) * 0.3f;
                var a = tops[0]; var b = tops[n - 1];
                var go = new GameObject("Strap");
                go.transform.SetParent(bars, false);
                var mid = (a + b) * 0.5f; mid.y = y;
                go.transform.localPosition = mid;
                var d = b - a;
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                go.transform.localPosition = mid - d * 0.5f;
                go.transform.Rotate(0f, 0f, (k == 0 ? 2f : -3f), Space.Self);
                go.AddComponent<MeshFilter>().sharedMesh = PrologueArt.Bar(d.magnitude + 0.1f, 0.04f, 20 + k, flat: true);
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
            }
            if (state.Flag(OpenFlag)) bars.localPosition = new Vector3(0f, Cells.height + 0.6f, 0f);
            else solid = RoomView.SolidBox(transform, Cells);
        }

        /// <summary>Unlocks the cell: the bars rise into the ceiling.</summary>
        public void Open()
        {
            if (state.Flag(OpenFlag)) return;
            state.SetFlag(OpenFlag);
            if (solid != null) Destroy(solid);
            openT = 0f;
            Nucleo.Audio.NucleoAudio.Current?.Play("gate_open", transform.position, 0.8f);
        }

        void Update()
        {
            if (openT < 0f) return;
            openT += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(openT / 1.4f));
            bars.localPosition = new Vector3(0f, k * (Cells.height + 0.6f), 0f);
            if (k >= 1f) openT = -1f;
        }
    }
}
