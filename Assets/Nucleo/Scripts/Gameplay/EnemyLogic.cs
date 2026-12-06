using System;
using UnityEngine;

// Small enemies of La Grieta (design/mapa/plan-v2.md, "Enemigos"; design/concepto.md, "Decisión de combate" and
// "Decisiones sobre el plan v2": destroyed on defeat, back when the room is entered again).
// Values: Assets/Nucleo/Data/enemigos.json (schema in docs/enemigos.md). Pure data and rules, no scene access (unit-tested).

namespace Nucleo.Gameplay
{
    /// <summary>Colours of one source material of an enemy's model: a four-step ramp (hex, from the global palette),
    /// its own light and whether it is a corrupted part (those pulse and light up in telegraphs).</summary>
    [Serializable]
    public sealed class EnemyPaint
    {
        /// <summary>Source material name in the baked model ("*" = every material without its own entry).</summary>
        public string material = "*";
        /// <summary>Ramp: shadow, mid, light, highlight (hex without #).</summary>
        public string shadow = "1c1924", mid = "2e1636", light = "4a2156", high = "6b2d78";
        /// <summary>Own light at rest, as a fraction of <see cref="light"/> (0 = none).</summary>
        public float emission;
        /// <summary>True for corrupted parts.</summary>
        public bool corrupt;
        /// <summary>True for the part that lights up when this species announces an attack (its eyes, its lens, its
        /// lantern...; audit row 15): one brightening in its own <see cref="high"/> colour, never a blink.</summary>
        public bool tell;
    }

    /// <summary>The look every small enemy shares (design/arte/auditoria-salas.md, "Enemigos"): the outline policy.
    /// At rest an enemy has the same outline as the golem and the friend (none of its own); the hull outline is a
    /// signal shown while an attack is telegraphed.</summary>
    [Serializable]
    public sealed class EnemyLook
    {
        /// <summary>Outline hull width at rest (m). 0 = no outline of its own, like the golem.</summary>
        public float outlineRest = 0f;
        /// <summary>Outline hull width while an attack is telegraphed (m): about one game pixel (15 m / 270 px).</summary>
        public float outlineTelegraph = 0.055f;
        /// <summary>Hull colours (hex): its lit colour (also the telegraph glow), its shadow, and the hit flash.</summary>
        public string outlineColor = "d055c9", outlineShadow = "6b2d78", hitColor = "ffd6f7";
        /// <summary>Light of a species' tell part (<see cref="EnemyPaint.tell"/>) at the peak of its tell, as a multiple
        /// of its <c>high</c> colour.</summary>
        public float tellEmission = 1.4f;
    }

    /// <summary>What every small enemy shares. Times in seconds, speeds in m/s, distances in metres (1 cell = 1 m).</summary>
    [Serializable]
    public class EnemyTuning
    {
        /// <summary>Punches it takes (a purifying slam that reaches it counts as <see cref="slamHits"/>).</summary>
        public int hits = 1;
        /// <summary>Hits a purifying slam deals when its wave reaches the enemy.</summary>
        public int slamHits = 1;
        /// <summary>Hearts its body takes on contact (and its attacks).</summary>
        public int damage = 1;
        /// <summary>Knockback when punched: speed and how long it lasts.</summary>
        public float knockbackSpeed = 6f, knockbackTime = 0.15f;
        /// <summary>How long the hit flash lasts.</summary>
        public float hitFlash = 0.1f;
        /// <summary>After a hit it cannot be hit again for this long (one punch never counts twice).</summary>
        public float hitCooldown = 0.12f;
        /// <summary>How long the defeat burst takes to dissolve before the enemy is gone.</summary>
        public float defeatSeconds = 0.45f;
        /// <summary>Sound hooks: NucleoAudio clip names (empty = silent) and volumes.</summary>
        public string telegraphSound = "", attackSound = "", defeatSound = "enemy_defeat";
        /// <summary>Volumes of the three sound hooks.</summary>
        public float telegraphVolume = 0.5f, attackVolume = 0.5f, defeatVolume = 0.7f;
        /// <summary>Hit box (m): width, height and the height of its centre above the enemy's feet (its root). Matched to
        /// the visual size; contact uses it scaled down (Enemy.ContactScale).</summary>
        public float bodyWidth = 1f, bodyHeight = 1f, bodyY = 0.5f;
        /// <summary>Light it gives the chest core when defeated (design/sistemas/recogerse.md § 3.2; 0.05–0.5).</summary>
        public float coreGain = 0.25f;
        /// <summary>Visual size (m): the extent of the rest pose each enemy measures (length, wingspan or height).</summary>
        public float size = 1f;
        /// <summary>Colours per source material of the model (<see cref="EnemyPaint"/>).</summary>
        public EnemyPaint[] paint = Array.Empty<EnemyPaint>();
    }

    /// <summary>Larva de costra: crawls along floors, walls and ceilings; turns back at edges. No attack: only its body hurts.</summary>
    [Serializable]
    public sealed class LarvaTuning : EnemyTuning
    {
        /// <summary>Crawling speed.</summary>
        public float speed = 1.1f;
        /// <summary>After a punch it stops crawling this long (it curls up).</summary>
        public float stunTime = 0.35f;
    }

    /// <summary>Polilla de esporas: sine drift around its home, telegraphs (shrinks and glows), dives at the golem, then
    /// rests a moment where the dive ended (the punish window) and flies back.</summary>
    [Serializable]
    public sealed class PolillaTuning : EnemyTuning
    {
        /// <summary>Drift: half-widths of the figure (x, y) and its period.</summary>
        public float driftX = 1.6f, driftY = 0.5f, driftPeriod = 3.2f;
        /// <summary>It telegraphs when the golem is closer than this (and the cooldown is over).</summary>
        public float triggerRange = 6.5f;
        /// <summary>Telegraph (shrinks and glows), dive speed and longest dive.</summary>
        public float telegraph = 0.6f, diveSpeed = 8.5f, diveTime = 1.0f;
        /// <summary>Rest after the dive (punishable), flight back home, wait before the next telegraph.</summary>
        public float recover = 1.3f, returnSpeed = 2.8f, cooldown = 1.8f;
    }

    /// <summary>Brote espinoso: rooted turret; telegraphs, then spits a seed in an arc at the golem.</summary>
    [Serializable]
    public sealed class BroteTuning : EnemyTuning
    {
        /// <summary>It only spits while the golem is closer than this.</summary>
        public float range = 9f;
        /// <summary>Telegraph (the pod swells and glows), wait after a shot, and the very first wait.</summary>
        public float telegraph = 0.7f, interval = 2.6f, firstDelay = 1.2f;
        /// <summary>The spit itself and the pause after it.</summary>
        public float spit = 0.15f, recover = 0.45f;
        /// <summary>Seed flight time (the arc is solved for it), gravity and size (radius).</summary>
        public float seedFlight = 1.1f, seedGravity = 14f, seedRadius = 0.22f;
        /// <summary>A seed that hits nothing is gone after this long.</summary>
        public float seedLife = 3f;
    }

    /// <summary>The tuning of every small enemy (Assets/Nucleo/Data/enemigos.json).</summary>
    [Serializable]
    public sealed class EnemyCatalog
    {
        /// <summary>Shortest telegraph any enemy attack may have (design/mapa/plan-v2.md: "aviso de ataque ≥ 0,4 s").</summary>
        public const float MinTelegraph = 0.4f;

        /// <summary>Larva de costra.</summary>
        public LarvaTuning larva = new() { hits = 2 };
        /// <summary>Polilla de esporas.</summary>
        public PolillaTuning polilla = new() { hits = 1 };
        /// <summary>Brote espinoso.</summary>
        public BroteTuning brote = new() { hits = 3 };
        /// <summary>Escarabajo acorazado (Bosque Hundido, ForestEnemyLogic.cs).</summary>
        public EscarabajoTuning escarabajo = new() { hits = 2 };
        /// <summary>Raíz acechante.</summary>
        public RaizTuning raiz = new() { hits = 2 };
        /// <summary>Enjambre corrupto (one firefly's tuning; <see cref="EnjambreTuning.count"/> of them).</summary>
        public EnjambreTuning enjambre = new() { hits = 1 };
        /// <summary>Cangrejo de cristal (Lagos Turquesa, LakeEnemyLogic.cs).</summary>
        public CangrejoTuning cangrejo = new() { hits = 3 };
        /// <summary>Medusa de luz (Lagos Turquesa, LakeEnemyLogic.cs).</summary>
        public MedusaTuning medusa = new() { hits = 1 };
        /// <summary>Anguila de las pozas (Aguas muertas and the Lagos, LakeEnemyLogic.cs).</summary>
        public AnguilaTuning anguila = new() { hits = 2 };
        /// <summary>Draco de cornisa (La Cornisa, CornisaEnemyLogic.cs).</summary>
        public DracoTuning draco = new() { hits = 2 };
        /// <summary>Murciélago de raíz (La Sima, SimaEnemyLogic.cs).</summary>
        public MurcielagoTuning murcielago = new() { hits = 1 };
        /// <summary>Escoria (Los Hornos, ZoneEnemyLogic.cs).</summary>
        public EscoriaTuning escoria = new() { hits = 2 };
        /// <summary>Centinela (Las Ruinas, ZoneEnemyLogic.cs).</summary>
        public CentinelaTuning centinela = new() { hits = 3 };

        /// <summary>Shared look (outline policy).</summary>
        public EnemyLook look = new();

        /// <summary>Route pilot only (tools/qa/recorrido.sh): it punches an enemy whose body is closer than this (m).</summary>
        public float pilotReach = 1.5f;


        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static EnemyCatalog FromJson(string json)
        {
            var c = new EnemyCatalog();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>Hits left, the short window after a hit, and defeat. Defeat is final.</summary>
    public sealed class EnemyHealth
    {
        readonly float cooldown;
        float sinceHit = float.MaxValue;

        /// <summary>Hits left.</summary>
        public int Hits { get; private set; }
        /// <summary>True once the hits ran out.</summary>
        public bool Defeated => Hits <= 0;

        /// <summary>Creates the health with <paramref name="hits"/> (at least 1) and the post-hit window.</summary>
        public EnemyHealth(int hits, float hitCooldown) { Hits = Math.Max(1, hits); cooldown = Math.Max(0f, hitCooldown); }

        /// <summary>Advances the clock.</summary>
        public void Tick(float dt) { if (sinceHit < float.MaxValue) sinceHit += dt; }

        /// <summary>Takes <paramref name="amount"/> hits. Returns false (and changes nothing) when already defeated or
        /// inside the post-hit window, unless <paramref name="ignoreCooldown"/> (the Pisotón: a stomp always lands,
        /// pisoton.md § 3.4).</summary>
        public bool Hit(int amount = 1, bool ignoreCooldown = false)
        {
            if (Defeated || (!ignoreCooldown && sinceHit < cooldown) || amount <= 0) return false;
            Hits = Math.Max(0, Hits - amount);
            sinceHit = 0f;
            return true;
        }
    }

    /// <summary>Phases of an enemy attack.</summary>
    public enum AttackPhase { Ready, Telegraph, Active, Recover, Cooldown }

    /// <summary>
    /// The attack rhythm of an enemy: Ready → (Begin) Telegraph → Active → Recover → Cooldown → Ready. The telegraph is
    /// never shorter than <see cref="EnemyCatalog.MinTelegraph"/>. Active ends when its time runs out or the owner calls
    /// <see cref="EndActive"/> (a dive that hit the floor). <see cref="Cancel"/> (stunned, defeated) goes to Cooldown.
    /// </summary>
    public sealed class AttackCycle
    {
        /// <summary>Allowed transitions (the explicit table; anything else is refused).</summary>
        static readonly (AttackPhase from, AttackPhase to)[] Table =
        {
            (AttackPhase.Ready, AttackPhase.Telegraph),
            (AttackPhase.Telegraph, AttackPhase.Active),
            (AttackPhase.Active, AttackPhase.Recover),
            (AttackPhase.Recover, AttackPhase.Cooldown),
            (AttackPhase.Cooldown, AttackPhase.Ready),
            (AttackPhase.Telegraph, AttackPhase.Cooldown), // cancelled
            (AttackPhase.Active, AttackPhase.Cooldown),    // cancelled
        };

        readonly float telegraph, active, recover, cooldown;

        /// <summary>Current phase.</summary>
        public AttackPhase Phase { get; private set; }
        /// <summary>Seconds spent in the current phase.</summary>
        public float Elapsed { get; private set; }
        /// <summary>The telegraph length actually used (clamped to the minimum).</summary>
        public float TelegraphTime => telegraph;
        /// <summary>0..1 through the telegraph (0 outside it).</summary>
        public float TelegraphProgress => Phase == AttackPhase.Telegraph ? Mathf.Clamp01(Elapsed / telegraph) : 0f;

        /// <summary>Creates the cycle. <paramref name="startDelay"/> &gt; 0 starts in Cooldown for that long.</summary>
        public AttackCycle(float telegraph, float active, float recover, float cooldown, float startDelay = 0f)
        {
            this.telegraph = Mathf.Max(EnemyCatalog.MinTelegraph, telegraph);
            this.active = Mathf.Max(0.01f, active); this.recover = Mathf.Max(0f, recover); this.cooldown = Mathf.Max(0f, cooldown);
            Phase = startDelay > 0f ? AttackPhase.Cooldown : AttackPhase.Ready;
            firstCooldown = startDelay;
        }

        float firstCooldown;

        /// <summary>True when <paramref name="from"/> → <paramref name="to"/> is in the table.</summary>
        public static bool Allowed(AttackPhase from, AttackPhase to) => Array.IndexOf(Table, (from, to)) >= 0;

        bool Go(AttackPhase to)
        {
            if (!Allowed(Phase, to)) return false;
            Phase = to; Elapsed = 0f;
            return true;
        }

        /// <summary>Starts the telegraph (only from Ready).</summary>
        public bool Begin() => Go(AttackPhase.Telegraph);

        /// <summary>Ends the active phase early (the attack is over: the dive hit something, the seed is out).</summary>
        public bool EndActive() => Phase == AttackPhase.Active && Go(AttackPhase.Recover);

        /// <summary>Drops a telegraph or an attack in progress (stunned): straight to the cooldown.</summary>
        public bool Cancel() => (Phase == AttackPhase.Telegraph || Phase == AttackPhase.Active) && Go(AttackPhase.Cooldown);

        /// <summary>Advances time; returns the phase entered this tick (or null). At most one transition per tick.</summary>
        public AttackPhase? Tick(float dt)
        {
            Elapsed += dt;
            float limit = Phase switch
            {
                AttackPhase.Telegraph => telegraph,
                AttackPhase.Active => active,
                AttackPhase.Recover => recover,
                AttackPhase.Cooldown => firstCooldown > 0f ? firstCooldown : cooldown,
                _ => float.MaxValue,
            };
            if (Elapsed < limit) return null;
            var next = Phase switch
            {
                AttackPhase.Telegraph => AttackPhase.Active,
                AttackPhase.Active => AttackPhase.Recover,
                AttackPhase.Recover => AttackPhase.Cooldown,
                _ => AttackPhase.Ready,
            };
            if (Phase == AttackPhase.Cooldown) firstCooldown = 0f;
            Go(next);
            return next;
        }
    }

    /// <summary>
    /// The larva's walk over the cells of a room (x right, y up, 1 cell = 1 m). It always stands in an air cell with a
    /// solid cell on its back (<see cref="Normal"/> points away from that surface) and walks along <see cref="Dir"/>.
    /// At a wall ahead (inner corner) it turns onto the wall; at an edge (no surface under the next cell) it turns back.
    /// So it climbs walls and walks ceilings, but never wraps round an outer corner or leaves its surface.
    /// </summary>
    public sealed class SurfaceCrawler
    {
        readonly Func<int, int, bool> solid;
        readonly Func<int, int, bool> forbidden;

        /// <summary>Cell it stands in.</summary>
        public Vector2Int Cell { get; private set; }
        /// <summary>Away from the surface it clings to (up on a floor, down on a ceiling).</summary>
        public Vector2Int Normal { get; private set; }
        /// <summary>Walking direction (perpendicular to <see cref="Normal"/>).</summary>
        public Vector2Int Dir { get; private set; }
        /// <summary>0..1 of the way to the next cell.</summary>
        public float Progress { get; private set; }
        /// <summary>Turns taken so far (inner corners and edges), for tests and logs.</summary>
        public int Turns { get; private set; }

        /// <summary>Places the crawler in <paramref name="cell"/>. It picks the surface itself (floor first, then
        /// ceiling, then walls) and starts walking along <paramref name="preferredDir"/> when it can.
        /// <paramref name="offLimits"/> (optional): air cells it never walks into (it turns back as at an edge),
        /// e.g. near doors, so it never waits where the golem arrives.</summary>
        public SurfaceCrawler(Func<int, int, bool> isSolid, Vector2Int cell, int preferredDir = 1, Func<int, int, bool> offLimits = null)
        {
            solid = isSolid; forbidden = offLimits; Cell = cell;
            var down = Vector2Int.down;
            if (solid(cell.x, cell.y - 1)) Normal = Vector2Int.up;
            else if (solid(cell.x, cell.y + 1)) Normal = Vector2Int.down;
            else if (solid(cell.x - 1, cell.y)) Normal = Vector2Int.right;
            else if (solid(cell.x + 1, cell.y)) Normal = Vector2Int.left;
            else Normal = Vector2Int.up; // floating: treat as floor (it will turn at once)
            Dir = Normal.y != 0 ? new Vector2Int(preferredDir >= 0 ? 1 : -1, 0) : new Vector2Int(0, preferredDir >= 0 ? 1 : -1);
            _ = down;
            Decide();
        }

        bool S(Vector2Int c) => solid(c.x, c.y);

        /// <summary>World-ish position on the surface (cell units): the middle of the face it clings to, moved along Dir by Progress.</summary>
        public Vector2 Position
        {
            get
            {
                var centre = new Vector2(Cell.x + 0.5f, Cell.y + 0.5f) - (Vector2)Normal * 0.5f;
                return centre + (Vector2)Dir * Progress;
            }
        }

        /// <summary>Turns the walk round (a punch from the front shoves it back).</summary>
        public void Reverse()
        {
            if (Progress > 0f) { Cell += Dir; Progress = 1f - Progress; }
            Dir = -Dir; Turns++;
            if (Progress <= 0f) Decide();
        }

        // At the start of a cell: turn onto a wall ahead, or back at an edge, until a step is possible (4 tries).
        void Decide()
        {
            for (int i = 0; i < 4; i++)
            {
                var ahead = Cell + Dir;
                if (S(ahead)) { var n = Normal; Normal = -Dir; Dir = n; Turns++; continue; }   // inner corner: onto the wall
                if (!S(ahead - Normal) || (forbidden != null && forbidden(ahead.x, ahead.y))) { Dir = -Dir; Turns++; continue; } // edge: back
                return;
            }
        }

        /// <summary>True while the cell on its back is solid (false when what it clung to is gone: purified crust).</summary>
        public bool Supported => S(Cell - Normal);

        /// <summary>Drops straight down from its cell onto the first floor below (at most <paramref name="maxDrop"/> cells),
        /// standing on it. Returns false if there is none.</summary>
        public bool DropToFloor(int maxDrop = 64)
        {
            for (int y = Cell.y; y > Cell.y - maxDrop; y--)
            {
                if (S(new Vector2Int(Cell.x, y))) return false;
                if (S(new Vector2Int(Cell.x, y - 1)))
                {
                    Cell = new Vector2Int(Cell.x, y); Normal = Vector2Int.up; Progress = 0f;
                    Dir = new Vector2Int(Dir.x != 0 ? Dir.x : 1, 0);
                    Decide();
                    return true;
                }
            }
            return false;
        }

        /// <summary>Walks <paramref name="distance"/> cells along the surface.</summary>
        public void Step(float distance)
        {
            if (distance <= 0f) return;
            Progress += distance;
            int guard = 0;
            while (Progress >= 1f && guard++ < 64)
            {
                Progress -= 1f;
                Cell += Dir;
                Decide();
            }
        }
    }

    /// <summary>The seed's arc: launch velocity that lands on a target after a set flight time under gravity.</summary>
    public static class Ballistics
    {
        /// <summary>Velocity from <paramref name="from"/> that reaches <paramref name="to"/> after <paramref name="time"/> s
        /// with gravity <paramref name="gravity"/> (m/s², positive = down).</summary>
        public static Vector2 Launch(Vector2 from, Vector2 to, float time, float gravity)
        {
            time = Mathf.Max(0.05f, time);
            var d = to - from;
            return new Vector2(d.x / time, (d.y + 0.5f * gravity * time * time) / time);
        }

        /// <summary>Position after <paramref name="t"/> s.</summary>
        public static Vector2 At(Vector2 from, Vector2 velocity, float gravity, float t) =>
            from + velocity * t + 0.5f * new Vector2(0f, -gravity) * t * t;
    }
}
