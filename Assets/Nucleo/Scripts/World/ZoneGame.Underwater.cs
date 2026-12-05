using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Being under the water, felt (bajo-agua, 2026-12-05): the golem's bubbles and the silt he stirs
    /// (<see cref="UnderwaterFx"/>, which also replaces every dust puff played under the water), the specks drifting in
    /// the room's water, and the slight wobble of his outline (NucleoToon _WaterWobble). All from the biome's
    /// "underwater" block; rooms whose biome has none look as before.</summary>
    public sealed partial class ZoneGame
    {
        static readonly int WobbleId = Shader.PropertyToID("_WaterWobble");
        UnderwaterFx underFx;
        readonly BubbleClock bubbleClock = new();
        float sinceSplash = 99f, shownWobble = -1f;
        bool wasInWater;

        void InitUnderwater()
        {
            underFx = new GameObject("UnderwaterFx").AddComponent<UnderwaterFx>();
            underFx.transform.SetParent(transform, false);
            underFx.Init(Fx.SpriteShader, Fx.Texel);
            Fx.Under = underFx;
        }

        // A new room: its look, where its water ends, its drifting specks.
        void UnderwaterRoom()
        {
            if (underFx == null || room == null) return;
            var look = room.Underwater;
            underFx.Configure(look, p => room != null ? room.WaterCeiling(p) : null);
            room.BuildWaterMotes(Fx.SpriteShader, Fx.Texel);
            wasInWater = false; sinceSplash = 99f;
            if (look != null) Debug.Log($"[Agua] {room.Def.id}: bajo el agua (burbujas, limo, cáusticas {look.causticGlow:F2}, ondulación {(Arg("-nucleoNoWobble") ? 0f : look.wobblePixels):F1} px)");
        }

        /// <summary>The golem disturbs the water at <paramref name="at"/>: bubbles and silt when that point is under the
        /// water of a room with the look. True when it did (the caller then skips its dust).</summary>
        bool UnderwaterKick(WaterKick kick, Vector3 at, float strength)
        {
            if (underFx == null || underFx.Look == null || !underFx.Underwater(at + Vector3.up * 0.1f)) return false;
            underFx.Kick(kick, at, strength);
            return true;
        }

        void FrameUnderwater()
        {
            if (giant == null) return;
            var look = underFx != null ? underFx.Look : null;
            float dt = Time.deltaTime;
            bool inWater = look != null && giant.InWater;
            if (inWater != wasInWater) { wasInWater = inWater; sinceSplash = 0f; }
            else sinceSplash += dt;
            // now and then a few bubbles leave his chest, while his head is under
            var head = giant.transform.position + new Vector3(0.25f * giant.Motor.Facing, giant.BodySize.y * 0.8f, 0f);
            int n = bubbleClock.Step(look, inWater && underFx.Underwater(head), dt);
            if (n > 0) underFx.Breathe(head, n);
            // the outline's wobble (an experiment the developer decides on: -nucleoNoWobble records it off)
            float px = Arg("-nucleoNoWobble") ? 0f : UnderwaterRules.WobblePixels(look, inWater, sinceSplash);
            if (!Mathf.Approximately(px, shownWobble))
            {
                shownWobble = px;
                var v = look == null || px <= 0f ? Vector4.zero
                    : new Vector4(px * Fx.Texel, 2f * Mathf.PI / Mathf.Max(0.1f, look.wobbleLength), look.wobbleSpeed, Fx.Texel);
                foreach (var m in new[] { stoneMat, stoneDarkMat, coreMat }) if (m != null) m.SetVector(WobbleId, v);
            }
        }
    }
}
