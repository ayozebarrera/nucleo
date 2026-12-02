using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The prologue told in the engine (design/narrativa/prologo-escena.md, design/concepto.md "Prólogo contado, no
    /// jugado"): a list of shots, each in one room, with a camera, timed cues for the actors and the friend's lines.
    /// Loaded from Assets/Nucleo/Data/prologo-escena.json; every field has a default. Pure data and timing: the runtime
    /// that moves the actors is Assets/Nucleo/Scripts/World/PrologueStory.cs.
    /// </summary>
    [Serializable]
    public sealed class StoryScript
    {
        /// <summary>Name over the dialogue box (as in amigo.json).</summary>
        public string speaker = "Tu amigo";
        /// <summary>A line stays on screen <c>lineBase + linePerChar × characters</c> seconds (auto-advance).</summary>
        public float lineBase = 1.2f, linePerChar = 0.07f;
        /// <summary>Skip: seconds to hold, seconds at the start when it cannot be skipped, seconds the bar lingers after
        /// letting go, and the fade to black it ends with.</summary>
        public float skipHold = 1f, skipLock = 1f, skipHide = 2f, skipFade = 0.6f;
        /// <summary>Arrival in G1: seconds of black before it, and the fade up from black.</summary>
        public float endBlack = 0.5f, arrivalFade = 1.2f;
        /// <summary>The music of the whole scene.</summary>
        public string music = "prologue_theme";
        /// <summary>The shots in order.</summary>
        public StoryShot[] shots = Array.Empty<StoryShot>();

        /// <summary>Seconds a line of <paramref name="text"/> stays on screen.</summary>
        public float LineSeconds(string text) => lineBase + linePerChar * (text?.Length ?? 0);

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static StoryScript FromJson(string json) => string.IsNullOrEmpty(json) ? new StoryScript() : JsonUtility.FromJson<StoryScript>(json);
    }

    /// <summary>One shot: a room, how long, how it fades in and out, its camera and its cues.</summary>
    [Serializable]
    public sealed class StoryShot
    {
        /// <summary>Shot id ("1-encadenado"...) for logs and captures.</summary>
        public string id = "";
        /// <summary>Room it plays in ("" = black, no room).</summary>
        public string room = "";
        /// <summary>Length (s).</summary>
        public float seconds = 1f;
        /// <summary>Fade from black at the start and to black at the end (s; 0 = cut).</summary>
        public float fadeIn, fadeOut;
        /// <summary>Light of the room in this shot: "noche", "atardecer", "hora-azul" ("" = the room's own).</summary>
        public string light = "";
        /// <summary>The camera.</summary>
        public StoryCamera camera = new();
        /// <summary>Timed cues (actors, sounds, lines).</summary>
        public StoryCue[] cues = Array.Empty<StoryCue>();
    }

    /// <summary>
    /// A shot's camera, in room metres: <c>fixed</c> at (x, y); <c>pan</c> from x to x2 between panStart and
    /// panStart + panSeconds; <c>follow</c> the giant (as in play). Any mode can also <c>push</c> in: the camera moves
    /// that many metres toward the play plane over pushSeconds from the shot's start (0 = the whole shot).
    /// y &lt; 0 means "the room's floor framing" (the runtime picks it).
    /// </summary>
    [Serializable]
    public sealed class StoryCamera
    {
        /// <summary>"fixed", "pan" or "follow".</summary>
        public string mode = "fixed";
        /// <summary>Centre x (pan: start), pan end, centre y (&lt; 0: default).</summary>
        public float x, x2, y = -1f;
        /// <summary>When the pan starts and how long it takes (s from the shot's start).</summary>
        public float panStart, panSeconds;
        /// <summary>Dolly toward the plane (m) and its duration (0: the whole shot).</summary>
        public float push, pushSeconds;
    }

    /// <summary>
    /// One timed thing in a shot. <c>who</c>: giant, friend, guard (with <c>id</c> 1..3 by x order), villager (id), bars,
    /// chains, stones, sound, music, line. <c>what</c> depends on who (walk, face, crouch, sit, stand, gesture, rest, wake,
    /// curl, glow, jump, startle, open, drop, count, play, lower...). <c>x</c> a room x, <c>value</c> a number (volume,
    /// count, seconds), <c>text</c> a clip name or the line said.
    /// </summary>
    [Serializable]
    public sealed class StoryCue
    {
        /// <summary>Seconds from the shot's start.</summary>
        public float at;
        /// <summary>Actor or channel.</summary>
        public string who = "";
        /// <summary>Which one of several (guard "1", villager "vecina").</summary>
        public string id = "";
        /// <summary>The action.</summary>
        public string what = "";
        /// <summary>Room x (walk targets, places).</summary>
        public float x;
        /// <summary>A number (volume, count, seconds, direction).</summary>
        public float value;
        /// <summary>Clip name, or the line said (who = "line").</summary>
        public string text = "";
    }

    /// <summary>
    /// Timing of a <see cref="StoryScript"/>: where each shot starts, which shot is on, which cues fire in a frame, the
    /// line on screen, the black of the fades and the camera's centre and dolly. No Unity objects: unit-tested.
    /// </summary>
    public sealed class StoryTimeline
    {
        readonly StoryScript script;
        readonly float[] starts;

        /// <summary>Total length (s).</summary>
        public float Total { get; }
        /// <summary>The script.</summary>
        public StoryScript Script => script;
        /// <summary>Number of shots.</summary>
        public int Count => starts.Length;

        /// <summary>Builds the timeline of <paramref name="s"/>.</summary>
        public StoryTimeline(StoryScript s)
        {
            script = s ?? new StoryScript();
            var shots = script.shots ?? Array.Empty<StoryShot>();
            starts = new float[shots.Length];
            float t = 0f;
            for (int i = 0; i < shots.Length; i++) { starts[i] = t; t += Mathf.Max(0f, shots[i].seconds); }
            Total = t;
        }

        /// <summary>The shot <paramref name="i"/>.</summary>
        public StoryShot Shot(int i) => script.shots[i];
        /// <summary>Start of shot <paramref name="i"/> (s).</summary>
        public float Start(int i) => starts[i];

        /// <summary>Index of the shot on at <paramref name="t"/> (clamped to the first and last).</summary>
        public int ShotAt(float t)
        {
            if (starts.Length == 0) return -1;
            for (int i = starts.Length - 1; i >= 0; i--) if (t >= starts[i]) return i;
            return 0;
        }

        /// <summary>A cue and the shot it belongs to.</summary>
        public readonly struct Fired
        {
            /// <summary>Shot index.</summary>
            public readonly int shot;
            /// <summary>The cue.</summary>
            public readonly StoryCue cue;
            /// <summary>Makes one.</summary>
            public Fired(int shot, StoryCue cue) { this.shot = shot; this.cue = cue; }
        }

        /// <summary>The cues whose time is in [<paramref name="from"/>, <paramref name="to"/>), in time order (a cue fires
        /// exactly once however the frames fall).</summary>
        public List<Fired> Between(float from, float to)
        {
            var list = new List<(float t, Fired f)>();
            for (int i = 0; i < starts.Length; i++)
            {
                var cues = script.shots[i].cues;
                if (cues == null) continue;
                foreach (var c in cues)
                {
                    if (c == null) continue;
                    float at = starts[i] + Mathf.Clamp(c.at, 0f, script.shots[i].seconds);
                    if (at >= from && at < to) list.Add((at, new Fired(i, c)));
                }
            }
            list.Sort((a, b) => a.t.CompareTo(b.t)); // stable enough: equal times keep file order (List.Sort is not stable)
            var res = new List<Fired>(list.Count);
            foreach (var x in list) res.Add(x.f);
            return res;
        }

        /// <summary>The line on screen at <paramref name="t"/> (null: none) and how long it has been on.</summary>
        public string LineAt(float t, out float elapsed)
        {
            elapsed = 0f;
            string best = null; float bestAt = float.NegativeInfinity;
            for (int i = 0; i < starts.Length; i++)
            {
                var cues = script.shots[i].cues;
                if (cues == null) continue;
                foreach (var c in cues)
                {
                    if (c == null || c.who != "line") continue;
                    float at = starts[i] + c.at;
                    if (t >= at && t < at + script.LineSeconds(c.text) && at > bestAt) { best = c.text; bestAt = at; }
                }
            }
            if (best != null) elapsed = t - bestAt;
            return best;
        }

        /// <summary>Black over the picture at <paramref name="t"/> (0 clear, 1 black) from the shots' fades.</summary>
        public float Black(float t)
        {
            int i = ShotAt(t);
            if (i < 0) return 1f;
            var s = script.shots[i];
            float local = t - starts[i], k = 0f;
            if (string.IsNullOrEmpty(s.room)) return 1f; // a black shot
            if (s.fadeIn > 0f) k = Mathf.Max(k, 1f - Mathf.Clamp01(local / s.fadeIn));
            if (s.fadeOut > 0f) k = Mathf.Max(k, 1f - Mathf.Clamp01((s.seconds - local) / s.fadeOut));
            return k;
        }

        /// <summary>Camera centre x of shot <paramref name="i"/> at <paramref name="local"/> seconds into it; NaN when it
        /// follows the giant.</summary>
        public float CameraX(int i, float local)
        {
            var c = script.shots[i].camera ?? new StoryCamera();
            switch (c.mode)
            {
                case "follow": return float.NaN;
                case "pan":
                    float u = c.panSeconds > 0f ? Mathf.Clamp01((local - c.panStart) / c.panSeconds) : (local >= c.panStart ? 1f : 0f);
                    return Mathf.Lerp(c.x, c.x2, Mathf.SmoothStep(0f, 1f, u));
                default: return c.x;
            }
        }

        /// <summary>Metres the camera has moved toward the play plane in shot <paramref name="i"/> at <paramref name="local"/>.</summary>
        public float CameraPush(int i, float local)
        {
            var s = script.shots[i]; var c = s.camera ?? new StoryCamera();
            if (c.push == 0f) return 0f;
            float len = c.pushSeconds > 0f ? c.pushSeconds : s.seconds;
            return c.push * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(local / Mathf.Max(0.01f, len)));
        }

        /// <summary>Problems of the script (lines that overlap or run past their shot, cues after the shot's end).</summary>
        public List<string> Validate()
        {
            var bad = new List<string>();
            for (int i = 0; i < starts.Length; i++)
            {
                var s = script.shots[i];
                float lineEnd = float.NegativeInfinity;
                var lines = new List<StoryCue>();
                foreach (var c in s.cues ?? Array.Empty<StoryCue>())
                {
                    if (c == null) continue;
                    if (c.at > s.seconds + 1e-4f) bad.Add($"{s.id}: {c.who} {c.what} at {c.at} after the shot's end {s.seconds}");
                    if (c.who == "line") lines.Add(c);
                }
                lines.Sort((a, b) => a.at.CompareTo(b.at));
                foreach (var c in lines)
                {
                    if (c.at < lineEnd - 1e-4f) bad.Add($"{s.id}: line \"{c.text}\" starts before the previous one ends");
                    lineEnd = c.at + script.LineSeconds(c.text);
                    if (lineEnd > s.seconds + 1e-4f) bad.Add($"{s.id}: line \"{c.text}\" runs past the shot's end");
                }
            }
            return bad;
        }
    }

    /// <summary>
    /// "Mantén para saltar" (design/narrativa/prologo-escena.md, "Saltar la escena"): any key held <c>hold</c> seconds
    /// skips. Not in the first <c>lockSeconds</c>, and a key already down when the scene starts must be released first
    /// (the press that started the game never skips it). Letting go empties the bar at once; it hides
    /// <c>hideSeconds</c> after the last press.
    /// </summary>
    public sealed class SkipHold
    {
        readonly float hold, lockSeconds, hideSeconds;
        float held, idle, elapsed; bool armed;

        /// <summary>True once skipped.</summary>
        public bool Done { get; private set; }
        /// <summary>True while the bar shows.</summary>
        public bool Visible { get; private set; }
        /// <summary>The bar's fill (0..1).</summary>
        public float Progress => Mathf.Clamp01(held / Mathf.Max(0.01f, hold));

        /// <summary>Makes one.</summary>
        public SkipHold(float hold, float lockSeconds, float hideSeconds) { this.hold = hold; this.lockSeconds = lockSeconds; this.hideSeconds = hideSeconds; }

        /// <summary>Advances <paramref name="dt"/> seconds with the key <paramref name="down"/> or not; true once skipped.</summary>
        public bool Tick(bool down, float dt)
        {
            if (Done) return true;
            elapsed += dt;
            if (!down) armed = true;
            if (down) { Visible = true; idle = 0f; }
            else { held = 0f; idle += dt; if (idle >= hideSeconds) Visible = false; }
            if (down && armed && elapsed >= lockSeconds)
            {
                held += dt;
                if (held >= hold - 1e-5f) Done = true;
            }
            return Done;
        }
    }
}
