using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The root network screen (design/sistemas/red-raices.md): opened resting at a connected altar (Q / LB straight from
    /// the rest, or from the altar screen with Q / LB / RB). The World page's map (<see cref="MapScreen.DrawWorldRooms"/>:
    /// the visited rooms with their real shape and place), every connected altar as a rooted flame where its altar is,
    /// the golem's altar with its head, healthy roots growing from it to each destination. Arrows choose, J travels, Q goes back to the vetas, E / Space / Esc close. Only the chosen altar has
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

        /// <summary>Draws the screen (inside OnGUI) on the <see cref="PixelUi"/> kit. The little world is the World page's
        /// own (<see cref="MapScreen.DrawWorldRooms"/>: every visited room with its real size and place, in its zone's
        /// colour once purified), without the map's marks; on it, the connected altars where their altar really is in
        /// the room, and the roots growing from the golem's altar to each destination as the screen opens.</summary>
        public void Draw(GameState state, IReadOnlyList<ZoneDef> zones, string fromRoom, MapScreen map)
        {
            if (drawnFor != shownFrame) { drawnFor = shownFrame; openedAt = Time.unscaledTime; }
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.02f, 0.55f));
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            int pw = Mathf.Min(PanelW, Mathf.RoundToInt(W) - 40), ph = Mathf.Min(PanelH, Mathf.RoundToInt(H) - 40);
            float px = Mathf.Round((W - pw) / 2f), py = Mathf.Round((H - ph) / 2f) - 8;
            var panel = new Rect(px, py, pw, ph);
            PixelUi.DrawFrame(panel, PixelUi.Frame.Panel, 11);
            float top = PixelUi.PanelHeading(panel, Loc.T("roots.title"));

            // The well: the map's sunken stone bed holding the little world.
            var well = new Rect(px + 16, top + 4, pw - 32, ph - (top - py) - 4 - PlaqueH - 14);
            PixelUi.Well(well, 1);
            var world = map != null && zones != null ? map.DrawWorldRooms(well, zones, state, fromRoom, false) : null;
            var chosen = Chosen;
            if (world != null)
            {
                Vector2? At(string id)
                {
                    if (id == null || !world.byId.TryGetValue(id, out var r)) return null;
                    var box = world.Box(r);
                    var f = WorldMap.RestPoint(r) ?? new Vector2(0.5f, 0.5f);
                    return new Vector2(Mathf.Round(box.x + f.x * box.width), Mathf.Round(box.y + f.y * box.height));
                }
                // Roots from the golem's altar to every destination, growing out as the screen opens; then the altars.
                float grow = Mathf.Clamp01((Time.unscaledTime - openedAt) / GrowSeconds);
                var from = At(fromRoom);
                if (from != null)
                    for (int i = 0; i < dests.Count; i++)
                        if (At(dests[i].room) is Vector2 to) Root(from.Value, to, i == sel, grow, i);
                for (int i = 0; i < dests.Count; i++)
                    if (At(dests[i].room) is Vector2 d) PixelUi.IconCentered("map_root", d.x, d.y);
                if (from != null) { var c = from.Value; PixelUi.IconCentered("map_root", c.x, c.y); PixelUi.IconCentered("map_golem", c.x, c.y - 9); }
                if (chosen != null && At(chosen.room) is Vector2 cc) PixelUi.MapCursor(cc.x, cc.y);
            }

            // The chosen altar on a plaque: its zone in amber, its room in bone.
            var plaque = new Rect(px + 16, py + ph - PlaqueH - 10, pw - 32, PlaqueH);
            PixelUi.DrawFrame(plaque, PixelUi.Frame.Plaque, 3);
            if (chosen != null && world != null && world.byId.TryGetValue(chosen.room, out var room) && world.zoneOf.TryGetValue(room.id, out var zone))
            {
                PixelUi.IconCentered("map_root", plaque.x + 16, plaque.center.y);
                PixelUi.Text(plaque.x + 30, plaque.y + 6, Loc.ZoneName(zone), PixelUi.Amber);
                PixelUi.Text(plaque.x + 30, plaque.y + 20, Loc.RoomName(room), PixelUi.Bone);
            }
            PixelUi.TextCentered(px + pw / 2f, py + ph + 6, Loc.T("roots.controls"), PixelUi.Dim);
            PixelUi.End();
        }

        // A healthy root between two altars: a 3 px dark green line with a lighter core, wavering a little, with short
        // rootlets off it; the chosen one lit. <paramref name="grow"/> (0..1) draws it out from the golem's altar.
        static void Root(Vector2 a, Vector2 b, bool lit, float grow, int seed)
        {
            var dark = PixelUi.Hex("2f5d3a"); var mid = PixelUi.Hex(lit ? "9cc46a" : "5f9a4e");
            float len = Vector2.Distance(a, b); int steps = Mathf.Max(1, Mathf.CeilToInt(len));
            int shown = Mathf.RoundToInt(steps * Mathf.SmoothStep(0f, 1f, grow));
            var dir = len > 0f ? (b - a) / len : Vector2.zero;
            var n = new Vector2(-dir.y, dir.x);
            Vector2 P(float t) => Vector2.Lerp(a, b, t) + n * (Mathf.Sin(t * Mathf.PI * 3f + seed) * 2f * Mathf.Sin(t * Mathf.PI));
            for (int k = 0; k <= shown; k++)
            {
                var p = P(k / (float)steps);
                PixelUi.Fill(new Rect(Mathf.Round(p.x) - 1, Mathf.Round(p.y) - 1, 3, 3), dark);
            }
            // Rootlets: every ~14 px a 3-4 px spur off alternate sides, once the root has passed there.
            for (int k = 10; k < shown - 6; k += 14)
            {
                var p = P(k / (float)steps); float side = ((k / 14 + seed) & 1) == 0 ? 1f : -1f;
                for (int j = 2; j <= 4; j++)
                {
                    var q = p + n * side * j + dir * (j - 1);
                    PixelUi.Fill(new Rect(Mathf.Round(q.x), Mathf.Round(q.y), 1, 1), dark);
                }
            }
            for (int k = 0; k <= shown; k++)
            {
                var p = P(k / (float)steps);
                PixelUi.Fill(new Rect(Mathf.Round(p.x), Mathf.Round(p.y), 1, 1), mid);
            }
        }

        int drawnFor = -100; float openedAt;
        const float GrowSeconds = 0.5f;
        const int PanelW = 600, PanelH = 316, PlaqueH = 34;
    }
}
