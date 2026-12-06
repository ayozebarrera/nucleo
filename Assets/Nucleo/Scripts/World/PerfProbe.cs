using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Nucleo.Gameplay;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace Nucleo.World
{
    /// <summary>
    /// Performance mode (tools/qa/rendimiento.sh): <c>-nucleoPerf &lt;out.csv&gt;</c> records every frame's time and the
    /// profiler counters the player exposes, labelled by room (or <c>-nucleoPerfLabel</c> + room for boss fights), and on
    /// quit writes <c>out.csv</c> (per frame), <c>out.rooms.csv</c> (per section, <see cref="PerfStats"/>) and
    /// <c>out.info.txt</c> (which counters were valid, startup, room loads, GC collections, memory).
    /// vsync and the 60 fps cap are switched off to measure headroom unless <c>-nucleoPerfVsync</c> keeps the real settings.
    /// <c>-nucleoPerfSeconds &lt;s&gt;</c> quits after that many real seconds. Observations only: nothing is judged here.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        /// <summary>True when the performance mode is on (set by <see cref="Install"/>).</summary>
        public static bool Active { get; private set; }
        static PerfProbe instance;

        Func<string> label;
        string outPath, prefix = "", lastId, curLabel;
        float sectionStart, quitAfter = -1f, firstFrameAt = -1f;
        bool written, keepVsync;
        // -nucleoPerfProfile <file.raw> (development builds): 120 frames of the profiler's binary log from 6 s in, for
        // tools/qa/rendimiento.sh --perfil (Nucleo.EditorTools.PerfProfileReport reads it: who allocates, per method).
        string profilePath; int profileFrames = -1;
        float countAt = -1f;
        int gcCollectStart;
        long gcHeapLast = -1;
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly List<PerfFrame> frames = new(1 << 19);
        readonly List<string> loads = new();
        ProfilerRecorder gcRec, mainRec, dcRec, batchRec, setPassRec, triRec, usedRec;

        /// <summary>Adds the probe when <c>-nucleoPerf</c> is on the command line. <paramref name="sectionId"/> names the
        /// current section each frame (room id; "titulo" over the title).</summary>
        public static void Install(GameObject host, Func<string> sectionId)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nucleoPerf");
            if (i < 0) return;
            var p = host.AddComponent<PerfProbe>();
            p.label = sectionId;
            p.outPath = i + 1 < a.Length && !a[i + 1].StartsWith("-", StringComparison.Ordinal) ? a[i + 1] : Path.Combine(Application.persistentDataPath, "perf.csv");
            int li = Array.IndexOf(a, "-nucleoPerfLabel"); if (li >= 0 && li + 1 < a.Length) p.prefix = a[li + 1];
            int si = Array.IndexOf(a, "-nucleoPerfSeconds");
            if (si >= 0 && si + 1 < a.Length && float.TryParse(a[si + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float s)) p.quitAfter = s;
            p.keepVsync = Array.IndexOf(a, "-nucleoPerfVsync") >= 0;
            int pi = Array.IndexOf(a, "-nucleoPerfProfile"); if (pi >= 0 && pi + 1 < a.Length) p.profilePath = a[pi + 1];
            Active = true; instance = p;
        }

        /// <summary>Notes how long a room took to load (synchronous LoadRoom), in milliseconds.</summary>
        public static void NoteLoad(string room, double ms)
        {
            if (instance != null) instance.loads.Add(room + "," + ms.ToString("F1", CultureInfo.InvariantCulture));
        }

        void Start()
        {
            if (!keepVsync) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            dcRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            usedRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gcCollectStart = GC.CollectionCount(0);
            Debug.Log($"[Perf] on -> {outPath} (vsync {QualitySettings.vSyncCount}, targetFrameRate {Application.targetFrameRate})");
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (firstFrameAt < 0f) { firstFrameAt = now; Debug.Log($"[Perf] first frame at {now:F2} s since start"); }
            string id = label?.Invoke() ?? "";
            if (!ReferenceEquals(id, lastId)) { lastId = id; curLabel = prefix + id; sectionStart = now; countAt = now + 0.5f; }
            // half a second into each section: how many engine objects are alive (leak check across rooms)
            if (countAt > 0f && now >= countAt) { countAt = -1f; LogObjects(curLabel); }
            // The managed heap growth since the last frame: the fallback when the GC counter is absent (release players).
            // A frame where the heap shrank had a collection: its allocations are unknown (-1).
            long heap = GC.GetTotalMemory(false);
            long gcFallback = gcHeapLast < 0 || heap < gcHeapLast ? -1 : heap - gcHeapLast;
            gcHeapLast = heap;
            // CPU main / render thread and GPU times of a recent frame (PlayerSettings.enableFrameTimingStats, test builds).
            FrameTimingManager.CaptureFrameTimings();
            bool ft = FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].cpuMainThreadFrameTime > 0;
            frames.Add(new PerfFrame
            {
                label = curLabel,
                sinceStart = now - sectionStart,
                ms = Time.unscaledDeltaTime * 1000f,
                mainMs = ft ? (float)timing[0].cpuMainThreadFrameTime : mainRec.Valid ? mainRec.LastValue / 1e6f : -1f,
                renderMs = ft ? (float)timing[0].cpuRenderThreadFrameTime : -1f,
                gpuMs = ft ? (float)timing[0].gpuFrameTime : -1f,
                presentWaitMs = ft ? (float)timing[0].cpuMainThreadPresentWaitTime : -1f,
                gcBytes = gcRec.Valid ? gcRec.LastValue : gcFallback,
                drawCalls = dcRec.Valid ? (int)dcRec.LastValue : -1,
                batches = batchRec.Valid ? (int)batchRec.LastValue : -1,
                setPass = setPassRec.Valid ? (int)setPassRec.LastValue : -1,
                triangles = triRec.Valid ? triRec.LastValue : -1,
                usedBytes = usedRec.Valid ? usedRec.LastValue : Profiler.GetTotalAllocatedMemoryLong(),
            });
            if (profilePath != null && Debug.isDebugBuild)
            {
                if (profileFrames < 0 && now - firstFrameAt > 6f)
                {
                    Profiler.logFile = profilePath; Profiler.enableBinaryLog = true; Profiler.enabled = true; profileFrames = 0;
                    Debug.Log("[Perf] profiler log -> " + profilePath);
                }
                else if (profileFrames >= 0 && ++profileFrames == 120) { Profiler.enabled = false; Profiler.logFile = ""; Profiler.enableBinaryLog = false; profilePath = null; Debug.Log("[Perf] profiler log closed"); }
            }
            if (quitAfter > 0f && now - firstFrameAt > quitAfter) { Write(); Application.Quit(0); quitAfter = -1f; }
        }

        void OnApplicationQuit() => Write();

        static void LogObjects(string section)
        {
            long texBytes = 0;
            var tex = Resources.FindObjectsOfTypeAll<Texture>();
            foreach (var t in tex) texBytes += Profiler.GetRuntimeMemorySizeLong(t);
            Debug.Log($"[Perf] objects {section} meshes={Resources.FindObjectsOfTypeAll<Mesh>().Length} materials={Resources.FindObjectsOfTypeAll<Material>().Length} " +
                      $"textures={tex.Length} gameobjects={Resources.FindObjectsOfTypeAll<GameObject>().Length} audio={Resources.FindObjectsOfTypeAll<AudioClip>().Length} " +
                      $"texture_mb={(texBytes / 1048576.0).ToString("F1", CultureInfo.InvariantCulture)} mono_mb={(Profiler.GetMonoUsedSizeLong() / 1048576.0).ToString("F1", CultureInfo.InvariantCulture)} " +
                      $"gfx_mb={(Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576.0).ToString("F1", CultureInfo.InvariantCulture)}");
        }

        void Write()
        {
            if (written) return;
            written = true;
            try
            {
                var c = CultureInfo.InvariantCulture;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
                using (var w = new StreamWriter(outPath, false))
                {
                    w.WriteLine("label,since_start_s,ms,main_ms,render_ms,gpu_ms,gc_bytes,draw_calls,batches,setpass,triangles,used_mb");
                    foreach (var f in frames)
                        w.WriteLine(string.Join(",", f.label, f.sinceStart.ToString("F3", c), f.ms.ToString("F3", c), f.mainMs.ToString("F3", c), f.renderMs.ToString("F3", c), f.gpuMs.ToString("F3", c),
                            f.gcBytes.ToString(c), f.drawCalls.ToString(c), f.batches.ToString(c), f.setPass.ToString(c), f.triangles.ToString(c),
                            f.usedBytes < 0 ? "-1" : (f.usedBytes / 1048576.0).ToString("F1", c)));
                }
                string stem = outPath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? outPath.Substring(0, outPath.Length - 4) : outPath;
                var sb = new StringBuilder();
                sb.AppendLine(PerfStats.CsvHeader);
                foreach (var s in PerfStats.Summarize(frames)) sb.AppendLine(PerfStats.CsvRow(s));
                File.WriteAllText(stem + ".rooms.csv", sb.ToString());
                var info = new StringBuilder();
                info.AppendLine("first_frame_s=" + firstFrameAt.ToString("F2", c));
                info.AppendLine("vsync=" + QualitySettings.vSyncCount + " targetFrameRate=" + Application.targetFrameRate + " keepVsync=" + keepVsync);
                info.AppendLine("screen=" + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode + " gpu=" + SystemInfo.graphicsDeviceName + " api=" + SystemInfo.graphicsDeviceType);
                info.AppendLine("development_build=" + Debug.isDebugBuild);
                info.AppendLine("frame_timing_stats=" + (frames.Exists(f => f.gpuMs > 0) ? "gpu" : "none") + (frames.Exists(f => f.renderMs > 0) ? "+render" : ""));
                info.AppendLine($"valid gc_in_frame={gcRec.Valid} main_thread={mainRec.Valid} draw_calls={dcRec.Valid} batches={batchRec.Valid} setpass={setPassRec.Valid} triangles={triRec.Valid} total_used={usedRec.Valid}");
                info.AppendLine("gc_collections_gen0=" + (GC.CollectionCount(0) - gcCollectStart));
                info.AppendLine("frames=" + frames.Count);
                foreach (var l in loads) info.AppendLine("load=" + l);
                File.WriteAllText(stem + ".info.txt", info.ToString());
                Debug.Log($"[Perf] written {frames.Count} frames -> {outPath}");
            }
            catch (Exception e) { Debug.LogWarning("[Perf] write: " + e.Message); }
        }

        void OnDestroy()
        {
            gcRec.Dispose(); mainRec.Dispose(); dcRec.Dispose(); batchRec.Dispose(); setPassRec.Dispose(); triRec.Dispose(); usedRec.Dispose();
            if (instance == this) { instance = null; Active = false; }
        }
    }
}
