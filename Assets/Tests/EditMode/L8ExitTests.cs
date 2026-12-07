using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// L8's ways out of the water (roadmap 0af, second pass): the golem's real body (GiantController.BodySize, 1.3 x 2.3 m)
    /// is driven by the real motor and swimmer against the room's grid, frame by frame, the way GiantController steps it
    /// (motor, then swimmer while the body's centre is in water, then an x move and a y move swept against solid cells).
    /// A scripted player swims to each exit, jumps out and climbs to the platform above. The first version of the exits
    /// passed a geometric reachability check yet the golem's head hit the first islet climbing out: these walk the body.
    /// </summary>
    public class L8ExitTests
    {
        const float Dt = 1f / 60f, BodyW = 1.3f, BodyH = 2.3f, Skin = 0.02f;

        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);

        /// <summary>The room grid in room metres, y up: cell (x, y) spans [x, x+1] x [y, y+1].</summary>
        sealed class Arena
        {
            readonly string[] g;
            public readonly int W, H;
            public Arena(string[] grid) { g = grid; H = grid.Length; W = grid[0].Length; }
            char At(int x, int y) => x < 0 || x >= W || y < 0 || y >= H ? '#' : g[H - 1 - y][x];
            public bool Solid(int x, int y) => "#F".IndexOf(At(x, y)) >= 0;
            public bool Water(Vector2 p) => WaterCells.IsWater(At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)));
            /// <summary>True if any solid cell overlaps the open box.</summary>
            public bool Hits(float x0, float x1, float y0, float y1)
            {
                for (int x = Mathf.FloorToInt(x0); x < x1; x++)
                    for (int y = Mathf.FloorToInt(y0); y < y1; y++)
                        if (x + 1 > x0 && y + 1 > y0 && Solid(x, y)) return true;
                return false;
            }
            /// <summary>Top (room metres) of the grid row <paramref name="row"/> as written in the zone file.</summary>
            public float TopOfRow(int row) => H - row;
        }

        /// <summary>The golem: feet at <see cref="Feet"/> (bottom middle), stepped like GiantController.Update.</summary>
        sealed class Body
        {
            readonly Arena a; readonly GiantMotorConfig c; readonly Swimmer swim;
            public readonly GiantMotor Motor;
            public Vector2 Feet;
            public bool InWater, AtSurface, HeadBumped;
            public Body(Arena arena, GiantMotorConfig config, AguaConfig agua, Vector2 feet)
            { a = arena; c = config; Motor = new GiantMotor(config); swim = new Swimmer(agua); Feet = feet; }

            float X0 => Feet.x - BodyW * 0.5f + Skin; float X1 => Feet.x + BodyW * 0.5f - Skin;
            float Y0 => Feet.y + Skin; float Y1 => Feet.y + BodyH - Skin;
            public Vector2 Centre => Feet + new Vector2(0f, BodyH * 0.5f);
            public bool FeetInWater => a.Water(Feet + new Vector2(0f, 0.05f));
            public bool Grounded() => Motor.Velocity.y <= 0.01f && a.Hits(X0, X1, Y0 - (2f * Skin + 0.03f), Y1 - 0.5f);

            public void Step(GiantInput inp)
            {
                InWater = a.Water(Centre);
                Motor.InDeepWater = InWater;
                float vyBefore = Motor.Velocity.y;
                var ev = Motor.Step(inp, Grounded(), Dt);
                AtSurface = !a.Water(Feet + new Vector2(0f, BodyH - 0.2f));
                if (InWater)
                    Motor.Velocity = swim.Step(Motor.Velocity, inp.move, inp.jumpHeld, inp.jumpPressed, AtSurface,
                        ev.HasFlag(GiantEvents.Jumped), c.maxSpeed, c.Gravity, c.JumpSpeed, Dt, vyBefore, false);
                else if (swim.JumpFromSurface(inp.jumpPressed, FeetInWater, Motor.Velocity.y, Dt))
                    Motor.Velocity = new Vector2(Motor.Velocity.x, c.JumpSpeed);
                else swim.Reset();
                Move(Motor.Velocity * Dt);
            }

            // GiantController.MoveBody: x then y, each stopped at the first solid cell (swept in 1 cm steps).
            void Move(Vector2 d)
            {
                bool bx = false, by = false;
                bx = Sweep(ref Feet.x, d.x, true);
                by = Sweep(ref Feet.y, d.y, false);
                if (by && d.y > 0f) HeadBumped = true;
                if (bx || by) Motor.Block(bx, by && d.y >= 0f);
            }

            bool Sweep(ref float v, float d, bool horizontal)
            {
                int n = Mathf.CeilToInt(Mathf.Abs(d) / 0.01f);
                float step = n > 0 ? d / n : 0f;
                for (int i = 0; i < n; i++)
                {
                    v += step;
                    if (a.Hits(X0, X1, Y0, Y1)) { v -= step; return true; }
                }
                return false;
            }
        }

        /// <summary>A surface the route climbs to: x range and its top (room metres).</summary>
        readonly struct Leg
        {
            public readonly float X0, X1, Top;
            public Leg(float x0, float x1, float top) { X0 = x0; X1 = x1; Top = top; }
            public override string ToString() => $"[{X0}-{X1} @ {Top}]";
        }

        /// <summary>
        /// A player climbing out: swims toward the next surface holding jump (up to the surface and bobbing there), and
        /// once the body is within <paramref name="reach"/> m of that surface's near edge (pressed against it) lets go
        /// for <paramref name="release"/> frames and presses (a full jump, held 0.4 s), holding toward it. The release
        /// varies the moment of the press within the bob. Returns null when the last surface is reached standing, or
        /// the failure.
        /// </summary>
        static string Climb(Arena arena, GiantMotorConfig c, AguaConfig agua, Vector2 start, List<Leg> legs, float seconds,
            int release, float reach = 0.3f)
        {
            var b = new Body(arena, c, agua, start);
            int leg = 0, released = 0; float jumpT = -1f, t = 0f; bool heldLast = false;
            var clearanceFails = new List<string>();
            for (; t < seconds; t += Dt)
            {
                var L = legs[leg];
                bool grounded = b.Motor.Grounded && !b.InWater, swimming = b.FeetInWater;
                // standing on this surface or a later one (a good jump out may skip a step)
                for (int k = legs.Count - 1; k >= leg; k--)
                    if (grounded && Mathf.Abs(b.Feet.y - legs[k].Top) < 0.05f && b.Feet.x + BodyW * 0.5f > legs[k].X0 && b.Feet.x - BodyW * 0.5f < legs[k].X1)
                    {
                        leg = k + 1;
                        if (leg == legs.Count) return clearanceFails.Count > 0 ? string.Join("; ", clearanceFails) : null;
                        break;
                    }
                L = legs[leg];
                float cx = b.Feet.x, half = BodyW * 0.5f;
                int dir = cx < L.X0 ? 1 : cx > L.X1 ? -1 : 0;
                float gap = dir > 0 ? L.X0 - (cx + half) : dir < 0 ? (cx - half) - L.X1 : 0f;
                var inp = new GiantInput { move = dir };
                if (jumpT >= 0f)
                {
                    inp.jumpHeld = t - jumpT < 0.4f;
                    if (t - jumpT > 0.4f && (grounded || swimming)) { jumpT = -1f; released = 0; }
                }
                else if ((grounded || swimming) && L.Top > b.Feet.y + 0.05f && gap <= reach)
                {
                    if (released >= release)
                    {
                        jumpT = t; inp.jumpHeld = true;
                        // full jump clearance over the body where it jumps from: golem height + jump height of air
                        float x0 = b.Feet.x - BodyW * 0.5f, x1 = b.Feet.x + BodyW * 0.5f, y = b.Feet.y + BodyH;
                        if (grounded && arena.Hits(x0, x1, y, y + c.jumpHeight) && clearanceFails.Count == 0)
                            clearanceFails.Add($"jumping from ({b.Feet.x:0.00}, {b.Feet.y:0.00}) there is rock less than {BodyH + c.jumpHeight} m over the body");
                    }
                    else released++;
                }
                else { inp.jumpHeld = swimming; released = 0; } // swim up to the surface and stay there
                inp.jumpPressed = inp.jumpHeld && !heldLast;
                heldLast = inp.jumpHeld;
                b.Step(inp);
                if (b.HeadBumped)
                    return $"head hit the rock at ({b.Feet.x:0.00}, {b.Feet.y + BodyH:0.00}) on the way to {legs[leg]} (t={t:0.00} s)";
            }
            return $"did not reach {legs[leg]} within {seconds} s (feet at {b.Feet})";
        }

        static (Arena a, GiantMotorConfig c, AguaConfig agua) Load()
        {
            var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(DataPath("Zones/lagos.json")));
            var c = new GiantMotorConfig(); JsonUtility.FromJsonOverwrite(File.ReadAllText(DataPath("giant-motor.json")), c);
            return (new Arena(Array.Find(z.rooms, r => r.id == "L8").grid), c, AguaConfig.FromJson(File.ReadAllText(DataPath("agua.json"))));
        }

        /// <summary>
        /// The exits as surfaces read from the grid. Each side: the bank (the door's floor), the first islet (3 m over the
        /// water) and every short rock run (1-2 cells) at or 1 m over the water's surface: the steps. A route climbs from
        /// the water to the lowest step on that side of the first islet, then to each higher surface next to it.
        /// </summary>
        static List<(string name, Vector2 start, List<Leg> legs)> Routes(Arena a)
        {
            int surfRow = -1;
            for (int y = a.H - 1; y >= 0 && surfRow < 0; y--) if (a.Water(new Vector2(a.W * 0.5f, y + 0.5f))) surfRow = y;
            float surface = surfRow + 1;
            // runs of solid cells with air over them, at heights from the surface to 4 m over it
            var runs = new List<Leg>();
            for (int y = surfRow; y <= surfRow + 4; y++)
                for (int x = 1; x < a.W - 1; x++)
                {
                    if (!a.Solid(x, y) || a.Solid(x, y + 1) || a.Water(new Vector2(x + 0.5f, y + 1.5f))) continue;
                    int e = x; while (e + 1 < a.W - 1 && a.Solid(e + 1, y) && !a.Solid(e + 1, y + 1)) e++;
                    runs.Add(new Leg(x, e + 1, y + 1)); x = e;
                }
            // banks: the long runs 1 m over the water (the doors' floors); the lake-side one on the right (the gate splits it)
            var longLow = runs.FindAll(r => r.X1 - r.X0 >= 3 && Mathf.Approximately(r.Top, surface + 1f));
            longLow.Sort((p, q) => p.X0.CompareTo(q.X0));
            var banks = new List<Leg> { longLow.Find(r => r.X0 < a.W * 0.5f), longLow.FindLast(r => r.X0 > a.W * 0.5f) };
            var islets = runs.FindAll(r => r.X1 - r.X0 >= 3 && r.Top - surface >= 2.5f);
            var steps = runs.FindAll(r => r.X1 - r.X0 <= 2 && r.Top - surface <= 1.01f && r.X0 > 1 && r.X1 < a.W - 1);
            Assert.That(banks.TrueForAll(b => b.X1 > b.X0), "two banks");
            Assert.That(steps.Count, Is.GreaterThanOrEqualTo(2), "steps out of the water");
            var o = new List<(string, Vector2, List<Leg>)>();
            foreach (var bank in banks)
            {
                bool left = bank.X0 <= 1;
                islets.Sort((p, q) => p.X0.CompareTo(q.X0));
                var islet = left ? islets.Find(i => i.X0 > bank.X1) : islets.FindLast(i => i.X1 < bank.X0);
                // the steps on this side, nearest the bank first
                var side = steps.FindAll(s => left ? s.X0 < a.W * 0.5f : s.X0 > a.W * 0.5f);
                side.Sort((p, q) => left ? p.X0.CompareTo(q.X0) : q.X0.CompareTo(p.X0));
                // group: steps touching the bank lead to the bank; the others lead to the first islet
                var bankSteps = side.FindAll(s => Mathf.Abs(left ? s.X0 - bank.X1 : bank.X0 - s.X1) <= 0.01f);
                var isletSteps = side.FindAll(s => !bankSteps.Contains(s));
                float inward = left ? 1f : -1f;
                if (bankSteps.Count > 0)
                {
                    var legs = new List<Leg>(bankSteps); legs.Sort((p, q) => p.Top.CompareTo(q.Top)); legs.Add(bank);
                    // fallen off the first islet: from under its middle, swimming to the bank
                    float sx = (islet.X0 + islet.X1) * 0.5f;
                    o.Add(((left ? "left" : "right") + " bank", new Vector2(sx, surface - 3f), legs));
                }
                if (isletSteps.Count > 0)
                {
                    var legs = new List<Leg>(isletSteps); legs.Sort((p, q) => p.Top.CompareTo(q.Top)); legs.Add(islet);
                    // from open water on the lake side of the lowest step
                    var low = legs[0];
                    float sx = Open(a, (left ? low.X1 : low.X0) + inward * 3f, inward, surface);
                    o.Add(((left ? "left" : "right") + " islet", new Vector2(sx, surface - 3f), legs));
                }
            }
            return o;
        }

        /// <summary>The first x from <paramref name="x"/> toward <paramref name="dir"/> with open water and sky over the
        /// body: no rock from 3 m under the surface to 4 m over it.</summary>
        static float Open(Arena a, float x, float dir, float surface)
        {
            for (int k = 0; k < 40; k++, x += dir * 0.5f)
                if (!a.Hits(x - BodyW * 0.5f, x + BodyW * 0.5f, surface - 3f, surface + 4f)) return x;
            Assert.Fail($"no open water near x={x}");
            return x;
        }

        [Test]
        public void L8_AJumpOutOfTheWater_RisesAboutAMetreOverTheSurface()
        {
            // what the exits are built on: bobbing at the surface (jump held), a full press out of the water
            var (a, c, agua) = Load();
            float surface = 10f, x = Open(a, 28f, 1f, surface);
            var b = new Body(a, c, agua, new Vector2(x, surface - 3f));
            float top = float.MinValue; bool held = false;
            for (float t = 0f; t < 3f; t += Dt)
            {
                var inp = new GiantInput();
                if (t < 1.5f) inp.jumpHeld = true; else if (t < 1.5f + Dt * 1.5f) inp.jumpHeld = false; else inp.jumpHeld = t < 1.95f;
                inp.jumpPressed = inp.jumpHeld && !held; held = inp.jumpHeld;
                b.Step(inp);
                if (t > 1.5f) top = Mathf.Max(top, b.Feet.y);
            }
            TestContext.WriteLine($"jump out of the water: feet top {top - surface:0.00} m over the surface");
            Assert.That(top - surface, Is.InRange(0.8f, 1.5f));
        }

        [Test]
        public void L8_EveryExit_TheGolemsBodyClimbsOutOfTheWater_WithoutHittingRock()
        {
            var (a, c, agua) = Load();
            var routes = Routes(a);
            Assert.That(routes.Count, Is.GreaterThanOrEqualTo(4), "a way out at each bank and beside each first islet");
            var fails = new List<string>();
            foreach (var (name, start, legs) in routes)
                for (int release = 1; release <= 24; release++) // every moment of the bob (and a slow press on a step)
                {
                    string f = Climb(a, c, agua, start, legs, 8f, release);
                    if (f == null) continue;
                    fails.Add($"{name} (from x={start.x}, via {string.Join(" ", legs)}, pressing {release} frames after letting go): {f}");
                    break;
                }
            Assert.That(fails, Is.Empty, string.Join("\n", fails));
        }


        [Test]
        public void L8_BesideAStep_APressWithTheHeadOutOfTheWater_AlwaysJumpsOut()
        {
            // In the build the golem rose beside the bank's step, let go and pressed, and stayed in the water: rising, the
            // body's centre overshoots the surface for a few frames and a press then was lost (half the presses while
            // bobbing). Every moment of the rise and the bob: a press with the head out jumps out.
            var (a, c, agua) = Load();
            var bankStep = Routes(a).Find(r => r.name == "left bank").legs[0];
            float surface = bankStep.Top;
            var lost = new List<string>();
            for (int k = 0; k < 150; k++)
            {
                var b = new Body(a, c, agua, new Vector2(bankStep.X1 + BodyW * 0.5f + 0.05f, surface - 3f));
                bool held = false, headOut = false; float top = float.MinValue;
                for (int f = 0; f < k + 6 + 60; f++)
                {
                    var inp = new GiantInput { move = -1f, jumpHeld = f < k || f >= k + 6 && f < k + 6 + 24 };
                    inp.jumpPressed = inp.jumpHeld && !held; held = inp.jumpHeld;
                    if (f == k + 6) headOut = !a.Water(b.Feet + new Vector2(0f, BodyH - 0.2f));
                    b.Step(inp);
                    if (f >= k + 6) top = Mathf.Max(top, b.Feet.y);
                }
                bool outOfWater = b.Motor.Grounded && b.Feet.y >= surface - 0.05f; // on the step (or the bank)
                if (headOut && !outOfWater) lost.Add($"rising {k} frames, then a press: still in the water (feet top {top - surface:0.00} m over it)");
            }
            Assert.That(lost, Is.Empty, string.Join("\n", lost));
        }
    }
}
