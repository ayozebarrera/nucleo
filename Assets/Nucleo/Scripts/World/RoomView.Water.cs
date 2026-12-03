using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Deep water of a room (design/zonas/lagos-turquesa.md, LD11 letters): clean water '~', gentle current
    /// '{', strong currents '^' '&lt;' '&gt;', and murky water 'w' once AGUA purified it (LD3). Water cells are not
    /// solid; the giant asks <see cref="WaterAt"/> each step. The look is a translucent turquoise glow with a bright
    /// surface line and drifting streaks on the currents (agua.json look values, biome water colour).</summary>
    public sealed partial class RoomView
    {
        readonly HashSet<Vector2Int> openedWater = new();
        GameObject waterGo;

        /// <summary>Opens murky water cells: from now on they are clean deep water (LD3).</summary>
        public void OpenWater(Rect cells)
        {
            for (int y = (int)cells.yMin; y < (int)cells.yMax; y++)
                for (int x = (int)cells.xMin; x < (int)cells.xMax; x++) openedWater.Add(new Vector2Int(x, y));
            if (Grid != null) BuildWater();
        }

        char WaterChar(int x, int y)
        {
            char c = Grid.At(x, y);
            return c == 'w' && openedWater.Contains(new Vector2Int(x, y)) ? '~' : c;
        }

        /// <summary>Push of the current at a world point (zero in still water), or null when the point is not water.</summary>
        public Vector2? WaterAt(Vector3 world)
        {
            if (Grid == null) return null;
            var l = transform.InverseTransformPoint(world);
            int x = Mathf.FloorToInt(l.x), y = Mathf.FloorToInt(l.y);
            char c = WaterChar(x, y);
            if (!WaterCells.IsWater(c)) return null;
            var a = kit?.agua;
            if (a == null) return Vector2.zero;
            return WaterCells.Current(c, a, c == '{' ? GentleAt(x, y, a) : Vector2.zero);
        }

        Vector2 GentleAt(int x, int y, AguaConfig a)
        {
            foreach (var f in a.gentleFlows)
            {
                if (f.room != Def.id || string.IsNullOrEmpty(f.door)) continue;
                var cells = Grid.Cells(ch => ch == f.door[0]);
                if (cells.Count == 0) continue;
                var sum = Vector2.zero;
                foreach (var d in cells) sum += new Vector2(d.x + 0.5f, d.y + 0.5f);
                return WaterCells.GentleDir(new Vector2(x + 0.5f, y + 0.5f), sum / cells.Count, f.sign);
            }
            return Vector2.zero;
        }

        void BuildWater()
        {
            if (waterGo != null) Destroy(waterGo);
            var a = kit?.agua ?? new AguaConfig();
            var body = new List<Vector3>(); var bodyT = new List<int>(); var bodyUv = new List<Vector2>();
            var top = new List<Vector3>(); var topT = new List<int>(); var topUv = new List<Vector2>();
            var streaks = new List<(Vector3 at, Vector2 dir, float speed)>();
            for (int y = 0; y < Grid.H; y++)
                for (int x = 0; x < Grid.W; x++)
                {
                    char c = WaterChar(x, y);
                    if (!WaterCells.IsWater(c)) continue;
                    Quad(body, bodyT, bodyUv, x, y, 1f, 1f, -0.7f);
                    if (!WaterCells.IsWater(WaterChar(x, y + 1)) && !IsSolidish(Grid.At(x, y + 1))) Quad(top, topT, topUv, x, y + 0.88f, 1f, 0.12f, -0.75f);
                    if (WaterCells.IsCurrent(c) && ((x + y) & 1) == 0)
                    {
                        var push = WaterCells.Current(c, a, c == '{' ? GentleAt(x, y, a) : Vector2.zero);
                        if (push != Vector2.zero) streaks.Add((new Vector3(x + 0.5f, y + 0.5f, -0.8f), push.normalized, push.magnitude * a.streakSpeedK));
                    }
                }
            if (body.Count == 0) return;
            waterGo = new GameObject("DeepWater");
            waterGo.transform.SetParent(transform, false);
            var tint = kit.biome != null && ColorUtility.TryParseHtmlString("#" + kit.biome.water, out var bc) ? bc : new Color(0.4f, 0.9f, 0.85f);
            Part("Body", ProcMesh.Flat(body, bodyT, "DeepWater", bodyUv), Glow(tint, a.bodyGlow));
            if (top.Count > 0) Part("Surface", ProcMesh.Flat(top, topT, "WaterSurface", topUv), Glow(tint, a.surfaceGlow));
            if (streaks.Count == 0) return;
            var sm = Glow(tint, a.streakGlow);
            var drift = waterGo.AddComponent<WaterStreaks>();
            foreach (var s in streaks)
            {
                var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
                bool vertical = Mathf.Abs(s.dir.y) > 0.5f;
                float w = vertical ? 0.07f : a.streakLength, h = vertical ? a.streakLength : 0.07f;
                Quad(v, t, uv, -w / 2f, -h / 2f, w, h, 0f);
                var go = Part("Streak", ProcMesh.Flat(v, t, "Streak", uv), sm);
                go.transform.localPosition = s.at;
                drift.Add(go.transform, s.at, s.dir, s.speed);
            }
        }

        GameObject Part(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(waterGo.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // The waterfall's light material (additive light shader), as a flat turquoise glow.
        Material Glow(Color c, float intensity)
        {
            var m = new Material(kit.waterfall);
            m.SetFloat("_Mote", 2f); // soft fog mode with every uv at the centre: a flat, even glow
            m.SetColor("_Color", c);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        static void Quad(List<Vector3> v, List<int> t, List<Vector2> uv, float x, float y, float w, float h, float z)
        {
            int i = v.Count;
            v.Add(new Vector3(x, y, z)); v.Add(new Vector3(x + w, y, z)); v.Add(new Vector3(x + w, y + h, z)); v.Add(new Vector3(x, y + h, z));
            for (int k = 0; k < 4; k++) uv.Add(new Vector2(0.5f, 0.5f));
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }
    }

    /// <summary>Drifts the current streaks along their push inside their cell, looping.</summary>
    public sealed class WaterStreaks : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 at, Vector2 dir, float speed, float phase)> items = new();

        /// <summary>Adds a streak at <paramref name="at"/> drifting along <paramref name="dir"/>.</summary>
        public void Add(Transform t, Vector3 at, Vector2 dir, float speed) => items.Add((t, at, dir, speed, (at.x * 0.37f + at.y * 0.61f) % 1f));

        void Update()
        {
            float now = Time.time;
            foreach (var s in items)
            {
                float k = Mathf.Repeat(now * s.speed + s.phase, 1f) - 0.5f;
                s.t.localPosition = s.at + (Vector3)(s.dir * k);
            }
        }
    }
}
