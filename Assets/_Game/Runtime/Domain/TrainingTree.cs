using System;

namespace Ashbound.Domain
{
    /// <summary>기초 수련 뒤 두 분야를 선택한다. 지역 적의 최초 처분은 석방·사망 모두 경험으로 친다.</summary>
    public sealed class TrainingTree
    {
        public int Mask { get; private set; }
        public bool Has(int node) => node >= 0 && node < 3 && (Mask & (1 << node)) != 0;
        public int Points(int resolved) => 2 + Math.Min(1,resolved) - (Has(0)?1:0) - (Has(1)?1:0) - (Has(2)?1:0);
        public bool Learn(int node,int resolved)
        {
            if (node<0 || node>2 || Has(node) || Points(resolved)<=0 || (node!=0 && !Has(0))) return false;
            Mask |= 1 << node;
            return true;
        }
        public bool Restore(int mask,int resolved)
        {
            if (mask<0 || mask>7 || (mask!=0 && (mask&1)==0) || (mask==7 && resolved==0)) return false;
            Mask=mask;
            return true;
        }
    }
}
