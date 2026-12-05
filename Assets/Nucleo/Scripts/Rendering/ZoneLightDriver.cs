using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>Pushes the current biome's light (ZoneLight) to the shader globals after the game has set its own each frame.</summary>
    public sealed class ZoneLightDriver : MonoBehaviour
    {
        /// <summary>The zone light file (lights per biome).</summary>
        public ZoneLightFile File;
        /// <summary>Current biome id (null while the zone swaps its biome: the last light is kept).</summary>
        public Func<string> Biome;
        /// <summary>How cured the current zone's light is (0-1; mundo-vivo.md A.3); null = never.</summary>
        public Func<float> CuredK;
        /// <summary>Factors on (colorK, shaftStrength, rimK) by the room's life state (mundo-vivo.md A); null = none.</summary>
        public Func<Vector3> StateScale;
        /// <summary>Where the camera looks (xy: offset from the room's centre on the play plane, m) and the view's size (zw,
        /// m), for the shafts' parallax; null = the shafts keep still on screen.</summary>
        public Func<Vector4> ShaftCamera;
        /// <summary>True when the player asked for less motion (ShaftLifeDef.reducedMotion applies); null = never.</summary>
        public Func<bool> ReduceMotion;

        string biome, curedBiome; float curedAt = -1f; ZoneLightDef curedLight;
        ZoneLightDef scaledFrom, scaledLight; Vector3 scaledBy;

        void LateUpdate()
        {
            var b = Biome?.Invoke();
            if (!string.IsNullOrEmpty(b)) biome = b;
            float k = CuredK != null ? CuredK() : 0f;
            var light = File?.LightFor(biome);
            if (k > 0f && light != null)
            {
                // the cured light is a copy: made again only when the zone or the blend changes, not every frame
                if (curedBiome != biome || !Mathf.Approximately(curedAt, k)) { curedLight = ZoneLight.Cure(light, k); curedBiome = biome; curedAt = k; }
                light = curedLight;
            }
            var sk = StateScale != null ? StateScale() : Vector3.one;
            if (light != null && sk != Vector3.one)
            {
                if (scaledFrom != light || scaledBy != sk) { scaledLight = ZoneLight.Scale(light, sk); scaledFrom = light; scaledBy = sk; }
                light = scaledLight;
            }
            var drawn = ZoneLight.Apply(light);
            ZoneLight.Push(drawn);
            PushShafts(drawn);
        }

        string shaftBiome; ShaftLifeDef shaftDef, shaftDrawn; bool shaftReduced;

        // The shafts' motion (ShaftLife): resolved once per biome, the camera pushed every frame.
        void PushShafts(ZoneLightDef drawn)
        {
            if (File == null || ShaftCamera == null) { ShaftLife.Push(null, Vector2.zero, Vector2.one, false); return; }
            bool reduce = ReduceMotion != null && ReduceMotion();
            if (shaftDef == null || shaftBiome != biome || reduce != shaftReduced)
            { shaftDef = File.ShaftLifeFor(biome); shaftBiome = biome; shaftReduced = reduce; shaftDrawn = ShaftLife.Effective(shaftDef, reduce); }
            var cam = ShaftCamera();
            bool fan = drawn != null && drawn.shaftStrength > 0f;
            ShaftLife.Push(shaftDrawn, new Vector2(cam.x, cam.y), new Vector2(cam.z, cam.w), fan);
        }
    }
}
