using System.IO;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Living water (agua-viva, 2026-12-04): every biome with deep water has its own valid water look, the dead
    /// waters move less than the lakes, the water's layers cover the giant's nearest part (its near arm showed dry), the
    /// surface is found over a column, and the giant's wake splashes on breaking the surface and rings while it swims.</summary>
    public sealed class AguaVivaTests
    {
        static readonly string[] WaterBiomes = { "lagos", "aguas", "bosque", "grieta", "ruinas", "sima" };

        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);
        static BiomeDef Biome(string id) => JsonUtility.FromJson<BiomeDef>(File.ReadAllText(DataPath($"Biomes/{id}.json")));

        [Test]
        public void WaterBiomes_HaveAValidLook()
        {
            foreach (var id in WaterBiomes)
            {
                var w = Biome(id).waterLook;
                Assert.That(w, Is.Not.Null, id);
                Assert.That(w.Validate(), Is.Empty, id);
                Assert.That(w.waveAmp, Is.GreaterThan(0f), $"{id}: the surface moves");
                Assert.That(w.rippleGlow, Is.GreaterThan(0f), $"{id}: the giant leaves rings");
            }
            Assert.That(new WaterLook().Validate(), Is.Empty, "the defaults, for a biome without its own look");
        }

        [Test]
        public void DeadWaters_AreStillerAndDarkerThanTheLakes()
        {
            var dead = Biome("aguas").waterLook; var lake = Biome("lagos").waterLook;
            Assert.That(dead.waveAmp, Is.LessThan(lake.waveAmp));
            Assert.That(dead.waveSpeed, Is.LessThan(lake.waveSpeed));
            Assert.That(dead.foamShare, Is.LessThan(lake.foamShare));
            Assert.That(dead.shade, Is.GreaterThan(lake.shade), "what sinks in the dead waters is swallowed by them");
        }

        [Test]
        public void SurfaceOffset_StaysWithinTheAmplitude_AndMoves()
        {
            var w = new WaterLook { waveAmp = 0.06f, waveLength = 3f, waveSpeed = 1.4f };
            bool moved = false;
            for (int i = 0; i < 200; i++)
            {
                float x = i * 0.37f, t = i * 0.11f;
                Assert.That(Mathf.Abs(w.SurfaceOffset(x, t)), Is.LessThanOrEqualTo(w.waveAmp + 1e-5f));
                moved |= Mathf.Abs(w.SurfaceOffset(x, t) - w.SurfaceOffset(x, t + 0.5f)) > 0.01f;
            }
            Assert.That(moved, Is.True, "the line is not still");
            Assert.That(new WaterLook { waveAmp = 0f }.SurfaceOffset(3f, 2f), Is.EqualTo(0f));
        }

        [Test]
        public void Ripple_GrowsThenFades()
        {
            var w = new WaterLook { rippleSpeed = 1.3f, rippleLife = 0.9f };
            Assert.That(w.RippleRadius(0.5f, 1f), Is.GreaterThan(w.RippleRadius(0.1f, 1f)));
            Assert.That(w.RippleRadius(-0.1f, 1f), Is.Null);
            Assert.That(w.RippleRadius(2f, 1f), Is.Null);
            Assert.That(w.RippleRadius(0.75f, 1f), Is.Not.Null, "a strong ring lives longer");
            Assert.That(w.RippleRadius(0.75f, 0f), Is.Null, "a faint one is gone by then");
        }

        [Test]
        public void WaterLayers_CoverTheGiantsNearArm()
        {
            var a = AguaConfig.FromJson(File.ReadAllText(DataPath("agua.json")));
            Assert.That(a.Validate(), Is.Empty);
            // the near shoulder's depth, at the giant's in-game size (2.4 m of a 2.7 m model), plus the arm's own
            // thickness and the widest squash (landing, 1/sqrt(0.6) in z)
            const float giantScale = 2.4f / 2.7f, armRadius = 0.35f, squashWiden = 1.291f;
            float nearest = (-StoneGiant.FrontShoulderZ + armRadius) * giantScale * squashWiden;
            Assert.That(a.CoveredDepth, Is.GreaterThan(nearest), "the arm in front of the water's layers showed dry");
            Assert.That(a.CoveredDepth, Is.LessThan(2.5f), "no further out than the foreground props");
        }

        [Test]
        public void SurfaceRow_FindsTheOpenTop_AndIgnoresWaterUnderRock()
        {
            // rows bottom (0) to top: column 0 has open water rows 0-2; column 1 is water closed by rock at row 3
            string[] rows = { "~~", "~~", "~~", ".#" };
            char At(int x, int y) => y < 0 || y >= rows.Length || x < 0 || x > 1 ? '#' : rows[y][x];
            bool Solid(char c) => c == '#';
            Assert.That(WaterCells.SurfaceRow(At, Solid, 0, 0), Is.EqualTo(2));
            Assert.That(WaterCells.SurfaceRow(At, Solid, 0, 2), Is.EqualTo(2));
            Assert.That(WaterCells.SurfaceRow(At, Solid, 0, 4), Is.EqualTo(2), "just out of the water: looks down for it");
            Assert.That(WaterCells.SurfaceRow(At, Solid, 0, 7, 2), Is.Null, "too high above it");
            Assert.That(WaterCells.SurfaceRow(At, Solid, 1, 1), Is.Null, "a ceiling closes it");
        }

        [Test]
        public void Wake_SplashesOnBreakingTheSurface_AndRingsWhileSwimming()
        {
            var w = new WaterWake();
            Assert.That(w.Step(true, true, Vector2.zero, 0.016f), Is.Null, "arriving in water is no splash");
            w.Reset();
            Assert.That(w.Step(false, false, Vector2.zero, 0.016f), Is.Null);
            var hit = w.Step(true, false, new Vector2(0f, -8f), 0.016f);
            Assert.That(hit.HasValue && hit.Value.splash, Is.True, "falling in splashes");
            Assert.That(hit.Value.strength, Is.EqualTo(1f).Within(1e-4f), "hard");
            int rings = 0;
            for (int i = 0; i < 60; i++) { var h = w.Step(true, true, new Vector2(3f, 0f), 1f / 60f); if (h.HasValue) { Assert.That(h.Value.splash, Is.False); rings++; } }
            Assert.That(rings, Is.InRange(2, 4), "a ring every ~0.3 s while swimming at the surface");
            for (int i = 0; i < 120; i++) Assert.That(w.Step(true, false, new Vector2(3f, 0f), 1f / 60f), Is.Null, "deep under: no rings");
            var outHit = w.Step(false, false, new Vector2(0f, 2f), 0.016f);
            Assert.That(outHit.HasValue && outHit.Value.splash, Is.True, "climbing out splashes too");
            Assert.That(outHit.Value.strength, Is.LessThan(0.5f), "softly");
        }

        [Test]
        public void Wake_HoppingAlongTheSurface_SplashesOnceThenOnlyRings()
        {
            // Arrange: the shipped tuning (agua.json), the golem out of the water
            var a = new AguaConfig { splashMinSpeed = 3f, splashCooldown = 0.7f, splashExit = 0.45f };
            var w = new WaterWake(); w.Configure(a);
            w.Step(false, false, Vector2.zero, 0.016f);
            // Act: five hops in and out every 0.25 s at 5 m/s
            int splashes = 0;
            for (int i = 0; i < 10; i++)
            {
                for (int f = 0; f < 7; f++) w.Step(i % 2 == 1, false, Vector2.zero, 1f / 60f);
                var h = w.Step(i % 2 == 0, false, new Vector2(0f, i % 2 == 0 ? -5f : 5f), 1f / 60f);
                if (h.HasValue && h.Value.splash) splashes++;
            }
            // Assert: one splash per ~0.7 s, not one per crossing; a gentle step in is only a ring
            Assert.That(splashes, Is.InRange(2, 4), "hops splash at most every splashCooldown");
            var calm = new WaterWake(); calm.Configure(a);
            calm.Step(false, false, Vector2.zero, 0.016f);
            var slow = calm.Step(true, false, new Vector2(0f, -1.5f), 0.016f);
            Assert.That(slow.HasValue && !slow.Value.splash, Is.True, "wading in slowly only rings");
        }
    }
}
