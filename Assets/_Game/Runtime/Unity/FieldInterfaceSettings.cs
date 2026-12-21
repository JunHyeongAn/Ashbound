using UnityEngine;
namespace Ashbound.Unity
{
    /// <summary>회차와 독립적인 가방 및 전투 UI 원본. 게임 설정 창에서 Play 중에도 조절한다.</summary>
    public sealed class FieldInterfaceSettings : ScriptableObject
    {
        [Tooltip("오른쪽 가방 너비 배율"), Range(.65f,1.5f)] public float bagScale=1.12f;
        [Tooltip("체력·기력 패널 배율"), Range(.65f,1.5f)] public float vitalsScale=1;
        [Tooltip("가방을 열 때 배경을 어둡게 하는 정도"), Range(0,1)] public float dim=.25f;
        public Color health=new Color(.58f,.235f,.224f);
        public Color stamina=new Color(.22f,.443f,.4f);
    }
}
