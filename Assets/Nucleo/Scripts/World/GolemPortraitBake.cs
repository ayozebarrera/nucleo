using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Bakes the inventory's golem portrait from the real golem (tools/art/golem-retrato.sh runs the test player with
    /// <c>-nucleoGolemPortrait &lt;ui-sprites.txt&gt;</c>): the CC-BY model built exactly as the playable golem
    /// (<see cref="StoneGiant"/> with <see cref="GolemLook"/>'s materials: moss, amber core, the light in its cracks),
    /// standing in a slightly heroic three-quarter stance, rendered by two pixel cameras like the game's rig (colour, and
    /// normal + depth) at the portrait's own size, given the game's look by <see cref="GolemPortrait"/> (the nearer
    /// part's outline, creases, palette snap) and written into the kit's drawings as the <c>golem</c> picture (the kit
    /// adds the 1 px ink outline) and the <c>golem_cracks</c> map of the cracks the vetas sit in.
    /// <para>Baked, not live: the picture is the kit's own data like every other icon (ui-sprites.txt), costs nothing
    /// at runtime and cannot flicker; the game's golem shows neither the coraza nor the vetas, so a live render would
    /// not show more. Bake again whenever the golem's model, pose or materials change.</para>
    /// <para>It runs in the player, not the Editor, because the toon shader's colour pass needs the room's globals and
    /// renders wrong from an Editor batch run.</para>
    /// </summary>
    public static class GolemPortraitBake
    {
        /// <summary>Height of the golem in the portrait, in game pixels (the drawing; the outline adds 2).</summary>
        public const int FigureHeight = 86;
        /// <summary>Cracks to mark: the most vetas the golem can ever wear (vetas.json rules.maxSlots).</summary>
        public const int Cracks = 7;
        /// <summary>Three-quarter turn (degrees: the golem's front towards the camera) and the camera's pitch (negative
        /// looks up at it a little: the heroic angle). 70: the chest and both arms read, the near flank still shows.</summary>
        public static float Yaw = 70f, Pitch = -3f;
        /// <summary>The stance: body lean (degrees, negative forward; the walk's -8 straightened to a proud +2), the hands
        /// (facing space, model units) and how far out from the body the fists hang (apart, so the arms read).</summary>
        public static float Lean = 2f, HandsOut = 0.45f;
        /// <summary>Front and back hand targets.</summary>
        public static Vector2 FrontHand = new(0.2f, -1.0f), BackHand = new(0.1f, -1.0f); // upright, fists hanging by the knees
        /// <summary>How much the cracks glow (the stone's _CrackGlow; the game lights them while charging) and how
        /// dense they are (_CrackScale; the game's 5 is a dense web at the portrait's size). The stone is not darkened
        /// round them (_CrackDarken 0), so it keeps the game's exact ramp.</summary>
        public static float CrackGlow = 0.5f, CrackScale = 2.5f;
        /// <summary>The colours the portrait snaps to: the golem's own families in the game palette (stone, moss, the
        /// core's amber, earth for the darkened amber, cave dark for the deepest outline).</summary>
        public static string[] Palette()
        {
            var l = new List<string>();
            l.AddRange(NucleoPalette.Stone); l.AddRange(NucleoPalette.Grass.Take(3)); l.AddRange(NucleoPalette.Cave);
            l.AddRange(NucleoPalette.Earth); l.AddRange(GolemLook.Core); l.Add("f2a65a");
            return l.Distinct().ToList().ToArray();
        }

        /// <summary>Tuning from the command line ("yaw=38,pitch=-3,glow=0.5,scale=2.5"), to try a look without a build.</summary>
        public static void Tune(string spec)
        {
            var key = Key;
            foreach (var kv in (spec ?? "").Split(','))
            {
                var p = kv.Split('=');
                if (p.Length != 2 || !float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) continue;
                switch (p[0].Trim()) { case "yaw": Yaw = v; break; case "pitch": Pitch = v; break; case "glow": CrackGlow = v; break; case "scale": CrackScale = v; break;
                    case "kx": key.x = v; break; case "ky": key.y = v; break; case "kz": key.z = v; break;
                    case "lean": Lean = v; break; case "out": HandsOut = v; break;
                    case "fx": FrontHand.x = v; break; case "fy": FrontHand.y = v; break; case "bx": BackHand.x = v; break; case "by": BackHand.y = v; break; }
            }
            Key = key.normalized;
        }
        /// <summary>No crack anchor closer than this to the core (px): the chest's own light is not a crack.</summary>
        public const float CoreClear = 9f;
        /// <summary>Direction to the key light (world): upper left, in front, like the kit's frames.</summary>
        public static Vector3 Key = new Vector3(-0.42f, 0.59f, -0.69f).normalized; // mostly frontal: the figure reads on the dark panel
        /// <summary>Where the portrait golem stands: far below any room.</summary>
        static readonly Vector3 Stage = new(0f, -400f, 0f);

        const int Canvas = 128;
        const float Height = 2.4f; // the game's GiantHeight

        /// <summary>Builds, renders and rewrites the portrait in <paramref name="spritesPath"/>, then quits the player.</summary>
        public static IEnumerator Run(Shader toon, TextAsset model, string spritesPath)
        {
            yield return null; yield return null; // the room's globals are set
            int code = 0;
            try { Bake(toon, model, spritesPath); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            Application.Quit(code);
        }

        /// <summary>Renders the golem and rewrites its portrait in <paramref name="spritesPath"/>.</summary>
        public static void Bake(Shader toon, TextAsset model, string spritesPath)
        {
            if (toon == null || model == null) throw new Exception("[GolemPortrait] toon shader or golem model missing");
            var root = new GameObject("PortraitGolem");
            root.transform.position = Stage;
            var giant = new GameObject("GiantVisual").AddComponent<StoneGiant>();
            giant.transform.SetParent(root.transform, false);
            giant.transform.localScale = Vector3.one * (Height / 2.7f);
            var (stone, dark, core) = GolemLook.Make(toon);
            foreach (var m in new[] { stone, dark, core }) m.SetVector("_OwnKey", new Vector4(Key.x, Key.y, Key.z, 1f));
            foreach (var m in new[] { stone, dark })
            {
                m.SetFloat("_CrackGlow", CrackGlow); m.SetFloat("_CrackScale", CrackScale);
                m.SetFloat("_CrackDarken", 0f); m.SetVector("_CrackPulse", Vector4.zero);
            }
            giant.Build(model, stone, dark, core);
            var pose = StoneGiant.GiantPose.Idle;
            pose.lean = Lean;
            pose.frontHand = FrontHand; pose.backHand = BackHand;
            pose.frontHandZ = -HandsOut; pose.backHandZ = HandsOut; // the fists a little away from the body: arms read apart
            giant.Apply(pose);
            root.transform.rotation = Quaternion.Euler(0f, Yaw, 0f);

            float texel = Height / FigureHeight;
            var colour = Render(PixelCameraRig.ColorNear, texel, false);
            var normal = Render(PixelCameraRig.NormalPassNear, texel, true);

            var hexes = Palette().ToList();
            var pal = hexes.Select(hx => { var c = NucleoPalette.Hex(hx).linear; return new Vector3(c.r, c.g, c.b); }).ToList();
            var idx = GolemPortrait.Composite(colour.Select(c => new Vector3(c.r, c.g, c.b)).ToArray(), normal.Select(c => new Vector4(c.r, c.g, c.b, c.a)).ToArray(), Canvas, Canvas, pal);
            bool Amber(int k) => k >= 0 && IsAmber(hexes[k]);
            idx = GolemPortrait.Despeckle(idx, Canvas, Canvas, Amber);
            var box = GolemPortrait.Bounds(idx, Canvas, Canvas);
            if (box.width == 0) throw new Exception("[GolemPortrait] nothing rendered");
            idx = GolemPortrait.Crop(idx, Canvas, box);
            int w = box.width, h = box.height;

            // The core gem's centre, projected like the cameras do (orthographic, canvas centred on the look point).
            var cam = Cam(PixelCameraRig.ColorNear, texel);
            var local = cam.transform.InverseTransformPoint(giant.Core.position);
            UnityEngine.Object.Destroy(cam.gameObject);
            var corePx = new Vector2(Canvas / 2f + local.x / texel - box.x, Canvas / 2f - local.y / texel - box.y);
            var centre = new Vector2((w - 1) / 2f, (h - 1) / 2f);
            var anchors = GolemPortrait.CrackAnchors(idx, w, h, Amber, Cracks, corePx, CoreClear, centre);

            Write(spritesPath, hexes, idx, w, h, anchors);
            Debug.Log($"[GolemPortrait] baked {w}x{h} (+2 outline), {anchors.Count} cracks, core at {corePx}");
            UnityEngine.Object.Destroy(root);
        }

        /// <summary>The palette entries that are the core's and the cracks' amber light.</summary>
        public static bool IsAmber(string hex) => hex is "f5b45c" or "f2d27a" or "d97a3e" or "fffbe3" or "f2a65a";

        static Camera Cam(float near, float texel)
        {
            var go = new GameObject("PortraitCam");
            var c = go.AddComponent<Camera>();
            c.enabled = false; // rendered by hand
            c.orthographic = true;
            c.orthographicSize = Canvas * texel * 0.5f;
            c.nearClipPlane = near; c.farClipPlane = PixelCameraRig.Far;
            c.allowMSAA = false; c.allowHDR = false;
            c.clearFlags = CameraClearFlags.SolidColor;
            var rot = Quaternion.Euler(Pitch, 0f, 0f);
            var look = Stage + new Vector3(0f, Height / 2f, 0f);
            c.transform.SetPositionAndRotation(look - rot * Vector3.forward * 12f, rot);
            return c;
        }

        // One pass, read back row by row from the top; colour in linear.
        static Color[] Render(float near, float texel, bool normalPass)
        {
            var cam = Cam(near, texel);
            cam.backgroundColor = normalPass ? new Color(0, 0, 0, 1) : new Color(0, 0, 0, 0);
            var rt = normalPass
                ? new RenderTexture(Canvas, Canvas, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear)
                : new RenderTexture(Canvas, Canvas, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Point; rt.antiAliasing = 1; rt.Create();
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Canvas, Canvas, normalPass ? TextureFormat.RGBAFloat : TextureFormat.RGBA32, false, normalPass);
            tex.ReadPixels(new Rect(0, 0, Canvas, Canvas), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var px = tex.GetPixels(); // bottom row first
            cam.targetTexture = null;
            UnityEngine.Object.Destroy(cam.gameObject);
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            var o = new Color[px.Length];
            for (int y = 0; y < Canvas; y++)
                for (int x = 0; x < Canvas; x++)
                {
                    var c = px[(Canvas - 1 - y) * Canvas + x];
                    o[y * Canvas + x] = normalPass ? c : c.linear; // the colour target holds sRGB-encoded bytes
                }
            return o;
        }

        // Rewrites the golem's blocks in the drawings file (and adds any palette entry they need).
        static void Write(string path, List<string> hexes, int[] idx, int w, int h, List<Vector2Int> anchors)
        {
            var lines = File.ReadAllText(path).Replace("\r", "").Split('\n').ToList();
            // drop the old portrait and its baked palette first, so their colours are not counted as the file's
            RemoveSprite(lines, "golem_cracks");
            RemoveSprite(lines, "golem");
            int pal = lines.FindIndex(l => l.StartsWith(PaletteHeader, StringComparison.Ordinal));
            if (pal >= 0)
            {
                int e = pal + 1;
                while (e < lines.Count && lines[e].StartsWith("= ", StringComparison.Ordinal)) e++;
                if (e < lines.Count && lines[e].Length == 0) e++;
                lines.RemoveRange(pal, e - pal);
            }
            var sheet = SpriteSheet.Parse(string.Join("\n", lines));
            var byHex = new Dictionary<string, char>();
            foreach (var kv in sheet.Palette) byHex.TryAdd(((kv.Value >> 8) & 0xffffff).ToString("x6"), kv.Key);
            const string free = "ijlzEFIKLOQSTWXZ!$%&*+-/:;<>?^_~|";
            var added = new List<string>();
            var chars = new char[hexes.Count];
            foreach (int k in idx.Where(i => i >= 0).Distinct().OrderBy(k => k))
            {
                if (!byHex.TryGetValue(hexes[k], out char ch))
                {
                    ch = free.First(f => !sheet.Palette.ContainsKey(f) && !byHex.ContainsValue(f));
                    byHex[hexes[k]] = ch;
                    added.Add($"= {ch} {hexes[k]}");
                }
                chars[k] = ch;
            }
            int at = lines.FindIndex(l => l.StartsWith("# -", StringComparison.Ordinal) && l.EndsWith("the golem's two worked pieces (the workshop)", StringComparison.Ordinal));
            if (at < 0) at = lines.Count;
            var block = new List<string>();
            if (added.Count > 0)
            {
                block.Add(PaletteHeader + " (the in-game ramps, NucleoPalette).");
                block.AddRange(added);
                block.Add("");
            }
            block.Add("# The golem for the inventory, baked from the real model by tools/art/golem-retrato.sh (GolemPortraitBake): do not");
            block.Add("# edit by hand, bake again. Three-quarter stance, moss on its head and shoulders, the amber core and the light in its cracks.");
            block.Add("@ golem outline");
            block.AddRange(GolemPortrait.Rows(idx, w, h, chars));
            block.Add("");
            block.Add($"# The cracks of the golem picture the vetas sit in, 1 to {anchors.Count} in the order of the slots' arch (baked with it).");
            block.Add("@ golem_cracks map");
            block.AddRange(GolemPortrait.AnchorRows(anchors, w, h));
            block.Add("");
            lines.InsertRange(at, block);
            File.WriteAllText(path, string.Join("\n", lines));
        }

        const string PaletteHeader = "# The golem portrait's colours";

        // Removes the sprite called name with the comment lines just above it and the blank line after it.
        static void RemoveSprite(List<string> lines, string name)
        {
            int i = lines.FindIndex(l => l.StartsWith("@ ", StringComparison.Ordinal) && l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[1] == name);
            if (i < 0) return;
            int s = i;
            while (s > 0 && lines[s - 1].StartsWith("#", StringComparison.Ordinal) && !lines[s - 1].StartsWith("# -", StringComparison.Ordinal)) s--;
            int e = i + 1;
            while (e < lines.Count && lines[e].Length > 0) e++;
            if (e < lines.Count) e++; // the blank line
            lines.RemoveRange(s, e - s);
        }
    }
}
