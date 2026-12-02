using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;
using static Nucleo.World.HumanKit;

namespace Nucleo.World
{
    /// <summary>
    /// The villagers of one room (Assets/Nucleo/Data/prologo.json <c>villagers</c>): spawns them from their placements,
    /// steps their routines, notices the giant for them (<see cref="VillagerSense"/>), sends each startled one home to the
    /// nearest lit doorway of the street houses (<see cref="VillagerFlee"/>), lets a parent grab a child, and closes the
    /// door behind them. A reusable actor set: a story scene can also startle them itself (<see cref="StartleNear"/>,
    /// <see cref="StartleAll"/>) and turn the automatic noticing off (<see cref="AutoSense"/>).
    /// </summary>
    public sealed class VillagerCrowd : MonoBehaviour
    {
        /// <summary>A house door on the street: its foot centre (room metres), width, height and the house's yaw.</summary>
        public sealed class Door
        {
            /// <summary>Foot centre of the opening (room-local).</summary>
            public Vector3 foot;
            /// <summary>Opening size (m) and the house's yaw (degrees).</summary>
            public float width, height, yaw;
            /// <summary>The leaf that closes behind whoever went in (null until someone does).</summary>
            public Transform leaf;
            /// <summary>Seconds since the leaf started closing (negative: not yet).</summary>
            public float closeT = -1f;
        }

        /// <summary>True: the villagers notice the giant on their own; false: only the scene startles them.</summary>
        public bool AutoSense = true;
        /// <summary>The villagers.</summary>
        public IReadOnlyList<Villager> Villagers => people;
        /// <summary>The doors found on the street.</summary>
        public IReadOnlyList<Door> Doors => FindDoors();

        RoomView room; VillagerConfig cfg; Func<Vector3> giant; Func<bool> paused;
        readonly List<Villager> people = new();
        List<Door> doors;
        Material template, leafMat;

        /// <summary>Spawns the villagers of <paramref name="r"/> (none when the config has none for it). The giant's world
        /// position comes from <paramref name="giantWorld"/>; <paramref name="isPaused"/> (may be null) freezes them.</summary>
        public static VillagerCrowd Spawn(RoomView r, VillagerConfig c, Func<Vector3> giantWorld, Func<bool> isPaused)
        {
            if (r == null || c?.placements == null) return null;
            bool any = false;
            foreach (var pl in c.placements) if (pl != null && pl.room == r.Def.id) { any = true; break; }
            if (!any) return null;
            var crowd = new GameObject("Villagers").AddComponent<VillagerCrowd>();
            crowd.transform.SetParent(r.transform, false);
            crowd.Init(r, c, giantWorld, isPaused);
            return crowd;
        }

        void Init(RoomView r, VillagerConfig c, Func<Vector3> giantWorld, Func<bool> isPaused)
        {
            room = r; cfg = c; giant = giantWorld; paused = isPaused;
            template = r.Kit.coat;
            foreach (var problem in c.Validate()) Debug.LogWarning("[Villagers] " + problem);
            foreach (var pl in c.placements)
            {
                if (pl == null || pl.room != r.Def.id) continue;
                var prof = c.Profile(pl.profile);
                if (prof == null) continue;
                var v = new GameObject("Villager-" + pl.id).AddComponent<Villager>();
                v.transform.SetParent(r.transform, false);
                v.FloorY = StreetY(pl.x);
                v.transform.localPosition = new Vector3(pl.x, v.FloorY, pl.z);
                v.Build(template, prof, pl, c.tuning);
                people.Add(v);
            }
            Debug.Log($"[Villagers] {r.Def.id}: {people.Count} villagers");
        }

        /// <summary>The street under x: the lowest floor going up from the bottom (not the top of an arch).</summary>
        float StreetY(float x)
        {
            var g = room.Grid; int cx = Mathf.Clamp(Mathf.FloorToInt(x), 0, g.W - 1);
            for (int cy = 0; cy < g.H; cy++)
                if (g.At(cx, cy) == '#' && g.At(cx, cy + 1) != '#') return cy + 1f;
            return 0f;
        }

        /// <summary>The street walkable from x without a gap or a step (same <see cref="StreetY"/>), as (min, max) room metres.</summary>
        Vector2 StreetSpan(float x)
        {
            int w = room.Grid.W, cx = Mathf.Clamp(Mathf.FloorToInt(x), 0, w - 1);
            float y = StreetY(cx + 0.5f);
            int a = cx, b = cx;
            while (a > 0 && Mathf.Abs(StreetY(a - 0.5f) - y) < 0.01f) a--;
            while (b < w - 1 && Mathf.Abs(StreetY(b + 1.5f) - y) < 0.01f) b++;
            return new Vector2(a, b + 1f);
        }

        bool Blocked(Vector2 a, Vector2 b)
        {
            var g = room.Grid;
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.25f);
            for (int i = 1; i < n; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)n);
                if (g.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)) == '#') return true;
            }
            return false;
        }

        /// <summary>The lit doorways of the street houses (the kit's houses mark them with the "doorLit" material).</summary>
        List<Door> FindDoors()
        {
            if (doors != null) return doors;
            doors = new List<Door>();
            var kit = room.Kit;
            for (int c = 0; c < room.transform.childCount; c++)
            {
                var root = room.transform.GetChild(c);
                if (!root.name.StartsWith("house-") || root.localPosition.z > 8.1f || !kit.parsed.TryGetValue(root.name, out var parts)) continue;
                foreach (var part in parts)
                {
                    var go = root.Find(part.Name);
                    if (go == null) continue;
                    for (int k = 0; k < part.Materials.Count && k < part.Mesh.subMeshCount; k++)
                    {
                        if (part.Materials[k].IndexOf("doorLit", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        var b = part.Mesh.GetSubMesh(k).bounds;
                        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                        for (int i = 0; i < 8; i++)
                        {
                            var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                            var local = room.transform.InverseTransformPoint(go.TransformPoint(corner));
                            min = Vector3.Min(min, local); max = Vector3.Max(max, local);
                        }
                        // one door per opening (the slab and the half-open leaf share the material)
                        var foot = new Vector3((min.x + max.x) * 0.5f, min.y, min.z);
                        if (doors.Exists(d => Mathf.Abs(d.foot.x - foot.x) < 0.6f && Mathf.Abs(d.foot.z - foot.z) < 1f)) continue;
                        doors.Add(new Door { foot = foot, width = Mathf.Max(0.5f, max.x - min.x), height = Mathf.Max(1f, max.y - min.y), yaw = root.localEulerAngles.y });
                    }
                }
            }
            doors.Sort((a, b) => a.foot.x.CompareTo(b.foot.x));
            Debug.Log($"[Villagers] {room.Def.id}: {doors.Count} street doors at x {string.Join(", ", doors.ConvertAll(d => d.foot.x.ToString("0.0")))}");
            return doors;
        }

        Villager ById(string id) => string.IsNullOrEmpty(id) ? null : people.Find(v => v.Placement.id == id);

        /// <summary>Startles one villager (and the parent or child bound to them); they run home.</summary>
        public void Startle(Villager v, Vector3 giantLocal)
        {
            if (v == null || !v.Brain.Calm) return;
            var parent = ById(v.Placement.parent);
            if (parent != null && parent.Brain.Current != VillagerBrain.State.Gone)
            {
                // a child runs to the parent's hand; the parent is startled too
                v.Brain.Startle(giantLocal.x, parent.Brain.X, false, true);
                Startle(parent, giantLocal);
                return;
            }
            // only the street they stand on: no door or edge across a crack (they would run over it in mid-air)
            var span = StreetSpan(v.Brain.X);
            var list = FindDoors().FindAll(d => d.foot.x >= span.x && d.foot.x <= span.y);
            var xs = list.ConvertAll(d => d.foot.x);
            int i = VillagerFlee.ChooseDoor(v.Brain.X, giantLocal.x, xs, cfg.tuning);
            if (i >= 0) { v.Door = list[i]; v.Brain.Startle(giantLocal.x, list[i].foot.x, true); }
            else
            {
                float edge = VillagerFlee.ReachableEdge(v.Brain.X, giantLocal.x, room.Grid.W, span.x, span.y);
                if (float.IsNaN(edge)) return;
                v.Brain.Startle(giantLocal.x, edge, false);
            }
            // the children of this one come to them
            foreach (var c in people) if (c.Placement.parent == v.Placement.id) Startle(c, giantLocal);
        }

        /// <summary>Startles everyone within <paramref name="radius"/> of <paramref name="giantLocal"/> (room metres), seen or not.</summary>
        public void StartleNear(Vector3 giantLocal, float radius)
        {
            foreach (var v in people) if (Mathf.Abs(v.Brain.X - giantLocal.x) <= radius) Startle(v, giantLocal);
        }

        /// <summary>Startles everyone.</summary>
        public void StartleAll(Vector3 giantLocal) { foreach (var v in people) Startle(v, giantLocal); }

        void Update()
        {
            if (room == null) return;
            float dt = paused != null && paused() ? 0f : Time.deltaTime;
            Vector3 g = giant != null ? room.transform.InverseTransformPoint(giant()) : new Vector3(-999f, 0f, 0f);
            var tune = cfg.tuning;
            if (AutoSense && dt > 0f)
                foreach (var v in people)
                {
                    if (!v.Brain.Calm) continue;
                    var eye = new Vector2(v.Brain.X, v.FloorY + v.EyeHeight);
                    if (VillagerSense.Notices(eye, v.Brain.Facing, new Vector2(g.x, g.y + tune.giantChest), tune, false, Blocked)) Startle(v, g);
                }

            foreach (var v in people)
            {
                v.LookAt = g;
                var parent = ById(v.Placement.parent);
                if (parent != null)
                {
                    var ps = parent.Brain.Current;
                    if (v.Brain.Current == VillagerBrain.State.Flee || v.Brain.Current == VillagerBrain.State.Startle) v.Brain.Retarget(parent.Brain.X - parent.Brain.Facing * tune.holdOffset);
                    if (v.Brain.Current == VillagerBrain.State.Held)
                    {
                        if (ps == VillagerBrain.State.Enter || ps == VillagerBrain.State.Gone) { v.Door = parent.Door; v.Brain.GoIn(); }
                        else v.Brain.Follow(parent.Brain.X - parent.Brain.Facing * tune.holdOffset, parent.Brain.Facing, parent.Brain.Speed);
                    }
                }
                v.Brain.Step(dt);
                var door = v.Door;
                var at = door != null ? door.foot : v.transform.localPosition;
                v.Animate(dt, v.Brain.Progress, at);
                // the door closes behind them as they step in
                if (door != null && v.Brain.Current == VillagerBrain.State.Enter && v.Brain.Progress > 0.75f && door.closeT < 0f) CloseDoor(door);
            }

            if (doors != null)
                foreach (var d in doors)
                {
                    if (d.leaf == null || d.closeT < 0f) continue;
                    d.closeT += dt;
                    float k = Smooth(Mathf.Clamp01(d.closeT / Mathf.Max(0.05f, tune.doorCloseSeconds)));
                    d.leaf.localRotation = Quaternion.Euler(0f, d.yaw + Mathf.Lerp(105f, 0f, k), 0f);
                }
        }

        /// <summary>Share of closing doors that are slammed rather than pulled shut (a sound choice, prologo-escena.md plano 6).</summary>
        const float DoorSlamChance = 0.35f;

        void CloseDoor(Door d)
        {
            d.closeT = 0f;
            // the door shuts: mostly pulled closed, now and then slammed in fear. A flurry of doors is kept from
            // saturating by the door_close / door_slam instance limits in audio-mix.json.
            bool slam = UnityEngine.Random.value < DoorSlamChance;
            Nucleo.Audio.NucleoAudio.Current?.Play(slam ? "door_slam" : "door_close", room.transform.TransformPoint(d.foot),
                slam ? 0.55f : 0.5f, 0.06f);
            if (d.leaf != null) return;
            if (leafMat == null)
            {
                var c = cfg.tuning.doorColor?.colors;
                leafMat = c != null && c.Length == 4 ? Toon(template, c[0], c[1], c[2], c[3]) : Toon(template, "1b120e", "2a1d17", "3a2921", "5a3d2b");
            }
            // a plank leaf hinged on the opening's left edge, swung open towards the street, closing over the light
            var hinge = Pivot("DoorLeaf", room.transform, d.foot + Quaternion.Euler(0f, d.yaw, 0f) * new Vector3(-d.width * 0.5f, 0f, -0.04f));
            Part(hinge, "Leaf", Box(new Vector3(d.width * 0.5f, d.height * 0.5f, 0f), new Vector3(d.width, d.height, 0.05f)), leafMat);
            for (int i = 0; i < 2; i++)
                Part(hinge, "Brace", Box(new Vector3(d.width * 0.5f, d.height * (0.25f + 0.5f * i), -0.03f), new Vector3(d.width * 0.95f, 0.06f, 0.02f)), leafMat);
            hinge.localRotation = Quaternion.Euler(0f, d.yaw + 105f, 0f);
            d.leaf = hinge;
        }
    }
}
