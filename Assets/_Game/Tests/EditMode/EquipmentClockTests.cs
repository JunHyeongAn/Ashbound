using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;
using System.IO;

namespace Ashbound.Tests.EditMode
{
    public sealed class EquipmentClockTests
    {
        [TestCase(360,true,0)]
        [TestCase(720,true,.5)]
        [TestCase(1080,false,0)]
        [TestCase(0,false,.5)]
        [TestCase(1440,false,.5)]
        public void CelestialArc(int minute,bool day,double position)
        {
            var dial = new SkyDial(minute,6,18);
            Assert.AreEqual(day,dial.Day);
            Assert.AreEqual(position,dial.Progress,.00001);
        }

        [Test]
        public void BrokenItemCannotBeEquippedAndWearSurvivesReload()
        {
            var session = new GameSession();
            var equipment = session.Equipment;
            equipment.Equip(2);
            equipment.Wear(2);
            equipment = SaveData.Capture(session,0,0).Restore().Equipment;
            Assert.AreEqual(2,equipment.Slot);
            Assert.AreEqual(99,equipment.Condition(2));
            for(int i=0;i<99;i++) equipment.Wear(2);
            Assert.AreEqual(0,equipment.Slot);
            Assert.IsFalse(equipment.Equip(2));
            Assert.IsTrue(equipment.Equip(1));
        }

        [Test]
        public void PriorAreaSaveGetsFreshKitAndCorruptionIsRejected()
        {
            var session = new GameSession();
            session.Travel(true,1);
            var dto = SaveData.Capture(session,0,0);
            dto.condition[1] = -1;
            Assert.Throws<InvalidDataException>(()=>dto.Restore());
            dto.version=2;
            dto.endMarker="ashbound-v2";
            dto.condition=null;
            var loaded=dto.Restore();
            Assert.IsTrue(loaded.InForest);
            Assert.AreEqual(100,loaded.Equipment.Condition(2));
            Assert.AreEqual(0,loaded.Equipment.Slot);
        }
    }
}
