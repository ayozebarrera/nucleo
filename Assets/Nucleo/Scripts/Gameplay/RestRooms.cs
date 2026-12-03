namespace Nucleo.Gameplay
{
    /// <summary>
    /// Rest altars live in rooms of their own, with no enemies and no hazards (developer decision 2026-12-03, like Hollow
    /// Knight benches; design/mapa/progresion-y-mapa.md). G4 and B4 lost their altars to G13 and B13: a save made there
    /// before the change must wake in the rest room instead. Pure rule; the data is <see cref="RoomDef.restRoom"/>.
    /// </summary>
    public static class RestRooms
    {
        /// <summary>The room a save in <paramref name="saved"/> wakes in: the room itself while it still has a rest altar
        /// 'S' (or names no rest room), else its <see cref="RoomDef.restRoom"/>. Null in, null out.</summary>
        public static string WakeRoom(RoomDef saved)
        {
            if (saved == null) return null;
            if (string.IsNullOrEmpty(saved.restRoom) || HasRestAltar(saved)) return saved.id;
            return saved.restRoom;
        }

        /// <summary>True if the room's grid holds a rest altar 'S'.</summary>
        public static bool HasRestAltar(RoomDef room)
        {
            if (room?.grid == null) return false;
            foreach (var row in room.grid)
                if (row != null && row.IndexOf('S') >= 0) return true;
            return false;
        }
    }
}
