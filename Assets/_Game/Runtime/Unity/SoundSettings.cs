using UnityEngine;
namespace Ashbound.Unity
{
    /// <summary>출력 마스터는 사용자 설정, 아래 값은 제작자가 정하는 채널별 믹스다.</summary>
    public sealed class SoundSettings : ScriptableObject
    {
        [Range(0,1)] public float music=.46f, openingEffects=.45f, river=.32f, bell=.35f, inspection=.4f;
        [Range(0,2)] public float stepGain=1;
    }
}
