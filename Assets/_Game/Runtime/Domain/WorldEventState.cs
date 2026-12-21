using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>플레이어의 선택과 별개로 세계가 진행하는 사건 단계다.</summary>
    public enum WorldEventPhase { Scheduled, Preparing, Active, Decision, Resolved, Failed }

    /// <summary>플레이어가 실제로 알거나 선택한 상태다. 추적 여부는 포함하지 않는다.</summary>
    public enum PlayerEventStatus { Undiscovered, Discovered, Accepted, Declined, Abandoned, Completed, LateDiscovered }

    /// <summary>사건 ID 하나에 유효한 발견 출처를 연결한다. 대사나 표시 이름에는 의존하지 않는다.</summary>
    public sealed class WorldEventDefinition
    {
        private readonly HashSet<string> _sources = new HashSet<string>(StringComparer.Ordinal);

        public string Id { get; }

        public WorldEventDefinition(string id, params string[] sources)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("사건 ID가 비어 있습니다.", nameof(id));
            if (sources == null || sources.Length == 0) throw new ArgumentException("발견 출처가 없습니다.", nameof(sources));
            foreach (string source in sources)
                if (string.IsNullOrWhiteSpace(source) || !_sources.Add(source))
                    throw new ArgumentException("발견 출처가 비어 있거나 중복되었습니다.", nameof(sources));
            Id = id;
        }

        internal bool Allows(string source) => source != null && _sources.Contains(source);
    }

    /// <summary>하나의 사건에 대한 읽기 전용 회차 상태다. 기억의 출처는 최초 발견 값으로 유지한다.</summary>
    public sealed class WorldEventState
    {
        public string Id => Definition.Id;
        public WorldEventPhase Phase { get; internal set; }
        public PlayerEventStatus PlayerStatus { get; internal set; }
        public bool Tracked { get; internal set; }
        public string FirstSource { get; internal set; }

        internal WorldEventDefinition Definition { get; }
        internal WorldEventState(WorldEventDefinition definition) => Definition = definition;

        /// <summary>출발 또는 실패 전까지만 처음 맡을 수 있다.</summary>
        internal bool OfferAvailable => Phase == WorldEventPhase.Scheduled || Phase == WorldEventPhase.Preparing;
    }

    /// <summary>회차당 정의별 인스턴스를 하나씩 유지한다. 발견과 추적이 세계 단계나 사전 예약을 변경하지 않는다.</summary>
    public sealed class WorldEventLedger
    {
        public const string SaltWagon = "CH01_SALT_WAGON";
        public const string Letter = "letter";
        public const string Carrier = "npc.maren";
        public const string InnRumor = "pass_inn_rumor";
        public const string Tracks = "crossroads_tracks";
        public const string Ford = "river_ford";
        public const string Market = "lower_market";

        private readonly Dictionary<string, WorldEventState> _events =
            new Dictionary<string, WorldEventState>(StringComparer.Ordinal);

        public WorldEventLedger(params WorldEventDefinition[] definitions)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            foreach (var definition in definitions)
            {
                if (definition == null || _events.ContainsKey(definition.Id))
                    throw new ArgumentException("사건 정의가 없거나 ID가 중복되었습니다.", nameof(definitions));
                _events.Add(definition.Id, new WorldEventState(definition));
            }
        }

        /// <summary>CH01의 회차 독립 사건을 정의한다. 기존 F01은 별도 규칙과 저장을 그대로 사용한다.</summary>
        public static WorldEventLedger CreateCh01() => new WorldEventLedger(
            new WorldEventDefinition(SaltWagon, Letter, Carrier, InnRumor, Tracks, Ford, Market));

        /// <summary>등록되지 않은 사건에는 null을 반환한다. 화면은 발견한 상태만 노출해야 한다.</summary>
        public WorldEventState Find(string id) =>
            id != null && _events.TryGetValue(id, out var state) ? state : null;

        /// <summary>알려진 출처에서만 한 번 발견한다. 출발 뒤에 알게 된 사건은 늦은 발견으로 기록한다.</summary>
        public bool Discover(string id, string source)
        {
            var state = Find(id);
            if (state == null || !state.Definition.Allows(source) ||
                state.PlayerStatus != PlayerEventStatus.Undiscovered) return false;
            state.FirstSource = source;
            state.PlayerStatus = state.OfferAvailable ? PlayerEventStatus.Discovered : PlayerEventStatus.LateDiscovered;
            return true;
        }

        /// <summary>발견하고 아직 출발하지 않은 사건을 명시적으로 수락한다.</summary>
        public bool Accept(string id)
        {
            var state = Find(id);
            if (state == null || !state.OfferAvailable || state.PlayerStatus != PlayerEventStatus.Discovered)
                return false;
            state.PlayerStatus = PlayerEventStatus.Accepted;
            return true;
        }

        /// <summary>발견한 제안을 거절한다. 취소된 제안에 다시 접근해도 수락되지 않는다.</summary>
        public bool Decline(string id) => ChangePlayer(id, PlayerEventStatus.Discovered, PlayerEventStatus.Declined);

        /// <summary>맡은 사건에서 빠진다. 세계 진행·추적에는 손대지 않는다.</summary>
        public bool Abandon(string id) => ChangePlayer(id, PlayerEventStatus.Accepted, PlayerEventStatus.Abandoned);

        /// <summary>세계에서 해결된 수락 사건의 플레이어 완료를 한 번 기록한다. 보상은 이 메서드에서 지급하지 않는다.</summary>
        public bool Complete(string id) => Find(id)?.Phase == WorldEventPhase.Resolved &&
            ChangePlayer(id, PlayerEventStatus.Accepted, PlayerEventStatus.Completed);

        /// <summary>발견한 사건에 대해서만 추적 표시를 바꾼다. 사건을 수락하거나 취소하지 않는다.</summary>
        public bool SetTracked(string id, bool tracked)
        {
            var state = Find(id);
            if (state == null || state.PlayerStatus == PlayerEventStatus.Undiscovered || state.Tracked == tracked)
                return false;
            state.Tracked = tracked;
            return true;
        }

        /// <summary>유효한 다음 세계 단계만 적용한다. 플레이어가 몰라도 진행하고 중복·역순 호출은 거부한다.</summary>
        public bool Advance(string id, WorldEventPhase next)
        {
            var state = Find(id);
            if (state == null || !CanAdvance(state.Phase, next)) return false;
            state.Phase = next;
            return true;
        }

        /// <summary>새 회차에 저장된 사건을 복원한다. 순서와 발견 출처가 일치할 때만 적용한다.</summary>
        public bool Restore(string id, WorldEventPhase phase, PlayerEventStatus status, string source, bool tracked)
        {
            var state = Find(id);
            if (state == null || state.Phase != WorldEventPhase.Scheduled ||
                state.PlayerStatus != PlayerEventStatus.Undiscovered ||
                !Enum.IsDefined(typeof(WorldEventPhase), phase) || !Enum.IsDefined(typeof(PlayerEventStatus), status))
                return false;
            bool unknown = status == PlayerEventStatus.Undiscovered;
            if ((unknown && (!string.IsNullOrEmpty(source) || tracked)) ||
                (!unknown && !state.Definition.Allows(source)) ||
                (status == PlayerEventStatus.Completed && phase != WorldEventPhase.Resolved) ||
                (status == PlayerEventStatus.LateDiscovered &&
                    (phase == WorldEventPhase.Scheduled || phase == WorldEventPhase.Preparing))) return false;
            state.Phase = phase;
            state.PlayerStatus = status;
            state.FirstSource = unknown ? null : source;
            state.Tracked = tracked;
            return true;
        }

        private static bool CanAdvance(WorldEventPhase current, WorldEventPhase next)
        {
            switch (current)
            {
                case WorldEventPhase.Scheduled: return next == WorldEventPhase.Preparing || next == WorldEventPhase.Failed;
                case WorldEventPhase.Preparing: return next == WorldEventPhase.Active || next == WorldEventPhase.Failed;
                case WorldEventPhase.Active: return next == WorldEventPhase.Decision || next == WorldEventPhase.Resolved || next == WorldEventPhase.Failed;
                case WorldEventPhase.Decision: return next == WorldEventPhase.Resolved || next == WorldEventPhase.Failed;
                default: return false;
            }
        }

        private bool ChangePlayer(string id, PlayerEventStatus expected, PlayerEventStatus next)
        {
            var state = Find(id);
            if (state == null || state.PlayerStatus != expected) return false;
            state.PlayerStatus = next;
            return true;
        }
    }
}
