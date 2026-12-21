using System;

namespace Ashbound.Domain
{
    /// <summary>낮과 밤 각각의 지평선 간 이동을 반원 하나에 매핑한다.</summary>
    public readonly struct SkyDial
    {
        public readonly bool Day;
        public readonly double Progress;
        public SkyDial(double minute, int rise, int set)
        {
            double hour = ((minute % 1440 + 1440) % 1440) / 60;
            Day = hour >= rise && hour < set;
            Progress = Day ? (hour-rise)/(set-rise) : ((hour-set+24)%24)/(24-set+rise);
        }
    }
}
