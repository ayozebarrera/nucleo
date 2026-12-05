using System;
using System.Collections.Generic;
using UnityEngine;

// The friend's camp that grows (design/narrativa/campamento-y-peticiones.md): pure rules over GameState. What the camp
// shows is read from the dialogue flags ("dlg:{id}") and the keys held; nothing here gives power, health or keys.
// Data in Assets/Nucleo/Data/campamento.json. Phase 1: La Grieta and Bosque Hundido; phase 2: the Lagos (jar 3, drawing
// 3, the water in the friend's canteen); phase 3: the Ruinas (jar 4, drawing 4) and the compass (§ 3.3).
namespace Nucleo.Gameplay
{
    /// <summary>One jar of the shelf (§ 3.1 T1-T4): it fills when the friend has said <see cref="said"/>.</summary>
    [Serializable]
    public sealed class CampJarDef
    {
        /// <summary>Dialogue entry id that fills it ("brizna-grieta"); empty: a jar of a later phase, always empty.</summary>
        public string said = "";
        /// <summary>What is inside once full (a look of campamento.json: "musgo", "flor").</summary>
        public string fill = "";
    }

    /// <summary>One drawing on the rope (§ 3.1 D1-D4): hung when the friend has said <see cref="said"/>.</summary>
    [Serializable]
    public sealed class CampDrawingDef
    {
        /// <summary>Dialogue entry id that hangs it ("recuerdo-1").</summary>
        public string said = "";
        /// <summary>Which picture (CampArt: "ciudad", "nino").</summary>
        public string art = "";
    }

    /// <summary>One request of the friend (§ 4): the item's key and the two dialogue entries around it.</summary>
    [Serializable]
    public sealed class CampRequestDef
    {
        /// <summary>Request id ("piedra", "semilla"): names its site in the camp set.</summary>
        public string id = "";
        /// <summary>Key of the carried item (PIEDRA_LUZ, SEMILLA).</summary>
        public string key = "";
        /// <summary>Dialogue entry that asks for it, and the one said on delivery.</summary>
        public string ask = "", deliver = "";
        /// <summary>Key of something the friend lends for it (CANTIMPLORA, § 4.3): from the moment it is held until the
        /// delivery it rides on the golem (empty, then filled with the item); empty: nothing lent.</summary>
        public string lent = "";
        /// <summary>Id of the request whose site this one takes over once asked (the water grows the seed's sprout,
        /// § 3.1 P3); empty: a site of its own.</summary>
        public string site = "";
    }

    /// <summary>Where a request stands (§ 5).</summary>
    public enum CampRequestState
    {
        /// <summary>Not asked, not delivered: its site is not in the camp.</summary>
        Closed,
        /// <summary>Asked and pending: its site shows empty.</summary>
        Open,
        /// <summary>Delivered (asked or not, § 5 "entrega sin petición"): its site shows full.</summary>
        Delivered,
    }

    /// <summary>What the camp shows for a game state.</summary>
    public sealed class CampStage
    {
        /// <summary>The camp is set up (E1 on); false: E0, the friend by his lantern with his pack.</summary>
        public bool camp;
        /// <summary>Per jar of the config: full.</summary>
        public bool[] jars = Array.Empty<bool>();
        /// <summary>Per drawing of the config: hung.</summary>
        public bool[] drawings = Array.Empty<bool>();
        /// <summary>Per request of the config: its state.</summary>
        public CampRequestState[] requests = Array.Empty<CampRequestState>();
        /// <summary>Per request of the config: the golem carries the item (picked up, not delivered yet).</summary>
        public bool[] carried = Array.Empty<bool>();

        /// <summary>A compact text of the stage ("camp jars=10 drawings=1 requests=OD carried=01"), for logs and tests.</summary>
        public override string ToString()
        {
            var sb = new System.Text.StringBuilder(camp ? "camp" : "lantern");
            sb.Append(" jars="); foreach (var j in jars) sb.Append(j ? '1' : '0');
            sb.Append(" drawings="); foreach (var d in drawings) sb.Append(d ? '1' : '0');
            sb.Append(" requests="); foreach (var r in requests) sb.Append(r == CampRequestState.Closed ? 'C' : r == CampRequestState.Open ? 'O' : 'D');
            sb.Append(" carried="); foreach (var c in carried) sb.Append(c ? '1' : '0');
            return sb.ToString();
        }
    }

    /// <summary>The camp rules (campamento-y-peticiones.md § 3.1 and § 5).</summary>
    public static class Camp
    {
        /// <summary>The camp is set up (E1): put the first time the golem leaves G1 (design/narrativa/prologo-escena.md,
        /// "Para programación"). Without it the friend sits by his lantern with his pack (E0): he is always in G1.</summary>
        public const string SetUpFlag = "campamento:montado";
        /// <summary>Flags of saves made before 2026-12-04, when the friend stayed up at the edge on the first visit
        /// ("amigo:arriba") and came down once the golem had left G1 ("amigo:abajo"). Read only by <see cref="Migrate"/>.</summary>
        public const string LegacyUpFlag = "amigo:arriba", LegacyDownFlag = "amigo:abajo";

        /// <summary>Brings a save of before 2026-12-04 to the one flag: "amigo:abajo" (or, older still, a save that never
        /// had the prologue and has been past G1) means the camp is set. "amigo:arriba" alone loads as E0, with the friend
        /// there. Returns true if it changed the state.</summary>
        public static bool Migrate(GameState state)
        {
            if (state == null || state.Flag(SetUpFlag)) return false;
            bool set = state.Flag(LegacyDownFlag);
            if (!set && !state.Flag(LegacyUpFlag))
                foreach (var v in state.visited) if (LeavesCamp(v)) { set = true; break; }
            if (set) state.SetFlag(SetUpFlag);
            return set;
        }

        /// <summary>True if entering room <paramref name="roomId"/> means the golem has left G1: any room but G1 and the
        /// village of the prologue (P1, P2...).</summary>
        public static bool LeavesCamp(string roomId) =>
            !string.IsNullOrEmpty(roomId) && roomId != "G1" && !(roomId.Length >= 2 && roomId[0] == 'P' && char.IsDigit(roomId[1]));

        /// <summary>The golem entered <paramref name="roomId"/> in play: the first time it is out of G1 the camp is set up.</summary>
        public static void OnRoomEntered(GameState state, string roomId)
        {
            if (state != null && LeavesCamp(roomId)) state.SetFlag(SetUpFlag);
        }

        /// <summary>The flag a dialogue entry leaves once said.</summary>
        public static string SaidFlag(string entryId) => "dlg:" + entryId;

        /// <summary>True if the friend has said entry <paramref name="entryId"/> (false for an empty id).</summary>
        public static bool Said(GameState state, string entryId) => !string.IsNullOrEmpty(entryId) && state.Flag(SaidFlag(entryId));

        /// <summary>State of one request: delivered wins over asked (an item brought before he asks fills its site).</summary>
        public static CampRequestState RequestState(GameState state, CampRequestDef r) =>
            Said(state, r.deliver) ? CampRequestState.Delivered : Said(state, r.ask) ? CampRequestState.Open : CampRequestState.Closed;

        /// <summary>True while the golem carries the item of <paramref name="r"/> (or what the friend lent for it): held
        /// and not delivered yet.</summary>
        public static bool Carried(GameState state, CampRequestDef r) => CarriedKey(state, r) != null;

        /// <summary>What rides on the golem's shoulder for <paramref name="r"/>: the item's key once held, else the lent
        /// key while held (the empty canteen), else null. Null once delivered.</summary>
        public static string CarriedKey(GameState state, CampRequestDef r)
        {
            if (Said(state, r.deliver)) return null;
            if (!string.IsNullOrEmpty(r.key) && state.Has(r.key)) return r.key;
            if (!string.IsNullOrEmpty(r.lent) && state.Has(r.lent)) return r.lent;
            return null;
        }

        /// <summary>True while what the friend lent for <paramref name="r"/> is away with the golem (not at his belt).</summary>
        public static bool LentAway(GameState state, CampRequestDef r) =>
            !string.IsNullOrEmpty(r.lent) && state.Has(r.lent) && !Said(state, r.deliver);

        /// <summary>The look of request <paramref name="i"/>'s site for stage <paramref name="st"/>: "{id}:open",
        /// "{id}:done", or null (no camp, not asked, or its site taken over by a later request that is under way).</summary>
        public static string SiteLook(CampStage st, CampConfig cfg, int i)
        {
            if (!st.camp || i < 0 || i >= cfg.requests.Length || st.requests[i] == CampRequestState.Closed) return null;
            var id = cfg.requests[i].id;
            for (int j = 0; j < cfg.requests.Length; j++)
                if (j != i && cfg.requests[j].site == id && st.requests[j] != CampRequestState.Closed) return null;
            return id + (st.requests[i] == CampRequestState.Open ? ":open" : ":done");
        }

        /// <summary>True if the friend's camp is set up in G1 (E1); false: E0, him by his lantern.</summary>
        public static bool CampSet(GameState state) => state.Flag(SetUpFlag);

        /// <summary>What the camp shows for <paramref name="state"/>. Pure: reads the state, changes nothing.</summary>
        public static CampStage Stage(GameState state, CampConfig cfg)
        {
            var s = new CampStage
            {
                camp = CampSet(state),
                jars = new bool[cfg.jars.Length], drawings = new bool[cfg.drawings.Length],
                requests = new CampRequestState[cfg.requests.Length], carried = new bool[cfg.requests.Length],
            };
            for (int i = 0; i < cfg.jars.Length; i++) s.jars[i] = Said(state, cfg.jars[i].said);
            for (int i = 0; i < cfg.drawings.Length; i++) s.drawings[i] = Said(state, cfg.drawings[i].said);
            for (int i = 0; i < cfg.requests.Length; i++)
            {
                s.requests[i] = RequestState(state, cfg.requests[i]);
                s.carried[i] = Carried(state, cfg.requests[i]);
            }
            return s;
        }

        /// <summary>The request whose item is <paramref name="key"/>, or null.</summary>
        public static CampRequestDef RequestOf(CampConfig cfg, string key) => Array.Find(cfg.requests, r => r.key == key);

        /// <summary>True if a small pickup giving <paramref name="key"/> is still in the world: the key is not held
        /// (it is one of a kind and dying does not take it away, § 5) and every key of <paramref name="needKeys"/> is.</summary>
        public static bool PickupAvailable(GameState state, string key, string[] needKeys)
        {
            if (string.IsNullOrEmpty(key) || state.Has(key)) return false;
            if (needKeys != null) foreach (var k in needKeys) if (!DialogueDef.Holds(state, k)) return false;
            return true;
        }
    }

    /// <summary>campamento.json: the rules' data here; the set's pieces and looks are read by the view
    /// (Nucleo.World.CampSet) from the same file.</summary>
    [Serializable]
    public sealed class CampConfig
    {
        /// <summary>The jars of the shelf, left to right.</summary>
        public CampJarDef[] jars = Array.Empty<CampJarDef>();
        /// <summary>The drawings of the rope, left to right.</summary>
        public CampDrawingDef[] drawings = Array.Empty<CampDrawingDef>();
        /// <summary>The requests.</summary>
        public CampRequestDef[] requests = Array.Empty<CampRequestDef>();
        /// <summary>Keys a dialogue entry gives without any text on screen (§ 6.3.4: the canteen is not a power).</summary>
        public string[] silentKeys = Array.Empty<string>();
        /// <summary>Completion stages of the camp (mundo-vivo.md C.1).</summary>
        public CampGrowthStageDef[] stages = Array.Empty<CampGrowthStageDef>();
        /// <summary>Things that show by stage or milestone (C.1, C.2).</summary>
        public CampExtraDef[] extras = Array.Empty<CampExtraDef>();
        /// <summary>The chalk map of the descent (C.2).</summary>
        public CampChalkDef chalk = new();

        /// <summary>Reads campamento.json (null/empty = an empty camp).</summary>
        public static CampConfig FromJson(string json)
        {
            var c = new CampConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.jars ??= Array.Empty<CampJarDef>(); c.drawings ??= Array.Empty<CampDrawingDef>();
            c.requests ??= Array.Empty<CampRequestDef>(); c.silentKeys ??= Array.Empty<string>();
            c.stages ??= Array.Empty<CampGrowthStageDef>(); c.extras ??= Array.Empty<CampExtraDef>(); c.chalk ??= new CampChalkDef();
            return c;
        }

        /// <summary>Checks the rules' data against the dialogue file it points into. Empty = valid.</summary>
        public List<string> Validate(DialogueDef dialogue)
        {
            var e = new List<string>();
            bool Has(string id) => Array.Exists(dialogue.entries, x => x.id == id);
            foreach (var j in jars) if (!string.IsNullOrEmpty(j.said) && !Has(j.said)) e.Add($"jar: no dialogue entry '{j.said}'");
            foreach (var d in drawings) if (!Has(d.said)) e.Add($"drawing: no dialogue entry '{d.said}'");
            foreach (var r in requests)
            {
                if (string.IsNullOrEmpty(r.id) || string.IsNullOrEmpty(r.key)) e.Add("request without id or key");
                if (!Has(r.ask)) e.Add($"request {r.id}: no dialogue entry '{r.ask}'");
                if (!Has(r.deliver)) e.Add($"request {r.id}: no dialogue entry '{r.deliver}'");
                if (!string.IsNullOrEmpty(r.lent) && r.lent == r.key) e.Add($"request {r.id}: lends its own item");
                if (!string.IsNullOrEmpty(r.site) && (r.site == r.id || !Array.Exists(requests, x => x.id == r.site)))
                    e.Add($"request {r.id}: no other request '{r.site}' to take the site of");
            }
            return e;
        }
    }
}
