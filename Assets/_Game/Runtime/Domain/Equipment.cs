using System;

namespace Ashbound.Domain
{
    /// <summary>프로토타입 지급 무기 세 개. 슬롯 순서는 저장 계약이며 0은 맨손이다.</summary>
    public sealed class Equipment
    {
        public const int Count = 3, MaxCondition = 100;
        private readonly int[] _condition = {100,100,100};
        public int Slot { get; private set; }
        public int Condition(int slot) => _condition[slot-1];
        public bool Equip(int slot)
        {
            if(slot<0 || slot>Count || (slot>0 && Condition(slot)==0)) return false;
            Slot=slot;
            return true;
        }
        public void Wear(int slot)
        {
            if(slot==0 || Condition(slot)==0) return;
            if(--_condition[slot-1]==0 && Slot==slot) Slot=0;
        }
        public int[] Snapshot() => (int[])_condition.Clone();
        public bool Restore(int slot,int[] values)
        {
            if(values==null || values.Length!=Count || slot<0 || slot>Count ||
                Array.Exists(values,n=>n<0 || n>MaxCondition) || (slot>0 && values[slot-1]==0)) return false;
            Array.Copy(values,_condition,Count);
            Slot=slot;
            return true;
        }
    }
}
