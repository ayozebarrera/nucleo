using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="StateSignature"/>: when the inventory page must work its tiles out again.</summary>
    public sealed class StateSignatureTests
    {
        static readonly Rect Panel = new(16, 8, 608, 320);
        static readonly List<ZoneDef> World = new() { new ZoneDef { zone = "T", rooms = new RoomDef[0] } };
        static readonly object Catalog = new();

        static StateSignature Taken(GameState s)
        {
            var sig = new StateSignature();
            sig.Take(s, Catalog, World, Panel, "es");
            return sig;
        }

        [Test]
        public void Unchanged_Matches()
        {
            var s = new GameState();
            Assert.That(Taken(s).Matches(s, Catalog, World, Panel, "es"), Is.True);
        }

        [Test]
        public void NothingTaken_DoesNotMatch()
        {
            Assert.That(new StateSignature().Matches(new GameState(), Catalog, World, Panel, "es"), Is.False);
        }

        [Test]
        public void AnotherStateObject_DoesNotMatch()
        {
            Assert.That(Taken(new GameState()).Matches(new GameState(), Catalog, World, Panel, "es"), Is.False);
        }

        [Test]
        public void NewKeyFlagOrRoom_DoesNotMatch()
        {
            var s = new GameState(); var sig = Taken(s);
            s.Give("AGUA");
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
            sig.Take(s, Catalog, World, Panel, "es");
            s.SetFlag("G3:boss");
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
            sig.Take(s, Catalog, World, Panel, "es");
            s.Visit("G4");
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
        }

        [Test]
        public void CountersChange_DoesNotMatch()
        {
            var s = new GameState(); var sig = Taken(s);
            s.amber += 5;
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
            sig.Take(s, Catalog, World, Panel, "es");
            s.heartStones++;
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
            sig.Take(s, Catalog, World, Panel, "es");
            s.knuckleLevel++;
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
        }

        [Test]
        public void EquippedVetaSwappedInPlace_DoesNotMatch()
        {
            var s = new GameState(); s.equippedVetas.Add("aliento");
            var sig = Taken(s);
            s.equippedVetas[0] = "talon_de_roca";
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.False);
        }

        [Test]
        public void PanelLanguageCatalogOrWorld_DoNotMatch()
        {
            var s = new GameState(); var sig = Taken(s);
            Assert.That(sig.Matches(s, Catalog, World, new Rect(16, 8, 600, 320), "es"), Is.False);
            Assert.That(sig.Matches(s, Catalog, World, Panel, "en"), Is.False);
            Assert.That(sig.Matches(s, new object(), World, Panel, "es"), Is.False);
            Assert.That(sig.Matches(s, Catalog, new List<ZoneDef>(World), Panel, "es"), Is.False);
        }

        [Test]
        public void MarkersAndPlayTime_DoNotRebuild()
        {
            var s = new GameState(); var sig = Taken(s);
            s.markers.Add(new MapMarker());
            s.playTime += 30f;
            Assert.That(sig.Matches(s, Catalog, World, Panel, "es"), Is.True, "the inventory does not show them");
        }
    }
}
