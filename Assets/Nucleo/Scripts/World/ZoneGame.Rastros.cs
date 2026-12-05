using System.Globalization;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // Traces of history without dialogue (design/narrativa/mundo-vivo.md part B): the glue between the rules (Trails),
    // the room's entities (TrailEntity, TrailEcho) and the HUD (the slab's box). QA: -nucleoRastro <id>[@s] touches that
    // trace of the current room at s (default 1.5): the object is taken, the slab read, the echo plays even if its stone
    // still sleeps; -nucleoRastros all|<id,id> marks traces found before the run (the camp and the inventory's row).
    public sealed partial class ZoneGame
    {
        TrailConfig trailsCfg;
        /// <summary>The traces' data (Resources/rastros.json).</summary>
        public TrailConfig TrailsCfg
        {
            get
            {
                if (trailsCfg != null) return trailsCfg;
                trailsCfg = TrailConfig.FromJson(Resources.Load<TextAsset>("rastros")?.text);
                foreach (var err in trailsCfg.Validate()) Debug.LogWarning("[Rastro] rastros.json: " + err);
                return trailsCfg;
            }
        }

        /// <summary>The golem's model (the echoes' giants are built from it).</summary>
        public TextAsset GolemModel => golemModel;

        // the slab's box: which trace, whether its line shows (LEER), how long it has been open, where the slab is
        TrailDef inscription; bool inscriptionRead; float inscriptionT; Vector3 inscriptionAt;
        string trailArgId; float trailArgAt = -1f;

        /// <summary>True while a slab's box is open.</summary>
        public bool InscriptionOpen => inscription != null;

        /// <summary>Opens the box of slab <paramref name="def"/>: the glyph row, and the line under it when
        /// <paramref name="readable"/> (the giant has LEER).</summary>
        public void OpenInscription(TrailDef def, bool readable, Vector3 at)
        {
            inscription = def; inscriptionRead = readable; inscriptionT = 0f; inscriptionAt = at;
            interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
            Debug.Log($"[Rastro] slab {def.id} open read={readable}");
        }

        /// <summary>A trace was touched (taken, read, seen): saved at once, the press consumed.</summary>
        public void TrailTouched(TrailDef def, bool counted)
        {
            Debug.Log($"[Rastro] {def.kind} {def.id} touched counted={counted} found={Trails.FoundCount(state, zones)}/{Trails.Total(zones)} t={ShotClock:F2}");
            interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
            Save();
        }

        /// <summary>QA arguments (after the keys and flags of the run are set).</summary>
        void TrailArgs()
        {
            string marks = ArgValue("-nucleoRastros", "");
            if (marks != "")
                foreach (var t in TrailsCfg.trails)
                    if (marks == "all" || System.Array.IndexOf(marks.Split(','), t.id) >= 0)
                    {
                        state.SetFlag(Trails.Flag(t.id));
                        if (t.Kind == TrailKind.Object) state.Give(t.key);
                    }
            string arg = ArgValue("-nucleoRastro", "");
            if (arg == "") return;
            var parts = arg.Split('@');
            trailArgId = parts[0];
            trailArgAt = parts.Length > 1 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float at) ? at : 1.5f;
        }

        /// <summary>Every frame in play: the slab's box closes (a press, a few seconds, walking away); the QA touch.</summary>
        void TrailsTick()
        {
            if (inscription != null)
            {
                inscriptionT += Time.deltaTime;
                bool away = giant != null && Vector3.Distance(giant.transform.position, inscriptionAt) > 3f;
                if (inscriptionT > 0.4f && (InteractPressed() || away) || inscriptionT > TrailsCfg.slabs.boxSeconds) inscription = null;
            }
            if (trailArgAt >= 0f && room != null && ShotClock >= trailArgAt)
            {
                trailArgAt = -1f;
                foreach (var e in room.Entities)
                    if (e is TrailEntity te && te.Def != null && te.Def.id == trailArgId) { Debug.Log($"[Rastro] QA touch {trailArgId}"); te.Activate(this); }
            }
        }

        /// <summary>The slab's box (design/arte/ui-estilo.md: the kit's plaque): the row of turquoise glyphs, untranslated,
        /// and under it the line only once the giant can read them.</summary>
        void DrawInscription(float W, float H)
        {
            if (inscription == null) return;
            var g = inscription.glyphs ?? new int[0];
            const int px = 2, sign = 7 * px, gap = 6;
            int rowW = g.Length * sign + (g.Length - 1) * gap;
            string line = inscriptionRead ? Loc.Or(inscription.text, "") : null;
            int maxW = Mathf.RoundToInt(W * 0.6f);
            var lines = string.IsNullOrEmpty(line) ? new System.Collections.Generic.List<string>() : PixelUi.Wrap(line, maxW);
            int tw = 0; foreach (var l in lines) tw = Mathf.Max(tw, PixelUi.Measure(l));
            float bw = Mathf.Max(rowW, tw) + 28, bh = 14 + sign + (lines.Count > 0 ? 10 + lines.Count * (PixelUi.LineHeight + 2) : 0) + 12;
            float bx = Mathf.Round((W - bw) / 2f), by = 52f; // high, under the room's name: the slab and the golem stay in sight
            float a = Mathf.Clamp01(inscriptionT * 6f);
            PixelUi.DrawFrame(new Rect(bx, by, bw, bh), PixelUi.Frame.Plaque, 57, a);
            float gx = Mathf.Round(bx + (bw - rowW) / 2f), gy = by + 13;
            var teal = PixelUi.Teal; teal.a = a;
            var shade = PixelUi.Ink; shade.a = a;
            for (int i = 0; i < g.Length; i++)
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 7; c++)
                        if (GlyphArt.Pixel(g[i], c, r))
                        {
                            float x = gx + i * (sign + gap) + c * px, y = gy + r * px;
                            PixelUi.Fill(new Rect(x + 1, y + 1, px, px), shade);
                            PixelUi.Fill(new Rect(x, y, px, px), teal);
                        }
            if (lines.Count == 0) return;
            float ly = gy + sign + 6;
            PixelUi.CarvedLine(bx + 14, ly, bw - 28);
            var bone = PixelUi.Bone; bone.a = a;
            PixelUi.TextWrapped(new Rect(bx + 14, ly + 6, bw - 28, bh), line, bone, 1, center: true, lineGap: 2);
        }
    }
}
