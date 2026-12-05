using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The heart of the giant (arte-final, 2026-12-05; design/arte/luz-zonas.md "El corazón del gigante"). N3, the last
    /// room, read as a generic dark cave: now a huge core hangs in the far band, a mass of red-amber crystal bursting out
    /// of a cracked stone shell, held by stone arteries from the vault and the floor, with a stepped glow behind it.
    /// Veins of light run from it over the rock of the room (back.veins), light rises from below (air.underglow) and
    /// embers drift up. Everything glowing is emissive or a NucleoLight mode-7 halo, so all of it beats with the Núcleo's
    /// heartbeat (_NucleoBeat, WorldMotion). N1 uses the veins alone, coming from the door of N2. Every piece is behind
    /// an optional slot (outside the layer contract): rooms that do not ask for it keep their look.
    /// </summary>
    public sealed partial class RoomView
    {
        /// <summary>far.heart: depth of the heart's centre (m behind the play plane), its height as a share of the room's,
        /// and its size against the slot's minH (the radius): shell plates, crystals round the core and their length.</summary>
        const float HeartZ = 12f, HeartYShare = 0.5f;
        const int HeartPlates = 5, HeartSpikes = 15;
        const float HeartPlateK = 0.8f, HeartSpikeLen0 = 0.8f, HeartSpikeLen1 = 1.5f, HeartCoreK = 0.7f;
        /// <summary>far.heart: the stepped glow behind it (size against the radius, strength) and its two colours.</summary>
        const float HeartGlowIn = 3.2f, HeartGlowOut = 6.4f, HeartGlowInK = 0.95f, HeartGlowOutK = 0.45f;
        const string HeartGlowHot = "ff7a30", HeartGlowWarm = "ff4a1c";
        /// <summary>far.heart: stone plates of the cradle in front of its lower rim, their distance from the centre and size
        /// against the radius;
        /// the hot centre's glow (size against the radius, strength, colour).</summary>
        const int HeartCradle = 3;
        const float HeartCradleAt = 1.0f, HeartCradleK = 0.72f, HeartHotK = 1.0f, HeartHotI = 0.38f;
        const string HeartHotColor = "ffd08a";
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

        Vector3 heartAt; float heartR; bool hasHeart;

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
            if (hs.density > 0f) PutHeart(hs);
            var vs = Slot("back.veins");
            if (vs.density > 0f) PutVeins(vs);
            var ug = Slot("air.underglow");
            if (ug.density > 0f) PutUnderglow(ug);
        }

        /// <summary>far.heart: the core (a glowing crystal mass in the slot's leaves material), crystals bursting out
        /// round it, a cracked shell of stone plates (the slot's material) over their roots, arteries holding it, and two
        /// stepped glows behind.</summary>
        void PutHeart(BiomeSlot hs)
        {
            var shell = M(hs.material);
            var core = M(string.IsNullOrEmpty(hs.leaves) ? hs.material : hs.leaves);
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
            // glow behind (two stepped discs; the hot one smaller), drawn first, behind everything of the heart
            P("HeartGlowOut", Quad(R * HeartGlowOut, R * HeartGlowOut * 0.92f), StepGlow(HeartGlowOutK, HeartGlowWarm), c + new Vector3(0f, -R * 0.1f, 2.2f));
            P("HeartGlowIn", Quad(R * HeartGlowIn, R * HeartGlowIn), StepGlow(HeartGlowInK, HeartGlowHot), c + new Vector3(0f, 0f, 1.4f));
            // the core: a lumpy glowing body
            var body = P("HeartCore", ProcMesh.SmoothRock(seed * 5 + 1, new Vector3(R * 2f * HeartCoreK, R * 2.2f * HeartCoreK, R * 1.4f * HeartCoreK), 0f, 7), core, c);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            // crystals bursting out all round (a little heavier on top: it grew upward toward the world)
            for (int i = 0; i < HeartSpikes; i++)
            {
                // a fan over the top and the sides (below, the stone cradle holds it): a mass grown upward, not a sun
                float a = Mathf.Lerp(-45f, 225f, (i + 0.4f * H01(i, 1, 150)) / HeartSpikes);
                float len = R * Mathf.Lerp(HeartSpikeLen0, HeartSpikeLen1, H01(i, 2, 150)) * (Mathf.Sin(a * Mathf.Deg2Rad) > 0.3f ? 1.15f : 0.9f);
                var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f);
                var g = P("HeartSpike", ProcMesh.CrystalCluster(seed * 13 + i * 7, len), core, c + dir * R * 0.35f + Vector3.forward * (H01(i, 3, 150) - 0.5f) * R * 0.4f);
                g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, H01(i, 4, 150) * 60f, 0f);
            }
            // the shell: stone plates round the core, leaving cracks where the crystal bursts through
            for (int i = 0; i < HeartPlates; i++)
            {
                // a cradle: from the lower left round under to the lower right and up one side (never a closed ring)
                float a = Mathf.Lerp(-200f, 30f, (i + 0.3f * H01(i, 5, 150)) / HeartPlates) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float s = R * HeartPlateK * (0.8f + 0.4f * H01(i, 6, 150));
                // behind the crystals' roots, so the burst stands in front of its stone (in front they read as holes)
                var g = P("HeartShell", ProcMesh.SmoothRock(seed * 17 + i, new Vector3(s * 1.3f, s * 0.75f, s * 0.8f), 0.2f, 6), shell,
                    c + dir * R * 0.72f + new Vector3(0f, 0f, R * 0.35f));
                g.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
            // the cradle: a few lit stone plates in front of the lower half, the stone the crystal grew out of
            for (int i = 0; i < HeartCradle; i++)
            {
                float a = Mathf.Lerp(-150f, -30f, (i + 0.5f) / HeartCradle + (H01(i, 12, 150) - 0.5f) * 0.12f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float s = R * HeartCradleK * (0.85f + 0.3f * H01(i, 13, 150));
                var g = P("HeartCradle", ProcMesh.SmoothRock(seed * 37 + i, new Vector3(s * 1.4f, s * 0.8f, s * 0.9f), 0.25f, 6), shell,
                    c + dir * R * HeartCradleAt + new Vector3(0f, 0f, -R * 0.3f));
                g.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
            }
            // the hot heart of it: a small bright stepped glow in front of the core
            P("HeartHot", Quad(R * HeartHotK, R * HeartHotK), StepGlow(HeartHotI, HeartHotColor), c + new Vector3(0f, R * 0.05f, -R * 0.9f));
            // arteries: stone tubes from the vault and to the floor, each with a vein of light along it
            var vein = M(Slot("back.veins").material);
            for (int i = 0; i < HeartArteriesUp + HeartArteriesDown; i++)
            {
                bool up = i < HeartArteriesUp;
                float spread = up ? (i - (HeartArteriesUp - 1) * 0.5f) * 0.55f : (i - HeartArteriesUp - 0.5f) * 0.9f;
                var dir = new Vector2(spread, up ? 1f : -1f).normalized;
                float len = up ? Grid.H + 3f - c.y : c.y - BandTop(1, c.x) + 2f;
                var from = c + new Vector3(dir.x, dir.y, 0f) * R * 0.7f;
                var path = ProcMesh.VeinPath(seed * 19 + i, from, dir, len / Mathf.Abs(dir.y), 1.4f, 0.25f, c.z + (up ? 0.5f : -0.4f));
                P("HeartArtery", ProcMesh.Vein(path, R * ArteryR0, R * ArteryR1), shell, Vector3.zero);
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
        /// against <see cref="UnderglowK"/>.</summary>
        void PutUnderglow(BiomeSlot ug)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Grid.W / 10f * UnderglowPer10 * ug.density));
            for (int i = 0; i < n; i++)
            {
                float x = Grid.W * (i + 0.5f) / n + (H01(i, 1, 152) - 0.5f) * 3f;
                // behind the mid band's hill: its lower half hidden by the ground, it rises from below (in front, a
                // whole ellipse read as a pink puddle on the floor)
                float z = Mathf.Lerp(UnderglowZ0, UnderglowZ1, H01(i, 2, 152));
                float y = BandTop(0, x) + UnderglowLift;
                float k = UnderglowK * Mathf.Max(0.1f, ug.minH) * (0.8f + 0.4f * H01(i, 3, 152));
                Put("Underglow", Quad(UnderglowW * (0.8f + 0.4f * H01(i, 4, 152)), UnderglowH), StepGlow(k, i % 2 == 0 ? HeartGlowWarm : HeartGlowHot), new Vector3(x, y, z), false);
            }
        }
    }
}
