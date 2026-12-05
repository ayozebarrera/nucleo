using System;
using System.Collections.Generic;
using UnityEngine;

// G11's own mechanic (design/combate/jefes-mecanicas.md, "G11"): the cave-in rocks stay on the floor as temporary
// platforms (they crack, then crumble; never trap the hero, never block a door), the slam leaves the guardian bent over
// with his core open (punches there do more), and the fight teaches the pattern early (cave-in, then slam). Numbers in
// GuardianConfig (guardian-grieta.json). Pure rules, no scene access (GuardianArenaTests); the view is Guardian.cs.

namespace Nucleo.Gameplay
{
    /// <summary>Life of a rubble block: Waiting (landed on the hero: passable until he leaves) → Solid → Cracking
    /// (telegraph, still solid) → Crumbling (not solid) → Gone.</summary>
    public enum CaveBlockPhase { Waiting, Solid, Cracking, Crumbling, Gone }

    /// <summary>One rubble block left by a cave-in rock (room x of its centre, floor y of its base).</summary>
    public sealed class CaveBlock
    {
        /// <summary>Centre x and base y (world/room metres).</summary>
        public float x, y;
        /// <summary>Half width and height (m).</summary>
        public float halfWidth, height;
        /// <summary>Seconds since it landed.</summary>
        public float age;
        /// <summary>Seconds since it started crumbling.</summary>
        public float crumbleT;
        /// <summary>Where it is in its life.</summary>
        public CaveBlockPhase phase;
        /// <summary>True while the hero can stand on it.</summary>
        public bool Solid => phase == CaveBlockPhase.Solid || phase == CaveBlockPhase.Cracking;
        /// <summary>Left and right edges.</summary>
        public float X0 => x - halfWidth;
        /// <summary>Right edge.</summary>
        public float X1 => x + halfWidth;
        /// <summary>Top of the block.</summary>
        public float Top => y + height;
        /// <summary>True if [x0, x1] × [y0, y1] overlaps the block.</summary>
        public bool Overlaps(float x0, float x1, float y0, float y1) => x0 < X1 && x1 > X0 && y0 < Top && y1 > y;
    }

    /// <summary>The attacks the teaching plan can force (mirrors the guardian's attacks).</summary>
    public enum GuardianMove { None, Slam, Rain, Sweep, Charge, Leap, Cave }

    /// <summary>
    /// The G11 arena rules: the rubble blocks, the open core and the teaching order of the attacks. The view feeds it
    /// the hero's and the guardian's boxes each frame and builds/removes the blocks' bodies from <see cref="Blocks"/>.
    /// </summary>
    public sealed class GuardianArena
    {
        readonly GuardianConfig cfg;
        readonly float floorY;
        readonly List<(float x0, float x1)> doors = new();
        readonly List<CaveBlock> blocks = new();
        int attacksBegun;
        bool caveFollowUp;

        /// <summary>Every block not yet gone (the view keeps one body per block).</summary>
        public IReadOnlyList<CaveBlock> Blocks => blocks;

        /// <summary>The arena of a guardian whose feet stand at <paramref name="floor"/>. <paramref name="doorZones"/>: x
        /// ranges of the doors' barrier areas (no block within <c>caveDoorClear</c> of them).</summary>
        public GuardianArena(GuardianConfig config, float floor, IEnumerable<(float x0, float x1)> doorZones = null)
        {
            cfg = config ?? new GuardianConfig();
            floorY = floor;
            if (doorZones != null) doors.AddRange(doorZones);
        }

        // ------------------------------------------------------------------ blocks
        /// <summary>True if a rock landing at (<paramref name="x"/>, <paramref name="landY"/>) may stay as a block: on the
        /// arena floor, clear of every door, and not inside the guardian's body [<paramref name="bossX0"/>, <paramref name="bossX1"/>].</summary>
        public bool CanSettle(float x, float landY, float bossX0, float bossX1)
        {
            if (Mathf.Abs(landY - floorY) > 0.05f) return false;
            float h = cfg.caveBlockWidth * 0.5f;
            foreach (var (d0, d1) in doors)
                if (x + h > d0 - cfg.caveDoorClear && x - h < d1 + cfg.caveDoorClear) return false;
            return !(x + h > bossX0 && x - h < bossX1);
        }

        /// <summary>A rock landed and stays: a new block (Waiting if it landed on the hero). Any older block it overlaps
        /// starts crumbling at once (never a tower). Returns the block.</summary>
        public CaveBlock Settle(float x, bool onHero)
        {
            var b = new CaveBlock { x = x, y = floorY, halfWidth = cfg.caveBlockWidth * 0.5f, height = cfg.caveBlockHeight,
                phase = onHero ? CaveBlockPhase.Waiting : CaveBlockPhase.Solid };
            foreach (var o in blocks)
                if (o.phase < CaveBlockPhase.Crumbling && o.X0 < b.X1 && o.X1 > b.X0) Crumble(o);
            blocks.Add(b);
            return b;
        }

        static void Crumble(CaveBlock b) { if (b.phase < CaveBlockPhase.Crumbling) { b.phase = CaveBlockPhase.Crumbling; b.crumbleT = 0f; } }

        /// <summary>
        /// Advances every block <paramref name="dt"/> seconds. <paramref name="heroInside"/>(block) tells whether the
        /// hero's body overlaps it (a Waiting block turns solid once he is out). A moving guardian whose body spans
        /// [<paramref name="bossX0"/>, <paramref name="bossX1"/>] crumbles the blocks he touches.
        /// </summary>
        public void Tick(float dt, Func<CaveBlock, bool> heroInside, float bossX0, float bossX1, bool bossMoving)
        {
            for (int i = blocks.Count - 1; i >= 0; i--)
            {
                var b = blocks[i];
                b.age += dt;
                if (b.phase == CaveBlockPhase.Crumbling)
                {
                    b.crumbleT += dt;
                    if (b.crumbleT >= cfg.caveCrumbleTime) { b.phase = CaveBlockPhase.Gone; blocks.RemoveAt(i); }
                    continue;
                }
                if (bossMoving && b.X0 < bossX1 && b.X1 > bossX0) { Crumble(b); continue; }
                if (b.age >= cfg.caveBlockLife) { Crumble(b); continue; }
                if (b.phase == CaveBlockPhase.Waiting) { if (heroInside == null || !heroInside(b)) b.phase = CaveBlockPhase.Solid; }
                if (b.phase == CaveBlockPhase.Solid && b.age >= cfg.caveBlockLife - cfg.caveCrumbleWarn) b.phase = CaveBlockPhase.Cracking;
            }
        }

        /// <summary>Every block crumbles (the guardian is beaten).</summary>
        public void CrumbleAll() { foreach (var b in blocks) Crumble(b); }

        /// <summary>0..1 how far into its cracking telegraph a block is (0 before it starts).</summary>
        public float CrackK(CaveBlock b) =>
            cfg.caveCrumbleWarn <= 0f ? 0f : Mathf.Clamp01((b.age - (cfg.caveBlockLife - cfg.caveCrumbleWarn)) / cfg.caveCrumbleWarn);

        // ------------------------------------------------------------------ core
        /// <summary>True while the core is open: within <c>coreWindow</c> of the slam's impact (<paramref name="sinceImpact"/>).</summary>
        public bool CoreOpen(bool inSlamRecover, float sinceImpact) => inSlamRecover && sinceImpact >= 0f && sinceImpact < cfg.coreWindow;

        /// <summary>True if a punch whose fist is at <paramref name="fist"/> reaches the core at <paramref name="core"/>.</summary>
        public bool ReachesCore(Vector2 fist, Vector2 core) => (fist - core).sqrMagnitude <= cfg.coreRadius * cfg.coreRadius;

        /// <summary>A punch's damage: ×<c>coreMult</c> when the core is open and the fist reaches it.</summary>
        public float PunchDamage(float baseDamage, bool coreOpen, bool reachesCore) => coreOpen && reachesCore ? baseDamage * cfg.coreMult : baseDamage;

        /// <summary>The bent-over recover pose time: <paramref name="t"/> seconds into the recover mapped onto the strike
        /// curve (impact at 0; the curve rises between 0.7 and 1.7 s after impact), held fully bent for <c>slamBentHold</c>
        /// and rising over the rest of <c>slamRecover</c>.</summary>
        public float BentPoseTime(float t)
        {
            float hold = Mathf.Clamp(cfg.slamBentHold, 0f, cfg.slamRecover);
            if (t < hold) return hold <= 0f ? 0.7f : 0.7f * t / hold;
            float rise = Mathf.Max(0.01f, cfg.slamRecover - hold);
            return 0.7f + Mathf.Clamp01((t - hold) / rise);
        }

        // ------------------------------------------------------------------ teaching order
        /// <summary>
        /// The guardian is about to pick an attack: returns the move the plan forces, or None for a free pick. After a
        /// cave-in (<see cref="NoteCaveEnded"/>) the slam is forced (when <c>caveThenSlam</c>); the
        /// <c>caveTeachAt</c>-th attack of the fight is the cave-in.
        /// </summary>
        public GuardianMove Forced()
        {
            if (caveFollowUp) return GuardianMove.Slam;
            if (cfg.caveTeachAt > 0 && attacksBegun + 1 == cfg.caveTeachAt) return GuardianMove.Cave;
            return GuardianMove.None;
        }

        /// <summary>True if the next forced pick is the teaching cave-in (it falls unshifted).</summary>
        public bool TeachingCave => !caveFollowUp && cfg.caveTeachAt > 0 && attacksBegun + 1 == cfg.caveTeachAt;

        /// <summary>An attack began (free, forced or a combo).</summary>
        public void NoteBegun(GuardianMove m)
        {
            attacksBegun++;
            if (m == GuardianMove.Slam) caveFollowUp = false;
        }

        /// <summary>A cave-in ended: the slam comes next if the pattern asks for it.</summary>
        public void NoteCaveEnded() { if (cfg.caveThenSlam) caveFollowUp = true; }

        /// <summary>Attacks begun so far.</summary>
        public int AttacksBegun => attacksBegun;

        /// <summary>True if the cave-in can be picked freely in this phase.</summary>
        public bool CaveInPool(bool phase2) => phase2 || cfg.caveInPhase1;
    }
}
