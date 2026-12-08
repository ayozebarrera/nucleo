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
    /// The title (design/arte/titulo.md): the game's logo (TitleLogo) over a blurred room of the game and a main menu of
    /// four entries (start, options, achievements, quit). "Start" opens the three save slots, each with its own progress (zone,
    /// completion %, time, fragments, the endings seen). W/S choose, J/Enter/Space accept, Esc goes back to the menu,
    /// Backspace twice erases a slot.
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
        /// <summary>The title's look (Resources/titulo.json): the logo's size and place, where the menu goes under it.</summary>
        public TitleLookDef Look;
        /// <summary>The trailer's closing hit (<c>-nucleoTitleLogoHit</c>, tools/press/trailer.sh): no fade from black, and the
        /// logo lights up at <see cref="LogoClock"/> 0 (the recording's first frame) instead of as the title shows.</summary>
        public static bool LogoHit => logoHit ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoTitleLogoHit") >= 0;
        static bool? logoHit;
        /// <summary>QA and the trailer (<c>-nucleoTitleCentered</c>): the logo alone in the middle of the frame, bigger.</summary>
        public static bool Centred => centred ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoTitleCentered") >= 0;
        static bool? centred;
        /// <summary>With <see cref="LogoHit"/>: seconds since the hit, set by the game each frame.</summary>
        public float LogoClock;
        /// <summary>Seconds after the title shows that the logo starts to light up (while the black lifts).</summary>
        public const float LogoLightDelay = 0.45f;
        /// <summary>QA (<c>-nucleoTitleNoMenu</c>): the composition alone, without the menu or the controls line.</summary>
        public static bool NoMenu => noMenu ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nucleoTitleNoMenu") >= 0;
        static bool? noMenu; // the command line is read once (it allocates a copy on every call)

        readonly SlotInfo[] info = new SlotInfo[Slots];
        // Esquirlas de memoria in the world (Completion.Fragments over the zones), for each slot's "esquirlas n/total".
        int shardTotal;
        int sel, eraseArmed = -1, clicked = -1;
        // The page shown: the main menu or the slots; the highlighted menu entry.
        bool slotsPage; int menuSel;
        Vector2 lastMouse = new(-1f, -1f);
        // Seconds since the title was shown; the slot being left for (fading to black) and for how long.
        float shownT; int leaving = -1; float leaveT;

        /// <summary>Seconds the title takes to come out of black, and to go to black once a slot is chosen.</summary>
        public const float FadeInSeconds = 1.4f, FadeOutSeconds = 0.8f;
        /// <summary>Period (s) of the amber core's pulse in the logo (the resting golem's breath).</summary>
        public const float CorePulsePeriod = 3.6f;
        /// <summary>The game's name (developer decision 2026-12-03: "Heart of Tellur", the same in every language).</summary>
        public const string GameTitle = "HEART OF TELLUR";

        /// <summary>Starts the title afresh on the main menu (fade in from black, nothing being chosen). Call when it opens.
        /// QA: <c>-nucleoTitlePage slots</c> opens on the slots.</summary>
        public void Reset()
        {
            shownT = 0f; leaving = -1; leaveT = 0f; eraseArmed = -1; clicked = -1; lastMouse = new Vector2(-1f, -1f);
            slotsPage = ZoneGame.QaArg("-nucleoTitlePage", "") == "slots"; menuSel = 0;
        }

        /// <summary>The main menu's entries, top to bottom.</summary>
        public enum MenuItem { Start, Options, Achievements, Quit }
        static readonly string[] MenuEntries = { "ui.title.start", "ui.title.options", "ui.title.achievements", "ui.title.quit" };

        /// <summary>True while the slots are shown (after "Start"); false on the main menu.</summary>
        public bool SlotsPage => slotsPage;
        /// <summary>The highlighted entry of the main menu.</summary>
        public MenuItem MenuSelected => (MenuItem)menuSel;

        /// <summary>Highlights slot <paramref name="i"/> (0-based), as W/S would on the slots page.</summary>
        public void Select(int i) { sel = Mathf.Clamp(i, 0, Slots - 1); eraseArmed = -1; }

        /// <summary>Chooses slot <paramref name="i"/>: the title fades to black and HandleInput then returns it.</summary>
        public void Choose(int i) { if (leaving < 0) { Select(i); heardSel = sel; leaving = sel; leaveT = 0f; Nucleo.Audio.NucleoAudio.Ui("ui_confirm"); } }
        int heardSel;
        /// <summary>What <see cref="HandleInput"/> returns when the player chose Options, Achievements or Quit.</summary>
        public const int OpenOptions = -2, OpenAchievements = -3, QuitGame = -4;

        /// <summary>The highlighted slot (0-based).</summary>
        public int Selected => sel;

        /// <summary>True while fading to black towards a chosen slot.</summary>
        public bool Leaving => leaving >= 0;

        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// <summary>Black over the whole title (0..1): the fade in, then the fade out once a slot is chosen.</summary>
        public float Black => Mathf.Max(LogoHit ? 0f : 1f - Smooth(shownT / FadeInSeconds), leaving >= 0 ? Smooth(leaveT / FadeOutSeconds) : 0f);

        /// <summary>The logo's ink box on the grid (<paramref name="W"/> x <paramref name="H"/> game px): its width and centre.
        /// On the title it sits at the look's logoTop (a grid taller than 360 moves it down by half the extra); centred
        /// (the trailer's card) it is bigger and a little below the middle.</summary>
        public static Vector3 LogoPlace(TitleLookDef look, float W, float H, bool centred)
        {
            look ??= new TitleLookDef();
            if (centred) return new Vector3(look.centredWidth, Mathf.Round(W / 2f), Mathf.Round(H / 2f + look.centredDrop));
            float h = TitleLogo.InkHeight(look.logoWidth);
            return new Vector3(look.logoWidth, Mathf.Round(W / 2f), Mathf.Round(look.logoTop + ExtraTop(H) + h / 2f));
        }

        /// <summary>Half the grid's height beyond 360 (16:10 and taller screens): logo and menu move down by it.</summary>
        public static float ExtraTop(float H) => Mathf.Round(Mathf.Max(0f, H - PixelUi.LowHeight) / 2f);

        /// <summary>The menu's top (grid px): at least menuGap under the logo's ink, never above the look's menuTop.</summary>
        public static float MenuTopFor(TitleLookDef look, float W, float H)
        {
            look ??= new TitleLookDef();
            var p = LogoPlace(look, W, H, false);
            float bottom = p.z + TitleLogo.InkHeight(p.x) / 2f;
            return Mathf.Round(Mathf.Max(bottom + look.menuGap, look.menuTop + ExtraTop(H)));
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

        /// <summary>The slots' saves as last read by <see cref="Refresh"/> (null for an empty slot).</summary>
        public GameState[] SlotStates()
        {
            var s = new GameState[Slots];
            for (int i = 0; i < Slots; i++) s[i] = info[i]?.State;
            return s;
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
            bool back = (kb != null && ControlKeys.BackKey) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            bool lang = kb != null && kb.tabKey.wasPressedThisFrame;
            if (lang) { Loc.Cycle(); Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
            return slotsPage ? SlotsInput(up, down, go, back, kb, pad) : MenuInput(up, down, go);
        }

        // The main menu: the four slabs; returns what was chosen (see HandleInput).
        int MenuInput(bool up, bool down, bool go)
        {
            int n = MenuEntries.Length;
            if (up) menuSel = (menuSel + n - 1) % n;
            if (down) menuSel = (menuSel + 1) % n;
            if (clicked >= 0) { menuSel = clicked; clicked = -1; go = true; }
            else if (menuSel != heardMenu) Nucleo.Audio.NucleoAudio.Ui("ui_move");
            heardMenu = menuSel;
            if (!go) return -1;
            Nucleo.Audio.NucleoAudio.Ui("ui_confirm");
            switch ((MenuItem)menuSel)
            {
                case MenuItem.Start: slotsPage = true; eraseArmed = -1; lastMouse = new Vector2(-1f, -1f); return -1;
                case MenuItem.Options: return OpenOptions;
                case MenuItem.Achievements: return OpenAchievements;
                default: return QuitGame;
            }
        }
        int heardMenu;

        // The slots page: choose, erase, or go back to the menu.
        int SlotsInput(bool up, bool down, bool go, bool back, Keyboard kb, Gamepad pad)
        {
            if (back) { slotsPage = false; eraseArmed = -1; clicked = -1; lastMouse = new Vector2(-1f, -1f); Nucleo.Audio.NucleoAudio.Ui("ui_move"); return -1; }
            bool erase = (kb != null && (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame)) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            if (up) { sel = (sel + Slots - 1) % Slots; eraseArmed = -1; }
            if (down) { sel = (sel + 1) % Slots; eraseArmed = -1; }
            if (erase && info[sel]?.State != null)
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
            if (go) Choose(sel); // no hard cut: the slot starts once the screen has faded to black
            return -1;
        }

        /// <summary>Draws the title on the game's pixel grid; a click on a slot is returned by the next HandleInput.</summary>
        public void Draw() => Draw(true);

        /// <summary>Draws the title; with <paramref name="interactive"/> false (Options or Achievements is over it) only
        /// the logo shows (no menu) and the mouse is ignored.</summary>
        public void Draw(bool interactive)
        {
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            // The name is the logo (TitleLogo, drawn at the screen's resolution over the pixel composite); under it only the
            // menu (developer decision 2026-12-04: no subtitle) and, at the foot, the keys in Dim.
            var lp = LogoPlace(Look, W, H, Centred);
            TitleLogo.Draw(lp.y, lp.z, lp.x, LogoHit ? LogoClock : shownT - LogoLightDelay, LogoHit);
            if (Nucleo.Gameplay.Demo.Active && !Centred) DrawDemoMark(lp);
            if (NoMenu || !interactive) { PixelUi.End(); FadeOver(); return; }
            float top = MenuTopFor(Look, W, H);
            var e = Event.current;
            bool moved = interactive && lastMouse.x >= 0f && e.mousePosition != lastMouse;
            string hint;
            if (slotsPage) { DrawSlots(W, top, e, interactive, moved); hint = ControlKeys.T("ui.title.controls"); }
            else { DrawMenu(W, top, e, interactive, moved); hint = ControlKeys.T("ui.title.menu_controls") + " · " + Loc.T("ui.title.language_hint", Loc.NativeName(Loc.Language)); }
            if (e.type == EventType.Repaint && interactive) lastMouse = e.mousePosition;
            PixelUi.TextOutlinedCentered(W / 2f, H - 14, hint, PixelUi.Dim);
            DrawVersion(W, H);
            PixelUi.End();
            FadeOver();
        }

        // The demo's mark (design/lanzamiento/demo.md): a small amber "DEMO" tucked under the right end of the logo's ink.
        /// <summary>The player-facing version (Application.version, set as bundleVersion in the Player settings), small in
        /// Dim at the bottom-right corner of the title menu, so bug reports can say which build they come from.</summary>
        static void DrawVersion(float W, float H)
        {
            string v = "v" + Application.version;
            PixelUi.TextOutlined(Mathf.Round(W - PixelUi.Measure(v) - 6f), H - 14, v, PixelUi.Dim);
        }

        static void DrawDemoMark(Vector3 lp)
        {
            string mark = Loc.T("ui.demo.mark");
            float right = lp.y + lp.x / 2f, bottom = lp.z + TitleLogo.InkHeight(lp.x) / 2f;
            PixelUi.TextOutlinedCentered(Mathf.Round(right - PixelUi.Measure(mark) / 2f - 6f), Mathf.Round(bottom + 1f), mark, PixelUi.Amber);
        }

        /// <summary>Main menu: width of an entry's hit area and the spacing between entries (grid px).</summary>
        public const int MenuW = 150, MenuStep = 18;

        // The main menu (developer decision 2026-12-04): text only, no slabs or icons. The kit's font with its ink outline
        // so it reads on the room; the chosen entry in amber between two crystals, the rest in bone.
        void DrawMenu(float W, float top, Event e, bool interactive, bool moved)
        {
            for (int i = 0; i < MenuEntries.Length; i++)
            {
                string label = Loc.T(MenuEntries[i]);
                float y = top + i * MenuStep;
                var r = new Rect(Mathf.Round((W - MenuW) / 2f), y - 3, MenuW, MenuStep);
                if (interactive && r.Contains(e.mousePosition))
                {
                    if (moved && e.type == EventType.Repaint) menuSel = i;
                    if (e.type == EventType.MouseDown && e.button == 0 && leaving < 0) { clicked = i; e.Use(); }
                }
                bool on = i == menuSel;
                PixelUi.TextOutlinedCentered(W / 2f, y, label, on ? PixelUi.AmberLight : PixelUi.Bone);
                if (on)
                {
                    float half = Mathf.Round(PixelUi.Measure(label) / 2f);
                    PixelUi.Crystal(Mathf.Round(W / 2f - half) - 14, y + 3);
                    PixelUi.Crystal(Mathf.Round(W / 2f + half) + 8, y + 3);
                }
            }
        }

        // The three save slots.
        void DrawSlots(float W, float top, Event e, bool interactive, bool moved)
        {
            const int w = 300, h = 36;
            int gap = Mathf.RoundToInt(Look?.slotGap ?? 6f);
            float x = Mathf.Round((W - w) / 2f), y = top;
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
        }

        void FadeOver()
        {
            float black = Black;
            if (black > 0f) PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, black));
        }
    }
}
