using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The title: the game's name over the living cave and three save slots, each with its own progress (zone,
    /// completion %, time, fragments). W/S choose, J/Enter/Space start, Backspace twice erases a slot.
    /// </summary>
    public sealed class TitleScreen
    {
        /// <summary>Number of save slots.</summary>
        public const int Slots = 3;

        /// <summary>What a slot shows.</summary>
        public sealed class SlotInfo
        {
            /// <summary>Null when empty.</summary>
            public GameState State;
            /// <summary>Zone of the save room (its name is localized when drawn), completion percent.</summary>
            public ZoneDef Zone; public int Percent;
        }

        /// <summary>True while the title is shown.</summary>
        public bool Open;
        /// <summary>The title's look (Resources/titulo.json): where the menu goes under the carved letters.</summary>
        public TitleLookDef Look;
        /// <summary>Grid y (px) of the carved letters' bottom (TitleProps): the subtitle goes under it.</summary>
        public float LogoBottom = 70f;
        /// <summary>QA (<c>-nucleoTitleNoMenu</c>): the composition alone, without slots, options or the controls line.</summary>
        public static bool NoMenu => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoTitleNoMenu") >= 0;

        readonly SlotInfo[] info = new SlotInfo[Slots];
        // Esquirlas de memoria in the world (Completion.Fragments over the zones), for each slot's "esquirlas n/total".
        int shardTotal;
        int sel, eraseArmed = -1, clicked = -1;
        Vector2 lastMouse = new(-1f, -1f);
        // Seconds since the title was shown; the slot being left for (fading to black) and for how long.
        float shownT; int leaving = -1; float leaveT;

        /// <summary>Seconds the title takes to come out of black, and to go to black once a slot is chosen.</summary>
        public const float FadeInSeconds = 1.4f, FadeOutSeconds = 0.8f;
        /// <summary>Period (s) of the amber core's pulse in the logo (the resting golem's breath).</summary>
        public const float CorePulsePeriod = 3.6f;
        /// <summary>The game's name (developer decision 2026-12-03: "Heart of Tellur", the same in every language).</summary>
        public const string GameTitle = "HEART OF TELLUR";
        /// <summary>The line under the name, in the current language.</summary>
        public static string Subtitle => Loc.T("ui.title.subtitle");

        /// <summary>Starts the title afresh (fade in from black, nothing being chosen). Call when it opens.</summary>
        public void Reset() { shownT = 0f; leaving = -1; leaveT = 0f; eraseArmed = -1; clicked = -1; lastMouse = new Vector2(-1f, -1f); }

        /// <summary>Highlights slot <paramref name="i"/> (0-based), as W/S would.</summary>
        public void Select(int i) { sel = Mathf.Clamp(i, 0, Slots - 1); eraseArmed = -1; }

        /// <summary>Chooses slot <paramref name="i"/>: the title fades to black and HandleInput then returns it.</summary>
        public void Choose(int i) { if (leaving < 0) { Select(i); heardSel = sel; leaving = sel; leaveT = 0f; Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); } }
        int heardSel;
        /// <summary>Index of the Options slab under the slots (selectable like a slot).</summary>
        public const int OptionsItem = Slots;
        /// <summary>What <see cref="HandleInput"/> returns when the player chose Options.</summary>
        public const int OpenOptions = -2;

        /// <summary>The highlighted slot (0-based).</summary>
        public int Selected => sel;

        /// <summary>True while fading to black towards a chosen slot.</summary>
        public bool Leaving => leaving >= 0;

        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// <summary>Black over the whole title (0..1): the fade in, then the fade out once a slot is chosen.</summary>
        public float Black => Mathf.Max(1f - Smooth(shownT / FadeInSeconds), leaving >= 0 ? Smooth(leaveT / FadeOutSeconds) : 0f);

        // ------------------------------------------------------------------ the set behind the title
        /// <summary>Room id of the title's own set (never part of a zone, the map or a save).</summary>
        public const string SetId = "TITULO";

        /// <summary>
        /// The set behind the title, built for the title only (independent of where a new game starts): open sky over far
        /// green hills (biome "titulo"), seen blurred behind the title's scene (TitleProps). 1 char = 1 m.
        /// </summary>
        public static RoomDef SetRoom() => new()
        {
            id = SetId, name = "", light = true, exits = new ExitDef[0], gives = new string[0], note = "Title set",
            grid = new[]
            {
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "........................................",
                "########################################",
                "########################################",
                "########################################",
                "########################################",
            },
        };

        /// <summary>Where the golem rests in the set (room metres, feet): a few steps left of the camp fire, facing it.</summary>
        public static readonly Vector2 GolemSpot = new(16.4f, 3f);
        /// <summary>Centre of the set's framing (room metres) and how far the camera drifts each way (m) over its period (s).</summary>
        public static readonly Vector2 FrameCenter = new(19.2f, 8.6f);
        /// <summary>Camera drift amplitude (m) and period (s): a slow breath sideways, enough for the layers to slide.</summary>
        public const float DriftAmplitude = 1.3f, DriftPeriod = 28f;

        /// <summary>The camera's target on the play plane at time <paramref name="t"/> (s since the set was built).</summary>
        public static Vector2 FrameAt(float t)
        {
            float a = t * Mathf.PI * 2f / DriftPeriod;
            return FrameCenter + new Vector2(Mathf.Sin(a) * DriftAmplitude, Mathf.Sin(a * 0.5f + 1f) * 0.25f);
        }

        /// <summary>File of slot <paramref name="i"/> (0-based).</summary>
        public static string SlotPath(int i) => Path.Combine(Application.persistentDataPath, $"nucleo-save-{i + 1}.json");

        /// <summary>Moves the single save of earlier builds into slot 1.</summary>
        public static void MigrateLegacy()
        {
            try
            {
                string legacy = Path.Combine(Application.persistentDataPath, "nucleo-save.json");
                if (File.Exists(legacy) && !File.Exists(SlotPath(0))) File.Move(legacy, SlotPath(0));
            }
            catch (System.Exception e) { Debug.LogWarning("[Title] migrate: " + e.Message); }
        }

        // The endings' marks on a slot, in the order they are drawn.
        static readonly (EndingChoice choice, string icon)[] EndIcons = { (EndingChoice.Sacrifice, "end_core"), (EndingChoice.Survive, "end_lantern") };

        /// <summary>Reads the three slots.</summary>
        public void Refresh(IList<ZoneDef> zones, int vetaCount)
        {
            shardTotal = Completion.Fragments(zones);
            for (int i = 0; i < Slots; i++)
            {
                var si = new SlotInfo();
                try
                {
                    if (File.Exists(SlotPath(i)))
                    {
                        si.State = GameState.FromJson(File.ReadAllText(SlotPath(i)));
                        EndingRules.Migrate(si.State); // shown as the game will load it: the one old ending is A
                        si.Percent = Completion.Percent(si.State, zones, vetaCount);
                        foreach (var z in zones) if (z.Find(si.State.saveRoom) != null) si.Zone = z;
                    }
                }
                catch (System.Exception e) { Debug.LogWarning($"[Title] slot {i + 1}: {e.Message}"); si.State = null; }
                info[i] = si;
            }
            // QA (-nucleoTitleEndings a,b): slots 1-3 shown, in memory only, as games that saw A, B, and both, resting in
            // N1 (captures of the endings' marks; the player's files are never read for this or written)
            var args = System.Environment.GetCommandLineArgs();
            int qa = System.Array.IndexOf(args, "-nucleoTitleEndings");
            if (qa >= 0)
            {
                string[][] sets = { new[] { "a" }, new[] { "b" }, new[] { "a", "b" } };
                for (int i = 0; i < Slots && i < sets.Length; i++)
                {
                    var st = new GameState { saveRoom = "N1", playTime = 4 * 3600 + 1234 };
                    foreach (var c in sets[i]) EndingRules.Choose(st, EndingRules.Parse(c));
                    var si = new SlotInfo { State = st, Percent = Completion.Percent(st, zones, vetaCount) };
                    foreach (var z in zones) if (z.Find(st.saveRoom) != null) si.Zone = z;
                    info[i] = si;
                }
            }
        }

        /// <summary>Advances only the fade-in (the Options screen is over the title and takes the input).</summary>
        public void TickFade() => shownT += Time.deltaTime;

        /// <summary>Reads input and advances the fades; returns the chosen slot (0-based) once the screen is black,
        /// <see cref="OpenOptions"/> when the Options slab was chosen, or -1.</summary>
        public int HandleInput()
        {
            float dt = Time.deltaTime;
            shownT += dt;
            if (leaving >= 0)
            {
                leaveT += dt;
                if (leaveT < FadeOutSeconds) return -1;
                int chosen = leaving; leaving = -1;
                return chosen;
            }
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool up = ControlKeys.MenuUp || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = ControlKeys.MenuDown || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool go = (kb != null && (ControlKeys.ConfirmKey || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool erase = (kb != null && (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame)) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            bool lang = kb != null && kb.tabKey.wasPressedThisFrame;
            if (lang) { Loc.Cycle(); Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
            if (up) { sel = (sel + Slots) % (Slots + 1); eraseArmed = -1; }
            if (down) { sel = (sel + 1) % (Slots + 1); eraseArmed = -1; }
            if (erase && sel < Slots && info[sel]?.State != null)
            {
                if (eraseArmed == sel)
                {
                    try { File.Delete(SlotPath(sel)); } catch (System.Exception e) { Debug.LogWarning("[Title] erase: " + e.Message); }
                    info[sel] = new SlotInfo(); eraseArmed = -1;
                }
                else eraseArmed = sel;
            }
            if (clicked >= 0) { sel = clicked; clicked = -1; go = true; }
            else if (sel != heardSel) Nucleo.Audio.NucleoAudio.Ui("ui_move"); // keys or the mouse moved the highlight
            if (erase && eraseArmed >= 0) Nucleo.Audio.NucleoAudio.Ui("ui_open"); // armed: a second press erases
            heardSel = sel;

            if (go && sel == OptionsItem) { Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); return OpenOptions; }
            if (go) Choose(sel); // no hard cut: the slot starts once the screen has faded to black
            return -1;
        }

        /// <summary>Draws the title on the game's pixel grid; a click on a slot is returned by the next HandleInput.</summary>
        public void Draw() => Draw(true);

        /// <summary>Draws the title; with <paramref name="interactive"/> false (the Options screen is over it) the mouse
        /// is ignored.</summary>
        public void Draw(bool interactive)
        {
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            // The name is carved stone in the scene (TitleProps); the subtitle hangs under it, outlined to read over the set.
            float sy = Mathf.Round(LogoBottom + (Look?.subtitleGap ?? 4f));
            PixelUi.TextOutlinedCentered(W / 2f, sy, Subtitle, PixelUi.Bone);
            float lw = PixelUi.Measure(Subtitle) + 24;
            PixelUi.CarvedLine(Mathf.Round(W / 2f - lw / 2f), sy + 14, lw);
            PixelUi.Crystal(Mathf.Round(W / 2f) - 3, sy + 11);
            if (NoMenu) { PixelUi.End(); FadeOver(); return; }

            const int w = 300, h = 36;
            int gap = Mathf.RoundToInt(Look?.slotGap ?? 6f);
            float x = Mathf.Round((W - w) / 2f), y = Mathf.Round(Mathf.Max(sy + 16, Look?.slotsTop ?? 0f));
            var e = Event.current;
            bool moved = interactive && lastMouse.x >= 0f && e.mousePosition != lastMouse;
            for (int i = 0; i < Slots; i++)
            {
                var si = info[i];
                var r = new Rect(x, y + i * (h + gap), w, h);
                if (interactive && r.Contains(e.mousePosition))
                {
                    if (moved && e.type == EventType.Repaint && sel != i) { sel = i; eraseArmed = -1; }
                    if (e.type == EventType.MouseDown && e.button == 0 && leaving < 0) { clicked = i; e.Use(); }
                }
                bool on = i == sel;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 40 + i);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
                // The slot number, engraved in a little socket on the left.
                PixelUi.Fill(new Rect(r.x + 6, r.y + 6, 16, h - 12), new Color(0f, 0f, 0f, 0.35f));
                PixelUi.TextCentered(r.x + 14, r.y + h / 2f - 7, (i + 1).ToString(), on ? PixelUi.Amber : PixelUi.Dim);
                Color name = on ? PixelUi.AmberLight : PixelUi.Bone;
                if (si?.State == null)
                {
                    PixelUi.Text(r.x + 30, r.y + h / 2f - 7, Loc.T("ui.title.new_game"), on ? name : PixelUi.Dim);
                    continue;
                }
                var s = si.State;
                // a completed game (design/narrativa/final.md § 4): one icon per ending seen (the lit core = A, the
                // lantern = B), then the zone of the last rest
                string zoneName = si.Zone != null ? Loc.ZoneName(si.Zone) : "—";
                float zx = r.x + 30;
                foreach (var (choice, icon) in EndIcons)
                {
                    if (!EndingRules.Seen(s, choice)) continue;
                    var isz = PixelUi.IconSize(icon);
                    PixelUi.Icon(icon, zx, Mathf.Round(r.y + 10 - isz.y / 2f), brightness: on ? 1f : 0.85f);
                    zx += isz.x + 2;
                }
                if (zx > r.x + 30) zx += 3;
                PixelUi.Text(zx, r.y + 5, zoneName, name);
                PixelUi.TextRight(r.xMax - 10, r.y + 5, $"{si.Percent} %", PixelUi.Amber);
                if (eraseArmed == i) PixelUi.Text(r.x + 30, r.y + 19, Loc.T("ui.title.erase_confirm"), PixelUi.Danger);
                else PixelUi.Text(r.x + 30, r.y + 19, Loc.T("ui.title.slot_stats", Completion.Time(s.playTime), s.fragments, shardTotal, s.ownedVetas?.Count ?? 0), PixelUi.Dim);
            }
            // The Options slab: the cog and its name, centred under the slots.
            {
                const int ow = 120, oh = 20;
                var r = new Rect(Mathf.Round((W - ow) / 2f), y + Slots * (h + gap) + 2, ow, oh);
                if (interactive && r.Contains(e.mousePosition))
                {
                    if (moved && e.type == EventType.Repaint && sel != OptionsItem) { sel = OptionsItem; eraseArmed = -1; }
                    if (e.type == EventType.MouseDown && e.button == 0 && leaving < 0) { clicked = OptionsItem; e.Use(); }
                }
                bool on = sel == OptionsItem;
                PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, 44);
                if (on) PixelUi.Cursor(r.x - 3, r.center.y);
                string label = Loc.T("ui.title.options");
                float tw = 13 + 6 + PixelUi.Measure(label), tx = Mathf.Round(r.center.x - tw / 2f);
                PixelUi.IconCentered("opt_gear", tx + 6, Mathf.Round(r.center.y), brightness: on ? 1f : 0.8f);
                PixelUi.Text(tx + 19, r.y + 5, label, on ? PixelUi.AmberLight : PixelUi.Bone);
            }
            if (e.type == EventType.Repaint && interactive) lastMouse = e.mousePosition;
            // over the bright slope: Bone with the outline, so it reads on the grass
            PixelUi.TextOutlinedCentered(W / 2f, H - 14, ControlKeys.T("ui.title.controls") + " · " + Loc.T("ui.title.language_hint", Loc.NativeName(Loc.Language)), PixelUi.Bone);
            PixelUi.End();
            FadeOver();
        }

        void FadeOver()
        {
            float black = Black;
            if (black > 0f) PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, black));
        }
    }
}
