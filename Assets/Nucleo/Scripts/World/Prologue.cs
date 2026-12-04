using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Shared helpers of the prologue's objects: third-party models (OBJ) recoloured from the biome.</summary>
    static class PrologueArt
    {
        /// <summary>A model of the kit, its bottom centred on the parent's origin, <paramref name="height"/> m tall (or its
        /// own size × <paramref name="scale"/> when height is 0).</summary>
        public static GameObject Model(RoomKit kit, string name, Transform parent, Func<string, Material> map, float height, Vector3 scale = default)
        {
            if (kit == null || !kit.models.TryGetValue(name, out var asset)) { Debug.LogWarning("[Prologue] no model " + name); return null; }
            if (!kit.parsed.TryGetValue(name, out var parts)) { parts = ObjLoader.Load(asset.text, name); kit.parsed[name] = parts; }
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Bounds b = parts[0].Mesh.bounds;
            foreach (var p in parts) b.Encapsulate(p.Mesh.bounds);
            foreach (var p in parts)
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var mats = new Material[p.Materials.Count];
                for (int k = 0; k < mats.Length; k++) mats[k] = map(p.Materials[k]);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.transform.localScale = height > 0f ? Vector3.one * (height / Mathf.Max(0.01f, b.size.y)) : (scale == default ? Vector3.one : scale);
            return root;
        }

        /// <summary>The biome's prop colours for the Kenney town groups ("prop.town_wood"...), or <paramref name="fallback"/>.</summary>
        public static Func<string, Material> PropMap(RoomKit kit, Material fallback) => q =>
            kit != null && kit.mats.TryGetValue("prop." + q, out var m) ? m : fallback;

        /// <summary>A forged bar from its foot (origin) up <paramref name="len"/> m: a six-sided prism whose rings wander a
        /// little (hammered, not turned), or a flat strap (<paramref name="flat"/>).</summary>
        public static Mesh Bar(float len, float radius, int seed, bool flat = false)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int S = 6; int rings = Mathf.Max(2, Mathf.CeilToInt(len / 0.5f) + 1);
            for (int j = 0; j < rings; j++)
            {
                float y = len * j / (rings - 1f);
                float ox = (ProcMesh.Hash(j, seed, 1, 31) - 0.5f) * radius * 0.6f, oz = (ProcMesh.Hash(j, seed, 2, 31) - 0.5f) * radius * 0.6f;
                float rr = radius * (0.85f + 0.3f * ProcMesh.Hash(j, seed, 3, 31));
                for (int i = 0; i < S; i++)
                {
                    float a = i * Mathf.PI * 2f / S + seed * 0.4f;
                    v.Add(new Vector3(ox + Mathf.Cos(a) * rr * (flat ? 1.6f : 1f), y, oz + Mathf.Sin(a) * rr * (flat ? 0.45f : 1f)));
                }
            }
            for (int j = 0; j < rings - 1; j++)
                for (int i = 0; i < S; i++)
                {
                    int a0 = j * S + i, a1 = j * S + (i + 1) % S, b0 = a0 + S, b1 = a1 + S;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            return ProcMesh.Flat(v, t, "Bar");
        }

        /// <summary>A flat-shaded ring (one chain link) in the XY plane, <paramref name="len"/> long.</summary>
        public static Mesh Link(float len, float thick)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int N = 10, M = 4;
            float rx = len * 0.5f - thick, ry = len * 0.32f - thick;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                {
                    float a = i * Mathf.PI * 2f / N, c = j * Mathf.PI * 2f / M;
                    var centre = new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, 0f);
                    var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(centre + dir * Mathf.Cos(c) * thick + Vector3.forward * Mathf.Sin(c) * thick);
                }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                {
                    int a0 = i * M + j, a1 = i * M + (j + 1) % M, b0 = ((i + 1) % N) * M + j, b1 = ((i + 1) % N) * M + (j + 1) % M;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            return ProcMesh.Flat(v, t, "ChainLink");
        }
    }

    /// <summary>'R': the iron bars of the giant's cell (P1). Solid until the friend unlocks them; then they slide up.
    /// Kenney's pole fence modules (CC0), each one turned and set a little differently.</summary>
    public sealed class CellBarsEntity : RoomEntity
    {
        GameObject solid; Transform bars; float openT = -1f;
        /// <summary>Thinnest bar's radius (m). At 0.045 only the moonlit rim of each bar showed: the gate read as a column
        /// of white lines (salas-flojas P1); at this weight the dark iron itself reads, with the rim along its edge.</summary>
        const float BarRadius = 0.085f;
        /// <summary>Flag set when the cell is open.</summary>
        public const string OpenFlag = "P1:celda";

        /// <inheritdoc/>
        protected override void Build()
        {
            bars = new GameObject("Bars").transform;
            bars.SetParent(transform, false);
            var iron = ZoneGame.Current != null ? ZoneGame.Current.MakeToon("110e17", "1c1924", "3f3b45", "5f5a5c") : kit.dark;
            // a gate of forged bars seen a little from the side: seven uprights staggered across the cell's depth, each
            // its own thickness, lean and kink, held by two crooked straps; ends buried in the floor and the vault
            float h = Cells.height + 0.6f, bottom = -Cells.height * 0.5f - 0.3f;
            const int n = 7;
            var tops = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), r1 = ProcMesh.Hash(i, 3, 7, 11), r2 = ProcMesh.Hash(i, 5, 2, 13);
                float x = Mathf.Lerp(-0.38f, 0.38f, u) + (r1 - 0.5f) * 0.08f, z = Mathf.Lerp(-0.75f, 0.75f, u);
                var go = new GameObject("Bar");
                go.transform.SetParent(bars, false);
                go.transform.localPosition = new Vector3(x, bottom, z);
                go.transform.localRotation = Quaternion.Euler((r2 - 0.5f) * 3f, r1 * 90f, (r1 - 0.5f) * 2.5f);
                go.AddComponent<MeshFilter>().sharedMesh = PrologueArt.Bar(h, BarRadius + 0.025f * r2, i);
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
                tops.Add(new Vector3(x, 0f, z));
            }
            for (int k = 0; k < 2; k++)
            {
                float y = k == 0 ? -Cells.height * 0.5f + 1.1f : Cells.height * 0.5f - 1.4f + ProcMesh.Hash(k, 1, 1, 5) * 0.3f;
                var a = tops[0]; var b = tops[n - 1];
                var go = new GameObject("Strap");
                go.transform.SetParent(bars, false);
                var mid = (a + b) * 0.5f; mid.y = y;
                go.transform.localPosition = mid;
                var d = b - a;
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                go.transform.localPosition = mid - d * 0.5f;
                go.transform.Rotate(0f, 0f, (k == 0 ? 2f : -3f), Space.Self);
                go.AddComponent<MeshFilter>().sharedMesh = PrologueArt.Bar(d.magnitude + 0.1f, BarRadius * 0.9f, 20 + k, flat: true);
                go.AddComponent<MeshRenderer>().sharedMaterial = iron;
            }
            if (state.Flag(OpenFlag)) bars.localPosition = new Vector3(0f, Cells.height + 0.6f, 0f);
            else solid = RoomView.SolidBox(transform, Cells);
        }

        /// <summary>A vignette's still: the bars up (open) or down (closed) at once, without touching the save.</summary>
        public void Show(bool open)
        {
            openT = -1f;
            bars.localPosition = new Vector3(0f, open ? Cells.height + 0.6f : 0f, 0f);
            if (open && solid != null) { Destroy(solid); solid = null; }
            else if (!open && solid == null) solid = RoomView.SolidBox(transform, Cells);
        }

        /// <summary>Unlocks the cell: the bars rise into the ceiling.</summary>
        public void Open()
        {
            if (state.Flag(OpenFlag)) return;
            state.SetFlag(OpenFlag);
            if (solid != null) Destroy(solid);
            openT = 0f;
            Nucleo.Audio.NucleoAudio.Current?.Play("gate_open", transform.position, 0.8f);
        }

        void Update()
        {
            if (openT < 0f) return;
            openT += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(openT / 1.4f));
            bars.localPosition = new Vector3(0f, k * (Cells.height + 0.6f), 0f);
            if (k >= 1f) openT = -1f;
        }
    }

    /// <summary>'E': the stake barrier that shuts the crack's edge off from the village (P3): always solid, taller than the
    /// golem's jump. What is seen is built with the village dressing (RoomView.StakeBarrier).</summary>
    public sealed class BarrierEntity : RoomEntity
    {
        /// <inheritdoc/>
        protected override void Build() => RoomView.SolidBox(transform, Cells);
    }
}
