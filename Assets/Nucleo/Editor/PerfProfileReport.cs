using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using Unity.Profiling.Editor;
using UnityEngine;

namespace Nucleo.EditorTools
{
    /// <summary>
    /// Batch entry point for tools/qa/rendimiento.sh --perfil: loads a profiler binary log written by a development player
    /// (<c>-nucleoPerfProfile</c>) and lists, over its frames, the main-thread samples that allocate managed memory (their
    /// own GC bytes, not their children's) and the most expensive samples by self time. Observations only.
    /// </summary>
    /// <example><code>Unity -batchmode -projectPath . -executeMethod Nucleo.EditorTools.PerfProfileReport.Run -nucleoProfileIn p.raw -nucleoProfileOut p.txt -quit</code></example>
    public static class PerfProfileReport
    {
        /// <summary>Reads -nucleoProfileIn, writes -nucleoProfileOut. Exits 0, or 1 when the log cannot be read.</summary>
        public static void Run()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
            string input = Arg("-nucleoProfileIn"), output = Arg("-nucleoProfileOut") ?? "perfil.txt";
            if (input == null || !File.Exists(input) || !ProfilerDriver.LoadProfile(input, false)) { Debug.LogError("[Perfil] cannot load " + input); EditorApplication.Exit(1); return; }
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            var gcSelf = new Dictionary<string, double>(); var msSelf = new Dictionary<string, double>(); var calls = new Dictionary<string, double>();
            int frames = 0; double gcTotal = 0;
            var kids = new List<int>();
            for (int f = first; f <= last; f++)
            {
                using var view = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnDontSort, false);
                if (view == null || !view.valid) continue;
                frames++;
                var stack = new List<string>();
                string Path4() => string.Join(" > ", stack.Skip(Math.Max(0, stack.Count - 4)));
                void Walk(int id)
                {
                    kids.Clear(); view.GetItemChildren(id, kids);
                    var mine = kids.ToArray();
                    bool root = id == view.GetRootItemID();
                    if (!root)
                    {
                        string name = view.GetItemName(id);
                        if (name == "GC.Alloc")
                        {
                            double gc = view.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnGcMemory);
                            string at = Path4(); gcSelf[at] = gcSelf.GetValueOrDefault(at) + gc; gcTotal += gc;
                            return;
                        }
                        stack.Add(name);
                        string key = Path4();
                        msSelf[key] = msSelf.GetValueOrDefault(key) + view.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime);
                        calls[key] = calls.GetValueOrDefault(key) + view.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls);
                    }
                    foreach (var c in mine) Walk(c);
                    if (!root) stack.RemoveAt(stack.Count - 1);
                }
                Walk(view.GetRootItemID());
            }
            var sb = new StringBuilder();
            sb.AppendLine($"frames {frames} (log {Path.GetFileName(input)}), GC.Alloc on the main thread: {gcTotal / Math.Max(1, frames):F0} B/frame");
            sb.AppendLine("== who allocates (bytes per frame, by the sample that holds the GC.Alloc)");
            foreach (var kv in gcSelf.OrderByDescending(k => k.Value).Take(40)) sb.AppendLine($"{kv.Value / Math.Max(1, frames),10:F0}  {kv.Key}");
            sb.AppendLine("== self time (ms per frame)");
            foreach (var kv in msSelf.OrderByDescending(k => k.Value).Take(50)) sb.AppendLine($"{kv.Value / Math.Max(1, frames),8:F3}  x{calls.GetValueOrDefault(kv.Key) / Math.Max(1, frames),6:F0}  {kv.Key}");
            File.WriteAllText(output, sb.ToString());
            Debug.Log("[Perfil] written " + output);
            EditorApplication.Exit(0);
        }
    }
}
