using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>클래스끼리 공유하는 근접 스킬 원본. 실행 중인 공격은 시작 때 읽은 값을 쓴다.</summary>
    [CreateAssetMenu(menuName = "Ashbound/전투/근접 스킬")]
    public sealed class SkillDefinition : ScriptableObject
    {
        public string label = "강타";
        [Range(1,10)] public int damage = 2;
        [Range(.25f,3)] public float reachMultiplier = 1.2f;
        [Range(.25f,3)] public float timeMultiplier = 1.5f;
        [Range(.25f,4)] public float costMultiplier = 1.5f;
    }
}
