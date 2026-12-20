using Ashbound.Application;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    /// <summary>Unity 씬을 띄우지 않고 새 게임의 시간 기준을 검증한다.</summary>
    [Category("AB-002")]
    public sealed class GameSessionTests
    {
        /// <summary>첫날 자정이 0분이므로 오전 8시는 절대 분 480이어야 한다.</summary>
        [Test]
        public void GameSession_NewGame_StartsAtEightOnDayOne()
        {
            var session = new GameSession();

            Assert.That(session.AbsoluteMinute, Is.EqualTo(480));
        }
    }
}
