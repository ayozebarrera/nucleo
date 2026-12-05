using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>A boss arena's raised water (M3's flood, design/combate/jefes-mecanicas.md "M3"): a span of still deep
    /// water over the arena floor whose level the boss moves smoothly. It is drawn with the room's own water layers (the
    /// same shade, body, undulating surface band and rings as the grid's water, its edges on the rock's outline) and it
    /// answers <see cref="WaterAt"/> and <see cref="SurfaceAt"/> like the grid's water, so the golem swims in it with AGUA.
    /// Not part of the grid: the room's cells never change, and a reload of the room has no flood.</summary>
    public sealed partial class RoomView
    {
        GameObject floodGo;
        Mesh floodShade, floodBody, floodTop;
        WaterRipples floodRipples;
        float floodX0, floodX1, floodBottom, floodDepth;
        bool floodSet;

        /// <summary>Below this depth (m) the flood is not drawn and is not water.</summary>
        const float FloodMinDepth = 0.03f;

        /// <summary>The span the flood fills: from world x <paramref name="x0"/> to <paramref name="x1"/> over the floor at
        /// world y <paramref name="bottom"/>. The level starts at 0 (<see cref="SetFloodDepth"/>).</summary>
        public void SetFlood(float x0, float x1, float bottom)
        {
            ClearFlood();
            var a = transform.InverseTransformPoint(new Vector3(x0, bottom, 0f));
            var b = transform.InverseTransformPoint(new Vector3(x1, bottom, 0f));
            floodX0 = Mathf.Min(a.x, b.x); floodX1 = Mathf.Max(a.x, b.x); floodBottom = a.y; floodDepth = 0f; floodSet = true;
            var agua = kit?.agua ?? new AguaConfig();
            var look = kit?.biome?.waterLook ?? new WaterLook();
            var tint = kit?.biome != null && ColorUtility.TryParseHtmlString("#" + kit.biome.water, out var bc) ? bc : new Color(0.4f, 0.9f, 0.85f);
            floodGo = new GameObject("Flood");
            floodGo.transform.SetParent(transform, false);
            var keep = waterGo; waterGo = floodGo; // Part() parents to waterGo
            try
            {
                floodShade = new Mesh { name = "FloodShade" }; floodShade.MarkDynamic();
                floodBody = new Mesh { name = "FloodBody" }; floodBody.MarkDynamic();
                floodTop = new Mesh { name = "FloodSurface" }; floodTop.MarkDynamic();
                if (look.shade > 0f)
                {
                    // what is under the water takes its colour (the boss swimming under it): the multiply layer
                    var sm = Water(tint, 12f, 1f, agua, look);
                    sm.SetColor("_Color", Color.Lerp(Color.white, tint * 0.8f, look.shade));
                    sm.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.DstColor);
                    sm.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                    sm.renderQueue = 3005;
                    Part("Shade", floodShade, sm);
                }
                Part("Body", floodBody, Water(tint, 10f, agua.bodyGlow, agua, look));
                Part("Surface", floodTop, Water(tint, 9f, agua.surfaceGlow, agua, look));
                if (look.rippleGlow > 0f)
                {
                    var rgo = Part("Ripples", new Mesh { name = "FloodRipples" }, Water(tint, 11f, 1f, agua, look));
                    floodRipples = rgo.AddComponent<WaterRipples>();
                    floodRipples.Init(rgo.GetComponent<MeshFilter>(), AguaConfig.OverlayZ - 0.07f);
                }
            }
            finally { waterGo = keep; }
            floodGo.SetActive(false);
        }

        /// <summary>The flood's depth over its floor (m); 0 or less hides it.</summary>
        public void SetFloodDepth(float depth)
        {
            if (!floodSet || floodGo == null) return;
            depth = Mathf.Max(0f, depth);
            bool on = depth >= FloodMinDepth;
            floodGo.SetActive(on);
            if (Mathf.Abs(depth - floodDepth) < 1e-4f && on == (floodDepth >= FloodMinDepth)) return;
            floodDepth = depth;
            if (on) BuildFloodMeshes();
        }

        /// <summary>World y of the flood's surface, or null when there is no flood up.</summary>
        public float? FloodLevel => floodSet && floodDepth >= FloodMinDepth ? transform.TransformPoint(new Vector3(0f, floodBottom + floodDepth, 0f)).y : null;

        /// <summary>Removes the flood (the boss is gone, or the room is reloaded).</summary>
        public void ClearFlood()
        {
            if (floodGo != null) Destroy(floodGo);
            floodGo = null; floodRipples = null; floodSet = false; floodDepth = 0f;
        }

        bool InFlood(Vector3 local) =>
            floodSet && floodDepth >= FloodMinDepth && local.x >= floodX0 && local.x <= floodX1
            && local.y >= floodBottom - 0.25f && local.y < floodBottom + floodDepth;

        // the surface's rest line (room space) over a point in the flood's span that is not far above it, or null
        float? FloodSurface(Vector3 local)
        {
            if (!floodSet || floodDepth < FloodMinDepth || local.x < floodX0 || local.x > floodX1) return null;
            float level = floodBottom + floodDepth;
            return local.y >= floodBottom - 0.25f && local.y <= level + 3f ? level : null;
        }

        bool FloodRipple(Vector3 world, float strength)
        {
            var l = transform.InverseTransformPoint(world);
            if (!(FloodSurface(l) is float level)) return false;
            floodRipples?.Spawn(new Vector2(l.x, level), strength);
            return true;
        }

        // One quad per metre column over the span: the body (to just under the band), the multiply shade (to the band's
        // top, cut by the shader along the undulating line) and the surface band; the edges on the rock's outline
        // (ShoreWarp), as the grid's water.
        void BuildFloodMeshes()
        {
            const float Z = AguaConfig.OverlayZ;
            float rest = floodBottom + floodDepth;
            var bv = new List<Vector3>(); var bt = new List<int>(); var bu = new List<Vector2>();
            var sv = new List<Vector3>(); var st = new List<int>(); var su = new List<Vector2>();
            var tv = new List<Vector3>(); var tt = new List<int>(); var tu = new List<Vector2>();
            float bandLo = Mathf.Max(floodBottom, rest - BandBelow), bandHi = rest + BandAbove;
            for (float x = floodX0; x < floodX1 - 1e-3f;)
            {
                float nx = Mathf.Min(floodX1, Mathf.Floor(x + 1f + 1e-4f));
                float w = nx - x;
                if (bandLo > floodBottom + 1e-3f) QuadUv(bv, bt, bu, x, floodBottom, w, bandLo - floodBottom, Z, 0f, rest - floodBottom, rest - bandLo);
                QuadUv(sv, st, su, x, floodBottom, w, bandHi - floodBottom, Z + 0.01f, 0f, floodBottom - rest, BandAbove);
                int i = tv.Count;
                tv.Add(new Vector3(x, bandLo, Z - 0.05f)); tv.Add(new Vector3(nx, bandLo, Z - 0.05f));
                tv.Add(new Vector3(nx, bandHi, Z - 0.05f)); tv.Add(new Vector3(x, bandHi, Z - 0.05f));
                float dl = Mathf.Min(x - floodX0, floodX1 - x), dr = Mathf.Min(nx - floodX0, floodX1 - nx);
                float lo = bandLo - rest;
                tu.Add(new Vector2(dl, lo)); tu.Add(new Vector2(dr, lo)); tu.Add(new Vector2(dr, BandAbove)); tu.Add(new Vector2(dl, BandAbove));
                tt.Add(i); tt.Add(i + 2); tt.Add(i + 1); tt.Add(i); tt.Add(i + 3); tt.Add(i + 2);
                x = nx;
            }
            foreach (var list in new[] { bv, sv, tv })
                for (int i = 0; i < list.Count; i++) list[i] = ShoreWarp(list[i]);
            Fill(floodBody, bv, bt, bu); Fill(floodShade, sv, st, su); Fill(floodTop, tv, tt, tu);
        }

        static void Fill(Mesh m, List<Vector3> v, List<int> t, List<Vector2> uv)
        {
            m.Clear();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
        }
    }
}
