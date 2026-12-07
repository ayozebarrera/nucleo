using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="Completion"/> (the % on each save slot).</summary>
    public sealed class CompletionTests
    {
        static ZoneDef Zone() => new ZoneDef
        {
            zone = "T", name = "Test",
            rooms = new[]
            {
                new RoomDef { id = "T1", grid = new[] { "#" }, gives = new[] { Inventory.ShardKey } },
                new RoomDef { id = "T2", grid = new[] { "#" }, boss = true },
            },
        };

        [Test]
        public void Percent_NewGame_IsZero()
        {
            Assert.That(Completion.Percent(new GameState(), new[] { Zone() }, 2), Is.EqualTo(0));
        }

        [Test]
        public void Percent_EverythingDone_IsHundred()
        {
            var s = new GameState { fragments = Completion.Fragments(new[] { Zone() }) };
            s.Visit("T1"); s.Visit("T2"); s.SetFlag("T2:boss");
            foreach (var a in Completion.Abilities) s.Give(a);
            s.ownedVetas.Add("a"); s.ownedVetas.Add("b");
            Assert.That(Completion.Percent(s, new[] { Zone() }, 2), Is.EqualTo(100));
        }

        [Test]
        public void Percent_OneRoomOfSeventeenItems_IsFive()
        {
            // items: 2 rooms + 1 boss + 11 abilities (ESQUIVE, roadmap 0ab) + 1 esquirla + 2 vetas = 17; 1/17 = 5.9 %
            var s = new GameState();
            s.Visit("T1");
            Assert.That(Completion.Percent(s, new[] { Zone() }, 2), Is.EqualTo(5));
        }

        [Test]
        public void Fragments_CountsTheWorldsEsquirlas_NotAConstant()
        {
            Assert.That(Completion.Fragments(new[] { Zone() }), Is.EqualTo(1));
            Assert.That(Completion.Fragments(null), Is.EqualTo(0));
        }

        [Test]
        public void Abilities_CoverEveryCatalogAbility()
        {
            var catalog = AbilityCatalog.FromJson(System.IO.File.ReadAllText("Assets/Nucleo/Data/abilities.json"));
            foreach (var a in catalog.abilities) CollectionAssert.Contains(Completion.Abilities, a.key, a.key + " is missing from Completion.Abilities");
        }

        [Test]
        public void Time_FormatsHoursAndMinutes()
        {
            Assert.That(Completion.Time(3725f), Is.EqualTo("1:02"));
        }
    }
}
