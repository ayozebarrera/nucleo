using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Nucleo.Movement
{
    /// <summary>
    /// The one place that turns the controls (<see cref="ControlMap"/> plus the saved choices in
    /// <see cref="SettingsStore"/>) into device reads and on-screen key names (design/prototipos/movimiento.md,
    /// "Controles"). The giant's actions are read by <see cref="DeviceGiantInput"/> through Input System actions built from
    /// the same table; screens and the map/inventory/pause keys read their edges here; every prompt and help line takes
    /// its key names from <see cref="Label"/> / <see cref="Text"/>, so they follow the layout and any rebinding.
    /// </summary>
    public static class ControlKeys
    {
        static int version;
        static Keyboard cachedKb;
        static readonly Dictionary<string, KeyControl> keyCache = new();

        /// <summary>Bumped on every change of layout or binding (the device input rebuilds its actions).</summary>
        public static int Version => version;

        /// <summary>Call after changing <see cref="GameSettings.controls"/> or <see cref="GameSettings.bindings"/>.</summary>
        public static void Changed() { version++; }

        /// <summary>The settings in force.</summary>
        public static GameSettings Settings => SettingsStore.Current;

        /// <summary>The keyboard layout in force (<c>-nucleoControls hk|wasd</c> overrides it for one run, captures).</summary>
        public static ControlLayout Layout => ControlMap.Layout(Settings);

        /// <summary>The prompt name of <paramref name="a"/> on the device the player last used.</summary>
        public static string Label(GameAction a) => ControlMap.Label(Settings, a, DeviceGiantInput.UsingGamepad, Word);

        /// <summary>The prompt name of <paramref name="a"/> on the keyboard (<paramref name="pad"/> false) or the pad.</summary>
        public static string Label(GameAction a, bool pad) => ControlMap.Label(Settings, a, pad, Word);

        /// <summary>Names of word keys ("Espacio", "Intro", "Mayús") in the current language.</summary>
        public static string Word(string control) => Loc.Or("key." + control, null);

        /// <summary>The confirm key of the menus, as shown ("Z", "J", or "A" on a pad).</summary>
        public static string ConfirmLabel => DeviceGiantInput.UsingGamepad ? "A" : ControlMap.KeyLabel(ControlMap.MenuConfirm(Layout)[0], Word);

        /// <summary>The back key of the menus, as shown ("Esc", or "B" on a pad).</summary>
        public static string BackLabel => DeviceGiantInput.UsingGamepad ? "B" : ControlMap.KeyLabel(ControlMap.MenuBack(Layout)[^1], Word);

        /// <summary><paramref name="text"/> with its key tokens filled: "{jump}", "{charge}"… (<see cref="ControlMap.Expand"/>)
        /// and the menus' "{confirm}" / "{back}".</summary>
        public static string Text(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            text = text.Replace("{confirm}", ConfirmLabel).Replace("{back}", BackLabel);
            return ControlMap.Expand(text, Label);
        }

        /// <summary>A localized line with its key tokens filled, then formatted with <paramref name="args"/>.</summary>
        public static string T(string key, params object[] args)
        {
            string s = Text(Loc.T(key));
            if (args == null || args.Length == 0) return s;
            try { return string.Format(System.Globalization.CultureInfo.InvariantCulture, s, args); }
            catch (System.FormatException) { return s; }
        }

        /// <summary>The key control of <paramref name="name"/> on the current keyboard, or null.</summary>
        public static KeyControl Key(string name)
        {
            var kb = Keyboard.current;
            if (kb == null || string.IsNullOrEmpty(name)) return null;
            if (kb != cachedKb) { keyCache.Clear(); cachedKb = kb; }
            if (!keyCache.TryGetValue(name, out var k)) keyCache[name] = k = kb.TryGetChildControl<KeyControl>(name);
            return k;
        }

        static Gamepad cachedPad;
        static readonly System.Collections.Generic.Dictionary<string, ButtonControl> padCache = new();

        static ButtonControl PadButton(string name)
        {
            var pad = Gamepad.current;
            if (pad == null || string.IsNullOrEmpty(name)) return null;
            if (pad != cachedPad) { padCache.Clear(); cachedPad = pad; } // looked up once per pad (the lookup parses a path)
            if (!padCache.TryGetValue(name, out var b)) padCache[name] = b = pad.TryGetChildControl<ButtonControl>(name);
            return b;
        }

        static readonly System.Collections.Generic.List<string> Scratch = new(); // per-frame key reads (main thread)

        /// <summary>True on the frame any key of <paramref name="a"/> (or its pad button) went down.</summary>
        public static bool Pressed(GameAction a)
        {
            ControlMap.KeysInto(Settings, a, Scratch);
            foreach (var k in Scratch) if (Key(k) is { wasPressedThisFrame: true }) return true;
            return PadButton(ControlMap.Pad(Settings, a)) is { wasPressedThisFrame: true };
        }

        /// <summary>True on the frame a keyboard key of <paramref name="a"/> went down (the pad is not read).</summary>
        public static bool KeyPressed(GameAction a)
        {
            ControlMap.KeysInto(Settings, a, Scratch);
            foreach (var k in Scratch) if (Key(k) is { wasPressedThisFrame: true }) return true;
            return false;
        }

        /// <summary>True while any key of <paramref name="a"/> (or its pad button) is down.</summary>
        public static bool Held(GameAction a)
        {
            ControlMap.KeysInto(Settings, a, Scratch);
            foreach (var k in Scratch) if (Key(k) is { isPressed: true }) return true;
            return PadButton(ControlMap.Pad(Settings, a)) is { isPressed: true };
        }

        static bool AnyPressed(string[] keys)
        {
            foreach (var k in keys) if (Key(k) is { wasPressedThisFrame: true }) return true;
            return false;
        }

        /// <summary>Menus: confirm (Z / Enter in the classic layout, J / Enter in the alternative, A on a pad).</summary>
        public static bool Confirm => AnyPressed(ControlMap.MenuConfirm(Layout)) || Gamepad.current is { } p && p.buttonSouth.wasPressedThisFrame;

        /// <summary>In-world screens (shop, altar, roots, map marks): confirm — the menu keys (Z or J, Enter), or A / X on a
        /// pad (<see cref="ControlMap.PadScreenConfirm"/>).</summary>
        public static bool ScreenConfirm => AnyPressed(ControlMap.MenuConfirm(Layout)) || AnyPadPressed(ControlMap.PadScreenConfirm);

        /// <summary>In-world screens: close on the pad (B, Menu; <see cref="ControlMap.PadScreenClose"/>). The keyboard's
        /// close keys are each screen's own.</summary>
        public static bool ScreenClosePad => AnyPadPressed(ControlMap.PadScreenClose);

        static bool AnyPadPressed(string[] buttons)
        {
            foreach (var b in buttons) if (PadButton(b) is { wasPressedThisFrame: true }) return true;
            return false;
        }

        /// <summary>A screen's controls legend (<see cref="T"/>), in its gamepad variant ("<paramref name="key"/>_pad")
        /// when a pad is the active device and the table has one.</summary>
        public static string Legend(string key) =>
            T(ControlMap.LegendKey(key, DeviceGiantInput.UsingGamepad, k => Loc.Or(k, null) != null));

        /// <summary>Menus: confirm on the keyboard only (screens that give the pad's south button another job).</summary>
        public static bool ConfirmKey => AnyPressed(ControlMap.MenuConfirm(Layout));

        /// <summary>Menus: back / close (X / Esc in the classic layout, Esc in the alternative, B on a pad).</summary>
        public static bool Back => AnyPressed(ControlMap.MenuBack(Layout)) || Gamepad.current is { } p && p.buttonEast.wasPressedThisFrame;

        /// <summary>Menus: back on the keyboard only.</summary>
        public static bool BackKey => AnyPressed(ControlMap.MenuBack(Layout));

        // Menu directions: the arrows always; WASD only in the alternative layout (in the classic one A and S are play keys).
        static bool Wasd => Layout == ControlLayout.Alternative;

        static bool Dir(string arrow, string letter, bool held)
        {
            var a = Key(arrow);
            if (a != null && (held ? a.isPressed : a.wasPressedThisFrame)) return true;
            if (!Wasd) return false;
            var l = Key(letter);
            return l != null && (held ? l.isPressed : l.wasPressedThisFrame);
        }

        /// <summary>Menus: up pressed this frame (keyboard; screens add the pad themselves).</summary>
        public static bool MenuUp => Dir("upArrow", "w", false);
        /// <summary>Menus: down pressed this frame.</summary>
        public static bool MenuDown => Dir("downArrow", "s", false);
        /// <summary>Menus: left pressed this frame.</summary>
        public static bool MenuLeft => Dir("leftArrow", "a", false);
        /// <summary>Menus: right pressed this frame.</summary>
        public static bool MenuRight => Dir("rightArrow", "d", false);
        /// <summary>Menus: up held.</summary>
        public static bool MenuUpHeld => Dir("upArrow", "w", true);
        /// <summary>Menus: down held.</summary>
        public static bool MenuDownHeld => Dir("downArrow", "s", true);
        /// <summary>Menus: left held.</summary>
        public static bool MenuLeftHeld => Dir("leftArrow", "a", true);
        /// <summary>Menus: right held.</summary>
        public static bool MenuRightHeld => Dir("rightArrow", "d", true);

        /// <summary>The keyboard key that went down this frame (its control name), for rebinding; null when none.</summary>
        public static string KeyDownNow()
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) return k.name;
            return null;
        }

        /// <summary>The bindable pad button that went down this frame, for rebinding; null when none.</summary>
        public static string PadDownNow()
        {
            foreach (var n in ControlMap.PadButtons) if (PadButton(n) is { wasPressedThisFrame: true }) return n;
            return null;
        }
    }
}
