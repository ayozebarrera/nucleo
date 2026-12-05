using System;
using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The corruption's veins (venas-corrupcion, audit row 4; design/arte/luz-zonas.md "Venas de la corrupción"):
    /// grown from origins with a hierarchy, inside the rock and the room, the same every time, gone once purified.</summary>
    public sealed class CorruptVeinsTests
    {
        // A test room: a hall 30 x 14 with a 4 m floor, a 3 m ceiling and a pillar; rock all round outside it.
        const int W = 30, H = 14;
        static bool Solid(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || y < 4 || y >= H - 3 || (x >= 20 && x < 23 && y < 8);

        static readonly Vector2 Crust = new(10.5f, 4f), Boss = new(16.5f, 4f);
        const float Radius = 10f;
        const int Seed = 1234;

        static CorruptVeinConfig Cfg() => new();

        static List<VeinBranch> GrowFrom(params VeinOrigin[] o) =>
            CorruptVeinGrowth.Grow(Solid, W, H, CorruptVeinGrowth.PickOrigins(o, new Vector2(W * 0.5f, 4f), W, H, Cfg()), Radius, Seed, Cfg());

        [Test] public void Grow_SameInput_SameVeins()
        {
            var a = GrowFrom(new VeinOrigin(Crust, 1));
            var b = GrowFrom(new VeinOrigin(Crust, 1));
            Assert.That(a.Count, Is.GreaterThan(0));
            Assert.That(b.Count, Is.EqualTo(a.Count));
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(b[i].points, Is.EqualTo(a[i].points));
                Assert.That(b[i].widths, Is.EqualTo(a[i].widths));
            }
        }

        [Test] public void Grow_EachTrunk_HasTwoBranches_EachBranchOneTwig()
        {
            var v = GrowFrom(new VeinOrigin(Crust, 1));
            int trunks = 0;
            for (int i = 0; i < v.Count; i++)
            {
                if (v[i].level != 0) continue;
                trunks++;
                var branches = v.FindAll(x => x.level == 1 && x.parent == i);
                Assert.That(branches.Count, Is.EqualTo(2), $"trunk {i}");
                foreach (var b in branches)
                    Assert.That(v.FindAll(x => x.level == 2 && x.parent == v.IndexOf(b)).Count, Is.EqualTo(1), "one twig per branch");
            }
            Assert.That(trunks, Is.EqualTo(Cfg().trunksPerOrigin));
        }

        [Test] public void Grow_Widths_TrunkThickerThanBranchThickerThanTwig_AndTaper()
        {
            var v = GrowFrom(new VeinOrigin(Crust, 1));
            foreach (var x in v)
            {
                for (int i = 1; i < x.widths.Count; i++) Assert.That(x.widths[i], Is.LessThanOrEqualTo(x.widths[i - 1]), "thins to its tip");
                if (x.parent < 0) continue;
                var p = v[x.parent];
                Assert.That(p.level, Is.EqualTo(x.level - 1));
                Assert.That(x.widths[0], Is.LessThan(p.widths[0]), "a child is thinner than its parent's root");
                // and thinner than its parent where it leaves it
                int at = p.points.IndexOf(x.points[0]);
                Assert.That(at, Is.GreaterThan(0), "a child leaves from a point of its parent");
                Assert.That(x.widths[0], Is.LessThan(p.widths[at]));
                Assert.That(x.dist[0], Is.EqualTo(p.dist[at]), "the pulse runs on from the parent");
            }
        }

        [Test] public void Grow_EveryPoint_InsideTheRoom_AndUnderTheRockSurface()
        {
            var cfg = Cfg();
            var v = GrowFrom(new VeinOrigin(Crust, 1), new VeinOrigin(Boss, 3));
            Assert.That(v.Count, Is.GreaterThan(0));
            foreach (var x in v)
                foreach (var p in x.points)
                {
                    Assert.That(p.x, Is.InRange(0f, W)); Assert.That(p.y, Is.InRange(0f, H));
                    Assert.That(CorruptVeinGrowth.Depth(Solid, p), Is.GreaterThanOrEqualTo(cfg.minDepth - 1e-4f), $"{p} too near the air");
                }
        }

        [Test] public void Grow_Veins_NeverCrossEachOther()
        {
            var v = GrowFrom(new VeinOrigin(Crust, 1), new VeinOrigin(Boss, 3));
            static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                float D(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
                return D(a, b, c) * D(a, b, d) < 0f && D(c, d, a) * D(c, d, b) < 0f;
            }
            for (int i = 0; i < v.Count; i++)
                for (int j = i + 1; j < v.Count; j++)
                    for (int a = 0; a + 1 < v[i].points.Count; a++)
                        for (int b = 0; b + 1 < v[j].points.Count; b++)
                            Assert.That(Cross(v[i].points[a], v[i].points[a + 1], v[j].points[b], v[j].points[b + 1]), Is.False, $"vein {i} crosses vein {j}");
        }

        [Test] public void Grow_ThinSlab_ShortForkedCrack_NotABar()
        {
            // M3: a one-metre slab over water (air above and below)
            static bool Slab(int x, int y) => x < 0 || x >= W || y == 5;
            var cfg = Cfg();
            var v = CorruptVeinGrowth.Grow(Slab, W, H, new[] { new VeinOrigin(new Vector2(15.5f, 6f), 3) }, Radius, Seed, cfg);
            Assert.That(v.FindAll(x => x.level == 0).Count, Is.GreaterThan(0), "a crack under the boss");
            foreach (var x in v)
            {
                if (x.level == 0) Assert.That(x.Length, Is.LessThanOrEqualTo(cfg.shallowRun + cfg.step * 2f), "short, never a bar along the slab");
                else Assert.That(x.Length, Is.LessThanOrEqualTo(cfg.forkLength + 1e-3f), "forks are short");
            }
            Assert.That(v.FindAll(x => x.level == 1).Count, Is.GreaterThan(0), "and forked");
        }

        [Test] public void Grow_PulseDistance_GrowsOutFromTheOrigin()
        {
            foreach (var x in GrowFrom(new VeinOrigin(Crust, 1)))
                for (int i = 1; i < x.dist.Count; i++) Assert.That(x.dist[i], Is.GreaterThan(x.dist[i - 1]));
        }

        [Test] public void PickOrigins_OnlyInsideTheRoom_FewAndApart_BossFirst()
        {
            var cfg = Cfg();
            var cands = new List<VeinOrigin>
            {
                new(new Vector2(-3f, 5f), 3), new(new Vector2(W + 2f, 5f), 3), // outside the room
                new(Crust, 1), new(Crust + new Vector2(1f, 0f), 1),            // two crusts side by side: one origin
                new(Boss, 3), new(new Vector2(3f, 4f), 0), new(new Vector2(26f, 10f), 1),
            };
            var o = CorruptVeinGrowth.PickOrigins(cands, new Vector2(15f, 7f), W, H, cfg);
            Assert.That(o.Count, Is.LessThanOrEqualTo(cfg.maxOrigins));
            Assert.That(o[0].at, Is.EqualTo(Boss));
            foreach (var a in o)
            {
                Assert.That(a.at.x, Is.InRange(0f, W)); Assert.That(a.at.y, Is.InRange(0f, H));
                foreach (var b in o) if (!a.Equals(b)) Assert.That((a.at - b.at).magnitude, Is.GreaterThanOrEqualTo(cfg.mergeDistance));
            }
        }

        [Test] public void Purified_GrowsNoVeins()
        {
            // what still stands grows veins; once purified (or the boss beaten) nothing does
            Assert.That(CorruptVeinGrowth.GrowsVeins('c', false), Is.True);
            Assert.That(CorruptVeinGrowth.GrowsVeins('N', false), Is.True);
            Assert.That(CorruptVeinGrowth.GrowsVeins('B', false), Is.True);
            foreach (char k in CorruptVeinGrowth.CorruptKinds + "B") Assert.That(CorruptVeinGrowth.GrowsVeins(k, true), Is.False, k.ToString());
            Assert.That(CorruptVeinGrowth.GrowsVeins('S', false), Is.False, "an altar is not corrupt");

            var room = new[] { ('c', Crust, true), ('B', Boss, true) }; // both cleaned
            var cands = new List<VeinOrigin>();
            foreach (var (k, at, cleaned) in room) if (CorruptVeinGrowth.GrowsVeins(k, cleaned)) cands.Add(new VeinOrigin(at, 1));
            Assert.That(GrowFrom(cands.ToArray()), Is.Empty);
        }

        [Test] public void Config_File_ParsesAndUsesExactPaletteSteps()
        {
            var ta = Resources.Load<TextAsset>("venas-corrupcion");
            Assert.That(ta, Is.Not.Null);
            var cfg = JsonUtility.FromJson<CorruptVeinConfig>(ta.text);
            foreach (var hex in new[] { cfg.lip, cfg.body, cfg.warm, cfg.hot, cfg.core })
                Assert.That(Array.IndexOf(NucleoPalette.Corrupt, hex), Is.GreaterThanOrEqualTo(0), hex + " is not a corruption palette step");
            Assert.That(cfg.trunkWidth * cfg.branchWidth, Is.LessThan(cfg.trunkWidth));
            // calm at rest: nothing near white (the zone grading washes the top steps to lavender)
            foreach (var hex in new[] { cfg.lip, cfg.body, cfg.warm, cfg.hot, cfg.core })
                Assert.That(Array.IndexOf(NucleoPalette.Corrupt, hex), Is.LessThan(Array.IndexOf(NucleoPalette.Corrupt, "f29be6")), hex);
            Assert.That(cfg.minDepth, Is.LessThan(cfg.trunkDepth));
            Assert.That(cfg.pulseEveryMin, Is.LessThanOrEqualTo(cfg.pulseEveryMax));
        }

        [Test] public void Pulse_OriginsOfARoom_DoNotBeatTogether()
        {
            var cfg = Cfg();
            var a = CorruptVeinGrowth.Pulse(Seed, 0, cfg); var b = CorruptVeinGrowth.Pulse(Seed, 1, cfg);
            Assert.That(a, Is.Not.EqualTo(b));
            Assert.That(a.y, Is.InRange(cfg.pulseEveryMin, cfg.pulseEveryMax));
            Assert.That(CorruptVeinGrowth.Pulse(Seed, 0, cfg), Is.EqualTo(a), "deterministic");
        }
    }
}
