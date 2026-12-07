using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="AbilityCatalog"/> (abilities earned as relics, explained by the new-power panel).</summary>
    public sealed class AbilitiesTests
    {
        static AbilityCatalog Shipped() => AbilityCatalog.FromJson(File.ReadAllText("Assets/Nucleo/Data/abilities.json"));

        [Test]
        public void ShippedCatalog_CoversEveryAbilityTheZonesGive()
        {
            var c = Shipped();
            foreach (var k in new[] { "PURIFICAR", "LIANAS", "LEER", "ESQUIVE", "FUERZA", "SETAS", "CARGA", "TREPAR", "LANZAR" })
            {
                var d = c.Find(k);
                Assert.That(d, Is.Not.Null, k);
                Assert.That(d.name, Is.Not.Empty, k);
                Assert.That(d.description, Is.Not.Empty, k);
            }
        }

        [Test]
        public void IsAbility_FragmentsVetasAndMemories_AreNot()
        {
            var c = Shipped();
            Assert.That(c.IsAbility("FRAGMENTO"), Is.False);
            Assert.That(c.IsAbility("VETA:corteza"), Is.False);
            Assert.That(c.IsAbility("MEMORIA_1"), Is.False);
            Assert.That(c.IsAbility(null), Is.False);
        }

        [Test]
        public void Pending_NewGame_ListsOnlyTheAbility()
        {
            var p = Shipped().Pending(new[] { "FUERZA", "VETA:corteza" }, new GameState());
            Assert.That(p, Is.EqualTo(new[] { "FUERZA" }));
        }

        [Test]
        public void Pending_OldSaveThatHoldsTheKey_SpawnsNoRelic()
        {
            var s = new GameState(); s.Give("FUERZA");
            Assert.That(Shipped().Pending(new[] { "FUERZA", "VETA:corteza" }, s), Is.Empty);
        }

        [Test]
        public void Pending_NullGivesOrEmptyCatalog_IsEmpty()
        {
            Assert.That(Shipped().Pending(null, new GameState()), Is.Empty);
            Assert.That(AbilityCatalog.FromJson("").Pending(new[] { "FUERZA" }, new GameState()), Is.Empty);
        }
    }
}
