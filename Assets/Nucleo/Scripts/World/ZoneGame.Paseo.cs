using System.Globalization;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Press: the "life of the world" pans (tools/press/mundo-vivo.sh). <c>-nucleoPaseo &lt;seconds&gt;</c> hides the golem
    /// (his renderers; he still stands where <c>-nucleoFeet</c> puts him, which sets the camera's height), switches off
    /// the room's enemies and moves the camera from the room's left edge to its right edge in that many seconds
    /// (<see cref="PaseoMath"/>), starting at capture time <c>-nucleoPaseoFrom &lt;s&gt;</c> (default: -nucleoRecordFrom).
    /// </summary>
    public sealed partial class ZoneGame
    {
        static float paseoSeconds = -2f;
        /// <summary>The pan's length in seconds, or a negative number when there is no pan.</summary>
        static float PaseoSeconds
        {
            get
            {
                if (paseoSeconds > -2f) return paseoSeconds;
                paseoSeconds = float.TryParse(ArgValue("-nucleoPaseo", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && s > 0f ? s : -1f;
                return paseoSeconds;
            }
        }

        RoomView paseoRoom;

        /// <summary>Called by LateUpdate with the camera the game would use; returns the pan's camera instead.</summary>
        Vector3 Paseo(Vector3 cam)
        {
            if (PaseoSeconds <= 0f || room == null || title.Open || StoryActive) return cam;
            foreach (var r in giant.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (paseoRoom != room)
            {
                paseoRoom = room;
                foreach (var e in room.Entities)
                    if (e is Nucleo.World.Enemies.Enemy || e is Nucleo.World.Enemies.EnjambreEnemy || e is BossSpawnEntity) e.gameObject.SetActive(false);
            }
            float from = float.Parse(ArgValue("-nucleoPaseoFrom", ArgValue("-nucleoRecordFrom", "0")), CultureInfo.InvariantCulture);
            float halfW = ViewHeight * 16f / 9f * 0.5f;
            cam.x = PaseoMath.X(ShotClock - from, PaseoSeconds, room.Grid.W, halfW);
            return cam;
        }
    }
}
