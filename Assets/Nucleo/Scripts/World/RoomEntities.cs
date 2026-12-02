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

    /// <summary>'A' the friend's camp: he waits here; press up nearby to talk.</summary>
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
            game.Prompt(WorldBounds.center + Vector3.up * 2.8f);
        }
    }

    /// <summary>'K' altar: gives the room's keys once. In a boss room it appears after the boss falls.</summary>
    public sealed class AltarEntity : RoomEntity
    {
        GameObject orb;

        /// <inheritdoc/>
        protected override void Build()
        {
            Mesh("Pedestal", ProcMesh.Rock(Id.GetHashCode(), new Vector3(1.4f, 1.0f, 1.2f), 1, 0.1f), kit.rock, new Vector3(0, -0.1f, 0.4f));
            if (!state.Flag(Id)) orb = Mesh("Orb", ProcMesh.Rock(Id.GetHashCode() + 1, new Vector3(0.5f, 0.6f, 0.5f), 1, 0.05f), kit.altar, new Vector3(0, 0.8f, 0.4f));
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

    /// <summary>'N' a big corrupted root knot: purifying it gives the room's keys (LIANAS in G6).</summary>
    public sealed class NodeEntity : RoomEntity
    {
        GameObject crust;

        /// <inheritdoc/>
        protected override void Build()
        {
            Mesh("Root", ProcMesh.Rock(Id.GetHashCode(), new Vector3(3.2f, 2.6f, 2.4f), 2, 0.3f), kit.stem, new Vector3(0, 0.8f, 0.6f));
            if (state.Flag(Id)) return;
            crust = new GameObject("Corruption");
            crust.transform.SetParent(transform, false);
            for (int i = 0; i < 9; i++)
            {
                var go = new GameObject("Crystal");
                go.transform.SetParent(crust.transform, false);
                go.transform.localPosition = new Vector3(ProcMesh.Hash(i, 1, 0, 5) * 1.4f, 0.4f + Mathf.Abs(ProcMesh.Hash(i, 2, 0, 5)) * 1.6f, ProcMesh.Hash(i, 3, 0, 5) * 0.6f - 0.6f);
                go.transform.localRotation = Quaternion.Euler(ProcMesh.Hash(i, 4, 0, 5) * 60f, i * 40f, ProcMesh.Hash(i, 5, 0, 5) * 60f);
                go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(i + 90, 1.3f, 0.35f);
                go.AddComponent<MeshRenderer>().sharedMaterial = kit.crust;
            }
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (state.Flag(Id) || crust == null) return;
            if (Vector3.Distance(WorldBounds.ClosestPoint(at), at) > radius) return;
            if (charge < 0.4f) { Resist(); return; }
            state.SetFlag(Id);
            Destroy(crust, 0.6f);
            game.GiveRoomKeys(room.Def);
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
            game.Prompt(WorldBounds.center + Vector3.up * 2.6f);
        }
    }

    /// <summary>'X' corrupted thorns: hurt on touch.</summary>
    public sealed class ThornEntity : RoomEntity
    {
        /// <inheritdoc/>
        protected override void Build()
        {
            Crystals(kit.thorn, 3, 0.45f);
            foreach (Transform c in transform) c.localPosition = new Vector3(c.localPosition.x, -Cells.height * 0.5f + 0.15f, c.localPosition.z);
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            // Only when the feet are really down among the thorns (not grazing the pit's edge mid-jump).
            if (game.ThornsImmune) return; // a veta: the giant's skin no longer minds thorns
            if (game.PlayerPosition.y < WorldBounds.max.y - 0.35f) game.HurtPlayer(WorldBounds.center.x, 1);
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
            if (near && game.UpPressed())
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
