using Ashbound.Domain;

namespace Ashbound.Application
{
    /// <summary>새 게임과 복원한 회차가 같은 세계 규칙을 사용하도록 연결한다.</summary>
    public sealed class GameSession
    {
        public Equipment Equipment { get; } = new Equipment();
        public WorldState World { get; }
        public WorldClock Clock => World.Clock;
        public int AbsoluteMinute => Clock.AbsoluteMinute;

        /// <summary>지역은 회차에 귀속된다. 이동 중에도 같은 시계와 예약을 유지한다.</summary>
        public bool InForest { get; private set; }

        /// <summary>출발 시 성문을 검사한다. 밖에서 통행 금지가 발효되어도 귀환은 허용한다.</summary>
        public bool Travel(bool forest, int minutes)
        {
            if (minutes < 0 || minutes > 180 || forest == InForest || (forest && World.GateBlocked))
                return false;
            Clock.Advance(minutes);
            InForest = forest;
            return true;
        }

        // 로드 시에는 이미 처리한 이동 시간을 다시 부과하지 않는다.
        internal void RestoreArea(bool forest) => InForest = forest;

        public GameSession(WorldRules rules = null)
        {
            World = new WorldState(rules ?? new WorldRules(), WorldDefinitions.Village());
        }
    }
}
