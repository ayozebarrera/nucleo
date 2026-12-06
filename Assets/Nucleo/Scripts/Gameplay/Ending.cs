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
        /// <summary>A: held interact 2 s at the altar of N3.</summary>
        Sacrifice,
        /// <summary>B: left N3 through the door of N2 with the altar awake (only the first time).</summary>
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

        /// <summary>Crossing the door of N3 starts ending B only with the altar awake in this visit and the first time
        /// (B already seen: the door is a door again).</summary>
        public static bool SurviveStarts(GameState s, bool altarAwake) => altarAwake && !Seen(s, EndingChoice.Survive);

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
        /// <summary>Seconds interact must be held at the altar for A; letting go before cancels.</summary>
        public float holdSeconds = 2f;
        /// <summary>Seconds of one beat of the altar and the golem's core together.</summary>
        public float beatSeconds = 1.6f;
        /// <summary>Seconds the awakening takes to come up (glow, roots, the door's light).</summary>
        public float wakeSeconds = 1.2f;
        /// <summary>The altar's glow: colour, size (m) and intensity at the top of the beat.</summary>
        public string altarColor = "f5b45c";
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

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static FinalChoiceConfig FromJson(string json) => string.IsNullOrEmpty(json) ? new FinalChoiceConfig() : JsonUtility.FromJson<FinalChoiceConfig>(json);

        /// <summary>Problems of the values (empty when fine).</summary>
        public List<string> Validate()
        {
            var bad = new List<string>();
            if (wakeRadius <= 0f) bad.Add("wakeRadius must be > 0");
            if (holdSeconds <= 0f) bad.Add("holdSeconds must be > 0");
            if (beatSeconds <= 0f) bad.Add("beatSeconds must be > 0");
            if (kneelTo < kneelFrom) bad.Add("kneelTo must be >= kneelFrom");
            return bad;
        }
    }

    /// <summary>What happened to the hold at the altar this frame.</summary>
    public enum AltarHoldEvent
    {
        /// <summary>Nothing new.</summary>
        None,
        /// <summary>The player started holding (the golem kneels).</summary>
        Started,
        /// <summary>Let go (or could no longer hold) before the end: the golem stands up.</summary>
        Cancelled,
        /// <summary>Held the whole time: ending A.</summary>
        Completed,
    }

    /// <summary>
    /// The altar of N3 in one visit (design/narrativa/final.md § 1): it wakes once when the golem comes within
    /// <see cref="FinalChoiceConfig.wakeRadius"/> (not saved: a new visit is a new instance), and holding interact
    /// <see cref="FinalChoiceConfig.holdSeconds"/> at it completes the choice A; letting go before cancels.
    /// </summary>
    public sealed class FinalAltar
    {
        readonly FinalChoiceConfig cfg;
        bool holding;

        /// <summary>True once awake in this visit.</summary>
        public bool Awake { get; private set; }
        /// <summary>Seconds held so far (0 when not holding).</summary>
        public float Held { get; private set; }
        /// <summary>The hold, 0..1.</summary>
        public float Progress => Mathf.Clamp01(Held / Mathf.Max(0.01f, cfg.holdSeconds));
        /// <summary>True while interact is being held at the altar.</summary>
        public bool Holding => holding;
        /// <summary>True once the hold completed (A chosen).</summary>
        public bool Done { get; private set; }

        /// <summary>A new visit.</summary>
        public FinalAltar(FinalChoiceConfig c) { cfg = c ?? new FinalChoiceConfig(); }

        /// <summary>The golem is <paramref name="distance"/> m from the altar; true on the frame it wakes.</summary>
        public bool Near(float distance)
        {
            if (Awake || distance > cfg.wakeRadius) return false;
            Awake = true;
            return true;
        }

        /// <summary>Advances the hold <paramref name="dt"/> s. <paramref name="held"/>: interact is down;
        /// <paramref name="canHold"/>: the golem is at the altar, on the ground and free to kneel.</summary>
        public AltarHoldEvent Tick(bool held, bool canHold, float dt)
        {
            if (Done) return AltarHoldEvent.None;
            if (!holding)
            {
                if (!held || !canHold) return AltarHoldEvent.None;
                holding = true; Held = 0f;
                Awake = true; // holding at the altar means standing at it
                return AltarHoldEvent.Started;
            }
            if (!held || !canHold) { holding = false; Held = 0f; return AltarHoldEvent.Cancelled; }
            Held += Mathf.Max(0f, dt);
            if (Held >= cfg.holdSeconds - 1e-5f) { holding = false; Done = true; return AltarHoldEvent.Completed; }
            return AltarHoldEvent.None;
        }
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

        /// <summary>Resolves every credit line of <paramref name="d"/> in place. Returns <paramref name="d"/>.</summary>
        public static CreditsData Localize(CreditsData d, Func<string, string> lookup)
        {
            if (d == null) return null;
            foreach (var l in d.lines ?? Array.Empty<CreditLine>()) if (l != null) l.text = Resolve(l.text, lookup);
            return d;
        }
    }
}
