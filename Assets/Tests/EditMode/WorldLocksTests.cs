using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The Bosque Hundido M3 world locks (design/zonas/bosque-hundido-m3.md): the root plug's shared flag, the
    /// CORAZON state, the heart's feeders and per-altar gifts. Mirrors tools/design/salas_lib.py (plug_key).</summary>
    public sealed class WorldLocksTests
    {
        static RoomDef Room(string id, string[] grid, params (string door, string to)[] exits)
        {
            var ex = new ExitDef[exits.Length];
            for (int i = 0; i < exits.Length; i++) ex[i] = new ExitDef { door = exits[i].door, to = exits[i].to, toDoor = "1" };
            return new RoomDef { id = id, grid = grid, exits = ex, gives = new[] { "ROOM" } };
        }

        // The plug's side (G7): the plug sits over the floor door that leads to the room of its source.
        static readonly string[] PlugSide = { "#######", "1.....#", "##tt###", "##55###" };
        // The source's side (B12): a source in the room, the plug's underside under the top door.
        static readonly string[] SourceSide = { "##22###", "##tt###", "#.ff..1", "#######" };

        [Test]
        public void PlugFlag_PlugAlone_IsTheRoomBehindTheNearestDoor()
        {
            Assert.That(WorldLocks.PlugFlag(Room("G7", PlugSide, ("1", "G8"), ("5", "B12"))), Is.EqualTo("TAPON:B12"));
        }

        [Test]
        public void PlugFlag_WithASource_IsThisRoom_SoBothSidesShareIt()
        {
            Assert.That(WorldLocks.PlugFlag(Room("B12", SourceSide, ("1", "B1"), ("2", "G7"))), Is.EqualTo("TAPON:B12"));
        }

        [Test]
        public void PlugFlag_NoPlugNoSource_IsNull()
        {
            Assert.That(WorldLocks.PlugFlag(Room("X", new[] { "###", "1.#", "###" }, ("1", "Y"))), Is.Null);
        }

        [Test]
        public void RootAwake_OnlyWithTheHeartState()
        {
            var s = new GameState();
            Assert.That(WorldLocks.RootAwake(s), Is.False);
            s.Give("PURIFICAR"); s.Give("SETAS");
            Assert.That(WorldLocks.RootAwake(s), Is.False);
            s.Give(WorldLocks.Heart);
            Assert.That(WorldLocks.RootAwake(s), Is.True);
        }

        [Test]
        public void HeartExposed_NeedsEveryFeeder_InAnyOrder()
        {
            var s = new GameState();
            var feeders = new[] { "B6:a:20,4", "B6:a:16,9", "B6:a:44,4" };
            Assert.That(WorldLocks.HeartExposed(feeders, s), Is.False);
            s.SetFlag(feeders[2]); s.SetFlag(feeders[0]);
            Assert.That(WorldLocks.HeartExposed(feeders, s), Is.False);
            s.SetFlag(feeders[1]);
            Assert.That(WorldLocks.HeartExposed(feeders, s), Is.True);
        }

        [Test]
        public void HeartExposed_NoFeeders_IsTrue()
        {
            Assert.That(WorldLocks.HeartExposed(new string[0], new GameState()), Is.True);
        }

        [Test]
        public void GivesAt_UsesTheGiftOfThatAltar_ElseTheRoomGives()
        {
            var def = Room("B6", new[] { "#####", "#K.K#", "#####" });
            def.gifts = new[] { new GiftDef { x = 3, row = 1, gives = new[] { "FRAGMENTO" } } };
            // row 1 from the top of a 3-row grid is y = 1 from the bottom
            Assert.That(WorldLocks.GivesAt(def, new Rect(3, 1, 1, 1)), Is.EqualTo(new[] { "FRAGMENTO" }));
            Assert.That(WorldLocks.GivesAt(def, new Rect(1, 1, 1, 1)), Is.EqualTo(new[] { "ROOM" }));
        }
    }
}
