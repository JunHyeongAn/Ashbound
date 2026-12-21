using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>시간 단위는 실제 초, 거리는 지도 로컬 칸, 각도는 전체 부채꼴 너비다.</summary>
    public sealed class AttackSettings : ScriptableObject
    {
        [Range(.1f,.6f)] public float dodgeSeconds = .22f;
        [Range(1,5)] public float dodgeSpeed = 3;
        [Range(1,3)] public float sprintSpeed = 1.6f;
        [Range(1,100)] public float sprintDrain = 30;
        [Range(1,100)] public float dodgeCost = 24;
        [Range(1,100), Tooltip("필드 기본 공격 스태미나 비용")] public float fieldAttackCost = 12;
        [Range(1,100), Tooltip("필드 강타 스태미나 비용")] public float fieldSkillCost = 30;
        [Range(0,5), Tooltip("필드 공격을 마친 뒤 회복까지의 초")] public float fieldRestDelay = .4f;
        [Range(1,60), Tooltip("필드 휴식 중 초당 스태미나 회복")] public float fieldRegen = 20;
        public ClassDefinition playerClass;
        [Range(1,10)] public int health = 3;
        [Range(1,20)] public int targetHealth = 5;
        [Range(.6f,5)] public float period = 2;
        [Range(.05f,.5f)] public float parry = .2f;
        [Range(1,50)] public float cost = 16;
        [Range(1,60)] public float regen = 18;
        [Range(.5f,4)] public float counterRange = 2;
        [Range(0, 1)] public float windup = .16f;
        [Range(.02f, 1)] public float active = .12f;
        [Range(0, 2)] public float recovery = .28f;
        [Range(.5f, 4)] public float reach = 1.8f;
        [Range(10, 180)] public float angle = 80;
    }
}
