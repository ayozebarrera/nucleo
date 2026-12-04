using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Red de raíces sanas (design/sistemas/red-raices.md): connection, destinations, the trip and the save.</summary>
    public sealed class RootNetworkTests
    {
        static RootNetworkDef Net() => new()
        {
            altars = new[]
            {
                new RootAltarDef { zone = "G", room = "G9", needFlags = new[] { "G11:boss" } },
                new RootAltarDef { zone = "B", room = "B8", needFlags = new[] { "B10:boss" } },
                new RootAltarDef { zone = "L", room = "L6", needFlags = new[] { "L8:boss" } },
            }
        };

        static GameState Cured(params string[] flags)
        {
            var s = new GameState();
            foreach (var f in flags) s.SetFlag(f);
            return s;
        }

        [Test]
        public void IsConnected_BossNotPurified_False()
        {
            Assert.That(RootNetwork.IsConnectedRoom(Net(), Cured(), "G9"), Is.False);
        }

        [Test]
        public void IsConnected_BossPurified_True()
        {
            Assert.That(RootNetwork.IsConnectedRoom(Net(), Cured("G11:boss"), "G9"), Is.True);
        }

        [Test]
        public void IsConnected_RoomNotInNetwork_False()
        {
            Assert.That(RootNetwork.IsConnectedRoom(Net(), Cured("G11:boss"), "G13"), Is.False);
        }

        [Test]
        public void Destinations_OnlyOneConnected_Empty()
        {
            Assert.That(RootNetwork.Destinations(Net(), Cured("G11:boss"), "G9"), Is.Empty);
        }

        [Test]
        public void Destinations_FromConnected_OtherConnectedInDataOrder()
        {
            var d = RootNetwork.Destinations(Net(), Cured("L8:boss", "G11:boss", "B10:boss"), "B8");
            Assert.That(d.ConvertAll(a => a.room), Is.EqualTo(new[] { "G9", "L6" }));
        }

        [Test]
        public void Destinations_FromUnconnectedAltar_Empty()
        {
            Assert.That(RootNetwork.Destinations(Net(), Cured("G11:boss", "B10:boss"), "L6"), Is.Empty);
        }

        [Test]
        public void Travel_ToConnected_MovesSaveRoom()
        {
            var net = Net(); var s = Cured("G11:boss", "B10:boss"); s.saveRoom = "G9";
            Assert.That(RootNetwork.Travel(net, s, "G9", net.altars[1]), Is.True);
            Assert.That(s.saveRoom, Is.EqualTo("B8"));
        }

        [Test]
        public void Travel_ToUnconnected_RefusedAndUnchanged()
        {
            var net = Net(); var s = Cured("G11:boss", "B10:boss"); s.saveRoom = "G9";
            Assert.That(RootNetwork.Travel(net, s, "G9", net.altars[2]), Is.False);
            Assert.That(s.saveRoom, Is.EqualTo("G9"));
        }

        [Test]
        public void SaveLoad_RoundTrip_KeepsConnectionAndTrip()
        {
            var net = Net(); var s = Cured("G11:boss", "L8:boss"); s.saveRoom = "G9";
            RootNetwork.Travel(net, s, "G9", net.altars[2]);
            var back = GameState.FromJson(s.ToJson());
            Assert.That(back.saveRoom, Is.EqualTo("L6"));
            Assert.That(RootNetwork.Destinations(net, back, "L6").ConvertAll(a => a.room), Is.EqualTo(new[] { "G9" }));
        }

        [Test]
        public void FromJson_BadOrEmpty_EmptyNetwork()
        {
            Assert.That(RootNetworkDef.FromJson("").altars, Is.Empty);
            Assert.That(RootNetworkDef.FromJson("{ not json").altars, Is.Empty);
        }

        [Test]
        public void DataFile_EveryAltarIsARestAltarOfItsZone()
        {
            var net = RootNetworkDef.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/red-raices.json"));
            Assert.That(net.altars, Is.Not.Empty);
            foreach (var a in net.altars)
            {
                RoomDef room = null;
                foreach (var f in Directory.GetFiles("Assets/Nucleo/Data/Zones", "*.json"))
                {
                    var z = UnityEngine.JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f));
                    if (z.zone == a.zone) room = z.Find(a.room);
                }
                Assert.That(room, Is.Not.Null, a.room);
                Assert.That(RestRooms.HasRestAltar(room), Is.True, a.room);
                Assert.That(a.needFlags, Is.Not.Empty, a.room);
            }
        }
    }
}
