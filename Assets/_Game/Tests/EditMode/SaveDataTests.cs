using System;
using System.IO;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-020")]
    public sealed class SaveDataTests
    {
        [TestCase(GrainRoute.Open)]
        [TestCase(GrainRoute.Share)]
        [TestCase(GrainRoute.Ship)]
        [TestCase(GrainRoute.Missed)]
        public void RoundTrip_AllStages_PreservesState(GrainRoute route)
        {
            var original = new GameSession();
            var w = original.World;
            w.BuyBread();
            w.Clock.Advance(3.75);
            if (route == GrainRoute.Missed) w.Clock.Advance(600);
            else if (route != GrainRoute.Open)
                w.Choose(route == GrainRoute.Share ? "warehouse" : "dock", route);

            var copy = SaveData.Capture(original, -1, 2).Restore();
            Assert.That(copy.World.Route, Is.EqualTo(route));
            Assert.That(copy.Clock.MinuteOfDay, Is.EqualTo(w.Clock.MinuteOfDay));
            copy.World.Sleep();
            copy.World.BuyBread();
            var twice = SaveData.Capture(SaveData.Capture(copy,0,0).Restore(),0,0).Restore();
            Assert.That(twice.World.Stock, Is.EqualTo(copy.World.Stock));
            Assert.That(twice.World.Coins, Is.EqualTo(copy.World.Coins));
            Assert.That(twice.World.Baker.Trust, Is.EqualTo(copy.World.Baker.Trust));
            Assert.That(twice.World.GateBlocked, Is.EqualTo(copy.World.GateBlocked));
            Assert.That(twice.World.Bread, Is.EqualTo(copy.World.Bread));
        }

        [Test]
        public void Corrupt_InvalidFields_DoNotAffectOriginal()
        {
            var session = new GameSession();
            var dto = SaveData.Capture(session,0,0);
            dto.version = 100;
            Assert.Throws<NotSupportedException>(() => dto.Restore());
            dto.version = SaveData.CurrentVersion;
            dto.route = 42;
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.route = 0;
            dto.coins++;
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            Assert.That(session.World.Coins, Is.EqualTo(10));
        }

        [Test, Category("AB-021")]
        public void FileStore_FailureBackupAndFutureVersion_PreserveOriginal()
        {
            // 테스트 전용 변환기로 파일 교체 실패와 읽기 복구를 엔진 없이 검증한다.
            string dir = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir,"test.json");
            var data = SaveData.Capture(new GameSession(),0,0);
            SaveData Decode(string value)
            {
                var dto = SaveData.Capture(new GameSession(),0,0);
                if (value == "future") dto.version = SaveData.CurrentVersion + 1;
                else if (value != "valid") throw new ArgumentException();
                return dto;
            }
            try
            {
                var store = new FileSaveStore(path, d => "valid", Decode);
                store.Write(data);
                store.Write(data);
                var fail = new FileSaveStore(path,d => "bad",Decode);
                Assert.Throws<InvalidDataException>(() => fail.Write(data));
                Assert.That(File.ReadAllText(path), Is.EqualTo("valid"));
                File.WriteAllText(path,"bad");
                store.Read(out bool backup);
                Assert.That(backup, Is.True);
                Assert.That(File.ReadAllText(path), Is.EqualTo("bad"));
                store.Write(data);
                Assert.That(File.ReadAllText(path+".bak"), Is.EqualTo("valid"));
                File.WriteAllText(path,"future");
                Assert.Throws<NotSupportedException>(() => store.Write(data));
                Assert.Throws<NotSupportedException>(() => store.Read(out _));
                Assert.That(File.ReadAllText(path), Is.EqualTo("future"));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir,true); }
        }
    }
}
