using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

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

        // --- the colouring-in effect (MapColouring), on a clock the caller owns
        const float Delay = 0.35f, Fade = 1.2f, FrameStep = 1f / 60f;

        [Test]
        public void Colouring_AlreadyShown_IsFullAtOnce()
        {
            var c = new MapColouring();
            Assert.That(c.Value("G1", true, 0f, true, Delay, Fade), Is.EqualTo(1f));
        }

        [Test]
        public void Colouring_NewlyPurified_WaitsThenFadesToFullAndStays()
        {
            var c = new MapColouring();
            Assert.That(c.Value("G1", false, 0f, true, Delay, Fade), Is.EqualTo(0f));
            Assert.That(c.Value("G1", false, Delay, false, Delay, Fade), Is.EqualTo(0f));
            Assert.That(c.Value("G1", false, Delay + Fade * 0.5f, false, Delay, Fade), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(c.Value("G1", false, Delay + Fade, false, Delay, Fade), Is.EqualTo(1f));
            Assert.That(c.Value("G1", false, Delay + Fade, true, Delay, Fade), Is.EqualTo(1f), "seen whole once: no replay on reopening");
        }

        [Test]
        public void Colouring_ReopenedMidFade_StartsAgain()
        {
            var c = new MapColouring();
            c.Value("G1", false, 0f, true, Delay, Fade);
            Assert.That(c.Value("G1", false, Delay + Fade * 0.5f, false, Delay, Fade), Is.GreaterThan(0f));
            Assert.That(c.Value("G1", false, 5f, true, Delay, Fade), Is.EqualTo(0f));
            Assert.That(c.Value("G1", false, 5f + Delay + Fade, false, Delay, Fade), Is.EqualTo(1f));
        }

        [Test]
        public void Colouring_Reset_ForgetsWhatWasShown()
        {
            var c = new MapColouring();
            c.Value("G1", true, 0f, true, Delay, Fade);
            c.Reset();
            Assert.That(c.Value("G1", false, 0f, true, Delay, Fade), Is.EqualTo(0f));
        }

        // The bug: a capture steps the game at a fixed rate, far faster than the wall clock, so 2.5 simulated seconds
        // could pass in a fraction of a real second and the rooms stayed grey. The clock follows the capture step.
        [Test]
        public void Colouring_CaptureSteppedFrames_FinishByTheSimulatedTime()
        {
            var c = new MapColouring();
            float clock = 0f, realFrame = 0.001f, k = 0f;
            int frames = Mathf.CeilToInt((Delay + Fade) / FrameStep) + 2;
            for (int f = 0; f < frames; f++)
            {
                clock += MapColouring.Step(FrameStep, realFrame);
                k = c.Value("G3", false, clock, f == 0, Delay, Fade);
            }
            Assert.That(k, Is.EqualTo(1f));
        }

        [Test]
        public void Colouring_Step_UsesRealTimeOutsideCaptures()
        {
            Assert.That(MapColouring.Step(0f, 0.02f), Is.EqualTo(0.02f));
            Assert.That(MapColouring.Step(FrameStep, 0.5f), Is.EqualTo(FrameStep));
            Assert.That(MapColouring.Step(0f, -1f), Is.EqualTo(0f));
        }
    }
}
