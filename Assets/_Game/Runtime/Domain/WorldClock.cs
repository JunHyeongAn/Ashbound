using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>한 회차의 절대 분과 하루 주기. 프레임마다 남는 분수는 다음 갱신에 보존한다.</summary>
    public sealed class WorldClock
    {
        private readonly SortedDictionary<int, SortedDictionary<string, Action>> _queue =
            new SortedDictionary<int, SortedDictionary<string, Action>>();
        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.Ordinal);
        private double _elapsed;
        private bool _advancing;

        /// <summary>첫날 자정부터 완료된 분이다.</summary>
        public int AbsoluteMinute { get; private set; } = WorldTime.StartMinute;
        /// <summary>첫날은 1일이다.</summary>
        public int Day => AbsoluteMinute / 1440 + 1;
        /// <summary>조명 보간용 소수 분을 포함한 현재 시각이다.</summary>
        public double MinuteOfDay => AbsoluteMinute % 1440 + _elapsed;

        /// <summary>미래 시각에 한 번 실행한다. 같은 효과 ID는 실행 뒤에도 재등록할 수 없다.</summary>
        public bool Schedule(int minute, string id, Action effect)
        {
            if (minute <= AbsoluteMinute || string.IsNullOrWhiteSpace(id) || effect == null || !_ids.Add(id))
                return false;
            if (!_queue.TryGetValue(minute, out var group))
                _queue.Add(minute, group = new SortedDictionary<string, Action>(StringComparer.Ordinal));
            group.Add(id, effect);
            return true;
        }

        /// <summary>수면은 소수 분을 버리고 지정한 정각에 도착한다. 예약은 평소처럼 실행한다.</summary>
        internal void AdvanceUntil(int target)
        {
            if (_advancing || target <= AbsoluteMinute) throw new InvalidOperationException();
            _elapsed = 0;
            Advance(target - AbsoluteMinute);
        }

        /// <summary>게임 분만큼 진행한다. 0은 정지이며 역행·재진입·비정상 값은 거부한다.</summary>
        public void Advance(double minutes)
        {
            if (_advancing) throw new InvalidOperationException("예약 처리 중 시간을 다시 진행할 수 없습니다.");
            double delta = _elapsed + minutes;
            if (minutes < 0 || double.IsNaN(minutes) || delta > int.MaxValue - AbsoluteMinute)
                throw new ArgumentOutOfRangeException(nameof(minutes));
            int target = AbsoluteMinute + (int)delta;
            if (target == AbsoluteMinute)
            {
                _elapsed = delta;
                return;
            }
            _advancing = true;
            try
            {
                // 긴 수면도 분 단위 순회 없이 경계에 도달한 예약만 처리한다.
                while (_queue.Count != 0)
                {
                    int next;
                    using (var first = _queue.Keys.GetEnumerator())
                    {
                        first.MoveNext();
                        next = first.Current;
                    }
                    if (next > target) break;
                    AbsoluteMinute = next;
                    _elapsed = 0;
                    var group = _queue[next];
                    // 한 효과가 예외를 내도 같은 시각의 다른 예약은 다음 진행에 남긴다.
                    while (group.Count > 0)
                    {
                        KeyValuePair<string, Action> effect;
                        using (var first = group.GetEnumerator())
                        {
                            first.MoveNext();
                            effect = first.Current;
                        }
                        group.Remove(effect.Key);
                        if (group.Count == 0) _queue.Remove(next);
                        effect.Value();
                    }
                }
                AbsoluteMinute = target;
                _elapsed = delta - (int)delta;
            }
            finally { _advancing = false; }
        }
    }
}
