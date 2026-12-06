using System;
using System.Collections.Generic;
using UnityEngine;

// The boss-fight autopilot of the QA tools (tools/qa/jefes.sh, -nucleoPilot combate; production/qa/README.md, "Combates
// de jefe"). It is NOT a player: it reads the fight from what the bosses report (BossHazards) instead of from the
// screen, so its numbers are a floor for "can this be dodged and punished at all", not a measure of how it feels.
// Pure data and rules, no scene access (unit-tested in BossPilotTests).

namespace Nucleo.Gameplay
{
    /// <summary>Something that will hurt the hero: a box in room metres, when it starts hurting and how it moves.</summary>
    public struct PilotDanger
    {
        /// <summary>Stable id while this danger lasts (the pilot's reaction time counts from the first frame it is seen).</summary>
        public int id;
        /// <summary>The box that hurts (room metres).</summary>
        public Rect area;
        /// <summary>Seconds until it starts hurting (0 = it hurts now) and how long it then hurts.</summary>
        public float eta, lasts;
        /// <summary>Horizontal speed of the box once it hurts (m/s; 0 = it stays put).</summary>
        public float vx;
        /// <summary>A moving box: its leading edge never passes this x (NaN = it runs to the wall).</summary>
        public float endX;
        /// <summary>True for the follow-up of an attack already announced (a shockwave after a slam): no reaction time.</summary>
        public bool known;
        /// <summary>Frame it was last reported in.</summary>
        public int frame;
    }

    /// <summary>What the bosses tell the autopilot each frame. Off (and free) unless <see cref="Active"/>.</summary>
    public static class BossHazards
    {
        /// <summary>Set by the game when a fight pilot runs; the bosses report nothing otherwise.</summary>
        public static bool Active;
        static readonly List<PilotDanger> list = new();

        /// <summary>Where to punch (room metres), half the width of what takes the punch there.</summary>
        public static Vector2 TargetAt; public static float TargetHalfWidth;
        /// <summary>True in a punish window; <see cref="TargetAlways"/>: punches also count outside the windows.</summary>
        public static bool TargetOpen, TargetAlways;
        /// <summary>Outside a window the punch only counts from this side of the target (-1 left, +1 right, 0 either).</summary>
        public static int TargetSide;
        /// <summary>Floor span the hero may use (m) and its height.</summary>
        public static float ArenaMin, ArenaMax, FloorY;
        /// <summary>Boss state name and phase (logs).</summary>
        public static string State = ""; public static int Phase = 1;
        /// <summary>Frame of the last <see cref="Target"/> call (-1 = never).</summary>
        public static int TargetFrame = -1;

        /// <summary>Something flying at the hero that a punch sends back (La Sombra's copied crystal, jefes-mecanicas.md
        /// N2): where it is and the frame it was last reported in (-1 = none).</summary>
        public static Vector2 ParryAt; public static int ParryFrame = -1;

        /// <summary>A lunge the golem can meet head-on with its own embestida (La Sombra's copied embestida, the clash):
        /// the frame it was last reported in (-1 = none), which copy it is, the x of the lunge's front, the direction it
        /// goes (+1 right), whether it is under way and, if not, the seconds until it starts.</summary>
        public static int ClashFrame = -1, ClashCopy, ClashDir; public static float ClashFront, ClashEta; public static bool ClashLive;

        /// <summary>Reports a lunge that can be met head-on this frame.</summary>
        public static void Clash(int frame, int copy, float front, int dir, bool live, float eta)
        { if (!Active) return; ClashFrame = frame; ClashCopy = copy; ClashFront = front; ClashDir = dir; ClashLive = live; ClashEta = live ? 0f : eta; }

        /// <summary>Reports a thing to punch back this frame.</summary>
        public static void Parry(int frame, Vector2 at) { if (!Active) return; ParryAt = at; ParryFrame = frame; }

        /// <summary>Forgets everything (a new room).</summary>
        public static void Reset() { list.Clear(); TargetFrame = -1; ParryFrame = -1; ClashFrame = -1; State = ""; Phase = 1; }

        /// <summary>Reports a danger for this frame (replaces the one with the same id).</summary>
        public static void Report(int frame, int id, Rect area, float eta, float lasts = 0.1f, float vx = 0f, float endX = float.NaN, bool known = false)
        {
            if (!Active) return;
            var d = new PilotDanger { id = id, area = area, eta = Mathf.Max(0f, eta), lasts = lasts, vx = vx, endX = endX, known = known, frame = frame };
            for (int i = 0; i < list.Count; i++) if (list[i].id == id) { list[i] = d; return; }
            list.Add(d);
        }

        /// <summary>Reports where the boss can be punched and the floor of the fight.</summary>
        public static void Target(int frame, Vector2 at, float halfWidth, bool open, bool always, int side, float arenaMin, float arenaMax, float floorY, string state, int phase)
        {
            if (!Active) return;
            TargetFrame = frame; TargetAt = at; TargetHalfWidth = halfWidth; TargetOpen = open; TargetAlways = always; TargetSide = side;
            ArenaMin = arenaMin; ArenaMax = arenaMax; FloorY = floorY; State = state; Phase = phase;
        }

        /// <summary>The dangers reported in <paramref name="frame"/> or the one before (the bosses may update after the
        /// pilot reads); older ones are dropped.</summary>
        public static List<PilotDanger> Current(int frame)
        {
            list.RemoveAll(d => d.frame < frame - 1);
            return list;
        }
    }

    /// <summary>How the pilot plays. <see cref="aggressive"/>: punch whenever a punch counts and it is safe; otherwise
    /// only in the punish windows (the boss recovering).</summary>
    [Serializable]
    public sealed class BossPilotConfig
    {
        /// <summary>Seconds between a new telegraph appearing and the pilot acting on it.</summary>
        public float reaction = 0.25f;
        /// <summary>Clearance kept from a danger's edge (m) and spare time when leaving one (s).</summary>
        public float margin = 0.35f, timeMargin = 0.2f;
        /// <summary>Seconds between punches.</summary>
        public float punchEvery = 0.3f;
        /// <summary>Gap between the hero's centre and the target's edge at which a punch lands (m).</summary>
        public float punchReach = 1.6f;
        /// <summary>Punch outside the punish windows too.</summary>
        public bool aggressive = true;
        /// <summary>Captures only (-nucleoPilotTerco): punch whenever in reach, even while the boss is guarded, to show
        /// the punches clanging off (Story: jefes-ritmo).</summary>
        public bool stubborn;
        /// <summary>Distance from the target the cautious pilot waits at between windows (m).</summary>
        public float waitDistance = 3.5f;
        /// <summary>The hero: run speed, jump height, time to the apex, fall gravity multiplier, half width, height.</summary>
        public float runSpeed = 6.5f, jumpHeight = 2.3f, timeToApex = 0.46f, fallGravityMult = 1.7f, halfWidth = 0.65f, height = 2.3f;
        /// <summary>How far ahead a danger is planned for (s).</summary>
        public float horizon = 2.5f;

        float G => 2f * jumpHeight / (timeToApex * timeToApex);

        /// <summary>Seconds from the jump until the feet are above <paramref name="h"/> (infinite if the jump never gets there).</summary>
        public float RiseTime(float h)
        {
            if (h <= 0f) return 0f;
            if (h >= jumpHeight) return float.PositiveInfinity;
            float v0 = 2f * jumpHeight / timeToApex;
            return (v0 - Mathf.Sqrt(v0 * v0 - 2f * G * h)) / G;
        }

        /// <summary>Seconds the feet stay above <paramref name="h"/> in a full jump.</summary>
        public float AirAbove(float h)
        {
            if (h >= jumpHeight) return 0f;
            return timeToApex - RiseTime(h) + Mathf.Sqrt(2f * (jumpHeight - Mathf.Max(0f, h)) / (G * fallGravityMult));
        }
    }

    /// <summary>What the pilot perceives this frame.</summary>
    public struct PilotSense
    {
        /// <summary>The hero's feet, whether it stands on the floor, where it faces, the clock.</summary>
        public float heroX, heroY; public bool grounded; public int facing; public float time;
        /// <summary>True when a boss reported a target this frame; the rest mirrors <see cref="BossHazards"/>.</summary>
        public bool hasTarget, open, always; public int side;
        public float targetX, targetY, targetHalfWidth, arenaMin, arenaMax;
    }

    /// <summary>What the pilot does this frame.</summary>
    public struct PilotOrder
    {
        /// <summary>Stick in [-1, 1], jump held, punch pressed.</summary>
        public float move; public bool jump, punch;
        /// <summary>Why (logs and tests): "leave", "jump", "wait-jump", "punch", "approach", "hold", "air".</summary>
        public string why;
    }

    /// <summary>
    /// The fight pilot's mind. Each frame, in this order: (1) a jump underway is held to its apex; (2) a moving low
    /// danger about to arrive is jumped; (3) a standing danger over the hero is left on foot if there is time, else jumped
    /// if it is low and short, else left anyway; (4) with nothing pressing it walks to the target and punches when a punch
    /// counts. It never jumps while a danger hangs above the hero's head (a high beam).
    /// </summary>
    public sealed class BossPilotBrain
    {
        readonly BossPilotConfig c;
        readonly Dictionary<int, float> firstSeen = new();
        readonly List<int> gone = new();
        float jumpAt = -9f, steerFrom = -9f, steerDir, lastPunch = -9f;

        /// <summary>Punches thrown so far.</summary>
        public int Punches { get; private set; }
        /// <summary>Evasive jumps so far.</summary>
        public int Jumps { get; private set; }

        /// <summary>Creates the mind.</summary>
        public BossPilotBrain(BossPilotConfig config) { c = config ?? new BossPilotConfig(); }

        /// <summary>Decides this frame's order.</summary>
        public PilotOrder Decide(PilotSense s, IReadOnlyList<PilotDanger> dangers)
        {
            var o = new PilotOrder { why = "hold" };
            // reaction time: a danger counts from `reaction` seconds after it first shows
            gone.Clear();
            foreach (var k in firstSeen.Keys) { bool live = false; for (int i = 0; i < dangers.Count; i++) if (dangers[i].id == k) { live = true; break; } if (!live) gone.Add(k); }
            foreach (int k in gone) firstSeen.Remove(k);
            float lo = s.arenaMin + c.halfWidth, hi = Mathf.Max(lo, s.arenaMax - c.halfWidth);
            bool noJump = false, mustJump = false; float jumpTop = 0f, steer = 0f;
            float soonest = float.MaxValue; // eta of the first standing danger over the hero
            float soonestLow = float.MaxValue, lowTop = 0f, lowLasts = 0f;
            var blocked = new List<Vector2>();
            for (int i = 0; i < dangers.Count; i++)
            {
                var d = dangers[i];
                if (!firstSeen.TryGetValue(d.id, out float seen)) { seen = s.time - (d.known ? c.reaction : 0f); firstSeen[d.id] = seen; }
                if (s.time - seen < c.reaction) continue;
                if (d.eta > c.horizon) continue;
                float top = d.area.yMax - s.heroY, bottom = d.area.yMin - s.heroY;
                if (Mathf.Abs(d.vx) > 0.01f)
                {
                    // a front running along the floor: time until its leading edge reaches the hero
                    int dir = d.vx > 0f ? 1 : -1;
                    float lead = dir > 0 ? d.area.xMax : d.area.xMin, rear = dir > 0 ? d.area.xMin : d.area.xMax;
                    float near = s.heroX - dir * c.halfWidth, far = s.heroX + dir * c.halfWidth;
                    if ((rear - far) * dir > 0f) continue; // already past
                    if (!float.IsNaN(d.endX) && (near - d.endX) * dir >= 0f) continue; // it stops before the hero
                    if (bottom >= c.height) { noJump = true; continue; }
                    float gap = Mathf.Max(0f, (near - lead) * dir), contact = d.eta + gap / Mathf.Abs(d.vx);
                    if (top < c.jumpHeight - 0.25f && contact <= c.RiseTime(top) + 0.06f) { mustJump = true; jumpTop = Mathf.Max(jumpTop, top); steer = -dir; }
                    continue;
                }
                bool over = s.heroX + c.halfWidth + c.margin > d.area.xMin && s.heroX - c.halfWidth - c.margin < d.area.xMax;
                if (bottom >= c.height - 0.05f) { if (over && d.eta < 1.2f) noJump = true; continue; } // above the head: stay down
                blocked.Add(new Vector2(d.area.xMin - c.halfWidth - c.margin, d.area.xMax + c.halfWidth + c.margin));
                if (!over) continue;
                soonest = Mathf.Min(soonest, d.eta);
                if (d.eta < soonestLow) { soonestLow = d.eta; lowTop = top; lowLasts = d.lasts; }
            }

            // (1) a jump underway: hold the button to the apex, then steer over a moving front
            if (s.time - jumpAt < c.timeToApex)
            {
                o.jump = true; o.why = "air";
                if (steerDir != 0f && s.time >= steerFrom) o.move = steerDir;
                return o;
            }
            if (!s.grounded) { o.why = "air"; if (soonest < float.MaxValue) o.move = Mathf.Sign(Nearest(s.heroX, blocked, lo, hi, s.heroX) - s.heroX); return o; }

            // (2) a front about to arrive
            if (mustJump && !noJump) return Jump(s, o, jumpTop, steer);

            // (3) a standing danger over the hero
            if (soonest < float.MaxValue)
            {
                float prefer = s.hasTarget ? s.targetX : s.heroX;
                float safe = Nearest(s.heroX, blocked, lo, hi, prefer);
                float need = Mathf.Abs(safe - s.heroX) / c.runSpeed + 0.12f;
                bool reachable = !float.IsNaN(safe) && need <= soonest;
                bool jumpable = !noJump && lowTop < c.jumpHeight - 0.25f && c.AirAbove(lowTop) >= lowLasts + 0.08f;
                if (!reachable && jumpable)
                {
                    if (soonestLow <= c.RiseTime(lowTop) + 0.06f) return Jump(s, o, lowTop, 0f);
                    o.why = "wait-jump"; return Attack(s, o, blocked, lo, hi, true);
                }
                // punching until the last safe moment is what a bold player does; the cautious one leaves at once
                if (reachable && c.aggressive && soonest - need > c.timeMargin) { var a = Attack(s, o, blocked, lo, hi, true); if (a.punch || a.why == "punch") return a; }
                if (!float.IsNaN(safe)) { o.move = Mathf.Abs(safe - s.heroX) > 0.05f ? Mathf.Sign(safe - s.heroX) : 0f; o.why = "leave"; return o; }
            }

            // (4) nothing pressing
            return Attack(s, o, blocked, lo, hi, false);
        }

        PilotOrder Jump(PilotSense s, PilotOrder o, float top, float steer)
        {
            jumpAt = s.time; steerDir = steer; steerFrom = s.time + c.RiseTime(top);
            Jumps++;
            o.jump = true; o.why = "jump";
            return o;
        }

        // Walks to where the punch lands and punches; `stay`: only punch from where it stands (a danger is coming).
        PilotOrder Attack(PilotSense s, PilotOrder o, List<Vector2> blocked, float lo, float hi, bool stay)
        {
            if (!s.hasTarget) return o;
            bool counts = s.open || (s.always && c.aggressive) || c.stubborn;
            // which side to stand on: the one asked for outside a window, else the side the hero is on
            int side = !s.open && s.side != 0 ? s.side : (s.heroX >= s.targetX ? 1 : -1);
            bool sideOk = s.open || s.side == 0 || (s.heroX - s.targetX) * s.side > 0f;
            float stand = s.targetHalfWidth + c.punchReach - 0.35f;
            float want = s.targetX + side * (counts ? stand : Mathf.Max(stand, c.waitDistance));
            if (want < lo || want > hi) { if (s.side == 0 || s.open) { side = -side; want = s.targetX + side * (counts ? stand : Mathf.Max(stand, c.waitDistance)); } want = Mathf.Clamp(want, lo, hi); }
            float gap = Mathf.Abs(s.heroX - s.targetX) - s.targetHalfWidth;
            bool level = s.targetY > s.heroY - 0.6f && s.targetY < s.heroY + 2.7f;
            bool inReach = gap <= c.punchReach && level && sideOk;
            int toward = s.targetX >= s.heroX ? 1 : -1;
            if (counts && inReach)
            {
                o.why = "punch";
                if (s.facing != toward) o.move = toward * 0.3f;
                else if (s.time - lastPunch >= c.punchEvery) { o.punch = true; lastPunch = s.time; Punches++; }
                return o;
            }
            if (stay) return o;
            // never walk into a marked spot: stop at its edge
            float goal = Nearest(want, blocked, lo, hi, s.heroX);
            if (float.IsNaN(goal)) goal = s.heroX;
            foreach (var b in blocked) if (s.heroX <= b.x && goal >= b.y) goal = b.x; else if (s.heroX >= b.y && goal <= b.x) goal = b.y;
            float brake = c.runSpeed * c.runSpeed / 120f;
            if (Mathf.Abs(goal - s.heroX) > brake) { o.move = Mathf.Sign(goal - s.heroX); o.why = "approach"; }
            else if (counts && s.facing != toward) o.move = toward * 0.3f;
            return o;
        }

        /// <summary>The x nearest to <paramref name="x"/> inside [<paramref name="lo"/>, <paramref name="hi"/>] and outside
        /// every blocked span (x = from, y = to); ties go to the side of <paramref name="prefer"/>. NaN if there is none.</summary>
        public static float Nearest(float x, List<Vector2> blocked, float lo, float hi, float prefer)
        {
            bool Free(float v) { if (v < lo - 0.001f || v > hi + 0.001f) return false; foreach (var b in blocked) if (v > b.x + 0.001f && v < b.y - 0.001f) return false; return true; }
            float cx = Mathf.Clamp(x, lo, hi);
            if (Free(cx)) return cx;
            float best = float.NaN, bestD = float.MaxValue;
            void Try(float v)
            {
                if (!Free(v)) return;
                float dist = Mathf.Abs(v - x) - ((v - x) * (prefer - x) > 0f ? 0.3f : 0f);
                if (dist < bestD) { bestD = dist; best = v; }
            }
            Try(lo); Try(hi);
            foreach (var b in blocked) { Try(b.x); Try(b.y); }
            return best;
        }
    }
}
