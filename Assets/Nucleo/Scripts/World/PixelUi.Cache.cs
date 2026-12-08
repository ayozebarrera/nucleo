using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // ------------------------------------------------------------------ cached layers (production/qa/rendimiento/informe.md,
    // «Mapa e inventario: dibujo en caché»). The map, the inventory and the pause menu drew every letter, icon layer and
    // stone frame layer as its own IMGUI draw, every frame: 1 900–2 400 draws, the costliest screens of the game. A
    // layer records the draws of one frame instead of making them; the "still" ones go into a screen-sized texture,
    // redrawn only when one of them changes (another page, a moved selection), and the texture is drawn back over the
    // panel. The "live" draws (a blinking cursor, a bobbing crystal: LiveBegin / LiveEnd), and any later draw that
    // covers one of them, are made on top every frame in their order (UiLayerPlan). Same pixels: the texture is sRGB
    // like the screen, so the draws blend in it exactly as on the screen; the panel's stone is opaque, so its pixels
    // do not depend on the world behind and are copied back without blending; only the panel's cut corners (where the
    // world shows through) are blended. -nucleoUiDirect draws everything directly as before (A/B comparisons).
    public static partial class PixelUi
    {
        /// <summary>One cached screen layer (the map screen, the pause menu): its texture and what is drawn in it.</summary>
        public sealed class Layer
        {
            internal RenderTexture rt;
            internal readonly List<Cmd> still = new();
            internal bool valid, toldDirect;
            /// <summary>Times the texture was redrawn (QA, tests).</summary>
            public int Renders { get; internal set; }
            /// <summary>Draws made directly on the last frame (live and moved ones; all of them when it could not cache).</summary>
            public int DirectDraws { get; internal set; }
            /// <summary>True if the last frame was drawn from the texture.</summary>
            public bool Cached { get; internal set; }

            /// <summary>Frees the texture (it is made again on the next draw).</summary>
            public void Release()
            {
                if (rt != null) { rt.Release(); Object.Destroy(rt); rt = null; }
                valid = false; still.Clear();
            }
        }

        internal struct Cmd
        {
            public Texture tex; public Rect r, uv; public bool coords; public Color color; public Matrix4x4 m; public bool live;

            public bool SameAs(in Cmd o) => ReferenceEquals(tex, o.tex) && coords == o.coords && r.Equals(o.r) && (!coords || uv.Equals(o.uv))
                && color.Equals(o.color) && m.Equals(o.m);
        }

        static Layer recording;
        static readonly List<Cmd> rec = new();
        static readonly List<Rect> recBounds = new();
        static readonly List<bool> recLive = new(), recMoved = new();
        static int liveDepth;
        static bool? direct;

        /// <summary>True when layers are drawn directly, without the cache: -nucleoUiDirect, any graphics API other
        /// than Metal, or the gamma compensation on (PixelUi.Gamma: the check measured the direct draws only). The
        /// setter overrides the first two (tests, QA).</summary>
        public static bool CacheOff
        {
            // Metal only: the texture copy pass (flipped draw into the sRGB texture, NucleoUiLayer back over the panel)
            // is verified on macOS only. On a Windows PC (D3D11) the map lost its whole stone panel, rooms and legend and
            // the pause panel came out a flat dark navy box; until it is checked on D3D/Vulkan, those draw directly.
            get => (direct ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoUiDirect") >= 0
                || SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Metal) || TintRaw;
            set => direct = value;
        }

        /// <summary>Starts recording the draws of <paramref name="layer"/> (only on the Repaint event, where IMGUI
        /// draws; other events pass straight through). Pair with <see cref="EndLayer"/>.</summary>
        public static void BeginLayer(Layer layer)
        {
            if (CacheOff || recording != null || Event.current == null || Event.current.type != EventType.Repaint) return;
            recording = layer; rec.Clear(); liveDepth = 0;
        }

        /// <summary>The draws until <see cref="LiveEnd"/> change on their own (time-driven blinks and bobs): they are
        /// made every frame, never cached.</summary>
        public static void LiveBegin() => liveDepth++;

        /// <summary>Ends <see cref="LiveBegin"/>.</summary>
        public static void LiveEnd() => liveDepth = Mathf.Max(0, liveDepth - 1);

        // Every draw of the kit goes through these two.
        static void Emit(Rect r, Texture tex)
        {
            if (memo != null) memo.cmds.Add(new Cmd { tex = tex, r = r, color = GUI.color, m = GUI.matrix });
            if (recording != null) { rec.Add(new Cmd { tex = tex, r = r, color = GUI.color, m = GUI.matrix, live = liveDepth > 0 }); return; }
            GUI.DrawTexture(r, tex);
        }

        static void Emit(Rect r, Texture tex, Rect uv)
        {
            if (memo != null) memo.cmds.Add(new Cmd { tex = tex, r = r, uv = uv, coords = true, color = GUI.color, m = GUI.matrix });
            if (recording != null) { rec.Add(new Cmd { tex = tex, r = r, uv = uv, coords = true, color = GUI.color, m = GUI.matrix, live = liveDepth > 0 }); return; }
            GUI.DrawTextureWithTexCoords(r, tex, uv);
        }

        /// <summary>
        /// The draws of a block of code that worked them out from data that has not changed (the world page's rooms,
        /// production/qa/rendimiento/analisis.md «basura por frame»): kept from the last repaint they were made in and
        /// made again from the list, without running the code (and its allocations) again. The owner decides when the
        /// data changed (<see cref="Valid"/> false). Draws only: what the block computed is the owner's to keep.
        /// </summary>
        public sealed class Memo
        {
            internal readonly List<Cmd> cmds = new();
            internal int gen; // GammaGeneration it was recorded in: its colours are stale after the compensation changes
            /// <summary>True once a block was recorded; set false when what it drew from changed.</summary>
            public bool Valid { get; set; }
        }

        static Memo memo;

        static bool Repainting => Event.current != null && Event.current.type == EventType.Repaint;

        /// <summary>Starts recording the draws of a block into <paramref name="m"/> (on repaint only; elsewhere the
        /// block just runs). Pair with <see cref="MemoEnd"/>.</summary>
        public static void MemoBegin(Memo m)
        {
            if (m == null || memo != null || !Repainting) return;
            memo = m; m.cmds.Clear(); m.Valid = false;
        }

        /// <summary>Ends <see cref="MemoBegin"/>: the block can be replayed from now on.</summary>
        public static void MemoEnd(Memo m)
        {
            if (memo != m || m == null) return;
            memo = null; m.Valid = true; m.gen = GammaGeneration;
        }

        /// <summary>Makes the recorded draws of <paramref name="m"/> again, in order and with their colour and GUI
        /// matrix (into the layer being recorded, if any). Outside a repaint there is nothing to draw: true as well.
        /// False if it holds nothing valid (then run the block).</summary>
        public static bool MemoReplay(Memo m)
        {
            if (m == null || !m.Valid || m.gen != GammaGeneration) return false;
            if (!Repainting) return true;
            if (memo != null) { foreach (var c in m.cmds) memo.cmds.Add(c); } // a block inside a block being recorded
            if (recording != null)
            {
                bool live = liveDepth > 0;
                foreach (var c in m.cmds) { var k = c; k.live = live; rec.Add(k); }
                return true;
            }
            var m0 = GUI.matrix; var c0 = GUI.color;
            foreach (var c in m.cmds) Replay(c);
            Restore(m0, c0);
            return true;
        }

        /// <summary>
        /// Ends the layer: <paramref name="panel"/> (GUI units under the current matrix) is the part of the screen the
        /// texture covers, an opaque stone frame (<see cref="Frame.Panel"/>) whose corners are cut by
        /// <paramref name="corner"/> game pixels. Redraws the texture if any still draw changed, draws it, then the live
        /// draws. If a still draw reaches outside the panel, the frame is drawn directly instead.
        /// </summary>
        public static void EndLayer(Layer layer, Rect panel, int corner = 3)
        {
            if (recording != layer || layer == null) return;
            recording = null;
            var m0 = GUI.matrix; var c0 = GUI.color;
            float k = m0.m00;
            var region = Rect.MinMaxRect(Mathf.Round(panel.xMin * k + m0.m03), Mathf.Round(panel.yMin * m0.m11 + m0.m13), Mathf.Round(panel.xMax * k + m0.m03), Mathf.Round(panel.yMax * m0.m11 + m0.m13));
            recBounds.Clear(); recLive.Clear();
            foreach (var c in rec)
            {
                recBounds.Add(UiLayerPlan.Cover(c.r, new Vector2(c.m.m00, c.m.m11), new Vector2(c.m.m03, c.m.m13)));
                recLive.Add(c.live);
            }
            bool fits = UiLayerPlan.Split(recBounds, recLive, region, recMoved);
            int w = Screen.width, h = Screen.height;
            if (!fits || w <= 0 || h <= 0 || !BlitReady())
            {
                if (!layer.toldDirect) { layer.toldDirect = true; Debug.Log($"[PixelUi] layer drawn directly ({rec.Count} draws; fits={fits})"); }
                layer.Cached = false; layer.DirectDraws = rec.Count;
                foreach (var c in rec) Replay(c);
                Restore(m0, c0); rec.Clear();
                return;
            }
            if (layer.rt == null || !layer.rt.IsCreated() || layer.rt.width != w || layer.rt.height != h)
            {
                layer.Release();
                layer.rt = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0) { sRGB = true, useMipMap = false, msaaSamples = 1 })
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "PixelUi layer" };
                layer.rt.Create();
            }
            // Same still draws as the texture holds?
            bool same = layer.valid;
            int n = 0;
            for (int i = 0; i < rec.Count && same; i++)
            {
                if (recMoved[i]) continue;
                if (n >= layer.still.Count || !rec[i].SameAs(layer.still[n])) same = false;
                n++;
            }
            if (same && n != layer.still.Count) same = false;
            if (!same)
            {
                layer.still.Clear();
                for (int i = 0; i < rec.Count; i++) if (!recMoved[i]) layer.still.Add(rec[i]);
                var prev = RenderTexture.active;
                RenderTexture.active = layer.rt;
                GL.Clear(false, true, new Color(0f, 0f, 0f, 0f));
                // Unity renders into a texture upside down (and samples it the other way up); drawing the GUI flipped
                // as well puts every draw on the very same device pixels as on the screen, so the rasteriser rounds
                // texel and edge ties the same way (without it a room's inner line on the map could land a row off).
                var flip = Matrix4x4.TRS(new Vector3(0f, h, 0f), Quaternion.identity, new Vector3(1f, -1f, 1f));
                foreach (var c in layer.still) Replay(c, flip);
                RenderTexture.active = prev;
                layer.valid = true;
                layer.Renders++;
                if (layer.Renders == 1) Debug.Log($"[PixelUi] layer cached: {layer.still.Count} still draws in the texture, {rec.Count - layer.still.Count} drawn every frame");
            }
            // The texture back over the panel: the opaque stone copied as it is (a cross that leaves out the four cut
            // corners), the corners blended (their cut-off pixels are clear in the texture: the world shows through).
            GUI.matrix = Matrix4x4.identity; GUI.color = Color.white;
            float cs = Mathf.Min(corner * k, Mathf.Floor(region.width / 2f), Mathf.Floor(region.height / 2f));
            Blit(layer.rt, Rect.MinMaxRect(region.xMin + cs, region.yMin, region.xMax - cs, region.yMax), false);
            Blit(layer.rt, Rect.MinMaxRect(region.xMin, region.yMin + cs, region.xMin + cs, region.yMax - cs), false);
            Blit(layer.rt, Rect.MinMaxRect(region.xMax - cs, region.yMin + cs, region.xMax, region.yMax - cs), false);
            if (cs > 0f)
            {
                Blit(layer.rt, new Rect(region.xMin, region.yMin, cs, cs), true);
                Blit(layer.rt, new Rect(region.xMax - cs, region.yMin, cs, cs), true);
                Blit(layer.rt, new Rect(region.xMin, region.yMax - cs, cs, cs), true);
                Blit(layer.rt, new Rect(region.xMax - cs, region.yMax - cs, cs, cs), true);
            }
            int direct = 0;
            for (int i = 0; i < rec.Count; i++) if (recMoved[i]) { Replay(rec[i]); direct++; }
            layer.Cached = true; layer.DirectDraws = direct;
            Restore(m0, c0); rec.Clear();
        }

        // The pass that draws the texture back (Shaders/Resources/NucleoUiLayer.shader): IMGUI's own texture draw reads
        // an sRGB texture without decoding it (one encode too light), this one returns the stored colour exactly.
        static Material copyMat, blendMat;
        static bool blitTried;

        static bool BlitReady()
        {
            if (copyMat != null && blendMat != null) return true;
            if (blitTried) return false;
            blitTried = true;
            var sh = Resources.Load<Shader>("NucleoUiLayer");
            if (sh == null || !sh.isSupported) { Debug.LogWarning("[PixelUi] NucleoUiLayer shader missing: layers drawn directly"); return false; }
            copyMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            copyMat.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.One); copyMat.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.Zero);
            blendMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            blendMat.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); blendMat.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return true;
        }

        // Part r (screen pixels) of the layer texture, drawn at the same place.
        static void Blit(RenderTexture rt, Rect r, bool blend)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            float w = rt.width, h = rt.height;
            var uv = new Rect(r.x / w, r.yMax / h, r.width / w, -r.height / h); // drawn flipped (EndLayer): GUI row y is texture row y
            Graphics.DrawTexture(r, rt, uv, 0, 0, 0, 0, blend ? blendMat : copyMat);
        }

        static void Replay(in Cmd c) => Replay(c, Matrix4x4.identity, false);

        static void Replay(in Cmd c, Matrix4x4 pre, bool flipped = true)
        {
            var m = flipped ? pre * c.m : c.m;
            if (!GUI.matrix.Equals(m)) GUI.matrix = m;
            GUI.color = c.color;
            if (c.coords) GUI.DrawTextureWithTexCoords(c.r, c.tex, c.uv);
            else GUI.DrawTexture(c.r, c.tex);
        }

        static void Restore(Matrix4x4 m, Color c)
        {
            if (!GUI.matrix.Equals(m)) GUI.matrix = m;
            GUI.color = c;
        }
    }
}
