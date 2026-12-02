using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// 'e' Larva de costra (design/mapa/plan-v2.md): a corrupted grub-snake (Quaternius "Snake", CC0) that crawls along
    /// floors, up walls and across ceilings (<see cref="SurfaceCrawler"/>) and turns back at edges. It never attacks: only
    /// its body hurts. 2 hits; a punch shoves it back along its surface and it curls up for a moment.
    /// </summary>
    public sealed class LarvaEnemy : Enemy
    {
        LarvaTuning L;
        SurfaceCrawler crawler;
        float stunT;
        Quaternion surfaceRot;
        bool placed;

        /// <inheritdoc/>
        protected override EnemyTuning Tuning(EnemyCatalog c) => c.larva;
        /// <inheritdoc/>
        protected override string ModelName => "larva";
        /// <inheritdoc/>
        protected override float Size => 1.25f;
        /// <inheritdoc/>
        protected override (int count, float length) Growths => (3, 0.3f);
        /// <inheritdoc/>
        protected override (Vector2 size, Vector2 centre) Body => (new Vector2(1.1f, 0.95f), new Vector2(0f, 0.45f)); // taller than the body: a low enemy must still meet the punch

        /// <inheritdoc/>
        protected override (string s, string m, string l, string h, float emission, bool corrupt) Paint(string src) => src switch
        {
            // living base: a pale, dull grub skin; corruption: violet back and magenta markings that glow
            "DarkGreen" => ("2e1636", "4a2156", "6b2d78", "8f4a9c", 0f, false),
            "LightGreen" => ("5a4a3e", "8a7560", "b09a7a", "d4c29e", 0f, false),
            "Purple" or "Red" or "DarkRed" => ("6b2d78", "9c3c9e", "d055c9", "f29be6", 0.3f, true),
            "Yellow" => ("9c3c9e", "d055c9", "f29be6", "ffd6f7", 0.6f, true),
            _ => ("1c1924", "2e1636", "4a2156", "6b2d78", 0f, false),
        };

        /// <inheritdoc/>
        protected override void Setup()
        {
            L = (LarvaTuning)T;
            var cell = new Vector2Int(Mathf.FloorToInt(Cells.xMin), Mathf.FloorToInt(Cells.yMin));
            crawler = new SurfaceCrawler(SolidCell, cell, (seed & 1) == 0 ? 1 : -1, NearDoor);
            crawler.Step(Mathf.Abs(ProcMesh01()) * 0.9f); // not all in step
            anim.Play("walk", true, true, ProcMesh01());
            Place(1f);
        }

        // Cells within DoorClearance of a door are off limits: it never waits where the golem walks in.
        bool NearDoor(int x, int y)
        {
            var g = room.Grid;
            for (int dy = -DoorClearance; dy <= DoorClearance; dy++)
                for (int dx = -DoorClearance; dx <= DoorClearance; dx++)
                    if (char.IsDigit(g.At(x + dx, y + dy))) return true;
            return false;
        }

        const int DoorClearance = 3;

        float ProcMesh01() => Mathf.Abs(Nucleo.VisualTest.ProcMesh.Hash(seed, 9, 9, 9));

        /// <inheritdoc/>
        protected override void Think(float dt)
        {
            if (stunT > 0f) stunT -= dt;
            if (!crawler.Supported) crawler.DropToFloor(); // its wall was purified away: it falls to the floor
            float speed = knockT > 0f ? T.knockbackSpeed : stunT > 0f ? 0f : L.speed;
            crawler.Step(speed * dt);
            if (speed > 0f) { anim.Play("walk", true); anim.Speed = Mathf.Clamp(speed / Mathf.Max(0.1f, L.speed), 0.5f, 3f); }
            else { anim.Play("idle", true); anim.Speed = 1f; }
            Place(1f - Mathf.Exp(-16f * dt));
        }

        // Pose on the surface: tilted so its belly is on the surface, facing its walking direction; smoothed so inner
        // corners read as a turn, not a jump.
        void Place(float k)
        {
            var n = crawler.Normal;
            float angle = Mathf.Atan2(-n.x, n.y) * Mathf.Rad2Deg;
            surfaceRot = Quaternion.Euler(0f, 0f, angle);
            var p = room.transform.TransformPoint(new Vector3(crawler.Position.x, crawler.Position.y, 0f));
            if (!placed) { pose.position = p; pose.rotation = surfaceRot; placed = true; }
            else { pose.position = Vector3.Lerp(pose.position, p, k); pose.rotation = Quaternion.Slerp(pose.rotation, surfaceRot, k); }
            var local = Quaternion.Inverse(surfaceRot) * new Vector3(crawler.Dir.x, crawler.Dir.y, 0f);
            Face(local.x >= 0f ? 1 : -1);
        }

        /// <inheritdoc/>
        protected override void OnHit(Vector3 from)
        {
            // shoved away along its surface when it walks on a floor or a ceiling; on a wall it just curls up
            if (crawler.Dir.x != 0)
            {
                int away = HurtBounds.center.x >= from.x ? 1 : -1;
                if (crawler.Dir.x != away) crawler.Reverse();
            }
            else knockT = 0f;
            stunT = T.knockbackTime + L.stunTime;
        }
    }
}
