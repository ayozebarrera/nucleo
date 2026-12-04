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

        /// <summary>A straight round rod from its foot (origin) up <paramref name="len"/> m, smooth-shaded, with
        /// <paramref name="sides"/> sides: a forged bar whose lit edge is one clean band (the cell gate, salas-flojas-4).</summary>
        public static Mesh Rod(float len, float radius, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j < 2; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * radius, j * len, Mathf.Sin(a) * radius));
                }
            int row = sides + 1;
            for (int i = 0; i < sides; i++) t.AddRange(new[] { i, i + row, i + 1, i + 1, i + row, i + 1 + row });
            var m = new Mesh { name = "Rod" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>A flat-shaded box centred on its origin (<paramref name="w"/> along x, <paramref name="h"/> along y,
        /// <paramref name="d"/> along z): a strap, a rivet head or a lock plate.</summary>
        public static Mesh Plate(float w, float h, float d)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 e = new Vector3(w, h, d) * 0.5f;
            void Face(Vector3 n, Vector3 u, Vector3 r)
            {
                int i = v.Count;
                Vector3 c = Vector3.Scale(n, e);
                Vector3 uu = Vector3.Scale(u, e), rr = Vector3.Scale(r, e);
                v.Add(c - uu - rr); v.Add(c + uu - rr); v.Add(c + uu + rr); v.Add(c - uu + rr);
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            Face(Vector3.back, Vector3.up, Vector3.right); Face(Vector3.forward, Vector3.up, Vector3.left);
            Face(Vector3.up, Vector3.forward, Vector3.right); Face(Vector3.down, Vector3.back, Vector3.right);
            Face(Vector3.left, Vector3.up, Vector3.back); Face(Vector3.right, Vector3.up, Vector3.forward);
            return ProcMesh.Flat(v, t, "Plate");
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
    /// A forged gate turned mostly toward the camera (salas-flojas-4): five straight round bars, evenly spaced, through two
    /// flat cross straps riveted at each bar and a lock plate, so it reads as a cell door and not as a column of lines.</summary>
    public sealed class CellBarsEntity : RoomEntity
    {
        GameObject solid; Transform bars; float openT = -1f;
        /// <summary>Bar radius (m). The old gate (seven hammered bars nearly edge-on, salas-flojas-3) overlapped into a
        /// column of jagged moonlit lines; straight, smooth bars this thick show the dark iron with a clean rim.</summary>
        const float BarRadius = 0.09f;
        /// <summary>Bars of the gate, half its width across the view (m) and half its depth (m): the gate is turned about
        /// 30 degrees from facing the camera, so the bars spread out across the cell instead of stacking.</summary>
        const int BarCount = 5;
        const float HalfWidth = 0.62f, HalfDepth = 0.3f;
        /// <summary>Flag set when the cell is open.</summary>
        public const string OpenFlag = "P1:celda";

        /// <inheritdoc/>
        protected override void Build()
        {
            bars = new GameObject("Bars").transform;
            bars.SetParent(transform, false);
            var iron = ZoneGame.Current != null ? ZoneGame.Current.MakeToon("110e17", "1c1924", "3f3b45", "5f5a5c") : kit.dark;
            float h = Cells.height + 0.6f, bottom = -Cells.height * 0.5f - 0.3f;
            Vector3 Across(float u) => new Vector3(Mathf.Lerp(-HalfWidth, HalfWidth, u), 0f, Mathf.Lerp(-HalfDepth, HalfDepth, u));
            for (int i = 0; i < BarCount; i++)
                Part("Bar", PrologueArt.Rod(h, BarRadius, 8), iron, Across(i / (BarCount - 1f)) + Vector3.up * bottom, Quaternion.identity);
            // the straps: flat iron across all the bars (a little past the outer ones), level, one low and one high
            var a = Across(-0.06f); var b = Across(1.06f); var d = b - a;
            float[] strapY = { -Cells.height * 0.5f + 0.9f, Cells.height * 0.5f - 1.1f };
            foreach (float y in strapY)
            {
                var strap = Part("Strap", PrologueArt.Plate(d.magnitude, 0.2f, 0.07f), iron, (a + b) * 0.5f + Vector3.up * y, Quaternion.identity);
                strap.transform.localRotation = Quaternion.FromToRotation(Vector3.right, d.normalized);
                // a rivet where each bar crosses the strap, on the camera side
                for (int i = 0; i < BarCount; i++)
                    Part("Rivet", PrologueArt.Plate(0.09f, 0.09f, 0.05f), iron, Across(i / (BarCount - 1f)) + new Vector3(0f, y, -BarRadius - 0.03f), Quaternion.Euler(0f, 0f, 45f));
            }
            // the lock: a plate on the low strap by the cell's opening side, its keyhole a dark slot
            var lockAt = Across(0.75f) + new Vector3(0f, strapY[0], -BarRadius - 0.05f);
            Part("Lock", PrologueArt.Plate(0.26f, 0.32f, 0.08f), iron, lockAt, Quaternion.identity);
            if (state.Flag(OpenFlag)) bars.localPosition = new Vector3(0f, Cells.height + 0.6f, 0f);
            else solid = RoomView.SolidBox(transform, Cells);
        }

        GameObject Part(string name, Mesh mesh, Material m, Vector3 at, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(bars, false);
            go.transform.localPosition = at;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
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
