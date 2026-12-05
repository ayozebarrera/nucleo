using Nucleo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The crystals' light (CrystalLife, biome json "crystalLife"; design/arte/luz-zonas.md "Cristales que vibran"):
    /// alive only with a block and full motion; still with less motion, no block or an all-zero block.</summary>
    public sealed class CrystalLifeTests
    {
        static CrystalLifeDef Lively() => new() { pulse = 0.2f, shimmerStep = 1.6f, glint = 1f, hum = 0.06f, rayFollow = 0.5f };

        [TearDown]
        public void Still() => CrystalLife.Push(null, false);

        [Test]
        public void Push_WithBlockAndMotion_IsAlive()
        {
            CrystalLife.Push(Lively(), false);
            Assert.That(Shader.GetGlobalVector("_NucleoCrystalLife").w, Is.EqualTo(1f));
            Assert.That(Shader.GetGlobalVector("_NucleoCrystalLife").x, Is.EqualTo(0.2f).Within(1e-5f));
        }

        [Test]
        public void Push_ReducedMotion_IsStill()
        {
            CrystalLife.Push(Lively(), true);
            Assert.That(Shader.GetGlobalVector("_NucleoCrystalLife"), Is.EqualTo(Vector4.zero));
        }

        [Test]
        public void Push_NoBlockOrAllZero_IsStill()
        {
            CrystalLife.Push(new CrystalLifeDef(), false);
            Assert.That(Shader.GetGlobalVector("_NucleoCrystalLife").w, Is.EqualTo(0f));
            CrystalLife.Push(null, false);
            Assert.That(Shader.GetGlobalVector("_NucleoCrystalLife").w, Is.EqualTo(0f));
        }

        [Test]
        public void LagosBiome_HasLivelyButSubtleCrystals()
        {
            var ta = Resources.Load<TextAsset>("Biomes/lagos");
            string json = ta != null ? ta.text : System.IO.File.ReadAllText("Assets/Nucleo/Data/Biomes/lagos.json");
            var d = JsonUtility.FromJson<Nucleo.World.BiomeDef>(json).crystalLife;
            Assert.That(d.Any, Is.True);
            Assert.That(d.pulse, Is.InRange(0.15f, 0.25f), "pulse +-15-25 % (developer's request)");
            // Slow, calm life (developer 2026-12-05: the first version felt too fast).
            Assert.That(d.periodMin, Is.GreaterThanOrEqualTo(5f));
            Assert.That(d.periodMax, Is.LessThanOrEqualTo(12f));
            Assert.That(d.glintEveryMin, Is.GreaterThanOrEqualTo(6f));
            Assert.That(d.glintEveryMax, Is.LessThanOrEqualTo(16f));
            Assert.That(d.humRate, Is.LessThanOrEqualTo(4f), "no fast flicker");
        }
    }
}
