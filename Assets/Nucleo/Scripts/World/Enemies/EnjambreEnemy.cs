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
    /// close to the nest, barely moving. Its turn (telegraph, audit row 15): it stops, pulls back away from the golem
    /// with its wings folded up (the moth's "attack" clip held) and its body tipped toward him, and its lantern flares
    /// once; then it dives straight at the golem, rests where it ended (punishable) and flies back. Its size never
    /// changes. 1 hit.
    /// </summary>
    public sealed class FireflyEnemy : Enemy
    {
        EnjambreEnemy swarm;
        EnjambreTuning J;
        AttackCycle cycle;
        int index, count;
        Vector3 pos, diveVel;
        float phase, rx, ry, tilt;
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
        protected override float Measure(Bounds rest) => rest.size.z;
        /// <inheritdoc/>
        protected override float FacingYaw => 80f;
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (1, 0.14f);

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
            float tiltTo = 0f;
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
                    // it draws back from the golem, wings folded up, body tipped toward him: the lantern flares
                    float k = cycle.TelegraphProgress, w = EnemyTells.WindUp(k);
                    glow = k;
                    Face(golem.x >= pos.x ? 1 : -1);
                    if (anim.ClipName != "attack") anim.Play("attack", false, true);
                    anim.Speed = 0f; anim.Seek(0.2f * w);
                    var away = pos - golem; away.z = 0f;
                    if (away.sqrMagnitude > 1e-4f) pos += away.normalized * (0.35f / Mathf.Max(0.2f, J.telegraph) * dt * (1f - w * 0.6f));
                    tiltTo = EnemyTells.Tilt(25f, w);
                    break;
                }
                case AttackPhase.Active:
                {
                    if (entered == AttackPhase.Active)
                    {
                        var d = golem - pos; d.z = 0f;
                        diveVel = d.normalized * J.diveSpeed; flying = true;
                        anim.Speed = 1f;
                        Sound(T.attackSound, T.attackVolume);
                    }
                    var next = pos + diveVel * dt;
                    if (SolidPoint(next + diveVel.normalized * 0.25f)) cycle.EndActive();
                    else pos = next;
                    glow = 1f; tiltTo = EnemyTells.Tilt(25f, 1f);
                    break;
                }
                case AttackPhase.Recover:
                    anim.Play("fly", true); anim.Speed = 0.4f;
                    glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
                    break;
            }
            if (knockT > 0f) pos += (Vector3)(knock * dt);
            tilt = Mathf.MoveTowards(tilt, tiltTo, 150f * dt);
            pose.position = pos;
            pose.localRotation = Quaternion.Euler(0f, 0f, -facing * tilt);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from) => cycle.Cancel();
    }
}
