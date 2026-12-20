using System.IO;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class TravelTests
    {
        [Test]
        public void RoundTripCrossesDeadlineOnce()
        {
            var s = new GameSession();
            s.Clock.Advance(1079 - s.AbsoluteMinute);
            Assert.IsTrue(s.Travel(true, 15));
            Assert.AreEqual(GrainRoute.Missed, s.World.Route);
            Assert.IsFalse(s.Travel(true, 15));
            s = SaveData.Capture(s, 0, -3).Restore();
            Assert.IsTrue(s.InForest);
            Assert.IsTrue(s.Travel(false, 15));
            Assert.AreEqual(1109, s.AbsoluteMinute);
            Assert.IsFalse(s.InForest);
        }

        [Test]
        public void NewBanAllowsReturningButNotLeavingAgain()
        {
            var s = new GameSession();
            s.World.Choose("warehouse", GrainRoute.Share);
            s.Clock.Advance(1799 - s.AbsoluteMinute);
            Assert.IsTrue(s.Travel(true, 1));
            s = SaveData.Capture(s, 0, 0).Restore();
            Assert.IsTrue(s.World.GateBlocked);
            Assert.IsTrue(s.Travel(false, 10));
            Assert.IsFalse(s.Travel(true, 10));
            Assert.AreEqual(1810, s.AbsoluteMinute);
        }

        [Test]
        public void OriginalVillageSlotMigratesAndUnknownAreaIsRejected()
        {
            var dto = SaveData.Capture(new GameSession(), 0, 0);
            dto.version = 1;
            dto.area = null;
            dto.endMarker = "ashbound-v1";
            var updated = SaveData.Capture(dto.Restore(), 0, 0);
            Assert.AreEqual("village", updated.area);
            updated.area = "unknown";
            Assert.Throws<InvalidDataException>(() => updated.Restore());
        }
    }
}
