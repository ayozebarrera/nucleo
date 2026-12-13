using System.Collections.Generic;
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

        /// <summary>Extra horizontal reach (m, each side) at which the player overlaps it (talk, rest…).</summary>
        public virtual float Reach => 0.1f;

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

        float resistT = -1f;
        readonly System.Collections.Generic.Dictionary<Transform, Vector3> restPos = new();

        /// <summary>Wordless feedback that something resisted: a short shudder (and, later, a dull sound).</summary>
        protected void Resist()
        {
            if (resistT < 0f) { restPos.Clear(); foreach (Transform c in transform) if (c.GetComponent<BoxCollider>() == null) restPos[c] = c.localPosition; }
            resistT = Time.time; ZoneGame.Current?.Shake(0.05f); OnResist();
            Nucleo.Audio.NucleoAudio.Current?.Play(ResistSound, transform.position, 0.8f);
        }

        /// <summary>Clip played when this resists (a dull stone thud by default).</summary>
        protected virtual string ResistSound => "resist";

        /// <summary>Extra resist feedback for subclasses (roots twitch and tighten).</summary>
        protected virtual void OnResist() { }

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
            ZoneGame.Current?.CountAchievement("romper"); // design/sistemas/logros.md: a wall broken
            int seed = Id.GetHashCode() & 0xffff;
            for (int i = 0; i < 16; i++)
            {
                // varied chunks: rough rocks of different sizes and proportions, never identical cubes
                var c = new GameObject("Chunk");
                float sz = 0.2f + 0.5f * Mathf.Abs(ProcMesh.Hash(i, 2, 0, seed)) * Mathf.Abs(ProcMesh.Hash(i, 6, 0, seed)) + 0.1f * Mathf.Abs(ProcMesh.Hash(i, 7, 0, seed));
                c.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed + i, new Vector3(sz * (0.8f + 0.7f * Mathf.Abs(ProcMesh.Hash(i, 8, 0, seed))), sz, sz * (0.7f + 0.5f * Mathf.Abs(ProcMesh.Hash(i, 9, 0, seed)))), 0, 0.3f);
                c.AddComponent<MeshRenderer>().sharedMaterial = m;
                c.transform.position = new Vector3(b.center.x + ProcMesh.Hash(i, 1, 0, seed) * b.extents.x, b.min.y + (i / 16f) * b.size.y, -1.2f + 0.8f * Mathf.Abs(ProcMesh.Hash(i, 10, 0, seed)));
                c.transform.rotation = Quaternion.Euler(ProcMesh.Hash(i, 11, 0, seed) * 180f, ProcMesh.Hash(i, 12, 0, seed) * 180f, ProcMesh.Hash(i, 13, 0, seed) * 180f);
                c.AddComponent<Chunk>().velocity = new Vector3(facing * (2f + 5f * Mathf.Abs(ProcMesh.Hash(i, 3, 0, seed))), 1.5f + 5.5f * Mathf.Abs(ProcMesh.Hash(i, 4, 0, seed)), ProcMesh.Hash(i, 5, 0, seed));
            }
            gameObject.SetActive(false);
        }
    }

    /// <summary>'c' crust (PURIFICAR), 'D' deep corruption (CARGA) and 'n' (LANZAR): corruption roots that grow out of
    /// cracks in the rock around the blocked cells and fill them exactly (design/arte/corrupcion.md). Solid until a
    /// strong enough wave reaches them; then the collision goes at once and the roots contract back into their cracks,
    /// withering, while motes of the planet's light rise. Not strong enough: they twitch and tighten.</summary>
    public sealed class CrustEntity : RoomEntity
    {
        /// <summary>Seconds the roots take to pull back into the rock.</summary>
        public const float ContractSeconds = 0.8f;
        float dissolveAt = -1f, twitchAt = -1f;
        bool Deep => Kind == 'D' || Kind == 'n';
        RootTangle roots;
        GameObject solid;
        Transform backing;
        Vector3 backingPivot;
        Renderer[] renderers;

        /// <inheritdoc/>
        protected override void Build()
        {
            if (state.Flag(Id)) { gameObject.SetActive(false); return; }
            solid = RoomView.SolidBox(transform, Cells);
            int s = Id.GetHashCode() & 0x7fffff;
            var st = Deep ? RootStyle.Deep : RootStyle.Crust;
            roots = CorruptRoots.Blocker(room.Grid, Cells, st, s, out var anc);
            var go = Mesh("Roots", roots.Mesh, Deep ? kit.rootDeep : kit.root, Vector3.zero);
            go.GetComponent<MeshRenderer>().sharedMaterials = Deep ? new[] { kit.rootDeep, kit.rootDeepKnot, kit.rootBark } : new[] { kit.root, kit.rootKnot };
            ashAt = Time.time + 1f + 2f * Mathf.Abs(ProcMesh.Hash(s, 1, 0, 77));
            // The dark root mass in the gaps: exactly the cells, behind the weave. It shrinks towards the main anchor.
            float hw = Cells.width * 0.5f, hh = Cells.height * 0.5f;
            int side = anc[2] ? 2 : anc[3] ? 3 : anc[0] ? 0 : 1;
            backingPivot = side switch { 0 => new Vector3(-hw, 0f, 0f), 1 => new Vector3(hw, 0f, 0f), 2 => new Vector3(0f, -hh, 0f), _ => new Vector3(0f, hh, 0f) };
            if (st.backingFront < 1.5f) { var box = CorruptRoots.Box(hw, hh, st.backingFront, 1.6f);
            var v = box.vertices; for (int i = 0; i < v.Length; i++) v[i] -= backingPivot;
            box.vertices = v; box.RecalculateBounds();
            backing = Mesh("Mass", box, kit.rootMass, backingPivot).transform; }
            renderers = GetComponentsInChildren<Renderer>();
        }

        /// <inheritdoc/>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (dissolveAt > 0f) return;
            var b = WorldBounds;
            float d = Vector3.Distance(b.ClosestPoint(at), at);
            if (d > radius) return;
            if (Kind == 'n') { Resist(); return; } // only the thrown stone reaches it (OnStone)
            if (Kind == 'D' && game.ChargeLevelOf(charge) != ChargeLevel.Deep) { Resist(); return; } // no words: it just tightens (a full charge with CARGA, roadmap 0l)
            dissolveAt = Time.time - game.WaveTau * Mathf.Log(Mathf.Max(0.001f, 1f - d / radius));
            fxDone = false;
        }

        /// <summary>LANZAR: the thrown stone struck these roots; they give at once (the caller checks the kind against
        /// lanzar.json "cleanses"). False if they were already going.</summary>
        public bool OnStone()
        {
            if (dissolveAt > 0f || state.Flag(Id)) return false;
            dissolveAt = Time.time; fxDone = false;
            return true;
        }

        /// <inheritdoc/>
        protected override void OnResist()
        {
            twitchAt = Time.time;
            // Deep roots reject the wave: no cleansing motes, a puff of dark ash instead.
            if (Deep) ZoneGame.Current?.Fx.Motes(WorldBounds, Mathf.Clamp(Mathf.RoundToInt(Cells.width * Cells.height), 6, 14), Ash, -1.7f, Id.GetHashCode() + (int)(Time.time * 10f), 0.35f, 1.8f);
        }

        /// <inheritdoc/>
        protected override string ResistSound => Deep ? "deep_reject" : "resist";

        float ashAt;

        /// <summary>Faint dark ash drifting off deep roots, and the puff they give when they reject a wave.</summary>
        public static readonly Color[] Ash = { NucleoPalette.Hex("26232c"), NucleoPalette.Hex("3f3b45"), NucleoPalette.Hex("2a0d12"), NucleoPalette.Hex("4a1219") };
        /// <summary>The colour deep roots flare to when they reject a wave (darker), and the crimson of their veins then.</summary>
        static readonly Color RejectDark = NucleoPalette.Hex("110e17"), RejectVein = NucleoPalette.Hex("a8262c");

        bool fxDone = true;
        MaterialPropertyBlock block;

        /// <summary>Colours of the planet's light freed by purification (pale cyan mostly, a little amber).</summary>
        public static readonly Color[] CleanseMotes =
        {
            NucleoPalette.Hex("e8fff8"), NucleoPalette.Hex("9fe0cf"), NucleoPalette.Hex("4fd0c4"), NucleoPalette.Hex("9fe0cf"), NucleoPalette.Hex("f2d27a"),
        };

        /// <summary>Dead root: the grey-brown the roots wither to as they pull back.</summary>
        static readonly Color[] Withered = { NucleoPalette.Hex("1b120e"), NucleoPalette.Hex("3a2921"), NucleoPalette.Hex("5a3d2b"), NucleoPalette.Hex("837b75") };
        static readonly string[] Bands = { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" };

        void Update()
        {
            if (Deep && dissolveAt < 0f && Time.time >= ashAt)
            {
                // Faint ash drifting off the old roots (only when on screen): 3 slow motes every ~2.5 s, one draw call.
                ashAt = Time.time + 2.2f + 0.8f * Mathf.Abs(ProcMesh.Hash((int)(Time.time * 7f), 2, 0, 77));
                if (renderers != null && renderers.Length > 0 && renderers[0] != null && renderers[0].isVisible)
                    ZoneGame.Current?.Fx.Motes(WorldBounds, 3, Ash, -1.7f, Id.GetHashCode() + (int)(Time.time * 10f), 0.22f, 2.6f);
            }
            if (twitchAt > 0f && dissolveAt < 0f)
            {
                if (Deep)
                {
                    // Rejected: the old roots do not give. They stiffen and swell a little with one heavy jolt, darken,
                    // and their crimson veins flare, then settle back to their slow pulse.
                    float q = (Time.time - twitchAt) / 0.7f;
                    float p = q >= 1f ? 0f : Mathf.Sin(Mathf.Min(1f, q * 2.2f) * Mathf.PI * 0.5f) * (1f - q);
                    roots.Animate(1f, 1f + 0.07f * p, q < 0.25f ? 0.03f * (1f - q * 4f) : 0f, Time.time);
                    block ??= new MaterialPropertyBlock();
                    foreach (var r in renderers)
                    {
                        if (r == null) continue;
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            block.Clear();
                            if (p > 0f)
                            {
                                for (int c = 0; c < 4; c++) block.SetColor(Bands[c], Color.Lerp(mats[m].GetColor(Bands[c]), RejectDark, 0.7f * p));
                                block.SetFloat("_CrackGlow", Mathf.Lerp(mats[m].GetFloat("_CrackGlow"), 1f, p));
                                block.SetColor("_CrackColor", Color.Lerp(mats[m].GetColor("_CrackColor"), RejectVein, p));
                                block.SetVector("_CrackPulse", new Vector4(1.25f, 0f, 1f, 0f)); // held at full during the flare
                            }
                            r.SetPropertyBlock(block, m);
                        }
                    }
                    if (q >= 1f) { twitchAt = -1f; roots.Animate(1f, 1f, 0f, 0f); }
                }
                else
                {
                    // Resisting: the roots tighten (thinner, drawn in a little) and twitch, then settle.
                    float q = (Time.time - twitchAt) / 0.45f;
                    if (q >= 1f) { twitchAt = -1f; roots.Animate(1f, 1f, 0f, 0f); }
                    else { float p = Mathf.Sin(q * Mathf.PI); roots.Animate(1f - 0.07f * p, 1f - 0.18f * p, 0.05f * (1f - q), Time.time); }
                }
            }
            if (dissolveAt < 0f || Time.time < dissolveAt) return;
            if (!fxDone)
            {
                // Cleansing, not an explosion: the collision goes now, the roots pull back into the rock and wither,
                // and small motes of the planet's light rise from where they were (as many as the tangle is big).
                fxDone = true; var b = WorldBounds;
                if (solid != null) solid.SetActive(false);
                Nucleo.Audio.NucleoAudio.Current?.Play("crust_dissolve", b.center, 0.8f);
                ZoneGame.Current?.Fx.Motes(b, Mathf.RoundToInt(Cells.width * Cells.height * 4f), CleanseMotes, -1.2f, Id.GetHashCode());
                block ??= new MaterialPropertyBlock();
            }
            float k = Mathf.Clamp01((Time.time - dissolveAt) / ContractSeconds);
            float e = k * k * (3f - 2f * k);
            roots.Animate(1f - e, 1f - 0.3f * k, 0.02f * (1f - k), Time.time);
            float mass = Mathf.Clamp01(1f - e * 1.6f);
            var sc = Vector3.one; if (backingPivot.x != 0f) sc.x = mass; else sc.y = mass;
            if (backing != null) backing.localScale = sc;
            float w = Mathf.Clamp01(k * 1.8f);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    block.Clear();
                    for (int c = 0; c < 4; c++) block.SetColor(Bands[c], Color.Lerp(mats[m].GetColor(Bands[c]), Withered[c], w));
                    block.SetFloat("_CrackGlow", mats[m].GetFloat("_CrackGlow") * (1f - w));
                    block.SetColor("_Emission", Color.black);
                    r.SetPropertyBlock(block, m);
                }
            }
            if (k >= 1f) { ZoneGame.Current?.OnCorruptionCleansed(this); state.SetFlag(Id); gameObject.SetActive(false); } // amber: before the flag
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
            // A section of the cave rock (design/arte/corrupcion.md, "Bloqueos de más adelante"): a few large irregular
            // slabs, flaring into the floor and ceiling, rubble at the foot; amber seams (k) or ancient bands (F).
            var anc = CorruptRoots.Anchored(room.Grid, Cells);
            bool reinforced = Kind == 'F';
            var wall = LockLooks.BuildWall(Cells.width, Cells.height, Id.GetHashCode() & 0x7fffff, reinforced, anc[2], anc[3]);
            var tints = LockLooks.Tints(reinforced ? kit.reinforced : kit.crackedWall);
            for (int g = 0; g < 3; g++) Mesh("Slabs", wall.groups[g], tints[g], Vector3.zero);
            Mesh(reinforced ? "Bands" : "Seams", wall.detail, reinforced ? kit.band : kit.crackSeam, Vector3.zero);
        }

        /// <inheritdoc/>
        public bool OnPunched(Vector3 from, int facing)
        {
            if (Kind == 'F') { Resist(); return true; }
            state.SetFlag(Id); Shatter(kit.crackedWall, facing); return true;
        }

        /// <inheritdoc/>
        public bool OnRammed(int facing) { state.SetFlag(Id); Shatter(Kind == 'F' ? kit.reinforced : kit.crackedWall, facing); return true; }
    }

    /// <summary>'w' murky water (AGUA, another zone): solid for now, sealed by corruption roots.</summary>
    public sealed class WaterEntity : RoomEntity
    {
        /// <inheritdoc/>
        protected override void Build()
        {
            // LD3: once purified with AGUA the mat of roots is gone and the pool is clean deep water.
            if (state.Flag(Id)) { room.OpenWater(Cells); return; }
            RoomView.SolidBox(transform, Cells);
            // Murky water, opened much later with AGUA: it must read as water, not as crust to purify (nivel-de-estilo.md
            // rule 3). A still near-black teal surface flush with the floor, sheen and bubbles, dead roots and sludge at
            // the banks, bank stones over its edges.
            // L4: a mat lying on the spring's clean water is murk floating on it, not a pool sunk in rock (LockLooks).
            int below = Mathf.RoundToInt(Cells.yMin) - 1, wet = 0, n = 0;
            for (int x = Mathf.RoundToInt(Cells.xMin); x < Mathf.RoundToInt(Cells.xMax); x++, n++) if (WaterCells.IsWater(room.Grid.At(x, below))) wet++;
            bool overWater = n > 0 && wet * 2 >= n;
            var (body, sheen, dead, banks) = LockLooks.BuildPool(Cells.width, Cells.height, Id.GetHashCode() & 0x7fffff, CorruptRoots.Anchored(room.Grid, Cells), overWater, false);
            // the rock behind the pool is the room's own rock face (same soil band and boulders), not a dark box
            if (!overWater) Mesh("Bed", LockLooks.PoolBed(Cells.width, Cells.height, -1.45f), kit.rockFront, Vector3.zero);
            Mesh("Water", body, overWater ? kit.waterMurk : kit.water, Vector3.zero);
            Mesh("Sheen", sheen, kit.waterSheen, Vector3.zero);
            Mesh("DeadRoots", dead, kit.deadRoot, Vector3.zero);
            Mesh("Banks", banks, kit.rockDark, Vector3.zero);
        }

        /// <summary>With AGUA a purifying wave reaching the mat (from above or below) retracts it: clean water (LD3).</summary>
        public override void OnPurify(ZoneGame game, Vector3 at, float radius, float charge)
        {
            if (state.Flag(Id) || !state.Has("AGUA")) return;
            if (Vector3.Distance(WorldBounds.ClosestPoint(at), at) > radius) return;
            state.SetFlag(Id);
            foreach (Transform c in transform) Destroy(c.gameObject);
            room.OpenWater(Cells);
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

    /// <summary>'p' dry-root floor (design/sistemas/pisoton.md § 3.8): a mat of dead roots, grey-ochre (never lilac or
    /// magenta: it is not corruption). Solid to walking, falling and ramming; only the Pisotón from above breaks it, and it
    /// stays broken (a room flag, like the hatch). Colours: pisoton.json dryRootColor/dryRootDark.</summary>
    public sealed class DryRootEntity : RoomEntity
    {
        /// <summary>True once stomped through.</summary>
        public bool Broken => state.Flag(Id);

        /// <inheritdoc/>
        protected override void Build()
        {
            if (Broken) { gameObject.SetActive(false); return; }
            RoomView.SolidBox(transform, Cells);
            var g = ZoneGame.Current;
            var cfg = g != null ? g.StompCfg : new Nucleo.Gameplay.StompConfig();
            var mat = g != null ? g.MakeToon(cfg.dryRootDark, cfg.dryRootColor, cfg.dryRootColor, "b8a27a") : kit.deadRoot;
            var dark = g != null ? g.MakeToon("1c1712", cfg.dryRootDark, cfg.dryRootDark, cfg.dryRootColor) : kit.rockDark;
            // a sagging mat: a dark gap layer behind, then thin twisted strands across the span (no single box)
            Mesh("Gap", ProcMesh.Rock(Id.GetHashCode(), new Vector3(Cells.width, Cells.height * 0.7f, 1.6f), 0, 0.04f), dark, new Vector3(0, -0.1f, 0.4f));
            int n = Mathf.Max(3, Mathf.RoundToInt(Cells.width * 1.6f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n - 0.5f, sag = -0.18f * (1f - 4f * u * u);
                float y = (i % 3 - 1) * Cells.height * 0.22f + sag;
                var size = new Vector3(Cells.width / n * 2.2f, 0.16f + 0.06f * (i % 2), 1.9f + 0.3f * (i % 3));
                Mesh("Strand" + i, ProcMesh.Rock(Id.GetHashCode() + 31 * i, size, 0, 0.12f), mat, new Vector3(u * Cells.width, y, 0f));
            }
        }

        /// <summary>The Pisotón broke it: the span is gone for good.</summary>
        public void Break() { state.SetFlag(Id); gameObject.SetActive(false); }
    }

    /// <summary>'A' the friend's place in G1: he is always here (design/narrativa/prologo-escena.md, the canon of
    /// 2026-12-04); press interact (E) nearby to talk. Until the golem first leaves G1 it is E0: him by the lantern he
    /// threw down the crack, his pack on the floor, sitting on a stone; then his camp is set up (E1, campamento:montado,
    /// <see cref="Camp.CampSet"/>). On the first arrival he rides in on the golem's shoulder, gets down and walks to the
    /// lantern (<see cref="FriendRide"/>).</summary>
    public sealed class FriendEntity : RoomEntity
    {
        Friend friend;
        Transform home;
        /// <summary>Where Orin's head is (the golem looks there).</summary>
        public Vector3 HeadPoint => friend != null ? friend.transform.position + Vector3.up * 0.9f : WorldBounds.center;
        FriendRide ride; bool rideChecked, walkingHome;

        /// <inheritdoc/>
        protected override void Build()
        {
            var game = ZoneGame.Current;
            bool title = game != null && game.TitleOpen;
            bool camped = title || Camp.CampSet(state);
            home = new GameObject("Home").transform;
            home.SetParent(transform, false);
            home.localPosition = new Vector3(0, -Cells.height * 0.5f, 0.6f);
            friend = new GameObject("Friend").AddComponent<Friend>();
            friend.transform.SetParent(home, false);
            // His camp fire's light: the flames' own shape grown in flat steps and a warm band on the ground (luces-emisor)
            var glow = EmitterLight.Material(kit.shaft, "f5b45c", EmitterLight.Def("fire"));
            friend.Build(kit.coat, glow, camped, true);
            arrivalPending = !camped && game != null && game.PeekArrivalRide;
            if (!camped && game != null) BuildE0(game);
            Debug.Log($"[Camp] friend in {room?.Def?.id}: {(camped ? "camp set up (E1)" : "first night (E0)")}");
            rideChecked = camped;
            // what grows around him (campamento-y-peticiones.md): only here in G1, never in the title's set
            if (game != null) home.gameObject.AddComponent<CampSet>().Init(kit, state, game.Camp, room);
        }

        // E0 (campamento-y-peticiones.md § 3.1): the lantern that fell first, lit, at local x 0.6; his pack behind on the
        // left; the stone he sits on.
        void BuildE0(ZoneGame game)
        {
            // the lantern in front of him, on the floor, big and bright enough to read as the camp's one light at the
            // game's zoom (a hand lantern's 0.2 m is two pixels there)
            var lantern = PrologueProps.Lantern(game, room, home, 1.7f, 0.5f);
            lantern.transform.localPosition = new Vector3(0.6f, 0.2f, -0.35f);
            lantern.transform.localScale = Vector3.one * 1.7f;
            var leather = game.MakeToon("3a2921", "5a3d2b", "7f5738", "a6784b");
            var canvas = game.MakeToon("5a3d2b", "7f5738", "a6784b", "c99e68");
            var stone = game.MakeToon("3f3b45", "5f5a5c", "837b75", "a39d88");
            // props sit on the friend's own depth or in front: further back the floor's raised back edge hides them
            var pack = new GameObject("Pack").transform; pack.SetParent(home, false); pack.localPosition = new Vector3(-0.62f, 0f, -0.1f);
            PrologueProps.Part(pack, ProcMesh.Rock(461, new Vector3(0.5f, 0.6f, 0.38f), 1, 0.05f, 0.2f), canvas, new Vector3(0f, 0.3f, 0f));
            PrologueProps.Part(pack, ProcMesh.Rock(462, new Vector3(0.44f, 0.16f, 0.34f), 1, 0.05f), leather, new Vector3(0f, 0.6f, -0.02f));
            PrologueProps.Part(pack, ProcMesh.Rock(463, new Vector3(0.5f, 0.06f, 0.1f), 1, 0.05f), leather, new Vector3(0f, 0.34f, -0.2f));
            var seat = new GameObject("Seat").transform; seat.SetParent(home, false);
            PrologueProps.Part(seat, ProcMesh.Rock(464, new Vector3(0.7f, 0.44f, 0.5f), 1, 0.06f, 0.3f), stone, new Vector3(0.05f, 0.2f, 0.12f));
            e0 = true;
            friend.Seated = !arrivalPending; // E0: he sits by his lantern, even with the golem beside him
        }
        bool e0, arrivalPending;

        float reach; bool reaching;

        void Update()
        {
            var g = ZoneGame.Current;
            if (g == null || friend == null) return;
            Arrival(g);
            friend.LookAt = g.PlayerPosition;
            friend.Talking = g.Talking;
            friend.TalkLine = g.TalkLine;
            friend.Camped = g.TitleOpen;
            friend.Greet = !g.Talking && g.FriendHasNews;
            // a memory: his hand on the golem's chest, and the core lights for an instant (§ 3.2)
            string prefix = g.Camp.View.reachEntryPrefix, id = g.TalkingId;
            bool want = !string.IsNullOrEmpty(prefix) && !string.IsNullOrEmpty(id) && id.StartsWith(prefix, System.StringComparison.Ordinal);
            if (want && !reaching) g.ChestPulse();
            reaching = want;
            reach = Mathf.MoveTowards(reach, want ? 1f : 0f, Time.deltaTime * 3f);
            friend.Reach = reach;
        }

        // The first arrival (prologo-escena.md, "Llegada a G1"): on the shoulder, down beside the golem, then to his lantern.
        void Arrival(ZoneGame g)
        {
            if (!rideChecked)
            {
                rideChecked = true;
                if (!g.TakeArrivalRide()) return;
                ride = friend.gameObject.AddComponent<FriendRide>();
                ride.Mount(g, friend, 0f);
                arriveT = 0f;
            }
            var e = g.EdgeConfig;
            if (ride != null)
            {
                arriveT += Time.deltaTime;
                if (arriveT >= 0.3f && !walkingHome)
                {
                    var floor = g.PlayerPosition + new Vector3(1.1f, 0f, home.position.z - g.PlayerPosition.z);
                    ride.Dismount(floor, e.dismountSeconds);
                    walkingHome = true;
                }
                return;
            }
            if (!walkingHome) return;
            var p = friend.transform.localPosition;
            p.y = 0f; p.z = 0f;
            p.x = Mathf.MoveTowards(p.x, 0f, e.walkSpeed * Time.deltaTime);
            friend.WalkSpeed = Mathf.Abs(p.x) > 0.01f ? e.walkSpeed : 0f; friend.WalkDir = -Mathf.Sign(p.x);
            friend.transform.localPosition = p;
            if (Mathf.Abs(p.x) <= 0.01f) { friend.transform.localPosition = Vector3.zero; friend.WalkSpeed = 0f; walkingHome = false; friend.FaceOverride = 0f; friend.Seated = e0; }
        }
        float arriveT;

        /// <inheritdoc/>
        public override float Reach => 1.8f; // talk from in front of him, not only standing on top of him

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (ride != null || walkingHome) return;
            if (game.TryTalk()) return;
            game.Prompt(WorldBounds.center + Vector3.up * 2.8f, Loc.T("hud.verb.talk"));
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

        // the orb hovers (pulsos-propios): slow rise, weighted drop, a small settle; its own rate from where it stands
        void Update()
        {
            if (orb == null) return;
            var def = Pulses.Def("orb");
            orb.transform.localPosition = new Vector3(0, 0.8f + Pulses.Hover(Time.timeSinceLevelLoad, Pulses.Instance(transform.position, def), def), 0.4f);
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            // the altar of N3 is not touched but chosen: hold interact at it (design/narrativa/final.md § 1)
            if (game.IsFinalAltar(this)) { game.FinalAltarReach(this); return; }
            if (state.Flag(Id)) return;
            state.SetFlag(Id);
            if (orb != null) Destroy(orb);
            game.GiveRoomKeys(room.Def, gives: WorldLocks.GivesAt(room.Def, Cells));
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
            var pieces = new System.Collections.Generic.List<Renderer>();   // what the corrupt heart collides with
            for (int i = 0; i < shrooms.Length; i++)
            {
                var m = shrooms[i];
                float x = m.x * k, sh = m.sh * k, r = m.r * k, lean = (healed ? 0.08f : 0.35f) * Mathf.Sign(m.droop) * k;
                var stalk = Mesh("Stalk", Stalk(sh, r, lean, s + i), stemMat, new Vector3(x, bottom - 0.1f, m.z));
                trunk.Add((stalk.GetComponent<Renderer>(), bottom + sh * 0.5f));
                pieces.Add(stalk.GetComponent<Renderer>());
                // The cap: domed and level when alive; when dead it hangs limp off the side of the stalk.
                var capPos = new Vector3(x + lean, bottom + sh - 0.05f, m.z);
                var rot = healed ? Quaternion.Euler(0, 0, ProcMesh.Hash(i, 4, 0, s) * 5f) : Quaternion.Euler(0, 0, m.droop);
                var cap = Mesh("Cap", ProcMesh.Rock(s + 10 + i, new Vector3(m.cw * k, m.ch * k, m.cw * k * 0.75f), 1, 0.12f, 0.85f), capMat, capPos, rot);
                trunk.Add((cap.GetComponent<Renderer>(), capPos.y));
                pieces.Add(cap.GetComponent<Renderer>());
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
                var t = Mesh("Thread", ProcMesh.Strand(s + 60 + i, len, 0.05f, 0f), threadMat,
                    new Vector3(side * w * (0.25f + 0.08f * (i / 2)), bottom + 0.06f, -0.6f + 0.45f * (i / 2)),
                    Quaternion.Euler(ProcMesh.Hash(i, 5, 0, s) * 20f, 0f, -side * (84f + 4f * ProcMesh.Hash(i, 6, 0, s))));
                trunk.Add((t.GetComponent<Renderer>(), bottom));
            }
            if (healed) return;
            // The corrupt heart blocks with the mushrooms as drawn, one box per stalk and per cap (developer's playtest
            // 2026-12-13: the 5 x 5 box of its cells stood a metre of invisible wall over the great cap and beside the
            // small ones). Healed, none: it is scenery the giant walks in front of.
            solid = RoomView.SolidBox(transform, Cells);
            Destroy(solid.GetComponent<BoxCollider>());
            foreach (var pr in pieces)
            {
                var b = pr.bounds;
                var c = solid.transform.InverseTransformPoint(b.center);
                var box = solid.AddComponent<BoxCollider>();
                box.center = new Vector3(c.x, c.y, 0f);
                box.size = new Vector3(Mathf.Max(0.2f, b.size.x), Mathf.Max(0.2f, b.size.y), 3f);
            }
            // The strangling crust: lumps gripping the stalks and smothering the mound, a magenta seam pulsing up the
            // great stalk between them, shards jutting out.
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
                // closed stretches pinch to nothing: the light shows through a few cracks, not along one rod
                if (ProcMesh.Noise3(new Vector3(y * 0.9f, 11f, 0.5f), s + 9) < 0.05f) hw = 0f;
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
            // The core: a glowing seam wandering down the front of the trunk, half hidden by the crust. It bends slowly
            // and swells and pinches like a vein (a smooth curve, not a per-step zigzag: that read as a painted bolt).
            var seam = new System.Collections.Generic.List<Vector3>(); var seamT = new System.Collections.Generic.List<int>();
            int sn = Mathf.CeilToInt((crustTop - bottom) / 0.2f);
            for (int i = 0; i <= sn; i++)
            {
                float y = bottom + (crustTop - bottom) * i / sn;
                float x = Axis(y) + 0.22f * ProcMesh.Noise3(new Vector3(y * 0.45f, s * 0.01f, 3f), s) + 0.06f * Mathf.Sin(y * 2.3f + s);
                float hw = 0.025f + 0.07f * Mathf.Abs(ProcMesh.Noise3(new Vector3(y * 0.9f, 7f, 0.5f), s + 5));
                // closed stretches pinch to nothing: the light shows through a few cracks, not along one rod
                if (ProcMesh.Noise3(new Vector3(y * 0.9f, 11f, 0.5f), s + 9) < 0.05f) hw = 0f;
                seam.Add(new Vector3(x - hw, y, 0f)); seam.Add(new Vector3(x + hw, y, 0f));
                if (i > 0) { int q = i * 2; seamT.AddRange(new[] { q - 2, q, q - 1, q - 1, q, q + 1 }); }
            }
            var core = Mesh("Core", ProcMesh.Flat(seam, seamT, "Seam"), coreMat, new Vector3(0f, 0f, -0.05f));
            core.transform.SetParent(crust.transform, true);
            // Crust clumps: uneven, overlapping, gripping the trunk from both sides, thicker near the floor.
            // Each clump differs in size, shape (some tall, some wide), tilt, depth and spacing, and the sides are rolled,
            // not alternated: the old even ladder of same-size lumps read as stacked discs (salas-flojas, G6).
            int clumps = 8;
            float yc = bottom + 0.4f;
            for (int j = 0; j < clumps && yc < crustTop - 0.2f; j++)
            {
                float k = Mathf.InverseLerp(bottom, crustTop, yc), big = Mathf.Lerp(1.3f, 0.65f, k);
                float y = yc;
                float side = ProcMesh.Hash(j, 16, 0, s) < 0f ? -1f : 1f;
                float tall = Mathf.Abs(ProcMesh.Hash(j, 13, 0, s));
                var size = new Vector3((w * 0.35f + 0.55f * Mathf.Abs(ProcMesh.Hash(j, 12, 0, s))) * big, (0.6f + 1.1f * tall) * big, (1.1f + 0.6f * tall) * big);
                yc += size.y * (0.45f + 0.3f * Mathf.Abs(ProcMesh.Hash(j, 11, 0, s)));
                var go = Mesh("Crust", ProcMesh.Rock(s + 60 + j, size, 1, 0.3f), crustMat, new Vector3(Axis(y) + side * w * (0.1f + 0.2f * Mathf.Abs(ProcMesh.Hash(j, 14, 0, s))), y, 0.35f - 0.5f * Mathf.Abs(ProcMesh.Hash(j, 17, 0, s))),
                    Quaternion.Euler(0f, j * 53f, side * (10f + 30f * Mathf.Abs(ProcMesh.Hash(j, 18, 0, s)))));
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
                var def = Pulses.Def("node"); // a sick, uneven throb (pulsos-propios), not a breath
                float p = Pulses.Throb(Time.timeSinceLevelLoad, Pulses.Instance(transform.position, def), def);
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
            // Fed by feeder knots (B6): it resists until every one of them is purified (bosque-hundido-m3.md, BD2).
            var feeders = new System.Collections.Generic.List<string>();
            foreach (var e in room.Entities) if (e.Kind == 'a') feeders.Add(e.Id);
            if (!WorldLocks.HeartExposed(feeders, state)) { Resist(); return; }
            if (game.ChargeLevelOf(charge) == ChargeLevel.None) { Resist(); return; }
            game.OnCorruptionCleansed(this); // the first purification pays amber (economia-y-mejoras.md § 2); before the flag
            state.SetFlag(Id);
            // The crust lets go: motes of light out of it, the root (or heart) comes back to life, the pulse runs up it.
            var b = WorldBounds;
            var cb = new Bounds(new Vector3(b.center.x, b.min.y + b.size.y * 0.36f, 0f), new Vector3(b.size.x * 1.1f, b.size.y * 0.72f, 1f));
            game.Fx.Motes(cb, 80, CrustEntity.CleanseMotes, -1.2f, Id.GetHashCode());
            Nucleo.Audio.NucleoAudio.Current?.Play("node_break", b.center, 0.9f); // the clip made for nodes (mezcla.md 5.2)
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
            // resting, the altar breathes with the golem: in, out, then a pause (pulsos-propios)
            var def = Pulses.Def("rest");
            float pulse = glowTarget > 0.5f ? 1f - def.depth + def.depth * Pulses.Rest(Time.timeSinceLevelLoad, Pulses.Instance(transform.position, def), def) : 1f;
            SetGlow(g * pulse);
        }

        /// <inheritdoc/>
        public override void OnPlayerOverlap(ZoneGame game)
        {
            if (game.TryRest(this, room.Def.id, new Vector2(Cells.center.x, Cells.yMin))) return;
            game.Prompt(WorldBounds.center + Vector3.up * 2.6f, Loc.T("hud.verb.rest"));
        }
    }

    /// <summary>'X' corrupted thorns: hurt on touch. Thorn runners: corruption roots lying along the pit floor from
    /// wall to wall at several depths, bristling with sharp barbs over the whole width of the cells, the tallest
    /// reaching just under the cells' top; what hurts is what is drawn. One mesh, two materials (two draw calls).</summary>
    public sealed class ThornEntity : RoomEntity
    {
        /// <summary>Tips reach this far over the cells' top (negative = under it); the hurt line sits a little under the top.</summary>
        const float TipOver = -0.05f, HurtBelowTop = 0.3f;

        /// <inheritdoc/>
        protected override void Build()
        {
            var roots = CorruptRoots.Thorns(room.Grid, Cells, Cells.height * 0.5f + TipOver, Id.GetHashCode() & 0x7fffff);
            Mesh("Thorns", roots.Mesh, kit.root, Vector3.zero).GetComponent<MeshRenderer>().sharedMaterials = new[] { kit.root, kit.thorn };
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
    /// 'L' glyph door (read with LEER) and 'Q' the seal of the giant's Well (design/mapa/mundo-c.html, H1): the same slab,
    /// opened only once the giant holds the four memories. One shape, two locks.
    public sealed class AncientDoorEntity : RoomEntity
    {
        /// <summary>Memories the Well's seal asks for (the graph's K5 -> H1 edge).</summary>
        public static readonly string[] SealKeys = { "LEER", "MEMORIA_1", "MEMORIA_2", "MEMORIA_3", "MEMORIA_4" };

        bool CanOpen => Kind == 'Q' ? System.Array.TrueForAll(SealKeys, state.Has) : state.Has("LEER");
        Material glyphMat;
        float openT = -1f;
        GameObject solid;

        /// <inheritdoc/>
        protected override void Build()
        {
            if (state.Flag(Id)) { gameObject.SetActive(false); return; }
            solid = RoomView.SolidBox(transform, Cells);
            int s = Id.GetHashCode();
            glyphMat = GlyphArt.Ink(kit.glyph, "1c1924", "26232c", "5f5a5c", "a99f8f");
            if (Cells.width > Cells.height) { BuildFloorSeal(s); return; }
            Mesh("Slab", ProcMesh.Rock(s, new Vector3(Cells.width + 0.2f, Cells.height + 0.1f, 2.6f), 0, 0.03f), kit.rock, Vector3.zero);
            Mesh("Lintel", ProcMesh.Rock(s + 9, new Vector3(Cells.width + 1.0f, 0.5f, 2.9f), 0, 0.05f), kit.rock, new Vector3(0, Cells.height / 2f + 0.2f, 0));
            // The inscription's three signs (GlyphArt: the same as G9's mural and the friend's copies), carved down the face.
            float sign = Mathf.Min(Cells.width * 0.42f, Cells.height * 0.26f);
            for (int i = 0; i < GlyphArt.Count; i++)
                GlyphArt.Put(transform, "Glyph", i, new Vector2(sign, sign), glyphMat, new Vector3(0, (1 - i) * Cells.height * 0.3f, -1.34f));
        }

        /// <summary>Depth (m) of a floor seal's dressed slab, and the bevel of its edges.</summary>
        const float SealDepth = 2.9f, SealBevel = 0.14f;

        // A door in a floor (K5's seal of the Well, L3's hatch): a dressed stone lid set flush in the floor, not a boulder.
        // An eight-sided block (bevelled edges, a few chips) of clean stone, no moss on it (a sign of the stone people,
        // kept), with a rough stone at each end where it meets the cave floor, and the inscription's three signs in a row,
        // centred on its face and as big as the face allows, so the player can read them standing over it.
        void BuildFloorSeal(int s)
        {
            float w = Cells.width + 0.1f, h = Cells.height;
            var stone = new Material(kit.mats != null && kit.mats.TryGetValue("stone", out var st) && st != null ? st : kit.rock);
            stone.SetFloat("_MossAmount", 0f);
            Mesh("Slab", SealSlab(s, w, h, SealDepth, SealBevel), stone, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                var end = ProcMesh.Rock(s + 17 + side, new Vector3(0.8f, h + 0.25f, SealDepth + 0.2f), 0, 0.18f);
                Mesh("SealEnd", end, kit.rock, new Vector3(side * (w * 0.5f + 0.15f), -0.08f, 0f));
            }
            float sign = Mathf.Min(h * 0.62f, w / (GlyphArt.Count * 1.5f));
            float gap = Mathf.Min(sign * 1.45f, (w - 2f * SealBevel) / GlyphArt.Count);
            for (int i = 0; i < GlyphArt.Count; i++)
                GlyphArt.Put(transform, "Glyph", i, new Vector2(sign, sign), glyphMat, new Vector3((i - 1) * gap, -0.04f, -SealDepth * 0.5f - 0.02f));
        }

        // The seal's block: an octagon (a rectangle with bevelled corners) in x-y, extruded along z, its corners nudged a
        // little and two of them chipped, flat shaded. Centred on the origin.
        static Mesh SealSlab(int seed, float w, float h, float d, float bevel)
        {
            float hw = w * 0.5f, hh = h * 0.5f, hd = d * 0.5f;
            var ring = new List<Vector2>
            {
                new(-hw + bevel, -hh), new(hw - bevel, -hh), new(hw, -hh + bevel), new(hw, hh - bevel),
                new(hw - bevel, hh), new(-hw + bevel, hh), new(-hw, hh - bevel), new(-hw, -hh + bevel),
            };
            int n = ring.Count;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < n; i++)
                {
                    var p = ring[i];
                    float j = 0.03f * ProcMesh.Hash(i, k, 61, seed);
                    // two worn corners of the top edge, one front, one back
                    bool chip = p.y > 0f && ((k == 0 && i == 4) || (k == 1 && i == 6));
                    v.Add(new Vector3(p.x + j, p.y - (chip ? bevel * 0.8f : 0f) + j * 0.5f, k == 0 ? -hd : hd));
                }
            int cf = v.Count; v.Add(new Vector3(0f, 0f, -hd));
            int cb = v.Count; v.Add(new Vector3(0f, 0f, hd));
            for (int i = 0; i < n; i++)
            {
                int a = i, b = (i + 1) % n;
                t.AddRange(new[] { cf, b, a });                          // front face, toward the camera
                t.AddRange(new[] { cb, n + a, n + b });                  // back face
                t.AddRange(new[] { a, b, n + a, b, n + b, n + a });      // the side between front and back
            }
            return ProcMesh.Flat(v, t, "SealSlab" + seed);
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
            if (!CanOpen) return;
            var feet = game.PlayerPosition;
            var b = WorldBounds;
            float dx = Mathf.Max(0f, Mathf.Abs(feet.x - b.center.x) - b.extents.x - 0.65f);
            // a door in a floor (wider than tall, L3's hatch to L10) is read standing on it: the feet rest a skin above its top
            float top = b.max.y + (b.size.x > b.size.y ? 0.6f : 0f);
            bool near = dx <= 1.5f && feet.y >= b.min.y - 0.5f && feet.y <= top;
            glyphMat.SetColor("_Emission", near ? NucleoPalette.Hex("f5b45c") * 0.6f : Color.black);
            if (near) game.Prompt(new Vector3(b.center.x, b.max.y + 0.8f, b.center.z), Loc.T("hud.verb.read"));
            if (near && game.InteractPressed())
            {
                state.SetFlag(Id); openT = 0f;
                glyphMat.SetColor("_Emission", NucleoPalette.Hex("fffbe3"));
                Destroy(solid);
                game.Shake(0.08f);
                // The glyphs wake (a stone chime), then the slab grinds aside, softer than the boss room's gate.
                Nucleo.Audio.NucleoAudio.Current?.Play("glyph_wake", b.center);
                Nucleo.Audio.NucleoAudio.Current?.PlayAfter(0.35f, "gate_open", b.center, 0.8f);

            }
        }
    }
}
