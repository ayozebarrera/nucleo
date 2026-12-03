using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The friend's camp that grows (design/narrativa/campamento-y-peticiones.md, phase 1): what the camp shows
    /// for a game state, the requests, and the "two camp conversations per visit" rule, over the shipped data.</summary>
    public sealed class CampTests
    {
        const string Stone = "PIEDRA_LUZ", Seed = "SEMILLA";
        const int JarGrieta = 0, JarBosque = 1, ReqStone = 0, ReqSeed = 1;

        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));
        static DialogueDef Friend() => JsonUtility.FromJson<DialogueDef>(Data("Dialogue/amigo.json"));
        static CampConfig Config() => CampConfig.FromJson(Data("campamento.json"));

        /// <summary>A save after the prologue, back in G1 for the first time: the friend is down, nothing said yet.</summary>
        static GameState FirstReturn(params string[] keys)
        {
            var s = new GameState();
            s.SetFlag(Camp.FriendUpFlag); s.SetFlag(Camp.FriendDownFlag);
            foreach (var k in keys) s.Give(k);
            return s;
        }

        /// <summary>Talks to the friend until he has nothing new, like a player pressing "talk" again and again in one
        /// visit. Returns the ids said, in order.</summary>
        static List<string> TalkUntilNothingNew(DialogueDef d, GameState s, int limit = 20)
        {
            var said = new List<string>(); int paced = 0;
            for (int i = 0; i < limit; i++)
            {
                var e = d.Pick(s, paced);
                if (e == null || !e.once) break;
                DialogueDef.Said(e, s); said.Add(e.id);
                if (e.paced) paced++;
            }
            return said;
        }

        [Test]
        public void ShippedData_PointsAtRealDialogueEntries()
        {
            Assert.That(Config().Validate(Friend()), Is.Empty);
        }

        [Test]
        public void ShippedData_PhaseOne_FourJarsTwoDrawingsTwoRequests()
        {
            var c = Config();
            Assert.That(c.jars.Length, Is.EqualTo(4), "four jars promise four zones (§ 3.2)");
            Assert.That(c.drawings.Length, Is.EqualTo(2));
            Assert.That(Array.ConvertAll(c.requests, r => r.key), Is.EqualTo(new[] { Stone, Seed }));
        }

        [Test]
        public void Stage_FirstArrival_OnlyTheLantern()
        {
            var s = new GameState(); s.SetFlag(Camp.FriendUpFlag);
            Assert.That(Camp.Stage(s, Config()).camp, Is.False);
        }

        [Test]
        public void Stage_FirstReturn_CampWithEmptyJarsAndEmptyRope()
        {
            var st = Camp.Stage(FirstReturn(), Config());
            Assert.That(st.camp, Is.True);
            Assert.That(st.jars, Is.All.False);
            Assert.That(st.drawings, Is.All.False);
            Assert.That(st.requests, Is.All.EqualTo(CampRequestState.Closed));
            Assert.That(st.carried, Is.All.False);
        }

        [Test]
        public void Stage_ZoneCuredButNotTold_JarStaysEmpty()
        {
            // § 5 rule 4: without talking to the friend nothing appears
            Assert.That(Camp.Stage(FirstReturn("LIANAS"), Config()).jars[JarGrieta], Is.False);
        }

        [Test]
        public void Stage_JarFillsWhenTheFriendTakesTheMoss()
        {
            var s = FirstReturn("LIANAS"); s.SetFlag("dlg:brizna-grieta");
            var st = Camp.Stage(s, Config());
            Assert.That(st.jars[JarGrieta], Is.True);
            Assert.That(st.jars[JarBosque], Is.False);
        }

        [Test]
        public void Stage_DrawingsHangOnePerMemoryTold()
        {
            var s = FirstReturn("MEMORIA_1", "MEMORIA_2"); s.SetFlag("dlg:recuerdo-1");
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(new[] { true, false }));
            s.SetFlag("dlg:recuerdo-2");
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(new[] { true, true }));
        }

        [Test]
        public void Request_AskedThenCarriedThenDelivered()
        {
            var c = Config(); var s = FirstReturn();
            s.SetFlag("dlg:pide-piedra");
            Assert.That(Camp.Stage(s, c).requests[ReqStone], Is.EqualTo(CampRequestState.Open));
            Assert.That(Camp.Stage(s, c).carried[ReqStone], Is.False);
            s.Give(Stone);
            Assert.That(Camp.Stage(s, c).requests[ReqStone], Is.EqualTo(CampRequestState.Open), "carrying it does not fill the site");
            Assert.That(Camp.Stage(s, c).carried[ReqStone], Is.True);
            s.SetFlag("dlg:trae-piedra");
            Assert.That(Camp.Stage(s, c).requests[ReqStone], Is.EqualTo(CampRequestState.Delivered));
            Assert.That(Camp.Stage(s, c).carried[ReqStone], Is.False, "delivered: off the shoulder");
            Assert.That(Camp.Stage(s, c).requests[ReqSeed], Is.EqualTo(CampRequestState.Closed));
        }

        [Test]
        public void Request_DeliveredWithoutBeingAsked_SiteAppearsFull()
        {
            var s = FirstReturn(Seed); s.SetFlag("dlg:trae-semilla");
            Assert.That(Camp.Stage(s, Config()).requests[ReqSeed], Is.EqualTo(CampRequestState.Delivered));
        }

        [Test]
        public void Dialogue_ItemPickedBeforeTheRequest_IsDeliveredAndNeverAskedFor()
        {
            var d = Friend(); var s = FirstReturn(Stone);
            var said = TalkUntilNothingNew(d, s);
            Assert.That(said, Does.Contain("trae-piedra"));
            Assert.That(said, Does.Not.Contain("pide-piedra"));
            // on later visits he still never asks (lackKeys: the key stays held)
            Assert.That(TalkUntilNothingNew(d, s), Does.Not.Contain("pide-piedra"));
        }

        [Test]
        public void Dialogue_GreetingComesBeforeTheFirstRequest()
        {
            var d = Friend(); var s = FirstReturn("PURIFICAR");
            Assert.That(TalkUntilNothingNew(d, s), Is.EqualTo(new[] { "hola", "pide-piedra" }));
            Assert.That(d.Pick(s).once, Is.False, "then the hints of today");
        }

        [Test]
        public void Dialogue_SeedIsAskedOnlyOnceTheDescentIsOpen()
        {
            var d = Friend(); var s = FirstReturn("PURIFICAR"); TalkUntilNothingNew(d, s);
            Assert.That(d.HasNews(s), Is.False);
            s.SetFlag("G11:boss");
            Assert.That(d.Pick(s).id, Is.EqualTo("pide-semilla"));
        }

        [Test]
        public void Dialogue_OrderInOneVisit_HandFirstThenMemoriesThenJarsThenRequests()
        {
            var d = Friend(); d.maxPacedPerVisit = 0; // the order alone
            var s = FirstReturn("PURIFICAR", "LIANAS", "MEMORIA_1", Stone); s.SetFlag("dlg:hola");
            Assert.That(TalkUntilNothingNew(d, s), Is.EqualTo(new[] { "trae-piedra", "recuerdo-1", "brizna-grieta" }));
        }

        [Test]
        public void Pace_AtMostTwoCampEntriesPerVisit_TheRestWaitForTheNext()
        {
            var d = Friend();
            Assert.That(d.maxPacedPerVisit, Is.EqualTo(2));
            var s = FirstReturn("PURIFICAR", "LIANAS", "MEMORIA_1");
            // first return: greeting (never counted), memory and moss; the request waits
            Assert.That(TalkUntilNothingNew(d, s), Is.EqualTo(new[] { "hola", "recuerdo-1", "brizna-grieta" }));
            Assert.That(d.HasNews(s, 2), Is.False, "full visit: he does not wave");
            // next visit: the count starts again
            Assert.That(d.HasNews(s, 0), Is.True);
            Assert.That(TalkUntilNothingNew(d, s), Is.EqualTo(new[] { "pide-piedra" }));
        }

        [Test]
        public void Pace_DeliveriesNeverCountNorWait()
        {
            var d = Friend();
            var s = FirstReturn("PURIFICAR", Stone, Seed); s.SetFlag("dlg:hola");
            Assert.That(d.Pick(s, d.maxPacedPerVisit).id, Is.EqualTo("trae-piedra"));
            foreach (var e in d.entries)
                if (e.id == "hola" || e.id == "inscripcion" || e.id.StartsWith("trae-", StringComparison.Ordinal))
                    Assert.That(e.paced, Is.False, e.id);
                else if (e.id.StartsWith("recuerdo-", StringComparison.Ordinal) || e.id.StartsWith("brizna-", StringComparison.Ordinal) || e.id.StartsWith("pide-", StringComparison.Ordinal))
                    Assert.That(e.paced && e.once, Is.True, e.id);
        }

        [Test]
        public void Pace_OldSave_SaysItsPendingEntriesTwoPerVisit()
        {
            var d = Friend();
            var s = FirstReturn("PURIFICAR", "LIANAS", "INSCRIPCION", "LEER", "MEMORIA_1", "MEMORIA_2", "CORAZON");
            s.SetFlag("dlg:hola"); s.SetFlag("G11:boss");
            var all = new List<string>(); int visits = 0;
            while (d.HasNews(s) && visits < 10) { var v = TalkUntilNothingNew(d, s); Assert.That(v.Count, Is.LessThanOrEqualTo(2)); all.AddRange(v); visits++; }
            Assert.That(all, Is.EqualTo(new[] { "recuerdo-1", "recuerdo-2", "brizna-grieta", "brizna-bosque", "pide-piedra", "pide-semilla" }));
            Assert.That(visits, Is.EqualTo(3));
        }

        [Test]
        public void Dialogue_LaterPhases_CannotBeSaidWithWhatTheBuiltZonesGive()
        {
            // § 6.2: the entries of phases 2 and 3 sit in the file harmlessly only if nothing built gives their keys
            var given = new HashSet<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Zones"), "*.json"))
                foreach (var r in JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)).rooms)
                {
                    foreach (var k in r.gives ?? Array.Empty<string>()) given.Add(k);
                    foreach (var g in r.gifts ?? Array.Empty<GiftDef>()) foreach (var k in g.gives ?? Array.Empty<string>()) given.Add(k);
                    foreach (var p in r.pickups ?? Array.Empty<PickupDef>()) given.Add(p.key);
                    given.Add("flag:" + r.id + ":boss");
                }
            var d = Friend();
            // brizna-lagos (needs only AGUA) became sayable with the Lagos (L4 gives AGUA): it is the friend noticing the
            // turquoise in the giant's cracks, meant for exactly then
            Assert.That(given.Contains("AGUA"), Is.True, "the Lagos give AGUA");
            // recuerdo-3 (needs MEMORIA_3) became sayable with the lake shrine (L6): the third memory is meant for then
            Assert.That(given.Contains("MEMORIA_3"), Is.True, "the lake shrine gives MEMORIA_3");
            // recuerdo-4 (needs MEMORIA_4) became sayable with the Ruinas of world C (R9, the Last Sentinel)
            Assert.That(given.Contains("MEMORIA_4"), Is.True, "the Last Sentinel gives MEMORIA_4");
            // pide-brujula / trae-brujula (after the Serpent, L8; the compass in G1's hideout) became sayable with world C
            Assert.That(given.Contains("BRUJULA"), Is.True, "G1's hideout holds the compass");
            foreach (var id in new[] { "trae-agua" })
            {
                var e = Array.Find(d.entries, x => x.id == id);
                Assert.That(e, Is.Not.Null, id);
                Assert.That(Array.Exists(e.needKeys, k => !given.Contains(k)), Is.True, $"{id} could be said today");
            }
            // pide-agua (needs only the seed delivered and SETAS, both reachable today) would hand out the canteen with
            // no lakes to fill it in: it waits for phase 2
            Assert.That(Array.Exists(d.entries, x => x.id == "pide-agua"), Is.False);
        }

        [Test]
        public void TrasBosque_IsSaidOnce_ThenTheDefaultLineReturns()
        {
            var d = Friend();
            var s = FirstReturn("PURIFICAR", "LIANAS", "INSCRIPCION", "LEER", "FUERZA", Stone, Seed); s.SetFlag("G11:boss");
            foreach (var e in d.entries) if (e.once && e.id != "tras-bosque") s.SetFlag("dlg:" + e.id);
            Assert.That(d.Pick(s).id, Is.EqualTo("tras-bosque"));
            DialogueDef.Said(d.Pick(s), s);
            Assert.That(d.Pick(s).id, Is.EqualTo("defecto"));
        }

        [Test]
        public void Pickup_IsInTheWorldUntilTaken_AndNeedsItsKeys()
        {
            var s = new GameState();
            Assert.That(Camp.PickupAvailable(s, Stone, null), Is.True, "there from the start (§ 5 rule 2)");
            Assert.That(Camp.PickupAvailable(s, "AGUA_LIMPIA", new[] { "CANTIMPLORA", "AGUA" }), Is.False);
            s.Give(Stone);
            Assert.That(Camp.PickupAvailable(s, Stone, null), Is.False, "one of a kind");
        }

        [Test]
        public void ShippedRooms_PlaceTheStoneInG4TheSeedInB4AndTheCompassInG1_OnAFloorInTheOpen()
        {
            var want = new Dictionary<string, string> { [Stone] = "G4", [Seed] = "B4", ["BRUJULA"] = "G1" };
            var found = new Dictionary<string, string>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Zones"), "*.json"))
                foreach (var r in JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)).rooms)
                    foreach (var p in r.pickups ?? Array.Empty<PickupDef>())
                    {
                        Assert.That(found.ContainsKey(p.key), Is.False, $"{p.key} placed twice");
                        found[p.key] = r.id;
                        Assert.That(r.grid[p.row][p.x], Is.EqualTo('.'), $"{p.key}: its cell is not open air");
                        Assert.That(r.grid[p.row + 1][p.x], Is.EqualTo('#'), $"{p.key}: not on solid rock");
                    }
            Assert.That(found, Is.EqualTo(want));
        }
    }
}
