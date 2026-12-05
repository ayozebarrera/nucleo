using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.Audio
{
    /// <summary>
    /// Nucleo's small audio player: pooled one-shots with random variants, a crossfading music deck, two ambience layers,
    /// named loops (charge_loop) and one spoken phrase per dialogue line. Clips come from Assets/Audio (synthesised by
    /// tools/audio/build.sh) and are looked up by file name. Mostly 2D: one-shots get a small spatial blend only.
    /// </summary>
    public sealed class NucleoAudio : MonoBehaviour
    {
        /// <summary>Command-line flag that mutes all audio (hidden test runs).</summary>
        public const string MuteArg = "-nucleoMute";
        /// <summary>Command-line flag that logs every sound started (name, volume, time) to Player.log, so a muted pilot
        /// run can prove each cue fires at the right moment.</summary>
        public const string LogArg = "-nucleoAudioLog";

        /// <summary>The most recently initialised instance (null when none is alive).</summary>
        public static NucleoAudio Current { get; private set; }

        static bool muted, logPlays;

        /// <summary>Global mute. Setting it drives <see cref="AudioListener.volume"/>; it starts true when the game was
        /// launched with <see cref="MuteArg"/>.</summary>
        public static bool Muted
        {
            get => muted;
            set { muted = value; AudioListener.volume = value ? 0f : 1f; }
        }

        /// <summary>The player's music gain from the Options screen (0..1; 0 under <see cref="Muted"/>, the flag wins).
        /// Read every frame, so a slider moves the playing music at once.</summary>
        public static float UserMusic => Nucleo.World.SettingsStore.Current.MusicOut(muted);
        /// <summary>The player's effects gain (one-shots, loops, ambience, voices, menu sounds); 0 under <see cref="Muted"/>.</summary>
        public static float UserSfx => Nucleo.World.SettingsStore.Current.SfxOut(muted);

        [Tooltip("Gain applied to every one-shot.")] public float sfxVolume = 1f;
        [Tooltip("Gain applied to the music deck.")] public float musicVolume = 0.55f;
        [Tooltip("Gain applied to both ambience layers.")] public float ambienceVolume = 0.8f;
        [Tooltip("Gain applied to dialogue phrases.")] public float voiceVolume = 1f;
        [Tooltip("Spatial blend of one-shots (0 = pure 2D).")] [Range(0f, 1f)] public float spatialBlend = 0.1f;
        [Tooltip("Random pitch variation of a dialogue phrase (± fraction); small, so the voice keeps its formants.")]
        public float voicePitchJitter = 0.03f;

        const int PoolSize = 16;
        static readonly Regex VariantSuffix = new(@"^(.*)_(\d+)$");

        readonly Dictionary<string, AudioClip> clips = new(StringComparer.Ordinal);
        readonly Dictionary<string, List<AudioClip>> variants = new(StringComparer.Ordinal);
        readonly Dictionary<string, int> lastVariant = new(StringComparer.Ordinal);
        readonly Dictionary<string, FadingSource> loops = new(StringComparer.Ordinal);
        readonly HashSet<string> warned = new(StringComparer.Ordinal);

        AudioSource[] pool;
        string[] poolGroup;
        float[] poolStarted;
        readonly List<AudioMix.Voice> poolState = new();
        readonly List<Pending> pending = new();
        AudioMix mix = new();
        float duckLevel = 1f, duckUntil = -1f;
        bool duckLogged;
        Deck music, ambience, ambience2;
        FadingSource[] voice;
        int voiceNext;
        readonly Dictionary<string, int> lastPhrase = new(StringComparer.Ordinal);
        readonly List<float> phraseLengths = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Play Mode can skip the domain reload (Unity 6.6 default), so statics are reset by hand.
            Current = null;
            muted = false;
            logPlays = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ReadCommandLine()
        {
            foreach (var a in Environment.GetCommandLineArgs())
            {
                if (string.Equals(a, MuteArg, StringComparison.OrdinalIgnoreCase)) Muted = true;
                if (string.Equals(a, LogArg, StringComparison.OrdinalIgnoreCase)) logPlays = true;
            }
        }

        /// <summary>Creates a GameObject with a <see cref="NucleoAudio"/> under <paramref name="parent"/> (or at the
        /// scene root) and initialises it with <paramref name="clipSet"/>.</summary>
        public static NucleoAudio Create(AudioClip[] clipSet, Transform parent = null, AudioMix mixSettings = null)
        {
            var go = new GameObject("NucleoAudio");
            if (parent != null) go.transform.SetParent(parent, false);
            var a = go.AddComponent<NucleoAudio>();
            if (mixSettings != null) a.Configure(mixSettings);
            a.Init(clipSet);
            return a;
        }

        /// <summary>The mix settings in use (Assets/Nucleo/Data/audio-mix.json, design/audio/mezcla.md section 5).</summary>
        public AudioMix Mix => mix;

        /// <summary>True when the game was started with <see cref="LogArg"/> (every sound started is logged).</summary>
        public static bool Logging => logPlays;

        /// <summary>Applies the mix settings: bus gains and the music ducking.</summary>
        public void Configure(AudioMix settings)
        {
            mix = settings ?? new AudioMix();
            sfxVolume = mix.sfxVolume; musicVolume = mix.musicVolume; ambienceVolume = mix.ambienceVolume; voiceVolume = mix.voiceVolume;
        }

        /// <summary>Ducks the music to <see cref="AudioMix.duckGain"/> for <paramref name="seconds"/> (unscaled), e.g.
        /// under altar_pickup so its motif does not clash with the theme. A voice phrase ducks on its own.</summary>
        public void Duck(float seconds)
        {
            duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + Mathf.Max(0f, seconds));
            duckLogged = false;
        }

        /// <summary>Registers the clips by name. Names ending in _N (step_stone_1, voice_friend_03) also form a variant
        /// group under the prefix (step_stone, voice_friend). Can be called again to replace the set.</summary>
        public void Init(AudioClip[] clipSet)
        {
            EnsureSources();
            clips.Clear();
            variants.Clear();
            lastVariant.Clear();
            lastPhrase.Clear();
            if (clipSet != null)
            {
                foreach (var c in clipSet)
                {
                    if (c == null) continue;
                    clips[c.name] = c;
                    var m = VariantSuffix.Match(c.name);
                    if (!m.Success) continue;
                    var key = m.Groups[1].Value;
                    if (!variants.TryGetValue(key, out var list)) variants[key] = list = new List<AudioClip>();
                    list.Add(c);
                }
            }
            foreach (var list in variants.Values) list.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            Current = this;
        }

        /// <summary>Raised for every world one-shot with the clip, its mix volume (without the player's own setting, so
        /// a muted run reports it too) and where it plays. The press recording (-nucleoRecord) writes them down.</summary>
        public static event System.Action<string, float, Vector3> Played;

        /// <summary>Plays a one-shot. <paramref name="name"/> is a clip name or a variant prefix (a random variant is
        /// picked, never the same one twice in a row). Pitch varies by up to ±<paramref name="pitchJitter"/>.</summary>
        public void Play(string name, Vector3 at, float volume = 1f, float pitchJitter = 0.05f)
        {
            var clip = Pick(name);
            if (clip == null) return;
            Played?.Invoke(clip.name, volume * sfxVolume, at);
            PlayClip(name, clip, at, volume * sfxVolume * UserSfx, pitchJitter, spatialBlend);
        }

        /// <summary>A menu sound (ui_open, ui_move, ui_confirm): pure 2D, no pitch change; plays while the game is paused.</summary>
        public void PlayUi(string name, float volume = 1f)
        {
            var clip = Pick(name);
            if (clip == null) return;
            PlayClip(name, clip, Vector3.zero, volume * sfxVolume * UserSfx, 0f, 0f);
        }

        /// <summary><see cref="PlayUi"/> on the current instance (nothing without one). Menus call this.</summary>
        public static void Ui(string name, float volume = 1f) => Current?.PlayUi(name, volume);

        /// <summary>Plays a one-shot after <paramref name="delay"/> seconds of game time (frozen while paused), e.g. a second layer that should not
        /// mask the first one's attack.</summary>
        public void PlayAfter(float delay, string name, Vector3 at, float volume = 1f, float pitchJitter = 0.05f)
        {
            if (delay <= 0f) { Play(name, at, volume, pitchJitter); return; }
            pending.Add(new Pending { at = Time.time + delay, name = name, pos = at, volume = volume, jitter = pitchJitter });
        }

        /// <summary>Crossfades the music deck to the looping clip <paramref name="name"/> over <paramref name="fade"/>
        /// seconds. Null or empty fades the music out. Asking for the track already playing does nothing.</summary>
        /// <param name="sync">Start the new clip at the playback position of the current one (for two intensities of
        /// one boss theme rendered on the same grid: the change lands on the beat).</param>
        public void SetMusic(string name, float fade = 1.5f, bool sync = false)
        {
            EnsureSources();
            musicAfterAt = -1f;
            LogBed("music", name, 1f);
            music.Set(string.IsNullOrEmpty(name) ? null : Find(name), 1f, fade, sync);
        }

        /// <summary>Plays <paramref name="name"/> after <paramref name="delay"/> seconds of game time (e.g. the zone
        /// theme after a short silence once a boss falls). Any SetMusic before then cancels it.</summary>
        public void SetMusicAfter(float delay, string name, float fade = 1.5f)
        {
            musicAfterAt = Time.time + Mathf.Max(0f, delay);
            musicAfterName = name; musicAfterFade = fade;
        }

        float musicAfterAt = -1f, musicAfterFade;
        string musicAfterName;

        /// <summary>Sets the main ambience bed (cave_drone): crossfades to <paramref name="name"/> at
        /// <paramref name="volume"/>, or only ramps the volume when that bed already plays. Null or empty fades it out.</summary>
        public void SetAmbience(string name, float volume, float fade = 1f)
        {
            EnsureSources();
            LogBed("ambience", name, volume);
            ambience.Set(string.IsNullOrEmpty(name) ? null : Find(name), volume, fade);
        }

        /// <summary>Second ambience layer over the bed, for water_flow or corruption_hum. Same rules as
        /// <see cref="SetAmbience"/>; use volume 0 or a null name to fade it out.</summary>
        public void SetAmbience2(string name, float volume, float fade = 1f)
        {
            EnsureSources();
            LogBed("ambience2", name, volume);
            ambience2.Set(string.IsNullOrEmpty(name) ? null : Find(name), volume, fade);
        }

        /// <summary>Starts the looping clip <paramref name="name"/> (e.g. charge_loop) if it is not already running.</summary>
        public void StartLoop(string name, float volume = 1f)
        {
            if (loops.TryGetValue(name, out var l) && l.Playing) { l.FadeTo(volume * sfxVolume, 0.05f); return; }
            var clip = Find(name);
            if (clip == null) return;
            if (l == null)
            {
                l = new FadingSource(NewSource("Loop " + name, true));
                loops[name] = l;
            }
            l.Start(clip, 0f);
            l.FadeTo(volume * sfxVolume, 0.05f);
        }

        readonly Dictionary<string, string> loggedBed = new(StringComparer.Ordinal);

        // With -nucleoAudioLog: one line when a bed or the music changes clip (not on every volume ramp).
        void LogBed(string deck, string name, float volume)
        {
            if (!logPlays) return;
            string key = string.IsNullOrEmpty(name) || volume <= 0f ? "(off)" : name;
            if (loggedBed.TryGetValue(deck, out var was) && was == key) return;
            loggedBed[deck] = key;
            Debug.Log($"[NucleoAudio] {deck} {key} vol={volume:F2} t={Time.time:F2}");
        }

        /// <summary>Stops the loop <paramref name="name"/> with a short fade.</summary>
        public void StopLoop(string name)
        {
            if (loops.TryGetValue(name, out var l)) l.FadeTo(0f, 0.12f, stopAtZero: true);
        }

        /// <summary>Says ONE short phrase of the speaker <paramref name="voiceId"/> for a dialogue line that just started
        /// (Hollow Knight style; the text then types in silence). The phrase comes from voice_&lt;id&gt;_NN, or
        /// voice_&lt;id&gt;_q_NN when the line is a question and such clips exist, picked by length to roughly match the
        /// line (<see cref="Nucleo.Gameplay.DialogueVoice"/>). A phrase still sounding is faded out quickly.
        /// Empty <paramref name="voiceId"/>: silent.</summary>
        public void Utter(string voiceId, string line)
        {
            bool q = Nucleo.Gameplay.DialogueVoice.IsQuestion(line);
            string group = Nucleo.Gameplay.DialogueVoice.GroupFor(voiceId, q);
            if (group != null && q && !variants.ContainsKey(group)) group = Nucleo.Gameplay.DialogueVoice.GroupFor(voiceId, false);
            if (group == null || !variants.TryGetValue(group, out var list) || list.Count == 0) return;
            duckLogged = false;
            phraseLengths.Clear();
            foreach (var c in list) phraseLengths.Add(c.length);
            int last = lastPhrase.TryGetValue(group, out var l) ? l : -1;
            int i = Nucleo.Gameplay.DialogueVoice.Pick(phraseLengths, Nucleo.Gameplay.DialogueVoice.TargetSeconds(line), last,
                UnityEngine.Random.value);
            if (i < 0) return;
            lastPhrase[group] = i;
            Debug.Log($"[NucleoAudio] utter {list[i].name} ({list[i].length:F2}s) for a line of {line?.Length ?? 0} chars");
            EnsureSources();
            voice[voiceNext].FadeTo(0f, 0.06f, stopAtZero: true);
            voiceNext = 1 - voiceNext;
            var s = voice[voiceNext];
            s.Source.pitch = 1f + UnityEngine.Random.Range(-voicePitchJitter, voicePitchJitter);
            s.Start(list[i], voiceVolume);
            s.FadeTo(voiceVolume, 0f);
        }

        /// <summary>True when a clip or variant group called <paramref name="name"/> was registered.</summary>
        public bool Has(string name) => clips.ContainsKey(name) || variants.ContainsKey(name);

        void Awake() => EnsureSources();

        // One line in Player.log so an unattended (muted) run can still tell whether the game can be heard at all.
        void Start() => Debug.Log($"[NucleoAudio] clips {clips.Count}, listeners {FindObjectsByType<AudioListener>().Length}, muted {Muted}");

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (musicAfterAt >= 0f && Time.time >= musicAfterAt) SetMusic(musicAfterName, musicAfterFade);
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.time < pending[i].at) continue; // game time: a pilot run (fixed capture step) runs faster than real time
                var p = pending[i];
                pending.RemoveAt(i);
                Play(p.name, p.pos, p.volume, p.jitter);
            }
            // Ducking (mezcla.md 5.2): the music drops -6 dB while a phrase sounds or a big cue asked for it (Duck).
            bool talking = voice != null && (voice[0].Source.isPlaying || voice[1].Source.isPlaying);
            bool ducked = talking || Time.unscaledTime < duckUntil;
            duckLevel = mix.DuckStep(duckLevel, ducked, dt);
            if (ducked && !duckLogged && logPlays) { duckLogged = true; Debug.Log($"[NucleoAudio] duck music x{mix.duckGain:F2} ({(talking ? "voice" : "cue")}) t={Time.time:F2}"); }
            float userSfx = UserSfx;
            music?.Tick(dt, musicVolume * duckLevel * UserMusic);
            ambience?.Tick(dt, ambienceVolume * userSfx);
            ambience2?.Tick(dt, ambienceVolume * userSfx);
            foreach (var l in loops.Values) l.Tick(dt, userSfx);
            if (voice != null) foreach (var v in voice) v.Tick(dt, userSfx);
        }

        void EnsureSources()
        {
            if (pool != null) return;
            pool = new AudioSource[PoolSize];
            poolGroup = new string[PoolSize];
            poolStarted = new float[PoolSize];
            for (int i = 0; i < PoolSize; i++) pool[i] = NewSource("OneShot " + i, false);
            music = new Deck(NewSource("Music A", true), NewSource("Music B", true));
            ambience = new Deck(NewSource("Ambience A", true), NewSource("Ambience B", true));
            ambience2 = new Deck(NewSource("Ambience2 A", true), NewSource("Ambience2 B", true));
            voice = new[] { new FadingSource(NewSource("Voice A", false)), new FadingSource(NewSource("Voice B", false)) };
        }

        AudioSource NewSource(string label, bool loop)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 10f;
            s.maxDistance = 80f;
            return s;
        }

        void PlayClip(string group, AudioClip clip, Vector3 at, float volume, float pitchJitter, float blend)
        {
            EnsureSources();
            if (logPlays) Debug.Log($"[NucleoAudio] play {clip.name} ({group}) vol={volume:F2} t={Time.time:F2}");
            // AudioMix.ChooseSlot (mezcla.md 5.3): the clip's own oldest instance once it has its limit sounding, else a
            // free voice, else the oldest voice that is not protected (hurt, death, boss_defeat).
            poolState.Clear();
            for (int i = 0; i < PoolSize; i++)
                poolState.Add(new AudioMix.Voice { playing = pool[i].isPlaying, group = poolGroup[i], started = poolStarted[i] });
            int slot = mix.ChooseSlot(poolState, group, out bool limited);
            if (limited && logPlays) Debug.Log($"[NucleoAudio] limit {group} (max {mix.LimitFor(group)}): reusing its oldest instance");
            var s = pool[slot];
            poolGroup[slot] = group;
            poolStarted[slot] = Time.unscaledTime;
            s.Stop();

            s.transform.position = at;
            s.spatialBlend = blend;
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume);
            s.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            s.Play();
        }

        AudioClip Pick(string name)
        {
            if (variants.TryGetValue(name, out var list) && list.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, list.Count);
                if (list.Count > 1 && lastVariant.TryGetValue(name, out var last) && i == last)
                    i = (i + 1 + UnityEngine.Random.Range(0, list.Count - 1)) % list.Count;
                lastVariant[name] = i;
                return list[i];
            }
            return Find(name);
        }

        AudioClip Find(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            if (variants.TryGetValue(name, out var list) && list.Count > 0) return list[0];
            if (warned.Add(name)) Debug.LogWarning($"NucleoAudio: no clip named '{name}'.");
            return null;
        }

        struct Pending { public float at, volume, jitter; public string name; public Vector3 pos; }

        /// <summary>One AudioSource with a linear volume ramp (unscaled time).</summary>
        sealed class FadingSource
        {
            public readonly AudioSource Source;
            float level, target, rate;
            bool stopAtZero;

            public FadingSource(AudioSource s) { Source = s; }

            public bool Playing => Source.isPlaying && !(stopAtZero && target <= 0f);
            public AudioClip Clip => Source.clip;

            public void Start(AudioClip clip, float startLevel)
            {
                Source.clip = clip;
                level = startLevel;
                Source.volume = 0f;
                stopAtZero = false;
                Source.Play();
            }

            public void FadeTo(float to, float seconds, bool stopAtZero = false)
            {
                target = to;
                this.stopAtZero = stopAtZero;
                rate = seconds <= 0f ? float.MaxValue : Mathf.Max(Mathf.Abs(to - level), 0.0001f) / seconds;
            }

            public void Tick(float dt, float gain)
            {
                level = Mathf.MoveTowards(level, target, rate * dt);
                Source.volume = Mathf.Clamp01(level * gain);
                if (stopAtZero && level <= 0f && Source.isPlaying) Source.Stop();
            }
        }

        /// <summary>Two FadingSources that crossfade when the clip changes.</summary>
        sealed class Deck
        {
            readonly FadingSource a, b;
            FadingSource active;

            public Deck(AudioSource sa, AudioSource sb)
            {
                a = new FadingSource(sa);
                b = new FadingSource(sb);
                active = a;
            }

            public void Set(AudioClip clip, float volume, float fade, bool sync = false)
            {
                if (clip == null || volume <= 0f)
                {
                    a.FadeTo(0f, fade, true);
                    b.FadeTo(0f, fade, true);
                    return;
                }
                if (active.Playing && active.Clip == clip) { active.FadeTo(volume, fade); return; }
                var was = active;
                active.FadeTo(0f, fade, true);
                active = active == a ? b : a;
                active.Start(clip, 0f);
                if (sync && was.Source.isPlaying && was.Clip != null && clip.samples > 0)
                    active.Source.timeSamples = was.Source.timeSamples % clip.samples;
                active.FadeTo(volume, fade);
            }

            public void Tick(float dt, float gain)
            {
                a.Tick(dt, gain);
                b.Tick(dt, gain);
            }
        }
    }
}
