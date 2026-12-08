using System;
using System.Collections.Generic;
using System.Text;

namespace Nucleo.Gameplay
{
    /// <summary>The two keyboard presets (design/prototipos/movimiento.md, "Controles").</summary>
    public enum ControlLayout
    {
        /// <summary>Hollow Knight's defaults: arrows, Z jump, X punch, A charge, C ram, S throw, Tab map, I inventory.</summary>
        Classic,
        /// <summary>The older WASD layout: Space jump, J punch, K charge, L ram, U throw.</summary>
        Alternative,
    }

    /// <summary>Everything the player can bind (the giant's actions and the screens opened from play).</summary>
    public enum GameAction
    {
        /// <summary>Walk left.</summary>
        Left,
        /// <summary>Walk right.</summary>
        Right,
        /// <summary>Look / aim / climb up; also interact when there is something to use (as in Hollow Knight).</summary>
        Up,
        /// <summary>Climb down, stomp (down + punch in the air).</summary>
        Down,
        /// <summary>Jump.</summary>
        Jump,
        /// <summary>Punch.</summary>
        Punch,
        /// <summary>Charge and purify (hold and release): Hollow Knight's Focus.</summary>
        Charge,
        /// <summary>Ram (Hollow Knight's dash).</summary>
        Ram,
        /// <summary>Throw a stone of light (LANZAR).</summary>
        Throw,
        /// <summary>Talk, rest, read.</summary>
        Interact,
        /// <summary>Map: hold for a quick look, tap to keep it open.</summary>
        Map,
        /// <summary>The inventory page of the map.</summary>
        Inventory,
        /// <summary>Pause (fixed: Esc / Start).</summary>
        Pause,
    }

    /// <summary>One binding the player changed: <c>pad</c> false is a keyboard key of <c>layout</c>, true a gamepad button
    /// (shared by both layouts). <c>control</c> is an Input System control name ("z", "upArrow", "buttonSouth").</summary>
    [Serializable]
    public sealed class BindingOverride
    {
        /// <summary>"Classic" or "Alternative" (keyboard only; empty for the pad).</summary>
        public string layout = "";
        /// <summary>The <see cref="GameAction"/> name.</summary>
        public string action = "";
        /// <summary>The control name.</summary>
        public string control = "";
        /// <summary>True for a gamepad button.</summary>
        public bool pad;
    }

    /// <summary>
    /// The controls (design/prototipos/movimiento.md, "Controles"): the two keyboard presets, the gamepad defaults, the
    /// player's overrides (kept in <see cref="GameSettings.bindings"/>) and the names shown in prompts. Pure data and pure
    /// rules: the Input System side (DeviceGiantInput, ControlKeys) reads these names. Each action has one rebindable key
    /// (as in Hollow Knight) plus, in the alternative layout, a few fixed extras (the arrows, Shift, M).
    /// </summary>
    public static class ControlMap
    {
        /// <summary>The actions in the order the controls screen lists them.</summary>
        public static readonly GameAction[] Rebindable =
        {
            GameAction.Jump, GameAction.Punch, GameAction.Charge, GameAction.Ram, GameAction.Throw, GameAction.Interact,
            GameAction.Map, GameAction.Inventory, GameAction.Up, GameAction.Down, GameAction.Left, GameAction.Right,
        };

        /// <summary>The actions a gamepad button can be given (the directions are always the stick and the d-pad, pause
        /// is always Start).</summary>
        public static readonly GameAction[] PadRebindable =
        {
            GameAction.Jump, GameAction.Punch, GameAction.Charge, GameAction.Ram, GameAction.Throw, GameAction.Interact,
            GameAction.Map, GameAction.Inventory,
        };

        /// <summary>Gamepad buttons the controls screen accepts for a pad binding.</summary>
        public static readonly string[] PadButtons =
        {
            "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder", "rightShoulder", "leftTrigger",
            "rightTrigger", "select", "leftStickPress", "rightStickPress",
        };

        static readonly Dictionary<GameAction, string> ClassicKeys = new()
        {
            [GameAction.Left] = "leftArrow", [GameAction.Right] = "rightArrow", [GameAction.Up] = "upArrow", [GameAction.Down] = "downArrow",
            [GameAction.Jump] = "z", [GameAction.Punch] = "x", [GameAction.Charge] = "a", [GameAction.Ram] = "c", [GameAction.Throw] = "s",
            [GameAction.Interact] = "e", [GameAction.Map] = "tab", [GameAction.Inventory] = "i", [GameAction.Pause] = "escape",
        };

        static readonly Dictionary<GameAction, string> AlternativeKeys = new()
        {
            [GameAction.Left] = "a", [GameAction.Right] = "d", [GameAction.Up] = "w", [GameAction.Down] = "s",
            [GameAction.Jump] = "space", [GameAction.Punch] = "j", [GameAction.Charge] = "k", [GameAction.Ram] = "l", [GameAction.Throw] = "u",
            [GameAction.Interact] = "e", [GameAction.Map] = "tab", [GameAction.Inventory] = "i", [GameAction.Pause] = "escape",
        };

        // Fixed extras of the alternative layout (never rebound, never shown in prompts).
        static readonly Dictionary<GameAction, string[]> AlternativeExtras = new()
        {
            [GameAction.Left] = new[] { "leftArrow" }, [GameAction.Right] = new[] { "rightArrow" },
            [GameAction.Up] = new[] { "upArrow" }, [GameAction.Down] = new[] { "downArrow" },
            [GameAction.Ram] = new[] { "leftShift" }, [GameAction.Map] = new[] { "m" },
        };

        static readonly Dictionary<GameAction, string> PadDefaults = new()
        {
            [GameAction.Jump] = "buttonSouth", [GameAction.Punch] = "buttonWest", [GameAction.Charge] = "buttonEast",
            [GameAction.Ram] = "rightTrigger", [GameAction.Throw] = "leftTrigger", [GameAction.Interact] = "buttonNorth",
            [GameAction.Map] = "leftShoulder", [GameAction.Inventory] = "select", [GameAction.Pause] = "start",
        };

        /// <summary>Pad buttons that confirm in the in-world screens (Orin's shop, the altar, the root network, the map's
        /// marks): A, as in every other menu (the legends' "{confirm}" names it), and X, which confirmed there before
        /// the 1.0.x patch. Never the close buttons (<see cref="PadScreenClose"/>).</summary>
        public static readonly string[] PadScreenConfirm = { "buttonSouth", "buttonWest" };

        /// <summary>Pad buttons that close the in-world screens: B ("{back}") and Menu. Y (interact) also closes the
        /// screens interact opened; each screen reads that itself.</summary>
        public static readonly string[] PadScreenClose = { "buttonEast", "start" };

        /// <summary>The legend key a screen shows: <paramref name="key"/> + "_pad" when a pad is the active device and the
        /// table has that variant (<paramref name="has"/>), else <paramref name="key"/>. Keyboard legends name keys
        /// ("Flechas", "Espacio", "Q") a pad player cannot press.</summary>
        public static string LegendKey(string key, bool pad, Func<string, bool> has) =>
            pad && has != null && has(key + PadLegendSuffix) ? key + PadLegendSuffix : key;

        /// <summary>Suffix of a legend's gamepad variant in the loc tables.</summary>
        public const string PadLegendSuffix = "_pad";

        /// <summary>Keys that confirm in every menu of <paramref name="layout"/> (the arrows always choose).</summary>
        public static string[] MenuConfirm(ControlLayout layout) => layout == ControlLayout.Classic ? ConfirmClassic : ConfirmAlternative;
        static readonly string[] ConfirmClassic = { "z", "enter", "numpadEnter" }, ConfirmAlternative = { "j", "enter", "numpadEnter" };

        /// <summary>Keys that go back / close in every menu of <paramref name="layout"/>.</summary>
        public static string[] MenuBack(ControlLayout layout) => layout == ControlLayout.Classic ? BackClassic : BackAlternative;
        static readonly string[] BackClassic = { "x", "escape" }, BackAlternative = { "escape" };

        /// <summary>Keyboard keys that can never be bound (they drive the menus whatever the layout).</summary>
        public static bool Reserved(string control) => control is "escape" or "enter" or "numpadEnter";

        /// <summary>The preset key of <paramref name="a"/> in <paramref name="layout"/>.</summary>
        public static string DefaultKey(ControlLayout layout, GameAction a) =>
            (layout == ControlLayout.Classic ? ClassicKeys : AlternativeKeys).TryGetValue(a, out var k) ? k : "";

        /// <summary>The default gamepad button of <paramref name="a"/> (empty for the directions: stick and d-pad).</summary>
        public static string DefaultPad(GameAction a) => PadDefaults.TryGetValue(a, out var p) ? p : "";

        /// <summary>The fixed extra keys of <paramref name="a"/> in <paramref name="layout"/>.</summary>
        public static string[] Extras(ControlLayout layout, GameAction a) =>
            layout == ControlLayout.Alternative && AlternativeExtras.TryGetValue(a, out var e) ? e : Array.Empty<string>();

        /// <summary>The layout of <paramref name="s"/>.</summary>
        public static ControlLayout Layout(GameSettings s) =>
            s != null && s.controls == GameSettings.ControlsAlternative ? ControlLayout.Alternative : ControlLayout.Classic;

        static BindingOverride Find(GameSettings s, ControlLayout layout, GameAction a, bool pad)
        {
            if (s?.bindings == null) return null;
            // the names are cached: Enum.ToString allocates, and this runs for every key read every frame
            string ln = pad ? "" : layout == ControlLayout.Classic ? ClassicName : AlternativeName, an = ActionName(a);
            foreach (var o in s.bindings)
                if (o != null && o.pad == pad && o.action == an && (pad || o.layout == ln)) return o;
            return null;
        }

        /// <summary>The key of <paramref name="a"/> in <paramref name="s"/>'s layout (the player's choice, else the preset).</summary>
        public static string Key(GameSettings s, GameAction a) => Key(s, Layout(s), a);

        /// <summary>The key of <paramref name="a"/> in <paramref name="layout"/> for <paramref name="s"/>.</summary>
        public static string Key(GameSettings s, ControlLayout layout, GameAction a)
        {
            var o = Find(s, layout, a, false);
            return o != null && !string.IsNullOrEmpty(o.control) ? o.control : DefaultKey(layout, a);
        }

        /// <summary>Every key that triggers <paramref name="a"/>: the bound one plus the layout's extras (an extra that
        /// the player gave to another action is dropped, so it never fires two actions).</summary>
        public static List<string> Keys(GameSettings s, GameAction a)
        {
            var list = new List<string>();
            KeysInto(s, a, list);
            return list;
        }

        /// <summary><see cref="Keys"/> into <paramref name="list"/> (cleared first), without allocating: for the
        /// per-frame key reads.</summary>
        public static void KeysInto(GameSettings s, GameAction a, List<string> list)
        {
            var layout = Layout(s);
            list.Clear();
            string k = Key(s, layout, a);
            if (!string.IsNullOrEmpty(k)) list.Add(k);
            foreach (var e in Extras(layout, a))
            {
                if (list.Contains(e)) continue;
                bool taken = false;
                foreach (var b in Actions) if (b != a && Key(s, layout, b) == e) taken = true;
                if (!taken) list.Add(e);
            }
        }

        static readonly string ClassicName = ControlLayout.Classic.ToString(), AlternativeName = ControlLayout.Alternative.ToString();
        static readonly GameAction[] Actions = (GameAction[])Enum.GetValues(typeof(GameAction));
        static string[] actionNames;

        static string ActionName(GameAction a)
        {
            if (actionNames == null)
            {
                int max = 0;
                foreach (var b in Actions) max = Math.Max(max, (int)b);
                var names = new string[max + 1];
                foreach (var b in Actions) names[(int)b] = b.ToString();
                actionNames = names;
            }
            int i = (int)a;
            return i >= 0 && i < actionNames.Length && actionNames[i] != null ? actionNames[i] : a.ToString();
        }

        /// <summary>The gamepad button of <paramref name="a"/> (the player's choice, else the default).</summary>
        public static string Pad(GameSettings s, GameAction a)
        {
            var o = Find(s, ControlLayout.Classic, a, true);
            return o != null && !string.IsNullOrEmpty(o.control) ? o.control : DefaultPad(a);
        }

        /// <summary>The action that already uses <paramref name="control"/> in the current layout (keyboard) or on the
        /// pad, other than <paramref name="except"/>; null when free.</summary>
        public static GameAction? UsedBy(GameSettings s, string control, bool pad, GameAction except)
        {
            foreach (GameAction b in Enum.GetValues(typeof(GameAction)))
            {
                if (b == except) continue;
                if (pad ? Pad(s, b) == control : Key(s, b) == control) return b;
            }
            return null;
        }

        /// <summary>Binds <paramref name="a"/> to <paramref name="control"/> (keyboard of the current layout, or pad). Never
        /// refuses a free key; returns the action that also has it now (the screen warns and offers to swap), or null.</summary>
        public static GameAction? Bind(GameSettings s, GameAction a, string control, bool pad)
        {
            if (s == null || string.IsNullOrEmpty(control)) return null;
            var clash = UsedBy(s, control, pad, a);
            Set(s, a, control, pad);
            return clash;
        }

        /// <summary>Gives <paramref name="other"/> the key <paramref name="a"/> had before (the swap the warning offers).</summary>
        public static void Swap(GameSettings s, GameAction other, string previousOfA, bool pad) => Set(s, other, previousOfA, pad);

        static void Set(GameSettings s, GameAction a, string control, bool pad)
        {
            s.bindings ??= new List<BindingOverride>();
            var layout = Layout(s);
            string def = pad ? DefaultPad(a) : DefaultKey(layout, a);
            var o = Find(s, layout, a, pad);
            if (control == def) { if (o != null) s.bindings.Remove(o); return; }
            if (o == null) s.bindings.Add(o = new BindingOverride { layout = pad ? "" : layout.ToString(), action = a.ToString(), pad = pad });
            o.control = control;
        }

        /// <summary>"Restablecer": forgets the player's keys of the current layout (<paramref name="pad"/> false) or the
        /// pad's buttons.</summary>
        public static void Reset(GameSettings s, bool pad)
        {
            if (s?.bindings == null) return;
            string ln = Layout(s).ToString();
            s.bindings.RemoveAll(o => o == null || o.pad == pad && (pad || o.layout == ln));
        }

        /// <summary>Pairs of actions sharing a key in the current layout (keyboard) or on the pad.</summary>
        public static List<(GameAction, GameAction)> Conflicts(GameSettings s, bool pad)
        {
            var r = new List<(GameAction, GameAction)>();
            var all = (GameAction[])Enum.GetValues(typeof(GameAction));
            for (int i = 0; i < all.Length; i++)
            for (int j = i + 1; j < all.Length; j++)
            {
                string x = pad ? Pad(s, all[i]) : Key(s, all[i]), y = pad ? Pad(s, all[j]) : Key(s, all[j]);
                if (!string.IsNullOrEmpty(x) && x == y) r.Add((all[i], all[j]));
            }
            return r;
        }

        /// <summary>The name of a keyboard key for prompts ("Z", "↑", "Espacio"). <paramref name="word"/> turns a word key
        /// ("space", "shift", "enter") into the current language (Loc "key.&lt;name&gt;"); null leaves the English word.</summary>
        public static string KeyLabel(string control, Func<string, string> word = null)
        {
            if (string.IsNullOrEmpty(control)) return "";
            switch (control)
            {
                case "upArrow": return "↑";
                case "downArrow": return "↓";
                case "leftArrow": return "←";
                case "rightArrow": return "→";
                case "escape": return "Esc";
                case "tab": return "Tab";
                case "space": case "enter": case "numpadEnter": case "backspace":
                case "leftShift": case "rightShift": case "leftCtrl": case "rightCtrl": case "leftAlt": case "rightAlt":
                    return word?.Invoke(control) ?? Title(control);
            }
            if (control.Length == 1) return control.ToUpperInvariant();
            if (control.StartsWith("digit") && control.Length == 6) return control.Substring(5);
            if (control.StartsWith("numpad") && control.Length == 7) return "Num " + control.Substring(6);
            return Title(control);
        }

        /// <summary>The name of a gamepad control for prompts (Xbox names: "A", "LB", "RT", "View").</summary>
        public static string PadLabel(string control) => control switch
        {
            "buttonSouth" => "A",
            "buttonEast" => "B",
            "buttonWest" => "X",
            "buttonNorth" => "Y",
            "leftShoulder" => "LB",
            "rightShoulder" => "RB",
            "leftTrigger" => "LT",
            "rightTrigger" => "RT",
            "select" => "View",
            "start" => "Menu",
            "leftStickPress" => "L3",
            "rightStickPress" => "R3",
            _ => control ?? "",
        };

        /// <summary>The prompt label of <paramref name="a"/>: the bound key, or the pad's button when
        /// <paramref name="gamepad"/> (the directions on a pad are arrows: the stick).</summary>
        public static string Label(GameSettings s, GameAction a, bool gamepad, Func<string, string> word = null)
        {
            if (gamepad)
            {
                switch (a)
                {
                    case GameAction.Up: return "↑";
                    case GameAction.Down: return "↓";
                    case GameAction.Left: return "←";
                    case GameAction.Right: return "→";
                }
                return PadLabel(Pad(s, a));
            }
            return KeyLabel(Key(s, a), word);
        }

        /// <summary>Replaces the action tokens of <paramref name="text"/> ("{charge}", "{up}", "{down} + {punch}") with
        /// <paramref name="label"/> of each action; unknown tokens and "{0}" placeholders are left as they are.</summary>
        public static string Expand(string text, Func<GameAction, string> label)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf('{', i);
                if (open < 0) { sb.Append(text, i, text.Length - i); break; }
                int close = text.IndexOf('}', open + 1);
                if (close < 0) { sb.Append(text, i, text.Length - i); break; }
                sb.Append(text, i, open - i);
                string name = text.Substring(open + 1, close - open - 1);
                if (TryAction(name, out var a)) sb.Append(label(a));
                else sb.Append(text, open, close - open + 1);
                i = close + 1;
            }
            return sb.ToString();
        }

        /// <summary>The action of a token name ("charge" → <see cref="GameAction.Charge"/>), case-insensitive.</summary>
        public static bool TryAction(string name, out GameAction a)
        {
            a = default;
            if (string.IsNullOrEmpty(name) || char.IsDigit(name[0])) return false;
            return Enum.TryParse(name, true, out a) && Enum.IsDefined(typeof(GameAction), a);
        }

        static string Title(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
