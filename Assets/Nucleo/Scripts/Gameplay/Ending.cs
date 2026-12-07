using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>The two endings (design/narrativa/final.md, "Final con elección"): A, the golem melts into the core
    /// (sacrifice), or B, it turns round and walks out of N3 (survives).</summary>
    public enum EndingChoice
    {
        /// <summary>No ending chosen.</summary>
        None,
        /// <summary>A: SACRIFICIO confirmed at the altar of N3 (the choice screen, held 1 s).</summary>
        Sacrifice,
        /// <summary>B: VOLVER confirmed at the altar of N3 (the choice screen, held 1 s). The door chooses nothing.</summary>
        Survive,
    }

    /// <summary>
    /// The ending (design/narrativa/final.md): the choice, what it leaves in the save and the order of its parts.
    /// Pure rules, no Unity objects: the runtime is ZoneGame (ZoneGame.Final.cs, StartEnding) with PrologueStory as the
    /// vignette player and CreditsScreen for the roll.
    /// </summary>
    public static class EndingRules
    {
        /// <summary>The key of N3 (tools/design/salas_nucleo.py): it marks the room's altar as the final one, and the save
        /// holds it once any ending has been chosen.</summary>
        public const string FinalKey = "FINAL";
        /// <summary>Saved flag: the game has been completed (an ending was chosen, watched or skipped).</summary>
        public const string CompletedFlag = "fin:completado";
        /// <summary>Saved flags of each ending seen: A (sacrifice) and B (survive).</summary>
        public const string SacrificeFlag = "fin:sacrificio", SurviveFlag = "fin:sobrevive";

        /// <summary>The flag of <paramref name="c"/> (null for None).</summary>
        public static string Flag(EndingChoice c) => c switch
        {
            EndingChoice.Sacrifice => SacrificeFlag,
            EndingChoice.Survive => SurviveFlag,
            _ => null,
        };

        /// <summary>True when <paramref name="gives"/> (a room's keys) holds the final key: that room's altar is the final one.</summary>
        public static bool IsFinalAltar(IEnumerable<string> gives)
        {
            if (gives == null) return false;
            foreach (var k in gives) if (k == FinalKey) return true;
            return false;
        }

        /// <summary>True when the save has been completed.</summary>
        public static bool Completed(GameState s) => s != null && s.Flag(CompletedFlag);

        /// <summary>True when ending <paramref name="c"/> has been seen in this save.</summary>
        public static bool Seen(GameState s, EndingChoice c) => s != null && Flag(c) is { } f && s.Flag(f);

        /// <summary>Marks the save as completed (the final key and the flag). Idempotent.</summary>
        public static void MarkCompleted(GameState s)
        {
            if (s == null) return;
            s.Give(FinalKey);
            s.SetFlag(CompletedFlag);
        }

        /// <summary>Records the choice <paramref name="c"/> (its flag, the completed flag and the final key). Called before
        /// the first vignette: quitting during the scene does not undo it. Idempotent.</summary>
        public static void Choose(GameState s, EndingChoice c)
        {
            if (s == null || c == EndingChoice.None) return;
            s.SetFlag(Flag(c));
            MarkCompleted(s);
        }

        /// <summary>A save of before 2026-12-04 (one ending, the sacrifice): <c>FINAL</c> or <c>fin:completado</c> without
        /// either ending flag counts as A seen. Returns true if it changed the state.</summary>
        public static bool Migrate(GameState s)
        {
            if (s == null || Seen(s, EndingChoice.Sacrifice) || Seen(s, EndingChoice.Survive)) return false;
            if (!s.Has(FinalKey) && !s.Flag(CompletedFlag)) return false;
            Choose(s, EndingChoice.Sacrifice);
            return true;
        }

        /// <summary>Parses the QA choice of <c>-nucleoEnding a|b</c> ("a"/"sacrificio" A, "b"/"sobrevive" B).</summary>
        public static EndingChoice Parse(string v) => (v ?? "").Trim().ToLowerInvariant() switch
        {
            "a" or "sacrificio" or "sacrifice" => EndingChoice.Sacrifice,
            "b" or "sobrevive" or "survive" => EndingChoice.Survive,
            _ => EndingChoice.None,
        };
    }

    /// <summary>Tuning of the choice in N3 (Assets/Nucleo/Data/Resources/final-eleccion.json; design/narrativa/final.md
    /// § 1). Every field has a default.</summary>
    [Serializable]
    public sealed class FinalChoiceConfig
    {
        /// <summary>The altar wakes when the golem comes this close (m, centre to feet).</summary>
        public float wakeRadius = 3f;
        /// <summary>Seconds of one beat of the altar and the golem's core together.</summary>
        public float beatSeconds = 1.6f;
        /// <summary>Seconds the awakening takes to come up (glow, roots, the door's light).</summary>
        public float wakeSeconds = 1.2f;
        /// <summary>The altar's glow: colour, size (m) and intensity at the top of the beat.</summary>
        public string altarColor = "f29be6";
        /// <summary>The altar's halo size (m) and its intensity at the top of the beat.</summary>
        public float altarHalo = 4.2f, altarIntensity = 0.45f;
        /// <summary>The door of N2 tinted with the lantern's warm light: colour, halo size (m), intensity.</summary>
        public string doorColor = "f2a05c";
        /// <summary>The door's halo size (m) and intensity.</summary>
        public float doorHalo = 6f, doorIntensity = 0.35f;
        /// <summary>Grey roots pulled toward the altar: how many, and how far a beat pulls them (m).</summary>
        public int roots = 6;
        /// <summary>How far each beat pulls the roots toward the altar (m).</summary>
        public float rootPull = 0.35f;
        /// <summary>The kneel: the golem's curl at the start of the hold and when it is complete (0 standing .. 1 curled).</summary>
        public float kneelFrom = 0.25f, kneelTo = 1f;
        /// <summary>Seconds the cinema bars take to slide in once the choice is made.</summary>
        public float barsSeconds = 0.5f;
        /// <summary>The choice screen (final.md § 1, 2026-12-07): seconds interact is held to confirm the option shown.</summary>
        public float confirmSeconds = 1f;
        /// <summary>Seconds a direction held past the tap that picks an option walks the golem away (closes the screen).</summary>
        public float walkAwaySeconds = 0.7f;
        /// <summary>Seconds the fill drains back when interact is let go before the end (per full fill).</summary>
        public float drainSeconds = 0.25f;
        /// <summary>Seconds of the playable gesture after confirming (kneeling into the altar / turning to the door), before
        /// the bars.</summary>
        public float gestureSeconds = 1.5f;
        /// <summary>How dark the room goes behind the choice (0 none .. 1 black): the room must still be seen.</summary>
        public float dim = 0.45f;
        /// <summary>How much the highlighted option's light grows in the room (x its awake strength).</summary>
        public float highlightBoost = 1.8f;

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static FinalChoiceConfig FromJson(string json) => string.IsNullOrEmpty(json) ? new FinalChoiceConfig() : JsonUtility.FromJson<FinalChoiceConfig>(json);

        /// <summary>Problems of the values (empty when fine).</summary>
        public List<string> Validate()
        {
            var bad = new List<string>();
            if (wakeRadius <= 0f) bad.Add("wakeRadius must be > 0");
            if (beatSeconds <= 0f) bad.Add("beatSeconds must be > 0");
            if (kneelTo < kneelFrom) bad.Add("kneelTo must be >= kneelFrom");
            if (confirmSeconds <= 0f) bad.Add("confirmSeconds must be > 0");
            if (walkAwaySeconds <= 0f) bad.Add("walkAwaySeconds must be > 0");
            if (gestureSeconds < 0f) bad.Add("gestureSeconds must be >= 0");
            if (dim < 0f || dim >= 1f) bad.Add("dim must be in [0, 1)");
            return bad;
        }
    }

    /// <summary>
    /// The altar of N3 in one visit (design/narrativa/final.md § 1): it wakes once when the golem comes within
    /// <see cref="FinalChoiceConfig.wakeRadius"/> (not saved: a new visit is a new instance). Awake, reaching it opens the
    /// choice (<see cref="FinalChoiceMenu"/>).
    /// </summary>
    public sealed class FinalAltar
    {
        readonly FinalChoiceConfig cfg;

        /// <summary>True once awake in this visit.</summary>
        public bool Awake { get; private set; }

        /// <summary>A new visit.</summary>
        public FinalAltar(FinalChoiceConfig c) { cfg = c ?? new FinalChoiceConfig(); }

        /// <summary>The golem is <paramref name="distance"/> m from the altar; true on the frame it wakes.</summary>
        public bool Near(float distance)
        {
            if (Awake || distance > cfg.wakeRadius) return false;
            Awake = true;
            return true;
        }
    }

    /// <summary>What the choice screen did this frame.</summary>
    public enum FinalChoiceEvent
    {
        /// <summary>Nothing new.</summary>
        None,
        /// <summary>It opened (the golem stopped at the awake altar, or pressed interact there after closing it).</summary>
        Opened,
        /// <summary>The highlighted option changed.</summary>
        Moved,
        /// <summary>Closed without choosing (Esc / pad B, walking away, leaving the altar).</summary>
        Closed,
        /// <summary>Interact held the whole time: <see cref="FinalChoiceMenu.Chosen"/> is the ending.</summary>
        Confirmed,
    }

    /// <summary>One frame of input for the choice screen.</summary>
    public struct FinalChoiceInput
    {
        /// <summary>Seconds since the last frame.</summary>
        public float dt;
        /// <summary>The golem stands at the awake altar, free (on the ground, no other screen open).</summary>
        public bool atAltar;
        /// <summary>Horizontal input (-1 left .. 1 right).</summary>
        public float move;
        /// <summary>Interact is down / went down this frame.</summary>
        public bool interactHeld, interactPressed;
        /// <summary>Back (Esc, pad east) went down this frame.</summary>
        public bool cancel;
    }

    /// <summary>
    /// The choice in N3 (design/narrativa/final.md § 1, rehecho 2026-12-07): at the awake altar the room dims and two
    /// options show, laid out as the room is (the door of N2 on the left, the altar on the right): VOLVER (B) and SACRIFICIO
    /// (A). A tap left or right highlights one; holding interact <see cref="FinalChoiceConfig.confirmSeconds"/> confirms it
    /// (letting go drains the fill). Back, a direction held on past the tap, or leaving the altar closes it without choosing;
    /// it opens again by pressing interact there, or by coming back after leaving. Walking out of the door chooses nothing.
    /// Pure rules: ZoneGame.Final.cs feeds it and draws it.
    /// </summary>
    public sealed class FinalChoiceMenu
    {
        readonly FinalChoiceConfig cfg;
        bool armed = true, needRelease;
        int lastDir;
        float walk;

        /// <summary>A screen tuned by <paramref name="c"/>.</summary>
        public FinalChoiceMenu(FinalChoiceConfig c) { cfg = c ?? new FinalChoiceConfig(); }

        /// <summary>True while it shows.</summary>
        public bool Open { get; private set; }
        /// <summary>The highlighted option (A at first: the altar is what the golem walked up to).</summary>
        public EndingChoice Selected { get; private set; } = EndingChoice.Sacrifice;
        /// <summary>Seconds of the confirm fill.</summary>
        public float Held { get; private set; }
        /// <summary>The confirm fill, 0..1.</summary>
        public float Progress => Mathf.Clamp01(Held / Mathf.Max(0.01f, cfg.confirmSeconds));
        /// <summary>The ending confirmed (None until then; once set the screen is spent).</summary>
        public EndingChoice Chosen { get; private set; } = EndingChoice.None;

        /// <summary>The side of an option on screen and in the room: -1 left (VOLVER, the door), +1 right (SACRIFICIO, the
        /// altar).</summary>
        public static int Side(EndingChoice c) => c == EndingChoice.Survive ? -1 : 1;

        /// <summary>Advances one frame.</summary>
        public FinalChoiceEvent Tick(in FinalChoiceInput i)
        {
            if (Chosen != EndingChoice.None) return FinalChoiceEvent.None;
            int dir = i.move < -0.5f ? -1 : i.move > 0.5f ? 1 : 0;
            if (!Open)
            {
                lastDir = dir;
                if (!i.atAltar) { armed = true; return FinalChoiceEvent.None; }
                // it opens by itself once he stands at the altar (still walking past it, it waits), or on interact there
                if (!(armed && dir == 0) && !i.interactPressed) return FinalChoiceEvent.None;
                Open = true; armed = false; Held = 0f; walk = 0f; Selected = EndingChoice.Sacrifice;
                needRelease = i.interactHeld; // the press that opened it does not start the fill
                return FinalChoiceEvent.Opened;
            }
            if (i.cancel || !i.atAltar) return Close();
            var ev = FinalChoiceEvent.None;
            if (dir != 0 && dir != lastDir)
            {
                var want = dir < 0 ? EndingChoice.Survive : EndingChoice.Sacrifice;
                walk = 0f;
                if (want != Selected) { Selected = want; Held = 0f; ev = FinalChoiceEvent.Moved; }
            }
            else if (dir != 0) { walk += Mathf.Max(0f, i.dt); if (walk >= cfg.walkAwaySeconds) { lastDir = dir; return Close(); } }
            else walk = 0f;
            lastDir = dir;
            if (needRelease) { if (!i.interactHeld) needRelease = false; return ev; }
            if (i.interactHeld)
            {
                Held += Mathf.Max(0f, i.dt);
                if (Held >= cfg.confirmSeconds - 1e-5f) { Chosen = Selected; Open = false; return FinalChoiceEvent.Confirmed; }
            }
            else Held = Mathf.Max(0f, Held - Mathf.Max(0f, i.dt) * cfg.confirmSeconds / Mathf.Max(0.01f, cfg.drainSeconds));
            return ev;
        }

        FinalChoiceEvent Close() { Open = false; Held = 0f; walk = 0f; needRelease = false; return FinalChoiceEvent.Closed; }
    }

    /// <summary>The parts of the ending, in order.</summary>
    public enum EndingPhase
    {
        /// <summary>The told scene (the vignettes of final-escena.json or final-b-escena.json).</summary>
        Scene,
        /// <summary>The credits roll (creditos.json).</summary>
        Credits,
        /// <summary>Over: back to the title.</summary>
        Done,
    }

    /// <summary>What moves the ending forward.</summary>
    public enum EndingEvent
    {
        /// <summary>The scene ended (watched to the end or skipped).</summary>
        SceneEnded,
        /// <summary>The roll reached its end.</summary>
        CreditsEnded,
        /// <summary>The player held the skip during the roll.</summary>
        CreditsSkipped,
    }

    /// <summary>
    /// The ending's state machine with its explicit transition table: Scene -(SceneEnded)-> Credits -(CreditsEnded |
    /// CreditsSkipped)-> Done. Any other event is ignored (returns false), so no invalid state is reachable.
    /// </summary>
    public sealed class EndingFlow
    {
        static readonly Dictionary<(EndingPhase, EndingEvent), EndingPhase> Table = new()
        {
            [(EndingPhase.Scene, EndingEvent.SceneEnded)] = EndingPhase.Credits,
            [(EndingPhase.Credits, EndingEvent.CreditsEnded)] = EndingPhase.Done,
            [(EndingPhase.Credits, EndingEvent.CreditsSkipped)] = EndingPhase.Done,
        };

        /// <summary>The current part.</summary>
        public EndingPhase Phase { get; private set; }

        /// <summary>Starts at <paramref name="start"/> (Scene; Credits for captures of the roll alone).</summary>
        public EndingFlow(EndingPhase start = EndingPhase.Scene) { Phase = start; }

        /// <summary>Applies <paramref name="e"/>; true if it moved the flow.</summary>
        public bool Fire(EndingEvent e)
        {
            if (!Table.TryGetValue((Phase, e), out var next)) return false;
            Phase = next;
            return true;
        }
    }

    /// <summary>One line of the credits: <c>kind</c> title (the game's logo), heading (amber), name (bone), small
    /// (dim) or gap (empty space); <c>text</c> may be a localisation key written <c>loc:key</c>.</summary>
    [Serializable]
    public sealed class CreditLine
    {
        /// <summary>title, heading, name, small or gap.</summary>
        public string kind = "name";
        /// <summary>The text, or <c>loc:key</c>.</summary>
        public string text = "";
    }

    /// <summary>
    /// The credits roll (Assets/Nucleo/Data/Resources/creditos.json, generated by tools/design/creditos.py from
    /// Assets/Art/CREDITS.md and the project credits): lines that scroll up the 640x360 grid at <c>speed</c> game pixels
    /// per second, after <c>startDelay</c> s of black; the last line stops at the centre and stays <c>endHold</c> s.
    /// </summary>
    [Serializable]
    public sealed class CreditsData
    {
        /// <summary>Scroll speed (game pixels per second).</summary>
        public float speed = 20f;
        /// <summary>Seconds of the empty roll before the first line enters, and seconds the last line holds.</summary>
        public float startDelay = 1f, endHold = 4f;
        /// <summary>Fade to black at the very end (s), before the title.</summary>
        public float fadeOut = 1.2f;
        /// <summary>Music of the roll ("" keeps the scene's).</summary>
        public string music = "";
        /// <summary>Ending B: the roll's music and its last line (design/narrativa/final.md, "Créditos de B"); "" keeps A's.</summary>
        public string musicB = "", lastB = "";
        /// <summary>The lines, top to bottom.</summary>
        public CreditLine[] lines = Array.Empty<CreditLine>();

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static CreditsData FromJson(string json) => string.IsNullOrEmpty(json) ? new CreditsData() : JsonUtility.FromJson<CreditsData>(json);

        /// <summary>The roll of ending <paramref name="c"/>: the same lines; for B its music and its last line. Returns this.</summary>
        public CreditsData For(EndingChoice c)
        {
            if (c != EndingChoice.Survive) return this;
            if (!string.IsNullOrEmpty(musicB)) music = musicB;
            if (!string.IsNullOrEmpty(lastB) && lines != null && lines.Length > 0 && lines[lines.Length - 1] != null) lines[lines.Length - 1].text = lastB;
            return this;
        }

        /// <summary>Height in game pixels of a line of <paramref name="kind"/> (title: the logo's height).</summary>
        public static float Height(string kind, float titleHeight = 40f) => kind switch
        {
            "title" => titleHeight + 10f,
            "heading" => 18f,
            "small" => 11f,
            "gap" => 14f,
            _ => 12f,
        };

        /// <summary>The roll's text column: the top of each line relative to the first (game pixels), and the total.</summary>
        public float[] Layout(out float total, float titleHeight = 40f)
        {
            var ls = lines ?? Array.Empty<CreditLine>();
            var tops = new float[ls.Length];
            float y = 0f;
            for (int i = 0; i < ls.Length; i++) { tops[i] = y; y += Height(ls[i]?.kind, titleHeight); }
            total = y;
            return tops;
        }
    }

    /// <summary>
    /// Timing of the roll on a screen <paramref name="screenH"/> game pixels high: the column enters from the bottom
    /// edge after the start delay and scrolls until its LAST line sits at the screen's centre, holds, then fades.
    /// </summary>
    public sealed class CreditsRoll
    {
        readonly CreditsData data;
        readonly float screenH, total, lastTop;

        /// <summary>The line tops (relative to the first line).</summary>
        public float[] Tops { get; }
        /// <summary>Seconds of scroll (from entering to the last line at the centre).</summary>
        public float ScrollSeconds { get; }
        /// <summary>Whole length: delay + scroll + hold + fade.</summary>
        public float Duration { get; }

        /// <summary>Builds it.</summary>
        public CreditsRoll(CreditsData d, float screenH, float titleHeight = 40f)
        {
            data = d ?? new CreditsData();
            this.screenH = screenH;
            Tops = data.Layout(out total, titleHeight);
            lastTop = Tops.Length > 0 ? Tops[Tops.Length - 1] : 0f;
            // the column starts with its first line at the bottom edge (y = screenH) and ends with the last at the centre
            float travel = screenH - screenH * 0.5f + lastTop;
            ScrollSeconds = travel / Mathf.Max(1f, data.speed);
            Duration = Mathf.Max(0f, data.startDelay) + ScrollSeconds + Mathf.Max(0f, data.endHold) + Mathf.Max(0f, data.fadeOut);
        }

        /// <summary>Screen y (game pixels from the top) of the first line's top at <paramref name="t"/> seconds.</summary>
        public float FirstLineY(float t)
        {
            float s = Mathf.Clamp(t - data.startDelay, 0f, ScrollSeconds);
            return screenH - s * data.speed;
        }

        /// <summary>Black over the roll at <paramref name="t"/> (0..1): the final fade.</summary>
        public float Black(float t)
        {
            float fadeAt = Duration - data.fadeOut;
            return data.fadeOut <= 0f ? (t >= Duration ? 1f : 0f) : Mathf.Clamp01((t - fadeAt) / data.fadeOut);
        }

        /// <summary>True once the roll is over.</summary>
        public bool Ended(float t) => t >= Duration;
    }

    /// <summary>Localisation of story data: texts written <c>loc:key</c> are replaced by <paramref name="lookup"/>(key).</summary>
    public static class StoryText
    {
        /// <summary>Prefix that marks a localisation key.</summary>
        public const string Prefix = "loc:";

        /// <summary>The text itself, or its translation when it is a <c>loc:key</c>.</summary>
        public static string Resolve(string text, Func<string, string> lookup)
        {
            if (string.IsNullOrEmpty(text) || lookup == null || !text.StartsWith(Prefix, StringComparison.Ordinal)) return text;
            return lookup(text.Substring(Prefix.Length));
        }

        /// <summary>Resolves the speaker and every line cue of <paramref name="s"/> in place (do it before building the
        /// timeline: the time a line stays depends on its length in the language shown). Returns <paramref name="s"/>.</summary>
        public static StoryScript Localize(StoryScript s, Func<string, string> lookup)
        {
            if (s == null) return null;
            s.speaker = Resolve(s.speaker, lookup);
            foreach (var shot in s.shots ?? Array.Empty<StoryShot>())
                foreach (var c in shot?.cues ?? Array.Empty<StoryCue>())
                    if (c != null && (c.who == "line" || c.who == "toast")) { c.text = Resolve(c.text, lookup); if (c.who == "line") c.id = Resolve(c.id, lookup); }
            if (s.edge != null)
            {
                s.edge.speaker = Resolve(s.edge.speaker, lookup);
                for (int i = 0; i < (s.edge.lines?.Length ?? 0); i++) s.edge.lines[i] = Resolve(s.edge.lines[i], lookup);
            }
            return s;
        }

        /// <summary>Suffix of a line's nameless variant (a run that never heard Orin say the golem's name, orin:presentado).</summary>
        public const string AnonSuffix = ".anon";

        /// <summary>A run without Orin's introduction: every line cue <c>loc:key</c> whose <c>key.anon</c> exists
        /// (<paramref name="has"/>) is pointed at it, so no line says a name the player never heard. Call before
        /// <see cref="Localize(StoryScript, Func{string, string})"/>. Returns <paramref name="s"/>.</summary>
        public static StoryScript Anonymous(StoryScript s, Func<string, bool> has)
        {
            if (s == null || has == null) return s;
            foreach (var shot in s.shots ?? Array.Empty<StoryShot>())
                foreach (var c in shot?.cues ?? Array.Empty<StoryCue>())
                    if (c != null && c.who == "line" && c.text != null && c.text.StartsWith(Prefix, StringComparison.Ordinal) && has(c.text.Substring(Prefix.Length) + AnonSuffix))
                        c.text += AnonSuffix;
            return s;
        }

        /// <summary>Resolves every credit line of <paramref name="d"/> in place. Returns <paramref name="d"/>.</summary>
        public static CreditsData Localize(CreditsData d, Func<string, string> lookup)
        {
            if (d == null) return null;
            foreach (var l in d.lines ?? Array.Empty<CreditLine>()) if (l != null) l.text = Resolve(l.text, lookup);
            return d;
        }
    }
}
