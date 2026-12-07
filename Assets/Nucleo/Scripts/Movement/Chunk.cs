using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>A flying debris chunk: ballistic, spins, shrinks away (a broken wall's rocks, RoomEntities BreakEntity).</summary>
    public sealed class Chunk : MonoBehaviour
    {
        /// <summary>Current velocity (m/s).</summary>
        public Vector3 velocity;
        float life;
        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            velocity.y -= 20f * dt;
            transform.position += velocity * dt;
            transform.Rotate(velocity.x * 60f * dt, 0, velocity.y * 40f * dt);
            if (transform.position.y < 0.15f && velocity.y < 0) { velocity.y *= -0.3f; velocity.x *= 0.6f; transform.position = new Vector3(transform.position.x, 0.15f, transform.position.z); }
            if (life > 1.2f) transform.localScale *= Mathf.Pow(0.02f, dt);
            if (life > 2.2f) Destroy(gameObject);
        }
    }
}
