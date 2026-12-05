using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// An echo of the past (design/narrativa/mundo-vivo.md B.2): the figures of a trace, built from the models the game
    /// already has (the golem for the giants of stone, a villager's body for a human or a child) in one flat amber,
    /// drawn as a pixel checker (the toon shader's ordered dither, <c>_Coverage</c>: pixel art, no soft transparency), no
    /// outline, cores lit. In 0.3 s the checker fills, they hold still 2.6 s breathing, and in 0.6 s they empty into
    /// rising motes of the planet's light. No text. The world does not stop: walking away does not cut it.
    /// Timing and look from rastros.json ("echo"); the figures from the trace's "actors".
    /// </summary>
    public sealed class TrailEcho : MonoBehaviour
    {
        sealed class Figure
        {
            public Transform root;
            public StoneGiant giant;
            public StoneGiant.GiantPose pose;
            public TrailActorDef def;
            public Material core;
        }

        readonly List<Figure> figures = new();
        readonly List<Material> mats = new();
        TrailEchoDef cfg;
        ZoneGame game;
        float t;
        bool motes;

        static readonly Color[] Palette = { new(0.949f, 0.824f, 0.478f), new(0.961f, 0.706f, 0.361f), new(1f, 0.984f, 0.89f) };

        /// <summary>Total seconds of the echo.</summary>
        public float Length => cfg == null ? 0f : cfg.fadeIn + cfg.hold + cfg.fadeOut;

        /// <summary>Builds the figures of <paramref name="def"/> around this object (the stone's foot, room space) and
        /// starts the echo.</summary>
        public void Play(ZoneGame g, RoomView room, TrailDef def, TrailConfig all)
        {
            game = g; cfg = all.echo ?? new TrailEchoDef();
            var r = cfg.ramp != null && cfg.ramp.Length >= 4 ? cfg.ramp : new[] { "d97a3e", "f5b45c", "f5b45c", "f2d27a" };
            var body = Mat(r[0], r[1], r[2], r[3], NucleoPalette.Hex(cfg.glow) * cfg.glowK);
            foreach (var a in def.actors ?? new TrailActorDef[0])
            {
                if (a == null) continue;
                var f = new Figure { def = a, root = new GameObject("Figure_" + a.model).transform };
                f.root.SetParent(transform, false);
                f.root.localPosition = new Vector3(a.dx, a.dy, 0.3f + a.dz); // just behind the play plane: in front of the room's dressing
                f.root.localRotation = Quaternion.Euler(0f, 0f, a.roll * (a.facing >= 0f ? 1f : -1f));
                float side = a.facing >= 0f ? 1f : -1f;
                if (a.model is "golem" or "arm")
                {
                    f.core = Mat("d97a3e", "f5b45c", "f2d27a", "fffbe3", NucleoPalette.Hex("f5b45c") * 0.9f * a.core);
                    f.giant = new GameObject("Giant").AddComponent<StoneGiant>();
                    f.giant.transform.SetParent(f.root, false);
                    float s = 2.4f / 2.7f * Mathf.Max(0.1f, a.scale);
                    f.giant.transform.localScale = new Vector3(s * side, s, s);
                    f.giant.Build(g.GolemModel, body, body, f.core);
                    var p = all.Pose(a.pose) ?? new TrailPoseDef();
                    f.pose = new StoneGiant.GiantPose
                    {
                        lean = p.lean, crouch = p.crouch, legTuck = p.legTuck, legSwing = p.legSwing, turn = p.turn,
                        frontHand = V2(p.front, StoneGiant.IdleFrontHand), backHand = V2(p.back, StoneGiant.IdleBackHand),
                    };
                    f.giant.Apply(f.pose);
                    if (a.model == "arm")
                    {
                        // only the reaching arm comes into the scene (B.3 #1): the rest of the body stays out of it
                        foreach (var rend in f.giant.GetComponentsInChildren<Renderer>(true))
                        {
                            bool arm = false;
                            for (var tr = rend.transform; tr != null && tr != f.giant.transform; tr = tr.parent)
                                if (tr.name is "FrontUpper" or "FrontFore") { arm = true; break; }
                            rend.enabled = arm;
                        }
                    }
                    mats.Add(f.core);
                }
                else
                {
                    var prof = all.Human(a.profile);
                    if (prof == null) continue;
                    var v = new GameObject("Human").AddComponent<Villager>();
                    v.transform.SetParent(f.root, false);
                    v.transform.localScale = Vector3.one * Mathf.Max(0.1f, a.scale) * (a.model == "child" ? all.childScale : 1f);
                    v.Build(room.Kit.coat, prof, side, a.pose, a.prop);
                }
                foreach (var rend in f.root.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = rend.sharedMaterials;
                    for (int i = 0; i < arr.Length; i++) if (f.core == null || arr[i] != f.core) arr[i] = body;
                    rend.sharedMaterials = arr;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                figures.Add(f);
            }
            foreach (var x in def.stones ?? new float[0])
            {
                // a glowing stone on the floor, as the prologue's (the stone the hand leaves, the one for the chest)
                var m = Mat("d97a3e", "f5b45c", "f2d27a", "fffbe3", NucleoPalette.Hex("f2d27a") * 0.9f);
                var go = new GameObject("EchoStone");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(x, 0.08f, 0.3f);
                go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(31, new Vector3(0.22f, 0.15f, 0.18f), 1, 0.1f);
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mats.Add(m);
            }
            mats.Add(body);
            Nucleo.Audio.NucleoAudio.Current?.Play(cfg.sound, transform.position, cfg.volume);
            SetCoverage(0f);
            Debug.Log($"[Rastro] echo {def.id} in {room.Def.id}: {figures.Count} figures");
        }

        static Vector2 V2(float[] a, Vector2 fallback) => a != null && a.Length >= 2 ? new Vector2(a[0], a[1]) : fallback;

        Material Mat(string s, string m, string l, string h, Color emission)
        {
            var mat = game.MakeToon(s, m, l, h);
            mat.SetFloat("_NoOutline", 1f); mat.SetFloat("_CorruptImmune", 1f);
            // lit by their own key: the zone's light, haze and shadows do not tint them (the same amber everywhere)
            mat.SetVector("_OwnKey", new Vector4(0.35f, 0.8f, -0.5f, 1f));
            mat.SetColor("_Emission", emission);
            return mat;
        }

        void SetCoverage(float c)
        {
            // the cores and stones read a little before and after the bodies (lit cores, B.2)
            foreach (var m in mats) if (m != null) m.SetFloat("_Coverage", Mathf.Clamp01(c));
            foreach (var f in figures) if (f.core != null) f.core.SetFloat("_Coverage", Mathf.Clamp01(c * 2f));
        }

        void Update()
        {
            if (cfg == null) return;
            t += Time.deltaTime;
            float c;
            if (t < cfg.fadeIn) c = cfg.coverage * t / Mathf.Max(0.01f, cfg.fadeIn);
            else if (t < cfg.fadeIn + cfg.hold) c = cfg.coverage;
            else c = cfg.coverage * (1f - (t - cfg.fadeIn - cfg.hold) / Mathf.Max(0.01f, cfg.fadeOut));
            SetCoverage(c);
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, Length));
            foreach (var f in figures)
            {
                if (f.giant != null)
                {
                    // still, in pose: they only breathe and beat
                    var p = f.pose;
                    p.crouch += cfg.breath * 2.7f * Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, cfg.breathSeconds));
                    f.giant.Apply(p);
                }
                if (f.core != null)
                {
                    float level = Mathf.Lerp(f.def.core, f.def.coreEnd, Mathf.SmoothStep(0f, 1f, k));
                    float beat = 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI * 2f / 1.1f);
                    f.core.SetColor("_Emission", NucleoPalette.Hex("f5b45c") * 0.9f * level * beat);
                }
            }
            if (!motes && t >= cfg.fadeIn + cfg.hold && game != null && game.Fx != null)
            {
                motes = true;
                foreach (var f in figures)
                {
                    var b = new Bounds(f.root.position + Vector3.up * 1.1f * Mathf.Max(0.3f, f.def.scale), new Vector3(1.2f, 2.0f, 0.4f) * Mathf.Max(0.3f, f.def.scale));
                    game.Fx.Motes(b, Mathf.Max(1, cfg.motes / Mathf.Max(1, figures.Count)), Palette, -1.2f, figures.IndexOf(f) * 31 + 7, 0.8f, 1.2f);
                }
            }
            if (t >= Length) Destroy(gameObject);
        }

        void OnDestroy()
        {
            foreach (var m in mats) if (m != null) Destroy(m);
        }
    }
}
