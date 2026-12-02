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
    /// 'G': a village guard of the prologue (design/concepto.md: sigilo sencillo). Quaternius' Knight (CC0) with its own
    /// walk and idle clips, patrolling between the 'h' marks of its row (<see cref="GuardPatrol"/>). His lantern light is a
    /// cone drawn on the wall behind the street; if the giant stays in it (and is not hidden behind a cart) he is caught:
    /// back to the room's entrance, no damage.
    /// </summary>
    public sealed class GuardEntity : RoomEntity
    {
        GuardPatrol patrol;
        PrologueConfig.GuardTuning tune;
        Transform body, model;
        float floorY, noticeT, yaw, animT;
        Mesh cone; Material coneMat;
        PlayableGraph graph; AnimationMixerPlayable mixer; AnimationClipPlayable idle, walk; float walkW;
        static readonly Color ConeWarm = NucleoPalette.Hex("f5b45c"), ConeAlarm = NucleoPalette.Hex("e86f7c");
        // the cone is the strongest light of the street (design/arte/pueblo.md, section 5): brighter than the lamps at dusk
        const float ConeIdle = 0.6f;

        /// <summary>Where he stands (room x), which way he faces (+1 right), his floor (room y) and how far he sees.</summary>
        public float X => patrol != null ? patrol.X : Cells.center.x;
        /// <inheritdoc cref="X"/>
        public float Facing => patrol != null ? patrol.Facing : -1f;
        /// <inheritdoc cref="X"/>
        public float FloorY => floorY;
        /// <inheritdoc cref="X"/>
        public float Range => tune != null ? tune.range : 7.5f;

        /// <summary>True once he has seen the giant.</summary>
        public bool Alarmed => patrol != null && patrol.Current == GuardPatrol.State.Alarm;

        /// <inheritdoc/>
        protected override void Build()
        {
            var game = ZoneGame.Current;
            tune = game != null ? game.Prologue.guard : new PrologueConfig.GuardTuning();
            var g = room.Grid;
            int cx = (int)Cells.xMin, cy = (int)Cells.yMin;
            floorY = cy;
            // patrol ends: the nearest 'h' on each side in this row (none on a side: he turns where he stands)
            float minX = cx + 0.5f, maxX = cx + 0.5f;
            for (int x = cx - 1; x >= 0; x--) if (g.At(x, cy) == 'h') { minX = x + 0.5f; break; }
            for (int x = cx + 1; x < g.W; x++) if (g.At(x, cy) == 'h') { maxX = x + 0.5f; break; }
            // he first looks towards the side the giant comes from (the room's left door)
            patrol = new GuardPatrol(minX, maxX, cx + 0.5f, -1f, tune);
            body = new GameObject("Guard").transform;
            body.SetParent(room.transform, false);
            BuildModel(game);
            // the light cone: on the wall just behind the street
            cone = new Mesh { name = "GuardCone" }; cone.MarkDynamic();
            var go = new GameObject("Cone");
            go.transform.SetParent(room.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.9f);
            go.AddComponent<MeshFilter>().sharedMesh = cone;
            coneMat = new Material(room.Kit.shaft);
            coneMat.SetFloat("_Mote", 0f); coneMat.SetFloat("_Intensity", ConeIdle);
            go.AddComponent<MeshRenderer>().sharedMaterial = coneMat;
            Place();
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

        void Update()
        {
            var game = ZoneGame.Current;
            if (game == null || patrol == null) return;
            float dt = Time.deltaTime;
            bool frozen = game.Busy || game.Talking;
            float wasX = patrol.X;
            if (!frozen) patrol.Step(dt);
            // footsteps while he walks the patrol
            stepAcc += Mathf.Abs(patrol.X - wasX);
            if (stepAcc >= tune.stepEvery) { stepAcc = 0f; Nucleo.Audio.NucleoAudio.Current?.Play(tune.stepSound, room.transform.TransformPoint(new Vector3(patrol.X, floorY, 0f)), tune.stepVolume, 0.08f); }
            Place();
            Animate(frozen ? 0f : dt);
            if (frozen || Alarmed) return;
            // the giant in the light?
            var gp = room.transform.InverseTransformPoint(game.PlayerPosition);
            bool covered = false;
            foreach (var e in room.Entities) if (e is CartEntity c && c.Covers(gp.x, gp.y, game.Giant.Motor.Grounded)) { covered = true; break; }
            bool seen = false;
            if (!covered)
            {
                Vector2 eye = Eye(); float pitch = Pitch();
                foreach (float hy in new[] { 0.6f, 1.4f, 2.1f })
                    if (GuardSight.Sees(eye, patrol.Facing, pitch, tune.range, tune.halfAngle, new Vector2(gp.x, gp.y + hy), Blocked)) { seen = true; break; }
            }
            noticeT = seen ? noticeT + dt : Mathf.Max(0f, noticeT - dt * 2f);
            if (noticeT >= tune.noticeSeconds)
            {
                patrol.RaiseAlarm();
                Debug.Log($"[Prologue] seen by guard {Id} at x={gp.x:F1}");
                Nucleo.Audio.NucleoAudio.Current?.Play(tune.alertSound, room.transform.TransformPoint(new Vector3(patrol.X, floorY, 0f)), tune.alertVolume);
                var lines = game.Prologue.Find(room.Def.scene).after;
                game.CatchPlayer(lines.Length > 0 ? lines[0] : "");
            }
        }

        float stepAcc;
        Vector2 Eye() => new(patrol.X + patrol.Facing * 0.15f, floorY + tune.eyeHeight);

        // aims the light at the street ahead: a guard on a wall looks down
        float Pitch()
        {
            float ahead = tune.range * 0.6f, x = patrol.X + patrol.Facing * ahead;
            float ground = floorY;
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = Mathf.FloorToInt(floorY + 0.5f); cy >= 0; cy--) if (g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#') { ground = cy + 1f; break; }
            return Mathf.Max(4f, GuardSight.PitchTowards(Eye().y, ground, 1.2f, ahead));
        }

        // rock between the eye and a point (rays march through the grid)
        bool Blocked(Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b);
            for (float s = 0.2f; s < len - 0.1f; s += 0.15f)
            {
                var p = Vector2.Lerp(a, b, s / len);
                if (room.Grid.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)) == '#') return true;
            }
            return false;
        }

        float RayLength(Vector2 eye, float angle)
        {
            var d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float s = 0.2f; s < tune.range; s += 0.12f)
            {
                var p = eye + d * s;
                if (room.Grid.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)) == '#') return s;
            }
            return tune.range;
        }

        void Place()
        {
            if (body == null) return;
            body.localPosition = new Vector3(patrol.X, floorY, 0.25f);
            // 3/4 to the camera, turning through the front while he turns round
            float want = patrol.Facing > 0f ? 120f : -120f;
            if (patrol.Current == GuardPatrol.State.Turn) want = Mathf.Lerp(patrol.Facing > 0f ? 120f : -120f, 180f, Mathf.Sin(patrol.TurnProgress * Mathf.PI));
            yaw = Mathf.MoveTowardsAngle(yaw, want, Time.deltaTime * 400f);
            body.localRotation = Quaternion.Euler(0f, yaw, 0f);
            UpdateCone();
        }

        void Animate(float dt)
        {
            if (!graph.IsValid()) return;
            bool moving = patrol.Current == GuardPatrol.State.Walk;
            walkW = Mathf.MoveTowards(walkW, moving ? 1f : 0f, dt * 4f);
            mixer.SetInputWeight(0, 1f - walkW); mixer.SetInputWeight(1, walkW);
            animT += dt;
            // the clips do not loop by import: wrap their time by hand (walk paced to the patrol speed)
            var ic = idle.GetAnimationClip(); var wc = walk.GetAnimationClip();
            idle.SetTime(animT % Mathf.Max(0.05f, ic.length));
            walk.SetTime((animT * Mathf.Max(0.5f, tune.walkSpeed / 1.3f)) % Mathf.Max(0.05f, wc.length));
            graph.Evaluate(0f);
        }

        void UpdateCone()
        {
            if (cone == null) return;
            const int N = 22;
            Vector2 eye = Eye(); float axis = GuardSight.AxisAngle(patrol.Facing, Pitch()), half = tune.halfAngle * Mathf.Deg2Rad;
            var v = new Vector3[N * 2 + 2]; var uv = new Vector2[v.Length]; var tri = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N, a = axis - half + 2f * half * u;
                float len = RayLength(eye, a);
                v[i * 2] = new Vector3(eye.x, eye.y, 0f); uv[i * 2] = new Vector2(u, 0f);
                v[i * 2 + 1] = new Vector3(eye.x + Mathf.Cos(a) * len, eye.y + Mathf.Sin(a) * len, 0f); uv[i * 2 + 1] = new Vector2(u, len / tune.range);
                if (i < N) { int b = i * 2; tri.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
            }
            cone.Clear(); cone.vertices = v; cone.uv = uv; cone.SetTriangles(tri, 0); cone.RecalculateBounds();
            cone.bounds = new Bounds(new Vector3(eye.x, eye.y, 0f), Vector3.one * tune.range * 2.2f);
            float k = Alarmed ? 1f : Mathf.Clamp01(noticeT / Mathf.Max(0.01f, tune.noticeSeconds));
            coneMat.SetColor("_Color", Color.Lerp(ConeWarm, ConeAlarm, k).linear);
            coneMat.SetFloat("_Intensity", Mathf.Lerp(ConeIdle, 0.9f, k));
        }
    }

    /// <summary>
    /// 'C': a hay cart in the street, in front of the play plane. Behind it the giant is hidden from the guards; E grabs
    /// it and it rolls with him (E again, or jumping, lets it go). Kenney's cart (CC0).
    /// </summary>
    public sealed class CartEntity : RoomEntity
    {
        PrologueConfig.CartTuning tune;
        float x, floorY, offset;
        bool held;
        Transform view;

        /// <inheritdoc/>
        public override float Reach => tune != null ? tune.grabReach : 0.9f;

        /// <inheritdoc/>
        protected override void Build()
        {
            tune = ZoneGame.Current != null ? ZoneGame.Current.Prologue.cart : new PrologueConfig.CartTuning();
            x = Cells.center.x; floorY = Cells.yMin;
            view = new GameObject("Cart").transform;
            view.SetParent(room.transform, false);
            var wood = kit.mats.TryGetValue("prop.town_wood", out var w) ? w : kit.coat;
            var m = PrologueArt.Model(kit, "cart-high", view, PrologueArt.PropMap(kit, wood), 0f);
            if (m != null)
            {
                // its length (z in the model) along the street: turned a quarter, stretched to the tuned size
                m.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                float s = tune.height / 0.86f; // uniform: the wheels stay round and in proportion (a stretched cart made one big oval wheel)
                m.transform.localScale = new Vector3(s, s, s);
                // the kit's wheels are octagons: a round iron tyre over each (24 sides) hides their corners; z negated (the OBJ loader flips z)
                var tyre = PrologueArt.PropMap(kit, wood)("town_stone");
                var ring = Tyre(0.234f, 0.19f, 24);
                foreach (float side in new[] { 1f }) // the side toward the camera only (+x turns to -z)
                {
                    var t = new GameObject("Tyre");
                    t.transform.SetParent(m.transform, false);
                    t.transform.localPosition = new Vector3(side * 0.47f, 0.236f, -0.145f);
                    t.transform.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                    t.AddComponent<MeshFilter>().sharedMesh = ring;
                    t.AddComponent<MeshRenderer>().sharedMaterial = tyre;
                }
            }
            Place();
        }

        // A flat ring facing -z (outer, inner radius) with both faces.
        static Mesh Tyre(float ro, float ri, int n)
        {
            var v = new Vector3[n * 2]; var t = new int[n * 12];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v[i * 2] = new Vector3(Mathf.Cos(a) * ro, Mathf.Sin(a) * ro, 0f); v[i * 2 + 1] = new Vector3(Mathf.Cos(a) * ri, Mathf.Sin(a) * ri, 0f);
                int o0 = i * 2, i0 = o0 + 1, o1 = (i * 2 + 2) % (n * 2), i1 = o1 + 1, k = i * 12;
                t[k] = o0; t[k + 1] = i0; t[k + 2] = o1; t[k + 3] = o1; t[k + 4] = i0; t[k + 5] = i1;
                t[k + 6] = o0; t[k + 7] = o1; t[k + 8] = i0; t[k + 9] = o1; t[k + 10] = i1; t[k + 11] = i0;
            }
            var m = new Mesh { name = "Tyre" }; m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>True if a giant with feet at (<paramref name="gx"/>, <paramref name="gy"/>) is hidden by this cart.</summary>
        public bool Covers(float gx, float gy, bool grounded) => grounded && Mathf.Abs(gy - floorY) < 0.6f && CartCover.Hides(gx, x, tune.width, tune.coverMargin);

        float rollAcc;
        void Place() { if (view != null) view.localPosition = new Vector3(x, floorY, -0.95f); }


        // the extent of the cart (whole cells on its two rows) is free of rock
        bool Free(float cx)
        {
            var g = room.Grid;
            for (float px = cx - tune.width * 0.5f + 0.05f; px <= cx + tune.width * 0.5f - 0.05f; px += 0.25f)
                for (int dy = 0; dy < 2; dy++) if (g.At(Mathf.FloorToInt(px), (int)floorY + dy) == '#') return false;
            return room.Grid.At(Mathf.FloorToInt(cx), (int)floorY - 1) == '#'; // and it still stands on the street
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            var gp = room.transform.InverseTransformPoint(game.PlayerPosition);
            if (Mathf.Abs(gp.y - floorY) > 0.6f) return;
            if (game.InteractPressed())
            {
                held = !held; offset = x - gp.x;
                Nucleo.Audio.NucleoAudio.Current?.Play("resist", game.PlayerPosition, 0.8f); // like every other refusal (mezcla.md 5.2)
                return;
            }
            game.Prompt(room.transform.TransformPoint(new Vector3(x, floorY + tune.height + 0.6f, 0f)), held ? "soltar el carro" : "empujar el carro");
        }

        void Update()
        {
            var game = ZoneGame.Current;
            if (!held || game == null) return;
            var gp = room.transform.InverseTransformPoint(game.PlayerPosition);
            if (!game.Giant.Motor.Grounded || Mathf.Abs(gp.y - floorY) > 0.6f) { held = false; return; }
            float want = gp.x + offset;
            float step = Mathf.Clamp(want - x, -0.3f, 0.3f);
            if (Free(x + step))
            {
                x += step;
                rollAcc += Mathf.Abs(step);
                if (rollAcc >= tune.rollEvery) { rollAcc = 0f; Nucleo.Audio.NucleoAudio.Current?.Play(tune.rollSound, room.transform.TransformPoint(new Vector3(x, floorY, 0f)), tune.rollVolume, 0.08f); }
            }
            if (Mathf.Abs(gp.x + offset - x) > 0.8f) held = false; // walked away from it (it hit a wall)
            Place();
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

    /// <summary>
    /// The scripted scenes of the prologue, El Pueblo (design/concepto.md; rooms in tools/design/salas_pueblo.py, lines in
    /// Assets/Nucleo/Data/prologo.json). The friend is in every room ('i' cells: where he starts and where he waits):
    /// <list type="bullet">
    /// <item><b>celda</b> (P1): the giant wakes chained; the friend opens the cell, talks, frees him, teaches walking and
    /// jumping on the way to the door.</item>
    /// <item><b>calles</b> (P2): he waits at each corner and goes ahead when the giant reaches him; the guards do the rest.</item>
    /// <item><b>borde</b> (P3): at the edge of the crack he says goodbye and sets up his camp; the giant goes down.</item>
    /// </list>
    /// </summary>
    public sealed class PrologueScene : MonoBehaviour
    {
        ZoneGame game; RoomView room; string scene; PrologueConfig cfg;
        readonly List<Vector2> stops = new();
        Friend friend; Transform friendT;
        int stop; float targetX = float.NaN; Action arrived; bool leaving, waitingForGiant;
        float crouchT = -1f; Action crouchDone;
        // celda
        readonly List<Transform> links = new(); Vector3 chainA, chainB, chainEnd; float chainDropT = -1f;
        bool movedOnce, jumpedOnce;
        Vector2 startGiant;
        /// <summary>The villagers of this room (null when it has none); a story scene can startle them itself.</summary>
        public VillagerCrowd Crowd { get; private set; }

        /// <summary>Starts the scene of <paramref name="id"/> in <paramref name="r"/>.</summary>
        public void Init(ZoneGame g, RoomView r, string id, PrologueConfig c)
        {
            game = g; room = r; scene = id; cfg = c;
            foreach (var cell in r.Grid.Cells(ch => ch == 'i')) stops.Add(new Vector2(cell.x + 0.5f, cell.y));
            stops.Sort((a, b) => a.x.CompareTo(b.x));
            startGiant = Local(game.PlayerPosition);
            Debug.Log($"[Prologue] scene {id} in {r.Def.id} stops={stops.Count}");
            switch (id)
            {
                case "celda": StartCell(); break;
                case "calles": StartStreets(); break;
                case "borde": StartEdge(); break;
            }
            // ordinary people of the village (they never raise the alarm; they hurry home when the giant comes close)
            Crowd = VillagerCrowd.Spawn(r, c.villagers, () => game.PlayerPosition, () => game.Busy || game.TitleOpen);
        }

        GameState State => game.State;
        Vector3 Local(Vector3 world) => room.transform.InverseTransformPoint(world);

        // ---------------------------------------------------------------- the friend
        void SpawnFriend(Vector2 at, bool camp)
        {
            if (friend != null) Destroy(friend.gameObject);
            friend = new GameObject("PrologueFriend").AddComponent<Friend>();
            friendT = friend.transform;
            friendT.SetParent(room.transform, false);
            friendT.localPosition = new Vector3(at.x, at.y, camp ? 0.6f : 0.45f);
            var glow = new Material(room.Kit.shaft);
            glow.SetColor("_Color", NucleoPalette.Hex("f5b45c").linear); glow.SetFloat("_Intensity", 0.35f); glow.SetFloat("_Mote", 2f);
            friend.Build(room.Kit.coat, glow, camp);
        }

        void WalkTo(float x, Action then) { targetX = x; arrived = then; }

        float FloorAt(float x, float fromY)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = Mathf.FloorToInt(fromY + 2.6f); cy >= 0; cy--)
                if (cy < g.H && g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#') return cy + 1f; // (not the bars: they are open before he crosses)
            return fromY;
        }

        void UpdateFriend(float dt)
        {
            if (friend == null) return;
            friend.LookAt = game.PlayerPosition;
            friend.Talking = game.Talking;
            friend.TalkLine = game.TalkLine;
            var p = friendT.localPosition;
            if (!float.IsNaN(targetX))
            {
                float dir = Mathf.Sign(targetX - p.x);
                p.x = Mathf.MoveTowards(p.x, targetX, cfg.friend.walkSpeed * dt);
                friend.WalkSpeed = cfg.friend.walkSpeed; friend.WalkDir = dir;
                if (Mathf.Abs(p.x - targetX) < 1e-3f)
                {
                    targetX = float.NaN; friend.WalkSpeed = 0f;
                    var a = arrived; arrived = null; a?.Invoke();
                }
            }
            // follow the ground: up steps with a little hop, down at once
            float floor = FloorAt(p.x, p.y);
            p.y = floor > p.y ? Mathf.MoveTowards(p.y, floor, dt * 7f) : Mathf.MoveTowards(p.y, floor, dt * 9f);
            friendT.localPosition = p;
            if (crouchT >= 0f)
            {
                crouchT -= dt; friend.Crouch = crouchT > 0f;
                if (crouchT <= 0f) { crouchT = -1f; friend.Crouch = false; var d = crouchDone; crouchDone = null; d?.Invoke(); }
            }
        }

        void Crouch(float seconds, Action then) { crouchT = seconds; crouchDone = then; friend.Crouch = true; }

        bool GiantNear(float reach)
        {
            if (friend == null) return false;
            var gp = Local(game.PlayerPosition);
            return Mathf.Abs(gp.x - friendT.localPosition.x) < reach && Mathf.Abs(gp.y - friendT.localPosition.y) < 2.5f;
        }

        // He waits at stops[stop]; when the giant comes close he goes on to the next one, and from the last one out the door.
        void UpdateGuide()
        {
            if (!waitingForGiant || leaving || !float.IsNaN(targetX) || game.Talking) return;
            if (!GiantNear(cfg.friend.reach)) return;
            if (stop + 1 < stops.Count) { stop++; WalkTo(stops[stop].x, null); }
            else { leaving = true; WalkTo(room.Grid.W + 1.5f, () => { if (friend != null) friend.gameObject.SetActive(false); }); }
        }

        void Update()
        {
            if (game == null || game.TitleOpen) return;
            float dt = game.Busy ? 0f : Time.deltaTime;
            UpdateFriend(dt);
            UpdateGuide();
            if (scene == "celda") UpdateCell(dt);
            if (scene == "borde") UpdateEdge();
        }

        // ---------------------------------------------------------------- P1, the cell
        const string FreeFlag = "P1:libre";
        CellBarsEntity Bars() { foreach (var e in room.Entities) if (e is CellBarsEntity b) return b; return null; }

        void StartCell()
        {
            bool free = State.Flag(FreeFlag);
            BuildChain(!free);
            if (free) return; // he went ahead: the cell is empty, the door open
            var lines = cfg.Find("celda");
            game.Giant.Rest();
            game.SceneLock(true);
            // he comes in from the door (the rightmost 'i'), down from the dais to the bars
            var start = stops[stops.Count - 1];
            stops.RemoveAt(stops.Count - 1);
            SpawnFriend(start, false);
            var bars = Bars();
            float giantX = startGiant.x;
            WalkTo(bars != null ? bars.Cells.xMax + 1.1f : giantX + 6f, () => Crouch(0.9f, () =>
            {
                bars?.Open();
                WalkTo(giantX + 2.2f, () => game.ScriptedTalk(lines.lines, () => Crouch(1.3f, () =>
                {
                    chainDropT = 0f;
                    Nucleo.Audio.NucleoAudio.Current?.Play("hatch_break", game.PlayerPosition, 0.6f);
                    State.SetFlag(FreeFlag);
                    game.Toast("Libre");
                    game.SceneLock(false);
                    game.ScriptedTalk(lines.after, () => { stop = 0; WalkTo(stops[0].x, () => waitingForGiant = true); });
                })));
            }));
        }

        void UpdateCell(float dt)
        {
            UpdateChain(dt);
            if (!State.Flag(FreeFlag) || game.Talking) return;
            var gp = Local(game.PlayerPosition);
            if (Mathf.Abs(gp.x - startGiant.x) > 1.5f) movedOnce = true;
            if (gp.y > startGiant.y + 1.5f) jumpedOnce = true;
            // the two lessons, as the kit's prompt: walk, then jump at the foot of the dais
            // (resting: any move wakes him, so the first lesson is "get up"; then walk; then jump at the dais)
            var over = game.PlayerPosition + Vector3.up * 3f;
            if (!movedOnce) game.PromptKey(over, ZoneGame.MoveKey, game.Giant.Resting ? "levantarte" : "caminar");
            else if (!jumpedOnce && gp.x > 14f && gp.x < 21f) game.PromptKey(over, ZoneGame.JumpKey, "saltar");
        }

        void BuildChain(bool chained)
        {
            // from an iron ring in the cell's back wall down to the giant's wrist; two links per 0.3 m, alternately turned
            var iron = game.MakeToon("110e17", "1c1924", "3f3b45", "5f5a5c");
            var mesh = PrologueArt.Link(0.3f, 0.035f);
            chainA = new Vector3(1.25f, startGiant.y + 3.1f, 0.5f);
            chainB = new Vector3(startGiant.x + 0.2f, startGiant.y + 0.9f, -0.2f);
            chainEnd = chained ? chainB : new Vector3(1.7f, startGiant.y + 0.05f, 0.5f);
            int n = 18;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Link");
                go.transform.SetParent(room.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
                links.Add(go.transform);
            }
            LayChain();
        }

        void UpdateChain(float dt)
        {
            if (chainDropT < 0f) return;
            chainDropT += dt;
            float k = Mathf.Clamp01(chainDropT / 0.7f);
            var lying = new Vector3(1.9f, startGiant.y + 0.05f, 0.5f);
            chainEnd = Vector3.Lerp(chainB, lying, k * k);
            LayChain();
            if (k >= 1f) chainDropT = -1f;
        }

        void LayChain()
        {
            int n = links.Count;
            float sag = Mathf.Max(0.2f, Vector3.Distance(chainA, chainEnd) * 0.18f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, u2 = (i + 1.5f) / n;
                Vector3 P(float t) => Vector3.Lerp(chainA, chainEnd, t) + Vector3.down * sag * 4f * t * (1f - t);
                var a = P(u); var b = P(Mathf.Min(1f, u2));
                var d = (b - a).sqrMagnitude > 1e-6f ? (b - a).normalized : Vector3.down;
                links[i].localPosition = a;
                links[i].localRotation = Quaternion.FromToRotation(Vector3.right, d) * Quaternion.Euler(i % 2 == 0 ? 0f : 90f + ProcMesh.Hash(i, 1, 2, 3) * 12f, 0f, 0f);
            }
        }

        // ---------------------------------------------------------------- P2, the streets
        const string WarnFlag = "P2:aviso", CampFlag = "P3:campamento";

        void StartStreets()
        {
            if (State.Flag(CampFlag) || stops.Count == 0) return; // he is at his camp by the crack
            var lines = cfg.Find("calles");
            stop = 0;
            SpawnFriend(stops[0], false);
            if (State.Flag(WarnFlag)) { waitingForGiant = true; return; }
            // he warns about the guards once, when the giant first reaches him
            waitingForGiant = false;
            StartCoroutine(WarnWhenNear(lines.lines));
        }

        System.Collections.IEnumerator WarnWhenNear(string[] lines)
        {
            while (!GiantNear(cfg.friend.reach + 1.5f) || game.Busy) yield return null;
            game.ScriptedTalk(lines, () => { State.SetFlag(WarnFlag); waitingForGiant = true; });
        }

        // ---------------------------------------------------------------- P3, the edge of the crack
        bool goodbye;
        void StartEdge()
        {
            if (stops.Count == 0) return;
            if (State.Flag(CampFlag)) { SpawnFriend(stops[stops.Count - 1], true); return; }
            stop = 0;
            SpawnFriend(stops[0], false);
            waitingForGiant = true;
        }

        void UpdateEdge()
        {
            if (goodbye || State.Flag(CampFlag) || friend == null || game.Talking) return;
            // he says goodbye at the edge; a giant who runs ahead toward the crack is held until the friend catches up at the edge
            var gp = Local(game.PlayerPosition);
            bool ranAhead = gp.x > friendT.localPosition.x + 2f && gp.x > stops[stops.Count - 1].x - 3f;
            if (!ranAhead)
            {
                if (stop < stops.Count - 1 || !float.IsNaN(targetX)) return;
                waitingForGiant = false; // he goes no further
                if (!GiantNear(cfg.friend.reach + 0.5f)) return;
            }
            goodbye = true; waitingForGiant = false;
            void Farewell() => game.ScriptedTalk(cfg.Find("borde").lines, () => game.FadeSwap(() =>
            {
                State.SetFlag(CampFlag);
                SpawnFriend(stops[stops.Count - 1], true);
                game.SceneLock(false);
                Debug.Log("[Prologue] camp set up");
            }, 0.45f));
            float edge = stops[stops.Count - 1].x;
            if (Mathf.Abs(friendT.localPosition.x - edge) < 0.05f) { Farewell(); return; }
            // he ran ahead: the giant waits while the friend catches up at the edge
            game.SceneLock(true);
            WalkTo(edge, Farewell);
        }
    }
}
