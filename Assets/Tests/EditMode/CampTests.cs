using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The friend's camp that grows (design/narrativa/campamento-y-peticiones.md, phases 1 to 3): what the camp
    /// shows for a game state, the requests (stone, seed, water, compass), and the "two camp conversations per visit"
    /// rule, over the shipped data.</summary>
    public sealed class CampTests
    {
        const string PrologueSeen = "prologo:visto";
        const string Stone = "PIEDRA_LUZ", Seed = "SEMILLA", Water = "AGUA_LIMPIA", Canteen = "CANTIMPLORA", Compass = "BRUJULA";
        const int JarGrieta = 0, JarBosque = 1, JarLagos = 2, JarRuinas = 3, ReqStone = 0, ReqSeed = 1, ReqWater = 2, ReqCompass = 3;

        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));
        static DialogueDef Friend() => JsonUtility.FromJson<DialogueDef>(Data("Dialogue/amigo.json"));
        static CampConfig Config() => CampConfig.FromJson(Data("campamento.json"));

        /// <summary>A save after the prologue, back in G1 for the first time: the camp is set up, nothing said yet.</summary>
        static GameState FirstReturn(params string[] keys)
        {
            var s = new GameState();
            s.SetFlag(PrologueSeen); s.SetFlag(Camp.SetUpFlag);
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
        public void ShippedData_FourJarsFourDrawingsFourRequests()
        {
            var c = Config();
            Assert.That(c.jars.Length, Is.EqualTo(4), "four jars promise four zones (§ 3.2)");
            Assert.That(Array.ConvertAll(c.jars, j => j.said), Is.EqualTo(new[] { "brizna-grieta", "brizna-bosque", "brizna-lagos", "brizna-ruinas" }));
            Assert.That(Array.ConvertAll(c.drawings, d => d.said), Is.EqualTo(new[] { "recuerdo-1", "recuerdo-2", "recuerdo-3", "recuerdo-4" }));
            foreach (var d in c.drawings) Assert.That(Nucleo.World.CampArt.Has(d.art), Is.True, d.art);
            Assert.That(Array.ConvertAll(c.requests, r => r.key), Is.EqualTo(new[] { Stone, Seed, Water, Compass }));
            Assert.That(c.requests[ReqWater].lent, Is.EqualTo(Canteen));
            Assert.That(c.requests[ReqWater].site, Is.EqualTo("semilla"), "the water grows the seed's sprout (§ 3.1 P3)");
            Assert.That(c.silentKeys, Does.Contain(Canteen), "the canteen is not a power: no text (§ 6.3.4)");
        }

        [Test]
        public void ShippedArt_EveryDrawingIsALineArtSheet()
        {
            foreach (var d in Config().drawings)
            {
                var rows = Nucleo.World.CampArt.Rows(d.art);
                Assert.That(rows.Length, Is.EqualTo(Nucleo.World.CampArt.H), d.art);
                foreach (var r in rows) Assert.That(r.Length, Is.EqualTo(Nucleo.World.CampArt.W), d.art);
            }
        }

        [Test]
        public void Stage_FirstArrival_IsE0_TheFriendByHisLantern()
        {
            var s = new GameState(); s.SetFlag(PrologueSeen); s.Visit("G1");
            Assert.That(Camp.Stage(s, Config()).camp, Is.False);
        }

        [Test]
        public void LeavingG1_SetsTheCampUp_TheVillageAndG1DoNot()
        {
            var s = new GameState();
            foreach (var r in new[] { "P1", "P2", "P3", "G1" }) Camp.OnRoomEntered(s, r);
            Assert.That(Camp.CampSet(s), Is.False);
            Camp.OnRoomEntered(s, "G2");
            Assert.That(Camp.CampSet(s), Is.True);
            Camp.OnRoomEntered(s, "G1");
            Assert.That(Camp.CampSet(s), Is.True, "once set up it stays");
        }

        [Test]
        public void Migrate_OldFriendDown_IsTheCampSetUp()
        {
            var s = new GameState(); s.SetFlag(Camp.LegacyUpFlag); s.SetFlag(Camp.LegacyDownFlag); s.Visit("G1");
            Assert.That(Camp.Migrate(s), Is.True);
            Assert.That(Camp.CampSet(s), Is.True);
            Assert.That(Camp.Migrate(s), Is.False, "a second load changes nothing");
        }

        [Test]
        public void Migrate_OldFriendUpOnly_LoadsInE0()
        {
            var s = new GameState(); s.SetFlag(Camp.LegacyUpFlag); s.Visit("G1");
            Assert.That(Camp.Migrate(s), Is.False);
            Assert.That(Camp.CampSet(s), Is.False);
        }

        [Test]
        public void Migrate_SaveFromBeforeThePrologue_PastG1_HasTheCamp()
        {
            var s = new GameState(); s.Visit("G1"); s.Visit("G4");
            Assert.That(Camp.Migrate(s), Is.True);
            Assert.That(Camp.CampSet(s), Is.True);
            var fresh = new GameState(); fresh.Visit("G1");
            Assert.That(Camp.Migrate(fresh), Is.False, "a new game still in G1: E0");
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
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(new[] { true, false, false, false }));
            s.SetFlag("dlg:recuerdo-2");
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(new[] { true, true, false, false }));
            s.SetFlag("dlg:recuerdo-3");
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(new[] { true, true, true, false }));
            s.SetFlag("dlg:recuerdo-4");
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(new[] { true, true, true, true }));
        }

        [TestCase("recuerdo-1", 0)]
        [TestCase("recuerdo-2", 1)]
        [TestCase("recuerdo-3", 2)]
        [TestCase("recuerdo-4", 3)]
        public void Stage_EachMemoryHangsItsOwnDrawingOnly(string entry, int drawing)
        {
            var s = FirstReturn(); s.SetFlag("dlg:" + entry);
            var expected = new bool[4]; expected[drawing] = true;
            Assert.That(Camp.Stage(s, Config()).drawings, Is.EqualTo(expected));
        }

        /// <summary>The four sheets hang apart on the rope, between the awning's posts: at 16 px wide they touched (and
        /// tilted into each other), so with three or four hung the rope read as two drawings (luz-g1 captures f2d, f3a).</summary>
        [Test]
        public void ShippedLayout_FourSheetsHangApartBetweenThePosts()
        {
            var v = new Nucleo.World.CampView();
            JsonUtility.FromJsonOverwrite(Data("campamento.json"), v);
            Assert.That(v.drawings.Length, Is.EqualTo(4));
            var posts = Array.FindAll(v.Look("base").pieces, p => p.model == "pillar-wood");
            Assert.That(posts.Length, Is.EqualTo(2), "the awning stands on two posts");
            float left = Mathf.Min(posts[0].at[0], posts[1].at[0]), right = Mathf.Max(posts[0].at[0], posts[1].at[0]);

            const float px = Nucleo.World.CampArt.Pixel;
            float w = Nucleo.World.CampArt.W * px, h = Nucleo.World.CampArt.H * px;
            float prevRight = float.NegativeInfinity;
            foreach (var d in v.drawings)
            {
                // the sheet as CampSet hangs it: from the peg, its top 0.04 above, turned by its tilt round the peg
                float rad = d.tilt * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
                float min = float.PositiveInfinity, max = float.NegativeInfinity;
                foreach (var (cx, cy) in new[] { (-w / 2, 0.04f), (w / 2, 0.04f), (-w / 2, 0.04f - h), (w / 2, 0.04f - h) })
                {
                    float x = d.at[0] + cx * cos - cy * sin;
                    min = Mathf.Min(min, x); max = Mathf.Max(max, x);
                }
                Assert.That(min, Is.GreaterThan(left), $"sheet at x {d.at[0]} past the left post");
                Assert.That(max, Is.LessThan(right), $"sheet at x {d.at[0]} past the right post");
                Assert.That(min - prevRight, Is.GreaterThanOrEqualTo(1.5f * px), $"sheet at x {d.at[0]} touches its neighbour");
                prevRight = max;
            }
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

        /// <summary>Everything the world gives: keys and flags of rooms, altars and pickups, and keys given by the friend.</summary>
        static HashSet<string> WorldGives()
        {
            var given = new HashSet<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Nucleo/Data/Zones"), "*.json"))
                foreach (var r in JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)).rooms)
                {
                    foreach (var k in r.gives ?? Array.Empty<string>()) given.Add(k);
                    foreach (var g in r.gifts ?? Array.Empty<GiftDef>()) foreach (var k in g.gives ?? Array.Empty<string>()) given.Add(k);
                    foreach (var p in r.pickups ?? Array.Empty<PickupDef>()) given.Add(p.key);
                    if (r.boss) given.Add("flag:" + r.id + ":boss");
                }
            foreach (var e in Friend().entries)
            {
                given.Add("flag:dlg:" + e.id);
                if (!string.IsNullOrEmpty(e.giveKey)) given.Add(e.giveKey);
            }
            return given;
        }

        [Test]
        public void Dialogue_EveryCampEntry_CanBeSaidWithWhatTheWorldGives()
        {
            // phases 2 and 3 are built: no camp line waits on a key nothing gives (§ 6.2)
            var given = WorldGives(); var c = Config();
            var camp = new HashSet<string>();
            foreach (var j in c.jars) camp.Add(j.said);
            foreach (var d in c.drawings) camp.Add(d.said);
            foreach (var r in c.requests) { camp.Add(r.ask); camp.Add(r.deliver); }
            foreach (var id in camp)
            {
                var e = Array.Find(Friend().entries, x => x.id == id);
                Assert.That(e, Is.Not.Null, id);
                foreach (var k in e.needKeys) Assert.That(given.Contains(k), Is.True, $"{id} needs {k}, which nothing gives");
            }
            Assert.That(given.Contains("flag:R9:boss"), Is.True, "the Ruinas jar fills after the Last Sentinel");
        }

        [Test]
        public void Water_IsAskedOnlyWithTheSeedPlantedAndTheMushrooms_AndLendsTheCanteen()
        {
            var d = Friend(); var s = FirstReturn("PURIFICAR", Seed); s.SetFlag("dlg:hola"); s.SetFlag("dlg:pide-piedra");
            Assert.That(TalkUntilNothingNew(d, s), Is.EqualTo(new[] { "trae-semilla" }), "no SETAS: the lakes are out of reach");
            s.Give("SETAS");
            var said = TalkUntilNothingNew(d, s);
            Assert.That(said, Is.EqualTo(new[] { "pide-agua" }));
            Assert.That(s.Has(Canteen), Is.True, "he hands over his canteen");
            Assert.That(TalkUntilNothingNew(d, s), Is.Empty, "asked once");
        }

        [Test]
        public void Water_WithoutTheSeed_IsNeverAsked()
        {
            // § 4.3: if request 2 was not done, this one never comes, and nothing happens
            var d = Friend(); var s = FirstReturn("PURIFICAR", "SETAS", "AGUA"); s.SetFlag("dlg:hola"); s.SetFlag("dlg:pide-piedra");
            Assert.That(TalkUntilNothingNew(d, s), Does.Not.Contain("pide-agua"));
            Assert.That(s.Has(Canteen), Is.False);
        }

        [Test]
        public void Water_TheSpringFillsTheCanteenOnlyOnceItFlows_AndOnlyOnce()
        {
            var need = new[] { Canteen, "AGUA" };
            var s = new GameState();
            Assert.That(Camp.PickupAvailable(s, Water, need), Is.False, "no canteen");
            s.Give("AGUA");
            Assert.That(Camp.PickupAvailable(s, Water, need), Is.False, "the spring flows, but nothing to fill");
            s = new GameState(); s.Give(Canteen);
            Assert.That(Camp.PickupAvailable(s, Water, need), Is.False, "the canteen, but the spring is still corrupt");
            s.Give("AGUA");
            Assert.That(Camp.PickupAvailable(s, Water, need), Is.True);
            s.Give(Water);
            Assert.That(Camp.PickupAvailable(s, Water, need), Is.False, "AGUA_LIMPIA cannot be taken twice (§ 5)");
        }

        [Test]
        public void Water_TheCanteenRidesEmptyThenFull_ThenGoesBackToTheBelt()
        {
            var c = Config(); var r = c.requests[ReqWater]; var s = FirstReturn(Seed); s.SetFlag("dlg:trae-semilla");
            Assert.That(Camp.CarriedKey(s, r), Is.Null);
            Assert.That(Camp.LentAway(s, r), Is.False, "at the friend's belt before he lends it");
            s.SetFlag("dlg:pide-agua"); s.Give(Canteen);
            Assert.That(Camp.CarriedKey(s, r), Is.EqualTo(Canteen), "the empty canteen on the shoulder");
            Assert.That(Camp.LentAway(s, r), Is.True);
            s.Give(Water);
            Assert.That(Camp.CarriedKey(s, r), Is.EqualTo(Water), "filled at the spring");
            Assert.That(Camp.Stage(s, c).carried[ReqWater], Is.True);
            s.SetFlag("dlg:trae-agua");
            Assert.That(Camp.CarriedKey(s, r), Is.Null, "delivered: off the shoulder");
            Assert.That(Camp.LentAway(s, r), Is.False, "back at his belt");
            Assert.That(Camp.Stage(s, c).carried, Is.All.False);
        }

        [Test]
        public void Water_TakesOverTheSproutsSite_MoundSproutWiltedFlowering()
        {
            var c = Config(); var s = FirstReturn(Seed);
            s.SetFlag("dlg:pide-semilla");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqSeed), Is.EqualTo("semilla:open"), "the mound");
            s.SetFlag("dlg:trae-semilla");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqSeed), Is.EqualTo("semilla:done"), "the sprout");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqWater), Is.Null);
            s.SetFlag("dlg:pide-agua"); s.Give(Canteen);
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqSeed), Is.Null, "one plant, not two");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqWater), Is.EqualTo("agua:open"), "wilted");
            s.Give(Water); s.SetFlag("dlg:trae-agua");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqSeed), Is.Null);
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqWater), Is.EqualTo("agua:done"), "in flower, with fireflies");
        }

        [Test]
        public void Water_FullChain_InTheDialogue()
        {
            var d = Friend(); var s = FirstReturn("PURIFICAR", "SETAS", Seed);
            s.SetFlag("dlg:hola"); s.SetFlag("dlg:pide-piedra"); s.SetFlag("dlg:pide-semilla");
            Assert.That(TalkUntilNothingNew(d, s), Is.EqualTo(new[] { "trae-semilla", "pide-agua" }));
            s.Give("AGUA");
            Assert.That(Camp.PickupAvailable(s, Water, new[] { Canteen, "AGUA" }), Is.True);
            s.Give(Water);
            Assert.That(TalkUntilNothingNew(d, s), Does.Contain("trae-agua"));
            Assert.That(Camp.Stage(s, Config()).requests[ReqWater], Is.EqualTo(CampRequestState.Delivered));
        }

        [Test]
        public void Compass_NailThenCompass_AndDeliveredWithoutAskingFillsItDirectly()
        {
            var c = Config(); var s = FirstReturn();
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqCompass), Is.Null);
            s.SetFlag("dlg:pide-brujula");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqCompass), Is.EqualTo("brujula:open"), "the empty nail");
            s.Give(Compass);
            Assert.That(Camp.Stage(s, c).carried[ReqCompass], Is.True);
            s.SetFlag("dlg:trae-brujula");
            Assert.That(Camp.SiteLook(Camp.Stage(s, c), c, ReqCompass), Is.EqualTo("brujula:done"));
            // picked up in G1's hideout before he asks: he never asks, the compass just hangs there
            var d = Friend(); var s2 = FirstReturn("PURIFICAR", Compass); s2.SetFlag("dlg:hola"); s2.SetFlag("L8:boss");
            var said = new List<string>();
            for (int v = 0; v < 6 && d.HasNews(s2); v++) said.AddRange(TalkUntilNothingNew(d, s2));
            Assert.That(said, Does.Contain("trae-brujula"));
            Assert.That(said, Does.Not.Contain("pide-brujula"));
            Assert.That(Camp.SiteLook(Camp.Stage(s2, c), c, ReqCompass), Is.EqualTo("brujula:done"));
        }

        [Test]
        public void Ruinas_JarFillsAfterTheLastSentinel_AndDrawingFourWithTheLastMemory()
        {
            var c = Config(); var d = Friend();
            var s = FirstReturn("PURIFICAR", "MEMORIA_4"); s.SetFlag("dlg:hola"); s.SetFlag("dlg:pide-piedra"); s.SetFlag("R9:boss");
            var said = TalkUntilNothingNew(d, s);
            Assert.That(said, Is.EqualTo(new[] { "recuerdo-4", "brizna-ruinas" }));
            var st = Camp.Stage(s, c);
            Assert.That(st.jars[JarRuinas], Is.True);
            Assert.That(st.drawings[3], Is.True);
            Assert.That(st.jars[JarLagos], Is.False, "the lakes' jar waits for its own line");
        }

        [Test]
        public void Validate_CatchesASiteThatPointsNowhere()
        {
            var c = Config();
            c.requests[ReqWater].site = "nada";
            Assert.That(c.Validate(Friend()), Has.Some.Contains("agua"));
        }

        [Test]
        public void Lines_AreTenWordsAtMost()
        {
            foreach (var e in Friend().entries)
                if (e.id.StartsWith("trae-", StringComparison.Ordinal) || e.id.StartsWith("pide-", StringComparison.Ordinal)
                    || e.id.StartsWith("recuerdo-", StringComparison.Ordinal) || e.id.StartsWith("brizna-", StringComparison.Ordinal))
                    foreach (var l in e.lines)
                        Assert.That(l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length, Is.LessThanOrEqualTo(10), e.id);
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
        public void ShippedRooms_PlaceTheStoneInG4TheSeedInB4TheWaterInL4AndTheCompassInG1_OnAFloorInTheOpen()
        {
            var want = new Dictionary<string, string> { [Stone] = "G4", [Seed] = "B4", [Compass] = "G1", [Water] = "L4" };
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

        [Test]
        public void ShippedRooms_TheSpringWaterNeedsTheCanteenAndTheCuredSpring_AndIsFilled()
        {
            foreach (var r in JsonUtility.FromJson<ZoneDef>(Data("Zones/lagos.json")).rooms)
                foreach (var p in r.pickups ?? Array.Empty<PickupDef>())
                    if (p.key == Water)
                    {
                        Assert.That(p.needKeys, Is.EquivalentTo(new[] { Canteen, "AGUA" }));
                        Assert.That(p.verb, Is.EqualTo("llenar"));
                        return;
                    }
            Assert.Fail("no spring water in the Lagos");
        }
    }
}
