using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The four telegraphs of the Serpent, each its own shape and sound so the attack is told from afar (roadmap 0t,
    /// design/combate/jefes-mecanicas.md § L8): the <b>spit</b> rears high, draws back and her throat swells with the
    /// lake's turquoise in three hard steps; the <b>sweep</b> hugs the far edge of the golem's ledge, low, while her tail
    /// rises out of the water on the other side and coils; the <b>dive</b> sinks out of sight and a trail of foam runs to
    /// where she will burst out, then boils there; the <b>lunge</b> pushes a V of foam over the water toward the golem.
    /// Palette steps only (4fd0c4, a6eedf, e8fff8), no round halos; nothing is scaled but the throat's own crystal.
    /// </summary>
    public sealed partial class CrystalSerpent
    {
        static readonly string[] TellSteps = { "4fd0c4", "a6eedf", "e8fff8" };
        Transform throat;
        Material throatMat;
        Material[] foamMats;
        Transform wake;
        Transform[] flecks;
        Vector2[] fleckJitter;
        float[] coilW;
        float coilK, trailT, boilT, wakeT;

        // Built only for the arena's serpent (the one behind the lake window never attacks).
        void BuildTells()
        {
            float h = H;
            throatMat = Mat("0e2a2e", "1f6f73", "1f6f73", "4fd0c4", "000000", 0f); // dark lake crystal until it swells
            // the throat: a crystal gland under the jaw, dark until she means to spit
            throat = Put(head, "rock_tallC", new Vector3(0.5f * h, 0.46f * h, 0.62f * h), new Vector3(0f, -0.36f * h, 0.1f * h), Quaternion.Euler(180f, 0f, 0f), throatMat, true);
            foamMats = new Material[TellSteps.Length];
            for (int i = 0; i < TellSteps.Length; i++)
                foamMats[i] = Mat(TellSteps[i], TellSteps[i], TellSteps[Mathf.Min(2, i + 1)], "e8fff8", TellSteps[i], 1.2f);
            // the V-wake: two arms of foam flecks from the point over her snout, opening behind her
            wake = new GameObject("LungeWake").transform;
            wake.SetParent(transform, false);
            flecks = new Transform[14]; fleckJitter = new Vector2[flecks.Length];
            var quad = QuadMesh();
            for (int i = 0; i < flecks.Length; i++)
            {
                var go = new GameObject("Fleck" + i);
                go.transform.SetParent(wake, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                int arm = i % 2, j = i / 2;
                go.AddComponent<MeshRenderer>().sharedMaterial = foamMats[j < 2 ? 2 : j < 4 ? 1 : 0]; // bright at the point
                fleckJitter[i] = new Vector2(Hash01(i, 31) - 0.5f, Hash01(i, 32));
                flecks[i] = go.transform;
            }
            wake.gameObject.SetActive(false);
            coilW = new float[segs.Length];
        }

        static Mesh QuadMesh()
        {
            var m = new Mesh { name = "SerpentFleck" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // both faces
            m.RecalculateNormals();
            return m;
        }

        /// <summary>Per frame, after the head is placed: the throat, the dive's trail, the V-wake, the coil's weight.</summary>
        void Tells(SerpentState st, float k, float dt)
        {
            if (throat == null) return;
            // spit: the throat swells and lights in three hard steps (no fade), the head reared back (brain)
            bool spit = st == SerpentState.SpitTelegraph;
            float sw = spit ? SerpentPaths.Ease(k * 1.4f) : st == SerpentState.SpitActive ? 1f : 0f;
            throat.localScale = Vector3.one * (1f + 0.6f * sw);
            if (sw > 0f)
            {
                // most of the tell in the saturated turquoise (it must not read as the white crown), the brightest only at the end
                int step = k < 0.5f ? 0 : k < 0.85f ? 1 : 2;
                if (st == SerpentState.SpitActive) step = 2;
                throatMat.SetColor("_Emission", NucleoPalette.Hex(TellSteps[step]) * (0.55f + 0.15f * step));
            }
            else throatMat.SetColor("_Emission", Color.black);

            // sweep: the tail rises and coils on the other side while she hugs the edge; it drops back as she swings
            float target = st == SerpentState.SweepTelegraph ? SerpentPaths.Ease((k - 0.05f) / 0.45f) : 0f;
            coilK = target > coilK ? target : Mathf.Max(target, coilK - dt / 0.25f);

            float s = arena.Surface;
            // dive: a trail of foam runs over her to the spot (she is out of sight), then the spot boils harder and harder
            if (st == SerpentState.DiveTelegraph)
            {
                trailT -= dt;
                if (trailT <= 0f && Mathf.Abs(headPos.x - brain.DiveFrom.x) > 0.8f)
                {
                    trailT = 0.06f;
                    game.Fx.Splash(new Vector3(headPos.x, s, 0f), 0.55f);
                    game.WaterRipple(new Vector3(headPos.x, s, 0f), 0.5f);
                }
                boilT -= dt;
                if (boilT <= 0f)
                {
                    boilT = Mathf.Lerp(0.16f, 0.05f, k);
                    float j = (Hash01((int)(life * 60f), 7) - 0.5f) * 1.2f;
                    game.WaterRipple(new Vector3(brain.DiveFrom.x + j, s, 0f), 0.4f + 0.6f * k);
                }
            }

            // lunge: the V of foam over her head, pointing at the golem, longer as she creeps closer; it rides the dart
            bool lunge = st is SerpentState.LungeTelegraph or SerpentState.LungeActive;
            wake.gameObject.SetActive(lunge);
            if (lunge)
            {
                float dir = brain.LungeDir.x, len = st == SerpentState.LungeActive ? 3.4f : 0.8f + 2.2f * k;
                // at the surface over her head when she is shallow; deep, the V of churned water rides in front of her snout
                bool deep = headPos.y < s - 1.2f;
                var apex = deep ? new Vector3(headPos.x + dir * 1.3f, headPos.y, -2.4f) : new Vector3(headPos.x + dir * 0.9f, s + 0.08f, -2.4f); // in front of the water's layers
                for (int i = 0; i < flecks.Length; i++)
                {
                    int arm = i % 2, j = i / 2;
                    float t = (j + 0.35f + 0.3f * fleckJitter[i].y) / (flecks.Length / 2);
                    // the upper arm is the spray thrown up, the lower one the trough (seen through the water)
                    float rise = arm == 0 ? (deep ? 0.38f : 0.32f) : (deep ? -0.38f : -0.2f);
                    var p = apex + new Vector3(-dir * len * t, len * rise * t + Mathf.Sin(life * 23f + i * 1.7f) * 0.04f, 0.15f * fleckJitter[i].x);
                    flecks[i].position = p;
                    float w = Mathf.Lerp(0.6f, 0.22f, t) * (0.8f + 0.4f * fleckJitter[i].y);
                    flecks[i].localScale = new Vector3(w, Mathf.Lerp(0.16f, 0.08f, t), 1f);
                    flecks[i].rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(rise, -dir) * Mathf.Rad2Deg + (dir < 0f ? 180f : 0f));
                }
                wakeT -= dt;
                if (wakeT <= 0f && !deep)
                {
                    wakeT = st == SerpentState.LungeActive ? 0.05f : 0.12f;
                    game.Fx.Splash(new Vector3(apex.x, s, 0f), 0.5f + 0.4f * k);
                    game.WaterRipple(new Vector3(apex.x, s, 0f), 0.6f);
                }
            }
        }

        /// <summary>The sweep's coiled tail, laid over the posed body: the last segments rise out of the water at
        /// <see cref="SerpentBrain.TailCoilAt"/> in a hook that curls toward the ledge, rattling; the few before them run
        /// under the water toward it (so the body reads as passing under the ledge).</summary>
        void ApplyTailCoil(Vector3[] pos)
        {
            if (coilW == null) return;
            int n = pos.Length, m = Mathf.Clamp(cfg.tailCoilSegments, 2, n - 2);
            for (int i = 0; i < n; i++) coilW[i] = 0f;
            if (coilK <= 0.001f || brain == null) return;
            var b = brain.TailCoilAt; int side = brain.TailCoilSide; float s = arena.Surface, hgt = cfg.tailCoilHeight;
            for (int i = n - m - 3; i < n; i++)
            {
                if (i < 0) continue;
                int j = i - (n - m);
                Vector3 to; float w;
                if (j < 0)
                {
                    // under the water toward the coil's root
                    w = (4 + j) / 4f;
                    to = new Vector3(Mathf.Lerp(pos[i].x, b.x - side * 0.4f, w), s - 1.3f + 0.2f * j, pos[i].z);
                }
                else
                {
                    // up out of the water, then a hook that curls over toward the ledge and down (a "?")
                    float u = m > 1 ? j / (float)(m - 1) : 1f;
                    float up = Mathf.Min(1f, u / 0.5f), v = Mathf.Clamp01((u - 0.5f) / 0.5f), th = v * Mathf.PI * 1.25f, R = 0.6f;
                    float topY = s - 0.6f + hgt * coilK * up;
                    float x = b.x + side * (-0.15f * up + R * (1f - Mathf.Cos(th)));
                    float y = topY + R * Mathf.Sin(th) * coilK;
                    float rattle = Mathf.Sin(life * 41f + j * 2.1f) * 0.05f * coilK * (0.4f + u);
                    to = new Vector3(x + rattle, y, pos[i].z);
                    w = 1f;
                }
                w *= coilK;
                coilW[i] = w;
                pos[i] = Vector3.Lerp(pos[i], to, w);
            }
        }

        /// <summary>True for a segment held up by the coil (it is a telegraph: it never hurts).</summary>
        bool Coiled(int i) => coilW != null && i < coilW.Length && coilW[i] > 0.01f;

        /// <summary>The own telegraph sound of the attack being announced.</summary>
        string TellSound(SerpentState s)
        {
            string n = s switch
            {
                SerpentState.DiveTelegraph => cfg.diveTellSound,
                SerpentState.SweepTelegraph => cfg.sweepTellSound,
                SerpentState.SpitTelegraph => cfg.spitTellSound,
                SerpentState.LungeTelegraph => cfg.lungeTellSound,
                _ => null,
            };
            return string.IsNullOrEmpty(n) ? cfg.tellSound : n;
        }
    }
}
