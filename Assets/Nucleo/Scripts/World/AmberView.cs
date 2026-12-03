using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

// Amber on screen (design/sistemas/economia-y-mejoras.md § 2 and § 11.1): the drops that pop out of what gave them and
// fly to the golem, and the chunk of the golem left where it fell. The rules are Nucleo.Gameplay.Amber; values in
// Assets/Nucleo/Data/ambar.json.
namespace Nucleo.World
{
    /// <summary>Drops of amber: small faceted beads of hardened sap that pop out, hang a moment and fly to the golem's
    /// chest. The amount is already counted (Amber.Add); the drops only carry it to the HUD counter.</summary>
    public sealed class AmberDrops
    {
        sealed class Drop { public Transform t; public Vector3 pos, vel, flyFrom, spin; public float age, trailT; public int value; public bool flying; }
        readonly List<Drop> drops = new();
        Mesh mesh;
        Material mat;

        /// <summary>Called along a flying drop's path (a few motes behind it).</summary>
        public Action<Vector3> trail;

        /// <summary>Amber still on its way to the golem.</summary>
        public int InFlight { get; private set; }

        /// <summary>Sets the bead material (emissive amber).</summary>
        public void Init(Material amber)
        {
            mat = amber;
            mesh = ProcMesh.Rock(4242, new Vector3(0.36f, 0.44f, 0.36f), 0, 0.12f); // an icosahedron: a faceted bead
        }

        /// <summary>Pops <paramref name="amount"/> amber out of <paramref name="at"/> as a few drops.</summary>
        public void Spawn(Vector3 at, int amount, AmberConfig c, int seed)
        {
            var parts = Amber.Drops(amount, c.maxDrops);
            for (int i = 0; i < parts.Length; i++)
            {
                float a = Mathf.Lerp(-55f, 55f, parts.Length == 1 ? 0.5f : i / (parts.Length - 1f)) + 12f * ProcMesh.Hash(i, 1, 0, seed);
                var dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                var go = new GameObject("AmberDrop");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                var d = new Drop
                {
                    t = go.transform, pos = at + new Vector3(0f, 0f, -0.6f), value = parts[i],
                    vel = dir * c.dropPop * (0.8f + 0.4f * Mathf.Abs(ProcMesh.Hash(i, 2, 0, seed))),
                    spin = new Vector3(ProcMesh.Hash(i, 3, 0, seed), ProcMesh.Hash(i, 4, 0, seed), ProcMesh.Hash(i, 5, 0, seed)) * 540f,
                    age = -0.04f * i,
                };
                go.transform.position = d.pos;
                drops.Add(d);
                InFlight += d.value;
            }
        }

        /// <summary>Moves the drops; <paramref name="landed"/> gets each one that reaches <paramref name="target"/>
        /// (its value and where it landed).</summary>
        public void Tick(float dt, Vector3 target, AmberConfig c, Action<int, Vector3> landed)
        {
            target.z = -0.6f;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                if (d.t == null) { InFlight -= d.value; drops.RemoveAt(i); continue; }
                d.age += dt;
                if (d.age < 0f) continue;
                if (!d.flying)
                {
                    // pop: a short arc that slows down, then it hangs, turning
                    d.vel.y -= 6f * dt; d.vel *= Mathf.Exp(-2.5f * dt);
                    d.pos += d.vel * dt;
                    if (d.age >= c.dropHang) { d.flying = true; d.flyFrom = d.pos; d.age = 0f; }
                }
                else
                {
                    // flight: accelerates into the chest (ease-in), the target followed as the golem moves
                    float k = Mathf.Clamp01(d.age / Mathf.Max(0.05f, c.dropFlight));
                    d.pos = Vector3.Lerp(d.flyFrom, target, k * k);
                    if (k >= 1f)
                    {
                        UnityEngine.Object.Destroy(d.t.gameObject);
                        drops.RemoveAt(i);
                        InFlight -= d.value;
                        landed?.Invoke(d.value, target);
                        continue;
                    }
                }
                d.t.position = d.pos;
                d.t.Rotate(d.spin * dt, Space.Self);
                if (d.flying && trail != null && (d.trailT -= dt) <= 0f) { d.trailT = 0.04f; trail(d.pos); }
            }
        }

        /// <summary>Removes every drop at once (death: what they carried is already in the chunk).</summary>
        public void Clear()
        {
            foreach (var d in drops) if (d.t != null) UnityEngine.Object.Destroy(d.t.gameObject);
            drops.Clear();
            InFlight = 0;
        }
    }

    /// <summary>"Una lasca del gigante" (economia-y-mejoras.md § 11.1): a chunk of the golem's own stone, cracked, with
    /// the amber it carried glowing inside on a slow beat. One punch breaks it and the amber comes back. A trigger: the
    /// golem walks through it, the punch finds it.</summary>
    public sealed class AmberChunk : MonoBehaviour, IPunchable
    {
        static readonly Color[] Motes = { NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("f5b45c"), NucleoPalette.Hex("fffbe3") };
        ZoneGame game;
        AmberConfig cfg;
        Material glow, stone;
        float moteT;
        bool broken;

        /// <summary>Builds the chunk with its feet at this transform: <paramref name="stoneMat"/> /
        /// <paramref name="stoneDarkMat"/> are the golem's stone, <paramref name="amberMat"/> is copied (its light beats).</summary>
        public void Build(ZoneGame g, AmberConfig c, Material stoneMat, Material stoneDarkMat, Material amberMat, int seed)
        {
            game = g; cfg = c; stone = stoneMat;
            glow = new Material(amberMat);
            // The slab: a broken-off piece of the golem, flat underneath, leaning a little.
            Piece("Slab", ProcMesh.Rock(seed, new Vector3(1.05f, 0.8f, 0.8f), 1, 0.2f, 0.45f), stoneMat, new Vector3(0f, 0.32f, 0f), new Vector3(0f, 10f, -6f));
            Piece("Shard", ProcMesh.Rock(seed + 1, new Vector3(0.5f, 0.42f, 0.45f), 1, 0.25f, 0.4f), stoneDarkMat, new Vector3(0.52f, 0.17f, 0.12f), new Vector3(10f, 30f, 18f));
            Piece("Pebble", ProcMesh.Rock(seed + 2, new Vector3(0.26f, 0.2f, 0.26f), 0, 0.2f, 0.4f), stoneDarkMat, new Vector3(-0.62f, 0.09f, -0.2f), new Vector3(0f, 20f, 0f));
            // The amber inside: faceted lumps breaking out through the cracks of the slab's face and top.
            Piece("Amber0", ProcMesh.Rock(seed + 3, new Vector3(0.42f, 0.5f, 0.36f), 0, 0.15f), glow, new Vector3(-0.14f, 0.46f, -0.5f), new Vector3(0f, 0f, 14f));
            Piece("Amber1", ProcMesh.Rock(seed + 4, new Vector3(0.3f, 0.36f, 0.28f), 0, 0.15f), glow, new Vector3(0.26f, 0.3f, -0.5f), new Vector3(0f, 0f, -20f));
            Piece("Amber2", ProcMesh.Rock(seed + 5, new Vector3(0.28f, 0.4f, 0.26f), 0, 0.15f), glow, new Vector3(0.06f, 0.74f, -0.25f), new Vector3(0f, 0f, 6f));
            transform.localScale = Vector3.one * 1.4f; // about half the golem's height: reads as a piece of it
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.5f, 0f); box.size = new Vector3(1.3f, 1.0f, 1.6f);
        }

        void Piece(string name, Mesh m, Material mat, Vector3 local, Vector3 euler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        void Update()
        {
            if (glow == null || cfg == null) return;
            // The light inside beats slowly, like the golem's chest when full.
            float k = 0.5f - 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / Mathf.Max(0.2f, cfg.chunkBeat));
            glow.SetColor("_Emission", NucleoPalette.Hex("e8913f") * Mathf.Lerp(cfg.chunkGlowMin, cfg.chunkGlowMax, k * k));
            if ((moteT -= Time.deltaTime) <= 0f && game != null && game.Fx != null)
            {
                moteT = 0.45f;
                game.Fx.Motes(new Bounds(transform.position + new Vector3(0f, 0.6f, -0.4f), new Vector3(0.6f, 0.3f, 0.2f)), 2, Motes, -1.2f, Mathf.FloorToInt(Time.time * 10f), 0.5f, 1.1f);
            }
        }

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing)
        {
            if (broken || game == null) return false;
            broken = true;
            game.RecoverAmberChunk(this, facing);
            return true;
        }

        /// <summary>Breaks apart: stone pieces fly off in the punch's direction and the chunk goes.</summary>
        public void Break(int facing)
        {
            int seed = (transform.position.GetHashCode() & 0xffff) + 7;
            for (int i = 0; i < 9; i++)
            {
                var c = new GameObject("ChunkPiece");
                float sz = 0.14f + 0.2f * Mathf.Abs(ProcMesh.Hash(i, 1, 0, seed));
                c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed + i, new Vector3(sz * 1.2f, sz, sz), 0, 0.25f);
                c.AddComponent<MeshRenderer>().sharedMaterial = i < 3 ? glow : stone;
                c.transform.position = transform.position + new Vector3(0.3f * ProcMesh.Hash(i, 2, 0, seed), 0.3f + 0.4f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, seed)), -0.3f);
                c.AddComponent<AmberChunkPiece>().velocity = new Vector3(facing * (1.5f + 3.5f * Mathf.Abs(ProcMesh.Hash(i, 4, 0, seed))), 2f + 4f * Mathf.Abs(ProcMesh.Hash(i, 5, 0, seed)), 0f);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>A piece of the broken chunk: falls, turns, shrinks away.</summary>
    public sealed class AmberChunkPiece : MonoBehaviour
    {
        /// <summary>Current velocity (m/s).</summary>
        public Vector3 velocity;
        float life;

        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            velocity.y -= 18f * dt;
            transform.position += velocity * dt;
            transform.Rotate(velocity.x * 80f * dt, 0f, velocity.y * 50f * dt);
            if (life > 0.5f) transform.localScale *= Mathf.Pow(0.03f, dt);
            if (life > 1.3f) Destroy(gameObject);
        }
    }
}
