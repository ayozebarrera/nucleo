using System;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>The title's look (Resources/titulo.json; plan in design/arte/titulo.md): the 2D logo (TitleLogo) laid over a
    /// blurred room of the game, and where the menu goes.</summary>
    [Serializable]
    public sealed class TitleLookDef
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>Grid width (px) of the logo's ink (TELLUR's width) on the title, and the grid y (px) of its top
        /// (HEART OF's caps) on a 360-high grid; a taller grid (16:10) moves logo and menu down by half the extra.</summary>
        public float logoWidth = 330f, logoTop = 56f;
        /// <summary>The trailer's closing card (<c>-nucleoTitleCentered</c>): the ink's grid width, centred across, and how
        /// far below the grid's middle (px) its centre sits (over the heart in N3).</summary>
        public float centredWidth = 336f, centredDrop = 18f;
        /// <summary>The room of the game drawn behind (its zone's biome and light), and the framing's centre in room metres
        /// (none: the room's centre). <c>-nucleoTitleRoom ID[:x,y]</c> overrides both (QA, trying rooms).</summary>
        public string room = "B1";
        /// <summary>Framing centre (room metres); empty = the room's centre.</summary>
        public float[] frame = Array.Empty<float>();
        /// <summary>The camera's slow sideways drift (m) and its period (s).</summary>
        public float driftAmplitude = 1.3f, driftPeriod = 28f;
        /// <summary>Pixels nearer than this (view m) are not lit by the zone's light (the composite's title treatment;
        /// kept from the carved letters so the room looks as it was chosen).</summary>
        public float heroDepth = 16f;
        /// <summary>The room behind: blurred from this view depth (m), over a disc of this radius (low px; 0 = sharp).</summary>
        public float blurFrom = 16f, blurRadius = 2f;
        /// <summary>Brightness of the blurred room (1 unchanged): a little darker so the logo and the menu stand out.</summary>
        public float backBrightness = 0.8f;
        /// <summary>Grid gap (px) between the logo's ink bottom and the menu.</summary>
        public float menuGap = 16f;
        /// <summary>The menu's top (grid px on a 360-high grid, at least menuGap under the logo) and the slots' spacing.</summary>
        public float menuTop = 200f, slotGap = 5f;

        /// <summary>Parses the json, or the defaults when it is missing or broken.</summary>
        public static TitleLookDef FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new TitleLookDef();
            try { return JsonUtility.FromJson<TitleLookDef>(json) ?? new TitleLookDef(); }
            catch (ArgumentException e) { Debug.LogWarning("[Title] titulo.json: " + e.Message); return new TitleLookDef(); }
        }
    }

    /// <summary>
    /// The title's set (design/arte/titulo.md): reads the look and turns the composite's title treatment (the room behind
    /// blurred and a little darker) on and off. The logo itself is drawn by the GUI (TitleScreen, TitleLogo).
    /// </summary>
    public sealed class TitleProps : MonoBehaviour
    {
        /// <summary>Resources name of the look's data.</summary>
        public const string Resource = "titulo";

        /// <summary>The look in use.</summary>
        public TitleLookDef Def { get; private set; }

        /// <summary>Reads the look (Resources/titulo.json).</summary>
        public void Build()
        {
            var ta = Resources.Load<TextAsset>(Resource);
            Def = TitleLookDef.FromJson(ta != null ? ta.text : null);
        }

        /// <summary>Turns the composite's title treatment on or off.</summary>
        public void Show(bool on) =>
            Shader.SetGlobalVector("_NucleoTitle", on && Def != null ? new Vector4(Def.heroDepth, Def.blurFrom, Def.blurRadius, Def.backBrightness) : Vector4.zero);

        void OnDestroy() => Shader.SetGlobalVector("_NucleoTitle", Vector4.zero);
    }
}
