using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nucleo.EditorTools
{
    /// <summary>How one kind of synthesised clip (Assets/Audio/&lt;Folder&gt;) is imported. See tools/audio/README.md
    /// "Importación en Unity" for the reasoning and the measured sizes.</summary>
    public readonly struct AudioImportRule
    {
        /// <summary>How the clip sits in memory: decoded PCM, compressed and decoded while playing, or read from disk.</summary>
        public readonly AudioClipLoadType loadType;
        /// <summary>Codec of the build data.</summary>
        public readonly AudioCompressionFormat format;
        /// <summary>Vorbis quality (0..1).</summary>
        public readonly float quality;
        /// <summary>Load the clip data with the scene instead of on its first Play (which stalls the main thread).</summary>
        public readonly bool preload;
        /// <summary>Load the clip data on a worker thread (playback waits for it) instead of blocking the scene load.</summary>
        public readonly bool loadInBackground;

        /// <summary>Builds a rule.</summary>
        public AudioImportRule(AudioClipLoadType loadType, AudioCompressionFormat format, float quality, bool preload, bool loadInBackground)
        {
            this.loadType = loadType; this.format = format; this.quality = quality;
            this.preload = preload; this.loadInBackground = loadInBackground;
        }
    }

    /// <summary>The import rule for every clip in Assets/Audio, by folder (pure: no importer access, unit-tested).</summary>
    public static class AudioImportRules
    {
        /// <summary>Root of the synthesised audio (tools/audio/build.sh writes here).</summary>
        public const string Root = "Assets/Audio/";

        /// <summary>Long music loops (26 clips, 34-60 s, 22.05 kHz stereo): kept as Vorbis in memory (~12 MB) and decoded
        /// while playing (at most two at once, during a crossfade). Decompress On Load would hold up to ~94 MB of PCM and
        /// decode a whole track on the main thread the first time it plays (a stall on entering a zone or a boss room).
        /// Not Streaming: the boss phase change starts the next clip at the playing one's sample (timeSamples), which wants
        /// the data in memory, and Streaming would only save those ~12 MB. Preloaded with the scene (a 0.5 MB read each).</summary>
        public static readonly AudioImportRule Music = new(AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.7f, true, false);

        /// <summary>Ambience beds (7 mono loops, 12-24 s): Vorbis in memory, decoded while playing (two beds at most).</summary>
        public static readonly AudioImportRule Ambience = new(AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 1f, true, false);

        /// <summary>Short one-shots (Sfx, Voice): decoded once to PCM so playing costs no CPU (many at once, 16-voice pool);
        /// preloaded on a worker thread so neither the scene load nor the first hit stalls.</summary>
        public static readonly AudioImportRule OneShot = new(AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.Vorbis, 1f, true, true);

        /// <summary>The rule for <paramref name="assetPath"/>, or null when the path is not under a known Assets/Audio folder
        /// (such clips keep whatever the Inspector says).</summary>
        public static AudioImportRule? For(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            var p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Root, System.StringComparison.Ordinal)) return null;
            var rest = p.Substring(Root.Length);
            int slash = rest.IndexOf('/');
            if (slash <= 0) return null;
            switch (rest.Substring(0, slash))
            {
                case "Music": return Music;
                case "Ambience": return Ambience;
                case "Sfx":
                case "Voice": return OneShot;
                default: return null;
            }
        }
    }

    /// <summary>Applies <see cref="AudioImportRules"/> on every import of a clip in Assets/Audio, so a regenerated or new
    /// WAV never needs its settings set by hand. Bump <see cref="Version"/> when a rule changes.</summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        /// <summary>Postprocessor version: changing it reimports the audio.</summary>
        public const uint Version = 1;

        /// <inheritdoc/>
        public override uint GetVersion() => Version;

        void OnPreprocessAudio()
        {
            var rule = AudioImportRules.For(assetPath);
            if (rule.HasValue) Apply((AudioImporter)assetImporter, rule.Value);
        }

        /// <summary>Writes <paramref name="rule"/> into the importer's default settings; true if anything changed.</summary>
        public static bool Apply(AudioImporter importer, AudioImportRule rule)
        {
            var s = importer.defaultSampleSettings;
            bool changed = s.loadType != rule.loadType || s.compressionFormat != rule.format
                || !Mathf.Approximately(s.quality, rule.quality) || s.preloadAudioData != rule.preload
                || importer.loadInBackground != rule.loadInBackground;
            if (!changed) return false;
            s.loadType = rule.loadType; s.compressionFormat = rule.format; s.quality = rule.quality; s.preloadAudioData = rule.preload;
            importer.defaultSampleSettings = s;
            importer.loadInBackground = rule.loadInBackground;
            return true;
        }

        /// <summary>Batch entry (-executeMethod Nucleo.EditorTools.AudioImport.ApplyAll): applies the rules to every clip in
        /// Assets/Audio whose .meta disagrees and reimports it, so the committed .meta files match the rules.</summary>
        [MenuItem("Nucleo/Audio/Apply import rules")]
        public static void ApplyAll()
        {
            var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p);
            int n = 0, changed = 0;
            foreach (var path in paths)
            {
                var rule = AudioImportRules.For(path);
                if (!rule.HasValue || !(AssetImporter.GetAtPath(path) is AudioImporter ai)) continue;
                n++;
                if (Apply(ai, rule.Value)) { changed++; ai.SaveAndReimport(); }
            }
            Debug.Log($"[AudioImport] {n} clips, {changed} updated");
        }
    }
}
