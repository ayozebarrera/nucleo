using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Being under the water, felt (bajo-agua, 2026-12-05): the room's water as a map the shaders read
    /// (<c>_NucleoWaterMap</c>: for each water cell the height of the surface over it), so NucleoToon throws the surface's
    /// caustics on the floor, the rock and the golem, fading in flat steps with depth; where the water ends above a
    /// point (bubbles pop there); the specks drifting in the water. Only for biomes whose "underwater" block is on.</summary>
    public sealed partial class RoomView
    {
        static readonly int WaterMapId = Shader.PropertyToID("_NucleoWaterMap"), WaterMapRectId = Shader.PropertyToID("_NucleoWaterMapRect"),
            CausticId = Shader.PropertyToID("_NucleoCaustic"), CausticColorId = Shader.PropertyToID("_NucleoCausticColor");
        /// <summary>Map value of a cell that is not water.</summary>
        const float NoWater = -1000f;
        /// <summary>Water closed by rock above (a siphon, a flooded tunnel): lit as if this far (m) under a surface.</summary>
        const float ClosedDepth = 1.5f;
        Texture2D waterMap;
        WaterMotes waterMotes;

        /// <summary>The underwater look of this room's biome, or null when it has none (or it is off).</summary>
        public UnderwaterLook Underwater => kit?.biome?.underwater != null && kit.biome.underwater.on ? kit.biome.underwater : null;

        /// <summary>World y where the water ends above <paramref name="world"/>: its surface's rest line, or the underside
        /// of the rock closing it; null when the point is not in water.</summary>
        public float? WaterCeiling(Vector3 world)
        {
            if (Grid == null || WaterAt(world) == null) return null;
            var l = transform.InverseTransformPoint(world);
            int x = Mathf.FloorToInt(l.x), y = Mathf.FloorToInt(l.y);
            int top = y;
            for (int guard = 0; WaterCells.IsWater(WaterChar(x, top + 1)) && guard < 512; guard++) top++;
            float rest = IsSolidish(Grid.At(x, top + 1)) ? top + 1f : top + SurfaceRest;
            return transform.TransformPoint(new Vector3(l.x, rest, 0f)).y;
        }

        /// <summary>Room-space y of the lowest open surface (water with air over it), or null without one: the drifting
        /// jellies of the mid band stay under it (RoomDressing.Drowned, BuildJellies).</summary>
        float? LowestOpenSurface()
        {
            if (Grid == null) return null;
            float? low = null;
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                    if (IsOpenSurface(x, y) && (low == null || y + SurfaceRest < low.Value)) low = y + SurfaceRest;
            return low;
        }

        // The map and the caustics' globals for this room (called whenever the water is built). Off: the map's rect has
        // no size and NucleoToon throws no caustics.
        void BuildUnderwater()
        {
            var u = Underwater;
            if (u == null || Grid == null || u.causticGlow <= 0f)
            {
                Shader.SetGlobalVector(WaterMapRectId, Vector4.zero);
                Shader.SetGlobalVector(CausticId, Vector4.zero);
                return;
            }
            if (waterMap == null || waterMap.width != Grid.W || waterMap.height != Grid.H)
            {
                if (waterMap != null) Destroy(waterMap);
                waterMap = new Texture2D(Grid.W, Grid.H, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "WaterMap" };
            }
            var px = new Color[Grid.W * Grid.H];
            bool any = false;
            for (int x = 0; x < Grid.W; x++)
            {
                for (int y = 0; y < Grid.H; y++)
                {
                    float v = NoWater;
                    if (WaterCells.IsWater(WaterChar(x, y)))
                    {
                        int top = y;
                        while (top < Grid.H && WaterCells.IsWater(WaterChar(x, top + 1))) top++;
                        v = IsSolidish(Grid.At(x, top + 1)) ? top + 1f + ClosedDepth : top + SurfaceRest;
                        any = true;
                    }
                    else v = WindowLightSurface(x, y); // L14: the lake's light through the window (RoomView.Window.cs)
                    px[y * Grid.W + x] = new Color(v, 0f, 0f, 0f);
                }
            }
            if (!any)
            {
                Shader.SetGlobalVector(WaterMapRectId, Vector4.zero);
                Shader.SetGlobalVector(CausticId, Vector4.zero);
                return;
            }
            waterMap.SetPixels(px);
            waterMap.Apply(false, false);
            var o = transform.position;
            Shader.SetGlobalTexture(WaterMapId, waterMap);
            Shader.SetGlobalVector(WaterMapRectId, new Vector4(o.x, o.y, Grid.W, Grid.H));
            Shader.SetGlobalVector(CausticId, new Vector4(u.causticGlow, u.causticScale, u.causticSpeed, u.causticDepth));
            var cc = !string.IsNullOrEmpty(u.causticColor) ? NucleoPalette.Hex(u.causticColor)
                : kit.biome != null && ColorUtility.TryParseHtmlString("#" + kit.biome.water, out var bc) ? bc : Color.white;
            Shader.SetGlobalColor(CausticColorId, cc.linear);
        }

        /// <summary>The specks drifting in the water (UnderwaterLook.motes*): one per so many water cells, in a random
        /// water cell's column from the bottom of its water to the top. Called by the zone once the room is built.</summary>
        public void BuildWaterMotes(Shader shader, float pixel)
        {
            if (waterMotes != null) { Destroy(waterMotes.gameObject); waterMotes = null; }
            var u = Underwater;
            if (u == null || shader == null || Grid == null || u.motesPerCell <= 0f || u.motesMax <= 0) return;
            var cells = new List<Vector2Int>();
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                    if (WaterCells.IsWater(WaterChar(x, y))) cells.Add(new Vector2Int(x, y));
            int n = Mathf.Min(u.motesMax, Mathf.RoundToInt(cells.Count * u.motesPerCell));
            if (n <= 0) return;
            var cols = new List<Vector3>(n);
            for (int i = 0; i < n; i++)
            {
                var c = cells[Mathf.Min(cells.Count - 1, (int)(H01(i, 1, 211) * cells.Count))];
                int bot = c.y, top = c.y;
                while (WaterCells.IsWater(WaterChar(c.x, bot - 1))) bot--;
                while (WaterCells.IsWater(WaterChar(c.x, top + 1))) top++;
                bool open = !IsSolidish(Grid.At(c.x, top + 1));
                cols.Add(new Vector3(c.x + H01(i, 2, 211), bot + 0.15f, top + (open ? SurfaceRest - 0.25f : 0.8f)));
            }
            var go = new GameObject("WaterMotes");
            go.transform.SetParent(transform, false);
            waterMotes = go.AddComponent<WaterMotes>();
            waterMotes.Init(shader, pixel, u, cols, seed);
        }

        void OnDestroy()
        {
            if (waterMap != null) Destroy(waterMap);
        }
    }
}
