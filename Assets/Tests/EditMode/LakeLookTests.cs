using System.IO;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The Lagos' own look (arte-lagos, 2026-12-04): the procedural spire and arch of the lake cavern have the
    /// size they are asked for and are deterministic, the arch leaves its opening empty, the lagos biome fills every slot
    /// of the layer contract with materials it defines, dresses its water with pads, and agua.json keeps the water's
    /// look values in a readable range.</summary>
    public sealed class LakeLookTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);

        [Test]
        public void Spire_HasTheAskedHeight_TapersAndIsDeterministic()
        {
            const float h = 10f, r = 1.5f;
            var m = ProcMesh.Spire(7, h, r);
            Assert.That(m.bounds.max.y, Is.EqualTo(h).Within(0.5f), "tip at the asked height");
            Assert.That(m.bounds.min.y, Is.LessThan(0f), "foot sunk a little into the band's hill");
            Assert.That(m.bounds.extents.x, Is.LessThan(r * 2.2f), "no wider than its foot (plus lean and noise)");
            Assert.That(ProcMesh.Spire(7, h, r).vertices, Is.EqualTo(m.vertices), "same seed, same spire");
        }

        [Test]
        public void Arch_HasTheAskedHeight_AndAnOpeningUnderIt()
        {
            const float h = 8f;
            var m = ProcMesh.Arch(3, h);
            Assert.That(m.bounds.max.y, Is.EqualTo(h).Within(h * 0.12f), "top at the asked height");
            Assert.That(m.bounds.size.x, Is.InRange(h * 0.5f, h * 1.2f), "about as wide as it is tall");
            foreach (var v in m.vertices)
                Assert.That(Mathf.Abs(v.x) > h * 0.1f || v.y > h * 0.5f, Is.True, $"nothing in the opening: {v}");
        }

        [Test]
        public void LagosBiome_FillsTheContract_WithItsOwnMaterials_AndPadsOnTheWater()
        {
            var b = JsonUtility.FromJson<BiomeDef>(File.ReadAllText(DataPath("Biomes/lagos.json")));
            Assert.That(b.MissingSlots(), Is.Empty, "every slot of the layer contract");
            foreach (var s in b.slots)
                if (!string.IsNullOrEmpty(s.material))
                    Assert.That(System.Array.Exists(b.materials, m => m.name == s.material), Is.True, $"{s.slot}: material '{s.material}' is defined");
            var pads = b.Find("water.lilies");
            Assert.That(pads, Is.Not.Null, "the deep water carries pads");
            Assert.That(pads.density, Is.GreaterThan(0f));
            foreach (var model in b.Slot("far.trees").models)
                Assert.That(model, Does.StartWith("proc:"), "the far band is the cavern's spires, not the ruins' colonnade");
        }

        [Test]
        public void CrystalCluster_HasTheAskedHeight_IsOnePiece_AndIsDeterministic()
        {
            const float h = 3f;
            var m = ProcMesh.CrystalCluster(11, h);
            Assert.That(m.bounds.max.y, Is.EqualTo(h).Within(h * 0.1f), "the big crystal sets the height");
            Assert.That(m.bounds.min.y, Is.LessThan(0f), "the foot is buried in the ceiling");
            Assert.That(m.bounds.size.x, Is.InRange(h * 0.3f, h * 1.5f), "a cluster, not a lone spike nor a fan wider than tall");
            Assert.That(m.bounds.size.z, Is.LessThan(m.bounds.size.x), "shallow in z: it keeps its silhouette from the side");
            Assert.That(m.triangles.Length / 3, Is.GreaterThanOrEqualTo(18 * 5), "the big crystal and at least four around it");
            Assert.That(ProcMesh.CrystalCluster(11, h).vertices, Is.EqualTo(m.vertices), "same seed, same cluster");
            Assert.That(ProcMesh.CrystalCluster(12, h).vertices, Is.Not.EqualTo(m.vertices), "another seed, another cluster");
            foreach (var nn in m.normals) Assert.That(nn.sqrMagnitude, Is.EqualTo(1f).Within(0.01f), "flat facets, no degenerate triangle");
        }

        [Test]
        public void LagosBiome_HasACrystalVault_ThatGlows_AndPaleShafts()
        {
            // lagos-dia (2026-12-04, the developer's idea): underground by day under a vault of crystals
            var b = JsonUtility.FromJson<BiomeDef>(File.ReadAllText(DataPath("Biomes/lagos.json")));
            var cc = b.Find("ceil.crystals");
            Assert.That(cc, Is.Not.Null, "crystal clusters hang from the rooms' roof");
            Assert.That(cc.density, Is.GreaterThan(0f));
            Assert.That(cc.minH, Is.LessThanOrEqualTo(cc.maxH));
            foreach (var slot in new[] { "far.trees", "mid.trees" })
            {
                var s = b.Slot(slot);
                Assert.That(s.models, Has.Some.EqualTo("proc:crystal"), $"{slot}: crystal clusters in the vault");
                Assert.That(System.Array.Exists(b.materials, m => m.name == s.leaves), Is.True, $"{slot}: the crystals' material '{s.leaves}' is defined");
            }
            foreach (var name in new[] { cc.material, b.Slot("far.trees").leaves, b.Slot("mid.trees").leaves })
            {
                var m = System.Array.Find(b.materials, x => x.name == name);
                Assert.That(m.emission, Is.Not.Empty, $"{name}: the crystals have their own light");
                Assert.That(m.emissionK, Is.InRange(0.05f, 0.6f), $"{name}: glow, not a white blot");
            }
            Assert.That(ColorUtility.TryParseHtmlString("#" + b.rays, out _), Is.True, "the shafts take the crystals' colour");
            Assert.That(b.raysIntensity, Is.InRange(0.02f, 0.2f), "faint shafts: the golem stays in front of them");
            Assert.That(b.waterLook.Validate(), Is.Empty, "the lakes' water look stays valid");
        }

        [Test]
        public void AguaLook_IsReadable()
        {
            var a = AguaConfig.FromJson(File.ReadAllText(DataPath("agua.json")));
            Assert.That(a.bodyGlow, Is.InRange(0.2f, 0.5f), "the volume reads as water without washing out what is in it");
            Assert.That(a.surfaceGlow, Is.GreaterThan(a.bodyGlow), "the surface line is the brightest part");
            Assert.That(a.shallowGlow, Is.InRange(0f, a.bodyGlow));
            Assert.That(a.glintGlow, Is.GreaterThan(0f), "glints drift on the surface");
            Assert.That(a.glintShare, Is.InRange(0f, 1f));
        }
    }
}
