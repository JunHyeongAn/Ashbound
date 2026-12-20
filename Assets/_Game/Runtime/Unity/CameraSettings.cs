using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>초기 320×180 시야를 100%로 둔다. 큰 값일수록 넓게 보인다.</summary>
    public sealed class CameraSettings : ScriptableObject
    {
        [SerializeField, Range(100, 150), Tooltip("100은 최초 배율, 110은 이전 배율, 121은 기본 배율")]
        private int _viewPercent = 121;

        /// <summary>좁은 화면에서도 중앙 훈련장이 잘리지 않도록 가로 또는 세로에 맞춘다.</summary>
        public float SizeFor(float aspect)
        {
            float scale = Mathf.Clamp(_viewPercent, 100, 150) / 100f;
            return 5.625f * scale * Mathf.Max(1f, (16f / 9f) / Mathf.Max(.01f, aspect));
        }
    }
}
