using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The root network screen (design/sistemas/red-raices.md): opened from the altar screen (Q / LB / RB) while resting
    /// at a connected altar. A small world map in the map's language: the rooms already visited as dim blocks, every
    /// connected altar as a rooted flame, the golem's altar with its head, healthy roots running from it to each
    /// destination. Arrows choose, J travels, Q goes back to the vetas, E / Space / Esc close. Only the chosen altar has
    /// words: its zone and its room.
    /// </summary>
    public sealed class RootScreen
    {
        /// <summary>What the player did this frame.</summary>
        public enum Result { None, Close, Back, Travel }

        /// <summary>True while shown.</summary>
        public bool Open { get; private set; }

        /// <summary>The chosen destination (valid after <see cref="Result.Travel"/>).</summary>
        public RootAltarDef Chosen => sel >= 0 && sel < dests.Count ? dests[sel] : null;

        List<RootAltarDef> dests = new();
        int sel, shownFrame = -10;

        /// <summary>Clip names for opening the screen and moving the cursor (from red-raices.json).</summary>
        public string OpenSound = "raices_open", SelectSound = "raices_select";

        /// <summary>Shows the screen with the trips offered.</summary>
        public void Show(List<RootAltarDef> destinations, int select = 0)
        {
            dests = destinations ?? new List<RootAltarDef>();
            sel = Mathf.Clamp(select, 0, Mathf.Max(0, dests.Count - 1));
            Open = true; shownFrame = Time.frameCount;
            Nucleo.Audio.NucleoAudio.Ui(OpenSound);
        }

        /// <summary>Closes it without a choice.</summary>
        public void Close() => Open = false;

        /// <summary>Reads input (inside Update).</summary>
        public Result HandleInput()
        {
            if (!Open) return Result.None;
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool prev = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame))
                || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame));
            bool next = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
                || (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame));
            bool act = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool back = Time.frameCount > shownFrame + 1 && ((kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)));
            bool close = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
                || (Time.frameCount > shownFrame + 1 && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)));
            int n = dests.Count;
            if (n > 0 && (prev || next)) { sel = (sel + (prev ? n - 1 : 1)) % n; Nucleo.Audio.NucleoAudio.Ui(SelectSound); }
            if (act && n > 0) return Confirm();
            if (back) { Open = false; Nucleo.Audio.NucleoAudio.Ui("ui_move"); return Result.Back; }
            if (close) { Open = false; Nucleo.Audio.NucleoAudio.Ui("ui_move"); return Result.Close; }
            return Result.None;
        }

        /// <summary>Takes the chosen trip (also used by QA runs).</summary>
        public Result Confirm()
        {
            if (Chosen == null) return Result.None;
            Open = false; Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
            return Result.Travel;
        }

        /// <summary>Draws the screen (inside OnGUI) on the <see cref="PixelUi"/> kit.</summary>
        public void Draw(GameState state, IList<ZoneDef> zones, string fromRoom)
        {
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.55f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = Mathf.Min(PanelW, Mathf.RoundToInt(W) - 40), ph = Mathf.Min(PanelH, Mathf.RoundToInt(H) - 40);
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 8;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 11);
            float top = PixelUi.PanelHeading(panel, Loc.T("roots.title"));

            // The well: a dark recess holding the little world.
            var well = new Rect(px + 20, top + 4, pw - 40, ph - (top - py) - 4 - PlaqueH - 16);
            PixelUi.DrawFrame(well, PixelUi.Frame.Tile, 5);

            // World bounds from every room of the zones the network can reach (the village is not on the map).
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            var rooms = new Dictionary<string, RoomDef>();
            var zoneOf = new Dictionary<string, ZoneDef>();
            foreach (var z in zones)
            {
                if (z?.rooms == null || z.zone == Completion.PrologueZone) continue;
                foreach (var r in z.rooms)
                {
                    rooms[r.id] = r; zoneOf[r.id] = z;
                    minX = Mathf.Min(minX, r.mapX); maxX = Mathf.Max(maxX, r.mapX);
                    minY = Mathf.Min(minY, r.mapY); maxY = Mathf.Max(maxY, r.mapY);
                }
            }
            if (minX > maxX) { PixelUi.End(); return; }
            float cell = Mathf.Floor(Mathf.Min((well.width - 24) / (maxX - minX + 1), (well.height - 24) / (maxY - minY + 1)));
            float ox = Mathf.Round(well.center.x - cell * (maxX - minX + 1) / 2f), oy = Mathf.Round(well.center.y - cell * (maxY - minY + 1) / 2f);
            Vector2 At(RoomDef r) => new(ox + (r.mapX - minX + 0.5f) * cell, oy + (r.mapY - minY + 0.5f) * cell);

            // Rooms visited: dim stone blocks, like the world page before it colours in.
            var stone = PixelUi.Hex("3d3a33");
            foreach (var r in rooms.Values)
                if (state.visited.Contains(r.id))
                {
                    var c = At(r);
                    PixelUi.Fill(new Rect(Mathf.Round(c.x - cell / 2f + 1), Mathf.Round(c.y - cell / 2f + 1), cell - 2, cell - 2), stone);
                }

            // Roots from the golem's altar to every destination, then the altars on top.
            rooms.TryGetValue(fromRoom ?? "", out var from);
            if (from != null)
                for (int i = 0; i < dests.Count; i++)
                    if (rooms.TryGetValue(dests[i].room, out var to)) Root(At(from), At(to), i == sel);
            for (int i = 0; i < dests.Count; i++)
                if (rooms.TryGetValue(dests[i].room, out var r)) PixelUi.IconCentered("map_root", At(r).x, At(r).y);
            if (from != null) { var c = At(from); PixelUi.IconCentered("map_root", c.x, c.y); PixelUi.IconCentered("map_golem", c.x, c.y - 9); }
            var chosen = Chosen;
            if (chosen != null && rooms.TryGetValue(chosen.room, out var cr)) PixelUi.MapCursor(At(cr).x, At(cr).y);

            // The chosen altar on a plaque: its zone in amber, its room in bone.
            var plaque = new Rect(px + 20, py + ph - PlaqueH - 10, pw - 40, PlaqueH);
            PixelUi.DrawFrame(plaque, PixelUi.Frame.Plaque, 3);
            if (chosen != null && rooms.TryGetValue(chosen.room, out var room))
            {
                PixelUi.IconCentered("map_root", plaque.x + 16, plaque.center.y);
                PixelUi.Text(plaque.x + 30, plaque.y + 6, Loc.ZoneName(zoneOf[room.id]), PixelUi.Amber);
                PixelUi.Text(plaque.x + 30, plaque.y + 20, Loc.RoomName(room), PixelUi.Bone);
            }
            PixelUi.TextCentered(px + pw / 2f, py + ph + 6, Loc.T("roots.controls"), PixelUi.Dim);
            PixelUi.End();
        }

        // A healthy root between two altars: a 2 px green line with a lighter core, wavering a little; the chosen one lit.
        static void Root(Vector2 a, Vector2 b, bool lit)
        {
            var dark = PixelUi.Hex("2f5d3a"); var mid = PixelUi.Hex(lit ? "9cc46a" : "5f9a4e");
            float len = Vector2.Distance(a, b); int steps = Mathf.Max(1, Mathf.CeilToInt(len));
            var n = len > 0f ? new Vector2(-(b - a).y, (b - a).x) / len : Vector2.zero;
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps;
                var p = Vector2.Lerp(a, b, t) + n * (Mathf.Sin(t * Mathf.PI * 3f) * 2f);
                PixelUi.Fill(new Rect(Mathf.Round(p.x) - 1, Mathf.Round(p.y) - 1, 3, 3), dark);
            }
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps;
                var p = Vector2.Lerp(a, b, t) + n * (Mathf.Sin(t * Mathf.PI * 3f) * 2f);
                PixelUi.Fill(new Rect(Mathf.Round(p.x), Mathf.Round(p.y), 1, 1), mid);
            }
        }

        const int PanelW = 420, PanelH = 300, PlaqueH = 34;
    }
}
