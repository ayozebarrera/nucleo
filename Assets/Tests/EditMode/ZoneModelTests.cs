using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Room grid parsing, doors and saved state (design/progresion-y-mapa.md, La Grieta).</summary>
    public sealed class ZoneModelTests
    {
        static readonly string[] Grid =
        {
            "#####2##",
            "#......#",
            "1..cc..#",
            "1..cc..3",
            "########",
        };

        [Test]
        public void At_UsesRowsFromTheBottom()
        {
            var g = new RoomGrid(Grid);
            Assert.That(g.At(0, 0), Is.EqualTo('#'));
            Assert.That(g.At(0, 1), Is.EqualTo('1'));
            Assert.That(g.At(5, 4), Is.EqualTo('2'));
            Assert.That(g.At(-1, 0), Is.EqualTo('#'));
        }

        [Test]
        public void Groups_FindsConnectedCells()
        {
            var groups = new RoomGrid(Grid).Groups('c');
            Assert.That(groups.Count, Is.EqualTo(1));
            Assert.That(groups[0].Count, Is.EqualTo(4));
        }

        [Test]
        public void DoorSide_DetectsEachEdge()
        {
            var g = new RoomGrid(Grid);
            Assert.That(g.DoorSide('1'), Is.EqualTo('L'));
            Assert.That(g.DoorSide('2'), Is.EqualTo('T'));
            Assert.That(g.DoorSide('3'), Is.EqualTo('R'));
            Assert.That(g.DoorSide('9'), Is.EqualTo('?'));
        }

        [Test]
        public void ArrivalPoint_LeftDoor_StandsJustInsideOnItsLowestRow()
        {
            var p = new RoomGrid(Grid).ArrivalPoint('1', 0.65f);
            Assert.That(p.y, Is.EqualTo(1f));
            Assert.That(p.x, Is.GreaterThan(1f).And.LessThan(2.5f));
        }

        [Test]
        public void ArrivalPoint_BottomDoor_StandsOnTheFloorBesideTheHole()
        {
            string[] g =
            {
                "##########",
                "#........#",
                "#........#",
                "#........#",
                "###..#####",
                "###..#####",
                "###11#####",
            };
            var p = new RoomGrid(g).ArrivalPoint('1', 0.65f);
            Assert.That(p.y, Is.EqualTo(3f));
            Assert.That(p.x, Is.GreaterThan(5f));
        }

        [Test]
        public void RaggedGrid_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new RoomGrid(new[] { "###", "##" }));
        }

        [Test]
        public void GameState_RoundTripsThroughJson()
        {
            var s = new GameState();
            s.Give("PURIFICAR"); s.Give("FRAGMENTO"); s.SetFlag("G1:c:37,4"); s.Visit("G2"); s.Damage(2);
            var t = GameState.FromJson(s.ToJson());
            Assert.That(t.Has("PURIFICAR"), Is.True);
            Assert.That(t.fragments, Is.EqualTo(1));
            Assert.That(t.Flag("G1:c:37,4"), Is.True);
            Assert.That(t.visited, Does.Contain("G2"));
            Assert.That(t.health, Is.EqualTo(3));
        }

        [Test]
        public void GameState_GiveTwice_ReturnsFalse()
        {
            var s = new GameState();
            Assert.That(s.Give("LIANAS"), Is.True);
            Assert.That(s.Give("LIANAS"), Is.False);
        }

        [Test]
        public void GameState_Abilities_FollowKeys()
        {
            var s = new GameState();
            Assert.That(s.Abilities, Is.EqualTo(GiantAbilities.None));
            s.Give("PURIFICAR"); s.Give("FUERZA");
            Assert.That(s.Abilities, Is.EqualTo(GiantAbilities.Purify | GiantAbilities.Ram | GiantAbilities.Break));
        }

        [Test]
        public void GameState_Damage_ToZero_Kills_AndHealRestores()
        {
            var s = new GameState();
            Assert.That(s.Damage(4), Is.False);
            Assert.That(s.Damage(9), Is.True);
            s.Heal();
            Assert.That(s.health, Is.EqualTo(s.maxHealth));
        }

        [Test]
        public void ZoneFile_GrietaParses_AndEveryExitTargetsAnExistingDoor()
        {
            var text = System.IO.File.ReadAllText("Assets/Nucleo/Data/Zones/grieta.json");
            var zone = JsonUtility.FromJson<ZoneDef>(text);
            Assert.That(zone.rooms.Length, Is.EqualTo(13)); // G13 rest room over G4 (decision 2026-12-03); G10 dark lake (built with the Lagos)
            foreach (var r in zone.rooms)
            {
                var g = new RoomGrid(r.grid);
                foreach (var e in r.exits)
                {
                    Assert.That(g.DoorSide(e.door[0]), Is.Not.EqualTo('?'), $"{r.id} door {e.door} not on an edge");
                    var target = zone.Find(e.to);
                    if (target == null) continue; // FIN or a room of another zone (G10 -> L3)
                    var tg = new RoomGrid(target.grid);
                    Assert.That(tg.DoorSide(e.toDoor[0]), Is.Not.EqualTo('?'), $"{r.id}->{e.to}.{e.toDoor} missing");
                    var back = System.Array.Find(target.exits, x => x.door == e.toDoor);
                    Assert.That(back != null && back.to == r.id && back.toDoor == e.door, $"{r.id}.{e.door} -> {e.to}.{e.toDoor} has no matching way back");
                }
            }
        }
    }
}

namespace Nucleo.Tests
{
    /// <summary>Dialogue picking (design/concepto.md: the friend waits at the camp and talks).</summary>
    public sealed class DialogueTests
    {
        static DialogueDef Def() => new DialogueDef
        {
            speaker = "Orin",
            entries = new[]
            {
                new DialogueEntry { id = "hola", once = true, lines = new[] { "a" } },
                new DialogueEntry { id = "leer", needKeys = new[] { "INSCRIPCION" }, lackKeys = new[] { "LEER" }, giveKey = "LEER", lines = new[] { "b" } },
                new DialogueEntry { id = "defecto", lines = new[] { "c" } },
            }
        };

        [Test]
        public void Pick_FirstTime_SaysTheGreeting_ThenNotAgain()
        {
            var d = Def(); var s = new GameState();
            var e = d.Pick(s);
            Assert.That(e.id, Is.EqualTo("hola"));
            DialogueDef.Said(e, s);
            Assert.That(d.Pick(s).id, Is.EqualTo("defecto"));
        }

        [Test]
        public void Pick_WithTheInscription_GivesLeerOnce()
        {
            var d = Def(); var s = new GameState();
            DialogueDef.Said(d.Pick(s), s);
            s.Give("INSCRIPCION");
            var e = d.Pick(s);
            Assert.That(e.id, Is.EqualTo("leer"));
            Assert.That(DialogueDef.Said(e, s), Is.True);
            Assert.That(s.Has("LEER"), Is.True);
            Assert.That(d.Pick(s).id, Is.EqualTo("defecto"));
        }

        [Test]
        public void FriendFile_Parses_AndHasADefault()
        {
            var d = JsonUtility.FromJson<DialogueDef>(System.IO.File.ReadAllText("Assets/Nucleo/Data/Dialogue/amigo.json"));
            Assert.That(d.entries.Length, Is.GreaterThan(3));
            Assert.That(d.Pick(new GameState()), Is.Not.Null);
            var s = new GameState(); foreach (var k in new[] { "PURIFICAR", "LIANAS", "INSCRIPCION", "LEER", "FUERZA" }) s.Give(k);
            foreach (var e in d.entries) if (e.once) s.SetFlag("dlg:" + e.id);
            Assert.That(d.Pick(s), Is.Not.Null);
        }
    }
}
