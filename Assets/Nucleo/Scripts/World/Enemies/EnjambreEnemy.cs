using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'j' Enjambre corrupto (design/zonas/bosque-hundido-m3.md, B5: "uno a uno, un golpe cada uno; limpiar antes de
    /// purificar"): the nest that builds 4-6 corrupted fireflies (<see cref="FireflyEnemy"/>) and gives them their turns.
    /// Where the room has a wake line (enemigos.json <c>enjambre.wake</c>, B5 at x 22) they sleep on the nest until the
    /// golem passes it. The nest the heart heals (<c>enjambre.nests</c>) is not built again once CORAZON is set (BD4,
    /// <see cref="WorldLocks.Heart"/>). One firefly at a time telegraphs and dives (<see cref="SwarmRules.NextDiver"/>).
    /// </summary>
    public sealed class EnjambreEnemy : RoomEntity
    {
        FireflyEnemy[] flies;
        EnjambreTuning J;
        ZoneGame game;
        float? wakeX;
        bool awake;
        int last = -1;
        float gapT;

        /// <summary>The nest (world) the fireflies circle.</summary>
        public Vector3 Nest { get; private set; }
        /// <summary>True once the swarm woke up.</summary>
        public bool Awake => awake;

        /// <inheritdoc/>
        protected override void Build()
        {
            game = ZoneGame.Current;
            if (game == null) { gameObject.SetActive(false); return; }
            J = game.Enemies.enjambre;
            string roomId = room.Def.id;
            if (!SwarmRules.Spawns(J, roomId, state.Has(WorldLocks.Heart)))
            {
                Debug.Log($"[Enemy] {name} nest healed (CORAZON): no swarm");
                gameObject.SetActive(false); return;
            }
            Nest = room.transform.TransformPoint(new Vector3(Cells.center.x, Cells.center.y, 0f));
            wakeX = SwarmRules.WakeX(J, roomId);
            awake = wakeX == null;
            int n = SwarmRules.Count(J);
            flies = new FireflyEnemy[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject($"{name}_luciernaga{i}");
                go.transform.SetParent(room.transform, false);
                go.transform.position = Nest;
                var f = go.AddComponent<FireflyEnemy>();
                f.Join(this, i, n);
                f.Init(room, kit, $"{Id}:{i}", 'j', Cells, state);
                room.Entities.Add(f);
                flies[i] = f;
            }
        }

        void Update()
        {
            if (flies == null || game == null) return;
            if (!awake && wakeX.HasValue)
            {
                float gx = room.transform.InverseTransformPoint(game.PlayerPosition).x;
                if (SwarmRules.Wakes(wakeX.Value, Cells.center.x, gx)) { awake = true; Debug.Log($"[Enemy] {name} wakes t={Time.time:F2}"); }
            }
            if (!awake) return;
            var alive = new bool[flies.Length]; var ready = new bool[flies.Length]; bool busy = false;
            for (int i = 0; i < flies.Length; i++)
            {
                alive[i] = flies[i] != null && flies[i].Alive;
                ready[i] = alive[i] && flies[i].Ready;
                busy |= alive[i] && flies[i].Busy;
            }
            if (busy) { gapT = J.gap; return; }
            if ((gapT -= Time.deltaTime) > 0f) return;
            if ((game.PlayerBounds.center - Nest).sqrMagnitude > J.triggerRange * J.triggerRange) return;
            int next = SwarmRules.NextDiver(alive, ready, false, last);
            if (next < 0) return;
            last = next;
            flies[next].Launch();
        }
    }

    /// <summary>
    /// One corrupted firefly of an <see cref="EnjambreEnemy"/>: the moth model (Quaternius "Wasp", CC0) small, dark, with
    /// a sickly lantern under violet corruption. It circles the nest (each on its own phase and radius); asleep it hovers
    /// close to the nest, barely moving. Its turn: telegraph (it stops, swells and its lantern flares, ≥ 0.4 s), dives
    /// straight at the golem, rests where it ended (punishable) and flies back. 1 hit.
    /// </summary>
    public sealed class FireflyEnemy : Enemy
    {
        EnjambreEnemy swarm;
        EnjambreTuning J;
        AttackCycle cycle;
        int index, count;
        Vector3 pos, diveVel;
        float phase, rx, ry;
        bool flying;

        /// <summary>Sets the swarm and its place in it (before Init).</summary>
        public void Join(EnjambreEnemy s, int i, int n) { swarm = s; index = i; count = n; }

        /// <summary>True when it can start a dive (back on its circle).</summary>
        public bool Ready => cycle != null && cycle.Phase == AttackPhase.Ready && !flying;
        /// <summary>True while telegraphing, diving, resting or flying back.</summary>
        public bool Busy => cycle != null && (cycle.Phase != AttackPhase.Ready || flying);

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.enjambre;
        /// <inheritdoc/>
        protected override string ModelName => "polilla";
        /// <inheritdoc/>
        protected override float Size => 0.8f;
        /// <inheritdoc/>
        protected override float Measure(Bounds rest) => rest.size.z;
        /// <inheritdoc/>
        protected override float FacingYaw => 80f;
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (1, 0.14f);

        /// <inheritdoc/>
        protected override (string s, string m, string l, string h, float emission, bool corrupt) Paint(string src) => src switch
        {
            // living base: a small dark firefly with smoky wings; its lantern (the moth's stripes) is a living
            // yellow-green light gone sick, ringed by violet corruption that pulses
            "Black" => ("0e0a12", "1c1924", "2e2a36", "3f3b45", 0f, false),
            "Orange" => ("1c1924", "2e2a36", "3f3b45", "5f5a5c", 0f, false),
            "Yellow" => ("6b2d78", "a9c47a", "d4e3a0", "f4faf4", 0.9f, true),
            "LightBlue" => ("2e2a36", "5f5a5c", "837b75", "a99f8f", 0f, false),
            _ => ("2e1636", "4a2156", "6b2d78", "9c3c9e", 0f, false),
        };

        /// <inheritdoc/>
        protected override void Setup()
        {
            J = (EnjambreTuning)T;
            phase = index / (float)Mathf.Max(1, count) * Mathf.PI * 2f + 0.4f * ProcMesh.Hash(seed, 1, 1, 1);
            rx = J.orbitX * (0.75f + 0.4f * Mathf.Abs(ProcMesh.Hash(seed, 2, 2, 2)));
            ry = J.orbitY * (0.7f + 0.5f * Mathf.Abs(ProcMesh.Hash(seed, 3, 3, 3)));
            cycle = new AttackCycle(J.telegraph, J.diveTime, J.recover, 0.01f);
            pos = Orbit(0f);
            anim.Play("fly", true, true, Mathf.Abs(ProcMesh.Hash(seed, 4, 4, 4)));
            pose.position = pos;
            Face(-1);
        }

        Vector3 Orbit(float t)
        {
            float sleep = swarm != null && swarm.Awake ? 1f : 0.25f;
            float w = Mathf.PI * 2f / Mathf.Max(0.5f, J.orbitPeriod) * (index % 2 == 0 ? 1f : -1f) * (0.4f + 0.6f * sleep);
            var nest = swarm != null ? swarm.Nest : pose.position;
            return nest + new Vector3(rx * sleep * Mathf.Cos(w * t + phase), ry * sleep * Mathf.Sin(w * t * 1.3f + phase) + 0.2f, 0f);
        }

        /// <summary>Its turn: starts the telegraph.</summary>
        public void Launch()
        {
            if (!Ready || !cycle.Begin()) return;
            Debug.Log($"[Enemy] {name} telegraph t={Time.time:F2}");
            Sound(T.telegraphSound, T.telegraphVolume);
        }

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            var entered = cycle.Tick(dt);
            var golem = Golem;
            float scale = 1f;
            switch (cycle.Phase)
            {
                case AttackPhase.Ready:
                case AttackPhase.Cooldown:
                {
                    var target = Orbit(Time.time);
                    float speed = flying ? J.returnSpeed : J.returnSpeed * 2f;
                    pos = Vector3.MoveTowards(pos, target, speed * dt);
                    if ((pos - target).sqrMagnitude < 0.04f) flying = false;
                    Face(golem.x >= pos.x ? 1 : -1);
                    anim.Play("fly", true); anim.Speed = swarm != null && swarm.Awake ? 1.2f : 0.5f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 3f);
                    break;
                }
                case AttackPhase.Telegraph:
                {
                    float k = cycle.TelegraphProgress;
                    scale = 1f + 0.25f * k; glow = k;
                    Face(golem.x >= pos.x ? 1 : -1);
                    anim.Speed = 2f;
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active)
                    {
                        var d = golem - pos; d.z = 0f;
                        diveVel = d.normalized * J.diveSpeed; flying = true;
                        Sound(T.attackSound, T.attackVolume);
                    }
                    var next = pos + diveVel * dt;
                    if (SolidPoint(next + diveVel.normalized * 0.25f)) cycle.EndActive();
                    else pos = next;
                    glow = 1f;
                    break;
                }
                case AttackPhase.Recover:
                    anim.Speed = 0.4f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
            }
            if (knockT > 0f) pos += (Vector3)(knock * dt);
            pose.position = cycle.Phase == AttackPhase.Telegraph ? pos + new Vector3(0.03f * Mathf.Sin(Time.time * 70f), 0f, 0f) : pos;
            pose.localScale = Vector3.one * scale;
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => cycle.Cancel();
    }
}
