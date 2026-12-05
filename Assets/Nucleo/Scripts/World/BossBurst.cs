using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The boss's body bursting on the killing blow (docs/enemigos.md, "Entrada, muerte y barreras de los jefes"): shards
    /// of its stone and crystal (ProcMesh rocks and spikes in its own palette, <c>stage.palette</c>) fly out of its centre
    /// and fade, with the node-break flash and a cloud of light motes in its light colour. The boss's own defeat animation
    /// carries on under it.
    /// </summary>
    public sealed class BossBurst : MonoBehaviour
    {
        Vector3 v; Vector3 spin; float life, end, g;

        /// <summary>Bursts at <paramref name="center"/> (world) with <paramref name="s"/>'s palette and counts.</summary>
        public static void Spawn(ZoneGame game, Vector3 center, BossStageDef s)
        {
            s ??= new BossStageDef();
            var p = s.palette != null && s.palette.Length >= 5 ? s.palette : new BossStageDef().palette;
            var stone = game.NewToon(p[0], p[1], p[2], p[3]);
            var glow = game.NewToon(p[1], p[2], p[3], p[4]);
            glow.SetColor("_Emission", NucleoPalette.Hex(p[4]) * 0.9f);
            stone.SetColor("_Emission", NucleoPalette.Hex(p[2]) * 0.35f);
            // the room's corruption grade would grey them out: they are the boss's own colours
            glow.SetFloat("_CorruptImmune", 1f); stone.SetFloat("_CorruptImmune", 1f);
            int n = Mathf.Max(0, s.burstShards);
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / Mathf.Max(1, n) * Mathf.PI * 2f + ProcMesh.Hash(i, 3, 0, 91) * 0.4f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.85f + 0.35f, 0f);
                var go = new GameObject("BossShard");
                go.transform.position = center + dir * s.burstSpread * 0.25f + new Vector3(0f, 0f, -0.4f + 0.3f * ProcMesh.Hash(i, 5, 0, 13));
                bool crystal = i % 3 != 0;
                float size = 0.32f + 0.3f * Mathf.Abs(ProcMesh.Hash(i, 7, 0, 17));
                go.AddComponent<MeshFilter>().sharedMesh = crystal
                    ? ProcMesh.Spike(400 + i, size * 2.2f, size * 0.45f)
                    : ProcMesh.Rock(500 + i, Vector3.one * size * 1.6f, 1, 0.25f);
                go.AddComponent<MeshRenderer>().sharedMaterial = crystal ? glow : stone;
                go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                var b = go.AddComponent<BossBurst>();
                float speed = s.burstSpread * (3.2f + 1.6f * Mathf.Abs(ProcMesh.Hash(i, 9, 0, 23)));
                b.v = dir * speed;
                b.spin = new Vector3(ProcMesh.Hash(i, 1, 0, 3), ProcMesh.Hash(i, 2, 0, 3), ProcMesh.Hash(i, 4, 0, 3)) * 540f;
                b.g = 14f;
                b.end = 1.2f + 0.5f * Mathf.Abs(ProcMesh.Hash(i, 6, 0, 29));
            }
            game.Fx.Play("node-break", center, 2f, false, -1.3f);
            game.Fx.Play("hit-spark", center, 2f, true, -1.35f);
            var light = new[] { NucleoPalette.Hex(p[4]), NucleoPalette.Hex(p[3]), Color.white };
            float r = s.burstSpread;
            game.Fx.Motes(new Bounds(center, new Vector3(r * 2.2f, r * 2f, 0.6f)), s.burstMotes, light, -1.25f, 41, 1.6f, 1.2f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            v.y -= g * dt;
            v *= 1f - Mathf.Min(1f, 1.2f * dt);
            transform.position += v * dt;
            transform.Rotate(spin * dt, Space.Self);
            float k = life / end;
            if (k > 0.55f) transform.localScale = Vector3.one * Mathf.Max(0f, 1f - (k - 0.55f) / 0.45f);
            if (life >= end) Destroy(gameObject);
        }
    }
}
