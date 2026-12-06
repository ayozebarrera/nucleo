using System.Collections;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    // ------------------------------------------------------------------ red de raíces: pulido (design/sistemas/red-raices.md)
    // Resting at a connected altar the HUD offers the network beside the "Pulsa E" plaque (root icon + Q / RB) and that
    // key opens it straight away. The trip: healthy roots grow out of the cracks round the curled golem, it sinks into the
    // rock with them and the screen goes black; at the destination the fade clears while the roots grow out of the altar,
    // the golem rises from the rock and the roots go back. Timing: RootTravelAnim (sinkSeconds / emergeSeconds in
    // Resources/red-raices.json).
    public sealed partial class ZoneGame
    {
        Material healthyRoot;
        float rootsQaOpenAt = -1f;
        static readonly Color[] RootMotes = { new Color(0.612f, 0.769f, 0.416f), new Color(0.373f, 0.604f, 0.306f), new Color(0.949f, 0.824f, 0.478f) };

        /// <summary>The key that opens the network from a rest, for the current device.</summary>
        static string RootsKey => DeviceGiantInput.UsingGamepad ? "RB" : "Q"; // LB is the map

        // Q / RB while resting free at a connected altar opens the network (the altar screen keeps its own way in).
        void RootsRestKey()
        {
            if (!giant.Resting && giant.SinkDepth != 0f && !rootsTravelling) giant.SinkDepth = 0f; // never left sunk
            if (paused || showMap || rootsTravelling || vetaScreen.Open || rootScreen.Open || shopScreen.Open || talking != null || abilityPanel.Open) return;
            if (restingAt == null || !giant.Resting || Time.time - restStartedAt <= 0.6f || !InteractReady) return;
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool key = (kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame);
            if (key && RootsOffered) OpenRoots();
        }

        // Beside the resting "Pulsa E para vetas" plaque: a small plaque with the healthy-root icon (breathing) and the key.
        void DrawRootsHint(Rect prompt)
        {
            if (!RootsOffered) return;
            float a = Mathf.Clamp01((Time.time - restStartedAt - 0.6f) / 0.25f);
            if (a <= 0f) return;
            string key = RootsKey;
            float bw = 10 + 9 + 4 + PixelUi.Measure(key) + 9, bh = prompt.height;
            var r = new Rect(prompt.xMax + 4, prompt.y, bw, bh);
            PixelUi.DrawFrame(r, PixelUi.Frame.Plaque, 43, a);
            var rd = Nucleo.Rendering.Pulses.Def("rest"); // it breathes with the resting golem: in, out, a pause (pulsos-propios)
            float breath = 0.9f + 0.35f * Nucleo.Rendering.Pulses.Rest(Time.unscaledTime, new Vector2(rd.period, 0f), rd);
            PixelUi.IconCentered("map_root", r.x + 14, r.center.y, false, a, breath);
            var c = PixelUi.AmberLight; c.a = a;
            PixelUi.Text(r.x + 23, r.y + 3, key, c);
        }

        // The sink at the departure altar, fade to black included.
        IEnumerator RootSink()
        {
            var d = Roots; float len = RootTravelAnim.SinkLength(d), depthM = giant.BodySize.y * 1.15f;
            var feet = giant.transform.position;
            var roots = SproutRoots(feet, room != null ? room.Def.id.GetHashCode() : 0);
            bool sankMotes = false;
            for (float t = 0f; t < len; t += Time.deltaTime)
            {
                var p = RootTravelAnim.SinkAt(d, t);
                PoseRoots(roots, p, depthM, t);
                if (!sankMotes && p.depth > 0.05f) { sankMotes = true; Fx.Motes(new Bounds(feet + Vector3.up * 0.3f, new Vector3(2.2f, 0.6f, 0.5f)), 28, RootMotes, -1.3f, frames, 0.8f, 1.1f); }
                yield return null;
            }
            PoseRoots(roots, new RootPose(1f, 0f, 1f), depthM, len);
            if (roots.go != null) Destroy(roots.go);
        }

        // The rise at the destination altar (the golem already there, sunk), the fade clearing.
        IEnumerator RootEmerge()
        {
            var d = Roots; float len = RootTravelAnim.EmergeLength(d), depthM = giant.BodySize.y * 1.15f;
            var feet = giant.transform.position;
            giant.SinkDepth = depthM;
            var roots = SproutRoots(feet, room != null ? room.Def.id.GetHashCode() : 1);
            bool rose = false;
            for (float t = 0f; t < len; t += Time.deltaTime)
            {
                var p = RootTravelAnim.EmergeAt(d, t);
                PoseRoots(roots, p, depthM, t);
                if (!rose && p.depth < 0.97f)
                {
                    rose = true;
                    Fx.Motes(new Bounds(feet + Vector3.up * 0.4f, new Vector3(2.2f, 0.8f, 0.5f)), 32, RootMotes, -1.3f, frames + 7, 1.1f, 1.2f);
                }
                yield return null;
            }
            PoseRoots(roots, new RootPose(0f, 0f, 0f), depthM, len);
            if (roots.go != null) Destroy(roots.go);
        }

        void PoseRoots((GameObject go, RootTangle tangle) roots, RootPose p, float depthM, float t)
        {
            giant.SinkDepth = p.depth * depthM;
            fade = p.fade;
            roots.tangle?.Animate(p.reach, 1f, 0.015f * p.reach, t);
        }

        /// <summary>Healthy roots round the altar seat at <paramref name="feet"/> (world): thick tapered green roots growing
        /// out of the floor (from inside the rock) on both sides of the curled golem, in front of it and behind it, arching
        /// in over it to close like a cocoon, each with a branch curling out. Grown to nothing until posed.</summary>
        (GameObject go, RootTangle tangle) SproutRoots(Vector3 feet, int seed)
        {
            healthyRoot ??= MakeHealthyRoot();
            var tg = new RootTangle(1);
            const int N = 8;
            float[] zs = { -0.85f, 0.55f, -0.35f, -0.95f, 0.35f, -0.6f, 0.6f, -0.8f };
            for (int i = 0; i < N; i++)
            {
                float side = (i & 1) == 0 ? -1f : 1f;
                float h = Mathf.Abs(ProcMesh.Hash(i, 1, 9, seed)), h2 = ProcMesh.Hash(i, 2, 9, seed);
                float x0 = side * (0.55f + 0.75f * ((i >> 1) / 3f) + 0.1f * h);
                float top = 1.5f + 0.5f * h - 0.15f * Mathf.Abs(x0);
                var p0 = new Vector3(x0, -0.35f, zs[i]);
                var c = new Vector3(x0 * 1.15f, top * 0.9f, zs[i]);
                var tip = new Vector3(-side * 0.15f * h + x0 * 0.12f, top, zs[i] * 0.7f + 0.1f * h2);
                var pts = new List<Vector3>();
                const int P = 9;
                for (int j = 0; j <= P; j++)
                {
                    float u = j / (float)P;
                    var q = (1 - u) * (1 - u) * p0 + 2 * (1 - u) * u * c + u * u * tip;   // rises, then bends in over the golem
                    q += new Vector3(0.06f * Mathf.Sin(u * 9f + i), 0f, 0.05f * Mathf.Sin(u * 6f + i));
                    pts.Add(feet + q);
                }
                int id = tg.AddTube(pts, 0.17f + 0.05f * h, 0.035f, 0, seed + i);
                // A branch from about half way, curling outwards.
                int at = 4 + (i & 1);
                var bp = tg.Point(id, at);
                var br = new List<Vector3> { bp, bp + new Vector3(side * 0.22f, 0.1f, 0f), bp + new Vector3(side * 0.42f, 0.28f, -0.05f), bp + new Vector3(side * 0.48f, 0.52f, -0.1f) };
                tg.AddTube(br, 0.08f, 0.02f, 0, seed + 40 + i, id, at);
            }
            tg.Finish("HealthyRoots");
            var go = new GameObject("RootTrip");
            go.AddComponent<MeshFilter>().sharedMesh = tg.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = healthyRoot;
            tg.Animate(0f, 1f, 0f, 0f);
            return (go, tg);
        }

        // Healthy roots: the network's greens (the screen's roots and the map_root icon), a warm vein glowing in the cracks.
        Material MakeHealthyRoot()
        {
            var m = Toon("1d4a2c", "2b6b35", "3e8c3a", "8ac74b");
            m.SetFloat("_CrackGlow", 0.45f); m.SetColor("_CrackColor", Hex("f2d27a"));
            return m;
        }
    }
}
