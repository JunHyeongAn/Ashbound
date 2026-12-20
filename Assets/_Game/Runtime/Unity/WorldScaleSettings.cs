using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>UI와 카메라를 제외한 마을 전체의 한 칸 크기를 지정한다.</summary>
    public sealed class WorldScaleSettings : ScriptableObject
    {
        [SerializeField, Range(50, 100), Tooltip("마을 진입 시 적용. 100은 원래 크기, 75는 25% 축소")]
        private int _scalePercent = 75;

        /// <summary>설정 한 칸에 해당하는 Unity 월드 단위 수다.</summary>
        public float UnitsPerTile => Mathf.Clamp(_scalePercent, 50, 100) / 100f;
    }
}
