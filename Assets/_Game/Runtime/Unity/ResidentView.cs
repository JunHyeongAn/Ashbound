using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>주민 프리팹의 표시와 도착 지점 보정값이다. 사건 상태는 세션에서만 관리한다.</summary>
    public sealed class ResidentView : MonoBehaviour
    {
        [SerializeField, Range(0, 2), Tooltip("주민 시트에서 사용할 열")] private int _column;
        [SerializeField, Range(.5f, 1.5f)] private float _speed = 1;
        [SerializeField, Range(.5f, 1.25f)] private float _size = 1;
        [SerializeField, Tooltip("근무지 입구로부터의 거리 (칸)")] private Vector2 _work;
        [SerializeField, Tooltip("공터 중심으로부터의 거리 (칸)")] private Vector2 _inn;
        [SerializeField, Tooltip("집 입구로부터의 거리 (칸)")] private Vector2 _home;

        internal float Speed => Mathf.Clamp(_speed, .5f, 1.5f);
        internal float Size => Mathf.Clamp(_size, .5f, 1.25f);

        // 시트는 마을이 한 번만 분할하고 주민은 자신이 사용할 칸만 선택한다.
        internal SpriteRenderer Bind(Sprite[] sheet)
        {
            var view = GetComponent<SpriteRenderer>();
            if (!view) view = gameObject.AddComponent<SpriteRenderer>();
            view.sprite = sheet[Mathf.Clamp(_column, 0, 2)];
            view.sortingOrder = 2;
            return view;
        }

        internal Vector2 Offset(string location) =>
            location == "home" ? _home : location == "inn" ? _inn : _work;
    }
}
