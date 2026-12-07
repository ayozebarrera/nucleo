using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The four telegraphs of the Serpent, each its own shape and sound so the attack is told from afar (roadmap 0t,
    /// design/combate/jefes-mecanicas.md § L8): the <b>spit</b> rears high, draws back and her throat swells with the
    /// lake's turquoise in three hard steps; the <b>sweep</b> hugs the far edge of the golem's ledge, low, while her tail
    /// rises out of the water on the other side and coils; for the <b>crossing</b> (roadmap 0ac) she leaves the screen and a
    /// flash runs across it, side to side, at the height of the golem's platform (a thin broken streak, not a halo); the <b>lunge</b> pushes a V of foam over the water toward the golem.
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
        float coilK, wakeT;
        // the crossing's flash: broken streaks along the line and the bright front that runs across
        Transform crossBand;
        Transform[] streaks, comet;
        MeshRenderer[] streakR;
        const int StreakCount = 30;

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
            // the crossing's flash (roadmap 0ac)
            crossBand = new GameObject("CrossFlash").transform;
            crossBand.SetParent(transform, false);
            streaks = new Transform[StreakCount]; streakR = new MeshRenderer[StreakCount];
            for (int i = 0; i < StreakCount; i++)
            {
                var go = new GameObject("Streak" + i);
                go.transform.SetParent(crossBand, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                streakR[i] = go.AddComponent<MeshRenderer>();
                streakR[i].sharedMaterial = foamMats[0];
                streaks[i] = go.transform;
            }
            comet = new Transform[3];
            for (int i = 0; i < comet.Length; i++)
            {
                var go = new GameObject("Front" + i);
                go.transform.SetParent(crossBand, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                go.AddComponent<MeshRenderer>().sharedMaterial = foamMats[2 - Mathf.Min(2, i)];
                comet[i] = go.transform;
            }
            crossBand.gameObject.SetActive(false);
        }

        static Mesh QuadMesh()
        {
            var m = new Mesh { name = "SerpentFleck" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // both faces
            m.RecalculateNormals();
            return m;
        }

        /// <summary>Per frame, after the head is placed: the throat, the crossing's flash, the V-wake, the coil's weight.</summary>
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
            CrossFlash(st, k);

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

        /// <summary>The crossing's telegraph (roadmap 0ac): a flash runs across the whole screen, from the side she left by
        /// to the other, at the height she will cross at: broken streaks of light on one line, each its own length and a
        /// hair off the line (light on a blade, not a ruler), lit as the bright front passes. Palette steps only, hard
        /// changes: the lake's turquoise while the front runs, the paler step held, the white step flickering at the end.</summary>
        void CrossFlash(SerpentState st, float k)
        {
            bool on = st == SerpentState.CrossTelegraph;
            crossBand.gameObject.SetActive(on);
            if (!on) return;
            float y = brain.CrossTop + cfg.crossAbove, z = cfg.crossZ - 0.4f;
            float x0 = brain.CrossFrom.x, x1 = brain.CrossTo.x, span = Mathf.Abs(x1 - x0);
            int dir = brain.CrossDir;
            float run = Mathf.Clamp01(k / 0.45f), front = run * run * (3f - 2f * run); // the flash runs across in the first half
            int step = k < 0.45f ? 0 : k < 0.82f ? 1 : 2;
            float drift = life * 1.6f; // the light slides along the line the way she will come
            for (int i = 0; i < StreakCount; i++)
            {
                float h1 = Hash01(i, 51), h2 = Hash01(i, 52), h3 = Hash01(i, 53);
                float u = Mathf.Repeat((i + 0.5f * h1) / StreakCount + drift / Mathf.Max(1f, span), 1f);
                bool lit = u <= front;
                // at the end the line flickers in the white step (whole frames on and off, no fade)
                if (lit && step == 2) lit = ((int)(life * 24f) + i) % 3 != 0;
                streaks[i].gameObject.SetActive(lit);
                if (!lit) continue;
                float len = 0.3f + 2.6f * h1 * h1;
                float hgt = 0.04f + 0.07f * h2 * h2 + 0.025f * step;
                streaks[i].position = new Vector3(x0 + dir * u * span, y + (h3 - 0.5f) * 0.36f, z);
                streaks[i].localScale = new Vector3(len, hgt, 1f);
                bool nearFront = front < 1f && front - u < 0.06f;
                streakR[i].sharedMaterial = foamMats[nearFront ? 2 : step];
            }
            // the bright front itself: a long streak with two shorter, dimmer ones trailing it
            bool running = front < 1f;
            for (int i = 0; i < comet.Length; i++)
            {
                comet[i].gameObject.SetActive(running);
                if (!running) continue;
                float len = 3.2f - i * 0.9f;
                comet[i].position = new Vector3(x0 + dir * (front * span - (0.9f + 1.4f * i)), y + (i == 1 ? 0.07f : i == 2 ? -0.06f : 0f), z - 0.02f);
                comet[i].localScale = new Vector3(len, 0.16f - 0.04f * i, 1f);
            }
        }

        /// <summary>The own telegraph sound of the attack being announced.</summary>
        string TellSound(SerpentState s)
        {
            string n = s switch
            {
                SerpentState.CrossTelegraph => cfg.crossTellSound,
                SerpentState.SweepTelegraph => cfg.sweepTellSound,
                SerpentState.SpitTelegraph => cfg.spitTellSound,
                SerpentState.LungeTelegraph => cfg.lungeTellSound,
                _ => null,
            };
            return string.IsNullOrEmpty(n) ? cfg.tellSound : n;
        }
    }
}
