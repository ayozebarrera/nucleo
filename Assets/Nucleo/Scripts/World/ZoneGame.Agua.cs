using UnityEngine;

namespace Nucleo.World
{
    /// <summary>The giant on the water's surface (agua-viva): a splash where it breaks through and rings while it swims
    /// at the surface. The rings are drawn by the room's water (<see cref="RoomView.Ripple"/>), the splash is the drip
    /// sheet, sized by how hard the body hit.</summary>
    public sealed partial class ZoneGame
    {
        /// <summary>Rings on the room's water surface at <paramref name="at"/> (bosses' tells: the serpent's trail).</summary>
        public void WaterRipple(Vector3 at, float strength) => room?.Ripple(at, strength);

        void OnWaterDisturbed(Vector3 at, bool splash, float strength)
        {
            if (room == null || !(room.SurfaceAt(at) is float surface)) return;
            room.Ripple(at, strength);
            if (!splash) return;
            var a = agua ?? new Nucleo.Gameplay.AguaConfig();
            float scale = Mathf.Lerp(a.splashScaleMin, a.splashScaleMax, strength);
            Fx?.Play("drip-splash", new Vector3(at.x, surface, 0f), scale, false, -1.1f);
            if (strength >= a.splashDoubleAt) Fx?.Play("drip-splash", new Vector3(at.x + 0.6f, surface, 0f), scale * 0.7f, true, -1.1f);
        }
    }
}
