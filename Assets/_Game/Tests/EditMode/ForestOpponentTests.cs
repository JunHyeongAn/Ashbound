using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class ForestOpponentTests
    {
        [Test]
        public void ChaseReturnsHomeBeforeReacquiring()
        {
            var e=new ForestOpponent(5,2);
            e.Sense(1,0,2,3);
            Assert.AreEqual(EnemyState.Chase,e.State);
            e.Sense(1,3,2,3);
            e.Sense(1,1,2,3);
            Assert.AreEqual(EnemyState.Return,e.State);
            e.Sense(5,0,2,3);
            Assert.AreEqual(EnemyState.Idle,e.State);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ResolutionIsFinalAndRestores(bool spare)
        {
            var e=new ForestOpponent(4,2);
            Assert.IsFalse(e.Spare());
            e.Hit(2);
            Assert.AreEqual(EnemyState.Surrender,e.State);
            Assert.IsTrue(spare ? e.Spare() : e.Hit(1));
            Assert.IsFalse(e.Hit(4));
            var s=new GameSession();
            s.Resolve(1,spare);
            s.Resolve(1,!spare);
            Assert.AreEqual(spare?1:2,SaveData.Capture(s,0,0).Restore().Outcome(1));
        }
    }
}
