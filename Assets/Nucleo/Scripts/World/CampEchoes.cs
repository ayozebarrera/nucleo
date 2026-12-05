using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The camp notices what was cured below (design/narrativa/mundo-vivo.md A.5, column "Eco en G1" of A.3): one small,
    /// concrete thing per cured zone in the camp's room. Golden leaves falling (Bosque), clear drops with a turquoise
    /// glint (Lagos), a far rumour of running water (Aguas, a quiet loop), sparks over the fire (Hornos), spores floating
    /// up (Sima), the lanterns swinging in a draught (Cornisa). None raises the room's exposure: the Grieta stays dark.
    /// Data: <c>g1Echo</c> of each zone in mundo-vivo.json. Lives on the room (dies with it).
    /// </summary>
    public sealed class CampEchoes : MonoBehaviour
    {
        RoomView room;
        readonly List<string> loops = new();
        readonly List<(Transform t, Quaternion rest, float swing, float period, float phase)> swaying = new();
        readonly List<LivingEchoDef> pendingSway = new();
        readonly List<(LivingEchoDef e, Color c, int salt)> pendingFire = new();
        float lookFor;

        /// <summary>Dresses <paramref name="r"/> with the echoes of the zones cured in <paramref name="s"/>.</summary>
        public void Init(RoomView r, GameState s, LivingWorldConfig cfg)
        {
            room = r;
            int salt = 300;
            foreach (var (zone, e) in LivingWorld.Echoes(s, cfg))
            {
                salt += 7;
                var col = ColorUtility.TryParseHtmlString("#" + e.color, out var c) ? c : Color.white;
                switch (e.kind)
                {
                    case "leaves": Motes(e, col, 3f, salt, Vector3.zero); break;
                    case "rise":
                        if (e.at == "fire") { pendingFire.Add((e, col, salt)); lookFor = 2f; } // the camp's set is dressed after the room
                        else Motes(e, col, 5f, salt, Vector3.zero);
                        break;
                    case "drops":
                        var d = r.GetComponentInChildren<Drips>();
                        if (d != null && r.DripMaterial != null)
                        {
                            var m = new Material(r.DripMaterial);
                            m.SetColor("_Color", col.linear); m.SetFloat("_Intensity", e.glow);
                            d.SetMaterial(m);
                        }
                        break;
                    case "loop":
                        var a = Nucleo.Audio.NucleoAudio.Current;
                        if (a != null && !string.IsNullOrEmpty(e.sound) && a.Has(e.sound)) { a.StartLoop(e.sound, e.volume); loops.Add(e.sound); }
                        break;
                    case "sway": pendingSway.Add(e); lookFor = 2f; break; // the camp's set is dressed after the room
                }
                Debug.Log($"[Vivo] G1 echo of zone {zone}: {e.kind}");
            }
        }

        void Motes(LivingEchoDef e, Color col, float mode, int salt, Vector3 origin)
        {
            Material src = mode == 3f ? room.LeafFallMaterial : room.LightMaterial;
            if (src == null) return;
            var m = new Material(src);
            m.SetFloat("_Mote", mode); m.SetFloat("_MoteSize", e.size); m.SetFloat("_Drift", e.height);
            m.SetColor("_Color", mode == 3f ? col.linear : col); m.SetFloat("_Intensity", e.glow);
            if (mode != 3f)
            {
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            }
            Vector3 at = origin + new Vector3(e.x, e.y, 0f);
            var go = room.AddMotes(at, Mathf.Max(1, e.count), new Vector2(e.spread, mode == 3f ? 0.5f : e.spread * 0.3f), m, salt);
            go.name = "Echo_" + e.kind;
        }

        Transform FindFire()
        {
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) if (t.name == "CampLight") return t;
            var cl = GameObject.Find("CampLight");
            return cl != null ? cl.transform : null;
        }

        void Update()
        {
            if (pendingFire.Count > 0 && lookFor > 0f)
            {
                lookFor -= Time.deltaTime;
                var fire = FindFire();
                if (fire != null)
                {
                    var o = room.transform.InverseTransformPoint(fire.position);
                    foreach (var (e, c, salt) in pendingFire) Motes(e, c, 5f, salt, new Vector3(o.x, o.y, 0f));
                    pendingFire.Clear();
                }
            }
            if (pendingSway.Count > 0 && lookFor > 0f)
            {
                lookFor -= Time.deltaTime;
                var found = new List<Transform>();
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (t.name.StartsWith("lab-lantern")) found.Add(t);
                if (found.Count > 0 || lookFor <= 0f)
                {
                    foreach (var e in pendingSway)
                        foreach (var t in found) swaying.Add((t, t.localRotation, e.swing, Mathf.Max(0.3f, e.period), Mathf.Abs(t.position.x * 0.37f + t.position.y * 0.11f)));
                    pendingSway.Clear();
                }
            }
            for (int i = 0; i < swaying.Count; i++)
            {
                var (t, rest, swing, period, phase) = swaying[i];
                if (t == null) continue;
                // a draught: a slow swing with a little gust on top
                float a = Mathf.Sin(Time.time * Mathf.PI * 2f / period + phase) * swing * (0.75f + 0.25f * Mathf.Sin(Time.time * 0.7f + phase));
                t.localRotation = rest * Quaternion.Euler(0f, 0f, a);
            }
        }

        void OnDestroy()
        {
            var a = Nucleo.Audio.NucleoAudio.Current;
            if (a != null) foreach (var l in loops) a.StopLoop(l);
            foreach (var (t, rest, _, _, _) in swaying) if (t != null) t.localRotation = rest;
        }
    }
}
