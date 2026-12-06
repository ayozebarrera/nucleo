using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The heart of the giant in N3 (corazon-n3, 2026-12-05, chosen by the developer among three proposals, "Núcleo en
    /// el pilar"; design/arte/luz-zonas.md "El núcleo en el pilar"). One designed object, symmetric, its proportions
    /// authored here as data (units of the radius): the giant's spine, a column of massive carved drums running from
    /// below the floor to above the vault, and set in it at mid height a great faceted crystal held by two rings of
    /// solid carved stone blocks with light in their joints. The light comes from the shape: the crystal, the joints, and
    /// two grooves down the front of the column that carry it up into the vault and down into the floor, where a few
    /// thick veins run on as glowing cracks in the rock (trunk, two branches). With each beat a pulse runs out from the
    /// crystal along the grooves and then the veins (NucleoToon _BeatWave, WorldMotion _NucleoBeatClock). Every colour
    /// is a step of the scene's palette, so nothing dithers at rest. N1 has the veins alone, coming from the door of N2
    /// (back.veins without a heart). Every piece is behind an optional slot (outside the layer contract).
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>far.heart: depth of the heart's centre (m behind the play plane: in front of the far band's hill, so it
        /// shows whole between the vault's front rock and the mid band), its height as a share of the room's, and its
        /// radius against the slot's minH (the crystal in its rings about 40 % of the screen's height).</summary>
        const float HeartZ = 8.4f, HeartYShare = 0.5f, HeartScale = 1f;
        /// <summary>The heart's own key (world direction to its light): toward the camera and a little up.</summary>
        static readonly Vector4 HeartKey = new Vector4(0.15f, 0.35f, -1f, 1f);
        /// <summary>The stone's own key: from the front and above, so the facets read in their steps and tops catch the edge.</summary>
        static readonly Vector4 StoneKey = new Vector4(0.3f, 0.8f, -1f, 1f);
        /// <summary>The stone's toon thresholds: lower than the default, so its big front facets take the lit step.</summary>
        static readonly Vector3 StoneBands = new Vector3(0.05f, 0.3f, 0.8f);

        /// <summary>The heart's light, hottest first (the scene adds these to its palette, BiomeDef.scenePalettes).</summary>
        const string LightHot = "fff0c0", LightAmber = "ffb040", LightRed = "e03a1a", LightDeep = "5a0a10";
        /// <summary>The pillar's stone: dark, its facets turned up catching a red edge. The zone's grading darkens all
        /// that is dim by about 0.6 (only bright light is spared), so the steps sit higher than they read.</summary>
        static readonly string[] PillarStone = { "1a0808", "5e1e10", "7e2a12", "a63c16" };
        /// <summary>The carved grooves' lips: darker than the column.</summary>
        static readonly string[] HeartCage = { "100506", "1a0808", "34100c", "5e1e10" };
        /// <summary>The crystal: crimson, red, amber, white-hot; its toon thresholds high, so only facets facing out are white.</summary>
        static readonly string[] CoreRamp = { LightDeep, LightRed, LightAmber, LightHot };
        static readonly Vector3 CoreBands = new Vector3(0.3f, 0.66f, 0.93f);
        /// <summary>The veins' light: red, a step under the heart's seams, so the heart is clearly the brightest.</summary>
        static readonly string[] VeinLight = { "34100c", "7e2a12", "e03a1a", "e03a1a" };

        /// <summary>The column's drums from the crystal's rings outward (height, half-width, units; a dark joint between
        /// each): a short collar, then massive bodies and thin discs, the last two repeating beyond the frame.</summary>
        static readonly Vector2[] PillarDrums = { new(0.14f, 0.36f), new(0.46f, 0.46f), new(0.12f, 0.38f), new(0.5f, 0.45f), new(0.12f, 0.37f), new(0.54f, 0.44f) };
        const float DrumGap = 0.035f, DrumLift = 0.16f, DrumDepth = 0.6f;
        /// <summary>The crystal's rings of carved blocks (outer and inner radius, units; eight blocks each, the joints'
        /// width), the outer ring turned half a block from the inner.</summary>
        const float RingOut = 0.9f, RingIn = 0.7f, SocketOut = 0.65f, SocketIn = 0.45f, RingJoint = 0.045f;
        /// <summary>The crystal (units): tall, eight-sided, its tips tucked under the socket's blocks.</summary>
        static readonly Vector2[] CoreGem = { new(0f, 0.54f), new(0.25f, 0.29f), new(0.33f, 0f), new(0.25f, -0.29f), new(0f, -0.54f), new(-0.25f, -0.29f), new(-0.33f, 0f), new(-0.25f, 0.29f) };
        /// <summary>The grooves down the column's front: their x (units), width of the light and of the carved lip.</summary>
        const float GrooveX = 0.17f, GrooveW = 0.075f, GrooveLipW = 0.14f;
        /// <summary>The silhouette's light behind the rings: grown by these steps (units), red then deep crimson.</summary>
        static readonly float[] RingGlowSteps = { 0.1f, 0.22f };
        /// <summary>How far (m) above and below the crystal the grooves' light turns out along the vault and the floor.</summary>
        const float GrooveTurnUp = 5.2f, GrooveTurnDown = 4.6f;

        /// <summary>The beat's pulse: speed (m/s); along the grooves and joints, the share toward white-hot and the band's
        /// width (m); on the crystal and the glow behind (reds to amber, ambers to white), share and width (m: the flush
        /// lingers); on the veins.</summary>
        const float WaveSpeed = 6f, SeamWave = 0.9f, SeamWaveWidth = 3f, FlushWave = -0.6f, FlushWidth = 4.5f, WaveVein = 0.8f, VeinWaveWidth = 2.6f;

        /// <summary>Veins: glow radius (m) at the root of a trunk and of a branch; the crack's dark lips against the glow;
        /// how much the glow thins to its tip; the crack's jog (degrees) along each leg; branches' turn (degrees) and
        /// share of what is left of their trunk; how far forward (m) a vein comes over the rock by its tip.</summary>
        static readonly float[] VeinGlowR = { 0.3f, 0.17f };
        const float VeinLip = 1.6f, VeinTaper = 0.45f, VeinKink = 13f, BranchTurn = 38f, BranchShare = 0.36f, VeinComeForward = 2.2f;

        /// <summary>back.veins in a room with no heart (N1): trunks per unit of density; the fan of their headings (degrees
        /// off level, taken in this order) and how far apart (m per degree) they leave the door; each trunk's legs (share
        /// of its length, share of the fan's angle: they open out as they go) and the legs' jitter (degrees); their reach
        /// against the slot's size; the trunk's glow radius at the door; the source's depth, height (share of the room)
        /// and how far inside the room it is (m from the side the slot's span ends on: the door of N2; negative, beyond the
        /// room's edge, so they meet behind the rock round the door).</summary>
        const int VeinsPerDensity = 4;
        static readonly float[] VeinFan = { -6f, 18f, -26f, 34f };
        static readonly float[] VeinLegShare = { 0.18f, 0.3f, 0.3f, 0.22f }, VeinLegBend = { 0.3f, 0.9f, 1.5f, 1.9f };
        const float VeinRootSpread = 0.06f, VeinLegJitter = 12f, VeinReach = 0.8f, VeinTrunkR = 0.34f;
        const float VeinSourceZ = 6f, VeinSourceY = 0.55f, VeinSourceIn = -1.5f;

        /// <summary>air.underglow: wide flat glows on the floor behind the play plane (light rising from below):
        /// how many per 10 m of room at density 1, their size, depth range and strength.</summary>
        const float UnderglowPer10 = 1.1f, UnderglowW = 14f, UnderglowH = 6f, UnderglowZ0 = 8.2f, UnderglowZ1 = 9.6f, UnderglowLift = -0.4f, UnderglowK = 0.5f;
        const string UnderglowWarm = "ff4a1c", UnderglowHot = "ff7a30";

        Vector3 heartAt; float heartR; bool hasHeart;
        Transform heartHolder;
        Material veinGlow, veinLip;

        /// <summary>Depth range (m behind the play plane) of the giant's heart in this room, or zero with none: the
        /// composite spares its bright pixels the zone light's grading (ZoneGame, _NucleoHeroGlow).</summary>
        public Vector2 HeartDepth => hasHeart ? new Vector2(heartAt.z - heartR * HeartDepthK, heartAt.z + heartR * HeartDepthK) : Vector2.zero;
        /// <summary>Half-depth of the heart's spared range against its radius.</summary>
        const float HeartDepthK = 1.2f;

        /// <summary>True if a background mass at room x would stand in front of the heart (far.heart): the back wall's
        /// masses and the mid band's boulders leave it and its rings in view.</summary>
        bool BeforeHeart(float x)
        {
            var hs = Slot("far.heart");
            if (hs.density <= 0f) return false;
            return Mathf.Abs(x - Grid.W * (hs.xFrom + hs.xTo) * 0.5f) < hs.minH * HeartClearK;
        }
        /// <summary>Half-width of the clear view to the heart and its rings, against the slot's radius.</summary>
        const float HeartClearK = 1.5f;

        /// <summary>The heart with its veins (N3), or veins alone (N1) and the light from below (each where its slot asks).</summary>
        void BuildHeart()
        {
            hasHeart = false;
            var hs = Slot("far.heart");
            if (hs.density > 0f) { PutHeart(hs); return; } // the heart grows its own veins; its light comes from the shape
            var vs = Slot("back.veins");
            if (vs.density > 0f) PutVeins(vs);
            var ug = Slot("air.underglow");
            if (ug.density > 0f) PutUnderglow(ug);
        }

        GameObject HP(string n, Mesh m, Material mat)
        {
            var g = Put(n, m, mat, Vector3.zero, false);
            g.transform.SetParent(heartHolder, true);
            return g;
        }

        /// <summary>A stepped ramp lit by its own key (no sun, no haze, no outline).</summary>
        Material HeartRamp(string[] ramp, Vector4 key, bool stone = true)
        {
            var m = new Material(M("heartShell"));
            string[] props = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };
            for (int i = 0; i < 4; i++) m.SetColor(props[i], NucleoPalette.Hex(ramp[i]));
            m.SetColor("_Emission", Color.black);
            m.SetVector("_OwnKey", key);
            m.SetFloat("_CorruptImmune", 1f);
            m.SetFloat("_NoOutline", 1f);
            if (stone) { m.SetFloat("_BandMid", StoneBands.x); m.SetFloat("_BandLight", StoneBands.y); m.SetFloat("_BandHigh", StoneBands.z); }
            return m;
        }

        /// <summary>One flat colour of the heart's light (all four bands one step).</summary>
        Material HeartFlat(string hex) { var c = hex; return HeartRamp(new[] { c, c, c, c }, HeartKey, false); }

        /// <summary>The beat's pulse on a material: <paramref name="k"/> &gt; 0 toward white-hot, &lt; 0 reds to amber;
        /// along the seams (distance in uv.x) or out from the heart's centre.</summary>
        Material Pulse(Material m, float k, float width, bool alongSeams)
        {
            m.SetVector("_BeatWave", new Vector4(WaveSpeed, width, k, 1f));
            m.SetVector("_BeatOrigin", new Vector4(heartAt.x, heartAt.y, heartAt.z, alongSeams ? 1f : 0f));
            return m;
        }

        /// <summary>far.heart: the pillar, its crystal in rings of carved blocks, its grooves of light and the veins.</summary>
        void PutHeart(BiomeSlot hs)
        {
            float R = hs.minH * HeartScale;
            heartAt = new Vector3(Grid.W * (hs.xFrom + hs.xTo) * 0.5f, Grid.H * HeartYShare, HeartZ); heartR = R; hasHeart = true;
            heartHolder = new GameObject("GiantHeart").transform;
            heartHolder.SetParent(transform, false);
            var c = heartAt;
            var stone = HeartRamp(PillarStone, new Vector4(-0.45f, 0.8f, -0.75f, 1f));
            var lip = HeartRamp(HeartCage, StoneKey);
            veinGlow = Pulse(HeartRamp(VeinLight, HeartKey, false), WaveVein, VeinWaveWidth, false);
            veinLip = lip;

            // the column: massive drums from the rings to beyond the frame, up and down
            float floorY = 0f, ceilY = Grid.H + 4f;
            var drumFront = new List<float>();
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float y = RingOut * 0.82f;
                for (int i = 0; i < 40 && c.y + dir * y * R < ceilY && c.y + dir * y * R > floorY; i++)
                {
                    var d = PillarDrums[i < PillarDrums.Length ? i : PillarDrums.Length - 2 + (i - PillarDrums.Length) % 2];
                    float h = d.x * 0.5f, w = d.y, ch = Mathf.Min(h, 0.1f);
                    Vector2[] drum = { new(w, h - ch), new(w - ch, h), new(-w + ch, h), new(-w, h - ch), new(-w, -h + ch), new(-w + ch, -h), new(w - ch, -h), new(w, -h + ch) };
                    HP("PillarDrum", ProcMesh.FacetSlab(drum, c + new Vector3(0f, dir * (y + h) * R, 0f), R, Vector2.zero, 0.62f, R * DrumLift * (d.x > 0.2f ? 1f : 0.7f), R * DrumDepth), stone);
                    y += d.x + DrumGap;
                }
            }
            // the grooves: carved down the column's front from the rings, light inside; uv.x is the way out from the
            // crystal, so each beat pours down and up them
            float zg = -R * (DrumLift + 0.02f);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float far = (dir > 0 ? ceilY - c.y : c.y - floorY) / R;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2[] g = { new(side * GrooveX, dir * RingOut * 0.9f), new(side * GrooveX, dir * far) };
                    HP("PillarGrooveLip", ProcMesh.Ribbon(g, RingOut * R, GrooveLipW, c + new Vector3(0f, 0f, zg + 0.01f), R), lip);
                    HP("PillarGroove", ProcMesh.Ribbon(g, RingOut * R, GrooveW, c + new Vector3(0f, 0f, zg), R),
                        Pulse(HeartFlat(LightRed), WaveVein, SeamWaveWidth, true)); // red at rest: the beat's white band runs clearly down and up them
                }
            }

            // light behind the rings: the octagon grown in two steps, then the joints' light (red between the outer blocks,
            // amber between the inner ones and in the gap between the rings), white-hot round the crystal
            string[] glow = { LightRed, LightDeep };
            for (int i = glow.Length - 1; i >= 0; i--)
                HP("PillarRingGlow", ProcMesh.FlatPoly(ProcMesh.Dilate(Octagon(RingOut, 22.5f), RingGlowSteps[i]), c + new Vector3(0f, 0f, R * (0.5f + i * 0.03f)), R),
                    Pulse(HeartFlat(glow[i]), FlushWave, FlushWidth, true));
            HP("PillarJointLight", ProcMesh.FlatPoly(Octagon(RingOut - 0.02f, 22.5f), c + new Vector3(0f, 0f, R * 0.3f), R), Pulse(HeartFlat(LightRed), FlushWave, FlushWidth, true));
            HP("PillarJointLight", ProcMesh.FlatPoly(Octagon(RingIn + 0.01f, 22.5f), c + new Vector3(0f, 0f, R * 0.25f), R), Pulse(HeartFlat(LightAmber), SeamWave, SeamWaveWidth, true));
            HP("PillarCoreLight", ProcMesh.FlatPoly(Octagon(SocketIn + 0.02f, 0f), c + new Vector3(0f, 0f, R * 0.05f), R), Pulse(HeartFlat(LightHot), SeamWave, SeamWaveWidth, true));
            // the rings: eight solid carved blocks each
            BlockRing(RingIn, RingOut, 22.5f, c + new Vector3(0f, 0f, -R * 0.02f), R, R * 0.16f, R * 0.3f, stone);
            BlockRing(SocketIn, SocketOut, 0f, c + new Vector3(0f, 0f, -R * 0.12f), R, R * 0.2f, R * 0.3f, stone);
            // the crystal: large, faceted, the brightest thing in the room
            var core = HeartRamp(CoreRamp, HeartKey, false);
            core.SetFloat("_BandMid", CoreBands.x); core.SetFloat("_BandLight", CoreBands.y); core.SetFloat("_BandHigh", CoreBands.z);
            HP("PillarCore", ProcMesh.FacetSlab(CoreGem, c + new Vector3(0f, 0f, -R * 0.1f), R, new Vector2(0f, 0.08f), 0.55f, R * 0.2f, R * 0.2f),
                Pulse(core, FlushWave, FlushWidth, true));

            // veins: where the grooves meet the vault and the floor the light runs on out along the rock, four trunks
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float y = dir > 0 ? GrooveTurnUp : -GrooveTurnDown;
                var legs = new[] { new Leg(1.2f, dir * 45f), new Leg(3.6f, dir * 8f), new Leg(4.2f, dir * 18f), new Leg(3.6f, dir * 4f) };
                var legsM = new Leg[legs.Length]; for (int i = 0; i < legs.Length; i++) legsM[i] = legs[i].Mirror;
                GrowVein(c + new Vector3(GrooveX * R, y, zg), legs, 0, -dir);
                GrowVein(c + new Vector3(-GrooveX * R, y, zg), legsM, 0, dir);
            }
        }

        /// <summary>A ring of eight solid carved blocks (radii in units), a joint between each where the light behind shows.</summary>
        void BlockRing(float rIn, float rOut, float rot, Vector3 at, float R, float lift, float depth, Material m)
        {
            for (int i = 0; i < 8; i++)
            {
                float a0 = (i * 45f + rot) * Mathf.Deg2Rad, a1 = ((i + 1) * 45f + rot) * Mathf.Deg2Rad;
                Vector2 o0 = new(Mathf.Cos(a0), Mathf.Sin(a0)), o1 = new(Mathf.Cos(a1), Mathf.Sin(a1));
                var t = (o1 - o0).normalized * (RingJoint * 0.5f);
                Vector2[] blk = { o0 * rIn + t, o1 * rIn - t, o1 * rOut - t, o0 * rOut + t };
                var cen = (blk[0] + blk[1] + blk[2] + blk[3]) * 0.25f;
                HP("PillarRingBlock", ProcMesh.FacetSlab(blk, at, R, cen, 0.45f, lift, depth, rOut * R), m);
            }
        }

        static Vector2[] Octagon(float r, float rot)
        {
            var o = new Vector2[8];
            for (int i = 0; i < 8; i++) { float a = (i * 45f + rot) * Mathf.Deg2Rad; o[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return o;
        }

        /// <summary>One straight leg of a vein: length (m) and heading (degrees, 0 = right, 90 = up).</summary>
        readonly struct Leg
        {
            public readonly float len, ang;
            public Leg(float len, float ang) { this.len = len; this.ang = ang; }
            public Leg Mirror => new Leg(len, 180f - ang);
        }

        /// <summary>
        /// A vein of the heart: a glowing crack in the rock (dark lips, light inside) along authored legs, each leg
        /// jogging twice (cracks are never straight). A trunk puts two branches, at its first and third joints, one to
        /// each side (<paramref name="hand"/> picks the first).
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
            float r0 = glowR > 0f ? glowR : VeinGlowR[Mathf.Min(level, 1)];
            float lr0 = r0 * lipK, r1 = r0 * VeinTaper;
            HP("VeinLip", ProcMesh.Vein(path, lr0, lr0 * VeinTaper), veinLip);
            var front = new List<Vector3>(path);
            for (int j = 0; j < front.Count; j++) front[j] += new Vector3(0f, 0f, -(lr0 - r0 * 0.6f));
            HP("VeinGlow", ProcMesh.Vein(front, r0, r1), veinGlow);
            if (level >= 1) return; // trunk and branches only: no twigs
            int side = hand;
            for (int j = 0; j < joints.Count; j += 2)
            {
                float left = total; for (int k = 0; k <= j; k++) left -= legs[k].len;
                float ang = joints[j].ang + side * BranchTurn, bl = Mathf.Max(2f, left * BranchShare);
                GrowVein(path[joints[j].at], new[] { new Leg(bl * 0.5f, ang), new Leg(bl * 0.5f, ang + side * 12f) }, 1, side, kink, zForward * 0.4f);
                side = -side;
            }
        }

        /// <summary>
        /// back.veins in a room with no heart (N1, audit row 11): the heart's language carried out to the antechamber.
        /// A few thick grooves (the heart's vein: dark lip, red light inside, trunk and two branches) converge on the door
        /// of N2, the way to the heart: they leave from beside it, thickest there, and fan out across the room thinning
        /// as they go. Every beat runs out along them from that door (NucleoToon _BeatWave from <see cref="heartAt"/>).
        /// Authored legs, no random walk: each trunk keeps its heading and only jogs like a crack.
        /// </summary>
        void PutVeins(BiomeSlot vs)
        {
            bool right = vs.xTo > 0.5f;
            float sx = right ? Grid.W * vs.xTo - VeinSourceIn : Grid.W * vs.xFrom + VeinSourceIn;
            heartAt = new Vector3(sx, Grid.H * VeinSourceY, VeinSourceZ); heartR = 0f;
            heartHolder = new GameObject("Veins").transform;
            heartHolder.SetParent(transform, false);
            veinGlow = Pulse(HeartRamp(VeinLight, HeartKey, false), WaveVein, VeinWaveWidth, false);
            veinLip = HeartRamp(HeartCage, StoneKey);
            int n = Mathf.Clamp(Mathf.RoundToInt(vs.density * VeinsPerDensity), 1, VeinFan.Length);
            float back = right ? 180f : 0f, mirror = right ? -1f : 1f;
            for (int i = 0; i < n; i++)
            {
                // the fan's slots taken from the middle out, so a low density keeps the level ones
                float fan = VeinFan[i] * mirror;
                float len = Size(vs, H01(i, 6, 151)) * VeinReach;
                var legs = new Leg[VeinLegShare.Length];
                for (int k = 0; k < legs.Length; k++)
                    legs[k] = new Leg(len * VeinLegShare[k], back + fan * VeinLegBend[k] + (H01(i, 10 + k, 151) - 0.5f) * VeinLegJitter);
                var from = heartAt + new Vector3(0f, VeinFan[i] * VeinRootSpread, 0f);
                GrowVein(from, legs, 0, i % 2 == 0 ? 1 : -1, VeinKink, VeinComeForward, VeinTrunkR);
            }
        }

        /// <summary>air.underglow: the light of the heart rising from below the floor, wide low ragged bands of emitter light
        /// (mode 13, "underglow" in the beat, or "embers") lying along the back floor at a few depths. The slot's density scales how many, minH their strength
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
                // a low ragged band of light hugging the hill from below (emitter light, pulsos-propios), never the old
                // round stepped glow: the heart's reds swell with the giant's beat ("underglow"), the Pozo's embers smoulder
                // ("embers")
                string kind = !string.IsNullOrEmpty(ug.material) ? "embers" : "underglow";
                var def = EmitterLight.Def(kind);
                var at = new Vector3(x, y - UnderglowH * 0.25f, z);
                var mesh = EmitterLight.Pool(UnderglowW * 0.5f * (0.8f + 0.4f * H01(i, 4, 152)), UnderglowH * 0.5f, def, EmitterLight.Rhythm(at, def), 152 + i);
                Put("Underglow", mesh, EmitterMat(kind, col, k), at, false);
            }
        }
    }
}
