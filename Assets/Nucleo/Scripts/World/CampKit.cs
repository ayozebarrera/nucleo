using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

// The friend's camp that grows (design/narrativa/campamento-y-peticiones.md), the part that is seen. Everything is
// placed from Assets/Nucleo/Data/campamento.json: which CC0 model (Assets/Art/Models, credits in Assets/Art/CREDITS.md),
// where, how big, with which palette ramp. Code only places the pieces (design/arte/nivel-de-estilo.md, rule 6).
namespace Nucleo.World
{
    /// <summary>A palette ramp of campamento.json (shadow, mid, light, high) with an optional glow.</summary>
    [Serializable]
    public sealed class CampMatDef
    {
        /// <summary>Name the pieces use.</summary>
        public string name = "";
        /// <summary>Four hex colours: shadow, mid, light, high.</summary>
        public string[] ramp = Array.Empty<string>();
        /// <summary>Emission colour (hex; empty: none) and its strength.</summary>
        public string emission = "";
        /// <summary>Emission strength.</summary>
        public float glow;
    }

    /// <summary>One placed model of a look.</summary>
    [Serializable]
    public sealed class CampPieceDef
    {
        /// <summary>Model name (the file in Assets/Art/Models without ".obj.txt").</summary>
        public string model = "";
        /// <summary>Base point (bottom centre), metres, local to the look's anchor (x right, y up, z to the back).</summary>
        public float[] at = Array.Empty<float>();
        /// <summary>Size in metres per axis; 0 keeps the model's proportion on that axis (all 0: as modelled).</summary>
        public float[] size = Array.Empty<float>();
        /// <summary>Euler angles, degrees.</summary>
        public float[] rot = Array.Empty<float>();
        /// <summary>Material (a name of "materials") for every group of the model...</summary>
        public string mat = "";
        /// <summary>...except these: "group=material".</summary>
        public string[] mats = Array.Empty<string>();
        /// <summary>Repeat it this many times round a ring of radii <see cref="ringRadius"/> (x, z); 0: once.</summary>
        public int ring;
        /// <summary>Ring radii (x, z), metres.</summary>
        public float[] ringRadius = Array.Empty<float>();
        /// <summary>Sways this many degrees (a sprout in the air).</summary>
        public float sway;
        /// <summary>Its glow beats with the golem's core.</summary>
        public bool pulse;
        /// <summary>A soft halo of light round it: colour (hex; empty: none), radius in metres and strength.</summary>
        public string halo = "";
        /// <summary>Halo radius (m).</summary>
        public float haloRadius = 0.6f;
        /// <summary>Halo strength.</summary>
        public float haloGlow = 0.3f;
        /// <summary>Turns in the picture plane so its +y points at the golem (the compass needle, § 3.1 P4').</summary>
        public bool aim;
    }

    /// <summary>A named group of pieces: "base", "jar", "jar:musgo", "piedra:open", "item:SEMILLA"...</summary>
    [Serializable]
    public sealed class CampLookDef
    {
        /// <summary>Name.</summary>
        public string name = "";
        /// <summary>Pieces.</summary>
        public CampPieceDef[] pieces = Array.Empty<CampPieceDef>();
        /// <summary>Fireflies that live round it (the flowering bush, § 3.1 P3'): how many (0: none)...</summary>
        public int fireflies;
        /// <summary>...their spread (m)...</summary>
        public float fireflySpread = 0.6f;
        /// <summary>...and the centre of the swarm, local to the look.</summary>
        public float[] fireflyAt = Array.Empty<float>();
    }

    /// <summary>An anchor of the set, local to the friend (x right, y up, z to the back, as in Friend.cs).</summary>
    [Serializable]
    public sealed class CampAnchorDef
    {
        /// <summary>Position.</summary>
        public float[] at = Array.Empty<float>();
        /// <summary>Tilt of a drawing, degrees.</summary>
        public float tilt;
    }

    /// <summary>The small pickups (§ 5 rule 3) and the item on the golem's shoulder.</summary>
    [Serializable]
    public sealed class CampPickupView
    {
        /// <summary>Fireflies of the ring over the item, its spread (m) and its height over the floor (m).</summary>
        public int fireflies = 4;
        /// <summary>Spread of the ring (m).</summary>
        public float fireflySpread = 0.6f;
        /// <summary>Height of the ring over the floor (m).</summary>
        public float fireflyHeight = 1f;
        /// <summary>How far to each side it can be picked from (m), and its depth (z; negative: in front of the golem).</summary>
        public float reach = 0.5f;
        /// <summary>Depth of the item (z).</summary>
        public float z = -0.7f;
        /// <summary>Prompt verb, sound and volume of picking it up.</summary>
        public string verb = "coger";
        /// <summary>Sound.</summary>
        public string sound = "altar_pickup";
        /// <summary>Volume.</summary>
        public float volume = 0.5f;
        /// <summary>Where the carried item rides, local to the golem's visual (feet at 0, x forward), and its scale.</summary>
        public float[] shoulder = Array.Empty<float>();
        /// <summary>Scale of the carried item.</summary>
        public float shoulderScale = 1f;
    }

    /// <summary>The chime's sound (campamento.json "chime").</summary>
    [Serializable]
    public sealed class CampChimeView
    {
        /// <summary>Sound, volume, how near the golem's centre passes (m, along x) and the least time between two.</summary>
        public string sound = "chime_stones";
        /// <summary>Volume.</summary>
        public float volume = 0.3f;
        /// <summary>Radius (m).</summary>
        public float radius = 1.6f;
        /// <summary>Cooldown (s).</summary>
        public float cooldown = 5f;
    }

    /// <summary>campamento.json as the view reads it (the rules read the same file as <see cref="CampConfig"/>).</summary>
    [Serializable]
    public sealed class CampView
    {
        /// <summary>Seconds a new thing takes to appear, its sound and volume.</summary>
        public float appearSeconds = 0.3f;
        /// <summary>Sound of a new thing.</summary>
        public string appearSound = "altar_pickup";
        /// <summary>Its volume.</summary>
        public float appearVolume = 0.35f;
        /// <summary>Entries whose id starts so: the friend puts his hand on the golem's chest (§ 3.2).</summary>
        public string reachEntryPrefix = "recuerdo-";
        /// <summary>Lowest glow of a pulsing piece, as a share of its full glow.</summary>
        public float pulseFloor = 0.35f;
        /// <summary>Ramps.</summary>
        public CampMatDef[] materials = Array.Empty<CampMatDef>();
        /// <summary>Looks.</summary>
        public CampLookDef[] looks = Array.Empty<CampLookDef>();
        /// <summary>Anchors of the jars, the drawings and the requests' sites, in the order of the rules' lists.</summary>
        public CampAnchorDef[] jars = Array.Empty<CampAnchorDef>(), drawings = Array.Empty<CampAnchorDef>(), requests = Array.Empty<CampAnchorDef>();
        /// <summary>Pickups and the shoulder.</summary>
        public CampPickupView pickup = new();
        /// <summary>Where a lent thing hangs when it is back with the friend: local to his hips (Friend's "Hips"; z &lt; 0 is
        /// the camera side, where his satchel rides: on the far side the canteen was hidden by his body).</summary>
        public float[] belt = Array.Empty<float>();
        /// <summary>The camp's own warm light (design/arte/luz-zonas.md, "Luz local"): the fire lifts the Grieta's exposure
        /// round the camp so its small things read; null or no radius: none.</summary>
        public LightPoolDef light;
        /// <summary>The chime of glowing stones (mundo-vivo.md C.1, C3): its sound when the golem passes close.</summary>
        public CampChimeView chime = new();

        /// <summary>A look by name, or null.</summary>
        public CampLookDef Look(string name) => Array.Find(looks, l => l.name == name);

        /// <summary>(x, y, z) of a float array, zero where missing.</summary>
        public static Vector3 V3(float[] a) => new(a != null && a.Length > 0 ? a[0] : 0f, a != null && a.Length > 1 ? a[1] : 0f, a != null && a.Length > 2 ? a[2] : 0f);
    }

    /// <summary>Glow that beats: with the golem's core (<see cref="core"/>) or on its own slow clock.</summary>
    public sealed class CampPulse : MonoBehaviour
    {
        static Nucleo.Rendering.PulseDef OwnDef => Nucleo.Rendering.Pulses.Def("campGlow");

        /// <summary>Material to drive (an instance of its own), its property and the full value.</summary>
        public Material mat; public string prop = "_Emission"; public Color full; public float fullF;
        /// <summary>Lowest share of the full glow; true: follows the golem's core.</summary>
        public float floor = 0.35f; public bool core = true;

        void Update()
        {
            if (mat == null) return;
            var g = ZoneGame.Current;
            // with the core: its double beat; on its own: a slow uneven breath at its own rate (pulsos-propios)
            float beat = core && g != null ? g.CoreBeat : 1f - Nucleo.Rendering.Pulses.Breath(Time.timeSinceLevelLoad, Nucleo.Rendering.Pulses.Instance(transform.position, OwnDef), OwnDef);
            float k = Mathf.Lerp(floor, 1f, beat);
            if (prop == "_Emission") mat.SetColor(prop, full * k); else mat.SetFloat(prop, fullF * k);
        }
    }

    /// <summary>A gentle sway round the base (a sprout).</summary>
    public sealed class CampSway : MonoBehaviour
    {
        /// <summary>Degrees.</summary>
        public float degrees = 5f;
        Quaternion rest; float seed;
        void Start() { rest = transform.localRotation; seed = transform.position.x * 1.7f; }
        // wind in gusts (pulsos-propios): a lull, a lean, a shiver while the gust lasts; each sprout at its own rate
        void Update()
        {
            var d = Nucleo.Rendering.Pulses.Def("sprout");
            transform.localRotation = rest * Quaternion.Euler(0f, 0f, Nucleo.Rendering.Pulses.Gust(Time.timeSinceLevelLoad, Nucleo.Rendering.Pulses.Instance(transform.position + Vector3.right * seed, d), d) * degrees);
        }
    }

    /// <summary>Turns a piece in the picture plane so its +y points at the golem: the compass needle that "always points
    /// at the giant" (campamento-y-peticiones.md § 3.1 P4'). It swings there, a little late, like a real needle.</summary>
    public sealed class CampAim : MonoBehaviour
    {
        /// <summary>Degrees per second it can turn at most.</summary>
        public float speed = 240f;
        Quaternion rest; bool started;
        void Start() { rest = transform.localRotation; started = true; }
        void LateUpdate()
        {
            var g = ZoneGame.Current;
            if (!started || g == null || transform.parent == null) return;
            Vector3 d = g.PlayerPosition + Vector3.up * 1.6f - transform.position; // at the chest, where the core is
            if (d.x * d.x + d.y * d.y < 1e-4f) return;
            float want = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            var target = Quaternion.Euler(0f, 0f, want);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, speed * Time.deltaTime);
        }
    }

    /// <summary>A new thing of the camp appears: it grows from nothing in a moment (§ 3.2).</summary>
    public sealed class CampAppear : MonoBehaviour
    {
        /// <summary>Seconds.</summary>
        public float seconds = 0.3f;
        float t; Vector3 full;
        void Awake() { full = transform.localScale; transform.localScale = Vector3.zero; }
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, seconds)); k = k * k * (3f - 2f * k);
            transform.localScale = full * (k + 0.15f * Mathf.Sin(k * Mathf.PI)); // a small overshoot
            if (t >= seconds) { transform.localScale = full; Destroy(this); }
        }
    }

    /// <summary>Builds looks of campamento.json out of the kit's models.</summary>
    public static class CampKit
    {
        static readonly Dictionary<string, Material> cache = new();
        static Material cacheTemplate;

        /// <summary>The material named <paramref name="name"/> (cached per toon template); grey stone if unknown.</summary>
        public static Material Mat(CampView view, RoomKit kit, string name)
        {
            if (cacheTemplate != kit.coat) { cache.Clear(); cacheTemplate = kit.coat; }
            if (cache.TryGetValue(name, out var m) && m != null) return m;
            var d = Array.Find(view.materials, x => x.name == name);
            if (d == null || d.ramp.Length < 4) { Debug.LogWarning($"[Camp] no material '{name}'"); m = HumanKit.Toon(kit.coat, "26232c", "3f3b45", "5f5a5c", "837b75"); }
            else m = HumanKit.Toon(kit.coat, d.ramp[0], d.ramp[1], d.ramp[2], d.ramp[3], string.IsNullOrEmpty(d.emission) ? null : d.emission, d.glow);
            m.SetFloat("_CorruptImmune", 1f);
            cache[name] = m;
            return m;
        }

        /// <summary>Builds look <paramref name="lookName"/> as a child of <paramref name="parent"/> at
        /// <paramref name="local"/>. Null if the look does not exist.</summary>
        public static GameObject Build(CampView view, RoomKit kit, Transform parent, string lookName, Vector3 local)
        {
            var look = view.Look(lookName);
            if (look == null) { Debug.LogWarning($"[Camp] no look '{lookName}'"); return null; }
            var root = new GameObject(lookName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = local;
            foreach (var p in look.pieces)
            {
                int n = Mathf.Max(1, p.ring);
                for (int i = 0; i < n; i++)
                {
                    Vector3 at = CampView.V3(p.at); float yaw = 0f;
                    if (p.ring > 0)
                    {
                        float a = (i + 0.37f * (i % 2)) / n * Mathf.PI * 2f; // a little uneven: laid by hand
                        at += new Vector3(Mathf.Cos(a) * (p.ringRadius.Length > 0 ? p.ringRadius[0] : 0.3f), 0f, Mathf.Sin(a) * (p.ringRadius.Length > 1 ? p.ringRadius[1] : 0.2f));
                        yaw = i * 67f;
                    }
                    Piece(view, kit, root.transform, p, at, yaw);
                }
            }
            return root;
        }

        static void Piece(CampView view, RoomKit kit, Transform parent, CampPieceDef p, Vector3 at, float extraYaw)
        {
            if (!kit.models.TryGetValue(p.model, out TextAsset asset)) { Debug.LogWarning($"[Camp] no model '{p.model}'"); return; }
            if (!kit.parsed.TryGetValue(p.model, out var parts)) { parts = ObjLoader.Load(asset.text, p.model); kit.parsed[p.model] = parts; }
            Bounds b = parts[0].Mesh.bounds;
            foreach (var part in parts) b.Encapsulate(part.Mesh.bounds);
            // per-axis fit; an axis left at 0 follows the height (or the smallest fitted axis)
            Vector3 want = CampView.V3(p.size), k = Vector3.one;
            float follow = 0f;
            for (int a = 0; a < 3; a++) if (want[a] > 0f && b.size[a] > 1e-4f) { k[a] = want[a] / b.size[a]; follow = follow == 0f ? k[a] : Mathf.Min(follow, k[a]); }
            if (want.y > 0f && b.size.y > 1e-4f) follow = want.y / b.size.y;
            for (int a = 0; a < 3; a++) if (want[a] <= 0f) k[a] = follow > 0f ? follow : 1f;

            var root = new GameObject(p.model);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = at;
            root.transform.localRotation = Quaternion.Euler(CampView.V3(p.rot)) * Quaternion.Euler(0f, extraYaw, 0f);
            // a pulsing piece gets its own instances of the glowing ramps, so its beat drives nothing else
            var pulsing = new Dictionary<Material, Material>();
            foreach (var part in parts)
            {
                var go = new GameObject(part.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.localScale = k;
                go.transform.localPosition = Vector3.Scale(new Vector3(-b.center.x, -b.min.y, -b.center.z), k);
                go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                var mats = new Material[part.Materials.Count];
                for (int m = 0; m < mats.Length; m++)
                {
                    string name = p.mat;
                    foreach (var pair in p.mats) { int eq = pair.IndexOf('='); if (eq > 0 && pair.Substring(0, eq) == part.Materials[m]) name = pair.Substring(eq + 1); }
                    var src = Mat(view, kit, name);
                    if (p.pulse && src.GetColor("_Emission").maxColorComponent > 0.01f)
                    {
                        if (!pulsing.TryGetValue(src, out var inst)) pulsing[src] = inst = new Material(src);
                        src = inst;
                    }
                    mats[m] = src;
                }
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var inst in pulsing.Values)
            {
                var cp = root.AddComponent<CampPulse>();
                cp.mat = inst; cp.full = inst.GetColor("_Emission"); cp.floor = view.pulseFloor;
            }
            if (p.sway > 0f) root.AddComponent<CampSway>().degrees = p.sway;
            if (p.aim) root.AddComponent<CampAim>();
            if (!string.IsNullOrEmpty(p.halo) && kit.shaft != null)
            {
                // its light (luces-emisor): the piece's own shape grown in the camp's flat steps, just behind it (no disc);
                // haloRadius (m) scales the steps against the 0.5 m they are written for
                var def = EmitterLight.Def("camp");
                var glow = EmitterLight.Material(kit.shaft, p.halo, def);
                glow.SetFloat("_Intensity", p.haloGlow * def.intensity);
                var h = EmitterLight.GlowUnder(root.transform, glow, def, 0.15f, Mathf.RoundToInt((at.x + at.y * 3f) * 17f), p.haloRadius / CampGlowRadius);
                if (h != null && p.pulse)
                {
                    var hp = h.AddComponent<CampPulse>();
                    hp.mat = glow; hp.prop = "_Intensity"; hp.fullF = p.haloGlow * def.intensity; hp.floor = view.pulseFloor;
                }
            }
        }

        /// <summary>The halo radius (m) the camp's glow steps (luz-zonas.json "camp") are written for.</summary>
        const float CampGlowRadius = 0.5f;
    }

    /// <summary>The camp's state in the running game: its data, the count of camp conversations of this visit, and the
    /// item riding on the golem's shoulder. Owned by <see cref="ZoneGame"/>.</summary>
    public sealed class CampDirector
    {
        /// <summary>The rules' data.</summary>
        public CampConfig Config { get; private set; } = new();
        /// <summary>The view's data.</summary>
        public CampView View { get; private set; } = new();
        /// <summary>Paced entries said in this visit (campamento-y-peticiones.md § 5 rule 6).</summary>
        public int Paced { get; private set; }
        /// <summary>Goes up whenever the friend has said something: the set refreshes.</summary>
        public int Version { get; private set; }

        GameObject carried; string carriedKeys = "";

        /// <summary>Reads campamento.json.</summary>
        public void Load(string json)
        {
            Config = CampConfig.FromJson(json);
            View = new CampView();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, View);
            View.pickup ??= new CampPickupView();
        }

        /// <summary>A room was entered: a new visit.</summary>
        public void OnRoom() => Paced = 0;

        /// <summary>The friend finished saying <paramref name="e"/>.</summary>
        public void OnSaid(DialogueEntry e) { if (e.paced) Paced++; Version++; }

        /// <summary>True if a dialogue entry gives <paramref name="key"/> without text on screen.</summary>
        public bool Silent(string key) => Array.IndexOf(Config.silentKeys, key) >= 0;

        /// <summary>What the camp shows now.</summary>
        public CampStage Stage(GameState state) => Camp.Stage(state, Config);

        /// <summary>Puts on the golem's shoulder what it carries (picked up, not delivered): the only "list" there is
        /// (§ 5 rule 3). Cheap when nothing changed.</summary>
        public void RefreshCarried(GameState state, RoomKit kit, Transform giantVisual)
        {
            if (giantVisual == null || kit == null) return;
            string keys = "";
            foreach (var r in Config.requests) if (Camp.CarriedKey(state, r) is { } k) keys += k + ",";
            if (keys == carriedKeys && (carried != null || keys == "")) return;
            carriedKeys = keys;
            if (carried != null) UnityEngine.Object.Destroy(carried);
            carried = null;
            if (keys == "") return;
            carried = new GameObject("Carried");
            carried.transform.SetParent(giantVisual, false);
            carried.transform.localPosition = CampView.V3(View.pickup.shoulder);
            carried.transform.localScale = Vector3.one * View.pickup.shoulderScale;
            int n = 0;
            // on the shoulder a thing may look other than lying in the world ("shoulder:AGUA_LIMPIA": the full canteen)
            foreach (var key in keys.Split(',', StringSplitOptions.RemoveEmptyEntries))
                CampKit.Build(View, kit, carried.transform, View.Look("shoulder:" + key) != null ? "shoulder:" + key : "item:" + key, new Vector3(-0.28f * n++, 0f, 0f));
        }
    }

    /// <summary>A small thing lying in a room that the golem picks up by hand (RoomDef.pickups;
    /// campamento-y-peticiones.md § 4 and § 5): the friend's requests. It glows on its own and a ring of fireflies
    /// turns over it; prompt "coger"; taking it makes a small sound, with no text and no panel.</summary>
    public sealed class PickupEntity : RoomEntity
    {
        /// <summary>Its data (set before Init).</summary>
        public PickupDef Def;
        GameObject item, swarm;
        CampPickupView view;

        /// <inheritdoc/>
        public override float Reach => view != null ? view.reach : 0.5f;

        /// <inheritdoc/>
        protected override void Build()
        {
            var camp = ZoneGame.Current != null ? ZoneGame.Current.Camp : null;
            if (camp == null || Def == null || !Camp.PickupAvailable(state, Def.key, Def.needKeys)) { gameObject.SetActive(false); return; }
            view = camp.View.pickup;
            item = CampKit.Build(camp.View, kit, transform, "item:" + Def.key, new Vector3(0f, -Cells.height * 0.5f, view.z));
            swarm = room.AddFireflyCluster(new Vector3(Cells.center.x, Cells.yMin + view.fireflyHeight, view.z), view.fireflies, view.fireflySpread);
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (item == null) return;
            string verb = string.IsNullOrEmpty(Def.verb) ? view.verb : Def.verb;
            if (!game.InteractPressed()) { game.Prompt(WorldBounds.center + Vector3.up * 1.3f, Loc.Or("hud.verb." + verb, verb)); return; }
            state.Give(Def.key);
            Nucleo.Audio.NucleoAudio.Current?.Play(view.sound, transform.position, view.volume);
            Destroy(item); item = null;
            if (swarm != null) Destroy(swarm);
            gameObject.SetActive(false);
            game.PickedUp(Def.key, transform.position);
        }
    }
}
