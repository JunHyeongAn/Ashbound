using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class FirstVillageTests
    {
        // 편집기에서는 실제 게임 직렬화기를 사용한다. 외부 실행은 동일한 공개 필드로 검사한다.
        private static GameSession Reload(GameSession session)
        {
            var data = SaveData.Capture(session, 1, -2);
#if UNITY_5_3_OR_NEWER
            return UnityEngine.JsonUtility.FromJson<SaveData>(UnityEngine.JsonUtility.ToJson(data)).Restore();
#else
            var options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            string json = System.Text.Json.JsonSerializer.Serialize(data, options);
            return System.Text.Json.JsonSerializer.Deserialize<SaveData>(json, options).Restore();
#endif
        }

        [TestCase(GrainRoute.Share, 3, 8)]
        [TestCase(GrainRoute.Ship, 1, 6)]
        [TestCase(GrainRoute.Missed, 0, 10)]
        public void MorningToNextDay(GrainRoute route, int stock, int coins)
        {
            var session = Reload(new GameSession());
            if (route == GrainRoute.Share) VillageStory.Execute(session.World, "warehouse", VillageCommand.Share);
            if (route == GrainRoute.Ship) VillageStory.Execute(session.World, "dock", VillageCommand.Ship);
            session.Clock.Advance(1081 - session.AbsoluteMinute);
            session = Reload(session);
            Assert.AreEqual(route, session.World.Route);
            session.Clock.Advance(1799 - session.AbsoluteMinute);
            Assert.IsFalse(session.World.Applied);
            session = Reload(session);
            session.Clock.Advance(1);
            Assert.IsTrue(session.World.Applied);
            Assert.AreEqual(route != GrainRoute.Missed, session.World.BuyBread());

            // 중복 복원과 한 번 더 자는 동작 모두 배급이나 신뢰를 다시 지급하면 안 된다.
            int trust = session.World.Baker.Trust;
            var restored = Reload(Reload(session)).World;
            restored.Clock.Advance(.123456789);
            restored.Sleep();
            Assert.AreEqual(3240, restored.Clock.AbsoluteMinute);
            Assert.AreEqual(360, restored.Clock.MinuteOfDay);
            Assert.AreEqual(stock, restored.Stock);
            Assert.AreEqual(coins, restored.Coins);
            Assert.AreEqual(route == GrainRoute.Missed ? 0 : 1, restored.Bread);
            Assert.AreEqual(trust, restored.Baker.Trust);
            Assert.AreEqual(route == GrainRoute.Share, restored.GateBlocked);
            Assert.AreEqual(route == GrainRoute.Ship, restored.Shipment);
        }
    }
}
