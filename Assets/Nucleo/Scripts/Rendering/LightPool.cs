using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>A local pool of warm light inside a zone's light (design/arte/luz-zonas.md, "Luz local"): a camp's fire or
    /// lamp lifts the zone's exposure back in stepped rings round a point, so small things there read in a dark zone (the
    /// Grieta stays dark everywhere else). Every number comes from data (campamento.json, "light").</summary>
    [Serializable]
    public sealed class LightPoolDef
    {
        /// <summary>Centre, metres, local to the owner (x right, y up, z to the back).</summary>
        public float[] at = Array.Empty<float>();
        /// <summary>Half-width and half-height of the pool (m): an ellipse, wider than tall (light along the ground). Empty: no pool.</summary>
        public float[] radius = Array.Empty<float>();
        /// <summary>Exposure at the centre (the zone's own exposure applies at the edge); must be above the zone's.</summary>
        public float exposure = 0.7f;
        /// <summary>Share of the radius that fades to the zone's light (0-1); inside it the pool is flat, full light.</summary>
        public float edge = 1f;
        /// <summary>Warm light added to the darks at full pool (linear, e.g. 0.01): firelight fills the shadows a little.</summary>
        public float lift;
        /// <summary>Rim light strength on top edges at full pool (0-1; the zone's own rimK is the floor) and the depth step (m)
        /// that makes a rim there (smaller than the zone's: the camp's small things get an edge of firelight).</summary>
        public float rim, rimGap = 0.4f;
        /// <summary>Number of value steps (rings, not a gradient: pixel art).</summary>
        public float steps = 3f;
        /// <summary>Warm tint (hex) and how far the lit colours are pulled to it (0-1).</summary>
        public string color = "f5b45c";
        /// <summary>Tint strength.</summary>
        public float colorK = 0.2f;
        /// <summary>Share of the pool behind the play plane (deeper than the zone's rimMaxDepth): the background barely.</summary>
        public float far = 0.35f;
        /// <summary>True if the pool has a usable shape (a positive radius on both axes).</summary>
        public bool Valid => radius != null && radius.Length > 1 && radius[0] > 0f && radius[1] > 0f;
    }

    /// <summary>Pushes one <see cref="LightPoolDef"/> to the composite (globals <c>_NucleoLightPool*</c>) while enabled, in
    /// low-res pixels of the pixel camera; clears it when disabled or destroyed. One pool on screen at a time (the last
    /// one enabled wins).</summary>
    [DefaultExecutionOrder(1000)] // after PixelCameraRig.LateUpdate has snapped the camera this frame
    public sealed class LightPool : MonoBehaviour
    {
        /// <summary>The pool's look.</summary>
        public LightPoolDef Def;
        /// <summary>Fade (0-1), e.g. while the set appears.</summary>
        public float Strength = 1f;
        /// <summary>If set, the pool's centre is moved here every frame before it is pushed (a light carried along, e.g.
        /// round the golem in a dark shaft); null: the pool stays where it was placed.</summary>
        public Func<Vector3> Follow;

        static LightPool active;
        PixelCameraRig rig;

        void OnEnable() => active = this;

        void OnDisable()
        {
            if (active != this) return;
            active = null;
            Clear();
        }

        /// <summary>Removes any pool from the composite.</summary>
        public static void Clear() => Shader.SetGlobalVector("_NucleoLightPoolP", Vector4.zero);

        void LateUpdate()
        {
            if (active != this || Def == null || !Def.Valid) return;
            if (Follow != null) transform.position = Follow();
            if (rig == null) rig = FindAnyObjectByType<PixelCameraRig>();
            var cam = rig != null ? rig.ColorCamera : null;
            if (cam == null || cam.targetTexture == null) { Clear(); return; }
            Vector3 v = cam.WorldToViewportPoint(transform.position);
            if (v.z <= 0f) { Clear(); return; }
            float w = cam.targetTexture.width, h = cam.targetTexture.height;
            // the radius at the pool's own depth (perspective camera): metres to pixels through the projection
            Vector3 side = cam.WorldToViewportPoint(transform.position + cam.transform.right * Def.radius[0]);
            Vector3 up = cam.WorldToViewportPoint(transform.position + cam.transform.up * Def.radius[1]);
            var centre = new Vector2(Mathf.Round(v.x * w), Mathf.Round(v.y * h)); // whole texels: the rings stay on the grid
            var r = new Vector2(Mathf.Abs(side.x - v.x) * w, Mathf.Abs(up.y - v.y) * h);
            Shader.SetGlobalVector("_NucleoLightPool", new Vector4(centre.x, centre.y, Mathf.Max(1f, r.x), Mathf.Max(1f, r.y)));
            Shader.SetGlobalVector("_NucleoLightPoolP", new Vector4(Def.exposure, Mathf.Max(1f, Def.steps), Def.far, Mathf.Clamp01(Strength)));
            var c = ZoneLight.Lin(string.IsNullOrEmpty(Def.color) ? "ffffff" : Def.color); c.w = Def.colorK;
            Shader.SetGlobalVector("_NucleoLightPoolC", c);
            Shader.SetGlobalVector("_NucleoLightPoolE", new Vector4(Mathf.Clamp(Def.edge, 0.05f, 1f), Mathf.Max(0f, Def.lift), Mathf.Clamp01(Def.rim), Mathf.Max(0.05f, Def.rimGap)));
        }
    }
}
