using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>
    /// The whole-route autopilot (<c>-nucleoPilot recorrido</c>, tools/qa/recorrido.sh): one <see cref="PilotGiantInput"/>
    /// segment per room, started the first time the giant enters that room. A later visit to the same room keeps the
    /// running segment (a segment may leave its room and come back: the G11 fight drops to G7 and climbs back).
    /// A room visited several times on the way (La Grieta's friend loop, la-grieta.md GD1/GD2) has one segment per visit,
    /// keyed "room?KEY,!KEY": it starts on entering the room when the game state has every KEY and lacks every !KEY
    /// (<see cref="Has"/>). Each key starts once; the first matching key that has not run yet wins.
    /// </summary>
    public sealed class RoutePilot : IGiantInputSource
    {
        readonly Dictionary<string, List<PilotGiantInput.Step>> segments;
        readonly Func<string> room;
        readonly Func<Vector3> position;
        readonly float brakeDistance;
        readonly Func<float> target;
        readonly HashSet<string> started = new();
        PilotGiantInput current;
        /// <summary>Forwarded to each segment (prologue stealth steps).</summary>
        public Func<bool> Safe, Passed;
        string currentRoom, currentKey;
        float lastPunch = -9f;

        /// <summary>Optional: the side (−1 / +1) of an enemy within a punch, 0 if none. Then the pilot stops, faces it and
        /// punches (about 5 a second) instead of walking on; the step underway resumes when it is gone.</summary>
        public Func<int> Threat;

        /// <summary>Optional: the giant's facing (−1 / +1), so the pilot only turns when the enemy is behind it.</summary>
        public Func<int> Facing;

        /// <summary>Optional: whether the game state holds a key (for the "room?KEY,!KEY" segments). Without it only plain
        /// room keys match.</summary>
        public Func<string, bool> Has;

        /// <summary>Optional: true while a dialogue is open. Outside a Talk step the pilot then reads it to the end (presses
        /// interact every 0.3 s, standing still) instead of walking on with its input locked.</summary>
        public Func<bool> Talking;
        float lastTalkPress = -9f;

        /// <summary>Seconds between the pilot's punches at an enemy.</summary>
        public float PunchEvery = 0.2f;

        /// <summary>Creates the route pilot. <paramref name="room"/> returns the id of the room the giant is in.</summary>
        public RoutePilot(Dictionary<string, List<PilotGiantInput.Step>> segments, Func<string> room, Func<Vector3> position,
            float brakeDistance, Func<float> target = null)
        { this.segments = segments; this.room = room; this.position = position; this.brakeDistance = brakeDistance; this.target = target; }

        /// <summary>The step being executed ("done" when the running segment is over, "none" before the first one).</summary>
        public string Current => current != null ? current.Current : "none";

        /// <summary>True when no segment is left to run: the route stops in this room.</summary>
        public bool Done => current == null || current.Current == "done";

        /// <summary>The segment key for entering room <paramref name="r"/> now: the first not yet started whose room is
        /// <paramref name="r"/> and whose conditions hold; else the first that holds (already run: the caller keeps the
        /// running segment); null if none.</summary>
        public string Match(string r)
        {
            string ran = null;
            foreach (var k in segments.Keys)
            {
                int q = k.IndexOf('?');
                if ((q < 0 ? k : k.Substring(0, q)) != r) continue;
                if (q >= 0 && !Holds(k.Substring(q + 1))) continue;
                if (!started.Contains(k)) return k;
                ran ??= k;
            }
            return ran;
        }

        bool Holds(string conditions)
        {
            if (Has == null) return false;
            foreach (var c in conditions.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                bool not = c.StartsWith("!");
                if (Has(not ? c.Substring(1) : c) == not) return false;
            }
            return true;
        }

        /// <summary>Starts the current room's segment again from its first step (the room was reloaded).</summary>
        public void Restart() { if (currentKey != null) started.Remove(currentKey); currentRoom = null; currentKey = null; current = null; }

        /// <inheritdoc/>
        public GiantInput Read(float time)
        {
            string r = room();
            if (r != currentRoom)
            {
                currentRoom = r;
                string key = r != null ? Match(r) : null;
                if (key != null && started.Add(key))
                {
                    var s = segments[key];
                    currentKey = key;
                    current = new PilotGiantInput(s, position, brakeDistance, target) { Safe = Safe, Passed = Passed };
                    Debug.Log($"[Recorrido] tramo {key} ({s.Count} pasos)");
                }
            }
            if (Talking != null && Talking() && (current == null || !current.Current.StartsWith("Talk")))
            {
                var close = new GiantInput { interactPressed = time - lastTalkPress >= 0.3f };
                if (close.interactPressed) lastTalkPress = time;
                return close;
            }
            var input = current != null ? current.Read(time) : new GiantInput();
            int side = Threat != null ? Threat() : 0;
            if (side != 0 && !input.jumpHeld && !input.chargeHeld && input.vertical == 0f)
            {
                // stand and punch; only nudge the stick to turn when it is behind (the motor turns at once)
                input.move = Facing != null && Facing() == side ? 0f : side * 0.3f;
                input.punchPressed = time - lastPunch >= PunchEvery;
                if (input.punchPressed) lastPunch = time;
            }
            return input;
        }
    }
}
