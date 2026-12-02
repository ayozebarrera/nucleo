using Nucleo.Gameplay;
using Nucleo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// The altar screen (design/sistemas/vetas.md §3.6): opened by pressing up again while resting. Left: the curled
    /// giant's cracks, lit by the vetas set in them; right: the vetas found, with cost and effect. Up/down choose,
    /// punch sets or removes, jump closes. Nothing explains a refusal: the free cracks just flicker.
    /// </summary>
    public sealed class VetaScreen
    {
        /// <summary>True while the screen is shown.</summary>
        public bool Open { get; private set; }

        int sel;
        float refusedT = -10f;
        GUIStyle title, body, small;

        /// <summary>Shows the screen.</summary>
        public void Show() { Open = true; sel = 0; shownFrame = Time.frameCount; }
        int shownFrame = -10;

        /// <summary>Reads input; returns true on the frame the screen closes.</summary>
        public bool HandleInput(VetaLoadout loadout, GameState state)
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            int n = state.ownedVetas.Count;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool act = (kb != null && (kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool close = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
                || (Time.frameCount > shownFrame + 1 && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))); // interact opened it, interact closes it
            if (n > 0)
            {
                if (up) sel = (sel + n - 1) % n;
                if (down) sel = (sel + 1) % n;
                if (act)
                {
                    string id = state.ownedVetas[sel];
                    var r = loadout.IsEquipped(id) ? loadout.Unequip(id, true) : loadout.Equip(id, true);
                    if (r != VetaResult.Ok) refusedT = Time.unscaledTime;
                }
            }
            if (close) { Open = false; return true; }
            return false;
        }

        /// <summary>Draws the screen.</summary>
        public void Draw(VetaLoadout loadout, VetaCatalog catalog, GameState state, string altarName)
        {
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 24 };
            body ??= new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            float W = Screen.width, H = Screen.height;
            // The world stays visible on the left: the curled giant glowing in its altar is the picture.
            GUI.color = new Color(0f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = new Color(0.02f, 0.05f, 0.05f, 1f);
            GUI.DrawTexture(new Rect(W * 0.47f, 0, W * 0.53f, H), Texture2D.whiteTexture);
            GUI.color = NucleoPalette.Hex("f5b45c");
            GUI.Label(new Rect(W * 0.5f, 40, W * 0.4f, 36), altarName.ToUpperInvariant(), title);

            // Cracks: filled ones glow amber, free ones are dark; they flicker when something did not fit.
            int slots = loadout.Slots, used = loadout.UsedSlots;
            bool flicker = Time.unscaledTime - refusedT < 0.5f && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f;
            GUI.color = Color.white;
            GUI.Label(new Rect(W * 0.5f, 90, 140, 36), "Grietas", body);
            for (int i = 0; i < slots; i++)
            {
                Color c = i < used ? NucleoPalette.Hex("f5b45c") : (flicker ? NucleoPalette.Hex("fffbe3") : new Color(1, 1, 1, 0.18f));
                Diamond(new Vector2(W * 0.5f + 110 + i * 30, 104), 9f, c);
            }

            // Right: the list.
            var owned = state.ownedVetas;
            float x = W * 0.5f, y = 160f, w = W * 0.44f;
            if (owned.Count == 0)
            {
                GUI.color = new Color(1, 1, 1, 0.5f);
                GUI.Label(new Rect(x, y, w, 60), "Aún no has encontrado ninguna veta.", body);
            }
            for (int i = 0; i < owned.Count; i++)
            {
                var v = catalog.Find(owned[i]);
                if (v == null) continue;
                bool on = loadout.IsEquipped(v.id), fits = on || loadout.CanEquip(v.id, true) == VetaResult.Ok;
                GUI.color = i == sel ? NucleoPalette.Hex("f5b45c") : (fits ? Color.white : new Color(1, 1, 1, 0.35f));
                GUI.Label(new Rect(x, y + i * 34, w, 30), (i == sel ? "›  " : "   ") + v.name, body);
                for (int k = 0; k < v.cost; k++) Diamond(new Vector2(x + w - 150 + k * 20, y + i * 34 + 15), 6f, on ? NucleoPalette.Hex("f5b45c") : new Color(1, 1, 1, 0.35f));
                if (on) { GUI.color = NucleoPalette.Hex("4fd0c4"); GUI.Label(new Rect(x + w - 80, y + i * 34, 80, 30), "puesta", small); }
            }
            if (owned.Count > 0)
            {
                var v = catalog.Find(owned[Mathf.Clamp(sel, 0, owned.Count - 1)]);
                if (v != null)
                {
                    float dy = y + owned.Count * 34 + 30;
                    GUI.color = new Color(1, 1, 1, 0.15f); GUI.DrawTexture(new Rect(x, dy - 12, w, 1), Texture2D.whiteTexture);
                    GUI.color = NucleoPalette.Hex("f5b45c"); GUI.Label(new Rect(x, dy, w, 30), v.name, title);
                    GUI.color = Color.white; GUI.Label(new Rect(x, dy + 38, w, 90), v.desc, body);
                }
            }
            GUI.color = new Color(1, 1, 1, 0.55f);
            GUI.Label(new Rect(W * 0.47f, H - 56, W * 0.53f, 30), "W/S elegir   ·   J poner o quitar   ·   E o Espacio: cerrar", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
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
    }
}
