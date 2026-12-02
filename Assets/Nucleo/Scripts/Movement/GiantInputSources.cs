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
        readonly InputAction move, jump, punch, charge;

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
            foreach (var a in new[] { move, jump, punch, charge }) a.Enable();
        }

        /// <inheritdoc/>
        public GiantInput Read(float time) => new()
        {
            move = move.ReadValue<float>(),
            jumpHeld = jump.IsPressed(),
            jumpPressed = jump.WasPressedThisFrame(),
            punchPressed = punch.WasPressedThisFrame(),
            chargeHeld = charge.IsPressed(),
        };

        /// <summary>Disables and frees the actions.</summary>
        public void Dispose() { foreach (var a in new[] { move, jump, punch, charge }) a.Dispose(); }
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
