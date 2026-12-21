using System;
using Ashbound.Domain;

namespace Ashbound.Application
{
    /// <summary>새 게임과 복원한 회차가 같은 세계 규칙을 사용하도록 연결한다.</summary>
    public sealed class GameSession
    {
        // 고정 순서로 처분을 저장한다. 0 미결, 1 석방, 2 사망이다.
        private readonly int[] _outcomes = new int[3];
        public int Outcome(int index) => _outcomes[index];
        public int[] Outcomes() => (int[])_outcomes.Clone();
        public void Resolve(int index,bool spare)
        {
            if (_outcomes[index]==0) _outcomes[index]=spare ? 1 : 2;
        }

        /// <summary>필드 HP 및 스태미나. 연습전은 회차 상태에 이 값을 쓰지 않는다.</summary>
        public CombatResources Combat { get; } = new CombatResources();
        public TrainingTree Training { get; } = new TrainingTree();
        public int ResolvedCount => (_outcomes[0]!=0 ? 1 : 0) + (_outcomes[1]!=0 ? 1 : 0) + (_outcomes[2]!=0 ? 1 : 0);
        public Equipment Equipment { get; } = new Equipment();
        public WorldState World { get; }
        public WorldClock Clock => World.Clock;
        public int AbsoluteMinute => Clock.AbsoluteMinute;

        /// <summary>실제 여관에 있을 때만 숙박과 회복을 함께 처리한다.</summary>
        public bool LodgeAtInn()
        {
            if (CurrentRegionId != RegionGraybox.InnId || !Combat.Alive || !World.TryLodge()) return false;
            return Combat.Restore(Combat.MaximumHealth, CombatResources.MaximumStamina, 0, 0);
        }

        public const string StartRegionId = "dock_village";
        public const string LegacyForestId = "forest";
        public RegionGraph Regions { get; }

        /// <summary>지역은 회차에 귀속된다. 이동 중에도 같은 시계와 예약을 유지한다.</summary>
        public string CurrentRegionId { get; private set; } = StartRegionId;

        /// <summary>마지막 도착 출입구. 새 게임이나 이전 버전에서 이관하면 비어 있을 수 있다.</summary>
        public string LastEntranceId { get; private set; }

        /// <summary>기존 마을/숲 화면 어댑터의 호환용 읽기 속성이다.</summary>
        public bool InForest => CurrentRegionId == LegacyForestId;

        /// <summary>기존 마을/숲의 설정 이동 분을 유지한다. 신규 지역에서는 이 호환 명령을 사용할 수 없다.</summary>
        public bool Travel(bool forest, int minutes)
        {
            if (minutes < 0 || minutes > 180 || (forest
                ? CurrentRegionId != StartRegionId || World.GateBlocked
                : CurrentRegionId != LegacyForestId))
                return false;
            Clock.Advance(minutes);
            CurrentRegionId = forest ? LegacyForestId : StartRegionId;
            LastEntranceId = forest ? "village_forest_b" : "village_forest_a";
            return true;
        }

        /// <summary>그래프 연결로 이동한다. 물리 출입구 및 도착 좌표 확인은 Unity 연결 단계에서 선행한다.</summary>
        public bool Travel(string entranceId, RegionTravelAccess access) =>
            Travel(entranceId, access, null);

        /// <summary>
        /// 도착 어댑터가 준비된 경우에만 이동한다. 승인 함수에 실제 도착점과 소요 분을 전달하며,
        /// 함수가 false를 반환하면 지역·입구·시계·예약에 아무 변경도 없다.
        /// </summary>
        public bool Travel(string entranceId, RegionTravelAccess access, Func<RegionArrival, bool> canArrive)
        {
            // 호출자가 기존 F01 성문 금지를 해제할 수 없도록 실제 회차 규칙을 우선한다.
            var effective = new RegionTravelAccess(access.FordPassable, access.AqueductDiscovered,
                access.ShortcutOpened, access.LegacyGateBlocked || World.GateBlocked,
                access.BoatAvailable, access.WithWagon);
            if (!Regions.TryResolve(CurrentRegionId, entranceId, effective, out var arrival) ||
                (canArrive != null && !canArrive(arrival)))
                return false;
            Clock.Advance(arrival.Minutes);
            CurrentRegionId = arrival.RegionId;
            LastEntranceId = arrival.EntranceId;
            return true;
        }

        /// <summary>저장된 지역/입구 참조를 검사하고 시간 부과 없이 복원한다.</summary>
        internal bool RestoreRegion(string regionId, string entranceId)
        {
            if (!Regions.ContainsRegion(regionId)) return false;
            if (string.IsNullOrEmpty(entranceId))
            {
                if (regionId != StartRegionId && regionId != LegacyForestId) return false;
                entranceId = null;
            }
            else if (!Regions.ContainsEntrance(regionId, entranceId)) return false;
            CurrentRegionId = regionId;
            LastEntranceId = entranceId;
            return true;
        }

        public GameSession(WorldRules rules = null, RegionGraph regions = null)
            : this(rules, regions, true) { }

        internal GameSession(WorldRules rules, RegionGraph regions, bool initializeNewEvents)
        {
            Regions = regions ?? RegionGraph.CreateCh01();
            World = new WorldState(rules ?? new WorldRules(), WorldDefinitions.Village());
            if (initializeNewEvents) BindSaltTimeline(true);
        }

        internal void BindSaltTimeline(bool newGame) => SaltWagonTimeline.ScheduleFirstDay(
            World.EventSchedule, appointment => SaltWagonTimeline.ApplyPhase(World.Events, appointment), newGame);
    }
}
