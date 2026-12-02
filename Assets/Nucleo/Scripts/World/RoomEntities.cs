using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>Base of every gameplay object built from a grid cell group (design/progresion-y-mapa.md, legend in
    /// tools/design/salas_grieta.py). Persistent changes are stored as flags in the <see cref="GameState"/>.</summary>
    public abstract class RoomEntity : MonoBehaviour
    {
        /// <summary>Owning room.</summary>
        protected RoomView room;
        /// <summary>Shared materials.</summary>
        protected RoomKit kit;
        /// <summary>Persistent id ("G1:c:37,4").</summary>
        public string Id { get; private set; }
        /// <summary>Grid character.</summary>
        public char Kind { get; private set; }
        /// <summary>Cells covered (room space).</summary>
        public Rect Cells { get; private set; }
        /// <summary>The zone game state.</summary>
        protected GameState state;

        /// <summary>World-space bounds of the cells.</summary>
        public Bounds WorldBounds
        {
            get
            {
                var c = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.center.y, 0f));
                return new Bounds(c, new Vector3(Cells.width, Cells.height, 3f));
            }
        }

        /// <summary>Sets up the entity.</summary>
        public void Init(RoomView r, RoomKit k, string id, char kind, Rect cells, GameState s)
        {
            room = r; kit = k; Id = id; Kind = kind; Cells = cells; state = s;
            Build();
        }

        /// <summary>Builds visuals and colliders from the current state.</summary>
        protected abstract void Build();

        /// <summary>Called every frame the player's body overlaps the entity.</summary>
        public virtual void OnPlayerOverlap(ZoneGame game) { }
        /// <summary>Called on every purifying slam.</summary>
        public virtual void OnPurify(ZoneGame game, Vector3 at, float radius, float charge) { }

        /// <summary>A child mesh object.</summary>
        protected GameObject Mesh(string name, Mesh mesh, Material mat, Vector3 local, Quaternion rot = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            go.transform.localRotation = rot == default ? Quaternion.identity : rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Scatters crystal spikes over the cells (corruption look).</summary>
        protected void Crystals(Material m, int perCell, float size)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(Cells.width * Cells.height * perCell * 0.5f));
            int s = Id.GetHashCode();
            for (int i = 0; i < n; i++)
            {
                var local = new Vector3((Mathf.Abs(ProcMesh.Hash(i, 1, 0, s)) - 0.5f) * Cells.width, (Mathf.Abs(ProcMesh.Hash(i, 2, 0, s)) - 0.5f) * Cells.height, ProcMesh.Hash(i, 3, 0, s) * 1.2f);
                var rot = Quaternion.Euler(ProcMesh.Hash(i, 4, 0, s) * 70f, i * 37f, ProcMesh.Hash(i, 5, 0, s) * 70f);
                Mesh("Crystal", ProcMesh.Spike(s + i, size * (0.6f + 0.8f * Mathf.Abs(ProcMesh.Hash(i, 6, 0, s))), size * 0.3f), m, local, rot);
            }
        }

        float resistT = -1f;
        readonly System.Collections.Generic.Dictionary<Transform, Vector3> restPos = new();

        /// <summary>Wordless feedback that something resisted: a short shudder (and, later, a dull sound).</summary>
        protected void Resist()
        {
            if (resistT < 0f) { restPos.Clear(); foreach (Transform c in transform) if (c.GetComponent<BoxCollider>() == null) restPos[c] = c.localPosition; }
            resistT = Time.time; ZoneGame.Current?.Shake(0.05f);
            Nucleo.Audio.NucleoAudio.Current?.Play("resist", transform.position, 0.8f);
        }

        /// <summary>Applies the shudder around each child's resting position.</summary>
        protected virtual void LateUpdate()
        {
            if (resistT < 0f) return;
            float k = Time.time - resistT;
            float off = k < 0.35f ? Mathf.Sin(k * 90f) * 0.06f * (1f - k / 0.35f) : 0f;
            foreach (var kv in restPos) if (kv.Key != null) kv.Key.localPosition = kv.Value + new Vector3(off, 0f, 0f);
            if (k >= 0.35f) resistT = -1f;
        }

        /// <summary>Flies chunks out of the cells and hides the entity.</summary>
        protected void Shatter(Material m, int facing)
        {
            var b = WorldBounds;
            Nucleo.Audio.NucleoAudio.Current?.Play("wall_break", b.center);
            ZoneGame.Current?.Fx.Play("wall-break", new Vector3(b.center.x, b.min.y, 0f), 1f, facing < 0);
            for (int i = 0; i < 12; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.GetComponent<MeshRenderer>().sharedMaterial = m;
                c.transform.position = new Vector3(b.center.x + ProcMesh.Hash(i, 1, 0, 9) * b.extents.x, b.min.y + (i / 12f) * b.size.y, 0.2f);
                c.transform.localScale = Vector3.one * (0.25f + 0.25f * Mathf.Abs(ProcMesh.Hash(i, 2, 0, 9)));
                c.AddComponent<Chunk>().velocity = new Vector3(facing * (3f + 4f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, 9))), 2f + 5f * Mathf.Abs(ProcMesh.Hash(i, 4, 0, 9)), ProcMesh.Hash(i, 5, 0, 9));
            }
            gameObject.SetActive(false);
        }
    }

    /// <summary>'c' crust (PURIFICAR) and 'D' deep corruption (CARGA): solid until a strong enough wave reaches it.</summary>
    public sealed class CrustEntity : RoomEntity
    {
        float dissolveAt = -1f;
        bool Deep => Kind == 'D' || Kind == 'n';

        /// <inheritdoc/>
        protected override void Build()
        {
            if (state.Flag(Id)) { gameObject.SetActive(false); return; }
            RoomView.SolidBox(transform, Cells);
            // A growth, not an egg: a dark lumpy mass of several blobs with veins (the shader) and a few
            // crystals pushing out of it.
            int s = Id.GetHashCode();
            int nx = Mathf.Max(1, Mathf.RoundToInt(Cells.width / 1.4f)), ny = Mathf.Max(1, Mathf.RoundToInt(Cells.height / 1.4f));
            float sx = Cells.width / nx, sy = Cells.height / ny;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    float r = Mathf.Abs(ProcMesh.Hash(i, j, 7, s));
                    var size = new Vector3(sx * (1.45f + 0.4f * r), sy * (1.4f + 0.35f * r), 2.2f + 0.6f * r);
                    var at = new Vector3((i + 0.5f) * sx - Cells.width / 2f + ProcMesh.Hash(i, j, 8, s) * 0.2f, (j + 0.5f) * sy - Cells.height / 2f, ProcMesh.Hash(i, j, 9, s) * 0.3f);
                    Mesh("Lump", ProcMesh.Rock(s + i * 31 + j, size, 1, 0.3f), Deep ? kit.deep : kit.crust, at);
                }
            Crystals(kit.crustGem, 1, Deep ? 0.75f : 0.5f); // a few small shards, not a gem pile: the crust reads by its veins
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (dissolveAt > 0f) return;
            var b = WorldBounds;
            float d = Vector3.Distance(b.ClosestPoint(at), at);
            if (d > radius) return;
            if (Kind == 'n' && !state.Has("LANZAR")) { Resist(); return; } // only the thrown stone reaches it
            if (Kind == 'D' && !state.Has("CARGA")) { Resist(); return; } // no words: it just shudders
            dissolveAt = Time.time - game.WaveTau * Mathf.Log(Mathf.Max(0.001f, 1f - d / radius));
            fxDone = false;
        }

        bool fxDone = true;
        MaterialPropertyBlock block;

        /// <summary>Colours of the planet's light freed by purification (pale cyan mostly, a little amber).</summary>
        public static readonly Color[] CleanseMotes =
        {
            NucleoPalette.Hex("e8fff8"), NucleoPalette.Hex("9fe0cf"), NucleoPalette.Hex("4fd0c4"), NucleoPalette.Hex("9fe0cf"), NucleoPalette.Hex("f2d27a"),
        };

        void Update()
        {
            if (dissolveAt < 0f || Time.time < dissolveAt) return;
            if (!fxDone)
            {
                // Cleansing, not an explosion: the planet's light shows through the cracks, the growth crumbles away
                // and small motes of light rise from where it was (as many as the crust is big).
                fxDone = true; var b = WorldBounds;
                Nucleo.Audio.NucleoAudio.Current?.Play("crust_dissolve", b.center, 0.8f);
                ZoneGame.Current?.Fx.Motes(b, Mathf.RoundToInt(Cells.width * Cells.height * 4f), CleanseMotes, -1.2f, Id.GetHashCode());
                block ??= new MaterialPropertyBlock();
            }
            float k = Mathf.Clamp01((Time.time - dissolveAt) / 0.6f);
            block.SetFloat("_CrackGlow", 1f);
            block.SetColor("_CrackColor", Color.Lerp(NucleoPalette.Hex("9fe0cf"), NucleoPalette.Hex("e8fff8"), k));
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block);
            float shrink = Mathf.Clamp01((k - 0.25f) / 0.75f); // the cracks light up first, then it crumbles
            foreach (Transform c in transform) c.localScale = Vector3.one * (1f - shrink * shrink);
            if (k >= 1f) { state.SetFlag(Id); gameObject.SetActive(false); }
        }
    }

    /// <summary>'F' reinforced wall (FUERZA ram only) and 'k' cracked wall (punch or ram).</summary>
    public sealed class BreakEntity : RoomEntity, IPunchable, IRammable
    {
        /// <inheritdoc/>
        protected override void Build()
        {
            if (state.Flag(Id)) { gameObject.SetActive(false); return; }
            RoomView.SolidBox(transform, Cells);
            var m = Kind == 'F' ? kit.reinforced : kit.cracked;
            int s = Id.GetHashCode();
            Mesh("Slab", ProcMesh.Rock(s, new Vector3(Cells.width + 0.35f, Cells.height + 0.15f, 2.8f), 2, 0.08f, 0.25f), m, Vector3.zero);
            for (int i = 0; i < 3; i++)
                Mesh("Stone", ProcMesh.Rock(s + 5 + i, new Vector3(0.5f, 0.4f, 0.6f), 1, 0.15f), m,
                    new Vector3((i - 1) * Cells.width * 0.45f, -Cells.height / 2f + 0.2f, -1.3f + 0.2f * i));
        }

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing)
        {
            if (Kind == 'F') { Resist(); return true; }
            state.SetFlag(Id); Shatter(kit.cracked, facing); return true;
        }

        /// <inheritdoc/>
        public bool OnRammed(int facing) { state.SetFlag(Id); Shatter(Kind == 'F' ? kit.reinforced : kit.cracked, facing); return true; }
    }

    /// <summary>'w' murky water (AGUA, another zone): solid for now.</summary>
    public sealed class WaterEntity : RoomEntity
    {
        /// <inheritdoc/>
        protected override void Build()
        {
            RoomView.SolidBox(transform, Cells);
            Mesh("Water", ProcMesh.Rock(Id.GetHashCode(), new Vector3(Cells.width, Cells.height, 2.8f), 0, 0.02f), kit.water, Vector3.zero);
        }
    }

    /// <summary>'M' a stone hatch in a floor: a purifying slam on top makes it give way — a one-way shortcut down
    /// (G8 → G2). Both sides share one flag, so from below it shows open once opened from above.</summary>
    public sealed class MechanismEntity : RoomEntity
    {
        float openT = -1f;

        /// <summary>Shared flag for both sides of the shortcut.</summary>
        public string SharedId => "mech:G2-G8";
        /// <summary>True once opened.</summary>
        public bool Open => state.Flag(SharedId);

        /// <inheritdoc/>
        protected override void Build()
        {
            if (Open) { gameObject.SetActive(false); return; }
            RoomView.SolidBox(transform, Cells);
            Mesh("Slab", ProcMesh.Rock(Id.GetHashCode(), new Vector3(Cells.width + 0.2f, Cells.height + 0.2f, 2.8f), 0, 0.05f), kit.glyph, Vector3.zero);
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (Open || openT >= 0f) return;
            if (Vector3.Distance(WorldBounds.ClosestPoint(at), at) > Mathf.Min(radius, 2.5f)) return;
            openT = Time.time;
        }

        void Update()
        {
            if (openT < 0f) return;
            float k = Mathf.Clamp01((Time.time - openT) / 0.4f);
            foreach (Transform c in transform) if (c.GetComponent<BoxCollider>() == null) c.localPosition = new Vector3(0, -k * Cells.height * 2f, 0);
            if (k >= 1f) { state.SetFlag(SharedId); gameObject.SetActive(false); }
        }
    }

    /// <summary>'A' the friend's camp: he waits here; press interact (E) nearby to talk.</summary>
    public sealed class FriendEntity : RoomEntity
    {
        Friend friend;

        /// <inheritdoc/>
        protected override void Build()
        {
            friend = new GameObject("Friend").AddComponent<Friend>();
            friend.transform.SetParent(transform, false);
            friend.transform.localPosition = new Vector3(0, -Cells.height * 0.5f, 0.6f);
            friend.Build(kit.coat, kit.skin, kit.scarf);
        }

        void Update() { if (ZoneGame.Current != null) friend.LookAt = ZoneGame.Current.PlayerPosition; }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (game.TryTalk()) return;
            game.Prompt(WorldBounds.center + Vector3.up * 2.8f, "hablar");
        }
    }

    /// <summary>'K' altar: gives the room's keys once. In a boss room it appears after the boss falls. An ability it gives
    /// is not an orb but a relic resting over it (<see cref="AbilityRelic"/>, spawned by <see cref="ZoneGame"/>), granted only
    /// when the golem touches the relic; the rest (fragments, vetas, memories) is given on touching the altar.</summary>
    public sealed class AltarEntity : RoomEntity
    {
        GameObject orb;

        /// <summary>World point where an ability's relic rests, over the pedestal.</summary>
        public Vector3 RelicPoint => WorldBounds.center + new Vector3(0f, 1.1f, -0.2f);

        /// <inheritdoc/>
        protected override void Build()
        {
            Mesh("Pedestal", ProcMesh.Rock(Id.GetHashCode(), new Vector3(1.4f, 1.0f, 1.2f), 1, 0.1f), kit.rock, new Vector3(0, -0.1f, 0.4f));
            var abilities = ZoneGame.Current != null ? ZoneGame.Current.Abilities : null;
            bool givesAbility = abilities != null && room.Def.gives != null && System.Array.Exists(room.Def.gives, abilities.IsAbility);
            if (!state.Flag(Id) && !givesAbility) orb = Mesh("Orb", ProcMesh.Rock(Id.GetHashCode() + 1, new Vector3(0.5f, 0.6f, 0.5f), 1, 0.05f), kit.altar, new Vector3(0, 0.8f, 0.4f));
            if (room.Def.boss && !state.Flag(room.Def.id + ":boss")) gameObject.SetActive(false);
        }

        void Update() { if (orb != null) orb.transform.localPosition = new Vector3(0, 0.8f + Mathf.Sin(Time.time * 2f) * 0.08f, 0.4f); }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (state.Flag(Id)) return;
            state.SetFlag(Id);
            if (orb != null) Destroy(orb);
            game.GiveRoomKeys(room.Def);
        }
    }

    /// <summary>'N' a big corruption node: purifying it (a slam with some charge) gives the room's keys. A tall, thin group
    /// of cells (G6) is the Mother Root: an ancient root of the planet coming down out of the ceiling into the floor,
    /// strangled by a crust of corruption with a magenta core pulsing through its cracks and dead grey vines around it.
    /// Any other group (B6) is the Mycelium Heart: a colony of giant ancient mushrooms rising out of the floor on a mat of
    /// mycelium, grey and drooping, strangled by the same crust. Either is solid (the giant bumps into it) until
    /// purified; then the crust crumbles into motes of light, a pulse of light runs up it, and it stays healthy as scenery
    /// the giant walks in front of (the root: warm wood, moss, living vines; the heart: glowing caps, drifting spores).</summary>
    public sealed class NodeEntity : RoomEntity
    {
        GameObject crust, solid;
        Material coreMat, crustMat;
        readonly System.Collections.Generic.List<(Renderer r, float y)> trunk = new();
        MaterialPropertyBlock block;
        float healT = -1f, dyingT, sporeT;
        GameObject dying;
        bool healedNow;

        bool Root => Cells.height >= 4f && Cells.height >= Cells.width * 2f;

        /// <summary>True once purified (or, in an older save, when its keys are already held).</summary>
        public bool IsHealed => Healed;

        /// <summary>World point where the ability's relic rests once it has come out of the healed node: in front of it,
        /// at the golem's chest height.</summary>
        public Vector3 RelicPoint => new(WorldBounds.center.x, WorldBounds.min.y + 1.5f, -0.6f);

        // Where the relic comes out of: inside the node, low on the trunk.
        Vector3 RelicSource => new(WorldBounds.center.x, WorldBounds.min.y + (Root ? 2.6f : 0.6f), 0.2f);
        // Healed if its flag is set, or (an older save) the keys it gives are already owned.
        bool Healed => state.Flag(Id) || (room.Def.gives is { Length: > 0 } g && System.Array.TrueForAll(g, state.Has));

        /// <summary>Spores drifting up from the healed heart: pale teal bioluminescence and a little pollen gold.</summary>
        static readonly Color[] Spores =
        {
            NucleoPalette.Hex("e8fff8"), NucleoPalette.Hex("9fe0cf"), NucleoPalette.Hex("4fd0c4"), NucleoPalette.Hex("a6eedf"), NucleoPalette.Hex("f2d27a"),
        };

        /// <inheritdoc/>
        protected override void Build()
        {
            if (Root) BuildRoot(Healed);
            else BuildHeart(Healed);
        }

        // The Mycelium Heart, sized to its cells (designed on 5 x 5): one great mushroom and four smaller ones around it,
        // all standing on the floor (the bottom of the cells) and tied into it by mycelium threads.
        void BuildHeart(bool healed)
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            trunk.Clear(); crust = null; solid = null; healedNow = healed;
            int s = Id.GetHashCode();
            float w = Cells.width, h = Cells.height, bottom = -h * 0.5f, k = Mathf.Min(w / 5f, h / 5f);
            Material stemMat, capMat;
            if (healed) { stemMat = kit.glowMushroom; capMat = kit.mushroomCap; }
            else
            {
                stemMat = new Material(kit.cracked); stemMat.SetFloat("_CrackGlow", 0f);  // dead grey flesh
                capMat = stemMat;
            }
            // (x, stalk height, stalk radius, cap width, cap height, z, droop when dead in degrees)
            var shrooms = new (float x, float sh, float r, float cw, float ch, float z, float droop)[]
            {
                (0.2f, 3.4f, 0.42f, 3.6f, 1.15f, 0.6f, 14f),
                (-1.45f, 2.1f, 0.28f, 1.9f, 0.75f, 0.1f, -22f),
                (1.75f, 1.5f, 0.24f, 1.5f, 0.6f, 0.2f, 26f),
                (-2.2f, 0.7f, 0.16f, 0.8f, 0.35f, -0.5f, -30f),
                (2.45f, 0.55f, 0.14f, 0.7f, 0.3f, -0.3f, 34f),
            };
            for (int i = 0; i < shrooms.Length; i++)
            {
                var m = shrooms[i];
                float x = m.x * k, sh = m.sh * k, r = m.r * k, lean = (healed ? 0.08f : 0.35f) * Mathf.Sign(m.droop) * k;
                var stalk = Mesh("Stalk", Stalk(sh, r, lean, s + i), stemMat, new Vector3(x, bottom - 0.1f, m.z));
                trunk.Add((stalk.GetComponent<Renderer>(), bottom + sh * 0.5f));
                // The cap: domed and level when alive; when dead it hangs limp off the side of the stalk.
                var capPos = new Vector3(x + lean, bottom + sh - 0.05f, m.z);
                var rot = healed ? Quaternion.Euler(0, 0, ProcMesh.Hash(i, 4, 0, s) * 5f) : Quaternion.Euler(0, 0, m.droop);
                var cap = Mesh("Cap", ProcMesh.Rock(s + 10 + i, new Vector3(m.cw * k, m.ch * k, m.cw * k * 0.75f), 1, 0.12f, 0.85f), capMat, capPos, rot);
                trunk.Add((cap.GetComponent<Renderer>(), capPos.y));
                if (healed && m.cw > 1f)
                    for (int j = 0; j < 4; j++) // pale glowing spots on the bigger caps
                        Mesh("Spot", ProcMesh.Rock(s + 30 + i * 4 + j, new Vector3(0.2f, 0.09f, 0.2f) * k, 0, 0.05f), kit.altar,
                            capPos + new Vector3((j - 1.5f) * m.cw * k * 0.2f, m.ch * k * 0.42f - Mathf.Abs(j - 1.5f) * 0.08f * k, (j % 2 == 0 ? -0.25f : 0.25f) * m.cw * k));
            }
            // Mycelium: threads spreading over the floor away from the colony, and a soft mound it all grows out of.
            Mesh("Mound", ProcMesh.Rock(s + 50, new Vector3(w * 1.05f, 0.6f * k, 2.2f), 1, 0.2f, 0.9f), healed ? kit.moss : stemMat, new Vector3(0f, bottom + 0.05f, 0.5f));
            var threadMat = healed ? kit.glowMushroom : stemMat;
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, len = (1.8f + 1.6f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, s))) * k;
                var t = Mesh("Thread", ProcMesh.Strand(s + 60 + i, len, 0.05f), threadMat,
                    new Vector3(side * w * (0.25f + 0.08f * (i / 2)), bottom + 0.06f, -0.6f + 0.45f * (i / 2)),
                    Quaternion.Euler(ProcMesh.Hash(i, 5, 0, s) * 20f, 0f, -side * (84f + 4f * ProcMesh.Hash(i, 6, 0, s))));
                trunk.Add((t.GetComponent<Renderer>(), bottom));
            }
            if (healed) return;
            // The strangling crust: lumps gripping the stalks and smothering the mound, a magenta seam pulsing up the
            // great stalk between them, shards jutting out.
            solid = RoomView.SolidBox(transform, Cells);
            crust = new GameObject("Corruption");
            crust.transform.SetParent(transform, false);
            crustMat = new Material(kit.crust);
            crustMat.SetColor("_CrackColor", NucleoPalette.Hex("9c3c9e")); crustMat.SetFloat("_MossAmount", 0.04f);
            coreMat = new Material(kit.crustGem);
            float seamTop = bottom + shrooms[0].sh * k * 0.9f, sx = shrooms[0].x * k;
            var seam = new System.Collections.Generic.List<Vector3>(); var seamT = new System.Collections.Generic.List<int>();
            int sn = Mathf.CeilToInt((seamTop - bottom) / 0.3f);
            for (int i = 0; i <= sn; i++)
            {
                float y = bottom + (seamTop - bottom) * i / sn, x = sx + ProcMesh.Hash(i, 9, 0, s) * 0.18f, hw = 0.07f + 0.05f * Mathf.Abs(ProcMesh.Hash(i, 10, 0, s));
                seam.Add(new Vector3(x - hw, y, 0f)); seam.Add(new Vector3(x + hw, y, 0f));
                if (i > 0) { int q = i * 2; seamT.AddRange(new[] { q - 2, q, q - 1, q - 1, q, q + 1 }); }
            }
            var core = Mesh("Core", ProcMesh.Flat(seam, seamT, "Seam"), coreMat, new Vector3(0f, 0f, 0.05f));
            core.transform.SetParent(crust.transform, true);
            const int clumps = 10;
            for (int j = 0; j < clumps; j++)
            {
                var m = shrooms[j % 3];
                float x = m.x * k, sh = m.sh * k;
                float y = bottom + 0.3f + sh * 0.75f * Mathf.Abs(ProcMesh.Hash(j, 11, 0, s)) * (j < 3 ? 0.3f : 1f), side = j % 2 == 0 ? -1f : 1f;
                float big = Mathf.Lerp(1.2f, 0.7f, (y - bottom) / (3.4f * k));
                var size = new Vector3((0.9f + 0.5f * Mathf.Abs(ProcMesh.Hash(j, 12, 0, s))) * big * k, (0.7f + 0.4f * Mathf.Abs(ProcMesh.Hash(j, 13, 0, s))) * big * k, 1.3f * big);
                var go = Mesh("Crust", ProcMesh.Rock(s + 70 + j, size, 1, 0.3f), crustMat, new Vector3(x + side * m.r * k * 1.1f, y, m.z - 0.35f - 0.1f * (j % 3)));
                go.transform.SetParent(crust.transform, true);
                var spike = Mesh("Shard", ProcMesh.Spike(s + 130 + j, (0.5f + 0.4f * Mathf.Abs(ProcMesh.Hash(j, 5, 0, s))) * big * k, 0.11f), kit.crustGem,
                    new Vector3(x + side * (size.x * 0.5f + m.r * k), y + 0.1f, m.z - 0.6f), Quaternion.Euler(0, j * 40f, -side * (40f + 25f * Mathf.Abs(ProcMesh.Hash(j, 15, 0, s)))));
                spike.transform.SetParent(crust.transform, true);
            }
        }

        // A mushroom stalk standing on y = 0: flared foot, slowly tapering, leaning `lean` sideways at the top.
        static Mesh Stalk(float height, float radius, float lean, int s)
        {
            const int sides = 8;
            int rings = Mathf.Max(3, Mathf.CeilToInt(height / 0.3f));
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float k = i / (float)rings, y = height * k;
                float r = radius * (1f + 0.9f * Mathf.Pow(1f - k, 4f) - 0.15f * k) * (1f + 0.05f * ProcMesh.Hash(i, 1, 0, s));
                float cx = lean * k * k;
                for (int j = 0; j < sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    v.Add(new Vector3(cx + Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                }
                if (i == 0) continue;
                for (int j = 0; j < sides; j++)
                {
                    int a0 = (i - 1) * sides + j, a1 = (i - 1) * sides + (j + 1) % sides, b0 = a0 + sides, b1 = a1 + sides;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            }
            return ProcMesh.Flat(v, t, "Stalk");
        }

        // x offset of the trunk's axis at height y (room-local to the entity): a slow S-curve, not a pillar.
        float Axis(float y) => Mathf.Sin(y * 0.45f + 0.6f) * 0.35f;

        void BuildRoot(bool healed)
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            trunk.Clear(); crust = null; solid = null; healedNow = healed;
            int s = Id.GetHashCode();
            float h = Cells.height, bottom = -h * 0.5f, top = h * 0.5f, w = Cells.width;
            Material wood;
            if (healed) { wood = new Material(kit.soil); wood.SetFloat("_MossAmount", 0.3f); } // warm living wood, moss on its upper faces
            else { wood = new Material(kit.cracked); wood.SetFloat("_CrackGlow", 0f); } // dead grey wood
            // Trunk: one continuous lofted root with bark ridges, wide where it grows out of the ceiling and where it
            // roots in the floor; split in a few segments so the healing pulse can run up it.
            const int segs = 5;
            for (int i = 0; i < segs; i++)
            {
                float y0 = bottom - 0.3f + (h + 0.6f) * i / segs, y1 = bottom - 0.3f + (h + 0.6f) * (i + 1) / segs;
                var go = Mesh("Trunk", Loft(y0, y1, s, bottom, h, w), wood, new Vector3(0f, 0f, 1.2f));
                trunk.Add((go.GetComponent<Renderer>(), (y0 + y1) * 0.5f));
            }
            // Roots spreading over the floor and into the ceiling.
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, len = 2.2f + 0.8f * Mathf.Abs(ProcMesh.Hash(i, 2, 0, s));
                bool up = i >= 2;
                var go = Mesh("RootArm", ProcMesh.Rock(s + 20 + i, new Vector3(len, 0.55f, 0.9f), 1, 0.15f, 0.2f), wood,
                    new Vector3(Axis(up ? top : bottom) + side * (w * 0.3f + len * 0.35f), up ? top - 0.1f : bottom + 0.2f, 0.9f + (i == 1 ? 0.8f : 0f)),
                    Quaternion.Euler(0, 0, side * (up ? 12f : -14f)));
                trunk.Add((go.GetComponent<Renderer>(), up ? top : bottom));
            }
            if (healed)
            {
                // Moss on the bulges and living vines falling around the root.
                for (int i = 0; i < 4; i++)
                {
                    float y = bottom + 0.8f + (h - 1.6f) * Mathf.Abs(ProcMesh.Hash(i, 3, 0, s));
                    float side = i % 2 == 0 ? -1f : 1f;
                    Mesh("Moss", ProcMesh.Rock(s + 40 + i, new Vector3(0.6f, 0.3f, 0.4f), 1, 0.2f), kit.moss, new Vector3(Axis(y) + side * w * 0.22f, y, 0.75f));
                }
                Vines(kit.plants, 0.05f, s);
                return;
            }
            Vines(kit.cracked, 0.04f, s);
            // The strangling crust: lumps wrapped around the trunk's lower two thirds, a pulsing magenta core showing
            // through the gaps between them.
            solid = RoomView.SolidBox(transform, Cells);
            crust = new GameObject("Corruption");
            crust.transform.SetParent(transform, false);
            crustMat = new Material(kit.crust);
            crustMat.SetColor("_CrackColor", NucleoPalette.Hex("9c3c9e")); crustMat.SetFloat("_MossAmount", 0.04f); // nothing grows on it
            coreMat = new Material(kit.crustGem);
            float crustTop = bottom + h * 0.75f;
            // The core: a glowing seam zig-zagging down the front of the trunk, half hidden by the crust.
            var seam = new System.Collections.Generic.List<Vector3>(); var seamT = new System.Collections.Generic.List<int>();
            int sn = Mathf.CeilToInt((crustTop - bottom) / 0.3f);
            for (int i = 0; i <= sn; i++)
            {
                float y = bottom + (crustTop - bottom) * i / sn, x = Axis(y) + ProcMesh.Hash(i, 9, 0, s) * 0.35f, hw = 0.07f + 0.05f * Mathf.Abs(ProcMesh.Hash(i, 10, 0, s));
                seam.Add(new Vector3(x - hw, y, 0f)); seam.Add(new Vector3(x + hw, y, 0f));
                if (i > 0) { int q = i * 2; seamT.AddRange(new[] { q - 2, q, q - 1, q - 1, q, q + 1 }); }
            }
            var core = Mesh("Core", ProcMesh.Flat(seam, seamT, "Seam"), coreMat, new Vector3(0f, 0f, -0.05f));
            core.transform.SetParent(crust.transform, true);
            // Crust clumps: uneven, overlapping, gripping the trunk from both sides, thicker near the floor.
            int clumps = 9;
            for (int j = 0; j < clumps; j++)
            {
                float k = j / (float)(clumps - 1), y = Mathf.Lerp(bottom + 0.5f, crustTop - 0.4f, k) + 0.2f * ProcMesh.Hash(j, 11, 0, s);
                float side = j % 2 == 0 ? -1f : 1f, big = Mathf.Lerp(1.25f, 0.7f, k);
                var size = new Vector3((w * 0.5f + 0.4f * Mathf.Abs(ProcMesh.Hash(j, 12, 0, s))) * big, (0.8f + 0.5f * Mathf.Abs(ProcMesh.Hash(j, 13, 0, s))) * big, 1.5f * big);
                var go = Mesh("Crust", ProcMesh.Rock(s + 60 + j, size, 1, 0.3f), crustMat, new Vector3(Axis(y) + side * w * (0.2f + 0.08f * ProcMesh.Hash(j, 14, 0, s)), y, 0.3f - 0.15f * (j % 3)));
                go.transform.SetParent(crust.transform, true);
                var spike = Mesh("Shard", ProcMesh.Spike(s + 120 + j, (0.6f + 0.4f * Mathf.Abs(ProcMesh.Hash(j, 5, 0, s))) * big, 0.12f), kit.crustGem,
                    new Vector3(Axis(y) + side * (size.x * 0.5f + w * 0.15f), y + 0.1f, -0.3f), Quaternion.Euler(0, j * 40f, -side * (40f + 25f * Mathf.Abs(ProcMesh.Hash(j, 15, 0, s)))));
                spike.transform.SetParent(crust.transform, true);
            }
        }

        // A stretch of the trunk between y0 and y1 (entity space): rings of bark ridges around the curving axis.
        Mesh Loft(float y0, float y1, int s, float bottom, float h, float w)
        {
            const int sides = 9;
            int rings = Mathf.Max(2, Mathf.CeilToInt((y1 - y0) / 0.35f));
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float y = Mathf.Lerp(y0, y1, i / (float)rings), k = Mathf.Clamp01((y - bottom) / h);
                float flare = Mathf.Pow(1f - k, 5f) * 1.5f + Mathf.Pow(k, 6f) * 1.1f;
                float rx = w * 0.3f + flare, rz = 0.75f + flare * 0.35f;
                for (int j = 0; j < sides; j++)
                {
                    float a = (j + 0.13f * Mathf.Sin(y * 1.3f)) / sides * Mathf.PI * 2f; // the ridges twist slowly
                    float ridge = 1f + (j % 2 == 0 ? 0.1f : -0.06f) + 0.06f * ProcMesh.Hash(Mathf.RoundToInt(y * 10f), j, 3, s);
                    v.Add(new Vector3(Axis(y) + Mathf.Cos(a) * rx * ridge, y, Mathf.Sin(a) * rz * ridge));
                }
                if (i == 0) continue;
                for (int j = 0; j < sides; j++)
                {
                    int a0 = (i - 1) * sides + j, a1 = (i - 1) * sides + (j + 1) % sides, b0 = a0 + sides, b1 = a1 + sides;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            }
            return ProcMesh.Flat(v, t, "Loft");
        }

        // Hanging vines around the root, from the ceiling (dead and grey, or alive).
        void Vines(Material m, float radius, int s)
        {
            float h = Cells.height, top = h * 0.5f;
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = Axis(top) + side * (Cells.width * 0.5f + 0.3f + 0.5f * (i / 2) + 0.2f * ProcMesh.Hash(i, 6, 0, s));
                float len = h * (0.45f + 0.4f * Mathf.Abs(ProcMesh.Hash(i, 7, 0, s)));
                Mesh("Vine", ProcMesh.Strand(s + 200 + i, len, radius), m, new Vector3(x, top, i < 2 ? -0.6f : 1.0f), Quaternion.Euler(180f, i * 40f, 0f));
            }
        }

        void Update()
        {
            if (coreMat != null && crust != null)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
                coreMat.SetColor("_Emission", NucleoPalette.Hex("d055c9") * (0.35f + 0.65f * p));
                crustMat.SetFloat("_CrackGlow", 0.35f + 0.4f * p);
            }
            if (dying != null)
            {
                dyingT += Time.deltaTime;
                float k = Mathf.Clamp01(dyingT / 0.5f);
                foreach (Transform c in dying.transform) c.localScale = Vector3.one * (1f - k * k);
                if (k >= 1f) { Destroy(dying); dying = null; }
            }
            // The healed heart breathes spores: a few soft motes drifting up off the caps every so often.
            if (healedNow && !Root && ZoneGame.Current != null && (sporeT -= Time.deltaTime) <= 0f)
            {
                sporeT = 0.9f;
                var b = WorldBounds;
                ZoneGame.Current.Fx.Motes(new Bounds(new Vector3(b.center.x, b.center.y + b.extents.y * 0.3f, 0f), new Vector3(b.size.x * 1.2f, b.size.y * 0.6f, 1f)),
                    5, Spores, -0.8f, Id.GetHashCode() + Mathf.FloorToInt(Time.time * 10f));
            }
            if (healT < 0f) return;
            // A pulse of the planet's light runs up the healed root from the floor, then fades.
            healT += Time.deltaTime;
            block ??= new MaterialPropertyBlock();
            float front = -Cells.height * 0.5f + healT * 9f;
            foreach (var (r, y) in trunk)
            {
                if (r == null) continue;
                float d = Mathf.Abs(y - front), g = Mathf.Clamp01(1f - d / 1.6f) + 0.25f * Mathf.Clamp01(1f - healT / 2f);
                block.SetColor("_Emission", NucleoPalette.Hex(Root ? "f5b45c" : "9fe0cf") * (g * (Root ? 0.6f : 0.9f)));
                r.SetPropertyBlock(block);
            }
            if (healT > 2.2f) { foreach (var (r, _) in trunk) if (r != null) r.SetPropertyBlock(null); healT = -1f; }
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (crust == null) return;
            if (Vector3.Distance(WorldBounds.ClosestPoint(at), at) > radius) return;
            if (charge < 0.4f) { Resist(); return; }
            state.SetFlag(Id);
            // The crust lets go: motes of light out of it, the root (or heart) comes back to life, the pulse runs up it.
            var b = WorldBounds;
            var cb = new Bounds(new Vector3(b.center.x, b.min.y + b.size.y * 0.36f, 0f), new Vector3(b.size.x * 1.1f, b.size.y * 0.72f, 1f));
            game.Fx.Motes(cb, 80, CrustEntity.CleanseMotes, -1.2f, Id.GetHashCode());
            Nucleo.Audio.NucleoAudio.Current?.Play("crust_dissolve", b.center, 0.9f);
            dying = crust; dyingT = 0f; // keep the old crust a moment, crumbling (the rebuild clears the children)
            dying.transform.SetParent(transform.parent, true);
            if (Root) BuildRoot(true); else BuildHeart(true);
            healT = 0f;
            // The veins it fed (ceiling and floor around it) clear too, not only what the golem's wave reached.
            game.Cleanse(new Vector3(b.center.x, b.max.y, 0f), b.size.y + 6f);
            game.Cleanse(new Vector3(b.center.x, b.min.y, 0f), b.size.y + 6f);
            game.Shake(0.12f);
            game.GiveRoomKeys(room.Def, RelicPoint, RelicSource);
        }
    }

    /// <summary>'S' a rest altar (design/concepto.md, "Descanso en altares"): a stone cradle the giant fits into. Pressing
    /// up there makes it settle in, collapse into a stone and glow; veins in the floor running out of the altar light up as
    /// it connects with the planet's energy. Saves and heals. The only place where vetas can be changed.</summary>
    public sealed class SaveEntity : RoomEntity
    {
        readonly System.Collections.Generic.List<Transform> veins = new();
        Material veinMat;
        float glow, glowTarget;

        /// <summary>World x where the giant settles.</summary>
        public float SeatX => WorldBounds.center.x;

        /// <inheritdoc/>
        protected override void Build()
        {
            int s = Id.GetHashCode();
            float floor = -Cells.height * 0.5f;
            // The cradle: a low slab and two leaning side stones, carved with a ring of glyph stones behind.
            Mesh("Base", ProcMesh.Rock(s, new Vector3(3.0f, 0.55f, 1.8f), 1, 0.08f, 0.4f), kit.rock, new Vector3(0, floor + 0.15f, 0.4f));
            Mesh("SideL", ProcMesh.Rock(s + 1, new Vector3(0.75f, 1.9f, 1.0f), 1, 0.1f, 0.3f), kit.rock, new Vector3(-1.45f, floor + 0.85f, 0.5f), Quaternion.Euler(0, 0, -12f));
            Mesh("SideR", ProcMesh.Rock(s + 2, new Vector3(0.75f, 1.9f, 1.0f), 1, 0.1f, 0.3f), kit.rock, new Vector3(1.45f, floor + 0.85f, 0.5f), Quaternion.Euler(0, 0, 12f));
            // Standing glyph stones in a half ring behind the cradle (they light up while resting).
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(-150f, -30f, i / 4f) * Mathf.Deg2Rad;
                float h = 0.9f + 0.5f * (1f - Mathf.Abs(i - 2) / 2f) + 0.15f * ProcMesh.Hash(i, 3, 3, s);
                Mesh("Glyph", ProcMesh.Rock(s + 10 + i, new Vector3(0.42f, h, 0.3f), 1, 0.06f, 0.2f), kit.glyph,
                    new Vector3(Mathf.Cos(a) * 2.6f, floor + h * 0.5f - 0.05f, 1.2f - Mathf.Sin(a) * 0.9f), Quaternion.Euler(0, 0, ProcMesh.Hash(i, 4, 3, s) * 6f));
            }
            // Veins of the planet's light running out across the floor (front and back of the play plane).
            veinMat = new Material(kit.save);
            for (int i = 0; i < 6; i++)
            {
                float dir = i % 2 == 0 ? -1f : 1f, len = 2.5f + 2.5f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, s));
                var v = new GameObject("Vein");
                v.transform.SetParent(transform, false);
                v.transform.localPosition = new Vector3(dir * 1.2f, floor + 0.03f, -1.2f + i * 0.45f);
                v.transform.localRotation = Quaternion.Euler(0, dir * (8f + i * 5f), 0);
                v.transform.localScale = new Vector3(dir, 1, 1);
                v.AddComponent<MeshFilter>().sharedMesh = VeinMesh(len, s + i);
                v.AddComponent<MeshRenderer>().sharedMaterial = veinMat;
                veins.Add(v.transform);
            }
            SetGlow(0.08f);
        }

        // A thin zig-zag strip lying on the floor (x along the vein).
        static Mesh VeinMesh(float len, int seed)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            int n = Mathf.Max(3, (int)(len * 2f));
            for (int i = 0; i <= n; i++)
            {
                float x = len * i / n, z = ProcMesh.Hash(i, 1, 0, seed) * 0.18f, w = 0.07f * (1f - 0.7f * i / n);
                v.Add(new Vector3(x, 0, z - w)); v.Add(new Vector3(x, 0, z + w));
                if (i > 0) { int b = i * 2; t.AddRange(new[] { b - 2, b - 1, b, b - 1, b + 1, b }); }
            }
            return ProcMesh.Flat(v, t, "Vein");
        }

        void SetGlow(float g)
        {
            glow = g;
            veinMat.SetColor("_Emission", NucleoPalette.Hex("4fd0c4") * (0.15f + 1.4f * g));
        }

        /// <summary>The giant settled in (true) or left (false).</summary>
        public void SetResting(bool on) => glowTarget = on ? 1f : 0.08f;

        void Update()
        {
            float g = Mathf.MoveTowards(glow, glowTarget, Time.deltaTime * (glowTarget > glow ? 0.8f : 1.5f));
            float pulse = glowTarget > 0.5f ? 0.85f + 0.15f * Mathf.Sin(Time.time * 2.4f) : 1f;
            SetGlow(g * pulse);
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (game.TryRest(this, room.Def.id, new Vector2(Cells.center.x, Cells.yMin))) return;
            game.Prompt(WorldBounds.center + Vector3.up * 2.6f, "descansar");
        }
    }

    /// <summary>'X' corrupted thorns: hurt on touch. A bed of corrupt growth at the bottom of the cells with dense rows
    /// of sharp thorn crystals standing up out of it (several depth rows, leaning a little), the taller ones with a
    /// faintly lit tip: the whole width of the cells bristles, so what hurts is what is drawn. One combined mesh per
    /// material (three draw calls per pit).</summary>
    public sealed class ThornEntity : RoomEntity
    {
        /// <summary>Height over the cells' top the tallest tips reach; the hurt line sits a little under the top.</summary>
        const float TipOver = 0.1f, HurtBelowTop = 0.3f;

        /// <inheritdoc/>
        protected override void Build()
        {
            int s = Id.GetHashCode();
            float w = Cells.width, bottom = -Cells.height * 0.5f;
            var thorns = new System.Collections.Generic.List<CombineInstance>();
            var tips = new System.Collections.Generic.List<CombineInstance>();
            float[] rows = { 0.9f, 0f, -0.9f, -1.35f };
            for (int r = 0; r < rows.Length; r++)
            {
                bool front = r == rows.Length - 1;
                float step = front ? 0.34f : 0.26f;
                int n = Mathf.Max(2, Mathf.RoundToInt((w - 0.1f) / step));
                for (int i = 0; i < n; i++)
                {
                    float h0 = Mathf.Abs(ProcMesh.Hash(i, r, 1, s)), h1 = ProcMesh.Hash(i, r, 2, s), h2 = ProcMesh.Hash(i, r, 3, s);
                    float x = -w * 0.5f + 0.05f + (i + 0.5f) * (w - 0.1f) / n + h1 * step * 0.3f;
                    // Back rows tallest so they show over the front ones; the front row short (it sits at the pit's lip).
                    float len = (Cells.height + TipOver) * (front ? 0.45f + 0.25f * h0 : 0.7f + 0.3f * h0);
                    float rad = 0.11f + 0.05f * Mathf.Abs(h2); // broad base, sharp tip: a thorn, not a stalk
                    var rot = Quaternion.Euler(h2 * 8f, i * 53f, h1 * 14f);
                    var at = new Vector3(x, bottom + 0.05f, rows[r] + h2 * 0.15f);
                    thorns.Add(new CombineInstance { mesh = ProcMesh.Spike(s + i * 7 + r, len, rad), transform = Matrix4x4.TRS(at, rot, Vector3.one) });
                    if (h0 > 0.35f && !front) // a tiny lit shard at the tip of the taller ones: the corruption's light, faint
                        tips.Add(new CombineInstance { mesh = ProcMesh.Spike(s + i * 11 + r, len * 0.22f, rad * 0.55f), transform = Matrix4x4.TRS(at + rot * new Vector3(0f, len * 0.8f, 0f), rot, Vector3.one) });
                }
            }
            // the bed they grow from: low dark lumps along the bottom
            int nb = Mathf.Max(2, Mathf.RoundToInt(w / 0.9f));
            var bed = new System.Collections.Generic.List<CombineInstance>();
            for (int i = 0; i < nb; i++)
                bed.Add(new CombineInstance { mesh = ProcMesh.Rock(s + 40 + i, new Vector3(w / nb * 1.5f, 0.45f, 2.6f), 1, 0.25f), transform = Matrix4x4.Translate(new Vector3(-w * 0.5f + (i + 0.5f) * w / nb, bottom + 0.1f, 0f)) });
            Combined("Thorns", thorns, kit.thorn);
            Combined("Tips", tips, kit.crustGem);
            Combined("Bed", bed, kit.crust);
        }

        void Combined(string name, System.Collections.Generic.List<CombineInstance> parts, Material m)
        {
            if (parts.Count == 0) return;
            var mesh = new UnityEngine.Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            mesh.RecalculateBounds();
            foreach (var p in parts) Destroy(p.mesh);
            Mesh(name, mesh, m, Vector3.zero);
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            // Only when the feet are really down among the thorns (not grazing the pit's edge mid-jump).
            if (game.ThornsImmune) return; // a veta: the giant's skin no longer minds thorns
            if (game.PlayerPosition.y < WorldBounds.max.y - HurtBelowTop) game.HurtPlayer(WorldBounds.center.x, 1);
        }
    }

    /// <summary>'B' where the room's boss appears (the zone spawns it).</summary>
    public sealed class BossSpawnEntity : RoomEntity
    {
        /// <inheritdoc/>
        protected override void Build() { }
    }
}

namespace Nucleo.World
{
    /// <summary>'m' bounce mushroom (design/zonas/bosque-hundido.md): grey and limp until SETAS, then a living cap that
    /// launches the giant when its feet land on it. Never solid.</summary>
    public sealed class MushroomEntity : RoomEntity
    {
        float cooldown, squashT = -1f;
        Transform cap;

        /// <inheritdoc/>
        protected override void Build() => Refresh();

        /// <summary>Rebuilds the look for the current SETAS state.</summary>
        public void Refresh()
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            bool alive = state.Has("SETAS");
            int s = Id.GetHashCode();
            float w = Cells.width, bottom = -Cells.height / 2f;
            var stemMat = alive ? kit.glowMushroom : kit.rock;
            Mesh("Stem", ProcMesh.Rock(s, new Vector3(0.45f, 0.9f, 0.45f), 1, 0.1f), stemMat, new Vector3(0, bottom + 0.4f, 0.2f));
            var capGo = Mesh("Cap", ProcMesh.Rock(s + 1, new Vector3(w + 0.5f, 0.9f, 1.8f), 1, 0.1f, 0.85f), alive ? kit.mushroomCap : kit.cracked,
                new Vector3(0, bottom + 0.85f, 0.2f), alive ? Quaternion.identity : Quaternion.Euler(0, 0, 25f));
            cap = capGo.transform;
            if (alive)
                for (int i = 0; i < 4; i++)
                    Mesh("Spot", ProcMesh.Rock(s + 5 + i, new Vector3(0.18f, 0.08f, 0.18f), 0, 0.05f), kit.altar,
                        new Vector3((i - 1.5f) * w * 0.25f, bottom + 1.1f, 0.2f + (i % 2 == 0 ? -0.4f : 0.4f)));
        }

        void Update()
        {
            cooldown -= Time.deltaTime;
            if (squashT >= 0f && cap != null)
            {
                squashT += Time.deltaTime;
                float k = squashT < 0.08f ? Mathf.Lerp(1f, 0.6f, squashT / 0.08f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((squashT - 0.08f) / 0.25f));
                cap.localScale = new Vector3(1f / Mathf.Sqrt(k), k, 1f);
                if (squashT > 0.35f) squashT = -1f;
            }
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (!state.Has("SETAS") || cooldown > 0f) return;
            var feet = game.PlayerPosition;
            var b = WorldBounds;
            if (feet.y > b.max.y + 0.3f || feet.y < b.min.y - 0.3f) return;
            if (!game.TryBounce()) return;
            cooldown = game.BounceCooldown; squashT = 0f;
            game.Fx.Play("dust-poof", new Vector3(b.center.x, b.min.y + 0.9f, 0f), 0.5f);
            Nucleo.Audio.NucleoAudio.Current?.Play("land", b.center, 0.8f, 0.2f);
        }
    }

    /// <summary>'L' ancient door: smooth stone with glyphs. With LEER the glyphs glow when the giant is close; pressing
    /// up sinks it into the ground for good. Without LEER nothing happens and nothing says why.</summary>
    public sealed class AncientDoorEntity : RoomEntity
    {
        Material glyphMat;
        float openT = -1f;
        GameObject solid;

        /// <inheritdoc/>
        protected override void Build()
        {
            if (state.Flag(Id)) { gameObject.SetActive(false); return; }
            solid = RoomView.SolidBox(transform, Cells);
            int s = Id.GetHashCode();
            Mesh("Slab", ProcMesh.Rock(s, new Vector3(Cells.width + 0.2f, Cells.height + 0.1f, 2.6f), 0, 0.03f), kit.rock, Vector3.zero);
            Mesh("Lintel", ProcMesh.Rock(s + 9, new Vector3(Cells.width + 1.0f, 0.5f, 2.9f), 0, 0.05f), kit.rock, new Vector3(0, Cells.height / 2f + 0.2f, 0));
            glyphMat = new Material(kit.glyph);
            for (int i = 0; i < 3; i++)
                Mesh("Glyph", ProcMesh.Rock(s + 3 + i, new Vector3(0.35f, 0.35f, 0.15f), 0, 0.05f), glyphMat,
                    new Vector3(0, (i - 1) * Cells.height * 0.28f, -1.35f));
        }

        void Update()
        {
            var game = ZoneGame.Current;
            if (game == null) return;
            if (openT >= 0f)
            {
                openT += Time.deltaTime;
                float k = Mathf.Clamp01((openT - 0.6f) / 0.8f);
                foreach (Transform c in transform) if (c.gameObject != solid) c.localPosition = new Vector3(c.localPosition.x, c.localPosition.y - k * Time.deltaTime * Cells.height * 1.4f, c.localPosition.z);
                if (openT > 1.5f) gameObject.SetActive(false);
                return;
            }
            if (!state.Has("LEER")) return;
            var feet = game.PlayerPosition;
            var b = WorldBounds;
            float dx = Mathf.Max(0f, Mathf.Abs(feet.x - b.center.x) - b.extents.x - 0.65f);
            bool near = dx <= 1.5f && feet.y >= b.min.y - 0.5f && feet.y <= b.max.y;
            glyphMat.SetColor("_Emission", near ? NucleoPalette.Hex("f5b45c") * 0.6f : Color.black);
            if (near) game.Prompt(new Vector3(b.center.x, b.max.y + 0.8f, b.center.z), "leer");
            if (near && game.InteractPressed())
            {
                state.SetFlag(Id); openT = 0f;
                glyphMat.SetColor("_Emission", NucleoPalette.Hex("fffbe3"));
                Destroy(solid);
                game.Shake(0.08f);
                Nucleo.Audio.NucleoAudio.Current?.Play("gate_open", b.center);
            }
        }
    }
}
