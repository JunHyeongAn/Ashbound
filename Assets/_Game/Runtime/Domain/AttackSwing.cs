using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>실제 초로 진행하는 한 번의 공격. 긴 프레임도 지나간 판정 구간을 한 번 검사한다.</summary>
    public sealed class AttackSwing
    {
        private readonly HashSet<int> _hits = new HashSet<int>();
        private float _elapsed, _windup, _activeEnd, _end;
        private bool _window;
        public bool Busy { get; private set; }
        /// <summary>판정 개시와 같은 시계에서 원화 열을 고른다. 회복 후에는 보행으로 돌아간다.</summary>
        public int Frame => !Busy ? -1 : Winding ? 0 : _elapsed < _activeEnd ? 1 :
            _elapsed < (_activeEnd + _end) * .5f ? 2 : 3;
        public bool Winding => Busy && _elapsed < _windup;

        public bool Begin(float windup, float active, float recovery)
        {
            if (Busy || !(windup >= 0 && active > 0 && recovery >= 0)) return false;
            _elapsed = 0;
            _windup = windup;
            _activeEnd = windup + active;
            _end = _activeEnd + recovery;
            _window = false;
            _hits.Clear();
            return Busy = true;
        }

        public bool Step(float seconds)
        {
            _window = Busy && seconds > 0 && _elapsed < _activeEnd && _elapsed + seconds >= _windup;
            if (Busy && seconds > 0) _elapsed += seconds;
            if (_elapsed >= _end) Busy = false;
            return _window;
        }

        /// <summary>거리와 방향을 통과한 대상만 이번 공격의 적중 목록에 등록한다.</summary>
        public bool Hit(int id, float distance, float alignment, float reach, float minDot) =>
            _window && distance <= reach && alignment >= minDot && _hits.Add(id);

        public void Cancel() { Busy = false; _window = false; }
    }
}
