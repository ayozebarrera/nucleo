using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// The few pieces an enemy's body breaks into at the end of its death (Enemy.Break, audit row 7): dark violet crystal
    /// shards and chunks of the living body, thrown up and away from the blow, spinning, falling with weight, bouncing
    /// once on the floor and blinking out (whole on/off steps; never shrunk). Each piece has its own shape, size and spin
    /// (never a spray of clones). Budget: 3-6 pieces (fx-materiales.json enemyDeath), one draw call each, alive only the
    /// death's last phase; meshes are destroyed with them.
    /// </summary>
    public sealed class EnemyShards : MonoBehaviour
    {
        const float Gravity = 22f;
        Vector3 vel, spinAxis;
        float spin, life, t, floorY;
        Mesh mesh;
        Renderer rend;

        /// <summary>Throws <paramref name="pieces"/> pieces from <paramref name="area"/>, a third of them (at least one)
        /// chunks of <paramref name="living"/>. <paramref name="size"/> (m) scales them and their speed; they land on
        /// <paramref name="floor"/>, last <paramref name="seconds"/> and lean to <paramref name="away"/> (±1).</summary>
        public static void Spawn(Transform parent, Bounds area, Material crystal, Material living, int seed, float size, int pieces, float floor, float seconds, float away)
        {
            int chunks = living != null ? Mathf.Max(1, pieces / 3) : 0;
            for (int i = 0; i < pieces; i++)
            {
                bool isCrystal = i >= chunks;
                float h1 = ProcMesh.Hash(seed, i, 1, 53), h2 = ProcMesh.Hash(seed, i, 2, 53), h3 = Mathf.Abs(ProcMesh.Hash(seed, i, 3, 53));
                var go = new GameObject(isCrystal ? "Shard" : "Chunk");
                go.transform.SetParent(parent, true);
                var p = area.center + new Vector3(h1 * area.extents.x * 0.6f, h2 * area.extents.y * 0.4f, 0f);
                go.transform.position = new Vector3(p.x, p.y, -0.3f); // just in front of the body's plane
                var s = go.AddComponent<EnemyShards>();
                float len = (isCrystal ? 0.2f : 0.17f) * (0.7f + 0.9f * h3) * Mathf.Clamp(size, 0.8f, 2f);
                s.mesh = isCrystal ? ProcMesh.Spike(seed * 7 + i, len, len * 0.34f)
                                   : ProcMesh.Rock(seed * 7 + i, new Vector3(len, len * 0.8f, len), 0, 0.3f);
                go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = isCrystal ? crystal : living;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                s.rend = r;
                // up and mostly away from the blow, each its own angle (no even fan)
                float a = Mathf.Lerp(0.35f, 1.35f, Mathf.Abs(h2)) + (i % 2 == 0 ? 0f : 0.3f * h1);
                float side = i % 4 == 3 ? -away : away;
                var dir = new Vector3(side * Mathf.Cos(a), Mathf.Sin(a), 0f);
                float speed = (isCrystal ? 5f : 3.6f) * (0.7f + 0.5f * h3) * Mathf.Clamp(size, 0.9f, 1.5f);
                s.vel = dir * speed;
                s.spinAxis = new Vector3(h2, h1, 1f).normalized;
                s.spin = (isCrystal ? 720f : 420f) * (h1 >= 0f ? 1f : -1f) * (0.6f + 0.6f * h3);
                s.life = Mathf.Max(0.05f, seconds * (0.8f + 0.2f * h3));
                s.floorY = floor;
                go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            vel.y -= Gravity * dt;
            var p = transform.position + vel * dt;
            if (p.y < floorY && vel.y < 0f) { p.y = floorY; vel.y = -vel.y * 0.3f; vel.x *= 0.5f; spin *= 0.4f; } // lands with weight
            transform.position = p;
            transform.Rotate(spinAxis, spin * dt, Space.World);
            // the last third blinks out in whole steps (the size never changes)
            float k = t / life;
            if (rend != null) rend.enabled = k < 0.66f || ((int)(t * 30f) % 2) == 0;
            if (t >= life) Destroy(gameObject);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
