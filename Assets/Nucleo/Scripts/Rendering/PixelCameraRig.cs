using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nucleo.Rendering
{
    /// <summary>
    /// Real low-resolution pixel-art rendering of a 3D scene (t3ssel8r approach).
    /// Two orthographic cameras render the scene into small targets: colour, and normal+depth (same shaders, told apart
    /// by their near plane — see NucleoCommon.hlsl). The cameras sit on the pixel grid: the wanted position is
    /// expressed in camera space, rounded to whole texels, and the rounding remainder is passed to the composite, which
    /// shifts the upscaled image by that sub-texel amount. The world never swims; the scroll stays smooth.
    /// A third camera runs the composite (outlines, sky, palette, zone light) once per low-res texel into a low-res target,
    /// and a fourth draws that target to the screen at the integer scale with the sub-texel shift. The composite's result
    /// depends only on the low-res texel, so this is the same picture as running it per screen pixel, at 1/scale² of the
    /// cost (9x less at 1080p, 36x at 4K): the palette loop was the heaviest GPU work of the game.
    /// </summary>
    public sealed class PixelCameraRig : MonoBehaviour
    {
        /// <summary>Near plane of the colour camera.</summary>
        public const float ColorNear = 0.3f;
        /// <summary>Near plane of the normal camera — must match NUCLEO_NORMAL_NEAR in NucleoCommon.hlsl.</summary>
        public const float NormalPassNear = 0.31f;
        /// <summary>Far plane — must match NUCLEO_FAR.</summary>
        public const float Far = 200f;
        /// <summary>Layer used only by the composite quad.</summary>
        public const int CompositeLayer = 31;

        /// <summary>World units covered by one low-res pixel.</summary>
        [SerializeField] float texelWorld = 0.056f;
        /// <summary>Wanted low-res height; the integer scale is the screen height divided by this, rounded.</summary>
        [SerializeField] int targetLowHeight = 270;

        /// <summary>Where the camera wants to be (world), before snapping. Shake and follow write here.</summary>
        public Vector3 Position { get; set; }
        /// <summary>Camera orientation (fixed for a side view).</summary>
        public Quaternion Rotation { get; set; } = Quaternion.identity;
        /// <summary>The composite material, to toggle palette / outlines.</summary>
        public Material Composite { get; private set; }
        Material upscale;
        /// <summary>Integer upscale in use.</summary>
        public int Scale { get; private set; }
        /// <summary>World units per low-res pixel.</summary>
        public float TexelWorld => texelWorld;
        /// <summary>World height covered by the view (at the play plane when in perspective).</summary>
        public float ViewHeight { get; private set; }
        /// <summary>Distance from the camera to the play plane in perspective mode; 0 = orthographic.</summary>
        public float PlaneDistance { get; private set; }

        Camera colorCam, normalCam, screenCam, compositeCam;

        /// <summary>The low-res colour camera (for projecting world points to the screen).</summary>
        public Camera ColorCamera => colorCam;
        RenderTexture colorRT, normalRT, compositeRT;
        Transform quad, lowQuad;
        int lastW, lastH;

        /// <summary>
        /// The world is stopped under a screen that covers it (the map and the inventory, ModalPause.MapFreezes): the
        /// low-res world is drawn once more and then kept, and only the screen camera upscales it every frame. Same
        /// pixels (nothing in the world moves at time scale 0) for a fraction of the cost: no world draw calls while
        /// the screen is open. Off: everything renders every frame again from that very frame.
        /// </summary>
        public bool Hold { get; set; }

        /// <summary>
        /// Whether <see cref="Hold"/> may actually rest the world cameras. Metal only for now: the hold was verified on
        /// macOS only, and on a Windows PC (D3D11) the world under the map showed as a blurred grey-blue gradient, on
        /// the same screens where the cached UI layers (PixelUi.Cache.cs) broke. Elsewhere the world keeps rendering
        /// under the map as before the hold (same pixels, more cost). The setter overrides it (tests, QA).
        /// </summary>
        public static bool HoldVerified
        {
            get => holdVerified ??= SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Metal;
            set => holdVerified = value;
        }
        static bool? holdVerified;

        /// <summary>True while the world cameras are off and the last world frame is shown (QA, tests).</summary>
        public bool Held { get; private set; }

        readonly Nucleo.Gameplay.WorldHold hold = new();
        bool targetsNew;

        /// <summary>Builds the cameras and the composite quad.</summary>
        /// <param name="viewHeight">World height shown on screen (at the play plane in perspective).</param>
        /// <param name="lowHeight">Low-res height; 0 renders at full screen resolution (no pixelation).</param>
        /// <param name="planeDistance">Perspective camera distance to the play plane; 0 for orthographic.</param>
        public void Init(Shader compositeShader, Color clear, float viewHeight, int lowHeight, float planeDistance)
        {
            ViewHeight = viewHeight; PlaneDistance = planeDistance;
            targetLowHeight = lowHeight > 0 ? lowHeight : Mathf.Max(1, Screen.height);
            texelWorld = viewHeight / targetLowHeight;
            Composite = new Material(compositeShader) { name = "Composite" };
            upscale = new Material(compositeShader) { name = "CompositeUpscale" };
            upscale.SetFloat("_UpscalePass", 1f);
            colorCam = MakeCam("PixelColorCam", ColorNear, -2, clear);
            normalCam = MakeCam("PixelNormalCam", NormalPassNear, -1, new Color(0, 0, 0, 1));
            var nd = normalCam.GetUniversalAdditionalCameraData();
            nd.renderShadows = false; nd.requiresDepthTexture = false; nd.requiresColorTexture = false;
            var cd = colorCam.GetUniversalAdditionalCameraData();
            cd.requiresDepthTexture = true; cd.requiresColorTexture = true;
            // The cameras are built in code, so nothing else gives the scene its ear: without a listener Unity plays
            // no audio at all. It rides on the world camera so spatial sounds pan around what the player sees.
            if (FindAnyObjectByType<AudioListener>() == null) colorCam.gameObject.AddComponent<AudioListener>();

            var sgo = new GameObject("PixelScreenCam");
            sgo.transform.SetParent(transform, false);
            screenCam = sgo.AddComponent<Camera>();
            screenCam.orthographic = true;
            screenCam.cullingMask = 1 << CompositeLayer;
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.depth = 0;
            screenCam.nearClipPlane = 0.1f; screenCam.farClipPlane = 10f;
            screenCam.transform.position = new Vector3(0, -5000, -5);
            var sd = screenCam.GetUniversalAdditionalCameraData();
            sd.renderShadows = false; sd.renderPostProcessing = false;

            quad = MakeQuad("CompositeQuad", new Vector3(0, -5000, 0), upscale);
            // the low-res composite: its own camera and quad, far below the screen quad (out of the screen camera's view)
            var lgo = new GameObject("PixelCompositeCam");
            lgo.transform.SetParent(transform, false);
            compositeCam = lgo.AddComponent<Camera>();
            compositeCam.orthographic = true;
            compositeCam.cullingMask = 1 << CompositeLayer;
            compositeCam.clearFlags = CameraClearFlags.SolidColor;
            compositeCam.backgroundColor = Color.black;
            compositeCam.depth = -0.5f; // after the colour (-2) and normal (-1) passes, before the screen (0)
            compositeCam.allowMSAA = false; compositeCam.allowHDR = false;
            compositeCam.nearClipPlane = 0.1f; compositeCam.farClipPlane = 10f;
            compositeCam.transform.position = new Vector3(0, -9000, -5);
            var ld = compositeCam.GetUniversalAdditionalCameraData();
            ld.renderShadows = false; ld.renderPostProcessing = false; ld.requiresDepthTexture = false; ld.requiresColorTexture = false;
            lowQuad = MakeQuad("CompositeLowQuad", new Vector3(0, -9000, 0), Composite);
            NucleoPalette.PushGlobals();
        }

        Transform MakeQuad(string name, Vector3 at, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.layer = CompositeLayer;
            q.transform.SetParent(transform, false);
            q.transform.position = at;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q.transform;
        }

        Camera MakeCam(string name, float near, int depth, Color clear)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Camera>();
            c.orthographic = true;
            c.nearClipPlane = near; c.farClipPlane = Far;
            c.cullingMask = ~(1 << CompositeLayer);
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = clear;
            c.depth = depth;
            c.allowMSAA = false; c.allowHDR = false;
            return c;
        }

        void EnsureTargets()
        {
            int w = Screen.width, h = Screen.height;
            if (w == lastW && h == lastH && colorRT != null) return;
            lastW = w; lastH = h;
            targetsNew = true; // new targets are empty: the world is drawn into them once before it can be held
            Scale = Mathf.Max(1, Mathf.RoundToInt(h / (float)targetLowHeight));
            int lowW = Mathf.CeilToInt(w / (float)Scale), lowH = Mathf.CeilToInt(h / (float)Scale);
            int rw = lowW + 2, rh = lowH + 2; // one texel of margin on each side for the sub-texel shift
            if (colorRT != null) { colorRT.Release(); normalRT.Release(); compositeRT.Release(); }
            // the composite's result per texel (with a depth buffer: URP's render graph will not draw a camera into a target
            // without one); same encoding as the back buffer (sRGB 8-bit in linear colour space), so
            // the upscale writes the very bytes the per-pixel composite wrote
            compositeRT = new RenderTexture(rw, rh, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { filterMode = FilterMode.Point, name = "PixelComposite" };
            compositeRT.Create();
            compositeCam.targetTexture = compositeRT;
            compositeCam.orthographicSize = rh * 0.5f;
            lowQuad.localScale = new Vector3(rw, rh, 1);
            Shader.SetGlobalTexture("_NucleoCompositeTex", compositeRT);
            colorRT = new RenderTexture(rw, rh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point, name = "PixelColor" };
            normalRT = new RenderTexture(rw, rh, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, name = "PixelNormal" };
            colorRT.Create(); normalRT.Create();
            colorCam.targetTexture = colorRT; normalCam.targetTexture = normalRT;
            texelWorld = ViewHeight / lowH;
            if (PlaneDistance > 0f)
            {
                float fov = 2f * Mathf.Atan(rh * texelWorld * 0.5f / PlaneDistance) * Mathf.Rad2Deg;
                colorCam.orthographic = normalCam.orthographic = false;
                colorCam.fieldOfView = normalCam.fieldOfView = fov;
            }
            else colorCam.orthographicSize = normalCam.orthographicSize = rh * texelWorld * 0.5f;
            Shader.SetGlobalTexture("_NucleoColorTex", colorRT);
            Shader.SetGlobalTexture("_NucleoNormalTex", normalRT);
            Shader.SetGlobalVector("_NucleoLowSize", new Vector4(rw, rh, 1f / rw, 1f / rh));
            Vector2 origin = new Vector2((w - lowW * Scale) * 0.5f, (h - lowH * Scale) * 0.5f);
            Shader.SetGlobalVector("_NucleoScreenMap", new Vector4(Scale, 0, origin.x, origin.y));
            screenCam.orthographicSize = h * 0.5f;
            quad.localScale = new Vector3(w, h, 1);
            Debug.Log($"[PixelCameraRig] screen {w}x{h}, scale {Scale}, low-res {lowW}x{lowH} (+margin), texel {texelWorld} m");
        }

        void LateUpdate()
        {
            if (colorCam == null) return;
            EnsureTargets();
            // Held: the world cameras rest and the composite texture keeps the last world frame (see Hold).
            bool keep = hold.Step(Hold && HoldVerified, targetsNew);
            targetsNew = false;
            if (keep != Held) { Held = keep; colorCam.enabled = normalCam.enabled = compositeCam.enabled = !keep; }
            // Snap in camera space: x/y to whole texels, depth untouched.
            Vector3 local = Quaternion.Inverse(Rotation) * Position;
            float sx = Mathf.Round(local.x / texelWorld), sy = Mathf.Round(local.y / texelWorld);
            Vector3 snapped = new Vector3(sx * texelWorld, sy * texelWorld, local.z);
            Vector3 world = Rotation * snapped;
            colorCam.transform.SetPositionAndRotation(world, Rotation);
            normalCam.transform.SetPositionAndRotation(world, Rotation);
            Vector2 sub = new Vector2(local.x / texelWorld - sx, local.y / texelWorld - sy);
            Shader.SetGlobalVector("_NucleoSubOffset", new Vector4(sub.x, sub.y, sx, sy));
        }

        void OnDestroy()
        {
            if (colorRT != null) { colorRT.Release(); normalRT.Release(); compositeRT.Release(); }
        }
    }
}
