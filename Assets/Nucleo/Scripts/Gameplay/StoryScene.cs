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
        /// <summary>Name over the friend's lines (a loc key in the data). Empty: no name, as before he introduces himself
        /// (the prologue); the ending uses "Orin" (<see cref="Orin"/>).</summary>
        public string speaker = "";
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
        /// <summary>Cinema bars over the whole scene (the prologue's vignettes); null or <c>px</c> 0: none (the ending).</summary>
        public LetterboxDef letterbox;
        /// <summary>A line appears this long after its cue (s): the vignette's text comes 0.8 s after the fade in.</summary>
        public float textDelay;
        /// <summary>Seconds a held vignette waits for the button before going on by itself (0: never; a tuning knob).</summary>
        public float autoAdvance;
        /// <summary>The people of the scene who are neither the giant nor the friend (the laboratory's scientists), by id.</summary>
        public HumanProfile[] humans = Array.Empty<HumanProfile>();
        /// <summary>The playable edge that follows the vignettes (prologue only; null in the ending).</summary>
        public StoryEdge edge;

        /// <summary>The human profile <paramref name="id"/>, or null.</summary>
        public HumanProfile Human(string id) => Array.Find(humans ?? Array.Empty<HumanProfile>(), h => h != null && h.id == id);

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
        /// <summary>A vignette: after <see cref="seconds"/> minus its fade out the scene waits for the accept button (the
        /// fade out runs after the press).</summary>
        public bool hold;
        /// <summary>The cell's bars in this shot: "open", "closed" or "" (as they are).</summary>
        public string bars = "";
        /// <summary>The giant's chain: "wrist" (from the wall to his wrist), "floor" (lying open on the floor) or "" (none).</summary>
        public string chain = "";
        /// <summary>Who stands where, in what pose: placed when the shot starts and held still (a vignette).</summary>
        public StoryActor[] actors = Array.Empty<StoryActor>();
        /// <summary>Things placed in the shot (the glowing stone, the flask, the guards' lanterns).</summary>
        public StoryProp[] props = Array.Empty<StoryProp>();
    }

    /// <summary>One actor of a vignette, still in a pose (design/narrativa/prologo-escena.md, "Viñetas, no animación").</summary>
    [Serializable]
    public sealed class StoryActor
    {
        /// <summary>"giant", "friend" or "human" (with <see cref="id"/> a profile of <see cref="StoryScript.humans"/>).</summary>
        public string who = "";
        /// <summary>The human's profile id.</summary>
        public string id = "";
        /// <summary>Room x (m) and depth z (m, toward the back; 0 = the play plane).</summary>
        public float x, z;
        /// <summary>Facing: +1 right, -1 left (0: the actor's own).</summary>
        public float face;
        /// <summary>Giant: "rest" (curled), "sit" (sitting up, alert), "rising" (half up), "stand". Friend and humans:
        /// "stand", "crouch", "reach" (an open hand), "point". </summary>
        public string pose = "stand";
        /// <summary>What it holds: "lantern" (in the hand), "lantern-ground" (on the floor beside it), "tablet", "flask".</summary>
        public string prop = "";
        /// <summary>Seconds after the line appears when a "!" pops over the head (negative: none).</summary>
        public float mark = -1f;
    }

    /// <summary>A thing placed in a vignette.</summary>
    [Serializable]
    public sealed class StoryProp
    {
        /// <summary>"stone" (the small glowing stone), "flask" (the sample flask: <c>value</c> 1 lit, 0 empty),
        /// "guards" (three guards' lanterns far off, swaying), "lantern" (a lantern on the floor).</summary>
        public string kind = "";
        /// <summary>Room x, y (≤ 0: on the floor) and depth z (m).</summary>
        public float x, y, z;
        /// <summary>A number: the flask lit; the stone beating with the core (1) or alone (0).</summary>
        public float value;
    }

    /// <summary>The cinema bars (design/narrativa/prologo-escena.md, "Franjas de cinemática"): px on the 640x360 grid,
    /// seconds to slide in, to slide out when the player gets control, and the HUD's fade after them.</summary>
    [Serializable]
    public sealed class LetterboxDef
    {
        /// <summary>Height of each bar (grid px).</summary>
        public float px = 40f;
        /// <summary>Slide in, slide out, HUD fade in (s).</summary>
        public float inSeconds = 0.5f, outSeconds = 0.8f, hudSeconds = 0.4f;
    }

    /// <summary>The playable edge of P3 after the vignettes ("El borde, jugable"): where everyone stands, the friend's three
    /// lines and the beats of the lantern and the climb onto the shoulder. Times in seconds, positions in room metres.</summary>
    [Serializable]
    public sealed class StoryEdge
    {
        /// <summary>The room.</summary>
        public string room = "P3";
        /// <summary>The giant's x and the friend's x on the lip.</summary>
        public float giantX = 22f, friendX = 24.5f;
        /// <summary>The friend's three lines (loc keys) and the speaker's name.</summary>
        public string[] lines = Array.Empty<string>();
        /// <summary>Speaker (loc key). Empty: the friend has not said his name yet (<see cref="Orin"/>).</summary>
        public string speaker = "";
        /// <summary>Fade from black, the friend turns round, the least a line stays before the button moves it on.</summary>
        public float fadeIn = 0.6f, turnAt = 1f, lineMin = 1.2f;
        /// <summary>The lantern: the throw's flight, the delay to the far landing and the light coming up, its x landing.</summary>
        public float throwSeconds = 0.9f, lightDelay = 1.2f, throwToX = 28.5f;
        /// <summary>The climb onto the shoulder: the giant crouches, the friend climbs, the giant stands (total).</summary>
        public float crouchSeconds = 0.4f, climbSeconds = 1.2f;
        /// <summary>The fall into G1: fade to black during the fall, and the fade up on arrival.</summary>
        public float fallFade = 1f, arrivalFade = 1.2f;
        /// <summary>In G1: getting off the shoulder, then walking to the lantern (m/s).</summary>
        public float dismountSeconds = 0.5f, walkSpeed = 2.4f;
        /// <summary>The guards' lanterns behind the barrier (room x, Medio band).</summary>
        public float[] guardLanterns = Array.Empty<float>();
    }

    /// <summary>
    /// The cinema bars and the HUD under them, on their own clock (pure): <see cref="In"/> slides the bars in, <see cref="Out"/>
    /// slides them out and then fades the HUD in. Used by the vignettes and the edge (ZoneGame draws them).
    /// </summary>
    public sealed class Letterbox
    {
        readonly LetterboxDef def;
        float k, hud = 1f; int dir; // dir: +1 sliding in, -1 sliding out, 0 still

        /// <summary>Makes one, bars out and HUD on.</summary>
        public Letterbox(LetterboxDef d) { def = d ?? new LetterboxDef(); }

        /// <summary>How far in the bars are (0 out .. 1 in).</summary>
        public float Amount => k;
        /// <summary>Height of each bar now (grid px).</summary>
        public float Bar => Mathf.Round(def.px * Mathf.SmoothStep(0f, 1f, k));
        /// <summary>The HUD's alpha (0 while the bars are in, fading up after they leave).</summary>
        public float Hud => hud;
        /// <summary>True while the bars are on screen at all.</summary>
        public bool Shown => k > 0f;

        /// <summary>Bars slide in (the HUD goes at once).</summary>
        public void In() { dir = 1; hud = 0f; }
        /// <summary>Bars in at once (a scene that starts under them).</summary>
        public void Set() { dir = 0; k = 1f; hud = 0f; }
        /// <summary>Bars slide out, then the HUD fades in.</summary>
        public void Out() { dir = -1; }

        /// <summary>Advances <paramref name="dt"/> seconds.</summary>
        public void Tick(float dt)
        {
            if (dir > 0) { k = Mathf.Min(1f, k + dt / Mathf.Max(0.01f, def.inSeconds)); if (k >= 1f) dir = 0; }
            else if (dir < 0)
            {
                if (k > 0f) k = Mathf.Max(0f, k - dt / Mathf.Max(0.01f, def.outSeconds));
                else { hud = Mathf.Min(1f, hud + dt / Mathf.Max(0.01f, def.hudSeconds)); if (hud >= 1f) dir = 0; }
            }
        }
    }

    /// <summary>
    /// The button on a held vignette or an edge line ("Avance con botón"): pressing before <c>min</c> seconds only writes
    /// the whole text at once; from <c>min</c> on the "go on" mark shows and a press moves on. After <c>auto</c> seconds
    /// (0: never) it moves on by itself.
    /// </summary>
    public sealed class StoryAdvance
    {
        /// <summary>What a press did.</summary>
        public enum Result { None, CompleteText, Next }

        /// <summary>True once the text was completed by a press.</summary>
        public bool TextForced { get; private set; }

        /// <summary>A new vignette or line.</summary>
        public void Reset() => TextForced = false;

        /// <summary>True when the "go on" mark shows.</summary>
        public static bool Ready(float local, float min) => local >= min;

        /// <summary>The button was pressed at <paramref name="local"/> seconds into the vignette (<paramref name="textDone"/>:
        /// the line is fully written or there is none).</summary>
        public Result Press(float local, float min, bool textDone)
        {
            if (local >= min) return Result.Next;
            if (!textDone && !TextForced) { TextForced = true; return Result.CompleteText; }
            return Result.None;
        }

        /// <summary>True when a vignette waiting since <paramref name="min"/> goes on by itself at <paramref name="local"/>.</summary>
        public static bool Auto(float local, float min, float auto) => auto > 0f && local >= min + auto;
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
        /// <summary>A still dolly toward the plane (m) the shot starts at (a closer shot); the push adds to it.</summary>
        public float zoom;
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
        public string LineAt(float t, out float elapsed) => LineAt(t, out elapsed, out _);

        /// <summary>The line on screen at <paramref name="t"/>, how long it has been on and who says it (the cue's
        /// <c>id</c>, else the script's speaker). A line appears <see cref="StoryScript.textDelay"/> after its cue; in a
        /// held vignette it stays to the shot's end.</summary>
        public string LineAt(float t, out float elapsed, out string speaker)
        {
            elapsed = 0f; speaker = null;
            string best = null; float bestAt = float.NegativeInfinity;
            for (int i = 0; i < starts.Length; i++)
            {
                var sh = script.shots[i];
                if (sh.cues == null) continue;
                foreach (var c in sh.cues)
                {
                    if (c == null || c.who != "line") continue;
                    float at = starts[i] + c.at + script.textDelay;
                    float until = sh.hold ? starts[i] + sh.seconds : at + script.LineSeconds(c.text);
                    if (t >= at && t < until && at > bestAt) { best = c.text; bestAt = at; speaker = string.IsNullOrEmpty(c.id) ? script.speaker : c.id; }
                }
            }
            if (best != null) elapsed = t - bestAt;
            return best;
        }

        /// <summary>Where the clock stops in shot <paramref name="i"/> until the button (a held vignette: its end minus its
        /// fade out); NaN when it does not wait.</summary>
        public float HoldAt(int i)
        {
            var s = script.shots[i];
            return s.hold ? starts[i] + Mathf.Max(0f, s.seconds - s.fadeOut) : float.NaN;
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
            if (c.push == 0f) return c.zoom;
            float len = c.pushSeconds > 0f ? c.pushSeconds : s.seconds;
            return c.zoom + c.push * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(local / Mathf.Max(0.01f, len)));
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
                    if (!s.hold && lineEnd > s.seconds + 1e-4f) bad.Add($"{s.id}: line \"{c.text}\" runs past the shot's end");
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
