using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>How the map draws a room (design/progresion-y-mapa.md § El mapa cuenta lo purificado).</summary>
    public enum MapRoomState
    {
        /// <summary>Not visited and behind no door of a visited room: not drawn.</summary>
        Unvisited,
        /// <summary>Behind a door of a visited room: a dim outline.</summary>
        Seen,
        /// <summary>Visited, nothing corrupt left in it, its zone not cured yet: muted stone.</summary>
        Visited,
        /// <summary>Visited and cured (its own corruption cleared, or its zone's heart/guardian cured): the zone's colour.</summary>
        Purified,
        /// <summary>Visited with corruption still pending (crust, deep corruption, node, knot, guardian): muted + magenta mark.</summary>
        Corrupt,
    }

    /// <summary>The map colours of one zone (Assets/Nucleo/Data/mapa-color.json).</summary>
    [Serializable]
    public sealed class MapZoneColors
    {
        /// <summary>Zone letter (ZoneDef.zone).</summary>
        public string zone;
        /// <summary>Colour of a purified room (hex).</summary>
        public string purified = "a39d88";
        /// <summary>What cures the whole zone: a world flag and/or a key ("" = none). Either one is enough.</summary>
        public string cureFlag = "", cureKey = "";
    }

    /// <summary>Map colours and the colouring effect, data-driven (Assets/Nucleo/Data/mapa-color.json).</summary>
    [Serializable]
    public sealed class MapColorsDef
    {
        /// <summary>Visited room tone, and the corruption mark (hex).</summary>
        public string muted = "8a8474", corrupt = "d055c9";
        /// <summary>Colouring effect when a room turns purified since it was last shown: wait, then fade grey to colour (s).</summary>
        public float fadeDelay = 0.35f, fadeSeconds = 1.2f;
        /// <summary>Per-zone colours and cure.</summary>
        public MapZoneColors[] zones = Array.Empty<MapZoneColors>();

        /// <summary>The entry of <paramref name="zone"/>, or null.</summary>
        public MapZoneColors Find(string zone)
        {
            if (zones == null) return null;
            foreach (var z in zones) if (z != null && z.zone == zone) return z; // no lambda: read every frame by the map
            return null;
        }
        /// <summary>Parses JSON text (defaults on null/empty).</summary>
        public static MapColorsDef FromJson(string json) => string.IsNullOrEmpty(json) ? new MapColorsDef() : JsonUtility.FromJson<MapColorsDef>(json);
    }

    /// <summary>
    /// The colouring-in of rooms purified since the map was last shown (design/progresion-y-mapa.md § El mapa cuenta lo
    /// purificado): a delay, then a smooth fade from grey to the zone's colour, seen once whole. Pure bookkeeping over a
    /// clock the caller owns, so it runs the same in real play (real seconds) and in unattended captures (simulated
    /// seconds): reading the wall clock while the game was stepped at a fixed capture rate left the rooms grey.
    /// </summary>
    public sealed class MapColouring
    {
        readonly HashSet<string> shown = new();
        readonly Dictionary<string, float> fadeStart = new();

        /// <summary>Forgets everything (a save was loaded).</summary>
        public void Reset() { shown.Clear(); fadeStart.Clear(); }

        /// <summary>0..1 colour of purified room <paramref name="id"/> at <paramref name="now"/> (s, any monotonic
        /// clock). <paramref name="alreadyShown"/>: it was already purified when the map was last shown (no effect, 1).
        /// <paramref name="reopened"/>: the map was closed since the last call, an unfinished fade starts again.</summary>
        public float Value(string id, bool alreadyShown, float now, bool reopened, float fadeDelay, float fadeSeconds)
        {
            if (shown.Contains(id)) return 1f;
            if (alreadyShown) { shown.Add(id); return 1f; }
            if (reopened || !fadeStart.TryGetValue(id, out float t0)) { t0 = now + fadeDelay; fadeStart[id] = t0; }
            float k = fadeSeconds <= 0f ? (now >= t0 ? 1f : 0f) : Mathf.Clamp01((now - t0) / fadeSeconds);
            if (k >= 1f) { shown.Add(id); fadeStart.Remove(id); }
            return k * k * (3f - 2f * k);
        }

        /// <summary>The clock step for one drawn frame: the fixed capture step when the game is being stepped for
        /// captures (<paramref name="captureDelta"/> &gt; 0), else the real frame time, never negative.</summary>
        public static float Step(float captureDelta, float unscaledDelta) => Mathf.Max(0f, captureDelta > 0f ? captureDelta : unscaledDelta);
    }

    /// <summary>
    /// Pure rules of the purification map (pillar 1, "cada avance se ve"): what in a room counts as corruption, when it
    /// is cleared, and the resulting <see cref="MapRoomState"/>. Flag ids mirror RoomView / the room entities.
    /// </summary>
    public static class MapRooms
    {
        /// <summary>Cells that are corruption the giant cures: crusts 'c', deep corruption 'D', thrown-stone crust 'n', the
        /// root/heart node 'N', heart feeders 'a', plug sources 'f'. Murky water 'w', dormant roots 'r' and walls are
        /// locks, not corruption.</summary>
        public const string CorruptionCells = "cDnNaf";

        /// <summary>One thing to cure in a room: its id (the world flag that clears it) and whether it is cleared.</summary>
        public static List<(string id, bool cleared)> Corruption(RoomDef room, GameState state)
        {
            var list = new List<(string, bool)>();
            if (room?.grid == null || room.grid.Length == 0) return list;
            var grid = new RoomGrid(room.grid);
            foreach (char ch in CorruptionCells)
                foreach (var cells in grid.Groups(ch))
                {
                    string id = ch == 'f' ? WorldLocks.PlugPrefix + room.id : $"{room.id}:{ch}:{cells[0].x},{cells[0].y}";
                    bool done = state.Flag(id) || (ch == 'N' && NodeKeysHeld(room, state));
                    list.Add((id, done));
                }
            if (room.boss) { string id = room.id + ":boss"; list.Add((id, state.Flag(id))); }
            return list;
        }

        // An older save may hold a node's keys without its flag (NodeEntity.IsHealed does the same).
        static bool NodeKeysHeld(RoomDef room, GameState state)
        {
            if (room.gives == null) return false;
            foreach (var k in room.gives)
                if (k != "FRAGMENTO" && !k.StartsWith("VETA:") && state.Has(k)) return true;
            return false;
        }

        /// <summary>True when the zone's big thing is cured (its cure flag or key, per <paramref name="colors"/>).</summary>
        public static bool ZoneCured(MapZoneColors colors, GameState state) =>
            colors != null && ((!string.IsNullOrEmpty(colors.cureFlag) && state.Flag(colors.cureFlag)) || (!string.IsNullOrEmpty(colors.cureKey) && state.Has(colors.cureKey)));

        /// <summary>Rooms behind a door of a visited room.</summary>
        public static HashSet<string> SeenRooms(ZoneDef zone, GameState state)
        {
            var ids = new HashSet<string>();
            foreach (var r in zone.rooms) ids.Add(r.id);
            var seen = new HashSet<string>();
            foreach (var r in zone.rooms)
                if (state.visited.Contains(r.id) && r.exits != null)
                    foreach (var e in r.exits) if (ids.Contains(e.to)) seen.Add(e.to);
            return seen;
        }

        /// <summary>The map state of <paramref name="room"/>: pending corruption wins (Corrupt); a room whose own
        /// corruption is all cleared, or any visited room of a cured zone, is Purified; otherwise Visited.</summary>
        public static MapRoomState State(RoomDef room, GameState state, bool seen, bool zoneCured)
        {
            if (!state.visited.Contains(room.id)) return seen ? MapRoomState.Seen : MapRoomState.Unvisited;
            var things = Corruption(room, state);
            bool pending = things.Exists(t => !t.cleared);
            if (pending) return MapRoomState.Corrupt;
            return things.Count > 0 || zoneCured ? MapRoomState.Purified : MapRoomState.Visited;
        }

        /// <summary>The flags that clear every corruption of <paramref name="room"/> (for -nucleoPurified captures).</summary>
        public static List<string> CureFlags(RoomDef room)
        {
            var flags = new List<string>();
            foreach (var t in Corruption(room, new GameState())) flags.Add(t.id);
            return flags;
        }
    }
}
