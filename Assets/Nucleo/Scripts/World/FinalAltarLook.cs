using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The altar of N3 awake (design/narrativa/final.md § 1, "La señal en N3"): the altar beats with the golem's core,
    /// the room's grey roots are pulled toward it on each beat, and the door of N2 behind takes the warm light of the
    /// friend's lantern. Used in play (ZoneGame.Final.cs, from the moment the golem comes within the wake radius) and by
    /// the ending's vignettes in N3 (PrologueStory cues <c>altar wake</c> and <c>altar fade</c>). Every number comes
    /// from Resources/final-eleccion.json (<see cref="FinalChoiceConfig"/>).
    /// </summary>
    public sealed class FinalAltarLook : MonoBehaviour
    {
        /// <summary>The door's warm light pool (design/arte/luz-zonas.md, "Luz local"), read from the same json.</summary>
        [System.Serializable]
        sealed class Look { public LightPoolDef doorLight; }

        /// <summary>The halo sizes (m) of final-eleccion.json that the emitter steps ("finalAltar", "door") are written for:
        /// a larger halo there grows the steps in proportion.</summary>
        const float AltarHaloRef = 4.2f, DoorHaloRef = 7f;
        /// <summary>Depth (m) of the door's light, just behind the play plane.</summary>
        const float DoorGlowZ = 0.6f;

        FinalChoiceConfig cfg;
        Material altarGlow, doorGlow, orbMat;
        LightPool pool;
        // each root: its transform, its base (sunk in the rock), the way it creeps along the floor in ending B (zero for the
        // wall's), its length
        readonly List<(Transform t, Vector3 home, Vector3 creepDir, float len)> roots = new();
        float clearAt = -1f, lean;
        float wake, wakeWant, fade = 1f, fadeSpeed, creep, creepWant;
        Vector3 toDoor = Vector3.left;

        /// <summary>0 asleep .. 1 awake (rises over <see cref="FinalChoiceConfig.wakeSeconds"/>).</summary>
        public float Wake => wake;
        /// <summary>The shared beat of the altar and the core now (0..1).</summary>
        public float Beat => Pulses.Heart(Time.timeSinceLevelLoad, new Vector2(Mathf.Max(0.1f, cfg.beatSeconds), 0f), Pulses.Def("core"));
        /// <summary>Room x of the door's warm light (the room's left edge when there is no door).</summary>
        public float DoorX { get; private set; }
        /// <summary>The altar's own light left (1 awake .. 0 gone out, ending B).</summary>
        public float Alive => fade;
        /// <summary>The choice screen leaning on one light (final.md § 1): &gt; 0 the altar's grows (SACRIFICIO highlighted,
        /// and more while confirming), &lt; 0 the door's (VOLVER); 0 both as awake.</summary>
        public float Lean { get; set; }

        /// <summary>Builds the look on <paramref name="room"/> around <paramref name="altar"/> (asleep).</summary>
        public static FinalAltarLook Build(ZoneGame game, RoomView room, AltarEntity altar, FinalChoiceConfig c)
        {
            var go = new GameObject("FinalAltarLook");
            go.transform.SetParent(room.transform, false);
            var look = go.AddComponent<FinalAltarLook>();
            look.Init(game, room, altar, c);
            return look;
        }

        void Init(ZoneGame game, RoomView room, AltarEntity altar, FinalChoiceConfig c)
        {
            cfg = c ?? new FinalChoiceConfig();
            var g = room.Grid;
            var at = room.transform.InverseTransformPoint(altar.WorldBounds.center);
            float floor = altar.Cells.yMin;
            // the altar's glow: the pedestal's and orb's own outline grown in flat steps just behind them (luces-emisor;
            // luz-zonas.json "finalAltar"), never a disc; the beat drives its strength
            var altarDef = EmitterLight.Def("finalAltar");
            altarGlow = PrologueProps.Emitter(room, "finalAltar", cfg.altarColor, 0f);
            var halo = new GameObject("AltarGlow").transform;
            halo.SetParent(transform, false);
            var altarPts = EmitterLight.FrontPoints(altar.gameObject, transform);
            if (altarPts.Count >= 3)
            {
                var outline = EmitterLight.Silhouette(altarPts, out var ac);
                halo.localPosition = new Vector3(ac.x, ac.y, at.z + 1.1f);
                PrologueProps.Part(halo, EmitterLight.Glow(EmitterLight.Around(outline, ac), Vector2.zero, altarDef, Vector2.zero, cfg.altarHalo / AltarHaloRef), altarGlow, Vector3.zero);
            }
            // the door it came in by (the room's first exit): the lantern's warm light on it
            Rect door = default; bool hasDoor = false;
            foreach (var e in room.Def.exits ?? System.Array.Empty<ExitDef>())
            {
                var cells = g.Cells(ch => ch == e.door[0]);
                if (cells.Count == 0) continue;
                door = RoomGrid.Bounds(cells); hasDoor = true; break;
            }
            if (hasDoor)
            {
                bool left = door.center.x < g.W * 0.5f;
                var dp = new Vector3(left ? door.xMax + 0.6f : door.xMin - 0.6f, door.yMin + door.height * 0.55f, -0.4f);
                toDoor = (dp - at).x < 0f ? Vector3.left : Vector3.right;
                DoorX = door.center.x;
                // the door's warm light (the friend's lantern beyond it): the doorway's own outline grown in flat steps,
                // flickering like the flame it comes from (luz-zonas.json "door"), never a disc
                var doorDef = EmitterLight.Def("door");
                doorGlow = PrologueProps.Emitter(room, "door", cfg.doorColor, 0f);
                var dh = new GameObject("DoorGlow").transform;
                dh.SetParent(transform, false);
                // at the doorway's inner edge, just behind the play plane: the wall hides the part over the rock and the
                // light fills the opening and spills on the cave behind it
                var dc = new Vector3(left ? door.xMax : door.xMin, door.center.y, DoorGlowZ);
                dh.localPosition = dc;
                float hw = door.width * 0.5f, hh = door.height * 0.5f;
                var doorway = new List<Vector2> { new(-hw, -hh), new(hw, -hh), new(hw, hh * 0.7f), new(hw * 0.55f, hh), new(-hw * 0.55f, hh), new(-hw, hh * 0.7f) };
                var dOut = EmitterLight.Silhouette(doorway, out var dcc);
                PrologueProps.Part(dh, EmitterLight.Glow(EmitterLight.Around(dOut, dcc), Vector2.zero, doorDef, EmitterLight.Rhythm(dc, doorDef), cfg.doorHalo / DoorHaloRef), doorGlow, Vector3.zero);
                var lookJson = Resources.Load<TextAsset>("final-eleccion");
                var lk = lookJson != null ? JsonUtility.FromJson<Look>(lookJson.text) : null;
                if (lk?.doorLight != null && lk.doorLight.Valid)
                {
                    pool = new GameObject("DoorLight").AddComponent<LightPool>();
                    pool.Def = lk.doorLight;
                    pool.transform.SetParent(transform, false);
                    pool.transform.localPosition = new Vector3(dp.x, door.yMin + 1f, 0f);
                    pool.Strength = 0f;
                }
            }
            // the altar's own orb beats too (an instance of its material: only this altar)
            var orb = altar.transform.Find("Orb");
            if (orb != null && orb.GetComponent<Renderer>() is { } orbR) { orbMat = orbR.material; orbMat.SetFloat("_CorruptImmune", 1f); }
            // grey roots, all aimed at the altar, every one growing out of the rock (final.md 2026-12-07: nothing floats):
            // half lie along the floor with their base sunk in it, half come out of the far wall; awake, each beat stretches
            // them toward the altar (the base never leaves the rock)
            var mat = game.MakeToon("2a2630", "5a5660", "8a8590", "b8b2b0", 0f); // pale ash grey: reads on the red of the Núcleo
            mat.SetFloat("_CorruptImmune", 1f);
            int n = Mathf.Max(0, cfg.roots);
            float farSign = toDoor.x < 0f ? 1f : -1f; // the far wall is on the side away from the door
            float doorSide = hasDoor ? DoorX + farSign * 3f : (farSign > 0f ? 2f : g.W - 2f);
            float WallX(float y)
            {
                int cy = Mathf.Clamp(Mathf.FloorToInt(y), 0, g.H - 1);
                for (int k = 2; k < g.W; k++)
                {
                    int x = Mathf.RoundToInt(at.x + farSign * k);
                    if (x < 0 || x >= g.W) break;
                    if (g.At(x, cy) == '#') return x + (farSign > 0f ? 0.35f : 0.65f);
                }
                return farSign > 0f ? g.W - 0.4f : 0.4f;
            }
            int half = Mathf.Max(1, Mathf.CeilToInt(n / 2f));
            for (int i = 0; i < n; i++)
            {
                bool wall = i % 2 == 1;
                float u = (i / 2 + 0.5f) / half;
                Vector3 b, tip;
                if (wall)
                {
                    float y = floor + 0.35f + 2.4f * u;
                    b = new Vector3(WallX(y), y, 1.0f - 0.1f * u);
                    tip = new Vector3(at.x + farSign * 0.45f, floor + 0.3f + 0.45f * u, 0.75f);
                }
                else
                {
                    b = new Vector3(Mathf.Lerp(doorSide, at.x - farSign * 3.2f, u), floor - 0.14f, 1.05f - 0.12f * u);
                    tip = new Vector3(at.x - farSign * 0.5f, floor + 0.2f, 0.75f);
                }
                var d = tip - b; float len = d.magnitude;
                var t = new GameObject(wall ? "WallRoot" : "FloorRoot").transform;
                t.SetParent(transform, false);
                t.localPosition = b;
                t.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                PrologueProps.Part(t, ProcMesh.Strand(301 + i, len, 0.22f + 0.05f * (i % 2), 0.35f), mat, Vector3.zero);
                roots.Add((t, b, wall ? Vector3.zero : Vector3.right * -farSign, len));
            }
        }

        /// <summary>Wakes it (<paramref name="instant"/>: already awake, for a vignette).</summary>
        public void WakeUp(bool instant = false) { wakeWant = 1f; if (instant) wake = 1f; }

        /// <summary>Ending B: the altar goes out over <paramref name="seconds"/> and the roots creep a hand's width toward
        /// the door.</summary>
        public void FadeOut(float seconds) { fadeSpeed = 1f / Mathf.Max(0.1f, seconds); creepWant = 1f; }

        /// <summary>Ending A after the wave (A2): each grey root comes apart into motes of light from its tip back to the
        /// rock it grows from, and the door's light goes (the altar keeps its light).</summary>
        public void Clear(Fx fx)
        {
            clearAt = Time.time;
            int i = 0;
            foreach (var (t, _, _, _) in roots)
            {
                if (t == null || !t.gameObject.activeSelf) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>()) fx?.Motes(r.bounds, 14, Motes, -1.2f, 400 + i++, 1.2f, 1.6f);
            }
        }

        static readonly Color[] Motes = { NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("ffd6f7"), NucleoPalette.Hex("fffbe3") };

        void Update()
        {
            if (cfg == null) return;
            float dt = Time.deltaTime;
            wake = Mathf.MoveTowards(wake, wakeWant, dt / Mathf.Max(0.05f, cfg.wakeSeconds));
            if (fadeSpeed > 0f) fade = Mathf.MoveTowards(fade, 0f, dt * fadeSpeed);
            creep = Mathf.MoveTowards(creep, creepWant, dt * Mathf.Max(0.2f, fadeSpeed));
            float beat = Beat, w = Mathf.SmoothStep(0f, 1f, wake);
            lean = Mathf.MoveTowards(lean, Lean, dt * 4f);
            float altarK = 1f + Mathf.Max(0f, lean) * (cfg.highlightBoost - 1f) * 0.5f, doorK = 1f + Mathf.Max(0f, -lean) * (cfg.highlightBoost - 1f) * 0.5f;
            if (clearAt >= 0f) doorK *= 1f - Mathf.Clamp01((Time.time - clearAt) / 1.2f);
            // a double beat (lub-dub) then quiet: the quiet keeps more of the light than a sine's trough did
            altarGlow.SetFloat("_Intensity", cfg.altarIntensity * altarK * w * fade * (0.55f + 0.45f * beat));
            if (orbMat != null) orbMat.SetColor("_Emission", NucleoPalette.Hex(cfg.altarColor) * (1.6f * altarK * w * fade * (0.5f + 0.5f * beat)));
            if (doorGlow != null) doorGlow.SetFloat("_Intensity", cfg.doorIntensity * doorK * w); // its flicker is the emitter's flame rhythm
            if (pool != null) pool.Strength = w * Mathf.Min(1.6f, doorK);
            // the pull: on the beat the roots stretch toward the altar from where they grow (dying, the floor ones creep
            // toward the door along the floor); after the wave they come apart from the tip back to the rock
            float tug = cfg.rootPull * w * fade * Mathf.SmoothStep(0f, 1f, beat);
            float cleared = clearAt >= 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - clearAt - 0.1f) / 1.5f)) : 0f;
            foreach (var (t, home, creepDir, len) in roots)
            {
                if (t == null) continue;
                t.localPosition = home + creepDir * (creep * cfg.rootPull * 1.8f);
                float sy = (1f + tug / Mathf.Max(0.5f, len)) * (1f - cleared);
                t.localScale = new Vector3(1f, Mathf.Max(0.001f, sy), 1f);
                if (cleared >= 1f && t.gameObject.activeSelf) t.gameObject.SetActive(false);
            }
        }
    }
}
