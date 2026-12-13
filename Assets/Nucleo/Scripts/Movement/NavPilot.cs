using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>
    /// The world-walk autopilot (<c>-nucleoPilot mundo</c>, tools/qa/recorrido-mundo.sh): follows a plan made by
    /// tools/qa/recorrido_mundo_plan.py, one leg per room (entry door -> exit door). Each leg carries a flow field over
    /// the room grid built from the room validator's body model (tools/design/salas_lib.py): for every body cell (left
    /// column, feet row; row 0 = top) the next cell towards the exit and how the validator gets there (walk, jump N rows,
    /// hop, climb or swim, stomp through, current). The pilot reads its cell, looks the next one up and drives the giant
    /// there; when the next cell is still solid in the game (a crust, a cracked wall, a glyph door...) it uses the power
    /// that opens it. It never plans by itself: a room it cannot cross is reported by the watchdog (ZoneGame).
    /// </summary>
    public sealed class NavPilot : IGiantInputSource
    {
        /// <summary>One room of the plan.</summary>
        [Serializable]
        public sealed class Leg
        {
            /// <summary>Room id, the door it is entered by, the door to leave by ("" for the last room), its side (L R T B).</summary>
            public string room, entry, exit, side, zone;
            /// <summary>Grid size.</summary>
            public int w, h;
            /// <summary>A boss room (the boss is set beaten by the plan's flags) / take the zone's capture here.</summary>
            public bool boss, shot;
            /// <summary>The room grid (rows, row 0 = top).</summary>
            public string[] grid;
            /// <summary>The flow field, six ints per cell: x, y, next x, next y, tag, distance.</summary>
            public int[] cells;
            /// <summary>A goal leg (side "G", tools/qa/expedicion_plan.py): the item's grid char ('K' altar, 'N' node...),
            /// the keys it should give, and whether they come from the story (a talk) rather than the item itself.</summary>
            public string goal = "";
            /// <inheritdoc cref="goal"/>
            public string[] grant;
            /// <inheritdoc cref="goal"/>
            public bool story;
            /// <summary>A goal leg: the item's cell (x, row 0 = top) the body lines up on.</summary>
            public int gx, gy;
        }

        /// <summary>A tramo: the legs in order.</summary>
        [Serializable]
        public sealed class Plan
        {
            /// <summary>Tramo name (zone-n) and its zone.</summary>
            public string name, zone;
            /// <summary>Rooms the tramo is meant to enter / the planner could not reach.</summary>
            public string[] group, missing;
            /// <summary>Legs in order.</summary>
            public Leg[] legs;
        }

        /// <summary>Move tags (tools/qa/recorrido_mundo_plan.py TAGS; 10 + N = jump N rows up then across).</summary>
        public const int Walk = 0, Hop = 1, Climb = 2, StompThrough = 3, Current = 4, Dash = 5, JumpBase = 10;

        readonly Plan plan;
        readonly Func<string> room;
        readonly Func<Vector3> feet;
        readonly Func<bool> grounded, climbing, swimming;
        readonly Func<int, int, bool> solidCell;
        Dictionary<int, (int nx, int ny, int tag, int dist)> field;

        /// <summary>Optional: side (−1 / +1) of an enemy within a punch, 0 if none (as <see cref="RoutePilot.Threat"/>).</summary>
        public Func<int> Threat;
        /// <summary>Optional: the giant's facing.</summary>
        public Func<int> Facing;
        /// <summary>Optional: true while a dialogue is open (the pilot reads it to the end).</summary>
        public Func<bool> Talking;
        /// <summary>Optional: the side (−1 / +1) of a wall the airborne body touches, 0 if none (GiantMotor.WallDir,
        /// only set with TREPAR). Lets the pilot climb walls with chained wall jumps.</summary>
        public Func<int> WallDir;
        /// <summary>Optional: whether the giant has TREPAR now. The wall climb only runs with it: without it the pilot
        /// would press into a wall and hop in place (B12, atascos-dia). Null = WallDir alone decides.</summary>
        public Func<bool> CanWallClimb;
        /// <summary>Optional: the giant actually holds a vine (GiantAction.Climbing), not just touches one in the air.
        /// Touching is not holding: a jump press there does nothing and up is what grabs (G12, atascos-dia). Null = the
        /// <c>climbing</c> test of the constructor.</summary>
        public Func<bool> Gripping;
        /// <summary>Optional: the body's vertical speed (m/s), for the status line.</summary>
        public Func<float> VelocityY;
        /// <summary>Optional: a jump press now would be a wall jump (GiantMotor.WallJumpReady). Since roadmap 0ah the
        /// first grip only starts pushing in after 0.1 s of falling, and a chain re-grips at once: with this the pilot
        /// presses exactly when the grip is on instead of on a timer (a press while still rising was wasted, and the next
        /// one came too late: the pilot hopped at the foot of R8's and R2's shafts, roadmap 0y). Null = the timer.</summary>
        public Func<bool> WallReady;

        // The wall climb is on: the game reports walls and the giant has TREPAR.
        bool Walls => WallDir != null && (CanWallClimb == null || CanWallClimb());
        // Holding a vine (a jump press pushes off it), not only touching one.
        bool Holding => Gripping != null ? Gripping() : climbing();

        /// <summary>Index of the leg being walked (−1 before the first room).</summary>
        public int LegIndex { get; private set; } = -1;
        /// <summary>The leg being walked, or null.</summary>
        public Leg CurrentLeg => LegIndex >= 0 && LegIndex < plan.legs.Length ? plan.legs[LegIndex] : null;
        /// <summary>A room the giant entered that the plan does not expect next (null when on plan).</summary>
        public string Deviation { get; private set; }
        /// <summary>The body cell, its next cell and tag, for logs.</summary>
        public string Status { get; private set; } = "-";
        /// <summary>The grid char of the last obstacle the pilot tried to open ('\0' if none) and how many tries.</summary>
        public char Obstacle { get; private set; }
        /// <summary>Tries on the current obstacle.</summary>
        public int ObstacleTries { get; private set; }
        /// <summary>The field distance of the body's cell to the exit (−1 when off the field).</summary>
        public int Dist { get; private set; } = -1;
        /// <summary>True when the body is on a cell the field does not know (the validator would not be there).</summary>
        public bool OffField { get; private set; }

        string lastRoom;
        float arriveTime = -9f;
        bool airDashed;
        // a jump under way: the cell it started from, the rows to rise and the landing cell
        bool jumping, jumpMushroom, jumpVine, jumpWall, jumpDash, dashed; float jumpStart; int jumpUp, jumpTx; float jumpBaseY; bool jumpHop;
        // an action on an obstacle under way
        float actStart = -1f; char actChar; bool approaching; int actDir; int actX, actY;
        // stomp through under way
        float stompStart = -1f;
        // stuck: same cell for a while -> a jump towards the next cell
        int lastCellKey = int.MinValue; float cellSince;
        float lastPunch = -9f, lastTalk = -9f;
        // wall climbing (TREPAR): time of the last jump press and the side of the wall it pushed off
        float wallPress = -9f; int wallLeft;
        // on a wall climb: it goes on, airborne, until the body lands, grabs a vine or swims (the field's cells under a
        // shaft's foot are not wall cells, and dropping back to them mid-climb would cut the jump)
        bool wallMode; int wallBest;
        // roadmap 0y: the column the field jumps to from an airborne wall cell (-1 none). In the game that jump is a wall
        // jump: the climb goes on and steers there after the push-off, instead of a field jump pressed in mid-air (which
        // did nothing, cut the wall jump's rise and dropped the golem back to R8's shaft foot)
        int wallAim = -1, wallAimRow;
        bool prevJump, prevPunch, prevInteract, prevThrow, prevRam;
        // when the giant last caught a vine (−1 while not holding one)
        float holdSince = -1f;

        /// <summary>Creates the pilot over a plan. <paramref name="feet"/> is the feet in room space (x right, y up);
        /// <paramref name="solidCell"/>(x, row) tells whether that grid cell is solid in the game right now.</summary>
        public NavPilot(Plan plan, Func<string> room, Func<Vector3> feet, Func<bool> grounded, Func<bool> climbing,
            Func<bool> swimming, Func<int, int, bool> solidCell)
        {
            this.plan = plan; this.room = room; this.feet = feet; this.grounded = grounded; this.climbing = climbing;
            this.swimming = swimming; this.solidCell = solidCell;
        }

        /// <summary>Moves on to leg <paramref name="i"/> (the watchdog skipping a room it could not cross).</summary>
        public void JumpToLeg(int i)
        {
            LegIndex = i; Deviation = null; lastRoom = CurrentLeg?.room; BuildField();
            jumping = false; actStart = -1f; stompStart = -1f; Obstacle = '\0'; ObstacleTries = 0; lastCellKey = int.MinValue;
            wallMode = false;
        }

        void BuildField()
        {
            field = new Dictionary<int, (int, int, int, int)>();
            var l = CurrentLeg;
            if (l?.cells == null) return;
            for (int i = 0; i + 5 < l.cells.Length; i += 6)
                field[Key(l.cells[i], l.cells[i + 1])] = (l.cells[i + 2], l.cells[i + 3], l.cells[i + 4], l.cells[i + 5]);
        }

        static int Key(int x, int y) => x * 1000 + y;

        char At(int x, int row)
        {
            var l = CurrentLeg;
            if (l == null || row < 0 || row >= l.h || x < 0 || x >= l.w) return '#';
            return l.grid[row][x];
        }

        bool EntryInRoof()
        {
            var l = CurrentLeg;
            return l != null && !string.IsNullOrEmpty(l.entry) && l.entry.Length == 1 && l.grid[0].IndexOf(l.entry[0]) >= 0;
        }

        /// <inheritdoc/>
        public GiantInput Read(float time)
        {
            string r = room();
            if (r != lastRoom)
            {
                bool start = lastRoom == null;   // the plan's first room: no door was crossed
                lastRoom = r;
                int found = -1;
                if (LegIndex + 1 < plan.legs.Length && plan.legs[LegIndex + 1].room == r) found = LegIndex + 1;
                if (found >= 0) { JumpToLeg(found); if (!start) arriveTime = time; }
                else if (CurrentLeg != null && CurrentLeg.room == r) Deviation = null; // back into the room being walked
                else Deviation = r;
            }
            if (grounded() || climbing()) { arriveTime = -9f; airDashed = false; }   // landed (or caught a vine): the arrival rules below are over
            var input = Drive(time);
            // just in through a door in the roof: fall clear of it first (L5: in the water under its top door, rising to
            // the next cell swam straight back out into L3)
            if (time - arriveTime < 1f && EntryInRoof() && arriveTime > 0f)
            {
                input.jumpHeld = false; input.jumpPressed = false;
                if (swimming()) input.vertical = -1f;
            }
            // just in from below: the game sets the body down beside the hole with a little lift (ZoneModel.ArrivalPoint
            // 'B'); steering in the air took it back over the hole (R2, K8). Hold still (and grab a vine) until it lands
            else if (time - arriveTime < 1f && !grounded() && !climbing() && !swimming())
            {
                input.move = 0f; input.jumpPressed = false; input.vertical = 1f;
            }
            if (Talking != null && Talking())
            {
                input = new GiantInput { interactHeld = time - lastTalk >= 0.3f };
                if (input.interactHeld) lastTalk = time;
                input.interactPressed = input.interactHeld;
            }
            int side = Threat != null ? Threat() : 0;
            if (side != 0 && !jumping && actStart < 0f && !input.chargeHeld && !(climbing() || swimming()))
            {
                input.move = Facing != null && Facing() == side ? 0f : side * 0.3f;
                input.punchPressed = time - lastPunch >= 0.2f;
                if (input.punchPressed) lastPunch = time;
                input.jumpHeld = false;
            }
            return Edges(input);
        }

        GiantInput Drive(float time)
        {
            var i = new GiantInput();
            var l = CurrentLeg;
            if (l == null || Deviation != null) { Status = "sin tramo"; return i; }
            var p = feet();
            int bx = Mathf.RoundToInt(p.x - 1f), by = l.h - 1 - Mathf.RoundToInt(p.y);
            bool onGround = grounded(), onVine = climbing(), inWater = swimming();
            bool settled = onGround || onVine || inWater;
            if (Holding) { if (holdSince < 0f) holdSince = time; } else holdSince = -1f;
            if (settled) { wallMode = false; wallAim = -1; }

            // the last room of the tramo: nothing more to do
            if (string.IsNullOrEmpty(l.exit)) { Status = $"fin ({bx},{by})"; return i; }

            // a goal under way goes on to its end, off the field too (G6: the relic rises inside the healed node,
            // cells the field never had)
            if (l.side == "G" && goalLeg == LegIndex) return Goal(i, l, p, time);
            // an action on an obstacle under way
            if (actStart >= 0f) return Act(time, i);
            // a stomp through dry roots
            if (stompStart >= 0f)
            {
                float el = time - stompStart;
                i.jumpHeld = el < 0.3f;
                if (el >= 0.35f) { i.vertical = -1f; i.punchPressed = el < 0.4f; }
                if (el > 1.6f) stompStart = -1f;
                return i;
            }
            // a jump under way: rise, then across, until settled again
            if (jumping)
            {
                float el = time - jumpStart;
                float risen = p.y - jumpBaseY;
                // TREPAR: a floor jump whose landing cell the field climbs as a wall (no vine) hands over to the wall
                // climb as soon as the wall is level with the body: pressed into it, a fresh press is the wall jump. A
                // shaft over open floor (R2's tower foot) starts above the jump's apex, so the jump alone never lands there
                if (jumpWall && !onGround && !onVine && !inWater && risen > 0.6f && SideWall(l, p, WallReachUp) != 0)
                {
                    jumping = false; wallLeft = 0; wallPress = -9f;
                    return WallClimb(time, i, l, p, false);
                }
                // launched by a live mushroom (L3: a jump ONTO one bounced in place for 30 s): the jump that was aimed
                // at the mushroom is over, the field's step from the mushroom (its bounce across) takes over
                if (!jumpMushroom && el > 0.3f && VelocityY != null && VelocityY() > 9f)
                {
                    for (int dx = -1; dx <= 2; dx++)
                        for (int dy = 0; dy <= 3; dy++)
                        {
                            int mx = bx + dx, my = by + dy;
                            if (At(mx, my) != 'm') continue;
                            for (int cx = mx - 1; cx <= mx; cx++)
                                if (field.TryGetValue(Key(cx, my), out var b) && b.dist > 0 && b.nx != jumpTx)
                                {
                                    jumpTx = b.nx; jumpUp = Mathf.Max(1, my - b.ny); jumpStart = time; jumpBaseY = p.y;
                                    jumpMushroom = true; el = 0f; jumpDash = b.tag == Dash; dashed = false;
                                    goto bounced;
                                }
                        }
                }
                bounced:
                bool high = risen >= jumpUp - 0.15f;
                // a full jump (a cut one would not reach the ledge the validator counts on); on a live mushroom no press:
                // standing on it launches the giant by itself
                i.jumpHeld = !jumpMushroom && el < (jumpHop ? 0.25f : 0.5f);
                float tx = jumpTx + 1f;
                // across as soon as it is off the floor: a wall on the way only stops it sideways, it keeps rising
                if (jumpHop || jumpVine || high || risen > 0.6f || el > 0.42f) i.move = Mathf.Abs(tx - p.x) > 0.12f ? Mathf.Sign(tx - p.x) : 0f;
                // a jump then one air dash (salas_lib "D", ESQUIVE): at the top of the arc, toward the landing, once
                if (jumpDash && !dashed && !onGround && (high || el > 0.35f) && Mathf.Abs(tx - p.x) > 1.2f)
                { i.move = Mathf.Sign(tx - p.x); i.ramPressed = true; dashed = true; }
                if (inWater && !jumpHop) i.vertical = !high ? 1f : 0f; // never "up" beside a vine: it would grab it again
                if (inWater && UpCurrentAbove(l, p)) i.jumpHeld = false; // M5: the current above lifts it, no rise
                // a jump onto a vine (the landing cell is one): touching it in the air is not holding it, up grabs it
                // (GiantMotor: TouchingVine + up). Without it the body falls past the vine (G12's shaft, to B1)
                if (!jumpVine && onVine && !Holding && !onGround && VineColumn(jumpTx)) i.vertical = 1f;
                // settled on a vine means held: touching one in the air is still mid-jump
                bool held = !onVine || onGround || Holding;
                if (el > 0.2f && settled && held && (Mathf.Abs(tx - p.x) < 0.3f || el > 0.6f) && !(jumpVine && onVine && !onGround && el < 1.2f)) jumping = false;
                if (el > 3f) jumping = false;
                Status = $"salto ({bx},{by})->({jumpTx}) {el:F1}s";
                return i;
            }

            if (wallMode && !string.IsNullOrEmpty(l.exit))
            {
                // the climb goes on while the field still climbs here, or the body slid back below its best cell; a cell
                // nearer the exit that walks or jumps (over the top of the wall) ends it
                var ws = Lookup(bx, by);
                if (ws == null || ws.Value.tag == Climb || ws.Value.dist >= wallBest)
                {
                    if (ws != null) wallBest = Mathf.Min(wallBest, ws.Value.dist);
                    return WallClimb(time, i, l, p, false);
                }
                // a jump from a cell the body only holds as a wall (airborne, no vine, no water): a wall jump towards it
                if (WallReady != null && !settled && (ws.Value.tag >= JumpBase || ws.Value.tag == Hop))
                {
                    wallBest = Mathf.Min(wallBest, ws.Value.dist);
                    wallAim = ws.Value.nx; wallAimRow = ws.Value.ny;
                    return WallClimb(time, i, l, p, false);
                }
                wallMode = false;
            }

            var step = Lookup(bx, by);
            OffField = step == null;
            Dist = step == null ? -1 : step.Value.dist;
            if (step == null)
            {
                // not a cell the validator would stand on (mid-fall, a ledge corner): keep falling / steering to the nearest
                Status = $"fuera ({bx},{by})";
                return i;
            }
            var (sx, sy, nx, ny, tag, dist) = step.Value;
            Status = $"({sx},{sy})->({nx},{ny}) t{tag} d{dist} {(onGround ? "g" : "")}{(onVine ? "v" : "")}{(inWater ? "w" : "")}{(WallDir != null && WallDir() != 0 ? "p" : "")} vy={(VelocityY != null ? VelocityY() : 0f):F1}";

            // stuck on one cell: a jump towards the next one
            int ck = Key(bx, by) * 7 + (onGround ? 1 : 0);
            if (ck != lastCellKey) { lastCellKey = ck; cellSince = time; }
            bool stuck = time - cellSince > 3f;

            if (dist == 0 && l.side == "G") return Goal(i, l, p, time);
            if (dist == 0) return Leave(i, l, p, onVine, inWater, time);

            // something solid in the game where the validator expects a way: open it
            if (Blocked(sx, sy, nx, ny, tag, out int ox, out int oy, out char oc))
            {
                // a wall to punch, ram or read seen from a vine or the air: go on along the way to the floor beside it
                // first (G7's glyph door, seen from the vine below its ledge: 7 tries pushing against the vine)
                bool wallLike = oc is 'k' or 'F' or 'L' or 'Q';
                if (oc != '\0' && "cDNafnkFLQMpw".IndexOf(oc) >= 0 && !(wallLike && !onGround && !stuck))
                {
                    if (oc != Obstacle) { Obstacle = oc; ObstacleTries = 0; }
                    ObstacleTries++;
                    actStart = time; approaching = true; actChar = oc; actX = ox; actY = oy; actDir = ox + 0.5f >= p.x ? 1 : -1;
                    return Act(time, i);
                }
            }

            // in deep water with AGUA the giant swims: jump held rises, let go sinks (Agua.cs Swimmer); hold it while
            // the feet are under the next cell's height
            if (inWater && tag != StompThrough)
            {
                // floating, the feet bob around a row: look past straight up/down steps to the next one that goes across
                (nx, ny) = Across(sx, nx, ny);
                float ty = l.h - 1 - ny, tx = nx + 1f;
                i.jumpHeld = Swim(time, p.y < ty + 0.05f);
                // with the head out of the water a fresh press is a jump out of it (Agua.cs Swimmer): floating across at
                // the surface keeps the jump held as it was, so the body bobs at the surface instead of hopping out
                if (HeadOut(l, p) && ty < p.y + 0.6f) i.jumpHeld = prevJump && p.y < ty + 0.3f;
                i.move = Mathf.Abs(tx - p.x) > 0.12f ? Mathf.Sign(tx - p.x) : 0f;
                // the way goes down (under a hanging wall): never rise, hold down
                if (sy < ny || p.y > ty + 0.3f) { i.jumpHeld = false; i.vertical = -1f; }
                // across under an up current (M5): rising puts the head in it and it carries the body up; stay low
                if (ny >= sy && UpCurrentAbove(l, p)) i.jumpHeld = false;
                if (stuck) StartJump(time, p, sx, sy, nx, 2, false);
                return i;
            }
            // floating at the surface (the body's centre just out of the water, so not "in" it) while the way dives:
            // let go of everything and push down until the water takes the body again. When the way only steps down to
            // swim across at the surface (the validator's float row), keep swimming across with the jump held as it was:
            // releasing it here and pressing it again in the water would jump out (M2, ATASCO at (66,3))
            if (!inWater && !onGround && !onVine && tag == Climb && ny > sy && WaterBelow(l, sx, sy))
            {
                var (ax, ay) = Across(sx, nx, ny);
                if (ay > sy) { i.vertical = -1f; i.move = 0f; return i; }
                float tx = ax + 1f;
                i.jumpHeld = prevJump;
                i.move = Mathf.Abs(tx - p.x) > 0.12f ? Mathf.Sign(tx - p.x) : 0f;
                return i;
            }
            // TREPAR: a climb with no vine is a wall (salas_lib plays walls like vines): chained wall jumps
            if (Walls && tag == Climb && ny <= sy && !onVine && !inWater && !VineAt(l, p) && SideWall(l, p) != 0)
                return WallClimb(time, i, l, p, onGround);

            // a jump step while in the air and not jumping (arrived from below, G7: the climb out of G6 hands over beside
            // the shaft): a jump cannot start mid-air, so steer to its side and hold up to catch any vine on the way
            if (!settled && (tag == Hop || tag == Dash || tag >= JumpBase) && !WaterBelow(l, sx, sy))   // not floating at a surface
            {
                // across only once level with the landing (K3: a mushroom bounce up a 3-wide shaft, pushing into its
                // wall on the way up, bounced for 30 s)
                float ly = l.h - 1 - ny;
                i.vertical = 1f;
                i.move = p.y >= ly - 0.2f && Mathf.Abs(nx + 1f - p.x) > 0.15f ? Mathf.Sign(nx + 1f - p.x) : 0f;
                // the way is a dash from the top of the arc (L3: a mushroom's bounce, then the air dash to the ledge)
                if (tag == Dash && !airDashed && VelocityY != null && VelocityY() < 1.5f && Mathf.Abs(nx + 1f - p.x) > 1.2f)
                { i.move = Mathf.Sign(nx + 1f - p.x); i.ramPressed = true; airDashed = true; }
                Status = $"en el aire hacia ({nx},{ny})";
                return i;
            }
            switch (tag)
            {
                case Walk:
                case Current:
                {
                    float tx = nx + 1f;
                    i.move = Mathf.Abs(tx - p.x) > 0.1f ? Mathf.Sign(tx - p.x) : 0f;
                    if (tag == Current || inWater) i.vertical = ny < sy ? 1f : ny > sy ? -1f : 0f;
                    // on a vine the body keeps centred on it: a sideways step off it is a small jump
                    else if (onVine && !onGround && nx != sx)
                    {
                        // touching a vine in the air without holding it: up grabs it (a jump press would do nothing)
                        if (!Holding) { i.vertical = 1f; break; }
                        // just grabbed, off-centre: the game centres the body on the vine, wait for it before a hop
                        // (a hop the frame after the grab left the vine G12 had just caught). The game does not slide a
                        // held body sideways, so after that a step whose cells still touch the vine is the hop off
                        if (VineCell(nx, ny) && time - holdSince < 0.4f) { i.move = 0f; break; }
                        StartJump(time, p, sx, sy, nx, 1, true); break;
                    }
                    if (stuck) StartJump(time, p, sx, sy, nx, 2, false);
                    break;
                }
                case Climb:
                {
                    // a step across at the same height is the grab: holding up catches the vine and the game centres the
                    // body on it (salas_lib: an off-centre touch moves to the centred cell)
                    i.vertical = ny < sy ? 1f : ny > sy ? -1f : nx != sx ? 1f : 0f;
                    float tx = nx + 1f;
                    i.move = Mathf.Abs(tx - p.x) > 0.15f ? Mathf.Sign(tx - p.x) * (onVine ? 1f : 0.4f) : 0f;
                    if (stuck && !onVine && !inWater) StartJump(time, p, sx, sy, nx, 2, false);
                    break;
                }
                case Hop:
                    // a tapped hop carries ~3 m: a longer gap (the validator's hop reaches 5 cells) needs the full jump
                    StartJump(time, p, sx, sy, nx, 1, Mathf.Abs(nx - sx) < 3);
                    break;
                case StompThrough:
                    stompStart = time;
                    break;
                case Dash:
                    // a full jump (off the vine if holding one) and the dash at its top, toward the landing cell
                    StartJump(time, p, sx, sy, nx, 2, false);
                    jumpDash = true;
                    break;
                default:
                    if (tag >= JumpBase)
                    {
                        // from a vine: climb to the landing height first, then a hop across (a jump off a vine is weaker
                        // than the validator's 2 rows)
                        if (onVine && !onGround)
                        {
                            float ty = l.h - 1 - ny;
                            // ...while the vine goes on above the feet: at its top the game lets go of the body and a
                            // jump in the air does nothing (G3's cavity: its vines end two rows under the floor)
                            if (p.y < ty + 0.4f && !stuck && (VineCell(sx, sy - 1) || (VelocityY != null && VelocityY() > 0.1f))) { i.vertical = 1f; break; }
                            // a tapped hop carries ~3 m; farther (G3's cavity: 5 cells from its vines to the floor) the
                            // full jump
                            StartJump(time, p, sx, sy, nx, 1, Mathf.Abs(nx - sx) < 3);
                            break;
                        }
                        // standing in thorns: the validator takes off from their top as if they were a floor, the game
                        // does not hold the body there (B3's pit: 2.3 m jumps from the rock under them never cleared the
                        // 3 m wall). Walk to the nearest firm floor beside them first, the field goes on from there
                        if (onGround && !stuck && ThornsAt(sx, sy))
                        {
                            int fx = FirmBeside(sx, sy, out bool stepUp);
                            if (fx >= 0)
                            {
                                if (stepUp) StartJump(time, p, sx, sy, fx, 1, true); // a 1 m step: a hop onto it
                                else i.move = Mathf.Sign(fx + 1f - p.x);
                                Status = $"sale de pinchos ({sx},{sy})->({fx})"; break;
                            }
                        }
                        // line up under the take-off cell first (the validator rises in place, then crosses at the top)
                        float ox0 = sx + 1f;
                        if (onGround && Mathf.Abs(ox0 - p.x) > 0.35f && !stuck) { i.move = Mathf.Sign(ox0 - p.x); break; }
                        // a jump straight up whose next step is another jump across: one jump for both (the
                        // validator rises in steps; in game a rise in place lands back where it started, B3's thorn pit)
                        int up = tag - JumpBase;
                        if (nx == sx && field.TryGetValue(Key(nx, ny), out var then) && then.dist > 0 && then.tag >= JumpBase && then.nx != nx)
                        { up += then.tag - JumpBase; nx = then.nx; ny = then.ny; }
                        StartJump(time, p, sx, sy, nx, up, false);
                        jumpWall = Walls && WallClimbFrom(l, nx, ny);
                    }
                    break;
            }
            return i;
        }

        void StartJump(float time, Vector3 p, int sx, int sy, int nx, int up, bool hop)
        {
            jumping = true; jumpStart = time; jumpUp = Mathf.Max(1, up); jumpTx = nx; jumpBaseY = p.y; jumpHop = hop;
            // off a vine the move goes from the take-off: a jump straight up the vine just catches it again (F3)
            jumpVine = Holding && !grounded(); jumpWall = false; jumpDash = false; dashed = false;
            jumpMushroom = up >= 3 && (At(sx, sy) == 'm' || At(sx + 1, sy) == 'm');
            cellSince = time;
        }

        (int sx, int sy, int nx, int ny, int tag, int dist)? Lookup(int bx, int by)
        {
            if (field.TryGetValue(Key(bx, by), out var v)) return (bx, by, v.nx, v.ny, v.tag, v.dist);
            (int, int, int, int, int, int)? best = null; int bestScore = int.MaxValue;
            for (int dy = -1; dy <= 2; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    if (!field.TryGetValue(Key(bx + dx, by + dy), out var w)) continue;
                    int score = (Mathf.Abs(dx) + Mathf.Abs(dy)) * 1000 + w.dist;
                    if (score < bestScore) { bestScore = score; best = (bx + dx, by + dy, w.nx, w.ny, w.tag, w.dist); }
                }
            return best;
        }

        // The body at the next cell (and on the way along its row) overlaps something solid that the grid says opens.
        bool Blocked(int sx, int sy, int nx, int ny, int tag, out int ox, out int oy, out char oc)
        {
            // the row the body crosses at: a jump rises first and crosses at its top (salas_lib), at least a row over the
            // take-off; its take-off floor is no obstacle (B1: the dry-root step it hops ONTO read as a wall, 19 stomps)
            int cy = tag == Hop || tag == Dash || tag >= JumpBase ? Mathf.Min(sy - 1, ny) : sy;
            ox = oy = 0; oc = '\0';
            int x0 = Mathf.Min(sx, nx), x1 = Mathf.Max(sx, nx) + 1;
            int y0 = Mathf.Min(sy, ny) - 2, y1 = Mathf.Max(sy, ny);
            // the cells under the feet too, for a stomp or a hatch (M, p) the way goes through
            for (int y = y0; y <= y1 + 1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    char c = At(x, y);
                    if (c == '#' || c == '.' ) continue;
                    if ("cDNafnkFLQMptrw".IndexOf(c) < 0) continue;
                    bool inBody = y <= y1 && ((x >= nx && x <= nx + 1 && y >= ny - 2 && y <= ny) || (y >= cy - 2 && y <= cy && x > Mathf.Min(sx, nx) + 1 && x < Mathf.Max(sx, nx)));
                    // a hatch under the landing; dry root only when the plan stomps THROUGH it (tag s): a fall, a hop or a
                    // step down that lands on or passes beside dry root is plain movement (K8's decks; B1 in the
                    // expedition 2026-12-13: 19 stomps without PISOTON on a step down)
                    bool under = ny > sy && ((c == 'M' && y == y1 + 1) || (c == 'p' && tag == StompThrough && y == sy + 1 && x >= sx && x <= sx + 1));
                    // a floor glyph door (L, Q) between the feet and a cell below: the way goes down through it, it is
                    // read standing on it (K5's seal, atascos-dia: the body cells never overlap it, so it went unseen)
                    if ((c == 'L' || c == 'Q') && ny > sy && y > sy && y <= ny && x >= Mathf.Min(sx, nx) && x <= Mathf.Max(sx, nx) + 1)
                        under = true;
                    if (!inBody && !under && !(c is 'n' or 'N' or 'a' or 'f')) continue;
                    if (c is 'N' or 'a' or 'f') { if (!inBody) continue; }
                    if (!solidCell(x, y)) continue;
                    ox = x; oy = y; oc = c;
                    return true;
                }
            return false;
        }

        GiantInput Act(float time, GiantInput i)
        {
            if (approaching)
            {
                // a wall to punch, ram or read: walk up to it first (the field's next cell may be a jump away)
                var p = feet();
                float gap = Mathf.Abs(actX + 0.5f - p.x) - 0.5f - 0.65f;
                // a floor glyph door under the feet: over its middle (read from its edge it does not take, K5)
                var l = CurrentLeg;
                if (actChar is 'L' or 'Q' && l != null && actY > l.h - 1 - Mathf.RoundToInt(p.y))
                {
                    int x0 = actX, x1 = actX;
                    while (At(x0 - 1, actY) == actChar) x0--;
                    while (At(x1 + 1, actY) == actChar) x1++;
                    float mid = (x0 + x1 + 1) * 0.5f;
                    actDir = mid >= p.x ? 1 : -1;
                    gap = Mathf.Abs(mid - p.x) - 0.05f;
                }
                // a ram from ~1.5 m off: it still breaks the wall, and its ~7 m slide stops short of a door just past it
                // (G12's niche: rammed from the wall's face, the slide carried the body out by door 2 into K1)
                if ("kFLQ".IndexOf(actChar) >= 0 && gap > (actChar == 'F' ? 1.5f : 0.25f) && time - actStart < 2.5f)
                {
                    i.move = actDir; Status = $"hacia '{actChar}' ({actX},{actY})";
                    // still on a vine: pushing sideways only hugs it (G7's glyph door, 7 tries from the vine): hop off
                    // towards the wall first
                    if (climbing() && !grounded()) i.jumpPressed = (time - actStart) % 0.6f < 0.05f;
                    return i;
                }
                approaching = false; actStart = time;
            }
            float el = time - actStart;
            switch (actChar)
            {
                case 'k':
                    i.move = Facing != null && Facing() == actDir ? 0f : actDir * 0.3f;
                    i.punchPressed = el > 0.1f && el % 0.35f < 0.05f;
                    if (el > 1.3f) actStart = -1f;
                    break;
                case 'F':
                    i.move = actDir; i.ramPressed = el > 0.05f && el < 0.1f;
                    if (el > 1f) actStart = -1f;
                    break;
                case 'L': case 'Q':
                    i.vertical = 1f; i.move = el < 0.3f ? actDir * 0.3f : 0f;
                    i.interactPressed = el > 0.35f && el < 0.4f;
                    if (el > 1.6f) actStart = -1f;
                    break;
                case 'n':
                    i.vertical = 1f; i.throwPressed = el > 0.05f && el < 0.1f;
                    if (el > 1.2f) actStart = -1f;
                    break;
                case 'p':
                {
                    // over the middle of the dry-root span first: a stomp beside it lands on the rock (B6, 19 tries)
                    int x0 = actX, x1 = actX;
                    while (At(x0 - 1, actY) == 'p') x0--;
                    while (At(x1 + 1, actY) == 'p') x1++;
                    float mid = (x0 + x1 + 1) * 0.5f, fx = feet().x;
                    if (el < 0.35f) i.move = Mathf.Abs(mid - fx) > 0.15f ? Mathf.Sign(mid - fx) * 0.5f : 0f;
                    i.jumpHeld = el < 0.3f;
                    if (el >= 0.35f) { i.vertical = -1f; i.punchPressed = el < 0.4f; }
                    if (el > 1.6f) actStart = -1f;
                    break;
                }
                default: // c D N a f M w: the purifying charge (a slam on a hatch; with AGUA it clears murky water, LD3)
                    // the charge starts only on the ground (GiantMotor: Grounded): from a vine, climb down to the floor
                    // first (G1's deep roots in the roof over its vines: 4 charges held while hanging did nothing)
                    if (!grounded() && !swimming())
                    {
                        i.vertical = -1f; actStart = time;
                        if (approachDown < 0f) approachDown = time;
                        if (time - approachDown > 4f) { approachDown = -1f; actStart = -1f; }   // no floor under it
                        Status = $"baja para cargar '{actChar}' ({actX},{actY})";
                        return i;
                    }
                    approachDown = -1f;
                    float hold = actChar == 'D' ? 2.3f : actChar == 'N' ? 1.8f : 0.8f; // D: past chargeDeepTime 2 s (roadmap 0s); N: a
                    // fuller charge reaches farther (purifyRadiusMin 2.5 → Max 8 m; B6's node 5 m off: 7 short charges)
                    i.chargeHeld = el < hold;
                    if (el > hold + 1.2f) actStart = -1f;
                    break;
            }
            Status = $"abre '{actChar}' ({actX},{actY}) intento {ObstacleTries}";
            return i;
        }

        float goalSince = -1f; int goalLeg = -1; float approachDown = -1f;
        /// <summary>Set when a goal leg is done: the item was reached and used (the driver checks what it gave).</summary>
        public int GoalsDone { get; private set; }

        // A goal leg (side "G"): line up on the item, use it (a charge on a node or a knot, up + interact on a trace or a
        // pickup; an altar or a rest altar takes by touch), then go on to the next leg, in the same room.
        GiantInput Goal(GiantInput i, Leg l, Vector3 p, float time)
        {
            if (goalLeg != LegIndex) { goalLeg = LegIndex; goalSince = time; }
            float el = time - goalSince, tx = l.gx + 0.5f;
            bool charge = l.goal is "N" or "a" or "f";
            Status = $"objetivo '{l.goal}' ({l.gx},{l.gy}) {el:F1}s";
            if (el < 1.5f && Mathf.Abs(tx - p.x) > 0.3f && !charge) { i.move = Mathf.Sign(tx - p.x) * 0.6f; return i; }
            if (charge)
            {
                i.chargeHeld = el < 0.9f;
                // a big node frees a relic that rises where it stood (G6 LIANAS, B6 CORAZON): walk into it
                if (el > 1.2f && Mathf.Abs(tx - p.x) > 0.3f) i.move = Mathf.Sign(tx - p.x) * 0.6f;
            }
            else if (l.goal is "rastro" or "objeto" && el < 1.9f) { i.vertical = 1f; i.interactPressed = el % 0.5f < 0.05f; }
            if (el > (charge ? 3.2f : 2.2f) && LegIndex + 1 < plan.legs.Length)
            {
                GoalsDone++;
                JumpToLeg(LegIndex + 1);
            }
            return i;
        }

        GiantInput Leave(GiantInput i, Leg l, Vector3 p, bool onVine, bool inWater, float time)
        {
            Status = $"sale por {l.exit} ({l.side})";
            DoorSpan(l, out float x0, out float x1, out float yTop, out float yBot);
            float c = (x0 + x1) * 0.5f;
            if (inWater && l.side != "B")
            {
                // swimming: up to the door's height (a top door: all the way), across to it
                bool up = l.side == "T" || p.y < yBot + 0.1f;
                i.jumpHeld = Swim(time, up);
                i.move = l.side == "L" ? -1f : l.side == "R" ? 1f : Mathf.Abs(c - p.x) > 0.3f ? Mathf.Sign(c - p.x) : 0f;
                return i;
            }
            bool under = p.x - 0.65f >= x0 - 0.2f && p.x + 0.65f <= x1 + 0.2f;
            switch (l.side)
            {
                case "L":
                case "R":
                {
                    i.move = l.side == "L" ? -1f : 1f;
                    // a door higher than the feet: jump into it
                    bool low = p.y < yBot - 0.4f;
                    if ((low || time - cellSince > 1.5f) && (grounded() || onVine || inWater)) StartJump(time, p, 0, 0, l.side == "L" ? -3 : l.w + 1, 2, false);
                    break;
                }
                case "B":
                    i.vertical = -1f; i.move = Mathf.Abs(c - p.x) > 0.3f ? Mathf.Sign(c - p.x) : 0f;
                    break;
                case "T":
                    // a vine under the body: climb it to its top (past the top the giant hops up through the opening);
                    // a jump off a vine is weaker than one from the floor
                    if ((onVine || VineAt(l, p)) && time - cellSince < 2.5f) { i.vertical = 1f; i.move = under || onVine ? 0f : Mathf.Sign(c - p.x); break; }
                    if (Walls && under && !onVine && !VineAt(l, p) && !inWater && SideWall(l, p) != 0 && (!grounded() || p.y < yBot - 2.5f))
                        return WallClimb(time, i, l, p, grounded());
                    if (!under)
                    {
                        // not under the opening yet (the vine or the ledge is beside it): a jump across into it
                        i.move = Mathf.Sign(c - p.x);
                        if (onVine || grounded() || inWater) StartJump(time, p, 0, 0, Mathf.RoundToInt(c - 1f), 2, false);
                    }
                    else
                    {
                        i.vertical = 1f;
                        if (!onVine && !inWater && grounded() && time - cellSince > 0.4f) StartJump(time, p, 0, 0, Mathf.RoundToInt(c - 1f), 2, false);
                    }
                    break;
            }
            return i;
        }

        // TREPAR, mantis claw model (GiantMotor.StepWall): airborne and pressing into a wall, a fresh jump press throws
        // the body up and away. In a shaft the next wall is the other side (zigzag); beside a single wall the pilot
        // presses back into it once the push-away lock is over (it re-grips higher). From the floor: a jump first.
        GiantInput WallClimb(float time, GiantInput i, Leg l, Vector3 p, bool onGround)
        {
            if (!wallMode && !onGround) { wallBest = int.MaxValue; wallAim = -1; }
            wallMode = !onGround;
            int touch = WallDir();
            float since = time - wallPress;
            i.jumpHeld = since < 0.3f; // held to the apex: a released button cuts the wall jump
            if (onGround)
            {
                if (since > 0.45f) { wallPress = time; i.jumpHeld = true; wallLeft = 0; }
                i.move = SideWall(l, p);
                Status = $"trepa suelo ({p.x:F1},{p.y:F1})";
                return i;
            }
            if (touch != 0 && WallReady != null)
            {
                // roadmap 0ah/0y: push into the wall (the grip needs stick > 0.5) and press the moment the grip is on.
                // A first grip comes after falling 0.1 s; in a chain it is on as soon as the body meets the next wall.
                // Hold the jump through the rise until then (a release cuts it); let go for one frame to press afresh.
                i.move = touch;
                if (WallReady() && since > 0.12f)
                {
                    if (prevJump) i.jumpHeld = false;
                    else { wallPress = time; i.jumpHeld = true; wallLeft = touch; }
                }
                else i.jumpHeld = prevJump;
            }
            else if (touch != 0)
            {
                i.move = touch;
                // a fresh press: still holding the floor jump that brought it here, let go for a frame first
                if (since > 0.36f)
                {
                    if (prevJump && wallLeft == 0) i.jumpHeld = false;
                    else { wallPress = time; i.jumpHeld = true; wallLeft = touch; }
                }
            }
            else if (wallLeft != 0)
            {
                // pushed off a wall: the far wall if it is close (a shaft), else back into the same one
                // (a far wall only at head height is a lip overhead, not a shaft: R8's chimney mouth, roadmap 0y; the
                // climb stays on this wall until the far one is beside the body)
                bool shaft = false;
                for (int d = 0; d <= 4 && !shaft; d++) shaft = FaceAt(l, p, -wallLeft, d);
                i.move = shaft || since < (WallReady != null ? 0.1f : 0.16f) ? -wallLeft : wallLeft;
                // the field's jump target, once the push-off lock is over and no wall stands between (in a shaft the
                // zigzag goes on until the feet clear the wall on the target's side; then over its top)
                // and the feet are up at the target's row (below it, leaving the wall only drops the golem)
                float aimDx = wallAim + 1f - p.x;
                bool up = l.h - 1 - Mathf.FloorToInt(p.y + 0.1f) <= wallAimRow;
                if (wallAim >= 0 && up && since >= 0.16f && Mathf.Abs(aimDx) > 0.2f && !WallWithin(l, p, aimDx > 0f ? 1 : -1, 4))
                    i.move = Mathf.Sign(aimDx);
                if (WallReady != null) i.jumpHeld = prevJump;   // held through the whole rise, to the next wall
            }
            else
            {
                // handed over from a floor jump: keep it held (a released button cuts the rise) and lean into the wall
                i.move = SideWall(l, p, WallReachUp);
                i.jumpHeld = prevJump;
            }
            Status = $"trepa pared {touch} ({p.x:F1},{p.y:F1})";
            return i;
        }

        /// <summary>How far above the feet the pilot looks for a wall while a jump hands over to the wall climb (m):
        /// a little over the game's wall probe (GiantController.WallTouch: the body box less 0.25 m top and bottom,
        /// so up to 2.05 m), as the body is still rising.</summary>
        const float WallReachUp = 2.5f;

        // The side (−1 / +1) of the nearest solid grid wall within 3 m of the body at its rows (0 if none).
        static int SideWall(Leg l, Vector3 p, float top = 2f)
        {
            for (int d = 0; d <= 3; d++)
            {
                if (WallAt(l, p, -1, d, top)) return -1;
                if (WallAt(l, p, 1, d, top)) return 1;
            }
            return 0;
        }

        // The field climbs (cell x, row y) as a wall: its next step is up, a Climb, and no vine or water is there
        // (salas_lib plays a wall beside an airborne body like a vine with TREPAR; without it a Climb is a vine or a swim).
        bool WallClimbFrom(Leg l, int x, int y)
        {
            if (!field.TryGetValue(Key(x, y), out var w) || w.tag != Climb || w.ny >= y) return false;
            for (int row = y - 2; row <= y; row++)
                for (int c = x; c <= x + 1; c++)
                    if (At(c, row) == 'v' || WaterCells.IsWater(At(c, row))) return false; // a vine, or a swim up
            return true;
        }

        // A solid column d cells beyond the body's side at both its shin and its knee (0.3 and 1.1 m over the feet): a
        // face beside the lower body, not a lip overhead or a step underfoot.
        static bool FaceAt(Leg l, Vector3 p, int side, int d)
        {
            int x = side < 0 ? Mathf.FloorToInt(p.x - 0.65f - 0.05f) - d : Mathf.FloorToInt(p.x + 0.65f + 0.05f) + d;
            if (x < 0 || x >= l.w) return false;
            foreach (float up in new[] { 0.3f, 1.1f })
            {
                int row = l.h - 1 - Mathf.FloorToInt(p.y + up);
                if (row < 0 || row >= l.h || l.grid[row][x] != '#') return false;
            }
            return true;
        }

        static bool WallWithin(Leg l, Vector3 p, int side, int cells, float top = 2f)
        {
            for (int d = 0; d <= cells; d++) if (WallAt(l, p, side, d, top)) return true;
            return false;
        }

        // A solid column d cells beyond the body's side, at the rows of the game's wall probe (GiantController.WallTouch:
        // the body box less 0.25 m top and bottom), from the shin up to <paramref name="top"/> m above the feet. Only the
        // middle row (as before) missed a wall that starts at the body's head: R2's tower shaft over the street.
        static bool WallAt(Leg l, Vector3 p, int side, int d, float top = 2f)
        {
            int x = side < 0 ? Mathf.FloorToInt(p.x - 0.65f - 0.05f) - d : Mathf.FloorToInt(p.x + 0.65f + 0.05f) + d;
            if (x < 0 || x >= l.w) return false;
            foreach (float up in new[] { 0.3f, 1.1f, top })
            {
                int row = l.h - 1 - Mathf.FloorToInt(p.y + up);
                if (row >= 0 && row < l.h && l.grid[row][x] == '#') return true;
            }
            return false;
        }

        // Water under the body's cell (the dive goes on in water).
        // Floating, the feet bob around a row: past straight up/down steps of the field to the next one that goes across.
        (int nx, int ny) Across(int sx, int nx, int ny)
        {
            for (int k = 0; k < 4 && nx == sx && field.TryGetValue(Key(nx, ny), out var ahead) && ahead.dist > 0; k++)
            { int px = nx; nx = ahead.nx; ny = ahead.ny; if (ahead.nx == px && ahead.ny == ny) break; }
            return (nx, ny);
        }

        // The swimmer's surface test (GiantController: water at the feet + body height − 0.2): the head is out of the water.
        static bool HeadOut(Leg l, Vector3 p)
        {
            int row = l.h - 1 - Mathf.FloorToInt(p.y + 2.1f), x = Mathf.FloorToInt(p.x);
            return row < 0 || row >= l.h || x < 0 || x >= l.w || !WaterCells.IsWater(l.grid[row][x]);
        }

        static bool WaterBelow(Leg l, int sx, int sy)
        {
            for (int y = sy; y <= Mathf.Min(l.h - 1, sy + 2); y++)
                for (int x = sx; x <= Mathf.Min(l.w - 1, sx + 1); x++)
                    if (y >= 0 && x >= 0 && l.grid[y][x] == '~') return true;
            return false;
        }

        // Swimming up: jump held, let go for a frame every half second (a fresh press at the surface jumps out of it).
        static bool Swim(float time, bool up) => up && (time % 0.5f) > 0.04f;

        // A vine cell overlapping the body (room space feet p).
        // Thorns in the body's feet cells.
        bool ThornsAt(int x, int row) => At(x, row) == 'X' || At(x + 1, row) == 'X';

        // The nearest column (body's left cell) within 4 of x whose feet cells at the row are rock with air above (a step
        // up out of a thorn floor) or air over rock (the same level, no thorns); −1 if none.
        int FirmBeside(int x, int row, out bool stepUp)
        {
            stepUp = false;
            static bool Air(char c) => c != '#' && c != 'X';
            for (int d = 1; d <= 4; d++)
                foreach (int c in new[] { x - d, x + d })
                {
                    bool up = At(c, row) == '#' && At(c + 1, row) == '#' && Air(At(c, row - 1)) && Air(At(c + 1, row - 1)) && Air(At(c, row - 2)) && Air(At(c + 1, row - 2));
                    bool level = Air(At(c, row)) && Air(At(c + 1, row)) && At(c, row + 1) == '#' && At(c + 1, row + 1) == '#';
                    if (up || level) { stepUp = up; return c; }
                }
            return -1;
        }

        // An up current (^) just over the head (the next 1.5 m above the body): swimming up enters it.
        static bool UpCurrentAbove(Leg l, Vector3 p)
        {
            int x0 = Mathf.FloorToInt(p.x - 0.6f), x1 = Mathf.FloorToInt(p.x + 0.6f);
            for (float up = 2.4f; up <= 3.9f; up += 0.5f)
            {
                int row = l.h - 1 - Mathf.FloorToInt(p.y + up);
                if (row < 0 || row >= l.h) continue;
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(l.w - 1, x1); x++) if (l.grid[row][x] == '^') return true;
            }
            return false;
        }

        // The body's cells at (x, row) hold a vine.
        bool VineCell(int x, int row) => At(x, row) == 'v' || At(x + 1, row) == 'v';

        // The landing column of a jump (the body's two cells from x) holds a vine somewhere.
        bool VineColumn(int x)
        {
            var l = CurrentLeg;
            if (l == null) return false;
            for (int row = 0; row < l.h; row++)
                if (At(x, row) == 'v' || At(x + 1, row) == 'v') return true;
            return false;
        }

        static bool VineAt(Leg l, Vector3 p)
        {
            int x0 = Mathf.FloorToInt(p.x - 0.6f), x1 = Mathf.FloorToInt(p.x + 0.6f);
            int r1 = l.h - 1 - Mathf.FloorToInt(p.y), r0 = r1 - 2;
            for (int row = Mathf.Max(0, r0); row <= Mathf.Min(l.h - 1, r1); row++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(l.w - 1, x1); x++)
                    if (l.grid[row][x] == 'v') return true;
            return false;
        }

        // The exit door's cells: x from x0 to x1 (room space) and the top of the highest one (y up).
        static void DoorSpan(Leg l, out float x0, out float x1, out float yTop, out float yBot)
        {
            x0 = float.MaxValue; x1 = float.MinValue; yTop = float.MinValue; yBot = float.MaxValue;
            for (int row = 0; row < l.h; row++)
                for (int x = 0; x < l.w; x++)
                    if (l.grid[row][x] == l.exit[0]) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x + 1f); yTop = Mathf.Max(yTop, l.h - row); yBot = Mathf.Min(yBot, l.h - 1 - row); }
            if (x0 > x1) { x0 = x1 = l.w * 0.5f; yTop = yBot = 0f; }
        }

        GiantInput Edges(GiantInput i)
        {
            bool punch = i.punchPressed, interact = i.interactPressed, thr = i.throwPressed, ram = i.ramPressed;
            i.jumpPressed = i.jumpHeld && !prevJump;
            i.punchPressed = punch && !prevPunch;
            i.interactPressed = interact && !prevInteract;
            i.throwPressed = thr && !prevThrow;
            i.ramPressed = ram && !prevRam;
            prevJump = i.jumpHeld; prevPunch = punch; prevInteract = interact; prevThrow = thr; prevRam = ram;
            return i;
        }
    }
}
