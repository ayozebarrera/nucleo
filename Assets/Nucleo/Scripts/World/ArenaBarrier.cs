using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// One door of a boss arena sealed by corrupted stone (docs/enemigos.md, "Entrada, muerte y barreras de los jefes"):
    /// Kenney <c>rock_tall</c> bars (CC0) in the zone's rock, with violet corruption crystals (ProcMesh, the crusts'
    /// material) at their feet and tips. A side door grows bars up out of its floor; a shaft (a door in the floor or the
    /// ceiling) closes with teeth that grow out of both walls and meet in the middle. The bars slam up in
    /// <c>barrierRise</c> s (dust, a slam, a small shake) and sink back in <c>barrierSink</c> s. Whether it is shut is
    /// decided by <see cref="ArenaBarrierRules"/>; this only shows it and owns the collider (on only while shut).
    /// </summary>
    public sealed class ArenaBarrier : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 full, float delay)> bars = new();
        BoxCollider solid;
        ZoneGame game;
        Rect area;
        char side;
        float rise = 0.28f, sink = 0.7f, k, target, slamT = -1f;
        bool slammed = true;

        /// <summary>The barrier's cells (room space): the door and one cell inwards.</summary>
        public Rect Area => area;
        /// <summary>True while it blocks (shut or rising).</summary>
        public bool Shut => target > 0f;

        /// <summary>The rect a barrier fills for door <paramref name="digit"/>: the door's cells and one cell inwards (a
        /// shaft: the door's row and two rows inwards, up to the room's floor).</summary>
        public static Rect AreaFor(RoomGrid g, char digit, out char side)
        {
            var r = RoomGrid.Bounds(g.Cells(c => c == digit));
            side = g.DoorSide(digit);
            if (side == 'L') r.xMax += 1;
            if (side == 'R') r.xMin -= 1;
            if (side == 'B') r.yMax += 2;
            if (side == 'T') r.yMin -= 1;
            return r;
        }

        /// <summary>Builds the bars for <paramref name="r"/> (room space) on edge <paramref name="doorSide"/>, open.</summary>
        public void Build(ZoneGame g, RoomView room, RoomKit kit, Rect r, char doorSide, int seed, BossStageDef stage)
        {
            game = g; area = r; side = doorSide;
            rise = Mathf.Max(0.05f, stage?.barrierRise ?? 0.28f); sink = Mathf.Max(0.05f, stage?.barrierSink ?? 0.7f);
            transform.SetParent(room.transform, false);
            transform.localPosition = Vector3.zero;
            var col = new GameObject("Solid");
            col.transform.SetParent(transform, false);
            col.transform.localPosition = new Vector3(r.center.x, r.center.y, 0.5f);
            solid = col.AddComponent<BoxCollider>();
            solid.size = new Vector3(r.width, r.height, 3f);
            solid.enabled = false;
            var stone = kit.rock != null ? kit.rock : kit.rockDark;
            // the corruption's crystals, a step brighter than the crusts' gem so they glow against the dark doorway
            var gem = g.NewToon("4a2156", "6b2d78", "9c3c9e", "d055c9");
            gem.SetColor("_Emission", NucleoPalette.Hex("6b2d78") * 0.7f);
            gem.SetFloat("_CorruptImmune", 1f);
            string[] tall = { "rock_tallA", "rock_tallB", "rock_tallC" };
            if (side == 'L' || side == 'R')
            {
                // bars up out of the floor across the doorway, staggered in depth; the inner one a little lower
                float[] xs = { 0.22f, 0.55f, 0.85f }, zs = { 0.55f, -0.15f, 0.35f }, hs = { 1.12f, 1.2f, 0.92f };
                for (int i = 0; i < 3; i++)
                {
                    float x = side == 'L' ? r.xMin + xs[i] * r.width : r.xMax - xs[i] * r.width;
                    float h = r.height * hs[i];
                    var bar = Bar(room, tall[(seed + i) % 3], new Vector3(x, r.yMin - 0.15f, zs[i]), h, 25f + 70f * i + seed * 13f, stone);
                    if (bar == null) continue;
                    // corruption crystals jutting out of the bar towards the camera (they make the bars read as the
                    // corruption's, not as the room's rock): one low, one high, one at the tip
                    float lean = side == 'L' ? 1f : -1f;
                    Crystal(bar, seed * 7 + i, new Vector3(x + 0.15f * lean, r.yMin + 0.35f * h, -0.9f), 0.85f + 0.15f * i, -30f * lean + 14f * i, gem);
                    Crystal(bar, seed * 7 + i + 31, new Vector3(x - 0.12f * lean, r.yMin + 0.62f * h, -0.85f), 0.6f, 28f * lean, gem);
                    Crystal(bar, seed * 7 + i + 57, new Vector3(x, r.yMin + 0.92f * h, -0.7f), 0.5f, 8f * lean - 10f * i, gem);
                    bars.Add((bar, bar.localScale, 0.05f * i));
                }
                // a clutch of corruption at the foot of the bars
                var foot = new GameObject("Foot").transform;
                foot.SetParent(transform, false);
                foot.localPosition = new Vector3(r.center.x, r.yMin - 0.05f, -0.45f);
                var cluster = new GameObject("Crystals");
                cluster.transform.SetParent(foot, false);
                cluster.AddComponent<MeshFilter>().sharedMesh = ProcMesh.CrystalCluster(seed * 3 + 5, 0.9f, 3);
                cluster.AddComponent<MeshRenderer>().sharedMaterial = gem;
                bars.Add((foot, Vector3.one, 0.1f));
            }
            else
            {
                // a shaft: teeth grow out of both walls and meet in the middle, two rows near the room's floor (B) or
                // ceiling (T)
                float y0 = side == 'B' ? r.yMax - 0.45f : r.yMin + 0.45f, dy = side == 'B' ? -0.85f : 0.85f;
                for (int row = 0; row < 2; row++)
                    for (int s = 0; s < 2; s++)
                    {
                        int dir = s == 0 ? 1 : -1; // grows to the right from the left wall, to the left from the right wall
                        float x = s == 0 ? r.xMin - 0.25f : r.xMax + 0.25f;
                        float len = r.width * (row == 0 ? 0.62f : 0.56f);
                        var bar = Bar(room, tall[(seed + row * 2 + s) % 3], new Vector3(x, y0 + dy * row + 0.12f * s, row == 0 ? 0.2f : -0.3f), len, 40f * s + 15f * row, stone);
                        if (bar == null) continue;
                        bar.localRotation = Quaternion.Euler(0f, 0f, -90f * dir) * bar.localRotation;
                        float tip = s == 0 ? r.xMin + len * 0.75f : r.xMax - len * 0.75f, y = y0 + dy * row + 0.12f * s;
                        Crystal(bar, seed * 11 + row * 2 + s, new Vector3(tip, y + 0.25f, -0.9f), 0.7f, -dir * 35f, gem);
                        Crystal(bar, seed * 11 + row * 2 + s + 41, new Vector3(Mathf.Lerp(x, tip, 0.4f), y - 0.2f, -0.85f), 0.5f, 180f + dir * 25f, gem);
                        bars.Add((bar, bar.localScale, 0.04f * (row * 2 + s)));
                    }
            }
            foreach (var b in bars) b.t.localScale = Grown(b.full, 0f);
            SetVisible(false);
        }

        Transform Bar(RoomView room, string model, Vector3 at, float height, float yaw, Material mat)
        {
            var go = room.PutNamedModel(model, at, height, yaw, mat);
            if (go == null) return null;
            go.transform.SetParent(transform, true);
            go.name = "Bar";
            return go.transform;
        }

        // A crystal at room-space point <paramref name="at"/> tilted <paramref name="tilt"/> degrees in the picture's plane,
        // a child of the bar (so it grows and sinks with it) placed while the bar is at full size.
        static void Crystal(Transform bar, int seed, Vector3 at, float length, float tilt, Material mat)
        {
            var c = new GameObject("Crystal");
            var parent = bar.parent;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = at;
            c.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            c.transform.SetParent(bar, true);
            c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(seed, length, length * 0.22f);
            c.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // How a bar looks at growth k (0 hidden in the floor or wall, 1 full): it grows along its own length (its
        // model's y), a little fatter early so it reads as pushing out of the rock.
        static Vector3 Grown(Vector3 full, float k) => new(full.x * Mathf.Lerp(0.6f, 1f, k), full.y * Mathf.Max(0.001f, k), full.z * Mathf.Lerp(0.6f, 1f, k));

        void SetVisible(bool on) { foreach (var b in bars) if (b.t != null) b.t.gameObject.SetActive(on); }

        /// <summary>Shuts (true) or opens it. Shutting: the collider at once (the rules keep the hero out of a shutting
        /// doorway), the bars slam up. Opening: the collider off at once, the bars sink.</summary>
        public void Set(bool shut, bool instant = false)
        {
            float to = shut ? 1f : 0f;
            if (Mathf.Approximately(to, target) && !instant) return;
            target = to;
            if (solid != null) solid.enabled = shut;
            if (instant) { k = to; Apply(); return; }
            var at = transform.TransformPoint(new Vector3(area.center.x, side == 'L' || side == 'R' ? area.yMin : area.center.y, 0f));
            if (shut)
            {
                SetVisible(true);
                slammed = false; slamT = 0f;
                Nucleo.Audio.NucleoAudio.Current?.Play("barrier_slam", at, 0.9f);
                game?.Fx.Play("dust-poof", at, 1.2f, side == 'R', -1.1f);
            }
            else
            {
                Nucleo.Audio.NucleoAudio.Current?.Play("barrier_open", at, 0.8f);
                game?.Fx.Play("dust-poof", at, 1f, side == 'L', -1.1f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (slamT >= 0f) slamT += dt;
            float prev = k;
            k = Mathf.MoveTowards(k, target, dt / (target > k ? rise : sink));
            if (!Mathf.Approximately(prev, k) || slamT >= 0f) Apply();
            if (!slammed && k >= 1f)
            {
                slammed = true;
                var at = transform.TransformPoint(new Vector3(area.center.x, area.center.y, 0f));
                game?.Shake(0.18f);
                game?.Fx.Play("hit-spark", at, 1.1f, side == 'L', -1.3f);
            }
            if (k <= 0f && target <= 0f && prev > 0f) SetVisible(false);
        }

        void Apply()
        {
            foreach (var b in bars)
            {
                if (b.t == null) continue;
                float l = Mathf.Clamp01((k - b.delay) / Mathf.Max(0.05f, 1f - b.delay));
                // shutting: ease-out with a small overshoot (the slam); opening: ease-in back into the rock
                const float c1 = 1.1f, c3 = c1 + 1f;
                float e = target > 0f ? 1f + c3 * Mathf.Pow(l - 1f, 3f) + c1 * Mathf.Pow(l - 1f, 2f) : l * l;
                b.t.localScale = Grown(b.full, Mathf.Max(0f, e));
            }
        }
    }
}
