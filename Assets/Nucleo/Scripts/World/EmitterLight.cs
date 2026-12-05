using System.Collections.Generic;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Light that comes out of its emitter's shape (luces-emisor, 2026-12-05; design/arte/luz-zonas.md "Luz desde el
    /// emisor"). The visual audit found every lamp, crystal, relic, barrier and forge fire wearing the same round halo in
    /// three rings (NucleoLight mode 7). Following the N3 heart, a glow here is the emitter's own silhouette grown outward in
    /// two or three flat steps (never a circle, never stacked rings), and the light falls on what is near it: a pool on the
    /// ground at a lamp's foot, a lit band on the floor in front of a fire. Each emitter gets its own period and phase of
    /// its material's rhythm (flame, crystal, breath, molten), baked into the mesh, so no two lamps flicker together.
    /// Shapes and rhythms are pure functions (tested in EmitterLightTests); every number is data
    /// (Resources/luz-zonas.json, "emitters").
    /// </summary>
    public static class EmitterLight
    {
        /// <summary>Angular sectors of a silhouette: enough for a crystal's spikes, few enough to stay a shape.</summary>
        public const int Sectors = 28;

        static ZoneLightFile file; static bool loaded;

        /// <summary>The emitter block of that kind from luz-zonas.json (cached), or a default one.</summary>
        public static EmitterLightDef Def(string kind)
        {
            if (!loaded) { file = ZoneLight.Load(); loaded = true; }
            return file?.EmitterFor(kind) ?? new EmitterLightDef { kind = kind };
        }

        /// <summary>
        /// The silhouette of a set of points (already in the glow's plane: x right, y up) seen from the front: for each of
        /// <paramref name="sectors"/> angles round their bounds' centre, the farthest point in that sector. The result is a
        /// star-shaped outline in angle order (spikes stay spikes), with <paramref name="centre"/> the point it is star-shaped
        /// from. Empty sectors take the nearer of their neighbours' radii, so a gap never pulls the outline into the centre.
        /// </summary>
        public static Vector2[] Silhouette(IList<Vector2> pts, out Vector2 centre, int sectors = Sectors)
        {
            centre = Vector2.zero;
            if (pts == null || pts.Count == 0) return System.Array.Empty<Vector2>();
            var min = pts[0]; var max = pts[0];
            foreach (var p in pts) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            centre = (min + max) * 0.5f;
            var best = new Vector2?[sectors]; var bestR = new float[sectors];
            foreach (var p in pts)
            {
                var d = p - centre;
                float r = d.magnitude;
                if (r < 1e-5f) continue;
                int s = Mathf.Clamp(Mathf.FloorToInt((Mathf.Atan2(d.y, d.x) + Mathf.PI) / (2f * Mathf.PI) * sectors), 0, sectors - 1);
                if (r > bestR[s]) { bestR[s] = r; best[s] = p; }
            }
            var o = new Vector2[sectors];
            for (int s = 0; s < sectors; s++)
            {
                if (best[s].HasValue) { o[s] = best[s].Value; continue; }
                // an empty sector: the nearer neighbour's radius at the sector's middle angle
                float r = float.MaxValue;
                for (int k = 1; k < sectors && r == float.MaxValue; k++)
                {
                    int a = (s + k) % sectors, b = (s - k + sectors) % sectors;
                    if (best[a].HasValue) r = Mathf.Min(r, bestR[a]);
                    if (best[b].HasValue) r = Mathf.Min(r, bestR[b]);
                }
                if (r == float.MaxValue) r = 0.01f;
                float ang = -Mathf.PI + (s + 0.5f) / sectors * 2f * Mathf.PI;
                o[s] = centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
            }
            return o;
        }

        /// <summary>The outline grown outward by <paramref name="d"/> m: mitred along the edges' normals (the heart's
        /// <c>ProcMesh.Dilate</c>), or, where that would fold a spiky outline over itself, each point pushed out along its ray
        /// from <paramref name="centre"/>. Always star-shaped from the centre.</summary>
        public static Vector2[] Grow(IList<Vector2> outline, Vector2 centre, float d)
        {
            var mitred = Nucleo.VisualTest.ProcMesh.Dilate(outline, d);
            if (StarShaped(mitred, centre)) return mitred;
            var r = new Vector2[outline.Count];
            for (int i = 0; i < r.Length; i++)
            {
                var v = outline[i] - centre;
                float m = v.magnitude;
                r[i] = m < 1e-5f ? outline[i] : outline[i] + v / m * d;
            }
            return r;
        }

        /// <summary>True if the outline turns once round <paramref name="centre"/>, every point a step further round in
        /// angle (a fan of triangles from the centre then covers it once, so an additive glow never doubles up).</summary>
        public static bool StarShaped(IList<Vector2> outline, Vector2 centre)
        {
            int n = outline.Count;
            if (n < 3) return false;
            float turn = 0f;
            for (int i = 0; i < n; i++)
            {
                var a = outline[i] - centre; var b = outline[(i + 1) % n] - centre;
                if (a.sqrMagnitude < 1e-10f || b.sqrMagnitude < 1e-10f) return false;
                float step = Vector2.SignedAngle(a, b);
                if (step <= 0f) return false; // counter-clockwise, strictly
                turn += step;
            }
            return Mathf.Abs(turn - 360f) < 1f;
        }

        /// <summary>Shortest over longest distance from the centre to the outline: 1 is a circle, a crystal cluster or a
        /// lantern's head is well under it.</summary>
        public static float Roundness(IList<Vector2> outline, Vector2 centre)
        {
            float lo = float.MaxValue, hi = 0f;
            foreach (var p in outline) { float r = (p - centre).magnitude; lo = Mathf.Min(lo, r); hi = Mathf.Max(hi, r); }
            return hi <= 0f ? 1f : lo / hi;
        }

        /// <summary>The emitter's own period (s) and phase (0-1) of its material's rhythm, drawn from where it stands: the
        /// period within <c>period ± periodSpread</c>, the phase anywhere. Two lamps never pulse in step.</summary>
        public static Vector2 Rhythm(Vector3 at, EmitterLightDef def)
        {
            float h1 = Hash01(at, 17.31f), h2 = Hash01(at, 91.7f);
            float period = Mathf.Max(0.05f, def.period * (1f + def.periodSpread * (2f * h1 - 1f)));
            return new Vector2(period, h2);
        }

        static float Hash01(Vector3 p, float salt)
        {
            float x = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f + p.z * 37.719f + salt) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>
        /// The glow mesh: the outline grown by each of <c>def.steps</c> (m, inner first), outer drawn first, each a fan from
        /// <paramref name="centre"/> carrying its gain (uv1.x) and the emitter's rhythm (uv). Additive steps stack, so the
        /// light is brightest against the emitter and falls off in flat steps of its own shape. Built round the outline's
        /// own coordinates (put it where the outline's origin is).
        /// </summary>
        public static Mesh Glow(IList<Vector2> outline, Vector2 centre, EmitterLightDef def, Vector2 rhythm, float scale = 1f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            int n = def.steps == null ? 0 : def.steps.Length;
            for (int s = n - 1; s >= 0; s--)
            {
                float gain = def.gains != null && s < def.gains.Length ? def.gains[s] : 0.3f;
                if (gain <= 0f) continue;
                Fan(Grow(outline, centre, def.steps[s] * scale), centre, gain, rhythm, v, uv, g, t);
            }
            return Build("EmitterGlow", v, uv, g, t);
        }

        /// <summary>A flat shape in one step (gain 1): a lit glass, a molten surface, a kiln's mouth.</summary>
        public static Mesh Flat(IList<Vector2> outline, Vector2 centre, Vector2 rhythm, float gain = 1f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            Fan(outline, centre, gain, rhythm, v, uv, g, t);
            return Build("EmitterFlat", v, uv, g, t);
        }

        /// <summary>
        /// The light an emitter throws on the ground under it, seen from the side: a low band hugging the floor line
        /// (bottom flat at y 0), <paramref name="halfW"/> m to each side and <paramref name="h"/> m high at its middle, its
        /// top edge falling to the ground at the ends; one band per step of <c>def.poolSteps</c> (share of the width, inner
        /// first), the inner ones shorter and brighter. Not an ellipse: the top is a ragged ridge from
        /// <paramref name="seed"/>, and the ends are cut where the light grazes away.
        /// </summary>
        public static Mesh Pool(float halfW, float h, EmitterLightDef def, Vector2 rhythm, int seed)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            int n = def.poolSteps == null ? 0 : def.poolSteps.Length;
            const int cols = 9;
            for (int s = n - 1; s >= 0; s--)
            {
                float k = def.poolSteps[s], w = halfW * k, gain = def.poolGains != null && s < def.poolGains.Length ? def.poolGains[s] : 0.2f;
                if (gain <= 0f || w <= 0f) continue;
                int b = v.Count;
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols, x = -w + 2f * w * u;
                    // the ridge: highest under the light, ragged, down to the ground at the ends
                    float rise = Mathf.Pow(1f - Mathf.Abs(2f * u - 1f), 0.6f) * h * (0.5f + 0.5f * k);
                    float rag = 1f + 0.22f * Nucleo.VisualTest.ProcMesh.Hash(c, s, 311, seed);
                    v.Add(new Vector3(x, 0f, 0f)); v.Add(new Vector3(x, rise * rag, 0f));
                    for (int q = 0; q < 2; q++) { uv.Add(rhythm); g.Add(new Vector4(gain, 0f, 0f, 0f)); }
                    if (c == 0) continue;
                    int a = b + (c - 1) * 2;
                    t.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
                }
            }
            return Build("EmitterPool", v, uv, g, t);
        }

        /// <summary>
        /// The glow of a ribbon (a stream of molten metal, a crack): the ribbon given by its <paramref name="left"/> and
        /// <paramref name="right"/> edges (pairs down its length) grown sideways by each of <c>def.steps</c>, outer first,
        /// stacked like <see cref="Glow"/>. The light hugs the stream's own sway and widening, never an oval round it.
        /// </summary>
        public static Mesh Strip(IList<Vector2> left, IList<Vector2> right, EmitterLightDef def, Vector2 rhythm)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            int n = def.steps == null ? 0 : def.steps.Length, rows = Mathf.Min(left.Count, right.Count);
            for (int s = n - 1; s >= 0; s--)
            {
                float gain = def.gains != null && s < def.gains.Length ? def.gains[s] : 0.3f, d = def.steps[s];
                if (gain <= 0f || rows < 2) continue;
                int b = v.Count;
                for (int r = 0; r < rows; r++)
                {
                    // the grown edge tapers to the stream's own width at both ends: the light leaves the crack and lands
                    float end = Mathf.Min(r, rows - 1 - r) / Mathf.Max(1f, (rows - 1) * 0.15f);
                    float dd = d * Mathf.Clamp01(end);
                    v.Add(new Vector3(left[r].x - dd, left[r].y, 0f)); v.Add(new Vector3(right[r].x + dd, right[r].y, 0f));
                    for (int q = 0; q < 2; q++) { uv.Add(rhythm); g.Add(new Vector4(gain, 0f, 0f, 0f)); }
                    if (r == 0) continue;
                    int a = b + (r - 1) * 2;
                    t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
            return Build("EmitterStrip", v, uv, g, t);
        }

        /// <summary>
        /// Light rising behind a ridge (the forge's fire glowing up from below the mid band's hill): for each of
        /// <c>def.steps</c> (m above the ridge, inner first) a band from <paramref name="under"/> m below the ridge line
        /// <paramref name="ridge"/> (x ascending) up to the ridge plus that step, its top ragged from <paramref name="seed"/>,
        /// so the light follows the hill's own outline instead of hanging in the air as discs.
        /// </summary>
        public static Mesh Ridge(IList<Vector2> ridge, float under, EmitterLightDef def, Vector2 rhythm, int seed)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            int n = def.steps == null ? 0 : def.steps.Length;
            for (int s = n - 1; s >= 0; s--)
            {
                float gain = def.gains != null && s < def.gains.Length ? def.gains[s] : 0.3f;
                if (gain <= 0f || ridge.Count < 2) continue;
                int b = v.Count;
                for (int r = 0; r < ridge.Count; r++)
                {
                    float rag = 0.65f + 0.35f * (0.5f + 0.5f * Nucleo.VisualTest.ProcMesh.Hash(r, s, 317, seed));
                    v.Add(new Vector3(ridge[r].x, ridge[r].y - under, 0f)); v.Add(new Vector3(ridge[r].x, ridge[r].y + def.steps[s] * rag, 0f));
                    for (int q = 0; q < 2; q++) { uv.Add(rhythm); g.Add(new Vector4(gain, 0f, 0f, 0f)); }
                    if (r == 0) continue;
                    int a = b + (r - 1) * 2;
                    t.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
                }
            }
            return Build("EmitterRidge", v, uv, g, t);
        }

        /// <summary>
        /// Heat rising from a mouth of molten metal: <paramref name="count"/> thin strands from the mouth's width
        /// (<paramref name="halfW"/> m) up <paramref name="h"/> m, thinning to nothing; the shader sways them in a wave that
        /// runs up (NucleoLight mode 13, _Rhythm.w), so the air above the crucible shimmers.
        /// </summary>
        public static Mesh Shimmer(float halfW, float h, int count, float width, Vector2 rhythm, float gain, int seed)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            const int rows = 6;
            for (int c = 0; c < count; c++)
            {
                float x0 = -halfW + 2f * halfW * (c + 0.5f + 0.3f * Nucleo.VisualTest.ProcMesh.Hash(c, 1, 319, seed)) / count;
                float hh = h * (0.6f + 0.4f * (0.5f + 0.5f * Nucleo.VisualTest.ProcMesh.Hash(c, 2, 319, seed)));
                int b = v.Count;
                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows, w = width * (1f - u);
                    v.Add(new Vector3(x0 - w * 0.5f, hh * u, 0f)); v.Add(new Vector3(x0 + w * 0.5f, hh * u, 0f));
                    for (int q = 0; q < 2; q++) { uv.Add(rhythm); g.Add(new Vector4(gain, 0f, 0f, 0f)); }
                    if (r == 0) continue;
                    int a = b + (r - 1) * 2;
                    t.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
                }
            }
            return Build("EmitterShimmer", v, uv, g, t);
        }

        /// <summary>
        /// The centre line and half-width of a hanging strand (<see cref="Nucleo.VisualTest.ProcMesh.Strand(int, float, float, float, float)"/>,
        /// same arguments) seen from the front once turned by <paramref name="rot"/>: one point per ring of the strand,
        /// from where it hangs (the origin) to its tip. The algae's light is drawn along it (halos-agua).
        /// </summary>
        public static void StrandLine(int seed, float length, float radius, float sway, float tipLength, Quaternion rot, List<Vector2> line, List<float> halfW)
        {
            line.Clear(); halfW.Clear();
            int segs = Mathf.Max(2, Mathf.CeilToInt(length / 0.25f));
            if (tipLength > 0f) segs += 2;
            for (int i = 0; i <= segs; i++)
            {
                float y = length * i / segs, k = i / (float)segs;
                float r = radius * Mathf.Lerp(Nucleo.VisualTest.ProcMesh.StrandTopScale, Nucleo.VisualTest.ProcMesh.StrandTipScale, k);
                if (tipLength > 0f && y > length - tipLength)
                    r = radius * Mathf.Lerp(Nucleo.VisualTest.ProcMesh.StrandTipScale, Nucleo.VisualTest.ProcMesh.StrandPointScale, (y - (length - tipLength)) / tipLength);
                var o = Nucleo.VisualTest.ProcMesh.StrandOffset(seed, y, sway);
                var c = rot * new Vector3(o.x, y, o.y);
                line.Add(new Vector2(c.x, c.y)); halfW.Add(r);
            }
        }

        /// <summary>The flat band (0 = root) of a stalk's segment <paramref name="seg"/> of <paramref name="segs"/>, cut
        /// into <paramref name="bands"/>.</summary>
        public static int StalkBand(int seg, int segs, int bands) => Mathf.Clamp(Mathf.FloorToInt((seg + 0.5f) / Mathf.Max(1, segs) * bands), 0, Mathf.Max(0, bands - 1));

        /// <summary>A stalk band's phase: the emitter's own, run behind by <c>def.ripple</c> per band down the stalk.</summary>
        public static float StalkPhase(float phase, int band, EmitterLightDef def) => Mathf.Repeat(phase + band * def.ripple, 1f);

        /// <summary>
        /// The light of a glowing stalk (an alga, a jelly's strand; halos-agua): the light lives in the strand itself, not
        /// in a disc round it. A bright core <c>def.coreWidth</c> m to each side of its centre <paramref name="line"/> (at
        /// depth <paramref name="coreZ"/>, in front of the strand) and, if <paramref name="grown"/>, the strand's own width
        /// (<paramref name="halfW"/>) grown by each of <c>def.steps</c> (outer first, at <paramref name="glowZ"/>, behind
        /// it). Cut down its length into the flat bands of <c>def.along</c> (each band's light a share, brightest at the
        /// tips for algae), each band a step behind in phase (<c>def.ripple</c>), so the dip runs down the stalk.
        /// </summary>
        public static Mesh Stalk(IList<Vector2> line, IList<float> halfW, EmitterLightDef def, Vector2 rhythm, float coreZ, float glowZ, bool grown = true)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            int rows = Mathf.Min(line.Count, halfW.Count);
            if (rows < 2) return Build("EmitterStalk", v, uv, g, t);
            int bands = def.along != null && def.along.Length > 0 ? def.along.Length : 1;
            // each row's sideways normal (averaged over its two segments, so the quads meet without gaps)
            var nrm = new Vector2[rows];
            for (int r = 0; r < rows; r++)
            {
                var d = line[Mathf.Min(rows - 1, r + 1)] - line[Mathf.Max(0, r - 1)];
                nrm[r] = d.sqrMagnitude < 1e-10f ? Vector2.right : new Vector2(-d.y, d.x).normalized;
            }
            void Layer(float extra, bool core, float gain, float z)
            {
                if (gain <= 0f) return;
                for (int r = 0; r < rows - 1; r++)
                {
                    int band = StalkBand(r, rows - 1, bands);
                    float share = def.along != null && def.along.Length > 0 ? def.along[band] : 1f;
                    if (share <= 0f) continue;
                    var ph = new Vector2(rhythm.x, StalkPhase(rhythm.y, band, def));
                    int b = v.Count;
                    for (int q = 0; q < 2; q++)
                    {
                        float w = core ? extra : halfW[r + q] + extra;
                        var c = line[r + q]; var n = nrm[r + q] * w;
                        v.Add(new Vector3(c.x - n.x, c.y - n.y, z)); v.Add(new Vector3(c.x + n.x, c.y + n.y, z));
                        for (int k = 0; k < 2; k++) { uv.Add(ph); g.Add(new Vector4(gain * share, 0f, 0f, 0f)); }
                    }
                    t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });
                }
            }
            int n0 = grown && def.steps != null ? def.steps.Length : 0;
            for (int s = n0 - 1; s >= 0; s--)
                Layer(def.steps[s], false, def.gains != null && s < def.gains.Length ? def.gains[s] : 0.3f, glowZ);
            if (def.coreWidth > 0f) Layer(def.coreWidth, true, def.coreGain, coreZ);
            return Build("EmitterStalk", v, uv, g, t);
        }

        /// <summary>
        /// Light inside a body (a jelly's bell; halos-agua): its outline shrunk toward <paramref name="centre"/> to each
        /// share of <c>def.inner</c> (outer first) and dropped by up to <paramref name="drop"/> m (the light sits low in the
        /// bell), each a flat fan adding its <c>def.innerGains</c>: stacked, the middle of the bell is the brightest, in flat
        /// steps of the bell's own shape.
        /// </summary>
        public static Mesh Inner(IList<Vector2> outline, Vector2 centre, EmitterLightDef def, Vector2 rhythm, float drop = 0f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var g = new List<Vector4>(); var t = new List<int>();
            int n = def.inner == null ? 0 : def.inner.Length;
            for (int s = 0; s < n; s++)
            {
                float k = def.inner[s], gain = def.innerGains != null && s < def.innerGains.Length ? def.innerGains[s] : 0.3f;
                if (k <= 0f || gain <= 0f) continue;
                var c = centre + Vector2.down * drop * (1f - k);
                var o = new Vector2[outline.Count];
                for (int i = 0; i < o.Length; i++) o[i] = c + (outline[i] - centre) * k;
                Fan(o, c, gain, rhythm, v, uv, g, t);
            }
            return Build("EmitterInner", v, uv, g, t);
        }

        static void Fan(IList<Vector2> o, Vector2 centre, float gain, Vector2 rhythm, List<Vector3> v, List<Vector2> uv, List<Vector4> g, List<int> t)
        {
            int b = v.Count;
            v.Add(new Vector3(centre.x, centre.y, 0f));
            foreach (var p in o) v.Add(new Vector3(p.x, p.y, 0f));
            for (int i = 0; i <= o.Count; i++) { uv.Add(rhythm); g.Add(new Vector4(gain, 0f, 0f, 0f)); }
            for (int i = 0; i < o.Count; i++)
            {
                // counter-clockwise outline: (centre, i+1, i) faces the camera at -z
                t.Add(b); t.Add(b + 1 + (i + 1) % o.Count); t.Add(b + 1 + i);
            }
        }

        static Mesh Build(string name, List<Vector3> v, List<Vector2> uv, List<Vector4> g, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, g); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The emitter light material (NucleoLight mode 13) from the light shader's material
        /// <paramref name="lightBase"/>: additive by default; <paramref name="opaque"/> writes its colour as is (a lit glass
        /// or a molten surface in an exact palette colour).</summary>
        public static Material Material(Material lightBase, string hex, EmitterLightDef def, bool opaque = false)
        {
            var m = new Material(lightBase) { name = "Emitter_" + def.kind };
            m.SetColor("_Color", NucleoPalette.Hex(hex).linear);
            m.SetFloat("_Intensity", def.intensity);
            m.SetFloat("_Mote", 13f);
            m.SetVector("_Rhythm", new Vector4(RhythmKind(def.rhythm), def.depth, Mathf.Max(1f, def.dipSteps), Mathf.Max(0f, def.sway)));
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)(opaque ? UnityEngine.Rendering.BlendMode.Zero : UnityEngine.Rendering.BlendMode.One));
            if (opaque) m.SetFloat("_Intensity", 1f);
            return m;
        }

        /// <summary>The shader's rhythm index of a rhythm name (luz-zonas.json): steady 0, flame 1, crystal 2, breath 3, molten 4.</summary>
        public static float RhythmKind(string rhythm) => rhythm switch
        {
            "flame" => 1f, "crystal" => 2f, "breath" => 3f, "molten" => 4f, _ => 0f,
        };

        /// <summary>
        /// The front silhouette of every mesh under <paramref name="root"/> (its renderers' vertices, in the space of
        /// <paramref name="space"/>, x and y), only the points at or above <paramref name="minY"/> in that space. For a model
        /// put in the room: the lantern's head, a brazier's bowl, a crystal cluster.
        /// </summary>
        public static List<Vector2> FrontPoints(GameObject root, Transform space, float minY = float.MinValue)
        {
            var pts = new List<Vector2>();
            if (root == null) return pts;
            var tmp = new List<Vector3>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                mf.sharedMesh.GetVertices(tmp);
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var p in tmp)
                {
                    var q = m.MultiplyPoint3x4(p);
                    if (q.y >= minY) pts.Add(new Vector2(q.x, q.y));
                }
            }
            return pts;
        }

        /// <summary>The front points of a mesh under a local transform (x and y of <paramref name="m"/> applied to its vertices).</summary>
        public static List<Vector2> FrontPoints(Mesh mesh, Matrix4x4 m)
        {
            var pts = new List<Vector2>();
            if (mesh == null) return pts;
            var tmp = new List<Vector3>(); mesh.GetVertices(tmp);
            foreach (var p in tmp) { var q = m.MultiplyPoint3x4(p); pts.Add(new Vector2(q.x, q.y)); }
            return pts;
        }

        /// <summary>
        /// A glow for a prop built by code: the front silhouette of every mesh under <paramref name="root"/> (its own space,
        /// points at or above <paramref name="minY"/>) grown in <paramref name="def"/>'s steps (times
        /// <paramref name="scale"/>), as a child "Glow" <paramref name="back"/> m behind it in <paramref name="mat"/>. Call it
        /// before adding anything else that should not shape the light. <paramref name="salt"/> picks its rhythm (props are
        /// often built before they are placed).
        /// </summary>
        public static GameObject GlowUnder(Transform root, Material mat, EmitterLightDef def, float back, int salt, float scale = 1f, float minY = float.MinValue)
        {
            var pts = FrontPoints(root.gameObject, root, minY);
            if (pts.Count < 3) return null;
            var outline = Silhouette(pts, out var c);
            var go = new GameObject("Glow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(c.x, c.y, back);
            go.AddComponent<MeshFilter>().sharedMesh = Glow(Around(outline, c), Vector2.zero, def, Rhythm(new Vector3(salt * 0.731f, salt * 0.173f, 0f), def), scale);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>The outline moved so <paramref name="centre"/> is the origin (for a glow put at the centre).</summary>
        public static Vector2[] Around(IList<Vector2> outline, Vector2 centre)
        {
            var r = new Vector2[outline.Count];
            for (int i = 0; i < r.Length; i++) r[i] = outline[i] - centre;
            return r;
        }
    }
}

namespace Nucleo.World
{
    /// <summary>
    /// The room's one direction of light (luces-emisor; design/arte/luz-zonas.md "Una sola dirección"). The audit found
    /// three families of rays crossing in an X (the composite's fan from the key, the opening's shafts at -12 to -17°, the
    /// crystals' near-vertical rays). Now every ray in a room is parallel at its zone's <c>shaftTilt</c>, each shaft
    /// strays at most <see cref="Jitter"/> degrees so they do not read as ruled lines, and a crystal's ray is short.
    /// </summary>
    public static class RayDirection
    {
        /// <summary>Most a shaft strays from the room's tilt (degrees, either way).</summary>
        public const float Jitter = 1.5f;

        static Nucleo.Rendering.ZoneLightFile file; static bool loaded;

        /// <summary>The zone's tilt (degrees, a shaft's Euler z) from luz-zonas.json, or the file's default.</summary>
        public static float Tilt(string biome)
        {
            if (!loaded) { file = Nucleo.Rendering.ZoneLight.Load(); loaded = true; }
            var l = file?.LightFor(biome);
            return l != null ? l.shaftTilt : new Nucleo.Rendering.ZoneLightDef().shaftTilt;
        }

        /// <summary>The zone's longest crystal ray against its cluster's size (luz-zonas.json crystalRayK).</summary>
        public static float CrystalRayK(string biome)
        {
            if (!loaded) { file = Nucleo.Rendering.ZoneLight.Load(); loaded = true; }
            var l = file?.LightFor(biome);
            return l != null ? l.crystalRayK : new Nucleo.Rendering.ZoneLightDef().crystalRayK;
        }

        /// <summary>A shaft's own angle: the room's tilt strayed by up to <see cref="Jitter"/> from <paramref name="h01"/> (0-1).</summary>
        public static float ShaftAngle(float tilt, float h01) => tilt + (Mathf.Clamp01(h01) * 2f - 1f) * Jitter;

        /// <summary>True if no two of these angles (degrees) differ by more than two jitters: one family, no X.</summary>
        public static bool OneFamily(IEnumerable<float> angles)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var a in angles) { lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); }
            return hi < lo || hi - lo <= 2f * Jitter + 1e-3f;
        }

        /// <summary>A crystal's ray: as long as the room lets it fall, but never more than <paramref name="maxK"/> times
        /// the cluster's size (short: light near the crystal, not a beam to the floor).</summary>
        public static float CrystalRayLength(float clear, float size, float maxK) => Mathf.Max(0f, maxK <= 0f ? clear : Mathf.Min(clear, size * maxK));

        /// <summary>Whether the zone's crystal rays show only while their crystal is in view (luz-zonas.json crystalRayInView).</summary>
        public static bool CrystalRayInView(string biome)
        {
            if (!loaded) { file = Nucleo.Rendering.ZoneLight.Load(); loaded = true; }
            var l = file?.LightFor(biome);
            return l != null ? l.crystalRayInView : true;
        }
    }
}
