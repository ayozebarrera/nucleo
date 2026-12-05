using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One kind of small pixel bit an effect throws (grit, an ember, a leaf, a crystal shard, a bubble...): its
    /// palette colours (hex, all in NucleoPalette), how many, its size in game pixels and how it moves. A negative
    /// <see cref="gravity"/> rises (embers, bubbles); <see cref="flutter"/> sways it sideways as it falls (leaves).</summary>
    [Serializable]
    public sealed class FxBitsDef
    {
        /// <summary>Name for logs and QA (grit, ember, leaf, shard, drop, bubble, silt, spore...).</summary>
        public string kind = "grit";
        /// <summary>Palette colours (hex); each bit takes one.</summary>
        public string[] colors = Array.Empty<string>();
        /// <summary>Bits per effect at scale 1.</summary>
        public int count = 4;
        /// <summary>Size in game pixels (w x h); <see cref="sizeJitter"/> adds up to that many pixels to each side.</summary>
        public int w = 1, h = 1, sizeJitter = 1;
        /// <summary>Launch speed (m/s) and how much of it goes up (0 sideways only, 1 straight up).</summary>
        public float speed = 2.5f, up = 0.6f;
        /// <summary>Gravity (m/s², negative rises), air drag (1/s), bounce on the floor (0 stops dead).</summary>
        public float gravity = 14f, drag = 1.5f, bounce = 0.25f;
        /// <summary>Lifetime (s, each bit 70-100 % of it) and sideways sway (m/s amplitude, 0 none).</summary>
        public float life = 0.6f, flutter;
    }

    /// <summary>How a boss's body comes apart in its material (audit row 6): heavy fragments that fall, bounce on the floor
    /// and settle before they crumble, plus the material's bits. No rings, nothing scaled to zero.</summary>
    [Serializable]
    public sealed class FxDeathDef
    {
        /// <summary>Fragment shape: rock (chunky), slab (flat bark/plate), spike (crystal), blob (soft mud).</summary>
        public string shape = "rock";
        /// <summary>Fragments, their size (m) and launch speed (m/s), gravity (m/s²) and bounce (0-1).</summary>
        public int count = 10;
        public float size = 0.4f, speed = 4.5f, gravity = 16f, bounce = 0.3f;
        /// <summary>Seconds a fragment stays (it blinks out over the last <see cref="blink"/> s, never shrinks).</summary>
        public float life = 1.8f, blink = 0.25f;
        /// <summary>Fallback toon ramp (shadow, mid, light, high) when the boss's own materials are not used.</summary>
        public string[] toon = { "26232c", "3f3b45", "5f5a5c", "837b75" };
        /// <summary>Slag: fragments start in this hot ramp with <see cref="hotEmission"/> and cool to <see cref="toon"/>
        /// after <see cref="coolAt"/> s (each one a little later), cracking with a puff of the material's bits.</summary>
        public string[] hot = Array.Empty<string>();
        public string hotEmission = "";
        public float coolAt = 0.6f;
        /// <summary>True: fragments plunge into the water at the floor height (L8) instead of bouncing, and sink.</summary>
        public bool sinks;
        /// <summary>Use the boss's own toon materials for the fragments (its stone, bark...) when it has them.</summary>
        public bool ownMaterials = true;
        /// <summary>The death flare's colours (palette hex): outer, mid, core (the burst's light; BossFlare).</summary>
        public string[] flare = { "9c3c9e", "f29be6", "fffbe3" };
        /// <summary>The bits thrown with the fragments (dust of the material, leaves, silt, embers...).</summary>
        public FxBitsDef[] bits = Array.Empty<FxBitsDef>();
    }

    /// <summary>A zone's or a boss's material (audit row 7): the palette ramps the shared effect sheets are recoloured
    /// with, the bits that come with dust and sparks, the heal wave's colours and, for a boss, how it dies.</summary>
    [Serializable]
    public sealed class FxMaterialDef
    {
        /// <summary>Id used by the biome map and the bosses' <c>stage.deathMaterial</c>.</summary>
        public string id = "";
        /// <summary>Ramps (dark to light) for the dust sheets and for the spark sheets (see <see cref="FxSheetRamp"/>).</summary>
        public string[] dust = Array.Empty<string>(), spark = Array.Empty<string>();
        /// <summary>Bits thrown with a dust puff (landing, step, break) and with a spark (a hit).</summary>
        public FxBitsDef[] dustBits = Array.Empty<FxBitsDef>(), sparkBits = Array.Empty<FxBitsDef>();
        /// <summary>The heal wave's colours: crest (front), paint, deep (the soil under it).</summary>
        public string[] heal = Array.Empty<string>();
        /// <summary>A boss's death in this material (null for a zone-only material).</summary>
        public FxDeathDef death;
    }

    /// <summary>Which ramp of the material a sheet takes and the brightness window of the sheet's own pixels that is
    /// spread over the ramp (perceptual luma, 0-1).</summary>
    [Serializable]
    public sealed class FxSheetRamp
    {
        /// <summary>Sheet name (dust-poof, hit-spark, heavy-landing...).</summary>
        public string name = "";
        /// <summary>"dust" or "spark".</summary>
        public string ramp = "dust";
        /// <summary>Brightness window mapped onto the ramp.</summary>
        public float lo = 0.2f, hi = 0.95f;
        /// <summary>Bits come with this sheet: "dust", "spark" or "" (none).</summary>
        public string bits = "";
    }

    /// <summary>Biome id to material id.</summary>
    [Serializable]
    public sealed class FxBiomeEntry { public string biome = "", material = ""; }

    /// <summary>The short readable death of a small enemy (audit row 7: never shrunk to nothing). After the hit-stop it
    /// staggers back, then collapses with weight toward the floor, then breaks into a few pieces and its zone's
    /// material; the whole thing fits in <see cref="maxSeconds"/> (the game's speed rule: ≤ 0.5 s).</summary>
    [Serializable]
    public sealed class EnemyDeathDef
    {
        /// <summary>Phase lengths (s): stagger, collapse, then the pieces' time on screen.</summary>
        public float stagger = 0.1f, collapse = 0.13f, pieces = 0.18f;
        /// <summary>The whole death, hit-stop included, must fit in this (s).</summary>
        public float maxSeconds = 0.5f;
        /// <summary>Stagger: recoil away from the blow (m) and tilt back (deg); collapse: tilt over (deg) and drop (m,
        /// as a share of the body's height).</summary>
        public float recoil = 0.18f, recoilTilt = 14f, collapseTilt = 62f, drop = 0.45f;
        /// <summary>Pieces the body breaks into (its own living material and crystals), min and max.</summary>
        public int piecesMin = 3, piecesMax = 6;
    }

    /// <summary>The splash of something big falling into water (L8): a ragged crown of drops and a few foam flecks along
    /// the surface, never concentric ellipses.</summary>
    [Serializable]
    public sealed class FxSplashDef
    {
        /// <summary>Drops thrown up (palette), and foam along the surface.</summary>
        public FxBitsDef drops = new() { kind = "drop", count = 14, speed = 5f, up = 0.85f, gravity = 18f, life = 0.7f };
        public FxBitsDef foam = new() { kind = "foam", count = 8, speed = 1.6f, up = 0.05f, gravity = 0f, drag = 3f, life = 0.6f };
    }

    /// <summary>The heal wave along the ground (audit row 6): speed comes from mundo-vivo.json zoneWave; this is its look.</summary>
    [Serializable]
    public sealed class FxHealWaveDef
    {
        /// <summary>Column width (game px), crest height range (px) above the ground, paint depth (px) into the ground.</summary>
        public int column = 2, crestMin = 2, crestMax = 6, depth = 3;
        /// <summary>Ragged front: each column arrives up to this late (s).</summary>
        public float jitter = 0.12f;
        /// <summary>The crest lasts this long on a column (s); the paint stays, then dithers out over <see cref="fade"/> s
        /// after <see cref="hold"/> s.</summary>
        public float crest = 0.18f, hold = 0.9f, fade = 0.6f;
        /// <summary>How far up/down (cells) the front looks for the next column's ground.</summary>
        public int climb = 3;
        /// <summary>Sprouts popping up at the front (bits per metre).</summary>
        public float sprouts = 1.2f;
    }

    /// <summary>The boss's death flare (audit row 6, developer feedback 2026-12-05: the old explosion's punch with the new
    /// material debris): a jagged star of light in the material's flare colours that bursts out of the body in
    /// <see cref="grow"/> s, holds, then breaks apart piece by piece (never a ring, never a smooth disc), with rays flung
    /// out and beams of light breaking through the body. Counts and times here; geometry in <see cref="BossFlareShape"/>.</summary>
    [Serializable]
    public sealed class FxBossFlareDef
    {
        /// <summary>Star radius (m) for a burstSpread of 2.2; spikes (tips), tip jitter (0-1) and valley depth (fraction).</summary>
        public float radius = 2.4f; public int spikes = 13; public float jitter = 0.5f, valley = 0.42f;
        /// <summary>Burst out in grow s, hold, break apart over breakUp s (growing on to 1 + drift of its size).</summary>
        public float grow = 0.08f, hold = 0.07f, breakUp = 0.28f, drift = 0.15f;
        /// <summary>Rays: how many, length (m), speed (m/s), life (s) and width (game pixels).</summary>
        public int rays = 18; public float rayLength = 0.9f, raySpeed = 22f, rayLife = 0.4f; public int rayWidth = 2;
        /// <summary>Beams of light out through the body: how many, length (x radius), half-width (rad), life (s).</summary>
        public int beams = 6; public float beamLength = 2.2f, beamWidth = 0.09f, beamLife = 0.34f;
        /// <summary>Fragment speed multiplier, extra light motes, camera shake and the hero's hit-stop on the burst.</summary>
        public float debrisPower = 1.7f, motes = 1.6f, shake = 0.45f, hitStop = 0.05f;
    }

    /// <summary>Pure geometry and timing of the boss death flare (<see cref="FxBossFlareDef"/>), testable.</summary>
    public static class BossFlareShape
    {
        /// <summary>Deterministic hash in [0, 1).</summary>
        public static float H(int i, int k, int seed)
        {
            float x = Mathf.Sin(i * 127.1f + k * 311.7f + seed * 74.7f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>The star's outline: 2 x spikes vertices (tip, valley, ...), each with its own angle and radius
        /// (fraction of the full radius). Tips vary by jitter and angles are uneven: never a circle.</summary>
        public static void Star(FxBossFlareDef d, int seed, float[] radii, float[] angles)
        {
            int n = Mathf.Max(3, d.spikes) * 2;
            float step = Mathf.PI * 2f / n;
            for (int i = 0; i < n; i++)
            {
                bool tip = i % 2 == 0;
                angles[i] = i * step + (H(i, 1, seed) - 0.5f) * step * 0.8f;
                radii[i] = tip ? 1f - d.jitter * H(i, 2, seed) : d.valley * (0.7f + 0.6f * H(i, 3, seed));
            }
        }

        /// <summary>The star's size (fraction of radius) at <paramref name="t"/>: bursts out (ease-out), then drifts on.</summary>
        public static float Size(FxBossFlareDef d, float t)
        {
            if (t < d.grow) { float k = t / Mathf.Max(0.001f, d.grow); return 1f - (1f - k) * (1f - k); }
            return 1f + d.drift * Mathf.Clamp01((t - d.grow) / Mathf.Max(0.001f, d.hold + d.breakUp));
        }

        /// <summary>When triangle <paramref name="j"/> of layer <paramref name="layer"/> (0 outer, 1 mid, 2 core) goes
        /// out: the core first, then the mid, the outer last, each piece at its own moment.</summary>
        public static float PieceOff(FxBossFlareDef d, int layer, int j, int seed)
        {
            float start = d.grow + d.hold * (layer == 2 ? 0.3f : 1f);
            float span = d.breakUp * (layer == 0 ? 1f : layer == 1 ? 0.6f : 0.25f);
            return start + span * H(j, 10 + layer, seed);
        }

        /// <summary>Seconds until nothing of the flare is left.</summary>
        public static float Total(FxBossFlareDef d) => Mathf.Max(d.grow + d.hold + d.breakUp, Mathf.Max(d.rayLife, d.beamLife));
    }

    /// <summary>The arena barrier opening (audit row 6): it slides into the rock (never squashed by scale) throwing grit
    /// and dust from its foot every <see cref="debrisEvery"/> s.</summary>
    [Serializable]
    public sealed class FxBarrierDef
    {
        public float debrisEvery = 0.06f;
        public string material = "piedra";
        /// <summary>Extra travel beyond its own size (m) so nothing of it stays above the rock line.</summary>
        public float overTravel = 0.3f;
    }

    /// <summary>
    /// Every per-material effect setting (Assets/Nucleo/Data/Resources/fx-materiales.json, audit rows 6 and 7): the
    /// biome to material map, the materials, the sheet ramps, the enemy death, the splash, the heal wave and the barrier.
    /// </summary>
    [Serializable]
    public sealed class FxMaterialsConfig
    {
        /// <summary>Material for a biome with no entry.</summary>
        public string fallback = "piedra";
        public FxBiomeEntry[] biomes = Array.Empty<FxBiomeEntry>();
        public FxMaterialDef[] materials = Array.Empty<FxMaterialDef>();
        public FxSheetRamp[] sheets = Array.Empty<FxSheetRamp>();
        public EnemyDeathDef enemyDeath = new();
        public FxSplashDef splash = new();
        public FxHealWaveDef healWave = new();
        public FxBarrierDef barrier = new();
        public FxBossFlareDef bossFlare = new();

        /// <summary>Parses the JSON (null or empty: defaults with no materials).</summary>
        public static FxMaterialsConfig FromJson(string json)
        {
            var c = string.IsNullOrEmpty(json) ? new FxMaterialsConfig() : JsonUtility.FromJson<FxMaterialsConfig>(json) ?? new FxMaterialsConfig();
            c.biomes ??= Array.Empty<FxBiomeEntry>(); c.materials ??= Array.Empty<FxMaterialDef>(); c.sheets ??= Array.Empty<FxSheetRamp>();
            c.enemyDeath ??= new EnemyDeathDef(); c.splash ??= new FxSplashDef(); c.healWave ??= new FxHealWaveDef(); c.barrier ??= new FxBarrierDef();
            return c;
        }

        /// <summary>The material with id <paramref name="id"/>, or null.</summary>
        public FxMaterialDef Material(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var m in materials) if (m != null && m.id == id) return m;
            return null;
        }

        /// <summary>The material id of biome <paramref name="biome"/> (the fallback when it has none).</summary>
        public string MaterialIdFor(string biome)
        {
            foreach (var b in biomes) if (b != null && b.biome == biome) return b.material;
            return fallback;
        }

        /// <summary>The material of biome <paramref name="biome"/> (the fallback's when it has none; null only with no
        /// materials at all).</summary>
        public FxMaterialDef ForBiome(string biome) => Material(MaterialIdFor(biome)) ?? Material(fallback);

        /// <summary>The ramp entry of sheet <paramref name="name"/>, or null (that sheet keeps its own colours).</summary>
        public FxSheetRamp Sheet(string name)
        {
            foreach (var s in sheets) if (s != null && s.name == name) return s;
            return null;
        }

        /// <summary>The ramp a sheet takes in material <paramref name="m"/> (null: keep the sheet's colours).</summary>
        public static string[] RampFor(FxMaterialDef m, FxSheetRamp sheet)
        {
            if (m == null || sheet == null) return null;
            var r = sheet.ramp == "spark" ? m.spark : m.dust;
            return r != null && r.Length >= 2 ? r : null;
        }

        /// <summary>Every hex colour named anywhere in the config (for the palette check).</summary>
        public IEnumerable<string> AllColors()
        {
            foreach (var m in materials)
            {
                if (m == null) continue;
                foreach (var a in new[] { m.dust, m.spark, m.heal }) if (a != null) foreach (var h in a) yield return h;
                foreach (var b in Bits(m.dustBits)) yield return b;
                foreach (var b in Bits(m.sparkBits)) yield return b;
                if (m.death == null) continue;
                foreach (var a in new[] { m.death.toon, m.death.hot }) if (a != null) foreach (var h in a) yield return h;
                if (!string.IsNullOrEmpty(m.death.hotEmission)) yield return m.death.hotEmission;
                foreach (var b in Bits(m.death.bits)) yield return b;
                if (m.death.flare != null) foreach (var h in m.death.flare) yield return h;
            }
            foreach (var b in Bits(new[] { splash.drops, splash.foam })) yield return b;
        }

        static IEnumerable<string> Bits(FxBitsDef[] defs)
        {
            if (defs == null) yield break;
            foreach (var d in defs) if (d?.colors != null) foreach (var h in d.colors) yield return h;
        }

        /// <summary>Every problem with the numbers (empty when fine).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (Material(fallback) == null) e.Add($"fallback material '{fallback}' missing");
            foreach (var b in biomes) if (b != null && Material(b.material) == null) e.Add($"biome {b.biome}: material '{b.material}' missing");
            foreach (var m in materials)
            {
                if (m == null) continue;
                if (m.dust == null || m.dust.Length < 2) e.Add($"{m.id}: dust ramp needs 2+ colours");
                if (m.spark == null || m.spark.Length < 2) e.Add($"{m.id}: spark ramp needs 2+ colours");
                if (m.heal == null || m.heal.Length < 3) e.Add($"{m.id}: heal needs crest, paint, deep");
                foreach (var b in AllBits(m)) if (b.count > 24) e.Add($"{m.id}: {b.kind} count {b.count} over 24 (modest particle counts)");
                if (m.death != null && m.death.count > 18) e.Add($"{m.id}: {m.death.count} death fragments (max 18)");
                if (m.death != null && (m.death.flare == null || m.death.flare.Length < 3)) e.Add($"{m.id}: death flare needs outer, mid, core");
            }
            var d = enemyDeath;
            if (EnemyDeathBeat.Total(d, 0f) > d.maxSeconds) e.Add($"enemy death {EnemyDeathBeat.Total(d, 0f):F2} s over {d.maxSeconds} s");
            var f = bossFlare;
            if (f.rays > 32 || f.beams > 10 || f.spikes > 24) e.Add("boss flare: too many rays, beams or spikes");
            if (BossFlareShape.Total(f) > 0.6f) e.Add($"boss flare lasts {BossFlareShape.Total(f):F2} s (max 0.6: a flash, not a glow)");
            if (f.jitter < 0.2f) e.Add("boss flare jitter under 0.2 reads as a round disc");
            return e;
        }

        static IEnumerable<FxBitsDef> AllBits(FxMaterialDef m)
        {
            foreach (var a in new[] { m.dustBits, m.sparkBits, m.death?.bits }) if (a != null) foreach (var b in a) if (b != null) yield return b;
        }
    }

    /// <summary>Phase of a small enemy's death beat.</summary>
    public enum EnemyDeathPhase { Hold, Stagger, Collapse, Pieces, Gone }

    /// <summary>
    /// The small enemy's death beat as plain numbers (<see cref="EnemyDeathDef"/>): which phase at a time since the
    /// killing blow and the body's pose then (offset and tilt, never a scale). Pure: EditMode-tested.
    /// </summary>
    public static class EnemyDeathBeat
    {
        /// <summary>The whole beat in seconds, hit-stop <paramref name="hold"/> included.</summary>
        public static float Total(EnemyDeathDef d, float hold) => hold + d.stagger + d.collapse + d.pieces;

        /// <summary>The phase at <paramref name="t"/> s after the blow.</summary>
        public static EnemyDeathPhase Phase(EnemyDeathDef d, float hold, float t)
        {
            if (t < hold) return EnemyDeathPhase.Hold;
            t -= hold;
            if (t < d.stagger) return EnemyDeathPhase.Stagger;
            t -= d.stagger;
            if (t < d.collapse) return EnemyDeathPhase.Collapse;
            t -= d.collapse;
            return t < d.pieces ? EnemyDeathPhase.Pieces : EnemyDeathPhase.Gone;
        }

        /// <summary>The body's pose at <paramref name="t"/>: sideways offset (m, away from the blow: <paramref name="away"/>
        /// is ±1), drop (m, down), tilt (deg, away from the blow) and whether the body is still shown (it is not once it
        /// broke into pieces). The size never changes: the result has no scale on purpose.</summary>
        public static (float x, float drop, float tilt, bool body) Pose(EnemyDeathDef d, float hold, float t, float away, float height)
        {
            var ph = Phase(d, hold, t);
            if (ph == EnemyDeathPhase.Hold) return (0f, 0f, 0f, true);
            float s = Mathf.Clamp01((t - hold) / Mathf.Max(0.01f, d.stagger));
            // stagger: snaps back fast and settles (ease-out)
            float st = 1f - (1f - s) * (1f - s);
            float x = away * d.recoil * st, tilt = away * d.recoilTilt * st, drop = 0f;
            if (ph == EnemyDeathPhase.Stagger) return (x, drop, tilt, true);
            float c = Mathf.Clamp01((t - hold - d.stagger) / Mathf.Max(0.01f, d.collapse));
            // collapse: falls with weight (ease-in, accelerating)
            float w = c * c;
            tilt += away * (d.collapseTilt - d.recoilTilt) * w;
            drop = d.drop * height * w;
            return (x, drop, tilt, ph == EnemyDeathPhase.Collapse);
        }
    }

    /// <summary>The arena barrier's motion as numbers (audit row 6): it travels along its own axis into the rock, and its
    /// scale stays 1. Pure: EditMode-tested.</summary>
    public static class BarrierSlide
    {
        /// <summary>Local offset of a part at ease <paramref name="e"/> (1 shut, 0 open, may overshoot) for a part that
        /// travels <paramref name="travel"/> (local) to hide: shut it sits at its place, open it is
        /// <paramref name="travel"/> back into the rock.</summary>
        public static Vector3 Offset(float e, Vector3 travel) => -travel * (1f - e);

        /// <summary>The ease of the barrier at <paramref name="k"/> (0 open .. 1 shut) for a part that starts
        /// <paramref name="delay"/> late: shutting eases out with an overshoot (the slam), opening eases in (it gathers
        /// speed as it sinks).</summary>
        public static float Ease(float k, float delay, bool shutting)
        {
            const float c1 = 1.2f, c3 = c1 + 1f;
            float l = Mathf.Clamp01((k - delay) / Mathf.Max(0.05f, 1f - delay));
            return shutting ? 1f + c3 * Mathf.Pow(l - 1f, 3f) + c1 * Mathf.Pow(l - 1f, 2f) : l * l;
        }
    }

    /// <summary>
    /// The heal wave's path along the ground (audit row 6): from a start cell, column by column outwards, the height of
    /// the ground's top surface, following steps up and down; a column with no ground near the last one (a pit) is a
    /// gap. Pure over a <see cref="RoomGrid"/>: EditMode-tested.
    /// </summary>
    public static class GroundFront
    {
        /// <summary>True for a cell the wave can run on top of.</summary>
        public static bool Solid(char c) => c == '#';

        /// <summary>The ground top (room y of the first empty cell over solid) for each column from
        /// <paramref name="x0"/> going <paramref name="dir"/> (±1) for <paramref name="count"/> columns, starting near
        /// <paramref name="y0"/>, looking <paramref name="climb"/> cells up and down from the last surface; null: no ground.</summary>
        public static int?[] Surfaces(RoomGrid g, int x0, int y0, int dir, int count, int climb)
        {
            var r = new int?[Mathf.Max(0, count)];
            int last = y0;
            for (int i = 0; i < r.Length; i++)
            {
                int x = x0 + dir * i;
                if (x < 0 || x >= g.W) break;
                int? best = null;
                for (int d = 0; d <= climb && best == null; d++)
                {
                    // nearest first: the same height, then one down, one up, two down...
                    foreach (int y in d == 0 ? new[] { last } : new[] { last - d, last + d })
                        if (y >= 1 && y < g.H && Solid(g.At(x, y - 1)) && !Solid(g.At(x, y))) { best = y; break; }
                }
                r[i] = best;
                if (best != null) last = best.Value;
            }
            return r;
        }
    }
}
