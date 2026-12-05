using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>How the light shafts move (Resources/luz-zonas.json, "shaftLife": one global block, and a block per biome
    /// that overrides only the values it sets; design/arte/luz-zonas.md "Haces vivos"). Two kinds of shaft read it: the
    /// composite's fan from the zone's key (NucleoComposite) and the world quads in NucleoLight mode 0 (far.rays, crystal
    /// rays, slits, moonbeams). Both are drawn in the shader; nothing here moves a transform.
    /// A negative value means "not set" (the global block, then <see cref="Defaults"/>, decides).</summary>
    [Serializable]
    public sealed class ShaftLifeDef
    {
        /// <summary>Parallax: share of the camera's offset (m) the light's foot slides by, against the camera, so the fan
        /// reads as light falling from the room's ceiling and not painted on the screen (0 = still on screen).</summary>
        public float parallax = -1f;
        /// <summary>Most the foot of a shaft slides away from where it rests (m), however far the camera goes (a hard
        /// clamp on the world quads; a soft one, tanh, on the composite's fan, so it keeps moving in long rooms).</summary>
        public float parallaxMax = -1f;
        /// <summary>Slow sway of a shaft about its top (degrees, peak).</summary>
        public float sway = -1f;
        /// <summary>Range of the periods of the sway and the breath (s); each shaft draws its own, out of step.</summary>
        public float periodMin = -1f, periodMax = -1f;
        /// <summary>Breath of a shaft's intensity: +- this share (0.15 = +-15 %).</summary>
        public float breath = -1f;
        /// <summary>Extra brightness of the air's motes (fireflies, spores) while they cross a shaft (1.5 = 2.5 times).</summary>
        public float moteGlow = -1f;
        /// <summary>Factor on parallax and sway when the player asks for less motion (the camera shake option off); the
        /// breath and the motes' glow are light, not motion, and stay.</summary>
        public float reducedMotion = -1f;

        /// <summary>The values used when neither the biome nor the global block sets them.</summary>
        public static ShaftLifeDef Defaults => new()
        {
            parallax = 0.12f, parallaxMax = 3f, sway = 0.8f, periodMin = 6f, periodMax = 12f, breath = 0.15f,
            moteGlow = 1.5f, reducedMotion = 0f,
        };

        /// <summary>Each value of <paramref name="over"/> that is set (not negative) replaces <paramref name="baseDef"/>'s;
        /// what is still unset afterwards comes from <see cref="Defaults"/>. Either may be null. Never returns null.</summary>
        public static ShaftLifeDef Resolve(ShaftLifeDef baseDef, ShaftLifeDef over)
        {
            var d = Defaults;
            static float Pick(float o, float b, float d) => o >= 0f ? o : (b >= 0f ? b : d);
            return new ShaftLifeDef
            {
                parallax = Pick(over?.parallax ?? -1f, baseDef?.parallax ?? -1f, d.parallax),
                parallaxMax = Pick(over?.parallaxMax ?? -1f, baseDef?.parallaxMax ?? -1f, d.parallaxMax),
                sway = Pick(over?.sway ?? -1f, baseDef?.sway ?? -1f, d.sway),
                periodMin = Pick(over?.periodMin ?? -1f, baseDef?.periodMin ?? -1f, d.periodMin),
                periodMax = Pick(over?.periodMax ?? -1f, baseDef?.periodMax ?? -1f, d.periodMax),
                breath = Pick(over?.breath ?? -1f, baseDef?.breath ?? -1f, d.breath),
                moteGlow = Pick(over?.moteGlow ?? -1f, baseDef?.moteGlow ?? -1f, d.moteGlow),
                reducedMotion = Pick(over?.reducedMotion ?? -1f, baseDef?.reducedMotion ?? -1f, d.reducedMotion),
            };
        }
    }

    /// <summary>Pushes the shafts' motion to the shader globals (read by NucleoShaft.hlsl). Pure rules are public and
    /// static so they are tested without a player.</summary>
    public static class ShaftLife
    {
        /// <summary>How far (m) the foot of a shaft whose top is at <paramref name="topX"/> slides, the camera being at
        /// <paramref name="cameraX"/>: against the camera, <paramref name="parallax"/> of the distance, at most
        /// <paramref name="max"/> either way. Same formula as the shader's (NucleoShaft.hlsl, ShaftLean).</summary>
        public static float Lean(float parallax, float max, float cameraX, float topX) =>
            Mathf.Clamp(-parallax * (cameraX - topX), -max, max);

        /// <summary>The period (s) of the sway or breath of the shaft with hash <paramref name="h01"/> (0-1): spread
        /// evenly over the range, the bounds in either order.</summary>
        public static float Period(ShaftLifeDef d, float h01) =>
            Mathf.Lerp(Mathf.Min(d.periodMin, d.periodMax), Mathf.Max(d.periodMin, d.periodMax), Mathf.Clamp01(h01));

        /// <summary>The motion actually drawn: <paramref name="d"/> with its parallax and sway scaled by its
        /// <c>reducedMotion</c> factor when <paramref name="reduce"/> (the player asked for less motion).</summary>
        public static ShaftLifeDef Effective(ShaftLifeDef d, bool reduce)
        {
            if (d == null || !reduce) return d;
            var o = JsonUtility.FromJson<ShaftLifeDef>(JsonUtility.ToJson(d));
            o.parallax = d.parallax * Mathf.Clamp01(d.reducedMotion);
            o.sway = d.sway * Mathf.Clamp01(d.reducedMotion);
            return o;
        }

        /// <summary>Pushes <paramref name="d"/> (null = the shafts stand still, as before). <paramref name="camOffset"/> is
        /// where the camera looks on the play plane, from the room's centre (m); <paramref name="view"/> the world size of
        /// the view at the play plane (m). <paramref name="moteGlow"/> false: no fan from the key in this zone, the motes
        /// do not light up.</summary>
        public static void Push(ShaftLifeDef d, Vector2 camOffset, Vector2 view, bool moteGlow)
        {
            if (d == null) { Shader.SetGlobalVector("_NucleoShaftView", Vector4.zero); return; }
            Shader.SetGlobalVector("_NucleoShaftMove", new Vector4(camOffset.x, camOffset.y, d.parallax, d.parallaxMax));
            Shader.SetGlobalVector("_NucleoShaftLife", new Vector4(d.sway * Mathf.Deg2Rad, Mathf.Max(0.5f, Mathf.Min(d.periodMin, d.periodMax)),
                Mathf.Max(0.5f, Mathf.Max(d.periodMin, d.periodMax)), Mathf.Clamp01(d.breath)));
            Shader.SetGlobalVector("_NucleoShaftView", new Vector4(moteGlow ? d.moteGlow : 0f, Mathf.Max(1f, view.x), Mathf.Max(1f, view.y), 1f));
        }
    }
}
