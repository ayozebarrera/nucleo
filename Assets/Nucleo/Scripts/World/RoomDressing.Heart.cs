using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The heart of the giant (arte-final, 2026-12-05; design/arte/luz-zonas.md "El corazón del gigante"). N3, the last
    /// room, read as a generic dark cave: now a huge core is embedded in the giant's rock in the far band. Second pass
    /// (the first read as a flat salmon flower): a massive faceted mass with a few thick crystals, lit by its own key
    /// toward the camera so its facets run in flat steps from white-yellow through amber and red to crimson, kept out of
    /// the haze (NucleoToon _OwnKey) and of the far band's muted reds (the scene's own colours, BiomeDef.scenePalettes);
    /// held in a ribcage of very dark carved rock ribs and a cradle, with dark stone in the crevices between its facets.
    /// Its glows swell with each heartbeat in clear steps (NucleoLight _BeatSteps). Veins of light run from it over the
    /// rock (back.veins), light rises from below (air.underglow), embers drift up. N1 uses the veins alone, coming from
    /// the door of N2. Every piece is behind an optional slot (outside the layer contract).
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>far.heart: depth of the heart's centre (m behind the play plane) and its height as a share of the room's.</summary>
        const float HeartZ = 11f, HeartYShare = 0.5f;
        /// <summary>far.heart: the faceted core's size against the radius (the slot's minH), its thick crystals (how many,
        /// length range and thickness against the radius) and the dark stone set in its crevices.</summary>
        const float HeartCoreK = 0.78f, HeartSpikeLen0 = 0.75f, HeartSpikeLen1 = 1.25f, HeartSpikeR = 0.2f;
        const int HeartSpikes = 7, HeartCrevices = 4;
        const float HeartCreviceK = 0.38f, HeartCreviceAt = 0.9f;
        /// <summary>The core's own key (world direction to its light): toward the camera and a little up, so the facets
        /// facing out are white-hot and those turned away crimson.</summary>
        static readonly Vector4 HeartKey = new Vector4(0.15f, 0.35f, -1f, 1f);
        /// <summary>The ribs' and the cradle's own key: from above, so the carved rock is dark with a lit top edge.</summary>
        /// <summary>The core's toon band thresholds (mid, light, high; the default 0.08, 0.45, 0.85 left it mostly white).</summary>
        static readonly Vector3 HeartBands = new Vector3(0.3f, 0.66f, 0.93f);
        static readonly Vector4 RibKey = new Vector4(0.3f, 1f, -0.35f, 1f);
        /// <summary>far.heart ribs: pairs, the span of the largest and its thickness against the radius, the share of the
        /// half ring the largest reaches.</summary>
        const int HeartRibPairs = 3;
        const float HeartRibSpan = 2.0f, HeartRibTh = 0.17f, HeartRibReach = 0.62f;
        /// <summary>far.heart: the stepped glows (size against the radius, strength, colour), from the outer crimson to the
        /// white-hot centre, and how they swell with the beat (glow at full beat, growth of the quad, steps).</summary>
        const float HeartGlowOut = 6.2f, HeartGlowMid = 3.6f, HeartGlowHot = 1.1f, HeartGlowOutK = 0.5f, HeartGlowMidK = 0.85f, HeartGlowHotK = 0.42f;
        const string HeartGlowOutColor = "e03a1a", HeartGlowMidColor = "ffb040", HeartGlowHotColor = "fff0c0";
        const float HeartBeatGlow = 1.2f, HeartBeatGrow = 0.12f, HeartBeatSteps = 3f;
        /// <summary>far.heart: stone of the cradle under it (how many, distance from the centre and size against the radius).</summary>
        const int HeartCradle = 3;
        const float HeartCradleAt = 0.95f, HeartCradleK = 0.75f;
        /// <summary>far.heart arteries: how many go up into the vault and down to the floor, their radius against the
        /// heart's at the heart and at the far end.</summary>
        const int HeartArteriesUp = 3, HeartArteriesDown = 2;
        const float ArteryR0 = 0.2f, ArteryR1 = 0.1f;

        /// <summary>back.veins: veins per unit of density, branch share, step and wander of their walk, radius at the
        /// root and tip, how far forward (m) they come over the rock.</summary>
        const int VeinsPerDensity = 8;
        const float VeinBranch = 0.6f, VeinStep = 0.9f, VeinWander = 0.55f, VeinR0 = 0.16f, VeinR1 = 0.06f, VeinForward = 3.2f;
        /// <summary>back.veins in a room with no heart: depth of their source and how far inside the room it is (m from the
        /// side the slot's span ends on: the door they come from).</summary>
        const float VeinSourceZ = 6f, VeinSourceIn = 4f;

        /// <summary>air.underglow: wide flat glows on the floor behind the play plane (light rising from below):
        /// how many per 10 m of room at density 1, their size, depth range and strength.</summary>
        const float UnderglowPer10 = 1.1f, UnderglowW = 14f, UnderglowH = 6f, UnderglowZ0 = 8.2f, UnderglowZ1 = 9.6f, UnderglowLift = -0.4f, UnderglowK = 0.5f;
        const string UnderglowWarm = "ff4a1c", UnderglowHot = "ff7a30";

        Vector3 heartAt; float heartR; bool hasHeart;

        /// <summary>Depth range (m behind the play plane) of the giant's heart in this room, or zero with none: the
        /// composite spares its bright pixels the zone light's grading (ZoneGame, _NucleoHeroGlow).</summary>
        public Vector2 HeartDepth => hasHeart ? new Vector2(heartAt.z - heartR * HeartDepthK, heartAt.z + heartR * HeartDepthK) : Vector2.zero;
        /// <summary>Half-depth of the heart's spared range against its radius.</summary>
        const float HeartDepthK = 1.2f;

        /// <summary>True if a background mass at room x would stand in front of the heart (far.heart): the back wall's
        /// masses and the mid band's boulders leave it in view.</summary>
        bool BeforeHeart(float x)
        {
            var hs = Slot("far.heart");
            if (hs.density <= 0f) return false;
            return Mathf.Abs(x - Grid.W * (hs.xFrom + hs.xTo) * 0.5f) < hs.minH * HeartClearK;
        }
        /// <summary>Half-width of the clear view to the heart, against its radius.</summary>
        const float HeartClearK = 1.4f;

        /// <summary>The heart, the veins and the light from below (each only where its slot asks).</summary>
        void BuildHeart()
        {
            hasHeart = false;
            var hs = Slot("far.heart");
            // a designed proposal (-nucleoHeartVariant A|B|C, RoomDressing.HeartDesigns.cs) grows its own veins and
            // needs no light from below: its light comes from the shape
            string design = hs.density > 0f ? HeartVariant : "";
            if (design.Length > 0) { PutHeartDesign(hs, design); return; }
            if (hs.density > 0f) PutHeart(hs);
            var vs = Slot("back.veins");
            if (vs.density > 0f) PutVeins(vs);
            var ug = Slot("air.underglow");
            if (ug.density > 0f) PutUnderglow(ug);
        }

        /// <summary>A copy of a biome material lit by its own key (no sun, no haze: NucleoToon _OwnKey).</summary>
        Material OwnLit(string name, Vector4 key)
        {
            var m = new Material(M(name));
            m.SetVector("_OwnKey", key);
            m.SetFloat("_CorruptImmune", 1f);
            return m;
        }

        /// <summary>A stepped glow of the heart that swells with the beat in clear steps.</summary>
        Material HeartGlow(float k, string hex)
        {
            var m = StepGlow(k, hex);
            m.SetFloat("_BeatSteps", HeartBeatSteps);
            m.SetVector("_BeatSwell", new Vector4(HeartBeatGlow, HeartBeatGrow, 0f, 0f));
            return m;
        }

        /// <summary>far.heart: the faceted core and its thick crystals (the slot's leaves material, own key), dark carved
        /// stone in its crevices, a ribcage of rock ribs and a cradle (the slot's material, own key), arteries holding it,
        /// and three stepped glows that swell with the beat.</summary>
        void PutHeart(BiomeSlot hs)
        {
            var rib = OwnLit(hs.material, RibKey);
            var core = OwnLit(string.IsNullOrEmpty(hs.leaves) ? hs.material : hs.leaves, HeartKey);
            // the ramp's bands sit higher on the core: only the facets facing out are white-hot, then amber, red, crimson
            core.SetFloat("_BandMid", HeartBands.x); core.SetFloat("_BandLight", HeartBands.y); core.SetFloat("_BandHigh", HeartBands.z);
            float R = hs.minH;
            float cx = Grid.W * (hs.xFrom + hs.xTo) * 0.5f;
            var c = new Vector3(cx, Grid.H * HeartYShare, HeartZ);
            heartAt = c; heartR = R; hasHeart = true;
            var holder = new GameObject("GiantHeart").transform;
            holder.SetParent(transform, false);
            GameObject P(string n, Mesh m, Material mat, Vector3 at)
            {
                var g = Put(n, m, mat, at, false);
                g.transform.SetParent(holder, true);
                return g;
            }
            // glows: crimson wide behind, amber nearer, the white-hot centre in front of the core (the brightest point)
            P("HeartGlowOut", Quad(R * HeartGlowOut, R * HeartGlowOut * 0.9f), HeartGlow(HeartGlowOutK, HeartGlowOutColor), c + new Vector3(0f, -R * 0.05f, 2.4f));
            P("HeartGlowMid", Quad(R * HeartGlowMid, R * HeartGlowMid), HeartGlow(HeartGlowMidK, HeartGlowMidColor), c + new Vector3(0f, 0f, 1.5f));
            // the core: a massive faceted mass (a boulder's flat facets, each one band of the stepped ramp)
            var body = P("HeartCore", ProcMesh.Rock(seed * 5 + 1, new Vector3(R * 2f * HeartCoreK, R * 2.2f * HeartCoreK, R * 1.5f * HeartCoreK), 1, 0.2f), core, c);
            body.transform.localRotation = Quaternion.Euler(8f, 20f, 10f);
            // a few thick crystals out of it, fanned over the top and the sides (below, the cradle holds it)
            for (int i = 0; i < HeartSpikes; i++)
            {
                float a = Mathf.Lerp(-35f, 215f, (i + 0.5f + 0.35f * (H01(i, 1, 150) - 0.5f)) / HeartSpikes);
                float len = R * Mathf.Lerp(HeartSpikeLen0, HeartSpikeLen1, H01(i, 2, 150));
                var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), -0.25f).normalized;
                var g = P("HeartSpike", ProcMesh.HeartPrism(seed * 13 + i * 7, len, R * HeartSpikeR * (0.8f + 0.4f * H01(i, 3, 150))), core, c + dir * R * 0.45f);
                g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, H01(i, 4, 150) * 60f, 0f);
            }
            // dark carved stone set in the crevices between the crystals, over the core's rim
            for (int i = 0; i < HeartCrevices; i++)
            {
                float a = Mathf.Lerp(-35f, 215f, (i + 1f) / (HeartCrevices + 1f)) * Mathf.Deg2Rad + (H01(i, 5, 150) - 0.5f) * 0.2f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float s = R * HeartCreviceK * (0.8f + 0.4f * H01(i, 6, 150));
                // at the core's rim between the crystals (set on its face they read as eyes)
                var g = P("HeartCrevice", ProcMesh.Rock(seed * 17 + i, new Vector3(s * 1.2f, s * 0.7f, s * 0.8f), 1, 0.25f), rib, c + dir * R * HeartCreviceAt + new Vector3(0f, 0f, -R * 0.1f));
                g.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
            // the ribcage: carved rock ribs rising from the cradle round both sides, partial arcs (never a closed ring),
            // alternately in front of and behind the mass
            for (int i = 0; i < HeartRibPairs * 2; i++)
            {
                int k = i / 2; bool left = i % 2 == 0;
                float span = R * HeartRibSpan * (1f - 0.13f * k);
                float th = R * HeartRibTh * (1f - 0.15f * k);
                float reach = HeartRibReach - 0.08f * k;
                var foot = new Vector3(c.x + (left ? -1f : 1f) * R * (0.1f + 0.1f * k), c.y - R * (1.05f - 0.12f * k), c.z + (k % 2 == 0 ? -R * 0.5f : R * 0.2f));
                var g = P("HeartRib", ProcMesh.ArchRib(seed * 41 + i, span, th, reach), rib, foot);
                // ArchRib rises from its origin over toward (span, 0): turned a quarter it is a "(" rising from its foot;
                // mirrored, a ")"
                var q = Quaternion.Euler(0f, 0f, 90f + (k - 1) * 14f);
                g.transform.localRotation = left ? q : Quaternion.Euler(0f, 180f, 0f) * q;
            }
            // the cradle: the giant's rock it is embedded in, under it
            for (int i = 0; i < HeartCradle; i++)
            {
                float a = Mathf.Lerp(-150f, -30f, (i + 0.5f) / HeartCradle + (H01(i, 12, 150) - 0.5f) * 0.12f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float s = R * HeartCradleK * (0.85f + 0.3f * H01(i, 13, 150));
                var g = P("HeartCradle", ProcMesh.Rock(seed * 37 + i, new Vector3(s * 1.5f, s * 0.8f, s * 0.9f), 1, 0.25f, 0.2f), rib,
                    c + dir * R * HeartCradleAt + new Vector3(0f, 0f, -R * 0.3f));
                g.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
            }
            P("HeartHot", Quad(R * HeartGlowHot, R * HeartGlowHot), HeartGlow(HeartGlowHotK, HeartGlowHotColor), c + new Vector3(0f, R * 0.05f, -R * 1.1f));
            // arteries: rock tubes from the vault and to the floor, each with a vein of light along it
            var vein = M(Slot("back.veins").material);
            for (int i = 0; i < HeartArteriesUp + HeartArteriesDown; i++)
            {
                bool up = i < HeartArteriesUp;
                float spread = up ? (i - (HeartArteriesUp - 1) * 0.5f) * 0.55f : (i - HeartArteriesUp - 0.5f) * 0.9f;
                var dir = new Vector2(spread, up ? 1f : -1f).normalized;
                float len = up ? Grid.H + 3f - c.y : c.y - BandTop(1, c.x) + 2f;
                var from = c + new Vector3(dir.x, dir.y, 0f) * R * 0.8f;
                var path = ProcMesh.VeinPath(seed * 19 + i, from, dir, len / Mathf.Abs(dir.y), 1.4f, 0.25f, c.z + (up ? 0.5f : -0.4f));
                P("HeartArtery", ProcMesh.Vein(path, R * ArteryR0, R * ArteryR1), rib, Vector3.zero);
                for (int j = 0; j < path.Count; j++) path[j] += new Vector3(0f, 0f, -R * ArteryR0 * 0.8f);
                P("ArteryVein", ProcMesh.Vein(path, VeinR0 * 1.2f, VeinR1 * 1.4f), vein, Vector3.zero);
            }
        }


        /// <summary>back.veins: glowing veins (the slot's material, its emission the light) running from the heart over
        /// the rock, branching, coming forward a little; with no heart they come from the side the slot's span ends on
        /// (N1: from the door of N2), spreading back across the room.</summary>
        void PutVeins(BiomeSlot vs)
        {
            var mat = M(vs.material);
            int n = Mathf.Max(1, Mathf.RoundToInt(vs.density * VeinsPerDensity));
            var holder = new GameObject("Veins").transform;
            holder.SetParent(transform, false);
            for (int i = 0; i < n; i++)
            {
                Vector3 from; Vector2 dir; float zEnd;
                if (hasHeart)
                {
                    float a = (i + 0.5f * H01(i, 1, 151)) / n * Mathf.PI * 2f + 0.3f;
                    dir = new Vector2(Mathf.Cos(a) * 1.4f, Mathf.Sin(a)).normalized; // flatter: the room is wider than tall
                    from = heartAt + new Vector3(dir.x, dir.y, 0f) * heartR * 0.85f;
                    zEnd = heartAt.z - VeinForward * (0.5f + 0.5f * H01(i, 2, 151));
                }
                else
                {
                    bool right = vs.xTo > 0.5f;
                    float sx = right ? Grid.W * vs.xTo - VeinSourceIn : Grid.W * vs.xFrom + VeinSourceIn;
                    float sy = Mathf.Lerp(3f, Grid.H - 3f, H01(i, 3, 151));
                    from = new Vector3(sx, sy, VeinSourceZ + 3f * H01(i, 4, 151));
                    float a = (H01(i, 5, 151) - 0.5f) * 1.4f;
                    dir = new Vector2((right ? -1f : 1f) * Mathf.Cos(a), Mathf.Sin(a));
                    zEnd = from.z - VeinForward * 0.6f;
                }
                float len = Size(vs, H01(i, 6, 151));
                var path = ProcMesh.VeinPath(seed * 23 + i, from, dir, len, VeinStep, VeinWander, zEnd);
                var g = Put("Vein", ProcMesh.Vein(path, VeinR0, VeinR1), mat, Vector3.zero, false);
                g.transform.SetParent(holder, true);
                // a branch or two off the way
                for (int b = 0; b < 2; b++)
                {
                    if (H01(i, 7 + b, 151) > VeinBranch) continue;
                    int at = Mathf.Clamp(Mathf.RoundToInt(path.Count * (0.3f + 0.4f * H01(i, 9 + b, 151))), 1, path.Count - 2);
                    float turn = (b == 0 ? 1f : -1f) * (0.5f + 0.4f * H01(i, 11 + b, 151));
                    float ba = Mathf.Atan2(dir.y, dir.x) + turn;
                    var bp = ProcMesh.VeinPath(seed * 29 + i * 3 + b, path[at], new Vector2(Mathf.Cos(ba), Mathf.Sin(ba)), len * 0.4f, VeinStep * 0.8f, VeinWander, path[at].z - 0.5f);
                    var bg = Put("VeinBranch", ProcMesh.Vein(bp, VeinR0 * 0.7f, VeinR1), mat, Vector3.zero, false);
                    bg.transform.SetParent(holder, true);
                }
            }
        }

        /// <summary>air.underglow: the light of the heart rising from below the floor, wide flat stepped glows (mode 7, in
        /// the beat) lying along the back floor at a few depths. The slot's density scales how many, minH their strength
        /// against <see cref="UnderglowK"/>; its material, if set, is the glow's colour (hex).</summary>
        void PutUnderglow(BiomeSlot ug)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Grid.W / 10f * UnderglowPer10 * ug.density));
            for (int i = 0; i < n; i++)
            {
                float x = Grid.W * (i + 0.5f) / n + (H01(i, 1, 152) - 0.5f) * 3f;
                // behind the mid band's hill: its lower half hidden by the ground, it rises from below (in front, a
                // whole ellipse read as a pink puddle on the floor)
                float z = Mathf.Lerp(UnderglowZ0, UnderglowZ1, H01(i, 2, 152));
                float y = BandTop(0, x) + UnderglowLift + ug.lift;
                float k = UnderglowK * Mathf.Max(0.1f, ug.minH) * (0.8f + 0.4f * H01(i, 3, 152));
                // the slot's material, when set, is the glow's colour (hex; the Pozo's embers), else the heart's reds
                string col = !string.IsNullOrEmpty(ug.material) ? ug.material : i % 2 == 0 ? UnderglowWarm : UnderglowHot;
                Put("Underglow", Quad(UnderglowW * (0.8f + 0.4f * H01(i, 4, 152)), UnderglowH), StepGlow(k, col), new Vector3(x, y, z), false);
            }
        }
    }
}
