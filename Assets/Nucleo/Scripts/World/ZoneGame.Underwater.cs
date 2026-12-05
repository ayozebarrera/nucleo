using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Being under the water, felt (bajo-agua, 2026-12-05): the golem's bubbles and the silt he stirs
    /// (<see cref="UnderwaterFx"/>, which also replaces every dust puff played under the water), the specks drifting in
    /// the room's water. All from the biome's
    /// "underwater" block; rooms whose biome has none look as before.</summary>
    public sealed partial class ZoneGame
    {
        UnderwaterFx underFx;
        readonly BubbleClock bubbleClock = new();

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
            if (look != null) Debug.Log($"[Agua] {room.Def.id}: bajo el agua (burbujas, limo, cáusticas {look.causticGlow:F2})");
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
            // now and then a few bubbles leave his chest, while his head is under
            var head = giant.transform.position + new Vector3(0.25f * giant.Motor.Facing, giant.BodySize.y * 0.8f, 0f);
            int n = bubbleClock.Step(look, inWater && underFx.Underwater(head), dt);
            if (n > 0) underFx.Breathe(head, n);
        }
    }
}
