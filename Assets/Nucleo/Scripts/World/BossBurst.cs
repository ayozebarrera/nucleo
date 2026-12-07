using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>A boss whose body goes in the burst itself (La Sombra): told on the death beat's burst frame, after the
    /// burst has taken its materials.</summary>
    public interface IBossBurstBody
    {
        /// <summary>The burst frame: the body comes apart now.</summary>
        void OnBodyBurst();
    }

    /// <summary>
    /// The boss's body bursting on the killing blow (docs/enemigos.md, "Entrada, muerte y barreras de los jefes").
    /// The main event is the original lilac explosion (developer feedback 2026-12-06, "me gustaba más antes, con la
    /// explosión lila"): the node-break sheet in its own colours with its bright centre, shards of the boss's stone and
    /// crystal (ProcMesh rocks and spikes in its palette, <c>stage.palette</c>) flying out of its centre, the hit spark
    /// and a cloud of light motes in its light colour, with a short shake and hit-stop. Under it, as a subtle layer, a few
    /// heavy fragments in the boss's own material (its stage's <c>deathMaterial</c>, fx-materiales.json, scaled by
    /// <c>bossDeath</c>) fall, bounce on the arena floor, settle and crumble into the material's bits; the serpent's
    /// crystal plunges into the lake, the Capataz's slag cools. The boss's own defeat animation carries on under it.
    /// </summary>
    public sealed class BossBurst : MonoBehaviour
    {
        Vector3 v; Vector3 spin; float life, end, g, floorY = float.NaN, waterY = float.NaN, bounce, blink, coolAt = -1f;
        bool resting, plunged, crumbles, shard;
        Material cold;
        Renderer rend;
        Mesh mesh;
        ZoneGame game;
        FxDeathDef def;
        string material;

        /// <summary>Bursts at <paramref name="center"/> (world) in <paramref name="s"/>'s material and palette.
        /// <paramref name="boss"/> lends its own materials to the fragments; they land on <paramref name="floor"/> or
        /// plunge into the water at <paramref name="water"/> (NaN: none).</summary>
        public static void Spawn(ZoneGame game, Vector3 center, BossStageDef s, GameObject boss = null, float floor = float.NaN, float water = float.NaN)
        {
            s ??= new BossStageDef();
            var cfg = game.Fx.Materials;
            var mdef = cfg.Material(s.deathMaterial);
            if (mdef?.death == null) { Debug.LogWarning($"[BossBurst] no death material '{s.deathMaterial}', using derrumbe"); mdef = cfg.Material("derrumbe"); }
            var d = mdef?.death ?? new FxDeathDef();
            string matId = mdef?.id ?? "derrumbe";
            var p = s.palette != null && s.palette.Length >= 5 ? s.palette : new BossStageDef().palette;

            // the fragments' materials: the boss's own toon materials (its stone, bark, crystal), else the material's ramp
            var own = new List<Material>();
            if (d.ownMaterials && boss != null)
                foreach (var r in boss.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.shader != null && m.shader.name.Contains("Toon") && !own.Contains(m)
                            && (!m.HasProperty("_HullWidth") || m.GetFloat("_HullWidth") <= 0f) && (!m.HasProperty("_AlphaClip") || m.GetFloat("_AlphaClip") < 0.5f))
                            own.Add(m);
            if (own.Count > 3) own.RemoveRange(3, own.Count - 3);
            var t = d.toon != null && d.toon.Length >= 4 ? d.toon : new FxDeathDef().toon;
            var ramp = game.NewToon(t[0], t[1], t[2], t[3]);
            ramp.SetFloat("_CorruptImmune", 1f);
            Material hot = null;
            if (d.hot != null && d.hot.Length >= 4)
            {
                hot = game.NewToon(d.hot[0], d.hot[1], d.hot[2], d.hot[3]);
                if (!string.IsNullOrEmpty(d.hotEmission)) hot.SetColor("_Emission", NucleoPalette.Hex(d.hotEmission) * 0.8f);
                hot.SetFloat("_CorruptImmune", 1f);
            }

            var bd = cfg.bossDeath ?? new FxBossDeathDef();

            // the lilac explosion (the original burst): shards of the boss's stone and glowing crystal out of its centre
            var stone = game.NewToon(p[0], p[1], p[2], p[3]);
            var glow = game.NewToon(p[1], p[2], p[3], p[4]);
            glow.SetColor("_Emission", NucleoPalette.Hex(p[4]) * 0.9f);
            stone.SetColor("_Emission", NucleoPalette.Hex(p[2]) * 0.35f);
            // the room's corruption grade would grey them out: they are the boss's own colours
            glow.SetFloat("_CorruptImmune", 1f); stone.SetFloat("_CorruptImmune", 1f);
            int ns = Mathf.Max(0, s.burstShards);
            for (int i = 0; i < ns; i++)
            {
                float a = (i + 0.5f) / Mathf.Max(1, ns) * Mathf.PI * 2f + ProcMesh.Hash(i, 3, 0, 91) * 0.4f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.85f + 0.35f, 0f);
                var go = new GameObject("BossShard");
                go.transform.position = center + dir * s.burstSpread * 0.25f + new Vector3(0f, 0f, -0.4f + 0.3f * ProcMesh.Hash(i, 5, 0, 13));
                bool crystal = i % 3 != 0;
                float size = 0.32f + 0.3f * Mathf.Abs(ProcMesh.Hash(i, 7, 0, 17));
                var b = go.AddComponent<BossBurst>();
                b.mesh = crystal ? ProcMesh.Spike(400 + i, size * 2.2f, size * 0.45f) : ProcMesh.Rock(500 + i, Vector3.one * size * 1.6f, 1, 0.25f);
                go.AddComponent<MeshFilter>().sharedMesh = b.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = crystal ? glow : stone;
                go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                float speed = s.burstSpread * (3.2f + 1.6f * Mathf.Abs(ProcMesh.Hash(i, 9, 0, 23)));
                b.v = dir * speed;
                b.spin = new Vector3(ProcMesh.Hash(i, 1, 0, 3), ProcMesh.Hash(i, 2, 0, 3), ProcMesh.Hash(i, 4, 0, 3)) * 540f;
                b.g = 14f;
                b.end = 1.2f + 0.5f * Mathf.Abs(ProcMesh.Hash(i, 6, 0, 29));
                b.shard = true;
            }
            game.Fx.Play("node-break", center, 2f, false, -1.3f, ownColours: true);
            game.Fx.Play("hit-spark", center, 2f, true, -1.35f, ownColours: true);
            game.Shake(bd.shake);
            if (bd.hitStop > 0f) game.HitStop(bd.hitStop);

            // under it, subtle: a few heavy fragments of the boss's material that fall, bounce and crumble
            float spread = s.burstSpread;
            int n = Mathf.Clamp(Mathf.RoundToInt(d.count * Mathf.Clamp01(bd.debris)), 0, 18);
            for (int i = 0; i < n; i++)
            {
                float h1 = ProcMesh.Hash(i, 3, 0, 91), h2 = Mathf.Abs(ProcMesh.Hash(i, 5, 0, 13)), h3 = Mathf.Abs(ProcMesh.Hash(i, 7, 0, 17)), h4 = ProcMesh.Hash(i, 9, 0, 23);
                // out of the body, each its own way: mostly up and to the sides, the heavy ones lower (no even ring)
                float a = Mathf.Lerp(0.25f, 2.9f, (h1 + 1f) * 0.5f);
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.25f, 0f).normalized;
                float size = d.size * bd.debrisSize * (0.6f + 0.8f * h3);
                var go = new GameObject("BossFragment");
                go.transform.position = center + new Vector3(h4 * spread * 0.35f, (h2 - 0.4f) * spread * 0.4f, -0.4f + 0.3f * h2);
                var b = go.AddComponent<BossBurst>();
                b.mesh = d.shape switch
                {
                    "slab" => ProcMesh.Rock(500 + i, new Vector3(size * 1.7f, size * 0.45f, size * 0.4f), 1, 0.3f),
                    "spike" => ProcMesh.Spike(400 + i, size * 2.2f, size * 0.42f),
                    "blob" => ProcMesh.Rock(600 + i, new Vector3(size * 1.3f, size * 0.75f, size), 1, 0.45f),
                    _ => ProcMesh.Rock(700 + i, new Vector3(size * 1.2f, size, size), 1, 0.28f),
                };
                go.AddComponent<MeshFilter>().sharedMesh = b.mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.sharedMaterial = hot != null ? hot : own.Count > 0 && i % 4 != 3 ? own[i % own.Count] : ramp;
                b.rend = mr;
                b.cold = hot != null ? (own.Count > 0 ? own[i % own.Count] : ramp) : null;
                b.coolAt = hot != null ? d.coolAt * (0.8f + 0.6f * h3) : -1f;
                go.transform.rotation = Quaternion.Euler(30f * h4, 40f * h1, a * Mathf.Rad2Deg - 90f);
                // heavier pieces fly slower
                float speed = d.speed * bd.debrisSpeed * (spread / 2.2f) * (0.55f + 0.7f * (1f - h3 * 0.6f)) * (0.8f + 0.4f * h2);
                b.v = dir * speed;
                b.spin = new Vector3(h1, ProcMesh.Hash(i, 2, 0, 3), h4) * (d.shape == "spike" ? 520f : 300f);
                b.g = d.gravity;
                b.bounce = d.bounce;
                b.end = d.life * (0.8f + 0.35f * h2);
                b.blink = Mathf.Clamp(d.blink, 0.05f, b.end * 0.5f);
                b.floorY = floor; b.waterY = d.sinks ? water : float.NaN;
                b.game = game; b.def = d; b.material = matId; b.crumbles = i % 3 == 0;
            }
            game.Fx.Burst(matId, new Vector3(center.x, center.y, -1.3f), spread, floor, d.sinks ? water : float.NaN, Mathf.Clamp01(bd.bits));
            var light = new[] { NucleoPalette.Hex(p[4]), NucleoPalette.Hex(p[3]), Color.white };
            game.Fx.Motes(new Bounds(center, new Vector3(spread * 2.2f, spread * 2f, 0.6f)), s.burstMotes, light, -1.25f, 41, 1.6f, 1.2f);
            Debug.Log($"[BossBurst] lilac burst, {ns} shards; {matId}: {n} fragments ({(own.Count > 0 ? own.Count + " own materials" : "ramp")}) floor {floor:F2} water {water:F2}");
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            if (shard)
            {
                // a shard of the lilac explosion: flung out, slowing, falling, then gone (the original burst)
                v.y -= g * dt;
                v *= 1f - Mathf.Min(1f, 1.2f * dt);
                transform.position += v * dt;
                transform.Rotate(spin * dt, Space.Self);
                float k = life / end;
                if (k > 0.55f) transform.localScale = Vector3.one * Mathf.Max(0f, 1f - (k - 0.55f) / 0.45f);
                if (life >= end) Destroy(gameObject);
                return;
            }
            if (coolAt > 0f && life >= coolAt && cold != null)
            {
                // the slag cools: hot to dark in one step, cracking with a puff of embers and ash
                rend.sharedMaterial = cold; coolAt = -1f;
                if (crumbles && def?.bits != null) game?.Fx.Bits(def.bits, transform.position, new Vector2(0.1f, 0.1f), 0.12f, 0.5f, 0f, floorY);
            }
            if (!resting)
            {
                v.y -= g * dt;
                v *= 1f - Mathf.Min(1f, (plunged ? 3.5f : 0.4f) * dt);
                var p = transform.position + v * dt;
                if (!float.IsNaN(waterY) && !plunged && p.y < waterY && v.y < 0f)
                {
                    // into the lake: a ragged splash, then it sinks slowly, turning
                    plunged = true; v *= 0.3f; g *= 0.12f; spin *= 0.3f;
                    game?.Fx.Splash(new Vector3(p.x, waterY, 0f), 0.6f);
                }
                if (!float.IsNaN(floorY) && float.IsNaN(waterY) && p.y < floorY && v.y < 0f)
                {
                    p.y = floorY;
                    if (-v.y > 2f && bounce > 0f) { v.y = -v.y * bounce; v.x *= 0.6f; spin *= 0.5f; } // a heavy bounce
                    else { resting = true; v = Vector3.zero; spin = Vector3.zero; }
                }
                transform.position = p;
                transform.Rotate(spin * dt, Space.Self);
            }
            // the last moments: it crumbles (blinks out in whole steps, never shrinks)
            float left = end - life;
            if (left < blink && rend != null) rend.enabled = ((int)(life * 24f) % 2) == 0;
            if (life >= end)
            {
                if (crumbles && def?.bits != null && def.bits.Length > 0 && resting)
                    game?.Fx.Bits(new[] { def.bits[0] }, transform.position + Vector3.up * 0.1f, new Vector2(0.15f, 0.05f), 0.15f, 0.4f, 0f, floorY);
                Destroy(gameObject);
            }
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
