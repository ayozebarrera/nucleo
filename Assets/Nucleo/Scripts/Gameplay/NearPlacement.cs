using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// How the game camera frames a room (ZoneGame.CameraTarget): a perspective camera
    /// <see cref="PlaneDistance"/> m from the play plane, pitched <see cref="PitchDegrees"/> down, centred
    /// <see cref="Lift"/> m above the giant and clamped to the room.
    /// </summary>
    public static class CameraFraming
    {
        /// <summary>Camera to play plane (z = 0), metres.</summary>
        public const float PlaneDistance = 30f;
        /// <summary>Downward pitch of the camera, degrees.</summary>
        public const float PitchDegrees = 4f;
        /// <summary>The camera centre sits this far above the giant's feet (before clamping).</summary>
        public const float Lift = 3.2f;
        /// <summary>Metres of world the camera shows vertically in play.</summary>
        public const float ViewHeight = 15f;
        /// <summary>Falling faster than this (m/s) the camera starts to look down ahead of the giant.</summary>
        public const float FallLeadFrom = 8f;
        /// <summary>Seconds of fall the camera looks ahead past <see cref="FallLeadFrom"/> (the follow's smoothing is
        /// 0.22 s, so a steady fall at maxFallSpeed lags about 4.4 m behind its target).</summary>
        public const float FallLeadTime = 0.3f;
        /// <summary>Most the camera looks down ahead of a fall (m).</summary>
        public const float FallLeadMax = 4.5f;
        /// <summary>Screen aspect the framing is designed for.</summary>
        public const float Aspect = 16f / 9f;

        /// <summary>How far (m) the camera centre drops below its usual <see cref="Lift"/> for a body falling at
        /// <paramref name="vy"/> m/s: none for jumps and short drops, up to <see cref="FallLeadMax"/> in a long fall, so the
        /// lagging follow keeps the giant on screen (H1, atascos-dia: it fell half out of the bottom edge).</summary>
        public static float FallLead(float vy) => Mathf.Clamp((-vy - FallLeadFrom) * FallLeadTime, 0f, FallLeadMax);

        /// <summary>Half the width of the view on the play plane, metres.</summary>
        public static float HalfWidth(float viewHeight = ViewHeight) => viewHeight * Aspect * 0.5f;

        /// <summary>Camera centre x in a room <paramref name="roomW"/> wide for a wanted centre (the room's middle when
        /// the room is narrower than the view).</summary>
        public static float ClampX(float want, int roomW, float viewHeight = ViewHeight)
        {
            float halfW = HalfWidth(viewHeight);
            return roomW <= halfW * 2f ? roomW * 0.5f : Mathf.Clamp(want, halfW, roomW - halfW);
        }

        /// <summary>Camera centre y in a room <paramref name="roomH"/> tall for a wanted centre.</summary>
        public static float ClampY(float want, int roomH, float viewHeight = ViewHeight)
        {
            float halfH = viewHeight * 0.5f;
            return roomH <= halfH * 2f ? roomH * 0.5f : Mathf.Clamp(want, halfH, roomH - halfH);
        }

        /// <summary>
        /// The height a point at depth <paramref name="z"/> (negative = towards the camera) must have to appear on
        /// screen exactly where the play-plane height <paramref name="planeY"/> appears, with the camera centred at
        /// <paramref name="camY"/>. Near things are magnified around the camera centre and, with the pitch, lifted.
        /// </summary>
        public static float WorldYAppearingAt(float planeY, float z, float camY)
        {
            float p = PitchDegrees * Mathf.Deg2Rad, a = Mathf.Cos(p), b = Mathf.Sin(p);
            float yc = camY + PlaneDistance * b, zc = -PlaneDistance * a;
            // screen slope of the plane point
            float dyP = planeY - yc, dzP = -zc;
            float s = (dyP * a + dzP * b) / (-dyP * b + dzP * a);
            // the point at depth z on the same screen row
            float dz = z - zc;
            return yc + dz * (s * a - b) / (a + s * b);
        }

        /// <summary>Where on the play plane (x) a point at room x <paramref name="x"/> and depth <paramref name="z"/>
        /// appears, with the camera centred at <paramref name="camX"/>.</summary>
        public static float PlaneX(float x, float z, float camX) =>
            camX + (x - camX) * PlaneDistance / Mathf.Max(1f, PlaneDistance + z);
    }

    /// <summary>
    /// The placement rule of the near layer (design/arte/capas-de-vida.md, "Cerca va por debajo de la línea del suelo o
    /// en los bordes"): a dark foreground silhouette may never cover a cell the giant or an enemy can be in. For every
    /// camera position that shows it, the silhouette's projected span is checked against the room's open cells; its top
    /// must appear at or below the lowest open cell (the floor line) of every column it covers. In front of solid rock
    /// (walls at the edges) there is no limit.
    /// </summary>
    public static class NearPlacement
    {
        /// <summary>Lowest open (non-rock) cell of column <paramref name="x"/>, or -1 if the column is solid.</summary>
        public static int LowestOpen(Func<int, int, bool> isRock, int x, int roomH)
        {
            for (int y = 0; y < roomH; y++) if (!isRock(x, y)) return y;
            return -1;
        }

        /// <summary>
        /// Highest top (room y) a near silhouette spanning room x <paramref name="xMin"/>–<paramref name="xMax"/> and depth
        /// <paramref name="zNear"/>–<paramref name="zFar"/> (negative = towards the camera) may have so that, seen from
        /// every camera position that frames it, it stays below the floor line plus <paramref name="rise"/> of every column
        /// it covers. A solid shape has depth: its far side, closer to the play plane, is what shows highest on screen, and
        /// its near side spreads widest. <see cref="float.PositiveInfinity"/> when it only ever covers solid rock.
        /// </summary>
        public static float TopLimit(Func<int, int, bool> isRock, int roomW, int roomH, float xMin, float xMax, float zNear, float zFar, float rise,
            float viewHeight = CameraFraming.ViewHeight)
        {
            zFar = Mathf.Min(zFar, 0f); zNear = Mathf.Min(zNear, zFar);
            float halfW = CameraFraming.HalfWidth(viewHeight);
            float camMin = CameraFraming.ClampX(-1e6f, roomW, viewHeight), camMax = CameraFraming.ClampX(1e6f, roomW, viewHeight);
            var lowest = new int[roomW];
            for (int c = 0; c < roomW; c++) lowest[c] = LowestOpen(isRock, c, roomH);
            float limit = float.PositiveInfinity;
            const float Step = 0.5f, Margin = 0.25f;
            for (float camX = camMin; camX <= camMax + 1e-3f; camX += Step)
            {
                float a = Mathf.Min(CameraFraming.PlaneX(xMin, zNear, camX), CameraFraming.PlaneX(xMin, zFar, camX)) - Margin;
                float b = Mathf.Max(CameraFraming.PlaneX(xMax, zNear, camX), CameraFraming.PlaneX(xMax, zFar, camX)) + Margin;
                if (b < camX - halfW || a > camX + halfW) continue; // not on screen from here
                int c0 = Mathf.Max(0, Mathf.FloorToInt(a)), c1 = Mathf.Min(roomW - 1, Mathf.FloorToInt(b));
                for (int c = c0; c <= c1; c++)
                {
                    if (lowest[c] < 0) continue;
                    // the giant standing on that floor puts the camera here (the lowest it is while he is on it)
                    float camY = CameraFraming.ClampY(lowest[c] + CameraFraming.Lift, roomH, viewHeight);
                    limit = Mathf.Min(limit, CameraFraming.WorldYAppearingAt(lowest[c] + rise, zFar, camY));
                }
                if (camMax - camMin < 1e-3f) break;
            }
            return limit;
        }
    }
}
