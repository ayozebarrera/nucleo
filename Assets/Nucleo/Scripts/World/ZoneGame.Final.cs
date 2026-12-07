using System.Collections;
using System.Globalization;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The choice in N3 (design/narrativa/final.md § 1, rehecho 2026-12-07): the altar wakes when the golem comes near
    /// (<see cref="FinalAltar"/>, <see cref="FinalAltarLook"/>); reaching it awake opens the choice screen
    /// (<see cref="FinalChoiceMenu"/>): the room dims, VOLVER (the door, amber) on the left and SACRIFICIO (the altar,
    /// lilac) on the right, as the room lays them out; the highlighted option's light grows in the room; holding interact
    /// 1 s confirms. Then the playable gesture (kneeling into the altar / turning to the door, 1.5 s), the bars, the
    /// choice saved and the vignettes (StartEnding). Walking out of the door chooses nothing.
    /// </summary>
    public sealed partial class ZoneGame
    {
        // Ending B's vignettes (Assets/Nucleo/Data/final-b-escena.json).
        [SerializeField] TextAsset endingBData;
        FinalChoiceConfig finalCfg;
        FinalAltar finalAltar; AltarEntity finalAltarEntity; FinalAltarLook finalLook;
        FinalChoiceMenu finalMenu;
        int finalReachFrame = -10; bool deciding;
        float finalDim, finalFill;
        EndingChoice endingChoice;

        /// <summary>The choice's tuning (Resources/final-eleccion.json).</summary>
        public FinalChoiceConfig FinalConfig
        {
            get
            {
                if (finalCfg != null) return finalCfg;
                finalCfg = FinalChoiceConfig.FromJson(Resources.Load<TextAsset>("final-eleccion")?.text);
                foreach (var err in finalCfg.Validate()) Debug.LogWarning("[Final] final-eleccion.json: " + err);
                return finalCfg;
            }
        }

        /// <summary>The look of the final altar of the room on screen (null elsewhere): the ending's vignettes in N3 wake it
        /// and put it out.</summary>
        public FinalAltarLook FinalLook => finalLook;

        /// <summary>The ending playing (None outside it).</summary>
        public EndingChoice EndingChoice => endingChoice;

        /// <summary>True while the choice screen shows (Esc closes it, not the pause).</summary>
        bool FinalChoiceOpen => finalMenu != null && finalMenu.Open;

        /// <summary>True if <paramref name="a"/> is the final altar of the room being played.</summary>
        public bool IsFinalAltar(AltarEntity a) => a != null && a == finalAltarEntity;

        // A room was loaded: the final altar gets a new visit (awake once per visit, nothing saved).
        void FinalRoomEntered(bool storySet)
        {
            finalAltar = null; finalAltarEntity = null; finalLook = null; finalMenu = null; finalReachFrame = -10; finalDim = 0f; finalFill = 0f;
            if (giant != null && !storySet) giant.SceneGlow = 0f;
            if (room == null || !EndingRules.IsFinalAltar(room.Def.gives)) return;
            foreach (var e in room.Entities) if (e is AltarEntity a) { finalAltarEntity = a; break; }
            if (finalAltarEntity == null) return;
            finalLook = FinalAltarLook.Build(this, room, finalAltarEntity, FinalConfig);
            if (storySet) return; // a vignette wakes it by cue
            finalAltar = new FinalAltar(FinalConfig);
            finalMenu = new FinalChoiceMenu(FinalConfig);
            Debug.Log($"[Final] altar of {room.Def.id} asleep t={ShotClock:F2}");
        }

        /// <summary>The golem overlaps the final altar this frame: interact is for it (not for Recogerse). With the choice
        /// closed, its plaque says how to open it again.</summary>
        public void FinalAltarReach(AltarEntity a)
        {
            interactNearFrame = Time.frameCount;
            finalReachFrame = Time.frameCount;
            if (finalMenu != null && !finalMenu.Open && !deciding && finalAltar != null && finalAltar.Awake)
                Prompt(a.WorldBounds.center + Vector3.up * 2.6f, Loc.T("hud.verb.elegir"));
        }

        // QA: -nucleoChoicePick b@6.5,a@8 highlights those options from those capture times on (a pilot cannot tap arrows).
        EndingChoice QaPick()
        {
            string v = ArgValue("-nucleoChoicePick", "");
            var pick = EndingChoice.None;
            if (string.IsNullOrEmpty(v)) return pick;
            foreach (var part in v.Split(','))
            {
                var kv = part.Split('@');
                if (kv.Length == 2 && float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float at) && ShotClock >= at) pick = EndingRules.Parse(kv[0]);
            }
            return pick;
        }

        // Every play frame in the final room: wake, the choice screen, the lights of the two options.
        void FinalTick()
        {
            if (finalAltar == null || finalAltarEntity == null || finalMenu == null || ending != null) return;
            float dt = Time.deltaTime;
            var feet = giant.transform.position;
            var ac = finalAltarEntity.WorldBounds.center;
            float d = Vector2.Distance(new Vector2(feet.x, feet.y), new Vector2(ac.x, finalAltarEntity.WorldBounds.min.y));
            if (finalAltar.Near(d))
            {
                finalLook?.WakeUp();
                Sfx("altar_pickup", ac, 0.35f);
                Debug.Log($"[Final] altar awake d={d:F1} t={ShotClock:F2}");
            }
            if (deciding) return;
            // the input: interact (or up in the classic layout, InteractKey), left/right, back; QA flags stand in for keys
            var li = giant.LastInput;
            bool upHeld = !DeviceGiantInput.UsingGamepad && ControlKeys.Layout == ControlLayout.Classic && li.vertical > 0.5f && Mathf.Abs(li.move) < 0.1f;
            bool qaHold = float.TryParse(ArgValue("-nucleoAltarHold", "-1"), NumberStyles.Float, CultureInfo.InvariantCulture, out float qa) && qa >= 0f && ShotClock >= qa;
            float move = li.move;
            var pick = QaPick();
            if (pick != EndingChoice.None && finalMenu.Open && pick != finalMenu.Selected) move = FinalChoiceMenu.Side(pick);
            bool reach = Time.frameCount - finalReachFrame <= 1;
            var m = giant.Motor;
            bool free = m.Grounded && (m.Action == GiantAction.Free || giant.Resting) && talking == null && !paused && !showMap
                        && !vetaScreen.Open && !rootScreen.Open && !shopScreen.Open && !abilityPanel.Open;
            var input = new FinalChoiceInput
            {
                dt = dt, atAltar = reach && free && finalAltar.Awake, move = move,
                interactHeld = qaHold || li.interactHeld || upHeld,
                interactPressed = qaHold || li.interactPressed || (upHeld && Time.frameCount - interactEdgeFrame <= 1),
                cancel = !paused && ControlKeys.Back,
            };
            switch (finalMenu.Tick(input))
            {
                case FinalChoiceEvent.Opened:
                    giant.InputLocked = true; giant.Motor.Velocity = Vector2.zero;
                    Nucleo.Audio.NucleoAudio.Ui("ui_open", 0.7f);
                    Debug.Log($"[Final] choice open t={ShotClock:F2}");
                    break;
                case FinalChoiceEvent.Moved:
                    Nucleo.Audio.NucleoAudio.Ui("ui_move", 0.7f);
                    Debug.Log($"[Final] choice {finalMenu.Selected} t={ShotClock:F2}");
                    break;
                case FinalChoiceEvent.Closed:
                    giant.InputLocked = sceneLock;
                    Debug.Log($"[Final] choice closed t={ShotClock:F2}");
                    break;
                case FinalChoiceEvent.Confirmed:
                    Debug.Log($"[Final] choice confirmed {finalMenu.Chosen} t={ShotClock:F2}");
                    Nucleo.Audio.NucleoAudio.Ui("ui_confirm", 0.9f);
                    StartCoroutine(Gesture(finalMenu.Chosen));
                    return;
            }
            finalDim = Mathf.MoveTowards(finalDim, finalMenu.Open ? 1f : 0f, dt / 0.25f);
            finalFill = finalMenu.Progress;
            // the highlighted option's light grows in the room: the altar (lilac) or the door (amber)
            if (finalLook != null) finalLook.Lean = finalMenu.Open ? FinalChoiceMenu.Side(finalMenu.Selected) * (1f + finalFill) : 0f;
            // the golem's core beats with the altar once awake
            float w = finalLook != null ? finalLook.Wake : 0f, beat = finalLook != null ? finalLook.Beat : 0f;
            if (w > 0f)
            {
                coreMat.SetColor("_Emission", CoreGlowColor * (0.9f + 1.1f * w * beat));
                giant.SceneGlow = 0.45f * w * beat;
            }
        }

        // The playable gesture after confirming (final.md § 1): A kneels into the altar and the core whitens; B turns his
        // back on the altar and takes his first steps toward the door. Then the bars, the save and the vignettes.
        IEnumerator Gesture(EndingChoice choice)
        {
            deciding = true;
            var c = FinalConfig;
            var ac = finalAltarEntity.WorldBounds.center;
            float secs = Mathf.Max(0f, c.gestureSeconds);
            sceneLock = true; giant.InputLocked = true;
            if (choice == EndingChoice.Sacrifice)
            {
                giant.Rest(); giant.SceneCurl = c.kneelFrom; giant.ScenePose("sceneBow", 1.1f);
                Sfx("rest", ac, 0.7f);
                for (float t = 0f; t < secs; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, secs));
                    giant.SceneCurl = Mathf.Lerp(c.kneelFrom, c.kneelTo, k);
                    coreMat.SetColor("_Emission", Color.Lerp(CoreGlowColor, Hex("fffbe3"), k) * (1.2f + 1.6f * k));
                    giant.SceneGlow = 0.5f + 0.4f * k;
                    if (finalLook != null) finalLook.Lean = 2f + k;
                    finalDim = Mathf.MoveTowards(finalDim, 0f, Time.deltaTime / 0.4f);
                    yield return null;
                }
            }
            else
            {
                var walk = new FixedInput { move = finalLook != null && finalLook.DoorX < ac.x ? -0.5f : 0.5f };
                giant.ScriptInput = walk;
                for (float t = 0f; t < secs; t += Time.deltaTime)
                {
                    if (finalLook != null) finalLook.Lean = -2f;
                    finalDim = Mathf.MoveTowards(finalDim, 0f, Time.deltaTime / 0.4f);
                    yield return null;
                }
            }
            finalDim = 0f;
            Decide(choice);
        }

        // A constant stick for the gesture's walk.
        sealed class FixedInput : IGiantInputSource
        {
            public float move;
            public GiantInput Read(float time) => new() { move = move };
        }

        // The question in frame (final.md § 1: "una delante y otra detrás"): once the altar is awake the play camera eases
        // toward the middle of the door and the altar, never losing the golem.
        float FinalCameraX(float x, float giantX, float halfW)
        {
            if (finalAltar == null || finalLook == null || finalAltarEntity == null || finalLook.Wake <= 0f) return x;
            var g = room.Grid;
            float mid = (finalLook.DoorX + finalAltarEntity.WorldBounds.center.x) * 0.5f;
            mid = Mathf.Clamp(mid, halfW, Mathf.Max(halfW, g.W - halfW));
            mid = Mathf.Clamp(mid, giantX - halfW + 2.5f, giantX + halfW - 2.5f);
            return Mathf.Lerp(x, mid, Mathf.SmoothStep(0f, 1f, finalLook.Wake));
        }

        // Walking out of N3 is only a way out (until 2026-12-07 the door chose ending B): the gesture of B is mid-room.
        bool FinalExit() => deciding;

        // The choice is made: saved at once (before the first vignette), the bars slide in, then the vignettes.
        void Decide(EndingChoice choice)
        {
            deciding = true;
            EndingRules.Choose(state, choice);
            state.SetFlag(Nucleo.Gameplay.Camp.SetUpFlag);
            Save();
            exitCooldown = 99f;
            giant.InputLocked = true; sceneLock = true;
            Cinema = new Letterbox(new LetterboxDef { inSeconds = FinalConfig.barsSeconds });
            Cinema.In();
            StartCoroutine(DecideThenPlay(choice));
        }

        IEnumerator DecideThenPlay(EndingChoice choice)
        {
            for (float t = 0f; t < FinalConfig.barsSeconds; t += Time.deltaTime) yield return null;
            giant.ScriptInput = null;
            deciding = false;
            StartEnding(choice, EndingPhase.Scene);
        }

        // ------------------------------------------------------------------ the choice screen (PixelUi, ui-estilo.md)
        /// <summary>The choice over the dimmed room: the frame line small at the top, the two options big on slabs (VOLVER
        /// amber on the left, the door's side; SACRIFICIO lilac on the right, the altar's), each with its line under the
        /// title; the highlighted one lit, with the crystal cursor and its confirm fill; the controls in Dim below.</summary>
        void DrawFinalChoice()
        {
            if (finalMenu == null || finalDim <= 0.001f) return;
            float a = Mathf.SmoothStep(0f, 1f, finalDim);
            PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, FinalConfig.dim * a));
            if (!finalMenu.Open || deciding) return; // the gesture plays over the room clearing
            PixelUi.Begin();
            float W = PixelUi.Width, H = PixelUi.Height;
            float sw = 196f, sh = 96f, gap = 40f, top = Mathf.Round(H * 0.2f);
            PixelUi.TextCentered(Mathf.Round(W / 2f), top - 22f, Loc.T("final.choice.frame"), PixelUi.Bone);
            DrawChoiceOption(EndingChoice.Survive, new Rect(Mathf.Round(W / 2f - gap / 2f - sw), top, sw, sh));
            DrawChoiceOption(EndingChoice.Sacrifice, new Rect(Mathf.Round(W / 2f + gap / 2f), top, sw, sh));
            PixelUi.TextCentered(Mathf.Round(W / 2f), top + sh + 22f, Loc.T("final.choice.help", InteractKey, ControlKeys.BackLabel), PixelUi.Dim);
            PixelUi.End();
        }

        void DrawChoiceOption(EndingChoice c, Rect r)
        {
            bool on = finalMenu.Selected == c, b = c == EndingChoice.Survive;
            string title = Loc.T(b ? "final.choice.b.title" : "final.choice.a.title");
            string subKey = b ? "final.choice.b.sub" : "final.choice.a.sub";
            if (b && !Orin.Introduced(state)) subKey += StoryText.AnonSuffix; // a run that never heard his name
            // each option in its own light: VOLVER amber (the lantern), SACRIFICIO lilac (the core); the other one a step deeper
            Color hue = b ? PixelUi.Amber : PixelUi.Lilac, hueLight = b ? PixelUi.AmberLight : PixelUi.LilacLight;
            Color deep = b ? PixelUi.AmberDeep : PixelUi.LilacDeep;
            PixelUi.DrawFrame(r, on ? PixelUi.Frame.SlabLit : PixelUi.Frame.Slab, b ? 41 : 42);
            PixelUi.TextCentered(Mathf.Round(r.center.x), r.y + 14f, title, on ? hue : deep, 2);
            PixelUi.TextWrapped(new Rect(r.x + 14f, r.y + 46f, r.width - 28f, r.height - 50f), Loc.T(subKey), on ? PixelUi.Bone : PixelUi.Dim, 1, int.MaxValue, true);
            if (!on) return;
            PixelUi.Cursor(r.x - 3f, r.center.y);
            // the confirm fill: a carved groove under the slab that fills in the option's colour while interact is held
            // (a rim in the option's deep colour so the empty track reads on the dimmed room, ink inside, the light fills it)
            float fw = r.width - 28f, fy = r.yMax + 6f;
            PixelUi.Fill(new Rect(r.x + 13f, fy - 1f, fw + 2f, 7f), deep);
            PixelUi.Fill(new Rect(r.x + 14f, fy, fw, 5f), PixelUi.Ink);
            PixelUi.LiveBegin();
            if (finalFill > 0f) PixelUi.Fill(new Rect(r.x + 14f, fy, Mathf.Max(1f, Mathf.Round(fw * finalFill)), 5f), hueLight);
            PixelUi.LiveEnd();
        }
    }
}
