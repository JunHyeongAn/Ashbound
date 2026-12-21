using System;

namespace Ashbound.Domain
{
    /// <summary>대상 선정과 한 번의 누름을 연결한다. 거리 단위는 마을 칸이다.</summary>
    public sealed class InteractionFocus
    {
        private string _pressed;
        private string _candidate;
        private float _best, _rangeSquared;
        private bool _heldReachable;

        /// <summary>최근 탐색에서 확정한 대상 ID. 유효 대상이 없으면 null이다.</summary>
        public string Current { get; private set; }

        /// <summary>한 번의 탐색을 시작한다. 직전 누름은 최종 후보 결정까지 보존한다.</summary>
        public void BeginScan(float range)
        {
            _best = _rangeSquared = range * range;
            _candidate = null;
            _heldReachable = false;
        }

        /// <summary>도달 가능한 후보 중 최소 거리, 동률이면 고정 ID 오름차순으로 선택한다.</summary>
        public void Consider(string id, float squaredDistance, bool visible)
        {
            if (!visible || string.IsNullOrEmpty(id) || !(squaredDistance >= 0 && squaredDistance <= _rangeSquared))
                return;
            if (id == _pressed) _heldReachable = true;
            if (squaredDistance > _best) return;
            if (squaredDistance == _best && _candidate != null &&
                string.CompareOrdinal(id, _candidate) >= 0) return;
            _candidate = id;
            _best = squaredDistance;
        }

        /// <summary>누르던 대상이 잠시라도 사라지면 다시 눌러야 한다.</summary>
        public void EndScan()
        {
            if (_heldReachable) Current = _pressed;
            else { Current = _candidate; Cancel(); }
        }

        /// <summary>Hold 시작 시점의 대상을 고정한다.</summary>
        public void Press() => _pressed = Current;

        /// <summary>취소하거나 입력 맵을 닫을 때 사용한다.</summary>
        public void Cancel() => _pressed = null;

        /// <summary>입력 하나당 최대 한 번만 대상 ID를 반환한다.</summary>
        public string Complete()
        {
            string id = _pressed;
            Cancel();
            return id;
        }
    }
}
