using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Unity
{
    /// <summary>플레이어 저장 데이터와 분리된 저장 편의 설정이다.</summary>
    public sealed class SaveSettings : ScriptableObject
    {
        [SerializeField, Tooltip("대화 종료 시 자동 슬롯에 기록")] private bool _auto = true;
        [SerializeField, Tooltip("잘못된 저장 단축키 안내")] private bool _hud = true;
        [SerializeField, Range(1,12), Tooltip("수동 저장 키")] private int _save = 5;
        [SerializeField, Range(1,12), Tooltip("수동 슬롯 읽기")] private int _manual = 9;
        [SerializeField, Range(1,12), Tooltip("자동 슬롯 읽기")] private int _latest = 8;

        public bool Auto => _auto;
        public bool Hud => _hud;
        public Key Save => Function(_save);
        public Key Manual => Function(_manual);
        public Key Latest => Function(_latest);

        /// <summary>입력 충돌과 잘못된 키 인덱스를 막기 위해 기능 키만 허용한다.</summary>
        public bool Valid => IsFunction(_save) && IsFunction(_manual) && IsFunction(_latest) &&
            _save != _manual && _save != _latest && _latest != _manual;

        private static bool IsFunction(int index) => index >= 1 && index <= 12;
        private static Key Function(int index) => (Key)((int)Key.F1 + index - 1);
    }
}
