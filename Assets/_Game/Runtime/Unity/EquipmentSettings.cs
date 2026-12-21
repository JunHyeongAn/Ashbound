using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>장비 정의만 편집한다. 장착 상태와 내구도는 각 GameSession이 소유한다.</summary>
    public sealed class EquipmentSettings : ScriptableObject
    {
        [System.Serializable]
        public sealed class Weapon
        {
            public string label;
            [Range(0,8)] public int bonus;
            [Range(.5f,2)] public float reach = 1;
            [Range(.5f,2)] public float cost = 1;
        }
        [SerializeField] private Weapon blade, spear, hammer;
        internal Weapon At(int slot) => slot==1 ? blade : slot==2 ? spear : slot==3 ? hammer : null;
    }
}
