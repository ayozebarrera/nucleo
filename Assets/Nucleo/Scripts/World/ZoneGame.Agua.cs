using UnityEngine;

namespace Nucleo.World
{
    /// <summary>The giant on the water's surface (agua-viva): a splash where it breaks through and rings while it swims
    /// at the surface. The rings are drawn by the room's water (<see cref="RoomView.Ripple"/>), the splash is the drip
    /// sheet, sized by how hard the body hit.</summary>
    public sealed partial class ZoneGame
    {
        void OnWaterDisturbed(Vector3 at, bool splash, float strength)
        {
            if (room == null || !(room.SurfaceAt(at) is float surface)) return;
            room.Ripple(at, strength);
            if (!splash) return;
            float scale = Mathf.Lerp(0.8f, 1.6f, strength);
            Fx?.Play("drip-splash", new Vector3(at.x, surface, 0f), scale, false, -1.1f);
            if (strength > 0.5f) Fx?.Play("drip-splash", new Vector3(at.x + 0.6f, surface, 0f), scale * 0.7f, true, -1.1f);
        }
    }
}
