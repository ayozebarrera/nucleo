using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Being under the water, felt (bajo-agua, 2026-12-05): the caustics fade with depth in flat steps, bubbles
    /// and silt follow their emission rules (none out of the water), the golem lets bubbles go at uneven times, his
    /// wobble stays within a few whole pixels, the jellies stay under the surface (enemy and drifters), the swimmers'
    /// cells are water, and the look's colours are the biome's palette.</summary>
    public sealed class BajoAguaTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);
        static BiomeDef Biome(string id) => JsonUtility.FromJson<BiomeDef>(File.ReadAllText(DataPath($"Biomes/{id}.json")));
        static ZoneDef Zone(string id) => JsonUtility.FromJson<ZoneDef>(File.ReadAllText(DataPath($"Zones/{id}.json")));

        static UnderwaterLook Look() => new()
        {
            on = true, bubbleColors = new[] { "6f8ea8", "c0fff0" }, siltColors = new[] { "1d2c3a" },
            stepBubblesMin = 1, stepBubblesMax = 2, stepShare = 0.5f, landBubblesPerSpeed = 0.7f, landBubblesMax = 9,
            hitBubbles = 4, hurtBubbles = 6, dustBubbles = 5, siltLandSpeed = 2.5f, siltPerSpeed = 1.2f, siltBase = 5, siltMax = 16,
            siltStepShare = 0.3f, siltStepClumps = 2, siltDust = 6, idleEveryMin = 2f, idleEveryMax = 5f, idleBubblesMin = 1, idleBubblesMax = 3,
        };

        // ---- the caustics' depth fade

        [Test]
        public void DepthFade_StepsDownInThreeFlatSteps()
        {
            const float fade = 4f;
            Assert.That(UnderwaterRules.DepthFade(0f, fade), Is.EqualTo(1f));
            Assert.That(UnderwaterRules.DepthFade(1f, fade), Is.EqualTo(1f));
            Assert.That(UnderwaterRules.DepthFade(2f, fade), Is.EqualTo(0.6f));
            Assert.That(UnderwaterRules.DepthFade(3.2f, fade), Is.EqualTo(0.3f));
            Assert.That(UnderwaterRules.DepthFade(4f, fade), Is.EqualTo(0f), "faded out at its depth");
            Assert.That(UnderwaterRules.DepthFade(9f, fade), Is.EqualTo(0f));
            Assert.That(UnderwaterRules.DepthFade(-0.5f, fade), Is.EqualTo(0f), "out of the water: no caustics");
        }

        [Test]
        public void DepthFade_NeverRisesWithDepth_AndOnlyTakesTheSteps()
        {
            var steps = new HashSet<float> { 0f, 0.3f, 0.6f, 1f };
            float last = 1f;
            for (float d = 0f; d < 6f; d += 0.05f)
            {
                float f = UnderwaterRules.DepthFade(d, 4.5f);
                Assert.That(steps.Contains(f), $"depth {d}: {f} is not one of the flat steps");
                Assert.That(f, Is.LessThanOrEqualTo(last), $"depth {d}");
                last = f;
            }
        }

        // ---- bubbles and silt

        [Test]
        public void Bubbles_NoneOutOfTheWater_OrWithTheLookOff()
        {
            var u = Look();
            foreach (WaterKick k in System.Enum.GetValues(typeof(WaterKick)))
            {
                Assert.That(UnderwaterRules.Bubbles(u, k, 8f, 0.1f, false), Is.Zero, $"{k} out of the water");
                Assert.That(UnderwaterRules.Silt(u, k, 8f, 0.1f, false), Is.Zero, $"{k} out of the water");
                Assert.That(UnderwaterRules.Bubbles(new UnderwaterLook(), k, 8f, 0.1f, true), Is.Zero, $"{k}: look off");
                Assert.That(UnderwaterRules.Bubbles(null, k, 8f, 0.1f, true), Is.Zero);
            }
        }

        [Test]
        public void Bubbles_StepsReleaseAFewOnlySometimes()
        {
            var u = Look();
            Assert.That(UnderwaterRules.Bubbles(u, WaterKick.Step, 1f, 0.7f, true), Is.Zero, "past the share: none");
            for (float roll = 0f; roll < u.stepShare; roll += 0.01f)
                Assert.That(UnderwaterRules.Bubbles(u, WaterKick.Step, 1f, roll, true), Is.InRange(u.stepBubblesMin, u.stepBubblesMax), $"roll {roll}");
            Assert.That(UnderwaterRules.Bubbles(u, WaterKick.Step, 1f, 0.49f, true), Is.EqualTo(u.stepBubblesMax), "the whole range is reached");
        }

        [Test]
        public void Bubbles_LandingGrowsWithSpeed_UpToItsCap_AndHitsUseTheirCounts()
        {
            var u = Look();
            int soft = UnderwaterRules.Bubbles(u, WaterKick.Land, 3f, 0f, true), hard = UnderwaterRules.Bubbles(u, WaterKick.Land, 9f, 0f, true);
            Assert.That(soft, Is.GreaterThanOrEqualTo(1));
            Assert.That(hard, Is.GreaterThan(soft));
            Assert.That(UnderwaterRules.Bubbles(u, WaterKick.Land, 100f, 0f, true), Is.EqualTo(u.landBubblesMax));
            Assert.That(UnderwaterRules.Bubbles(u, WaterKick.Hit, 1f, 0f, true), Is.EqualTo(u.hitBubbles));
            Assert.That(UnderwaterRules.Bubbles(u, WaterKick.Hurt, 1f, 0f, true), Is.EqualTo(u.hurtBubbles));
        }

        [Test]
        public void Silt_OnlyFromTheFloor_AndCapped()
        {
            var u = Look();
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Hit, 1f, 0f, true), Is.Zero, "a punch in the water stirs no floor");
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Hurt, 1f, 0f, true), Is.Zero);
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Land, 2f, 0f, true), Is.Zero, "a soft landing stirs none");
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Land, 2.5f, 0f, true), Is.EqualTo(u.siltBase));
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Land, 60f, 0f, true), Is.EqualTo(u.siltMax));
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Step, 1f, 0.1f, true), Is.EqualTo(u.siltStepClumps));
            Assert.That(UnderwaterRules.Silt(u, WaterKick.Step, 1f, 0.5f, true), Is.Zero);
        }

        [Test]
        public void BubbleClock_GoesAtUnevenTimes_OnlyUnderWater()
        {
            var u = Look();
            var clock = new BubbleClock();
            for (int i = 0; i < 400; i++) Assert.That(clock.Step(u, false, 0.05f), Is.Zero, "out of the water");
            var gaps = new List<float>();
            float since = 0f;
            for (int i = 0; i < 2400; i++) // 120 s
            {
                since += 0.05f;
                int n = clock.Step(u, true, 0.05f);
                if (n == 0) continue;
                Assert.That(n, Is.InRange(u.idleBubblesMin, u.idleBubblesMax));
                gaps.Add(since); since = 0f;
            }
            Assert.That(gaps.Count, Is.GreaterThan(15));
            foreach (var g in gaps) Assert.That(g, Is.InRange(u.idleEveryMin - 0.06f, u.idleEveryMax + 0.06f));
            float min = float.MaxValue, max = 0f;
            foreach (var g in gaps) { min = Mathf.Min(min, g); max = Mathf.Max(max, g); }
            Assert.That(max - min, Is.GreaterThan(1f), "never one steady beat");
        }

        // ---- the golem's wobble

        [Test]
        public void Wobble_StaysWithinItsPixels_OnWholePixels()
        {
            const float texel = 15f / 360f;
            for (float y = 0f; y < 3f; y += 0.07f)
                for (float t = 0f; t < 4f; t += 0.13f)
                {
                    float o = UnderwaterRules.Wobble(y, t, 1f, 1.4f, 2.2f, texel);
                    Assert.That(Mathf.Abs(o), Is.LessThanOrEqualTo(texel + 1e-5f));
                    float px = o / texel;
                    Assert.That(Mathf.Abs(px - Mathf.Round(px)), Is.LessThan(1e-3f), "snapped to whole pixels");
                }
            Assert.That(UnderwaterRules.Wobble(1f, 1f, 0f, 1.4f, 2.2f, texel), Is.Zero, "strength 0 turns it off");
        }

        [Test]
        public void WobblePixels_StrongerJustAfterTheSurface_ThenSteady_AndNoneOnLand()
        {
            var u = Look(); u.wobblePixels = 1f; u.splashWobblePixels = 2f; u.splashWobbleTime = 0.5f;
            Assert.That(UnderwaterRules.WobblePixels(u, false, 0f), Is.Zero);
            Assert.That(UnderwaterRules.WobblePixels(u, true, 0f), Is.EqualTo(2f));
            Assert.That(UnderwaterRules.WobblePixels(u, true, 0.25f), Is.InRange(1f, 2f));
            Assert.That(UnderwaterRules.WobblePixels(u, true, 3f), Is.EqualTo(1f));
            u.wobblePixels = 0f; u.splashWobblePixels = 0f;
            Assert.That(UnderwaterRules.WobblePixels(u, true, 3f), Is.Zero, "data strength 0 disables it");
        }

        // ---- jellies under the surface

        [Test]
        public void Jelly_BellGrazesTheSurface_AtTheTopOfItsBob()
        {
            var m = new MedusaTuning { bobY = 0.7f, graze = 0.08f };
            const float surface = 7.94f, bell = 0.6f;
            float home = JellyRules.UnderSurface(m, 6.8f, surface, bell);
            float top = home + m.bobY + bell;
            Assert.That(top, Is.LessThanOrEqualTo(surface - m.graze + 1e-4f), "the bell never breaks the surface");
            Assert.That(top, Is.GreaterThan(surface - 0.2f), "it floats just under it");
            Assert.That(JellyRules.UnderSurface(m, 2f, surface, bell), Is.EqualTo(2f), "a deep jelly stays deep");
            for (float t = 0f; t < 6f; t += 0.1f)
                Assert.That(home + JellyRules.Bob(m, t) + bell, Is.LessThanOrEqualTo(surface - m.graze + 1e-4f), $"t {t}");
        }

        [Test]
        public void DriftJellies_TopOfTheirBob_StaysUnderTheSurface()
        {
            float ceiling = UnderwaterRules.DriftJellyCeiling(7.94f, 0.5f, JellyDrift.BobReach, 0.7f);
            Assert.That(ceiling + JellyDrift.BobReach + 0.5f, Is.LessThanOrEqualTo(7.94f - 0.7f + 1e-4f));
        }

        [Test]
        public void AguasJellies_AreInTheWater_NotInTheAirOverIt()
        {
            foreach (var r in Zone("aguas").rooms)
            {
                var g = new RoomGrid(r.grid);
                foreach (var c in g.Cells(ch => ch == 'u'))
                {
                    Assert.That(WaterCells.Filled(g.At, c.x, c.y), Is.EqualTo('~'), $"{r.id} ({c.x},{c.y}): the jelly's cell is water");
                    Assert.That(WaterCells.IsWater(g.At(c.x, c.y + 1)), Is.False, $"{r.id}: in the top water row, just under the surface");
                    StringAssert.DoesNotContain("medusa sobre el agua", r.note, r.id);
                }
            }
        }

        [Test]
        public void Swimmers_InsideWaterAreWater_InTheAirTheyAreNot()
        {
            var g = new RoomGrid(new[] { "#####", "#.u.#", "#~u~#", "#~z~#", "#####" });
            Assert.That(WaterCells.Filled(g.At, 2, 2), Is.EqualTo('~'), "a jelly in the lake");
            Assert.That(WaterCells.Filled(g.At, 2, 1), Is.EqualTo('~'), "a crab on the lake floor");
            Assert.That(WaterCells.Filled(g.At, 2, 3), Is.EqualTo('u'), "a jelly in the air keeps its cell dry");
            Assert.That(WaterCells.Filled(g.At, 1, 3), Is.EqualTo('.'));
        }

        // ---- data

        [Test]
        public void FloodedBiomes_HaveTheLook_InTheirOwnPalette()
        {
            foreach (var id in new[] { "aguas", "lagos" })
            {
                var b = Biome(id);
                var u = b.underwater;
                Assert.That(u.on, id);
                Assert.That(u.Validate(), Is.Empty, id);
                Assert.That(b.waterLook.sheetGlow, Is.GreaterThan(0f), $"{id}: the surface seen from below moves");
                var pal = new HashSet<string>(b.backPalette);
                var used = new List<string>(u.bubbleColors); used.AddRange(u.siltColors); used.AddRange(u.moteColors);
                foreach (var c in used) Assert.That(pal.Contains(c), $"{id}: {c} is not in the biome's palette (the composite would snap it)");
                // the caustics land on the play plane, snapped by the game's full palette
                Assert.That(System.Array.IndexOf(Nucleo.Rendering.NucleoPalette.All(), u.causticColor), Is.GreaterThanOrEqualTo(0), $"{id}: caustic colour {u.causticColor}");
                Assert.That(u.motesMax, Is.LessThanOrEqualTo(80), $"{id}: no heavy particle counts");
                Assert.That(u.bubbleMax, Is.LessThanOrEqualTo(120), id);
            }
            Assert.That(Biome("grieta").underwater.on, Is.False, "dry biomes keep their look");
        }
    }
}
