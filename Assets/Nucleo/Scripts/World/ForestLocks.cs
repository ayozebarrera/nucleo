using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// 'r' dormant roots (design/zonas/bosque-hundido-m3.md, B4): not corruption and not a power's lock. Grey bark with
    /// amber veins barely alight, breathing slowly; the punch and the wave do nothing to them and they do not even
    /// shudder. Solid until the world state CORAZON (<see cref="WorldLocks.Heart"/>); then they have risen into an arch
    /// at both sides of the opening, warm and lit, and the way is free.
    /// </summary>
    public sealed class DormantRootEntity : RoomEntity
    {
        /// <summary>Thick old roots, few branches, a few dim knots (the amber veins).</summary>
        static readonly RootStyle Style = new() { mainRadius = 0.22f, mainRadiusJitter = 0.06f, mainsPerMetre = 1.6f, branchesPerMain = 1, branchRadius = 0.08f, edgeRoots = 3, knotsPerSquareMetre = 0.15f, knotSize = 0.35f, wobble = 0.35f };

        // Seen risen: once the golem has watched them rise (or entered with them already up), they are simply up.
        string RisenFlag => Id + ":risen";
        Transform sleeping, arch;
        float riseT = -1f;
        const float RiseDelay = 0.9f, Shudder = 0.5f, RiseTime = 1.8f;

        /// <inheritdoc/>
        protected override void Build()
        {
            int s = Id.GetHashCode() & 0x7fffff;
            bool awake = WorldLocks.RootAwake(state);
            if (awake && state.Flag(RisenFlag)) { BuildArch(s); return; }
            if (!awake) RoomView.SolidBox(transform, Cells);
            var roots = CorruptRoots.Blocker(room.Grid, Cells, Style, s, out _);
            var go = Mesh("Roots", roots.Mesh, kit.dormant, Vector3.zero);
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { kit.dormant, kit.dormantVein };
            if (!awake) return;
            // the Heart was healed since they were last seen: they rise now, in front of the golem (no collision already)
            sleeping = go.transform;
            arch = BuildArch(s).transform;
            arch.localPosition = new Vector3(0f, -Cells.height - 2.5f, 0f);
            arch.localScale = new Vector3(1f, 0.35f, 1f);
            riseT = 0f;
        }

        void Update()
        {
            if (riseT < 0f) return;
            riseT += Time.deltaTime;
            float t = riseT - RiseDelay;
            if (t < 0f) return;
            if (t < Shudder)
            {
                // they wake: a slow shiver through the tangle
                sleeping.localPosition = new Vector3(Mathf.Sin(t * 47f) * 0.05f, Mathf.Sin(t * 31f) * 0.03f, 0f);
                return;
            }
            float k = Mathf.Clamp01((t - Shudder) / RiseTime), e = 1f - (1f - k) * (1f - k) * (1f - k);
            // the tangle draws down into the ground while the roots lift out of it into their arch at the sides
            sleeping.localPosition = new Vector3(0f, -e * (Cells.height + 1.2f), 0f);
            sleeping.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.3f, e), 1f);
            arch.localPosition = new Vector3(0f, Mathf.Lerp(-Cells.height - 2.5f, 0f, e), 0f);
            arch.localScale = new Vector3(1f, Mathf.Lerp(0.35f, 1f, e), 1f);
            if (k >= 1f)
            {
                sleeping.gameObject.SetActive(false);
                state.SetFlag(RisenFlag);
                riseT = -1f;
            }
        }

        // Awake: the roots have lifted out of the opening and stand in an arch at each side of it, curling back into the
        // floor beyond the edge. No collision.
        GameObject BuildArch(int s)
        {
            float hw = Cells.width * 0.5f, hh = Cells.height * 0.5f;
            var tg = new RootTangle(1);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    float j = ProcMesh.Hash(i, side + 2, 1, s), z = -1.1f + 1.1f * i + 0.3f * j;
                    var a = new Vector3(side * (hw - 0.2f - 0.25f * i), -hh + 0.4f, z);
                    var apex = new Vector3(side * (hw + 0.6f + 0.4f * i), hh + 1.6f + 0.8f * i + 0.4f * j, z);
                    var b = new Vector3(side * (hw + 2.0f + 0.7f * i + 0.4f * j), hh - 0.3f, z + 0.2f * j);
                    var pts = new System.Collections.Generic.List<Vector3>();
                    for (int k = 0; k <= 12; k++)
                    {
                        float t = k / 12f, u = 1f - t;
                        pts.Add(u * u * a + 2f * u * t * (apex * 1.25f - 0.125f * (a + b)) + t * t * b);
                    }
                    tg.AddTube(pts, 0.26f - 0.04f * i, 0.1f, 0, s + i * 7 + side);
                }
            return Mesh("RisenRoots", tg.Finish("RisenRoots"), kit.awake, Vector3.zero);
        }
    }

    /// <summary>
    /// 't' a root plug (puzzle-del-mundo.md § 3, "tapón de raíz"): old dark wood filling a hole, seen from the side where
    /// it cannot be opened. Its source 'f' is purified from the other side (this room or the next; one shared flag,
    /// <see cref="WorldLocks.PlugFlag"/>). The wave reaching the plug itself only makes it tighten.
    /// </summary>
    public sealed class PlugEntity : RoomEntity
    {
        RootTangle roots;
        GameObject solid;
        float openAt = -1f;

        /// <summary>The shared flag that opens it.</summary>
        public string Flag { get; private set; }

        /// <inheritdoc/>
        protected override void Build()
        {
            Flag = WorldLocks.PlugFlag(room.Def);
            if (Flag == null || state.Flag(Flag)) { gameObject.SetActive(false); return; }
            solid = RoomView.SolidBox(transform, Cells);
            roots = CorruptRoots.Blocker(room.Grid, Cells, RootStyle.Deep, Id.GetHashCode() & 0x7fffff, out _);
            Mesh("Roots", roots.Mesh, kit.plugWood, Vector3.zero).GetComponent<MeshRenderer>().sharedMaterials = new[] { kit.plugWood, kit.soil, kit.plugWood };
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (openAt < 0f && Vector3.Distance(WorldBounds.ClosestPoint(at), at) <= radius) Resist();
        }

        /// <summary>Its source was purified: the collision goes and the roots pull back into the rock.</summary>
        public void Open()
        {
            if (openAt >= 0f || !gameObject.activeSelf) return;
            openAt = Time.time;
            if (solid != null) solid.SetActive(false);
            Nucleo.Audio.NucleoAudio.Current?.Play("crust_dissolve", WorldBounds.center, 0.7f);
        }

        void Update()
        {
            if (openAt < 0f || roots == null) return;
            float k = Mathf.Clamp01((Time.time - openAt) / CrustEntity.ContractSeconds);
            float e = k * k * (3f - 2f * k);
            roots.Animate(1f - e, 1f - 0.3f * k, 0.02f * (1f - k), Time.time);
            if (k >= 1f) gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 'a' a feeder of the forest heart and 'f' the source of a root plug: a knot of corruption on the floor with a root
    /// running from it, in plain sight, to what it feeds (coiled round the heart, or into the plug). Any purifying wave
    /// that reaches the knot cleans it: the root contracts back into the knot and the knot withers. A cleaned feeder
    /// loosens the heart (<see cref="NodeEntity"/> resists until all are clean); a cleaned source opens its plugs.
    /// </summary>
    public sealed class SourceKnotEntity : RoomEntity
    {
        RootTangle roots;
        float cleanAt = -1f;
        bool done;

        /// <inheritdoc/>
        protected override void Build()
        {
            if (state.Flag(Id)) { gameObject.SetActive(false); return; }
            int s = Id.GetHashCode() & 0x7fffff;
            float hh = Cells.height * 0.5f;
            var knot = new Vector3(0f, -hh + 0.45f, -0.3f);
            var tg = new RootTangle(2);
            // Anchors: short roots from the knot down into the floor around it.
            for (int i = 0; i < 4; i++)
            {
                float dir = i % 2 == 0 ? -1f : 1f, len = 0.8f + 0.5f * Mathf.Abs(ProcMesh.Hash(i, 1, 0, s));
                var end = knot + new Vector3(dir * len, -0.75f, -0.6f + 0.5f * i);
                tg.AddTube(new System.Collections.Generic.List<Vector3> { knot, Vector3.Lerp(knot, end, 0.5f) + Vector3.up * 0.15f, end }, 0.16f, 0.05f, 0, s + i);
            }
            // The feeding root, from the knot to its target: it is what contracts back when the knot is cleaned.
            var target = Target(out float coil);
            if (target.HasValue)
            {
                var t = target.Value - transform.position; t.z = 0.2f;
                var pts = new System.Collections.Generic.List<Vector3>();
                var mid = Vector3.Lerp(knot, t, 0.5f) + Vector3.up * (1.0f + 0.25f * Vector3.Distance(knot, t) * 0.2f);
                for (int k = 0; k <= 14; k++)
                {
                    float q = k / 14f, u = 1f - q;
                    pts.Add(u * u * knot + 2f * u * q * mid + q * q * t);
                }
                if (coil > 0f) // round the heart: a turn and a half of the root gripping it
                    for (int k = 1; k <= 12; k++)
                    {
                        float ang = k / 12f * Mathf.PI * 3f + ProcMesh.Hash(1, 2, 3, s) * 3f;
                        pts.Add(t + new Vector3(Mathf.Cos(ang) * coil, Mathf.Sin(ang) * coil * 0.7f + (k - 6) * 0.12f, Mathf.Sin(ang) * 0.9f - 0.4f));
                    }
                tg.AddTube(pts, 0.2f, 0.09f, 0, s + 31);
            }
            int main = tg.AddTube(new System.Collections.Generic.List<Vector3> { knot, knot + Vector3.up * 0.05f }, 0.05f, 0.05f, 0, s + 40);
            tg.AddBlob(ProcMesh.Rock(s + 50, new Vector3(0.95f, 0.75f, 0.9f), 1, 0.3f), Matrix4x4.TRS(knot, Quaternion.Euler(0f, 0f, 15f * ProcMesh.Hash(3, 4, 5, s)), Vector3.one), main, 0, 1);
            roots = tg;
            Mesh("Knot", tg.Finish("Knot"), kit.root, Vector3.zero).GetComponent<MeshRenderer>().sharedMaterials = new[] { kit.root, kit.rootKnot };
        }

        // World centre of what this knot feeds: the room's heart (feeder) or its nearest plug (source). coil = radius of
        // the grip round a heart, 0 for a plug.
        Vector3? Target(out float coil)
        {
            coil = 0f;
            RoomEntity best = null; float bd = float.MaxValue;
            foreach (var e in room.Entities)
            {
                if (!e.gameObject.activeSelf || e.Kind != (Kind == 'a' ? 'N' : 't')) continue;
                float d = Vector3.Distance(e.WorldBounds.center, transform.position);
                if (d < bd) { bd = d; best = e; }
            }
            if (best == null) return null;
            if (Kind == 'a') coil = Mathf.Max(best.Cells.width, best.Cells.height) * 0.45f;
            return best.WorldBounds.center;
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (cleanAt >= 0f) return;
            float d = Vector3.Distance(WorldBounds.ClosestPoint(at), at);
            if (d > radius) return;
            cleanAt = Time.time - game.WaveTau * Mathf.Log(Mathf.Max(0.001f, 1f - d / radius));
        }

        void Update()
        {
            if (cleanAt < 0f || Time.time < cleanAt) return;
            if (!done)
            {
                done = true;
                state.SetFlag(Id);
                var b = WorldBounds;
                Nucleo.Audio.NucleoAudio.Current?.Play("crust_dissolve", b.center, 0.8f);
                ZoneGame.Current?.Fx.Motes(b, 24, CrustEntity.CleanseMotes, -1.2f, Id.GetHashCode());
                if (Kind == 'f')
                {
                    var flag = WorldLocks.PlugFlag(room.Def);
                    if (flag != null) state.SetFlag(flag);
                    foreach (var e in room.Entities) if (e is PlugEntity p) p.Open();
                }
                Debug.Log($"[Zone] {(Kind == 'a' ? "feeder" : "plug source")} cleaned {Id}");
            }
            float k = Mathf.Clamp01((Time.time - cleanAt) / CrustEntity.ContractSeconds);
            float e2 = k * k * (3f - 2f * k);
            roots.Animate(1f - e2, 1f - 0.4f * k, 0.03f * (1f - k), Time.time);
            if (k >= 1f) gameObject.SetActive(false);
        }
    }
}
