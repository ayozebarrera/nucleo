using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Aguas muertas reworked (arte-zonas, 2026-12-05; developer: "no encaja con el resto del juego", it read as flat blue
    /// with a few dead trees). Its motif now is the drowned halls of the giant: half-sunken colonnades and broken arches
    /// of the stone people in the mid and far bands (proc:hall), layered mist between the planes (air.mist), pale-blue
    /// glowing algae hanging from the arches and from the drowned trunks (mid.algae) whose light lives in the strands
    /// (halos-agua: a core down the stalk, no disc), slow pale motes, and the faint glow of the surface far above
    /// (BiomeDef.openingHeight) that rims silhouettes.
    /// Every piece is behind a slot or biome datum: zones that do not ask for them keep their look.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>proc:hall: share of its height a hall is sunk below its band's ground, the arch's span and the
        /// columns' height (shares of the hall's height), the columns' radius (share, min, max), share of broken halls.</summary>
        const float HallSink0 = 0.12f, HallSink1 = 0.3f, HallSpan0 = 0.42f, HallSpan1 = 0.6f, HallColumnH = 0.62f;
        const float HallColumnR = 0.065f, HallColumnRMin = 0.3f, HallColumnRMax = 1.1f, HallBroken = 0.4f;
        /// <summary>proc:hall: the arch rib's thickness against the columns' radius.</summary>
        const float HallRibK = 1.2f;

        /// <summary>proc:hall: a bay of a drowned hall of the giant, two worn columns of the stone people and the stone
        /// arch between them (<see cref="ProcMesh.ArchRib"/>), sunk into the band's ground (the water); some broken, one
        /// column snapped lower and the arch reaching only part of the way over from the other. The slot's material; algae
        /// hang from the arch (mid.algae).</summary>
        GameObject PutHall(BiomeSlot s, Vector3 local, float height, int k, float turn)
        {
            var mat = M(s.material);
            int sd = seed * 11 + k;
            float sink = height * Mathf.Lerp(HallSink0, HallSink1, H01(k, 1, 180));
            float span = height * Mathf.Lerp(HallSpan0, HallSpan1, H01(k, 2, 180));
            float r = Mathf.Clamp(height * HallColumnR, HallColumnRMin, HallColumnRMax);
            float colH = height * HallColumnH * (0.92f + 0.16f * H01(k, 3, 180));
            float baseY = local.y - sink;
            bool broken = H01(k, 4, 180) < HallBroken;
            bool leftStands = H01(k, 5, 180) < 0.5f;
            float xl = local.x - span * 0.5f, xr = local.x + span * 0.5f;
            var holder = new GameObject("DrownedHall");
            holder.transform.SetParent(transform, false);
            void Column(float x, float h, int i)
            {
                var c = Put("HallColumn", ProcMesh.RuinColumn(sd + i * 17, h, r), mat, new Vector3(x, baseY, local.z + (i == 0 ? -0.15f : 0.15f)), false);
                c.transform.localRotation = Quaternion.Euler(0f, turn + i * 37f, 0f);
                c.transform.SetParent(holder.transform, true);
            }
            float brokenH = colH * (0.4f + 0.3f * H01(k, 6, 180));
            Column(xl, broken && !leftStands ? brokenH : colH, 0);
            Column(xr, broken && leftStands ? brokenH : colH, 1);
            float th = r * HallRibK;
            float reach = broken ? 0.4f + 0.25f * H01(k, 7, 180) : 1f;
            var rib = Put("HallArch", ProcMesh.ArchRib(sd, span, th, reach), mat, Vector3.zero, false);
            float springY = baseY + colH - th * 0.3f;
            if (!broken || leftStands) rib.transform.localPosition = new Vector3(xl, springY, local.z);
            else { rib.transform.localPosition = new Vector3(xr, springY, local.z); rib.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            rib.transform.SetParent(holder.transform, true);
            // algae hanging from the arch: at the crown of a whole one, near the stump of a broken one, and off a column top
            var al = Slot("mid.algae");
            // in the far band a halo round a tuft under an arch read as an eye in the dark (M3): only the strands' own
            // emission there, no light of their own
            bool far = s.slot.StartsWith("far.");
            if (al.density > 0f)
            {
                if (!broken)
                {
                    // off the crown, on one shoulder of the arch: a tuft under the crown read as an eye in the arch (M3)
                    float u = H01(k, 8, 180) < 0.5f ? 0.22f : 0.78f, ang = Mathf.PI * (1f - u);
                    AlgaeTuft(al, new Vector3(xl + span * 0.5f * (1f + Mathf.Cos(ang)), springY + span * 0.5f * 1.08f * Mathf.Sin(ang) - th * 0.4f, local.z - th * 0.5f), k, holder.transform, !far);
                }
                else
                {
                    float sx = leftStands ? xl + span * 0.5f * (1f - Mathf.Cos(Mathf.PI * reach * 0.8f)) : xr - span * 0.5f * (1f - Mathf.Cos(Mathf.PI * reach * 0.8f));
                    AlgaeTuft(al, new Vector3(sx, springY + span * 0.5f * Mathf.Sin(Mathf.PI * reach * 0.8f) - th * 0.4f, local.z - th * 0.5f), k, holder.transform, !far);
                }
                if (H01(k, 9, 180) < al.density * 0.6f)
                {
                    float cx = H01(k, 10, 180) < 0.5f ? xl : xr;
                    AlgaeTuft(al, new Vector3(cx + r * 0.9f, baseY + colH * (0.55f + 0.3f * H01(k, 11, 180)), local.z - r), k + 50, holder.transform, !far);
                }
            }
            return holder;
        }

        /// <summary>mid.algae: strands in a tuft (min, extra) and their thickness.</summary>
        const int AlgaeStrandsMin = 3, AlgaeStrandsExtra = 3;
        const float AlgaeStrandR = 0.035f;
        /// <summary>A strand's light (halos-agua): its core this far (m) in front of where it hangs, its grown glow this far
        /// behind (the tuft's strands spread about 0.1 m in depth).</summary>
        const float StalkCoreFront = 0.2f, StalkGlowBack = 0.25f;

        /// <summary>
        /// A tuft of pale glowing algae hanging from <paramref name="at"/> (room space): a few strands of the slot's
        /// material (its emission is their colour) and, if <paramref name="lit"/>, their own light (halos-agua; luz-zonas.json
        /// emitter "algae"): a bright core down each stalk and the stalk grown in flat steps behind it, brightest toward the
        /// tips, the dip running down the stalk, swaying with the strand in the current. Where the tuft reaches the water
        /// line, a soft glint on it. Never a disc round the tuft. Lengths from the slot's size range.
        /// </summary>
        void AlgaeTuft(BiomeSlot al, Vector3 at, int k, Transform parent, bool lit = true)
        {
            var mat = M(al.material);
            float len = Size(al, H01(k, 1, 185));
            int n = AlgaeStrandsMin + Mathf.FloorToInt(H01(k, 2, 185) * (AlgaeStrandsExtra + 0.99f));
            bool glow = lit && HasHalo && kit.fog != null;
            var def = glow ? EmitterLight.Def("algae") : null;
            float current = mat != null && mat.HasFloat("_Current") ? mat.GetFloat("_Current") : 0f;
            var line = new List<Vector2>(); var hw = new List<float>();
            float tip = at.y, left = at.x, right = at.x;
            for (int i = 0; i < n; i++)
            {
                float l = len * (0.45f + 0.55f * H01(k, 10 + i, 185));
                var p = at + new Vector3((i - (n - 1) * 0.5f) * 0.14f + (H01(k, 20 + i, 185) - 0.5f) * 0.1f, 0f, (H01(k, 30 + i, 185) - 0.5f) * 0.2f);
                int sd = seed + k * 7 + i;
                float tipL = Mathf.Min(0.4f, l * 0.4f);
                var rot = Quaternion.Euler(180f, i * 50f, 0f);
                var go = Put("Algae", ProcMesh.Strand(sd, l, AlgaeStrandR, 0.12f, tipL), mat, p, false);
                go.transform.localRotation = rot;
                if (parent != null) go.transform.SetParent(parent, true);
                if (!glow) continue;
                // the strand's own light, at the strand's own origin (the shader sways it with the same current)
                EmitterLight.StrandLine(sd, l, AlgaeStrandR, 0.12f, tipL, rot, line, hw);
                var lg = Put("AlgaeLight", EmitterLight.Stalk(line, hw, def, EmitterLight.Rhythm(p, def), -StalkCoreFront, StalkGlowBack),
                    EmitterMat("algae", kit.biome.halo, kit.biome.haloK, false, current), p, false);
                if (parent != null) lg.transform.SetParent(parent, true);
                foreach (var q in line) { tip = Mathf.Min(tip, p.y + q.y); left = Mathf.Min(left, p.x + q.x); right = Mathf.Max(right, p.x + q.x); }
            }
            if (glow) AlgaeGlint(def, at, tip, left, right, parent);
        }

        /// <summary>The soft glint where a tuft meets the water line (halos-agua): the first open surface under where it
        /// hangs that the strands cross, or come within <c>def.glintReach</c> m of; a low ragged band of the tuft's light on
        /// the line (EmitterLight.Pool), at half strength when the tips only come near it. None without water there.</summary>
        void AlgaeGlint(Nucleo.Rendering.EmitterLightDef def, Vector3 at, float tip, float left, float right, Transform parent)
        {
            if (def.glintReach <= 0f || def.poolSteps == null || def.poolSteps.Length == 0 || Grid == null) return;
            int x = Mathf.Clamp(Mathf.FloorToInt(at.x), 0, Grid.W - 1);
            float? line = null;
            for (int y = Mathf.Min(Grid.H - 1, Mathf.FloorToInt(at.y)); y >= 0; y--)
                if (IsOpenSurface(x, y)) { line = y + SurfaceRest; break; }
            if (!(line is float sy) || sy > at.y || tip > sy + def.glintReach) return;
            float k = tip <= sy ? 1f : 0.5f;
            float halfW = (right - left) * 0.5f + def.poolHalfWidth;
            var foot = new Vector3((left + right) * 0.5f, sy - def.poolHeight * 0.4f, at.z);
            var mesh = EmitterLight.Pool(halfW, def.poolHeight, def, EmitterLight.Rhythm(foot, def), seed + Mathf.RoundToInt(foot.x * 7f));
            var g = Put("AlgaeGlint", mesh, EmitterMat("algae", kit.biome.halo, kit.biome.haloK * k), foot, false);
            if (parent != null) g.transform.SetParent(parent, true);
        }

        /// <summary>Algae on a drowned trunk (mid.trees, water.snags): a tuft or two hanging from a branch, on some trunks.</summary>
        void TrunkAlgae(Vector3 foot, float height, float z, int k, Transform parent)
        {
            var al = Slot("mid.algae");
            if (al.density <= 0f || H01(k, 1, 186) > al.density) return;
            int n = 1 + (H01(k, 2, 186) < 0.4f ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float y = foot.y + height * (0.45f + 0.35f * H01(k, 3 + i, 186));
                float dx = (H01(k, 5 + i, 186) - 0.5f) * height * 0.25f;
                AlgaeTuft(al, new Vector3(foot.x + dx, y, z - 0.25f), k * 3 + i + 700, parent);
            }
            // glowing pods clinging to the trunk lower down, like lanterns (arte-zonas 2nd pass)
            if (H01(k, 7, 186) < AlgaePodShare) Pods(al, new Vector3(foot.x + (H01(k, 8, 186) - 0.5f) * 0.4f, foot.y + height * (0.25f + 0.2f * H01(k, 9, 186)), z - 0.3f), k + 900, parent);
        }

        /// <summary>mid.algae: share of the algae-carrying trunks with a cluster of glowing pods, pods per cluster
        /// (min, extra), their size (m), and how far (m) behind the cluster its light sits.</summary>
        const float AlgaePodShare = 0.6f, PodSize0 = 0.22f, PodSize1 = 0.42f, PodGlowBack = 0.25f;
        const int PodsMin = 2, PodsExtra = 2;

        /// <summary>A cluster of glowing pods (soft round blobs in the algae material, its emission their colour), the
        /// lanterns of the drowned halls. Their light (halos-agua; emitter "pod") is the cluster's own silhouette grown in
        /// flat steps just behind it, with its own breath: one per cluster, never a disc.</summary>
        void Pods(BiomeSlot al, Vector3 at, int k, Transform parent)
        {
            var mat = M(al.material);
            int n = PodsMin + Mathf.FloorToInt(H01(k, 1, 187) * (PodsExtra + 0.99f));
            var pts = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                float sz = Mathf.Lerp(PodSize0, PodSize1, H01(k, 2 + i, 187));
                var p = at + new Vector3((H01(k, 10 + i, 187) - 0.5f) * 0.5f, (H01(k, 20 + i, 187) - 0.5f) * 0.5f, -0.05f * i);
                var mesh = ProcMesh.SmoothRock(seed + k * 13 + i, new Vector3(sz * 0.85f, sz, sz * 0.8f), 0.2f, 4);
                var go = Put("GlowPod", mesh, mat, p, false);
                if (parent != null) go.transform.SetParent(parent, true);
                pts.AddRange(EmitterLight.FrontPoints(mesh, Matrix4x4.Translate(p)));
            }
            if (!HasHalo) return;
            var g = SilhouetteGlow("PodGlow", pts, at.z + PodGlowBack, "pod", kit.biome.halo, kit.biome.haloK);
            if (g != null && parent != null) g.transform.SetParent(parent, true);
        }

        /// <summary>mid.jellies: how many per metre of room width (at density 1), their depth range (m behind the play
        /// plane), the tentacles' length against the bell's width, the bell's height against its width, and how far (m, as a
        /// share of the width) the bell's inner light sits in front of it and its grown glow behind it.</summary>
        const float JellyPerMetre = 1f / 11f, JellyZ0 = 2.6f, JellyZ1 = 6f, JellyTentacles = 1.5f, JellyBellH = 0.55f, JellyLightZ = 0.5f;

        /// <summary>mid.jellies (optional slot; Aguas muertas, arte-zonas 2nd pass): a few big glowing jellyfish-like
        /// drifters in the mid band, bobbing and drifting slowly (<see cref="JellyDrift"/>): a soft bell in the algae
        /// material with three short strands under it. Their light (halos-agua; emitter "jelly") is the bell's: lit from
        /// inside in flat steps of its own shape, its silhouette grown in one or two flat steps behind it, the strands
        /// glowing faintly along their length; each jelly on its own period and phase. No disc. Size from the slot (minH-maxH:
        /// the bell's width).</summary>
        void BuildJellies()
        {
            var js = Slot("mid.jellies");
            if (js.density <= 0f || !HasHalo) return;
            var al = Slot("mid.algae");
            var mat = M(string.IsNullOrEmpty(js.material) ? al.material : js.material);
            float current = mat != null && mat.HasFloat("_Current") ? mat.GetFloat("_Current") : 0f;
            int n = Mathf.Max(1, Mathf.RoundToInt(js.density * Grid.W * JellyPerMetre));
            // they drift in the water (bajo-agua): with a biome's underwater look, never above the room's lowest open
            // surface (they wrap round the whole room, so the lowest one holds everywhere); a room with no water has none
            var under = Underwater;
            float? surface = under != null ? LowestOpenSurface() : null;
            if (under != null && surface == null && !HasAnyWater()) return;
            var def = EmitterLight.Def("jelly");
            bool lit = kit.fog != null;
            var holder = new GameObject("Jellies").AddComponent<JellyDrift>();
            holder.transform.SetParent(transform, false);
            var line = new List<Vector2>(); var hw = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float x = Grid.W * (i + 0.2f + 0.6f * H01(i, 1, 195)) / n;
                float z = Mathf.Lerp(JellyZ0, JellyZ1, H01(i, 2, 195));
                float ground = BackFloorAt(x, z);
                float y = Mathf.Lerp(ground + 2.5f, Mathf.Max(ground + 3f, Grid.H - 3f), 0.2f + 0.6f * H01(i, 3, 195));
                float sz = Size(js, H01(i, 4, 195));
                if (surface is float sy)
                {
                    float top = UnderwaterRules.DriftJellyCeiling(sy, sz * 0.5f, JellyDrift.BobReach, under.driftJellyMargin);
                    float low = ground + 1.2f;
                    if (top < low) continue; // too shallow over the back floor here: no jelly
                    y = Mathf.Lerp(low, top, 0.25f + 0.75f * H01(i, 3, 195));
                }
                var jelly = new GameObject("Jelly");
                jelly.transform.SetParent(holder.transform, false);
                jelly.transform.localPosition = new Vector3(x, y, z);
                // the bell: a soft dome, flat underneath, its rim just over where the strands hang
                var bellAt = new Vector3(0f, -0.1f * sz, 0f);
                var bellMesh = ProcMesh.SmoothRock(seed + i * 31 + 5, new Vector3(sz, sz * JellyBellH * 2f, sz * 0.8f), 1f, 0);
                Put("JellyBell", bellMesh, mat, bellAt, false).transform.SetParent(jelly.transform, false);
                var rhythm = EmitterLight.Rhythm(new Vector3(x, y, z), def);
                if (lit)
                {
                    var outline = EmitterLight.Silhouette(EmitterLight.FrontPoints(bellMesh, Matrix4x4.identity), out var c);
                    var around = EmitterLight.Around(outline, c);
                    var lm = EmitterMat("jelly", kit.biome.halo, kit.biome.haloK);
                    var inner = Put("JellyInner", EmitterLight.Inner(around, Vector2.zero, def, rhythm, sz * 0.1f), lm, Vector3.zero, false);
                    inner.transform.SetParent(jelly.transform, false);
                    inner.transform.localPosition = bellAt + new Vector3(c.x, c.y, -sz * JellyLightZ);
                    var glow = Put("JellyGlow", EmitterLight.Glow(around, Vector2.zero, def, rhythm, sz), lm, Vector3.zero, false);
                    glow.transform.SetParent(jelly.transform, false);
                    glow.transform.localPosition = bellAt + new Vector3(c.x, c.y, sz * JellyLightZ);
                }
                for (int t = 0; t < 3; t++)
                {
                    float l = sz * JellyTentacles * (0.7f + 0.5f * H01(i, 10 + t, 195));
                    int sd = seed + i * 5 + t;
                    var rot = Quaternion.Euler(180f, t * 60f, 0f);
                    var at = new Vector3((t - 1) * sz * 0.22f, -sz * 0.1f, -0.1f);
                    var st = Put("JellyStrand", ProcMesh.Strand(sd, l, AlgaeStrandR, 0.15f, l * 0.4f), mat, at, false);
                    st.transform.localRotation = rot;
                    st.transform.SetParent(jelly.transform, false);
                    if (!lit) continue;
                    // the strands glow faintly along their length, with the bell's breath, at the strand's own origin
                    EmitterLight.StrandLine(sd, l, AlgaeStrandR, 0.15f, l * 0.4f, rot, line, hw);
                    var sl = Put("JellyStrandLight", EmitterLight.Stalk(line, hw, def, rhythm, -StalkCoreFront, StalkGlowBack, false),
                        EmitterMat("jelly", kit.biome.halo, kit.biome.haloK, false, current), at, false);
                    sl.transform.SetParent(jelly.transform, false);
                }
            }
            holder.Init(Grid.W, seed);
        }

        // any water in the room (all of it closed by rock: the jellies drift anywhere in it)
        bool HasAnyWater()
        {
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                    if (WaterCells.IsWater(WaterChar(x, y))) return true;
            return false;
        }

        /// <summary>air.mist: layers (m behind the play plane) of wide flat mist between the planes, their height
        /// above the band's ground (base and spread, m) and their strength against the fog banks'.</summary>
        static readonly float[] MistZ = { 3.4f, 8.3f, 13.8f };
        const float MistY0 = 0.4f, MistY1 = 3.2f, MistK = 3f;
        Material mistMat;

        /// <summary>air.mist (optional slot; Aguas muertas): mist in layers between the planes, so each plane of the
        /// drowned halls stands out of the one behind it (the column bases sink into it). Wide soft banks of the biome's
        /// fog colour drifting slowly, behind the play plane only. Count per layer from the density; size from the slot
        /// (minH-maxH: the banks' height; their width is about four times it).</summary>
        void BuildMist()
        {
            var ms = Slot("air.mist");
            if (ms.density <= 0f) return;
            if (mistMat == null) { mistMat = new Material(kit.fog); mistMat.SetFloat("_Intensity", kit.fog.GetFloat("_Intensity") * MistK); }
            var holder = new GameObject("Mist").AddComponent<FogDrift>();
            holder.transform.SetParent(transform, false);
            for (int layer = 0; layer < MistZ.Length; layer++)
            {
                int n = Mathf.RoundToInt(ms.density * (Grid.W + 20f) / 14f);
                for (int i = 0; i < n; i++)
                {
                    float x = -10f + (Grid.W + 20f) * (i + 0.2f + 0.6f * H01(i, layer, 190)) / Mathf.Max(1, n);
                    float h = Size(ms, H01(i, layer + 3, 190)), w = h * (3.2f + 1.6f * H01(i, layer + 6, 190));
                    float ground = layer == 0 ? BackFloorAt(x, MistZ[layer]) : BandTop(layer - 1, x);
                    float y = ground + MistY0 + MistY1 * H01(i, layer + 9, 190);
                    var go = Put("MistBank", Quad(w, h), mistMat, new Vector3(x, y, MistZ[layer] + 0.4f * H01(i, layer + 12, 190)), false);
                    go.transform.SetParent(holder.transform, true);
                }
            }
            holder.Init(Grid.W);
        }
    }

    /// <summary>The Aguas' jellyfish-like drifters (RoomView.BuildJellies): each child bobs on a slow sine and drifts
    /// sideways, wrapping round the room. No physics, no gameplay.</summary>
    public sealed class JellyDrift : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 home, float phase, float speed)> jellies = new();
        float width;
        /// <summary>Highest a jelly rises over its home (m): the two sines of its bob at their peaks.</summary>
        public const float BobReach = 0.75f;

        /// <summary>Collects the child jellies; <paramref name="roomWidth"/> is where they wrap.</summary>
        public void Init(float roomWidth, int seed)
        {
            width = roomWidth;
            int i = 0;
            foreach (Transform c in transform)
            {
                float h = Mathf.Abs(ProcMesh.Hash(i, 3, 197, seed));
                jellies.Add((c, c.localPosition, h * 6.28f, (0.12f + 0.15f * h) * (i % 2 == 0 ? 1f : -1f)));
                i++;
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < jellies.Count; i++)
            {
                var (tr, home, ph, sp) = jellies[i];
                float x = home.x + sp * t;
                x = Mathf.Repeat(x + 6f, width + 12f) - 6f;
                // a pulse: rises a little faster than it sinks
                float bob = Mathf.Sin(t * 0.55f + ph) * 0.6f + Mathf.Sin(t * 1.1f + ph * 1.7f) * 0.15f;
                tr.localPosition = new Vector3(x, home.y + bob, home.z);
            }
        }
    }
}
