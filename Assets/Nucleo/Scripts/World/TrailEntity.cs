using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// A trace of history lying in a room (RoomDef.rastros; design/narrativa/mundo-vivo.md B.1). Three looks:
    /// an object of the villagers (its camp look, with a brief amber glint every few seconds and no fireflies; taken by
    /// hand, its line shows in the small message box), an inscription slab of the stone people (turquoise glyphs; read,
    /// the kit's box shows the glyph row, and the line under it only with LEER) and a glyph stone with an amber vein
    /// (grey and asleep while the room is corrupt; awake, the vein beats with the golem's core when it is near, and a
    /// touch plays an echo of the past, <see cref="TrailEcho"/>). No arrows, no map mark, no hint text. Rules in
    /// <see cref="Trails"/>, data in rastros.json.
    /// </summary>
    public sealed class TrailEntity : RoomEntity
    {
        /// <summary>Its data (set before Init).</summary>
        public TrailDef Def;
        /// <summary>The traces' tuning (set before Init).</summary>
        public TrailConfig Cfg;

        GameObject item, glint;
        Material inkMat, veinMat;
        Color veinGlow;
        float glintAt; int glintFrames;
        TrailEcho echo;

        /// <inheritdoc/>
        public override float Reach => 0.6f;

        float Floor => -Cells.height * 0.5f; // local y of the floor under the cell

        /// <inheritdoc/>
        protected override void Build()
        {
            var game = ZoneGame.Current;
            if (game == null || Def == null || Cfg == null) { gameObject.SetActive(false); return; }
            switch (Def.Kind)
            {
                case TrailKind.Object: BuildObject(game); break;
                case TrailKind.Inscription: BuildSlab(game); break;
                default: BuildStone(game); break;
            }
        }

        void BuildObject(ZoneGame game)
        {
            if (!Trails.ObjectThere(state, Def) || game.Camp == null) { gameObject.SetActive(false); return; }
            item = CampKit.Build(game.Camp.View, kit, transform, "item:" + Def.key, new Vector3(0f, Floor, Cfg.objects.z));
            if (item != null) item.transform.localScale = Vector3.one * Mathf.Max(0.1f, Cfg.objects.scale);
            // the glint: a small four-pointed spark of core light over the object, shown a frame or two now and then
            var mat = game.MakeToon("f2d27a", "fffbe3", "fffbe3", "ffffff");
            mat.SetColor("_Emission", NucleoPalette.Hex("f5b45c") * 1.6f); mat.SetFloat("_NoOutline", 1f); mat.SetFloat("_CorruptImmune", 1f);
            glint = new GameObject("Glint");
            glint.transform.SetParent(transform, false);
            glint.transform.localPosition = new Vector3(0.05f, Floor + 0.32f * Cfg.objects.scale, Cfg.objects.z - 0.25f);
            foreach (var (w, h) in new[] { (0.26f, 0.05f), (0.05f, 0.26f) })
            {
                var bar = new GameObject("Spark");
                bar.transform.SetParent(glint.transform, false);
                bar.AddComponent<MeshFilter>().sharedMesh = GlyphArt.Quad(-1, new Vector2(w, h));
                var r = bar.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            glint.SetActive(false);
            glintAt = Time.time + Cfg.objects.glintEvery * (0.3f + 0.7f * Mathf.Abs(ProcMesh.Hash((int)Cells.x, (int)Cells.y, 5, 11)));
        }

        Material Stone(ZoneGame game)
        {
            var m = game.MakeToon("26232c", "3f3b45", "5f5a5c", "837b75");
            m.SetFloat("_CorruptImmune", 1f);
            return m;
        }

        void BuildSlab(ZoneGame game)
        {
            var size = CampView.V3(Cfg.slabs.slab);
            int seed = 300 + (int)Cells.x * 7 + (int)Cells.y;
            var slab = Mesh("Slab", ProcMesh.Rock(seed, size, 1, 0.08f, 0.6f), Stone(game), new Vector3(0f, Floor + size.y * 0.5f - 0.12f, Cfg.slabs.z));
            slab.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the glyphs of the Ruins' runes: turquoise, dim; in rows of three on the slab's face
            inkMat = GlyphArt.Ink(kit.glyph, "0e4f5c", "168089", "22a6a6", "4fd0c4", NucleoPalette.Hex("22a6a6") * 0.25f);
            var g = Def.glyphs ?? new int[0];
            int perRow = 3, rows = (g.Length + perRow - 1) / perRow;
            const float sign = 0.3f, gap = 0.08f;
            for (int i = 0; i < g.Length; i++)
            {
                int row = i / perRow, col = i % perRow, inRow = Mathf.Min(perRow, g.Length - row * perRow);
                float x = (col - (inRow - 1) * 0.5f) * (sign + gap);
                float y = Floor + size.y * 0.62f - (row - (rows - 1) * 0.5f) * (sign + gap);
                GlyphArt.Put(transform, "Glyph" + i, g[i], new Vector2(sign, sign), inkMat, new Vector3(x, y, Cfg.slabs.z - size.z * 0.5f - 0.03f));
            }
        }

        void BuildStone(ZoneGame game)
        {
            var size = CampView.V3(Cfg.slabs.stone);
            int seed = 500 + (int)Cells.x * 5 + (int)Cells.y;
            var stone = Mesh("GlyphStone", ProcMesh.Rock(seed, size, 1, 0.12f, 0.5f), Stone(game), new Vector3(0f, Floor + size.y * 0.5f - 0.1f, Cfg.slabs.z));
            stone.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the vein: the core's sign, amber when the room is healthy, grey and dark while it sleeps
            bool awake = Trails.EchoAwake(state, room.Def);
            veinMat = awake ? GlyphArt.Ink(kit.glyph, "8a4a26", "d97a3e", "f5b45c", "f2d27a") : GlyphArt.Ink(kit.glyph, "1c1924", "26232c", "3f3b45", "5f5a5c");
            veinGlow = awake ? NucleoPalette.Hex("f5b45c") : Color.black;
            veinMat.SetColor("_Emission", veinGlow * 0.15f);
            GlyphArt.Put(transform, "Vein", 2, new Vector2(0.42f, 0.42f), veinMat, new Vector3(0f, Floor + size.y * 0.55f, Cfg.slabs.z - size.z * 0.5f - 0.04f));
        }

        void Update()
        {
            var game = ZoneGame.Current;
            if (game == null || Def == null) return;
            if (glint != null)
            {
                // a frame or two of glint every few seconds (B.1)
                if (glintFrames > 0 && --glintFrames == 0) glint.SetActive(false);
                if (Time.time >= glintAt) { glint.SetActive(true); glintFrames = Mathf.Max(1, Cfg.objects.glintFrames) + 1; glintAt = Time.time + Cfg.objects.glintEvery; }
            }
            if (veinMat != null && veinGlow.maxColorComponent > 0f)
            {
                // awake: the vein beats at the golem's core's beat when the golem is near ("they shine the same")
                float d = Vector3.Distance(game.PlayerPosition, transform.position);
                float k = d <= Cfg.echo.wakeRadius ? 0.25f + 0.75f * game.CoreBeat : 0.2f;
                if (echo != null) k = 1f;
                veinMat.SetColor("_Emission", veinGlow * k);
            }
            if (inkMat != null)
            {
                float d = Vector3.Distance(game.PlayerPosition, transform.position);
                inkMat.SetColor("_Emission", NucleoPalette.Hex("22a6a6") * (d < 2.5f ? 0.6f : 0.25f));
            }
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            switch (Def?.Kind)
            {
                case TrailKind.Object:
                    if (item == null) return;
                    if (!game.InteractPressed()) { game.Prompt(WorldBounds.center + Vector3.up * 1.0f, Loc.Or("hud.verb." + Cfg.objects.verb, Cfg.objects.verb)); return; }
                    Activate(game);
                    break;
                case TrailKind.Inscription:
                    if (game.InscriptionOpen) return;
                    if (!game.InteractPressed()) { game.Prompt(WorldBounds.center + Vector3.up * 1.6f, Loc.Or("hud.verb." + Cfg.slabs.readVerb, Cfg.slabs.readVerb)); return; }
                    Activate(game);
                    break;
                case TrailKind.Echo:
                    if (echo != null || !Trails.EchoAwake(state, room.Def)) return; // asleep: no prompt, nothing to touch
                    if (!game.InteractPressed()) { game.Prompt(WorldBounds.center + Vector3.up * 1.3f, Loc.Or("hud.verb." + Cfg.slabs.touchVerb, Cfg.slabs.touchVerb)); return; }
                    Activate(game);
                    break;
            }
        }

        /// <summary>What a touch does (also forced by QA, -nucleoRastro): take the object, open the slab's box, play the echo.</summary>
        public void Activate(ZoneGame game)
        {
            if (Def == null) return;
            bool counted = Trails.Record(state, Def, Cfg);
            switch (Def.Kind)
            {
                case TrailKind.Object:
                    Nucleo.Audio.NucleoAudio.Current?.Play(Cfg.objects.sound, transform.position, Cfg.objects.volume);
                    if (item != null) Destroy(item);
                    item = null;
                    if (glint != null) Destroy(glint);
                    game.Say(Loc.Or("say.key." + Def.key, Def.key), Cfg.objects.saySeconds);
                    gameObject.SetActive(false);
                    break;
                case TrailKind.Inscription:
                    Nucleo.Audio.NucleoAudio.Current?.Play("glyph_wake", transform.position, 0.5f);
                    game.OpenInscription(Def, Trails.CanRead(state, Cfg), transform.position);
                    break;
                default:
                    if (echo != null) return;
                    echo = new GameObject("Echo_" + Def.id).AddComponent<TrailEcho>();
                    echo.transform.SetParent(room.transform, false);
                    echo.transform.localPosition = new Vector3(Cells.center.x, Cells.yMin, 0f);
                    echo.Play(game, room, Def, Cfg);
                    break;
            }
            game.TrailTouched(Def, counted);
        }
    }
}
