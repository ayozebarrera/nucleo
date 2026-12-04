using System;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>One room's own local light (Resources/luz-salas.json, design/arte/luz-zonas.md "Luz local"): a
    /// <see cref="LightPoolDef"/> placed in the room, or carried round the golem when <c>follow</c> is set.</summary>
    [Serializable]
    public sealed class RoomLightDef
    {
        /// <summary>Room id.</summary>
        public string room;
        /// <summary>True: the pool goes with the golem (its centre <c>light.at</c> metres from the golem's feet);
        /// false: it stays at <c>light.at</c>, room-local metres (x right, y up from the room's bottom, z to the back).</summary>
        public bool follow;
        /// <summary>The pool's look.</summary>
        public LightPoolDef light;
    }

    /// <summary>All the rooms' own lights.</summary>
    [Serializable]
    public sealed class RoomLightsFile
    {
        /// <summary>Why each room has its light.</summary>
        public string note;
        /// <summary>One entry per room.</summary>
        public RoomLightDef[] rooms = Array.Empty<RoomLightDef>();

        static RoomLightsFile cached;

        /// <summary>The file in Resources (cached), or an empty one.</summary>
        public static RoomLightsFile Load()
        {
            if (cached != null) return cached;
            var ta = Resources.Load<TextAsset>("luz-salas");
            cached = ta != null ? JsonUtility.FromJson<RoomLightsFile>(ta.text) : new RoomLightsFile();
            cached.rooms ??= Array.Empty<RoomLightDef>();
            return cached;
        }

        /// <summary>The entry of room <paramref name="id"/> with a usable pool, or null.</summary>
        public RoomLightDef Find(string id) => Array.Find(rooms, r => r != null && r.room == id && r.light != null && r.light.Valid);
    }

    public sealed partial class RoomView
    {
        // A room's own light pool (luz-salas.json): a dark room keeps its zone's light everywhere else.
        void BuildRoomLight()
        {
            var def = RoomLightsFile.Load().Find(Def.id);
            if (def == null) return;
            var pool = new GameObject("RoomLight").AddComponent<LightPool>();
            pool.Def = def.light;
            pool.transform.SetParent(transform, false);
            var at = def.light.at != null && def.light.at.Length >= 3 ? new Vector3(def.light.at[0], def.light.at[1], def.light.at[2]) : Vector3.zero;
            pool.transform.localPosition = at;
            if (!def.follow) return;
            var offset = at;
            pool.Follow = () => ZoneGame.Current != null ? ZoneGame.Current.PlayerPosition + offset : pool.transform.position;
        }
    }
}
