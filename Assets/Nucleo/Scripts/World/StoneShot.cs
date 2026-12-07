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
            var s = Hold(parent, config, () => origin, origin.z, mat, fx);
            s.Launch(aim, onStruck);
            return s;
        }

        /// <summary>A stone held in the fist during the throw's wind-up (roadmap 0g): it rides <paramref name="hand"/>
        /// (world point, read after the pose is drawn; drawn in the fist, in front of the body) until <see cref="Launch"/>,
        /// which sends it from there along the play plane <paramref name="planeZ"/>.</summary>
        public static StoneShot Hold(Transform parent, LanzarConfig config, Func<Vector3> hand, float planeZ, Material mat, Fx fx)
        {
            var go = new GameObject("ThrownStone");
            go.transform.SetParent(parent, true);
            go.transform.position = hand();
            go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(7, Vector3.one * config.size, 1, 0.25f);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            // A glowing stone casts no shadow: held in the fist beside a lamp it threw a black blob over the golem's legs.
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s = go.AddComponent<StoneShot>();
            s.cfg = config; s.fx = fx; s.hand = hand; s.z = planeZ;
            return s;
        }

        /// <summary>Lets go of a held stone from where the fist is now, toward <paramref name="aim"/>.</summary>
        public void Launch(Vector2 aim, Action<Vector3> onStruck)
        {
            var origin = hand != null ? hand() : transform.position;
            origin.z = z;
            hand = null; releaseT = -1f;
            transform.position = origin;
            struck = onStruck;
            stone = new ThrownStone(cfg, origin, aim);
            launched?.Invoke(origin);
        }

        /// <summary>Lets go after <paramref name="seconds"/>, read in LateUpdate so the fist is where this frame's pose
        /// put it; <paramref name="onLaunched"/> gets the release point (the flash and the whoosh).</summary>
        public void LaunchIn(float seconds, Vector2 aim, Action<Vector3> onStruck, Action<Vector3> onLaunched)
        {
            releaseT = Mathf.Max(0f, seconds); releaseAim = aim; struck = onStruck; launched = onLaunched;
        }

        Func<Vector3> hand;
        Action<Vector3> launched;
        float releaseT = -1f;
        Vector2 releaseAim;

        void LateUpdate()
        {
            if (hand == null) return;
            transform.position = hand();
            if (releaseT < 0f) return;
            releaseT -= Time.deltaTime;
            if (releaseT <= 0f) Launch(releaseAim, struck);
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
