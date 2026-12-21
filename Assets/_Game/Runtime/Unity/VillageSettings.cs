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

        [SerializeField, Range(.1f, 1f), Tooltip("플레이어가 건물 뒤에 있을 때 외관 불투명도")]
        private float _occlusionAlpha = .35f;

        /// <summary>1이면 가려진 외관을 완전히 불투명하게 유지한다.</summary>
        public float OcclusionAlpha => Mathf.Clamp(_occlusionAlpha, .1f, 1f);

        /// <summary>표지 시트의 고정 열 순서로 월드 좌표를 조회한다.</summary>
        public Vector2 Position(int index) => index switch
        {
            0 => _market, 1 => _warehouse, 2 => _dock, 3 => _gate, 4 => _home,
            _ => throw new System.ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>편집기에서 보여 줄 배치 오류다. 빈 문자열은 모든 입구가 연결된 상태다.</summary>
        public string ValidationError(Vector2? additionalEntrance = null)
        {
            var points = new (float x, float y)[5];
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 p = Position(i);
                points[i] = (p.x, p.y);
            }
            return additionalEntrance.HasValue
                ? Domain.VillageRoutes.Validate(points, (additionalEntrance.Value.x, additionalEntrance.Value.y))
                : Domain.VillageRoutes.Validate(points);
        }

        /// <summary>장애물과 다섯 입구의 경로를 확인한다. 배치가 변경됐을 때만 호출한다.</summary>
        public bool IsValid() => ValidationError().Length == 0;
    }
}
