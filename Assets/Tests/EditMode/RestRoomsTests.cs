using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Rest altars live in their own rooms (decision 2026-12-03): an old save in a room that lost its altar wakes
    /// in that room's rest room (<see cref="RestRooms.WakeRoom"/>).</summary>
    public sealed class RestRoomsTests
    {
        static RoomDef Room(string id, string rest, params string[] grid) => new() { id = id, restRoom = rest, grid = grid };

        [Test]
        public void WakeRoom_NoAltarAndRestRoom_WakesInRestRoom()
        {
            Assert.That(RestRooms.WakeRoom(Room("G4", "G13", "#####", "1...#", "#####")), Is.EqualTo("G13"));
        }

        [Test]
        public void WakeRoom_RoomStillHasAltar_StaysInRoom()
        {
            Assert.That(RestRooms.WakeRoom(Room("G9", "G13", "#####", "1.S.#", "#####")), Is.EqualTo("G9"));
        }

        [Test]
        public void WakeRoom_NoRestRoom_StaysInRoom()
        {
            Assert.That(RestRooms.WakeRoom(Room("G2", null, "#####", "1...#", "#####")), Is.EqualTo("G2"));
            Assert.That(RestRooms.WakeRoom(null), Is.Null);
        }

        [Test]
        public void ShippedZones_EveryRestRoomHasAnAltarAndNoDanger()
        {
            foreach (var zoneFile in new[] { "grieta.json", "bosque.json" })
            {
                var zone = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Zones", zoneFile)));
                foreach (var r in zone.rooms)
                {
                    if (string.IsNullOrEmpty(r.restRoom)) continue;
                    var rest = System.Array.Find(zone.rooms, x => x.id == r.restRoom);
                    Assert.That(rest, Is.Not.Null, $"{r.id}: rest room {r.restRoom} exists");
                    Assert.That(RestRooms.HasRestAltar(rest), $"{rest.id} has a rest altar");
                    foreach (var row in rest.grid)
                        Assert.That(row.IndexOfAny("eobqgjyuzsXB".ToCharArray()), Is.EqualTo(-1), $"{rest.id}: no enemy, thorns or boss");
                }
            }
        }
    }
}
