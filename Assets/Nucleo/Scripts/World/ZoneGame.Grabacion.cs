using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Press material (tools/press/trailer.sh): frame recording and a HUD-less view.
    /// <c>-nucleoRecord &lt;dir&gt; &lt;seconds&gt;</c> writes every second frame of the fixed 1/60 s capture clock as
    /// <c>dir/f00000.jpg</c>... (30 frames per game second, whatever the machine's speed) and quits after
    /// <c>seconds</c>; <c>-nucleoRecordFrom &lt;s&gt;</c> starts at that capture time (past the room's fade-in).
    /// The game keeps its 1/60 s step so the pilots play exactly as in their QA runs.
    /// <c>-nucleoNoHud</c> hides the HUD (life, boss bar, room title, prompts, toasts); dialogue and cinema bars stay.
    /// </summary>
    public sealed partial class ZoneGame
    {
        /// <summary>True with <c>-nucleoNoHud</c> (press captures and the trailer).</summary>
        public static bool NoHud => Arg("-nucleoNoHud");

        /// <summary>True with <c>-nucleoRecord</c>: an unattended run that records frames.</summary>
        static bool Recording => Arg("-nucleoRecord");

        void StartRecordingIfAsked()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nucleoRecord");
            if (i < 0 || i + 2 >= a.Length) return;
            string dir = a[i + 1];
            float seconds = float.Parse(a[i + 2], CultureInfo.InvariantCulture);
            float from = float.Parse(ArgValue("-nucleoRecordFrom", "0"), CultureInfo.InvariantCulture);
            StartCoroutine(Record(dir, seconds, from));
        }

        IEnumerator Record(string dir, float seconds, float from)
        {
            Directory.CreateDirectory(dir);
            while (t0 < 0f || ShotClock < from) yield return null;
            int total = Mathf.RoundToInt(seconds * 30f), n = 0;
            bool odd = false;
            while (n < total)
            {
                yield return new WaitForEndOfFrame();
                odd = !odd;
                if (!odd) continue; // 60 game frames per second, 30 recorded
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"f{n:00000}.jpg"), tex.EncodeToJPG(95));
                Destroy(tex);
                n++;
            }
            Debug.Log($"[Zone] recorded {n} frames into {dir} room={room?.Def.id}");
            Application.Quit(0);
        }
    }
}
