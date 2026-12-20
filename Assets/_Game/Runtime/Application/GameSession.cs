using Ashbound.Domain;

namespace Ashbound.Application
{
    /// <summary>플레이 한 회차의 상태를 소유한다. 새 인스턴스마다 독립적으로 시작한다.</summary>
    public sealed class GameSession
    {
        /// <summary>현재 세션에서 사용하는 유일한 세계 시계다.</summary>
        public WorldClock Clock { get; } = new WorldClock();

        /// <summary>첫날 자정부터 지난 게임 분이다.</summary>
        public int AbsoluteMinute => Clock.AbsoluteMinute;
    }
}
