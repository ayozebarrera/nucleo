using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.World
{
    /// <summary>
    /// Runs a zone (La Grieta first): loads rooms from the zone file, moves between them through the doors, keeps the
    /// <see cref="GameState"/> (keys, world changes, health, save point) on disk, and draws the HUD, the map and the
    /// pause menu. Implements the playable slice of design/progresion-y-mapa.md.
    /// Command line: <c>-nucleoNewGame</c> ignores the save; <c>-nucleoRoom G4</c> starts in a room (left door);
    /// <c>-nucleoKeys PURIFICAR,LIANAS</c> grants keys; <c>-nucleoAt x,y</c> starts with the feet there; <c>-nucleoShots</c>/<c>-nucleoOut</c> capture and quit.
    /// </summary>
    public sealed partial class ZoneGame : MonoBehaviour
    {
        [SerializeField] Shader toonShader, grassShader, compositeShader, lightShader;
        [SerializeField] TextAsset[] extraZones, biomeFiles;
        readonly Dictionary<string, (BiomeDef def, Dictionary<string, Material> mats)> biomes = new();
        readonly List<ZoneDef> zones = new();
        [SerializeField] TextAsset zoneFile, golemModel, motorConfig, friendDialogue, vetasData, guardianConfig, forestGuardianConfig, serpentConfig, foremanConfig, wardenConfig, shadowConfig, drownedConfig;
        GuardianConfig guardianTuning;
        ForestGuardianConfig forestGuardianTuning;
        SerpentConfig serpentTuning;
        /// <summary>The Crystal Serpent's numbers (serpiente.json): her size for the lake window too (L14).</summary>
        public SerpentConfig SerpentTuning => serpentTuning;
        ForemanConfig foremanTuning;
        WardenConfig wardenTuning;
        ShadowConfig shadowTuning;
        DrownedConfig drownedTuning;
        VetaCatalog vetaCatalog;
        VetaLoadout loadout;
        [SerializeField] TextAsset abilitiesData;
        /// <summary>Map colours of purified rooms and the colouring effect (Assets/Nucleo/Data/mapa-color.json).</summary>
        [SerializeField] TextAsset mapColorsData;
        /// <summary>Deep water and AGUA tuning (Assets/Nucleo/Data/agua.json).</summary>
        [SerializeField] TextAsset aguaData;
        AguaConfig agua;
        // The told prologue's vignettes (Assets/Nucleo/Data/prologo-escena.json; design/narrativa/prologo-escena.md).
        [SerializeField] TextAsset storyData;
        PrologueStory story;
        // The playable edge of P3 after the vignettes (PrologueEdge.cs), and the script it came from.
        PrologueEdge edge; StoryScript storyScript;
        // The friend rides on the golem's shoulder into G1 (the first arrival): his entity gets down at once.
        bool arrivalRide;
        /// <summary>The cinema bars and the HUD's fade after them (the prologue's vignettes and its edge).</summary>
        public Letterbox Cinema { get; private set; } = new(null);
        // The ending (design/narrativa/final.md): ending A's vignettes (final-escena.json; B's are in ZoneGame.Final.cs)
        // and the credits roll (creditos.json).
        [SerializeField] TextAsset endingData, creditsData;
        EndingFlow ending; CreditsScreen credits; SkipHold creditsSkip; float creditsT; bool creditsShot;
        // Small enemies (design/mapa/plan-v2.md, "Enemigos"): tuning and the baked CC0 creatures (Assets/Art/Models/Creatures).
        [SerializeField] TextAsset recogerseData;
        /// <summary>pisoton.json (design/sistemas/pisoton.md § 7).</summary>
        [SerializeField] TextAsset pisotonData;
        /// <summary>piedras-corazon.json (design/sistemas/piedras-de-corazon.md § 7).</summary>
        [SerializeField] TextAsset heartStonesData;
        HeartStoneConfig heartCfg = new();
        /// <summary>ambar.json (design/sistemas/economia-y-mejoras.md § 2 and § 11.1).</summary>
        [SerializeField] TextAsset ambarData;
        AmberConfig amberCfg = new();
        /// <summary>tienda.json: the friend's shop and the guardians' cores (economia-y-mejoras.md § 3 and § 11.3).</summary>
        [SerializeField] TextAsset shopData;
        ShopConfig shopCfg = new();
        Shop shop;
        readonly ShopScreen shopScreen = new();
        // Coraza de basalto: this gathering (Recogerse) already let one hit through without breaking.
        bool gatherHitSpent;
        // QA: -nucleoShop <s> opens the shop at s; -nucleoShopSel <n> chooses row n; -nucleoShopBuy <s>[,<s>...] buys the chosen row at each s.
        float shopOpenAt = -1f, shopAutoCloseAt = -1f; int shopSelArg = -1; readonly List<float> shopBuyAt = new();
        /// <summary>The shop rules (tienda.json).</summary>
        public Shop Shop => shop;
        /// <summary>Levels of the core items in effect.</summary>
        int KnuckleLevel => state != null ? state.knuckleLevel : 0;
        int CarapaceLevel => state != null ? state.carapaceLevel : 0;
        readonly AmberDrops amberDrops = new();
        AmberChunk amberChunk;
        Material amberMat, amberChunkStone, amberChunkStoneDark;
        // The HUD count: catches up with state.amber as the drops land.
        int amberShown; float amberFlashT;
        // Grounded spots of this room (time, feet), sampled while standing: the chunk stays at one of them on death, never
        // in mid-air over a pit or on the thorns that killed.
        readonly List<(float t, Vector3 p)> groundTrail = new();
        float groundSampleT;
        bool dying;
        // QA: -nucleoAmberDrop <s>[,n], -nucleoDieAt <s>, -nucleoAmberChunk <dx>[,n] (captures).
        float amberDropAt = -1f, dieAt = -1f; int amberDropAmount = 6; string amberChunkArg;
        static readonly Color[] AmberMotes = { new Color(0.949f, 0.824f, 0.478f), new Color(0.961f, 0.706f, 0.361f), new Color(1f, 0.984f, 0.89f) };
        /// <summary>The amber values (ambar.json); the friend's shop reads its prices beside them.</summary>
        public AmberConfig AmberConfig => amberCfg;
        /// <summary>Amber carried (the shop spends it through <see cref="Amber.Spend"/> on this state).</summary>
        public int AmberCarried => state != null ? state.amber : 0;
        // The friend's camp that grows (design/narrativa/campamento-y-peticiones.md): data, pacing, what the golem carries.
        [SerializeField] TextAsset campData;
        readonly CampDirector camp = new();
        /// <summary>The friend's camp: its data and what it shows now.</summary>
        public CampDirector Camp => camp;
        /// <summary>Id of the dialogue entry being said ("" for a scripted line, null when nobody talks).</summary>
        public string TalkingId => talking?.id;
        /// <summary>True if the friend would say something never said before (he waves).</summary>
        public bool FriendHasNews => dialogue != null && dialogue.HasNews(state, camp.Paced);
        /// <summary>The slow beat of the golem's core, 0..1 (the clock its chest pulses on when full).</summary>
        public float CoreBeat => Pulses.Heart(Time.timeSinceLevelLoad, new Vector2(Mathf.Max(0.1f, recCfg.coreFullPulse), 0f), Pulses.Def("core"));
        /// <summary>The core flares for an instant (the friend's hand on the chest).</summary>
        public void ChestPulse() => chestPulse = 1f;
        /// <summary>The golem took a small pickup (PickupEntity): it rides on the shoulder; no text, no panel.</summary>
        public void PickedUp(string key, Vector3 at)
        {
            Debug.Log($"[Zone] pickup {key} t={Time.time - t0:F2}");
            camp.RefreshCarried(state, kit, giantVisual != null ? giantVisual.transform : null);
            interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
            Save();
        }
        readonly HeartStoneToast heartToast = new();
        readonly HudLife hudLife = new();
        readonly BossBar bossBar = new();
        // QA (captures): -nucleoHudHit / -nucleoHudHeal <s>, -nucleoBossBar <health>[,<ghost>[,<flash 0|1>]].
        float hudHitAt = -1f, hudHealAt = -1f; float[] bossBarArg; BossBarConfig bossBarCfg;
        float heartStonePickupAt = -1f; // -nucleoHeartStonePickup <s>: a forced pickup for captures
        float bossIntroAtArg; // -nucleoBossIntroAt <s>: the boss stays asleep until that capture time (ZoneGame.Jefes.cs)
        float bossWakeArg; // -nucleoBossWake <m>: the boss notices the hero from this far (captures of the barriers by a door)
        [SerializeField] TextAsset audioMixData, enemiesData, larvaModel, polillaModel, broteModel, escarabajoModel, cangrejoModel, medusaModel, anguilaModel, dracoModel, murcielagoModel, escoriaModel, centinelaModel, capatazModel, centinelaJefeModel, ahogadoModel, tentaculoModel;
        EnemyCatalog enemyCatalog = new();

        /// <summary>Tuning of the small enemies (Assets/Nucleo/Data/enemigos.json).</summary>
        public EnemyCatalog Enemies => enemyCatalog;

        /// <summary>The baked creature called <paramref name="name"/> ("larva", "polilla", "brote").</summary>
        public TextAsset CreatureModel(string name) => name switch { "larva" => larvaModel, "polilla" => polillaModel, "brote" => broteModel, "escarabajo" => escarabajoModel, "cangrejo" => cangrejoModel, "medusa" => medusaModel, "anguila" => anguilaModel, "draco" => dracoModel, "murcielago" => murcielagoModel, "escoria" => escoriaModel, "centinela" => centinelaModel, "capataz" => capatazModel, "centinela_jefe" => centinelaJefeModel, "ahogado" => ahogadoModel, "tentaculo" => tentaculoModel, _ => FaunaModel(name) };

        // Ambient fauna of each zone (Assets/Art/Models/Fauna/*.bytes, wired by NucleoBuild; design/arte/capas-de-vida.md).
        [SerializeField] TextAsset[] faunaModels;
        TextAsset FaunaModel(string name) { if (faunaModels != null) foreach (var t in faunaModels) if (t != null && t.name == name) return t; return null; }

        /// <summary>A new toon material with the four ramp colours (hex), for entities that need their own copy (flashes).</summary>
        public Material NewToon(string shadow, string mid, string light, string high) => Toon(shadow, mid, light, high);
        AbilityCatalog abilityCatalog = new();
        readonly AbilityPanel abilityPanel = new();
        readonly List<AbilityRelic> relics = new();
        Material relicHalo;
        // Seconds the world spent frozen under the ability panel (the capture timeline keeps running through it).
        float modalClock; int panelUnlockFrame = -1;
        // The in-world screens (shop, altar, roots) free the golem a frame after they close, so the button that closed
        // them (pad A/B, Space) never also jumps or charges: ZoneGame reads the screens before the golem reads its input.
        int screenUnlockFrame = -1;

        /// <summary>Keeps the golem locked this frame and frees it on the next one (unless something else still holds
        /// it then): the press that closed a screen is spent on the screen.</summary>
        void FreeGolemNextFrame() { giant.InputLocked = true; screenUnlockFrame = frames + 1; }

        /// <summary>The abilities earned as relics (Assets/Nucleo/Data/abilities.json).</summary>
        public AbilityCatalog Abilities => abilityCatalog;
        readonly VetaScreen vetaScreen = new();
        GiantMotorConfig baseConfig;
        float restStartedAt;
        [SerializeField] TextAsset[] models;
        [SerializeField] Shader spriteShader;
        [SerializeField] AudioClip[] audioClips;
        static void Sfx(string name, Vector3 at, float volume = 1f) => Nucleo.Audio.NucleoAudio.Current?.Play(name, at, volume);
        float stepDist; bool charging;
        [SerializeField] Texture2D leafMask, bushMask, grassMask, flowerMask;
        [SerializeField] Texture2D[] fxSheets;
        [SerializeField] TextAsset[] fxMeta;

        /// <summary>Pixel effects (pixelfx sheets).</summary>
        public Fx Fx { get; private set; }

        /// <summary>The running zone (for entities that need to talk back).</summary>
        public static ZoneGame Current { get; private set; }

        const float PlaneDistance = 30f, GiantHeight = 2.4f;
        /// <summary>Metres behind the play plane from which pixels snap to the biome's background palette.</summary>
        const float BackPaletteFrom = 2.6f;
        /// <summary>Linear luminance above which a pixel of the giant's heart is its own light (spared the zone grading).</summary>
        const float HeroGlowLum = 0.12f;
        /// <summary>Metres of world the camera shows vertically (15). <c>-nucleoViewHeight 5</c> zooms in, for close
        /// captures of animation (captures only; the game always uses 15).</summary>
        static float ViewHeight
        {
            get
            {
                if (viewHeight > 0f) return viewHeight;
                viewHeight = 15f;
                var a = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(a, "-nucleoViewHeight");
                if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && v > 1f) viewHeight = v;
                return viewHeight;
            }
        }
        static float viewHeight;
        // What the altar says when it gives a key (loc "say.key.<KEY>"; FRAGMENTO is the esquirla de memoria,
        // economia-y-mejoras.md § 11.2: the key keeps its old name for saves and rooms). Unknown keys say the key,
        // except world flags such as "MURO:S1" (a wall opened from behind), which say nothing (null).
        static string KeyName(string k)
        {
            string s = Loc.Or("say.key." + k, null);
            return s ?? (k != null && k.Contains(":") ? null : k);
        }

        ZoneDef zone;
        GameState state;
        Light sun;
        // The door the current room was entered by (null: its start cell or a save point); a caught giant restarts there.
        string enteredBy;
        RoomKit kit;
        RoomView room;
        LanzarConfig lanzar; StoneThrower thrower; Vector2? throwQueued;

        GiantController giant;
        StoneGiant giantVisual;
        DialogueDef dialogue;
        DialogueEntry talking; int talkLine; float talkInputBlock;
        // Typewriter: characters shown of the current line. The speaker's voice says ONE short phrase when each line
        // starts (Hollow Knight style), then stays silent while the text types (DialogueVoice, NucleoAudio.Utter).
        float talkChars;
        const float TalkCharsPerSecond = 38f;
        /// <summary>Letters per second of the typewriter in the dialogue box (shared with the told prologue).</summary>
        public const float TalkCps = TalkCharsPerSecond;
        IZoneBoss guardian;
        PixelCameraRig rig;
        CorruptionField field;
        GiantMotorConfig config;
        DeviceGiantInput device;
        Vector3 camPos, camVel;
        float shake, shakeT, exitCooldown, fade, roomTitleT;
        /// <summary>Global scale and cap of the camera shake (Resources/camara-sacudida.json).</summary>
        CameraShakeConfig shakeCfg = new();
        DashTrail dashTrail;
        string message; float messageT;
        bool finished;
        // The pause menu and the map stop the world alike (ModalPause; the map from -nucleoMap is a QA still).
        readonly ModalPause modal = new();
        bool showMap => modal.MapOpen;
        bool paused { get => modal.Paused; set => modal.Paused = value; }
        readonly MapScreen mapScreen = new();
        readonly TitleScreen title = new();
        readonly PauseMenu pauseMenu = new();
        readonly OptionsScreen options = new();
        readonly AchievementsScreen achievementsScreen = new();
        // The giant ignores input while paused; the lock is lifted a frame after closing so the confirm key never leaks.
        bool lockBeforePause; int pauseUnlockFrame = -1;

        // Starts the game of a save slot (empty slot: a new game).
        void StartSlot(int slot)
        {
            savePath = TitleScreen.SlotPath(slot);
            // An empty slot is a new game: it starts with the prologue (old saves keep their own save room).
            bool fresh = !File.Exists(savePath);
            state = fresh ? new GameState { saveRoom = "P1" } : GameState.FromJson(File.ReadAllText(savePath));
            if (fresh) state.SetFlag(Achievements.TrackedFlag); // logros.md: its death count is whole ("sin morir")
            AchievementsPrime(); // logros.md: what the save already holds is no news
            Nucleo.Gameplay.Camp.Migrate(state); // a save of before 2026-12-04: "amigo:abajo" is the camp set up
            LivingLoaded(); // a save of before mundo-vivo: its clean rooms load grown
            EndingRules.Migrate(state); // a save of the one ending (before 2026-12-04): FINAL is ending A seen
            mapScreen.Remember(state);
            HeartStones.Reconcile(state, heartCfg); // a save from other data: the hearts its stones owe
            Shop.Ensure(state); GuardianCores.Reconcile(state); // a save from before the shop: lists, and the cores its bosses owe
            amberDrops.Clear(); amberShown = state.amber;
            loadout = new VetaLoadout(state, vetaCatalog);
            loadout.Sanitize();
            config = loadout.ApplyTo(baseConfig);
            giant.Reconfigure(config);
            giant.Motor.Abilities = state.Abilities;
            state.health = Mathf.Clamp(state.health, 1, loadout.MaxHealth);
            finished = false;
            TitleLook(false);
            giant.Wake();
            if (fresh || IsVillageRoom(state.saveRoom))
            {
                // a new game (or an old save left in the village): the told prologue, then G1; nothing saved meanwhile
                title.Open = false;
                giant.InputLocked = false;
                StartStory(false);
                Debug.Log($"[Zone] slot {slot + 1} -> prologue");
                return;
            }
            if (fresh && FindRoom(state.saveRoom, false) != null)
            {
                LoadRoom(state.saveRoom, null, null); // the room's start cell 'P'
                state.saveX = giant.transform.position.x; state.saveY = giant.transform.position.y;
            }
            else LoadRoom(state.saveRoom, null, new Vector2(state.saveX, state.saveY));
            giant.InputLocked = false;
            title.Open = false;
            Save();
            Debug.Log($"[Zone] slot {slot + 1} -> {state.saveRoom}");
        }
        Material stoneMat, stoneDarkMat, coreMat;
        string savePath;
        readonly List<(float t, string name)> shots = new();
        string outDir; float t0 = -1f; int frames;

        static Color Hex(string h) => NucleoPalette.Hex(h);
        // The command line never changes while the game runs: read once. Environment.GetCommandLineArgs() copies the whole
        // array (and its strings) on every call, and Arg/ArgValue are asked many times per frame (~18 KB/frame of garbage
        // on a QA command line, measured by tools/qa/rendimiento.sh --perfil).
        static string[] cmdArgs;
        static string[] CmdArgs => cmdArgs ??= Environment.GetCommandLineArgs();
        static bool Arg(string a) => Array.IndexOf(CmdArgs, a) >= 0;
        /// <summary>A command-line value for unattended checks (captures), or <paramref name="fallback"/>.</summary>
        public static string QaArg(string a, string fallback) => ArgValue(a, fallback);
        static string ArgValue(string a, string fallback)
        {
            string[] v = CmdArgs;
            int i = Array.IndexOf(v, a);
            return i >= 0 && i + 1 < v.Length ? v[i + 1] : fallback;
        }

        /// <summary>A living mushroom under the giant's feet launches it (only when grounded and not rising).</summary>
        public bool TryBounce()
        {
            var m = giant.Motor;
            if (m.Velocity.y > 0.5f || giant.Resting || m.Action == GiantAction.Climbing) return false;
            if (!m.Grounded && m.Velocity.y > -0.5f) return false;
            m.Bounce();
            giant.PlayMove(GiantController.AnimConfig.powers.bounce); // arms flung up, legs straight off the cap, then a tuck
            return true;
        }

        /// <summary>Seconds before a mushroom can launch again.</summary>
        public float BounceCooldown => giant.Motor.BounceCooldown;

        /// <summary>
        /// True once on the frame the player pressed interact (E / pad north) while grounded and free: talk, rest, read.
        /// A true result consumes the press, so one press never triggers two things (or the same thing twice).
        /// </summary>
        public bool InteractPressed()
        {
            interactNearFrame = Time.frameCount; // something interactable is in reach: E is for it, not for Recogerse
            if (Time.frameCount - interactEdgeFrame > 1 || !InteractReady) return false;
            if (!giant.Motor.Grounded || giant.Motor.Action != GiantAction.Free || talking != null || giant.Resting) return false;
            interactEdgeFrame = -10;
            return true;
        }
        // The press is recorded a frame late at most (script order), hence the one-frame window above.
        int interactEdgeFrame = -10;
        float interactReadyAt;
        /// <summary>Seconds after closing a dialogue or the altar screen before interact works (and its prompt shows) again.</summary>
        const float InteractCooldown = 0.4f;
        bool InteractReady => Time.time >= interactReadyAt;

        /// <summary>World position of the giant's feet.</summary>
        public Vector3 PlayerPosition => giant.transform.position;
        /// <summary>World bounds of the giant's body.</summary>
        public Bounds PlayerBounds => giant.BodyBounds;
        /// <summary>True while the hero stands on the floor.</summary>
        public bool PlayerGrounded => giant != null && giant.Motor.Grounded;
        /// <summary>Multiplies the hero's run speed (El Ahogado's puddles; 1 = normal).</summary>
        public void SetPlayerSpeedScale(float k) { if (giant != null) giant.Motor.SpeedScale = k; }

        /// <summary>The giant's velocity (m/s).</summary>
        public Vector2 PlayerVelocity => giant.Motor.Velocity;
        /// <summary>The giant landed on an enemy (the beetle): it hops off at <paramref name="speed"/> m/s.</summary>
        public void StompBounce(float speed) => giant.Motor.Hop(speed);
        /// <summary>The giant came down on a boss's head (R9, jefes-mecanicas.md): a Pisotón bounces as off an enemy (pisoton.md
        /// § 3.6), a plain fall hops up at <paramref name="hopSpeed"/>; <paramref name="pushX"/> (m/s, 0 = none) throws it
        /// sideways (shrugged off). Hitstop <paramref name="hitstop"/> s.</summary>
        public void BossHeadBounce(float hopSpeed, float pushX, float hitstop)
        {
            if (giant == null) return;
            var m = giant.Motor;
            if (m.Stomping) { m.StompBounce(giant.LastInput.jumpHeld); Sfx(stompCfg.sounds.bounce, giant.transform.position, stompCfg.sounds.bounceVolume); }
            else m.Hop(hopSpeed);
            if (Mathf.Abs(pushX) > 0.01f) m.Velocity.x = pushX;
            if (hitstop > 0f) m.RegisterHit(hitstop);
        }
        /// <summary>True while a Pisotón is being resolved on a boss: <see cref="BossBlowDamage"/> gives the stomp's damage
        /// and <see cref="NotePunchLanded"/> leaves the punch chain alone (pisoton.md § 3.5: it neither counts for nor
        /// breaks Eco del puño).</summary>
        public bool StompHitResolving { get; private set; }

        /// <summary>Damage of the blow being resolved on a boss whose punch does <paramref name="punchDamage"/>: a punch
        /// (Nudillos, Nudo/Vidrio, Eco del puño's finisher) or, while <see cref="StompHitResolving"/>, the Pisotón
        /// (pisoton.md § 3.5: punchDamage × punchDamageMult × stompDamageMult; Nudillos too, as on small enemies).
        /// Nudillos on a boss multiply (<see cref="GolemUpgrades.BossDamage"/>, roadmap 0j).</summary>
        public float BossBlowDamage(float punchDamage)
        {
            float b = KnuckleBossPunch(punchDamage);
            if (StompHitResolving) return StompRules.BossDamage(stompCfg, b, PunchDamageMult, loadout?.Modifiers().stompDamageMult ?? 1f);
            return b * PunchDamageMult * PunchFinisherMult;
        }

        // The stomp's foot came down on the boss (roadmap 0d): the boss resolves it with its own rules; a hit has the
        // stomp-on-an-enemy response (hitstop, shake, spark, bounce), a deflect bounces with no hitstop (a miss).
        bool StompOnBoss(Bounds foot)
        {
            if (guardian is not IStompableBoss sb || guardian.Defeated || !guardian.Engaged) return false;
            bool touches = false;
            foreach (var h in Physics.OverlapBox(foot.center, new Vector3(foot.extents.x, foot.extents.y, 1.5f), Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Collide))
                if (h.GetComponentInParent<IZoneBoss>() is IZoneBoss b && ReferenceEquals(b, guardian)) { touches = true; break; }
            if (!touches) return false;
            BossBlow r;
            StompHitResolving = true;
            try { r = sb.OnStomped(foot, giant.Motor.Facing); }
            finally { StompHitResolving = false; }
            if (r == BossBlow.None) return false;
            var at = giant.transform.position;
            var snd = stompCfg.sounds;
            if (r == BossBlow.Hit)
            {
                giant.Motor.RegisterHit(stompCfg.stompHitstop);
                Shake(stompCfg.shakeEnemy);
                Sfx("punch_hit", at);
                Fx.Play("hit-spark", at, 1f, false, -1.25f);
            }
            Sfx(snd.bounce, at, snd.bounceVolume);
            giant.Motor.StompBounce(giant.LastInput.jumpHeld);
            Debug.Log($"[Zone] stomp on boss {r} x={at.x:F1} y={at.y:F2} boss={guardian.Health:F1}");
            return true;
        }

        /// <summary>A blow (punch or stomp) glanced off a boss's armour (roadmap 0m: it must feel like a MISS, not a hit): no
        /// impact hitstop, a cold white spark, a metallic clang, and a punch throws the golem back a step. The boss flashes
        /// its own plates. The punch then counts as no hit (no hitstop, no impact sound, no shake).</summary>
        public void BlowDeflected(Vector3 at, int facing, bool stomp = false)
        {
            deflectFrame = Time.frameCount;
            Fx.PlayIn("rebote", "hit-spark", new Vector3(at.x, at.y, -1.3f), 1.2f, facing < 0, -1.3f);
            Sfx("armor_clang", at, 0.85f);
            Shake(0.03f);
            if (!stomp && giant != null) { giant.Motor.Velocity.x = -facing * DeflectRecoil; if (giant.Motor.Grounded) giant.Motor.Hop(DeflectHop); }
            Debug.Log($"[Zone] blow deflected x={at.x:F1} y={at.y:F1}{(stomp ? " (stomp)" : "")}");
        }
        int deflectFrame = -10;
        const float DeflectRecoil = 7f, DeflectHop = 2.2f;

        /// <summary>True during the Pisotón's hang and plumb drop (the passive beetle bounce steps aside).</summary>
        public bool Stomping => giant != null && giant.Motor.Stomping;
        /// <summary>pisoton.json (design/sistemas/pisoton.md § 7).</summary>
        public StompConfig StompCfg => stompCfg;
        StompConfig stompCfg = new();
        readonly List<StompSurface> stompTouched = new();

        // The Pisotón's contact table (pisoton.md § 3.4): what the foot touches decides; the first row wins.
        void OnStompFoot(Bounds foot)
        {
            if (room == null) return;
            if (StompOnBoss(foot)) return;
            stompTouched.Clear();
            Nucleo.World.Enemies.Enemy hitEnemy = null; DryRootEntity dry = null; RoomEntity breakable = null;
            var mods = loadout?.Modifiers() ?? VetaModifiers.None;
            foreach (var e in room.Entities)
            {
                if (e == null || !e.isActiveAndEnabled) continue;
                var s = StompSurface.None;
                if (e is Nucleo.World.Enemies.Enemy en) { if (hitEnemy == null && en.TryStomp(foot, GolemUpgrades.StompEnemyHits(stompCfg.stompHits, mods.stompDamageMult, KnuckleLevel, shopCfg.knuckles))) { hitEnemy = en; s = StompSurface.Enemy; KnuckleCoreGain(); } }
                else if (!e.WorldBounds.Intersects(foot)) continue;
                else if (e is DryRootEntity d) { dry = d; s = StompSurface.DryRoot; }
                else if (e is CrustEntity || e is ThornEntity || e is WaterEntity || e is PlugEntity) s = StompSurface.CorruptRoot;
                else if (e is MushroomEntity) s = state.Has("SETAS") ? StompSurface.LiveMushroom : StompSurface.None;
                else if (e is BreakEntity && e.name.StartsWith("k")) { breakable = e; s = StompSurface.Breakable; }
                if (s != StompSurface.None) stompTouched.Add(s);
            }
            var won = StompRules.Resolve(stompTouched);
            var at = giant.transform.position;
            var snd = stompCfg.sounds;
            switch (StompRules.Outcome(won))
            {
                case StompOutcome.Bounce:
                    if (won == StompSurface.Enemy) { CountAchievement("aplastar"); hitEnemy.StompSquash(StompRules.SquashScale(stompCfg.enemySquash, stompCfg.enemySquashWiden), stompCfg.enemySquashTime, stompCfg.enemySquashFlash); giant.Motor.RegisterHit(stompCfg.stompHitstop); Shake(stompCfg.shakeEnemy); Sfx("punch_hit", at); Fx.Play("hit-spark", at, 1f, false, -1.25f); }
                    else { Shake(stompCfg.shakeRoot); Fx.Play("dust-poof", at, 0.6f); }
                    Sfx(snd.bounce, at, snd.bounceVolume);
                    giant.Motor.StompBounce(giant.LastInput.jumpHeld);
                    Debug.Log($"[Zone] stomp bounce {won} x={at.x:F1} y={at.y:F2} hp={state.health}");
                    break;
                case StompOutcome.BreakThrough:
                    if (dry != null) dry.Break(); else if (breakable != null) breakable.gameObject.SetActive(false);
                    CountAchievement("romper");
                    Physics.SyncTransforms();
                    Shake(stompCfg.shakeBreak); Sfx(snd.@break, at, snd.breakVolume);
                    Fx.Play("heavy-landing", at); Fx.Play("dust-poof", at + Vector3.down * 0.6f, 1.2f);
                    Save();
                    Debug.Log($"[Zone] stomp broke dry root x={at.x:F1} y={at.y:F1}");
                    break;
                case StompOutcome.Launch:
                case StompOutcome.EndInWater:
                    giant.Motor.StompEnd();
                    break;
            }
        }

        // A stomp that reached the ground (row 6): dust, shake, and the Peso de piedra wave after a long enough drop.
        void OnStompLanded()
        {
            var at = giant.transform.position;
            Shake(stompCfg.shakeGround); Sfx(stompCfg.sounds.land, at, stompCfg.sounds.landVolume);
            Fx.Play("heavy-landing", at, stompCfg.dustRadius / 2f);
            room?.Life?.Stomp(at);
            float shock = loadout?.Modifiers().landingShockRadius ?? 0f;
            if (StompRules.ReleasesShock(StompOutcome.Land, giant.Motor.LastStompDrop, config.stompShockMinDrop, shock))
            {
                Shake(0.3f);
                foreach (var e in room.Entities) if (e.gameObject.activeInHierarchy) e.OnPurify(this, at, shock, 0.2f);
            }
        }
        /// <summary>Purification wave speed (s).</summary>
        public float WaveTau => config.waveTau;

        Material Toon(string shadow, string mid, string light, string high, float moss = 0f)
        {
            var m = new Material(toonShader);
            m.SetColor("_ColShadow", Hex(shadow)); m.SetColor("_ColMid", Hex(mid)); m.SetColor("_ColLight", Hex(light)); m.SetColor("_ColHigh", Hex(high));
            m.SetFloat("_MossAmount", moss);
            m.SetColor("_MossShadow", Hex("1d4a2c")); m.SetColor("_MossMid", Hex("2b6b35")); m.SetColor("_MossLight", Hex("3e8c3a"));
            return m;
        }

        void Awake()
        {
            // Unattended runs (pilots, captures) use a fixed seed so the bosses' random choices repeat: the route check must
            // give the same verdict every time for the same build.
            if (Arg("-nucleoPilot") || Arg("-nucleoShots") || Arg("-nucleoTour") || Recording) UnityEngine.Random.InitState(20261202);
            Current = this;
            // All the GUI is drawn by hand (PixelUi), never with GUILayout: without the Layout event OnGUI runs once per
            // frame (Repaint) plus real input events, instead of drawing the whole HUD/menus twice for nothing.
            useGUILayout = false;
            ParseShots();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            // Fixed 1/60 s steps for captures and the route run: the same frames every run, whatever the machine's load.
            // ...except in the performance mode (-nucleoPerf, tools/qa/rendimiento.sh), which measures real frame times.
            if (!Arg("-nucleoPerf") && (Arg("-nucleoShots") || Arg("-nucleoTour") || Recording || ArgValue("-nucleoPilot", "") is "recorrido" or "prologo" or "combate" or "mundo")) Time.captureDeltaTime = 1f / 60f;
            PerfProbe.Install(gameObject, PerfSection);
            ParsePerfModals();

            zone = JsonUtility.FromJson<ZoneDef>(zoneFile.text);
            zones.Add(zone);
            if (extraZones != null) foreach (var z in extraZones) if (z != null) zones.Add(JsonUtility.FromJson<ZoneDef>(z.text));
            config = JsonUtility.FromJson<GiantMotorConfig>(motorConfig.text);
            baseConfig = config;
            vetaCatalog = vetasData != null ? VetaCatalog.FromJson(vetasData.text) : new VetaCatalog();
            abilityCatalog = AbilityCatalog.FromJson(abilitiesData != null ? abilitiesData.text : null);
            enemyCatalog = EnemyCatalog.FromJson(enemiesData != null ? enemiesData.text : null);
            recCfg = RecogerseConfig.FromJson(recogerseData != null ? recogerseData.text : null);
            stompCfg = StompConfig.FromJson(pisotonData != null ? pisotonData.text : null);
            heartCfg = HeartStoneConfig.FromJson(heartStonesData != null ? heartStonesData.text : null);
            amberCfg = AmberConfig.FromJson(ambarData != null ? ambarData.text : null);
            foreach (var err in amberCfg.Validate()) Debug.LogWarning("[Zone] ambar.json: " + err);
            shopCfg = ShopConfig.FromJson(shopData != null ? shopData.text : null);
            shop = new Shop(shopCfg, vetaCatalog, heartCfg);
            foreach (var err in shopCfg.Validate(vetaCatalog)) Debug.LogWarning("[Zone] tienda.json: " + err);
            shopScreen.Bought = OnShopBought;
            core = new CoreEnergy(recCfg);
            // -nucleoCore <0..1>: start with this much light in the core (captures)
            if (float.TryParse(ArgValue("-nucleoCore", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float coreArg)) core.Set(coreArg);
            // Unattended runs (pilots, captures) cannot press a button: the panel closes by itself.
            if (Arg("-nucleoPilot") || Arg("-nucleoShots") || Recording)
                abilityPanel.AutoClose = float.Parse(ArgValue("-nucleoPanelSeconds", "3"), CultureInfo.InvariantCulture);
            guardianTuning = GuardianConfig.FromJson(guardianConfig != null ? guardianConfig.text : null);
            forestGuardianTuning = ForestGuardianConfig.FromJson(forestGuardianConfig != null ? forestGuardianConfig.text : null);
            serpentTuning = SerpentConfig.FromJson(serpentConfig != null ? serpentConfig.text : null);
            foremanTuning = ForemanConfig.FromJson(foremanConfig != null ? foremanConfig.text : null);
            wardenTuning = WardenConfig.FromJson(wardenConfig != null ? wardenConfig.text : null);
            shadowTuning = ShadowConfig.FromJson(shadowConfig != null ? shadowConfig.text : null);
            drownedTuning = DrownedConfig.FromJson(drownedConfig != null ? drownedConfig.text : null);
            Loc.MigrateSaveFolder();
            TitleScreen.MigrateLegacy();
            savePath = TitleScreen.SlotPath(0);
            bool unattended = Arg("-nucleoNewGame") || Arg("-nucleoRoom") || Arg("-nucleoShots") || Arg("-nucleoPilot") || Arg("-nucleoTour") || Recording;
            title.Open = !unattended || Arg("-nucleoTitle");
            state = !title.Open && !Arg("-nucleoNewGame") && File.Exists(savePath) ? GameState.FromJson(File.ReadAllText(savePath)) : new GameState();
            Nucleo.Gameplay.Camp.Migrate(state);
            EndingRules.Migrate(state);
            mapScreen.RootConnected = RootConnected;
            mapScreen.Colors = MapColorsDef.FromJson(mapColorsData != null ? mapColorsData.text : null);
            mapScreen.Inventory.KnuckleMax = shopCfg.knuckles.maxLevel; mapScreen.Inventory.CarapaceMax = shopCfg.carapace.maxLevel; mapScreen.Inventory.Hearts = heartCfg;
            mapScreen.Remember(state); // what the save already shows; anything forced below colours in on the map
            foreach (var k in ArgValue("-nucleoKeys", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) state.Give(k.Trim());
            // -nucleoPurified G1,G3: every corruption of those rooms cleared (map captures before | after).
            foreach (var id in ArgValue("-nucleoPurified", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                foreach (var z in zones) { var rd = z.Find(id.Trim()); if (rd != null) foreach (var f in MapRooms.CureFlags(rd)) state.SetFlag(f); }
            foreach (var f in ArgValue("-nucleoFlags", "").Split(";", StringSplitOptions.RemoveEmptyEntries)) state.SetFlag(f.Trim()); // ids contain commas
            if (state.Has("FUERZA")) state.Give("ESQUIVE"); // roadmap 0ab: a key set with FUERZA also dashes (ESQUIVE)
            foreach (var v in ArgValue("-nucleoVisited", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) state.Visit(v.Trim());
            LivingLoaded();
            LivingArgs(System.Linq.Enumerable.Select(ArgValue("-nucleoPurified", "").Split(',', StringSplitOptions.RemoveEmptyEntries), x => x.Trim()));
            TrailArgs(); // mundo-vivo.md B: -nucleoRastro, -nucleoRastros
            AchievementsInit(); // design/sistemas/logros.md: QA arguments of the profile and the notice
            // -nucleoMap <page>: a still of the map for captures; the world keeps running under it as it always did.
            if (int.TryParse(ArgValue("-nucleoMap", ""), out int page)) { modal.OpenMap(still: true); mapScreen.Page = page; }
            // -nucleoInvSel <id|kind>: the inventory tile chosen (PURIFICAR, talon_de_roca, Shards, Amber...); -nucleoShards <n>:
            // n esquirlas de memoria; -nucleoInv half|full: a save half way / with everything, for captures of the page.
            if (Arg("-nucleoInvSel")) mapScreen.Inventory.Select(ArgValue("-nucleoInvSel", ""));
            if (int.TryParse(ArgValue("-nucleoShards", ""), out int shardsArg)) state.fragments = Mathf.Max(0, shardsArg);
            string invArg = ArgValue("-nucleoInv", "");
            if (invArg is "half" or "full")
            {
                bool all = invArg == "full";
                foreach (var k in (all ? "PURIFICAR,LIANAS,LEER,ESQUIVE,PISOTON,SETAS,AGUA,LANZAR,CARGA,FUERZA,TREPAR,INSCRIPCION,PIEDRA_LUZ,SEMILLA,BRUJULA,MEMORIA_1,MEMORIA_2,MEMORIA_3,MEMORIA_4" : "PURIFICAR,LIANAS,LEER,ESQUIVE,PISOTON,SETAS,INSCRIPCION,PIEDRA_LUZ,MEMORIA_1,MEMORIA_2").Split(',')) state.Give(k);
                state.fragments = all ? Inventory.ShardTotal(zones) : 5;
                state.heartStones = all ? 5 : 2; state.amber = all ? 2480 : 312;
                state.guardianCores = all ? 3 : 1; state.knuckleLevel = all ? 3 : 1; state.carapaceLevel = all ? 2 : 0; state.extraSlots = all ? 2 : 0;
            }
            // -nucleoMarkers "G1:0.5:0.5:0;G3:1.2:0.4:2": map markers (room:u:v:glyph) for captures; -nucleoGlyph n: the chosen glyph.
            state.markers.AddRange(MapMarkers.Parse(ArgValue("-nucleoMarkers", "")));
            if (int.TryParse(ArgValue("-nucleoGlyph", ""), out int glyphArg)) mapScreen.Glyph = MapMarkers.Cycle(glyphArg, 0);
            // -nucleoHeartStones <n>: start with n heart stones (captures); -nucleoHeartStonePickup <s>: pick one up at s.
            if (int.TryParse(ArgValue("-nucleoHeartStones", ""), out int stones)) state.heartStones = Mathf.Max(0, stones);
            HeartStones.Reconcile(state, heartCfg);
            heartStonePickupAt = float.Parse(ArgValue("-nucleoHeartStonePickup", "-1"), CultureInfo.InvariantCulture);
            bossIntroAtArg = float.Parse(ArgValue("-nucleoBossIntroAt", "0"), CultureInfo.InvariantCulture);
            bossWakeArg = float.Parse(ArgValue("-nucleoBossWake", "0"), CultureInfo.InvariantCulture);
            hudHitAt = float.Parse(ArgValue("-nucleoHudHit", "-1"), CultureInfo.InvariantCulture);
            hudHealAt = float.Parse(ArgValue("-nucleoHudHeal", "-1"), CultureInfo.InvariantCulture);
            RootsArgs();
            if (Arg("-nucleoBossBar"))
            {
                var bb = ArgValue("-nucleoBossBar", "100").Split(',');
                float bh = float.Parse(bb[0], CultureInfo.InvariantCulture);
                bossBarArg = new[] { bh, bb.Length > 1 ? float.Parse(bb[1], CultureInfo.InvariantCulture) : bh, bb.Length > 2 ? float.Parse(bb[2], CultureInfo.InvariantCulture) : 0f };
                bossBarCfg = BossBarConfig.FromJson(Resources.Load<TextAsset>("barra-jefe")?.text);
            }
            // -nucleoAmber <n>: start carrying n amber; -nucleoAmberDrop <s>[,n]: n amber pop out ahead of the golem at s;
            // -nucleoDieAt <s>: the golem falls at s; -nucleoAmberChunk <dx>[,n]: a chunk with n amber dx m ahead (captures).
            if (int.TryParse(ArgValue("-nucleoAmber", ""), out int amberArg)) state.amber = Mathf.Max(0, amberArg);
            amberShown = state.amber;
            var dropArg = ArgValue("-nucleoAmberDrop", "").Split(',');
            if (float.TryParse(dropArg[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float dropAt)) amberDropAt = dropAt;
            if (dropArg.Length > 1 && int.TryParse(dropArg[1], out int dropN)) amberDropAmount = dropN;
            dieAt = float.Parse(ArgValue("-nucleoDieAt", "-1"), CultureInfo.InvariantCulture);
            amberChunkArg = ArgValue("-nucleoAmberChunk", "");
            loadout = new VetaLoadout(state, vetaCatalog);
            loadout.Sanitize();
            foreach (var v in ArgValue("-nucleoVetas", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) loadout.Grant(v.Trim());
            foreach (var v in ArgValue("-nucleoEquip", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) loadout.Equip(v.Trim(), true);
            // The shop and the cores (captures): -nucleoShopBought id,id (purchases already made), -nucleoCores <n>.
            Shop.Ensure(state);
            GuardianCores.Reconcile(state);
            foreach (var b in ArgValue("-nucleoShopBought", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            { var it = shopCfg.Find(b.Trim()); if (it != null) { int keep = state.amber; state.amber = 99999; shop.Buy(state, it, out _); state.amber = keep; } }
            if (int.TryParse(ArgValue("-nucleoCores", ""), out int coresArg)) state.guardianCores = Mathf.Max(0, coresArg);
            if (int.TryParse(ArgValue("-nucleoKnuckles", ""), out int knArg)) state.knuckleLevel = Mathf.Max(0, knArg);
            if (int.TryParse(ArgValue("-nucleoCarapace", ""), out int caArg)) state.carapaceLevel = Mathf.Max(0, caArg);
            shopOpenAt = float.Parse(ArgValue("-nucleoShop", "-1"), CultureInfo.InvariantCulture);
            if (int.TryParse(ArgValue("-nucleoShopSel", ""), out int selArg)) shopSelArg = selArg;
            foreach (var t in ArgValue("-nucleoShopBuy", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) shopBuyAt.Add(float.Parse(t, CultureInfo.InvariantCulture));
            config = loadout.ApplyTo(baseConfig);
            if (int.TryParse(ArgValue("-nucleoHealth", ""), out int hp)) state.health = Mathf.Clamp(hp, 1, state.maxHealth);
            // QA (tools/qa/golem-anim.sh): where a death wakes, "room,x,y" in world metres, so the respawn is on camera.
            if (ArgValue("-nucleoSaveAt", "").Split(',') is { Length: 3 } sa && float.TryParse(sa[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sx)
                && float.TryParse(sa[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sy))
            { state.saveRoom = sa[0]; state.saveX = sx; state.saveY = sy; }

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = Hex("fff1d6"); sun.intensity = 1.2f;
            sun.shadows = LightShadows.Hard; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.Euler(58f, 28f, 0f);
            sunLight = sun;
            Shader.SetGlobalVector("_NucleoFogColor", Hex("5fb3a3").linear);
            Shader.SetGlobalVector("_NucleoNearColor", Hex("0b1a12").linear);
            DepthPlane(PlaneDistance);

            BuildKit();
            var zl = ZoneLight.Install(gameObject, () => kit?.biome?.id); // light per zone (Resources/luz-zonas.json); a biome without a light block gets none
            if (zl != null) { zl.CuredK = LivingLightK; zl.StateScale = LivingStateLight; } // mundo-vivo.md A.3: the "cured" block once the zone is cured; the light by room state
            // the shafts move a little with the camera and sway on their own (luz-zonas.json "shaftLife"); less motion
            // when the player turned the camera shake off (the game's motion-comfort option)
            if (zl != null) { zl.ShaftCamera = ShaftCamera; zl.ReduceMotion = () => !SettingsStore.Current.cameraShake; }
            if (audioClips != null && audioClips.Length > 0) Nucleo.Audio.NucleoAudio.Create(audioClips, transform, AudioMix.FromJson(audioMixData != null ? audioMixData.text : null));
            Fx = gameObject.AddComponent<Fx>();
            Fx.Init(spriteShader, fxSheets ?? new Texture2D[0], fxMeta ?? new TextAsset[0], ViewHeight / 360f);
            Fx.LoadMaterials(Resources.Load<TextAsset>("fx-materiales")?.text); // audit rows 6-7: dust and sparks per zone material
            InitUnderwater(); // bajo-agua: bubbles and silt instead of dust in flooded rooms
            Drips.Landed += p => { if (this != null) { Fx.Play("drip-splash", p, 0.5f, false, p.z); if (UnityEngine.Random.value < 0.35f) Sfx("drip", p, 0.7f); } }; // mezcla.md 5.2: 0.35 -> 0.7 (-33 LUFS)
            field = gameObject.AddComponent<CorruptionField>();
            field.WaveTau = config.waveTau;
            field.AxisScale = new Vector3(1f, 1f, 0.5f);
            field.EdgeSoftness = 3f; // wide, noisy border: the infection fades into the rock instead of ending on a circle
            field.Wind = new Vector4(0.3f, 1.2f, 0.35f, 0.3f);

            // The giant.
            var body = new GameObject("Giant");
            giantVisual = new GameObject("GiantVisual").AddComponent<StoneGiant>();
            giantVisual.transform.SetParent(body.transform, false);
            float scale = GiantHeight / 2.7f;
            giantVisual.transform.localScale = Vector3.one * scale;
            (stoneMat, stoneDarkMat, coreMat) = GolemLook.Make(toonShader); // the inventory portrait is baked from the same
            // Amber (economia-y-mejoras.md § 2): the core's own amber ramp, glowing a little less than the chest.
            amberMat = Toon("8a4a26", "b8612f", "d97a3e", "f5b45c");
            amberMat.SetColor("_Emission", Hex("d97a3e") * 0.45f);
            amberMat.SetFloat("_CorruptImmune", 1);
            // The fallen chunk's stone: the golem's own ramp, bare (no moss), so the amber in its cracks reads.
            amberChunkStone = Toon("3f3b45", "5f5a5c", "837b75", "a99f8f", 0f);
            amberChunkStoneDark = Toon("26232c", "3f3b45", "5f5a5c", "837b75", 0f);
            foreach (var m in new[] { amberChunkStone, amberChunkStoneDark }) m.SetFloat("_CorruptImmune", 1);
            amberDrops.Init(amberMat);
            amberDrops.trail = p => Fx.Motes(new Bounds(p, Vector3.one * 0.15f), 2, AmberMotes, -1.3f, frames, 0.05f, 0.3f);
            giantVisual.Build(golemModel, stoneMat, stoneDarkMat, coreMat);
            if (!Arg("-nucleoGolemPortrait")) giantVisual.AddMoss(GolemLook.MossMaterial(toonShader)); // hanging moss with follow-through
            // tools/art/golem-retrato.sh: bake the inventory's golem portrait from this same golem into ui-sprites.txt, then quit
            if (Arg("-nucleoGolemPortrait")) GolemPortraitBake.Tune(ArgValue("-nucleoPortraitTune", ""));
            if (Arg("-nucleoGolemPortrait")) StartCoroutine(GolemPortraitBake.Run(toonShader, golemModel, ArgValue("-nucleoGolemPortrait", "")));
            device = new DeviceGiantInput();
            giant = body.AddComponent<GiantController>();
            IGiantInputSource src = device;
            string pilotName = ArgValue("-nucleoPilot", "");
            if (pilotName == "recorrido")
                src = route = new RoutePilot(RouteSegments(), () => room != null ? room.Def.id : null, () => giant.transform.position,
                    config.maxSpeed * config.maxSpeed / (2f * config.decel), () => guardian != null ? guardian.transform.position.x : giant.transform.position.x)
                { Threat = RouteThreat, Facing = () => giant.Motor.Facing, Has = k => state.Has(k), Talking = () => talking != null };
            else if (pilotName == "combate")
            {
                // tools/qa/jefes.sh: a boss fight played by BossPilotBrain from what the boss reports (BossHazards).
                // -nucleoPilotReaction <s> (default 0.25) and -nucleoPilotCauto (punch only in the punish windows).
                BossHazards.Reset(); BossHazards.Active = true;
                var pc = new BossPilotConfig { runSpeed = config.maxSpeed, jumpHeight = config.jumpHeight, timeToApex = config.timeToApex, fallGravityMult = config.fallGravityMult,
                    aggressive = !Arg("-nucleoPilotCauto"), stubborn = Arg("-nucleoPilotTerco") };
                if (float.TryParse(ArgValue("-nucleoPilotReaction", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float react)) pc.reaction = Mathf.Max(0f, react);
                src = fightPilot = new FightPilotInput(pc, () => giant.transform.position, () => giant.Motor.Grounded, () => giant.Motor.Facing,
                    () => guardian != null ? guardian.transform.position.x : giant.transform.position.x);
                // -nucleoPilotChoque <n>: from La Sombra's n-th copy on, meet her copied embestida with the golem's own
                if (int.TryParse(ArgValue("-nucleoPilotChoque", ""), out int clash)) fightPilot.clashFrom = clash;
                // -nucleoPilotEsquive: dodge with the dash instead of jumping (trailer captures, tools/press/trailer-planos.txt)
                fightPilot.dodgeDash = Arg("-nucleoPilotEsquive");
                // -nucleoGuion "Stomp:0.4,...": those steps first (use an ability, so La Sombra has something to copy), then
                // the fight pilot (jefes-mecanicas.md N2 captures)
                if (ArgValue("-nucleoGuion", "") != "")
                    src = new GuionThenInput(new PilotGiantInput(ParseGuion(ArgValue("-nucleoGuion", "")), () => giant.transform.position,
                        config.maxSpeed * config.maxSpeed / (2f * config.decel), () => guardian != null ? guardian.transform.position.x : giant.transform.position.x), fightPilot);
            }
            else if (pilotName == "mundo") src = (IGiantInputSource)(nav = MakeNavPilot()) ?? device; // tools/qa/recorrido-mundo.sh
            else if (pilotName == "prologo") { } // the told prologue plays by itself (PrologueStory); the device stays as skip input
            else if (pilotName == "enemigos")
            {
                // Evidence of the small enemies (production/qa/evidence/enemigos-grieta, run with -nucleoRoom G9): walk in
                // past the larva, under the moth, up to the sprout, fighting whatever comes within a punch.
                PilotGiantInput.Step S(PilotGiantInput.Kind k, float v = 0f) => new(k, v);
                var steps = new List<PilotGiantInput.Step> { S(PilotGiantInput.Kind.Wait, 2f), S(PilotGiantInput.Kind.WalkTo, 9f), S(PilotGiantInput.Kind.WalkTo, 19f),
                    S(PilotGiantInput.Kind.Wait, 2.5f), S(PilotGiantInput.Kind.WalkTo, 26.8f), S(PilotGiantInput.Kind.Wait, 6f) };
                src = new RoutePilot(new Dictionary<string, List<PilotGiantInput.Step>> { ["G9"] = steps }, () => room != null ? room.Def.id : null,
                    () => giant.transform.position, config.maxSpeed * config.maxSpeed / (2f * config.decel)) { Threat = RouteThreat, Facing = () => giant.Motor.Facing };
            }
            else if (pilotName == "pisoton")
            {
                // Evidence of the Pisotón (production/qa/evidence/pisoton; -nucleoRoom B8 -nucleoKeys PURIFICAR,LIANAS,LEER):
                // stomp once on the high ledge (stomp landing), climb down the vines onto the dry root and stomp through it.
                //
                // take the relic on B8's altar, drop down the hole to B3, walk the high ledge to the vine shaft and stomp the
                // dry-root floor at its foot on the way down.
                PilotGiantInput.Step S(PilotGiantInput.Kind k, float v = 0f) => new(k, v);
                src = new PilotGiantInput(new List<PilotGiantInput.Step> { S(PilotGiantInput.Kind.Wait, 1f), S(PilotGiantInput.Kind.WalkTo, 24f),
                    S(PilotGiantInput.Kind.Wait, 4f), S(PilotGiantInput.Kind.WalkTo, 31.6f), S(PilotGiantInput.Kind.Wait, 2.5f), S(PilotGiantInput.Kind.Talk, 1.2f), S(PilotGiantInput.Kind.Wait, 2f),
                    S(PilotGiantInput.Kind.WalkTo, 39.5f), S(PilotGiantInput.Kind.Stomp, 0.4f), S(PilotGiantInput.Kind.Wait, 0.6f),
                    S(PilotGiantInput.Kind.ClimbTo, 14.6f), S(PilotGiantInput.Kind.ClimbDown, 4f), S(PilotGiantInput.Kind.Wait, 0.8f), S(PilotGiantInput.Kind.Stomp, 0.4f), S(PilotGiantInput.Kind.Wait, 5f) },
                    () => giant.transform.position, config.maxSpeed * config.maxSpeed / (2f * config.decel));
            }
            else if (pilotName == "guion" && Arg("-nucleoPelea"))
            {
                // Trailer shots (tools/press/trailer.sh) with -nucleoPelea: the script's steps, fighting whatever small
                // enemy comes within a punch on the way (RouteThreat), like a player would.
                src = new RoutePilot(new Dictionary<string, List<PilotGiantInput.Step>> { [ArgValue("-nucleoRoom", "")] = ParseGuion(ArgValue("-nucleoGuion", "")) },
                    () => room != null ? room.Def.id : null, () => giant.transform.position, config.maxSpeed * config.maxSpeed / (2f * config.decel))
                    { Threat = RouteThreat, Facing = () => giant.Motor.Facing };
            }
            else if (pilotName != "" && !pilotName.StartsWith("-")) src = new PilotGiantInput(PilotScript(pilotName), () => giant.transform.position, config.maxSpeed * config.maxSpeed / (2f * config.decel),
                () => guardian != null ? guardian.transform.position.x : giant.transform.position.x);
            else if (Arg("-nucleoPilot"))
            {
                // Unattended run of the first rooms (evidence): take the altar, purify the crust, cross to G2 and G3.
                // G1 x positions follow its 58-wide layout (campamento-grande: everything right of the altar moved +14).
                src = new PilotGiantInput(new List<PilotGiantInput.Step>
                {
                    new(PilotGiantInput.Kind.Wait, 0.6f), new(PilotGiantInput.Kind.WalkTo, 29f), new(PilotGiantInput.Kind.Wait, 1.5f),
                    new(PilotGiantInput.Kind.JumpAt, 36.5f), new(PilotGiantInput.Kind.WalkTo, 48.5f), new(PilotGiantInput.Kind.Charge, 0.7f),
                    new(PilotGiantInput.Kind.Wait, 1.6f), new(PilotGiantInput.Kind.WalkTo, 60f), new(PilotGiantInput.Kind.Wait, 0.8f),
                    new(PilotGiantInput.Kind.JumpAt, 24f), new(PilotGiantInput.Kind.WalkTo, 46f), new(PilotGiantInput.Kind.Wait, 3f),
                }, () => giant.transform.position, config.maxSpeed * config.maxSpeed / (2f * config.decel));
            }
            playerDriven = src == device;
            giant.Init(config, src, giantVisual, scale, 1);
            giant.Clock = () => t0 < 0f ? -1f : Time.time - t0;
            giant.Motor.Abilities = state.Abilities;
            giant.KillY = -50f; // rooms handle falling out through their doors
            giant.VineQuery = b => room != null && room.TouchesVine(b);
            // Deep water and AGUA (design/zonas/lagos-turquesa.md § "El poder del Agua").
            agua = AguaConfig.FromJson(aguaData != null ? aguaData.text : null);
            foreach (var err in agua.Validate()) Debug.LogWarning("[Zone] agua.json: " + err);
            kit.agua = agua;
            giant.SetAgua(agua);
            giant.WaterQuery = p => room != null ? room.WaterAt(p) : null;
            giant.HasAgua = () => state.Has("AGUA");
            giant.HasLanzar = () => state.Has("LANZAR");
            giant.HasCarga = () => state.Has("CARGA");
            giant.ChargeLevelReached += l => { /* roadmap 0s: no "ready" tone */ if (l == ChargeLevel.Deep) Sfx("charge_deep", giant.transform.position + Vector3.up * 1.5f, 0.7f); if (Arg("-nucleoPilot")) Debug.Log($"[Zone] charge level {l} t={Time.time:F2}"); };
            giant.WaterDisturbed += OnWaterDisturbed;
            giant.CoreMaterial = coreMat;
            giant.VineCenterQuery = b => room != null ? room.VineCenterX(b) : null;
            giant.VinePlaneZ = RoomView.VineZ; // rooms sit at z = 0
            giant.VineWidthQuery = b => room != null ? room.VineWidth(b) : null;
            giant.StompFoot = OnStompFoot;
            giant.Landed += (speed, heavy) =>
            {
                if (giant.Motor.Action == GiantAction.StompLand) return; // the stomp landing has its own response
                room?.Life?.Landing(giant.transform.position, speed, heavy);
                if (heavy)
                {
                    Shake(0.12f + 0.01f * speed); Sfx("land_heavy", giant.transform.position);
                    if (!UnderwaterKick(Nucleo.Gameplay.WaterKick.Land, giant.transform.position, speed)) Fx.Play("heavy-landing", giant.transform.position);
                    float shock = loadout?.Modifiers().landingShockRadius ?? 0f; // veta: Peso de piedra
                    if (shock > 0f) foreach (var e in room.Entities) if (e.gameObject.activeInHierarchy) e.OnPurify(this, giant.transform.position, shock, 0.2f);
                }
                else
                {
                    UnderwaterKick(Nucleo.Gameplay.WaterKick.Land, giant.transform.position, speed); // the dust: giant.Dust below
                    Sfx("land", giant.transform.position, Mathf.Clamp01(0.4f + speed / 14f));
                }
            };
            // The animation's dust at the feet (a landing, a braking plant), in the zone's material (FxMaterials). Heavy
            // landings and stomps have their own effects; under water the kick above stands for it.
            giant.GatherInterests = GatherInterests;
            giant.Dust += (p, k) =>
            {
                var act = giant.Motor.Action;
                if (act == GiantAction.HeavyLanding || act == GiantAction.StompLand || giant.InWater) return;
                if (underFx != null && underFx.Look != null && underFx.Underwater(p + Vector3.up * 0.1f)) return;
                Fx.Play("dust-poof", p, 0.25f + 0.35f * k, giant.Motor.Facing < 0);
            };
            giant.PunchConnected += p => { Shake(0.1f); Sfx("punch_hit", p); Fx.Play("punch-hit", p, 1f, giant.Motor.Facing < 0, -1.2f); Fx.Play("hit-spark", p, 1f, false, -1.25f); };
            // the embestida's look (dust, shake, after-images, streaks, camera nudge): DashTrail, giant-motor.json anim.dash
            giant.RamStarted += () => { NoteAbility(HeroAbility.Ram); Sfx("ram", giant.transform.position); };
            dashTrail = new GameObject("DashTrail").AddComponent<DashTrail>();
            dashTrail.Init(this, giant, config.anim?.dash, golemModel);
            giant.RamBroke += () => Shake(0.2f);
            // the dash without FUERZA against a reinforced wall: a dull thud and a small spark (roadmap 0ab)
            giant.RamBumped += p => { Shake(0.06f); Sfx("land_heavy", p, 0.45f); Fx.Play("hit-spark", p, 0.6f, false, -1.25f); };
            giant.ClimbGrip += () => { NoteAbility(HeroAbility.Vine); Sfx("climb", giant.transform.position, 0.6f); }; // one grip sound per hand
            giant.Stepped += ev =>
            {
                if (ev.HasFlag(GiantEvents.Jumped)) Sfx("jump", giant.transform.position, 0.8f);
                if (ev.HasFlag(GiantEvents.StompStarted)) NoteAbility(HeroAbility.Stomp);
                if (ev.HasFlag(GiantEvents.StompStarted)) Sfx(stompCfg.sounds.windup, giant.transform.position, stompCfg.sounds.windupVolume);
                if (ev.HasFlag(GiantEvents.StompFell)) { Sfx(stompCfg.sounds.drop, giant.transform.position, stompCfg.sounds.dropVolume); Fx.Play("dust-poof", giant.transform.position + Vector3.up * 2f, 0.4f); }
                if (ev.HasFlag(GiantEvents.StompLanded)) OnStompLanded();
                if (ev.HasFlag(GiantEvents.PunchHitFrame)) { Sfx("punch_swing", giant.transform.position, 0.8f); BeginPunch(); }
            };
            giant.PunchResolved += (p, any) => { if (!any && deflectFrame != Time.frameCount) CountAchievement("puno_aire"); EndPunch(p); }; // logros.md: a punch at nothing
            // LANZAR (the thrown stone) and TREPAR (wall jump): tuning in Resources/lanzar.json and giant-motor.json.
            // The world reacts to the golem (design/arte/capas-de-vida.md, "El mundo reacciona al gólem"): Resources/vida.json.
            LifeCfg = LifeConfig.FromJson(Resources.Load<TextAsset>("vida")?.text);
            foreach (var err in LifeCfg.Validate()) Debug.LogWarning("[Zone] vida.json: " + err);
            shakeCfg = CameraShakeConfig.FromJson(Resources.Load<TextAsset>("camara-sacudida")?.text);
            foreach (var err in shakeCfg.Validate()) Debug.LogWarning("[Zone] camara-sacudida.json: " + err);
            lanzar = LanzarConfig.FromJson(Resources.Load<TextAsset>("lanzar")?.text);
            foreach (var err in lanzar.Validate()) Debug.LogWarning("[Zone] lanzar.json: " + err);
            thrower = new StoneThrower(lanzar);
            giant.ThrowPressed += aim => throwQueued = aim;
            giant.WallJumped += () => { NoteAbility(HeroAbility.WallJump); Sfx("jump", giant.transform.position, 0.7f); Fx.Play("dust-poof", giant.transform.position + Vector3.up * 1.2f, 0.4f, giant.Motor.Facing < 0); };
            giant.Purified += OnPurified;
            giant.GlowMaterials = new[] { stoneMat, stoneDarkMat };
            giant.SteadyHit = () => core != null && core.Gathering && GolemUpgrades.SteadyGather(CarapaceLevel, gatherHitSpent, shopCfg.carapace);
            giant.Struck += hurts => { if (hurts || recCfg.interruptWhileInvulnerable) struck = true; };
            giant.Hurt += amount => { UnderwaterKick(Nucleo.Gameplay.WaterKick.Hurt, giant.transform.position + Vector3.up * 1.4f, 1f); achFight.Hit(); combo.Reset(); lastHurt = Time.time; Shake(0.15f); Sfx("hurt", giant.transform.position); HurtFlash(); if (state.Damage(GolemUpgrades.DamageTaken(loadout.Modifiers().ScaleDamage(amount), CarapaceLevel, shopCfg.carapace))) StartCoroutine(Die()); }; // Coraza de basalto (§ 11.3)

            dialogue = friendDialogue != null ? JsonUtility.FromJson<DialogueDef>(friendDialogue.text) : new DialogueDef();
            camp.Load(campData != null ? campData.text : null);

            rig = new GameObject("PixelCameraRig").AddComponent<PixelCameraRig>();
            rig.Init(compositeShader, Hex("5fb3a3"), ViewHeight, 360, PlaneDistance);
            rig.Rotation = Quaternion.Euler(4f, 0f, 0f);
            rig.Composite.SetFloat("_Vignette", 0.35f);

            ParseTour();
            string startRoom = ArgValue("-nucleoRoom", tour.Count > 0 ? tour[0].room : "");
            if (title.Open)
            {
                LoadTitleSet(); title.Refresh(zones, vetaCatalog.vetas.Length); giant.InputLocked = true;
                // Evidence of the title: -nucleoTitleSelect <1-3> highlights a slot; -nucleoTitleStart <s> starts it.
                if (int.TryParse(ArgValue("-nucleoTitleSelect", ""), out int pick)) title.Select(pick - 1);
                titleAutoStart = float.Parse(ArgValue("-nucleoTitleStart", "-1"), CultureInfo.InvariantCulture);
                // -nucleoTitlePage logros: the Achievements screen open over the title (slots: TitleScreen.Reset)
                if (ArgValue("-nucleoTitlePage", "") == "logros") { achievementsScreen.Show(title.SlotStates(), AchWorld); achievementsScreen.Select(ArgValue("-nucleoAchSelect", "")); } // -nucleoAchSelect ID: the chosen one
            }
            // -nucleoDoor <digit>: with -nucleoRoom, enter the room through that door (tools/qa/recorrido-mundo.sh)
            else if (startRoom != "") { var at = StartAt() ?? StartFeet(startRoom); LoadRoom(startRoom, at == null && Arg("-nucleoDoor") ? ArgValue("-nucleoDoor", null) : null, at); }
            else LoadRoom(state.saveRoom, null, new Vector2(state.saveX, state.saveY));
            // -nucleoPilot prologo watches the told prologue from start to finish; -nucleoStorySkip skips it at once
            if (!title.Open && (pilotName == "prologo" || Arg("-nucleoStorySkip"))) StartStory(Arg("-nucleoStorySkip"));
            // -nucleoEnding a|b [scene|credits]: that ending at once (captures; design/narrativa/final.md § 4, "QA")
            if (!title.Open && Arg("-nucleoEnding"))
            {
                var av = Environment.GetCommandLineArgs(); int ai = Array.IndexOf(av, "-nucleoEnding");
                string a1 = ai + 1 < av.Length ? av[ai + 1] : "", a2 = ai + 2 < av.Length ? av[ai + 2] : "";
                var c = EndingRules.Parse(a1);
                bool rollOnly = a1 == "credits" || a2 == "credits"; // "-nucleoEnding credits" (older captures) is A's roll
                StartEnding(c == EndingChoice.None ? EndingChoice.Sacrifice : c, rollOnly ? EndingPhase.Credits : EndingPhase.Scene);
            }
            if (tour.Count > 0) StartCoroutine(Tour());
            StartRecordingIfAsked(); // -nucleoRecord (ZoneGame.Grabacion.cs)
            SettingsStore.ApplyDisplayAtStart();
            // Evidence of the Options screen: -nucleoOptions <row 0-6> opens it (over the title with -nucleoTitle, over
            // the running game with -nucleoPause) with that row chosen.
            if (Arg("-nucleoOptions") && int.TryParse(ArgValue("-nucleoOptions", "0"), out int optRow))
                options.Show((OptionsScreen.Row)Mathf.Clamp(optRow, 0, 6));
            // Evidence of a power's panel (roadmap 0e): -nucleoAbilityPanel PISOTON opens its "NUEVO PODER" panel;
            // -nucleoPadPrompts names the pad's buttons in the prompts.
            if (Arg("-nucleoPadPrompts")) DeviceGiantInput.ShowPadPrompts();
            if (Arg("-nucleoAbilityPanel")) OpenAbilityPanel(ArgValue("-nucleoAbilityPanel", "PISOTON"), null);
            // -nucleoControlsScreen [pad|wait]: Options › Controls (keyboard tab; the pad tab; waiting for a new key).
            if (Arg("-nucleoControlsScreen"))
            {
                string how = ArgValue("-nucleoControlsScreen", "");
                options.Show(OptionsScreen.Row.Controls);
                if (how == "wait") options.Controls.ShowWaiting(GameAction.Jump); else options.Controls.Show(how == "pad");
            }
        }

        void OnDestroy() { device?.Dispose(); if (Current == this) Current = null; }

        // -nucleoAt <x,y>: with -nucleoRoom, the golem starts with its feet there (room space; captures).
        static Vector2? StartAt()
        {
            var v = ArgValue("-nucleoAt", "").Split(',');
            if (v.Length == 2 && float.TryParse(v[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && float.TryParse(v[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) return new Vector2(x, y);
            return null;
        }

        // QA (-nucleoFeet <col>,<row>, with -nucleoRoom): the golem starts standing in that grid cell (column and row as
        // written in the zone file, row 0 = top) instead of at the room's entrance: captures of one thing next to it.
        Vector2? StartFeet(string roomId)
        {
            var v = ArgValue("-nucleoFeet", "").Split(',');
            var def = FindRoom(roomId);
            if (v.Length != 2 || def == null || !int.TryParse(v[0], out int col) || !int.TryParse(v[1], out int row)) return null;
            return new Vector2(col + 0.5f, def.grid.Length - 1 - row);
        }

        void BuildKit()
        {
            kit = new RoomKit
            {
                rock = Toon("0b1a12", "1b2a24", "2f4438", "4f6b52", 0.32f),
                rockFront = Toon("0b1a12", "1b2a24", "2f4438", "4f6b52", 0.45f), // slabs; soil and fringe come from the biome (RoomView.ApplyRockFaceDetail)
                rockBack = Toon("0a1f22", "0f2b2e", "17434a", "1f5f63", 0.05f),
                sky = Toon("0a1f22", "0f2b2e", "17434a", "1f5f63", 0f),
                moon = Toon("6a84b8", "9fb4e8", "c9d8ff", "e8f4ff"),
                rockDark = Toon("0b1a12", "0b1a12", "1b2a24", "2f4438", 0.35f),
                moss = Toon("1b2a24", "2b6b35", "3e8c3a", "5ea83f"),
                plants = Toon("1d4a2c", "2b6b35", "3e8c3a", "8ac74b"),
                cap = Toon("2f4438", "4f6b52", "7d9a6e", "a9c47a"),
                stem = Toon("4f6b52", "7d9a6e", "a9c47a", "d4e3a0"),
                // Infected stone: the cave rock's darks drifting to violet-grey, moss still on top, light in the cracks.
                crust = Toon("0b1a12", "1c1924", "2e1636", "3f3b45", 0.22f),
                deep = Toon("0b1a12", "1c1924", "2e1636", "3f3b45", 0.12f),
                // Breakable walls are part of the cave rock: the cracked one in the rock's own greens (a touch lighter, amber
                // light in its seams); the reinforced one (FUERZA, later) pale old stone bound with dark ancient bands.
                reinforced = Toon("26232c", "5f5a5c", "837b75", "a99f8f", 0.15f),
                cracked = Toon("26232c", "3f3b45", "5f5a5c", "837b75", 0.3f), // also dead grey flesh/wood elsewhere
                crackedWall = Toon("0b1a12", "1b2a24", "2f4438", "5f7a5c", 0.12f),
                // Murky water (AGUA, much later): a still, near-black teal pool, never the crust's lilac.
                water = Toon("050d0b", "0b1a12", "0f2b2e", "17434a"),
                waterSheen = Toon("17434a", "2f7f7a", "5fb3a3", "9fe0cf"),
                waterMurk = Toon("0b1a12", "0f2b2e", "17434a", "1f5f63"),
                deadRoot = Toon("1b120e", "2a1d17", "3a2921", "5a3d2b"),
                crackSeam = Toon("7f3a1e", "d97a3e", "f5b45c", "f5b45c"),
                band = Toon("0b0a0f", "1c1924", "3f3b45", "837b75"),
                glyph = Toon("26232c", "3f3b45", "837b75", "f2d27a"),
                altar = Toon("d97a3e", "f5b45c", "f2d27a", "fffbe3"),
                save = Toon("168089", "22a6a6", "4fd0c4", "e8fff8"),
                thorn = Toon("1c1924", "2e1636", "4a2156", "9c3c9e"),
                dark = Toon("0b1a12", "0b1a12", "0b1a12", "0b1a12"),
                coat = Toon("1b2a24", "3a2921", "5a3d2b", "7f5738"),
                skin = Toon("5a3d2b", "a6784b", "c99e68", "c99e68"),
                scarf = Toon("5a3d2b", "d97a3e", "f5b45c", "f5b45c"),
            };
            kit.plants.SetFloat("_Sway", 0.6f);
            Material Leafy(Material m, Texture2D mask, float sway)
            {
                m.SetTexture("_MainTex", mask); m.SetFloat("_AlphaClip", mask != null ? 1f : 0f); m.SetFloat("_Cull", 0f); m.SetFloat("_Sway", sway); m.SetFloat("_NoOutline", 1f);
                return m;
            }
            kit.soil = Toon("1b120e", "3a2921", "5a3d2b", "7f5738");
            kit.fern = Leafy(Toon("0f2b2e", "1d4a2c", "2b6b35", "5ea83f"), leafMask, 0.5f);
            kit.bushLeaves = Leafy(Toon("0f2b2e", "17434a", "2b6b35", "3e8c3a"), bushMask, 0.3f);
            kit.hangingGrass = Leafy(Toon("0f2b2e", "1d4a2c", "2b6b35", "3e8c3a"), grassMask, 0.4f);
            kit.flowers = Leafy(Toon("5a3d2b", "e86f7c", "f2a65a", "f2d27a"), flowerMask, 0.4f);
            kit.flowers.SetFloat("_NoOutline", 0f);
            kit.glowMushroom = Toon("17434a", "2f7f7a", "5fb3a3", "9fe0cf");
            kit.glowMushroom.SetColor("_Emission", Hex("4fd0c4") * 0.7f);
            kit.mushroomCap = Toon("17434a", "2f7f7a", "4fd0c4", "a6eedf"); kit.mushroomCap.SetColor("_Emission", Hex("168089") * 0.5f);
            kit.treeSil = Leafy(Toon("0a1f22", "0f2b2e", "17434a", "1f5f63"), bushMask, 0.15f);
            kit.opening = new Material(lightShader);
            kit.opening.SetColor("_Color", Hex("c9fff0").linear); kit.opening.SetFloat("_Intensity", 0.32f); kit.opening.SetFloat("_Mote", 4f);
            // The crust's core: violet light pulsing slowly through its cracks (the Toon crack glow), no flat emission.
            foreach (var m in new[] { kit.crust, kit.deep }) { m.SetFloat("_CrackGlow", 0.45f); m.SetColor("_CrackColor", Hex("6b2d78")); }
            kit.cracked.SetFloat("_CrackGlow", 0.5f); kit.crackedWall.SetFloat("_CrackGlow", 0f); kit.crackedWall.SetColor("_CrackColor", Hex("d97a3e")); kit.cracked.SetColor("_CrackColor", Hex("d97a3e"));
            kit.crackSeam.SetColor("_Emission", Hex("d97a3e") * 0.5f); kit.crackSeam.SetFloat("_NoOutline", 1f);
            kit.waterSheen.SetColor("_Emission", Hex("17434a") * 0.3f); kit.waterSheen.SetFloat("_NoOutline", 1f);
            kit.crustGem = Toon("2e1636", "4a2156", "6b2d78", "9c3c9e"); kit.crustGem.SetColor("_Emission", Hex("4a2156") * 0.35f); kit.crustGem.SetFloat("_CorruptImmune", 1);
            kit.thorn.SetColor("_Emission", Hex("4a2156") * 0.2f);
            // Corruption roots (design/arte/corrupcion.md): dark violet roots with faint pulsing veins, older roots
            // darker, knots with the slow inner glow, the mass between them near black.
            kit.root = Toon("1c1924", "2e1636", "4a2156", "6b2d78"); kit.root.SetFloat("_CrackGlow", 0.25f); kit.root.SetColor("_CrackColor", Hex("6b2d78"));
            // Deep corruption ('D'/'n', needs CARGA): a different family at a glance. Near-black oxblood roots, petrified
            // stone-grey bark plates, knots with a deep crimson glow, all on a slow, heavy pulse (mostly dim, then a
            // swell every ~5 s) instead of the crust's quick magenta flicker.
            var heavy = new Vector4(1.25f, 0.85f, 3f, 0f);
            kit.rootDeep = Toon("110e17", "140a0e", "2a0d12", "4a1219"); kit.rootDeep.SetFloat("_CrackGlow", 0.35f); kit.rootDeep.SetColor("_CrackColor", Hex("7a1a22")); kit.rootDeep.SetVector("_CrackPulse", heavy);
            kit.rootDeepKnot = Toon("2a0d12", "4a1219", "7a1a22", "a8262c"); kit.rootDeepKnot.SetFloat("_CrackGlow", 0.8f); kit.rootDeepKnot.SetColor("_CrackColor", Hex("a8262c")); kit.rootDeepKnot.SetColor("_Emission", Hex("4a1219") * 0.4f); kit.rootDeepKnot.SetVector("_CrackPulse", heavy);
            kit.rootBark = Toon("110e17", "1c1924", "26232c", "3f3b45"); kit.rootBark.SetFloat("_CrackGlow", 0.3f); kit.rootBark.SetColor("_CrackColor", Hex("7a1a22")); kit.rootBark.SetVector("_CrackPulse", heavy);
            kit.rootKnot = Toon("2e1636", "4a2156", "6b2d78", "9c3c9e"); kit.rootKnot.SetFloat("_CrackGlow", 0.8f); kit.rootKnot.SetColor("_CrackColor", Hex("9c3c9e")); kit.rootKnot.SetColor("_Emission", Hex("4a2156") * 0.35f);
            kit.rootMass = Toon("0b1a12", "0b1a12", "1c1924", "1c1924"); kit.rootMass.SetFloat("_CrackGlow", 0.3f); kit.rootMass.SetColor("_CrackColor", Hex("4a2156"));
            // Bosque Hundido M3 (design/zonas/bosque-hundido-m3.md): dormant roots are not corruption — grey bark, amber
            // veins barely alight, a slow breath; awake they warm up and glow. The root plug is old dark wood.
            var breath = new Vector4(0.6f, 0.7f, 6f, 0f);
            kit.dormant = Toon("26232c", "3f3b45", "5f5a5c", "837b75", 0.15f); kit.dormant.SetFloat("_CrackGlow", 0.22f); kit.dormant.SetColor("_CrackColor", Hex("d97a3e")); kit.dormant.SetVector("_CrackPulse", breath);
            kit.dormantVein = Toon("3f3b45", "5a3d2b", "8a4a2a", "d97a3e"); kit.dormantVein.SetFloat("_CrackGlow", 0.3f); kit.dormantVein.SetColor("_CrackColor", Hex("d97a3e")); kit.dormantVein.SetVector("_CrackPulse", breath);
            kit.awake = Toon("3a2921", "5a3d2b", "8a6a4a", "c9a36a", 0.35f); kit.awake.SetFloat("_CrackGlow", 0.7f); kit.awake.SetColor("_CrackColor", Hex("f5b45c")); kit.awake.SetColor("_Emission", Hex("8a4a2a") * 0.25f);
            kit.plugWood = Toon("1b120e", "2a1d16", "3a2921", "5a3d2b"); kit.plugWood.SetFloat("_CrackGlow", 0.18f); kit.plugWood.SetColor("_CrackColor", Hex("4a2156")); kit.plugWood.SetVector("_CrackPulse", breath);
            foreach (var m in new[] { kit.root, kit.rootDeep, kit.rootKnot, kit.rootMass, kit.rootDeepKnot, kit.rootBark, kit.water, kit.waterMurk, kit.waterSheen, kit.deadRoot, kit.crackSeam, kit.band, kit.dormant, kit.dormantVein, kit.awake, kit.plugWood }) m.SetFloat("_CorruptImmune", 1);
            kit.altar.SetColor("_Emission", Hex("f5b45c") * 0.8f);
            kit.moon.SetColor("_Emission", Hex("9fb4e8") * 0.9f); kit.moon.SetFloat("_NoOutline", 1f); kit.moon.SetFloat("_CorruptImmune", 1f);
            kit.save.SetColor("_Emission", Hex("22a6a6") * 0.5f);
            foreach (var m in new[] { kit.crust, kit.deep, kit.thorn, kit.altar, kit.save }) m.SetFloat("_CorruptImmune", 1);
            kit.grass = new Material(grassShader);
            kit.grass.SetColor("_ColDeep", Hex("1b2a24")); kit.grass.SetColor("_ColDark", Hex("1d4a2c"));
            kit.grass.SetColor("_ColMid", Hex("2b6b35")); kit.grass.SetColor("_ColLight", Hex("3e8c3a")); kit.grass.SetColor("_ColTip", Hex("5ea83f"));
            kit.shaft = new Material(lightShader);
            kit.shaft.SetColor("_Color", Hex("d4e3a0").linear); kit.shaft.SetFloat("_Intensity", 0.07f);
            // rooms without the light flag still get a couple of faint shafts from their opening
            kit.shaftDim = new Material(kit.shaft); kit.shaftDim.SetFloat("_Intensity", 0.035f);
            kit.mote = new Material(lightShader);
            kit.mote.SetColor("_Color", Hex("d4e3a0").linear); kit.mote.SetFloat("_Intensity", 0.9f);
            kit.mote.SetColor("_Color", Hex("c8f07a").linear); kit.mote.SetFloat("_Intensity", 1.2f);
            kit.mote.SetFloat("_Mote", 1f); kit.mote.SetFloat("_MoteSize", 0.13f); kit.mote.SetFloat("_Drift", 0.9f);
            // a relic's light grows from its own shape and breathes slowly (luces-emisor; luz-zonas.json "relic")
            relicHalo = EmitterLight.Material(new Material(lightShader), "f5b45c", EmitterLight.Def("relic"));
            kit.fog = new Material(lightShader);
            kit.fog.SetColor("_Color", Hex("9fd8c8").linear); kit.fog.SetFloat("_Intensity", 0.09f); kit.fog.SetFloat("_Mote", 2f);
            kit.drip = new Material(lightShader);
            kit.drip.SetColor("_Color", Hex("c9fff0").linear); kit.drip.SetFloat("_Intensity", 0.8f); kit.drip.SetFloat("_Mote", 2f);
            foreach (var m in models) if (m != null) kit.models[m.name.Replace(".obj", "")] = m;
            kit.leafFall = new Material(lightShader);
            kit.leafFall.SetFloat("_Mote", 3f); kit.leafFall.SetFloat("_MoteSize", 0.16f);
            kit.leafFall.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); kit.leafFall.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            kit.leafFall.renderQueue = 3000;
            kit.waterfall = new Material(lightShader);
            kit.waterfall.SetFloat("_Intensity", 0.22f);
            kit.waterfall.SetFloat("_ShaftStill", 1f); // a waterfall in shaft mode: no sway, dust or parallax (ShaftLife)
        }

        // The look of a zone: its biome's materials (built once), haze, opening and falling leaves.
        void ApplyBiome(string id)
        {
            if (string.IsNullOrEmpty(id)) id = "grieta";
            if (Fx != null && Fx.Materials.MaterialIdFor(id) != Fx.ZoneMaterial) Fx.SetBiome(id);
            if (kit.biome != null && kit.biome.id == id) return;
            if (!biomes.TryGetValue(id, out var b))
            {
                var file = biomeFiles == null ? null : Array.Find(biomeFiles, f => f != null && f.name == id);
                if (file == null) { Debug.LogWarning("[Zone] no biome " + id); return; }
                var def = JsonUtility.FromJson<BiomeDef>(file.text);
                var missing = def.MissingSlots();
                if (missing.Count > 0) Debug.LogWarning($"[Zone] biome {id} lacks slots: {string.Join(",", missing)}");
                var mats = new Dictionary<string, Material>();
                foreach (var bm in def.materials)
                {
                    var c = bm.colors.Length >= 4 ? bm.colors : new[] { "26232c", "3f3b45", "5f5a5c", "837b75" };
                    var m = Toon(c[0], c[1], c[2], c[3], bm.moss);
                    var mask = bm.mask switch { "leaf" => leafMask, "bush" => bushMask, "grass" => grassMask, "flower" => flowerMask, _ => null };
                    if (mask != null) { m.SetTexture("_MainTex", mask); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cull", 0f); }
                    if (!string.IsNullOrEmpty(bm.emission)) m.SetColor("_Emission", Hex(bm.emission) * bm.emissionK);
                    if (bm.sway > 0f) m.SetFloat("_Sway", bm.sway);
                    if (bm.current > 0f) m.SetFloat("_Current", bm.current);
                    if (bm.noOutline) m.SetFloat("_NoOutline", 1f);
                    if (bm.rim > 0f) m.SetFloat("_Rim", bm.rim);
                    if (bm.iris > 0f)
                    {
                        m.SetFloat("_Iris", bm.iris);
                        if (bm.irisColors.Length >= 3) { m.SetColor("_IrisA", Hex(bm.irisColors[0])); m.SetColor("_IrisB", Hex(bm.irisColors[1])); m.SetColor("_IrisC", Hex(bm.irisColors[2])); }
                    }
                    // depth bands keep one hue family: moss is the ramp's own lighter steps, not the global green
                    if (!string.IsNullOrEmpty(bm.band))
                    { m.SetColor("_MossShadow", Hex(c[1])); m.SetColor("_MossMid", Hex(c[2])); m.SetColor("_MossLight", Hex(c[3])); }
                    mats[bm.name] = m;
                }
                b = (def, mats);
                biomes[id] = b;
            }
            kit.biome = b.def; kit.mats = b.mats;
            // Rock, grass, key light and sky of the biome; a biome that does not set them gets the cave's.
            var bd = b.def;
            Ramp(kit.rock, bd.rock, CaveRock, bd.rockMoss >= 0f ? bd.rockMoss : 0.32f);
            Ramp(kit.rockFront, bd.rockFront.Length >= 4 ? bd.rockFront : bd.rock, CaveRock, bd.rockMoss >= 0f ? bd.rockMoss : 0.45f);
            Ramp(kit.rockBack, bd.rockBack, CaveBack, bd.rockMoss >= 0f ? Mathf.Min(0.05f, bd.rockMoss) : 0.05f);
            Ramp(kit.sky, bd.sky, bd.rockBack.Length >= 4 ? bd.rockBack : CaveBack, 0f);
            RockDark(kit.rockDark, bd);
            var gc = bd.grass.Length >= 5 ? bd.grass : CaveGrass;
            kit.grass.SetColor("_ColDeep", Hex(gc[0])); kit.grass.SetColor("_ColDark", Hex(gc[1]));
            kit.grass.SetColor("_ColMid", Hex(gc[2])); kit.grass.SetColor("_ColLight", Hex(gc[3])); kit.grass.SetColor("_ColTip", Hex(gc[4]));
            if (sun != null) { sun.color = Hex(bd.sun); sun.intensity = bd.sunIntensity; }
            var mc = bd.moss.Length >= 3 ? bd.moss : CaveMoss;
            foreach (var m in new List<Material>(b.mats.Values) { kit.rock, kit.rockFront, kit.rockBack })
            { m.SetColor("_MossShadow", Hex(mc[0])); m.SetColor("_MossMid", Hex(mc[1])); m.SetColor("_MossLight", Hex(mc[2])); }
            Shader.SetGlobalVector("_NucleoFogColor", Hex(b.def.fog).linear);
            // behind the play plane (from the start of the haze) every pixel takes the biome's band family
            Nucleo.Rendering.NucleoPalette.PushBackPalette(b.def.backPalette, PlaneDistance + BackPaletteFrom, 0.004f, b.def.backVignetteCut);
            kit.opening.SetColor("_Color", Hex(b.def.opening).linear); kit.opening.SetFloat("_Intensity", b.def.openingIntensity);
            Shader.SetGlobalVector("_NucleoOpeningColor", Hex(b.def.opening).linear); // haze and rim light toward the opening
            kit.leafFall.SetColor("_Color", Hex(b.def.leaf).linear);
            kit.mote.SetColor("_Color", Hex(string.IsNullOrEmpty(bd.motes) ? DefaultMotes : bd.motes).linear); // BiomeDef.motes
            // each zone's own fog banks and vines (salas-flojas): the cave's teal and green only where they belong
            kit.fog.SetColor("_Color", Hex(string.IsNullOrEmpty(bd.fogBank) ? DefaultFogBank : bd.fogBank).linear);
            Ramp(kit.plants, bd.vine, CaveVine, 0f);
            kit.waterfall.SetColor("_Color", Hex(b.def.water).linear);
            // light shafts in the biome's own colour (the Lagos' crystals), else the cave's
            var rays = string.IsNullOrEmpty(b.def.rays) ? DefaultRays : b.def.rays;
            float raysK = string.IsNullOrEmpty(b.def.rays) ? DefaultRaysIntensity : b.def.raysIntensity;
            kit.shaft.SetColor("_Color", Hex(rays).linear); kit.shaft.SetFloat("_Intensity", raysK);
            if (kit.shaftDim != null) { kit.shaftDim.SetColor("_Color", Hex(rays).linear); kit.shaftDim.SetFloat("_Intensity", raysK * 0.5f); }
        }

        /// <summary>The cave's fireflies (biomes without their own <c>motes</c>).</summary>
        const string DefaultMotes = "c8f07a";
        /// <summary>The cave's fog banks and vine strands (biomes without their own <c>fogBank</c>, <c>vine</c>).</summary>
        const string DefaultFogBank = "9fd8c8";
        static readonly string[] CaveVine = { "1d4a2c", "2b6b35", "3e8c3a", "8ac74b" };

        /// <summary>The cave's light shafts (biomes without their own <c>rays</c>).</summary>
        const string DefaultRays = "d4e3a0";
        const float DefaultRaysIntensity = 0.07f;

        static readonly string[] DarkProps = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh", "_MossShadow", "_MossMid", "_MossLight", "_StoneShadow", "_StoneMid", "_StoneLight" };
        Color[] rockDarkDefault;

        // The dark rock under floating platforms (RoomSupports) and banks: the biome's rockDark ramp, its moss and its
        // embedded stones in the same family (the default warm-grey stones read as pink in a cold zone); the game's own
        // colours for a biome that sets none.
        void RockDark(Material m, BiomeDef bd)
        {
            if (m == null) return;
            if (rockDarkDefault == null) { rockDarkDefault = new Color[DarkProps.Length]; for (int i = 0; i < DarkProps.Length; i++) rockDarkDefault[i] = m.GetColor(DarkProps[i]); }
            var r = bd.rockDark;
            bool own = r != null && r.Length >= 4;
            var mo = bd.moss != null && bd.moss.Length >= 3 ? bd.moss : null;
            for (int i = 0; i < DarkProps.Length; i++)
            {
                if (!own) { m.SetColor(DarkProps[i], rockDarkDefault[i]); continue; }
                string hex = i < 4 ? r[i] : i < 7 ? (mo != null ? mo[i - 4] : r[i - 3]) : r[i - 7];
                m.SetColor(DarkProps[i], Hex(hex));
            }
        }

        static readonly string[] CaveRock = { "0b1a12", "1b2a24", "2f4438", "4f6b52" }, CaveBack = { "0a1f22", "0f2b2e", "17434a", "1f5f63" },
            CaveGrass = { "1b2a24", "1d4a2c", "2b6b35", "3e8c3a", "5ea83f" }, CaveMoss = { "1d4a2c", "2b6b35", "3e8c3a" };

        // Recolours a toon material in place from a biome ramp (or the fallback when the biome sets none).
        static void Ramp(Material m, string[] ramp, string[] fallback, float moss)
        {
            if (m == null) return;
            var c = ramp != null && ramp.Length >= 4 ? ramp : fallback;
            m.SetColor("_ColShadow", Hex(c[0])); m.SetColor("_ColMid", Hex(c[1])); m.SetColor("_ColLight", Hex(c[2])); m.SetColor("_ColHigh", Hex(c[3]));
            m.SetFloat("_MossAmount", moss);
        }

        // ------------------------------------------------------------------ rooms
        /// <summary>Loads a room; arrive through <paramref name="door"/>, or stand at <paramref name="feet"/> (room space).</summary>
        // Music and ambience for a room: the zone theme, the boss theme while a boss lives, water where there is water.
        void RoomAudio(RoomDef def)
        {
            var a = Nucleo.Audio.NucleoAudio.Current;
            if (a == null) return;
            var bio = kit.biome;
            bool village = bio != null && !string.IsNullOrEmpty(bio.ambience);
            a.SetAmbience(village ? bio.ambience : "cave_drone", village ? 0.5f : 0.8f, 2f);
            bool water = System.Array.Exists(def.grid, r => r.IndexOfAny(new[] { 'w', '~', '{', '^', '<', '>' }) >= 0);
            bool corrupt = System.Array.Exists(def.grid, r => r.IndexOfAny(new[] { 'c', 'D', 'N', 'n' }) >= 0);
            bool camp = System.Array.Exists(def.grid, r => r.IndexOf('A') >= 0); // the friend's camp fire
            corruptBed = !camp && !water && corrupt;
            corruptBedAt = 0f;
            bossMusic?.Reset(); // a new room: any fight left behind is over for the music
            if (camp) a.SetAmbience2(a.Mix.campBed, a.Mix.campBedVolume, 1.5f);
            else if (water) a.SetAmbience2("water_flow", 0.5f, 1.5f); // mezcla.md 5.2: 0.7 -> 0.5 (second bed <= -35)
            else if (corrupt) a.SetAmbience2("corruption_hum", a.Mix.CorruptionVolume(NearestCorruption()), 1.5f);
            else a.SetAmbience2(null, 0f, 1.5f);
            if (!(def.boss && !state.Flag(def.id + ":boss"))) a.SetMusic(LivingMusic(a, def, a.Mix.ZoneMusicFor(zone.biome, def.id, bio?.music)), a.Mix.zoneMusicFade); // audio-mix.json zoneMusic (zoneMusicCured once cured)
        }

        void LoadRoom(string id, string door, Vector2? feet, bool storySet = false)
        {
            Shader.SetGlobalFloat("_NucleoStoryDrain", 0f); // a vignette's grey never outlives its room
            ExpedicionBeforeRoom(FindRoom(id, false)); // -nucleoSinEnemigos: a boss room starts beaten (ZoneGame.Expedicion.cs)
            // An old save made at an altar that has since moved into a rest room of its own (decision 2026-12-03, G4 -> G13,
            // B4 -> B13): wake in that rest room, at its altar (QA placements keep the exact room).
            if (feet.HasValue && !Arg("-nucleoAt") && !Arg("-nucleoFeet"))
            {
                string wake = RestRooms.WakeRoom(FindRoom(id, false));
                if (wake != id && FindRoom(wake, false) != null)
                {
                    Debug.Log($"[Zone] no altar in {id}: waking in its rest room {wake}");
                    if (state.saveRoom == id) state.saveRoom = wake;
                    id = wake;
                }
            }
            var def = FindRoom(id) ?? zone.rooms[0];
            // the friend's camp is set up once the golem has left G1 the first time (prologo-escena.md, "Para programación")
            if (!storySet) Nucleo.Gameplay.Camp.OnRoomEntered(state, def.id);
            if (!storySet) Orin.OnRoomEntered(state, def.id); // back at the camp after his first words: he can say his name
            enteredBy = door;
            groundTrail.Clear(); amberChunk = null; // the old chunk goes with the old room
            // Off at once (Destroy waits for the end of the frame): the old room's colliders must not catch anything of the new one.
            if (room != null) { room.gameObject.SetActive(false); Destroy(room.gameObject); unloadAfterFrame = frames + 1; }
            BossStageReset(); // docs/enemigos.md "Entrada, muerte y barreras": no intro, no death beat, no barriers carried over
            combo.Reset();
            relics.Clear(); // children of the old room
            if (guardian != null) Destroy(guardian.gameObject);
            guardian = null;
            ZoneLight.SetOverride(null, 0f); // a boss room's own light (El Capataz's cooled forge) goes with the room
            ApplyBiome(zone.biome);
            // a room scene may add colours to the background palette (N3's heart, arte-final); every room pushes its own
            if (kit.biome != null) Nucleo.Rendering.NucleoPalette.PushBackPalette(kit.biome.BackPaletteFor(def.scene), PlaneDistance + BackPaletteFrom, 0.004f, kit.biome.backVignetteCut);
            room = new GameObject("Room_" + def.id).AddComponent<RoomView>();
            camp.OnRoom(); // a new visit: the count of camp conversations starts again
            LivingBeforeBuild(def, storySet); // mundo-vivo.md A: corrupt / clean stage / alive, before it is marked visited
            room.Build(def, kit, state);
            UnderwaterRoom(); // bajo-agua: this room's bubbles, silt, specks and caustics
            // the giant's heart (N3, arte-final): its bright pixels keep their own colours, spared the zone light's grading
            var hd = room.HeartDepth;
            Shader.SetGlobalVector("_NucleoHeroGlow", hd.y > 0f ? new Vector4(PlaneDistance + hd.x, PlaneDistance + hd.y, 1f, HeroGlowLum) : Vector4.zero);
            LivingAfterBuild();
            camp.RefreshCarried(state, kit, giantVisual != null ? giantVisual.transform : null);
            if (!storySet) state.Visit(def.id);
            RoomAudio(def);
            FinalRoomEntered(storySet);
            var hints = loadout?.Modifiers().secretHintRadius ?? 0f;
            if (hints > 0f)
                foreach (var e in room.Entities)
                    if (e is AltarEntity && !state.Flag(e.Id) && e.gameObject.activeSelf)
                        room.AddFireflyCluster(new Vector3(e.Cells.center.x, e.Cells.center.y + 1.5f, 0f), Mathf.RoundToInt(hints * 3f), 2.2f);
            // Relics not taken yet stay where they appeared: on an altar that shows, in front of a healed node.
            foreach (var e in room.Entities)
            {
                if (!e.gameObject.activeSelf) continue;
                if (e is AltarEntity al) SpawnRelics(def, al.RelicPoint, al.RelicPoint, false);
                else if (e is NodeEntity nd && nd.IsHealed) SpawnRelics(def, nd.RelicPoint, nd.RelicPoint, false);
            }
            roomTitleT = 2.5f;
            Debug.Log($"[Zone] room {def.id} keys={string.Join(",", state.keys)} t={Time.time - t0:F2}");

            Vector2 p;
            if (feet.HasValue)
            {
                // A save is always made resting at an altar: wake up at the nearest altar of the room as it is now, not at the
                // raw saved point (a room that has since grown by a few rows would leave an old save inside rock or in mid-air).
                p = feet.Value;
                SaveEntity nearest = null; float best = float.MaxValue;
                foreach (var e in room.Entities)
                    if (e is SaveEntity se) { float d = ((Vector2)se.WorldBounds.center - feet.Value).sqrMagnitude; if (d < best) { best = d; nearest = se; } }
                if (nearest != null && !Arg("-nucleoAt") && !Arg("-nucleoFeet")) p = new Vector2(nearest.SeatX, nearest.WorldBounds.min.y); // QA placements: exactly there
            }
            else if (door != null) p = room.Grid.ArrivalPoint(door[0], giant.BodySize.x * 0.5f);
            else
            {
                var start = room.Grid.Cells(c => c == 'P');
                p = start.Count > 0 ? new Vector2(start[0].x + 1f, start[0].y) : room.Grid.ArrivalPoint(def.exits[0].door[0], 0.65f);
            }
            char side = door != null ? room.Grid.DoorSide(door[0]) : '?';
            giant.transform.position = new Vector3(p.x, p.y, 0f);
            giant.ResetWater(giant.transform.position);
            if (side != 'B' && side != 'T') groundTrail.Add((Time.time - 1f, giant.transform.position)); // the arrival: a safe spot
            giant.Motor.Velocity = side == 'B' ? new Vector2(0f, 6f) : Vector2.zero;
            if (side == 'L') giant.Motor.Velocity = new Vector2(2f, 0f);
            if (side == 'R') giant.Motor.Velocity = new Vector2(-2f, 0f);
            Physics.SyncTransforms();
            exitCooldown = 0.4f;

            // Corruption of this room: off when everything corrupted in it has been cleaned.
            field.ResetField();
            bool anyLeft = false;
            foreach (var e in room.Entities)
                if ("cDNXwnaf".IndexOf(e.Kind) >= 0 && e.gameObject.activeSelf && !state.Flag(e.Id)) anyLeft = true;
            if (def.boss && !state.Flag(def.id + ":boss")) anyLeft = true;
            field.Center = room.CorruptCenter;
            field.Radius = anyLeft ? room.CorruptRadius : 0.001f;
            field.Apply(Time.time);

            if (def.boss && !state.Flag(def.id + ":boss"))
            {
                var spawn = room.Grid.Cells(c => c == 'B');
                if (spawn.Count > 0)
                {
                    var gs = Toon("1a0d1f", "2e1636", "4a2156", "6b2d78", 0.1f);
                    var gd = Toon("1a0d1f", "1a0d1f", "2e1636", "4a2156", 0.1f);
                    var warn = Toon("9c3c9e", "d055c9", "f29be6", "ffd6f7"); warn.SetFloat("_CorruptImmune", 1); warn.SetColor("_Emission", Hex("d055c9") * 0.6f);
                    if (zone.biome == "bosque")
                    {
                        // Floating ledges of the arena (rock with air below, above the floor): where the doe leaps.
                        var ledges = new List<Rect>();
                        var g = room.Grid;
                        for (int y = spawn[0].y + 2; y < g.H - 1; y++)
                            for (int x = 1; x < g.W - 1; x++)
                            {
                                if (g.At(x, y) != '#' || g.At(x, y - 1) == '#' || g.At(x - 1, y) == '#') continue;
                                int x1 = x; while (x1 < g.W - 1 && g.At(x1, y) == '#' && g.At(x1, y - 1) != '#') x1++;
                                if (x1 - x >= 3) ledges.Add(new Rect(x, y, x1 - x, 1f));
                                x = x1;
                            }
                        var doe = new GameObject("ForestGuardian").AddComponent<ForestGuardian>();
                        doe.transform.position = new Vector3(spawn[0].x + 0.5f, spawn[0].y, 0f);
                        doe.Build(this, gs, gd, kit.crust, warn, Toon("2a2418", "4a3d26", "6e5c3a", "8f7a4e", 0.6f),
                            spawn[0].y, 1f, g.W - 1f, ledges.ToArray(), Toon("8a4a2a", "d08a4a", "f5b45c", "ffe0a0"), forestGuardianTuning,
                            SetaGlow("0b2e30", "14504c", "1b7d76", "249088", 0.5f), SetaGlow("0b2e30", "123f3d", "1a6e68", "3fa89e", 0.35f), Glowing(kit.altar, "a6eedf", 0.5f), SetaSoil());
                        guardian = doe;
                    }
                    else if (zone.biome == "lagos" && SpawnSerpent(spawn[0]) is CrystalSerpent serpent)
                    {
                        guardian = serpent; // L8: the Crystal Serpent (docs/enemigos.md, "Serpiente de cristal")
                    }
                    else if (zone.biome == "hornos" && SpawnForeman(spawn[0]) is ForemanBoss foreman)
                    {
                        guardian = foreman; // F6: El Capataz (docs/enemigos.md, "El Capataz")
                    }
                    else if (zone.biome == "ruinas" && SpawnWarden(spawn[0]) is WardenBoss warden)
                    {
                        guardian = warden; // R9: El Último Centinela (docs/enemigos.md, "El Último Centinela")
                    }
                    else if (zone.biome == "nucleo" && SpawnShadow(spawn[0]) is ShadowBoss shadow)
                    {
                        guardian = shadow; // N2: La Sombra del núcleo, the final boss (docs/enemigos.md, "La Sombra del núcleo")
                    }
                    else if (zone.biome == "aguas" && SpawnDrowned(spawn[0]) is DrownedBoss drowned)
                    {
                        guardian = drowned; // M3: El Ahogado (docs/enemigos.md, "El Ahogado")
                    }
                    else
                    {
                        guardian = SpawnGolemGuardian(spawn[0], gs, gd, warn);
                    }
                }
            }
            else if (def.boss && zone.biome != "bosque")
            {
                // Beaten before: the guardian kneels where it rose, purified and without collision (as after the fight).
                var spawn = room.Grid.Cells(c => c == 'B');
                if (spawn.Count > 0 && zone.biome == "lagos" && SpawnSerpent(spawn[0]) is CrystalSerpent sunk)
                {
                    sunk.MakeCorpse(); // beaten before: its spine lies on the lake bottom, purified
                    guardian = sunk;
                }
                else if (spawn.Count > 0 && zone.biome == "hornos" && SpawnForeman(spawn[0]) is ForemanBoss cold)
                {
                    cold.MakeCorpse(); // beaten before: he lies cold where he fell, the forge's light warm and quiet
                    guardian = cold;
                }
                else if (spawn.Count > 0 && zone.biome == "ruinas" && SpawnWarden(spawn[0]) is WardenBoss kneeling)
                {
                    kneeling.MakeCorpse(); // beaten before: he kneels where he fell, a statue, his runes out
                    guardian = kneeling;
                }
                else if (spawn.Count > 0 && zone.biome == "nucleo" && SpawnShadow(spawn[0]) is ShadowBoss gone)
                {
                    gone.MakeCorpse(); // beaten before: nothing is left of the shadow, its light went into the core
                    guardian = gone;
                }
                else if (spawn.Count > 0 && zone.biome == "aguas" && SpawnDrowned(spawn[0]) is DrownedBoss calm)
                {
                    calm.MakeCorpse(); // beaten before: it rests half sunk in the grate, purified; the water light calm
                    guardian = calm;
                }
                else if (spawn.Count > 0)
                {
                    var golem = SpawnGolemGuardian(spawn[0], Toon("1a0d1f", "2e1636", "4a2156", "6b2d78", 0.1f), Toon("1a0d1f", "1a0d1f", "2e1636", "4a2156", 0.1f), null);
                    golem.MakeCorpse();
                    guardian = golem;
                }
            }
            BuildBarriers(def); // every exit of a boss room, open until the fight engages
            // The prologue's scripted scenes (the cell, the streets, the edge of the crack).
            sceneLock = false;
            giant.InputLocked = talking != null;
            camPos = CameraTarget(); camVel = Vector3.zero;
            rig.Position = camPos;
            SpawnAmberChunk();
            if (!storySet) Save();
        }

        // The drowned arena of the serpent, read from the room (water, open water, banks and islets).
        CrystalSerpent SpawnSerpent(Vector2Int spawn)
        {
            var g = room.Grid;
            var arena = SerpentArena.FromGrid(g.At, g.W, g.H, SolidCell);
            if (arena == null) return null;
            var s = new GameObject("CrystalSerpent").AddComponent<CrystalSerpent>();
            s.Build(this, serpentTuning, arena, kit.models, new Vector2(spawn.x + 0.5f, spawn.y), p => SolidCell(g.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))));
            return s;
        }

        // The forge's foreman: he stands on the floor under 'B'; the arena is the room between its side walls.
        ForemanBoss SpawnForeman(Vector2Int spawn)
        {
            if (capatazModel == null) return null;
            var g = room.Grid;
            float x = spawn.x + 0.5f, y = spawn.y;
            float lo = x, hi = x;
            while (lo > 0f && !SolidCell(g.At(Mathf.FloorToInt(lo) - 1, spawn.y))) lo -= 1f;
            while (hi < g.W && !SolidCell(g.At(Mathf.FloorToInt(hi) + 1, spawn.y))) hi += 1f;
            float aMin = Mathf.Max(1f, Mathf.Floor(lo)), aMax = Mathf.Min(g.W - 1f, Mathf.Floor(hi) + 1f);
            // The crucibles (salas-repetitivas.md P10, jefes-mecanicas.md F6): the basins sunk in the floor at each side. He
            // keeps to the floor between them, unless his charge runs him into a full one (he burns); the golem can be
            // pushed in.
            var basins = new List<(float x0, float x1)>();
            foreach (var gap in ArenaFloor.Gaps(cx => SolidCell(g.At(cx, spawn.y - 1)), (int)aMin, (int)aMax - 1))
                basins.Add((gap.x0, gap.x1));
            float fMin = aMin, fMax = aMax;
            if (basins.Count >= 2) { fMin = basins[0].x1; fMax = basins[^1].x0; }
            var f = new GameObject("Capataz").AddComponent<ForemanBoss>();
            f.Build(this, foremanTuning, capatazModel, kit.models, new Vector2(x, y), fMin, fMax, CeilingAbove,
                ZoneLight.Load()?.LightFor(zone.biome));
            f.SetCrucibles(basins, aMin, aMax);
            f.SetRoom(SurfaceBelow);
            return f;
        }

        // The temple's last warden: he stands on the floor under 'B' and walks only on the floor that holds him (R9's pit
        // stays out of his reach); his beam runs on to the room's side walls.
        WardenBoss SpawnWarden(Vector2Int spawn)
        {
            if (centinelaJefeModel == null) return null;
            var g = room.Grid;
            int y = spawn.y;
            int lo = spawn.x, hi = spawn.x;
            while (lo > 1 && !SolidCell(g.At(lo - 1, y)) && SolidCell(g.At(lo - 1, y - 1))) lo--;
            while (hi < g.W - 2 && !SolidCell(g.At(hi + 1, y)) && SolidCell(g.At(hi + 1, y - 1))) hi++;
            int wlo = spawn.x, whi = spawn.x;
            while (wlo > 0 && !SolidCell(g.At(wlo - 1, y))) wlo--;
            while (whi < g.W - 1 && !SolidCell(g.At(whi + 1, y))) whi++;
            var w = new GameObject("UltimoCentinela").AddComponent<WardenBoss>();
            w.Build(this, wardenTuning, centinelaJefeModel, kit.models, new Vector2(spawn.x + 0.5f, y), lo, hi + 1f, wlo, whi + 1f);
            return w;
        }

        // The final boss: it stands on the floor under 'B'; the arena is the room between its side walls; its light flows,
        // when it dissolves, to the door of the core (the exit to N3, the room's right door).
        ShadowBoss SpawnShadow(Vector2Int spawn)
        {
            if (golemModel == null) return null;
            var g = room.Grid;
            float x = spawn.x + 0.5f, y = spawn.y;
            float lo = x, hi = x;
            while (lo > 1f && !SolidCell(g.At(Mathf.FloorToInt(lo) - 1, spawn.y))) lo -= 1f;
            while (hi < g.W - 1f && !SolidCell(g.At(Mathf.FloorToInt(hi) + 1, spawn.y))) hi += 1f;
            float door = g.W - 1f;
            foreach (var e in room.Def.exits)
                if (e.to != null && e.to.StartsWith("N3"))
                {
                    var cells = g.Cells(c => c == e.door[0]);
                    if (cells.Count > 0) door = RoomGrid.Bounds(cells).center.x;
                }
            var s = new GameObject("Sombra").AddComponent<ShadowBoss>();
            float aMin = Mathf.Max(1f, Mathf.Floor(lo)), aMax = Mathf.Min(g.W - 1f, Mathf.Floor(hi) + 1f);
            s.Build(this, shadowTuning, golemModel, kit.models, new Vector2(x, y), aMin, aMax, door);
            s.Track = heroAbilities; // la copia (jefes-mecanicas.md N2): what the golem used, kept across retries
            // The core's slabs (salas-repetitivas.md P10): the pit in the arena's floor under the three slabs the Shadow
            // breaks (tools/design/salas_nucleo.py N2). The run of air nearest the spawn.
            var pits = ArenaFloor.Gaps(cx => SolidCell(g.At(cx, spawn.y - 1)), (int)aMin, (int)aMax - 1);
            if (pits.Count > 0)
            {
                var pit = pits[0];
                foreach (var p in pits) if (Mathf.Abs((p.x0 + p.x1) * 0.5f - x) < Mathf.Abs((pit.x0 + pit.x1) * 0.5f - x)) pit = p;
                s.SetPit(pit.x0, pit.x1);
            }
            return s;
        }

        // The drowned one: it crouches on the grate under 'B'; the arena is the room between its side walls, the pit the
        // run of water cells under the floor below it (tools/design/salas_aguas.py, M3).
        DrownedBoss SpawnDrowned(Vector2Int spawn)
        {
            if (ahogadoModel == null) return null;
            var g = room.Grid;
            float x = spawn.x + 0.5f, y = spawn.y;
            float lo = x, hi = x;
            while (lo > 0f && !SolidCell(g.At(Mathf.FloorToInt(lo) - 1, spawn.y))) lo -= 1f;
            while (hi < g.W && !SolidCell(g.At(Mathf.FloorToInt(hi) + 1, spawn.y))) hi += 1f;
            float pitLo = x - 4f, pitHi = x + 4f;
            for (int py = spawn.y - 1; py >= 0; py--)
            {
                if (g.At(spawn.x, py) != '~') continue;
                int a = spawn.x, b = spawn.x;
                while (g.At(a - 1, py) == '~') a--;
                while (g.At(b + 1, py) == '~') b++;
                pitLo = a; pitHi = b + 1f;
                break;
            }
            var d = new GameObject("Ahogado").AddComponent<DrownedBoss>();
            d.Build(this, drownedTuning, ahogadoModel, tentaculoModel, kit.models, new Vector2(x, y), Mathf.Max(1f, Mathf.Floor(lo)), Mathf.Min(g.W - 1f, Mathf.Floor(hi) + 1f),
                pitLo, pitHi, ZoneLight.Load()?.LightFor(zone.biome));
            return d;
        }

        // G11's rubble blocks (design/combate/jefes-mecanicas.md): lighter stone than the walls, mossy top, rim light, so
        // they read as ground to stand on against the dark arena.
        Material RubbleStone()
        {
            var m = Toon("2c2934", "524c5c", "7d7684", "aca394", 0.6f);
            m.SetFloat("_Rim", 0.8f); m.SetFloat("_CorruptImmune", 1);
            return m;
        }

        // B10's arena mushrooms: the living 'm' mushroom's teal, with a strong own glow so the forest's warm light and
        // the palette snap keep it turquoise.
        Material SetaGlow(string shadow, string mid, string light, string high, float glow)
        {
            var m = Toon(shadow, mid, light, high);
            m.SetFloat("_CorruptImmune", 1); m.SetColor("_Emission", Hex("23b3a6") * glow);
            return m;
        }

        // B10's sprouting bulge: dark soil lit by the teal glow of the mushroom coming up.
        Material SetaSoil()
        {
            var m = Toon("1b2a26", "2c4a40", "3f6e5e", "6fb3a0", 0.3f);
            m.SetFloat("_CorruptImmune", 1); m.SetColor("_Emission", Hex("2fc4b8") * 0.8f);
            return m;
        }

        // A copy that keeps its own glow whatever the zone light and corruption do (B10's arena mushrooms).
        static Material Glowing(Material m, string glow, float k)
        {
            var c = Immune(m); if (c == null) return null;
            c.SetColor("_Emission", NucleoPalette.Hex(glow) * k);
            return c;
        }

        // A copy of a material the room's corruption does not tint (the living things of a boss's own mechanic).
        static Material Immune(Material m)
        {
            if (m == null) return null;
            var c = new Material(m); c.SetFloat("_CorruptImmune", 1); return c;
        }

        Guardian SpawnGolemGuardian(Vector2Int spawn, Material stone, Material stoneDark, Material warn)
        {
            var golem = new GameObject("Guardian").AddComponent<Guardian>();
            golem.transform.position = new Vector3(spawn.x + 0.5f, spawn.y, 1.4f); // a step back: bent over (slam, core) his torso must not hide the hero in front
            // floor = the spawn cell's bottom (the feet); hazards land on the first solid cell under them
            // The doors' barrier areas: no cave-in block forms near them (design/combate/jefes-mecanicas.md, G11 rule 4).
            var doors = new List<(float, float)>();
            if (room.Def.exits != null)
                foreach (var e in room.Def.exits)
                {
                    if (string.IsNullOrEmpty(e.door)) continue;
                    var r = ArenaBarrier.AreaFor(room.Grid, e.door[0], out char side);
                    if (side != '?') doors.Add((r.xMin, r.xMax));
                }
            var crack = Toon("9c3c9e", "d055c9", "f29be6", "ffd6f7"); crack.SetFloat("_CorruptImmune", 1); crack.SetColor("_Emission", Hex("d055c9") * 1.1f);
            var coreGlow = Toon("6b2d78", "9c3c9e", "d055c9", "f29be6"); coreGlow.SetFloat("_CorruptImmune", 1); coreGlow.SetColor("_Emission", Hex("d055c9") * 1.0f);
            golem.Build(this, guardianTuning, golemModel, stone, stoneDark, kit.crust, warn ?? crack, spawn.y, 1f, room.Grid.W - 1f,
                SurfaceBelow, CeilingAbove, Toon("26232c", "3f3b45", "5f5a5c", "837b75", 0.4f), doors, crack, coreGlow, RubbleStone());
            return golem;
        }

        static bool SolidCell(char c) => c == '#' || "FcDkwMLnrtE".IndexOf(c) >= 0;

        /// <summary>Top of the first solid cell at or below <paramref name="y"/> in the column of <paramref name="x"/> (room metres).</summary>
        float SurfaceBelow(float x, float y)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = Mathf.FloorToInt(y); cy >= 0; cy--) if (SolidCell(g.At(cx, cy))) return cy + 1f;
            return 0f;
        }

        /// <summary>Bottom of the first solid cell above <paramref name="y"/> in the column of <paramref name="x"/> (room metres).</summary>
        float CeilingAbove(float x, float y)
        {
            var g = room.Grid; int cx = Mathf.FloorToInt(x);
            for (int cy = Mathf.FloorToInt(y); cy < g.H; cy++) if (SolidCell(g.At(cx, cy))) return cy;
            return g.H;
        }

        void CheckExits()
        {
            if (exitCooldown > 0f || finished) return;
            var g = room.Grid;
            Vector3 c = giant.transform.position + Vector3.up * 1.2f;
            char side = c.x < 0f ? 'L' : c.x > g.W ? 'R' : c.y > g.H ? 'T' : giant.transform.position.y < -0.5f ? 'B' : '?';
            if (side == '?') return;
            // the door on that side nearest to the giant
            string best = null; float bestD = float.MaxValue;
            foreach (var e in room.Def.exits)
            {
                if (g.DoorSide(e.door[0]) != side) continue;
                var r = RoomGrid.Bounds(g.Cells(ch => ch == e.door[0]));
                float d = Vector2.Distance(r.center, new Vector2(c.x, c.y));
                if (d < bestD) { bestD = d; best = e.door; }
            }
            if (best == null) return;
            var exit = Array.Find(room.Def.exits, x => x.door == best);
            if (exit.to != "FIN" && DemoEndAtExit(exit.to)) return; // the demo: a room it does not ship ends it (ZoneGame.Demo.cs)
            if (exit.to == "FIN" || FindRoom(exit.to, false) == null) { if (!finished) { finished = true; Say(Loc.T("say.to_be_continued"), 99f, true); Save(); } return; }
            if (edge != null) { if (exit.to == "G1") StartCoroutine(EdgeFall()); return; } // the prologue's edge: only down
            if (FinalExit()) return; // N3 with the altar awake: ending B instead of the next room
            StartCoroutine(Transition(exit.to, exit.toDoor));
        }

        /// <summary>Finds a room in any loaded zone; by default the zone that holds it becomes the current one.</summary>
        RoomDef FindRoom(string id, bool select = true)
        {
            foreach (var z in zones)
            {
                var r = z.Find(id);
                if (r == null) continue;
                if (select) zone = z;
                return r;
            }
            return null;
        }

        IEnumerator Transition(string to, string door)
        {
            exitCooldown = 1f;
            Sfx("door_transition", giant.transform.position, 0.6f);
            for (float t = 0; t < 0.12f; t += Time.deltaTime) { fade = t / 0.12f; yield return null; }
            fade = 1f;
            LoadRoom(to, door, null);
            for (float t = 0; t < 0.18f; t += Time.deltaTime) { fade = 1f - t / 0.18f; yield return null; }
            fade = 0f;
        }

        // ------------------------------------------------------------------ gameplay hooks
        /// <summary>
        /// Gives the keys of a room's altar or node (once each) with a message, and saves. Abilities are not given here:
        /// their relic appears at <paramref name="relicAt"/> (world), rising from <paramref name="relicFrom"/>, and the
        /// ability is granted only when the golem touches it (<see cref="TakeRelic"/>).
        /// </summary>
        public void GiveRoomKeys(RoomDef def, Vector3? relicAt = null, Vector3? relicFrom = null, string[] gives = null)
        {
            var lines = new List<string>();
            foreach (var k in gives ?? def.gives)
            {
                if (abilityCatalog.IsAbility(k)) continue;
                if (k == EndingRules.FinalKey) continue; // the final altar is chosen, not touched (ZoneGame.Final.cs)
                if (k == HeartStones.Key) { CollectHeartStone(giant.transform.position); continue; }
                if (loadout.Give(k))
                {
                    if (VetaLoadout.IsVetaKey(k, out var vid)) lines.Add(Loc.T("say.altar.veta", Loc.Or("veta." + vid + ".name", vetaCatalog.Find(vid)?.name ?? vid)));
                    else if (KeyName(k) is { } said) lines.Add(said);
                }
            }
            if (relicAt.HasValue) SpawnRelics(def, relicAt.Value, relicFrom ?? relicAt.Value, true);
            if (lines.Count > 0) { Say(string.Join("\n", lines), 5f); Sfx("altar_pickup", giant.transform.position); Nucleo.Audio.NucleoAudio.Current?.Duck(AltarDuckSeconds); }
            Debug.Log("[Zone] keys " + string.Join(",", state.keys));
            Save();
        }

        /// <summary>The golem takes a heart stone (piedras-de-corazon.md § 3): counts it, raises max health when it
        /// completes a heart (healing to the veta-adjusted maximum), and shows and sounds the notice. The caller saves.</summary>
        public void CollectHeartStone(Vector3 at)
        {
            var result = HeartStones.Collect(state, heartCfg);
            Debug.Log($"[Zone] heart stone {result} stones={state.heartStones} maxHealth={state.maxHealth} t={ShotClock:F2}");
            if (result == HeartStoneResult.Capped) return;
            bool heart = result == HeartStoneResult.Heart;
            if (heart && heartCfg.healOnHeart) state.health = loadout.MaxHealth;
            heartToast.Show(result, HeartStones.Loose(state.heartStones, heartCfg), heartCfg.fragmentsPerHeart, heartCfg.toastSeconds);
            var snd = heartCfg.sounds;
            Sfx(heart ? snd.heart : snd.stone, at, heart ? snd.heartVolume : snd.stoneVolume);
            Fx.Play("rest-glow", at + Vector3.down * 0.6f, 1f, false, -1.3f);
            if (heart) Shake(0.08f);
        }

        /// <summary>Puts the relics of <paramref name="def"/>'s abilities that are not held yet at <paramref name="at"/>
        /// (world); with <paramref name="rise"/> they travel there from <paramref name="from"/> first.</summary>
        public void SpawnRelics(RoomDef def, Vector3 at, Vector3 from, bool rise)
        {
            var pending = abilityCatalog.Pending(def.gives, state);
            for (int i = 0; i < pending.Count; i++)
            {
                if (relics.Exists(r => r != null && r.Key == pending[i])) continue;
                var go = new GameObject("Relic_" + pending[i]);
                go.transform.SetParent(room.transform, true);
                var relic = go.AddComponent<AbilityRelic>();
                var off = new Vector3(i * 1.2f, 0f, 0f);
                relic.Init(pending[i], at + off, from + off, rise, kit, relicHalo, Fx);
                relics.Add(relic);
                Debug.Log($"[Zone] relic {pending[i]} at x={at.x:F1} y={at.y:F1} rise={rise}");
            }
        }

        // The golem touched a relic: grant the ability, freeze the world and explain it.
        void TakeRelic(AbilityRelic relic)
        {
            relics.Remove(relic);
            var at = relic.transform.position;
            Destroy(relic.gameObject);
            if (!loadout.Give(relic.Key)) return;
            ApplyKeys();
            Save();
            Debug.Log($"[Zone] relic taken {relic.Key} t={ShotClock:F2}");
            OpenAbilityPanel(relic.Key, at);
        }

        // Keys that change the world right away: the golem's moves, the vines, the mushrooms.
        void ApplyKeys()
        {
            giant.Motor.Abilities = state.Abilities;
            if (state.Has("LIANAS")) room.BuildVines(true);
            foreach (var e in room.Entities) if (e is MushroomEntity mu) mu.Refresh();
        }

        // Pause, flourish and the "new power" panel (closed in Update).
        void OpenAbilityPanel(string key, Vector3? world)
        {
            var def = abilityCatalog.Find(key);
            if (def == null) return;
            Sfx("altar_pickup", world ?? giant.transform.position);
            Nucleo.Audio.NucleoAudio.Current?.Duck(AltarDuckSeconds); // its motif is in the theme's key: duck the theme under it
            Fx.Play("rest-glow", (world ?? giant.transform.position) + Vector3.down * 0.6f, 1f, false, -1.3f);
            Shake(0.08f);
            giant.InputLocked = true; panelUnlockFrame = -1;
            abilityPanel.Show(DataText.Localize(def, Loc.Or), world.HasValue ? WorldToScreen(world.Value) / PixelUi.Scale : null);
        }

        /// <summary>True while a conversation with the friend is open.</summary>
        public bool Talking => talking != null;
        /// <summary>Index of the line of the open conversation (-1 when none).</summary>
        public int TalkLine => talking != null ? talkLine : -1;

        /// <summary>Next to the friend: pressing interact starts the conversation that fits the current state.</summary>
        public bool TryTalk()
        {
            if (talking != null) return true;
            if (!InteractPressed()) return false;
            var e = dialogue.Pick(state, camp.Paced);
            if (e == null || e.lines.Length == 0) return false;
            talking = DataText.Localize(e, Loc.FriendDialogue, Loc.Or); talkLine = 0; talkInputBlock = 0.35f; talkChars = 0f;
            CountAchievement("hablar");
            SpeakLine();
            Debug.Log($"[Zone] talk start t={Time.time - t0:F2} lines={e.lines.Length}");
            giant.InputLocked = true;
            return true;
        }

        // One spoken phrase of the speaker for the line that just started.
        void SpeakLine()
        {
            Nucleo.Audio.NucleoAudio.Current?.Utter(dialogue.voice, talking.lines[talkLine]);
            if (talkLine > 0) giant.Gesture(); // Musgo answers each line with a small gesture (the first: he turns to Orin)
        }

        // The golem's points of interest (GolemLife gaze): Orin, enemies, rest spots, collectables, doors, corruption and
        // the room's critters.
        void GatherInterests(Vector2 head, List<Nucleo.Movement.Interest> list)
        {
            if (room == null) return;
            foreach (var e in room.Entities)
            {
                if (e == null || !e.isActiveAndEnabled) continue;
                var b = e.WorldBounds;
                Vector2 at = new(b.center.x, Mathf.Min(b.max.y, b.min.y + 1.2f));
                Nucleo.Movement.InterestKind kind;
                switch (e)
                {
                    case FriendEntity f: kind = Nucleo.Movement.InterestKind.Orin; at = f.HeadPoint; break;
                    case Nucleo.World.Enemies.Enemy en when en.Alive: kind = Nucleo.Movement.InterestKind.Enemy; break;
                    case SaveEntity: kind = Nucleo.Movement.InterestKind.Rest; break;
                    case PickupEntity: kind = Nucleo.Movement.InterestKind.Collectable; break;
                    case AncientDoorEntity: kind = Nucleo.Movement.InterestKind.Door; break;
                    case CrustEntity or NodeEntity: kind = Nucleo.Movement.InterestKind.Corruption; break;
                    default: continue;
                }
                list.Add(new Nucleo.Movement.Interest(at, kind, System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(e) & 0x7FFFFFF));
            }
            var life = room.Life;
            if (life != null)
            {
                int n = 0;
                foreach (var c in life.Critters) list.Add(new Nucleo.Movement.Interest(c.Pos, Nucleo.Movement.InterestKind.Critter, 1_000_000 + n++));
            }
            // L14: what passes behind the lake window (RoomView.Window.cs); the Serpent counts as an enemy he notices
            windowLooks.Clear();
            room.WindowInterests(windowLooks);
            for (int i = 0; i < windowLooks.Count; i++)
                list.Add(new Nucleo.Movement.Interest(windowLooks[i].at, windowLooks[i].serpent ? Nucleo.Movement.InterestKind.Enemy : Nucleo.Movement.InterestKind.Critter, 2_000_000 + (windowLooks[i].serpent ? 0 : 1 + i)));
        }
        readonly List<(Vector2 at, bool serpent)> windowLooks = new();

        FriendEntity TalkFriend()
        {
            if (room == null) return null;
            foreach (var e in room.Entities) if (e is FriendEntity f) return f;
            return null;
        }

        string VisibleLine()
        {
            string line = talking.lines[Mathf.Min(talkLine, talking.lines.Length - 1)];
            return line.Substring(0, Mathf.Clamp((int)talkChars, 0, line.Length));
        }

        void UpdateDialogue()
        {
            if (talking == null) return;
            talkInputBlock -= Time.deltaTime;
            string line = talking.lines[Mathf.Min(talkLine, talking.lines.Length - 1)];
            bool typing = talkChars < line.Length;
            if (typing)
            {
                talkChars += TalkCharsPerSecond * Time.deltaTime;
            }
            var i = giant.LastInput;
            var kb = Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            // unattended runs: a scripted line stays 1.2 s once typed, then the next one comes
            bool auto = false;
            if (Unattended && string.IsNullOrEmpty(talking.id)) { if (!typing) talkAutoT += Time.deltaTime; auto = talkAutoT > 1.2f; }
            if (talkInputBlock > 0f || !(i.interactPressed || i.jumpPressed || i.punchPressed || enter || auto)) return;
            talkAutoT = 0f;
            talkInputBlock = 0.25f;
            if (typing) { talkChars = line.Length; return; } // first press completes the line
            talkLine++; talkChars = 0f;
            if (talkLine < talking.lines.Length) { SpeakLine(); return; }
            var said = talking; talking = null; giant.InputLocked = sceneLock;
            Debug.Log($"[Zone] talk end t={Time.time - t0:F2}");
            // The golem answers the end of a conversation with one low stone hum (voice_giant, DialogueDef.replyVoice).
            if (!string.IsNullOrEmpty(said.id) && !string.IsNullOrEmpty(dialogue.replyVoice))
                Nucleo.Audio.NucleoAudio.Current?.Utter(dialogue.replyVoice, said.lines[said.lines.Length - 1]);

            if (string.IsNullOrEmpty(said.id))
            {
                // a scripted line of the prologue: nothing to record, the scene goes on
                interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
                var done = talkDone; talkDone = null; done?.Invoke();
                return;
            }
            // The press that closed the last line is spent here; a short cooldown keeps it from reopening the talk.
            interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
            bool gave = DialogueDef.Said(said, state);
            camp.OnSaid(said); // the camp changes when the conversation ends, not on entering the room
            camp.RefreshCarried(state, kit, giantVisual != null ? giantVisual.transform : null);
            if (gave)
            {
                giant.Motor.Abilities = state.Abilities;
                if (abilityCatalog.IsAbility(said.giveKey)) OpenAbilityPanel(said.giveKey, null); // LEER: learned from the friend, no relic
                else if (!camp.Silent(said.giveKey)) { if (KeyName(said.giveKey) is { } named) Say(named, 4f); }
            }
            Save();
            // economia-y-mejoras.md § 3 / § 9.2: "una página más en su diálogo". With nothing new left to tell (a hint or
            // his usual line), the friend opens his workshop when the conversation ends.
            if (!said.once && !gave && shop != null && shop.Open(state)) OpenShop();
        }

        void OpenShop()
        {
            if (shopScreen.Open) return;
            shopScreen.Show();
            if (shopSelArg >= 0) shopScreen.Select(shopSelArg);
            // Unattended runs (pilots, the QA pass) cannot press Esc: unless a capture asked for the shop, it closes by itself.
            shopAutoCloseAt = Unattended && !Arg("-nucleoShop") ? ShotClock + 1.5f : -1f;
            giant.InputLocked = true;
            Debug.Log($"[Zone] shop open t={ShotClock:F2} amber={state.amber} cores={state.guardianCores}");
        }

        // A purchase went through (ShopScreen): what it changes outside the state, then save.
        void OnShopBought(ShopItemDef item, HeartStoneResult heart)
        {
            amberShown = state.amber; amberFlashT = amberCfg.hudFlash;
            if (item.kind == Shop.HeartStone)
            {
                heartToast.Show(heart, HeartStones.Loose(state.heartStones, heartCfg), heartCfg.fragmentsPerHeart, heartCfg.toastSeconds);
                if (heart == HeartStoneResult.Heart) state.health = loadout.MaxHealth;
            }
            config = loadout.ApplyTo(baseConfig);
            giant.Reconfigure(config);
            giant.Motor.Abilities = state.Abilities;
            state.health = Mathf.Clamp(state.health, 1, loadout.MaxHealth);
            Save();
        }

        /// <summary>At a rest spot: if the player presses interact (grounded, free), curl up, save and heal.</summary>
        public bool TryRest(SaveEntity altar, string roomId, Vector2 feet)
        {
            if (giant.Resting) return true;
            if (!InteractPressed()) return false;
            // Settle into the cradle.
            float fromX = giant.transform.position.x; // the picture walks the last steps onto the seat
            giant.transform.position = new Vector3(altar.SeatX, giant.transform.position.y, giant.transform.position.z);
            giant.Rest(fromX);
            restingAt = altar; altar.SetResting(true); restStartedAt = Time.time; core?.FillToMax();
            Sfx("rest", giant.transform.position);
            Fx.Play("rest-glow", new Vector3(altar.SeatX, giant.transform.position.y, 0f), 1f, false, -0.9f);
            state.saveRoom = roomId; state.saveX = giant.transform.position.x; state.saveY = feet.y;
            state.SetFlag(Achievements.RestFlagPrefix + roomId); // logros.md: rested at every altar
            LivingWorld.Rest(state); // mundo-vivo.md A.2: clean rooms grow with the rests
            state.health = loadout.MaxHealth;
            Save();
            Toast(Loc.T("hud.toast.saved")); Debug.Log($"[Zone] rest t={Time.time - t0:F2}");
            return true;
        }

        // Hurt feedback: the stone flashes warm from inside for a moment and a few small chips fly off — no cartoon shape.
        Coroutine hurtFlash;
        void HurtFlash()
        {
            var c = giant.BodyBounds.center;
            Fx.Play("hit-spark", c + new Vector3(0f, 0.2f, 0f), 0.5f, UnityEngine.Random.value < 0.5f, -1.3f, 1.4f);
            if (hurtFlash != null) StopCoroutine(hurtFlash);
            hurtFlash = StartCoroutine(HurtFlashRoutine());
        }

        IEnumerator HurtFlashRoutine()
        {
            var warm = Hex("f5b45c");
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                // two hard pulses (white-hot, then amber) and gone: reads at 640x360 without smearing
                float k = t < 0.06f ? 1f : (t < 0.12f ? 0f : (t < 0.2f ? 0.55f : 0f));
                var e = Color.Lerp(warm, Color.white, t < 0.06f ? 0.3f : 0f) * (0.32f * k); // a glimmer, not a white silhouette
                stoneMat.SetColor("_Emission", e); stoneDarkMat.SetColor("_Emission", e);
                yield return null;
            }
            stoneMat.SetColor("_Emission", Color.black); stoneDarkMat.SetColor("_Emission", Color.black);
            hurtFlash = null;
        }

        // ------------------------------------------------------------------ Recogerse (design/sistemas/recogerse.md)
        RecogerseConfig recCfg = new();
        CoreEnergy core;
        bool struck;
        int interactNearFrame = -10;
        float gemDeniedAt = -9f, chestPulse;
        static readonly Color CoreGlowColor = new Color(0.961f, 0.706f, 0.361f); // f5b45c, the giant's accent
        static readonly Color[] OrbPalette = { new Color(0.949f, 0.824f, 0.478f), new Color(0.961f, 0.706f, 0.361f), new Color(1f, 0.984f, 0.89f) };
        sealed class CoreOrb { public Vector3 from; public float t, side, trailT; public bool sound, filled; }
        readonly List<CoreOrb> orbs = new();

        /// <summary>The chest core (0–1), for presentation.</summary>
        public float CoreFill => core != null ? core.Fill : 0f;

        /// <summary>An enemy was defeated (any way): its light goes to the chest (logic now, motes for show).</summary>
        public void OnEnemyDefeated(float coreGain, Vector3 at)
        {
            GiveAmber(Amber.EnemyDrop(amberCfg, UnityEngine.Random.value), at); // economia-y-mejoras.md § 2: 1-3 per enemy
            if (core == null || coreGain <= 0f) return;
            bool filled = core.Gain(coreGain);
            CoreGainFx(at, coreGain, filled);
        }

        /// <summary>Light motes from <paramref name="at"/> to the chest: 1–3 by gain (round(gain × orbsPerCore)).</summary>
        void CoreGainFx(Vector3 at, float gain, bool filled)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(gain * recCfg.orbsPerCore), 1, 3);
            for (int i = 0; i < n; i++)
                orbs.Add(new CoreOrb { from = at + new Vector3(0.25f * (i - (n - 1) * 0.5f), 0.1f * i, 0f), t = -0.07f * i, side = i % 2 == 0 ? 1f : -1f, sound = i == 0, filled = filled && i == n - 1 });
        }

        Vector3 Chest => giant.BodyBounds.center + new Vector3(0.15f * giant.Motor.Facing, 0.3f, 0f);

        void OrbTick()
        {
            float dt = Time.deltaTime, fly = Mathf.Max(0.05f, recCfg.orbFlightTime);
            var s = recCfg.sounds;
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i];
                o.t += dt;
                if (o.t < 0f) continue;
                float k = Mathf.Clamp01(o.t / fly), e = k * k * (3f - 2f * k);
                var to = Chest;
                var mid = (o.from + to) * 0.5f + new Vector3(0f, 1.6f, 0f) + new Vector3(o.side * 0.8f, 0f, 0f);
                var p = Vector3.Lerp(Vector3.Lerp(o.from, mid, e), Vector3.Lerp(mid, to, e), e);
                if ((o.trailT -= dt) <= 0f) { o.trailT = 0.03f; Fx.Motes(new Bounds(p, Vector3.one * 0.15f), 2, OrbPalette, -1.3f, i + (int)(Time.time * 60f), 0.05f, 0.3f); }
                if (k < 1f) continue;
                orbs.RemoveAt(i);
                chestPulse = 1f;
                if (o.sound) Sfx(s.gain, to, s.gainVolume);
                if (o.filled) Sfx(s.full, to, s.fullVolume);
            }
            // The chest is the bar: brightness = lerp(coreGlowMin, 1, E), a slow beat when full, a pulse when light lands.
            if (core == null || coreMat == null) return;
            float b = Mathf.Lerp(recCfg.coreGlowMin, 1f, core.Fill);
            if (core.IsFull && !core.Gathering) b *= 0.8f + 0.2f * CoreBeat;
            chestPulse = Mathf.MoveTowards(chestPulse, 0f, dt * 4f);
            coreMat.SetColor("_Emission", CoreGlowColor * (0.9f * b + 0.5f * chestPulse) * giant.CoreBoost); // the charge's light (0l)
            giant.Gathering = core.Gathering;
            giant.GatherCurl = core.Phase == RecogersePhase.Idle ? -1f : core.CurlAmount;
            giant.GatherGlow = core.DrainProgress;
        }

        void RecogerseTick()
        {
            if (core == null) return;
            if (paused || vetaScreen.Open || shopScreen.Open || showMap || abilityPanel.Open) { struck = false; return; } // the clock freezes
            var m = giant.Motor;
            core.TimeMult = Mathf.Clamp(loadout.Modifiers().recogerseTimeMult, 0.1f, 1f);
            bool held = giant.LastInput.interactHeld && !giant.InputLocked && giant.ScriptInput == null && talking == null;
            bool grounded = m.Grounded && !giant.Resting;
            bool stunned = giant.Invulnerable > config.hurtInvulnerable - config.hurtStun;
            bool near = Time.frameCount - interactNearFrame <= 1;
            bool free = grounded && (m.Action == GiantAction.Free || m.Action == GiantAction.PunchRecover) && !stunned && !near && talking == null;
            // Coraza de basalto (§ 11.3): while gathering, the first hit does not break it (the damage is still taken).
            if (!core.Gathering) gatherHitSpent = false;
            else if (struck && GolemUpgrades.SteadyGather(CarapaceLevel, gatherHitSpent, shopCfg.carapace)) { struck = false; gatherHitSpent = true; Debug.Log("[Zone] recogerse: coraza holds the first hit"); }
            var ev = core.Tick(Time.deltaTime, held, state.health, loadout.MaxHealth, free, grounded, struck, out int heal);
            struck = false;
            var s = recCfg.sounds;
            var at = giant.transform.position;
            switch (ev)
            {
                case RecogerseEvent.Started: Sfx(s.loop, at, s.loopVolume); break;
                case RecogerseEvent.Healed:
                    state.health = Mathf.Min(loadout.MaxHealth, state.health + heal);
                    Sfx(s.heal, at, s.healVolume);
                    Fx.Motes(giant.BodyBounds, 24, OrbPalette, -1.3f, frames, 1.1f, 0.8f);
                    chestPulse = 1f;
                    Debug.Log($"[Zone] recogerse: +{heal} hp={state.health}");
                    break;
                case RecogerseEvent.Interrupted:
                    Sfx(s.@break, at, s.breakVolume);
                    Fx.Play("hit-spark", Chest, 0.6f, false, -1.3f);
                    Debug.Log($"[Zone] recogerse cut: core={core.E:F3}");
                    break;
                case RecogerseEvent.Denied: gemDeniedAt = Time.unscaledTime; Sfx(s.deny, at, s.denyVolume); break;
            }
            if (core.Phase == RecogersePhase.Stand && (Mathf.Abs(giant.LastInput.move) > 0.3f || giant.LastInput.jumpPressed || giant.LastInput.punchPressed || giant.LastInput.ramPressed)) core.CancelStand();
        }

        /// <summary>Hurts the giant (with its invulnerability window).</summary>
        public void HurtPlayer(float fromX, int amount)
        {
            // resting at an altar nothing hurts the giant (docs/enemigos.md; rest altars sit in rooms of their own anyway)
            if (giant != null && giant.Resting) { if (Unattended) Debug.Log($"[Zone] hit ignored (resting at an altar) hp={state.health}"); return; }
            // the embestida is a dash with i-frames (roadmap 0o): the whole dash plus its grace ignores every hit
            if (giant != null && giant.Dodging)
            { if (Unattended) Debug.Log($"[Zone] hit dodged (embestida) from x={fromX:F1} at x={giant.transform.position.x:F1} hp={state.health}"); return; }
            if (giant != null && giant.Motor.StompGrace > 0f) // pisoton.md § 3.6 stompGrace
            { if (Unattended) Debug.Log($"[Zone] hit ignored (stompGrace {giant.Motor.StompGrace:F2}) y={giant.transform.position.y:F2} hp={state.health}"); return; }
            // -nucleoInvulnerable (unattended checks only): the hit is logged, not taken
            // -nucleoTanque (trailer boss shots): with -nucleoInvulnerable the hit IS taken (knockback, flash, a heart
            // lost on the HUD), but a hit that would kill refills the hearts first, so the shot never ends in a death.
            perfHits++; // hits that land (taken or logged), for the performance mode's screen check (ZoneGame.Rendimiento.cs)
            if (Arg("-nucleoInvulnerable") && Arg("-nucleoTanque"))
            {
                if (state.health <= amount) state.health = loadout.MaxHealth;
                giant.TakeHit(fromX, amount); lastHurt = Time.time;
                Debug.Log($"[Zone] hurt (tanque) from x={fromX:F1} at x={giant.transform.position.x:F1} hp={state.health} clock={ShotClock:F2}");
                return;
            }
            if (Arg("-nucleoInvulnerable")) { if (Time.time - lastHurt > 1f) { lastHurt = Time.time; NavHit(); Debug.Log($"[Zone] hit (invulnerable) room={room.Def.id} from x={fromX:F1} at x={giant.transform.position.x:F1} y={giant.transform.position.y:F1}"); } return; }
            giant.TakeHit(fromX, amount); lastHurt = Time.time;
            if (Unattended) Debug.Log($"[Zone] hurt from x={fromX:F1} at x={giant.transform.position.x:F1} y={giant.transform.position.y:F2} {giant.Motor.Action} hp={state.health}");
        }

        /// <summary>Vetas: thorns do not hurt.</summary>
        public bool ThornsImmune => loadout != null && loadout.Modifiers().thornsImmune;
        /// <summary>Vetas: multiplier of the giant's punch damage on bosses.</summary>
        public float PunchDamageMult => loadout != null ? Mathf.Max(0.1f, loadout.Modifiers().punchDamageMult) : 1f;
        float lastHurt = -99f, stillSince, regenAcc;

        // ------------------------------------------------------------------ Eco del puño (design/sistemas/vetas.md § 3.5)
        // The chain of landed punches (PunchCombo). On each punch's hit frame BeginPunch decides whether this punch is a
        // finisher; enemies and bosses read PunchFinisherMult / PunchEnemyHits / FinisherKnockback while they react and
        // call NotePunchLanded when they took damage; EndPunch then counts the punch (or breaks the chain on a miss) and
        // plays the finisher's heavier hit (longer hitstop, big spark, heavy sound).
        readonly PunchCombo combo = new();
        bool punchFinisher, punchLanded;

        /// <summary>Vetas (Eco del puño): damage multiplier of the punch being resolved (rules.comboFinisherDamage on a
        /// finisher, otherwise 1).</summary>
        public float PunchFinisherMult => PunchCombo.DamageMult(punchFinisher, vetaCatalog?.rules.comboFinisherDamage ?? 1f);
        /// <summary>Punch damage on a small enemy, in hits (fractional): finisher × the damage vetas (Nudo, Vidrio).</summary>
        public float PunchEnemyDamage => KnucklePunch(1f) * PunchFinisherMult * PunchDamageMult;
        /// <summary>Nudillos de magma (economia-y-mejoras.md § 11.3): a punch of base damage <paramref name="baseDamage"/>
        /// (the target's units: 1 hit on a small enemy, punchDamage on a guardian) with the levels bought.</summary>
        public float KnucklePunch(float baseDamage) => GolemUpgrades.Damage(baseDamage, KnuckleLevel, shopCfg.knuckles);
        /// <summary>Nudillos de magma on a boss whose bare punch does <paramref name="punchDamage"/>: a multiplier per level
        /// (<see cref="GolemUpgrades.BossDamage"/>, roadmap 0j).</summary>
        public float KnuckleBossPunch(float punchDamage) => GolemUpgrades.BossDamage(punchDamage, KnuckleLevel, shopCfg.knuckles);
        /// <summary>Vetas (Eco del puño): whole hits a small enemy loses to the punch being resolved.</summary>
        public int PunchEnemyHits => PunchCombo.EnemyHits(punchFinisher, vetaCatalog?.rules.comboFinisherDamage ?? 1f);
        /// <summary>Vetas (Eco del puño): extra knockback (m/s) of the punch being resolved on a small enemy (0 if not a finisher).</summary>
        public float FinisherKnockback => punchFinisher ? vetaCatalog?.rules.comboKnockback ?? 0f : 0f;
        /// <summary>An enemy or a boss took damage from the punch being resolved (counts for the chain).</summary>
        public void NotePunchLanded() { if (!StompHitResolving) punchLanded = true; KnuckleCoreGain(); }

        // Nudillos de magma: every landed hit (punch, stomp) feeds the chest core a little ("pegar más es curarse antes").
        void KnuckleCoreGain()
        {
            float g = GolemUpgrades.HitCoreGain(KnuckleLevel, shopCfg.knuckles);
            if (core == null || g <= 0f || core.Gathering) return;
            if (core.Gain(g)) Sfx(recCfg.sounds.full, giant.transform.position, recCfg.sounds.fullVolume);
        }

        void BeginPunch()
        {
            var rules = vetaCatalog?.rules ?? new VetaRules();
            combo.Configure(loadout?.Modifiers().punchComboExtra ?? 0, rules.comboWindow);
            punchFinisher = combo.NextIsFinisher;
            punchLanded = false;
        }

        void EndPunch(Vector3 at)
        {
            bool wasFinisher = punchFinisher;
            punchFinisher = false;
            if (!combo.Enabled) return;
            if (!punchLanded) { if (combo.Count > 0) Debug.Log("[Combo] miss, chain broken"); combo.Reset(); return; }
            bool finisher = combo.Land();
            Debug.Log(finisher ? $"[Combo] REMATE t={ShotClock:F2}" : $"[Combo] hit {combo.Count}/{combo.HitsToFinish} t={ShotClock:F2}");
            if (!finisher || !wasFinisher) return;
            var r = vetaCatalog.rules;
            HitStop(r.comboHitstop);
            Shake(r.comboShake);
            Sfx(r.comboSound, at);
            Fx.Play("hit-spark", at, r.comboSparkScale, giant.Motor.Facing < 0, -1.3f);
        }

        // The chain only lives while punching: ram, charge, slam and climb break it; a jump does not. Frozen in hitstop.
        void ComboTick()
        {
            if (giant == null || giant.Motor == null || giant.Motor.Hitstop > 0f) return;
            var a = giant.Motor.Action;
            combo.Tick(Time.deltaTime, a == GiantAction.Ram || a == GiantAction.Charging || a == GiantAction.Slam || a == GiantAction.Climbing);
        }

        // Vetas that act over time: slow regeneration while standing still.
        float auraT;
        void VetaTick()
        {
            if (loadout == null) return;
            var mods = loadout.Modifiers();
            if (mods.corruptionAuraRadius > 0f && (auraT -= Time.deltaTime) <= 0f) // veta: Brasa, small crusts only
            {
                auraT = vetaCatalog.rules.auraInterval;
                foreach (var e in room.Entities)
                    if (e is CrustEntity && e.Kind == 'c' && e.gameObject.activeInHierarchy) e.OnPurify(this, giant.BodyBounds.center, mods.corruptionAuraRadius, 0.2f);
            }
        }

        /// <summary>The boss fell: purify its body, show the altar, save.</summary>
        public void OnBossDefeated()
        {
            state.SetFlag(room.Def.id + ":boss");
            AchievementBossDown(); // logros.md: a boss without a hit
            int coreGiven = GuardianCores.Reconcile(state); // economia-y-mejoras.md § 11.3: one núcleo de guardián per boss
            Sfx("boss_defeat", guardian.transform.position);
            var am = Nucleo.Audio.NucleoAudio.Current;
            am?.SetMusic(null, 2f);
            if (am != null)
            {
                var back = bossMusic != null && bossMusic.Active ? bossMusic.Victory(zone.biome, kit.biome?.music) : am.Mix.ZoneMusicFor(zone.biome, room.Def.id, kit.biome?.music);
                am.SetMusicAfter(am.Mix.victorySilence, LivingMusic(am, room.Def, back), am.Mix.victoryFade); // mundo-vivo.md: the living theme once cured
            }
            // The closing purification (design/concepto.md, "Decisión de combate"): a cleansing wave from the boss's body
            // clears the room's corruption; nothing is asked of the player.
            var bossAt = guardian.transform.position + Vector3.up * 2f;
            // light rising out of the body and a puff of the zone's material; the shader's wave does the clearing (audit
            // row 6: the slam sheet's dome and ring are not played over a boss's death)
            var gb = guardian.transform.position;
            Fx.Motes(new Bounds(bossAt, new Vector3(3.2f, 3.2f, 0.6f)), 40, CrustEntity.CleanseMotes, -1.25f, 77, 1.3f, 1.3f);
            Fx.Burst(Fx.ZoneMaterial, new Vector3(gb.x, gb.y + 0.3f, -1.2f), 1.6f, gb.y);
            // mezcla.md 3.2.1: lower and later than boss_defeat, so the two D-major sweeps do not mask each other's motif.
            Nucleo.Audio.NucleoAudio.Current?.PlayAfter(0.8f, "purify_slam", bossAt, 0.6f);
            field.Strike(bossAt, Time.time, 14f);
            OpenBarriersForGood();
            foreach (var e in room.Entities)
                if (e is AltarEntity)
                {
                    e.gameObject.SetActive(true);
                    // the reward comes down in a shaft of light
                    var m = new Mesh { name = "RewardRay" };
                    m.vertices = new[] { new Vector3(-1.2f, 0, 0), new Vector3(1.2f, 0, 0), new Vector3(-1.6f, -14f, 0), new Vector3(1.6f, -14f, 0) };
                    m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                    m.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                    var ray = new GameObject("RewardRay"); ray.transform.SetParent(e.transform, false); ray.transform.localPosition = new Vector3(0, 13f, 0.3f);
                    ray.AddComponent<MeshFilter>().sharedMesh = m; ray.AddComponent<MeshRenderer>().sharedMaterial = kit.shaft;
                    // the power comes down the ray onto the altar; it is taken by touching it
                    var al = (AltarEntity)e;
                    SpawnRelics(room.Def, al.RelicPoint, al.RelicPoint + Vector3.up * 5f, true);
                }
            string defeat = guardian is ForestGuardian ? "say.defeat.forest" : guardian is CrystalSerpent ? "say.defeat.serpent" : guardian is ForemanBoss ? "say.defeat.foreman" : guardian is WardenBoss ? "say.defeat.warden" : guardian is ShadowBoss ? "say.defeat.shadow" : guardian is DrownedBoss ? "say.defeat.drowned" : "say.defeat.guardian";
            Say(Loc.T(defeat) + (coreGiven > 0 ? " " + Loc.T("say.defeat.core") : ""), coreGiven > 0 ? 5f : 4f);
            Save();
        }

        void OnPurified(Vector3 at, float radius, float charge)
        {
            NoteAbility(HeroAbility.Purify);
            // Only the sheet's flash and sparks, played fast: the wave itself is the shader's thin ring.
            Fx.Play("purify-slam", at, charge > 0.6f ? 1f : 0.5f, false, -1.0f, 2f, 10);
            // The purify sound only when the wave reaches something corrupted (crust, node, thorns, deep corruption, murky
            // water); slamming clean ground stays silent.
            bool reachesCorruption = false;
            foreach (var e in room.Entities)
                if (e.gameObject.activeInHierarchy && "cNXDnwaf".IndexOf(e.Kind) >= 0 && !state.Flag(e.Id) && CanCleanse(e.Kind, charge)
                    && Vector3.Distance(e.WorldBounds.ClosestPoint(at), at) <= radius) { reachesCorruption = true; break; }
            if (reachesCorruption) Sfx("purify_slam", at, 0.55f + 0.45f * charge);
            // Savia (recogerse.md § 3.7): a full-charge purification that cleans something fills half the core.
            var vm = loadout?.Modifiers();
            if (vm is { purifyCoreGain: > 0f } && core != null && core.GainFromPurify(charge, vetaCatalog.rules.purifyCoreMinCharge, reachesCorruption, vm.Value.purifyCoreGain))
                CoreGainFx(at, vm.Value.purifyCoreGain, core.IsFull);
            field.Strike(at, Time.time, radius);
            Shake(0.08f + 0.18f * charge);
            foreach (var e in room.Entities) if (e.gameObject.activeInHierarchy) e.OnPurify(this, at, radius, charge);
        }

        // LANZAR: a queued throw flies if the power is held and the golem has a hand free (and the cooldown ran out).
        void ThrowTick()
        {
            bool can = state.Has("LANZAR") && !giant.InputLocked && !giant.Sinking && StoneThrower.ActionAllows(giant.Motor.Action);
            bool go = thrower.Step(throwQueued.HasValue, can, Time.deltaTime);
            if (go)
            {
                // The gesture starts now (no added wait before it): the golem tears the stone off his chest, it rides the
                // fist through the short wind-up and leaves from the fist's bone at the release (roadmap 0g).
                var aim = throwQueued.Value;
                giant.PlayThrow(aim);
                float z = giant.transform.position.z;
                Vector3 Hand() { var h = giant.ThrowHand; return new Vector3(h.x, h.y, Mathf.Min(h.z, z) - 0.1f); } // in the fist, never behind it
                StoneShot.Hold(room.transform, lanzar, Hand, z, coreMat, Fx).LaunchIn(lanzar.release, aim, OnStoneStruck, at => OnStoneLaunched(at, aim));
                var chest = giant.ThrowChest;
                Fx.Motes(new Bounds(new Vector3(chest.x, chest.y, z), Vector3.one * 0.35f), 6, StoneDust, -1.2f, Time.frameCount, 0.3f, 0.4f);
                NoteAbility(HeroAbility.Throw);
            }
            throwQueued = null;
        }

        static readonly Color[] StoneDust = { NucleoPalette.Hex("8a8170"), NucleoPalette.Hex("b0a58c"), NucleoPalette.Hex("f2d27a") };

        // The release: the stone leaves the fist, with a small flash there and the whoosh.
        void OnStoneLaunched(Vector3 from, Vector2 aim)
        {
            Fx.Play("hit-spark", from, 0.45f, giant.Motor.Facing < 0, -1.25f, 1.4f);
            Sfx("punch_swing", from, 0.6f);
            if (Arg("-nucleoPilot")) Debug.Log($"[Zone] stone thrown aim={aim} from={from} hand={giant.ThrowHand}");
        }

        // The stone struck something solid: a kind it cleanses ('n', lanzar.json "cleanses") purifies at once; anything
        // else just takes the spark.
        void OnStoneStruck(Vector3 at)
        {
            Fx.Play("hit-spark", at, 0.8f, false, -1.25f);
            Sfx("punch_hit", at, 0.4f);
            foreach (var c in Physics.OverlapSphere(at, lanzar.radius + 0.15f, 1, QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<RoomEntity>() is CrustEntity crust && lanzar.Cleanses(crust.Kind) && crust.OnStone())
                {
                    Debug.Log($"[Zone] stone cleansed {crust.Id}");
                    break;
                }
        }

        // What this slam can actually clean (PurifyCharge, the entities' own rules: deep roots the deep level, far ones
        // LANZAR, murky water AGUA, the big node the ready level); the purify sound plays only then.
        bool CanCleanse(char kind, float charge) => PurifyCharge.Cleanses(kind, ChargeLevelOf(charge), state.Has("AGUA"));

        /// <summary>The level a slam of <paramref name="charge"/> reached (roadmap 0l: deep roots need a full charge with CARGA).</summary>
        public ChargeLevel ChargeLevelOf(float charge) => PurifyCharge.Level(charge, giant != null ? giant.Motor.ChargeHeld : 0f, state.Has("CARGA"), config.chargeReady, config.chargeDeepTime);

        // ------------------------------------------------------------------ Amber (design/sistemas/economia-y-mejoras.md § 2, § 11.1)

        /// <summary>Counts <paramref name="amount"/> amber at once (Amber.Add) and pops the drops that carry it to the
        /// golem out of <paramref name="at"/>.</summary>
        public void GiveAmber(int amount, Vector3 at)
        {
            if (state == null || amount <= 0) return;
            int added = Amber.Add(state, amount, amberCfg);
            if (added > 0) amberDrops.Spawn(at, added, amberCfg, frames);
        }

        /// <summary>A corruption entity has just been purified (call before its flag is set): the first purification of a
        /// node or a big crust gives 5-10 amber (§ 2).</summary>
        public void OnCorruptionCleansed(RoomEntity e)
        {
            CountAchievement("romper"); // logros.md: corruption broken counts among the things broken
            int n = Amber.CleanseDrop(state, e.Id, e.Kind, Mathf.RoundToInt(e.Cells.width * e.Cells.height), amberCfg, UnityEngine.Random.value);
            if (n <= 0) return;
            Debug.Log($"[Zone] amber {n} from {e.Id} t={ShotClock:F2}");
            GiveAmber(n, e.WorldBounds.center);
        }

        /// <summary>The golem punched its fallen chunk: all its amber comes back (§ 11.1).</summary>
        public void RecoverAmberChunk(AmberChunk c, int facing)
        {
            int n = Amber.Recover(state);
            var at = c.transform.position + Vector3.up * 0.5f;
            c.Break(facing);
            CountAchievement("romper");
            amberChunk = null;
            Debug.Log($"[Zone] amber chunk recovered {n} amber={state.amber} t={ShotClock:F2}");
            if (n > 0) amberDrops.Spawn(at, n, amberCfg, frames);
            Sfx(amberCfg.sounds.recover, at, amberCfg.sounds.recoverVolume);
            Fx.Play("hit-spark", at, 1.2f, facing < 0, -1.3f);
            Fx.Motes(new Bounds(at, new Vector3(1f, 0.8f, 0.5f)), 30, AmberMotes, -1.3f, frames, 1.2f, 1f);
            Shake(0.1f);
            Save();
        }

        // Builds the chunk if it lies in this room (after LoadRoom, after dying, after a QA placement).
        void SpawnAmberChunk()
        {
            if (amberChunk != null) { Destroy(amberChunk.gameObject); amberChunk = null; }
            if (room == null || !Amber.ChunkIn(state, room.Def.id)) return;
            var go = new GameObject("AmberChunk");
            go.transform.SetParent(room.transform, true);
            go.transform.position = new Vector3(state.amberChunkX, state.amberChunkY, -0.35f); // a little in front of the floor plants
            amberChunk = go.AddComponent<AmberChunk>();
            amberChunk.Build(this, amberCfg, amberChunkStone, amberChunkStoneDark, amberMat, (state.amberChunkRoom.GetHashCode() & 0xff) + 31);
        }

        // Where the chunk stays: the last spot the golem stood on at least a second before falling (not the thorns or the
        // pit that killed it); the room's first spot if it fell sooner; where it is if it never stood.
        Vector3 DeathSpot()
        {
            for (int i = groundTrail.Count - 1; i >= 0; i--) if (groundTrail[i].t <= Time.time - 1f) return groundTrail[i].p;
            return groundTrail.Count > 0 ? groundTrail[0].p : giant.transform.position;
        }

        System.Action<int, Vector3> amberPicked;

        // A drop of amber reached the golem's chest: the HUD count, its flash, the sound and the motes.
        void AmberPicked(int v, Vector3 p)
        {
            amberShown = Mathf.Min(state.amber, amberShown + v);
            amberFlashT = amberCfg.hudFlash;
            Sfx(amberCfg.sounds.pick, p, amberCfg.sounds.pickVolume);
            Fx.Motes(new Bounds(p, Vector3.one * 0.3f), 4, AmberMotes, -1.3f, frames, 0.4f, 0.4f);
        }

        void AmberTick()
        {
            float dt = Time.deltaTime;
            amberDrops.Tick(dt, Chest, amberCfg, amberPicked ??= AmberPicked); // one delegate kept: no closure every frame
            if (amberDrops.InFlight == 0) amberShown = state.amber; // spending or loading: the count just follows
            amberFlashT -= dt;
            if (giant.Motor.Grounded && !giant.Sinking && !dying && Time.time - lastHurt > 0.6f && (groundSampleT -= dt) <= 0f)
            {
                groundSampleT = 0.25f;
                groundTrail.Add((Time.time, giant.transform.position));
                if (groundTrail.Count > 16) groundTrail.RemoveAt(0);
            }
            // QA placements (captures)
            if (amberDropAt >= 0f && ShotClock >= amberDropAt)
            {
                amberDropAt = -1f;
                GiveAmber(amberDropAmount, giant.transform.position + new Vector3(giant.Motor.Facing * 2.2f, 1.2f, 0f));
            }
            if (dieAt >= 0f && ShotClock >= dieAt) { dieAt = -1f; state.health = 0; StartCoroutine(Die()); }
            if (!string.IsNullOrEmpty(amberChunkArg) && frames > 2)
            {
                var a = amberChunkArg.Split(',');
                amberChunkArg = null;
                float dx = float.Parse(a[0], CultureInfo.InvariantCulture);
                int n = a.Length > 1 && int.TryParse(a[1], out int an) ? an : 25;
                var gp = giant.transform.position;
                state.amberChunkRoom = room.Def.id; state.amberChunkX = gp.x + dx * giant.Motor.Facing; state.amberChunkY = gp.y; state.amberChunkAmount = n;
                SpawnAmberChunk();
                Debug.Log($"[Zone] amber chunk placed {room.Def.id} x={state.amberChunkX:F1} y={state.amberChunkY:F1} n={n}");
            }
        }

        IEnumerator Die()
        {
            if (dying) yield break; // a second lethal hit during the fade must not leave a second (empty) chunk
            dying = true;
            AchievementDied();
            if (room != null && !IsVillageRoom(room.Def.id))
            {
                var spot = DeathSpot();
                var d = Amber.Die(state, room.Def.id, spot.x, spot.y);
                Debug.Log($"[Zone] amber chunk left={d.left} lost={d.lost} at {room.Def.id} x={spot.x:F1} y={spot.y:F1} t={ShotClock:F2}");
            }
            amberDrops.Clear(); amberShown = state.amber;
            Sfx("death", giant.transform.position);
            Debug.Log("[Zone] died; back to " + state.saveRoom);
            if (route != null) RouteFail($"muerte en {room.Def.id}");
            if (nav != null) Debug.Log($"[Mundo] muerte en {room.Def.id}");
            // The golem collapses with the weight of stone and curls into a rock before the fade (golem-anim.json
            // combat.deathHold), then unfolds where he wakes.
            giant.BeginDeath();
            for (float t = 0; t < giant.DeathHold; t += Time.deltaTime) yield return null;
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { fade = t / 0.6f; yield return null; }
            state.health = loadout.MaxHealth;
            core?.FillToMax();
            LoadRoom(state.saveRoom, null, new Vector2(state.saveX, state.saveY));
            giant.BeginRespawn();
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { fade = 1f - t / 0.4f; yield return null; }
            fade = 0f;
            dying = false;
        }

        void Save()
        {
            if (Arg("-nucleoShots") || Arg("-nucleoNoSave") || Arg("-nucleoPilot") || Arg("-nucleoTour") || Arg("-nucleoStoryShots") || Recording) return; // unattended runs never touch the player's save
            try { File.WriteAllText(savePath, state.ToJson()); }
            catch (Exception e) { Debug.LogWarning("[Zone] save failed: " + e.Message); }
        }

        Vector3 promptAt; float promptT; string promptVerb;
        string toast; float toastT;
        const float ToastSeconds = 1.5f, ToastFade = 0.4f;
        SaveEntity restingAt;
        /// <summary>Horizontal distance (m) at which a waiting boss notices the hero.</summary>
        const float BossWakeDistance = 13f;
        /// <summary>The fight's music (phase 1, the switches at the boss's phase changes, the theme after victory).</summary>
        BossMusicTracker bossMusic;

        /// <summary>The boss's phase index for the music (0 = start): La Sombra has three, the others two.</summary>
        static int BossMusicPhaseOf(IZoneBoss g) => g switch
        {
            ForestGuardian doe => doe.Phase,
            Guardian golem => golem.Phase2 ? 1 : 0,
            CrystalSerpent serpent => serpent.Phase2 ? 1 : 0,
            ForemanBoss foreman => foreman.Phase2 ? 1 : 0,
            WardenBoss warden => warden.Phase2 ? 1 : 0,
            ShadowBoss shadow => Mathf.Max(0, shadow.Phase - 1),
            DrownedBoss drowned => drowned.Phase2 ? 1 : 0,
            _ => 0,
        };

        /// <summary>
        /// Marks something the giant can interact with: a small crystal over it and, at the bottom centre, "Pulsa E para
        /// <paramref name="verb"/>" (the pad button when the pad was used last). Call every frame while it applies.
        /// </summary>
        public void Prompt(Vector3 world, string verb) { promptAt = world; promptT = 0.15f; promptVerb = verb; promptKey = null; promptHead = null; }
        /// <summary>A prompt for a HOLD gesture ("Mantén E para …", roadmap 0ai): same plaque, the head says hold.</summary>
        public void PromptHold(Vector3 world, string verb) { Prompt(world, verb); promptHead = Loc.T("hud.prompt.hold"); }
        string promptHead;

        /// <summary>Sends a purification wave through the room's corruption from <paramref name="point"/> (a healed root,
        /// a broken node), reaching <paramref name="radius"/> metres.</summary>
        public void Cleanse(Vector3 point, float radius) => field.Strike(point, Time.time, radius);

        /// <summary>Shows a message for a few seconds, small, at the bottom centre. <paramref name="big"/> is for the end card only.</summary>
        public void Say(string text, float seconds = 2.5f, bool big = false) { if (message != text || messageT <= 0.3f) { message = text; messageT = seconds; messageBig = big; } }
        bool messageBig;

        /// <summary>A small confirmation in the bottom-left corner ("Guardado") that fades after a moment.</summary>
        public void Toast(string text) { toast = text; toastT = ToastSeconds; }

        // ------------------------------------------------------------------ prologue hooks (Prologue.cs)
        /// <summary>The giant (the prologue's scenes chain it, lock it, read where it is).</summary>
        public GiantController Giant => giant;
        /// <summary>vida.json: the world's reactions to the golem (RoomLife).</summary>
        public LifeConfig LifeCfg { get; private set; }
        /// <summary>World point of the golem's glowing core (moths fly to it).</summary>
        public Vector3 GolemCore => giantVisual != null && giantVisual.Core != null ? giantVisual.Core.position
            : (giant != null ? giant.transform.position : Vector3.zero) + Vector3.up * (LifeCfg?.coreHeight ?? 1.5f);
        /// <summary>True while the game is paused or a screen is over it.</summary>
        public bool Busy => paused || options.Open || showMap || vetaScreen.Open || rootScreen.Open || shopScreen.Open || abilityPanel.Open || title.Open;
        /// <summary>The room being played.</summary>
        public RoomView Room => room;
        /// <summary>The saved progress.</summary>
        public GameState State => state;
        /// <summary>True for unattended runs (pilots, captures): scripted lines advance by themselves.</summary>
        public static bool Unattended => Arg("-nucleoPilot") || Arg("-nucleoShots") || Arg("-nucleoTour") || Arg("-nucleoStoryShots") || Recording;
        // A scene holding the giant (chained in the cell, a cut): kept across the pause.
        bool sceneLock;
        /// <summary>Locks or frees the giant for a scripted moment.</summary>
        public void SceneLock(bool on) { sceneLock = on; giant.InputLocked = on || talking != null; }
        /// <summary>A toon material from four palette colours (shadow, mid, light, high).</summary>
        public Material MakeToon(string shadow, string mid, string light, string high, float moss = 0f) => Toon(shadow, mid, light, high, moss);

        Action talkDone; float talkAutoT;
        /// <summary>The friend says <paramref name="lines"/> (his voice, the dialogue box); <paramref name="done"/> runs
        /// after the last one. Not recorded as a dialogue entry.</summary>
        public bool ScriptedTalk(string[] lines, Action done)
        {
            if (lines == null || lines.Length == 0) { done?.Invoke(); return true; }
            if (talking != null) return false;
            talking = new DialogueEntry { id = "", lines = lines }; talkLine = 0; talkInputBlock = 0.35f; talkChars = 0f; talkAutoT = 0f;
            talkDone = done;
            SpeakLine();
            giant.InputLocked = true;
            Debug.Log($"[Zone] scripted talk t={Time.time - t0:F2} lines={lines.Length}");
            return true;
        }

        /// <summary>A prompt for a key other than interact ("Pulsa Espacio para saltar").</summary>
        public void PromptKey(Vector3 world, string key, string verb) { Prompt(world, verb); promptKey = key; }
        string promptKey;

        // ------------------------------------------------------------------ the told prologue (PrologueStory.cs)
        /// <summary>True while the told prologue plays.</summary>
        public bool StoryActive => story != null && story.Active;
        /// <summary>The friend's and the giant's voice ids (amigo.json).</summary>
        public string FriendVoice => dialogue.voice;
        /// <inheritdoc cref="FriendVoice"/>
        public string GiantVoice => dialogue.replyVoice;

        static bool IsVillageRoom(string id) => !string.IsNullOrEmpty(id) && id.Length >= 2 && id[0] == 'P' && char.IsDigit(id[1]);

        void StartStory(bool skipAtOnce)
        {
            if (story != null) Destroy(story);
            story = gameObject.AddComponent<PrologueStory>();
            giant.InputLocked = false; sceneLock = false;
            storyScript = StoryText.Localize(StoryScript.FromJson(storyData != null ? storyData.text : null), Loc.T);
            Cinema = new Letterbox(storyScript.letterbox);
            story.Init(this, storyScript, skipAtOnce);
            giant.ScriptInput = story.GiantInput;
        }

        float depthPlane = -1f;
        // The depth globals of the atmosphere for a camera <paramref name="d"/> metres from the play plane.
        void DepthPlane(float d)
        {
            if (Mathf.Abs(d - depthPlane) < 0.01f) return;
            depthPlane = d;
            Shader.SetGlobalVector("_NucleoFogParams", new Vector4(d + 2f, d + 18f, 0.85f, 0.4f));
            Shader.SetGlobalVector("_NucleoNearParams", new Vector4(d - 1.8f, d - 5f, 0.93f, 0f));
        }

        /// <summary>A world point in the 640x360 grid's coordinates (marks drawn over the picture).</summary>
        public Vector2 GridPoint(Vector3 world) => WorldToScreen(world) / PixelUi.Scale;

        /// <summary>The golem's shoulder (world): where what it carries rides, and the friend in the prologue's edge.</summary>
        public Vector3 ShoulderPoint => giantVisual != null ? giantVisual.transform.TransformPoint(CampView.V3(camp.View.pickup.shoulder)) : giant.transform.position + Vector3.up * 2.4f;

        /// <summary>The edge's data (the friend's arrival in G1 reads its timings).</summary>
        public StoryEdge EdgeConfig => storyScript?.edge ?? new StoryEdge();

        /// <summary>True while the friend's ride into G1 on the golem's shoulder is pending (not taken yet).</summary>
        public bool PeekArrivalRide => arrivalRide;

        /// <summary>Takes the arrival ride (true once).</summary>
        public bool TakeArrivalRide() { bool r = arrivalRide; arrivalRide = false; return r; }

        /// <summary>Loads a village room as a set of the told prologue (not visited, nothing saved).</summary>
        public void StoryRoom(string id) => LoadRoom(id, null, null, true);

        /// <summary>The light of a shot: "noche" (moonlight), "atardecer" (warm dusk), "hora-azul" (end of dusk), "" (the
        /// room's own: the green dusk of the village).</summary>
        public void StoryLight(string preset)
        {
            StoryLightOf(preset, out var sun, out float si, out var fog);
            sunLight.color = sun; sunLight.intensity = si;
            Shader.SetGlobalVector("_NucleoFogColor", fog.linear);
        }

        /// <summary>The light of a story shot part way (<paramref name="k"/> 0..1) from preset <paramref name="from"/> to
        /// <paramref name="to"/>: the light changing within a vignette (final.md, B6).</summary>
        public void StoryLightBlend(string from, string to, float k)
        {
            StoryLightOf(from, out var s0, out float i0, out var f0);
            StoryLightOf(to, out var s1, out float i1, out var f1);
            sunLight.color = Color.Lerp(s0, s1, k); sunLight.intensity = Mathf.Lerp(i0, i1, k);
            Shader.SetGlobalVector("_NucleoFogColor", Color.Lerp(f0, f1, k).linear);
        }

        void StoryLightOf(string preset, out Color sunC, out float si, out Color fogC)
        {
            var bd = kit.biome;
            string sun = bd != null ? bd.sun : "fff1d6", fog = bd != null ? bd.fog : "5fb3a3";
            si = bd != null ? bd.sunIntensity : 1.2f;
            switch (preset)
            {
                case "noche": sun = "9fb4e8"; si = 0.55f; fog = "17434a"; break;
                case "atardecer": sun = "f2a05c"; si = 1.0f; break;
                case "hora-azul": sun = "7dc0e8"; si = 0.62f; fog = "17434a"; break;
                case "alba": sun = "ffcf8a"; si = 1.5f; break; // the ending: warm first light, the room's own haze
                case "amanecer": sun = "f2d27a"; si = 1.7f; fog = "c99e68"; break; // ending A in the village: the morning, warm haze
                case "apagado": sun = "3f5a8c"; si = 0.3f; fog = "0f2b2e"; break; // ending B: the camp goes dark round two lights
            }
            sunC = Hex(sun); fogC = Hex(fog);
        }

        /// <summary>The golem's own amber (f5b45c), the colour of his core outside the ending.</summary>
        public static readonly Color CoreAmber = new(0.961f, 0.706f, 0.361f);
        /// <summary>The core's colour in the vignettes (A1 eases it from amber to white).</summary>
        public Color StoryCoreTint = CoreAmber;

        /// <summary>The golem's core and cracks a step brighter (0 normal .. 1 bright), for the scene.</summary>
        public void CoreGlow(float k)
        {
            coreMat.SetColor("_Emission", StoryCoreTint * (0.9f + 1.6f * Mathf.Clamp01(k)));
            giant.SceneGlow = Mathf.Clamp01(k) * 0.8f;
        }

        /// <summary>The camera of a story shot: centre x, y (&lt; 0: the room's framing around the giant), dolly in by
        /// <paramref name="push"/> metres; clamped to the room like the play camera.</summary>
        public Vector3 StoryFrame(float x, float y, float push)
        {
            var g = room.Grid;
            float k = Mathf.Clamp((PlaneDistance - push) / PlaneDistance, 0.2f, 1.6f); // > 1: the ending pulls back
            float halfW = ViewHeight * 16f / 9f * 0.5f * k, halfH = ViewHeight * 0.5f * k;
            float gy = y >= 0f ? y : giant.transform.position.y + CameraFraming.Lift;
            float cx = g.W <= halfW * 2f ? g.W * 0.5f : Mathf.Clamp(x, halfW, g.W - halfW);
            float cy = g.H <= halfH * 2f ? (y >= 0f ? Mathf.Clamp(y, g.H - halfH, halfH) : g.H * 0.5f) : Mathf.Clamp(gy, halfH, g.H - halfH);
            return new Vector3(cx, cy, 0f) - Quaternion.Euler(CameraFraming.PitchDegrees, 0f, 0f) * Vector3.forward * (PlaneDistance - push);
        }

        // ------------------------------------------------------------------ the ending (design/narrativa/final.md)
        /// <summary>True while the ending plays (scene or credits).</summary>
        public bool EndingActive => ending != null;

        /// <summary>Starts ending <paramref name="choice"/> at <paramref name="phase"/>: the choice is saved at once (quitting
        /// during the scene or the roll still counts), then its vignettes under the bars, the credits and the title.</summary>
        public void StartEnding(EndingChoice choice, EndingPhase phase)
        {
            endingChoice = choice;
            EndingRules.Choose(state, choice);
            state.SetFlag(Nucleo.Gameplay.Camp.SetUpFlag); // his camp stands at the entrance of G1
            Save();
            talking = null; modal.Reset(); restingAt = null;
            ending = new EndingFlow(phase);
            Debug.Log($"[Final] start {choice} at {phase} t={ShotClock:F2}");
            if (phase == EndingPhase.Credits) { BeginCredits(); return; }
            if (story != null) Destroy(story);
            story = gameObject.AddComponent<PrologueStory>();
            giant.InputLocked = false; sceneLock = false;
            var data = choice == EndingChoice.Survive ? endingBData : endingData;
            var raw = StoryScript.FromJson(data != null ? data.text : null);
            // a run that reached N3 without Orin's introduction: the lines that name the golem have nameless variants
            if (!Orin.Introduced(state)) StoryText.Anonymous(raw, k => Loc.Or(k, null) != null);
            var script = StoryText.Localize(raw, Loc.T);
            script.speaker = Orin.Label(state, script.speaker); // a run that never heard his name: no name in the ending either
            if (!Cinema.Shown) Cinema = new Letterbox(script.letterbox); // already in when the choice was made in play
            story.Init(this, script, false, EndingSceneEnded);
            giant.ScriptInput = story.GiantInput;
        }

        void EndingSceneEnded(bool skipped)
        {
            Debug.Log($"[Final] scene {(skipped ? "skipped" : "watched")} t={ShotClock:F2}");
            giant.ScriptInput = null; giant.SceneCurl = -1f; giant.SceneGlow = 0f; giant.ScenePoseEnd();
            StoryCoreTint = CoreAmber;
            CoreGlow(0f);
            if (story != null) { Destroy(story); story = null; }
            if (ending != null && ending.Fire(EndingEvent.SceneEnded)) BeginCredits();
        }

        void BeginCredits()
        {
            Shader.SetGlobalFloat("_NucleoStoryDrain", 0f);
            var data = StoryText.Localize(CreditsData.FromJson(creditsData != null ? creditsData.text : null).For(endingChoice), Loc.T);
            credits = new CreditsScreen(data, PixelUi.LowHeight);
            creditsSkip = new SkipHold(1f, 1f, 2f);
            creditsT = 0f;
            giant.gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(data.music)) Nucleo.Audio.NucleoAudio.Current?.SetMusic(data.music, 2f);
            Debug.Log($"[Final] credits {credits.Roll.Duration:F1} s t={ShotClock:F2}");
        }

        void TickCredits(float dt)
        {
            creditsT += dt;
            // QA: the roll's last line held at the centre, then quit (-nucleoStoryShots)
            if (StoryShots && !creditsShot && creditsT >= credits.Roll.Duration - 2.4f) { creditsShot = true; CaptureNamed(endingChoice == EndingChoice.Survive ? "creditos-b" : "creditos-a", true); }
            if (creditsSkip.Tick(PrologueStory.AnyHeld(), dt) && ending.Fire(EndingEvent.CreditsSkipped))
            {
                Debug.Log($"[Final] credits skipped t={ShotClock:F2}");
                Nucleo.Audio.NucleoAudio.Current?.SetMusic(null, 0.6f);
            }
            else if (credits.Roll.Ended(creditsT)) ending.Fire(EndingEvent.CreditsEnded);
            if (ending.Phase == EndingPhase.Done) EndingToTitle();
        }

        void EndingToTitle()
        {
            ending = null; credits = null; creditsSkip = null; endingChoice = EndingChoice.None;
            Cinema = new Letterbox(null); // the bars stayed in through the scene; the title has none
            giant.gameObject.SetActive(true);
            giant.ScriptInput = null;
            Save(); title.Refresh(zones, vetaCatalog.vetas.Length); title.Open = true; giant.InputLocked = true;
            LoadTitleSet();
            Debug.Log($"FINAL OK: back to the title t={ShotClock:F2}");
        }

        /// <summary>The ending: the whole room under the grey corruption (the wave then clears it).</summary>
        public void EndingCorrupt()
        {
            var g = room.Grid;
            field.ResetField();
            field.Center = room.transform.TransformPoint(new Vector3(g.W * 0.5f, g.H * 0.5f, 0.5f));
            field.Radius = Mathf.Max(g.W, g.H) * 1.2f;
            field.Apply(Time.time);
        }

        /// <summary>The ending: a purification wave from room x <paramref name="x"/> (at the floor) reaching
        /// <paramref name="radius"/> metres, with the flash of the slam.</summary>
        static readonly Color[] EndingMotes = { Nucleo.Rendering.NucleoPalette.Hex("f2d27a"), Nucleo.Rendering.NucleoPalette.Hex("ffd6f7"), Nucleo.Rendering.NucleoPalette.Hex("fffbe3") };

        /// <param name="motesOnly">The ending's waves: palette motes rising from the ground instead of the purify slam's
        /// ring and dust (final.md, "Viñetas vivas").</param>
        public void EndingWave(float x, float radius, bool motesOnly = false)
        {
            var g = room.Grid; int cx = Mathf.Clamp(Mathf.FloorToInt(x), 0, g.W - 1);
            float y = 1f;
            for (int cy = g.H - 1; cy >= 0; cy--) if (SolidCell(g.At(cx, cy)) && cy + 1 < g.H && !SolidCell(g.At(cx, cy + 1))) { y = cy + 1.5f; break; }
            var p = room.transform.TransformPoint(new Vector3(x, y, 0f));
            field.Strike(p, Time.time, radius);
            if (motesOnly) { Fx.Motes(new Bounds(p + Vector3.up * 0.8f, new Vector3(5f, 1.6f, 0.4f)), 26, EndingMotes, -1.2f, 77, 1.4f, 1.8f); return; }
            Fx.Play("purify-slam", p, 1f, false, -1.0f, 2f, 10);
            Shake(0.2f);
        }

        /// <summary>The end of the vignettes (watched or skipped): the state they leave (free, the cell open, the scene
        /// seen; nothing saved yet) and the playable edge of P3 (PrologueEdge). Skipped: it opens at the moment the
        /// player gets control, the friend already on the shoulder (prologo-escena.md, "Saltar").</summary>
        public void EndStory(bool skipped)
        {
            giant.ScriptInput = null; giant.SceneCurl = -1f; giant.SceneGlow = 0f;
            CoreGlow(0f);
            giant.gameObject.SetActive(true);
            foreach (var f in new[] { "P1:libre", CellBarsEntity.OpenFlag, PrologueStory.SeenFlag }) state.SetFlag(f);
            if (story != null) { Destroy(story); story = null; }
            var e = storyScript?.edge ?? new StoryEdge();
            LoadRoom(e.room, null, null, true);
            var a = Nucleo.Audio.NucleoAudio.Current;
            if (a != null) { a.SetMusic(storyScript?.music ?? "prologue_theme", 1f); a.SetAmbience("title_night", 0.5f, 2f); }
            if (edge != null) Destroy(edge);
            edge = gameObject.AddComponent<PrologueEdge>();
            edge.Init(this, e, skipped);
            camPos = CameraTarget(); camVel = Vector3.zero; rig.Position = camPos;
            StartCoroutine(FadeFromBlack(Mathf.Max(0.05f, e.fadeIn)));
            Debug.Log($"[Recorrido] sala {e.room} t={Time.time - t0:F2}");
        }

        /// <summary>The edge handed the golem to the player: the prologue's pilot walks it to the crack and jumps.</summary>
        public void EdgeControl()
        {
            if (ArgValue("-nucleoPilot", "") != "prologo") return;
            PilotGiantInput.Step S(PilotGiantInput.Kind k, float v = 0f) => new(k, v);
            giant.ScriptInput = new PilotGiantInput(new List<PilotGiantInput.Step> { S(PilotGiantInput.Kind.Wait, 1.2f), S(PilotGiantInput.Kind.JumpAt, 24.6f), S(PilotGiantInput.Kind.WalkTo, 29f), S(PilotGiantInput.Kind.Wait, 6f) },
                () => giant.transform.position, config.maxSpeed * config.maxSpeed / (2f * config.decel));
        }

        // The golem went down the crack with the friend on its shoulder: black during the fall, the far heavy landing in
        // the black, then G1.
        IEnumerator EdgeFall()
        {
            exitCooldown = 99f;
            var e = edge.Config;
            edge.Fall();
            Debug.Log($"[Edge] jump into the crack t={Time.time - t0:F2}");
            for (float t = 0; t < e.fallFade; t += Time.deltaTime) { fade = t / e.fallFade; yield return null; }
            fade = 1f;
            Sfx("land_heavy", giant.transform.position, 0.4f);
            for (float t = 0; t < 0.4f; t += Time.deltaTime) yield return null;
            ArriveInG1(e.arrivalFade);
        }

        /// <summary>The first arrival in G1 (prologo-escena.md, "Llegada a G1"): the golem curled up in its 'P' with the
        /// friend on its shoulder, who gets down and sits by the lantern that fell first (camp E0). The first save.</summary>
        public void ArriveInG1(float arrivalFade)
        {
            giant.ScriptInput = null; giant.SceneCurl = -1f;
            if (edge != null) { Destroy(edge); edge = null; }
            arrivalRide = true;
            state.saveRoom = "G1";
            LoadRoom("G1", null, null);
            state.saveX = giant.transform.position.x; state.saveY = giant.transform.position.y;
            giant.Motor.Face(1);
            giant.Rest();
            giant.InputLocked = false;
            Save();
            StartCoroutine(FadeFromBlack(Mathf.Max(0.05f, arrivalFade)));
            Debug.Log($"[Recorrido] sala G1 t={Time.time - t0:F2}");
            if (ArgValue("-nucleoPilot", "") == "prologo")
            {
                Debug.Log($"PROLOGO OK: llegada a G1 t={Time.time - t0:F1}");
                if (!Arg("-nucleoShots")) StartCoroutine(QuitSoon(4f));
            }
        }

        /// <summary>Fades to black, runs <paramref name="mid"/> (the friend sets up his camp), fades back.</summary>
        public void FadeSwap(Action mid, float seconds = 0.5f) => StartCoroutine(FadeSwapRoutine(mid, seconds));
        IEnumerator FadeSwapRoutine(Action mid, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { fade = t / seconds; yield return null; }
            fade = 1f; mid?.Invoke();
            for (float t = 0; t < 0.15f; t += Time.deltaTime) yield return null;
            for (float t = 0; t < seconds; t += Time.deltaTime) { fade = 1f - t / seconds; yield return null; }
            fade = 0f;
        }

        /// <summary>The interact key for "Pulsa … para hablar": up in the classic (Hollow Knight) layout, as in HK; the
        /// interact key (E) in the alternative one; Y on a gamepad. Follows the player's rebinding (ControlKeys).</summary>
        public static string InteractKey => !DeviceGiantInput.UsingGamepad && ControlKeys.Layout == ControlLayout.Classic
            ? ControlKeys.Label(GameAction.Up) : ControlKeys.Label(GameAction.Interact);

        // ------------------------------------------------------------------ controles (design/prototipos/movimiento.md)
        // Map: a tap opens it and leaves it open (the full map) until the map key, Esc or B; holding the key past
        // MapHoldSeconds makes it a quick look that closes on release (Hollow Knight). Inventory opens the map on its
        // inventory page. Pages: Q / E, or LT / RT / RB on a pad (LB is the map itself).
        const float MapHoldSeconds = 0.35f;
        float mapOpenedAt = -1f; bool mapFromHold; int mapClosedFrame = -10;
        bool MapKeysFree => !paused && !options.Open && !vetaScreen.Open && !rootScreen.Open && !shopScreen.Open && talking == null && !rootsTravelling;

        void MapKeys(Keyboard kb, Gamepad pad)
        {
            if (!MapKeysFree) { mapFromHold = false; return; }
            bool mapDown = ControlKeys.Pressed(GameAction.Map), invDown = ControlKeys.Pressed(GameAction.Inventory);
            if (mapDown || invDown)
            {
                const int InvPage = MapScreen.Pages - 1;
                bool wantInv = invDown && !mapDown;
                if (!showMap) { modal.OpenMap(); mapScreen.Page = wantInv ? InvPage : 0; mapOpenedAt = Time.unscaledTime; mapFromHold = mapDown; Nucleo.Audio.NucleoAudio.Ui("ui_open"); }
                else if (wantInv && mapScreen.Page != InvPage) { mapScreen.Page = InvPage; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }
                else CloseMap();
                return;
            }
            if (!showMap) return;
            if (mapFromHold && !ControlKeys.Held(GameAction.Map))
            {
                mapFromHold = false;
                if (Time.unscaledTime - mapOpenedAt >= MapHoldSeconds) { CloseMap(); return; } // a quick look
            }
            if (ControlKeys.Pressed(GameAction.Pause) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { CloseMap(); return; }
            bool back = (kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame);
            bool fwd = (kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && (pad.rightShoulder.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame));
            if (back || fwd)
            {
                mapScreen.Page = (mapScreen.Page + (back ? MapScreen.Pages - 1 : 1)) % MapScreen.Pages;
                Nucleo.Audio.NucleoAudio.Ui("ui_move");
            }
        }

        void CloseMap() { modal.CloseMap(frames); mapFromHold = false; mapClosedFrame = frames; Nucleo.Audio.NucleoAudio.Ui("ui_move"); }

        // Up interacts (Hollow Knight): only on the frame up goes down, with something interactable in reach last frame,
        // standing on the ground and not walking, so looking up, aiming a throw and climbing a vine keep working.
        float lastVertical; bool playerDriven;
        bool UpInteracts()
        {
            var i = giant.LastInput;
            bool edge = i.vertical > 0.5f && lastVertical <= 0.5f;
            lastVertical = i.vertical;
            if (!edge || giant.ScriptInput != null || !playerDriven) return false; // pilots press interact themselves
            var m = giant.Motor;
            return Time.frameCount - interactNearFrame <= 1 && m.Grounded && m.Action == GiantAction.Free && Mathf.Abs(i.move) < 0.1f;
        }

        /// <summary>Camera shake of strength <paramref name="amount"/> (the stronger of it and what is left of the running one; scaled and capped
        /// by camara-sacudida.json in LateUpdate).</summary>
        public void Shake(float amount) { shake = CameraShake.Combine(shakeCfg, shake, shakeT, amount); shakeT = 0f; }

        /// <summary>Freezes the golem for <paramref name="seconds"/> (the beat when an enemy is defeated).</summary>
        public void HitStop(float seconds) => giant.Motor.RegisterHit(seconds);

        // ------------------------------------------------------------------ frame
        void Update()
        {
            frames++;
            if (rig != null) rig.Hold = false; // set again below only while the map holds the world (early returns never keep it)
            UnloadTick(); // the old room's meshes and materials (ZoneGame.Rendimiento.cs)
            if (giant != null)
            {
                giant.Health01 = state != null && state.maxHealth > 0 ? state.health / (float)state.maxHealth : 1f;
                giant.RoomId = room != null ? room.Def.id : "";
                var talkTo = talking != null ? TalkFriend() : null;
                giant.TalkTarget = talkTo != null ? (Vector2)talkTo.HeadPoint : null;
            }
            // the crystals' light (biome json "crystalLife"), still when the player asks for less motion
            Nucleo.Rendering.CrystalLife.Push(kit?.biome?.crystalLife, !SettingsStore.Current.cameraShake);
            if (frames == 30) t0 = Time.time;
            exitCooldown -= Time.deltaTime; messageT -= Time.deltaTime; roomTitleT -= Time.deltaTime; toastT -= Time.deltaTime;
            var kb = Keyboard.current; var pad = Gamepad.current;
            if (title.Open)
            {
                // Unattended evidence: -nucleoTitleStart <s> chooses the highlighted slot at that capture time.
                if (titleAutoStart >= 0f && ShotClock >= titleAutoStart) { title.Choose(title.Selected); titleAutoStart = -1f; }
                if (options.Open) { title.TickFade(); options.HandleInput(); if (room != null) CaptureIfDue(); return; }
                if (achievementsScreen.Open) { title.TickFade(); achievementsScreen.HandleInput(); if (room != null) CaptureIfDue(); return; }
                int chosen = title.HandleInput();
                if (chosen == TitleScreen.OpenOptions) options.Show();
                else if (chosen == TitleScreen.OpenAchievements) achievementsScreen.Show(title.SlotStates(), AchWorld);
                else if (chosen == TitleScreen.QuitGame) { Debug.Log("[Zone] quit from the title"); Application.Quit(); }
                else if (chosen >= 0 && room != null) { StartSlot(chosen); StartCoroutine(FadeFromBlack(0.7f)); }
                if (room != null) CaptureIfDue();
                return;
            }
            AchievementsFrame(); // the achievements' check and notice run in play, the told scenes and the credits
            LivingTick(); // mundo-vivo.md A.2: the live bloom of a room, the cure of a zone
            TrailsTick(); // mundo-vivo.md B: the slab's box, the QA touch of a trace
            if (ending != null && ending.Phase == EndingPhase.Credits)
            {
                Time.timeScale = 1f;
                TickCredits(Time.deltaTime);
                CaptureIfDue();
                return;
            }
            Cinema.Tick(Time.deltaTime);
            if (StoryActive)
            {
                // the told prologue: no pause, no map, no play; any key held skips it
                Time.timeScale = 1f;
                story.Tick(Time.deltaTime);
                CaptureIfDue();
                return;
            }
            if (edge != null)
            {
                edge.Tick(Time.deltaTime);
                // the guided part of the edge: no pause, no map, no play
                if (edge.Guided) { Time.timeScale = 1f; CaptureIfDue(); return; }
            }
            if (DemoTick()) { CaptureIfDue(); return; } // the demo's closing screen (ZoneGame.Demo.cs; never in the full game)
            if (!paused && state != null) state.playTime += Time.unscaledDeltaTime;
            ExpedicionTick(); // -nucleoVelocidad (ZoneGame.Expedicion.cs)
            heartToast.Tick(Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime);
            if (heartStonePickupAt >= 0f && ShotClock >= heartStonePickupAt && giant != null) { heartStonePickupAt = -1f; CollectHeartStone(giant.transform.position); }
            if (abilityPanel.Open)
            {
                // The world is frozen under the panel; it runs on its own clock.
                float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
                modalClock += dt;
                Time.timeScale = 0f;
                if (abilityPanel.Tick(dt)) { Time.timeScale = 1f; panelUnlockFrame = frames + 1; Debug.Log($"[Zone] ability panel closed t={ShotClock:F2}"); }
                if (fightPilot != null && fightWonAt >= 0f) FightRewardWatch(); // the pilot's reward check sees the NEW POWER panel
                CaptureIfDue();
                return;
            }
            // The button that closed the panel never leaks into the game: the golem is freed a frame later.
            if (panelUnlockFrame >= 0 && frames >= panelUnlockFrame) { giant.InputLocked = false; panelUnlockFrame = -1; interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown; }
            if (screenUnlockFrame >= 0 && frames >= screenUnlockFrame)
            {
                screenUnlockFrame = -1;
                // Under the pause the pause's own restore decides (it saw the golem locked when it opened).
                if (!paused) giant.InputLocked = sceneLock || talking != null || vetaScreen.Open || rootScreen.Open || shopScreen.Open || abilityPanel.Open || title.Open || rootsTravelling;
            }
            MapKeys(kb, pad);
            // With the map open the golem stands still: the move keys drive the marker cursor. He stays held the frame
            // after it closes, so the key that closed it (pad B is also Charge) never reaches him.
            if (giant != null) giant.MapHeld = modal.HoldsGolem(frames);
            // The map stops the world like the pause; the capture timeline keeps running (as under the ability panel).
            modalClock += modal.ModalStep(Time.captureDeltaTime, Time.unscaledDeltaTime);
            if (showMap) mapScreen.HandleInput(Time.unscaledDeltaTime);
            // After the pause the golem is locked only if something that locks it is still open (Esc used to close the
            // vetas screen AND open the pause in the same frame; the pause then restored a stale lock: stuck golem).
            if (pauseUnlockFrame >= 0 && frames >= pauseUnlockFrame) { giant.InputLocked = lockBeforePause && (vetaScreen.Open || rootScreen.Open || shopScreen.Open || talking != null || abilityPanel.Open || title.Open || sceneLock); pauseUnlockFrame = -1; }
            bool escUsedByScreen = (vetaScreen.Open || rootScreen.Open || shopScreen.Open || FinalChoiceOpen || mapClosedFrame == frames) && !paused; // Esc closes the vetas screen (or the map); it does not also open the pause
            if (options.Open) options.HandleInput(); // the Options screen over the pause takes the input (Esc closes it, not the pause)
            else if (!escUsedByScreen && ControlKeys.Pressed(GameAction.Pause)) SetPaused(!paused);
            else if (paused) PauseChoose(pauseMenu.HandleInput());
            Time.timeScale = modal.TimeScale(BossTimeScale); // pause or map: 0; a boss's killing blow: hitstop and slow motion (ZoneGame.Jefes.cs)
            // Under the map and the inventory the stopped world is drawn once and kept (PixelCameraRig.Hold): the screens
            // then cost less than a game frame. Not under the pause: Options can change how the world looks.
            if (rig != null) rig.Hold = modal.MapFreezes && !paused && !WorldLive;
            if (room == null) return;
            if (Arg("-nucleoPilot") && frames % 20 == 0) Debug.Log($"[Zone] t={Time.time - t0:F2} {room.Def.id} x={giant.transform.position.x:F1} y={giant.transform.position.y:F1} {giant.Motor.Action} hp={state.health}" + (nav != null ? $" vy={giant.Motor.Velocity.y:F1}{(giant.Motor.Grounded ? " g" : "")}{(giant.InWater ? " w" : "")} piloto={nav.Status}" : $" vy={giant.Motor.Velocity.y:F1}{(giant.Motor.Grounded ? " g" : "")}{(giant.InWater ? " w" : "")}") + (guardian != null ? $" boss={guardian.Health:F0} bx={guardian.transform.position.x:F1}{(guardian is Guardian gg ? " " + gg.StateName + (gg.Phase2 ? " F2" : "") : guardian is CrystalSerpent gs ? " " + gs.StateName + (gs.Phase2 ? " F2" : "") : guardian is ForemanBoss gf ? " " + gf.StateName + (gf.Phase2 ? " F2" : "") : guardian is WardenBoss gw ? " " + gw.StateName + (gw.Phase2 ? " F2" : "") : guardian is ShadowBoss gsh ? " " + gsh.StateName + " F" + gsh.Phase : guardian is DrownedBoss gd ? " " + gd.StateName + (gd.Phase2 ? " F2" : "") : guardian is ForestGuardian gfo ? " " + gfo.StateName + " F" + gfo.Phase : "")}" : ""));

            if (route != null) RouteWatch();
            if (nav != null) MundoWatch();
            if (fightPilot != null) FightWatch();
            ComboTick();

            // On a vine the body centres itself on the vine column (like a ladder), so shafts never catch a shoulder.
            if (giant.Motor.Action == GiantAction.Climbing && room.VineCenterX(giant.BodyBounds) is float vx)
            {
                var gp = giant.transform.position;
                float nx = Mathf.MoveTowards(gp.x, vx, 5f * Time.deltaTime);
                if (!Physics.CheckBox(new Vector3(nx, gp.y + giant.BodySize.y * 0.5f, 0f), new Vector3(giant.BodySize.x * 0.5f - 0.03f, giant.BodySize.y * 0.5f - 0.03f, 1f), Quaternion.identity, 1))
                    giant.transform.position = new Vector3(nx, gp.y, gp.z);
            }
            FrameAudio();
            FrameUnderwater();
            VetaTick();
            ThrowTick();
            // Interact edges (E / pad north) are only recorded in free play; dialogue and the altar screen read their own.
            if ((giant.LastInput.interactPressed || UpInteracts()) && talking == null && !vetaScreen.Open && !rootScreen.Open && !shopScreen.Open && !paused && !showMap) interactEdgeFrame = Time.frameCount;
            var pb = giant.BodyBounds;
            foreach (var e in room.Entities)
            {
                if (!e.gameObject.activeInHierarchy) continue;
                var b = e.WorldBounds; b.Expand(new Vector3(2f * e.Reach, 0.2f, 0f)); // Reach: how far to each side the thing can be used from
                if (b.Intersects(pb)) e.OnPlayerOverlap(this);
            }
            for (int i = relics.Count - 1; i >= 0; i--)
            {
                var r = relics[i];
                if (r == null) { relics.RemoveAt(i); continue; }
                if (r.Ready && talking == null && !modal.Frozen && r.Bounds.Intersects(pb)) { TakeRelic(r); break; }
            }
            OrbTick();
            AmberTick();
            RecogerseTick();
            AchievementsSense();
            FinalTick();
            SeatTick();
            if (restingAt != null && !giant.Resting) { restingAt.SetResting(false); restingAt = null; }
            // Pressing interact again while resting opens the altar screen (vetas).
            if (restingAt != null && giant.Resting && !vetaScreen.Open && !rootScreen.Open && !rootsTravelling && Time.time - restStartedAt > 0.6f && InteractReady && Time.frameCount - interactEdgeFrame <= 1)
            { interactEdgeFrame = -10; vetaScreen.RootsOffered = RootsOffered; vetaScreen.Show(); giant.InputLocked = true; }
            if (!paused && vetaScreen.Open && vetaScreen.HandleInput(loadout, state))
            {
                if (vetaScreen.WantsRoots) giant.InputLocked = true; else FreeGolemNextFrame();
                interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
                config = loadout.ApplyTo(baseConfig);
                giant.Reconfigure(config);
                giant.Motor.Abilities = state.Abilities;
                state.health = loadout.MaxHealth;
                Save();
                if (vetaScreen.WantsRoots) OpenRoots();
            }
            RootsTick();
            // The friend's workshop (ShopScreen); QA timers open it and buy at given capture times.
            if (shopOpenAt >= 0f && ShotClock >= shopOpenAt && shop != null) { shopOpenAt = -1f; OpenShop(); }
            if (shopScreen.Open && shopBuyAt.Count > 0 && ShotClock >= shopBuyAt[0]) { shopBuyAt.RemoveAt(0); shopScreen.BuySelected(shop, state); }
            bool shopAuto = shopScreen.Open && shopAutoCloseAt >= 0f && ShotClock >= shopAutoCloseAt;
            if (shopAuto) { shopAutoCloseAt = -1f; shopScreen.Close(); }
            if (!paused && shopScreen.Open && shopScreen.HandleInput(shop, state) || shopAuto)
            {
                FreeGolemNextFrame(); // the pad's B / the Space that closed the shop never reaches the golem
                interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
                Save();
            }
            // The fight starts when the hero comes within sight of the boss, not on entering the room: first the intro
            // (ZoneGame.Jefes.cs), the fight at its end. -nucleoBossIntroAt <s> keeps the boss asleep until s (captures).
            if (guardian != null && !guardian.Defeated && !guardian.Engaged && bossIntro == null && !dying
                && ShotClock >= bossIntroAtArg
                && (guardian is CrystalSerpent lakeBoss
                    ? Mathf.Abs(giant.transform.position.x - guardian.transform.position.x) < Mathf.Max(lakeBoss.WakeDistance, bossWakeArg) // on the bank or under water
                    : Mathf.Abs(giant.transform.position.x - guardian.transform.position.x) < Mathf.Max(BossWakeDistance, bossWakeArg)
                      && Mathf.Abs(giant.transform.position.y - guardian.transform.position.y) < 6f))
            {
                BeginBossIntro();
            }
            BossStageTick();
            // Boss music: the next phase's theme at the boss's phase change, started at the same position (audio-mix.json bossMusic).
            if (guardian != null && guardian.Engaged && !guardian.Defeated && guardian.Health > 0f && bossDeath == null && bossMusic != null)
            {
                var track = bossMusic.Phase(BossMusicPhaseOf(guardian));
                var phaseAudio = Nucleo.Audio.NucleoAudio.Current;
                if (track != null && phaseAudio != null) phaseAudio.SetMusic(track, phaseAudio.Mix.bossPhaseFade, sync: true);
            }
            if (!paused) UpdateDialogue();
            CheckExits();
            CaptureIfDue();
        }

        // ------------------------------------------------------------------ title set
        Light sunLight;
        bool titleLook; float titleSetAt, titleAutoStart = -1f; Vector2 titleFrame;
        TitleProps titleProps; // the title's look and the composite's blur (design/arte/titulo.md)

        // The game comes out of the black the title faded into (no hard cut between the two).
        IEnumerator FadeFromBlack(float seconds)
        {
            fade = 1f;
            for (float t = 0; t < seconds; t += Time.deltaTime) { float k = t / seconds; fade = 1f - k * k * (3f - 2f * k); yield return null; }
            fade = 0f;
        }

        /// <summary>True while the title is shown (the friend stays by his fire; the prologue scenes wait).</summary>
        public bool TitleOpen => title.Open;

        // The set behind the title (design/arte/titulo.md): a room of the game as the player first finds it, in its zone's
        // biome and light, blurred by the composite behind the logo; no golem and no enemies in it.
        void LoadTitleSet()
        {
            if (room != null) { room.gameObject.SetActive(false); Destroy(room.gameObject); }
            BossStageReset();
            relics.Clear();
            if (guardian != null) Destroy(guardian.gameObject);
            guardian = null;
            ZoneLight.SetOverride(null, 0f); // a boss room's own light (El Capataz's cooled forge) goes with the room
            kit.biome = null; // re-apply the biome even if the zone's is the same
            EnsureTitleProps();
            var look = titleProps.Def;
            // QA (-nucleoTitleRoom ID[:x,y]): another room, and its framing centre, behind the title
            string pick = ArgValue("-nucleoTitleRoom", DemoTitleRoom ?? look.room ?? "B1");
            string[] parts = pick.Split(':');
            ZoneDef setZone = null; RoomDef def = null;
            foreach (var z in zones) if ((def = z.Find(parts[0])) != null) { setZone = z; break; }
            if (def == null) { setZone = zones[0]; def = setZone.rooms[0]; Debug.LogWarning($"[Zone] title room {parts[0]} not found"); }
            ApplyBiome(setZone.biome);
            TitleLook(true);
            room = new GameObject("Room_" + def.id).AddComponent<RoomView>();
            room.Build(def, kit, new GameState());
            Shader.SetGlobalVector("_NucleoHeroGlow", Vector4.zero);
            foreach (var e in room.Entities) if (e is Nucleo.World.Enemies.Enemy || e is Nucleo.World.Enemies.EnjambreEnemy || e is BossSpawnEntity) e.gameObject.SetActive(false); // a still set
            RoomAudio(def);
            var ta = Nucleo.Audio.NucleoAudio.Current;
            if (ta != null) { ta.SetMusic(ta.Mix.titleMusic, 2.5f); ta.SetAmbience(ta.Mix.titleBed, ta.Mix.titleBedVolume, 2f); }
            roomTitleT = 0f;

            var g = room.Grid;
            titleFrame = new Vector2(g.W * 0.5f, g.H * 0.5f);
            if (look.frame != null && look.frame.Length >= 2 && parts.Length == 1) titleFrame = new Vector2(look.frame[0], look.frame[1]);
            if (parts.Length > 1)
            {
                var xy = parts[1].Split(',');
                if (xy.Length == 2 && float.TryParse(xy[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fx)
                    && float.TryParse(xy[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fy))
                    titleFrame = new Vector2(fx, fy);
            }
            // the golem (hidden while the title is open) rests on the floor under the framing, out of every hazard's way
            giant.transform.position = new Vector3(titleFrame.x, TitleFloor(g, titleFrame), 0f);
            giant.Motor.Velocity = Vector2.zero;
            Physics.SyncTransforms();
            giant.Rest();
            field.ResetField();
            field.Center = Vector3.zero; field.Radius = 0.001f;
            field.Apply(Time.time);
            titleSetAt = Time.time;
            title.Reset();
            camPos = TitleCamera(); camVel = Vector3.zero;
            rig.Position = camPos;
            Debug.Log($"[Zone] title set {def.id} frame {titleFrame}");
        }

        // The highest floor (feet, room metres) at or below the framing's centre in column x, or the centre itself.
        static float TitleFloor(RoomGrid g, Vector2 at)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(at.x), 0, g.W - 1);
            for (int y = Mathf.Min(g.H - 1, Mathf.FloorToInt(at.y)); y > 0; y--)
                if (g.At(x, y) != '#' && g.At(x, y - 1) == '#') return y;
            return at.y;
        }

        // The title's look on or off: the composite's blur; the golem hidden while it shows.
        void TitleLook(bool on)
        {
            if (on == titleLook) return;
            titleLook = on;
            EnsureTitleProps();
            titleProps.Show(on);
            if (giantVisual != null) giantVisual.gameObject.SetActive(!on);
            if (!on) kit.biome = null; // the next ApplyBiome restores the zone's haze, opening and leaves
        }

        // The title's look (TitleProps, design/arte/titulo.md), read once.
        void EnsureTitleProps()
        {
            if (titleProps != null) return;
            titleProps = new GameObject("TitleProps").AddComponent<TitleProps>();
            titleProps.Build();
            title.Look = titleProps.Def;
        }

        Vector3 TitleCamera()
        {
            var look = titleProps != null ? titleProps.Def : null;
            float amp = look?.driftAmplitude ?? 1.3f, period = Mathf.Max(1f, look?.driftPeriod ?? 28f);
            float a = (Time.time - titleSetAt) * Mathf.PI * 2f / period;
            Vector2 f = titleFrame + new Vector2(Mathf.Sin(a) * amp, Mathf.Sin(a * 0.5f + 1f) * 0.25f); // a slow breath sideways
            return new Vector3(f.x, f.y, 0f) - Quaternion.Euler(4f, 0f, 0f) * Vector3.forward * PlaneDistance;
        }

        /// <summary>For the shafts' parallax (ShaftLife): where the camera looks on the play plane, from the room's
        /// centre (xy, m), and the view's world size there (zw, m).</summary>
        Vector4 ShaftCamera()
        {
            float vh = ViewHeight, vw = vh * Screen.width / Mathf.Max(1f, Screen.height);
            if (rig == null || room == null || room.Grid == null) return new Vector4(0f, 0f, vw, vh);
            var look = rig.Position + rig.Rotation * Vector3.forward * PlaneDistance;
            return new Vector4(look.x - room.Grid.W * 0.5f, look.y - room.Grid.H * 0.5f, vw, vh);
        }

        Vector3 CameraTarget()
        {
            var g = room.Grid;
            Vector3 p = giant.transform.position;
            float look = giant.Motor.Facing * 2.0f;
            // a boss's intro: the camera eases over to frame the boss (ZoneGame.Jefes.cs)
            if (BossIntroFraming(out float introK, out var introFocus))
            {
                p = Vector3.Lerp(p, introFocus - Vector3.up * CameraFraming.Lift, introK);
                look *= 1f - introK;
            }
            // a recording in portrait (the Bluesky shorts, tools/social/shorts.sh) clamps to the width it really shows, so
            // the golem stays in frame near a room's ends; play keeps the 16:9 framing it was tuned with
            float aspect = Recording ? Mathf.Min(16f / 9f, Screen.width / (float)Mathf.Max(1, Screen.height)) : 16f / 9f;
            float halfW = ViewHeight * aspect * 0.5f, halfH = ViewHeight * 0.5f;
            // the framing is shared with the near layer's placement rule (CameraFraming, NearPlacement)
            float x = g.W <= halfW * 2f ? g.W * 0.5f : Mathf.Clamp(p.x + look, halfW, g.W - halfW);
            x = FinalCameraX(x, p.x, halfW); // N3 with the altar awake: the altar ahead and the door behind, both in frame
            float y = g.H <= halfH * 2f ? g.H * 0.5f : Mathf.Clamp(p.y + CameraFraming.Lift - CameraFraming.FallLead(giant.Motor.Velocity.y), halfH, g.H - halfH);
            // the serpent's fight: keep the water surface in frame (its ripples are the telegraph of the dive)
            if (guardian is CrystalSerpent cs && cs.Engaged && !cs.Defeated) y = Mathf.Max(Mathf.Min(y, cs.FrameFloor + halfH), Mathf.Min(halfH, g.H - halfH));
            // R9's pillars: from a column top the golem bounces off the Centinela's head; the camera keeps his floor (and
            // him) in frame instead of following the bounce up (jefes-mecanicas.md, R9)
            if (guardian is WardenBoss wb && wb.Engaged && !wb.Defeated) y = Mathf.Max(Mathf.Min(y, wb.FrameFloor + halfH - 1.2f), Mathf.Min(halfH, g.H - halfH));
            var seatXY = SeatCamera(x, y, halfW, halfH); x = seatXY.x; y = seatXY.y; // a room's seat: the view opens (K9)
            return new Vector3(x, y, 0f) - Quaternion.Euler(CameraFraming.PitchDegrees, 0f, 0f) * Vector3.forward * PlaneDistance;
        }

        void LateUpdate()
        {
            PerfModalsTick(); // -nucleoPerfModals (ZoneGame.Rendimiento.cs)
            MapPlayTick(); // -nucleoMapPlay (ZoneGame.Rendimiento.cs)
            if (rig == null || room == null) return;
            if (StoryActive) { var st = story.CameraTarget(out bool smooth); camPos = smooth ? Vector3.SmoothDamp(camPos, st, ref camVel, 0.22f) : st; if (!smooth) camVel = Vector3.zero; }
            else camPos = title.Open && titleLook ? TitleCamera() : Vector3.SmoothDamp(camPos, CameraTarget(), ref camVel, 0.22f);
            camPos = Paseo(camPos); // -nucleoPaseo: the press pan across the room (ZoneGame.Paseo.cs)
            // the trailer's closing logo (-nucleoTitleLogoHit): it lights up on the recording's first frame (the hit)
            if (TitleScreen.LogoHit)
                title.LogoClock = ShotClock - float.Parse(ArgValue("-nucleoRecordFrom", "0"), System.Globalization.CultureInfo.InvariantCulture);
            // the haze and the near darkening are measured from the play plane: a story camera pushed in (or pulled
            // back) carries them with it, or a close-up would sink the whole set into the near silhouette colour
            float fwdZ = (rig.Rotation * Vector3.forward).z;
            DepthPlane(StoryActive && fwdZ > 0.01f ? -camPos.z / fwdZ : PlaneDistance);
            shakeT += Time.deltaTime;
            // every shake and the dash nudge reach the camera here, scaled and capped by Resources/camara-sacudida.json;
            // Options: camera shake off gives no offset at all
            rig.Position = camPos + CameraShake.Offset(shakeCfg, shake, shakeT, dashTrail != null ? dashTrail.CameraNudge : Vector3.zero, rig.Rotation, SettingsStore.Current.cameraShake);
            field.Apply(Time.time);
        }

        void FrameAudio()
        {
            var m = giant.Motor;
            if (m.Grounded && m.Action == GiantAction.Free && !giant.Resting)
            {
                stepDist += Mathf.Abs(m.Velocity.x) * Time.deltaTime;
                if (stepDist > 1.25f) { stepDist = 0f; Sfx("step_stone", giant.transform.position, 0.55f + 0.45f * Mathf.Clamp01(Mathf.Abs(m.Velocity.x) / 5f)); UnderwaterKick(Nucleo.Gameplay.WaterKick.Step, giant.transform.position, 1f); }
            }
            else stepDist = 0.9f;
            CorruptionBed();
            bool ch = m.Action == GiantAction.Charging;
            if (ch != charging) { charging = ch; if (ch) Nucleo.Audio.NucleoAudio.Current?.StartLoop("charge_loop", 0.6f); else Nucleo.Audio.NucleoAudio.Current?.StopLoop("charge_loop"); }
        }

        /// <summary>Seconds the music stays ducked under altar_pickup (the clip's length).</summary>
        const float AltarDuckSeconds = 4.3f;
        bool corruptBed; float corruptBedAt;

        // Distance (m) from the golem to the nearest corruption still alive in the room (crusts, deep crusts, nodes);
        // negative when there is none.
        float NearestCorruption()
        {
            if (room == null || giant == null) return -1f;
            var at = giant.BodyBounds.center;
            float best = -1f;
            foreach (var e in room.Entities)
            {
                if (e == null || "cDNn".IndexOf(e.Kind) < 0 || !e.gameObject.activeInHierarchy || state.Flag(e.Id)) continue;
                var b = e.WorldBounds;
                float d = Vector2.Distance(b.ClosestPoint(at), at);
                if (best < 0f || d < best) best = d;
            }
            return best;
        }

        // corruption_hum follows the distance to the nearest live corruption (tools/audio/README.md, mezcla.md 5.2) and
        // fades out once the room is clean. Four updates a second is plenty for a bed.
        void CorruptionBed()
        {
            if (!corruptBed || (corruptBedAt -= Time.deltaTime) > 0f) return;
            corruptBedAt = 0.25f;
            var a = Nucleo.Audio.NucleoAudio.Current;
            if (a == null) return;
            float d = NearestCorruption();
            a.SetAmbience2(d < 0f ? null : "corruption_hum", a.Mix.CorruptionVolume(d), d < 0f ? 2f : 0.5f);
            if (d < 0f) corruptBed = false;
        }

        // ------------------------------------------------------------------ HUD, map, menu

        // Everything here is drawn on the 640x360 game grid through PixelUi (one UI pixel = one game pixel).
        void OnGUI()
        {
            DrawGui();
            DrawAchievementToast(); // logros.md: over everything but the title, in a corner
        }

        void DrawGui()
        {
            if (room == null) return;
            if (DrawCaptionCard()) return; // -nucleoCaption (ZoneGame.Grabacion.cs)
            if (title.Open) { title.Draw(!options.Open && !achievementsScreen.Open); options.Draw(); achievementsScreen.Draw(); return; }
            if (ending != null && ending.Phase == EndingPhase.Credits && credits != null)
            {
                PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
                PixelUi.Begin();
                credits.Draw(creditsT, PixelUi.Width, PixelUi.Height);
                PrologueStory.DrawSkip(creditsSkip, PixelUi.Width, PixelUi.Height, false);
                PixelUi.End();
                float cb = credits.Roll.Black(creditsT);
                if (cb > 0f) PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, cb));
                return;
            }
            if (StoryActive)
            {
                if (story.Black > 0f) PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, story.Black));
                PixelUi.Begin();
                PrologueStory.DrawBars(PixelUi.Width, PixelUi.Height, Cinema.Bar);
                story.DrawGui(PixelUi.Width, PixelUi.Height, Cinema.Bar);
                PixelUi.End();
                return;
            }
            if (DrawDemoEnd()) return; // the demo's closing screen over the room (ZoneGame.Demo.cs)
            // under the cinema bars there is no HUD; it fades in after they slide out (prologo-escena.md, "Franjas")
            if (Cinema.Hud > 0f && !NoHud) // -nucleoNoHud: press captures and the trailer
            {
                PixelUi.Fade = Cinema.Hud;
                PixelUi.Begin();
                DrawHud(PixelUi.Width, PixelUi.Height);
                heartToast.Draw();
                PixelUi.End();
                PixelUi.Fade = 1f;
            }
            else if (NoHud && Arg("-nucleoBossHud") && Cinema.Hud > 0f) // trailer: the boss bar alone, no life or prompts
            {
                PixelUi.Begin();
                DrawBossBarHud(PixelUi.Width, PixelUi.Height);
                if (Arg("-nucleoLifeHud")) DrawLifeHud(state.health, false);
                PixelUi.End();
            }
            if (vetaScreen.Open) vetaScreen.Draw(loadout, vetaCatalog, state, Loc.RoomName(room.Def));
            if (rootScreen.Open) rootScreen.Draw(state, zones, room.Def.id, mapScreen);
            if (shopScreen.Open) shopScreen.Draw(shop, vetaCatalog, state);
            if (showMap) InvTour();
            if (showMap) mapScreen.Draw(zone, state, room.Def.id, room.transform.InverseTransformPoint(giant.transform.position), loadout != null && loadout.Modifiers().mapSecrets, vetaCatalog, zones, abilityCatalog);
            DrawFinalChoice(); // N3: the choice over the dimmed room (ZoneGame.Final.cs)
            if (talking != null) { PixelUi.Begin(); DrawDialogue(PixelUi.Width, PixelUi.Height); PixelUi.End(); }
            if (abilityPanel.Open) abilityPanel.Draw();
            if (options.Open) options.Draw();
            else if (paused || Arg("-nucleoPause")) pauseMenu.Draw(); // -nucleoPause: the menu over the running game, for screenshots
            if (fade > 0f) PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, fade));
            if (Cinema.Shown || edge != null)
            {
                PixelUi.Begin();
                PrologueStory.DrawBars(PixelUi.Width, PixelUi.Height, Cinema.Bar);
                edge?.DrawGui(PixelUi.Width, PixelUi.Height, Cinema.Bar);
                PixelUi.End();
            }
            if (bossIntro != null) { PixelUi.Begin(); DrawBossTitle(PixelUi.Width, PixelUi.Height); PixelUi.End(); } // the boss's title card
            DrawBossFlash(); // the killing blow's flash
            DrawCaptionOver(); // -nucleoCaptionOver (ZoneGame.Grabacion.cs)
        }

        // The boss bar (BossBar): -nucleoBossBar <health>[,<ghost>] shows it at that health in any room (captures).
        // With -nucleoNoHud it is drawn only if -nucleoBossHud is given too (the trailer's boss shots).
        // The hearts, the chest core and the amber (top left); the HUD and the trailer's boss shots (-nucleoLifeHud).
        void DrawLifeHud(int shownHealth, bool coreFull)
        {
            hudLife.Draw(4, 4, new HudLife.View
            {
                health = Mathf.Max(0, shownHealth), maxHealth = loadout.MaxHealth,
                looseStones = HeartStones.Loose(state.heartStones, heartCfg), stonesPerHeart = heartCfg.fragmentsPerHeart,
                hasCore = core != null, core = core != null ? core.Fill : 0f, coreFull = coreFull,
                coreBeat = coreFull && Mathf.Repeat(Time.unscaledTime / Mathf.Max(0.1f, recCfg.coreFullPulse), 1f) < 0.5f,
                coreDenied = Time.unscaledTime - gemDeniedAt < 0.25f,
                amber = amberShown, amberFlash = amberFlashT > 0f,
            });
        }

        void DrawBossBarHud(float W, float H)
        {
            // -nucleoBossBarBreak <s>: with -nucleoBossBar, the bar breaks at s (captures of the defeat).
            if (bossBarArg != null && float.TryParse(ArgValue("-nucleoBossBarBreak", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float breakAt) && ShotClock >= breakAt)
            {
                float bk = (ShotClock - breakAt) / Mathf.Max(0.1f, bossBarCfg.breakSeconds);
                if (bk < 1f) BossBar.DrawBreak(W, H, Loc.RoomName(room.Def), bk, bossBarCfg);
            }
            else if (bossBarArg != null) BossBar.DrawBar(W, H, Loc.RoomName(room.Def), bossBarArg[0], bossBarArg[1], bossBarArg[2] > 0f, bossBarCfg.Marks(ArgValue("-nucleoBossBarRoom", room.Def.id)), bossBarCfg);
            else bossBar.Draw(W, H, guardian, Loc.RoomName(room.Def), room.Def.id);
        }

        void DrawHud(float W, float H)
        {
            // The life piece (HudLife): the core vessel (recogerse.md § 3.9: fills with the core's light, beats when full,
            // greys when denied), the hearts along its arm, the heart the stones are forming (piedras-de-corazon.md § 8)
            // and the amber under it. QA: -nucleoHudHit <s> shows one heart less from s on, -nucleoHudHeal <s> one less
            // until s (the shake and the glint, for captures; the state is not touched).
            bool coreFull = core != null && core.IsFull && !core.Gathering;
            int shownHealth = state.health;
            if (hudHitAt >= 0f && ShotClock >= hudHitAt) shownHealth--;
            if (hudHealAt >= 0f && ShotClock < hudHealAt) shownHealth--;
            if (!showMap) DrawLifeHud(shownHealth, coreFull);
            DrawBossBarHud(W, H);
            if (roomTitleT > 0f)
            {
                // The room's name, no box: the kit's ink rim and pixel drop shadow (PixelUi.TextOutlined,
                // design/arte/ui-estilo.md) so it reads on light backgrounds too (the mushroom glade, the lakes' sky).
                PixelUi.TextOutlinedCentered(W / 2f, 24, Loc.RoomName(room.Def), PixelUi.Bone, 2, Mathf.Clamp01(roomTitleT));
            }
            if (messageT > 0f && !string.IsNullOrEmpty(message)) DrawMessage(W, H);
            if (!showMap && !paused) DrawInscription(W, H); // mundo-vivo.md B.1: the slab's glyphs, and its line with LEER
            promptT -= Time.deltaTime;
            bool free = talking == null && !vetaScreen.Open && !rootScreen.Open && !rootsTravelling && !shopScreen.Open && !showMap && !paused && !abilityPanel.Open && InteractReady;
            if (promptT > 0f && free && (!giant.Resting || promptKey != null))
            {
                // A small amber crystal over the thing (follows the pixel camera), bobbing a pixel.
                Vector2 sp = WorldToScreen(promptAt) / PixelUi.Scale;
                float bob = Mathf.Round(Mathf.Sin(Time.time * 4f));
                PixelUi.Crystal(Mathf.Round(sp.x) - 3, Mathf.Round(sp.y) - 3 + bob);
                DrawPrompt(W, H, promptVerb);
            }
            else if (free && restingAt != null && giant.Resting && Time.time - restStartedAt > 0.6f) DrawRootsHint(DrawPrompt(W, H, Loc.T("hud.verb.vetas")));
            if (toastT > 0f && !string.IsNullOrEmpty(toast)) DrawToast(H);
        }

        // Ordinary messages (keys, boss down): small text on a plaque at the bottom centre. Only the end card is big.
        void DrawMessage(float W, float H)
        {
            float a = Mathf.Clamp01(messageT * 2f);
            var c = PixelUi.Bone; c.a = a;
            if (messageBig)
            {
                PixelUi.TextWrapped(new Rect(Mathf.Round(W * 0.15f), Mathf.Round(H * 0.70f), Mathf.Round(W * 0.7f), 80), message, c, 2, center: true);
                return;
            }
            int maxW = Mathf.RoundToInt(W * 0.6f);
            var lines = PixelUi.Wrap(message, maxW);
            int tw = 0; foreach (var l in lines) tw = Mathf.Max(tw, PixelUi.Measure(l));
            float bw = tw + 20, bh = lines.Count * (PixelUi.LineHeight + 2) + 10;
            // Bottom centre, like the "Pulsa E" plaque; it sits just above that plaque when both show.
            float bx = Mathf.Round((W - bw) / 2f), by = Mathf.Round(H - bh - 12f - (promptT > 0f ? 22f : 0f) - (bossBar.Showing || bossBarArg != null ? 34f : 0f));
            PixelUi.DrawFrame(new Rect(bx, by, bw, bh), PixelUi.Frame.Plaque, 31, a);
            PixelUi.TextWrapped(new Rect(bx + 10, by + 6, tw + 1, bh), message, c, 1, center: true, lineGap: 2);
        }

        // "Pulsa E para hablar": a small stone plaque at the bottom centre, the button in amber. Returns where it went.
        Rect DrawPrompt(float W, float H, string verb)
        {
            string head = promptHead ?? Loc.T("hud.prompt.press"), key = promptKey ?? InteractKey, tail = Loc.T("hud.prompt.to", verb);
            int sp = PixelUi.Measure("a a") - PixelUi.Measure("aa"); // the width of a space in the bitmap font
            int wHead = PixelUi.Measure(head) + sp, wKey = PixelUi.Measure(key) + sp, wTail = PixelUi.Measure(tail);
            float bw = wHead + wKey + wTail + 20, bh = 17;
            float bx = Mathf.Round((W - bw) / 2f), by = Mathf.Round(H - bh - 12f);
            PixelUi.DrawFrame(new Rect(bx, by, bw, bh), PixelUi.Frame.Plaque, 41);
            float x = bx + 10, y = by + 3;
            PixelUi.Text(x, y, head, PixelUi.Bone); x += wHead;
            PixelUi.Text(x, y, key, PixelUi.AmberLight); x += wKey;
            PixelUi.Text(x, y, tail, PixelUi.Bone);
            return new Rect(bx, by, bw, bh);
        }

        // "Guardado": a small plaque in the bottom-left corner with a crystal, fading out.
        void DrawToast(float H)
        {
            float a = Mathf.Clamp01(toastT / ToastFade);
            float bw = PixelUi.Measure(toast) + 26, bh = 17, bx = 8, by = Mathf.Round(H - bh - 12f);
            PixelUi.DrawFrame(new Rect(bx, by, bw, bh), PixelUi.Frame.Plaque, 51, a);
            PixelUi.Crystal(bx + 7, by + 5, false, a);
            var c = PixelUi.AmberLight; c.a = a;
            PixelUi.Text(bx + 18, by + 3, toast, c);
        }

        void DrawDialogue(float W, float H)
        {
            string line = talking.lines[Mathf.Min(talkLine, talking.lines.Length - 1)];
            int shown = Mathf.Clamp((int)talkChars, 0, line.Length);
            float w = Mathf.Round(Mathf.Min(W - 40f, 440f)), h = 64f, x = Mathf.Round((W - w) / 2f), y = Mathf.Round(H - h - 10f);
            PixelUi.DrawFrame(new Rect(x, y, w, h), PixelUi.Frame.Panel, 5);
            // The speaker's name on a lit slab over the top edge.
            // No name until he has introduced himself (Orin).
            string speaker = Orin.Label(state, Loc.Or(DataText.SpeakerKey(Loc.FriendDialogue), dialogue.speaker));
            if (speaker.Length > 0)
            {
                int nw = PixelUi.Measure(speaker) + 16;
                PixelUi.DrawFrame(new Rect(x + 14, y - 8, nw, 17), PixelUi.Frame.SlabLit, 9);
                PixelUi.Text(x + 22, y - 5, speaker, PixelUi.AmberLight);
            }
            PixelUi.TextWrapped(new Rect(x + 14, y + 14, w - 28, h - 26), line, PixelUi.Bone, 1, shown, lineGap: 2);
            PixelUi.TextRight(x + w - 24, y + h - 17, Loc.T("hud.dialogue.next", ControlKeys.Label(GameAction.Interact)), PixelUi.Dim);
            // Continue: a blinking amber arrow once the line is fully written.
            if (shown >= line.Length && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.55f) PixelUi.ArrowDown(x + w - 19, y + h - 14);
        }

        // World point -> GUI coordinates through the pixel rig's (snapped) colour camera.
        Vector2 WorldToScreen(Vector3 w)
        {
            var cam = rig.ColorCamera;
            Vector3 v = cam.WorldToViewportPoint(w);
            return new Vector2(v.x * Screen.width, (1f - v.y) * Screen.height);
        }

        void SetPaused(bool on)
        {
            if (on == paused) return;
            paused = on;
            if (on) Nucleo.Audio.NucleoAudio.Ui("ui_open");
            else if (options.Open) options.Close();

            if (on)
            {
                pauseMenu.Reset();
                if (pauseUnlockFrame < 0) lockBeforePause = giant.InputLocked;
                pauseUnlockFrame = -1;
                giant.InputLocked = true;
            }
            else pauseUnlockFrame = frames + 1;
        }

        void PauseChoose(PauseMenu.Choice c)
        {
            switch (c)
            {
                case PauseMenu.Choice.Continue: SetPaused(false); break;
                case PauseMenu.Choice.LastSave: SetPaused(false); LoadRoom(state.saveRoom, null, new Vector2(state.saveX, state.saveY)); break;
                case PauseMenu.Choice.Title:
                    SetPaused(false); pauseUnlockFrame = -1; // the title keeps the giant locked until a slot starts
                    Save(); title.Refresh(zones, vetaCatalog.vetas.Length); title.Open = true; giant.InputLocked = true;
                    talking = null; modal.CloseMap(frames); restingAt = null;
                    LoadTitleSet();
                    break;
                case PauseMenu.Choice.Options: options.Show(); break;
                case PauseMenu.Choice.Quit: Application.Quit(); break;
            }
        }

        // Segment scripts for unattended checks (positions are room-local x / y of the room the giant is in).
        static float LifeWalkX() => float.TryParse(ArgValue("-nucleoLifeWalk", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ? x : 20f;

        static List<PilotGiantInput.Step> PilotScript(string name)
        {
            var K = typeof(PilotGiantInput.Kind);
            PilotGiantInput.Step S(PilotGiantInput.Kind k, float v = 0f) => new(k, v);
            return name switch
            {
                // G6: purify the root (LIANAS), climb the vine to G7, walk to its save stone.
                // Amber chunk evidence (-nucleoAmberChunk 2): look at the chunk, punch it once, watch the amber fly home.
                // The choice in N3 (production/qa/evidence/final-eleccion; -nucleoRoom N3 -nucleoAt 9,2): walk up to the
                // altar (it wakes at 3 m) and stand at it; with -nucleoAltarHold <s> the hold makes ending A. "fin-b" turns
                // round and walks out through the door of N2 with the altar awake: ending B.
                "fin-a" => new() { S(PilotGiantInput.Kind.Wait, 1.5f), S(PilotGiantInput.Kind.WalkTo, 19.8f), S(PilotGiantInput.Kind.Wait, 30f) },
                "fin-b" => new() { S(PilotGiantInput.Kind.Wait, 1.5f), S(PilotGiantInput.Kind.WalkTo, 18.5f), S(PilotGiantInput.Kind.Wait, 2.5f), S(PilotGiantInput.Kind.WalkLeftTo, -3f), S(PilotGiantInput.Kind.Wait, 30f) },
                // The world reacts (production/qa/evidence/mundo-reacciona; -nucleoKeys PISOTON -nucleoLifeWalk <x>): stand still
                // (moths come to the core), walk to x through the plants (they bend, beetles flee), jump and stomp (debris,
                // bats and birds startled), stand still again (they come back).
                "vida" => new() { S(PilotGiantInput.Kind.Wait, 5.5f), S(PilotGiantInput.Kind.WalkTo, LifeWalkX()), S(PilotGiantInput.Kind.Wait, 0.4f),
                                  S(PilotGiantInput.Kind.Stomp, 0.35f), S(PilotGiantInput.Kind.Wait, 12f) },
                "ambar" => new() { S(PilotGiantInput.Kind.Wait, 1.6f), S(PilotGiantInput.Kind.Punch), S(PilotGiantInput.Kind.Wait, 3f) },
                // Underwater look (production/qa/evidence/agua-viva; -nucleoRoom L3 -nucleoAt 58,2 -nucleoKeys AGUA): stand on
                // the lake bed facing right, then turn and stand facing left.
                "agua-l3" => new() { S(PilotGiantInput.Kind.Wait, 3f), S(PilotGiantInput.Kind.WalkLeftTo, 56.5f), S(PilotGiantInput.Kind.Wait, 4f) },
                "raiz" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 13f), S(PilotGiantInput.Kind.Charge, 0.7f), S(PilotGiantInput.Kind.Wait, 1.5f),
                                  S(PilotGiantInput.Kind.WalkTo, 25.6f), S(PilotGiantInput.Kind.ClimbTo, 30f), S(PilotGiantInput.Kind.Wait, 1f), S(PilotGiantInput.Kind.WalkTo, 23f), S(PilotGiantInput.Kind.Wait, 2f) },
                // B5 with PISOTON, WITHOUT -nucleoInvulnerable (pisoton.md § 3.4: thorns bounce, no damage): run to the thorn pit,
                // hop, stomp on the thorns twice (pogo) and steer back to the floor. The log carries hp before and after.
                "pisoton-espinas" => new() { S(PilotGiantInput.Kind.Wait, 1f), S(PilotGiantInput.Kind.StompOver, 11.3f), S(PilotGiantInput.Kind.Wait, 2f) },
                // B2 with PISOTON, WITHOUT -nucleoInvulnerable (pisoton.md § 3.4 row 2, § 3.6, § 3.9; evidence item 14): stand in the
                // beetle's charge path (it telegraphs at about t=0.5 and charges left), jump in place and stomp as it arrives below
                // (impact at about t=1.75). The stomp must be pressed before the beetle is under the feet: later, the beetle's
                // passive bounce (BeetleRules.IsStomp) lands the first hit. The ledge above (row 18) caps the rise of the bounce here.
                // tools/qa/shots.sh production/qa/evidence/pisoton "1.70:pisoton-enemigo-1,1.76:pisoton-enemigo-2,1.80:pisoton-enemigo-3,1.90:pisoton-rebote-escarabajo,2.10:pisoton-enemigo-4"
                //   -nucleoNewGame -nucleoPilot pisoton-enemigo -nucleoRoom B2 -nucleoFeet 28,22 -nucleoKeys PURIFICAR,LIANAS,LEER,PISOTON
                // L8 (-nucleoKeys ...,SETAS,AGUA,CARGA -nucleoInvulnerable): off the left bank into the lake, sink onto the submerged
                // mushroom at the foot of the left islet (column 18), ride the launch up beside the islet (top y = 15) and steer onto it.
                "l8-islote" => new() { S(PilotGiantInput.Kind.Wait, 0.5f), S(PilotGiantInput.Kind.WalkTo, 18.5f), S(PilotGiantInput.Kind.WaitAbove, 12.5f),
                                       S(PilotGiantInput.Kind.GoTo, 23f), S(PilotGiantInput.Kind.Wait, 8f) },
                // L7 (-nucleoFeet 52,26, same keys): from the submerged mushroom at the foot of the right wall up to the boss ledge (top y = 15).
                "l7-repisa" => new() { S(PilotGiantInput.Kind.WaitAbove, 12.5f), S(PilotGiantInput.Kind.GoTo, 57f), S(PilotGiantInput.Kind.Wait, 3f) },
                "pisoton-enemigo" => new() { S(PilotGiantInput.Kind.Wait, 1.4f), S(PilotGiantInput.Kind.Stomp, 0.28f), S(PilotGiantInput.Kind.Wait, 3f) },
                // Climbing look (production/qa/evidence/golem-escalada; -nucleoRoom B1 -nucleoAt 21,6 -nucleoKeys LIANAS):
                // up the vine, hang still, up again, then down and hang; "escalada-i" faces left on the vine first.
                "escalada" or "escalada-i" => new() { S(PilotGiantInput.Kind.Wait, 0.8f), S(PilotGiantInput.Kind.ClimbTo, 4f),
                    S(PilotGiantInput.Kind.Face, name == "escalada-i" ? -1f : 1f), S(PilotGiantInput.Kind.ClimbUp, 8f), S(PilotGiantInput.Kind.Wait, 2f),
                    S(PilotGiantInput.Kind.ClimbUp, 13f), S(PilotGiantInput.Kind.ClimbDown, 1.8f), S(PilotGiantInput.Kind.Wait, 3f) },
                // TREPAR evidence (B11 -nucleoFeet 3,27 -nucleoKeys ...,TREPAR): walk into the left wall, then climb it by wall jumps.
                "trepar" => new() { S(PilotGiantInput.Kind.Wait, 0.1f), S(PilotGiantInput.Kind.WallClimb, -7f), S(PilotGiantInput.Kind.Wait, 3f) },
                // LANZAR evidence (B6 -nucleoFeet 40,9 -nucleoKeys ...,LANZAR): turn left, throw ahead, then straight up into the
                // high node over the mushrooms (it purifies).
                "lanzar" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.GoTo, 38.5f), S(PilotGiantInput.Kind.Wait, 0.4f), S(PilotGiantInput.Kind.Throw, 0f),
                                    S(PilotGiantInput.Kind.Wait, 1f), S(PilotGiantInput.Kind.Throw, 1f), S(PilotGiantInput.Kind.Wait, 4f) },
                // G11: climb to the guardian and beat him by punching (no mid-fight purify), then the post-defeat flow.
                "jefe" => JefeScript(),
                // G11 from its bottom door: walk into the arena and stand on the floor (with -nucleoInvulnerable, to watch the moves).
                "jefe-ataques" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.ClimbTo, 3.4f), S(PilotGiantInput.Kind.GoTo, 12f), S(PilotGiantInput.Kind.JumpAt, 13.9f),
                                          S(PilotGiantInput.Kind.GoTo, 29f), S(PilotGiantInput.Kind.Wait, 60f) },
                // N2 (with -nucleoInvulnerable): close in on La Sombra and keep punching it until it dissolves (the fight by punches).
                "sombra" => SombraScript(),
                // G11 after the guardian, with FUERZA (L8; the ram also breaks the cracked exit wall; ESQUIVE alone stops at it): ram it, cross G12 and drop.
                "embestida" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 31f), S(PilotGiantInput.Kind.Ram, 1f), S(PilotGiantInput.Kind.WalkTo, 50f),
                                       S(PilotGiantInput.Kind.WalkTo, 14.5f), S(PilotGiantInput.Kind.Wait, 3f) },
                // G8: the friend opens the shortcut; climb up to G2.
                "atajo" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkLeftTo, 4.2f), S(PilotGiantInput.Kind.Charge, 0.5f), S(PilotGiantInput.Kind.Wait, 3f) },
                // G1 camp: talk to the friend (greeting), and again with the inscription (LEER).
                // G1 camp: walk away from the friend so he sits by his fire, then come back so he stands up.
                "campamento" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 15f), S(PilotGiantInput.Kind.Wait, 4f), S(PilotGiantInput.Kind.WalkLeftTo, 4.5f), S(PilotGiantInput.Kind.Wait, 3f) },
                // G12's lookout (evidence): out along the lookout floor to the reinforced wall, then a look back over the drop.
                "mirador" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 26f), S(PilotGiantInput.Kind.Wait, 30f) },
                "amigo" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 7.2f), S(PilotGiantInput.Kind.Talk, 6f), S(PilotGiantInput.Kind.Wait, 1f), S(PilotGiantInput.Kind.Talk, 6f), S(PilotGiantInput.Kind.Wait, 2f) },
                // G3 ledges and crust -> G4: crust, cracked wall, thorn pit, save stone, out to G6.
                "galeria" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.JumpAt, 12.6f), S(PilotGiantInput.Kind.JumpAt, 17.2f), S(PilotGiantInput.Kind.JumpAt, 20.2f),
                                     S(PilotGiantInput.Kind.WalkTo, 22.6f), S(PilotGiantInput.Kind.Charge, 0.7f), S(PilotGiantInput.Kind.Wait, 1.4f), S(PilotGiantInput.Kind.ExitRight),
                                     S(PilotGiantInput.Kind.JumpTo, 4.5f), S(PilotGiantInput.Kind.WalkTo, 12.4f), S(PilotGiantInput.Kind.Charge, 0.7f), S(PilotGiantInput.Kind.Wait, 1.4f),
                                     S(PilotGiantInput.Kind.WalkTo, 19.4f), S(PilotGiantInput.Kind.Punch), S(PilotGiantInput.Kind.JumpAt, 29.4f), S(PilotGiantInput.Kind.JumpAt, 36.0f),
                                     S(PilotGiantInput.Kind.ExitRight), S(PilotGiantInput.Kind.Wait, 2f) },
                // G4 with one heart: touch the save stone, walk into the thorn pit, die, come back at the stone.
                "espinas" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 28.5f), S(PilotGiantInput.Kind.Wait, 0.5f), S(PilotGiantInput.Kind.WalkTo, 32.6f), S(PilotGiantInput.Kind.Wait, 4f) },
                // G9: settle into the rest altar.
                // G1: rest at the camp altar, then press up again to open the vetas screen.
                "vetas" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 9.3f), S(PilotGiantInput.Kind.Talk, 0.3f), S(PilotGiantInput.Kind.Wait, 1.2f), S(PilotGiantInput.Kind.Talk, 0.3f), S(PilotGiantInput.Kind.Wait, 5f) },
                // B1: bounce on the mushroom, open the ancient door with LEER, leave left to B12.
                "bosque" => new() { S(PilotGiantInput.Kind.Wait, 2.0f), S(PilotGiantInput.Kind.WalkLeftTo, 11.5f), S(PilotGiantInput.Kind.Wait, 2.0f),
                                    S(PilotGiantInput.Kind.WalkLeftTo, 6.4f), S(PilotGiantInput.Kind.Talk, 0.3f), S(PilotGiantInput.Kind.Wait, 2.0f), S(PilotGiantInput.Kind.WalkLeftTo, 0.5f), S(PilotGiantInput.Kind.Wait, 2f) },
                // B2 (production/qa/evidence/enemigos-bosque, run with -nucleoRoom B2 -nucleoInvulnerable): up on the stump and
                // down its far side; the beetle sees the golem, rears and charges into the stump; punch its back while it
                // is dazed (it turns), punch its armour (spark), then hop and land on it.
                "escarabajo" => new() { S(PilotGiantInput.Kind.Wait, 1f), S(PilotGiantInput.Kind.JumpAt, 15.6f), S(PilotGiantInput.Kind.WalkTo, 23.5f), S(PilotGiantInput.Kind.Wait, 3.2f),
                                        S(PilotGiantInput.Kind.WalkLeftTo, 23f), S(PilotGiantInput.Kind.Punch), S(PilotGiantInput.Kind.Wait, 0.4f), S(PilotGiantInput.Kind.Punch),
                                        S(PilotGiantInput.Kind.Wait, 0.3f), S(PilotGiantInput.Kind.Hop, 0.3f), S(PilotGiantInput.Kind.Wait, 4f) },
                // B10: walk into the forest guardian's arena (within BossWakeDistance of her spawn, x=30.5) and stand there (to watch her moves).
                "jefa" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 19f), S(PilotGiantInput.Kind.Wait, 20f) },
                // E prompt, dialogue, its close (no restart) and the save toast, in G1 (friend x=6, altar x=9)
                "controles" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 6.4f), S(PilotGiantInput.Kind.Wait, 1.5f), S(PilotGiantInput.Kind.Talk, 0.3f), S(PilotGiantInput.Kind.Wait, 1.6f),
                                       S(PilotGiantInput.Kind.Talk, 3.7f), S(PilotGiantInput.Kind.Wait, 2f), S(PilotGiantInput.Kind.WalkTo, 9.3f), S(PilotGiantInput.Kind.Talk, 0.3f), S(PilotGiantInput.Kind.Wait, 4f) },
                // Animation checks: two jumps in place (full and tapped) and a running jump; G6: climb the vine, hang, climb on to G7.
                "salto" => new() { S(PilotGiantInput.Kind.Wait, 1.0f), S(PilotGiantInput.Kind.Hop, 0.5f), S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.Hop, 0f),
                                   S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.JumpAt, 8f), S(PilotGiantInput.Kind.Wait, 2f) },
                // B6: drop off the entry ledge, walk up to the mycelium heart and purify it.
                "corazon" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 24.6f), S(PilotGiantInput.Kind.Wait, 2.5f),
                                     S(PilotGiantInput.Kind.Charge, 0.9f), S(PilotGiantInput.Kind.Wait, 4f) },
                "liana" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 25.6f), S(PilotGiantInput.Kind.ClimbTo, 7.5f), S(PilotGiantInput.Kind.Wait, 2.5f),
                                   S(PilotGiantInput.Kind.ClimbTo, 30f), S(PilotGiantInput.Kind.Wait, 1f) },
                "descanso" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 9.3f), S(PilotGiantInput.Kind.Talk, 0.3f), S(PilotGiantInput.Kind.Wait, 6f) },
                // G2: walk onto the murky pool's root mat and stand on it (the blocker must read as floor under the feet).
                "musgo" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.WalkTo, 14.5f), S(PilotGiantInput.Kind.Wait, 6f) },
                // G1: walk up to the crust and purify it (the roots contract), then wait on the clean floor.
                "costra" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.JumpAt, 22.6f), S(PilotGiantInput.Kind.WalkTo, 35.2f), S(PilotGiantInput.Kind.Charge, 0.7f), S(PilotGiantInput.Kind.Wait, 4f) },
                // G1: purify under the deep roots of the ceiling (they twitch and tighten without CARGA, contract with it).
                "techo" => new() { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.JumpAt, 22.6f), S(PilotGiantInput.Kind.WalkTo, 31f), S(PilotGiantInput.Kind.Charge, 0.7f), S(PilotGiantInput.Kind.Wait, 4f) },
                // Trailer shots (tools/press/trailer.sh): any steps from the command line, -nucleoGuion "Wait:0.5,WalkTo:30,Stomp:0.4".
                "guion" => ParseGuion(ArgValue("-nucleoGuion", "")),
                _ => new(),
            };
        }

        // N2: La Sombra's fight by punches (run with -nucleoRoom N2 -nucleoInvulnerable): follow it, punch in threes.
        static List<PilotGiantInput.Step> SombraScript()
        {
            var l = new List<PilotGiantInput.Step> { new(PilotGiantInput.Kind.Wait, 0.6f) };
            for (int i = 0; i < 80; i++)
            {
                l.Add(new(PilotGiantInput.Kind.Follow, 2.4f));
                for (int j = 0; j < 3; j++) l.Add(new(PilotGiantInput.Kind.Punch, 0f));
            }
            l.Add(new(PilotGiantInput.Kind.Wait, 8f));
            return l;
        }

        // G11 from its bottom door (run with -nucleoRoom G11 -nucleoInvulnerable): climb in, chase the moving guardian,
        // punch him down in bursts of three (blocks repeat: extra punches after his defeat do nothing).
        // After the fight: take the veta at the altar, walk left and drop down the vines to G7, climb back (the room
        // reloads with the guardian beaten), walk past the corpse, punch the cracked exit wall (no FUERZA: design/concepto.md,
        // "Ritmo de poderes") and leave right to G12.
        static List<PilotGiantInput.Step> JefeScript()
        {
            PilotGiantInput.Step S(PilotGiantInput.Kind k, float v = 0f) => new(k, v);
            var l = new List<PilotGiantInput.Step> { S(PilotGiantInput.Kind.Wait, 0.6f), S(PilotGiantInput.Kind.ClimbTo, 3.4f), S(PilotGiantInput.Kind.GoTo, 12f), S(PilotGiantInput.Kind.JumpAt, 13.9f) };
            for (int block = 0; block < 26; block++)
            {
                l.Add(S(PilotGiantInput.Kind.Follow, 2.4f));
                for (int k = 0; k < 3; k++) l.Add(S(PilotGiantInput.Kind.Punch));
            }
            l.Add(S(PilotGiantInput.Kind.Wait, 2f)); l.Add(S(PilotGiantInput.Kind.GoTo, 31.5f)); l.Add(S(PilotGiantInput.Kind.Wait, 2f));
            l.Add(S(PilotGiantInput.Kind.GoTo, 18.5f)); l.Add(S(PilotGiantInput.Kind.JumpLeft, 1f)); l.Add(S(PilotGiantInput.Kind.GoTo, 5f)); l.Add(S(PilotGiantInput.Kind.ClimbDown, 4f)); l.Add(S(PilotGiantInput.Kind.Wait, 1f));
            l.Add(S(PilotGiantInput.Kind.ClimbTo, 30f)); l.Add(S(PilotGiantInput.Kind.ClimbTo, 3.4f)); l.Add(S(PilotGiantInput.Kind.GoTo, 12f)); l.Add(S(PilotGiantInput.Kind.JumpAt, 13.9f)); l.Add(S(PilotGiantInput.Kind.GoTo, 44.4f));
            l.Add(S(PilotGiantInput.Kind.Punch)); l.Add(S(PilotGiantInput.Kind.Wait, 0.6f)); l.Add(S(PilotGiantInput.Kind.ExitRight)); l.Add(S(PilotGiantInput.Kind.Wait, 2f));
            return l;
        }

        // ------------------------------------------------------------------ route run (tools/qa/recorrido.sh)
        // -nucleoPilot recorrido: the main route G1 -> B1 played by a RoutePilot, one segment per room (room-local x/y).
        // The watchdog fails the run (log "RECORRIDO FALLO: <motivo>", then quit) when the giant does not move for
        // RouteStillSeconds, stays in one room longer than RouteRoomSeconds, dies, or runs out of steps outside the goal.
        RoutePilot route;

        // ------------------------------------------------------------------ boss fight pilot (tools/qa/jefes.sh)
        // -nucleoPilot combate: one line "[Combate] ..." when the fight ends (the boss beaten, the hero dead, or
        // FightLimitSeconds without either), then the player quits. The numbers are a floor, not a feel (BossPilot.cs).
        FightPilotInput fightPilot;
        const float FightLimitSeconds = 240f, FightIdleSeconds = 25f;
        float fightStart = -1f, fightIdleFrom; int fightHp, fightHits, fightHp0; bool fightOver;
        // After a win the pilot checks the reward (roadmap 0k): it waits for the altar to wake, stands on it, and the
        // [Combate] line says whether every key of the room's `gives` arrived (recompensa=OK | falta:<keys> | sin-altar:<keys> | -).
        float fightWonAt = -1f, fightWonSecs, fightGotAt = -1f; string fightReward = "";
        const float RewardWaitSeconds = 25f, RewardAltarDelay = 2.5f, RewardShowSeconds = 1.0f;
        float fightAltarSeenAt = -1f;

        void FightWatch()
        {
            if (fightOver || room == null || t0 < 0f) return;
            float now = Time.time;
            if (guardian == null) { if (now - t0 > 5f) FightEnd("sin-jefe"); return; }
            if (fightStart < 0f)
            {
                if (guardian.Engaged) { fightStart = now; fightHp = fightHp0 = state.health; }
                else if (now - t0 > FightIdleSeconds) FightEnd("no-despierta");
                return;
            }
            if (state.health < fightHp) fightHits += fightHp - state.health;
            fightHp = state.health;
            if (guardian.Defeated) { if (fightWonAt < 0f) { fightWonAt = Time.unscaledTime; fightWonSecs = now - fightStart; } FightRewardWatch(); }
            else if (dying || state.health <= 0) FightEnd("derrota");
            else if (now - fightStart > FightLimitSeconds) FightEnd("tiempo");
        }

        // The fight is won: walk onto the woken altar, then report what the room gave (called under the ability panel too).
        void FightRewardWatch()
        {
            if (fightOver) return;
            float now = Time.unscaledTime;
            var gives = room.Def.gives ?? new string[0];
            var missing = new List<string>();
            foreach (var k in gives) if (!state.Has(k)) missing.Add(k);
            AltarEntity altar = null;
            foreach (var e in room.Entities) if (e is AltarEntity a && !IsFinalAltar(a)) { altar = a; break; }
            if (missing.Count == 0)
            {
                if (fightGotAt < 0f) { fightGotAt = now; fightReward = gives.Length == 0 ? "-" : "OK"; }
                if (now - fightGotAt < (gives.Length == 0 ? 0f : RewardShowSeconds)) return;
                if (gives.Length > 0 && Arg("-nucleoOut")) CaptureNamed("recompensa-" + room.Def.id);
                FightEnd("victoria");
                return;
            }
            if (now - fightWonAt > RewardWaitSeconds) { fightReward = (altar == null ? "sin-altar:" : "falta:") + string.Join(",", missing); FightEnd("victoria"); return; }
            if (altar == null || !altar.gameObject.activeInHierarchy) return;
            if (fightAltarSeenAt < 0f) fightAltarSeenAt = now;
            if (now - fightAltarSeenAt < RewardAltarDelay) return; // the reward comes down the shaft first
            var ab = altar.WorldBounds;
            giant.transform.position = new Vector3(ab.center.x, ab.min.y + 0.05f, giant.transform.position.z);
        }

        void FightEnd(string result)
        {
            fightOver = true;
            float secs = fightWonAt >= 0f ? fightWonSecs : fightStart < 0f ? 0f : Time.time - fightStart;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "[Combate] sala={0} resultado={1} t={2:F1} vida_jefe={3:F0} corazones={4}/{5} golpes_recibidos={6} puñetazos={7} saltos={8} reaccion={9:F2} modo={10} fase={11} estado={12} recompensa={13}",
                room.Def.id, result, secs, guardian != null ? guardian.Health : -1f, Mathf.Max(0, state.health), fightHp0, fightHits,
                fightPilot.Brain.Punches, fightPilot.Brain.Jumps, fightPilot.Config.reaction, fightPilot.Config.aggressive ? "atrevido" : "cauto", BossHazards.Phase, BossHazards.State, fightReward == "" ? "n/a" : fightReward));
            StartCoroutine(QuitSoon(1.5f));
        }
        string routeGoal = "B1", routeLabel = "RECORRIDO";
        const float RouteStillSeconds = 20f, RouteRoomSeconds = 150f, RouteDoneSeconds = 8f;
        string routeRoom; float routeRoomT, routeStillT, routeDoneT = -1f; Vector3 routeAnchor; bool routeOver;

        static Dictionary<string, List<PilotGiantInput.Step>> RouteSegments()
        {
            PilotGiantInput.Step S(PilotGiantInput.Kind k, float v = 0f) => new(k, v);
            var W = PilotGiantInput.Kind.Wait; var Wk = PilotGiantInput.Kind.WalkTo; var J = PilotGiantInput.Kind.JumpAt;
            var C = PilotGiantInput.Kind.Charge; var X = PilotGiantInput.Kind.ExitRight; var Up = PilotGiantInput.Kind.ClimbTo;
            var L = PilotGiantInput.Kind.WalkLeftTo; var JL = PilotGiantInput.Kind.JumpLeft; var Go = PilotGiantInput.Kind.GoTo;
            var T = PilotGiantInput.Kind.Talk;
            // Rooms walked more than once (the friend's loop, la-grieta.md GD1/GD2) have one segment per visit, told apart by
            // the keys held on entering (RoutePilot: "room?KEY,!KEY").
            return new()
            {
                // G1 (58 wide since campamento-grande): take the altar (PURIFICAR), purify the crust, out right.
                ["G1?!INSCRIPCION"] = new() { S(W, 0.6f), S(Wk, 29f), S(W, 1.5f), S(J, 36.5f), S(Wk, 48.5f), S(C, 0.7f), S(W, 1.6f), S(Wk, 60f) },
                // G2: over the pool, out right to G3.
                ["G2?!INSCRIPCION"] = new() { S(J, 24f), S(Wk, 46f) },
                // G3: up the ledges, purify the crust, out right to G4 (the "galeria" pilot, first half).
                ["G3"] = new() { S(W, 0.6f), S(J, 12.6f), S(J, 17.2f), S(J, 20.2f), S(Wk, 22.6f), S(C, 0.7f), S(W, 1.4f), S(X) },
                // G4: over the floor step (cols 3-5), crust (cols 14-16), cracked wall, thorn pit, save stone, out right to G6.
                ["G4"] = new() { S(PilotGiantInput.Kind.JumpTo, 4.5f), S(Wk, 12.4f), S(C, 0.7f), S(W, 1.4f), S(Wk, 19.4f), S(PilotGiantInput.Kind.Punch), S(J, 29.4f), S(J, 36.0f), S(X) },
                // G6: purify the root mother (LIANAS), climb the vine up to G7.
                ["G6"] = new() { S(W, 0.6f), S(Wk, 13f), S(C, 0.7f), S(W, 1.5f), S(Wk, 25.6f), S(Up, 30f) },
                // G7, first time: the glyph door is shut; off the vine, over the plugged pit, out right to the shrine (G9).
                ["G7?!INSCRIPCION"] = new() { S(W, 1f), S(Wk, 22f), S(J, 23.6f), S(Wk, 47f) },
                // G9: the altar (MEMORIA_1, INSCRIPCION), back out left.
                ["G9"] = new() { S(W, 0.6f), S(Wk, 18.6f), S(W, 4f), S(L, -6f) },
                // G7 with the inscription: jump the vine hole down to G6 onto the step, up the ledges on the left, out to the narrow crack (G8).
                ["G7?INSCRIPCION,!LEER"] = new() { S(L, 21.4f), S(JL, 1f), S(JL, 1f), S(L, 13.2f), S(JL, 1f), S(L, 8.6f), S(JL, 1f), S(L, -6f) },
                // G8: past the thorn sprout (the pilot breaks it), onto the slab, slam it: down to G2.
                ["G8?!LEER"] = new() { S(W, 0.6f), S(L, 4.2f), S(W, 0.4f), S(C, 0.7f), S(W, 3f) },
                // G2 from the slab hole: down the vines, over the bump, out left to the camp (G1).
                ["G2?INSCRIPCION,!LEER"] = new() { S(W, 1.2f), S(Go, 32.5f), S(JL, 1f), S(L, -6f) },
                // G1: to the friend; he reads the inscription (LEER). Then back out right.
                ["G1?INSCRIPCION,!LEER"] = new() { S(Go, 44.4f), S(JL, 1f), S(L, 14.6f), S(T, 5f), S(W, 1f), S(T, 5f), S(W, 1.5f), S(J, 36.5f), S(Wk, 60f) },
                // G2 with LEER: over the bump, up the vines and a jump off their top into G8 through the open slab.
                ["G2?LEER"] = new() { S(J, 24f), S(Go, 38.4f), S(Up, 15.5f), S(PilotGiantInput.Kind.Hop, 0.4f), S(Up, 30f) },
                // G8 from the hole: climb out, out right to G7.
                ["G8?LEER"] = new() { S(Up, 2.9f), S(J, 0f), S(Wk, 40f) },
                // G7 with LEER: down from the left ledges, a jump over the vine hole from the stair, up the right vines to the ledge, read the glyph door, up the shaft to G11.
                ["G7?LEER"] = new() { S(J, 15.6f), S(Go, 32.4f), S(Up, 11.8f), S(J, 0f), S(Go, 35.8f), S(W, 0.8f), S(T, 0.3f), S(W, 2f), S(Go, 40.5f), S(Up, 30f) },
                // G11: the guardian fight and the way out to G12 (the "jefe" pilot).
                ["G11"] = JefeScript(),
                // G12: walk into the drop down to B1.
                ["G12"] = new() { S(W, 0.6f), S(Wk, 14.5f), S(W, 3f) },
            };
        }

        // The route pilot fights the small enemies it meets: an enemy within a punch of the body (either side, about the
        // body's height) makes it stop, face it and punch (RoutePilot.Threat). Never while charging, slamming or climbing.
        int RouteThreat()
        {
            if (room == null) return 0;
            var a = giant.Motor.Action;
            if (a == GiantAction.Charging || a == GiantAction.Slam || a == GiantAction.Climbing || a == GiantAction.Ram) return 0;
            var c = giant.BodyBounds.center;
            float best = float.MaxValue; int dir = 0;
            foreach (var e in room.Entities)
            {
                if (e is not Nucleo.World.Enemies.Enemy en || !en.gameObject.activeInHierarchy || !en.Alive) continue;
                var b = en.HurtBounds;
                float dx = b.center.x - c.x, gap = Mathf.Abs(dx) - b.extents.x;
                if (gap < enemyCatalog.pilotReach && Mathf.Abs(b.center.y - c.y) < 1.2f + b.extents.y && gap < best) { best = gap; dir = dx >= 0f ? 1 : -1; }
            }
            return dir;
        }

        void RouteFail(string why)
        {
            if (routeOver) return;
            routeOver = true;
            Debug.Log($"{routeLabel} FALLO: {why} (t={Time.time - t0:F1} x={giant.transform.position.x:F1} y={giant.transform.position.y:F1} paso={route.Current})");
            Application.Quit(1);
        }

        float routeBossHealth = float.MaxValue;

        void RouteWatch()
        {
            if (routeOver || t0 < 0f) return;
            string id = room.Def.id;
            float now = Time.time;
            if (id != routeRoom)
            {
                Debug.Log($"[Recorrido] sala {id} t={now - t0:F2}");
                routeRoom = id; routeRoomT = now; routeStillT = now; routeAnchor = giant.transform.position; routeDoneT = -1f;
                if (id == routeGoal) { routeOver = true; Debug.Log($"{routeLabel} OK: llegada a {id} t={now - t0:F1}"); StartCoroutine(QuitSoon(2f)); }
                return;
            }
            if ((giant.transform.position - routeAnchor).sqrMagnitude > 1f) { routeAnchor = giant.transform.position; routeStillT = now; }
            if (talking != null || vetaScreen.Open || shopScreen.Open) routeStillT = now; // reading is progress
            // a boss losing health is progress too: a fight where the boss never moves keeps the pilot in one spot
            if (guardian != null) { if (guardian.Health < routeBossHealth - 0.01f) routeStillT = now; routeBossHealth = guardian.Health; } else routeBossHealth = float.MaxValue;
            if (now - routeStillT > RouteStillSeconds) RouteFail($"atascado en {id}: sin moverse {RouteStillSeconds:F0} s");
            else if (now - routeRoomT > RouteRoomSeconds) RouteFail($"atascado en {id}: {RouteRoomSeconds:F0} s en la sala");
            else if (!route.Done) routeDoneT = -1f;
            else if (route.Done)
            {
                if (routeDoneT < 0f) routeDoneT = now;
                else if (now - routeDoneT > RouteDoneSeconds) RouteFail($"sin salida: el recorrido acaba en {id}");
            }
        }

        IEnumerator QuitSoon(float seconds) { yield return new WaitForSecondsRealtime(seconds); Application.Quit(0); } // realtime: the ability panel freezes the world

        // ------------------------------------------------------------------ tour (tools/qa/galeria.sh)
        // -nucleoTour "G1,G2=nombre,...": several rooms in one launch. Each room is loaded (default entrance), the camera
        // settles for -nucleoTourSettle seconds (default 3, past the room title), one shot <out>/<nombre or id>.png is
        // taken, then the next room; the player quits after the last.
        readonly List<(string room, string name)> tour = new();

        void ParseTour()
        {
            foreach (var e in ArgValue("-nucleoTour", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = e.Split('=');
                tour.Add((p[0].Trim(), p.Length > 1 ? p[1].Trim() : p[0].Trim()));
            }
        }

        IEnumerator Tour()
        {
            float settle = float.Parse(ArgValue("-nucleoTourSettle", "3"), CultureInfo.InvariantCulture);
            while (t0 < 0f) yield return null;
            for (int i = 0; i < tour.Count; i++)
            {
                if (i > 0)
                {
                    if (FindRoom(tour[i].room, false) == null) { Debug.LogWarning($"[Zone] tour: no room {tour[i].room}"); continue; }
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    LoadRoom(tour[i].room, null, null);
                    PerfProbe.NoteLoad(tour[i].room, sw.Elapsed.TotalMilliseconds);
                }
                // the performance mode settles in real seconds and takes no shot (a read-back would be a measured spike)
                for (float t = 0f; t < settle; t += PerfProbe.Active ? Time.unscaledDeltaTime : Time.deltaTime) yield return null;
                if (!PerfProbe.Active) yield return Capture(Path.Combine(outDir, tour[i].name + ".png"), false);
            }
            Application.Quit();
        }

        // ------------------------------------------------------------------ capture
        // Capture timeline: game seconds since start plus the seconds frozen under the ability panel.
        /// <summary>The capture clock (-nucleoShots times): game seconds since start plus the frozen ones.</summary>
        public float ShotClock => t0 < 0f ? 0f : Time.time - t0 + modalClock;

        void ParseShots()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-nucleoShots")
                    foreach (string s in a[i + 1].Split(','))
                    {
                        string[] p = s.Split(':');
                        if (p.Length == 2) shots.Add((float.Parse(p[0], CultureInfo.InvariantCulture), p[1]));
                    }
                if (a[i] == "-nucleoOut") outDir = a[i + 1];
                if (a[i] == "-nucleoSeq")
                {
                    // "start:count:interval:prefix" adds count shots, prefix000, prefix001..., every interval seconds
                    string[] p = a[i + 1].Split(':');
                    float st = float.Parse(p[0], CultureInfo.InvariantCulture), iv = float.Parse(p[2], CultureInfo.InvariantCulture);
                    for (int k = 0, n = int.Parse(p[1]); k < n; k++) shots.Add((st + k * iv, p[3] + k.ToString("000")));
                }
            }
            if (Array.IndexOf(a, "-nucleoMute") >= 0) AudioListener.volume = 0f;
            shots.Sort((x, y) => x.t.CompareTo(y.t));
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.persistentDataPath, "shots");
        }

        /// <summary>QA (<c>-nucleoStoryShots</c>): a capture named <paramref name="name"/> at the end of this frame, into
        /// <c>-nucleoOut</c>; <paramref name="quitAfter"/> quits the player once it is written.</summary>
        public void CaptureNamed(string name, bool quitAfter = false) => StartCoroutine(Capture(Path.Combine(outDir, name + ".png"), quitAfter));

        /// <summary>True when every held vignette is captured at its hold point (<c>-nucleoStoryShots</c>).</summary>
        public static bool StoryShots => Arg("-nucleoStoryShots");

        void CaptureIfDue()
        {
            if (t0 < 0 || shots.Count == 0) return;
            float t = ShotClock;
            if (t < shots[0].t) return;
            var s = shots[0]; shots.RemoveAt(0);
            StartCoroutine(Capture(Path.Combine(outDir, s.name + ".png"), shots.Count == 0));
        }

        IEnumerator Capture(string path, bool quitAfter)
        {
            yield return new WaitForEndOfFrame();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[Zone] shot {path} room={room.Def.id}");
            Destroy(tex);
            if (quitAfter) Application.Quit();
        }
    }
}
