using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Auditoría 2026-12-05 rows 8, 13 and 14 (plataformas-clon): the platforms' pillars, slabs, ceiling
    /// pendants and background trees vary per placement, deterministically, and none of it touches the play: the rock
    /// colliders of the rooms the audit names are the same boxes as before, and a slab's walkable top never moves.</summary>
    public sealed class PlataformasClonTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);
        static RoomDef Room(string zone, string id) => JsonUtility.FromJson<ZoneDef>(File.ReadAllText(DataPath($"Zones/{zone}.json"))).rooms.First(r => r.id == id);

        /// <summary>The rock colliders (x, y, w, h per box) of each room before the change (2026-12-06, from the zone grids).</summary>
        static readonly Dictionary<string, (string zone, string boxes)> Solids = new()
        {
            ["B2"] = ("bosque", "0,0,52,3;17,3,4,2;0,6,1,6;51,6,1,2;23,7,7,1;44,8,8,6;0,12,7,4;36,14,16,2;0,16,25,10;29,16,23,10"),
            // B10: the two middle stumps went on purpose (roadmap 0ad, flat arena floor)
            ["B10"] = ("bosque", "0,0,60,2;15,2,2,2;42,2,2,2;55,2,5,8;0,5,1,10;6,5,7,1;46,5,7,1;59,13,1,2;0,15,9,3;51,15,9,3;0,18,60,6"),
            ["B7"] = ("bosque", "0,0,2,3;6,0,48,3;0,3,1,14;53,3,1,10;7,8,8,1;19,10,6,1;38,11,7,1;28,13,6,1;46,13,8,1;42,16,4,1;0,17,21,3;53,17,1,1;48,18,6,2;0,20,54,2"),
            ["G2"] = ("grieta", "0,0,12,1;16,0,26,1;0,1,10,3;19,1,23,3;26,4,5,2;0,7,1,6;41,7,1,11;0,13,9,3;12,14,7,2;0,16,37,2"),
            ["G6"] = ("grieta", "0,0,36,3;35,3,1,7;0,6,1,3;0,9,10,4;30,10,6,3;0,13,25,2;29,13,7,2"),
            ["G11"] = ("grieta", "0,0,3,3;7,0,43,3;0,3,1,9;15,3,2,2;8,6,5,1;48,6,2,1;49,7,1,4;14,8,6,1;42,11,8,4;0,12,7,3;0,15,50,2"),
            ["L1"] = ("lagos", "0,0,46,2;0,2,26,6;34,2,12,6;0,8,18,2;0,10,15,2;45,11,1,12;0,12,12,2;27,12,10,1;0,14,9,2;0,16,6,2;0,21,1,2;0,23,46,1"),
            ["S2"] = ("sima", "0,0,60,1;0,1,1,10;13,1,11,1;40,1,16,1;59,1,1,10;48,6,3,1;0,11,11,1;50,11,10,1;0,12,1,5;11,15,3,1;19,15,2,1;44,15,1,1;47,15,3,1;59,15,1,1;9,16,6,1;17,16,4,1;23,16,4,1;35,16,4,1;41,16,4,1;47,16,13,1;0,17,4,1;9,17,51,1"),
        };

        static string Signature(List<RectInt> runs) => string.Join(";", runs.Select(r => $"{r.x},{r.y},{r.width},{r.height}"));

        // ---- the play does not change

        [Test]
        public void PlatformSolids_AreUnchanged_InTheAuditedRooms()
        {
            foreach (var kv in Solids)
            {
                var g = new RoomGrid(Room(kv.Value.zone, kv.Key).grid);
                Assert.That(Signature(RoomView.SolidRuns(g)), Is.EqualTo(kv.Value.boxes), kv.Key + ": the rock colliders moved");
            }
        }

        [Test]
        public void SlabOutline_NeverMovesTheWalkableTop_AndStaysSmall()
        {
            int slabsSeen = 0;
            foreach (var kv in Solids)
            {
                var g = new RoomGrid(Room(kv.Value.zone, kv.Key).grid);
                int seed = kv.Key.GetHashCode() & 0x7fff;
                var outline = RoomView.SlabOutline(g, seed);
                foreach (var s in RoomView.FindSlabs(g))
                {
                    if (s.Wet || s.Bounds.height > 3) continue;
                    slabsSeen++;
                    int top = (int)s.Bounds.yMax;
                    for (int x = (int)s.Bounds.xMin; x <= (int)s.Bounds.xMax; x++)
                        if (outline.TryGetValue(new Vector2Int(x, top), out var o))
                        {
                            Assert.That(o.x, Is.EqualTo(0f), $"{kv.Key} slab top at x {x} moved sideways");
                            Assert.That(o.y, Is.EqualTo(0f), $"{kv.Key} slab top at x {x} moved up or down");
                            Assert.That(o.z, Is.GreaterThanOrEqualTo(0f), "the back rim only goes back (the grass stays on rock)");
                        }
                }
                foreach (var o in outline.Values)
                {
                    Assert.That(Mathf.Abs(o.x), Is.LessThanOrEqualTo(0.6f));
                    Assert.That(o.y, Is.InRange(-0.4f, 0.75f));
                }
            }
            Assert.That(slabsSeen, Is.GreaterThan(5), "the audited rooms have floating slabs to shape");
        }

        [Test]
        public void SlabOutline_IsLopsided_NotMirrored()
        {
            var g = new RoomGrid(Room("bosque", "B7").grid);
            var outline = RoomView.SlabOutline(g, "B7".GetHashCode() & 0x7fff);
            int lopsided = 0, slabs = 0;
            foreach (var s in RoomView.FindSlabs(g))
            {
                if (s.Wet || s.Bounds.height > 3) continue;
                slabs++;
                int y = (int)s.Bounds.yMin, x0 = (int)s.Bounds.xMin, x1 = (int)s.Bounds.xMax;
                if (outline.TryGetValue(new Vector2Int(x0, y), out var l) && outline.TryGetValue(new Vector2Int(x1, y), out var r)
                    && (Mathf.Abs(l.y - r.y) > 0.2f || Mathf.Abs(l.x + r.x) > 0.2f)) lopsided++;
            }
            Assert.That(slabs, Is.GreaterThan(3));
            Assert.That(lopsided, Is.EqualTo(slabs), "every slab's two ends differ");
        }

        // ---- variety: deterministic, never two identical neighbours

        [Test]
        public void Sequence_NeverRepeatsANeighbour_AndUsesEveryKind()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var a = Variety.Sequence(23, 5, seed);
                CollectionAssert.AreEqual(a, Variety.Sequence(23, 5, seed), "deterministic");
                for (int i = 1; i < a.Length; i++) Assert.That(a[i], Is.Not.EqualTo(a[i - 1]), $"seed {seed}: two neighbours share a shape");
                Assert.That(a.Take(5).Distinct().Count(), Is.EqualTo(5), "every shape comes round before one repeats");
            }
        }

        [Test]
        public void Pendants_AreGrouped_WithChangingGaps_AndOneHeroPerScreen()
        {
            foreach (var style in new[] { Variety.PendantStyle.Spikes, Variety.PendantStyle.Tufts })
                for (int seed = 0; seed < 100; seed++)
                {
                    var p = Variety.Pendants(0f, 60f, 1f, style, seed);
                    Assert.That(p.Select(q => q.X), Is.EqualTo(Variety.Pendants(0f, 60f, 1f, style, seed).Select(q => q.X)), "deterministic");
                    Assert.That(p.Count, Is.GreaterThan(4));
                    Assert.That(p.All(q => q.X >= 0f && q.X <= 60f));
                    // gaps between groups: never a comb (two equal steps running) and some bare stretches
                    var leads = p.Where(q => q.Lead).Select(q => q.X).ToList();
                    var gaps = new List<float>();
                    for (int i = 1; i < leads.Count; i++) gaps.Add(leads[i] - leads[i - 1]);
                    Assert.That(gaps.Max() - gaps.Min(), Is.GreaterThan(2f), $"seed {seed}: the groups are evenly spaced");
                    var all = p.Select(q => q.X).ToList();
                    float widest = 0f;
                    for (int i = 1; i < all.Count; i++) widest = Mathf.Max(widest, all[i] - all[i - 1]);
                    Assert.That(widest, Is.GreaterThan(style.GapShort * 0.75f), "bare ceiling between the groups");
                    // sizes vary: a hero, leads and small ones
                    Assert.That(p.Count(q => q.Hero), Is.InRange(1, Mathf.CeilToInt(60f / style.HeroEvery) + 1));
                    Assert.That(p.Max(q => q.Scale) - p.Min(q => q.Scale), Is.GreaterThan(0.4f));
                }
            Assert.That(Variety.Pendants(0f, 30f, 0f, Variety.PendantStyle.Spikes, 3), Is.Empty, "density 0 leaves the ceiling bare");
        }

        [Test]
        public void RoomSeed_IsStable()
        {
            Assert.That(Variety.RoomSeed("B7"), Is.EqualTo(Variety.RoomSeed("B7")));
            Assert.That(Variety.RoomSeed("B7"), Is.Not.EqualTo(Variety.RoomSeed("B2")));
        }

        // ---- shapes

        [Test]
        public void Arch_IsNotAMirrorImage()
        {
            for (int seed = 1; seed < 20; seed++)
            {
                var b = ProcMesh.Arch(seed, 8f).bounds;
                Assert.That(Mathf.Abs(b.min.x + b.max.x), Is.GreaterThan(0.2f), $"seed {seed}: the arch is centred like a mirror");
            }
        }

        [Test]
        public void WildTrees_BuildEveryKind_WithCanopyOffCentre()
        {
            foreach (var kind in ProcMesh.WildKinds)
                for (int seed = 1; seed < 6; seed++)
                {
                    var t = ProcMesh.Tree(seed * 13, 10f, kind);
                    Assert.That(t.Trunk.vertexCount, Is.GreaterThan(0), kind);
                    Assert.That(t.Canopy.vertexCount, Is.GreaterThan(0), kind);
                    if (kind == "sparse") continue; // its leaves are a few loose tufts on bare branches, no crown mass
                    var c = t.Canopy.bounds;
                    // a lollipop's crown is a round stack centred on its trunk; these spread sideways or sit off it
                    Assert.That(c.size.x > c.size.y * 1.1f || Mathf.Abs(c.center.x) > 0.6f, Is.True, $"{kind} seed {seed}: the crown is a round stack on the trunk");
                }
        }
    }
}
