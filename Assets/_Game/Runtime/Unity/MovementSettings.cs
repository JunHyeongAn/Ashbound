using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>플레이어 이동에 사용할 공용 설정이다. 게임 진행 상태를 기록하지 않는다.</summary>
    public sealed class MovementSettings : ScriptableObject
    {
        [SerializeField, Range(1f, 12f), Tooltip("초당 이동 칸 수")]
        private float _speed = 4f;

        /// <summary>물리 프레임에 읽는 초당 월드 단위 속도다.</summary>
        public float Speed => Mathf.Clamp(_speed, 1f, 12f);
    }
}
