using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>What a tile of the inventory page stands for.</summary>
    public enum InvKind
    {
        /// <summary>A veta set in one of the golem's cracks.</summary>
        Veta,
        /// <summary>An open crack with nothing in it.</summary>
        FreeSlot,
        /// <summary>A crack not opened yet.</summary>
        LockedSlot,
        /// <summary>Nudillos de magma (count = level, of = top level).</summary>
        Knuckles,
        /// <summary>Coraza de basalto (count = level, of = top level).</summary>
        Carapace,
        /// <summary>The amber carried (count).</summary>
        Amber,
        /// <summary>Guardians' cores not yet spent (count).</summary>
        Cores,
        /// <summary>A power (a key of abilities.json, or AGUA).</summary>
        Ability,
        /// <summary>A thing carried for someone (inscription, light stone, seed, compass).</summary>
        KeyItem,
        /// <summary>A memory (MEMORIA_n).</summary>
        Memory,
        /// <summary>The memory tablet: count esquirlas of <c>of</c>.</summary>
        Shards,
        /// <summary>The heart being formed: count loose stones of <c>of</c> per heart.</summary>
        HeartStones,
        /// <summary>A guardian of the world (id = its room): healed or still standing.</summary>
        Guardian,
        /// <summary>A trace of history (mundo-vivo.md B.4): one of the villagers' lost objects (id = its key), or the
        /// count of slabs read or echoes seen (id "losas" / "ecos", count of of).</summary>
        Trace,
    }

    /// <summary>One selectable tile of the inventory page.</summary>
    public sealed class InvTile
    {
        /// <summary>What it stands for.</summary>
        public InvKind kind;
        /// <summary>The key or veta id (empty for the fixed tiles).</summary>
        public string id = "";
        /// <summary>Name of its sprite in the UI sprite data.</summary>
        public string icon = "";
        /// <summary>Base of its text keys: <c>textKey + ".name"</c> and <c>textKey + ".desc"</c>.</summary>
        public string textKey = "";
        /// <summary>A name that comes from the data instead of the text tables (a guardian's room), or null.</summary>
        public string label;
        /// <summary>False: not found yet (a dark carved silhouette, no name).</summary>
        public bool owned = true;
        /// <summary>A count and its total (level and top level, pieces and whole), when the tile has one.</summary>
        public int count, of;
        /// <summary>Where it is drawn, on the 640x360 grid (set by <see cref="Inventory.Layout"/>).</summary>
        public Rect rect;
    }

    /// <summary>What the inventory page needs to know (all read, nothing changed).</summary>
    public sealed class InventoryInput
    {
        /// <summary>The save.</summary>
        public GameState state = new();
        /// <summary>Powers, key items and memories in the order shown (mapa-progreso.json).</summary>
        public MapProgressDef progress = new();
        /// <summary>Cracks open, cracks taken by the vetas set, and the most there can be.</summary>
        public int slots = 3, usedSlots, maxSlots = 7;
        /// <summary>Top levels of the nudillos and the coraza.</summary>
        public int knuckleMax = 4, carapaceMax = 4;
        /// <summary>Loose heart stones and how many make a heart.</summary>
        public int looseStones, stonesPerHeart = 3;
        /// <summary>Esquirlas de memoria in the whole world.</summary>
        public int shardTotal;
        /// <summary>The guardians' rooms (id and name), in world order.</summary>
        public List<(string id, string name)> bosses = new();
        /// <summary>The traces of history (mundo-vivo.md B.4): the lost objects' keys in order, and the slabs read and
        /// echoes seen of their totals. No objects and no totals: no row.</summary>
        public List<string> traceObjects = new();
        /// <summary>Slabs read with LEER and echoes seen, each of its total.</summary>
        public int slabsRead, slabTotal, echoesSeen, echoTotal;
    }

    /// <summary>
    /// The inventory page of the map screen as pure rules: which tiles there are (<see cref="Build"/>), where each one
    /// sits (<see cref="Layout"/>: the golem and what it wears on the left, the grid of things found in the middle),
    /// and how the cursor moves between them (<see cref="Move"/>). <c>Nucleo.World.InventoryPage</c> draws them.
    /// </summary>
    public static class Inventory
    {
        /// <summary>The story collectible's key.</summary>
        public const string ShardKey = "FRAGMENTO";
        /// <summary>Tile sizes (game px): the grid's tiles and the smaller ones round the golem.</summary>
        public const int TileSize = 26, SlotTile = 22, Gap = 5;
        /// <summary>Size of the golem's picture (baked from the golem's model by tools/art/golem-retrato.sh, outline
        /// included) and of the memory tablet (game px), as in ui-sprites.txt.</summary>
        public const int GolemW = 99, GolemH = 89, TabletSize = 43;
        /// <summary>Radii of the arch the cracks sit on, round the golem.</summary>
        public const float ArcRx = 80f, ArcRy = 70f;

        /// <summary>Esquirlas de memoria there are to find in <paramref name="zones"/> (room altars and gifts).</summary>
        public static int ShardTotal(IEnumerable<ZoneDef> zones)
        {
            int n = 0;
            if (zones == null) return 0;
            foreach (var z in zones)
            {
                if (z?.rooms == null) continue;
                foreach (var r in z.rooms)
                {
                    if (r == null) continue;
                    foreach (var k in r.gives ?? Array.Empty<string>()) if (k == ShardKey) n++;
                    foreach (var g in r.gifts ?? Array.Empty<GiftDef>())
                        foreach (var k in g?.gives ?? Array.Empty<string>()) if (k == ShardKey) n++;
                }
            }
            return n;
        }

        /// <summary>The tiles of the page, in reading order: the cracks (vetas set, free cracks, closed cracks), the
        /// nudillos and the coraza, the amber and the cores; then the powers, the key items, the memory tablet, the
        /// memories, the heart being formed and the guardians.</summary>
        public static List<InvTile> Build(InventoryInput i)
        {
            var t = new List<InvTile>();
            var s = i.state ?? new GameState();
            int max = Math.Max(i.maxSlots, i.slots), room = max;
            foreach (var id in s.equippedVetas ?? new List<string>())
            {
                if (room <= 0) break;
                t.Add(new InvTile { kind = InvKind.Veta, id = id, icon = "veta_" + id, textKey = "veta." + id }); room--;
            }
            for (int k = 0; k < i.slots - i.usedSlots && room > 0; k++, room--)
                t.Add(new InvTile { kind = InvKind.FreeSlot, icon = "slot_free", textKey = "inv.slot_free" });
            for (int k = 0; k < max - i.slots && room > 0; k++, room--)
                t.Add(new InvTile { kind = InvKind.LockedSlot, icon = "crack_slot", textKey = "inv.slot_locked", owned = false });
            t.Add(new InvTile { kind = InvKind.Knuckles, icon = "knuckles", textKey = "inv.nudillos", owned = s.knuckleLevel > 0, count = Math.Max(0, s.knuckleLevel), of = i.knuckleMax });
            t.Add(new InvTile { kind = InvKind.Carapace, icon = "carapace", textKey = "inv.coraza", owned = s.carapaceLevel > 0, count = Math.Max(0, s.carapaceLevel), of = i.carapaceMax });
            t.Add(new InvTile { kind = InvKind.Amber, icon = "amber_pile", textKey = "inv.ambar", count = Math.Max(0, s.amber) });
            t.Add(new InvTile { kind = InvKind.Cores, icon = "core_guardian", textKey = "inv.nucleos", owned = s.guardianCores > 0, count = Math.Max(0, s.guardianCores) });
            var p = i.progress ?? new MapProgressDef();
            foreach (var a in p.abilities ?? Array.Empty<ProgressAbility>())
                if (a != null && !string.IsNullOrEmpty(a.key))
                    t.Add(new InvTile { kind = InvKind.Ability, id = a.key, icon = a.key, textKey = "inv.power." + a.key, owned = s.Has(a.key) });
            foreach (var k in p.keyItems ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(k))
                    t.Add(new InvTile { kind = InvKind.KeyItem, id = k, icon = k, textKey = "inv.item." + k, owned = s.Has(k) });
            int total = Math.Max(i.shardTotal, Math.Max(0, s.fragments));
            t.Add(new InvTile { kind = InvKind.Shards, icon = "tablet", textKey = "inv.esquirlas", owned = s.fragments > 0, count = Math.Max(0, s.fragments), of = total });
            foreach (var m in p.memories ?? Array.Empty<ProgressMemory>())
                if (m != null && !string.IsNullOrEmpty(m.key))
                    t.Add(new InvTile { kind = InvKind.Memory, id = m.key, icon = m.key, textKey = "inv.memory." + m.key, owned = s.Has(m.key) });
            t.Add(new InvTile { kind = InvKind.HeartStones, icon = "heart_stone", textKey = "inv.piedras", owned = i.looseStones > 0 || s.heartStones > 0, count = Math.Max(0, i.looseStones), of = Math.Max(1, i.stonesPerHeart) });
            foreach (var (id, name) in i.bosses ?? new List<(string, string)>())
                t.Add(new InvTile { kind = InvKind.Guardian, id = id, label = name, icon = "core_guardian", textKey = "inv.guardian", owned = s.Flag(id + GuardianCores.BossSuffix) });
            foreach (var k in i.traceObjects ?? new List<string>())
                if (!string.IsNullOrEmpty(k)) t.Add(new InvTile { kind = InvKind.Trace, id = k, icon = k, textKey = "inv.item." + k, owned = s.Has(k) });
            if (i.slabTotal > 0) t.Add(new InvTile { kind = InvKind.Trace, id = "losas", icon = "rastro_losa", textKey = "inv.rastro.losas", owned = i.slabsRead > 0, count = i.slabsRead, of = i.slabTotal });
            if (i.echoTotal > 0) t.Add(new InvTile { kind = InvKind.Trace, id = "ecos", icon = "rastro_eco", textKey = "inv.rastro.ecos", owned = i.echoesSeen > 0, count = i.echoesSeen, of = i.echoTotal });
            return t;
        }

        /// <summary>The rooms of <paramref name="zones"/> that hold a guardian (id and name), in order.</summary>
        public static List<(string id, string name)> BossRooms(IEnumerable<ZoneDef> zones)
        {
            var list = new List<(string, string)>();
            if (zones == null) return list;
            foreach (var z in zones)
                foreach (var r in z?.rooms ?? Array.Empty<RoomDef>())
                    if (r != null && r.boss) list.Add((r.id, r.name));
            return list;
        }

        /// <summary>Centre of the golem's picture inside <paramref name="panel"/>.</summary>
        public static Vector2 GolemCentre(Rect panel) => new(panel.x + 106, panel.y + 143);

        /// <summary>Top-left of the golem's picture inside <paramref name="panel"/> (where PixelUi.IconCentered puts it).</summary>
        public static Vector2 GolemTopLeft(Rect panel)
        {
            var c = GolemCentre(panel);
            return new Vector2(Mathf.Round(c.x - GolemW / 2f), Mathf.Round(c.y - GolemH / 2f));
        }

        /// <summary>Screen points of the golem's cracks inside <paramref name="panel"/>: the picture's crack
        /// <paramref name="anchors"/> (drawing pixels of the <c>golem_cracks</c> map, before the 1 px outline), in the
        /// order of the arch's slots, so crack k is where the veta of slot k sits.</summary>
        public static List<Vector2> CrackPoints(Rect panel, IReadOnlyList<Vector2Int> anchors)
        {
            var o = GolemTopLeft(panel);
            var list = new List<Vector2>();
            if (anchors != null) foreach (var a in anchors) list.Add(new Vector2(o.x + a.x + 1, o.y + a.y + 1));
            return list;
        }

        /// <summary>The x of the two carved lines that part the three columns of <paramref name="panel"/>.</summary>
        public static (float left, float right) Dividers(Rect panel) => (panel.x + 204, panel.x + 444);

        /// <summary><paramref name="n"/> points evenly along an arch round <paramref name="centre"/>: from the lower
        /// left, over the top, to the lower right (screen space, y down). One point sits at the very top when n is odd.</summary>
        public static Vector2[] Arc(int n, Vector2 centre, float rx, float ry)
        {
            var pts = new Vector2[Math.Max(0, n)];
            const float from = 205f, to = -25f; // degrees, counter-clockwise from the right, y up
            for (int k = 0; k < n; k++)
            {
                float a = (n == 1 ? 90f : from + (to - from) * k / (n - 1)) * Mathf.Deg2Rad;
                pts[k] = new Vector2(Mathf.Round(centre.x + rx * Mathf.Cos(a)), Mathf.Round(centre.y - ry * Mathf.Sin(a)));
            }
            return pts;
        }

        /// <summary>Powers per row in the middle column: 6, so the 11 powers (ESQUIVE split from FUERZA, roadmap 0ab) keep
        /// to two rows and the bands under them stay inside the panel.</summary>
        public const int PowersPerRow = 6;

        /// <summary>Top of the middle band (key items, tablet, memories) for <paramref name="powerRows"/> rows of powers.</summary>
        public static float BandY(Rect panel, int powerRows) => panel.y + 58 + Math.Max(2, powerRows) * (TileSize + Gap) + 22;

        static Rect Around(Vector2 c, int size) => new(Mathf.Round(c.x - size / 2f), Mathf.Round(c.y - size / 2f), size, size);

        /// <summary>Gives every tile its place inside <paramref name="panel"/> (the map screen's panel, 608x328 on the
        /// game grid): the cracks on an arch round the golem, the nudillos and the coraza under its fists, the amber
        /// and the cores at the foot of the left column; in the middle the powers in rows of <see cref="PowersPerRow"/>, then the key items
        /// (2x2), the tablet and the memories (2x2) side by side, and under them the heart being formed and the guardians.</summary>
        public static void Layout(List<InvTile> tiles, Rect panel)
        {
            var golem = GolemCentre(panel);
            var (divL, divR) = Dividers(panel);
            float midX = Mathf.Round((divL + divR) / 2f);
            int cracks = 0, powers = 0, items = 0, memories = 0, guards = 0, traces = 0;
            foreach (var t in tiles)
            {
                if (t.kind is InvKind.Veta or InvKind.FreeSlot or InvKind.LockedSlot) cracks++;
                else if (t.kind == InvKind.Ability) powers++;
                else if (t.kind == InvKind.Guardian) guards++;
                else if (t.kind == InvKind.Trace) traces++;
            }
            var arc = Arc(cracks, golem, ArcRx, ArcRy);
            int perRow = PowersPerRow, rows = (powers + perRow - 1) / perRow, step = TileSize + Gap;
            float powersY = panel.y + 58, bandY = BandY(panel, rows);
            int ci = 0, pi = 0, gi = 0, ti = 0;
            // the traces' row (mundo-vivo.md B.4): under the heart and the guardians, centred in the middle column
            float gx0Row = divL + 14 + TileSize + 16; int gperLine = Math.Max(1, (int)((divR - 12 - gx0Row + 3) / (SlotTile + 3)));
            int guardLines = Math.Max(1, (guards + gperLine - 1) / gperLine);
            float traceY = bandY + 2 * step + 34 + guardLines * (SlotTile + 3) + 8, traceX0 = Mathf.Round(midX - (traces * step - Gap) / 2f);
            foreach (var t in tiles)
            {
                switch (t.kind)
                {
                    case InvKind.Veta: case InvKind.FreeSlot: case InvKind.LockedSlot:
                        t.rect = Around(arc[ci++], SlotTile); break;
                    case InvKind.Knuckles: t.rect = new Rect(golem.x - 58, panel.y + 206, TileSize, TileSize); break;
                    case InvKind.Carapace: t.rect = new Rect(golem.x + 32, panel.y + 206, TileSize, TileSize); break;
                    case InvKind.Amber: t.rect = new Rect(panel.x + 26, panel.y + 266, TileSize, TileSize); break;
                    case InvKind.Cores: t.rect = new Rect(golem.x + 12, panel.y + 266, TileSize, TileSize); break;
                    case InvKind.Ability:
                    {
                        int row = pi / perRow, col = pi % perRow, inRow = Math.Min(perRow, powers - row * perRow);
                        float x0 = Mathf.Round(midX - (inRow * step - Gap) / 2f);
                        t.rect = new Rect(x0 + col * step, powersY + row * step, TileSize, TileSize); pi++; break;
                    }
                    case InvKind.KeyItem:
                        t.rect = new Rect(divL + 14 + items % 2 * step, bandY + items / 2 * step, TileSize, TileSize); items++; break;
                    case InvKind.Memory:
                        t.rect = new Rect(divR - 14 - 2 * step + Gap + memories % 2 * step, bandY + memories / 2 * step, TileSize, TileSize); memories++; break;
                    case InvKind.Shards:
                        t.rect = Around(new Vector2(midX, bandY + (2 * step - Gap) / 2f), TabletSize + 6); break;
                    case InvKind.HeartStones:
                        t.rect = new Rect(divL + 14, bandY + 2 * step + 32, TileSize, TileSize); break;
                    case InvKind.Guardian:
                    {
                        // A row of small tiles right of the heart, wrapping if the world ever holds more than fit.
                        float gx0 = divL + 14 + TileSize + 16; int gstep = SlotTile + 3, perLine = Math.Max(1, (int)((divR - 12 - gx0 + 3) / gstep));
                        t.rect = new Rect(gx0 + gi % perLine * gstep, bandY + 2 * step + 34 + gi / perLine * gstep, SlotTile, SlotTile); gi++; break;
                    }
                    case InvKind.Trace:
                        t.rect = new Rect(traceX0 + ti * step, traceY, TileSize, TileSize); ti++; break;
                }
            }
        }

        /// <summary>The tile the cursor goes to from <paramref name="current"/> when pushed (<paramref name="dx"/>,
        /// <paramref name="dy"/>) (screen space: y down): the nearest one whose centre lies that way, straight ahead
        /// preferred to sideways; <paramref name="current"/> itself when there is none.</summary>
        public static int Move(IReadOnlyList<InvTile> tiles, int current, int dx, int dy)
        {
            if (tiles == null || tiles.Count == 0) return 0;
            current = Mathf.Clamp(current, 0, tiles.Count - 1);
            if (dx == 0 && dy == 0) return current;
            var from = tiles[current].rect.center;
            var dir = new Vector2(dx, dy).normalized;
            int best = current; float bestScore = float.MaxValue;
            for (int k = 0; k < tiles.Count; k++)
            {
                if (k == current) continue;
                var v = tiles[k].rect.center - from;
                float along = Vector2.Dot(v, dir), side = Mathf.Abs(v.x * dir.y - v.y * dir.x);
                if (along < 4f || side > along * 2.5f) continue; // behind, or far more sideways than ahead
                float score = along + 2f * side;
                if (score < bestScore) { bestScore = score; best = k; }
            }
            return best;
        }

        /// <summary>The cursor in a plain grid of <paramref name="n"/> tiles, <paramref name="cols"/> to a row (the
        /// workshop): left and right step one tile and stop at the ends of the list, up and down change row keeping
        /// the column; a short last row takes its last tile.</summary>
        public static int GridMove(int sel, int n, int cols, int dx, int dy)
        {
            if (n <= 0) return 0;
            cols = Math.Max(1, cols); sel = Mathf.Clamp(sel, 0, n - 1);
            if (dx != 0) sel = Mathf.Clamp(sel + Math.Sign(dx), 0, n - 1);
            if (dy != 0)
            {
                int row = sel / cols + Math.Sign(dy), rows = (n + cols - 1) / cols;
                if (row >= 0 && row < rows) sel = Math.Min(n - 1, row * cols + sel % cols);
            }
            return sel;
        }

        /// <summary>The first tile of <paramref name="kind"/> (and <paramref name="id"/>, when given), or -1.</summary>
        public static int Find(IReadOnlyList<InvTile> tiles, InvKind kind, string id = null)
        {
            for (int k = 0; k < tiles.Count; k++) if (tiles[k].kind == kind && (id == null || tiles[k].id == id)) return k;
            return -1;
        }
    }
}
