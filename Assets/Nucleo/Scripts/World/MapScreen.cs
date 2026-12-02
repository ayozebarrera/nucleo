using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The map and progress overlay (M / Tab; Q/E or LB/RB switch pages). Map: visited rooms drawn with their real
    /// shape, rooms seen through a door but not entered as dim outlines, things still blocking the way marked with the
    /// colour of what removes them, rest altars, and where the giant is. Progress: abilities, memories, fragments,
    /// vetas. No words explain the blockers: the legend only names colours of things the player has already met.
    /// </summary>
    public sealed class MapScreen
    {
        /// <summary>0 map, 1 progress.</summary>
        public int Page;

        readonly Dictionary<string, Texture2D> shapes = new();
        GUIStyle big, small, body;

        static readonly (char ch, string color, string label)[] Blockers =
        {
            ('c', "d055c9", "Costra"), ('D', "6b2d78", "Corrupción profunda"), ('F', "a99f8f", "Muro reforzado"),
            ('k', "d97a3e", "Muro agrietado"), ('w', "4a2156", "Agua turbia"), ('M', "f2d27a", "Trampilla"),
        };

        /// <summary>Abilities in the order the player meets them, with what they do.</summary>
        static readonly (string key, string name, string how)[] Abilities =
        {
            ("PURIFICAR", "Purificar", "Mantén K y suelta: devuelve la vida a lo que toca la onda."),
            ("LIANAS", "Lianas", "W/S para trepar por las lianas que han vuelto."),
            ("LEER", "Glifos", "Puedes leer las inscripciones antiguas."),
            ("FUERZA", "Embestida", "L o Mayús: rompe los muros reforzados."),
            ("CARGA", "Purificación profunda", "Una carga completa deshace la corrupción profunda."),
            ("SETAS", "Setas", "Las setas del bosque vuelven a impulsarte."),
        };

        static readonly (string key, string text)[] Memories =
        {
            ("MEMORIA_1", "Una ciudad de piedra, muy abajo…"),
        };

        /// <summary>Draws the overlay.</summary>
        public void Draw(ZoneDef zone, GameState state, string currentRoom, Vector2 giantLocal, bool secrets = false)
        {
            big ??= new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            body ??= new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            GUI.color = new Color(0.02f, 0.05f, 0.06f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            // Page tabs.
            string[] tabs = { "Mapa", "Progreso" };
            for (int i = 0; i < tabs.Length; i++)
            {
                GUI.color = i == Page ? NucleoPalette.Hex("f5b45c") : new Color(1, 1, 1, 0.45f);
                GUI.Label(new Rect(Screen.width / 2f - 200 + i * 200, 24, 200, 40), tabs[i], big);
            }
            GUI.color = new Color(1, 1, 1, 0.5f);
            GUI.Label(new Rect(0, Screen.height - 44, Screen.width, 30), "Q / E cambiar   ·   M / Tab cerrar", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            GUI.color = Color.white;
            if (Page == 0) DrawMap(zone, state, currentRoom, giantLocal, secrets); else DrawProgress(state);
        }

        void DrawMap(ZoneDef zone, GameState state, string currentRoom, Vector2 giantLocal, bool secrets)
        {
            var byId = new Dictionary<string, RoomDef>();
            foreach (var r in zone.rooms) byId[r.id] = r;
            // Seen: any room behind a door of a visited room.
            var seen = new HashSet<string>();
            foreach (var r in zone.rooms)
                if (state.visited.Contains(r.id) && r.exits != null)
                    foreach (var e in r.exits) if (byId.ContainsKey(e.to)) seen.Add(e.to);

            // Fit the map: bounds of everything visible.
            const float ux = 190f, uy = 120f, us = 2.6f;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var r in zone.rooms)
            {
                if (!state.visited.Contains(r.id) && !seen.Contains(r.id)) continue;
                minX = Mathf.Min(minX, r.mapX * ux); minY = Mathf.Min(minY, r.mapY * uy);
                maxX = Mathf.Max(maxX, r.mapX * ux + r.grid[0].Length * us); maxY = Mathf.Max(maxY, r.mapY * uy + r.grid.Length * us);
            }
            if (minX > maxX) return;
            float zoom = Mathf.Min(2.2f, Mathf.Min(Screen.width * 0.8f / (maxX - minX), Screen.height * 0.62f / (maxY - minY)));
            float sx = ux * zoom, sy = uy * zoom, s = us * zoom;
            float ox = (Screen.width - (maxX - minX) * zoom) / 2f - minX * zoom, oy = (Screen.height - (maxY - minY) * zoom) / 2f - minY * zoom + 10f;
            Rect RoomRect(RoomDef r) => new(ox + r.mapX * sx, oy + r.mapY * sy, r.grid[0].Length * s, r.grid.Length * s);
            Vector2 DoorPoint(RoomDef r, string door)
            {
                var rr = RoomRect(r);
                for (int y = 0; y < r.grid.Length; y++)
                {
                    int x = r.grid[y].IndexOf(door[0]);
                    if (x >= 0) return new Vector2(rr.x + (x + 0.5f) * s, rr.y + (y + 0.5f) * s);
                }
                return rr.center;
            }
            // Passages between rooms: from each visited room's doors to the room behind them.
            GUI.color = new Color(0.55f, 0.75f, 0.72f, 0.5f);
            foreach (var r in zone.rooms)
                if (state.visited.Contains(r.id) && r.exits != null)
                    foreach (var e in r.exits)
                        if (byId.TryGetValue(e.to, out var t)) Line(DoorPoint(r, e.door), DoorPoint(t, e.toDoor), 2f);
            GUI.color = Color.white;

            foreach (var r in zone.rooms)
            {
                bool visited = state.visited.Contains(r.id);
                if (!visited && !seen.Contains(r.id)) continue;
                var rect = RoomRect(r);
                if (!visited)
                {
                    // Dim outline only: you know something is there.
                    GUI.color = new Color(0.55f, 0.75f, 0.72f, 0.35f);
                    Frame(rect, 2f);
                    continue;
                }
                GUI.color = r.id == currentRoom ? NucleoPalette.Hex("9fe0cf") : NucleoPalette.Hex("5fb3a3");
                GUI.DrawTexture(rect, Shape(r));
                GUI.color = Color.white;
                GUI.Label(new Rect(rect.x, rect.y - 22, 300, 22), r.name, small);

                var grid = new RoomGrid(r.grid);
                Rect Cell(Rect cells) => new(rect.x + cells.xMin * s, rect.y + (grid.H - cells.yMax) * s, cells.width * s, cells.height * s);
                foreach (var b in Blockers)
                    foreach (var cells in grid.Groups(b.ch))
                    {
                        string id = b.ch == 'M' ? "mech:G2-G8" : $"{r.id}:{b.ch}:{cells[0].x},{cells[0].y}";
                        if (state.Flag(id)) continue;
                        GUI.color = NucleoPalette.Hex(b.color);
                        GUI.DrawTexture(Cell(RoomGrid.Bounds(cells)), Texture2D.whiteTexture);
                    }
                // Rest altars: a warm diamond.
                foreach (var cells in grid.Groups('S'))
                {
                    var c = Cell(RoomGrid.Bounds(cells)).center;
                    Diamond(c, 6f, NucleoPalette.Hex("f5b45c"));
                }
                // Veta Eco hondo: altars not yet taken show as small amber points.
                if (secrets)
                    foreach (var cells in grid.Groups('K'))
                        if (!state.Flag($"{r.id}:K:{cells[0].x},{cells[0].y}")) Diamond(Cell(RoomGrid.Bounds(cells)).center, 4f, NucleoPalette.Hex("f2d27a"));
                // Boss still there.
                if (r.boss && !state.Flag(r.id + ":boss"))
                    foreach (var cells in grid.Groups('B')) Diamond(Cell(RoomGrid.Bounds(cells)).center, 8f, NucleoPalette.Hex("d055c9"));
                // The giant.
                if (r.id == currentRoom && Mathf.Repeat(Time.unscaledTime, 1f) < 0.7f)
                {
                    GUI.color = NucleoPalette.Hex("fffbe3");
                    GUI.DrawTexture(new Rect(rect.x + giantLocal.x * s - 5, rect.y + (grid.H - giantLocal.y - 1.5f) * s - 5, 10, 10), Texture2D.whiteTexture);
                }
            }
            // Legend: only the blockers the player has met somewhere on a visited room.
            float lx = 40, ly = Screen.height - 110;
            foreach (var b in Blockers)
            {
                bool met = false;
                foreach (var r in zone.rooms) if (state.visited.Contains(r.id) && System.Array.Exists(r.grid, row => row.IndexOf(b.ch) >= 0)) { met = true; break; }
                if (!met) continue;
                GUI.color = NucleoPalette.Hex(b.color); GUI.DrawTexture(new Rect(lx, ly + 6, 14, 14), Texture2D.whiteTexture);
                GUI.color = new Color(1, 1, 1, 0.8f); GUI.Label(new Rect(lx + 20, ly, 220, 26), b.label, small);
                lx += 230;
            }
            GUI.color = Color.white;
            GUI.Label(new Rect(0, 70, Screen.width, 30), zone.name, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }

        void DrawProgress(GameState state)
        {
            float x = Screen.width * 0.18f, w = Screen.width * 0.64f, y = 110f;
            GUI.color = NucleoPalette.Hex("f5b45c"); GUI.Label(new Rect(x, y, w, 30), "Lo que has recuperado", small); y += 34;
            foreach (var a in Abilities)
            {
                bool has = state.Has(a.key);
                GUI.color = has ? Color.white : new Color(1, 1, 1, 0.25f);
                Diamond(new Vector2(x + 8, y + 14), 6f, has ? NucleoPalette.Hex("4fd0c4") : new Color(1, 1, 1, 0.2f));
                GUI.color = has ? Color.white : new Color(1, 1, 1, 0.25f);
                GUI.Label(new Rect(x + 26, y, w, 28), has ? $"{a.name}  —  {a.how}" : "· · ·", body);
                y += 34;
            }
            y += 16;
            GUI.color = NucleoPalette.Hex("f5b45c"); GUI.Label(new Rect(x, y, w, 30), "Recuerdos", small); y += 34;
            int mem = 0;
            foreach (var m in Memories)
                if (state.Has(m.key)) { GUI.color = Color.white; GUI.Label(new Rect(x + 26, y, w, 28), m.text, body); y += 32; mem++; }
            if (mem == 0) { GUI.color = new Color(1, 1, 1, 0.3f); GUI.Label(new Rect(x + 26, y, w, 28), "· · ·", body); y += 32; }
            y += 16;
            GUI.color = NucleoPalette.Hex("f5b45c"); GUI.Label(new Rect(x, y, w, 30), "Núcleo", small); y += 34;
            for (int i = 0; i < 7; i++) Diamond(new Vector2(x + 14 + i * 34, y + 14), 9f, i < state.fragments ? NucleoPalette.Hex("f5b45c") : new Color(1, 1, 1, 0.15f));
            y += 44;
            GUI.color = NucleoPalette.Hex("f5b45c"); GUI.Label(new Rect(x, y, w, 30), "Vetas", small); y += 34;
            GUI.color = new Color(1, 1, 1, 0.7f);
            string eq = state.equippedVetas != null && state.equippedVetas.Count > 0 ? string.Join("  ·  ", state.equippedVetas) : "Ninguna. Se cambian en un altar, descansando.";
            GUI.Label(new Rect(x + 26, y, w, 28), eq, body);
            GUI.color = Color.white;
        }

        static void Diamond(Vector2 c, float r, Color col)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, c);
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), Texture2D.whiteTexture);
            GUI.matrix = m;
            GUI.color = Color.white;
        }

        static void Line(Vector2 a, Vector2 b, float t)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 1f) return;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.DrawTexture(new Rect(a.x, a.y - t / 2f, len, t), Texture2D.whiteTexture);
            GUI.matrix = m;
        }

        static void Frame(Rect r, float t)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
        }

        // The room's walkable space as a white mask (rock transparent), with a darker rim so shapes read.
        Texture2D Shape(RoomDef r)
        {
            if (shapes.TryGetValue(r.id, out var t)) return t;
            int w = r.grid[0].Length, h = r.grid.Length;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = r.grid[h - 1 - y][x];
                    bool air = c != '#';
                    bool rim = air && (x == 0 || y == 0 || x == w - 1 || y == h - 1 || r.grid[h - 1 - y][x - 1] == '#' || r.grid[h - 1 - y][x + 1] == '#' || r.grid[h - y][x] == '#' || r.grid[h - 2 - y][x] == '#');
                    px[y * w + x] = air ? (rim ? new Color32(255, 255, 255, 255) : new Color32(200, 200, 200, 150)) : new Color32(0, 0, 0, 0);
                }
            t.SetPixels32(px); t.Apply();
            shapes[r.id] = t;
            return t;
        }
    }
}
