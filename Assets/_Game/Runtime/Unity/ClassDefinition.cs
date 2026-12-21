using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>프로토타입 직업의 슬롯 구성. 보유 스킬 상태를 원본에 기록하지 않는다.</summary>
    [CreateAssetMenu(menuName = "Ashbound/전투/클래스")]
    public sealed class ClassDefinition : ScriptableObject
    {
        public string label = "연습 전사";
        public SkillDefinition skill;
    }
}
