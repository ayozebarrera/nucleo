using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// Performance mode helpers (tools/qa/rendimiento.sh, <see cref="PerfProbe"/>): the section label of each frame and
    /// <c>-nucleoPerfModals "5:pausa,9:-,13:mapa,17:-"</c>, which opens a screen at that many real seconds after the first
    /// frame ("-" closes it; pausa, mapa, mundo, inventario, opciones). Each switch logs a "[Perf] modal" line with the state of
    /// the world (boss, golem, enemies, game clock) so a run can show whether anything advanced while the screen was open.
    /// </summary>
    public sealed partial class ZoneGame
    {
        /// <summary>-nucleoWorldLive: the world keeps rendering every frame under the map (A/B of PixelCameraRig.Hold).</summary>
        static bool WorldLive => worldLive ??= Arg("-nucleoWorldLive");
        static bool? worldLive;
        readonly List<(float t, string what)> perfModals = new();
        string perfModal = "", perfLabelRoom, perfLabel = "";
        float perfModalClock = -1f;
        int perfHits;

        // ---- Room memory (tools/qa/rendimiento.sh found it): a room builds its meshes and materials at run time and nothing
        // destroyed them with the room (Destroy of a GameObject leaves its run-time Mesh and Material assets alive): about
        // 1 000 meshes and 80 materials per five rooms, +540 MB over a tour of the whole world. The frame after a room is
        // replaced (its GameObjects are gone by then), Resources.UnloadUnusedAssets frees what nothing references any more
        // (scene objects, script fields and static caches keep theirs). It runs asynchronously, under the door's fade.
        int unloadAfterFrame = -1;
        AsyncOperation unloading;

        void UnloadTick()
        {
            if (unloadAfterFrame < 0 || frames < unloadAfterFrame || (unloading != null && !unloading.isDone)) return;
            unloadAfterFrame = -1;
            unloading = Resources.UnloadUnusedAssets();
        }

        /// <summary>The section of this frame: "titulo", the room id, or the room id + "+pausa" while a scripted screen is open.</summary>
        string PerfSection()
        {
            if (title.Open) return "titulo";
            string id = room != null ? room.Def.id : "";
            if (perfModal == "") return id;
            if (!ReferenceEquals(id, perfLabelRoom) || !perfLabel.EndsWith(perfModal, StringComparison.Ordinal)) { perfLabelRoom = id; perfLabel = id + "+" + perfModal; }
            return perfLabel;
        }

        void ParsePerfModals()
        {
            foreach (var e in ArgValue("-nucleoPerfModals", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = e.Split(':');
                if (p.Length == 2 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float t)) perfModals.Add((t, p[1].Trim()));
            }
            perfModals.Sort((a, b) => a.t.CompareTo(b.t));
        }

        // Called from LateUpdate: the next scripted screen when its time has come.
        // -nucleoMapPlay <page> [-nucleoMapPlayAt <s>]: opens the map at capture time s (default 1) as the player does,
        // stopping the world and holding its picture (PixelCameraRig.Hold), unlike -nucleoMap, a still over a running
        // world. For captures of the map as it is played (production/qa/evidence/mapa-pausa).
        float mapPlayAt = -2f; int mapPlayPage;

        void MapPlayTick()
        {
            if (mapPlayAt == -2f)
            {
                mapPlayAt = int.TryParse(ArgValue("-nucleoMapPlay", ""), out mapPlayPage)
                    ? (float.TryParse(ArgValue("-nucleoMapPlayAt", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out float at) ? at : 1f) : -1f;
            }
            if (mapPlayAt < 0f || title.Open || room == null || ShotClock < mapPlayAt) return;
            mapPlayAt = -1f;
            modal.OpenMap(); mapScreen.Page = mapPlayPage;
            Debug.Log($"[Zone] map opened as in play (page {mapPlayPage}) t={ShotClock:F2}");
        }

        void PerfModalsTick()
        {
            if (perfModals.Count == 0 || title.Open || room == null) return;
            if (perfModalClock < 0f) perfModalClock = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - perfModalClock < perfModals[0].t) return;
            string what = perfModals[0].what; perfModals.RemoveAt(0);
            // close whatever is open first, then open the next one
            if (perfModal == "opciones") options.Close();
            if (perfModal is "pausa" or "opciones") SetPaused(false);
            if (perfModal is "mapa" or "mundo" or "inventario") CloseMap();
            Debug.Log("[Perf] modal close " + (perfModal == "" ? "-" : perfModal) + " " + WorldSnapshot());
            perfModal = what == "-" ? "" : what;
            switch (perfModal)
            {
                case "pausa": SetPaused(true); break;
                case "opciones": SetPaused(true); options.Show(); break;
                case "mapa": modal.OpenMap(); mapScreen.Page = 0; break;
                case "mundo": modal.OpenMap(); mapScreen.Page = 1; break; // the World page of the map
                case "inventario": modal.OpenMap(); mapScreen.Page = MapScreen.Pages - 1; break;
            }
            Debug.Log("[Perf] modal open " + (perfModal == "" ? "-" : perfModal) + " " + WorldSnapshot());
        }

        // Boss, golem and enemies, as numbers to compare before and after a screen.
        string WorldSnapshot()
        {
            var c = CultureInfo.InvariantCulture;
            string boss = "-";
            if (guardian != null && guardian.gameObject != null)
            {
                var bp = guardian.transform.position;
                boss = $"hp={guardian.Health.ToString("F2", c)} x={bp.x.ToString("F3", c)} y={bp.y.ToString("F3", c)}";
            }
            float sum = 0f; int n = 0;
            if (room != null)
                foreach (var e in room.Entities)
                    if (e != null && e.gameObject.activeInHierarchy && (e is Nucleo.World.Enemies.Enemy || e is Nucleo.World.Enemies.EnjambreEnemy))
                    { var p = e.transform.position; sum += p.x * 1.3f + p.y; n++; }
            var g = giant != null ? giant.transform.position : Vector3.zero;
            return $"time={Time.time.ToString("F3", c)} scale={Time.timeScale.ToString("F2", c)} boss[{boss}] golem[x={g.x.ToString("F3", c)} y={g.y.ToString("F3", c)} hp={(state != null ? state.health : -1)} hits={perfHits}] enemies[n={n} sum={sum.ToString("F3", c)}]";
        }
    }
}
