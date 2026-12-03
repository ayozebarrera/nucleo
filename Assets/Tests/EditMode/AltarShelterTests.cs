using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The altar is a refuge (docs/enemigos.md, "Refugio del altar"): the golem is sheltered within the
    /// catalogue's radius of any altar of the room, and no enemy starts an attack on a sheltered golem.</summary>
    public sealed class AltarShelterTests
    {
        const float Radius = 3.5f, Step = 0.01f;
        static readonly Vector2 Altar = new(27f, 11f), FarAltar = new(60f, 4f);

        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));

        [Test]
        public void ShippedConfig_ShelterRadius_IsPositive()
        {
            Assert.That(Data("enemigos.json"), Does.Contain("\"altarShelterRadius\""), "the radius lives in the data file");
            Assert.That(EnemyCatalog.FromJson(Data("enemigos.json")).altarShelterRadius, Is.GreaterThan(0f));
        }

        [Test]
        public void Sheltered_InsideRadius_IsTrue()
        {
            Assert.That(AltarShelter.Sheltered(Altar + Vector2.right * (Radius - Step), new[] { Altar }, Radius), Is.True);
            Assert.That(AltarShelter.Sheltered(Altar, new[] { Altar }, Radius), Is.True);
        }

        [Test]
        public void Sheltered_ExactlyOnTheEdge_IsTrue()
        {
            Assert.That(AltarShelter.Sheltered(Altar + Vector2.left * Radius, new[] { Altar }, Radius), Is.True);
            Assert.That(AltarShelter.Sheltered(Altar + Vector2.up * Radius, new[] { Altar }, Radius), Is.True);
        }

        [Test]
        public void Sheltered_OutsideRadius_IsFalse()
        {
            Assert.That(AltarShelter.Sheltered(Altar + Vector2.right * (Radius + Step), new[] { Altar }, Radius), Is.False);
            // the distance is the straight line, not each axis on its own
            Assert.That(AltarShelter.Sheltered(Altar + new Vector2(Radius - Step, Radius - Step), new[] { Altar }, Radius), Is.False);
        }

        [Test]
        public void Sheltered_NoAltarsInTheRoom_IsFalse()
        {
            Assert.That(AltarShelter.Sheltered(Altar, new Vector2[0], Radius), Is.False);
            Assert.That(AltarShelter.Sheltered(Altar, null, Radius), Is.False);
        }

        [Test]
        public void Sheltered_SeveralAltars_AnyOneShelters()
        {
            var altars = new[] { Altar, FarAltar };
            Assert.That(AltarShelter.Sheltered(Altar + Vector2.right, altars, Radius), Is.True);
            Assert.That(AltarShelter.Sheltered(FarAltar + Vector2.left, altars, Radius), Is.True);
            Assert.That(AltarShelter.Sheltered((Altar + FarAltar) * 0.5f, altars, Radius), Is.False);
        }

        [Test]
        public void Sheltered_RadiusZeroOrLess_ShelterIsOff()
        {
            Assert.That(AltarShelter.Sheltered(Altar, new[] { Altar }, 0f), Is.False);
            Assert.That(AltarShelter.Sheltered(Altar, new[] { Altar }, -Radius), Is.False);
        }
    }
}
