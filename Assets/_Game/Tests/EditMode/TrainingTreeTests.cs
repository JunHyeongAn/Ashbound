using Ashbound.Application;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class TrainingTreeTests
    {
        [Test]
        public void BranchesRequireRootAndFirstResolutionUnlocksLastPoint()
        {
            var session=new GameSession();
            var tree=session.Training;
            Assert.IsFalse(tree.Learn(2,0));
            Assert.IsTrue(tree.Learn(0,0));
            Assert.IsFalse(tree.Learn(0,0));
            Assert.IsTrue(tree.Learn(2,0));
            Assert.IsFalse(tree.Learn(1,0));
            session.Resolve(1,true);
            Assert.IsTrue(tree.Learn(1,session.ResolvedCount));
            var copy=SaveData.Capture(session,0,0).Restore();
            Assert.AreEqual(7,copy.Training.Mask);
            Assert.AreEqual(0,copy.Training.Points(copy.ResolvedCount));
        }

        [Test]
        public void LegacyAndMalformedAllocations()
        {
            var dto=SaveData.Capture(new GameSession(),0,0);
            dto.trainingMask=4;
            Assert.Throws<System.IO.InvalidDataException>(()=>dto.Restore());
            dto.trainingMask=7;
            Assert.Throws<System.IO.InvalidDataException>(()=>dto.Restore());
            dto.version=6; dto.endMarker="ashbound-v6";
            Assert.AreEqual(0,dto.Restore().Training.Mask);
        }
    }
}
