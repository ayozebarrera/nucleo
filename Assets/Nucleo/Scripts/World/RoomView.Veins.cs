using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The corruption's veins (venas-corrupcion, audit row 4; design/arte/luz-zonas.md "Venas de la corrupción"): a few
    /// thick cracks of corrupt light on the rock's front faces, growing from where the room's corruption comes from (a
    /// corrupt node, crust, root knot, thorns or murky water still standing, or the boss), each a trunk along the rock
    /// with two branches and a twig on each, thinning to their tips (CorruptVeinGrowth). Dark lip, glow inside, exact
    /// palette steps; a pulse runs out along them from their origin, every origin on its own clock. They are drawn only
    /// where the room is still corrupt (NucleoToon _CorruptVein: the same field as the drain), so a purification wave
    /// sweeps them away with the rest and a cleaned room has none.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>How strongly a kind of corrupt feature claims the veins (the boss first).</summary>
        static int VeinPriority(char ch) => ch switch { 'B' => 3, 'N' => 2, 'a' => 2, 'f' => 2, 'c' => 1, 'D' => 1, 'n' => 1, _ => 0 };

        /// <summary>The corrupt features of the room still standing (and the boss, unbeaten) as vein origins.</summary>
        readonly List<VeinOrigin> veinCandidates = new();

        /// <summary>Grows and draws the room's corruption veins from <see cref="veinCandidates"/>.</summary>
        void BuildCorruptVeins()
        {
            if (CorruptRadius <= 0f || veinCandidates.Count == 0 || ZoneGame.Current == null) return;
            var cfg = CorruptVeinConfig.Load();
            var centre = new Vector2(CorruptCenter.x, CorruptCenter.y);
            var near = veinCandidates.FindAll(o => (o.at - centre).magnitude <= CorruptRadius);
            var origins = CorruptVeinGrowth.PickOrigins(near, centre, Grid.W, Grid.H, cfg);
            var veins = CorruptVeinGrowth.Grow(RockAt, Grid.W, Grid.H, origins, CorruptRadius, seed, cfg);
            var log = new System.Text.StringBuilder($"[Venas] {Def.id}: {origins.Count} origins, {veins.Count} veins;");
            foreach (var v in veins) if (v.level == 0) log.Append($" trunk {v.points[0]:F1}->{v.points[v.points.Count - 1]:F1}");
            Debug.Log(log.ToString());
            if (veins.Count == 0) return;

            var holder = new GameObject("CorruptVeins").transform;
            holder.SetParent(transform, false);
            var lip = VeinMat(cfg.lip, Vector2.zero, cfg);
            var still = VeinMat(cfg.body, Vector2.zero, cfg); // twigs: dark cracks, no pulse
            var core = VeinMat(cfg.core, Vector2.zero, cfg);
            var bodies = new Material[origins.Count];
            for (int o = 0; o < origins.Count; o++) bodies[o] = VeinMat(cfg.body, CorruptVeinGrowth.Pulse(seed, o, cfg), cfg);
            // layers from the back: every lip, then every body, then the trunks' cores, so where a branch leaves its
            // trunk the crack runs on unbroken
            foreach (var v in veins)
            {
                var lipW = new List<float>(v.widths.Count);
                foreach (var w in v.widths) lipW.Add(w * cfg.lipK);
                AddVein(holder, "CorruptVeinLip", ProcMesh.VeinStrip(v.points, lipW, v.dist, cfg.z), lip);
                AddVein(holder, "CorruptVein", ProcMesh.VeinStrip(v.points, v.widths, v.dist, cfg.z - 0.01f), v.level < cfg.pulseLevels ? bodies[v.origin] : still);
                if (v.level != 0) continue;
                // the glowing core: thin, and only near the origin, thinning out to nothing
                var cp = new List<Vector2>(); var cw = new List<float>(); var cd = new List<float>();
                for (int i = 0; i < v.points.Count; i++)
                {
                    float t = (v.dist[i] - v.dist[0]) / Mathf.Max(0.1f, cfg.coreLength);
                    if (t >= 1f) break;
                    cp.Add(v.points[i]); cw.Add(v.widths[i] * cfg.coreK * (1f - t)); cd.Add(v.dist[i]);
                }
                if (cp.Count >= 2) AddVein(holder, "CorruptVeinCore", ProcMesh.VeinStrip(cp, cw, cd, cfg.z - 0.02f), core);
            }
        }

        void AddVein(Transform holder, string name, Mesh mesh, Material mat)
        {
            var g = Put(name, mesh, mat, Vector3.zero, false);
            g.transform.SetParent(holder, true);
        }

        /// <summary>A flat palette colour drawn only where the room is corrupt; with a period, pulsing out from the origin
        /// (<paramref name="pulse"/>: phase, period in s).</summary>
        static Material VeinMat(string hex, Vector2 pulse, CorruptVeinConfig cfg)
        {
            var m = ZoneGame.Current.NewToon(hex, hex, hex, hex);
            m.SetColor("_Emission", Color.black);
            m.SetFloat("_MossAmount", 0f);
            m.SetFloat("_NoOutline", 1f);
            m.SetFloat("_CorruptImmune", 1f);
            m.SetVector("_OwnKey", new Vector4(0f, 0f, -1f, 1f)); // flat: no sun, no haze
            m.SetVector("_CorruptVein", new Vector4(1f, cfg.pulseSpeed, cfg.pulseBand, pulse.y));
            m.SetFloat("_VeinPhase", pulse.x);
            m.SetColor("_VeinWarm", NucleoPalette.Hex(cfg.warm));
            m.SetColor("_VeinHot", NucleoPalette.Hex(cfg.hot));
            return m;
        }
    }
}
