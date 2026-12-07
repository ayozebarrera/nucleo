using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>One exit of a room: door digit here leads to <c>toDoor</c> of room <c>to</c>.</summary>
    [Serializable]
    public sealed class ExitDef
    {
        /// <summary>Door digit in this room's grid.</summary>
        public string door;
        /// <summary>Target room id ("FIN" ends the zone).</summary>
        public string to;
        /// <summary>Door digit in the target room.</summary>
        public string toDoor;
    }

    /// <summary>A room as authored by tools/design/salas_grieta.py (see its legend).</summary>
    [Serializable]
    public sealed class RoomDef
    {
        /// <summary>Room id (G1…).</summary>
        public string id;
        /// <summary>Display name.</summary>
        public string name;
        /// <summary>Rows, top first; 1 char = 1 m.</summary>
        public string[] grid;
        /// <summary>Exits by door digit.</summary>
        public ExitDef[] exits;
        /// <summary>Keys given by the room's altar or node.</summary>
        public string[] gives;
        /// <summary>Light shafts and spores.</summary>
        public bool light;
        /// <summary>Has a boss.</summary>
        public bool boss;
        /// <summary>Coarse map position.</summary>
        public int mapX, mapY;
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Open to the sky: no rock above the top row (outdoor rooms of the prologue).</summary>
        public bool sky;
        /// <summary>Scripted scene run in the room ("" none; the prologue's "celda", "calles", "borde").</summary>
        public string scene;
        /// <summary>Per-altar gifts (rooms with more than one altar); see <see cref="WorldLocks.GivesAt"/>.</summary>
        public GiftDef[] gifts;
        /// <summary>Set dressing without gameplay (salas_lib.py save(decor=...)): glyph murals, the lookout's view.</summary>
        public DecorDef[] decor;
        /// <summary>Small things lying in the room that the golem picks up by hand (salas_lib.py save(pickups=...);
        /// design/narrativa/campamento-y-peticiones.md § 4): the friend's requests.</summary>
        public PickupDef[] pickups;
        /// <summary>Traces of history in the room (salas_lib.py save(rastros=...); design/narrativa/mundo-vivo.md part B):
        /// where each one lies. What it is (object, inscription, echo) is in rastros.json under the same id.</summary>
        public TrailPlaceDef[] rastros;
        /// <summary>The rest room hanging off this room (salas_lib.py save(rest_room=...)): an old save made at an altar
        /// this room no longer has wakes there (<see cref="RestRooms.WakeRoom"/>). Empty: none.</summary>
        public string restRoom;
        /// <summary>A place to sit or lie down (salas_lib.py save(seat=...); design/mapa/salas-repetitivas.md § 3, N1 and N3):
        /// pressing down beside it the golem settles there; null: none.</summary>
        public SeatDef seat;
    }

    /// <summary>A seat of a room (design/mapa/salas-repetitivas.md § 3): the giant's seat over the world (K9, the camera
    /// opens toward the view) or the empty mould (F10, lying in it the prologue's heartbeat sounds). No reward: nothing
    /// is given or saved. Cell (<c>x</c>, <c>row</c> from the top) is where the feet go.</summary>
    [Serializable]
    public sealed class SeatDef
    {
        /// <summary>Column and row (from the top) of the cell the golem settles in.</summary>
        public int x, row;
        /// <summary>How curled the golem is there (GiantController.SceneCurl: 0.5 sitting, 1 lying down).</summary>
        public float curl = 0.5f;
        /// <summary>Sound played on settling (Assets/Audio/Sfx), and again every <see cref="beat"/> s while there (0: once).</summary>
        public string sound = "";
        public float beat;
        /// <summary>Camera offset (m, x right and y up) while settled, eased in over <see cref="viewTime"/> s.</summary>
        public float viewX, viewY, viewTime = 2.5f;
        /// <summary>Prompt verb (loc key under hud.verb.*).</summary>
        public string verb = "sit";
    }

    /// <summary>One small pickup of a room: an item of its own key resting on the floor of cell (<c>x</c>, <c>row</c>
    /// from the top), taken with the interact button. One of a kind: gone once the key is held.</summary>
    [Serializable]
    public sealed class PickupDef
    {
        /// <summary>Key it gives (PIEDRA_LUZ, SEMILLA).</summary>
        public string key;
        /// <summary>Column of its cell.</summary>
        public int x;
        /// <summary>Row of its cell, from the top.</summary>
        public int row;
        /// <summary>Keys (or "flag:ID") needed for it to be there at all (the spring's water: CANTIMPLORA and AGUA).</summary>
        public string[] needKeys = Array.Empty<string>();
        /// <summary>Prompt verb ("llenar" at the spring); empty: the pickups' usual one ("coger").</summary>
        public string verb = "";
    }

    /// <summary>Where one trace of history lies: its id in rastros.json and the cell (<c>x</c>, <c>row</c> from the top)
    /// whose floor it rests on.</summary>
    [Serializable]
    public sealed class TrailPlaceDef
    {
        /// <summary>Trace id ("1".."18").</summary>
        public string id;
        /// <summary>Column of its cell.</summary>
        public int x;
        /// <summary>Row of its cell, from the top.</summary>
        public int row;
    }

    /// <summary>One piece of set dressing of a room: <c>kind</c> ("mural": a glyph mural in the back wall; "vista": the
    /// view of the forest far below through the room's drop) centred on cell (<c>x</c>, <c>row</c> from the top).</summary>
    [Serializable]
    public sealed class DecorDef
    {
        /// <summary>What to build.</summary>
        public string kind;
        /// <summary>Column of the centre cell.</summary>
        public int x;
        /// <summary>Row of the centre cell, from the top.</summary>
        public int row;
        /// <summary>Size in cells, for the decor that has one (0 = its own default): the lake window's opening (L14).</summary>
        public int w, h;
    }

    /// <summary>A zone file (Assets/Nucleo/Data/Zones/*.json).</summary>
    [Serializable]
    public sealed class ZoneDef
    {
        /// <summary>Zone letter.</summary>
        public string zone;
        /// <summary>Display name.</summary>
        public string name;
        /// <summary>Biome id (Assets/Nucleo/Data/Biomes/&lt;biome&gt;.json): the look of every room.</summary>
        public string biome;
        /// <summary>Rooms.</summary>
        public RoomDef[] rooms;

        /// <summary>Finds a room by id, or null.</summary>
        public RoomDef Find(string id) => Array.Find(rooms, r => r.id == id);
    }

    /// <summary>Parsed grid of a room: cell queries, doors and connected groups of a cell type, in room space
    /// (x right, y up, cell (cx, row) occupies [cx, cx+1] x [H-1-row, H-row]).</summary>
    public sealed class RoomGrid
    {
        /// <summary>Width and height in cells (metres).</summary>
        public readonly int W, H;
        readonly string[] rows;

        /// <summary>Wraps a room's rows.</summary>
        public RoomGrid(string[] gridRows)
        {
            rows = gridRows ?? throw new ArgumentNullException(nameof(gridRows));
            H = rows.Length; W = H > 0 ? rows[0].Length : 0;
            foreach (var r in rows) if (r.Length != W) throw new ArgumentException("ragged grid");
        }

        /// <summary>Character at column <paramref name="x"/>, row-from-bottom <paramref name="y"/>; '#' outside.</summary>
        public char At(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? '#' : rows[H - 1 - y][x];

        /// <summary>Cells where <paramref name="pred"/> holds, as (x, yFromBottom).</summary>
        public List<Vector2Int> Cells(Func<char, bool> pred)
        {
            var list = new List<Vector2Int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (pred(At(x, y))) list.Add(new Vector2Int(x, y));
            return list;
        }

        /// <summary>4-connected groups of cells with character <paramref name="ch"/>.</summary>
        public List<List<Vector2Int>> Groups(char ch)
        {
            var seen = new HashSet<Vector2Int>();
            var groups = new List<List<Vector2Int>>();
            foreach (var start in Cells(c => c == ch))
            {
                if (seen.Contains(start)) continue;
                var g = new List<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(start); seen.Add(start);
                while (q.Count > 0)
                {
                    var p = q.Dequeue(); g.Add(p);
                    foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                    {
                        var n = p + d;
                        if (At(n.x, n.y) == ch && !seen.Contains(n)) { seen.Add(n); q.Enqueue(n); }
                    }
                }
                groups.Add(g);
            }
            return groups;
        }

        /// <summary>Which edge a door's cells sit on: 'L', 'R', 'T', 'B' (or '?').</summary>
        public char DoorSide(char digit)
        {
            var cells = Cells(c => c == digit);
            if (cells.Count == 0) return '?';
            if (cells.TrueForAll(c => c.x == 0)) return 'L';
            if (cells.TrueForAll(c => c.x == W - 1)) return 'R';
            if (cells.TrueForAll(c => c.y == H - 1)) return 'T';
            if (cells.TrueForAll(c => c.y == 0)) return 'B';
            return '?';
        }

        /// <summary>Axis-aligned rectangle (room space) covering a set of cells.</summary>
        public static Rect Bounds(List<Vector2Int> cells)
        {
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (var c in cells) { x0 = Math.Min(x0, c.x); y0 = Math.Min(y0, c.y); x1 = Math.Max(x1, c.x); y1 = Math.Max(y1, c.y); }
            return Rect.MinMaxRect(x0, y0, x1 + 1, y1 + 1);
        }

        /// <summary>Where a player arriving through <paramref name="digit"/> should stand (feet, room space) and the
        /// side it is on. Horizontal doors: on the floor just inside; vertical doors: centred over the opening.</summary>
        public Vector2 ArrivalPoint(char digit, float bodyHalfWidth)
        {
            var cells = Cells(c => c == digit);
            var b = Bounds(cells);
            switch (DoorSide(digit))
            {
                case 'L': return new Vector2(1f + bodyHalfWidth + 0.1f, b.yMin);
                case 'R': return new Vector2(W - 1f - bodyHalfWidth - 0.1f, b.yMin);
                case 'T': return new Vector2(b.center.x, H - 3.2f);
                case 'B':
                {
                    // Arriving from below: stand on the floor beside the hole (towards the room's middle), so letting
                    // go of "up" during the transition does not drop the player straight back out.
                    bool right = b.center.x < W * 0.5f;
                    int x = right ? (int)b.xMax + 1 : (int)b.xMin - 2;
                    for (int y = 1; y < H - 2; y++)
                        if (At(x, y) != '#' && At(x, y - 1) == '#' && At(x + 1, y) != '#')
                            return new Vector2(right ? b.xMax + bodyHalfWidth + 0.15f : b.xMin - bodyHalfWidth - 0.15f, y);
                    return new Vector2(b.center.x, 0.6f);
                }
                default: return b.center;
            }
        }
    }

    /// <summary>Saved progress: keys, world flags (things broken, purified, opened, taken), visited rooms, health and
    /// the last save point. Serialised with JsonUtility.</summary>
    [Serializable]
    public sealed class GameState
    {
        /// <summary>Keys held (PURIFICAR, LIANAS…).</summary>
        public List<string> keys = new();
        /// <summary>World changes by id ("G1:c:37,4"…).</summary>
        public List<string> flags = new();
        /// <summary>Rooms visited (for the map).</summary>
        public List<string> visited = new();
        /// <summary>Esquirlas de memoria collected (the story collectible; key "FRAGMENTO" and this field keep their
        /// old names so saves and rooms keep working, economia-y-mejoras.md § 11.2).</summary>
        public int fragments;
        /// <summary>Vetas found (ids from Assets/Nucleo/Data/vetas.json).</summary>
        public List<string> ownedVetas = new();
        /// <summary>Vetas set into the giant's cracks (changed only while resting).</summary>
        public List<string> equippedVetas = new();
        /// <summary>Cracks opened by other means than fragments.</summary>
        public int extraSlots;
        /// <summary>Seconds played in this save.</summary>
        public float playTime;
        /// <summary>Current and max health (hearts).</summary>
        public int health = 5, maxHealth = 5;
        /// <summary>Heart stones collected (piedras-de-corazon.md) and hearts they already added to maxHealth; kept in
        /// line by <see cref="HeartStones.Reconcile"/>.</summary>
        public int heartStones, heartStoneHearts;
        /// <summary>Amber carried (economia-y-mejoras.md § 2); rules in <see cref="Amber"/>.</summary>
        public int amber;
        /// <summary>The chunk of the golem left where it fell, with the amber it carried (§ 11.1): room ("" = none),
        /// room-space position (feet) and amount. Rules in <see cref="Amber.Die"/> / <see cref="Amber.Recover"/>.</summary>
        public string amberChunkRoom = "";
        /// <summary>Chunk position (room space, feet).</summary>
        public float amberChunkX, amberChunkY;
        /// <summary>Amber inside the chunk.</summary>
        public int amberChunkAmount;
        /// <summary>The friend's shop (economia-y-mejoras.md § 3): one entry per purchase, by item id (tienda.json).</summary>
        public List<string> shopBought = new();
        /// <summary>Núcleos de guardián held, not traded yet (§ 11.3); rules in <see cref="GuardianCores"/>.</summary>
        public int guardianCores;
        /// <summary>Boss flags ("G11:boss") whose core was already given.</summary>
        public List<string> coreBosses = new();
        /// <summary>Levels of Nudillos de magma (strength) and Coraza de basalto (defence), § 11.3.</summary>
        public int knuckleLevel, carapaceLevel;
        /// <summary>Free map markers the player placed (economia-y-mejoras.md § 6); rules in <see cref="MapMarkers"/>.
        /// Saves from before markers load with none (<see cref="FromJson"/>).</summary>
        public List<MapMarker> markers = new();
        /// <summary>Times the golem died in this save (design/sistemas/logros.md: "sin morir"); whole only in saves with
        /// <see cref="Achievements.TrackedFlag"/>, older ones load with 0.</summary>
        public int deaths;
        /// <summary>Rests at an altar in this save: the world's "day" that a clean room grows with (mundo-vivo.md A.2).</summary>
        public int rests;
        /// <summary>Version of <see cref="roomLife"/> (<see cref="LivingWorld.Version"/>); a save without the field loads
        /// as 0 and is migrated (<see cref="LivingWorld.Migrate"/>).</summary>
        public int lifeVersion = LivingWorld.Version;
        /// <summary>Per room found clean: when (in rests) and the last level shown (mundo-vivo.md A.4).</summary>
        public List<LivingRoomMark> roomLife = new();
        /// <summary>Room and room-space position of the last save stone.</summary>
        public string saveRoom = "G1";
        /// <summary>Save position (room space, feet).</summary>
        public float saveX = 3f, saveY = 3f;

        /// <summary>True if <paramref name="key"/> is held.</summary>
        public bool Has(string key) => keys.Contains(key);
        /// <summary>Adds a key; returns false if it was already held.</summary>
        public bool Give(string key)
        {
            if (key == "FRAGMENTO") { fragments++; return true; }
            // Raw count only: the rule (cap, new heart) is HeartStones.Collect / Reconcile, which need the config.
            if (key == HeartStones.Key) { heartStones++; return true; }
            if (keys.Contains(key)) return false;
            keys.Add(key); return true;
        }
        /// <summary>True if a world flag is set.</summary>
        public bool Flag(string id) => flags.Contains(id);
        /// <summary>Sets a world flag.</summary>
        public void SetFlag(string id) { if (!flags.Contains(id)) flags.Add(id); }
        /// <summary>Marks a room visited.</summary>
        public void Visit(string room) { if (!visited.Contains(room)) visited.Add(room); }

        /// <summary>Abilities implied by the keys held.</summary>
        public GiantAbilities Abilities =>
            (Has("PURIFICAR") ? GiantAbilities.Purify : 0) | (Has("LIANAS") ? GiantAbilities.Climb : 0) | (Has("ESQUIVE") || Has("FUERZA") ? GiantAbilities.Ram : 0)
            | (Has("FUERZA") ? GiantAbilities.Break : 0) // roadmap 0ab: ESQUIVE (G11) dashes, FUERZA (L8) also breaks
            | (Has("PISOTON") ? GiantAbilities.Stomp : 0) // pisoton.md: obtained in B8
            | (Has("TREPAR") ? GiantAbilities.WallJump : 0); // wall jump: mundo C, Torre del viento (K6)

        /// <summary>Roadmap 0ab (2026-12-07): the dash split from the wall-breaking. A save from before holds FUERZA (the old
        /// embestida) or beat G11 (whose altar now gives ESQUIVE): it also gets ESQUIVE. Returns true if it changed.</summary>
        public bool MigrateDash() => !Has("ESQUIVE") && (Has("FUERZA") || Flag("G11:boss")) && Give("ESQUIVE");

        /// <summary>Applies damage; returns true if this killed.</summary>
        public bool Damage(int amount) { health = Math.Max(0, health - amount); return health == 0; }
        /// <summary>Full health.</summary>
        public void Heal() => health = maxHealth;

        /// <summary>JSON text.</summary>
        public string ToJson() => JsonUtility.ToJson(this, true);
        /// <summary>Parses JSON text (a fresh state on null/empty).</summary>
        public static GameState FromJson(string json)
        {
            var s = string.IsNullOrEmpty(json) ? new GameState() : JsonUtility.FromJson<GameState>(json);
            s.markers ??= new List<MapMarker>();
            s.roomLife ??= new List<LivingRoomMark>();
            // A save written before part A has no "lifeVersion": whatever the initialiser left, it needs the migration.
            if (!string.IsNullOrEmpty(json) && !json.Contains("\"lifeVersion\"")) s.lifeVersion = 0;
            if (!string.IsNullOrEmpty(json)) s.MigrateDash();
            return s;
        }
    }
}
