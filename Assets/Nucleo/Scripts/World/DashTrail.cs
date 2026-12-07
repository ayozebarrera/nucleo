using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The look of the embestida dash (roadmap 0o; tuning in giant-motor.json <c>anim.dash</c>, <see cref="DashLookConfig"/>).
    /// <list type="bullet">
    /// <item>After-images: copies of the golem's own body (built once, pooled), left along the path every
    /// <c>ghostSpacing</c> m in the pose it had there, stepping through flat solid ramps (amber, then deep amber)
    /// and gone. Hard steps, no soft alpha, no halo (the toon dither, <c>_Coverage</c>, is available per step but turns
    /// into a pale edge-lit haze in the composite, so the shipped steps are solid).</item>
    /// <item>Speed streaks: one- and two-pixel lines at body height behind the golem, eaten from their tail in whole
    /// pixels (one mesh, the pixel sprite shader, like the motes).</item>
    /// <item>Dust kicked back at the start (in the air a smaller puff at the waist), a skid puff at the end on the ground,
    /// a small shake and a brief camera nudge along the dash (both off with the camera-shake option).</item>
    /// </list>
    /// Purely visual: nothing here changes how the dash plays.
    /// </summary>
    public sealed class DashTrail : MonoBehaviour
    {
        sealed class Ghost
        {
            public Transform root;
            public StoneGiant body;
            public Material mat;
            public float age = -1f;
        }

        struct Streak { public Vector3 head; public float len, age, life; public int dir, thick; public Color c; }

        ZoneGame game;
        GiantController giant;
        DashLookConfig cfg;
        readonly List<Ghost> ghosts = new();
        readonly List<Streak> streaks = new();
        Color[][] ramps;
        Color[] streakCols;
        float travelled, streakT, nudgeT = -1f; int nudgeDir, salt;
        Vector3 lastPos;
        bool wasDashing;
        Mesh mesh; Material streakMat; Vector3[] verts; Color[] cols;
        const int MaxStreaks = 40;

        /// <summary>Camera offset of the nudge this frame (world, x only); ZoneGame adds it to the camera.</summary>
        public Vector3 CameraNudge
        {
            get
            {
                if (nudgeT < 0f || cfg == null || cfg.nudgeTime <= 0f) return Vector3.zero;
                float u = Mathf.Clamp01(nudgeT / cfg.nudgeTime);
                // quick out along the dash, eased back: the frame is pulled by the golem, then settles
                float k = u < 0.25f ? Mathf.SmoothStep(0f, 1f, u / 0.25f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.25f) / 0.75f);
                return new Vector3(nudgeDir * cfg.nudge * k, 0f, 0f);
            }
        }

        /// <summary>Wires the trail to the playable golem and builds the pooled after-images.</summary>
        public void Init(ZoneGame g, GiantController controller, DashLookConfig config, TextAsset golemModel)
        {
            game = g; giant = controller; cfg = config ?? new DashLookConfig();
            int steps = Mathf.Max(1, Mathf.Min(cfg.ghostRamps?.Length ?? 0, cfg.ghostCoverage?.Length ?? 0));
            ramps = new Color[steps][];
            for (int s = 0; s < steps; s++)
            {
                var hex = cfg.ghostRamps != null && s < cfg.ghostRamps.Length ? cfg.ghostRamps[s].Split(',') : null;
                ramps[s] = new Color[4];
                for (int i = 0; i < 4; i++) ramps[s][i] = NucleoPalette.Hex(hex != null && i < hex.Length ? hex[i].Trim() : "f5b45c");
            }
            var sc = cfg.streakColors != null && cfg.streakColors.Length > 0 ? cfg.streakColors : new[] { "fffbe3" };
            streakCols = new Color[sc.Length];
            for (int i = 0; i < sc.Length; i++) streakCols[i] = NucleoPalette.Hex(sc[i]).linear; // vertex colours: linear
            for (int i = 0; i < Mathf.Clamp(cfg.ghostMax, 0, 12) && golemModel != null; i++)
            {
                var gh = new Ghost { root = new GameObject("DashGhost").transform };
                gh.root.SetParent(transform, false);
                gh.mat = game.MakeToon("d97a3e", "f5b45c", "f2d27a", "fffbe3");
                gh.mat.SetFloat("_NoOutline", 1f); gh.mat.SetFloat("_CorruptImmune", 1f);
                gh.mat.SetVector("_OwnKey", new Vector4(0.35f, 0.8f, -0.5f, 1f)); // the same amber in every zone's light
                gh.body = new GameObject("Body").AddComponent<StoneGiant>();
                gh.body.transform.SetParent(gh.root, false);
                gh.body.Build(golemModel, gh.mat, gh.mat, gh.mat);
                foreach (var r in gh.root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                gh.root.gameObject.SetActive(false);
                ghosts.Add(gh);
            }
            BuildStreakMesh();
        }

        void BuildStreakMesh()
        {
            verts = new Vector3[MaxStreaks * 4]; cols = new Color[MaxStreaks * 4];
            var uv = new Vector2[MaxStreaks * 4]; var tris = new int[MaxStreaks * 6];
            for (int i = 0; i < MaxStreaks; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4, k = i * 6;
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
            }
            mesh = new Mesh { name = "DashStreaks" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            streakMat = new Material(game.Fx.SpriteShader) { mainTexture = Texture2D.whiteTexture };
            streakMat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            var go = new GameObject("DashStreaks");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = streakMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static float H(int i, int k) => Mathf.Abs(ProcMesh.Hash(i, k, 0, 4211));

        void LateUpdate()
        {
            if (giant == null || giant.Motor == null || cfg == null) return;
            float dt = Time.deltaTime;
            var m = giant.Motor;
            bool dashing = m.Action == GiantAction.Ram && !giant.Dying;
            var pos = giant.transform.position;
            if (dashing && !wasDashing) Begin(pos, m.Facing, m.Grounded);
            if (!dashing && wasDashing) End(pos, m.Facing, m.Grounded);
            if (dashing)
            {
                travelled += Mathf.Abs(pos.x - lastPos.x);
                if (travelled >= cfg.ghostSpacing) { travelled -= cfg.ghostSpacing; SpawnGhost(); }
                streakT += dt;
                while (cfg.streakEvery > 0f && streakT >= cfg.streakEvery) { streakT -= cfg.streakEvery; SpawnStreak(pos, m.Facing, false); }
            }
            wasDashing = dashing; lastPos = pos;
            if (nudgeT >= 0f) { nudgeT += dt; if (nudgeT > cfg.nudgeTime) nudgeT = -1f; }
            StepGhosts(dt);
            StepStreaks(dt);
        }

        void Begin(Vector3 pos, int facing, bool grounded)
        {
            travelled = 0f; streakT = 0f;
            SpawnGhost(); // the first copy where it set off: the start reads at once
            for (int i = 0; i < cfg.streaksAtStart; i++) SpawnStreak(pos, facing, true);
            if (SettingsStore.Current.cameraShake) { nudgeT = 0f; nudgeDir = facing; }
            game.Shake(cfg.shake);
            var fx = game.Fx;
            if (fx == null) return;
            // dust kicked back off the planted foot; in the air a smaller puff where the push came from
            if (grounded) fx.Play("dust-poof", pos - new Vector3(facing * 0.3f, 0f, 0f), cfg.startDust, facing > 0);
            else fx.Play("dust-poof", pos + new Vector3(-facing * 0.4f, 1.0f, 0f), cfg.startDust * 0.6f, facing > 0);
        }

        void End(Vector3 pos, int facing, bool grounded)
        {
            // the skid: dust thrown ahead of the braking foot
            if (grounded && game.Fx != null) game.Fx.Play("dust-poof", pos + new Vector3(facing * 0.5f, 0f, 0f), cfg.endDust, facing < 0);
        }

        void SpawnGhost()
        {
            var vis = giant.Visual;
            if (vis == null || ghosts.Count == 0) return;
            // reuse the oldest
            Ghost g = ghosts[0];
            foreach (var x in ghosts) { if (x.age < 0f) { g = x; break; } if (x.age > g.age) g = x; }
            g.root.position = vis.position + new Vector3(0f, 0f, cfg.ghostDepth);
            g.root.rotation = vis.rotation;
            var parent = vis.parent != null ? vis.parent.lossyScale : Vector3.one;
            g.root.localScale = Vector3.Scale(parent, vis.localScale);
            g.body.Apply(giant.DrawnPose);
            g.age = 0f;
            SetStep(g, 0);
            g.root.gameObject.SetActive(true);
        }

        void SetStep(Ghost g, int s)
        {
            var r = ramps[Mathf.Clamp(s, 0, ramps.Length - 1)];
            g.mat.SetColor("_ColShadow", r[0]); g.mat.SetColor("_ColMid", r[1]); g.mat.SetColor("_ColLight", r[2]); g.mat.SetColor("_ColHigh", r[3]);
            g.mat.SetFloat("_Coverage", cfg.ghostCoverage != null && s < cfg.ghostCoverage.Length ? cfg.ghostCoverage[s] : 0.25f);
            g.mat.SetColor("_Emission", Color.black);
        }

        void StepGhosts(float dt)
        {
            float step = Mathf.Max(0.01f, cfg.ghostStep);
            foreach (var g in ghosts)
            {
                if (g.age < 0f) continue;
                int before = (int)(g.age / step);
                g.age += dt;
                int now = (int)(g.age / step);
                if (now >= ramps.Length) { g.age = -1f; g.root.gameObject.SetActive(false); continue; }
                if (now != before) SetStep(g, now);
            }
        }

        void SpawnStreak(Vector3 pos, int facing, bool atStart)
        {
            if (streaks.Count >= MaxStreaks) streaks.RemoveAt(0);
            int i = salt++;
            // between the knees and the shoulders, behind the body's back edge; the first ones further back (the burst)
            float y = 0.35f + 1.75f * H(i, 1);
            float back = (atStart ? 0.2f + 1.4f * H(i, 2) : 0.5f + 0.6f * H(i, 2));
            var head = pos + new Vector3(-facing * back, y, 0.4f + 0.1f * H(i, 5)); // behind the golem, before its copies
            streaks.Add(new Streak
            {
                head = head, dir = facing, len = Mathf.Lerp(cfg.streakMin, cfg.streakMax, H(i, 3)),
                life = cfg.streakLife * (0.7f + 0.6f * H(i, 4)), age = 0f, thick = H(i, 6) < 0.3f ? 2 : 1,
                c = streakCols[i % streakCols.Length],
            });
        }

        void StepStreaks(float dt)
        {
            if (mesh == null) return;
            float texel = game.Fx != null ? game.Fx.Texel : 0.056f;
            for (int i = streaks.Count - 1; i >= 0; i--)
            {
                var s = streaks[i]; s.age += dt; streaks[i] = s;
                if (s.age >= s.life) streaks.RemoveAt(i);
            }
            for (int i = 0; i < MaxStreaks; i++)
            {
                int b = i * 4;
                if (i >= streaks.Count) { verts[b] = verts[b + 1] = verts[b + 2] = verts[b + 3] = Vector3.zero; continue; }
                var s = streaks[i];
                // eaten from the tail in three hard steps; snapped to whole pixels
                int step = Mathf.Min(2, (int)(3f * s.age / Mathf.Max(0.01f, s.life)));
                float len = Mathf.Max(texel * 2f, Mathf.Round(s.len * (1f - 0.33f * step) / texel) * texel);
                float x0 = Mathf.Round(s.head.x / texel) * texel, y0 = Mathf.Round(s.head.y / texel) * texel;
                float x1 = x0 - s.dir * len, h = s.thick * texel;
                float lo = Mathf.Min(x0, x1), hi = Mathf.Max(x0, x1);
                verts[b] = new Vector3(lo, y0, s.head.z); verts[b + 1] = new Vector3(hi, y0, s.head.z);
                verts[b + 2] = new Vector3(lo, y0 + h, s.head.z); verts[b + 3] = new Vector3(hi, y0 + h, s.head.z);
                cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = s.c;
            }
            mesh.vertices = verts; mesh.colors = cols;
            var p = giant.transform.position;
            mesh.bounds = new Bounds(p, new Vector3(30f, 10f, 4f));
        }

        void OnDestroy()
        {
            foreach (var g in ghosts) if (g.mat != null) Destroy(g.mat);
            if (mesh != null) Destroy(mesh);
            if (streakMat != null) Destroy(streakMat);
        }
    }
}
