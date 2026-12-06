using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Nucleo.Gameplay
{
    /// <summary>One measured frame of the performance mode (<c>-nucleoPerf</c>, tools/qa/rendimiento.sh).</summary>
    public struct PerfFrame
    {
        /// <summary>Section the frame belongs to: a room id ("G3") or a boss fight ("jefe-G11").</summary>
        public string label;
        /// <summary>Real seconds since the section started (the first frames after a room load are warm-up).</summary>
        public float sinceStart;
        /// <summary>Frame time in milliseconds (Time.unscaledDeltaTime).</summary>
        public float ms;
        /// <summary>Main thread CPU time in milliseconds, or a negative number when the counter is not available.</summary>
        public float mainMs;
        /// <summary>GPU time, render thread time and the main thread's wait for present, in milliseconds (FrameTimingManager),
        /// or negative when not available.</summary>
        public float gpuMs, renderMs, presentWaitMs;
        /// <summary>Bytes the managed heap grew by in this frame (GC allocations), or negative when unknown.</summary>
        public long gcBytes;
        /// <summary>Draw calls, batches, SetPass calls and triangles, or negative when the player does not count them.</summary>
        public int drawCalls, batches, setPass;
        /// <summary>Triangles drawn, or negative when not counted.</summary>
        public long triangles;
        /// <summary>Total memory used by the player in bytes, or negative when unknown.</summary>
        public long usedBytes;
    }

    /// <summary>Summary of one section (room or boss fight).</summary>
    public sealed class PerfSummary
    {
        /// <summary>Room id or boss label.</summary>
        public string label;
        /// <summary>Frames counted (after the warm-up).</summary>
        public int frames;
        /// <summary>Average frames per second over the counted frames (frames / their total time).</summary>
        public float avgFps;
        /// <summary>"1% low": the fps of the average of the slowest 1 % of frames (at least one frame).</summary>
        public float low1Fps;
        /// <summary>Average and slowest frame time in milliseconds.</summary>
        public float avgMs, maxMs;
        /// <summary>Frames over the 60 fps budget (16.67 ms).</summary>
        public int spikes;
        /// <summary>Largest frame time of the warm-up (the room load and its first frames), in milliseconds.</summary>
        public float warmupMaxMs;
        /// <summary>Average main thread milliseconds, or -1 when not available.</summary>
        public float avgMainMs = -1f;
        /// <summary>Average GPU, render thread and present-wait milliseconds, or -1 when not available.</summary>
        public float avgGpuMs = -1f, avgRenderMs = -1f, avgPresentWaitMs = -1f;
        /// <summary>Average GC bytes allocated per frame, or -1 when unknown.</summary>
        public float avgGcBytes = -1f;
        /// <summary>Share of counted frames (0..1) that allocated managed memory, or -1 when unknown.</summary>
        public float gcFrameShare = -1f;
        /// <summary>Average draw calls, batches, SetPass calls and triangles, or -1 when not counted.</summary>
        public float avgDrawCalls = -1f, avgBatches = -1f, avgSetPass = -1f, avgTriangles = -1f;
        /// <summary>Highest draw calls / SetPass in one frame, or -1.</summary>
        public int maxDrawCalls = -1, maxSetPass = -1;
        /// <summary>Total used memory at the section's first and last frame (bytes), or -1.</summary>
        public long memStart = -1, memEnd = -1;
    }

    /// <summary>
    /// Pure aggregation of the performance mode's frames: per-section average fps, 1 % low, worst frame, spikes over
    /// 16.67 ms and per-frame averages of the counters. Sections keep the order they first appear in.
    /// </summary>
    public static class PerfStats
    {
        /// <summary>The 60 fps frame budget in milliseconds.</summary>
        public const float BudgetMs = 1000f / 60f;

        /// <summary>Frames whose <see cref="PerfFrame.sinceStart"/> is below this many seconds are warm-up.</summary>
        public const float DefaultWarmup = 0.75f;

        /// <summary>"1% low" fps of a set of frame times: 1000 / mean of the slowest ceil(1 %) of them. 0 when empty.</summary>
        public static float Low1Fps(IList<float> ms)
        {
            if (ms == null || ms.Count == 0) return 0f;
            var sorted = new List<float>(ms);
            sorted.Sort();
            int n = Math.Max(1, (int)Math.Ceiling(sorted.Count * 0.01));
            double sum = 0;
            for (int i = sorted.Count - n; i < sorted.Count; i++) sum += sorted[i];
            double mean = sum / n;
            return mean <= 0 ? 0f : (float)(1000.0 / mean);
        }

        /// <summary>Average fps of a set of frame times: frames / total seconds. 0 when empty.</summary>
        public static float AvgFps(IList<float> ms)
        {
            if (ms == null || ms.Count == 0) return 0f;
            double sum = 0;
            foreach (var m in ms) sum += m;
            return sum <= 0 ? 0f : (float)(ms.Count * 1000.0 / sum);
        }

        /// <summary>Summaries per section, in order of first appearance. Warm-up frames only feed <see cref="PerfSummary.warmupMaxMs"/>.</summary>
        public static List<PerfSummary> Summarize(IList<PerfFrame> frames, float warmup = DefaultWarmup)
        {
            var order = new List<string>();
            var groups = new Dictionary<string, List<PerfFrame>>();
            foreach (var f in frames)
            {
                string key = f.label ?? "";
                if (!groups.TryGetValue(key, out var g)) { g = new List<PerfFrame>(); groups[key] = g; order.Add(key); }
                g.Add(f);
            }
            var list = new List<PerfSummary>();
            foreach (var key in order) list.Add(Summarize(key, groups[key], warmup));
            return list;
        }

        static PerfSummary Summarize(string label, List<PerfFrame> all, float warmup)
        {
            var s = new PerfSummary { label = label };
            var ms = new List<float>();
            double main = 0, gc = 0, dc = 0, ba = 0, sp = 0, tri = 0, gpu = 0, rt = 0, pw = 0;
            int nMain = 0, nGc = 0, gcFrames = 0, nDc = 0, nGpu = 0, nRt = 0, nPw = 0;
            foreach (var f in all)
            {
                if (f.usedBytes >= 0) { if (s.memStart < 0) s.memStart = f.usedBytes; s.memEnd = f.usedBytes; }
                if (f.sinceStart < warmup) { s.warmupMaxMs = Math.Max(s.warmupMaxMs, f.ms); continue; }
                ms.Add(f.ms);
                s.maxMs = Math.Max(s.maxMs, f.ms);
                if (f.ms > BudgetMs) s.spikes++;
                if (f.mainMs >= 0) { main += f.mainMs; nMain++; }
                if (f.gpuMs > 0) { gpu += f.gpuMs; nGpu++; }
                if (f.renderMs > 0) { rt += f.renderMs; nRt++; }
                if (f.presentWaitMs >= 0 && f.mainMs >= 0) { pw += f.presentWaitMs; nPw++; }
                if (f.gcBytes >= 0) { gc += f.gcBytes; nGc++; if (f.gcBytes > 0) gcFrames++; }
                if (f.drawCalls >= 0)
                {
                    dc += f.drawCalls; ba += f.batches; sp += f.setPass; tri += f.triangles; nDc++;
                    s.maxDrawCalls = Math.Max(s.maxDrawCalls, f.drawCalls); s.maxSetPass = Math.Max(s.maxSetPass, f.setPass);
                }
            }
            s.frames = ms.Count;
            s.avgFps = AvgFps(ms);
            s.low1Fps = Low1Fps(ms);
            s.avgMs = s.avgFps > 0 ? 1000f / s.avgFps : 0f;
            if (nMain > 0) s.avgMainMs = (float)(main / nMain);
            if (nGpu > 0) s.avgGpuMs = (float)(gpu / nGpu);
            if (nRt > 0) s.avgRenderMs = (float)(rt / nRt);
            if (nPw > 0) s.avgPresentWaitMs = (float)(pw / nPw);
            if (nGc > 0) { s.avgGcBytes = (float)(gc / nGc); s.gcFrameShare = (float)gcFrames / nGc; }
            if (nDc > 0) { s.avgDrawCalls = (float)(dc / nDc); s.avgBatches = (float)(ba / nDc); s.avgSetPass = (float)(sp / nDc); s.avgTriangles = (float)(tri / nDc); }
            return s;
        }

        /// <summary>Header of <see cref="CsvRow"/>.</summary>
        public const string CsvHeader = "label,frames,avg_fps,low1_fps,avg_ms,max_ms,spikes_over_16_7ms,warmup_max_ms,main_ms,render_ms,gpu_ms,present_wait_ms,gc_bytes_per_frame,gc_frame_share,draw_calls,batches,setpass,triangles,max_draw_calls,max_setpass,mem_start_mb,mem_end_mb";

        /// <summary>One summary as a CSV row (invariant culture; -1 means "not measured").</summary>
        public static string CsvRow(PerfSummary s)
        {
            var c = CultureInfo.InvariantCulture;
            string F(float v, string fmt = "F1") => v.ToString(fmt, c);
            string Mb(long b) => b < 0 ? "-1" : (b / 1048576.0).ToString("F1", c);
            var sb = new StringBuilder();
            sb.Append(s.label).Append(',').Append(s.frames.ToString(c)).Append(',')
              .Append(F(s.avgFps)).Append(',').Append(F(s.low1Fps)).Append(',').Append(F(s.avgMs, "F2")).Append(',').Append(F(s.maxMs, "F2")).Append(',')
              .Append(s.spikes.ToString(c)).Append(',').Append(F(s.warmupMaxMs, "F1")).Append(',').Append(F(s.avgMainMs, "F2")).Append(',')
              .Append(F(s.avgRenderMs, "F2")).Append(',').Append(F(s.avgGpuMs, "F2")).Append(',').Append(F(s.avgPresentWaitMs, "F2")).Append(',')
              .Append(F(s.avgGcBytes, "F0")).Append(',').Append(F(s.gcFrameShare, "F2")).Append(',')
              .Append(F(s.avgDrawCalls, "F0")).Append(',').Append(F(s.avgBatches, "F0")).Append(',').Append(F(s.avgSetPass, "F0")).Append(',').Append(F(s.avgTriangles, "F0")).Append(',')
              .Append(s.maxDrawCalls.ToString(c)).Append(',').Append(s.maxSetPass.ToString(c)).Append(',')
              .Append(Mb(s.memStart)).Append(',').Append(Mb(s.memEnd));
            return sb.ToString();
        }
    }
}
