using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The Serpent seen through the lake window (L14, design/mapa/salas-repetitivas.md § 3 N4): the same model at the same
    /// size as in her arena (no copy, never scaled), swimming past behind the glass now and then while she is alive. No
    /// mind, no hit boxes: <see cref="SerpentPasses"/> says when she passes and where her head goes; the body follows the
    /// head along its trail with her own travelling S (<see cref="SerpentBody"/>), dorsal side up whichever way she swims.
    /// </summary>
    public sealed partial class CrystalSerpent
    {
        SerpentPasses passes;
        LakeWindowConfig windowCfg;
        Transform roomSpace;
        bool passerShown;

        /// <summary>The passes (null when this is the arena's serpent).</summary>
        public SerpentPasses Passes => passes;

        /// <summary>Builds her behind the lake window: <paramref name="window"/> is the opening in room space
        /// (<paramref name="room"/>'s), <see cref="LakeWindowConfig.passDepth"/> the depth she swims at.</summary>
        public void BuildPasser(ZoneGame g, SerpentConfig config, IReadOnlyDictionary<string, TextAsset> modelSet, LakeWindowConfig wc, Rect window, Transform room, int seed)
        {
            game = g; cfg = config ?? new SerpentConfig(); models = modelSet; windowCfg = wc ?? new LakeWindowConfig(); roomSpace = room;
            Z = (room != null ? room.position.z : 0f) + windowCfg.passDepth;
            MakeMaterials();
            BuildHead();
            BuildBody();
            foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c); // seen, never touched
            segCols.Clear();
            passes = new SerpentPasses(windowCfg, window, segDist[segDist.Length - 1] + 1f, seed);
            Show(false);
            Debug.Log($"[Window] serpent behind the glass: body {segDist[segDist.Length - 1] + 1f:F1} m, first pass in {passes.Wait:F1}s, depth {windowCfg.passDepth:F1}");
        }

        Vector2 World(Vector2 roomXY) => roomSpace != null ? (Vector2)roomSpace.TransformPoint(new Vector3(roomXY.x, roomXY.y, 0f)) : roomXY;

        void Show(bool on)
        {
            passerShown = on;
            if (head != null) head.gameObject.SetActive(on);
            if (segs != null) foreach (var t in segs) if (t != null) t.gameObject.SetActive(on);
        }

        void StartPass()
        {
            float len = segDist[segDist.Length - 1] + 1f;
            int dir = passes.Direction;
            // the body laid out behind the head along the same line (out of sight, behind the wall), not rolled up
            chain = new SerpentChain(World(passes.HeadAt(-len - 1f)), len, 0.1f, new Vector2(-dir, 0f));
            for (float s = -len - 1f; s <= passes.Travelled; s += 0.1f) chain.MoveHead(World(passes.HeadAt(s)));
            headPos = chain.Head;
            body.Amp = windowCfg.bodyWave; body.AmpVel = 0f;
            headRot = Quaternion.identity;
            headFacing = dir;
            Show(true);
            Debug.Log($"[Window] serpent pass {passes.Count} {(dir > 0 ? "right" : "left")} t={Time.timeSinceLevelLoad:F2}");
        }

        void UpdatePasser(float dt)
        {
            if (passes == null || head == null) return;
            life += dt;
            bool was = passes.Active;
            bool on = passes.Tick(dt);
            if (!on) { if (passerShown) Show(false); return; }
            if (!was) StartPass();
            var before = chain.Head;
            headPos = World(passes.Head);
            chain.MoveHead(headPos);
            body.Tick(dt, windowCfg.bodyWave, dt > 0f ? Vector2.Distance(before, headPos) / dt : 0f, 2.2f);
            chain.At(0.35f, out var along);
            var target = Orient(along, ref headFacing);
            headRot = Quaternion.Slerp(headRot == Quaternion.identity ? target : headRot, target, 1f - Mathf.Exp(-dt * 8f));
            head.position = new Vector3(headPos.x, headPos.y, Z);
            head.rotation = headRot;
            jaw.localRotation = Quaternion.Euler(4f + Mathf.Sin(life * 1.7f) * 3f, 0f, 0f); // breathing, the mouth barely open
            Pose(dt);
        }
    }
}
