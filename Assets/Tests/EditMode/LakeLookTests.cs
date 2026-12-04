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
