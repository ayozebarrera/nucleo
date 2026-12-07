using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nucleo.Movement
{
    /// <summary>Where the giant's intent comes from (a device, or a script for unattended captures).</summary>
    public interface IGiantInputSource
    {
        /// <summary>Reads this frame's intent; <paramref name="time"/> is the prototype's clock.</summary>
        GiantInput Read(float time);
    }

    /// <summary>Keyboard and gamepad through the Input System (design/prototipos/movimiento.md, "Controles"). The actions
    /// are built from <see cref="ControlMap"/> (layout and the player's rebinding) and rebuilt when
    /// <see cref="ControlKeys.Version"/> changes. One action per verb with every key and button bound to it, so
    /// combinations (down + punch, jump + punch, a direction + punch) are just several actions down at once.</summary>
    public sealed class DeviceGiantInput : IGiantInputSource, System.IDisposable
    {
        InputAction move, jump, punch, charge, vertical, ram, interact, throwStone;
        int builtVersion = -1;

        /// <summary>True when the last button or stick the player touched was on a gamepad (prompts show pad glyphs).</summary>
        public static bool UsingGamepad { get; private set; }

        /// <summary>Creates and enables the actions.</summary>
        public DeviceGiantInput() { Build(); }

        static InputAction Button(string name, GameAction a)
        {
            var act = new InputAction(name, InputActionType.Button);
            foreach (var k in ControlMap.Keys(ControlKeys.Settings, a)) act.AddBinding("<Keyboard>/" + k);
            string p = ControlMap.Pad(ControlKeys.Settings, a);
            if (!string.IsNullOrEmpty(p)) act.AddBinding("<Gamepad>/" + p);
            return act;
        }

        static InputAction Axis(string name, GameAction negative, GameAction positive, string stick, string dpad)
        {
            var act = new InputAction(name, InputActionType.Value);
            var c = act.AddCompositeBinding("1DAxis");
            foreach (var k in ControlMap.Keys(ControlKeys.Settings, negative)) c.With("Negative", "<Keyboard>/" + k);
            foreach (var k in ControlMap.Keys(ControlKeys.Settings, positive)) c.With("Positive", "<Keyboard>/" + k);
            act.AddBinding(stick);
            act.AddBinding(dpad);
            return act;
        }

        void Build()
        {
            if (all != null) foreach (var a in all) a.Dispose();
            all = null;
            builtVersion = ControlKeys.Version;
            move = Axis("Move", GameAction.Left, GameAction.Right, "<Gamepad>/leftStick/x", "<Gamepad>/dpad/x");
            vertical = Axis("Vertical", GameAction.Down, GameAction.Up, "<Gamepad>/leftStick/y", "<Gamepad>/dpad/y");
            jump = Button("Jump", GameAction.Jump);
            punch = Button("Punch", GameAction.Punch);
            charge = Button("Charge", GameAction.Charge);
            ram = Button("Ram", GameAction.Ram);
            // Interact (talk, rest, read): E / Y; up also interacts when something is in reach (ZoneGame, as in HK).
            interact = Button("Interact", GameAction.Interact);
            throwStone = Button("Throw", GameAction.Throw);
            foreach (var a in All) a.Enable();
        }

        InputAction[] all;
        InputAction[] All => all ??= new[] { move, jump, punch, charge, vertical, ram, interact, throwStone };

        void TrackDevice()
        {
            foreach (var a in All)
            {
                var c = a.activeControl;
                if (c == null || !a.IsInProgress()) continue;
                UsingGamepad = c.device is Gamepad;
                return;
            }
        }

        /// <inheritdoc/>
        public GiantInput Read(float time)
        {
            if (builtVersion != ControlKeys.Version) Build();
            TrackDevice();
            return new GiantInput
            {
            move = move.ReadValue<float>(),
            jumpHeld = jump.IsPressed(),
            jumpPressed = jump.WasPressedThisFrame(),
            punchPressed = punch.WasPressedThisFrame(),
            chargeHeld = charge.IsPressed(),
            vertical = vertical.ReadValue<float>(),
            ramPressed = ram.WasPressedThisFrame(),
            interactPressed = interact.WasPressedThisFrame(),
                interactHeld = interact.IsPressed(),
                throwPressed = throwStone.WasPressedThisFrame(),
            };
        }

        /// <summary>Disables and frees the actions.</summary>
        public void Dispose() { foreach (var a in All) a.Dispose(); }
    }

    /// <summary>A timed script of inputs, for the unattended demo that produces evidence captures.</summary>
    public sealed class ScriptedGiantInput : IGiantInputSource
    {
        /// <summary>One segment: from <c>t0</c> to <c>t1</c> hold these.</summary>
        public readonly struct Segment
        {
            /// <summary>Start and end (s).</summary>
            public readonly float t0, t1;
            /// <summary>Horizontal intent.</summary>
            public readonly float move;
            /// <summary>Buttons held.</summary>
            public readonly bool jump, punch, charge;
            /// <summary>Creates a segment.</summary>
            public Segment(float t0, float t1, float move = 0f, bool jump = false, bool punch = false, bool charge = false)
            { this.t0 = t0; this.t1 = t1; this.move = move; this.jump = jump; this.punch = punch; this.charge = charge; }
        }

        readonly List<Segment> segments;
        bool prevJump, prevPunch;

        /// <summary>Creates a script from its segments.</summary>
        public ScriptedGiantInput(List<Segment> segments) { this.segments = segments; }

        /// <inheritdoc/>
        public GiantInput Read(float time)
        {
            var i = new GiantInput();
            foreach (var s in segments)
            {
                if (time < s.t0 || time >= s.t1) continue;
                if (Mathf.Abs(s.move) > 0f) i.move = s.move;
                i.jumpHeld |= s.jump; i.punchPressed |= s.punch; i.chargeHeld |= s.charge;
            }
            bool punchHeld = i.punchPressed;
            i.jumpPressed = i.jumpHeld && !prevJump;
            i.punchPressed = punchHeld && !prevPunch;
            prevJump = i.jumpHeld; prevPunch = punchHeld;
            return i;
        }
    }
}

namespace Nucleo.Movement
{
    /// <summary>
    /// A position-driven autopilot for the unattended demo: a list of steps executed in order (walk to x, jump when
    /// reaching x, punch, charge, wait). Unlike a timed script it survives tuning changes to speed and timings.
    /// </summary>
    public sealed class PilotGiantInput : IGiantInputSource
    {
        /// <summary>Kinds of step.</summary>
        public enum Kind { WalkTo, JumpAt, Punch, Charge, Wait, ClimbTo, Ram, WalkLeftTo, JumpLeft, ExitRight, Talk, GoTo, Follow, ClimbDown, Hop, Stomp, StompOver, WallClimb, Throw, WaitAbove, Face, ClimbUp, JumpTo, JumpPunch, PounceBoss, StrollTo, Swim, JumpRam, RamBoss }

        /// <summary>One step: <c>x</c> is a position for WalkTo/JumpAt, seconds for Charge/Wait.</summary>
        public readonly struct Step
        {
            /// <summary>What to do.</summary>
            public readonly Kind kind;
            /// <summary>Target x (m) or duration (s).</summary>
            public readonly float value;
            /// <summary>Creates a step.</summary>
            public Step(Kind kind, float value = 0f) { this.kind = kind; this.value = value; }
        }

        readonly System.Collections.Generic.List<Step> steps;
        readonly System.Func<UnityEngine.Vector3> position;
        readonly float brakeDistance;
        readonly System.Func<float> targetX;
        int index;
        float stepStart = -1f;
        bool prevJump, prevPunch, prevInteract, prevThrow;
        float followX, followStuck;

        /// <summary>The step being executed, for logs.</summary>
        public string Current => index < steps.Count ? $"{steps[index].kind} {steps[index].value:F1}" : "done";

        /// <summary>Creates the pilot. <paramref name="brakeDistance"/> is how far before a WalkTo target to let go.
        /// <paramref name="target"/> (optional) is the x a <see cref="Kind.Follow"/> step walks to (a moving boss).</summary>
        public PilotGiantInput(System.Collections.Generic.List<Step> steps, System.Func<UnityEngine.Vector3> position, float brakeDistance, System.Func<float> target = null)
        { this.steps = steps; this.position = position; this.brakeDistance = brakeDistance; targetX = target; }

        /// <inheritdoc/>
        public Nucleo.Gameplay.GiantInput Read(float time)
        {
            var i = new Nucleo.Gameplay.GiantInput();
            if (time < 0f || index >= steps.Count) return Edges(i);
            if (stepStart < 0f) stepStart = time;
            var s = steps[index];
            float x = position().x, el = time - stepStart;
            bool done = false;
            switch (s.kind)
            {
                case Kind.WalkTo:
                    if (x < s.value - brakeDistance) i.move = 1f; else done = true;
                    break;
                case Kind.JumpAt:
                    i.move = 1f;
                    if (x >= s.value && jumpTime < 0f) jumpTime = time;
                    if (jumpTime >= 0f) { i.jumpHeld = time - jumpTime < 0.4f; done = time - jumpTime > 0.9f; }
                    break;
                case Kind.Punch:
                    i.punchPressed = el < 0.05f; done = el > 0.3f;
                    break;
                case Kind.JumpTo:
                    // jump now and steer to land at x = value (onto a block or a ledge either side); done after the landing time
                    i.jumpHeld = el < 0.4f;
                    if (Mathf.Abs(s.value - x) > 0.25f) i.move = Mathf.Sign(s.value - x);
                    done = el > 0.9f;
                    break;
                case Kind.JumpPunch:
                    // jump toward sign(value) and punch |value| s after the takeoff, in the air (L8's knock-down captures)
                    i.jumpPressed = el < 0.05f; i.jumpHeld = el < 0.4f; i.move = Mathf.Sign(s.value);
                    i.punchPressed = el >= Mathf.Abs(s.value) && el < Mathf.Abs(s.value) + 0.05f;
                    done = el > Mathf.Max(0.9f, Mathf.Abs(s.value) + 0.3f);
                    break;
                case Kind.PounceBoss:
                {
                    // R9 (jefes-mecanicas.md): from a pillar top, wait (|value| s at most) until the boss is within
                    // PounceReach, then jump at him steering over his head; value > 0: Pisotón once over him, value < 0:
                    // just fall onto his head. Then keep over him (the bounces: a pogo) until done.
                    float tx = targetX != null ? targetX() : x, d = tx - x;
                    if (pounceAt < 0f)
                    {
                        if (Mathf.Abs(d) <= PounceReach || el > Mathf.Abs(s.value)) { if (pounceSeen < 0f) pounceSeen = time; }
                        else pounceSeen = -1f;
                        if (pounceSeen >= 0f && (time - pounceSeen >= PounceDelay || el > Mathf.Abs(s.value))) { pounceAt = time; pounceStomped = false; pounceSeen = -1f; }
                        break;
                    }
                    float pe = time - pounceAt;
                    i.jumpHeld = pe < 0.4f;
                    if (Mathf.Abs(d) > 0.15f) i.move = Mathf.Sign(d) * Mathf.Clamp01(Mathf.Abs(d) / 0.8f);
                    if (s.value > 0f && !pounceStomped && pe > 0.2f && Mathf.Abs(d) < 0.45f) { i.vertical = -1f; i.punchPressed = true; pounceStomped = true; }
                    done = pe > PounceTime;
                    if (done) pounceAt = -1f;
                    break;
                }
                case Kind.Stomp:
                    // Pisotón (pisoton.md 3.2): after value seconds, down + punch (the giant must be in the air by then)
                    i.jumpPressed = el < 0.05f; i.jumpHeld = el < 0.3f; // from the ground it jumps first (in the air this is a no-op)
                    if (el >= s.value) { i.vertical = -1f; i.punchPressed = el < s.value + 0.05f; }
                    done = el > s.value + 1.5f;
                    break;
                case Kind.StompOver:
                {
                    // Pisotón over a hazard at x = value (pisoton.md 3.4 rows 2-3, what bounces): run right, a short hop
                    // from StompLead before it, down + punch above it; when the bounce starts to fall, stomp again
                    // (a pogo: two bounces); after the second, steer back left to land where the run-up started.
                    float y = position().y;
                    if (stompN == 0)
                    {
                        i.move = 1f;
                        if (x >= s.value - StompLead && jumpTime < 0f) jumpTime = time;
                        if (jumpTime >= 0f) i.jumpHeld = time - jumpTime < 0.12f;
                        if (x >= s.value) { stompN = 1; stompAt = time; i.move = 0f; }
                    }
                    else if (stompN < 2 && time - stompAt > 0.3f && y < stompLastY - 0.001f) { stompN++; stompAt = time; }
                    if (stompN > 0 && time - stompAt < 0.05f) { i.vertical = -1f; i.punchPressed = true; }
                    else if (stompN >= 2 && time - stompAt > 0.12f) i.move = -1f;
                    done = stompN >= 2 && time - stompAt > 1.6f;
                    stompLastY = y;
                    if (done) stompN = 0;
                    break;
                }
                case Kind.Charge:
                    i.chargeHeld = el < s.value; done = el > s.value + 0.05f;
                    break;
                case Kind.Wait:
                    done = el >= s.value;
                    break;
                case Kind.ClimbTo:
                    // hold up (and keep walking right onto the vine) until the feet are above value or 6 s pass
                    i.vertical = 1f; i.move = el < 0.3f ? 0.4f : 0f;
                    done = position().y >= s.value || el > 6f;
                    break;
                case Kind.Ram:
                    i.ramPressed = el < 0.05f; i.move = s.value; done = el > 0.6f;
                    break;
                case Kind.JumpRam:
                    // air dash: jump (held), and |value| s after the takeoff press the embestida toward sign(value)
                    i.jumpHeld = el < 0.4f; i.move = Mathf.Sign(s.value);
                    i.ramPressed = el >= Mathf.Abs(s.value) && el < Mathf.Abs(s.value) + 0.05f;
                    done = el > Mathf.Abs(s.value) + 1.0f;
                    break;
                case Kind.RamBoss:
                {
                    // walk toward the boss (target) until within value m (or 4 s), then dash at and through him
                    float tx = targetX != null ? targetX() : x, d = tx - x;
                    if (ramAt < 0f)
                    {
                        if (Mathf.Abs(d) > s.value && el < 4f) i.move = Mathf.Sign(d);
                        else { ramAt = time; ramDir = d >= 0f ? 1f : -1f; }
                    }
                    if (ramAt >= 0f) { i.move = ramDir; i.ramPressed = time - ramAt < 0.05f; done = time - ramAt > 0.8f; }
                    if (done) ramAt = -1f;
                    break;
                }
                case Kind.Talk:
                    // interact (E) to start, then another interact press every 0.8 s to advance; value = how long
                    i.interactPressed = el < 0.1f || (el > 0.5f && (el % 0.8f) < 0.1f);
                    done = el > s.value;
                    break;
                case Kind.ExitRight:
                    // walk right until the room changes (x jumps back) — then stop for a moment
                    i.move = 1f;
                    if (lastX > -1e8f && x < lastX - 5f) done = true;
                    break;
                case Kind.JumpLeft:
                    i.move = -1f; i.jumpHeld = el < 0.4f; done = el > Mathf.Max(0.9f, s.value);
                    break;
                case Kind.Swim:
                    // hold jump for value seconds (swim up to the surface), done when it is let go
                    i.jumpHeld = true; done = el > s.value;
                    break;
                case Kind.Hop:
                    // jump in place, holding the button for value seconds (0 = a tap); done after landing time
                    i.jumpHeld = el < Mathf.Max(0.05f, s.value); done = el > Mathf.Max(1.4f, s.value + 1f);
                    break;
                case Kind.StrollTo:
                    // a slow walk (half stick) to x = value either side: the golem animation's walk cycle (golem-anim.sh)
                    if (Mathf.Abs(s.value - x) > brakeDistance) i.move = 0.4f * Mathf.Sign(s.value - x); else done = true;
                    break;
                case Kind.WalkLeftTo:
                    if (x > s.value + brakeDistance) i.move = -1f; else done = true;
                    break;
                case Kind.GoTo:
                    // either direction; value = target x
                    if (Mathf.Abs(s.value - x) > brakeDistance) i.move = Mathf.Sign(s.value - x); else done = true;
                    break;
                case Kind.Follow:
                {
                    // walk toward the moving target until within value m, then turn to face it (4 s cap)
                    float tx = targetX != null ? targetX() : x, d = tx - x;
                    if (Mathf.Abs(d) > s.value + brakeDistance && el < 4f)
                    {
                        i.move = Mathf.Sign(d);
                        // something low in the way (G11's cave-in blocks): no progress for 0.3 s, jump over it
                        if (Mathf.Abs(x - followX) > 0.15f || el < 0.05f) { followX = x; followStuck = time; }
                        i.jumpHeld = time - followStuck > 0.3f && (time - followStuck) % 0.9f >= 0.3f && (time - followStuck) % 0.9f < 0.6f;
                    }
                    else { i.move = Mathf.Sign(d) * 0.3f; done = true; }
                    break;
                }
                case Kind.WallClimb:
                    // TREPAR: hold into the wall on side sign(value) for |value| seconds: slide for the first second, then
                    // jump every 0.6 s off the wall (the mantis-claw climb of a single wall).
                    i.move = Mathf.Sign(s.value); i.jumpHeld = el > 1f && ((el - 1f) % 0.6f) < 0.35f; done = el > Mathf.Abs(s.value);
                    break;
                case Kind.WaitAbove:
                    // do nothing until the feet are above value (m): the top of a mushroom launch
                    done = position().y > s.value || el > 20f;
                    break;
                case Kind.Throw:
                    // LANZAR: aim (value 1 = up, 0 = ahead) and press throw once.
                    i.vertical = s.value; i.throwPressed = el > 0.05f && el < 0.1f; done = el > 0.4f;
                    break;
                case Kind.Face:
                    // turn to face sign(value) with a tap of the stick (on a vine: a few cm sideways)
                    i.move = Mathf.Sign(s.value) * 0.3f; done = el > 0.06f;
                    break;
                case Kind.ClimbUp:
                    // hold straight up (no sideways nudge, the facing stays) until the feet are above value or 6 s pass
                    i.vertical = 1f; done = position().y >= s.value || el > 6f;
                    break;
                case Kind.ClimbDown:
                    // hold down for value seconds (down a vine, out through a bottom door)
                    i.vertical = -1f; done = el > s.value;
                    break;
            }
            lastX = x;
            if (done) { index++; stepStart = -1f; jumpTime = -1f; lastX = -1e9f; }
            return Edges(i);
        }

        float jumpTime = -1f, lastX = -1e9f, pounceAt = -1f, ramAt = -1f, ramDir = 1f;
        bool pounceStomped;
        /// <summary>PounceBoss: the boss is close enough to jump at (m), and how long the step lasts after the jump (s).</summary>
        public float PounceReach = 6.4f, PounceTime = 1.0f, PounceDelay = 0.15f;
        float pounceSeen = -1f;
        /// <summary>StompOver: how far before the target x the pilot hops (m).</summary>
        public float StompLead = 1.5f;
        int stompN; float stompAt, stompLastY;

        Nucleo.Gameplay.GiantInput Edges(Nucleo.Gameplay.GiantInput i)
        {
            bool punchHeld = i.punchPressed, interactHeld = i.interactPressed, throwHeld = i.throwPressed;
            i.throwPressed = throwHeld && !prevThrow; prevThrow = throwHeld;
            i.jumpPressed = i.jumpHeld && !prevJump;
            i.punchPressed = punchHeld && !prevPunch;
            i.interactPressed = interactHeld && !prevInteract;
            prevJump = i.jumpHeld; prevPunch = punchHeld; prevInteract = interactHeld;
            return i;
        }
    }
}
