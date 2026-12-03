using System;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// LANZAR: one glowing stone in flight. Drives a <see cref="ThrownStone"/> against the solid colliders of the room
    /// and reports where it struck; it sheds a few motes of light as it flies and crumbles at the end. Lives under the
    /// room, so a room change takes it away.
    /// </summary>
    public sealed class StoneShot : MonoBehaviour
    {
        ThrownStone stone;
        LanzarConfig cfg;
        Action<Vector3> struck;
        Fx fx;
        float z, trailAcc;
        static readonly Color[] Glow = { NucleoPalette.Hex("fffbe3"), NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("f5b45c") };

        /// <summary>Starts a stone at <paramref name="origin"/> (world) toward <paramref name="aim"/>.
        /// <paramref name="onStruck"/> gets the world point where it hit something solid.</summary>
        public static StoneShot Throw(Transform parent, LanzarConfig config, Vector3 origin, Vector2 aim, Material mat, Fx fx, Action<Vector3> onStruck)
        {
            var go = new GameObject("ThrownStone");
            go.transform.SetParent(parent, true);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(7, Vector3.one * config.size, 1, 0.25f);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var s = go.AddComponent<StoneShot>();
            s.cfg = config; s.fx = fx; s.struck = onStruck; s.z = origin.z;
            s.stone = new ThrownStone(config, origin, aim);
            return s;
        }

        void Update()
        {
            if (stone == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool hit = stone.Advance(dt, p => Physics.CheckSphere(new Vector3(p.x, p.y, z), cfg.radius, 1, QueryTriggerInteraction.Ignore));
            var at = new Vector3(stone.Position.x, stone.Position.y, z);
            transform.position = at;
            transform.Rotate(0f, 0f, -900f * dt);
            trailAcc += cfg.trailRate * dt;
            if (trailAcc >= 1f && fx != null)
            {
                int n = Mathf.FloorToInt(trailAcc); trailAcc -= n;
                fx.Motes(new Bounds(at, Vector3.one * cfg.size), n, Glow, -1.2f, Time.frameCount, 0.2f, 0.5f);
            }
            if (stone.Alive) return;
            fx?.Motes(new Bounds(at, Vector3.one * (cfg.size * 3f)), 10, Glow, -1.2f, Time.frameCount + 1, 0.6f, 0.8f);
            if (hit) struck?.Invoke(at);
            Destroy(gameObject);
        }
    }
}
