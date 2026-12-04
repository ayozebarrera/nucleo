using System.Collections;
using System.Globalization;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // ------------------------------------------------------------------ red de raíces sanas (design/sistemas/red-raices.md)
    // Resting at a connected altar, Q / LB (or the altar screen's Q / LB / RB) opens the root network; choosing an altar
    // sinks the golem into the rock among healthy roots (ZoneGame.RaicesViaje.cs) and it rises curled up at the chosen altar. Data: Resources/red-raices.json;
    // rules: RootNetwork. QA: -nucleoRoots <s>[,sel[,delay]] curls the golem up at the room's altar at s, opens the
    // network with destination 'sel' chosen and travels 'delay' s later (default 2.5); -nucleoRootsOpen <s> opens it later.
    public sealed partial class ZoneGame
    {
        RootNetworkDef roots;
        readonly RootScreen rootScreen = new();
        float rootsQaAt = -1f, rootsQaTravelAt = -1f; int rootsQaSel; bool rootsTravelling;

        /// <summary>The root network data (loaded once from Resources).</summary>
        RootNetworkDef Roots => roots ??= RootNetworkDef.FromJson(Resources.Load<TextAsset>("red-raices")?.text);

        /// <summary>True while resting at a connected altar with somewhere to go.</summary>
        bool RootsOffered => room != null && restingAt != null && giant.Resting && RootNetwork.CanTravel(Roots, state, room.Def.id);

        /// <summary>True if room <paramref name="roomId"/> holds a connected altar (the map marks it).</summary>
        public bool RootConnected(string roomId) => state != null && RootNetwork.IsConnectedRoom(Roots, state, roomId);

        void RootsArgs()
        {
            // -nucleoRootsOpen <s>: with -nucleoRoots, the golem only curls up at its time and the network opens at s
            // (captures of the rest hint first).
            rootsQaOpenAt = float.TryParse(ArgValue("-nucleoRootsOpen", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float o) ? o : -1f;
            var a = ArgValue("-nucleoRoots", "").Split(',');
            if (a[0] == "" || !float.TryParse(a[0], NumberStyles.Float, CultureInfo.InvariantCulture, out rootsQaAt)) { rootsQaAt = -1f; return; }
            rootsQaSel = a.Length > 1 && int.TryParse(a[1], out int s) ? s : 0;
            float delay = a.Length > 2 && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float d) ? d : 2.5f;
            rootsQaTravelAt = rootsQaAt + delay;
        }

        void OpenRoots(int select = 0)
        {
            rootScreen.OpenSound = Roots.openSound; rootScreen.SelectSound = Roots.selectSound;
            rootScreen.Show(RootNetwork.Destinations(Roots, state, room.Def.id), select);
            giant.InputLocked = true;
            Debug.Log($"[Raices] open at {room.Def.id}: {rootScreen.Chosen?.room} t={ShotClock:F2}");
        }

        // Called every frame from Update, after the altar screen.
        void RootsTick()
        {
            RootsRestKey();
            if (rootsQaAt >= 0f && ShotClock >= rootsQaAt && room != null)
            {
                rootsQaAt = -1f;
                SaveEntity altar = null;
                foreach (var e in room.Entities) if (e is SaveEntity se) { altar = se; break; }
                if (altar != null && !giant.Resting)
                {
                    giant.transform.position = new Vector3(altar.SeatX, altar.WorldBounds.min.y, 0f);
                    giant.Rest(); restingAt = altar; altar.SetResting(true); restStartedAt = Time.time;
                }
                if (RootsOffered) { if (rootsQaOpenAt < 0f) OpenRoots(rootsQaSel); }
                else Debug.Log($"[Raices] nothing to offer at {room.Def.id} (connected={RootConnected(room.Def.id)})");
            }
            if (rootsQaOpenAt >= 0f && ShotClock >= rootsQaOpenAt && rootsQaAt < 0f)
            {
                rootsQaOpenAt = -1f;
                if (RootsOffered && !rootScreen.Open) OpenRoots(rootsQaSel);
            }
            if (rootsQaTravelAt >= 0f && ShotClock >= rootsQaTravelAt)
            {
                rootsQaTravelAt = -1f;
                if (rootScreen.Open && rootScreen.Confirm() == RootScreen.Result.Travel) StartCoroutine(RootTravel(rootScreen.Chosen));
            }
            if (paused || !rootScreen.Open) return;
            switch (rootScreen.HandleInput())
            {
                case RootScreen.Result.Close:
                    giant.InputLocked = false;
                    interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
                    break;
                case RootScreen.Result.Back:
                    vetaScreen.RootsOffered = true; vetaScreen.Show();
                    break;
                case RootScreen.Result.Travel:
                    StartCoroutine(RootTravel(rootScreen.Chosen));
                    break;
            }
        }

        // The trip: fade to black, the save point moves, the destination loads and the golem wakes curled at its altar.
        IEnumerator RootTravel(RootAltarDef to)
        {
            if (rootsTravelling || to == null) yield break;
            string from = room.Def.id;
            if (!RootNetwork.Travel(Roots, state, from, to)) { giant.InputLocked = false; yield break; }
            rootsTravelling = true; giant.InputLocked = true;
            Debug.Log($"[Raices] travel {from} -> {to.room} t={ShotClock:F2}");
            Nucleo.Audio.NucleoAudio.Ui(Roots.sinkSound);
            float outS = Mathf.Max(0.05f, Roots.fadeOut), inS = Mathf.Max(0.05f, Roots.fadeIn);
            yield return RootSink(); // roots grow round the golem, it sinks into the rock, the screen goes black
            fade = 1f;
            if (restingAt != null) { restingAt.SetResting(false); restingAt = null; }
            LoadRoom(to.room, null, Vector2.zero);
            SaveEntity altar = null;
            foreach (var e in room.Entities) if (e is SaveEntity se) { altar = se; break; }
            if (altar != null) giant.transform.position = new Vector3(altar.SeatX, altar.WorldBounds.min.y, 0f);
            giant.Rest();
            if (altar != null) { restingAt = altar; altar.SetResting(true); }
            restStartedAt = Time.time;
            state.saveRoom = to.room; state.saveX = giant.transform.position.x; state.saveY = giant.transform.position.y;
            state.health = loadout.MaxHealth; core?.FillToMax();
            Save();
            yield return RootEmerge(); // the fade clears as the golem rises out of the altar with the roots
            fade = 0f;
            Nucleo.Audio.NucleoAudio.Ui(Roots.wakeSound);
            giant.InputLocked = false;
            interactEdgeFrame = -10; interactReadyAt = Time.time + InteractCooldown;
            Toast(Loc.T("say.roots.travel"));
            Debug.Log($"[Raices] woke at {room.Def.id} resting={giant.Resting} x={giant.transform.position.x:F1} y={giant.transform.position.y:F1} t={ShotClock:F2}");
            rootsTravelling = false;
        }
    }
}
