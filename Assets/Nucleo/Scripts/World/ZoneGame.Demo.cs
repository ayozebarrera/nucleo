using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // The free demo in play (design/lanzamiento/demo.md): in the cut room (B1) the closing screen fades in over the
    // forest, then back to the title or quit. Only the demo build (NUCLEO_DEMO, Demo.Active) runs any of it; the rules are
    // in Nucleo.Gameplay.Demo and the data in Resources/demo.json.
    public sealed partial class ZoneGame
    {
        DemoConfig demoCfg;
        DemoEndScreen demoEnd;
        string demoRoom; float demoRoomT;

        /// <summary>The demo's data (Resources/demo.json), loaded once.</summary>
        DemoConfig DemoCfg => demoCfg ??= DemoConfig.FromJson(Resources.Load<TextAsset>("demo")?.text);

        /// <summary>The demo's title backdrop ("ROOM[:x,y]"), or null in the full game.</summary>
        string DemoTitleRoom => Demo.Active ? DemoCfg.titleRoom : null;

        /// <summary>True while the closing screen is up.</summary>
        bool DemoEndOpen => demoEnd != null;

        /// <summary>An exit to a room the demo does not ship: the closing screen instead of "to be continued".</summary>
        bool DemoEndAtExit(string toRoom)
        {
            if (!Demo.EndsAtExit(Demo.Active, FindRoom(toRoom, false) != null)) return false;
            DemoStartEnd("exit to " + toRoom);
            return true;
        }

        /// <summary>Per frame in play. Watches the cut room; with the closing screen up, runs it and returns true (the rest
        /// of the frame's play is skipped).</summary>
        bool DemoTick()
        {
            if (!Demo.Active || room == null || giant == null) return false;
            if (demoEnd == null)
            {
                string id = room.Def.id;
                if (id != demoRoom) { demoRoom = id; demoRoomT = 0f; }
                if (paused || options.Open || talking != null) return false;
                demoRoomT += Time.deltaTime;
                float feetX = room.transform.InverseTransformPoint(giant.transform.position).x;
                if (Demo.ShouldEnd(DemoCfg, id, demoRoomT, feetX, room.Grid.W)) DemoStartEnd($"{demoRoomT:F1} s in {id}, feet x {feetX:F1}");
                return false;
            }
            Time.timeScale = 1f;
            giant.InputLocked = true;
            float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            switch (demoEnd.Tick(dt))
            {
                case DemoEndScreen.Choice.Title:
                    demoEnd = null; pauseUnlockFrame = -1;
                    Save(); title.Refresh(zones, vetaCatalog.vetas.Length); title.Open = true; giant.InputLocked = true;
                    talking = null; modal.CloseMap(frames); restingAt = null;
                    LoadTitleSet();
                    Debug.Log("[Demo] back to the title");
                    break;
                case DemoEndScreen.Choice.Quit:
                    Debug.Log("[Demo] quit from the closing screen");
                    Save(); Application.Quit();
                    break;
            }
            return true;
        }

        void DemoStartEnd(string why)
        {
            if (demoEnd != null) return;
            demoEnd = new DemoEndScreen(DemoCfg);
            giant.InputLocked = true;
            if (paused) SetPaused(false);
            state.SetFlag(Demo.EndFlag);
            Save(); // the save keeps its last altar; the flag says the demo was finished
            Debug.Log($"[Demo] closing screen ({why}) t={ShotClock:F2}");
        }

        /// <summary>Draws the closing screen over the room (true when it is up: nothing else of the HUD is drawn).</summary>
        bool DrawDemoEnd()
        {
            if (demoEnd == null) return false;
            demoEnd.Draw();
            return true;
        }
    }
}
