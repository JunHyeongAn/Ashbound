using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>종류별 전투 수치와 숲 로컬 좌표. 배열 번호는 저장 슬롯과 대응한다.</summary>
    public sealed class EnemySettings : ScriptableObject
    {
        [System.Serializable]
        public sealed class Profile
        {
            public string label;
            public Vector2 home;
            [Range(2,20)] public int health;
            [Range(1,6)] public int surrender;
            [Range(.3f,3)] public float speed;
            [Range(1,5)] public float notice;
            [Range(1,6)] public float leash;
        }
        public Profile scout, raider, veteran;
        public Profile At(int index) => index==0 ? scout : index==1 ? raider : veteran;
    }
}
