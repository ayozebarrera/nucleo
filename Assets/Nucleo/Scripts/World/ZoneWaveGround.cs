using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The zone wave (design/narrativa/mundo-vivo.md A.2, "El momento de curar una zona"; audit row 6): the cure runs out
    /// of the boss's body ALONG THE GROUND both ways at <c>zoneWave.speed</c> m/s, following the floor up and down steps
    /// (<see cref="GroundFront"/>) and skipping pits, and paints it as it goes: a ragged crest of the zone's light pops up
    /// at the front (each column arrives a little early or late, its own height), leaving tufts of colour on the
    /// ground's top and a stain in the soil under it, which stay a moment and dither out column by column. Sprouts of
    /// light pop up at the front. Never a compass circle. One mesh of pixel quads (palette colours, opaque), one draw
    /// call; <see cref="FxHealWaveDef"/> in fx-materiales.json holds its look.
    /// </summary>
    public sealed class ZoneWaveGround : MonoBehaviour
    {
        struct Col { public float x, y, arrive, crest; public int tuft; public float keep; }
        Col[] cols; Mesh mesh; Material mat; float t, texel, end, z;
        Color crest, paint, deep;
        FxHealWaveDef def;
        Vector3[] verts; Color[] colors;
        Fx fx; FxBitsDef sprout; float sproutEvery, nextSprout; readonly List<(float at, float x, float y)> sprouts = new();

        /// <summary>Starts a wave in <paramref name="room"/> from <paramref name="from"/> (world, the boss's feet),
        /// running <paramref name="speed"/> m/s out to <paramref name="reach"/> m each way, in the colours
        /// <paramref name="heal"/> (crest, paint, deep).</summary>
        public static ZoneWaveGround Spawn(Fx fx, RoomView room, Vector3 from, float speed, float reach, string[] heal, FxHealWaveDef def)
        {
            if (room == null || room.Grid == null || fx == null) return null;
            var go = new GameObject("ZoneWaveGround");
            var w = go.AddComponent<ZoneWaveGround>();
            w.Begin(fx, room, from, Mathf.Max(0.5f, speed), Mathf.Max(1f, reach), heal, def ?? new FxHealWaveDef());
            return w;
        }

        static float H(int i, int k) => Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(i, k, 0, 613));

        void Begin(Fx f, RoomView room, Vector3 from, float speed, float reach, string[] heal, FxHealWaveDef d)
        {
            fx = f; def = d; texel = f.Texel; z = -1.72f; // in front of the rock's front face (RoomView ZFront -1.6)
            heal = heal != null && heal.Length >= 3 ? heal : new[] { "b7df72", "5ea83f", "2b6b35" };
            crest = NucleoPalette.Hex(heal[0]).linear; paint = NucleoPalette.Hex(heal[1]).linear; deep = NucleoPalette.Hex(heal[2]).linear;
            var g = room.Grid;
            var local = room.transform.InverseTransformPoint(from);
            int x0 = Mathf.FloorToInt(local.x), y0 = Mathf.RoundToInt(local.y), cells = Mathf.CeilToInt(reach) + 1;
            float colW = Mathf.Max(1, d.column) * texel;
            int per = Mathf.Max(1, Mathf.RoundToInt(1f / colW));
            var list = new List<Col>();
            int idx = 0;
            foreach (int dir in new[] { -1, 1 })
            {
                var tops = GroundFront.Surfaces(g, x0, y0, dir, cells, d.climb);
                for (int i = 0; i < tops.Length; i++)
                {
                    if (tops[i] == null) continue; // a pit: the wave jumps it
                    int cx = x0 + dir * i;
                    for (int k = 0; k < per; k++, idx++)
                    {
                        if (dir < 0 && i == 0) break; // the start cell once
                        var w = room.transform.TransformPoint(new Vector3(cx + (k + 0.5f) / per, tops[i].Value, 0f));
                        float dist = Mathf.Abs(w.x - from.x);
                        if (dist > reach) continue;
                        list.Add(new Col
                        {
                            x = Mathf.Round(w.x / texel) * texel, y = Mathf.Round(w.y / texel) * texel,
                            arrive = dist / speed + d.jitter * H(idx, 1),
                            crest = Mathf.Lerp(d.crestMin, d.crestMax, H(idx, 2) * H(idx, 2)),
                            tuft = 1 + Mathf.FloorToInt(H(idx, 3) * 3f),
                            keep = H(idx, 4),
                        });
                    }
                }
            }
            cols = list.ToArray();
            end = reach / speed + d.jitter + d.hold + d.fade + 0.1f;
            int n = cols.Length * 3;
            verts = new Vector3[n * 4]; colors = new Color[n * 4];
            var uv = new Vector2[n * 4]; var tris = new int[n * 6];
            for (int q = 0; q < n; q++)
            {
                int b = q * 4, k = q * 6;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(0, 1); uv[b + 3] = new Vector2(1, 1);
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
            }
            mesh = new Mesh { name = "ZoneWaveGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = colors; mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(from.x, from.y, z), new Vector3(reach * 2.2f, 12f, 1f));
            mat = new Material(f.SpriteShader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // sprouts of light at the front: a few rising bits of the crest's colour, now and then
            sprout = new FxBitsDef { kind = "sprout", colors = new[] { heal[0], heal[1] }, count = 2, w = 1, h = 1, sizeJitter = 1, speed = 1.2f, up = 1f, gravity = -1.5f, drag = 1.5f, life = 0.7f, flutter = 0.3f };
            sproutEvery = d.sprouts > 0f ? 1f / d.sprouts : 0f;
            if (sproutEvery > 0f)
                for (float m = sproutEvery * 0.5f; m < reach; m += sproutEvery)
                    foreach (int dir in new[] { -1, 1 })
                    {
                        int near = -1; float best = 1e9f;
                        for (int i = 0; i < cols.Length; i += 4) { float e = Mathf.Abs(cols[i].x - (from.x + dir * m)); if (e < best) { best = e; near = i; } }
                        if (near >= 0 && best < 0.3f) sprouts.Add((cols[near].arrive, cols[near].x, cols[near].y));
                    }
            Debug.Log($"[Vivo] heal wave along the ground: {cols.Length} columns, {sprouts.Count} sprouts, {end:F1} s");
            Refresh();
        }

        void Quad(int q, float x, float y, float w, float h, Color c)
        {
            int b = q * 4;
            var p = new Vector3(x, y, z);
            verts[b] = p; verts[b + 1] = p + new Vector3(w, 0, 0); verts[b + 2] = p + new Vector3(0, h, 0); verts[b + 3] = p + new Vector3(w, h, 0);
            colors[b] = colors[b + 1] = colors[b + 2] = colors[b + 3] = c;
        }

        void Refresh()
        {
            float w = Mathf.Max(1, def.column) * texel;
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                float a = t - c.arrive;
                bool on = a >= 0f;
                // after the hold the paint dithers out, column by column (each its own moment), never a fade
                if (on && a > def.hold && c.keep < (a - def.hold) / Mathf.Max(0.05f, def.fade)) on = false;
                bool crestOn = a >= 0f && a < def.crest;
                // the crest pops up and drops back in two steps
                float ch = crestOn ? Mathf.Round(c.crest * (a < def.crest * 0.5f ? 1f : 0.5f)) * texel : 0f;
                Quad(i * 3, c.x, c.y - def.depth * texel, on ? w : 0f, def.depth * texel, deep);
                Quad(i * 3 + 1, c.x, c.y, on ? w : 0f, c.tuft * texel, paint);
                Quad(i * 3 + 2, c.x, c.y + c.tuft * texel, crestOn ? w : 0f, ch, crest);
            }
            mesh.vertices = verts; mesh.colors = colors;
        }

        void Update()
        {
            t += Time.deltaTime;
            for (int i = sprouts.Count - 1; i >= 0; i--)
                if (t >= sprouts[i].at)
                {
                    fx.Bits(new[] { sprout }, new Vector3(sprouts[i].x, sprouts[i].y + texel * 2f, z - 0.01f), new Vector2(0.1f, 0f), 1f, 1f);
                    sprouts.RemoveAt(i);
                }
            if (t >= end) { Destroy(gameObject); return; }
            Refresh();
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (mat != null) Destroy(mat);
        }
    }
}
