using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One altar of the root network: the main rest altar of a zone (room with an 'S') and the world flags that
    /// connect it (the zone's heart healed: its boss purified, "&lt;room&gt;:boss").</summary>
    [Serializable]
    public sealed class RootAltarDef
    {
        /// <summary>Zone letter.</summary>
        public string zone;
        /// <summary>Room id holding the altar.</summary>
        public string room;
        /// <summary>Flags that must all be set for the altar to be connected.</summary>
        public string[] needFlags = Array.Empty<string>();
    }

    /// <summary>The network data (Assets/Nucleo/Data/Resources/red-raices.json).</summary>
    [Serializable]
    public sealed class RootNetworkDef
    {
        /// <summary>Fade to black before the trip (s).</summary>
        public float fadeOut = 0.6f;
        /// <summary>Fade back after waking (s).</summary>
        public float fadeIn = 0.7f;
        /// <summary>Sounds (Assets/Audio/Sfx clip names; tools/audio/synth/gen_agua_sfx.py): screen opens, cursor moves, the golem sinks into the roots, it wakes at the destination.</summary>
        public string openSound = "raices_open", selectSound = "raices_select", sinkSound = "raices_sink", wakeSound = "raices_wake";
        /// <summary>Altars, in screen order.</summary>
        public RootAltarDef[] altars = Array.Empty<RootAltarDef>();
        /// <summary>The trip's look (s): roots grow round the curled golem and it sinks into the rock (<c>sinkSeconds</c>,
        /// the fade to black starting near its end), then it rises out of the destination altar as the fade clears
        /// (<c>emergeSeconds</c>). <see cref="RootTravelAnim"/>.</summary>
        public float sinkSeconds = 1.1f, emergeSeconds = 1.2f;

        /// <summary>Parses the JSON (empty network on null/empty/bad text).</summary>
        public static RootNetworkDef FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new RootNetworkDef();
            try
            {
                var d = JsonUtility.FromJson<RootNetworkDef>(json) ?? new RootNetworkDef();
                d.altars ??= Array.Empty<RootAltarDef>();
                foreach (var a in d.altars) a.needFlags ??= Array.Empty<string>();
                return d;
            }
            catch (ArgumentException) { return new RootNetworkDef(); }
        }
    }

    /// <summary>
    /// Fast travel "red de raíces sanas" (design/sistemas/red-raices.md; design/referencias/hollow-knight-silksong.md):
    /// healing a zone's heart connects its main altar; resting at a connected altar the golem can sink into the rock
    /// and wake at another connected one. Pure rules: the connection lives in the save's flags, the trip only moves the
    /// save point.
    /// </summary>
    public static class RootNetwork
    {
        /// <summary>True if every flag the altar needs is set in <paramref name="s"/>.</summary>
        public static bool IsConnected(RootAltarDef a, GameState s)
        {
            if (a == null || s == null || string.IsNullOrEmpty(a.room)) return false;
            foreach (var f in a.needFlags ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(f) && !s.Flag(f)) return false;
            return true;
        }

        /// <summary>The network's altar in room <paramref name="roomId"/>, or null.</summary>
        public static RootAltarDef AltarIn(RootNetworkDef net, string roomId)
        {
            if (net?.altars == null || string.IsNullOrEmpty(roomId)) return null;
            return Array.Find(net.altars, a => a != null && a.room == roomId);
        }

        /// <summary>True if room <paramref name="roomId"/> holds a connected altar.</summary>
        public static bool IsConnectedRoom(RootNetworkDef net, GameState s, string roomId) => IsConnected(AltarIn(net, roomId), s);

        /// <summary>Connected altars, in data order.</summary>
        public static List<RootAltarDef> Connected(RootNetworkDef net, GameState s)
        {
            var list = new List<RootAltarDef>();
            if (net?.altars == null) return list;
            foreach (var a in net.altars) if (IsConnected(a, s)) list.Add(a);
            return list;
        }

        /// <summary>Where the golem can travel resting in <paramref name="fromRoom"/>: every other connected altar, or
        /// nothing if the altar it rests at is not connected (or not in the network).</summary>
        public static List<RootAltarDef> Destinations(RootNetworkDef net, GameState s, string fromRoom)
        {
            var list = new List<RootAltarDef>();
            if (!IsConnectedRoom(net, s, fromRoom)) return list;
            foreach (var a in Connected(net, s)) if (a.room != fromRoom) list.Add(a);
            return list;
        }

        /// <summary>True if resting in <paramref name="fromRoom"/> the network offers at least one trip.</summary>
        public static bool CanTravel(RootNetworkDef net, GameState s, string fromRoom) => Destinations(net, s, fromRoom).Count > 0;

        /// <summary>Makes the trip in the save: the save point moves to <paramref name="to"/>'s room (the game wakes the
        /// golem at its altar). False, nothing changed, if the trip is not allowed.</summary>
        public static bool Travel(RootNetworkDef net, GameState s, string fromRoom, RootAltarDef to)
        {
            if (to == null || !Destinations(net, s, fromRoom).Exists(a => a.room == to.room)) return false;
            s.saveRoom = to.room;
            return true;
        }
    }
}
