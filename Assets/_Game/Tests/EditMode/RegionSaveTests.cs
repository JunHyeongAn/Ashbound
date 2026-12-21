using System.IO;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-047")]
    public sealed class RegionSaveTests
    {
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        [TestCase(4, true)]
        public void PriorVersionsPreserveTheirRecordedFields(int version, bool forest)
        {
            var session = new GameSession();
            Assert.IsTrue(session.World.BuyBread());
            Assert.IsTrue(session.World.Choose("dock", GrainRoute.Ship));
            session.Equipment.Equip(2);
            session.Equipment.Wear(2);
            session.Resolve(1, true);
            if (forest) Assert.IsTrue(session.Travel(true, 15));
            session.Clock.Advance(0.25);

            var dto = SaveData.Capture(session, 1, -2);
            dto.version = version;
            dto.endMarker = "ashbound-v" + version;
            dto.regionId = null;
            dto.entranceId = null;
            if (version == 1) dto.area = null;
            if (version < 3) dto.condition = null;
            if (version < 4) dto.outcomes = null;

            var restored = dto.Restore();
            Assert.AreEqual(forest ? "forest" : "dock_village", restored.CurrentRegionId);
            Assert.IsNull(restored.LastEntranceId);
            Assert.AreEqual(session.AbsoluteMinute, restored.AbsoluteMinute);
            Assert.AreEqual(session.Clock.MinuteOfDay, restored.Clock.MinuteOfDay);
            Assert.AreEqual(session.World.Coins, restored.World.Coins);
            Assert.AreEqual(session.World.Stock, restored.World.Stock);
            Assert.AreEqual(session.World.Route, restored.World.Route);
            Assert.AreEqual(version >= 3 ? 99 : 100, restored.Equipment.Condition(2));
            Assert.AreEqual(version >= 4 ? 1 : 0, restored.Outcome(1));
            var migrated = SaveData.Capture(restored, dto.tileX, dto.tileY);
            Assert.AreEqual(SaveData.CurrentVersion, migrated.version);
            Assert.AreEqual(restored.CurrentRegionId, migrated.regionId);
            Assert.AreEqual(1, migrated.tileX);
            Assert.AreEqual(-2, migrated.tileY);
        }

        /// <summary>실제 출입구를 사용할 수 없는 이동은 시계와 예약도 변경하지 않는다.</summary>
        [Test]
        public void ArrivalRejectionDoesNotChargeTimeOrRunScheduledEffects()
        {
            var session = new GameSession();
            int before = session.AbsoluteMinute;
            int calls = 0;
            int effects = 0;
            Assert.That(session.Clock.Schedule(before + 5, "test.arrival", () => effects++), Is.True);

            Assert.That(session.Travel("dock_crossroads_a", default, arrival =>
            {
                calls++;
                Assert.That(arrival.RegionId, Is.EqualTo("crossroads"));
                Assert.That(arrival.EntranceId, Is.EqualTo("dock_crossroads_b"));
                Assert.That(arrival.Minutes, Is.EqualTo(10));
                return false;
            }), Is.False);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(effects, Is.Zero);
            Assert.That(session.AbsoluteMinute, Is.EqualTo(before));
            Assert.That(session.CurrentRegionId, Is.EqualTo(GameSession.StartRegionId));
            Assert.That(session.LastEntranceId, Is.Null);

            Assert.That(session.Travel("dock_crossroads_a", default, _ => true), Is.True);
            Assert.That(session.AbsoluteMinute, Is.EqualTo(before + 10));
            Assert.That(effects, Is.EqualTo(1));
            Assert.That(session.Travel("dock_crossroads_a", default, _ => { calls++; return true; }), Is.False);
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void NewRegionRoundTripDoesNotChargeTravelAgain()
        {
            var session = new GameSession();
            Assert.IsTrue(session.Travel("dock_crossroads_a", default));
            Assert.AreEqual("crossroads", session.CurrentRegionId);
            Assert.AreEqual("dock_crossroads_b", session.LastEntranceId);
            Assert.AreEqual(490, session.AbsoluteMinute);
            var dto = SaveData.Capture(session, 12.5f, 8.2f);
            var restored = dto.Restore();
            Assert.AreEqual("crossroads", restored.CurrentRegionId);
            Assert.AreEqual("dock_crossroads_b", restored.LastEntranceId);
            Assert.AreEqual(490, restored.AbsoluteMinute);
            Assert.AreEqual(dto.tileX, SaveData.Capture(restored, dto.tileX, dto.tileY).tileX);
            Assert.IsTrue(restored.Travel("dock_crossroads_b", default));
            Assert.AreEqual("dock_village", restored.CurrentRegionId);
            Assert.AreEqual(500, restored.AbsoluteMinute);
        }

        [Test]
        public void UnknownEntranceAndLegacyTravelDoNotChangeNewRegion()
        {
            var session = new GameSession();
            Assert.IsTrue(session.Travel("dock_crossroads_a", default));
            Assert.IsFalse(session.Travel("dock_crossroads_a", default));
            Assert.IsFalse(session.Travel(true, 15));
            Assert.IsFalse(session.Travel(false, 15));
            Assert.AreEqual("crossroads", session.CurrentRegionId);
            Assert.AreEqual(490, session.AbsoluteMinute);
        }

        [Test]
        public void F01GateCannotBeBypassedByGraphCaller()
        {
            var session = new GameSession();
            Assert.IsTrue(session.World.Choose("warehouse", GrainRoute.Share));
            session.Clock.Advance(1799 - session.AbsoluteMinute);
            Assert.IsTrue(session.Travel("village_forest_a", default));
            Assert.IsTrue(session.World.GateBlocked);
            Assert.IsTrue(session.Travel("village_forest_b", default));
            int now = session.AbsoluteMinute;
            Assert.IsFalse(session.Travel("village_forest_a", default));
            Assert.AreEqual(now, session.AbsoluteMinute);
        }

        [Test]
        public void InvalidNewAreaEntranceAndCoordinatesAreRejected()
        {
            var session = new GameSession();
            Assert.IsTrue(session.Travel("dock_crossroads_a", default));
            var dto = SaveData.Capture(session, 0, 0);
            dto.entranceId = "dock_crossroads_a";
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.entranceId = null;
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.entranceId = "dock_crossroads_b";
            dto.tileX = float.NaN;
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.tileX = 0;
            dto.regionId = dto.area = "unknown";
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            Assert.AreEqual("crossroads", session.CurrentRegionId);
            Assert.AreEqual(490, session.AbsoluteMinute);
        }
    }
}
