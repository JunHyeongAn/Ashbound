using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>시간 진행 속도와 낮밤 연출을 정한다. 현재 날짜와 시각은 세션만 소유한다.</summary>
    public sealed class DaylightSettings : ScriptableObject
    {
        [SerializeField, Range(0f, 60f), Tooltip("실제 1초당 게임 분. 0은 세계 시계만 정지")]
        private float _rate = 1;
        [SerializeField, Range(3, 10), Tooltip("일출 시각")] private int _sunrise = 6;
        [SerializeField, Range(14, 21), Tooltip("일몰 시각")] private int _sunset = 18;
        [SerializeField, Tooltip("한낮 색")] private Color _day = Color.white;
        [SerializeField, Tooltip("새벽과 해질녘 색")] private Color _dusk = new Color(1f, .65f, .43f);
        [SerializeField, Tooltip("밤 색")] private Color _night = new Color(.36f, .45f, .71f);
        [SerializeField, Range(0, 1), Tooltip("직사 그림자 농도")] private float _opacity = .46f;
        [SerializeField, Range(.25f, 2f), Tooltip("그림자 길이 배율")] private float _length = 1;
        [SerializeField, Tooltip("화면 왼쪽 위 날짜와 시각")] private bool _showClock = true;

        /// <summary>일시정지 포함 실제 1초당 게임 분이다.</summary>
        public float Rate => Mathf.Clamp(_rate, 0, 60);
        /// <summary>게임 하루의 일출 시각이다.</summary>
        [SerializeField, Range(96,192)] private int _dialWidth = 128;
        public int DialWidth => Mathf.Clamp(_dialWidth,96,192);
        public int Sunrise => Mathf.Clamp(_sunrise, 3, 10);
        /// <summary>게임 하루의 일몰 시각이다.</summary>
        public int Sunset => Mathf.Clamp(_sunset, 14, 21);
        /// <summary>높이 대비 투영 길이에 곱할 계수다.</summary>
        public float Length => Mathf.Clamp(_length, .25f, 2);
        /// <summary>그림자의 최대 불투명도다.</summary>
        public float Opacity => Mathf.Clamp01(_opacity);
        /// <summary>날짜와 시각을 표시할지 결정한다.</summary>
        public bool ShowClock => _showClock;

        /// <summary>색상 편집 중에도 오브젝트의 불투명도는 유지한다.</summary>
        public Color Tint(Domain.SunPath sun)
        {
            Color color = Color.Lerp(Color.Lerp(_night, _day, (float)sun.Light), _dusk, (float)sun.Warmth);
            color.a = 1;
            return color;
        }
    }
}
