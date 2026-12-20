namespace Ashbound.Domain
{
    /// <summary>첫날 00시를 0분으로 하는 세계 시간의 기준값이다.</summary>
    public static class WorldTime
    {
        /// <summary>새 게임은 첫날 08시에 시작한다. 저장 데이터 복원 시에는 적용하지 않는다.</summary>
        public const int StartMinute = 8 * 60;
    }
}
