using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Fog banks of a room drifting slowly sideways and wrapping around (design/concepto.md: particles).</summary>
    public sealed class FogDrift : MonoBehaviour
    {
        float width;
        readonly List<(Transform t, float speed)> banks = new();

        /// <summary>Extra drift (m/s, signed) every bank takes now: a gust (WorldMotion, Cornisa). 0 at rest.</summary>
        public static float Push;

        /// <summary>Collects the child banks; <paramref name="roomWidth"/> is where they wrap.</summary>
        public void Init(float roomWidth)
        {
            width = roomWidth;
            int i = 0;
            foreach (Transform c in transform) banks.Add((c, (0.25f + 0.2f * (i++ % 3)) * (i % 2 == 0 ? 1f : -0.7f)));
        }

        void Update()
        {
            foreach (var (t, speed) in banks)
            {
                var p = t.localPosition;
                p.x += (speed + Push) * Time.deltaTime;
                if (p.x > width + 6f) p.x = -6f;
                if (p.x < -6f) p.x = width + 6f;
                t.localPosition = p;
            }
        }
    }

    /// <summary>Water drips falling from ceiling spots at random intervals, with a tiny splash where they land.</summary>
    public sealed class Drips : MonoBehaviour
    {
        List<Vector2> sources;
        Material mat;
        float next;
        System.Random rng;
        readonly List<(Transform t, float vy, float floorY)> live = new();
        static Mesh drop;
        System.Func<float, float, float> floorBelow; // room space: top of the first solid cell under a point

        /// <summary>Drip spots (room space) and the drop material.</summary>
        public void Init(List<Vector2> spots, Material m, int seed, System.Func<float, float, float> floorBelow = null)
        {
            sources = spots; mat = m; rng = new System.Random(seed); this.floorBelow = floorBelow;
            if (drop == null)
            {
                drop = new Mesh { name = "Drop" };
                drop.vertices = new[] { new Vector3(-0.03f, -0.12f, 0), new Vector3(0.03f, -0.12f, 0), new Vector3(-0.03f, 0.12f, 0), new Vector3(0.03f, 0.12f, 0) };
                drop.uv = new[] { new Vector2(0.35f, 0), new Vector2(0.65f, 0), new Vector2(0.35f, 1), new Vector2(0.65f, 1) };
                drop.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            }
        }

        /// <summary>Drops from now on are drawn with <paramref name="m"/> (mundo-vivo.md A.5: clear drops in the camp).</summary>
        public void SetMaterial(Material m) { if (m != null) mat = m; }

        /// <summary>Raised when a drop lands (world point), for the drip sound.</summary>
        public static event System.Action<Vector3> Landed;

        void Update()
        {
            if (sources == null || sources.Count == 0) return;
            next -= Time.deltaTime;
            if (next <= 0f)
            {
                next = 0.5f + (float)rng.NextDouble() * 1.8f;
                var s = sources[rng.Next(sources.Count)];
                var go = new GameObject("Drop");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(s.x + (float)rng.NextDouble() * 0.6f - 0.3f, s.y, (float)rng.NextDouble() * 2f - 1f);
                go.AddComponent<MeshFilter>().sharedMesh = drop;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                var lp = go.transform.localPosition;
                float floor = floorBelow != null
                    ? transform.TransformPoint(new Vector3(lp.x, floorBelow(lp.x, lp.y), lp.z)).y
                    : Physics.Raycast(go.transform.position, Vector3.down, out RaycastHit hit, 40f, 1, QueryTriggerInteraction.Ignore) ? hit.point.y : go.transform.position.y - 20f;
                live.Add((go.transform, 0f, floor));
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var (t, vy, floorY) = live[i];
                vy -= 14f * Time.deltaTime;
                var p = t.position; p.y += vy * Time.deltaTime; t.position = p;
                if (p.y <= floorY + 0.05f) { Landed?.Invoke(p); Destroy(t.gameObject); live.RemoveAt(i); }
                else live[i] = (t, vy, floorY);
            }
        }
    }
}
