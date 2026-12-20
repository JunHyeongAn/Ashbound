using Ashbound.Domain;

namespace Ashbound.Application
{
    /// <summary>새 게임과 복원한 회차가 같은 세계 규칙을 사용하도록 연결한다.</summary>
    public sealed class GameSession
    {
        public WorldState World { get; }
        public WorldClock Clock => World.Clock;
        public int AbsoluteMinute => Clock.AbsoluteMinute;

        public GameSession(WorldRules rules = null)
        {
            World = new WorldState(rules ?? new WorldRules(), WorldDefinitions.Village());
        }
    }
}
