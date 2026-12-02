using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// The pieces an enemy bursts into when defeated (Enemy.Burst): dark violet crystal shards and a few chunks of the
    /// living body, thrown up and out, spinning, falling and shrinking away in under a second. Each piece has its own
    /// shape, size and spin (never a spray of clones).
    /// Budget: 8-12 pieces, one draw call each, alive ~0.8 s; meshes are destroyed with them.
    /// </summary>
    public sealed class EnemyShards : MonoBehaviour
    {
        const float Gravity = 16f;
        Vector3 vel, spinAxis;
        float spin, life, t;
        Vector3 scale0;
        Mesh mesh;

        /// <summary>Throws the pieces from <paramref name="area"/>. <paramref name="size"/> (m) scales their count, size and speed.</summary>
        public static void Spawn(Transform parent, Bounds area, Material crystal, Material living, int seed, float size)
        {
            int crystals = Mathf.Clamp(Mathf.RoundToInt(5f + 2.5f * size), 6, 10);
            int chunks = living != null ? Mathf.Clamp(Mathf.RoundToInt(1f + 1.5f * size), 2, 4) : 0;
            for (int i = 0; i < crystals + chunks; i++)
            {
                bool isCrystal = i < crystals;
                float h1 = ProcMesh.Hash(seed, i, 1, 53), h2 = ProcMesh.Hash(seed, i, 2, 53), h3 = Mathf.Abs(ProcMesh.Hash(seed, i, 3, 53));
                var go = new GameObject(isCrystal ? "Shard" : "Chunk");
                go.transform.SetParent(parent, true);
                var p = area.center + new Vector3(h1 * area.extents.x * 0.6f, h2 * area.extents.y * 0.5f, 0f);
                go.transform.position = new Vector3(p.x, p.y, -0.3f); // just in front of the body's plane
                var s = go.AddComponent<EnemyShards>();
                float len = (isCrystal ? 0.16f : 0.12f) * (0.7f + 0.9f * h3) * Mathf.Clamp(size, 0.8f, 2f);
                s.mesh = isCrystal ? ProcMesh.Spike(seed * 7 + i, len, len * 0.32f)
                                   : ProcMesh.Rock(seed * 7 + i, new Vector3(len, len * 0.8f, len), 0, 0.3f);
                go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = isCrystal ? crystal : living;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // a fan upwards: spread round the circle but biased up, faster for the small crystal splinters
                float a = (i + 0.5f * h1) / (crystals + chunks) * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0.6f + 0.6f * Mathf.Abs(Mathf.Sin(a)), 0f).normalized;
                float speed = (isCrystal ? 5.5f : 3.8f) * (0.7f + 0.5f * h3) * Mathf.Clamp(size, 0.9f, 1.6f);
                s.vel = dir * speed;
                s.spinAxis = new Vector3(h2, h1, 1f).normalized;
                s.spin = (isCrystal ? 720f : 420f) * (h1 >= 0f ? 1f : -1f) * (0.6f + 0.6f * h3);
                s.life = 0.55f + 0.35f * h3;
                go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                s.scale0 = go.transform.localScale;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            vel.y -= Gravity * dt;
            transform.position += vel * dt;
            transform.Rotate(spinAxis, spin * dt, Space.World);
            float k = Mathf.Clamp01((t - life * 0.55f) / (life * 0.45f)); // full size, then shrinks to nothing
            transform.localScale = scale0 * (1f - k);
            if (t >= life) Destroy(gameObject);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
