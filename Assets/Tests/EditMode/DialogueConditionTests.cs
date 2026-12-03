using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The friend's lines follow the new power order (design/concepto.md, "Ritmo de poderes: uno grande por
    /// zona"): the guardian of G11 no longer gives FUERZA, so his lines key off the "G11:boss" flag.</summary>
    public sealed class DialogueConditionTests
    {
        static DialogueDef Shipped() =>
            JsonUtility.FromJson<DialogueDef>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Dialogue/amigo.json")));

        static GameState With(params string[] keys)
        {
            var s = new GameState(); s.Give("PURIFICAR"); s.Give("LIANAS"); s.Give("INSCRIPCION"); s.Give("LEER");
            foreach (var k in keys) s.Give(k);
            s.SetFlag("dlg:hola");
            // the camp's own business (CampTests) is done: these tests are about the hints behind it
            foreach (var id in new[] { "brizna-grieta", "pide-piedra", "pide-semilla" }) s.SetFlag("dlg:" + id);
            return s;
        }

        [Test]
        public void Holds_FlagCondition_ReadsTheWorldFlag()
        {
            var s = new GameState();
            Assert.That(DialogueDef.Holds(s, "flag:G11:boss"), Is.False);
            s.SetFlag("G11:boss");
            Assert.That(DialogueDef.Holds(s, "flag:G11:boss"), Is.True);
        }

        [Test]
        public void Pick_BeforeTheGuardian_WarnsAboutHim()
        {
            Assert.That(Shipped().Pick(With()).id, Is.EqualTo("pista-guardian"));
        }

        [Test]
        public void Pick_GuardianBeatenWithoutFuerza_TalksAboutTheDescent()
        {
            var s = With(); s.SetFlag("G11:boss");
            Assert.That(Shipped().Pick(s).id, Is.EqualTo("tras-guardian"));
        }

        [Test]
        public void Pick_WithFuerzaFromTheForest_PointsAtTheReinforcedWalls()
        {
            var s = With("FUERZA"); s.SetFlag("G11:boss");
            Assert.That(Shipped().Pick(s).id, Is.EqualTo("tras-bosque"));
        }
    }
}
