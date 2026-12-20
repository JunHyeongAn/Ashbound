using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을 중심을 원점으로 삼는 다섯 표지의 위치다. 오른쪽과 위쪽이 양수다.</summary>
    public sealed class VillageSettings : ScriptableObject
    {
        [SerializeField, Tooltip("시장 위치")] private Vector2 _market = new Vector2(-6, -2);
        [SerializeField, Tooltip("창고 위치")] private Vector2 _warehouse = new Vector2(5, 2);
        [SerializeField, Tooltip("부두 위치")] private Vector2 _dock = new Vector2(6, -3);
        [SerializeField, Tooltip("성문 위치")] private Vector2 _gate = new Vector2(0, 3);
        [SerializeField, Tooltip("귀가 위치")] private Vector2 _home = new Vector2(-2, -3);

        /// <summary>표지 시트의 고정 열 순서로 월드 좌표를 조회한다.</summary>
        public Vector2 Position(int index) => index switch
        {
            0 => _market, 1 => _warehouse, 2 => _dock, 3 => _gate, 4 => _home,
            _ => throw new System.ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>발 반경에 여유를 두고 기존 돌담·상자 및 다른 표지와 겹치는 위치를 거른다.</summary>
        public bool IsValid()
        {
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = Position(i);
                if (!(Mathf.Abs(p.x) <= 7.5f && Mathf.Abs(p.y) <= 3.5f)) return false;
                if (new Rect(1.6f, -.9f, 2.8f, 1.8f).Contains(p) ||
                    new Rect(-5.4f, .35f, 1.8f, 2.8f).Contains(p) ||
                    new Rect(-4.4f, 1.35f, 1.8f, 1.8f).Contains(p)) return false;
                for (int j = 0; j < i; j++)
                    if ((Position(j) - p).sqrMagnitude < 1f) return false;
            }
            return true;
        }
    }
}
