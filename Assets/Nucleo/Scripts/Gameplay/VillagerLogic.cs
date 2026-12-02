using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>Villager tuning (metres, seconds, degrees), Assets/Nucleo/Data/prologo.json <c>villagers.tuning</c>.</summary>
    [Serializable]
    public sealed class VillagerTuning
    {
        /// <summary>The giant is noticed within this distance when in front of the villager (m).</summary>
        public float startleRadius = 4f;
        /// <summary>Half the opening of what a villager sees in front (degrees, wide: people notice a giant at the edge
        /// of their eye).</summary>
        public float sightHalfAngle = 80f;
        /// <summary>So close the giant is felt even behind them (m).</summary>
        public float feelRadius = 1.6f;
        /// <summary>Eye height as a share of the villager's height.</summary>
        public float eyeShare = 0.93f;
        /// <summary>Height on the giant they look at (m above his feet).</summary>
        public float giantChest = 1.6f;
        /// <summary>Seconds frozen in the startle (the hop and the look) before running.</summary>
        public float startleSeconds = 0.65f;
        /// <summary>Height of the startle hop (m, before the profile's scale).</summary>
        public float startleHop = 0.16f;
        /// <summary>Seconds a routine walker stands at each end.</summary>
        public float pauseSeconds = 2.2f;
        /// <summary>Seconds stepping through the door into the house, and the door's closing time after that.</summary>
        public float enterSeconds = 0.8f, doorCloseSeconds = 0.4f;
        /// <summary>A door farther than this along the street is not worth running to; they leave the room instead (m).</summary>
        public float doorMaxDistance = 14f;
        /// <summary>A door this close to the giant (or beyond him) is not chosen (m).</summary>
        public float doorGiantGap = 1.5f;
        /// <summary>Where a held child walks beside the parent (m behind, along the walk).</summary>
        public float holdOffset = 0.45f;
        /// <summary>Colour of the door leaf that closes behind them (the village's dark wood).</summary>
        public HumanRamp doorColor = HumanRamp.Of("1b120e", "2a1d17", "3a2921", "5a3d2b");
    }

    /// <summary>Where a villager stands and what they do (Assets/Nucleo/Data/prologo.json <c>villagers.placements</c>).</summary>
    [Serializable]
    public sealed class VillagerPlacement
    {
        /// <summary>Unique id in the room (a child's <see cref="parent"/> refers to it).</summary>
        public string id = "";
        /// <summary>Profile id (<see cref="HumanProfile.id"/>).</summary>
        public string profile = "";
        /// <summary>Room id (P2, P3...).</summary>
        public string room = "";
        /// <summary>Start x and the other end of the routine walk (room metres; equal: they stay put).</summary>
        public float x, x2 = float.NaN;
        /// <summary>Depth on the street (m; 0 is the giant's line, positive is behind him).</summary>
        public float z = 1f;
        /// <summary>Facing at the start (+1 right, -1 left).</summary>
        public float facing = 1f;
        /// <summary>A chore done standing (<see cref="HumanProfile.Chores"/>); empty with a walk.</summary>
        public string chore = "";
        /// <summary>The placement id of the parent who grabs this child (empty: runs on their own).</summary>
        public string parent = "";
    }

    /// <summary>The villagers of the prologue: tuning, looks and placements.</summary>
    [Serializable]
    public sealed class VillagerConfig
    {
        /// <summary>Tuning shared by all of them.</summary>
        public VillagerTuning tuning = new();
        /// <summary>Looks and gaits.</summary>
        public HumanProfile[] profiles = Array.Empty<HumanProfile>();
        /// <summary>Who stands where.</summary>
        public VillagerPlacement[] placements = Array.Empty<VillagerPlacement>();

        /// <summary>The profile with that id, or null.</summary>
        public HumanProfile Profile(string id) => Array.Find(profiles, p => p != null && p.id == id);

        /// <summary>Problems in the profiles and placements (empty when valid).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            var ids = new HashSet<string>();
            foreach (var p in profiles)
            {
                if (p == null) { e.Add("null profile"); continue; }
                if (!ids.Add(p.id)) e.Add($"duplicate profile '{p.id}'");
                e.AddRange(p.Validate());
            }
            var places = new HashSet<string>();
            foreach (var pl in placements)
            {
                if (pl == null) { e.Add("null placement"); continue; }
                if (string.IsNullOrEmpty(pl.id) || !places.Add(pl.room + "/" + pl.id)) e.Add($"placement id '{pl.id}' empty or repeated in {pl.room}");
                if (Profile(pl.profile) == null) e.Add($"{pl.id}: unknown profile '{pl.profile}'");
                if (Array.IndexOf(HumanProfile.Chores, pl.chore ?? "") < 0) e.Add($"{pl.id}: unknown chore '{pl.chore}'");
            }
            foreach (var pl in placements)
                if (pl != null && !string.IsNullOrEmpty(pl.parent) && Array.Find(placements, q => q != null && q.room == pl.room && q.id == pl.parent) == null)
                    e.Add($"{pl.id}: parent '{pl.parent}' not in {pl.room}");
            return e;
        }
    }

    /// <summary>What a villager notices (design: they see the giant within a few metres in front, or feel him right
    /// behind; walls and the cart's cover hide him).</summary>
    public static class VillagerSense
    {
        /// <summary>True if a villager whose eye is at <paramref name="eye"/>, facing <paramref name="facing"/> (+1/-1),
        /// notices the giant's chest at <paramref name="giant"/>. <paramref name="blocked"/> (may be null) is true when
        /// solid ground lies between two points.</summary>
        public static bool Notices(Vector2 eye, float facing, Vector2 giant, VillagerTuning t, bool giantHidden, Func<Vector2, Vector2, bool> blocked)
        {
            if (giantHidden || t == null) return false;
            Vector2 d = giant - eye;
            float dist = d.magnitude;
            if (dist > t.startleRadius) return false;
            bool inSight = dist <= t.feelRadius;
            if (!inSight)
            {
                Vector2 axis = new(facing >= 0f ? 1f : -1f, 0f);
                inSight = Vector2.Angle(axis, d) <= t.sightHalfAngle;
            }
            return inSight && (blocked == null || !blocked(eye, giant));
        }
    }

    /// <summary>Where a startled villager runs (design: home, the nearest door that is not toward the giant; with no
    /// door in reach, out of the room away from him).</summary>
    public static class VillagerFlee
    {
        /// <summary>Index into <paramref name="doors"/> (door x, room metres) of the door to run to, or -1 for none.</summary>
        public static int ChooseDoor(float x, float giantX, IList<float> doors, VillagerTuning t)
        {
            int best = -1; float bestD = float.MaxValue;
            if (doors == null) return -1;
            float away = giantX >= x ? -1f : 1f; // the side away from the giant
            for (int i = 0; i < doors.Count; i++)
            {
                float dx = doors[i] - x, d = Mathf.Abs(dx);
                if (d > t.doorMaxDistance) continue;
                // never toward the giant past where he stands, nor right beside him
                if (Mathf.Abs(doors[i] - giantX) < t.doorGiantGap) continue;
                if (dx * away < 0f && Mathf.Abs(doors[i] - x) > 0.01f && Mathf.Abs(doors[i] - giantX) < d + t.doorGiantGap) continue;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>The room edge away from the giant (beyond the room so they walk out of view).</summary>
        public static float EdgeAway(float x, float giantX, float roomWidth) => giantX >= x ? -1.5f : roomWidth + 1.5f;

        /// <summary>The room edge to run out by when only the street <paramref name="spanMin"/>..<paramref name="spanMax"/>
        /// (room metres, the floor walkable from x without a gap or a step) can be walked: the edge away from the giant if
        /// that street reaches it, else the other edge if it does (they run back past him), else NaN (no way out on foot:
        /// they stay where they are; never run over a crack in mid-air).</summary>
        public static float ReachableEdge(float x, float giantX, float roomWidth, float spanMin, float spanMax)
        {
            bool left = spanMin <= 0.5f, right = spanMax >= roomWidth - 0.5f;
            float away = EdgeAway(x, giantX, roomWidth);
            bool awayLeft = away < x;
            if (awayLeft ? left : right) return away;
            if (awayLeft ? right : left) return awayLeft ? roomWidth + 1.5f : -1.5f;
            return float.NaN;
        }
    }

    /// <summary>
    /// A villager's state machine (pure; Assets/Nucleo/Scripts/World/Villager.cs draws and animates it).
    /// <para>Transition table:</para>
    /// <list type="table">
    /// <item><term>Walk</term><description>reached the end it walks to -> Pause</description></item>
    /// <item><term>Pause</term><description>pauseSeconds elapsed -> Walk (towards the other end)</description></item>
    /// <item><term>Chore</term><description>(stays until startled)</description></item>
    /// <item><term>Walk, Pause, Chore</term><description><see cref="Startle"/> -> Startle</description></item>
    /// <item><term>Startle</term><description>startleSeconds elapsed -> Flee</description></item>
    /// <item><term>Flee</term><description>reached the target -> Enter (a door) or Gone (the room's edge); a child
    /// with a parent reaches the parent -> Held</description></item>
    /// <item><term>Held</term><description>walks beside the parent (<see cref="Follow"/>); the parent enters -> Enter</description></item>
    /// <item><term>Enter</term><description>enterSeconds elapsed -> Gone</description></item>
    /// <item><term>Gone</term><description>terminal (indoors, the door closes)</description></item>
    /// </list>
    /// </summary>
    public sealed class VillagerBrain
    {
        /// <summary>States.</summary>
        public enum State { Walk, Pause, Chore, Startle, Flee, Held, Enter, Gone }

        readonly VillagerTuning tune;
        readonly HumanGait gait;
        readonly float a, b;
        float timer;
        bool targetIsDoor, targetIsParent;

        /// <summary>Feet x (room metres).</summary>
        public float X { get; private set; }
        /// <summary>+1 facing right, -1 left.</summary>
        public float Facing { get; private set; }
        /// <summary>Current state.</summary>
        public State Current { get; private set; }
        /// <summary>Where they run (door x, the parent, or the room's edge).</summary>
        public float Target { get; private set; } = float.NaN;
        /// <summary>True when the flight ends at a door (Enter), false when it ends off the room's edge.</summary>
        public bool ToDoor => targetIsDoor;
        /// <summary>Speed this frame (m/s), for the gait.</summary>
        public float Speed { get; private set; }
        /// <summary>Seconds in the current state.</summary>
        public float StateTime => timer;
        /// <summary>0..1 through the startle / the entry.</summary>
        public float Progress => Current switch
        {
            State.Startle => Mathf.Clamp01(timer / Mathf.Max(0.01f, tune.startleSeconds)),
            State.Enter => Mathf.Clamp01(timer / Mathf.Max(0.01f, tune.enterSeconds)),
            State.Gone => 1f,
            _ => 0f
        };

        /// <summary>A villager at <paramref name="x"/> walking to <paramref name="x2"/> and back (NaN or equal: stays),
        /// or doing a chore.</summary>
        public VillagerBrain(float x, float x2, bool chore, float facing, HumanGait g, VillagerTuning t)
        {
            tune = t ?? new VillagerTuning(); gait = g ?? new HumanGait();
            a = x; b = float.IsNaN(x2) ? x : x2;
            X = x; Facing = facing >= 0f ? 1f : -1f;
            if (chore || Mathf.Abs(b - a) < 0.05f) Current = State.Chore;
            else { Current = State.Walk; Facing = b > a ? 1f : -1f; }
        }

        /// <summary>True while they are still going about their business (can be startled).</summary>
        public bool Calm => Current == State.Walk || Current == State.Pause || Current == State.Chore;

        /// <summary>Startles them: they jump and look towards <paramref name="giantX"/>, then run to
        /// <paramref name="target"/> (a door when <paramref name="isDoor"/>, a parent when <paramref name="isParent"/>,
        /// else the room's edge). Ignored unless <see cref="Calm"/>.</summary>
        public bool Startle(float giantX, float target, bool isDoor, bool isParent = false)
        {
            if (!Calm) return false;
            Current = State.Startle; timer = 0f; Speed = 0f;
            Target = target; targetIsDoor = isDoor; targetIsParent = isParent;
            if (Mathf.Abs(giantX - X) > 0.05f) Facing = Mathf.Sign(giantX - X);
            return true;
        }

        /// <summary>Moves the flight's target (a child running to a parent who is moving).</summary>
        public void Retarget(float target) { if (Current == State.Flee || Current == State.Startle) Target = target; }

        /// <summary>Held by the hand: walks to <paramref name="x"/> (beside the parent) at the parent's speed.</summary>
        public void Follow(float x, float facing, float speed)
        {
            if (Current != State.Held) return;
            X = x; Facing = facing >= 0f ? 1f : -1f; Speed = speed;
        }

        /// <summary>Goes in (a held child going in with the parent).</summary>
        public void GoIn() { if (Current == State.Held || Current == State.Flee) { Current = State.Enter; timer = 0f; Speed = 0f; } }

        /// <summary>Advances by <paramref name="dt"/> seconds.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            timer += dt;
            switch (Current)
            {
                case State.Walk:
                {
                    float end = Facing > 0f ? Mathf.Max(a, b) : Mathf.Min(a, b);
                    X = Mathf.MoveTowards(X, end, gait.walkSpeed * dt); Speed = gait.walkSpeed;
                    if (Mathf.Abs(X - end) < 1e-4f) { Current = State.Pause; timer = 0f; Speed = 0f; }
                    break;
                }
                case State.Pause:
                    if (timer >= tune.pauseSeconds - 1e-4f) { Current = State.Walk; timer = 0f; Facing = -Facing; }
                    break;
                case State.Startle:
                    if (timer >= tune.startleSeconds - 1e-4f)
                    {
                        Current = State.Flee; timer = 0f;
                        if (Mathf.Abs(Target - X) > 0.01f) Facing = Mathf.Sign(Target - X);
                    }
                    break;
                case State.Flee:
                    if (Mathf.Abs(Target - X) > 0.01f) Facing = Mathf.Sign(Target - X);
                    X = Mathf.MoveTowards(X, Target, gait.fleeSpeed * dt); Speed = gait.fleeSpeed;
                    if (Mathf.Abs(X - Target) < (targetIsParent ? tune.holdOffset : 1e-4f))
                    {
                        timer = 0f; Speed = 0f;
                        Current = targetIsParent ? State.Held : targetIsDoor ? State.Enter : State.Gone;
                    }
                    break;
                case State.Enter:
                    if (timer >= tune.enterSeconds - 1e-4f) { Current = State.Gone; timer = 0f; }
                    break;
            }
        }
    }
}
