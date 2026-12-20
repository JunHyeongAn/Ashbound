using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>시간 단위는 실제 초, 거리는 지도 로컬 칸, 각도는 전체 부채꼴 너비다.</summary>
    public sealed class AttackSettings : ScriptableObject
    {
        [Range(0, 1)] public float windup = .16f;
        [Range(.02f, 1)] public float active = .12f;
        [Range(0, 2)] public float recovery = .28f;
        [Range(.5f, 4)] public float reach = 1.8f;
        [Range(10, 180)] public float angle = 80;
    }
}
