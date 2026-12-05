using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Seats (design/mapa/salas-repetitivas.md § 3, optional rooms without reward): a room's <see cref="RoomDef.seat"/> is
    /// a place where the golem settles when the player presses down beside it (or interact). K9 "El asiento del gigante":
    /// he sits at the edge of the cliff and the play camera eases toward the view. F10 "El molde vacío": he lies down in
    /// the mould he came from and the prologue's heartbeat sounds. Any move gets him up (GiantController's rest wake).
    /// Nothing is given or saved. QA: <c>-nucleoSit &lt;s&gt;</c> settles him at that capture time.
    /// </summary>
    public sealed partial class ZoneGame
    {
        bool seated;
        float seatT, seatBeatT, seatView;
        bool seatDownHeld;

        // Every play frame: the prompt, settling, the beat, getting up.
        void SeatTick()
        {
            var s = room?.Def.seat;
            float dt = Time.deltaTime;
            if (s == null || giant == null) { seated = false; seatView = 0f; return; }
            var g = room.Grid;
            var spot = new Vector2(s.x + 0.5f, g.H - 1 - s.row);
            var feet = giant.transform.position;
            var m = giant.Motor;
            bool down = giant.LastInput.vertical <= -0.5f;
            bool pressed = down && !seatDownHeld;
            seatDownHeld = down;
            if (seated)
            {
                seatT += dt;
                if (!giant.Resting)
                {
                    seated = false; giant.SceneCurl = -1f;
                    Debug.Log($"[Seat] up in {room.Def.id} t={ShotClock:F2}");
                }
                else if (s.beat > 0f && !string.IsNullOrEmpty(s.sound) && (seatBeatT -= dt) <= 0f)
                {
                    seatBeatT = s.beat;
                    Sfx(s.sound, giant.transform.position, 0.8f);
                }
            }
            else
            {
                bool near = Mathf.Abs(feet.x - spot.x) <= 1.6f && Mathf.Abs(feet.y - spot.y) <= 0.6f;
                bool free = m.Grounded && m.Action == GiantAction.Free && talking == null && !paused && !showMap;
                if (near && free)
                {
                    interactNearFrame = Time.frameCount; // interact is for the seat here, not for Recogerse
                    Prompt(new Vector3(spot.x, spot.y + 2.8f, 0f), Loc.T("hud.verb." + (string.IsNullOrEmpty(s.verb) ? "sit" : s.verb)));
                }
                bool qa = float.TryParse(ArgValue("-nucleoSit", "-1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float at)
                          && at >= 0f && ShotClock >= at && seatT == 0f;
                if ((near && free && (pressed || InteractReady && giant.LastInput.interactPressed)) || qa)
                {
                    giant.transform.position = new Vector3(spot.x, spot.y, feet.z);
                    Physics.SyncTransforms();
                    giant.Rest(); giant.SceneCurl = s.curl;
                    seated = true; seatT = 0.0001f; seatBeatT = s.beat;
                    if (!string.IsNullOrEmpty(s.sound)) Sfx(s.sound, giant.transform.position, 0.8f);
                    Debug.Log($"[Seat] settled in {room.Def.id} at x={spot.x:F1} curl={s.curl:F2} t={ShotClock:F2}");
                }
            }
            float ease = Mathf.Max(0.1f, s.viewTime);
            seatView = Mathf.MoveTowards(seatView, seated ? 1f : 0f, dt / (seated ? ease : ease * 0.4f));
        }

        // The camera while settled: eased toward the seat's view offset, kept inside the room.
        Vector2 SeatCamera(float x, float y, float halfW, float halfH)
        {
            var s = room?.Def.seat;
            if (s == null || seatView <= 0f) return new Vector2(x, y);
            var g = room.Grid;
            float k = Mathf.SmoothStep(0f, 1f, seatView);
            float tx = Mathf.Clamp(x + s.viewX, halfW, Mathf.Max(halfW, g.W - halfW));
            float ty = Mathf.Clamp(y + s.viewY, halfH, Mathf.Max(halfH, g.H - halfH));
            return new Vector2(Mathf.Lerp(x, tx, k), Mathf.Lerp(y, ty, k));
        }
    }
}
