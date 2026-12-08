using System.Collections;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // ------------------------------------------------------------------ gamma self-check. In linear colour space the kit's
    // colours only come out right if the screen encodes what IMGUI writes (linear->sRGB). On macOS (Metal) it does, and the
    // kit hands IMGUI linear tints (Out). On a Windows PC (D3D11 and D3D12) the whole kit came out one decode too dark and
    // saturated (amber turned red, cream yellow, the green stone near black) while the world, which URP writes itself, was
    // right: there the IMGUI output is not encoded. Nothing about the device says so beforehand, so it is measured: once at
    // startup and after a resolution change, a mid grey is drawn through the kit's tint path and through the
    // NucleoUiLayer pass, and read back from the screen (UiGamma decides). Dark tints: tints are handed as authored
    // (TintRaw). Dark pass: the pass encodes in the shader (_Encode). -nucleoUiGamma auto|fix|off forces it.
    public static partial class PixelUi
    {
        /// <summary>True when tints are handed to IMGUI as authored (sRGB) instead of linearised: the screen does not
        /// encode IMGUI's output (set by the gamma check or -nucleoUiGamma fix).</summary>
        public static bool TintRaw { get; private set; }

        /// <summary>True when the NucleoUiLayer pass (title logo) encodes to sRGB in the shader.</summary>
        public static bool ShaderEncode { get; private set; }

        // Bumped whenever the compensation changes: recorded draws (Memo) hold the old colours and are made again.
        internal static int GammaGeneration;

        /// <summary>Sets the compensation (the gamma check; tests).</summary>
        public static void SetGamma(bool tintRaw, bool shaderEncode)
        {
            if (tintRaw == TintRaw && shaderEncode == ShaderEncode) return;
            TintRaw = tintRaw; ShaderEncode = shaderEncode;
            GammaGeneration++;
        }

        /// <summary>Sets a NucleoUiLayer material's encode to the current compensation.</summary>
        public static void ApplyEncode(Material m)
        {
            if (m != null) m.SetFloat("_Encode", ShaderEncode ? 1f : 0f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetGamma() { TintRaw = false; ShaderEncode = false; GammaGeneration = 0; }
    }

    /// <summary>Runs the gamma self-check of <see cref="PixelUi"/> (see PixelUi.Gamma.cs): draws two small grey
    /// patches for one frame in the screen's left corners and reads them back at the end of that frame.</summary>
    public sealed class PixelUiGammaProbe : MonoBehaviour
    {
        const int Patch = 8;          // screen pixels per patch side
        const int FirstFrame = 10;    // the first check, once the window has settled
        const int AfterResize = 5;    // frames after a resolution change
        const int Retries = 3;        // unclear readings tried again, 30 frames apart

        static PixelUiGammaProbe instance;

        UiGamma.Mode mode;
        int due = -1, tries, lastW, lastH;
        bool armed, drew;
        Texture2D grey;
        Material mat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null || Application.isBatchMode) return;
            var go = new GameObject("PixelUi gamma probe");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PixelUiGammaProbe>();
        }

        void Awake()
        {
            useGUILayout = false;
            mode = UiGamma.ParseMode(System.Environment.GetCommandLineArgs());
            if (mode == UiGamma.Mode.Fix) PixelUi.SetGamma(true, true); // right from the first frame
            lastW = Screen.width; lastH = Screen.height;
            due = Time.frameCount + FirstFrame;
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH)
            {
                lastW = Screen.width; lastH = Screen.height;
                if (!armed) { due = Time.frameCount + AfterResize; tries = 0; }
            }
            if (due < 0 || armed || Time.frameCount < due) return;
            due = -1; armed = true; drew = false;
            StartCoroutine(ReadBack());
        }

        void OnGUI()
        {
            GUI.depth = -10000; // over everything
            if (!armed || Event.current == null || Event.current.type != EventType.Repaint) return;
            if (grey == null)
            {
                grey = new Texture2D(2, 2, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, UnityEngine.Experimental.Rendering.TextureCreationFlags.None)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "PixelUi gamma probe" };
                byte g = (byte)UiGamma.ExpectedByte;
                grey.SetPixels32(new[] { new Color32(g, g, g, 255), new Color32(g, g, g, 255), new Color32(g, g, g, 255), new Color32(g, g, g, 255) });
                grey.Apply(false, true);
            }
            if (mat == null)
            {
                var sh = Resources.Load<Shader>("NucleoUiLayer");
                if (sh != null && sh.isSupported)
                {
                    mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    mat.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.One);
                    mat.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetFloat("_Encode", 0f); // measures the pass as it is, uncompensated
                }
            }
            var m0 = GUI.matrix; var c0 = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            // The kit's tint path as it is without compensation (Out of an sRGB grey, white mask), measured in both left
            // corners (whichever way up the capture comes back, one of them is read).
            float g01 = UiGamma.Probe, lin = Mathf.GammaToLinearSpace(g01);
            foreach (float y in new[] { 0f, Screen.height - Patch })
            {
                GUI.color = new Color(lin, lin, lin, 1f);
                GUI.DrawTexture(new Rect(0, y, Patch, Patch), Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (mat != null) Graphics.DrawTexture(new Rect(Patch, y, Patch, Patch), grey, mat);
            }
            GUI.matrix = m0; GUI.color = c0;
            drew = true;
        }

        IEnumerator ReadBack()
        {
            yield return new WaitForEndOfFrame();
            armed = false;
            if (!drew) { Retry("no repaint"); yield break; }
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex == null) { Retry("no capture"); yield break; }
            float sx = tex.width / (float)Mathf.Max(1, Screen.width), sy = tex.height / (float)Mathf.Max(1, Screen.height);
            int Read(float gx, float gy) // GUI coordinates (y down) to texture rows (y up)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(gx * sx), 0, tex.width - 1);
                int y = Mathf.Clamp(tex.height - 1 - Mathf.RoundToInt(gy * sy), 0, tex.height - 1);
                Color32 c = tex.GetPixel(x, y);
                return (c.r + c.g + c.b + 1) / 3;
            }
            float half = Patch / 2f;
            int tintTop = Read(half, half), shadeTop = Read(Patch + half, half);
            int tintBot = Read(half, Screen.height - half), shadeBot = Read(Patch + half, Screen.height - half);
            int cw = tex.width, ch = tex.height;
            Destroy(tex);
            bool top = UiGamma.Classify(tintTop) != UiGamma.Reading.Unclear || UiGamma.Classify(tintBot) == UiGamma.Reading.Unclear;
            int tint = top ? tintTop : tintBot, shade = top ? shadeTop : shadeBot;
            var tintR = UiGamma.Classify(tint);
            var shadeR = mat != null ? UiGamma.Classify(shade) : UiGamma.Reading.Unclear;
            bool on = UiGamma.Compensate(mode, tintR, PixelUi.TintRaw);
            bool enc = UiGamma.Compensate(mode, shadeR, PixelUi.ShaderEncode);
            PixelUi.SetGamma(on, enc);
            string bb = shadeR == UiGamma.Reading.Correct ? "yes" : shadeR == UiGamma.Reading.Dark ? "no" : "unknown";
            Debug.Log($"[PixelUi] gamma check: read {tint} expected {UiGamma.ExpectedByte} → compensation {(on ? "on" : "off")} " +
                      $"(api={SystemInfo.graphicsDeviceType}, backbuffer sRGB={bb}; mode={mode}, tint={tintR}, pass read {shade} → encode {(enc ? "on" : "off")}, " +
                      $"dark would read {UiGamma.DarkByte}, corner={(top ? "top" : "bottom")}, colour space={QualitySettings.activeColorSpace}, " +
                      $"capture {cw}x{ch}, screen {Screen.width}x{Screen.height}, try {tries + 1})");
            if (tintR == UiGamma.Reading.Unclear && mode == UiGamma.Mode.Auto) Retry("unclear");
        }

        void Retry(string why)
        {
            if (tries >= Retries) { Debug.Log($"[PixelUi] gamma check gave up ({why}); compensation stays {(PixelUi.TintRaw ? "on" : "off")}"); return; }
            tries++;
            due = Time.frameCount + 30;
        }

        void OnDestroy()
        {
            if (grey != null) Destroy(grey);
            if (mat != null) Destroy(mat);
            if (instance == this) instance = null;
        }
    }
}
