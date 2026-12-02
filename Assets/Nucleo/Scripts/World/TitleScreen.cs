using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Rendering;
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
            /// <summary>Zone name of the save room, completion percent.</summary>
            public string Zone; public int Percent;
        }

        /// <summary>True while the title is shown.</summary>
        public bool Open;

        readonly SlotInfo[] info = new SlotInfo[Slots];
        int sel, eraseArmed = -1;
        GUIStyle titleStyle, nameStyle, body, small;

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

        /// <summary>Reads the three slots.</summary>
        public void Refresh(IList<ZoneDef> zones, int vetaCount)
        {
            for (int i = 0; i < Slots; i++)
            {
                var si = new SlotInfo();
                try
                {
                    if (File.Exists(SlotPath(i)))
                    {
                        si.State = GameState.FromJson(File.ReadAllText(SlotPath(i)));
                        si.Percent = Completion.Percent(si.State, zones, vetaCount);
                        foreach (var z in zones) if (z.Find(si.State.saveRoom) != null) si.Zone = z.name;
                    }
                }
                catch (System.Exception e) { Debug.LogWarning($"[Title] slot {i + 1}: {e.Message}"); si.State = null; }
                info[i] = si;
            }
        }

        /// <summary>Reads input; returns the chosen slot (0-based) or -1.</summary>
        public int HandleInput()
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool go = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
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
            if (go) { eraseArmed = -1; return sel; }
            return -1;
        }

        /// <summary>Draws the title.</summary>
        public void Draw()
        {
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 92, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            nameStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 26 };
            body ??= new GUIStyle(GUI.skin.label) { fontSize = 19 };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            float W = Screen.width, H = Screen.height;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            float t = Mathf.Sin(Time.unscaledTime * 1.3f) * 0.5f + 0.5f;
            GUI.color = Color.Lerp(NucleoPalette.Hex("d97a3e"), NucleoPalette.Hex("f5b45c"), t);
            GUI.Label(new Rect(0, H * 0.1f, W, 120), "NÚCLEO", titleStyle);

            float w = Mathf.Min(620f, W * 0.5f), x = (W - w) / 2f, y = H * 0.36f, h = 96f;
            for (int i = 0; i < Slots; i++)
            {
                var si = info[i];
                var r = new Rect(x, y + i * (h + 16), w, h);
                bool on = i == sel;
                GUI.color = on ? new Color(0.05f, 0.12f, 0.11f, 0.92f) : new Color(0.02f, 0.05f, 0.05f, 0.75f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                if (on) { GUI.color = NucleoPalette.Hex("f5b45c"); GUI.DrawTexture(new Rect(r.x, r.y, 4, r.height), Texture2D.whiteTexture); }
                GUI.color = on ? Color.white : new Color(1, 1, 1, 0.7f);
                if (si?.State == null)
                {
                    GUI.Label(new Rect(r.x + 28, r.y + 30, w, 36), $"{i + 1}    Nueva partida", nameStyle);
                    continue;
                }
                var s = si.State;
                GUI.Label(new Rect(r.x + 28, r.y + 14, w, 36), $"{i + 1}    {si.Zone ?? "—"}", nameStyle);
                GUI.color = NucleoPalette.Hex("f5b45c");
                GUI.Label(new Rect(r.x + w - 130, r.y + 14, 110, 36), $"{si.Percent} %", new GUIStyle(nameStyle) { alignment = TextAnchor.UpperRight });
                GUI.color = new Color(1, 1, 1, 0.65f);
                GUI.Label(new Rect(r.x + 62, r.y + 54, w, 28), $"{Completion.Time(s.playTime)}   ·   fragmentos {s.fragments}/{Completion.Fragments}   ·   vetas {s.ownedVetas?.Count ?? 0}", body);
                if (eraseArmed == i)
                {
                    GUI.color = NucleoPalette.Hex("e86f7c");
                    GUI.Label(new Rect(r.x, r.y + 54, w - 20, 28), "Borrar: pulsa otra vez", new GUIStyle(body) { alignment = TextAnchor.UpperRight });
                }
            }
            GUI.color = new Color(1, 1, 1, 0.5f);
            GUI.Label(new Rect(0, H - 60, W, 30), "W/S elegir   ·   J / Intro empezar   ·   Retroceso dos veces: borrar", small);
            GUI.color = Color.white;
        }
    }
}
