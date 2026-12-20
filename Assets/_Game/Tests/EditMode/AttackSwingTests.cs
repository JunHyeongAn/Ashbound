using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class AttackSwingTests
    {
        [Test]
        public void WindupWindowRecoveryAndMultipleTargets()
        {
            var swing = new AttackSwing();
            Assert.IsTrue(swing.Begin(1,1,1));
            Assert.IsFalse(swing.Step(.5f));
            Assert.IsTrue(swing.Step(.5f));
            Assert.IsFalse(swing.Hit(1,3,1,2,.5f));
            Assert.IsFalse(swing.Hit(1,1,0,2,.5f));
            Assert.IsTrue(swing.Hit(1,1,1,2,.5f));
            Assert.IsTrue(swing.Step(.25f));
            Assert.IsFalse(swing.Hit(1,1,1,2,.5f));
            Assert.IsTrue(swing.Hit(2,1,1,2,.5f));
            Assert.IsFalse(swing.Begin(1,1,1));
            swing.Step(2);
            Assert.IsTrue(swing.Begin(1,1,1));
            Assert.IsTrue(swing.Step(4));
            Assert.IsTrue(swing.Hit(1,1,1,2,.5f));
            swing.Cancel();
            Assert.IsFalse(swing.Hit(3,1,1,2,.5f));
        }
    }
}
