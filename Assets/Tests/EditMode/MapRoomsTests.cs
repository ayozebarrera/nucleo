using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The purification map (design/progresion-y-mapa.md § El mapa cuenta lo purificado): what counts as
    /// corruption in a room, when a room reads Corrupt, Purified or just Visited, and the zone's cure.</summary>
    public sealed class MapRoomsTests
    {
        static readonly string[] CrustRoom = { "#####", "1.cc#", "#####" };
        static readonly string[] EmptyRoom = { "#####", "1...#", "#####" };
        static readonly string[] WaterRoom = { "#####", "1.ww#", "#####" };
        static readonly string[] NodeRoom = { "#####", "1.N.#", "#####" };
        static readonly string[] BossRoom = { "#####", "1.B.#", "#####" };

        static RoomDef Room(string id, string[] grid, bool boss = false, params string[] gives) =>
            new() { id = id, grid = grid, boss = boss, gives = gives, exits = new ExitDef[0] };

        static GameState Visited(params string[] rooms)
        {
            var s = new GameState();
            foreach (var r in rooms) s.Visit(r);
            return s;
        }

        static readonly MapZoneColors Grieta = new() { zone = "G", cureFlag = "G11:boss" };

        [Test]
        public void State_NotVisited_IsUnvisitedOrSeen()
        {
            var s = new GameState();
            Assert.That(MapRooms.State(Room("G3", CrustRoom), s, false, false), Is.EqualTo(MapRoomState.Unvisited));
            Assert.That(MapRooms.State(Room("G3", CrustRoom), s, true, false), Is.EqualTo(MapRoomState.Seen));
        }

        [Test]
        public void State_VisitedWithCrust_IsCorrupt()
        {
            Assert.That(MapRooms.State(Room("G3", CrustRoom), Visited("G3"), false, false), Is.EqualTo(MapRoomState.Corrupt));
        }

        [Test]
        public void State_CrustPurified_IsPurified_EvenBeforeTheZoneIsCured()
        {
            var s = Visited("G3");
            s.SetFlag("G3:c:2,1");
            Assert.That(MapRooms.State(Room("G3", CrustRoom), s, false, false), Is.EqualTo(MapRoomState.Purified));
        }

        [Test]
        public void State_NothingToCure_IsVisitedUntilTheZoneIsCured()
        {
            var s = Visited("G5");
            Assert.That(MapRooms.State(Room("G5", EmptyRoom), s, false, false), Is.EqualTo(MapRoomState.Visited));
            Assert.That(MapRooms.State(Room("G5", EmptyRoom), s, false, true), Is.EqualTo(MapRoomState.Purified));
        }

        [Test]
        public void State_PendingCorruption_StaysCorrupt_WhenTheZoneIsCured()
        {
            Assert.That(MapRooms.State(Room("G3", CrustRoom), Visited("G3"), false, true), Is.EqualTo(MapRoomState.Corrupt));
        }

        [Test]
        public void Corruption_MurkyWaterIsALock_NotCorruption()
        {
            Assert.That(MapRooms.Corruption(Room("G2", WaterRoom), new GameState()), Is.Empty);
        }

        [Test]
        public void Node_ClearedByItsFlag_OrByItsKeysInAnOlderSave()
        {
            var room = Room("G6", NodeRoom, false, "LIANAS");
            var s = Visited("G6");
            Assert.That(MapRooms.State(room, s, false, false), Is.EqualTo(MapRoomState.Corrupt));
            s.Give("LIANAS");
            Assert.That(MapRooms.State(room, s, false, false), Is.EqualTo(MapRoomState.Purified));
        }

        [Test]
        public void Boss_PendingUntilItsFlag()
        {
            var room = Room("G11", BossRoom, true);
            var s = Visited("G11");
            Assert.That(MapRooms.State(room, s, false, false), Is.EqualTo(MapRoomState.Corrupt));
            s.SetFlag("G11:boss");
            Assert.That(MapRooms.State(room, s, false, false), Is.EqualTo(MapRoomState.Purified));
        }

        [Test]
        public void ZoneCured_ByFlagOrKey()
        {
            var s = new GameState();
            Assert.That(MapRooms.ZoneCured(Grieta, s), Is.False);
            s.SetFlag("G11:boss");
            Assert.That(MapRooms.ZoneCured(Grieta, s), Is.True);
            var bosque = new MapZoneColors { zone = "B", cureKey = WorldLocks.Heart };
            Assert.That(MapRooms.ZoneCured(bosque, s), Is.False);
            s.Give(WorldLocks.Heart);
            Assert.That(MapRooms.ZoneCured(bosque, s), Is.True);
            Assert.That(MapRooms.ZoneCured(null, s), Is.False);
        }

        [Test]
        public void CureFlags_ClearEveryCorruptionOfTheRoom()
        {
            var room = Room("G11", BossRoom, true);
            var s = Visited("G11");
            foreach (var f in MapRooms.CureFlags(room)) s.SetFlag(f);
            Assert.That(MapRooms.State(room, s, false, false), Is.EqualTo(MapRoomState.Purified));
        }

        [Test]
        public void SeenRooms_AreBehindDoorsOfVisitedRooms()
        {
            var a = Room("G1", EmptyRoom); a.exits = new[] { new ExitDef { door = "1", to = "G2", toDoor = "1" } };
            var zone = new ZoneDef { zone = "G", rooms = new[] { a, Room("G2", EmptyRoom), Room("G3", EmptyRoom) } };
            var seen = MapRooms.SeenRooms(zone, Visited("G1"));
            Assert.That(seen, Does.Contain("G2"));
            Assert.That(seen, Does.Not.Contain("G3"));
        }

        [Test]
        public void Colors_FromJson_FindsTheZone()
        {
            var c = MapColorsDef.FromJson("{\"muted\":\"111111\",\"zones\":[{\"zone\":\"B\",\"purified\":\"5fd6c0\",\"cureKey\":\"CORAZON\"}]}");
            Assert.That(c.muted, Is.EqualTo("111111"));
            Assert.That(c.Find("B").purified, Is.EqualTo("5fd6c0"));
            Assert.That(c.Find("G"), Is.Null);
        }
    }
}
