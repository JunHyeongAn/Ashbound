using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>새 회차의 고정 규칙. 진행 중에는 현재 세션에 복사한 수치를 유지한다.</summary>
    public sealed class WorldSettings : ScriptableObject
    {
        [SerializeField, Range(0,9999), Tooltip("시작 소지금")] private int _coins = 10;
        [SerializeField, Range(0,99), Tooltip("첫날 빵 재고")] private int _stock = 3;
        [SerializeField, Range(1,999), Tooltip("첫날 빵 단가")] private int _price = 3;
        [SerializeField, Range(1,99), Tooltip("배급 후 재고")] private int _shareStock = 4;
        [SerializeField, Range(1,999), Tooltip("배급 후 가격")] private int _sharePrice = 2;
        [SerializeField, Range(1,99), Tooltip("운송 후 재고")] private int _shipStock = 2;
        [SerializeField, Range(1,999), Tooltip("운송 후 가격")] private int _shipPrice = 4;
        [SerializeField, Range(9,23), Tooltip("첫날 선택 마감 시각")] private int _deadline = 18;
        [SerializeField, Range(1,8), Tooltip("배급 결과와 기상 시각")] private int _dawn = 6;
        [SerializeField, Range(5,12), Tooltip("출근 시각")] private int _work = 8;
        [SerializeField, Range(13,21), Tooltip("여관으로 이동하는 시각")] private int _inn = 18;
        [SerializeField, Range(18,23), Tooltip("귀가 시각")] private int _home = 22;
        [SerializeField, Range(1,10), Tooltip("사건에 따른 신뢰 증가량")] private int _trust = 1;

        [SerializeField, Range(.5f, 4f), Tooltip("주민 보행 속도 (칸/초)")] private float _walkSpeed = 1.8f;
        [SerializeField, Range(.5f, 1.25f), Tooltip("주민 원화 상대 크기")] private float _residentScale = .9f;
        public float WalkSpeed => Mathf.Clamp(_walkSpeed,.5f,4);
        public float ResidentScale => Mathf.Clamp(_residentScale,.5f,1.25f);

        /// <summary>정의가 잘못된 경우 새 세션을 만들기 전에 예외로 알린다.</summary>
        public WorldRules Snapshot() => new WorldRules(_coins, _stock, _price, _shareStock, _sharePrice,
            _shipStock, _shipPrice, _deadline, _dawn, _work, _inn, _home, _trust);
    }
}
