using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>플레이어 이동에 사용할 공용 설정이다. 게임 진행 상태를 기록하지 않는다.</summary>
    public sealed class MovementSettings : ScriptableObject
    {
        [SerializeField, Range(1f, 12f), Tooltip("초당 이동 칸 수")]
        private float _speed = 4f;

        [SerializeField, Range(50, 100), Tooltip("마을 배율과 독립적인 여행자 크기. 다음 Play에 반영")]
        private int _playerPercent = 70;

        /// <summary>플레이어 그림과 발 반경에만 적용한다. 한 칸 거리와 속도는 유지한다.</summary>
        public float PlayerScale => Mathf.Clamp(_playerPercent, 50, 100) / 100f;

        /// <summary>물리 프레임에 읽는 초당 칸 수다.</summary>
        public float Speed => Mathf.Clamp(_speed, 1f, 12f);
    }
}
