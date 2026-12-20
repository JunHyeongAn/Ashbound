using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>입구별 조사 가능 여부와 결과 문구. 이름은 바뀌어도 고정 ID는 유지한다.</summary>
    public sealed class InteractionSettings : ScriptableObject
    {
        [SerializeField, Range(.5f, 5f), Tooltip("플레이어 발에서 표지까지의 최대 거리 (칸)")]
        private float _range = 1.5f;
        [SerializeField, Range(1f, 8f), Tooltip("조사 결과가 보이는 시간 (초)")]
        private float _seconds = 3;
        [SerializeField, Tooltip("입구별 조사 문구. 비우면 해당 입구는 조사 대상에서 제외한다.")]
        private string[] _notes = {
            "빵 바구니가 텅 비었다. 가격표에는 어제 값이 지워져 있다.",
            "문에 붉은 밀랍 봉인이 붙어 있다. 안쪽에서 곡식 냄새가 난다.",
            "닻줄이 아직 젖어 있다. 누군가 새벽에 배를 댔다.",
            "경비 교대 표식 아래에 배급 마감 시각이 적혀 있다. 오후 6시.",
            "문턱에 익숙한 흠집이 있다. 집에 돌아왔다."
        };

        /// <summary>조사 반경을 로컬 칸 수로 반환한다.</summary>
        public float Range => Mathf.Clamp(_range, .5f, 5);
        /// <summary>결과를 표시할 실제 초 수다.</summary>
        public float Seconds => Mathf.Clamp(_seconds, 1, 8);
        /// <summary>미등록 또는 빈 문구는 비활성화한다.</summary>
        public string Note(int index) => _notes != null && index >= 0 && index < _notes.Length
            ? _notes[index] : null;
    }
}
