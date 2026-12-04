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

    /// <summary>Keyboard and gamepad through the Input System (design/prototipos/movimiento.md, controls table).</summary>
    public sealed class DeviceGiantInput : IGiantInputSource, System.IDisposable
    {
        readonly InputAction move, jump, punch, charge, vertical, ram, interact, throwStone;

        /// <summary>True when the last button or stick the player touched was on a gamepad (prompts show pad glyphs).</summary>
        public static bool UsingGamepad { get; private set; }

        /// <summary>Creates and enables the actions.</summary>
        public DeviceGiantInput()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick/x");
            move.AddBinding("<Gamepad>/dpad/x");
            jump = new InputAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space"); jump.AddBinding("<Gamepad>/buttonSouth");
            punch = new InputAction("Punch", InputActionType.Button);
            punch.AddBinding("<Keyboard>/j"); punch.AddBinding("<Gamepad>/buttonWest");
            charge = new InputAction("Charge", InputActionType.Button);
            charge.AddBinding("<Keyboard>/k"); charge.AddBinding("<Gamepad>/buttonEast"); charge.AddBinding("<Gamepad>/rightTrigger");
            vertical = new InputAction("Vertical", InputActionType.Value);
            vertical.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/s").With("Positive", "<Keyboard>/w");
            vertical.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");
            vertical.AddBinding("<Gamepad>/leftStick/y");
            vertical.AddBinding("<Gamepad>/dpad/y");
            ram = new InputAction("Ram", InputActionType.Button);
            ram.AddBinding("<Keyboard>/l"); ram.AddBinding("<Keyboard>/leftShift"); ram.AddBinding("<Gamepad>/rightShoulder");
            // Interact (talk, rest, read): E on the keyboard, the north face button (Y / triangle) on a pad — south, west
            // and east are already jump, punch and charge.
            interact = new InputAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e"); interact.AddBinding("<Gamepad>/buttonNorth");
            // Throw (LANZAR): I on the keyboard (above K, beside J/L), the left trigger on a pad (free in play).
            throwStone = new InputAction("Throw", InputActionType.Button);
            throwStone.AddBinding("<Keyboard>/i"); throwStone.AddBinding("<Gamepad>/leftTrigger");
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
        public enum Kind { WalkTo, JumpAt, Punch, Charge, Wait, ClimbTo, Ram, WalkLeftTo, JumpLeft, ExitRight, Talk, GoTo, Follow, ClimbDown, Hop, Stomp, StompOver, WallClimb, Throw, WaitAbove }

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
                case Kind.Hop:
                    // jump in place, holding the button for value seconds (0 = a tap); done after landing time
                    i.jumpHeld = el < Mathf.Max(0.05f, s.value); done = el > Mathf.Max(1.4f, s.value + 1f);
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
                    if (Mathf.Abs(d) > s.value + brakeDistance && el < 4f) i.move = Mathf.Sign(d);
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
                case Kind.ClimbDown:
                    // hold down for value seconds (down a vine, out through a bottom door)
                    i.vertical = -1f; done = el > s.value;
                    break;
            }
            lastX = x;
            if (done) { index++; stepStart = -1f; jumpTime = -1f; lastX = -1e9f; }
            return Edges(i);
        }

        float jumpTime = -1f, lastX = -1e9f;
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
