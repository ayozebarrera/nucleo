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
                new RoomDef { id = "T1", grid = new[] { "#" } },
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
            var s = new GameState { fragments = Completion.Fragments };
            s.Visit("T1"); s.Visit("T2"); s.SetFlag("T2:boss");
            foreach (var a in Completion.Abilities) s.Give(a);
            s.ownedVetas.Add("a"); s.ownedVetas.Add("b");
            Assert.That(Completion.Percent(s, new[] { Zone() }, 2), Is.EqualTo(100));
        }

        [Test]
        public void Percent_OneRoomOfTwentyItems_IsFive()
        {
            // items: 2 rooms + 1 boss + 8 abilities + 7 fragments + 2 vetas = 20
            var s = new GameState();
            s.Visit("T1");
            Assert.That(Completion.Percent(s, new[] { Zone() }, 2), Is.EqualTo(5));
        }

        [Test]
        public void Time_FormatsHoursAndMinutes()
        {
            Assert.That(Completion.Time(3725f), Is.EqualTo("1:02"));
        }
    }
}
