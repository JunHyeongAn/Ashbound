using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Ashbound.Domain
{
    /// <summary>같은 절대 분에는 마감/단계, 도착, 전언 순으로 처리한다.</summary>
    public enum EventPriority { Deadline = 10, Arrival = 20, Notify = 30 }

    /// <summary>예약 이름과 분은 저장 가능한 값이다. 실제 효과 함수는 로드 후 다시 연결한다.</summary>
    public readonly struct EventAppointment
    {
        public string Id { get; }
        public int Minute { get; }
        public EventPriority Priority { get; }

        public EventAppointment(string id, int minute, EventPriority priority)
        {
            if (!EventScheduler.ValidId(id)) throw new ArgumentException("예약 이름이 올바르지 않습니다.", nameof(id));
            if (minute < WorldTime.StartMinute) throw new ArgumentOutOfRangeException(nameof(minute));
            if (!Enum.IsDefined(typeof(EventPriority), priority)) throw new ArgumentOutOfRangeException(nameof(priority));
            Id = id;
            Minute = minute;
            Priority = priority;
        }

        internal string ClockId => ((int)Priority).ToString(System.Globalization.CultureInfo.InvariantCulture) + "_event/" + Id;
    }

    /// <summary>WorldClock에 이름을 부여해 한 번만 실행하고, 성공한 효과 ID만 별도로 보관한다.</summary>
    public sealed class EventScheduler
    {
        private readonly WorldClock _clock;
        private readonly HashSet<string> _reserved = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _applied = new HashSet<string>(StringComparer.Ordinal);
        private bool _restored;

        public EventScheduler(WorldClock clock) =>
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));

        internal static bool ValidId(string id) => id != null && id.Length <= 128 &&
            Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9._/-]*\z");

        /// <summary>같은 효과 ID는 시각이나 우선순위를 바꿔도 다시 등록하지 않는다.</summary>
        public bool Schedule(EventAppointment appointment, Action<EventAppointment> apply)
        {
            if (!ValidId(appointment.Id) || apply == null || _reserved.Contains(appointment.Id)) return false;
            if (!_clock.Schedule(appointment.Minute, appointment.ClockId, () => Execute(appointment, apply)))
                return false;
            _reserved.Add(appointment.Id);
            return true;
        }

        /// <summary>시계 시작과 같은 첫날 08:00 경계는 새 회차 초기화에서만 즉시 적용한다.</summary>
        public bool ApplyAtStart(EventAppointment appointment, Action<EventAppointment> apply)
        {
            if (_restored || !ValidId(appointment.Id) || apply == null ||
                appointment.Minute != WorldTime.StartMinute || _clock.Day != 1 ||
                _clock.MinuteOfDay != WorldTime.StartMinute || !_reserved.Add(appointment.Id)) return false;
            Execute(appointment, apply);
            return true;
        }

        private void Execute(EventAppointment appointment, Action<EventAppointment> apply)
        {
            // 예외를 삼키지 않는다. 실패한 효과는 성공 목록에 들어가지 않으며, 같은 회차에서는 다시 등록하지 않는다.
            apply(appointment);
            _applied.Add(appointment.Id);
        }

        /// <summary>해당 ID의 효과가 예외 없이 끝났는지 확인한다. 대기·실패·미등록은 false다.</summary>
        public bool HasApplied(string id) => id != null && _applied.Contains(id);

        /// <summary>저장 DTO에 넣을 정렬된 독립 사본이다. 예약 함수나 대기 큐는 반환하지 않는다.</summary>
        public string[] CaptureApplied()
        {
            var ids = new string[_applied.Count];
            _applied.CopyTo(ids);
            Array.Sort(ids, StringComparer.Ordinal);
            return ids;
        }

        /// <summary>새 예약기에서 복원한 ID를 등록한다. 잘못된 목록이면 아무것도 바꾸지 않는다.</summary>
        public bool RestoreApplied(IEnumerable<string> ids)
        {
            if (_reserved.Count != 0 || _restored || ids == null) return false;
            var candidate = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (!ValidId(id) || !candidate.Add(id)) return false;
            _applied.UnionWith(candidate);
            _reserved.UnionWith(candidate);
            _restored = true;
            return true;
        }
    }

    /// <summary>CH01 첫날의 운송 경계를 정의한다. 시장 재고, 품삯 및 NPC 판단은 이후 작업에서 콜백으로 연결한다.</summary>
    public static class SaltWagonTimeline
    {
        public const string Prepare = WorldEventLedger.SaltWagon + "/prepare";
        public const string Depart = WorldEventLedger.SaltWagon + "/depart";
        public const string FordDecision = WorldEventLedger.SaltWagon + "/ford_decision";
        public const string MarketDeadline = WorldEventLedger.SaltWagon + "/market_deadline";
        public const string Arrival = WorldEventLedger.SaltWagon + "/arrival";

        /// <summary>08/12/14/18시만 예약한다. 08시는 새 게임에서만 명시적으로 실행한다.</summary>
        public static void ScheduleFirstDay(EventScheduler events, Action<EventAppointment> apply, bool newGame)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            events.Schedule(new EventAppointment(Depart, 12 * 60, EventPriority.Deadline), apply);
            events.Schedule(new EventAppointment(FordDecision, 14 * 60, EventPriority.Deadline), apply);
            events.Schedule(new EventAppointment(MarketDeadline, 18 * 60, EventPriority.Deadline), apply);
            if (newGame)
                events.ApplyAtStart(new EventAppointment(Prepare, 8 * 60, EventPriority.Deadline), apply);
        }

        /// <summary>시각 경계만으로 안전하게 재구성할 수 있는 최초 회차의 적용 ID다.</summary>
        public static string[] AppliedBoundaries(int minute)
        {
            var ids = new List<string>();
            if (minute >= 8 * 60) ids.Add(Prepare);
            if (minute >= 12 * 60) ids.Add(Depart);
            if (minute >= 14 * 60) ids.Add(FordDecision);
            if (minute >= 18 * 60) ids.Add(MarketDeadline);
            ids.Sort(StringComparer.Ordinal);
            return ids.ToArray();
        }

        public static WorldEventPhase PhaseAt(int minute) => minute >= 14 * 60 ? WorldEventPhase.Decision :
            minute >= 12 * 60 ? WorldEventPhase.Active : WorldEventPhase.Preparing;

        /// <summary>시간 경계에서 사건의 단계만 전진한다. 시장·품삯·NPC 이동은 연결하지 않는다.</summary>
        public static void ApplyPhase(WorldEventLedger ledger, EventAppointment appointment)
        {
            switch (appointment.Id)
            {
                case Prepare: ledger.Advance(WorldEventLedger.SaltWagon, WorldEventPhase.Preparing); break;
                case Depart: ledger.Advance(WorldEventLedger.SaltWagon, WorldEventPhase.Active); break;
                case FordDecision: ledger.Advance(WorldEventLedger.SaltWagon, WorldEventPhase.Decision); break;
            }
        }

        /// <summary>운송이 결정한 실제 도착 절대 분만 예약한다. 이야기 결과를 여기서 결정하지 않는다.</summary>
        public static bool ScheduleArrival(EventScheduler events, int absoluteMinute, Action<EventAppointment> apply) =>
            events != null && absoluteMinute >= WorldTime.StartMinute &&
            events.Schedule(new EventAppointment(Arrival, absoluteMinute, EventPriority.Arrival), apply);
    }
}
