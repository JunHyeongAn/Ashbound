using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class PracticeDuelTests
    {
        [Test]
        public void SkillCostAndDamageAreAppliedOnce()
        {
            var duel = new PracticeDuel();
            duel.Start(3,2,2,.2f,40,10);
            Assert.IsTrue(duel.Attack(1.5f));
            Assert.IsFalse(duel.Attack(1.5f));
            Assert.AreEqual(40, duel.Energy);
            duel.Strike(3);
            Assert.AreEqual(0, duel.Target);
            Assert.AreEqual("CLEAR", duel.Notice);
        }

        [TestCase(.125f, "PARRY")]
        [TestCase(.25f, "PARRY")]
        [TestCase(.5f, "BLOCK")]
        public void GuardTiming(float early, string result)
        {
            var d = new PracticeDuel();
            d.Start(2,2,1,.25f,20,10);
            d.Step(1-early,false,true);
            d.Step(early,true,true);
            Assert.AreEqual(result,d.Notice);
            Assert.AreEqual(2,d.Health);
        }

        [Test]
        public void ExhaustionMissDefeatRestartAndVictory()
        {
            var d = new PracticeDuel();
            d.Start(1,1,1,.2f,50,10);
            Assert.IsTrue(d.Attack());
            Assert.IsTrue(d.Attack());
            Assert.IsFalse(d.Attack());
            d.Step(1,false,false);
            Assert.AreEqual(10,d.Energy);
            d.Step(1,true,true);
            Assert.AreEqual("DOWN",d.Notice);
            d.Start(1,1,1,.2f,50,10);
            d.Strike();
            Assert.AreEqual("CLEAR",d.Notice);
            Assert.IsFalse(d.Playing);
        }

        [Test]
        public void PoseTracksRealHitWindow()
        {
            var swing = new AttackSwing();
            swing.Begin(1,1,2);
            Assert.AreEqual(0,swing.Frame);
            swing.Step(1);
            Assert.AreEqual(1,swing.Frame);
            swing.Step(1);
            Assert.AreEqual(2,swing.Frame);
            swing.Step(1);
            Assert.AreEqual(3,swing.Frame);
            swing.Cancel();
            Assert.AreEqual(-1,swing.Frame);
        }
    }
}
