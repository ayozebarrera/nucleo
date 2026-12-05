using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Three designed proposals for the giant's heart in N3 (corazon-n3, 2026-12-05; design/arte/luz-zonas.md "Tres
    /// propuestas"), chosen with the QA flag <c>-nucleoHeartVariant A|B|C</c> until the developer picks one (without it,
    /// the current heart, RoomDressing.Heart.cs). The developer read the current one as random circles overlapping, so
    /// every proposal follows the same rules:
    /// <list type="bullet">
    /// <item>One designed object, symmetric, its proportions authored here as data (units of the slot's radius).</item>
    /// <item>The light comes from the shape: seams, splits and the contour glow, in flat steps; the only glow behind
    /// it follows its silhouette (the outline grown in 2–3 steps), never a disc.</item>
    /// <item>A few thick veins grow from the heart (trunk, two branches, twigs) as glowing cracks in the rock, and a
    /// wave of light runs out along them with each beat (NucleoToon _BeatWave).</item>
    /// </list>
    /// A "Geoda partida": a stone geode split open, its core showing through the split. B "Corazón de piedra": a stone
    /// heart of plates with glowing seams in a symmetric ribcage, arteries into the vault. C "Núcleo en el pilar": the
    /// giant's spine floor to ceiling, a crystal set in carved rings, light running down its grooves.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>The proposal asked for on the command line ("" = the current heart).</summary>
        static string HeartVariant
        {
            get
            {
                string v = ZoneGame.QaArg("-nucleoHeartVariant", "").Trim().ToUpperInvariant();
                return v == "A" || v == "B" || v == "C" ? v : "";
            }
        }

        // ------------------------------------------------------------------ shared language
        /// <summary>The stepped ramp of the heart's light, hottest first.</summary>
        const string LightHot = "fff0c0", LightAmber = "ffb040", LightRed = "e03a1a", LightDeep = "5a0a10";
        /// <summary>The carved stone of the heart: dark, its top edges caught by the heart's light. The zone's grading darkens
        /// everything dim by about 0.6 (only the bright light is spared), so these steps sit higher than they read.</summary>
        static readonly string[] HeartStone = { "1a0808", "46160e", "7e2a12", "a63c16" };
        /// <summary>The bone-stone of the ribs, the spine and the arteries: a step lighter, so they read on the dark wall.</summary>
        static readonly string[] HeartBone = { "260c0a", "5e1e10", "a63c16", "d65a1c" };
        /// <summary>The heart's own stone plates (B): warmer, lit from inside.</summary>
        static readonly string[] HeartFlesh = { "260c0a", "5a0a10", "7e2a12", "a63c16" };
        /// <summary>The veins' light: red sides, amber front (all colours are steps of the scene's palette, so at rest
        /// nothing dithers between two of them).</summary>
        static readonly string[] VeinLight = { "5a0a10", "e03a1a", "ffb040", "ffb040" };
        /// <summary>The stone's own key: from the front and above, so the facets read in their steps and tops catch the red edge.</summary>
        static readonly Vector4 StoneKey = new Vector4(0.3f, 0.8f, -1f, 1f);
        /// <summary>The wave of each beat: speed (m/s), width of its band (m), and how far it takes the veins and the heart
        /// toward the white-hot step (share, at the front of the band; the heart's own pieces climb one step of the ramp
        /// instead, reds to amber, NucleoToon _BeatWave).</summary>
        const float WaveSpeed = 11f, WaveWidth = 2.6f, WaveVein = 0.9f, WaveHeart = -0.7f;
        /// <summary>Each proposal's size against the slot's radius and its height as a share of the room's (between the
        /// vault's front rock and the far band's hill).</summary>
        const float DesignScale = 0.85f, DesignYShare = 0.52f;

        /// <summary>Veins: glow radius (m) at the root of a trunk, a branch and a twig; the crack's dark lips against
        /// the glow; how much the glow thins to its tip; the crack's kink (degrees) at the middle of each leg.</summary>
        static readonly float[] VeinGlowR = { 0.22f, 0.12f, 0.07f };
        const float VeinLip = 1.6f, VeinTaper = 0.4f, VeinKink = 13f;
        /// <summary>Branches turn this far (degrees) off their trunk and are this share of what is left of it; twigs turn
        /// a little less and are one leg of this length (m).</summary>
        const float BranchTurn = 38f, BranchShare = 0.36f, TwigTurn = 32f, TwigLen = 1f;
        /// <summary>How far forward (m, toward the play plane) a vein comes over the rock by its tip.</summary>
        const float VeinComeForward = 2.2f;

        /// <summary>One straight leg of a vein: length (m) and heading (degrees, 0 = right, 90 = up).</summary>
        readonly struct Leg
        {
            public readonly float len, ang;
            public Leg(float len, float ang) { this.len = len; this.ang = ang; }
            public Leg Mirror => new Leg(len, 180f - ang);
        }

        Transform heartHolder;
        Material veinGlow, veinLip;

        GameObject HP(string n, Mesh m, Material mat)
        {
            var g = Put(n, m, mat, Vector3.zero, false);
            g.transform.SetParent(heartHolder, true);
            return g;
        }

        /// <summary>A flat colour of the ramp (all four bands one colour), own key, beating with the heart.</summary>
        Material HeartFlat(string hex, float emission, float wave)
        {
            var m = new Material(M("heartCore"));
            var c = NucleoPalette.Hex(hex);
            foreach (var p in new[] { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" }) m.SetColor(p, c);
            m.SetColor("_Emission", c * emission);
            m.SetVector("_OwnKey", HeartKey);
            m.SetFloat("_NoOutline", 1f);
            m.SetFloat("_CorruptImmune", 1f);
            return Waved(m, wave);
        }

        /// <summary>A stone ramp lit by its own key (no sun, no haze).</summary>
        Material HeartRamp(string[] ramp, Vector4 key, float emission = 0f, string emHex = LightRed)
        {
            var m = new Material(M("heartShell"));
            string[] props = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
            for (int i = 0; i < 4; i++) m.SetColor(props[i], NucleoPalette.Hex(ramp[i]));
            m.SetColor("_Emission", NucleoPalette.Hex(emHex) * emission);
            m.SetVector("_OwnKey", key);
            m.SetFloat("_CorruptImmune", 1f);
            m.SetFloat("_BandMid", StoneBands.x); m.SetFloat("_BandLight", StoneBands.y); m.SetFloat("_BandHigh", StoneBands.z);
            return m;
        }

        /// <summary>The stone's toon thresholds: lower than the default, so its big front facets take the lit step and
        /// only facets turned down fall into the shadow one.</summary>
        static readonly Vector3 StoneBands = new Vector3(0.05f, 0.3f, 0.8f);

        Material Waved(Material m, float k)
        {
            if (k == 0f) return m;
            m.SetVector("_BeatWave", new Vector4(WaveSpeed, WaveWidth, k, 1f));
            m.SetVector("_BeatOrigin", new Vector4(heartAt.x, heartAt.y, heartAt.z, 0f));
            return m;
        }

        /// <summary>The proposal's heart: places it like the current one (slot span, height share, depth), then the
        /// chosen design builds itself and its veins.</summary>
        void PutHeartDesign(BiomeSlot hs, string variant)
        {
            float R = hs.minH * DesignScale;
            float cx = Grid.W * (hs.xFrom + hs.xTo) * 0.5f;
            heartAt = new Vector3(cx, Grid.H * DesignYShare, HeartZ); heartR = R; hasHeart = true;
            heartHolder = new GameObject("GiantHeart" + variant).transform;
            heartHolder.SetParent(transform, false);
            veinGlow = Waved(HeartRamp(VeinLight, HeartKey), WaveVein);
            veinLip = HeartRamp(HeartStone, StoneKey);
            if (variant == "A") HeartGeode(R);
            else if (variant == "B") HeartStoneRibs(R);
            else HeartPillar(R);
        }

        /// <summary>
        /// A vein: a glowing crack in the rock (dark lips, light inside) along authored legs, each leg jogging twice
        /// (cracks are never straight). A trunk puts two branches, at its first and third joints, one to each side
        /// (<paramref name="hand"/> picks the first); a branch puts one twig at its joint.
        /// </summary>
        void GrowVein(Vector3 from, Leg[] legs, int level, int hand, float kink = VeinKink, float zForward = VeinComeForward,
            float glowR = -1f, float lipK = VeinLip)
        {
            float total = 0f; foreach (var l in legs) total += l.len;
            var path = new List<Vector3> { from };
            var joints = new List<(int at, float ang)>();
            var p = from; float run = 0f;
            float[] jog = { 1f, -1.2f, 0.4f }; // a crack's jogs along one leg: out, back past the line, settle
            for (int i = 0; i < legs.Length; i++)
                for (int s = 0; s < 3; s++)
                {
                    float a = (legs[i].ang + jog[s] * kink * hand * (level == 0 ? 1f : 0.7f)) * Mathf.Deg2Rad;
                    float step = legs[i].len / 3f;
                    p += new Vector3(Mathf.Cos(a) * step, Mathf.Sin(a) * step, 0f);
                    run += step;
                    p.z = from.z - zForward * (run / total);
                    path.Add(p);
                    if (s == 2 && i < legs.Length - 1) joints.Add((path.Count - 1, legs[i + 1].ang));
                }
            float r0 = glowR > 0f ? glowR : VeinGlowR[Mathf.Min(level, 2)];
            float lr0 = r0 * lipK, r1 = r0 * VeinTaper;
            HP("VeinLip", ProcMesh.Vein(path, lr0, lr0 * VeinTaper), veinLip);
            var front = new List<Vector3>(path);
            for (int j = 0; j < front.Count; j++) front[j] += new Vector3(0f, 0f, -(lr0 - r0 * 0.6f));
            HP("VeinGlow", ProcMesh.Vein(front, r0, r1), veinGlow);
            if (level >= 2) return;
            float left = total;
            int side = hand;
            for (int j = 0; j < joints.Count; j++)
            {
                left -= legs[j].len;
                if (level == 0 && j % 2 == 1) continue;
                var at = path[joints[j].at];
                float ang = joints[j].ang + side * (level == 0 ? BranchTurn : TwigTurn);
                if (level == 0)
                {
                    float bl = Mathf.Max(2f, left * BranchShare);
                    GrowVein(at, new[] { new Leg(bl * 0.5f, ang), new Leg(bl * 0.5f, ang + side * 12f) }, 1, side, kink, zForward * 0.4f);
                }
                else GrowVein(at, new[] { new Leg(TwigLen, ang) }, 2, side, kink, zForward * 0.2f);
                side = -side;
            }
        }

        /// <summary>A trunk and its mirror across the heart's vertical axis.</summary>
        void GrowVeinPair(Vector2 fromR, float z, float R, Leg[] legs, int hand = 1, float kink = VeinKink)
        {
            var m = new Leg[legs.Length];
            for (int i = 0; i < legs.Length; i++) m[i] = legs[i].Mirror;
            GrowVein(heartAt + new Vector3(fromR.x * R, fromR.y * R, z), legs, 0, hand, kink);
            GrowVein(heartAt + new Vector3(-fromR.x * R, fromR.y * R, z), m, 0, -hand, kink);
        }

        /// <summary>The silhouette's own glow: the outline grown in steps behind the shape (contour light, then red,
        /// then deep crimson), each a flat colour that beats.</summary>
        void SilhouetteGlow(IList<Vector2> outline, float R, float z, (float grow, string hex, float em)[] steps)
        {
            for (int i = 0; i < steps.Length; i++)
                HP("HeartGlowBand", ProcMesh.FlatPoly(ProcMesh.Dilate(outline, steps[i].grow), heartAt + new Vector3(0f, 0f, z + i * 0.04f), R),
                    HeartFlat(steps[i].hex, steps[i].em, WaveHeart));
        }

        // ------------------------------------------------------------------ A: the split geode
        /// <summary>A: the geode's right half outline (top point to bottom, units of R): pointed above, full below, like a
        /// seed of stone; straight sides, so it reads cut, never round.</summary>
        static readonly Vector2[] GeodeHalf =
        {
            new(0f, 1.25f), new(0.34f, 1.02f), new(0.62f, 0.66f), new(0.8f, 0.2f), new(0.8f, -0.3f),
            new(0.62f, -0.78f), new(0.3f, -1.06f), new(0f, -1.13f)
        };
        /// <summary>A: the split, top to bottom: (y, x of its middle line); it zigzags like a real crack.</summary>
        static readonly Vector2[] GeodeSplit =
        {
            new(1.25f, 0f), new(0.98f, 0.06f), new(0.7f, -0.09f), new(0.4f, 0.1f), new(0.08f, -0.08f),
            new(-0.26f, 0.1f), new(-0.6f, -0.07f), new(-0.9f, 0.05f), new(-1.13f, 0f)
        };
        /// <summary>A: widest opening of the split (units), the height of that and the reach of the opening; the lip's lit
        /// band width; the halves' facet lift and the core's.</summary>
        const float GeodeGap = 0.38f, GeodeGapMid = 0.05f, GeodeGapHalf = 1.22f, GeodeLip = 0.06f, GeodeLift = 0.24f, GeodeCoreLift = 0.3f;
        /// <summary>A: where the trunks leave the shell's contour (units) and the cracks across the shell that feed them.</summary>
        static readonly Vector2 GeodeTrunkHi = new(0.8f, 0.14f), GeodeTrunkLo = new(0.62f, -0.78f);

        float GeodeGapAt(float y) { float u = (y - GeodeGapMid) / GeodeGapHalf; return GeodeGap * Mathf.Max(0f, 1f - u * u); }

        void HeartGeode(float R)
        {
            var c = heartAt;
            var outline = ProcMesh.Mirrored(GeodeHalf);
            // the glow behind follows the geode's outline in three steps
            SilhouetteGlow(outline, R, R * 0.45f, new[] { (0.06f, LightAmber, 0f), (0.13f, LightRed, 0f), (0.24f, LightDeep, 0f) });
            // the cavity inside the split, and the faceted core filling it
            var openR = new List<Vector2>(); var openL = new List<Vector2>();
            foreach (var s in GeodeSplit) { float g = GeodeGapAt(s.x) * 0.5f; openR.Add(new Vector2(s.y + g, s.x)); openL.Add(new Vector2(s.y - g, s.x)); }
            var cavity = new List<Vector2>(openR);
            for (int i = openL.Count - 2; i >= 1; i--) cavity.Add(openL[i]);
            HP("GeodeCavity", ProcMesh.FlatPoly(ProcMesh.Dilate(cavity, 0.06f), c + new Vector3(0f, 0f, R * 0.25f), R), HeartFlat(LightRed, 0f, WaveHeart));
            var core = Waved(CoreMat(), WaveHeart);
            // the core: a tall cut crystal, wider than the opening (its sides tuck under the lips)
            Vector2[] gem = { new(0f, 1f), new(0.18f, 0.6f), new(0.26f, 0.12f), new(0.22f, -0.42f), new(0f, -0.92f), new(-0.22f, -0.42f), new(-0.26f, 0.12f), new(-0.18f, 0.6f) };
            HP("GeodeCore", ProcMesh.FacetSlab(gem, c + new Vector3(0f, 0f, R * 0.12f), R, new Vector2(0f, 0.1f), 0.5f, R * GeodeCoreLift, R * 0.2f), core);
            var stone = HeartRamp(HeartStone, StoneKey);
            float zs = -R * 0.3f;
            for (int side = -1; side <= 1; side += 2)
            {
                // the half: the outer arc plus the split's edge, faceted to a ridge toward its outer side
                var half = new List<Vector2>();
                var edge = side > 0 ? openR : openL;
                foreach (var e in edge) half.Add(e);
                for (int i = GeodeHalf.Length - 2; i >= 1; i--) half.Add(new Vector2(GeodeHalf[i].x * side, GeodeHalf[i].y));
                HP("GeodeHalf", ProcMesh.FacetSlab(half, c, R, new Vector2(side * 0.42f, 0.12f), 0.6f, R * GeodeLift, R * 0.35f), stone);
                // the lip: the split's edge lit by the core, a band over the stone's rim
                var lip = new List<Vector2>(edge);
                for (int i = edge.Count - 1; i >= 0; i--) lip.Add(edge[i] + new Vector2(side * GeodeLip * (0.4f + GeodeGapAt(edge[i].y) / GeodeGap), 0f));
                HP("GeodeLip", ProcMesh.FlatPoly(lip, c + new Vector3(0f, 0f, -R * 0.1f), R), HeartFlat(LightAmber, 0f, WaveHeart));
                // two thin cracks across the shell, from the split out to where the trunks leave the contour
                foreach (var to in new[] { GeodeTrunkHi, GeodeTrunkLo })
                {
                    var from = new Vector2(Edge(edge, to.y + 0.34f) + side * 0.02f, to.y + 0.34f);
                    var d = new Vector2(to.x * side, to.y) - from;
                    GrowVein(c + new Vector3(from.x * R, from.y * R, zs), new[] { new Leg(d.magnitude * R, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg) }, 2, side, VeinKink * 0.6f, 0f);
                }
            }
            // six trunks: two a side from the contour (up to the vault, out and down to the floor), one up from the
            // top point, one down from the foot
            GrowVeinPair(GeodeTrunkHi, zs * 0.6f, R, new[] { new Leg(3f, 10f), new Leg(3.6f, 24f), new Leg(4.4f, 8f), new Leg(3.4f, 30f) });
            GrowVeinPair(GeodeTrunkLo, zs * 0.6f, R, new[] { new Leg(2.2f, -38f), new Leg(3.6f, -10f), new Leg(4.2f, -22f) }, -1);
            GrowVein(c + new Vector3(0f, R * 1.22f, zs * 0.5f), new[] { new Leg(1.4f, 90f), new Leg(2.4f, 92f) }, 0, 1);
            GrowVein(c + new Vector3(0f, -R * 1.1f, zs * 0.5f), new[] { new Leg(1.4f, -90f), new Leg(2.4f, -88f) }, 0, -1, VeinKink, 3.4f);
        }

        /// <summary>The heart's faceted crystal: heartCore lit toward the camera, its bands high (only facets facing
        /// out are white-hot).</summary>
        Material CoreMat()
        {
            var core = OwnLit("heartCore", HeartKey);
            core.SetFloat("_BandMid", HeartBands.x); core.SetFloat("_BandLight", HeartBands.y); core.SetFloat("_BandHigh", HeartBands.z);
            return core;
        }

        /// <summary>The x of a polyline (points top to bottom) at height y (units).</summary>
        static float Edge(List<Vector2> pts, float y)
        {
            for (int i = 0; i < pts.Count - 1; i++)
                if (y <= pts[i].y && y >= pts[i + 1].y) return Mathf.Lerp(pts[i].x, pts[i + 1].x, Mathf.InverseLerp(pts[i].y, pts[i + 1].y, y));
            return pts[0].x;
        }

        // ------------------------------------------------------------------ B: the stone heart in the ribcage
        /// <summary>B: the heart's right half (notch between the lobes to the tip, units): broad shoulders, a blunt tip.</summary>
        static readonly Vector2[] StoneHeartHalf =
        {
            new(0f, 0.7f), new(0.16f, 0.86f), new(0.4f, 0.98f), new(0.66f, 0.96f), new(0.86f, 0.8f), new(0.97f, 0.5f),
            new(0.96f, 0.12f), new(0.82f, -0.28f), new(0.58f, -0.62f), new(0.3f, -0.9f), new(0.1f, -1.04f), new(0f, -1.06f)
        };
        /// <summary>B: the right side's plates (the left mirrors them): the lobe above the groove, the outer and the
        /// inner ventricle. The seams between them are where the light comes out.</summary>
        static readonly Vector2[][] StoneHeartPlates =
        {
            new Vector2[] { new(0f, 0.7f), new(0.16f, 0.86f), new(0.4f, 0.98f), new(0.66f, 0.96f), new(0.86f, 0.8f), new(0.97f, 0.5f), new(0.5f, 0.36f), new(0f, 0.3f) },
            new Vector2[] { new(0.97f, 0.5f), new(0.96f, 0.12f), new(0.82f, -0.28f), new(0.58f, -0.62f), new(0.42f, -0.1f), new(0.5f, 0.36f) },
            new Vector2[] { new(0f, 0.3f), new(0.5f, 0.36f), new(0.42f, -0.1f), new(0.58f, -0.62f), new(0.3f, -0.9f), new(0.1f, -1.04f), new(0f, -1.06f) },
        };
        /// <summary>B: half the seams' width (units), the plates' facet lift, and the white-hot inner light's shrink.</summary>
        const float StoneSeam = 0.035f, StoneLift = 0.24f, StoneHotShrink = 0.5f;
        /// <summary>B: the ribcage, pair by pair from the top: height where the rib leaves the spine, its reach and drop (units).</summary>
        static readonly Vector3[] Ribs = { new(1.4f, 1.3f, 0.55f), new(0.68f, 1.56f, 0.64f), new(-0.06f, 1.46f, 0.62f) };
        const float RibSpineZ = 0.7f, RibEndZ = 0.5f, RibR0 = 0.12f, RibR1 = 0.07f, RibSweep = 50f;

        void HeartStoneRibs(float R)
        {
            var c = heartAt;
            var outline = ProcMesh.Mirrored(StoneHeartHalf);
            // the spine and the ribs behind it all, symmetric like a nave
            var bone = HeartRamp(HeartBone, StoneKey);
            for (int i = 0; i < 10; i++)
            {
                float y = 2.2f - i * 0.48f;
                Vector2[] vb = { new(0.2f, 0.15f), new(0.13f, 0.2f), new(-0.13f, 0.2f), new(-0.2f, 0.15f), new(-0.2f, -0.15f), new(-0.13f, -0.2f), new(0.13f, -0.2f), new(0.2f, -0.15f) };
                HP("Vertebra", ProcMesh.FacetSlab(vb, c + new Vector3(0f, y * R, R * RibSpineZ), R, Vector2.zero, 0.5f, R * 0.12f, R * 0.2f), bone);
            }
            foreach (var rb in Ribs)
                for (int side = -1; side <= 1; side += 2)
                {
                    var path = new List<Vector3>();
                    const int n = 12;
                    for (int k = 0; k <= n; k++)
                    {
                        float th = Mathf.Lerp(90f, -RibSweep, k / (float)n) * Mathf.Deg2Rad;
                        float x = 0.16f + rb.y * Mathf.Cos(th), y = rb.x - rb.z + rb.z * Mathf.Sin(th);
                        path.Add(c + new Vector3(side * x * R, y * R, R * Mathf.Lerp(RibSpineZ, RibEndZ, k / (float)n)));
                    }
                    HP("Rib", ProcMesh.Vein(path, R * RibR0, R * RibR1), bone);
                }
            // light behind the plates: amber at the contour and in the seams, white-hot in the middle
            SilhouetteGlow(outline, R, R * 0.2f, new[] { (0.035f, LightAmber, 0f), (0.11f, LightRed, 0f), (0.21f, LightDeep, 0f) });
            HP("HeartHot", ProcMesh.FlatPoly(ProcMesh.Dilate(outline, -StoneHotShrink), c + new Vector3(0f, 0f, R * 0.15f), R), HeartFlat(LightHot, 0f, WaveHeart));
            var flesh = Waved(HeartRamp(HeartFlesh, new Vector4(0.2f, 0.6f, -1f, 1f)), WaveHeart * 0.6f);
            foreach (var pl in StoneHeartPlates)
                for (int side = -1; side <= 1; side += 2)
                {
                    var q = new Vector2[pl.Length];
                    for (int i = 0; i < pl.Length; i++) q[i] = new Vector2(pl[i].x * side, pl[i].y);
                    var cen = Vector2.zero; foreach (var p in q) cen += p; cen /= q.Length;
                    HP("HeartPlate", ProcMesh.FacetSlab(ProcMesh.Dilate(q, -StoneSeam), c, R, cen, 0.5f, R * StoneLift, R * 0.08f), flesh);
                }
            // arteries: three thick bone-stone tubes from behind the lobes up into the vault, light inside them, branching
            // into cracks as they reach it
            var lipWas = veinLip; veinLip = bone;
            GrowVein(c + new Vector3(0f, R * 0.8f, R * 0.25f), new[] { new Leg(1.6f, 90f), new Leg(3f, 90f) }, 0, 1, 3f, 1.4f, R * 0.06f, 3f);
            var art = new[] { new Leg(1.6f, 40f), new Leg(3f, 12f), new Leg(3.6f, -4f), new Leg(3.4f, 18f) };
            var artM = new Leg[art.Length]; for (int i = 0; i < art.Length; i++) artM[i] = art[i].Mirror;
            GrowVein(c + new Vector3(0.78f * R, 0.8f * R, R * 0.25f), art, 0, 1, 3f, 1.4f, R * 0.05f, 3.2f);
            GrowVein(c + new Vector3(-0.78f * R, 0.8f * R, R * 0.25f), artM, 0, -1, 3f, 1.4f, R * 0.05f, 3.2f);
            veinLip = lipWas;
            // and two veins down from the tip, out along the floor
            GrowVeinPair(new Vector2(0.3f, -0.9f), -R * 0.1f, R, new[] { new Leg(1.2f, -56f), new Leg(3f, -18f), new Leg(4f, -6f), new Leg(3.4f, -14f) }, -1);
        }

        // ------------------------------------------------------------------ C: the core in the pillar
        /// <summary>C: the spine's drums from the socket outward (height, half-width in units; a thin gap between each).</summary>
        static readonly Vector2[] PillarDrums = { new(0.12f, 0.24f), new(0.36f, 0.33f), new(0.1f, 0.25f), new(0.36f, 0.31f), new(0.1f, 0.24f), new(0.4f, 0.3f), new(0.1f, 0.23f), new(0.44f, 0.29f) };
        /// <summary>C: the socket's carved ring (outer, inner radius, units), the outer ring of carved blocks, the
        /// grooves' x, the gap between drums and between blocks.</summary>
        const float SocketOut = 0.6f, SocketIn = 0.38f, OuterRingOut = 0.92f, OuterRingIn = 0.74f, PillarGroove = 0.12f, PillarGap = 0.035f, RingGap = 0.04f;
        static readonly Vector2[] PillarGem = { new(0f, 0.4f), new(0.18f, 0.2f), new(0.22f, 0f), new(0.18f, -0.2f), new(0f, -0.4f), new(-0.18f, -0.2f), new(-0.22f, 0f), new(-0.18f, 0.2f) };

        void HeartPillar(float R)
        {
            var c = heartAt;
            var stone = HeartRamp(HeartBone, new Vector4(-0.45f, 0.8f, -0.6f, 1f));
            float floorY = BandTop(1, c.x) - 1.5f, ceilY = Grid.H + 3f;
            // the pillar's own glow: its silhouette grown in two steps, from the socket down and up, tapering to a point
            Vector2[] halo = { new(0f, 3.4f), new(0.37f, 2.6f), new(0.37f, -2.6f), new(0f, -3.4f), new(-0.37f, -2.6f), new(-0.37f, 2.6f) };
            HP("PillarGlow", ProcMesh.FlatPoly(ProcMesh.Dilate(halo, 0.1f), c + new Vector3(0f, 0f, R * 0.5f), R), HeartFlat(LightDeep, 0f, WaveHeart));
            HP("PillarGlow", ProcMesh.FlatPoly(halo, c + new Vector3(0f, 0f, R * 0.46f), R), HeartFlat(LightRed, 0f, WaveHeart));
            // drums up and down from the socket
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float y = SocketOut * 0.8f;
                int i = 0;
                while (c.y + dir * y * R < ceilY && c.y + dir * y * R > floorY && i < 40)
                {
                    // the authored drums, then the last body and disc repeating to the end
                    var d = PillarDrums[i < PillarDrums.Length ? i : PillarDrums.Length - 2 + (i - PillarDrums.Length) % 2];
                    float yc = y + d.x * 0.5f;
                    float w = d.y, h = d.x * 0.5f, ch = Mathf.Min(h, 0.08f);
                    Vector2[] drum = { new(w, h - ch), new(w - ch, h), new(-w + ch, h), new(-w, h - ch), new(-w, -h + ch), new(-w + ch, -h), new(w - ch, -h), new(w, -h + ch) };
                    HP("PillarDrum", ProcMesh.FacetSlab(drum, c + new Vector3(0f, dir * yc * R, 0f), R, Vector2.zero, 0.6f, R * (d.x > 0.2f ? 0.16f : 0.1f), R * 0.4f), stone);
                    y += d.x + PillarGap;
                    i++;
                }
            }
            // the outer ring: eight carved blocks with light in the joints between them
            HP("PillarRingLight", ProcMesh.CarvedRing(8, (OuterRingOut - 0.04f) * R, (OuterRingIn + 0.04f) * R, 0f, 0f, c + new Vector3(0f, 0f, -R * 0.12f), 22.5f), HeartFlat(LightRed, 0f, WaveHeart));
            for (int i = 0; i < 8; i++)
            {
                float a0 = (i * 45f + 22.5f) * Mathf.Deg2Rad, a1 = ((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad;
                Vector2 o0 = new(Mathf.Cos(a0), Mathf.Sin(a0)), o1 = new(Mathf.Cos(a1), Mathf.Sin(a1));
                var t = (o1 - o0).normalized * RingGap;
                Vector2[] blk = { o0 * OuterRingIn + t, o1 * OuterRingIn - t, o1 * OuterRingOut - t, o0 * OuterRingOut + t };
                var cen = (blk[0] + blk[1] + blk[2] + blk[3]) * 0.25f;
                HP("PillarRingBlock", ProcMesh.FacetSlab(blk, c + new Vector3(0f, 0f, -R * 0.2f), R, cen, 0.5f, R * 0.1f, R * 0.12f), stone);
            }
            // the socket: light round the gem, the carved ring holding it, the gem
            HP("PillarSocketLight", ProcMesh.FlatPoly(Octagon(SocketIn + 0.03f), c + new Vector3(0f, 0f, -R * 0.2f), R), HeartFlat(LightAmber, 0f, WaveHeart));
            HP("PillarSocket", ProcMesh.CarvedRing(8, SocketOut * R, SocketIn * R, R * 0.16f, R * 0.3f, c + new Vector3(0f, 0f, -R * 0.32f), 0f), stone);
            HP("PillarGem", ProcMesh.FacetSlab(PillarGem, c + new Vector3(0f, 0f, -R * 0.28f), R, Vector2.zero, 0.5f, R * 0.32f, R * 0.1f), Waved(CoreMat(), WaveHeart));
            // the light pours down and up the pillar's two grooves, and spreads over the vault and the floor
            float zg = -R * 0.18f;
            // they turn out along the vault and the floor where the room still shows them (the front rock hides the rest)
            float up = PillarTurnUp - OuterRingOut * R, down = PillarTurnDown - OuterRingOut * R;
            GrowVeinPair(new Vector2(PillarGroove, OuterRingOut), zg, R, new[] { new Leg(up, 90f), new Leg(1.4f, 45f), new Leg(4f, 6f), new Leg(4.4f, 14f) }, -1, 0f);
            GrowVeinPair(new Vector2(PillarGroove, -OuterRingOut), zg, R, new[] { new Leg(down, -90f), new Leg(1.4f, -45f), new Leg(4f, -6f), new Leg(4.4f, -12f) }, 1, 0f);
            // the grooves run on through the socket ring's lower and upper blocks to the gem
            foreach (int dir in new[] { -1, 1 })
                for (int side = -1; side <= 1; side += 2)
                    GrowVein(c + new Vector3(side * PillarGroove * R, dir * SocketOut * R, zg), new[] { new Leg((OuterRingOut - SocketOut) * R, dir * 90f) }, 2, side, 0f, 0f, VeinGlowR[0]);
        }

        /// <summary>C: how far (m) above and below the heart the grooves turn out along the vault and the floor.</summary>
        const float PillarTurnUp = 4.2f, PillarTurnDown = 3.8f;

        static Vector2[] Octagon(float r)
        {
            var o = new Vector2[8];
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; o[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return o;
        }
    }
}
