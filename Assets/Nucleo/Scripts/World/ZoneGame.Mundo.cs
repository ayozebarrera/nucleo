using System.Collections;
using System.Globalization;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    // ------------------------------------------------------------------ world walk (tools/qa/recorrido-mundo.sh)
    // -nucleoPilot mundo -nucleoPlan <file.json>: the NavPilot walks a tramo planned by tools/qa/recorrido_mundo_plan.py,
    // room by room. One log line per room ("[Mundo] sala R ...": arrived or not, seconds, hits, where it stopped). A room
    // it cannot leave in MundoStillSeconds without moving or MundoRoomSeconds in all is reported "ATASCO" and the walk
    // goes on from the next room of the plan, loaded at its entry door. "MUNDO FIN" when the tramo is over.
    public sealed partial class ZoneGame
    {
        NavPilot nav;
        const float MundoStillSeconds = 14f, MundoRoomSeconds = 90f;
        NavPilot.Leg navCur; int navBest; float navBestT;
        const float MundoNoProgressSeconds = 30f;
        bool navTrace = Arg("-nucleoPilotTrace"); float navTraceT;
        int navLeg = -1, navHits; float navLegT, navStillT; Vector3 navAnchor; bool navOver, navShot; int navCaptureLeg = -1;

        NavPilot MakeNavPilot()
        {
            string path = ArgValue("-nucleoPlan", "");
            if (path == "" || !File.Exists(path)) { Debug.LogError($"[Mundo] no plan at '{path}'"); StartCoroutine(QuitSoon(1f)); return null; }
            var plan = JsonUtility.FromJson<NavPilot.Plan>(File.ReadAllText(path));
            Debug.Log($"[Mundo] tramo {plan.name} ({plan.legs.Length} salas)");
            return new NavPilot(plan, () => room != null ? room.Def.id : null, () => giant.transform.position,
                () => giant.Motor.Grounded, () => giant.Motor.Action == GiantAction.Climbing || giant.Motor.TouchingVine && !giant.Motor.Grounded,
                () => giant.Motor.InDeepWater, NavSolid)
            { Threat = RouteThreat, Facing = () => giant.Motor.Facing, Talking = () => talking != null, WallDir = () => giant.Motor.WallDir,
              CanWallClimb = () => (giant.Motor.Abilities & GiantAbilities.WallJump) != 0,
              Gripping = () => giant.Motor.Action == GiantAction.Climbing, VelocityY = () => giant.Motor.Velocity.y,
              WallReady = () => giant.Motor.WallJumpReady };
        }

        // Whether the grid cell (x, row 0 = top) of the current room holds a solid collider now (not the giant's own).
        readonly Collider[] navHitsBuf = new Collider[8];
        bool NavSolid(int x, int row)
        {
            if (room == null) return false;
            int h = room.Def.grid.Length;
            var c = room.transform.TransformPoint(new Vector3(x + 0.5f, h - 1 - row + 0.5f, 0f));
            int n = Physics.OverlapBoxNonAlloc(c, new Vector3(0.35f, 0.35f, 2f), navHitsBuf, Quaternion.identity, 1, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!navHitsBuf[i].transform.IsChildOf(giant.transform)) return true;
            return false;
        }

        void NavHit() { if (nav != null) navHits++; }

        void MundoWatch()
        {
            if (navOver || t0 < 0f || room == null) return;
            float now = Time.time;
            if (nav.Deviation != null)
            {
                MundoRoomEnd(false, $"desvío: entró en {nav.Deviation} (esperaba {NextLegRoom()})");
                MundoSkip();
                return;
            }
            if (nav.LegIndex != navLeg)
            {
                if (navLeg >= 0) { MundoRoomEnd(true, ""); if (navCur != null && navCur.side == "G") StartCoroutine(ExpedicionGrant(navCur)); }
                navLeg = nav.LegIndex; navCur = nav.CurrentLeg; navBest = int.MaxValue; navBestT = now; navLegT = now; navStillT = now; navAnchor = giant.transform.position; navHits = 0; navShot = false;
                var l = nav.CurrentLeg;
                Debug.Log($"[Mundo] entra {l.room} puerta={l.entry} sale={(l.exit == "" ? "-" : l.exit)} zona={l.zone} t={now - t0:F1}");
                if (l.exit == "") { StartCoroutine(MundoEnd(l)); return; }
            }
            var leg = nav.CurrentLeg;
            if (leg == null) return;
            // -nucleoPilotTrace: the pilot's line every 0.2 s (telling a pilot stop from a room one)
            if (navTrace && now - navTraceT >= 0.2f)
            {
                navTraceT = now;
                var gp = giant.transform.position;
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "[Mundo] traza t={0:F1} x={1:F2} y={2:F2} pared={3} {4}",
                    now - navLegT, gp.x, gp.y, giant.Motor.WallDir, nav.Status));
            }
            if (leg.shot && !navShot && now - navLegT > 2.5f)
            {
                navShot = true;
                StartCoroutine(Capture(Path.Combine(outDir, $"{leg.zone}-{leg.room}.png"), false));
            }
            if ((giant.transform.position - navAnchor).sqrMagnitude > 1f) { navAnchor = giant.transform.position; navStillT = now; }
            if (talking != null || vetaScreen.Open || shopScreen.Open || abilityPanel.Open) navStillT = now;
            if (nav.Dist >= 0 && nav.Dist < navBest) { navBest = nav.Dist; navBestT = now; }
            if (now - navBestT > MundoNoProgressSeconds) { MundoRoomEnd(false, $"sin acercarse a la puerta {MundoNoProgressSeconds:F0} s"); MundoSkip(); }
            else if (now - navStillT > MundoStillSeconds) { MundoRoomEnd(false, $"sin moverse {MundoStillSeconds:F0} s"); MundoSkip(); }
            else if (now - navLegT > MundoRoomSeconds) { MundoRoomEnd(false, $"{MundoRoomSeconds:F0} s en la sala"); MundoSkip(); }
        }

        string NextLegRoom()
        {
            var plan = nav.CurrentLeg;
            return plan == null ? "?" : plan.room;
        }

        void MundoRoomEnd(bool ok, string why)
        {
            var l = navCur;
            if (l == null) return;
            float secs = Time.time - navLegT;
            var p = giant.transform.position;
            string inv = string.Format(CultureInfo.InvariantCulture, "t={0:F1} x={1:F1} y={2:F1}", secs, p.x, p.y);
            if (ok) Debug.Log($"[Mundo] sala {l.room} OK por={l.exit} {inv} golpes={navHits}");
            else Debug.Log($"[Mundo] sala {l.room} ATASCO {why} {inv} golpes={navHits} piloto={nav.Status} obstaculo={(nav.Obstacle == '\0' ? "-" : nav.Obstacle.ToString())}x{nav.ObstacleTries} fuera={nav.OffField}");
        }

        // The room could not be crossed: the next room of the plan, entered by its door as if it had been.
        void MundoSkip()
        {
            int next = nav.LegIndex + 1;
            var legs = NavLegs();
            if (legs == null || next >= legs.Length) { navOver = true; Debug.Log("MUNDO FIN (tras atasco)"); StartCoroutine(QuitSoon(1.5f)); return; }
            var l = legs[next];
            navLeg = -1;
            LoadRoom(l.room, l.entry, null);
            nav.JumpToLeg(next);
        }

        NavPilot.Leg[] navLegsCache;
        NavPilot.Leg[] NavLegs()
        {
            if (navLegsCache == null)
            {
                string path = ArgValue("-nucleoPlan", "");
                navLegsCache = JsonUtility.FromJson<NavPilot.Plan>(File.ReadAllText(path)).legs;
            }
            return navLegsCache;
        }

        IEnumerator MundoEnd(NavPilot.Leg l)
        {
            navOver = true;
            // 3.5 s: a goal leg just before (the expedition) has its keys checked within 3 s (ExpedicionGrant)
            for (float t = 0f; t < 3.5f; t += Time.deltaTime) yield return null;
            if (l.shot) yield return Capture(Path.Combine(outDir, $"{l.zone}-{l.room}.png"), false);
            Debug.Log($"[Mundo] sala {l.room} OK llegada t={Time.time - navLegT:F1} golpes={navHits}");
            Debug.Log($"MUNDO FIN t={Time.time - t0:F1}");
            yield return QuitSoon(1f);
        }
    }
}
