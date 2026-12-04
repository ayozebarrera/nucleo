using System.IO;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Room art after the recorrido-dia pass (arte-salas-dia, 2026-12-04): the ruined column of the Ruinas and
    /// Hornos has the asked size, is round (not a box) and deterministic; those biomes no longer use the kit's square
    /// pillar for their colonnades; and the rooms' own lights (luz-salas.json) are usable and lift their zone.</summary>
    public sealed class RoomArtDayTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);

        [Test]
        public void RuinColumn_HasTheAskedHeight_IsRound_AndIsDeterministic()
        {
            const float h = 12f, r = 1f;
            var m = ProcMesh.RuinColumn(5, h, r);
            Assert.That(m.bounds.max.y, Is.EqualTo(h).Within(r * 1.2f), "broken top near the asked height");
            Assert.That(m.bounds.min.y, Is.LessThan(0f), "plinth sunk a little into the band's hill");
            Assert.That(m.bounds.size.x, Is.InRange(r * 2f, r * 3.6f), "the plinth a little wider than the shaft");
            // round: halfway up, every vertex of the shaft is about one radius from the band's centre (a box's corners
            // would stand at r * 1.41 from it)
            float mid = h * 0.5f;
            var band = System.Array.FindAll(m.vertices, v => Mathf.Abs(v.y - mid) < h * 0.05f);
            Assert.That(band, Is.Not.Empty);
            var c = Vector3.zero;
            foreach (var v in band) c += v;
            c /= band.Length;
            foreach (var v in band)
                Assert.That(new Vector2(v.x - c.x, v.z - c.z).magnitude, Is.LessThan(r * 1.2f), $"no square corner: {v}");
            Assert.That(ProcMesh.RuinColumn(5, h, r).vertices, Is.EqualTo(m.vertices), "same seed, same column");
        }

        [TestCase("ruinas")]
        [TestCase("hornos")]
        public void StoneBiomes_ColonnadesAreRuinedColumns_NotTheSquarePillar(string biome)
        {
            var b = JsonUtility.FromJson<BiomeDef>(File.ReadAllText(DataPath($"Biomes/{biome}.json")));
            foreach (var slot in new[] { "far.trees", "mid.trees" })
                foreach (var model in b.Slot(slot).models)
                    Assert.That(model, Is.Not.EqualTo("pillar-stone"), $"{biome} {slot}");
        }

        [Test]
        public void RoomLights_AreUsable_AndBrighterThanTheirZone()
        {
            var file = JsonUtility.FromJson<RoomLightsFile>(File.ReadAllText(DataPath("Resources/luz-salas.json")));
            Assert.That(file.rooms, Is.Not.Empty);
            foreach (var r in file.rooms)
            {
                Assert.That(r.light, Is.Not.Null, r.room);
                Assert.That(r.light.Valid, Is.True, $"{r.room}: a radius on both axes");
                Assert.That(r.light.at, Has.Length.EqualTo(3), $"{r.room}: centre x, y, z");
                Assert.That(r.light.exposure, Is.InRange(0.6f, 1.4f), $"{r.room}: lifts a dark zone, never blows it out");
                Assert.That(r.light.steps, Is.GreaterThanOrEqualTo(2f), $"{r.room}: rings, not a gradient");
            }
            Assert.That(file.Find("M5")?.follow, Is.True, "M5's light goes with the golem down the water lift");
            Assert.That(file.Find("R9"), Is.Not.Null, "the Sentinel's hall is lit for the fight");
        }
    }
}
