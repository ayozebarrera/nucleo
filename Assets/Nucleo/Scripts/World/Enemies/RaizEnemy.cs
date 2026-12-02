using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'g' Raíz acechante (design/zonas/bosque-hundido-m3.md, B4/B6/B9: "leer las grietas del suelo y apartarse; golpe
    /// cuando asoma"). The one enemy made of corruption roots (design/arte/corrupcion.md): a knot of tapered, twisting
    /// roots that grows out of a crack in the floor (<see cref="RootTangle"/>, no model). Hidden under its patch of floor
    /// it cannot be hit nor touched. When the golem stands near it, the ground cracks under the golem: root tips poke
    /// out twitching and dust puffs up (telegraph ≥ 0.4 s, the spot is fixed when it starts), then it erupts there
    /// (hurts), stays up (the punish window: punches land only now) and sinks back to move underground. 2 hits.
    /// <para>Attack cycle: Ready (hidden, stalking) → Telegraph (cracks) → Active (erupt) → Recover (up) → Cooldown
    /// (sinks, hidden) → Ready.</para>
    /// </summary>
    public sealed class RaizEnemy : Enemy
    {
        RaizTuning R;
        AttackCycle cycle;
        RootTangle tangle;
        float reach, homeX, floorY, dustT, strikeX;
        int floorRow;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.raiz;
        /// <inheritdoc/>
        protected override string ModelName => null; // built from roots
        /// <inheritdoc/>
        protected override float Size => 2.4f;
        /// <inheritdoc/>
        protected override (string s, string m, string l, string h, float emission, bool corrupt) Paint(string src) => ("1c1924", "2e1636", "4a2156", "6b2d78", 0f, true);
        /// <inheritdoc/>
        protected override bool Exposed => cycle != null && RootRules.Exposed(cycle.Phase) && reach > 0.15f;
        /// <inheritdoc/>
        protected override (Vector2 size, Vector2 centre) Body
        {
            get
            {
                float h = Mathf.Max(0.2f, T.bodyHeight * reach);
                return (new Vector2(T.bodyWidth, h), new Vector2(0f, h * 0.5f));
            }
        }

        /// <summary>Phase name (logs and captures).</summary>
        public AttackPhase Phase => cycle != null ? cycle.Phase : AttackPhase.Ready;

        /// <inheritdoc/>
        protected override (Mesh mesh, Material[] materials) BuildBody()
        {
            // the corruption root ramp (corrupcion.md, "Color"): dark violet roots whose veins pulse, magenta-cored knots
            var root = BodyMaterial("1c1924", "2e1636", "4a2156", "6b2d78", 0.2f, true);
            var knot = BodyMaterial("2e1636", "6b2d78", "9c3c9e", "d055c9", 0.5f, true);
            tangle = new RootTangle(2);
            int seedL = seed;
            // three to four main roots of different length and girth spiral up out of the crack, each with its own lean;
            // a few thin branches; two knots. Organic: every point wobbles, nothing is straight or repeated.
            int mains = 3 + (seedL & 1);
            for (int r = 0; r < mains; r++)
            {
                float len = T.bodyHeight * (0.7f + 0.35f * Mathf.Abs(ProcMesh.Hash(seedL, r, 1, 71)));
                float lean = 0.35f * ProcMesh.Hash(seedL, r, 2, 71);
                float phase = r * 2.1f + ProcMesh.Hash(seedL, r, 3, 71) * 3f;
                float spread = 0.12f + 0.1f * Mathf.Abs(ProcMesh.Hash(seedL, r, 4, 71));
                var pts = new List<Vector3>();
                int n = 9;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)(n - 1);
                    float y = -0.35f + (len + 0.35f) * k;
                    float sway = Mathf.Sin(phase + k * 4.2f) * spread * (0.4f + k) + lean * k * k;
                    float depth = Mathf.Cos(phase + k * 3.7f) * 0.18f;
                    pts.Add(new Vector3(sway + 0.05f * ProcMesh.Hash(seedL, r, i, 72), y, depth));
                }
                float r0 = 0.2f * (0.75f + 0.4f * Mathf.Abs(ProcMesh.Hash(seedL, r, 5, 71)));
                int t = tangle.AddTube(pts, r0, 0.025f, 0, seedL + r);
                // a thin branch off the upper half, curling outward
                int at = 4 + (r % 3);
                var bp = pts[at];
                var b = new List<Vector3>();
                float side = ProcMesh.Hash(seedL, r, 6, 71) >= 0f ? 1f : -1f;
                for (int i = 0; i < 5; i++)
                {
                    float k = i / 4f;
                    b.Add(bp + new Vector3(side * (0.45f * k + 0.1f * k * k), 0.35f * k - 0.12f * k * k, 0.1f * k));
                }
                tangle.AddTube(b, r0 * 0.45f, 0.015f, 0, seedL + 40 + r, t, at);
                if (r < 2)
                {
                    float ks = 0.26f + 0.1f * Mathf.Abs(ProcMesh.Hash(seedL, r, 7, 71));
                    var kp = pts[3 + r * 2];
                    tangle.AddBlob(ProcMesh.Rock(seedL + 90 + r, new Vector3(ks, ks * 0.8f, ks), 1, 0.35f),
                        Matrix4x4.TRS(kp, Quaternion.Euler(0f, 0f, 30f * r), Vector3.one), t, 3 + r * 2, 1);
                }
            }
            var mesh = tangle.Finish("RaizAcechante");
            tangle.Animate(0f, 1f, 0f, 0f);
            return (mesh, new[] { root, knot });
        }

        /// <inheritdoc/>
        protected override void Setup()
        {
            R = (RaizTuning)T;
            floorRow = Mathf.FloorToInt(Cells.yMin);
            homeX = room.transform.TransformPoint(new Vector3(Cells.center.x, 0f, 0f)).x;
            floorY = room.transform.TransformPoint(new Vector3(0f, floorRow, 0f)).y;
            strikeX = homeX;
            pose.position = new Vector3(homeX, floorY, 0f);
            cycle = new AttackCycle(R.telegraph, R.erupt, R.up, R.cooldown, R.firstDelay);
            modelT.gameObject.SetActive(false);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var entered = cycle.Tick(dt);
            var golem = game.PlayerPosition;
            float twitch = 0f;
            switch (cycle.Phase)
            {
                case AttackPhase.Ready:
                    reach = 0f; glow = 0f;
                    if (RootRules.Stalks(new Vector2(homeX, floorY), golem, R.triggerRange, R.triggerHeight))
                    {
                        float x = RootRules.StrikeX(homeX, golem.x, R.leash);
                        if (FloorAt(x))
                        {
                            strikeX = x; pose.position = new Vector3(x, floorY, 0f);
                            cycle.Begin(); dustT = 0f;
                            Debug.Log($"[Enemy] {name} telegraph x={x:F1} t={Time.time:F2}");
                            Sound(T.telegraphSound, T.telegraphVolume);
                        }
                    }
                    break;
                case AttackPhase.Telegraph:
                {
                    // the ground cracks: the tips poke out of the crack and twitch, dust and dark motes puff up
                    float k = cycle.TelegraphProgress;
                    reach = 0.05f + 0.07f * k; twitch = 0.05f; glow = k;
                    dustT -= dt;
                    if (dustT <= 0f)
                    {
                        dustT = 0.18f;
                        float j = 0.5f * ProcMesh.Hash(seed, (int)(Time.time * 40f), 2, 5);
                        game.Fx.Play("dust-poof", new Vector3(strikeX + j, floorY + 0.1f, 0f), 0.45f + 0.3f * k, false, -1.2f);
                        game.Fx.Motes(new Bounds(new Vector3(strikeX, floorY + 0.2f, 0f), new Vector3(1.2f, 0.3f, 0.5f)), 3, CorruptMotes, -1.25f, seed + (int)(Time.time * 60f), 0.4f, 0.6f);
                    }
                    break;
                }
                case AttackPhase.Active:
                    if (entered == AttackPhase.Active)
                    {
                        Sound(T.attackSound, T.attackVolume); game.Shake(0.1f);
                        game.Fx.Play("dust-poof", new Vector3(strikeX, floorY + 0.2f, 0f), 1.1f, false, -1.2f);
                    }
                    reach = Mathf.MoveTowards(reach, 1f, R.riseRate * dt); glow = 1f;
                    break;
                case AttackPhase.Recover:
                    // up and swaying: the window to punch it
                    reach = Mathf.MoveTowards(reach, 1f, R.riseRate * dt); twitch = 0.015f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
                default:
                    reach = Mathf.MoveTowards(reach, 0f, R.sinkRate * dt); glow = 0f;
                    break;
            }
            modelT.gameObject.SetActive(reach > 0.01f);
            if (reach > 0.01f) tangle.Animate(reach, 1f, twitch, Time.time);
        }

        // Floor under x on its own row (rock below, air above), clear of doors.
        bool FloorAt(float x)
        {
            var l = room.transform.InverseTransformPoint(new Vector3(x, floorY, 0f));
            int cx = Mathf.FloorToInt(l.x);
            if (!SolidCell(cx, floorRow - 1) || SolidCell(cx, floorRow)) return false;
            for (int dy = -1; dy <= 3; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if (char.IsDigit(room.Grid.At(cx + dx, floorRow + dy))) return false;
            return true;
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from)
        {
            // struck, it shudders and sinks early (the up time is cut short)
            cycle.Cancel();
        }
    }
}
