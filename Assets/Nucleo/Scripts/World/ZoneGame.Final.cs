using System.Collections;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The choice in N3 (design/narrativa/final.md, "Final con elección"): the altar wakes when the golem comes near
    /// (<see cref="FinalAltar"/>, <see cref="FinalAltarLook"/>); holding interact at it for the configured seconds is ending
    /// A, walking out through the door of N2 with it awake is ending B (the first time only). On deciding, the cinema bars
    /// slide in, the choice is saved and the vignettes start (StartEnding).
    /// </summary>
    public sealed partial class ZoneGame
    {
        // Ending B's vignettes (Assets/Nucleo/Data/final-b-escena.json).
        [SerializeField] TextAsset endingBData;
        FinalChoiceConfig finalCfg;
        FinalAltar finalAltar; AltarEntity finalAltarEntity; FinalAltarLook finalLook;
        int finalReachFrame = -10; bool deciding;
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

        /// <summary>True if <paramref name="a"/> is the final altar of the room being played.</summary>
        public bool IsFinalAltar(AltarEntity a) => a != null && a == finalAltarEntity;

        // A room was loaded: the final altar gets a new visit (awake once per visit, nothing saved).
        void FinalRoomEntered(bool storySet)
        {
            finalAltar = null; finalAltarEntity = null; finalLook = null; finalReachFrame = -10;
            if (giant != null && !storySet) giant.SceneGlow = 0f;
            if (room == null || !EndingRules.IsFinalAltar(room.Def.gives)) return;
            foreach (var e in room.Entities) if (e is AltarEntity a) { finalAltarEntity = a; break; }
            if (finalAltarEntity == null) return;
            finalLook = FinalAltarLook.Build(this, room, finalAltarEntity, FinalConfig);
            if (storySet) return; // a vignette wakes it by cue
            finalAltar = new FinalAltar(FinalConfig);
            Debug.Log($"[Final] altar of {room.Def.id} asleep t={ShotClock:F2}");
        }

        /// <summary>The golem overlaps the final altar this frame: interact is for it (not for Recogerse) and its prompt
        /// shows: "Mantén E para fundirte con el corazón" (roadmap 0ai: the rest prompt read as a tap that did nothing).</summary>
        public void FinalAltarReach(AltarEntity a)
        {
            interactNearFrame = Time.frameCount;
            finalReachFrame = Time.frameCount;
            if (finalAltar != null && !finalAltar.Holding) PromptHold(a.WorldBounds.center + Vector3.up * 2.6f, Loc.T("hud.verb.fundirse"));
        }

        // Every play frame in the final room: wake, beat with the core, the hold.
        void FinalTick()
        {
            if (finalAltar == null || finalAltarEntity == null || deciding || ending != null) return;
            var c = FinalConfig;
            var feet = giant.transform.position;
            var ac = finalAltarEntity.WorldBounds.center;
            float d = Vector2.Distance(new Vector2(feet.x, feet.y), new Vector2(ac.x, finalAltarEntity.WorldBounds.min.y));
            if (finalAltar.Near(d))
            {
                finalLook?.WakeUp();
                Sfx("altar_pickup", ac, 0.35f);
                Debug.Log($"[Final] altar awake d={d:F1} t={ShotClock:F2}");
            }
            // the hold: interact held at the altar (QA: -nucleoAltarHold <s> holds it from that capture time on)
            bool reach = Time.frameCount - finalReachFrame <= 1;
            bool qaHold = float.TryParse(ArgValue("-nucleoAltarHold", "-1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float qa) && qa >= 0f && ShotClock >= qa;
            // held: the interact key, or up in the classic layout (the prompt shows up there, InteractKey; roadmap 0ai: holding
            // up did nothing, only E counted)
            var li = giant.LastInput;
            bool upHeld = !DeviceGiantInput.UsingGamepad && ControlKeys.Layout == ControlLayout.Classic && li.vertical > 0.5f && Mathf.Abs(li.move) < 0.1f;
            bool held = qaHold || ((li.interactHeld || upHeld) && giant.ScriptInput == null);
            var m = giant.Motor;
            bool can = reach && m.Grounded && (m.Action == GiantAction.Free || giant.Resting) && talking == null && !paused && !showMap
                       && !vetaScreen.Open && !rootScreen.Open && !shopScreen.Open && !abilityPanel.Open;
            switch (finalAltar.Tick(held, can, Time.deltaTime))
            {
                case AltarHoldEvent.Started:
                    giant.transform.position = new Vector3(ac.x, feet.y, feet.z);
                    Physics.SyncTransforms();
                    giant.Rest(); giant.SceneCurl = c.kneelFrom;
                    Sfx("rest", ac, 0.7f);
                    Debug.Log($"[Final] hold started t={ShotClock:F2}");
                    break;
                case AltarHoldEvent.Cancelled:
                    giant.Wake(); giant.SceneCurl = -1f; giant.SceneGlow = 0f;
                    Debug.Log($"[Final] hold cancelled t={ShotClock:F2}");
                    break;
                case AltarHoldEvent.Completed:
                    giant.SceneCurl = c.kneelTo;
                    Debug.Log($"[Final] hold complete: ending A t={ShotClock:F2}");
                    Decide(EndingChoice.Sacrifice);
                    return;
            }
            if (finalAltar.Holding) giant.SceneCurl = Mathf.Lerp(c.kneelFrom, c.kneelTo, finalAltar.Progress);
            // the core beats with the altar once awake, and rises while the golem settles into it
            float w = finalLook != null ? finalLook.Wake : 0f, beat = finalLook != null ? finalLook.Beat : 0f, p = finalAltar.Progress;
            if (w > 0f || p > 0f)
            {
                coreMat.SetColor("_Emission", CoreGlowColor * (0.9f + 1.1f * w * beat + 1.6f * p));
                giant.SceneGlow = Mathf.Max(0.45f * w * beat, 0.8f * p);
            }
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

        // Ending B: crossing the door of the final room with the altar awake, the first time.
        bool FinalExit()
        {
            if (finalAltar == null || deciding || ending != null || !EndingRules.SurviveStarts(state, finalAltar.Awake)) return false;
            Debug.Log($"[Final] out through the door with the altar awake: ending B t={ShotClock:F2}");
            Decide(EndingChoice.Survive);
            return true;
        }

        // The choice is made: saved at once (before the first vignette), the bars slide in, then the vignettes.
        void Decide(EndingChoice choice)
        {
            if (deciding) return;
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
            deciding = false;
            StartEnding(choice, EndingPhase.Scene);
        }
    }
}
