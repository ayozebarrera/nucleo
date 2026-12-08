using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Press material (tools/press/trailer.sh): frame recording and a HUD-less view.
    /// <c>-nucleoRecord &lt;dir&gt; &lt;seconds&gt;</c> writes every second frame of the fixed 1/60 s capture clock as
    /// <c>dir/f00000.jpg</c>... (30 frames per game second, whatever the machine's speed) and quits after
    /// <c>seconds</c>; <c>-nucleoRecordFrom &lt;s&gt;</c> starts at that capture time (past the room's fade-in).
    /// <c>-nucleoRecordFps 60</c> writes every frame of the clock instead (60 per game second; 30 is the default and
    /// the only other value); <c>-nucleoRecordPng</c> writes lossless <c>f00000.png</c>... instead of JPEG (the
    /// trailer's master: no chroma blur on the pixel art's colour edges). Frame numbers in sonidos.tsv and pos.tsv
    /// count recorded frames, so they follow the chosen rate.
    /// The world sounds of the shot go to <c>dir/sonidos.tsv</c> (frame, clip, volume, pan) for the trailer's mix.
    /// The game keeps its 1/60 s step so the pilots play exactly as in their QA runs.
    /// <c>-nucleoNoHud</c> hides the HUD (life, boss bar, room title, prompts, toasts); dialogue and cinema bars stay.
    /// <c>-nucleoCaption &lt;loc key&gt;</c> draws a trailer caption card instead of the game: the line in the kit's
    /// amber title letters on black with the carved line and the crystal under it (design/arte/ui-estilo.md);
    /// <c>-nucleoCaptionOver &lt;key&gt;</c> (with <c>-nucleoCaptionDelay</c>, <c>-nucleoCaptionIn</c>, <c>-nucleoCaptionFor</c>) draws a claim over the game,
    /// <c>-nucleoLabel</c> a small corner label.
    /// <c>-nucleoBossHud</c> keeps the boss bar with <c>-nucleoNoHud</c>.
    /// <c>-nucleoPilot guion -nucleoGuion "Wait:0.5,WalkTo:30,Stomp:0.4"</c> plays any pilot steps.
    /// </summary>
    public sealed partial class ZoneGame
    {
        /// <summary>True with <c>-nucleoNoHud</c> (press captures and the trailer).</summary>
        public static bool NoHud => Arg("-nucleoNoHud");

        /// <summary>True with <c>-nucleoRecord</c>: an unattended run that records frames.</summary>
        static bool Recording => Arg("-nucleoRecord");

        /// <summary>Recorded frames per game second: 60 with <c>-nucleoRecordFps 60</c>, otherwise 30.</summary>
        static int RecordFps => ArgValue("-nucleoRecordFps", "30").Trim() == "60" ? 60 : 30;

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
            int fps = RecordFps;
            bool png = Arg("-nucleoRecordPng");
            int total = Mathf.RoundToInt(seconds * fps), n = 0;
            bool odd = false;
            // The sounds the shot makes, frame by frame, for the trailer's mix (tools/press/trailer.sh): frame, clip,
            // mix volume and pan (-1 left .. 1 right, from where it plays on screen).
            var sounds = new System.Text.StringBuilder();
            var pos = new System.Text.StringBuilder();
            void OnPlayed(string clip, float volume, Vector3 at)
            {
                var cam = Camera.main;
                float pan = cam != null ? Mathf.Clamp((cam.WorldToViewportPoint(at).x - 0.5f) * 2f, -1f, 1f) : 0f;
                sounds.Append(string.Format(CultureInfo.InvariantCulture, "{0}\t{1}\t{2:F3}\t{3:F2}\n", n, clip, volume, pan));
            }
            Nucleo.Audio.NucleoAudio.Played += OnPlayed;
            while (n < total)
            {
                yield return new WaitForEndOfFrame();
                odd = !odd;
                if (fps == 30 && !odd) continue; // 60 game frames per second, 30 recorded (all 60 with -nucleoRecordFps 60)
                if (giant != null) // the golem's feet per recorded frame (pos.tsv), so trailer.sh can flag a still golem
                    pos.Append(string.Format(CultureInfo.InvariantCulture, "{0}\t{1:F2}\t{2:F2}\n", n, giant.transform.position.x, giant.transform.position.y));
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, png ? $"f{n:00000}.png" : $"f{n:00000}.jpg"), png ? tex.EncodeToPNG() : tex.EncodeToJPG(95));
                Destroy(tex);
                n++;
            }
            Nucleo.Audio.NucleoAudio.Played -= OnPlayed;
            File.WriteAllText(Path.Combine(dir, "sonidos.tsv"), sounds.ToString());
            File.WriteAllText(Path.Combine(dir, "pos.tsv"), pos.ToString());
            Debug.Log($"[Zone] recorded {n} frames ({fps} fps, {(png ? "png" : "jpg")}) into {dir} room={room?.Def.id}");
            Application.Quit(0);
        }
    
        // A caption card over the whole screen (trailer). True when it was drawn (nothing else is). The first line in the
        // kit's amber title letters (PixelUi.Title, scale 4), any further lines in bone under it, then a carved line with
        // the amber crystal in its middle (the panel heading's composition, design/arte/ui-estilo.md rule 6).
        bool DrawCaptionCard()
        {
            string key = ArgValue("-nucleoCaption", "");
            if (key == "") return false;
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            var lines = Loc.T(key).Split('\n');
            const int big = 4, small = 2;
            var ts = PixelUi.TitleSize(lines[0], big);
            float subH = (lines.Length - 1) * (PixelUi.LineHeight + 3) * small;
            float y = Mathf.Round(H / 2f - (ts.y + subH + 14) / 2f);
            PixelUi.Title(W / 2f, y, lines[0], big);
            y += ts.y + 4;
            for (int i = 1; i < lines.Length; i++) { PixelUi.TextOutlinedCentered(W / 2f, y, lines[i], PixelUi.Bone, small); y += (PixelUi.LineHeight + 3) * small; }
            float lw = Mathf.Max(ts.x * 0.6f, 120f);
            PixelUi.CarvedLine(Mathf.Round(W / 2f - lw / 2f), y + 6, lw);
            PixelUi.Crystal(Mathf.Round(W / 2f) - 3, y + 3);
            PixelUi.End();
            return true;
        }

        // -nucleoInvTour "PURIFICAR@0.3,AGUA@0.7,TREPAR@1.1": the inventory cursor moves to each tile at that capture
        // time (trailer shots of the inventory page, tools/press/trailer.sh). Ids or kinds, as -nucleoInvSel.
        int invTourNext;
        void InvTour()
        {
            string arg = ArgValue("-nucleoInvTour", "");
            if (arg == "") return;
            var parts = arg.Split(',');
            if (invTourNext >= parts.Length) return;
            var p = parts[invTourNext].Split('@');
            float at = p.Length > 1 && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
            float t = ShotClock - float.Parse(ArgValue("-nucleoRecordFrom", "0"), CultureInfo.InvariantCulture);
            if (t < at) return;
            mapScreen.Inventory.Select(p[0].Trim());
            Nucleo.Audio.NucleoAudio.Ui("ui_move");
            invTourNext++;
        }

        // Trailer captions over the running game (press, tools/press/trailer.sh). -nucleoCaptionOver <loc key>: a short
        // claim in the kit's amber title letters (PixelUi.Title, scale 2; a line break gives two lines) centred on the screen, with a carved line
        // and the crystal under it on a soft dark band so it reads on bright rooms; -nucleoCaptionIn <s>
        // fades it in from the recording's start (after -nucleoCaptionDelay <s>: the cut lands first, then the claim),
        // -nucleoCaptionFor <s> fades it out after s seconds (0.25 s).
        // -nucleoLabel <loc key | @zone | @room>: a small bone label in the bottom-left corner (the zone, power or boss).
        void DrawCaptionOver()
        {
            string key = ArgValue("-nucleoCaptionOver", ""), label = ArgValue("-nucleoLabel", "");
            if ((key == "" && label == "") || room == null) return;
            float t = ShotClock - float.Parse(ArgValue("-nucleoRecordFrom", "0"), CultureInfo.InvariantCulture);
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            if (label != "")
            {
                label = label == "@zone" ? Loc.ZoneName(zone) : label == "@room" ? Loc.RoomName(room.Def) : Loc.T(label);
                PixelUi.Crystal(14, H - 27);
                PixelUi.TextOutlined(26, H - 30, label, PixelUi.Bone, 2);
            }
            if (key != "")
            {
                float fadeIn = float.Parse(ArgValue("-nucleoCaptionIn", "0"), CultureInfo.InvariantCulture);
                float hold = float.Parse(ArgValue("-nucleoCaptionFor", "0"), CultureInfo.InvariantCulture);
                float delay = float.Parse(ArgValue("-nucleoCaptionDelay", "0"), CultureInfo.InvariantCulture);
                float a = t < delay ? 0f : fadeIn <= 0f ? 1f : Mathf.Clamp01((t - delay) / fadeIn);
                if (hold > 0f) a *= Mathf.Clamp01((hold - t) / 0.25f);
                if (a > 0f)
                {
                    var lines = Loc.T(key).Split('\n');
                    int big = 2, widest = 0;
                    foreach (var l in lines) widest = Mathf.Max(widest, PixelUi.TitleSize(l, 1).x);
                    int lineH = PixelUi.TitleSize("A", big).y;
                    var ts = new Vector2Int(widest * big, lineH * lines.Length);
                    float y0 = Mathf.Round(H / 2f - (ts.y + 8f) / 2f);
                    float band = ts.y + 44f, top = y0 - 18f;
                    for (int i = 0; i < 24; i++) // the shade: a soft horizontal band, darkest in the middle
                    {
                        float t0 = i / 23f, k = 1f - Mathf.Abs(t0 * 2f - 1f);
                        PixelUi.Fill(new Rect(0, Mathf.Round(top + t0 * band), W, Mathf.Ceil(band / 24f)), new Color(0f, 0f, 0f, 0.55f * Mathf.Sqrt(k) * a));
                    }
                    for (int i = 0; i < lines.Length; i++) PixelUi.Title(W / 2f, y0 + i * lineH, lines[i], big, 1f, a);
                    float ly = y0 + ts.y + 4, lw = Mathf.Max(ts.x * 0.5f, 60f), lx = Mathf.Round(W / 2f - lw / 2f);
                    PixelUi.Fill(new Rect(lx, ly, lw, 1), new Color(PixelUi.Ink.r, PixelUi.Ink.g, PixelUi.Ink.b, a));
                    PixelUi.Fill(new Rect(lx, ly + 1, lw, 1), new Color(0.24f, 0.23f, 0.2f, a));
                    PixelUi.Crystal(Mathf.Round(W / 2f) - 3, ly - 3, false, a);
                }
            }
            PixelUi.End();
        }

        /// <summary>Pilot steps from text: "Kind:value" separated by commas (<see cref="PilotGiantInput.Kind"/> names).</summary>
        static List<PilotGiantInput.Step> ParseGuion(string text)
        {
            var steps = new List<PilotGiantInput.Step>();
            foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split(':');
                if (!Enum.TryParse(kv[0].Trim(), out PilotGiantInput.Kind k)) { Debug.LogWarning("[Zone] guion: unknown step " + part); continue; }
                float v = kv.Length > 1 ? float.Parse(kv[1], CultureInfo.InvariantCulture) : 0f;
                steps.Add(new PilotGiantInput.Step(k, v));
            }
            return steps;
        }
    }
}
