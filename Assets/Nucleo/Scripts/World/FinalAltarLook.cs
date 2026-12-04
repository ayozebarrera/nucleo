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

        FinalChoiceConfig cfg;
        Material altarGlow, doorGlow, orbMat;
        LightPool pool;
        readonly List<(Transform t, Vector3 home, Vector3 pull)> roots = new();
        float wake, wakeWant, fade = 1f, fadeSpeed, creep, creepWant;
        Vector3 toDoor = Vector3.left;

        /// <summary>0 asleep .. 1 awake (rises over <see cref="FinalChoiceConfig.wakeSeconds"/>).</summary>
        public float Wake => wake;
        /// <summary>The shared beat of the altar and the core now (0..1).</summary>
        public float Beat => 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, cfg.beatSeconds));
        /// <summary>Room x of the door's warm light (the room's left edge when there is no door).</summary>
        public float DoorX { get; private set; }
        /// <summary>The altar's own light left (1 awake .. 0 gone out, ending B).</summary>
        public float Alive => fade;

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
            // the altar's glow, in front of the pedestal
            altarGlow = PrologueProps.Glow(room, cfg.altarColor, 0f, 2f);
            var halo = new GameObject("AltarGlow").transform;
            halo.SetParent(transform, false);
            halo.localPosition = at + new Vector3(0f, 0.5f, -0.3f);
            PrologueProps.Part(halo, PrologueProps.Halo(cfg.altarHalo), altarGlow, Vector3.zero);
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
                doorGlow = PrologueProps.Glow(room, cfg.doorColor, 0f);
                var dh = new GameObject("DoorGlow").transform;
                dh.SetParent(transform, false);
                dh.localPosition = dp;
                PrologueProps.Part(dh, PrologueProps.Halo(cfg.doorHalo), doorGlow, Vector3.zero);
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
            // grey roots, all aimed at the altar: hanging from the roof's openings over it, and out of the walls along the
            // floor at both sides, behind the play plane; awake, each beat pulls them toward it
            var mat = game.MakeToon("2a2630", "5a5660", "8a8590", "b8b2b0", 0f); // pale ash grey: reads on the red of the Núcleo
            mat.SetFloat("_CorruptImmune", 1f);
            int n = Mathf.Max(0, cfg.roots);
            var top = new Vector3(at.x, g.H - 3f, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector3 b;
                int kind = i % 3; float u = (i / 3 + 0.5f) / Mathf.Max(1f, Mathf.Ceil(n / 3f));
                if (kind == 0) b = new Vector3(Mathf.Lerp(at.x - 5f, at.x + 4f, u), top.y + 1.5f, 0.9f);           // from the roof
                else if (kind == 1) b = new Vector3(Mathf.Lerp(1.5f, at.x - 4f, u), floor + 0.25f, 1.1f);           // along the floor, door side
                else b = new Vector3(Mathf.Lerp(g.W - 1f, at.x + 3f, u), floor + 0.3f + 2.5f * u, 1.0f);            // out of the far wall
                var tip = new Vector3(at.x + (kind == 2 ? 0.6f : -0.6f), floor + (kind == 0 ? 1.6f : 0.5f), 0.7f);
                var d = tip - b; float len = d.magnitude * 0.85f;
                var t = new GameObject("Root").transform;
                t.SetParent(transform, false);
                t.localPosition = b;
                t.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                PrologueProps.Part(t, ProcMesh.Strand(301 + i, len, 0.22f + 0.05f * (i % 2), 0.35f), mat, Vector3.zero);
                roots.Add((t, b, d.normalized));
            }
        }

        /// <summary>Wakes it (<paramref name="instant"/>: already awake, for a vignette).</summary>
        public void WakeUp(bool instant = false) { wakeWant = 1f; if (instant) wake = 1f; }

        /// <summary>Ending B: the altar goes out over <paramref name="seconds"/> and the roots creep a hand's width toward
        /// the door.</summary>
        public void FadeOut(float seconds) { fadeSpeed = 1f / Mathf.Max(0.1f, seconds); creepWant = 1f; }

        /// <summary>Ending A after the wave: the grey roots come apart into motes of light and the door's light goes (the
        /// altar keeps its amber).</summary>
        public void Clear(Fx fx)
        {
            Color[] motes = { NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("f5b45c"), NucleoPalette.Hex("fffbe3") };
            int i = 0;
            foreach (var (t, _, _) in roots)
            {
                if (t == null || !t.gameObject.activeSelf) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>()) fx?.Motes(r.bounds, 14, motes, -1.2f, 400 + i++, 1.2f, 1.6f);
                t.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (cfg == null) return;
            float dt = Time.deltaTime;
            wake = Mathf.MoveTowards(wake, wakeWant, dt / Mathf.Max(0.05f, cfg.wakeSeconds));
            if (fadeSpeed > 0f) fade = Mathf.MoveTowards(fade, 0f, dt * fadeSpeed);
            creep = Mathf.MoveTowards(creep, creepWant, dt * Mathf.Max(0.2f, fadeSpeed));
            float beat = Beat, w = Mathf.SmoothStep(0f, 1f, wake);
            altarGlow.SetFloat("_Intensity", cfg.altarIntensity * w * fade * (0.35f + 0.65f * beat));
            if (orbMat != null) orbMat.SetColor("_Emission", NucleoPalette.Hex(cfg.altarColor) * (1.6f * w * fade * (0.3f + 0.7f * beat)));
            if (doorGlow != null) doorGlow.SetFloat("_Intensity", cfg.doorIntensity * w * (0.9f + 0.1f * Mathf.Sin(Time.time * 7f)));
            if (pool != null) pool.Strength = w;
            // the pull: a slow tug on the beat toward the altar (dying, they creep toward the door instead)
            float tug = cfg.rootPull * w * fade * Mathf.SmoothStep(0f, 1f, beat);
            foreach (var (t, home, pull) in roots)
                if (t != null) t.localPosition = home + pull * tug + toDoor * (creep * cfg.rootPull * 1.5f);
        }
    }
}
